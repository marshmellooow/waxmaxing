using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    // The wax bed and the finished blade use the same boundary. Shared edges stay open between cuts.
    internal static class ForgeSection
    {
        // A junction is rounded on the side occupied by a lone cell. With two
        // diagonal cells we round both positive corners so their channels never meet.
        // The inverse mesh fills exactly the circular cut-offs in the negative.
        static readonly Vector2Int[] Step={Vector2Int.left,Vector2Int.up,Vector2Int.right,Vector2Int.down};
        static readonly Vector3[] In={Vector3.right,Vector3.back,Vector3.left,Vector3.forward};

        internal static Mesh Make(BladeProfile profile,bool invert,float width,float length,float bottom,float top)
        {
            const int cols=BladeProfile.Columns,rows=BladeProfile.Rows,arcs=6;
            float dx=width/cols,dz=length/rows;
            float unit=Mathf.Min(dx,dz),radius=.278f*unit;
            float rim=Mathf.Min((top-bottom)*.27f,unit*.053f);
            var vertices=new List<Vector3>(1152);
            var cap=new List<int>(576);
            var chamfer=new List<int>(768);
            var sides=new List<int>(1080);
            bool Inside(int x,int y)=>(uint)x<cols && (uint)y<rows;
            bool Solid(int x,int y)=>Inside(x,y) && profile.Has(x,y)!=invert;
            bool Round(int x,int y,int k)
            {
                if(!Inside(x,y)) return false;
                var a=Step[(k+3)%4]; var b=Step[k];
                bool self=Solid(x,y);
                if(Solid(x+a.x,y+a.y)==self || Solid(x+b.x,y+b.y)==self) return false;
                return self!=invert || self!=Solid(x+a.x+b.x,y+a.y+b.y);
            }
            void Tri(List<int> list,Vector3 a,Vector3 b,Vector3 c)
            {
                int i=vertices.Count;
                vertices.Add(a); vertices.Add(b); vertices.Add(c);
                list.Add(i); list.Add(i+1); list.Add(i+2);
            }
            void Quad(List<int> list,Vector3 p,Vector3 q,Vector3 r,Vector3 s)
            {
                int i=vertices.Count;
                vertices.Add(p); vertices.Add(q); vertices.Add(r); vertices.Add(s);
                list.Add(i); list.Add(i+1); list.Add(i+2);
                list.Add(i); list.Add(i+2); list.Add(i+3);
            }
            Vector3 Base(Vector3 p)=>new Vector3(p.x,bottom,p.z);
            void Skin(Vector3 origin,Vector3 a,Vector3 b)
            {
                Tri(cap,origin,a,b);
                Tri(sides,Base(origin),Base(b),Base(a));
            }
            void Edge(Vector3 a,Vector3 b,Vector3 inwardA,Vector3 inwardB)
            {
                var ca=a-(inwardA+Vector3.up)*rim;
                var cb=b-(inwardB+Vector3.up)*rim;
                Quad(chamfer,ca,cb,b,a);
                Quad(sides,Base(ca),Base(cb),cb,ca);
            }
            var corners=new Vector3[4];
            for(int y=0;y<rows;y++)
            for(int x=0;x<cols;x++)
            {
                var a=new Vector3(x*dx-width*.5f,top,y*dz-length*.5f);
                corners[0]=a;corners[1]=a+Vector3.forward*dz;
                corners[2]=corners[1]+Vector3.right*dx;corners[3]=a+Vector3.right*dx;
                var centre=(a+corners[2])*.5f;
                bool solid=Solid(x,y);
                for(int k=0;k<4;k++)
                {
                    int next=(k+1)%4,prev=(k+3)%4;
                    var p=corners[k];var q=corners[next];
                    bool round=Round(x,y,k);
                    if(round)
                    {
                        var u=In[k]; var v=In[prev];
                        var hub=p+(u+v)*radius;
                        var radial=v;
                        var from=p+u*radius;
                        for(int j=1;j<=arcs;j++)
                        {
                            float t=j*(Mathf.PI*.5f/arcs);
                            var normal=u*Mathf.Sin(t)+v*Mathf.Cos(t);
                            var to=hub-normal*radius;
                            if(solid) { Skin(centre,from,to); Edge(from,to,radial,normal); }
                            else { Skin(p,to,from); Edge(to,from,-normal,-radial); }
                            radial=normal;from=to;
                        }
                    }
                    if(!solid) continue;
                    var along=In[prev]*radius;
                    bool cutEnd=Round(x,y,next);
                    Skin(centre,round?p+along:p,cutEnd?q-along:q);
                    var other=Step[k];
                    int ox=x+other.x,oy=y+other.y;
                    if(Solid(ox,oy)) continue;
                    if(round || Round(ox,oy,prev)) p+=along;
                    if(cutEnd || Round(ox,oy,(k+2)%4)) q-=along;
                    Edge(p,q,In[k],In[k]);
                }
            }
            var mesh=new Mesh{name=invert?"Negativ der Schneide":"Persönliche Schneide"};
            mesh.SetVertices(vertices);mesh.subMeshCount=3;
            mesh.SetTriangles(cap,0);mesh.SetTriangles(chamfer,1);mesh.SetTriangles(sides,2);
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        internal static MeshFilter Surface(string name,Transform parent,Workshop site,Color face,Color bevel,Color wall)
        {
            var part=new GameObject(name);part.transform.SetParent(parent,false);
            var filter=part.AddComponent<MeshFilter>();var renderer=part.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=new[]{site.Paint(face),site.Paint(bevel),site.Paint(wall)};
            return filter;
        }
        internal static void Replace(MeshFilter filter,Mesh mesh)
        {
            var old=filter.sharedMesh;filter.sharedMesh=mesh;
            if(old) Object.Destroy(old);
        }
    }

    internal sealed class ForgeTool : MonoBehaviour
    {

        internal static readonly Color Steel=new Color32(129,170,182,255),Edge=new Color32(226,236,223,255),Shadow=new Color32(58,92,103,255);
        Transform harness;
        MeshFilter blade;
        const float BladeWidth=.262f,BladeLength=.167f;
        // Cancel the tilt of the mounted blade to rest the actual cutting face
        // level on the trial slab. Centre it by its footprint, not its handle.
        internal static void OnSample(Transform tool,Vector3 centre,float dx,float dz)
        {
            float s=dz*BladeProfile.Rows/BladeLength;
            tool.localScale=new Vector3(dx*BladeProfile.Columns/BladeWidth,s,s);
            tool.localRotation=Quaternion.Euler(29,0,0);
            tool.localPosition=centre-tool.localRotation*(Vector3.forward*.204f*s)
                -Vector3.forward*((.006f+BladeLength*.5f)*s);
        }
        int bits;

        internal static void Apply(Workshop site,Transform tool,BladeProfile profile,bool remote)
        {
            if(!tool) return;
            var state=tool.GetComponent<ForgeTool>();
            if(!state && profile.IsEmpty) return;
            if(!state)
            {
                state=tool.gameObject.AddComponent<ForgeTool>();
                state.Build(site,remote);
            }
            if(state.bits==profile.Bits) return;
            state.bits=profile.Bits;
            var original=tool.Find("Modell");if(original) original.gameObject.SetActive(profile.IsEmpty);
            state.harness.gameObject.SetActive(!profile.IsEmpty);
            if(profile.IsEmpty) return;
            var face=ForgeSection.Make(profile,false,BladeWidth,BladeLength,0,.012f);
            ForgeSection.Replace(state.blade,ForgeHardware.MountEdge(face,profile,BladeWidth,BladeLength));
        }

        void Build(Workshop site,bool remote)
        {
            harness=new GameObject("Persönlicher Klingenguss").transform;harness.SetParent(transform,false);
            harness.gameObject.AddComponent<MeshFilter>().sharedMesh=site.Handle;
            var grip=harness.gameObject.AddComponent<MeshRenderer>();grip.sharedMaterial=site.ToolFinish;
            var head=new GameObject("Geschliffene Schneide").transform;head.SetParent(harness,false);
            head.localRotation=Quaternion.Euler(-29,0,0);
            head.localPosition=new Vector3(0,0,.204f)+head.localRotation*(Vector3.forward*(.006f+BladeLength/2));
            blade=head.gameObject.AddComponent<MeshFilter>();
            var edge=head.gameObject.AddComponent<MeshRenderer>();edge.sharedMaterial=site.ToolFinish;
            if(!remote) edge.shadowCastingMode=grip.shadowCastingMode=ShadowCastingMode.Off;
        }
        void OnDestroy() {if(blade && blade.sharedMesh) Destroy(blade.sharedMesh);}
    }
}
