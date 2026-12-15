using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    // Bounded stamps on the wax collider. Lost ground, a pause or a teleport
    // starts a fresh segment. Old tracks fade in the shader without a timer per vertex.
    internal sealed class WaxRails : MonoBehaviour
    {
        const int Capacity=252;
        struct Track
        {
            public string Rider;
            public float Seen,Stamped,Distance;
            public Vector3 Center,Left,Right,Normal;
        }
        readonly Track[] riders=new Track[4];
        readonly Vector3[] points=new Vector3[Capacity*4];
        readonly Vector3[] uv=new Vector3[Capacity*4];
        Mesh mesh;
        Material paint;
        MeshRenderer display;
        float last;
        bool dirty;
        internal int Stamps { get; private set; }

        void Awake()
        {
            mesh=new Mesh{name="Spuren der Gleitkufen"};
            mesh.MarkDynamic();
            var index=new int[Capacity*6];
            for(int i=0,k=0;i<points.Length;i+=4)
            {
                index[k++]=i; index[k++]=i+1; index[k++]=i+2;
                index[k++]=i+2; index[k++]=i+1; index[k++]=i+3;
            }
            mesh.vertices=points;
            mesh.SetUVs(0,uv);
            mesh.triangles=index;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            paint=new Material(Resources.Load<Shader>("GlideMark")){name="Gleitwachs"};
            display=gameObject.AddComponent<MeshRenderer>();
            display.sharedMaterial=paint;
            display.shadowCastingMode=ShadowCastingMode.Off;
            display.receiveShadows=false; display.enabled=false;
            enabled=false;
        }

        static bool Floor(Vector3 p,out RaycastHit hit)
        {
            return Physics.Raycast(p+Vector3.up*.39f,Vector3.down,out hit,.69f,1<<9,
                QueryTriggerInteraction.Ignore) && hit.normal.y>.51f;
        }
        internal void Print(string id,Vector3 feet,Vector3 forward,float friction)
        {
            float now=Time.time;
            int slot=0;
            for(int i=0;i<riders.Length;i++)
                if(riders[i].Rider==id) {slot=i;break;}
                else if(riders[i].Seen<riders[slot].Seen) slot=i;
            var t=riders[slot];
            bool join=t.Rider==id && now-t.Seen<.123f;
            float distance=(feet-t.Center).magnitude;
            riders[slot].Seen=now;
            if(join && distance<(QualitySettings.GetQualityLevel()==0?.262f:.137f)) return;
            Vector3 side=Vector3.Cross(Vector3.up,forward).normalized;
            if(side.sqrMagnitude<.8f) return;
            Vector3 span=side*(.151f+.054f*friction);
            if(!Floor(feet-span,out var a) || !Floor(feet+span,out var b))
            { riders[slot].Rider=null; return; }
            var left=a.point+a.normal*.027f;
            var right=b.point+b.normal*.027f;
            var halfWidth=Vector3.Cross((a.normal+b.normal).normalized,forward).normalized*(.052f+.021f*friction);
            var length=t.Distance+distance;
            if(join && now-t.Stamped<.36f && distance<.74f && Vector3.Dot(t.Normal,halfWidth)>0)
            {
                Strip(t.Left,left,t.Normal,halfWidth,t.Distance,length,now);
                Strip(t.Right,right,t.Normal,halfWidth,t.Distance,length,now);
                last=now; enabled=dirty=true;
            }
            riders[slot]=new Track{Rider=id,Seen=now,Stamped=now,Center=feet,Left=left,Right=right,Normal=halfWidth,Distance=length%160};
        }
        void Strip(Vector3 a,Vector3 b,Vector3 start,Vector3 end,float from,float to,float at)
        {
            int k=(Stamps++%Capacity)*4;
            points[k]=a-start; points[k+1]=a+start; points[k+2]=b-end; points[k+3]=b+end;
            uv[k]=new Vector3(-1,from,at); uv[k+1]=new Vector3(1,from,at);
            uv[k+2]=new Vector3(-1,to,at); uv[k+3]=new Vector3(1,to,at);
        }
        void LateUpdate()
        {
            if(Time.time-last>2.76f) { display.enabled=enabled=false; return; }
            if(!dirty) return;
            mesh.vertices=points; mesh.SetUVs(0,uv); mesh.RecalculateBounds();
            dirty=false;
            display.enabled=true;
        }
        void OnDestroy()
        {
            if(mesh) Destroy(mesh);
            if(paint) Destroy(paint);
        }
    }
}
