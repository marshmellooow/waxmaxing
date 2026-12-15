using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    // One small draw for both trails. Every vertex is evaluated at the requested
    // replay time, so neither the ribbons nor the impact depend on playback speed.
    internal sealed class RaceTrace : MonoBehaviour
    {
        const int Samples=52, Pulse=48, Pairs=2*(Samples+1)+Pulse+1;
        readonly Vector3[] vertices=new Vector3[2*Pairs];
        readonly Vector2[] uv=new Vector2[2*Pairs];
        readonly Color32[] dye=new Color32[2*Pairs];
        readonly int[] triangles=new int[6*(Pairs-3)];
        Mesh mesh;
        Material paint;

        void Awake()
        {
            mesh=new Mesh {name="Fahrspuren"};
            mesh.MarkDynamic();
            paint=new Material(Resources.Load<Shader>("RaceLine")){name="Nachleuchtendes Wachs"};
            var display=gameObject.AddComponent<MeshRenderer>();
            display.sharedMaterial=paint;
            display.shadowCastingMode=ShadowCastingMode.Off;
            display.receiveShadows=false;
            mesh.vertices=vertices;
            int k=0;
            for(int i=1;i<Pairs;i++)
            {
                if(i==Samples+1 || i==2*(Samples+1)) continue;
                int j=2*i;
                triangles[k++]=j-2; triangles[k++]=j-1; triangles[k++]=j;
                triangles[k++]=j; triangles[k++]=j-1; triangles[k++]=j+1;
            }
            mesh.triangles=triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        }

        void Pair(int i,Vector3 p,Vector3 wide,float coord,Color32 color)
        {
            int k=2*i;
            vertices[k]=p-wide; vertices[k+1]=p+wide;
            uv[k]=new Vector2(0,coord); uv[k+1]=new Vector2(1,coord);
            dye[k]=dye[k+1]=color;
        }

        void Ribbon(TrialEcho line,float at,int start,Color color)
        {
            if(line==null) return;
            Vector3 last=line.At(at,out _).Feet;
            Vector3 normal=Vector3.right;
            float distance=0;
            for(int j=0;j<=Samples;j++)
            {
                float t=at-j*.05f;
                Vector3 p=line.At(t,out _).Feet;
                Vector3 v=last-line.At(t-.05f,out _).Feet;
                v.y=0;
                if(v.sqrMagnitude>.00001f)
                {
                    Vector3 side=Vector3.Cross(Vector3.up,v).normalized;
                    if(Vector3.Dot(normal,side)<0) side=-side;
                    normal=side;
                }
                distance+=Vector3.Distance(last,p);
                float fade=1-j/(float)Samples;
                color.a=fade*.9f*Mathf.SmoothStep(0,1,distance*2.7f);
                Pair(start+j,p+Vector3.up*.121f,normal*(.028f+.052f*fade),distance,color);
                last=p;
            }
        }

        internal void Draw(float time,TrialEcho player,TrialEcho other,Color rival,Vector3 hit,float age,bool watchingOther)
        {
            Color mint=new Color32(68,243,210,255);
            Ribbon(player,time,0,mint);
            Ribbon(other,time,Samples+1,rival);
            Color glow=watchingOther?rival:mint;
            float u=Mathf.Clamp01(age/.62f);
            glow.a=(1-u*u)*.94f;
            for(int j=0;j<=Pulse;j++)
            {
                float a=j*(2*Mathf.PI/Pulse);
                var dir=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                var p=hit+dir*(.82f+.54f*(2*u-u*u))+Vector3.up*(.08f+.4f*u);
                Pair(2*(Samples+1)+j,p,dir*(.22f-.13f*u),-1f-j/(float)Pulse,glow);
            }
            mesh.vertices=vertices;
            mesh.uv=uv;
            mesh.colors32=dye;
            mesh.RecalculateBounds();
        }
        void OnDestroy()
        {
            if(mesh) Destroy(mesh);
            if(paint) Destroy(paint);
        }
    }
}
