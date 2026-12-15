using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class DigSiteView
    {
        Transform ship,flames,track,stage,entrySign;
        readonly Transform[] crewMarks=new Transform[4];
        Light guideLight;
        readonly System.Collections.Generic.List<GameObject> stowed=new System.Collections.Generic.List<GameObject>();
        readonly int shaftId=Shader.PropertyToID("_OpenShaft");
        readonly Transform[] jets=new Transform[2];
        readonly LineRenderer[] wakes=new LineRenderer[2];
        readonly Vector3[] wakePoints=new Vector3[18];
        MaterialPropertyBlock plumeSettings;
        readonly Renderer[] jetPaint=new Renderer[2];
        Material wakeMaterial;
        Transform downwash;
        readonly Transform[] shavings=new Transform[15];
        GameObject hardware;
        static readonly int LandingId=Shader.PropertyToID("_LandingOrigin");
        bool launching;
        void ResetFinaleView()
        {
            if(launching) EndLaunch();
            if(ship) { ship.gameObject.SetActive(false); Destroy(ship.gameObject); }
            if(hardware) { hardware.SetActive(false); Destroy(hardware); }
            ship=track=stage=flames=pumpNeedle=null; hardware=null; launching=false;
        }
        void OnDestroy()
        {
            if(launching) Shader.SetGlobalFloat(shaftId,0);
            if(wakeMaterial) Destroy(wakeMaterial);
        }
        void RefreshFinale(bool enabled,bool completed)
        {
            var state=site.Survey(enabled||completed);
            if(!state.Revealed) return;
            if(!ship) BuildShip();
            if(!launching) PumpStatus(state.ZonePercent[1]*.01f,1);
        }
        void BuildShip()
        {
            var prefab=Resources.Load<GameObject>("Finale/StarSparrow26");
            if(!prefab) throw new System.InvalidOperationException("Das lizenzierte Star-Sparrow-Modell fehlt.");
            ship=new GameObject("Bergungsschiff").transform; ship.SetParent(transform,false); ship.position=berth;
            var hull=Instantiate(prefab,ship,false);
            // Refinish the existing hull without changing the imported material or prefab.
            var livery=new MaterialPropertyBlock();
            livery.SetColor("_Color1",new Color(.991f,.77f,.345f));
            livery.SetColor("_Color2",new Color(.095f,.427f,.502f));
            livery.SetColor("_Color3",new Color(.97f,.87f,.703f));
            livery.SetColor("_LogosColor",new Color(1f,.59f,.12f));
            livery.SetColor("_Emission1",new Color(.014f,.185f,.189f));
            livery.SetColor("_Emission2",new Color(.21f,.918f,.725f));
            livery.SetColor("_Emission3",new Color(.858f,1f,.884f));
            foreach(var skin in hull.GetComponentsInChildren<MeshRenderer>()) skin.SetPropertyBlock(livery);
            var mesh=hull.GetComponent<MeshFilter>().sharedMesh.bounds;
            float scale=Mathf.Min(7.35f/mesh.size.z,5.65f/mesh.size.x,2.85f/mesh.size.y);
            var orientation=Quaternion.Euler(0,90,0);
            hull.transform.localRotation=orientation; hull.transform.localScale=Vector3.one*scale;
            var baseCenter=new Vector3(mesh.center.x,mesh.min.y,mesh.center.z);
            hull.transform.localPosition=-(orientation*baseCenter)*scale;
            foreach(var col in hull.GetComponentsInChildren<Collider>()) col.gameObject.layer=8;
            flames=new GameObject("Ionentriebwerke").transform; flames.SetParent(ship,false);
            // Each StarSparrow26 exit disk has 24 rim vertices. These are their centroids
            // and the area-weighted outward triangle normal in the imported mesh space.
            var hullToFlames=flames.worldToLocalMatrix*hull.transform.localToWorldMatrix;
            var exitAxis=hullToFlames.MultiplyVector(new Vector3(0,-.0000010224f,-1)).normalized;
            if(!wakeMaterial) wakeMaterial=new Material(Resources.Load<Shader>("LaunchVapour"));
            if(plumeSettings==null) plumeSettings=new MaterialPropertyBlock();
            for(int i=0;i<jets.Length;i++)
            {
                float x=i==0?-3.993430f:3.993425f;
                var tail=hullToFlames.MultiplyPoint3x4(new Vector3(x,-1.403893f,-5.464745f));
                var glow=workshop.Turned("Triebwerkskern",flames,tail,Workshop.Cream,20,0,-1.25f,.065f,-.63f,.14f,-.2f,.175f,0,0,0);
                workshop.SetExhaust(glow);
                glow.localRotation=Quaternion.FromToRotation(Vector3.down,exitAxis);
                jets[i]=glow;
                jetPaint[i]=glow.GetComponent<Renderer>();
                var emitter=new GameObject("Kondensstreifen").transform;
                emitter.SetParent(flames,false);
                var wake=emitter.gameObject.AddComponent<LineRenderer>();
                wake.sharedMaterial=wakeMaterial; wake.useWorldSpace=true;
                wake.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                wake.receiveShadows=false; wake.numCornerVertices=2;
                wake.positionCount=wakePoints.Length;
                wake.startColor=new Color(.90f,.95f,.88f,.76f); wake.endColor=new Color(.51f,.75f,.76f,0);
                wakes[i]=wake;
            }
            flames.gameObject.SetActive(false);
            hardware=new GameObject("Bergungseinrichtungen"); hardware.transform.SetParent(transform,false);
            var gate=hardware.transform;
            gate.localPosition=LandingOrigin;
            stage=WorkerToolModels.Scenery("Observation",gate).transform;
            stage.localPosition=CrewDeck;
            BuildWalkway(stage);
            for(int i=0;i<4;i++)
            {
                var mark=crewMarks[i]=new GameObject("Standplatz "+(i+1)).transform;
                mark.SetParent(gate,false);
                mark.localPosition=AssemblyPoint(i)-LandingOrigin;
                var place=Vector3.zero;
                workshop.Turned("Standmarke der Bergungsmannschaft",mark,place-Vector3.up*.05f,
                    BrassDark,16,.29f,0,.337f,0,.337f,.035f,.32f,.045f,.29f,.045f,.29f,0);
                workshop.Turned("Trittplatte",mark,place-Vector3.up*.05f,
                    Graphite,16,0,0,.29f,0,.29f,.045f,0,.045f);
            }
            downwash=new GameObject("Aufgewirbelte Wachsschuppen").transform;
            downwash.SetParent(gate,false); downwash.position=berth;
            for(int i=0;i<shavings.Length;i++)
                shavings[i]=workshop.Turned("Schuppe im Startwind",downwash,Vector3.zero,
                    i%3==0?Workshop.Cream:i%3==1?Amber:BrassDark,6,0,0,.11f,0,.13f,.025f,.08f,.059f,0,.065f);
            downwash.gameObject.SetActive(false);
            var hatch=new Vector3(4.79f,-11.95f,8.48f);
            workshop.Turned("Einstiegshülse",gate,hatch,Graphite,24,0,0,.53f,0,.58f,.04f,.58f,.13f,.49f,.18f,0,.18f);
            workshop.Turned("Schleusenrad",gate,hatch+Vector3.up*.19f,Brass,12,0,0,.31f,0,.345f,.025f,.345f,.055f,.29f,.068f,0,.068f);
            entrySign=new GameObject("Wegweiser").transform;
            entrySign.SetParent(gate,false);
            entrySign.localPosition=hatch+Vector3.forward*.77f;
            var post=Vector3.zero;
            workshop.Turned("Schildhalter",entrySign,post,BrassDark,12,0,0,.092f,0,.054f,.2f,.054f,1.05f,0,1.05f);
            workshop.Tablet(WaxLabel.Einstieg,post+Vector3.up*1.217f,1.76f,.641f,.095f,false,entrySign);
            var key=new GameObject("Licht der Mannschaft").AddComponent<Light>();
            key.transform.SetParent(gate,false);
            key.transform.localPosition=CrewDeck+new Vector3(-.57f,2.38f,-1.43f);
            key.type=LightType.Point;key.range=4.25f;key.shadows=LightShadows.None;
            key.color=new Color(1,.83f,.64f);key.intensity=4.2f;
            BuildFuelBay(gate);
            var lamp=new GameObject("Bergungsleuchte").transform; lamp.SetParent(gate,false);
            lamp.localPosition=new Vector3(6.5f,-7.3f,5.5f); lamp.LookAt(berth+Vector3.up*.7f);
            var light=lamp.gameObject.AddComponent<Light>();
            light.type=LightType.Spot; light.color=new Color(1,.91f,.76f); light.intensity=5;
            light.range=13; light.spotAngle=82; light.shadows=LightShadows.None;
            guideLight=new GameObject("Leuchtfeuer am Aufzug").AddComponent<Light>();
            guideLight.transform.SetParent(ship,false);
            guideLight.transform.localPosition=new Vector3(-.2f,3.8f,1.22f);
            guideLight.type=LightType.Point; guideLight.shadows=LightShadows.None;
            guideLight.range=8.5f; guideLight.intensity=8;
            guideLight.color=new Color(1,.79f,.52f);
        }
        // Observation is a combined render mesh. Keep the footing continuous over
        // the decorative ribs, even after the last wax below it is removed.
        // Match the local dimensions in Tools/Art/Aufbruch.py. Layer 8 is
        // shared by the character, host ground check and work ray.
        static void BuildWalkway(Transform deck)
        {
            deck.gameObject.layer=8;
            void Part(Vector3 center,Vector3 size)
            {
                var box=deck.gameObject.AddComponent<BoxCollider>();
                box.center=center;
                box.size=size;
            }
            Part(new Vector3(0,-.116f,-.67f),new Vector3(2.866f,.247f,3.892f));
            Part(new Vector3(0,.071f,1.08f),new Vector3(2.7f,.161f,1.16f));
            Part(new Vector3(0,1.43f,1.87f),new Vector3(2.82f,3.18f,.30f));
            for(int side=-1;side<=1;side+=2)
            {
                Part(new Vector3(side*1.42f,.687f,-.445f),new Vector3(.09f,.15f,2.01f));
                Part(new Vector3(side*1.354f,.55f,1.08f),new Vector3(.095f,.427f,1.2f));
            }
        }

        public Vector3 AssemblyPoint(int playerIndex,int crew=4)
        {
            int slot=Mathf.Clamp(playerIndex,0,3);
            float x=crew==1 || crew==3 && slot==2?0:crew==2?.59f:slot<2?.92f:.42f;
            return LandingOrigin+CrewDeck+new Vector3(slot%2==0?-x:x,.006f+(slot/2)*.154f,1.05f*(slot/2));
        }
        void MarkCrewPositions(int crew)
        {
            for(int i=0;i<crewMarks.Length;i++)
                if(crewMarks[i])
                {
                    crewMarks[i].gameObject.SetActive(i<crew);
                    crewMarks[i].position=AssemblyPoint(i,crew);
                }
        }
        public void BeginLaunch(int crew=4)
        {
            if(!ship && site!=null && site.Survey(true).Revealed) BuildShip();
            if(!ship) return;
            EndLaunch(); launching=true;
            MarkCrewPositions(crew);
            Stow(entrySign);
            if(!track) track=WorkerToolModels.Scenery("Departure",hardware.transform).transform;
            track.position=berth;
            track.gameObject.SetActive(true);
            Shader.SetGlobalVector(LandingId,LandingOrigin);
            Shader.SetGlobalFloat(shaftId,1);
            foreach(var item in objects.Values) { Stow(item.Root); Stow(item.Stake); }
            foreach(var pad in pads.Values) Stow(pad.Root);
            foreach(var col in ship.GetComponentsInChildren<Collider>()) col.enabled=false;
        }
        void Stow(Transform part)
        {
            if(!part || !part.gameObject.activeSelf) return;
            var at=part.position-LandingOrigin;
            if(at.x<-.23f || at.x>14.45f || at.z<-.6f || at.z>12.34f || (at.x<5.55f && at.z<5.60f)) return;
            stowed.Add(part.gameObject);
            part.gameObject.SetActive(false);
        }
        public void LaunchCamera(float normalized,out Vector3 position,out Vector3 target)
        {
            float t=Mathf.Clamp01(normalized);
            if(!ship||!launching)
            { position=LandingOrigin+new Vector3(2,-9.5f,6.65f); target=AssemblyPoint(1)+Vector3.up; return; }
            bool calm=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            Flight(t,out var offset,out var bank);
            ship.SetPositionAndRotation(berth+offset,bank);
            guideLight.intensity=Mathf.Lerp(13,1.4f,Ease(.5f,.69f,t));
            EnginePose(t,calm);
            PumpStatus(1-.94f*Ease(.17f,.315f,t),1-Ease(.27f,.36f,t));
            if(t<.165f)
            {
                position=LandingOrigin+CrewDeck+Vector3.Lerp(new Vector3(-.2f,1.37f,-2.62f),new Vector3(.2f,1.22f,-2.03f),Ease(0,.165f,t));
                target=LandingOrigin+CrewDeck+new Vector3(0,1.07f,.55f);
            }
            else if(t<.315f) PumpCamera(calm?.52f:Ease(.165f,.315f,t),out position,out target);
            else if(t<.68f)
            {
                float travel=Ease(.315f,.68f,t);
                position=LandingOrigin+new Vector3(6.99f+2.42f*travel,ship.position.y+5.88f-.43f*travel,5.33f+.19f*travel);
                target=ship.position+Vector3.up*.66f+Vector3.left*(.89f*(1-travel));
            }
            else
            {
                position=LandingOrigin+Vector3.Lerp(new Vector3(5.12f,4.46f,9.23f),new Vector3(19.2f,6.65f,13.14f),Ease(.68f,1f,t));
                target=ship.position+Vector3.up*.80f;
            }
        }
        static void Flight(float t,out Vector3 offset,out Quaternion bank)
        {
            float climb=Ease(.39f,.86f,t), departure=Ease(.765f,1,t);
            float rise=Ease(.272f,.39f,t)*(1-Ease(.4f,.62f,t));
            offset=new Vector3(28*departure,19*climb+5*departure+.22f*rise,3*departure);
            bank=Quaternion.Euler(-4.5f*Mathf.Sin(climb*Mathf.PI),-8*departure,7*departure+2.7f*rise);
        }
        void EnginePose(float t,bool calm)
        {
            float power=Ease(.235f,.40f,t)*(1-Ease(.92f,1,t));
            bool firing=power>.001f;
            if(flames.gameObject.activeSelf!=firing) flames.gameObject.SetActive(firing);
            if(firing)
            {
                for(int i=0;i<jets.Length;i++)
                {
                    float breath=calm?1:1+.057f*Mathf.Sin(t*64+i*1.4f);
                    var jet=jets[i];
                    jet.localScale=new Vector3(.45f+.55f*power,(.1f+1.49f*power)*breath,.45f+.55f*power);
                    plumeSettings.SetFloat("_FixedFlow",1); plumeSettings.SetFloat("_FlowClock",calm?0:t*9);
                    jetPaint[i].SetPropertyBlock(plumeSettings);
                    UpdateWake(t,i,power,calm);
                }
            }
            bool loose=!calm && t>.34f && t<.58f;
            if(downwash.gameObject.activeSelf!=loose) downwash.gameObject.SetActive(loose);
            if(!loose) return;
            for(int i=0;i<shavings.Length;i++)
            {
                float age=Mathf.Clamp01((t-.34f-.006f*(i%6))/.20f);
                float angle=i*2.39996f;
                var outwards=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var shaving=shavings[i];
                shaving.localPosition=outwards*(.65f+(1.47f+.1f*(i%5))*age)+
                    Vector3.up*(.014f+4*age*(1-age)*(.25f+.11f*(i%4)));
                shaving.localScale=Vector3.one*(Mathf.Sin(age*Mathf.PI)*(.73f+i%3*.28f));
                shaving.localRotation=Quaternion.Euler(age*(98+6*i),i*29,age*108);
            }
        }
        void UpdateWake(float t,int i,float power,bool calm)
        {
            float strength=Ease(.37f,.57f,t)*power*(calm?.32f:1);
            var line=wakes[i];
            line.enabled=strength>.01f;
            if(!line.enabled) return;
            line.startWidth=.14f*strength; line.endWidth=.58f*strength;
            var jet=jets[i];
            var outlet=jet.localPosition;
            var aft=jet.localRotation*Vector3.down;
            for(int k=0;k<wakePoints.Length;k++)
            {
                float u=k/(wakePoints.Length-1f);
                Flight(t-u*.085f,out var offset,out var tilt);
                float drift=calm?0:u*Mathf.Sin(8*u+t*15+i)*.085f;
                wakePoints[k]=berth+offset+tilt*(outlet+aft*(.72f*jet.localScale.y+u*.85f))+
                    new Vector3(0,-u*u*.17f,drift);
            }
            line.SetPositions(wakePoints);
        }
        public void EndLaunch()
        {
            launching=false;
            Shader.SetGlobalFloat(shaftId,0);
            foreach(var item in stowed) if(item) item.SetActive(true);
            stowed.Clear();
            MarkCrewPositions(4);
            if(track) track.gameObject.SetActive(false);
            if(guideLight) guideLight.intensity=8;
            if(pumpNeedle) PumpStatus(site.Survey(true).ZonePercent[1]*.01f,1);
            if(!ship) return;
            ship.SetPositionAndRotation(berth,Quaternion.identity); flames.gameObject.SetActive(false);
            if(downwash) downwash.gameObject.SetActive(false);
            foreach(var col in ship.GetComponentsInChildren<Collider>(true)) col.enabled=true;
        }
    }
}
