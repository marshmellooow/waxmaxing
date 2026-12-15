using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    // One parametric sheet, shared between workers. A second pair per seat
    // separates on release. There is no Rigidbody or networked debris.
    internal sealed class WaxMill : MonoBehaviour
    {
        sealed class Roll
        {
            public string Maker;
            public Transform Root;
            public MeshRenderer Renderer;
            public Vector3 Target,Origin,Outward,Travel;
            public float Last,Fill,Goal,Size,Heat;
            public bool Toss,Primed;
            public Color Wax;
        }

        static readonly int Form=Shader.PropertyToID("_Fill"),Ink=Shader.PropertyToID("_Tone");
        static readonly Color32[] MaterialInks={new Color32(255,176,77,255),new Color32(237,94,37,255),
            new Color32(60,191,155,255),new Color32(161,99,199,255)};
        readonly Roll[] rolls=new Roll[Economy.MaxPlayers*3];
        readonly MaterialPropertyBlock block=new MaterialPropertyBlock();
        Mesh sheet;
        Material skin;
        int next;
        internal int Visible { get; private set; }

        void Awake()
        {
            const int columns=9,rows=55;
            var vertices=new Vector3[2*columns*rows];
            var triangles=new List<int>();
            void Quad(int a,int b,int c,int d)
            {
                triangles.Add(a); triangles.Add(b); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(d);
            }
            // Parameter-space grid. Five intervals precede the spiral and
            // become the flat tongue. Both faces and all four edges are closed.
            int layer=columns*rows;
            for(int i=0;i<rows;i++)
            for(int j=0;j<columns;j++)
            {
                int k=i*columns+j,q=k+layer;
                vertices[k]=new Vector3((i-5f)/(rows-6),2f*j/(columns-1)-1,1);
                vertices[q]=new Vector3(vertices[k].x,vertices[k].y,-1);
                if(i>0 && j>0)
                {
                    Quad(k-columns-1,k-columns,k,k-1);
                    Quad(q-columns-1,q-1,q,q-columns);
                }
                if(i>0 && (j==0 || j==columns-1)) Quad(k-columns,k,q,q-columns);
                if(j>0 && (i==0 || i==rows-1)) Quad(k-1,k,q,q-1);
            }
            sheet=new Mesh { name="Endloser Wachsspan", vertices=vertices };
            sheet.SetTriangles(triangles,0);
            sheet.bounds=new Bounds(Vector3.up,Vector3.one*3.4f);
            skin=new Material(Resources.Load<Shader>("RollingSheet"));
        }

        Roll Take(string id,bool toss)
        {
            int k=-1;
            for(int i=0;i<rolls.Length;i++)
                if(rolls[i]==null || rolls[i].Maker==null) { k=i; break; }
            if(k<0) k=next++%rolls.Length;
            var roll=rolls[k];
            if(roll==null)
            {
                var obj=new GameObject("Wachsrolle");
                obj.transform.SetParent(transform,false);
                obj.AddComponent<MeshFilter>().sharedMesh=sheet;
                var mesh=obj.AddComponent<MeshRenderer>();
                mesh.sharedMaterial=skin;
                mesh.shadowCastingMode=ShadowCastingMode.Off;
                mesh.receiveShadows=false;
                mesh.lightProbeUsage=LightProbeUsage.Off;
                roll=rolls[k]=new Roll{Root=obj.transform,Renderer=mesh};
            }
            roll.Root.gameObject.SetActive(true);
            roll.Maker=id; roll.Toss=toss; roll.Fill=0;
            return roll;
        }

        Roll Active(string maker)
        {
            foreach(var r in rolls) if(r!=null && r.Maker==maker && !r.Toss) return r;
            return null;
        }

        static void Hide(Roll r)
        {
            r.Maker=null;
            r.Root.gameObject.SetActive(false);
        }

        public void Touch(string maker,Vector3 feet,Vector3 at,int material,int tool,int segments,float now)
        {
            var r=Active(maker);
            if(segments<2)
            {
                if(r!=null) Hide(r);
                return;
            }
            var eye=feet+Vector3.up*1.52f;
            var outOfWax=(eye-at).normalized;
            var side=Vector3.Cross(outOfWax,Vector3.up);
            if(side.sqrMagnitude<.02f) side=Vector3.right;
            else side.Normalize();
            var up=(outOfWax+Vector3.up*.83f).normalized;
            float size=tool<2?.093f:tool<4?.113f:.138f;
            if(segments==RollingPass.Released)
            {
                if(r!=null) Hide(r);
                int n=QualitySettings.GetQualityLevel()==0?2:4;
                for(int j=0;j<n;j++)
                {
                    var f=Take(maker,true);
                    float sign=j%2==0?1:-1;
                    f.Last=now+j*.021f;
                    f.Heat=tool>=4?1:0; f.Primed=true;
                    f.Wax=MaterialInks[material];
                    f.Origin=at+side*(sign*(.16f+.15f*j))+up*.024f;
                    f.Travel=side*(sign*(.73f+.12f*j))+up*(1.73f+.23f*j);
                    f.Outward=side*sign;
                    f.Goal=f.Fill=1;
                    f.Size=size*(1.24f-.09f*j);
                    f.Goal=sign*(.22f+.3f*j);
                    f.Root.localScale=Vector3.zero;
                }
                return;
            }
            bool fresh=r==null;
            if(fresh) r=Take(maker,false);
            if(fresh || (at-r.Origin).sqrMagnitude>2.56f)
            {
                r.Root.position=at;
                r.Travel=side;
                r.Outward=up;
                r.Root.localScale=Vector3.zero;
            }
            else
            {
                var along=Vector3.ProjectOnPlane(at-r.Origin,up);
                if(along.sqrMagnitude>.0014f)
                {
                    if(Vector3.Dot(along,r.Travel)<0) along=-along;
                    r.Travel=Vector3.Lerp(r.Travel,along.normalized,.71f).normalized;
                }
                r.Outward=Vector3.Slerp(r.Outward,up,.68f);
            }
            r.Last=now; r.Origin=at;
            r.Goal=segments/(float)RollingPass.Threshold;
            r.Primed=segments==RollingPass.Threshold;
            r.Heat=tool>=4?1:0;
            r.Wax=MaterialInks[material];
            r.Size=size;
            r.Target=at+r.Travel*size*.86f+up*.041f;
        }

        public void Animate(float now,float dt)
        {
            Visible=0;
            foreach(var r in rolls)
            {
                if(r==null || r.Maker==null) continue;
                float age=now-r.Last;
                if(age<0) continue;
                float fade;
                if(r.Toss)
                {
                    if(age>.62f) { Hide(r); continue; }
                    fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.29f,.62f,age));
                    var pos=r.Origin+r.Travel*age+Vector3.down*(4.905f*age*age);
                    var rot=Quaternion.LookRotation(Vector3.Cross(r.Outward,Vector3.up),Vector3.up);
                    r.Root.SetPositionAndRotation(pos,rot*Quaternion.Euler((27+65*r.Goal)*age,r.Goal*(34+137*age),-(440+r.Goal*105)*age));
                }
                else
                {
                    float lifetime=r.Primed?1.07f:.55f;
                    if(age>lifetime) { Hide(r); continue; }
                    float follow=1-Mathf.Exp(-dt*29);
                    r.Fill=Mathf.Lerp(r.Fill,r.Goal,follow);
                    fade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(lifetime-.29f,lifetime,age));
                    var axis=Vector3.Cross(r.Travel,r.Outward);
                    if(axis.sqrMagnitude<.01f) { Hide(r); continue; }
                    var rot=Quaternion.LookRotation(axis,r.Outward);
                    r.Root.SetPositionAndRotation(Vector3.Lerp(r.Root.position,r.Target,follow),rot);
                }
                float size=r.Size*fade*(.51f+.49f*r.Fill);
                r.Root.localScale=new Vector3(size,size,size*(1.15f+.49f*r.Fill));
                block.SetVector(Form,new Vector4(r.Fill,r.Heat,r.Primed?1:0,now));
                block.SetColor(Ink,r.Wax);
                r.Renderer.SetPropertyBlock(block);
                Visible++;
            }
        }

        void OnDestroy()
        {
            if(sheet) Destroy(sheet);
            if(skin) Destroy(skin);
        }
    }
}
