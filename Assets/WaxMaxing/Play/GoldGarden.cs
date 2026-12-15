using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    // Geometry is shared by the 72 harvestable blooms. The flower is decorative: only
    // the host's confirmed cut in the ground beneath it can break a seal.
    public sealed partial class GoldGarden : MonoBehaviour
    {
        const int Count=Economy.GroveCount*Economy.BlossomsPerGrove;
        readonly Transform[] roots=new Transform[Count];
        readonly Mesh[] flowers=new Mesh[3];
        readonly float[] scales=new float[Count];
        readonly float[] opening=new float[Count];
        Material amber;
        readonly Mesh[] petals=new Mesh[4],ribbons=new Mesh[4];
        static readonly Color32[] rootInk={new Color32(214,104,17,68),new Color32(207,53,21,76),
            new Color32(16,123,128,45),new Color32(103,43,142,58)};
        static readonly Color32[] edgeInk={new Color32(255,244,154,219),new Color32(255,173,85,184),
            new Color32(148,255,215,146),new Color32(238,172,255,182)};
        Transform collector;
        readonly bool[] collectedHere=new bool[Count];
        readonly List<Vector3> vertices=new List<Vector3>();
        readonly List<Color32> colors=new List<Color32>();
        readonly List<int> indices=new List<int>();
        readonly Flight[] flights=new Flight[88];
        readonly Transform[] spirals=new Transform[Economy.MaxPlayers];
        readonly List<MailParcel> deliveries=new List<MailParcel>();
        public void SendPackage(Vector3 from,Vector3 to)
        {
            deliveries.Add(new MailParcel(transform,from,to));
        }
        int cursor;
        uint seed;

        sealed class Flight
        {
            public Transform Transform;
            public MeshFilter Filter;
            public Vector3 Origin,Velocity,Spin,Size,Axis,Goal;
            public float Start,Duration;
            public bool Active,Pull;
        }
        float Dice()
        {
            seed=unchecked(seed*1664525u+1013904223u);
            return (seed>>8)/16777216f;
        }
        void Face(Vector3 a,Vector3 b,Vector3 c,Color32 ac,Color32 bc,Color32 cc)
        {
            int k=vertices.Count;
            vertices.Add(a); vertices.Add(b); vertices.Add(c);
            colors.Add(ac); colors.Add(bc); colors.Add(cc);
            indices.Add(k); indices.Add(k+1); indices.Add(k+2);
        }
        static Vector3 Axis(float a) { return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)); }
        Mesh Bake(string label)
        {
            var mesh=new Mesh {name=label};
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            vertices.Clear(); colors.Clear(); indices.Clear();
            return mesh;
        }
        // Fold a ribbon along a central ridge, then flare the lips at the outer edge.
        void Leaf(float angle,float length,float height,float width,float rise,Color32 low,Color32 high)
        {
            var dir=Axis(angle); var side=Axis(angle+Mathf.PI*.5f);
            var priorL=Vector3.zero; var priorR=Vector3.zero; var priorM=Vector3.zero;
            Color32 previous=low;
            for(int k=0;k<=5;k++)
            {
                float t=k*.2f,f=Mathf.Sin(Mathf.PI*t);
                float y=rise+height*(t*.68f+t*t*.32f)+length*.12f*f;
                var p=dir*(.023f+length*(1.15f*t-.15f*t*t))+side*(t*t*length*.19f)+Vector3.up*y;
                var wide=side*(width*(.12f+.88f*f));
                var m=p+Vector3.up*(width*.38f*f);
                var l=p-wide+Vector3.up*(t*width*.11f);
                var r=p+wide-Vector3.up*(t*width*.09f);
                Color32 shade=Color32.Lerp(low,high,t*t*.59f+t*.41f);
                Color32 ridge=Color32.Lerp(shade,high,.37f);
                if(k>0)
                {
                    Face(priorL,priorM,l,previous,previous,shade);
                    Face(l,priorM,m,shade,previous,ridge);
                    Face(priorM,priorR,m,previous,previous,ridge);
                    Face(m,priorR,r,ridge,previous,shade);
                }
                priorM=m; priorL=l; priorR=r; previous=shade;
            }
        }
        void Prism(Vector3 bottom,Vector3 tip,float radius,Color32 root,Color32 light,int corners)
        {
            var axis=(tip-bottom).normalized;
            var across=Vector3.Cross(axis,Vector3.forward).normalized;
            var side=Vector3.Cross(across,axis);
            for(int k=0;k<corners;k++)
            {
                float a=k*2*Mathf.PI/corners,b=(k+1)*2*Mathf.PI/corners;
                var u=(across*Mathf.Cos(a)+side*Mathf.Sin(a))*radius;
                var v=(across*Mathf.Cos(b)+side*Mathf.Sin(b))*radius;
                var c=Vector3.Lerp(bottom,tip,.71f);
                var m=c+u; var n=c+v;
                var amberTip=Color32.Lerp(root,light,.67f);
                Face(bottom+u*.58f,m,n,root,amberTip,amberTip);
                Face(bottom+u*.58f,n,bottom+v*.58f,root,amberTip,root);
                Face(m,tip,n,amberTip,light,amberTip);
            }
        }
        Mesh Blossom(int variant)
        {
            var dark=new Color32(35,81,73,0);
            var jade=new Color32(90,202,162,20);
            var red=new Color32(178,51,13,16);
            var top=new Color32(255,230,102,241);
            var core=new Color32(255,184,33,210);
            var cream=new Color32(255,252,205,255);
            Prism(Vector3.down*.14f,Vector3.up*.116f,.098f,dark,jade,7);
            for(int i=0;i<8;i++)
                Leaf(i*Mathf.PI/4,.195f+.072f*Dice(),.055f+.028f*Dice(),.062f,.005f,dark,jade);
            for(int i=0;i<7;i++)
                Leaf(.33f+i*2*Mathf.PI/7,.129f+.049f*Dice(),.115f+.036f*Dice(),.069f,.034f,red,top);
            for(int i=0;i<5;i++)
            {
                var a=.10f+i*2*Mathf.PI/5;
                Leaf(a,.081f+.024f*Dice(),.147f+.033f*Dice(),.057f,.055f,new Color32(244,111,12,100),cream);
                Prism(Vector3.up*.071f,Vector3.up*(.19f+.031f*Dice())+Axis(a)*.067f,.026f,red,core,5);
            }
            Prism(Vector3.up*.12f,Vector3.up*(.324f+.043f*variant)+Axis(variant+1)*.025f,.057f,red,cream,6);
            return Bake("Bernsteinblüte · Form "+(variant+1));
        }
        Transform Make(string label,Mesh mesh,bool shadow)
        {
            var go=new GameObject(label);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=go.AddComponent<MeshRenderer>(); r.sharedMaterial=amber;
            if(!shadow) r.shadowCastingMode=ShadowCastingMode.Off;
            return go.transform;
        }
        // A real curled ribbon with a beveled crest catches highlights mid-spin.
        Mesh Peel(int type)
        {
            var a=Vector3.zero; var b=a; var c=a;
            var low=rootInk[type]; var high=edgeInk[type]; var prior=low;
            for(int j=0;j<=16;j++)
            {
                float t=j/16f,theta=t*7.7f-.9f;
                var axis=new Vector3(Mathf.Cos(theta),Mathf.Sin(theta),0);
                var pivot=axis*(.41f-.29f*t)+Vector3.forward*((t-.5f)*.38f);
                var across=Vector3.forward*(.175f-.06f*t)*(.44f+.56f*Mathf.Sin(t*Mathf.PI));
                var l=pivot-across;var m=pivot+axis*.029f;var r=pivot+across;
                var tint=Color32.Lerp(low,high,.42f+.39f*t);
                if(j>0)
                {
                    Face(a,b,l,prior,high,tint); Face(l,b,m,tint,high,high);
                    Face(b,c,r,high,prior,tint); Face(r,m,b,tint,high,high);
                }
                a=l;b=m;c=r;prior=tint;
            }
            return Bake("Gerolltes Wachsband "+type);
        }
        public void Plant(Vector3[] ground,byte[] picked,int key,Transform player)
        {
            collector=player;
            seed=unchecked((uint)key);
            amber=new Material(Resources.Load<Shader>("BloomWax")) { name="Gepresster Blütenbernstein" };
            for(int i=0;i<3;i++) flowers[i]=Blossom(i);
            for(int type=0;type<4;type++)
            {
                Prism(Vector3.down*.39f,new Vector3(.105f,.58f,.012f),.31f,rootInk[type],edgeInk[type],6);
                petals[type]=Bake("Flugspan "+type);
                ribbons[type]=Peel(type);
            }
            for(int i=0;i<Count;i++)
            {
                if((picked[i/3]&(1<<(i%3)))!=0) continue;
                roots[i]=Make("Wachsblüte "+(i+1),flowers[i%3],true);
                scales[i]=.82f+.36f*Dice();
                roots[i].localRotation=Quaternion.Euler(0,Dice()*360,0);
                roots[i].localScale=Vector3.one*scales[i];
                opening[i]=-1;
                Place(i,ground[i]);
            }
        }
        public void Place(int index,Vector3 p)
        {
            if(roots[index]) roots[index].position=p+Vector3.up*.009f;
        }
        public void Harvest(int index,bool steady)
        {
            if(!roots[index]) return;
            if(steady) { roots[index].gameObject.SetActive(false); return; }
            collectedHere[index]=collector && (collector.position-roots[index].position).sqrMagnitude<15;
            opening[index]=Time.time+.055f*(index%3);
        }
        void Scatter(Vector3 p,Vector3 velocity,float size,float delay,int material,bool curl=false,bool pull=false)
        {
            int index=cursor++%flights.Length;
            var f=flights[index];
            if(f==null)
            {
                f=flights[index]=new Flight { Transform=Make("Bernsteinsplitter",petals[0],false) };
                f.Filter=f.Transform.GetComponent<MeshFilter>();
            }
            f.Transform.gameObject.SetActive(false);
            f.Filter.sharedMesh=curl?ribbons[material]:petals[material];
            f.Pull=pull && collector;
            if(f.Pull) f.Goal=collector.position+Vector3.up*.89f+collector.forward*.51f+collector.right*.23f;
            f.Active=true; f.Origin=p; f.Velocity=velocity;
            f.Duration=.48f+Dice()*.26f; f.Start=Time.time+delay;
            f.Axis=Axis(Dice()*Mathf.PI*2); f.Spin=new Vector3(200+Dice()*400,220*Dice(),240+Dice()*380);
            f.Size=curl?new Vector3(1.32f,1.18f,.89f)*size:new Vector3(.6f+Dice()*.6f,1.3f+Dice(),.45f+Dice()*.28f)*size;
        }
        internal void Collect(Vector3 at,int material,int tool,int amount,bool rush)
        {
            if(!collector || (collector.position-at).sqrMagnitude>36 || material<0 || material>3) return;
            var pull=Vector3.ProjectOnPlane(collector.position-at,Vector3.up).normalized;
            var side=Vector3.Cross(Vector3.up,pull);
            int n=QualitySettings.GetQualityLevel()==0?1:rush?4:tool>=2?2:1;
            float size=Mathf.Lerp(.035f,.077f,Mathf.Clamp01(amount/1350f))*(rush?1.32f:1);
            for(int k=0;k<n;k++)
            {
                float spread=(Dice()-.5f)*2;
                var axis=side*spread*.64f+pull*(.28f+Dice()*.45f);
                var p=at+Vector3.up*.067f+side*(spread*(tool==5?.31f:.121f));
                Scatter(p,Vector3.up*(1.38f+Dice()*.62f)+axis,size*(.78f+Dice()*.57f),
                    k*.017f,rush && k%2==0?0:material,rush && k%2==0,true);
            }
        }

        internal void Skid(Vector3 at,Vector3 forward,float speed)
        {
            var side=Vector3.Cross(Vector3.up,forward);
            for(int i=0;i<5;i++)
            {
                var axis=side*(i%2==0?1:-1);
                var p=at+Vector3.up*.034f+axis*.17f-forward*.19f;
                var velocity=axis*(.4f+Dice()*.89f)+Vector3.up*(.6f+Dice()*1.14f)-forward*speed*.21f;
                Scatter(p,velocity,.027f+.025f*Dice(),.01f*i,i%2==0?2:0);
            }
        }

        public void RingBurst(Vector3 at)
        {
            int n=QualitySettings.GetQualityLevel()==0?9:22;
            for(int i=0;i<n;i++)
            {
                var axis=Axis(i*2*Mathf.PI/n);
                Scatter(at+axis*.82f+Vector3.up*.085f,-axis*.87f+Vector3.up*(1.73f+Dice()*1.34f),.048f+Dice()*.036f,i*.004f,2);
            }
        }
        public void Celebrate(Vector3 stage,int count)
        {
            // Reuse the harvest pool. The two fans of coloured wax arc in
            // front of the velvet and behind the workers' faces.
            int n=QualitySettings.GetQualityLevel()==0?22:64;
            for(int i=0;i<n;i++)
            {
                float side=(i%2==0?1:-1);
                float x=side*(count*.5f+.18f);
                var p=stage+new Vector3(x,.32f,-.27f);
                var v=new Vector3(-side*(.35f+Dice()*3.5f),5.24f+Dice()*2.58f,-.2f+Dice()*.49f);
                Scatter(p,v,.036f+.037f*Dice(),Dice()*1.14f,i%4,i%5==1);
                flights[(cursor-1)%flights.Length].Duration=v.y*.21f;
            }
        }
        internal void Curl(int index,Vector3 centre,Vector3 normal,float age,float life,bool steady)
        {
            if(!spirals[index])
            {
                var mount=new GameObject("Goldspan").transform;
                mount.SetParent(transform,false);
                var peel=Make("Span",ribbons[0],false);
                peel.SetParent(mount,false); peel.localScale=Vector3.one*.575f;
                peel.localRotation=Quaternion.Euler(-72,10,26);
                for(int i=0;i<5;i++)
                {
                    var diamond=Make("Lichtpunkt",petals[i%2==0?0:2],false);
                    diamond.SetParent(mount,false);
                    diamond.localPosition=Axis(i*2*Mathf.PI/5)*.205f-Vector3.up*.079f;
                    diamond.localScale=new Vector3(.073f,.108f,.073f);
                }
                spirals[index]=mount;
            }
            var root=spirals[index];
            if(!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            float scale=steady?1:Mathf.Min(Mathf.SmoothStep(0,1,age/.21f),Mathf.SmoothStep(0,1,life/.36f));
            root.localScale=Vector3.one*scale;
            root.SetPositionAndRotation(centre+normal*(.154f+(steady?0:Mathf.Sin(age*6.28f)*.024f)),
                Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(0,steady?25:age*124,0));
        }
        internal void HideCurl(int slot,bool caught,bool steady)
        {
            if(!spirals[slot]) return;
            var root=spirals[slot];
            if(caught && !steady)
                for(int i=0;i<11;i++) Scatter(root.position,Axis(i*2.39f)*.93f+Vector3.up*(1+Dice()),.067f,i*.008f,i%2==0?2:0,false,true);
            root.gameObject.SetActive(false);
        }
        public void Fan(Vector3 at,int material,bool steady,Vector3 feet)
        {
            var pull=Vector3.ProjectOnPlane(feet-at,Vector3.up).normalized;
            if(pull.sqrMagnitude<.1f) pull=Vector3.back;
            var side=Vector3.Cross(pull,Vector3.up);
            int steps=steady?5:QualitySettings.GetQualityLevel()==0?11:21;
            for(int i=0;i<steps;i++)
            {
                float t=(float)i/(steps-1),x=2*t-1;
                var p=at+side*(x*.89f)+pull*(x*x*.31f)+Vector3.up*.056f;
                var v=pull*(.46f+.5f*Dice())+side*(x*.65f)+Vector3.up*(1.33f+Dice()*1.23f);
                bool curl=!steady && i%3==1;
                Scatter(p,steady?v*.48f:v,curl?.139f+.119f*Dice():.053f+.061f*Dice(),steady?0:t*.13f,material,curl);
            }
        }
        void Update()
        {
            float now=Time.time;
            AnimatePlates(Time.deltaTime);
            foreach(var flight in suns) UpdateBurst(flight,Time.deltaTime);
            for(int i=deliveries.Count-1;i>=0;i--)
                if(!deliveries[i].Step()) deliveries.RemoveAt(i);
            for(int i=0;i<Count;i++)
            {
                if(!roots[i] || opening[i]<0 || now<opening[i]) continue;
                float t=(now-opening[i])/.235f;
                if(t>=1)
                {
                    var p=roots[i].position+Vector3.up*.22f;
                    opening[i]=-1;
                    roots[i].gameObject.SetActive(false);
                    for(int j=0;j<8;j++)
                        Scatter(p,Axis(j*Mathf.PI/4)*(.41f+Dice()*.84f)+Vector3.up*(1.05f+1.6f*Dice()),.056f+.041f*Dice(),0,0,false,collectedHere[i] && j%2==0);
                    continue;
                }
                roots[i].localScale=Vector3.one*(scales[i]*(1+.32f*Mathf.Sin(t*Mathf.PI))*(1-t*t*t));
                roots[i].Rotate(Vector3.up,320*Time.deltaTime);
            }
            foreach(var f in flights)
            {
                if(f==null || !f.Active) continue;
                float age=now-f.Start;
                if(age<0) continue;
                if(age>f.Duration)
                {
                    f.Transform.gameObject.SetActive(false); f.Active=false; continue;
                }
                if(!f.Transform.gameObject.activeSelf) f.Transform.gameObject.SetActive(true);
                float t=age/f.Duration;
                var p=f.Origin+f.Velocity*age+Vector3.down*(4.905f*age*age)+f.Axis*(t*t*.075f);
                if(f.Pull)
                {
                    if(collector)
                    {
                        var target=collector.position+Vector3.up*.89f+collector.forward*.51f+collector.right*.23f;
                        f.Goal=Vector3.Lerp(f.Goal,target,1-Mathf.Exp(-16*Time.deltaTime));
                    }
                    float arc=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.21f,1,t));
                    p=Vector3.Lerp(p,f.Goal,arc)+Vector3.up*(.345f*Mathf.Sin(arc*Mathf.PI));
                }
                f.Transform.SetPositionAndRotation(p,Quaternion.Euler(f.Spin*age));
                f.Transform.localScale=f.Size*(1-Mathf.SmoothStep(0,1,(t-.52f)/.48f));
            }
        }
        void OnDestroy()
        {
            ReleasePlates();
            ReleaseBursts();
            if(amber) Destroy(amber);
            foreach(var mesh in petals) if(mesh) Destroy(mesh);
            foreach(var mesh in ribbons) if(mesh) Destroy(mesh);
            foreach(var mesh in flowers) if(mesh) Destroy(mesh);
        }
    }
}
