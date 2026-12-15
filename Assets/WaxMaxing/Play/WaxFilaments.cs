using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    // One dynamic batch for the whole yard. The animated receiver stays on
    // the actual grip. No particle objects or physics bodies per contact.
    [DefaultExecutionOrder(65)]
    internal sealed class WaxFilaments : MonoBehaviour
    {
        const int Capacity=18, Sides=8, Segments=24;
        struct Pull
        {
            internal Transform Tool;
            internal Vector3 Root,Tip,Bend;
            internal float At,Duration,Size;
            internal Color Pigment;
        }
        static readonly Color32[] Tints={new Color32(255,201,87,255),new Color32(255,124,39,255),
            new Color32(98,222,174,255),new Color32(187,121,250,255)};
        readonly Pull[] pulls=new Pull[Capacity];
        readonly Vector4[] starts=new Vector4[Capacity], ends=new Vector4[Capacity];
        readonly Vector4[] bends=new Vector4[Capacity], colors=new Vector4[Capacity];
        static readonly int Root=Shader.PropertyToID("_RootAge"),Tip=Shader.PropertyToID("_TipSize"),
            Bend=Shader.PropertyToID("_Arc"),ColorId=Shader.PropertyToID("_Pigment");
        Mesh mesh;
        Material paint;
        MeshRenderer display;
        int cursor;
        internal int Visible { get; private set; }

        void Awake()
        {
            mesh=new Mesh{name="Gezogenes Wachs"};
            paint=new Material(Resources.Load<Shader>("WaxFilament")){name="Zähes Schmelzwachs"};
            display=gameObject.AddComponent<MeshRenderer>();
            display.shadowCastingMode=ShadowCastingMode.Off;
            display.receiveShadows=false; display.sharedMaterial=paint;
            display.enabled=false;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            int vertices=(Segments+1)*Sides;
            var p=new Vector3[vertices*Capacity];
            var uv=new Vector2[p.Length];
            var index=new int[Capacity*Segments*Sides*6];
            int t=0;
            for(int i=0;i<Capacity;i++)
            for(int j=0;j<=Segments;j++)
            for(int k=0;k<Sides;k++)
            {
                int a=i*vertices+j*Sides+k;
                float phi=k*2*Mathf.PI/Sides;
                p[a]=new Vector3(Mathf.Cos(phi),Mathf.Sin(phi),0);
                uv[a]=new Vector2(j/(float)Segments,i);
                if(j==Segments) continue;
                int b=k+1==Sides?a+1-Sides:a+1;
                index[t++]=a; index[t++]=b; index[t++]=a+Sides;
                index[t++]=a+Sides; index[t++]=b; index[t++]=b+Sides;
            }
            mesh.vertices=p; mesh.uv=uv; mesh.triangles=index;
            enabled=false;
        }

        internal void Draw(Vector3 at,Transform tool,int kind,int material,int mass,bool broad)
        {
            if(!tool || mass<=0 || (uint)material>=Tints.Length) return;
            Vector3 side=Vector3.Cross(Vector3.up,tool.position-at);
            if(side.sqrMagnitude<.0001f) side=tool.right;
            side.Normalize();
            bool low=QualitySettings.GetQualityLevel()==0;
            int strands=low?1:broad?3:kind==5 && mass>800?2:1;
            float size=Mathf.Lerp(.022f,.051f,Mathf.Sqrt(Mathf.Clamp01(mass/2400f)))*(broad?1.18f:1);
            for(int i=0;i<strands;i++)
            {
                int slot=cursor;
                cursor=(cursor+1)%Capacity;
                float scatter=Mathf.Sin(2.4f*slot);
                float left=strands==1?scatter*.41f:i*2f/(strands-1)-1;
                pulls[slot]=new Pull{
                    Tool=tool,Root=at+Vector3.up*.016f+side*(left*(broad?.46f:kind==5?.16f:.061f)),
                    Tip=kind==4?new Vector3(-left*.089f,.014f,.364f):new Vector3(-left*.061f,.063f,.469f),
                    Bend=side*(left*.252f+scatter*.078f)+Vector3.up*(.38f+.25f*Mathf.Abs(scatter)+(broad?.17f:0)),
                    Size=size*(1-.12f*i),At=Time.time+i*.027f,
                    Duration=(kind==4?.393f:.487f)+.037f*scatter+.012f*i,Pigment=((Color)Tints[material]).linear
                };
            }
            enabled=true;
        }

        void LateUpdate()
        {
            int active=0,live=0;
            Bounds box=default;
            for(int i=0;i<Capacity;i++)
            {
                var p=pulls[i];
                if(!p.Tool) continue;
                float t=(Time.time-p.At)/p.Duration;
                if(t>=1 || !p.Tool.gameObject.activeInHierarchy)
                { pulls[i].Tool=null; continue; }
                live++;
                if(t<=0) continue;
                var tip=p.Tool.TransformPoint(p.Tip);
                if((tip-p.Root).sqrMagnitude>58) { pulls[i].Tool=null; continue; }
                if(active==0) box=new Bounds(p.Root,Vector3.zero); else box.Encapsulate(p.Root);
                box.Encapsulate(tip);
                starts[active]=new Vector4(p.Root.x,p.Root.y,p.Root.z,t);
                ends[active]=new Vector4(tip.x,tip.y,tip.z,p.Size);
                bends[active]=new Vector4(p.Bend.x,p.Bend.y,p.Bend.z,i*.73f);
                colors[active]=p.Pigment;
                active++;
            }
            for(int i=active;i<Visible;i++) ends[i]=Vector4.zero;
            Visible=active;
            enabled=live>0;
            display.enabled=active>0;
            if(active==0) return;
            box.Expand(2.3f);
            box.center=transform.InverseTransformPoint(box.center);
            mesh.bounds=box;
            paint.SetVectorArray(Root,starts);
            paint.SetVectorArray(Tip,ends);
            paint.SetVectorArray(Bend,bends);
            paint.SetVectorArray(ColorId,colors);
        }

        void OnDestroy()
        {
            if(mesh) Destroy(mesh);
            if(paint) Destroy(paint);
        }
    }
}
