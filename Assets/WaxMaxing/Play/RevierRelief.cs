using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace WaxMaxing.Play
{
    // One orthographic transform for rendering, markers, hit tests and press routes.
    // Units in this class are metres in the live basin, including the negative-Z yard.
    internal readonly struct RevierView
    {
        public readonly Rect Area;
        public readonly Vector3 Centre,Right,Up,Forward;
        public readonly Quaternion Face;
        public readonly float Scale;
        public static readonly Vector3 Home=new Vector3(50,-6.2f,27);
        public RevierView(Rect area,Vector3 centre,float pitch,float bearing,float zoom)
        {
            Area=area; Centre=centre;
            Face=Quaternion.Euler(pitch,bearing,0);
            Right=Face*Vector3.right; Up=Face*Vector3.up; Forward=Face*Vector3.forward;
            float Span(Vector3 v)=>Mathf.Abs(v.x)*110+Mathf.Abs(v.z)*71+Mathf.Abs(v.y)*20;
            Scale=Mathf.Min((area.width-46)/Span(Right),(area.height-38)/Span(Up))*zoom;
        }
        public Vector2 Pin(Vector3 position)
        {
            Vector3 p=position-Centre;
            return Area.center+new Vector2(Vector3.Dot(p,Right),-Vector3.Dot(p,Up))*Scale;
        }
        public Vector3 Offset(Vector2 delta)=>(Right*delta.x-Up*delta.y)/Scale;
        public Vector3 AtLevel(Vector2 position,float height)
        {
            Vector3 p=Centre+Offset(position-Area.center);
            return p+Forward*((height-p.y)/Forward.y);
        }
    }

    // One cached surface, one machined frame and a disabled camera. Only refresh
    // the render target if the view changed or the shared survey got new data.
    internal sealed class RevierRelief : System.IDisposable
    {
        const int Layer=31;
        readonly int width,depth;
        readonly Vector3[] skin;
        readonly GameObject stage;
        readonly Mesh surface,frame;
        readonly MeshRenderer terrain,works;
        readonly Material pigment;
        readonly Camera lens;
        RevierView view;
        RenderTexture poster;
        int version=-1;
        Vector4 bearing;
        static readonly int Viewer=Shader.PropertyToID("_Viewer");
        public RenderTexture Picture=>poster;
        public int Renders {get;private set;}
        public int Revision=>version;
        public RevierRelief(int columns,int rows)
        {
            width=columns; depth=rows;
            stage=new GameObject("Revierkarte · Modell") {hideFlags=HideFlags.DontSave};
            stage.transform.position=new Vector3(1120,0,1120);
            pigment=new Material(Resources.Load<Shader>("RevierRelief"));
            MeshRenderer Part(Mesh part)
            {
                var room=new GameObject(part.name){layer=Layer};
                room.transform.SetParent(stage.transform,false);
                room.AddComponent<MeshFilter>().sharedMesh=part;
                var r=room.AddComponent<MeshRenderer>();
                r.enabled=false; r.sharedMaterial=pigment;
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.lightProbeUsage=LightProbeUsage.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                r.receiveShadows=false;
                return r;
            }
            // Keep the half-cell centres of the survey. Only the two half cells
            // on each outer boundary extend to the very edge of the excavation.
            skin=new Vector3[width*depth];
            var colour=new Color32[skin.Length];
            var triangles=new int[(width-1)*(depth-1)*6];
            int t=0;
            for(int j=0;j<depth;j++)
            for(int i=0;i<width;i++)
            {
                int n=j*width+i;
                skin[n]=new Vector3(i==0?0:i==width-1?100:(i+.5f)*100/width,0,
                                    j==0?0:j==depth-1?60:(j+.5f)*60/depth);
                if(i==width-1 || j==depth-1) continue;
                triangles[t++]=n;triangles[t++]=n+width;triangles[t++]=n+1;
                triangles[t++]=n+1;triangles[t++]=n+width;triangles[t++]=n+width+1;
            }
            surface=new Mesh {name="Vermessene Dünen",indexFormat=IndexFormat.UInt32};
            surface.MarkDynamic();
            surface.vertices=skin; surface.colors32=colour; surface.triangles=triangles;
            surface.bounds=new Bounds(new Vector3(50,-6,30),new Vector3(101,23,61));
            frame=new Model().Build();
            terrain=Part(surface);works=Part(frame);
            var cabin=new GameObject("Kartenoptik");
            cabin.transform.SetParent(stage.transform,false);
            lens=cabin.AddComponent<Camera>();
            lens.enabled=false; lens.allowHDR=false; lens.allowMSAA=false;
            lens.orthographic=true; lens.useOcclusionCulling=false;
            lens.cullingMask=1<<Layer;
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Color.clear;
            lens.nearClipPlane=.1f; lens.farClipPlane=430;
            var urp=lens.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing=urp.renderShadows=false;
            urp.requiresColorOption=CameraOverrideOption.Off;
            urp.requiresDepthOption=CameraOverrideOption.Off;
            urp.antialiasing=AntialiasingMode.None;
        }

        public void Release()
        {
            if(!poster) return;
            lens.targetTexture=null; poster.Release();
            Object.Destroy(poster);poster=null;
        }
        public void Dispose()
        {
            Release();
            stage.SetActive(false);
            Object.Destroy(surface); Object.Destroy(frame); Object.Destroy(pigment); Object.Destroy(stage);
        }

        public void Draw(RevierView v,float[] heights,int currentVersion,Vector4 observer)
        {
            bool changed=currentVersion!=version;
            if(changed)
            {
                for(int n=0;n<skin.Length;n++) skin[n].y=heights[n];
                surface.vertices=skin;
                surface.RecalculateNormals();
                version=currentVersion;
            }
            var area=v.Area;
            if(poster && poster.IsCreated() && !changed && v.Face.Equals(view.Face) && v.Centre.Equals(view.Centre) &&
                v.Scale==view.Scale && area.size==view.Area.size && observer==bearing) return;
            bearing=observer;
            pigment.SetVector(Viewer,bearing);
            int w=Mathf.Clamp(Mathf.RoundToInt(area.width*1.7f),384,2048);
            int h=Mathf.RoundToInt(area.height*w/area.width);
            if(!poster || !poster.IsCreated() || poster.width!=w || poster.height!=h)
            {
                Release();
                poster=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32)
                    {name="Revier · Höhenkarte",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                poster.Create();
                lens.targetTexture=poster;
            }
            view=v;
            lens.aspect=area.width/area.height;
            lens.orthographicSize=area.height/(2*v.Scale);
            lens.transform.SetPositionAndRotation(stage.transform.position+v.Centre-v.Forward*210,v.Face);
            try
            {
                terrain.enabled=works.enabled=true;
                lens.Render(); Renders++;
            }
            finally { terrain.enabled=works.enabled=false; }
        }

        // Barycentric heights use exactly the same diagonal as the triangles above.
        public float Level(float x,float z)
        {
            x=Mathf.Clamp(x,0,100);z=Mathf.Clamp(z,0,60);
            float u=Mathf.Clamp(x*width/100-.5f,0,width-1),v=Mathf.Clamp(z*depth/60-.5f,0,depth-1);
            int i=Mathf.Min((int)u,width-2),j=Mathf.Min((int)v,depth-2),n=i+j*width;
            u=(x-skin[n].x)/(skin[n+1].x-skin[n].x);
            v=(z-skin[n].z)/(skin[n+width].z-skin[n].z);
            float a=skin[n].y,b=skin[n+1].y,c=skin[n+width].y,d=skin[n+width+1].y;
            return u+v<=1?a+(b-a)*u+(c-a)*v:d+(c-d)*(1-u)+(b-d)*(1-v);
        }
        public static bool OnWax(Vector3 p)=>p.x>=0 && p.x<=100 && p.z>=0 && p.z<=60;
        static bool Deck(Vector3 p)=>p.z>=-8 && p.z<=0 && p.x>=-4.5f && p.x<=104.5f ||
            p.x>=-3 && p.x<=103 && p.z>=0 && p.z<=62 && !OnWax(p);
        static bool Ramp(Vector3 p)=>p.x>=-3 && p.x<0 && p.z>0 && p.z<42.2f;
        static bool ClipAxis(float origin,float step,float limit,ref float start,ref float end)
        {
            if(Mathf.Abs(step)<.000001f) return origin>=0 && origin<=limit;
            float a=-origin/step,b=(limit-origin)/step;
            start=Mathf.Max(start,Mathf.Min(a,b));
            end=Mathf.Min(end,Mathf.Max(a,b));
            return start<=end;
        }
        // Two-sided triangle intersection. A fixed march can step right over
        // a narrow crest or put a waypoint on the rear wall of a cutting.
        static float TriangleHit(Vector3 o,Vector3 direction,Vector3 a,Vector3 b,Vector3 c)
        {
            Vector3 e=b-a,f=c-a,h=Vector3.Cross(direction,f);
            float det=Vector3.Dot(e,h);
            if(Mathf.Abs(det)<1e-8f) return float.PositiveInfinity;
            Vector3 rel=o-a;
            float u=Vector3.Dot(rel,h)/det;
            if(u<-.00002f || u>1.00002f) return float.PositiveInfinity;
            Vector3 v=Vector3.Cross(rel,e);
            float k=Vector3.Dot(direction,v)/det;
            if(k<-.00002f || u+k>1.00002f) return float.PositiveInfinity;
            return Vector3.Dot(f,v)/det;
        }

        bool PickWax(Vector3 o,Vector3 d,float end,out Vector3 hit)
        {
            hit=default;
            float t=0;
            if(!ClipAxis(o.x,d.x,100,ref t,ref end) || !ClipAxis(o.z,d.z,60,ref t,ref end)) return false;
            Vector3 a=o+d*t;
            int x=Mathf.Clamp(Mathf.FloorToInt(a.x*width/100-.5f),0,width-2);
            int z=Mathf.Clamp(Mathf.FloorToInt(a.z*depth/60-.5f),0,depth-2);
            int dx=d.x>=0?1:-1,dz=d.z>=0?1:-1;
            // Visit only the quads crossed by this ray, in front-to-back order.
            while(x>=0 && x<width-1 && z>=0 && z<depth-1)
            {
                int n=z*width+x;
                float tx=Mathf.Abs(d.x)<1e-6f?float.PositiveInfinity:(skin[dx>0?n+1:n].x-o.x)/d.x;
                float tz=Mathf.Abs(d.z)<1e-6f?float.PositiveInfinity:(skin[dz>0?n+width:n].z-o.z)/d.z;
                float next=Mathf.Min(tx,tz);
                Vector3 p=skin[n],q=skin[n+1],r=skin[n+width],s=skin[n+width+1];
                float first=Mathf.Min(TriangleHit(o,d,p,r,q),TriangleHit(o,d,q,r,s));
                if(first>=t-.0001f && first<=Mathf.Min(next,end)+.0001f)
                {
                    hit=o+d*first;
                    hit.x=Mathf.Clamp(hit.x,0,100);hit.z=Mathf.Clamp(hit.z,0,60);
                    return true;
                }
                if(next>=end) break;
                if(tx<=tz) x+=dx;
                if(tz<=tx) z+=dz;
                t=next;
            }
            return false;
        }
        public bool Pick(RevierView v,Vector2 pixel,out Vector3 hit)
        {
            Vector3 o=v.AtLevel(pixel,4.2f),d=v.Forward;
            Vector3 level=v.AtLevel(pixel,0);
            // At or below the deck, the opaque frame hides the side of the wax.
            if(PickWax(o,d,(OnWax(level)?-20.4f:-4.2f)/d.y,out hit)) return true;
            if(!Deck(level)) return false;
            if(!Ramp(level)) {hit=level;return true;}
            float slope=2.45f*d.y+d.z;
            if(slope<-.00001f)
            {
                Vector3 ramp=level-d*(level.z/slope);
                if(Ramp(ramp) && ramp.z<=39.2f) {hit=ramp;return true;}
            }
            Vector3 bottom=v.AtLevel(pixel,-16);
            if(Ramp(bottom) && bottom.z>=39.2f) { hit=bottom;return true; }
            return false;
        }

        // Combine the walkways and the miniature yard in a single mesh. These
        // small shapes are landmarks, with no colliders, scripts or scene lights.
        sealed class Model
        {
            readonly List<Vector3> corners=new List<Vector3>(6500);
            readonly List<Vector3> normals=new List<Vector3>(6500);
            readonly List<Color32> tints=new List<Color32>(6500);
            readonly List<int> faces=new List<int>(9850);
            readonly Color32 strata=new Color32(0,0,0,48), floor=new Color32(101,137,138,120),
                slate=new Color32(44,75,84,180), rim=new Color32(27,52,66,170), steel=new Color32(169,192,185,170),
                copper=new Color32(182,85,49,185), gold=new Color32(252,176,67,180), crimson=new Color32(190,60,44,174),
                coal=new Color32(62,46,53,180), enamel=new Color32(246,227,180,185),
                glow=new Color32(255,221,104,255), glass=new Color32(118,235,216,255);
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 paint)
            {
                var n=Vector3.Cross(b-a,c-a).normalized;
                int first=corners.Count;
                corners.Add(a); corners.Add(b); corners.Add(c); corners.Add(d);
                for(int i=0;i<4;i++){normals.Add(n); tints.Add(paint);}
                faces.Add(first);faces.Add(first+1);faces.Add(first+2);
                faces.Add(first+2);faces.Add(first+3);faces.Add(first);
            }
            void Box(float x,float y,float z,float w,float h,float d,Color32 paint)
            {
                Vector3 a=new Vector3(x-w*.5f,y-h*.5f,z-d*.5f),u=Vector3.up*h;
                Vector3 b=a+Vector3.forward*d,c=b+Vector3.right*w,e=a+Vector3.right*w;
                Quad(a+u,b+u,c+u,e+u,paint);
                Quad(a,b,b+u,a+u,paint);Quad(b,c,c+u,b+u,paint);
                Quad(c,e,e+u,c+u,paint);Quad(e,a,a+u,e+u,paint);
            }
            void Drum(float x,float y,float z,float r,float h,Color32 paint,float taper=1)
            {
                Vector3 centre=new Vector3(x,y,z),top=centre+Vector3.up*h;
                Vector3 Rim(int i)=>new Vector3(Mathf.Sin(i*Mathf.PI/7),0,Mathf.Cos(i*Mathf.PI/7))*r;
                for(int i=0;i<14;i++)
                {
                    Vector3 a=Rim(i),b=Rim(i+1);
                    Quad(centre+a,centre+b,top+b*taper,top+a*taper,paint);
                    Quad(top,top+a*taper,top+b*taper,top,paint);
                }
            }
            void RimRail(float x,float z,int dx,int dz,int count)
            {
                for(int i=0;i<=count;i++)
                {
                    float px=x+i*dx,pz=z+i*dz;
                    Box(px,.52f,pz,.21f,1.04f,.21f,slate);
                    Box(px,1.08f,pz,.26f,.13f,.26f,gold);
                }
                Box(x+dx*count*.5f,.92f,z+dz*count*.5f,dx*count+.14f,.11f,dz*count+.14f,enamel);
            }

            public Mesh Build()
            {
                Box(50,-16.42f,27,109.5f,.78f,70.5f,rim);
                Box(50,-16.08f,27,109.44f,.13f,70.42f,slate);
                Box(50,-16.29f,27,109.6f,.2f,70.58f,gold);
                // The four outer walls are a section through the material.
                Box(50,-8.04f,-4,109,15.92f,8,strata);
                Box(50,-8.04f,61,106,15.92f,2,strata);
                Box(101.5f,-8.04f,30,3,15.92f,60,strata);
                Box(-1.5f,-8.04f,51.1f,3,15.92f,17.8f,strata);
                Box(-3.06f,-8.04f,21.1f,.12f,15.92f,42.2f,strata);
                Box(-.012f,-8.04f,21.1f,.024f,15.92f,42.2f,strata);
                Box(50,-.07f,-4,109,.14f,8,floor);
                Box(50,-.07f,61,106,.14f,2,floor);
                Box(101.5f,-.07f,30,3,.14f,60,floor);
                Box(-1.5f,-.07f,51.1f,3,.14f,17.8f,floor);
                Box(-1.5f,-16,40.7f,3,.075f,3,floor);
                Quad(new Vector3(-3,0,0),new Vector3(-3,-16,39.2f),new Vector3(0,-16,39.2f),Vector3.zero,slate);
                for(int n=0;n<20;n++)
                {
                    float z=1+2*n;
                    Box(-1.5f,.04f-z/2.45f,z,2.1f,.08f,.18f,gold);
                }
                RimRail(-2.95f,0,0,4,15);RimRail(102.95f,0,0,4,15);
                RimRail(-2,61.86f,4,0,26);
                for(int i=0;i<27;i++) Box(-1+4*i,.025f,-.21f,3.54f,.05f,.24f,gold);

                // Sawtooth roof, skylights, stack, melter, bench and receiver.
                for(int n=0;n<5;n++)
                {
                    float x=-2+4*n;
                    Box(x,1.34f,-7.12f,3.96f,2.68f,1.68f,copper);
                    Box(x,2.7f,-7.12f,4,.34f,1.92f,slate);
                    Box(x,3,-7.12f,3.46f,.58f,1.12f,steel);
                    Box(x,3.32f,-7.12f,3.67f,.18f,1.36f,rim);
                    Box(x,3.46f,-7.1f,3,.12f,.62f,glass);
                    Box(x,1.6f,-6.22f,3.35f,.83f,.19f,glow);
                }
                Drum(6.7f,0,-6.05f,.69f,5.1f,copper,.75f);
                Drum(6.7f,4.76f,-6.05f,.53f,.42f,enamel);
                Drum(6.7f,5.18f,-6.05f,.66f,.31f,slate);
                Drum(6.7f,5.49f,-6.05f,.47f,.03f,coal);
                float kiln=Workshop.Furnace.x;
                Drum(kiln,0,-5.3f,1.12f,1.48f,crimson);
                Drum(kiln,1.48f,-5.3f,1.17f,.24f,coal);
                Drum(kiln,1.72f,-5.3f,.97f,.11f,glow);
                Drum(kiln,1.84f,-5.3f,.49f,1.06f,gold,.17f);
                Box(1.5f,.66f,-5.1f,2.16f,1.3f,1.37f,slate);
                Box(1.5f,1.4f,-5.1f,2.24f,.2f,1.43f,enamel);
                Box(1.5f,1.85f,-5.33f,1.45f,.85f,.36f,rim);
                Box(1.5f,1.89f,-5.125f,1.22f,.62f,.1f,glass);
                Box(-2.38f,.76f,-4.88f,1.75f,1.52f,1.07f,copper);
                Box(-2.38f,1.54f,-4.88f,1.72f,.18f,1.07f,gold);
                Box(-2.94f,2.52f,-4.8f,.13f,2,.13f,enamel);

                for(int j=0;j<2;j++)
                {
                    float x=7.92f+9.58f*j;
                    Box(14.92f,.065f,-2.55f+j*.9f,18.55f,.13f,.14f,coal);
                    Box(x,.55f,-2.1f,2.16f,1,1.2f,crimson);
                    Box(x,1.05f,-2.1f,1.76f,.24f,.87f,gold);
                    float px=WaxCasinoMachine.Place(j).x;
                    Box(px,1,-5.76f,1.92f,2,1.51f,coal);
                    Box(px,2.1f,-5.76f,2.05f,.48f,1.68f,crimson);
                    Box(px,2.4f,-5.76f,1.72f,.16f,1.26f,glow);
                }
                for(int i=0;i<23;i++) Box(5.93f+i*.812f,.025f,-2.1f,.16f,.05f,1.43f,rim);

                var mesh=new Mesh {name="Gießhof und Betriebsstege"};
                mesh.SetVertices(corners);
                mesh.SetNormals(normals);
                mesh.SetColors(tints);
                mesh.SetTriangles(faces,0);
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}
