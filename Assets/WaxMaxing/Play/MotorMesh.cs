using System.Collections.Generic;
using UnityEngine;

namespace WaxMaxing.Play
{
    // One vertex-painted mesh per independently moving assembly. Hardware,
    // fasteners and enamel panels on that assembly are a single draw.
    internal sealed class MotorMesh
    {
        readonly List<Vector3> position=new List<Vector3>(4096), normal=new List<Vector3>(4096);
        readonly List<Color32> pigment=new List<Color32>(4096);
        readonly List<int> triangles=new List<int>(12000);
        static readonly Vector3[] Axis={Vector3.right,Vector3.up,Vector3.forward};
        internal static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        internal static Color32 Ink(uint rgb,byte finish=255)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,finish);
        int Vertex(Vector3 p,Vector3 n,Color32 tint)
        {
            int k=position.Count;
            position.Add(p); normal.Add(n); pigment.Add(tint);
            return k;
        }
        void Face(int a,int b,int c)
        {
            var n=Vector3.Cross(position[b]-position[a],position[c]-position[a]);
            bool flip=Vector3.Dot(n,normal[a]+normal[b]+normal[c])<0;
            triangles.Add(a); triangles.Add(flip?c:b); triangles.Add(flip?b:c);
        }
        void Grid(int i,int stride)
        {
            Face(i,i-stride,i-1); Face(i-1,i-stride,i-stride-1);
        }
        public Mesh Bake(string name)
        {
            var mesh=new Mesh {name=name};
            if(position.Count>=65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(position); mesh.SetNormals(normal); mesh.SetColors(pigment);
            mesh.SetTriangles(triangles,0); mesh.UploadMeshData(true);
            return mesh;
        }
        public void Sheet(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color32 tint,bool both=true)
        {
            var n=Vector3.Cross(b-a,d-a).normalized;
            for(int j=0;j<(both?2:1);j++)
            {
                int i=Vertex(a,n,tint);
                Vertex(b,n,tint); Vertex(c,n,tint); Vertex(d,n,tint);
                Face(i,i+1,i+2); Face(i,i+2,i+3);
                n=-n;
            }
        }

        public void Block(Vector3 p,Vector3 size,Color32 tint,float radius=0,float tilt=0,float yaw=0,float roll=0)
        { Block(p,size,tint,radius,Quaternion.Euler(tilt,yaw,roll)); }

        public void Block(Vector3 p,Vector3 size,Color32 tint,float radius,Quaternion q)
        {
            var h=size*.5f;
            float r=Mathf.Min(radius,.97f*Mathf.Min(h.x,Mathf.Min(h.y,h.z)));
            int count=r>0?4:2;
            Vector3 core=h-Vector3.one*r;
            for(int side=0;side<6;side++)
            {
                int i=side/2,j=(i+1)%3,k=(i+2)%3;
                Vector3 n=Axis[i]*((side&1)==0?1:-1);
                for(int u=0;u<count;u++)
                for(int v=0;v<count;v++)
                {
                    float x=u==0?-h[j]:u==count-1?h[j]:u==1?-core[j]:core[j];
                    float y=v==0?-h[k]:v==count-1?h[k]:v==1?-core[k]:core[k];
                    var a=n*h[i]+Axis[j]*x+Axis[k]*y;
                    var norm=n;
                    if(r>0)
                    {
                        Vector3 inner=Vector3.Max(-core,Vector3.Min(core,a));
                        norm=(a-inner).normalized; a=inner+norm*r;
                    }
                    int id=Vertex(p+q*a,q*norm,tint);
                    if(u>0 && v>0) Grid(id,count);
                }
            }
        }

        public void Bar(Vector3 a,Vector3 b,float width,float height,Color32 tint,float rounding=.015f)
        {
            var d=b-a;
            if(d.sqrMagnitude<.000001f) return;
            Vector3 up=Mathf.Abs(d.normalized.y)>.99f?Vector3.forward:Vector3.up;
            Block((a+b)*.5f,P(width,height,d.magnitude),tint,rounding,Quaternion.LookRotation(d,up));
        }
        public void Drum(Vector3 a,Vector3 b,float radius,Color32 tint,int sides=16,float end=-1,float rim=.012f)
        {
            float length=(b-a).magnitude;
            if(length<.0001f) return;
            if(end<0) end=radius;
            Vector3 ax=(b-a)/length;
            Vector3 u=Vector3.Cross(ax,Mathf.Abs(ax.y)<.94f?Vector3.up:Vector3.forward).normalized;
            Vector3 v=Vector3.Cross(ax,u);
            float bevel=Mathf.Min(rim,Mathf.Min(Mathf.Min(radius,end)*.32f,length*.28f));
            int first=Vertex(a,-ax,tint),last=Vertex(b,ax,tint);
            int steps=bevel>0?4:2;
            for(int t=0;t<=sides;t++)
            {
                float angle=t*Mathf.PI*2/sides;
                Vector3 ray=u*Mathf.Cos(angle)+v*Mathf.Sin(angle);
                for(int i=0;i<steps;i++)
                {
                    bool back=i<steps/2;
                    bool cap=i==0 || i==steps-1;
                    float h=cap?0:bevel;
                    float r=(back?radius:end)-(cap?bevel:0);
                    var center=back?a+ax*h:b-ax*h;
                    var norm=cap && steps>2?(back?-ax:ax):(ray+ax*((radius-end)/length)).normalized;
                    int id=Vertex(center+r*ray,norm,tint);
                    if(t==0) continue;
                    if(i>0) Grid(id,steps);
                    if(i==0) Face(first,id,id-steps);
                    if(i==steps-1) Face(last,id,id-steps);
                }
            }
        }

        // A helical ribbon with a rolled lip. Opposite pitch on either end
        // guides the shavings into the central pickup of the heavy mill.
        public void Helix(float start,float finish,float radius,float pitch,Color32 tint,Color32 edge)
        {
            Vector3 outside=Vector3.zero,inside=Vector3.zero;
            int samples=Mathf.CeilToInt(Mathf.Abs(finish-start)/pitch*22);
            for(int i=0;i<=samples;i++)
            {
                float x=Mathf.Lerp(start,finish,i/(float)samples);
                float a=x/pitch*Mathf.PI*2;
                var ray=P(0,Mathf.Cos(a),Mathf.Sin(a));
                var p=Vector3.right*x;
                var a1=p+ray*radius;
                var a0=p+ray*(radius*.55f);
                if(i>0)
                {
                    Sheet(inside,a0,a1,outside,tint);
                    Sheet(outside,a1,a1+Vector3.right*.045f,outside+Vector3.right*.045f,edge);
                }
                outside=a1; inside=a0;
            }
        }
    }
}
