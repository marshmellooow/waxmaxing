using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    // One dynamic strip hugs the actual wax surface. A second carries the low,
    // inward pointing chevrons. The visible radius is also used for scoring.
    internal sealed class ExpressRing : MonoBehaviour
    {
        public const float Radius=.96f;
        const int Segments=72;
        const int Strip=(Segments+1)*2;
        readonly Vector3[] points=new Vector3[2*Strip];
        Mesh mesh;
        Material paint;
        MeshRenderer display;
        float appearance;
        static readonly int Flow=Shader.PropertyToID("_Flow"), Hue=Shader.PropertyToID("_Hue");
        void Awake()
        {
            paint=new Material(Resources.Load<Shader>("TimeTrial")) {name="Eilschicht · Streckenlicht"};
            display=gameObject.AddComponent<MeshRenderer>();
            display.sharedMaterial=paint;
            display.shadowCastingMode=ShadowCastingMode.Off;
            display.receiveShadows=false;
            mesh=new Mesh {name="Streckenring"};
            mesh.MarkDynamic();
            var uv=new Vector2[points.Length];
            var triangles=new int[12*Segments];
            int t=0;
            for(int band=0;band<2;band++)
            for(int i=0;i<=Segments;i++)
            {
                int k=band*Strip+i*2;
                uv[k]=new Vector2((float)i/Segments,2*band);
                uv[k+1]=uv[k]+Vector2.up;
                if(i==Segments) continue;
                triangles[t++]=k; triangles[t++]=k+1; triangles[t++]=k+2;
                triangles[t++]=k+1; triangles[t++]=k+3; triangles[t++]=k+2;
            }
            mesh.vertices=points;
            mesh.uv=uv;
            mesh.triangles=triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        }

        public void Place(Vector3 center,Func<float,float,bool,float> ground,bool fresh)
        {
            if(fresh) appearance=Time.unscaledTime;
            transform.position=center;
            for(int i=0;i<=Segments;i++)
            {
                float angle=i*(2*Mathf.PI/Segments);
                var dir=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var p=center+dir*Radius;
                float y=Mathf.Clamp(ground(p.x,p.z,false)-center.y,-.87f,.87f)+.065f;
                int k=i*2;
                points[k]=dir*(Radius-.106f)+Vector3.up*y;
                points[k+1]=dir*(Radius+.106f)+Vector3.up*y;
                points[Strip+k]=dir*Radius+Vector3.up*(y-.016f);
                points[Strip+k+1]=dir*(Radius+.032f)+Vector3.up*(y+.425f);
            }
            mesh.vertices=points;
            mesh.RecalculateBounds();
        }

        internal void Direction(Vector2 upcoming)
        {
            float angle=Mathf.Atan2(upcoming.y,upcoming.x)/(2*Mathf.PI);
            paint.SetVector("_Guide",new Vector4(angle,1,0,0));
        }

        public void Track(double time,int combo,bool steady,bool show,float age=-1)
        {
            display.enabled=show;
            if(!show) return;
            paint.SetVector(Hue,combo>=5?new Vector4(1.58f,.697f,.15f,1):new Vector4(.047f,1.21f,.955f,1));
            if(age<0) age=Time.unscaledTime-appearance;
            paint.SetVector(Flow,new Vector4(steady?0:(float)time,steady?1:Mathf.Clamp01(age*9),0,0));
        }

        void OnDestroy()
        {
            if(mesh) Destroy(mesh);
            if(paint) Destroy(paint);
        }
    }
}
