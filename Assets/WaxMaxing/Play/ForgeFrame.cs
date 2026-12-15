using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    internal sealed class ForgeFrame : MonoBehaviour
    {
        internal const float Width=.85f,Length=.48f,Face=.079f;
        static readonly Color Enamel=new Color32(37,99,101,255),Seam=new Color32(40,52,54,255),
            Brass=new Color32(194,134,66,255),Bolt=new Color32(238,192,126,255),
            Wax=new Color32(235,168,76,255),WaxEdge=new Color32(251,204,115,255),WaxWall=new Color32(161,82,41,255),
            Floor=new Color32(128,61,36,255),Hot=new Color32(255,167,61,255);
        MeshFilter wax,metal;
        Transform stylus,cup,slider,boom;
        PourStream stream;
        Material softWax,casting;
        Texture2D heights;
        readonly Color32[] volumes=new Color32[MouldFill.Size];
        bool released;
        Vector3 carriage;
        internal bool Flowing=>stream && stream.Flowing;
        internal void StopStream() {if(stream) stream.Stop();}
        internal int Profile=>current;
        readonly Transform[] shavings=new Transform[3];
        LiftPins ejectors;
        Vector3 lastMark;
        float shavedAt=-100;
        Vector3 lip,target;
        int current=-1;
        bool press;

        Transform Box(Workshop site,string name,Vector3 where,Vector3 size,Color color,Transform under=null)
        {return site.Part(name,PrimitiveType.Cube,where,size,color,under?under:transform).transform;}
        internal static ForgeFrame Create(Workshop site,Vector3 position,Quaternion rotation,bool kiln)
        {
            var f=new GameObject(kiln?"Klingenguss am Ofen":"Kühlrahmen im Wachsbett").AddComponent<ForgeFrame>();
            f.transform.SetParent(site.transform,false);f.transform.SetPositionAndRotation(position,rotation);
            f.press=kiln;f.Build(site);f.SetProfile(default);return f;
        }

        void Build(Workshop site)
        {

            Box(site,"Boden des Formkastens",new Vector3(0,0,0),new Vector3(.97f,.026f,.60f),Seam);
            var floor=Box(site,"Schabsohle",new Vector3(0,.021f,0),new Vector3(Width,.015f,Length),Floor);
            wax=ForgeSection.Surface("Gekühlte Wachsplatte",transform,site,Wax,WaxEdge,WaxWall);
            softWax=new Material(Resources.Load<Shader>("CarvingWax")){name="Gussbett aus Bienenwachs"};
            var plate=wax.GetComponent<MeshRenderer>();
            var finish=plate.sharedMaterials; finish[0]=softWax; plate.sharedMaterials=finish;
            var bed=floor.GetComponent<MeshRenderer>();
            bed.sharedMaterial=softWax;
            var recess=new MaterialPropertyBlock();
            recess.SetFloat("_Tray",1);
            bed.SetPropertyBlock(recess);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*(Width/2+.028f),z=side*(Length/2+.026f);
                Box(site,"Kühlleiste",new Vector3(x,.049f,0),new Vector3(.055f,.087f,.594f),Enamel);
                Box(site,"Stirnleiste",new Vector3(0,.047f,z),new Vector3(Width,.081f,.052f),Enamel);
                Box(site,"Kupferleitung",new Vector3(x,.098f,0),new Vector3(.021f,.014f,.544f),Brass);
                for(int end=-1;end<=1;end+=2)
                {
                    var at=new Vector3(x,.094f,end*.260f);
                    site.Part("Sechskantkopf",PrimitiveType.Cylinder,at,new Vector3(.035f,.007f,.035f),Bolt,transform);
                }
            }
            for(int i=0;i<=BladeProfile.Columns;i++)
                Box(site,"Teilstrich",new Vector3((i/(float)BladeProfile.Columns-.5f)*Width,.090f,-.272f),
                    new Vector3(.005f,.003f,i==0||i==BladeProfile.Columns?.03f:.020f),Bolt);
            // The grip side is visibly marked on both the field impression and the mould at the stove.
            Box(site,"Messingfassung",new Vector3(0,.068f,-.291f),new Vector3(.13f,.046f,.046f),Brass);
            if(press) BuildPress(site);
            BuildStylus(site);
            Guide(-20,0,false,false,!press);
            if(press) StowStylus();
        }

        void BuildStylus(Workshop site)
        {
            stylus=new GameObject("Reißnadel").transform;stylus.SetParent(transform,false);
            site.Turned("Reißspitze",stylus,Vector3.zero,ForgeTool.Steel,10,0,0,.008f,.030f,.009f,.09f,.012f,.10f);
            site.Turned("Nadelheft",stylus,new Vector3(0,.088f,0),Enamel,12,
                .012f,0,.021f,.017f,.024f,.064f,.018f,.135f,.012f,.145f,0,.145f);
            for(int i=0;i<3;i++)
                site.Turned("Ring am Nadelheft",stylus,new Vector3(0,.104f+i*.009f,0),Bolt,12,
                    .021f,0,.024f,.002f,.022f,.004f);
            stylus.localRotation=Quaternion.Euler(11,0,-55);
            for(int i=0;i<shavings.Length;i++)
            {
                shavings[i]=new GameObject("Span vom Reißschnitt").transform;shavings[i].SetParent(transform,false);
                var strip=Box(site,"Lockenspan",new Vector3(0,.004f,0),new Vector3(.008f,.004f,.023f),WaxEdge,shavings[i]);
                strip.localRotation=Quaternion.Euler(25,0,0);
                strip=Box(site,"Gerolltes Ende",new Vector3(0,.013f,.012f),new Vector3(.008f,.004f,.017f),Wax,shavings[i]);
                strip.localRotation=Quaternion.Euler(-58,0,0);shavings[i].gameObject.SetActive(false);
            }
            RestStylus();
        }

        void BuildPress(Workshop site)
        {
            ejectors=new LiftPins(site,transform);
            Box(site,"Gussplatte",new Vector3(0,-.042f,.012f),new Vector3(1.06f,.069f,.72f),Brass);
            Box(site,"Emaillierter Pressentisch",new Vector3(0,-.11f,.02f),new Vector3(1.01f,.12f,.64f),Enamel);
            site.Tablet(WaxLabel.Giesserei,new Vector3(0,-.176f,-.349f),.791f,.213f,.051f,false,transform);
            for(int s=-1;s<=1;s+=2)
            {
                Box(site,"Stützfuß",new Vector3(s*.37f,-.43f,.04f),new Vector3(.077f,.65f,.47f),Enamel);
                Box(site,"Fußplatte",new Vector3(s*.37f,-.758f,.04f),new Vector3(.19f,.043f,.56f),Seam);
                Box(site,"Kranwange",new Vector3(s*.49f,.28f,.29f),new Vector3(.046f,.56f,.062f),Enamel);
            }
            Box(site,"Laufschiene",new Vector3(0,.551f,.29f),new Vector3(1.12f,.052f,.08f),Brass);
            // The common ingate feeds the separate pockets from below the frame.
            target=new Vector3(-.30f,.122f,.267f);
            site.Turned("Angussbecher",transform,new Vector3(target.x,.089f,target.z),Brass,16,
                .021f,-.055f,.021f,-.011f,.054f,.041f,.056f,.046f,.045f,.046f,.014f,-.012f,0,-.012f);
            Box(site,"Verteilerkanal",new Vector3(0,.043f,.304f),new Vector3(.82f,.038f,.035f),Brass);
            slider=new GameObject("Gießschlitten").transform;slider.SetParent(transform,false);
            slider.localPosition=new Vector3(target.x,0,0);
            Box(site,"Rollenkopf",new Vector3(0,.557f,.29f),new Vector3(.134f,.081f,.091f),Seam,slider);
            boom=Box(site,"Hängearm",new Vector3(-.078f,.434f,.265f),new Vector3(.032f,.22f,.033f),Brass,slider);
            var axle=site.Turned("Kippachse",slider,new Vector3(-.115f,.354f,.358f),Bolt,12,
                0,0,.025f,0,.025f,.016f,.013f,.02f,.013f,.119f,0,.119f);
            axle.localRotation=Quaternion.Euler(0,0,-90);
            cup=new GameObject("Kippbarer Tiegel").transform;cup.SetParent(slider,false);
            cup.localPosition=new Vector3(0,.354f,.360f);
            site.Turned("Tiegel mit Lippe",cup,Vector3.zero,Enamel,16,
                0,-.078f,.062f,-.078f,.097f,.014f,.103f,.034f,.081f,.034f,.063f,-.033f,0,-.038f);
            site.Turned("Tiegelrand",cup,Vector3.zero,Brass,24,.095f,.014f,.104f,.019f,.105f,.034f,.103f,.037f,.084f,.037f,.081f,.032f);
            site.Turned("Tiegelreif",cup,Vector3.zero,Brass,24,.064f,-.066f,.071f,-.062f,.077f,-.049f,.073f,-.046f);
            site.Turned("Glühender Spiegel",cup,new Vector3(0,.018f,0),Hot,16,0,0,.083f,0,.084f,.004f,0,.004f);
            var nozzle=Box(site,"Tiegelschnabel",new Vector3(0,.026f,-.087f),new Vector3(.051f,.021f,.079f),Brass,cup);
            nozzle.localRotation=Quaternion.Euler(12,0,0);
            stream=PourStream.Create(site,transform);
            metal=ForgeSection.Surface("Erstarrender Abguss",transform,site,ForgeTool.Steel,ForgeTool.Edge,ForgeTool.Shadow);
            heights=new Texture2D(BladeProfile.Columns,BladeProfile.Rows,TextureFormat.RGBA32,false,true)
                {name="Füllhöhen der Gussform",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            casting=new Material(Resources.Load<Shader>("CastingMetal")){name="Fließende Schmelze"};
            casting.SetTexture("_Cells",heights);
            var renderer=metal.GetComponent<Renderer>();
            renderer.sharedMaterials=new[]{casting,casting,casting};
            metal.gameObject.SetActive(false);
            lip=new Vector3(0,.028f,-.120f);
            axle.SetParent(cup,true);
            cup.localScale=Vector3.one*.81f;
            carriage=target;
            PositionCup(carriage,0);
        }

        internal void SetProfile(BladeProfile profile)
        {
            if(current==profile.Bits) return;current=profile.Bits;
            ForgeSection.Replace(wax,ForgeSection.Make(profile,true,Width,Length,.027f,Face));
            if(!press) return;
            ForgeSection.Replace(metal,ForgeSection.Make(profile,false,Width,Length,0,.052f));
            released=false;
            ejectors.Show(0,0,metal.transform);
        }
        internal void Point(Vector3 local,bool cutting)
        {
            if(!stylus.gameObject.activeSelf) stylus.gameObject.SetActive(true);
            stylus.localPosition=new Vector3(local.x,cutting?.036f:Face+.006f,local.z);
        }
        internal void Guide(int x,int row,bool reflect,bool refill,bool grid)
        {
            softWax.SetVector("_Guide",new Vector4(x,row,reflect?1:0,refill?1:0));
            softWax.SetFloat("_Grid",grid?1:0);
        }
        internal void RestStylus() {if(stylus) stylus.localPosition=new Vector3(.464f,.104f,-.127f);}
        internal void Probe(bool open)
        {
            wax.gameObject.SetActive(!open);
            if(open)
            {
                StowStylus();
                if(press) CastPose(-1);
            }
        }
        internal void StowStylus()
        {
            Guide(-20,0,false,false,false);
            if(stylus) stylus.gameObject.SetActive(false);
            foreach(var sh in shavings) if(sh) sh.gameObject.SetActive(false);
        }
        internal void CutMark(int x,int row)
        {
            Chip(Centre(row*BladeProfile.Columns+x));
        }
        internal void Chip(Vector3 point) {lastMark=point;shavedAt=Time.unscaledTime;}
        internal void StepShavings(bool calm)
        {
            float age=Time.unscaledTime-shavedAt;
            for(int i=0;i<shavings.Length;i++)
            {
                var flake=shavings[i]; float t=Mathf.Clamp01((age-i*.027f)/.35f);
                bool visible=!calm && age>=0 && t>0 && t<1;
                if(flake.gameObject.activeSelf!=visible) flake.gameObject.SetActive(visible);
                if(!visible) continue;
                flake.localPosition=lastMark+new Vector3((i-1)*.045f*t,.090f*Mathf.Sin(t*Mathf.PI),(.036f+i*.022f)*t);
                flake.localRotation=Quaternion.Euler(t*160,i*39,17+t*130);flake.localScale=Vector3.one*(1-t*t);
            }
        }
        internal static Vector3 Centre(int index)
        {
            return new Vector3(((index%BladeProfile.Columns+.5f)/BladeProfile.Columns-.5f)*Width,
                Face,((index/BladeProfile.Columns+.5f)/BladeProfile.Rows-.5f)*Length);
        }
        void PositionCup(Vector3 at,float tilt)
        {
            slider.localPosition=new Vector3(at.x,0,0);
            cup.localPosition=new Vector3(0,.406f,.176f+at.z*.74f);
            cup.localRotation=Quaternion.Euler(-53*tilt,0,0);
            Vector3 a=new Vector3(-.066f,.556f,.29f),b=cup.localPosition+Vector3.left*.078f;
            boom.localPosition=(a+b)*.5f;
            boom.localRotation=Quaternion.FromToRotation(Vector3.up,a-b);
            boom.localScale=new Vector3(.032f,(a-b).magnitude+.012f,.034f);
        }
        void Upload(MouldFill fill)
        {
            for(int i=0;i<volumes.Length;i++)
            {
                bool hole=(current&(1<<i))!=0;
                float level=fill==null?1:fill.Level(i);
                volumes[i]=new Color32(hole?(byte)Mathf.RoundToInt(level*255):(byte)0,hole?(byte)255:(byte)0,
                    fill==null?(byte)0:(byte)fill.Pocket(i),255);
            }
            heights.SetPixels32(volumes);
            heights.Apply(false,false);
            released=fill==null;
        }

        // Move the real carriage above the selected pocket before opening the nozzle.
        internal bool Aim(Vector3 local,float dt,bool steady)
        {
            carriage=steady?local:Vector3.MoveTowards(carriage,local,dt*2.85f);
            PositionCup(carriage,0);
            return (carriage-local).sqrMagnitude<.0009f;
        }
        internal void Flow(MouldFill fill,Vector3 aimed,float tilt,float travel,float clock,bool steady)
        {
            if(!press) return;
            PositionCup(carriage,tilt);
            if(tilt>.1f && travel>0)
            {
                var start=transform.InverseTransformPoint(cup.TransformPoint(lip));
                stream.Feed(start,aimed,.0155f,Mathf.SmoothStep(0,1,tilt),travel,clock,Hot);
            }
            else stream.Stop();
            if(fill.Fraction<=0) return;
            if(travel>=1 || !metal.gameObject.activeSelf) Upload(fill);
            metal.gameObject.SetActive(true);
            metal.transform.localPosition=Vector3.up*.025f;
            metal.transform.localRotation=Quaternion.identity;
            metal.transform.localScale=Vector3.one;
            casting.SetFloat("_Heat",1);
            casting.SetFloat("_Motion",steady?0:clock);
            casting.SetVector("_Drop",new Vector4(aimed.x,aimed.z,tilt,0));
        }

        internal void CastPose(float age)
        {
            if(!press) return;
            bool pouring=age>=0 && current>0;
            float tilt=pouring?Mathf.SmoothStep(0,1,age/.31f)*(1-Mathf.SmoothStep(0,1,(age-.9f)/.32f)):0;
            if(!pouring || age<.9f) carriage=target;
            if(age>=.9f) carriage=Vector3.Lerp(carriage,target,Mathf.SmoothStep(0,1,(age-.9f)/.52f));
            PositionCup(carriage,tilt);
            if(pouring && age>.19f && age<.98f)
            {
                Vector3 start=transform.InverseTransformPoint(cup.TransformPoint(lip));
                stream.Feed(start,target,.013f,tilt,Mathf.Clamp01((age-.19f)/.15f),age,Hot);
            }
            else stream.Stop();
            float amount=Mathf.SmoothStep(0,1,(age-.25f)/.62f),lift=Mathf.SmoothStep(0,1,(age-1.22f)/.56f);
            bool visible=pouring && age>.25f;
            if(visible && !released) Upload(null);
            if(metal.gameObject.activeSelf!=visible) metal.gameObject.SetActive(visible);
            metal.transform.localPosition=new Vector3(0,.025f+lift*.155f,0);
            metal.transform.localScale=new Vector3(1,Mathf.Max(.04f,amount),1);
            metal.transform.localRotation=Quaternion.Euler(-10*lift,0,0);
            ejectors.Show(current,pouring?lift:0,metal.transform);
            if(!visible) return;
            casting.SetVector("_Drop",Vector4.zero);
            casting.SetFloat("_Motion",Mathf.Min(age,1.71f));
            casting.SetFloat("_Heat",1-Mathf.SmoothStep(0,1,(age-.93f)/.68f));
        }
        // The entire bank is one small recyclable mesh. Editing the pattern
        // does not instantiate a cylinder for every new square of metal.
        sealed class LiftPins
        {
            const int Sides=10;
            readonly Vector3[] normals=new Vector3[MouldFill.Size*Sides*2];
            readonly Vector3[] vertices=new Vector3[MouldFill.Size*Sides*2];
            readonly int[] indices=new int[MouldFill.Size*Sides*6];
            readonly Renderer renderer;
            public readonly Mesh Geometry;
            float prior=-1;
            int bits;

            internal LiftPins(Workshop site,Transform parent)
            {
                var obj=new GameObject("Auswerferstifte");
                obj.transform.SetParent(parent,false);
                Geometry=new Mesh{name="Auswerferbank"};
                Geometry.MarkDynamic();
                obj.AddComponent<MeshFilter>().sharedMesh=Geometry;
                renderer=obj.AddComponent<MeshRenderer>();renderer.sharedMaterial=site.Paint(Brass);renderer.enabled=false;
                for(int n=0;n<MouldFill.Size;n++) for(int k=0;k<Sides;k++)
                {
                    float angle=k*(Mathf.PI*2/Sides);
                    int a=2*(n*Sides+k),b=2*(n*Sides+(k+1)%Sides),j=3*a;
                    normals[a]=normals[a+1]=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                    indices[j]=a;indices[j+1]=b;indices[j+2]=a+1;
                    indices[j+3]=b;indices[j+4]=b+1;indices[j+5]=a+1;
                }
                Geometry.vertices=vertices;Geometry.normals=normals;
            }
            internal void Show(int pattern,float lift,Transform metal)
            {
                bool on=pattern!=0 && lift>0;
                if(renderer.enabled!=on) renderer.enabled=on;
                if(!on) return;
                if(bits==pattern && lift==prior) return;
                int count=0;
                var origin=metal.localPosition;var rotation=metal.localRotation;
                for(int i=0;i<MouldFill.Size;i++) if((pattern&(1<<i))!=0)
                {
                    Vector3 point=Centre(i);
                    var foot=new Vector3(point.x,.022f,point.z);
                    var tip=origin+rotation*new Vector3(point.x,.002f,point.z);
                    for(int j=0;j<Sides;j++)
                    {
                        int k=2*(count*Sides+j);
                        var radial=normals[k]*.0095f;
                        vertices[k]=foot+radial;
                        vertices[k+1]=tip+radial;
                    }
                    count++;
                }
                Geometry.vertices=vertices;
                if(bits!=pattern) Geometry.SetIndices(indices,0,count*Sides*6,MeshTopology.Triangles,0,false);
                Geometry.bounds=new Bounds(new Vector3(0,.15f,0),new Vector3(.94f,.36f,.59f));
                bits=pattern;prior=lift;
            }
        }

        void OnDestroy()
        {
            if(ejectors!=null && ejectors.Geometry) Destroy(ejectors.Geometry);
            if(softWax) Destroy(softWax);
            if(casting) Destroy(casting);
            if(heights) Destroy(heights);
            if(wax && wax.sharedMesh) Destroy(wax.sharedMesh);
            if(metal && metal.sharedMesh) Destroy(metal.sharedMesh);
        }
    }
}
