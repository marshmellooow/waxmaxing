using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    // Bind on the main thread, at identity transform. World vertices and authoritative ray coordinates coincide.
    public sealed class WaxSurface : MonoBehaviour
    {
        public const string BasinPrint="WaxPrint/Wachssenke";
        sealed class ChunkView
        {
            public GameObject Object;
            public Mesh Mesh;
            public MeshCollider Collider;
        }
        WaxField field;
        readonly Dictionary<int,ChunkView> chunks=new Dictionary<int,ChunkView>();
        readonly HashSet<int> dirty=new HashSet<int>();
        readonly List<int> cluster=new List<int>();
        Vector3 focusFeet,focusHit;
        int servicedFrame=-1;
        readonly WaxMesh builder=new WaxMesh();
        readonly List<Vector3> positions=new List<Vector3>(), normals=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<Vector3> strata=new List<Vector3>();
        Material wax;
        Texture3D grain;
        static readonly int GrainId=Shader.PropertyToID("_FoundryGrain");
        WaxContactEffects effects;
        const int StrokeLimit=8;
        static readonly float[] Radii={.43f,.55f,.81f,.46f,.74f,.99f};
        static readonly int ContactCenters=Shader.PropertyToID("_ContactCenters"),
            ContactTimes=Shader.PropertyToID("_ContactTimes"),ContactCount=Shader.PropertyToID("_ContactCount");
        readonly Vector4[] contactCenters=new Vector4[StrokeLimit],contactTimes=new Vector4[StrokeLimit];
        int nextStroke,strokeCount;
        float cooled;

        public WaxField Field { get { return field; } }
        public int PendingChunks { get { return dirty.Count; } }
        void Awake()
        {
            if(Application.isBatchMode) return;
            // Precompute the lattice behind the wax veins. The terrain, the apron and
            // the exposed cut all share the volume, including negative world positions.
            const int size=128;
            var x=new float[size]; var y=new float[size]; var z=new float[size];
            for(int i=0;i<size;i++)
            {
                int p=i<112?i:i-size;
                x[i]=Mathf.Repeat(p*.1031f,1);
                y[i]=Mathf.Repeat(p*.1030f,1);
                z[i]=Mathf.Repeat(p*.0973f,1);
            }
            // The shader differentiates the interpolated tide for its normal.
            // Eight-bit quantisation shows up as sparkling steps in a broad highlight.
            var data=new ushort[size*size*size];
            int write=0;
            for(int k=0;k<size;k++)
            for(int j=0;j<size;j++)
            {
                float b=y[j],c=z[k],bc=b*(c+33.33f);
                for(int i=0;i<size;i++)
                {
                    float a=x[i],h=a*(b+33.33f)+bc+c*(a+33.33f);
                    float value=((a+h)+(b+h))*(c+h);
                    data[write++]=(ushort)((value-(int)value)*65535f+.5f);
                }
            }
            grain=new Texture3D(size,size,size,TextureFormat.R16,false)
            {
                name="Gusskörnung",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Repeat
            };
            grain.SetPixelData(data,0);
            grain.Apply(false,true);
            Shader.SetGlobalTexture(GrainId,grain);
        }
        public void Bind(WaxField source)
        {
            if (source==null) throw new System.ArgumentNullException("source");
            ReleaseChunks();
            field=source;
            field.ChunkDirty+=Schedule;
            if(!Application.isBatchMode && !effects) GetEffects();
            if (wax==null)
            {
                var shader=Resources.Load<Shader>("WaxBlock");
                if (shader==null) shader=Shader.Find("Universal Render Pipeline/Lit");
                wax=new Material(shader) { name="Gewalzte Wachsmasse" };
                wax.SetTexture("_BasinPrint",Resources.Load<Texture2D>(BasinPrint));
            }
            var pigment=new System.Random(field.Seed);
            if(field.Dunes) wax.EnableKeyword("_CARVED_DUNES");
            else wax.DisableKeyword("_CARVED_DUNES");
            nextStroke=strokeCount=0;
            wax.SetFloat(ContactCount,0);
            wax.SetVector("_FlowOffset",new Vector4(pigment.Next(80),pigment.Next(80),pigment.Next(80),field.Dunes?1:0));
            var wind=field.Wind;
            wax.SetVector("_Wind",new Vector4(wind.X,wind.Z,0,0));
            for(int i=0;i<field.ChunksX*field.ChunksY*field.ChunksZ;i++) Rebuild(i);
            Sync();
        }
        public void SetFocus(Vector3 feet,Vector3 contact) { focusFeet=feet; focusHit=contact; }
        void Schedule(int id) { dirty.Add(id); WaxMeasurements.Queue(dirty.Count,dirty.Count); }
        void FixedUpdate() { Service(); }
        void LateUpdate()
        {
            Service();
            if(strokeCount>0 && Time.time>=cooled)
            {
                nextStroke=strokeCount=0;
                wax.SetFloat(ContactCount,0);
            }
        }
        void Service()
        {
            if(dirty.Count==0 || servicedFrame==Time.frameCount) return;
            servicedFrame=Time.frameCount;
            if(field.Width<96) { Flush(); return; }
            double until=Time.realtimeSinceStartupAsDouble+.0025;
            do
            {
                int nearest=-1; float best=float.PositiveInfinity;
                foreach(int id in dirty)
                {
                    int cx=id%field.ChunksX,cy=id/field.ChunksX%field.ChunksY,cz=id/(field.ChunksX*field.ChunksY);
                    float side=WaxField.Cell*WaxField.Chunk;
                    var center=new Vector3((cx+.5f)*side,(cy+.5f)*side-field.ZeroRow*WaxField.Cell,(cz+.5f)*side);
                    float distance=Mathf.Min((focusFeet-center).sqrMagnitude,(focusHit-center).sqrMagnitude);
                    if(distance<best) { nearest=id; best=distance; }
                }
                CollectCluster(nearest);
                foreach(int id in cluster) Rebuild(id);
            }
            while(dirty.Count>0 && Time.realtimeSinceStartupAsDouble<until);
            Sync();
        }
        void CollectCluster(int first)
        {
            // A cut can change the same surface vertex in all eight chunks meeting a grid corner.
            // Publish that connected region together, and defer distant independent digs.
            cluster.Clear(); cluster.Add(first); dirty.Remove(first);
            for(int at=0;at<cluster.Count;at++)
            {
                int id=cluster[at],cx=id%field.ChunksX,cy=id/field.ChunksX%field.ChunksY,cz=id/(field.ChunksX*field.ChunksY);
                for(int z=Mathf.Max(0,cz-1);z<=Mathf.Min(cz+1,field.ChunksZ-1);z++)
                for(int y=Mathf.Max(0,cy-1);y<=Mathf.Min(cy+1,field.ChunksY-1);y++)
                for(int x=Mathf.Max(0,cx-1);x<=Mathf.Min(cx+1,field.ChunksX-1);x++)
                {
                    int neighbour=field.ChunkId(x,y,z);
                    if(dirty.Remove(neighbour)) cluster.Add(neighbour);
                }
            }
        }
        static void Sync()
        {
            long start=WaxMeasurements.Start(); Physics.SyncTransforms(); WaxMeasurements.Collider(start);
        }
        public void Flush()
        {
            if (dirty.Count==0) return;
            // Commit neighbouring mesh/collider pairs together before the next simulation or render.
            foreach(int id in dirty) Rebuild(id);
            dirty.Clear();
            Sync();
        }
        void Rebuild(int id)
        {
            long started=WaxMeasurements.Start();
            builder.Build(field,id);
            ChunkView view;
            bool exists=chunks.TryGetValue(id,out view);
            if (builder.Vertices.Count==0)
            {
                WaxMeasurements.Mesh(started);
                long changed=WaxMeasurements.Start();
                if (exists) { view.Collider.sharedMesh=null; view.Object.SetActive(false); }
                WaxMeasurements.Collider(changed);
                return;
            }
            if (!exists)
            {
                var go=new GameObject("Wachs "+id);
                go.layer=gameObject.layer;
                go.transform.SetParent(transform,false);
                var mesh=new Mesh { name="Wachsschnitt "+id };
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh=mesh;
                var renderer=go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial=wax;
                renderer.shadowCastingMode=ShadowCastingMode.On;
                view=new ChunkView { Object=go, Mesh=mesh, Collider=go.AddComponent<MeshCollider>() };
                chunks.Add(id,view);
            }
            positions.Clear(); normals.Clear(); colors.Clear(); strata.Clear();
            for(int i=0;i<builder.Vertices.Count;i++)
            {
                var p=builder.Vertices[i]; var n=builder.Normals[i];
                positions.Add(new Vector3(p.X,p.Y,p.Z));
                normals.Add(new Vector3(n.X,n.Y,n.Z));
                byte opened=field.Dunes?(byte)Mathf.RoundToInt(Mathf.Clamp01((field.InitialSurfaceY(p.X,p.Z)-p.Y)*3.1f)*255): (byte)0;
                colors.Add(new Color32(builder.Warmth[i],opened,0,255));
                if(field.Dunes)
                {
                    var bands=field.LayersAt(p.X,p.Z);
                    strata.Add(new Vector3(bands.X,bands.Y,bands.Z));
                }
            }
            WaxMeasurements.Mesh(started);
            long detached=WaxMeasurements.Start(); view.Collider.sharedMesh=null; WaxMeasurements.Collider(detached);
            started=WaxMeasurements.Start();
            view.Mesh.Clear();
            view.Mesh.SetVertices(positions);
            view.Mesh.SetNormals(normals);
            view.Mesh.SetColors(colors);
            if(field.Dunes) view.Mesh.SetUVs(1,strata);
            view.Mesh.SetTriangles(builder.Triangles,0,true);
            WaxMeasurements.Mesh(started);
            long cooked=WaxMeasurements.Start();
            view.Collider.sharedMesh=view.Mesh;
            view.Object.SetActive(true);
            WaxMeasurements.Collider(cooked);
        }
        public void Feedback(WaxCutResult result,int toolId,bool sound=true,Vector3? worker=null,BladeProfile blade=default(BladeProfile),bool sweep=false,bool local=true)
        {
            if(result==null || (result.Status!=WaxCutStatus.Cut && result.Status!=WaxCutStatus.Warmed)) return;
            FeedbackAt(result.X,result.Y,result.Z,result.Material,toolId,sound,worker,blade,sweep,result.Sunburst,local);
        }
        public float EffectsVolume
        {
            get { return ShiftPrefs.GetFloat("audio.effects",.8f); }
            set { ShiftPrefs.SetFloat("audio.effects",Mathf.Clamp01(value)); }
        }
        public void FeedbackAt(float x,float y,float z,int material,int toolId,bool sound=true,Vector3? worker=null,BladeProfile blade=default(BladeProfile),bool sweep=false,bool sunburst=false,bool local=true)
        {
            var at=new Vector3(x,y,z);
            GetEffects().PlayContact(at,material,toolId,sound,worker,blade,local);
            if(!wax || !field.Dunes || (uint)toolId>=Radii.Length || Application.isBatchMode ||
                (focusFeet-at).sqrMagnitude>324 || ShiftPrefs.GetInt("look.steadyLight",0)!=0) return;
            // The flash coats the actual mesh after it changes, even inside a pit.
            // Eight contacts span one second of sustained local cutting. No decals,
            // render textures, temporary meshes or per-frame material allocation.
            float radius=sunburst?1.17f+Radii[toolId]:Radii[toolId]*(sweep?1.52f:1);
            float duration=toolId>=3?1.15f:.81f;
            contactCenters[nextStroke]=new Vector4(x,y,z,1/(radius*radius));
            contactTimes[nextStroke]=new Vector4(Time.time,1/duration,toolId>=3?1:0,sunburst?2:sweep?1:0);
            nextStroke=(nextStroke+1)%StrokeLimit;
            strokeCount=Mathf.Min(StrokeLimit,strokeCount+1);
            cooled=Time.time+1.16f;
            wax.SetVectorArray(ContactCenters,contactCenters);
            wax.SetVectorArray(ContactTimes,contactTimes);
            wax.SetFloat(ContactCount,strokeCount);
        }
        WaxContactEffects GetEffects()
        {
            if(effects==null) effects=gameObject.AddComponent<WaxContactEffects>();
            return effects;
        }
        void ReleaseChunks(bool removeObjects=true)
        {
            if (field!=null) field.ChunkDirty-=Schedule;
            foreach(var view in chunks.Values)
            {
                if(removeObjects && view.Object)
                {
                    view.Object.SetActive(false);
                    Release(view.Object);
                }
                if(view.Mesh) Release(view.Mesh);
            }
            chunks.Clear(); dirty.Clear();
        }
        static void Release(Object value)
        {
            if(Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }
        void OnDestroy()
        {
            ReleaseChunks(false);
            if (wax!=null) Release(wax);
            if(grain)
            {
                if(Shader.GetGlobalTexture(GrainId)==grain) Shader.SetGlobalTexture(GrainId,null);
                Release(grain);
            }
        }
    }
}
