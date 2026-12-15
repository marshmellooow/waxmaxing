using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    // A palm-sized block of the same wax used outside. It never shares the
    // world's deltas, player inventory or save path. A single height mesh is
    // enough for a top-down preview through the four soft layers.
    internal sealed class ForgeSample : MonoBehaviour
    {
        internal const int Across=21,Deep=12;
        const int Layers=4,Subdivision=4,Stride=Across*Subdivision+1,Lines=Deep*Subdivision+1;
        const float Dx=ForgeFrame.Width/Across,Dz=ForgeFrame.Length/Deep;
        readonly float[] levels=new float[Across*Deep];
        readonly Vector3[] points=new Vector3[Stride*Lines];
        Mesh surface;
        Material finish;
        Transform tool;
        Workshop site;
        WaxField block;
        BladeProfile profile;
        int previous=-1;
        float contact;
        internal int Removed {get;private set;}
        internal int Hits {get;private set;}
        internal int Missing(int x,int row)
        {
            int v=0;
            for(int i=0;i<Layers;i++) v+=255-block.GetDensity(x,i,row);
            return v;
        }
        internal static Vector3 Centre(int x,int row)=>new Vector3((x+.5f)*Dx-ForgeFrame.Width*.5f,ForgeFrame.Face,
            (row+.5f)*Dz-ForgeFrame.Length*.5f);

        internal static ForgeSample Create(Workshop site)
        {
            var tray=new GameObject("Probeschnitt im Kühlrahmen").AddComponent<ForgeSample>();
            tray.transform.SetParent(site.transform,false);
            tray.site=site;
            tray.tool=new GameObject("Klinge für die Schnittprobe").transform;
            tray.tool.SetParent(tray.transform,false);
            tray.surface=new Mesh{name="Wachsprobe"};tray.surface.MarkDynamic();
            tray.finish=new Material(Resources.Load<Shader>("SampleWax")){name="Vier Schichten Probewachs"};
            tray.gameObject.AddComponent<MeshFilter>().sharedMesh=tray.surface;
            tray.gameObject.AddComponent<MeshRenderer>().sharedMaterial=tray.finish;
            var triangles=new int[(Stride-1)*(Lines-1)*6];
            int i=0;
            for(int z=0;z<Lines;z++) for(int x=0;x<Stride;x++)
            {
                int k=z*Stride+x;
                tray.points[k]=new Vector3((x/(float)(Stride-1)-.5f)*ForgeFrame.Width,ForgeFrame.Face,
                    (z/(float)(Lines-1)-.5f)*ForgeFrame.Length);
                if(z==Lines-1 || x==Stride-1) continue;
                triangles[i++]=k;triangles[i++]=k+Stride;triangles[i++]=k+1;
                triangles[i++]=k+1;triangles[i++]=k+Stride;triangles[i++]=k+Stride+1;
            }
            tray.surface.vertices=tray.points;tray.surface.triangles=triangles;
            return tray;
        }

        internal void Place(Transform bed,BladeProfile next)
        {
            profile=next;
            transform.SetPositionAndRotation(bed.position,bed.rotation);
            ForgeTool.Apply(site,tool,next,false);
            gameObject.SetActive(true);
            Fresh();
        }
        internal void Fresh()
        {
            block=new WaxField(Across,Layers,Deep);
            Hits=Removed=0;
            Lift();
            Reshape();
        }
        internal void Lift()
        {
            previous=-1;contact=0;tracking=false;
            tool.gameObject.SetActive(false);
            finish.SetVector("_Edge",new Vector4(-2,-2,0,0));
        }

        internal bool Drag(Vector3 p,bool pressing,float dt,int budget,bool calm)
        {
            int x=Mathf.Clamp(Mathf.FloorToInt(p.x/Dx+Across*.5f),3,Across-4);
            int z=Mathf.Clamp(Mathf.FloorToInt(p.z/Dz+Deep*.5f),1,Deep-3);
            int index=z*Across+x;
            Vector3 at=Centre(x,z);
            if(!tool.gameObject.activeSelf) tool.gameObject.SetActive(true);
            bool cut=false;
            contact-=dt;
            // Do not skip the space between two input events. Moving faster
            // distributes the same cutting stroke over a longer path.
            if(pressing && (previous<0 || contact<=0))
            {
                int startX=previous<0?x:previous%Across,startZ=previous<0?z:previous/Across;
                int steps=Mathf.Max(1,Mathf.Max(Mathf.Abs(x-startX),Mathf.Abs(z-startZ)));
                for(int i=1;i<=steps;i++)
                {
                    int cx=Mathf.RoundToInt(Mathf.Lerp(startX,x,i/(float)steps));
                    int cz=Mathf.RoundToInt(Mathf.Lerp(startZ,z,i/(float)steps));
                    var r=block.Cut((cx+.5f)*WaxField.Cell,1.56f,(cz+.5f)*WaxField.Cell,0,-1,0,
                        0,budget*i/steps-budget*(i-1)/steps,blade:profile);
                    if(r.MilliWu<=0) continue;
                    Removed+=r.MilliWu;
                    cut=true;
                }
                if(cut) {Hits++;Reshape();}
                contact=previous<0?.125f:Mathf.Max(.001f,contact+.125f);
                previous=index;
            }
            if(!pressing) previous=-1;
            if(!calm)
            {
                float t=1-Mathf.Exp(-dt*38);
                at=Vector3.Lerp(last,at,tracking?t:1);
            }
            tracking=true;last=at;
            finish.SetVector("_Edge",new Vector4(at.x,at.z,pressing?1:0,1));
            ForgeTool.OnSample(tool,at+new Vector3(0,pressing?.002f:.018f,Dz*.5f),Dx,Dz);
            return cut;
        }
        Vector3 last;
        bool tracking;

        void Reshape()
        {
            for(int z=0;z<Deep;z++) for(int x=0;x<Across;x++)
                levels[z*Across+x]=.048f*(1-Mathf.Exp(-Missing(x,z)*.0057f));
            for(int z=0;z<Lines;z++) for(int x=0;x<Stride;x++)
            {
                float u=Mathf.Clamp(x/(float)Subdivision-.5f,0,Across-1);
                float v=Mathf.Clamp(z/(float)Subdivision-.5f,0,Deep-1);
                int a=(int)u+(int)v*Across;
                int b=(int)u==Across-1?a:a+1;
                int dz=(int)v==Deep-1?0:Across;
                float col=Mathf.SmoothStep(0,1,u-(int)u);
                float row=Mathf.SmoothStep(0,1,v-(int)v);
                float drop=Mathf.Lerp(Mathf.Lerp(levels[a],levels[b],col),Mathf.Lerp(levels[a+dz],levels[b+dz],col),row);
                points[z*Stride+x].y=ForgeFrame.Face-drop;
            }
            surface.vertices=points;
            surface.RecalculateNormals();
            surface.RecalculateBounds();
        }
        void OnDestroy()
        {
            if(finish) Destroy(finish);
            if(surface) Destroy(surface);
        }
    }
}
