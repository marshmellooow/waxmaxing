using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop : MonoBehaviour
    {
        public static readonly Vector3 Spawn = new Vector3(3, .08f, -1.15f);
        public static readonly Vector3 Furnace = new Vector3(4.8f, .85f, -5.3f);
        public static readonly Vector3 Terminal = new Vector3(1.5f, .85f, -5.1f);
        public static readonly Vector3 FindPosition = new Vector3(3.125f, -.375f, 1.125f);
        public static readonly Color Cream = new Color32(249,222,162,255);
        public static readonly Color Ink = new Color32(29,57,57,255);
        public static readonly Color Teal = new Color32(36,129,121,255);
        public static readonly Color Coral = new Color32(214,89,51,255);
        static readonly Color Sun = new Color32(255,183,61,255);
        readonly Dictionary<Color,Material> paints = new Dictionary<Color,Material>();
        public GameObject FindBox { get; private set; }
        Transform flywheel, furnaceGauge;
        Light fire;
        Material sky,lettering,wordmarkPrint;
        GameObject expansionTank,heatExchanger;
        Transform yardRoot,buildingYard;
        bool basin;
        Transform SceneryParent => buildingYard ? buildingYard : transform;

        public GameObject Part(string label, PrimitiveType type, Vector3 at, Vector3 size, Color color,
                               Transform mount = null, bool solid = false)
        {
            var item = GameObject.CreatePrimitive(type);
            item.name = label;
            item.transform.SetParent(mount ? mount : SceneryParent, false);
            item.transform.localPosition = at;
            item.transform.localScale = size;
            if (solid) item.layer = 8;
            if (!solid)
            {
                var c = item.GetComponent<Collider>();
                c.enabled = false;
                Destroy(c);
            }
            item.GetComponent<Renderer>().sharedMaterial = Paint(color);
            return item;
        }

        public Material Paint(Color color)
        {
            if (!paints.TryGetValue(color, out var mat))
            {
                var template = Resources.Load<Material>("WorkshopPaint");
                mat = template ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.color = color;
                mat.SetFloat("_Smoothness", .32f);
                paints.Add(color, mat);
            }
            return mat;
        }

        GameObject Box(string name, float x,float y,float z,float w,float h,float d,Color color,bool solid=false)
        {
            return Part(name, PrimitiveType.Cube,new Vector3(x,y,z),new Vector3(w,h,d),color,null,solid);
        }

        GameObject Model(string name,Vector3 pos,float yaw=0,float scale=1)
        {
            var result=WorkerToolModels.Scenery(name,SceneryParent);
            result.transform.SetLocalPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
            result.transform.localScale=Vector3.one*scale;
            return result;
        }

        void Obstacle(Vector3 center,Vector3 size)
        {
            var body=new GameObject("Maschinenfundament");
            body.transform.SetParent(SceneryParent,false); body.layer=8;
            var collider=body.AddComponent<BoxCollider>(); collider.center=center; collider.size=size;
        }

        public void Construct(float width, float depth, float height,bool basin=false)
        {
            this.basin=basin;
            var mist=new Color32(207,199,173,255);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color32(159,180,185,255);
            RenderSettings.ambientEquatorColor=new Color32(145,143,120,255);
            RenderSettings.ambientGroundColor=new Color32(91,81,72,255);
            RenderSettings.fog=true; RenderSettings.fogColor=mist;
            RenderSettings.fogMode=FogMode.Linear; RenderSettings.fogStartDistance=32; RenderSettings.fogEndDistance=158;
            if(basin)
            {
                RenderSettings.fogColor=new Color32(202,175,150,255);
                RenderSettings.fogStartDistance=30; RenderSettings.fogEndDistance=168;
            }
            sky=new Material(Resources.Load<Shader>("FoundrySky"));
            sky.SetFloat("_Basin",basin?1:0);
            if(basin) sky.SetTexture("_BasinSky",Resources.Load<Texture2D>("Foundry/Himmelsmeer"));
            RenderSettings.skybox=sky;
            var daylight=new GameObject("Abendlicht").AddComponent<Light>();
            daylight.transform.SetParent(transform);
            daylight.type=LightType.Directional; daylight.transform.rotation=Quaternion.Euler(42,153,0);
            daylight.color=new Color(1,.89f,.73f); daylight.intensity=1.34f;
            daylight.shadows=LightShadows.Soft; daylight.shadowStrength=.70f; RenderSettings.sun=daylight;
            if(basin)
            {
                amberSun=daylight;
                Sunlight(0,true);
            }

            SetBasinDimensions(width,depth,height);
            // Keep the production line compact even when the dig site expands to one hundred metres.
            for(int bay=0;bay<5;bay++)
            {
                float x=-2+bay*4;
                Model("WindowBay",new Vector3(x,0,-7.78f));
                Model("Canopy",new Vector3(x,0,-7.73f));
            }
            Obstacle(new Vector3(6,2.15f,-7.95f),new Vector3(20,4.3f,.52f));
            var stripe=new Color32(191,149,74,255);
            Model(basin?"BasinKiln":"Melter",new Vector3(Furnace.x,0,Furnace.z));
            Model("Workstation",new Vector3(Terminal.x,0,Terminal.z));
            Furnish();
            Obstacle(new Vector3(Furnace.x,.70f,Furnace.z-.04f),new Vector3(1.59f,1.4f,1.48f));
            Obstacle(new Vector3(Terminal.x,.72f,Terminal.z),new Vector3(1.74f,1.45f,.92f));

            Box("Emailleschild",4.9f,4.212f,-4.15f,4.45f,1.516f,.14f,new Color32(62,39,30,255));
            Box("Oberer Beschlag",4.9f,4.92f,-4.071f,4.34f,.022f,.015f,stripe);
            Box("Unterer Beschlag",4.9f,3.484f,-4.071f,4.34f,.022f,.015f,stripe);
            var sign=GameObject.CreatePrimitive(PrimitiveType.Quad);
            sign.name="Werkssignet aus Wachsguss";
            sign.transform.SetParent(transform,false);
            sign.transform.SetPositionAndRotation(new Vector3(4.9f,4.40f,-4.063f),Quaternion.Euler(0,180,0));
            sign.transform.localScale=new Vector3(3.17f,1.04f,1);
            Destroy(sign.GetComponent<Collider>());
            wordmarkPrint=new Material(Resources.Load<Shader>("FoundrySign")) { mainTexture=Resources.Load<Texture2D>("WaxPrint/Wordmark") };
            wordmarkPrint.SetFloat("_ColorPrint",1);
            var signRenderer=sign.GetComponent<MeshRenderer>();
            signRenderer.sharedMaterial=wordmarkPrint;
            signRenderer.shadowCastingMode=ShadowCastingMode.Off; signRenderer.receiveShadows=false;
            Script(WaxLabel.Wachsschmelzerei,new Vector3(4.9f,3.709f,-4.064f),2.40f,.387f);
            float plateZ=Furnace.z+(basin?.861f:.838f);
            Tablet(WaxLabel.Ofen01,new Vector3(Furnace.x,1.10f,plateZ),.663f,.234f,.040f);
            if(!basin) Tablet(WaxLabel.Werkbank,new Vector3(Terminal.x,.89f,Terminal.z+.518f),.71f,.204f,.027f);
            furnaceGauge=Box("Füllstand",Furnace.x+.48f,.98f,Furnace.z+.698f,.045f,.08f,.024f,Cream).transform;
            flywheel=new GameObject("Seitenantrieb").transform;
            flywheel.SetParent(transform,false); flywheel.position=Furnace+new Vector3(.84f,-.17f,.10f);
            for(int i=0;i<3;i++)
                Part("Schwungradspeiche",PrimitiveType.Cube,Vector3.zero,new Vector3(.055f,.36f,.038f),stripe,flywheel)
                    .transform.localRotation=Quaternion.Euler(i*60,0,0);
            if(basin) FurnishBasin(flywheel);
            fire=new GameObject("Ofenglühen").AddComponent<Light>(); fire.transform.SetParent(transform);
            fire.transform.position=Furnace+new Vector3(0,-.18f,1.01f); fire.type=LightType.Point;
            fire.color=new Color(1,.43f,.12f); fire.range=2.4f; fire.intensity=.22f;
            if(!Application.isBatchMode) BuildHearth();
            FindBox=Part("Versiegelte Probe",PrimitiveType.Cube,FindPosition,new Vector3(.34f,.28f,.32f),Teal);
            Part("Messingband",PrimitiveType.Cube,Vector3.zero,new Vector3(.22f,1.06f,1.05f),stripe,FindBox.transform);
            FindBox.SetActive(false);
        }

        void Furnish()
        {
            if(basin) { MillFurniture(); return; }
            StoreProp("locker1",-1.7f,0,-6.55f,1.94f,184);
            var switchboard=StoreProp("electrolocker",-.45f,0,-6.95f,1.64f,185,new Color32(66,102,97,255));
            var face=switchboard.GetComponent<MeshRenderer>().bounds;
            Model("WorkshopStamp",new Vector3(face.center.x,1.13f,face.max.z+.015f),0,.17f);
            StoreProp("shelf2",8.3f,0,-6.21f,2.05f,-4);
            StoreProp("smallcrate_yellow",8.15f,.95f,-6.17f,.34f,-3);
            StoreProp("bigcrate_green",8.67f,.16f,-6.18f,.56f,3,new Color32(117,86,54,255));
            StoreProp("pallet",9.72f,0,-4.79f,.15f,-11);
            StoreProp("barrel_yellow",9.57f,.15f,-4.86f,.84f,10);
            StoreProp("coil_dark",10.35f,0,-5.36f,.63f,13);
            StoreProp("conveyorbelt_desk",12,0,-5.77f,.95f,89);
            StoreProp("cylindertank_orange",14.75f,0,-5.95f,1.15f,0);
            expansionTank=BuildBufferVessel();
            heatExchanger=StoreProp("coil_dark",3.56f,0,-6.72f,.72f,90);
            expansionTank.SetActive(false);
            heatExchanger.SetActive(false);
        }

        GameObject BuildBufferVessel()
        {
            var tank=new GameObject("Chargenspeicher am Ofen");
            tank.transform.SetParent(transform,false);
            tank.transform.localPosition=new Vector3(6.39f,0,-6.63f);
            tank.layer=8;
            var body=tank.AddComponent<CapsuleCollider>();
            body.radius=.355f; body.height=1.46f; body.center=Vector3.up*.73f;
            var copper=new Color32(174,100,59,255);
            var enamel=new Color32(59,109,98,255);
            var root=tank.transform;
            Turned("Speicherfuß",root,Vector3.zero,Ink,20,0,.01f,.31f,.01f,.33f,.05f,.28f,.12f,.25f,.19f,0,.19f);
            Turned("Emaillierter Druckbehälter",root,Vector3.zero,enamel,24,0,.12f,.19f,.14f,.29f,.19f,
                .332f,.27f,.332f,1.08f,.30f,1.15f,.23f,1.21f,.12f,1.25f,0,1.25f);
            foreach(float y in new[]{.33f,1.02f})
                Turned("Verschraubter Kupferreif",root,Vector3.up*y,copper,24,.328f,0,.347f,.008f,.347f,.042f,.328f,.05f);
            Turned("Entlüftungsventil",root,Vector3.up*1.24f,Ink,12,0,0,.069f,0,.069f,.05f,.034f,.07f,.034f,.144f,0,.144f);
            Turned("Handrad der Entlüftung",root,Vector3.up*1.38f,copper,16,0,0,.091f,0,.095f,.018f,.082f,.028f,0,.028f);
            var glass=new Vector3(0,.61f,.334f);
            Part("Sichtglasfassung",PrimitiveType.Cube,glass,new Vector3(.105f,.42f,.037f),Ink,root);
            Part("Bernstein im Schauglas",PrimitiveType.Cube,glass+Vector3.forward*.022f,new Vector3(.055f,.32f,.015f),Sun,root);
            return tank;
        }

        // Original pivots and source units vary by prop. Normalise once at placement.
        GameObject StoreProp(string key,float x,float y,float z,float height,float yaw,Color? finish=null)
        {
            var source=Resources.Load<GameObject>("Industrial/"+key);
            if(!source) throw new System.InvalidOperationException("Werkstattmodell fehlt: "+key);
            var prop=Instantiate(source,transform,false);
            prop.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.Euler(0,yaw,0));
            var renderers=prop.GetComponentsInChildren<MeshRenderer>();
            var bounds=renderers[0].bounds;
            foreach(var r in renderers) bounds.Encapsulate(r.bounds);
            float scale=height/Mathf.Max(.001f,bounds.size.y);
            prop.transform.localScale*=scale;
            prop.transform.position=new Vector3(x,y,z)-new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)*scale;
            if(finish.HasValue)
                foreach(var r in renderers) r.sharedMaterial=Paint(finish.Value);
            var solid=prop.AddComponent<BoxCollider>();
            var fit=renderers[0].GetComponent<MeshFilter>().sharedMesh.bounds;
            solid.center=fit.center; solid.size=fit.size; prop.layer=8;
            return prop;
        }

        void Yard(float width,float depth,float height)
        {
            var ground=new Color32(113,119,107,255);
            Box("Werksgrund",width*.5f,-height-1.26f,depth*.5f,width+200,.35f,depth+184,ground);
            Box("Südhof",width*.5f,-.23f,-22,width+110,.32f,29,ground);
            Box("Nordhof",width*.5f,-.23f,depth+24,width+110,.32f,44,ground);
            Box("Westhof",-26,-.23f,depth*.5f,45,.32f,depth+8,ground);
            Box("Osthof",width+26,-.23f,depth*.5f,45,.32f,depth+8,ground);
            var siding=new Color32(95,114,109,255);
            for(int i=0;i<3;i++)
            {
                float x=-15+i*17;
                Box("Kesselhaus",x,3,-19,16.8f,6,7,siding);
                Box("Gesims",x,6.04f,-19,17.25f,.19f,7.5f,Ink);
                for(int j=-1;j<=1;j++)
                    Model("WindowBay",new Vector3(x+j*5.25f,.24f,-15.46f),0,1.31f);
            }
            Model("Stack",new Vector3(-6,-.1f,-18));
            Model("Stack",new Vector3(12,-.1f,-29),0,.75f);
            Model("Silo",new Vector3(-6,-.12f,-4),26);
            Model("Silo",new Vector3(-9,-.12f,-4),26,1.14f);
            Model("Silo",new Vector3(width+6,-.12f,depth+7),180,1.28f);
            Model("Silo",new Vector3(width+10,-.12f,depth+7),180);
            for(int j=0;j<4;j++)
            {
                float x=-9+j*13;
                var roof=new Color32(65,88,85,255);
                Box("Verladehalle",x,2.2f,depth+13,12.8f,4.4f,6.5f,siding);
                Box("Flugdach",x,4.47f,depth+13,13.02f,.22f,6.9f,roof);
                for(int k=0;k<3;k++)
                {
                    var win=Model("WindowBay",new Vector3(x+(k-1)*4.25f,.1f,depth+9.71f),180);
                    win.transform.localScale=new Vector3(1.055f,1,.85f);
                }
            }
        }

        public void FurnaceActivity(bool active,float fullness,bool buffered,bool efficient,bool boost=false)
        {
            smelting=active; boosted=boost;
            if(expansionTank.activeSelf!=buffered) expansionTank.SetActive(buffered);
            if(heatExchanger.activeSelf!=efficient) heatExchanger.SetActive(efficient);
            if(active) flywheel.Rotate((145+100*draft)*Time.deltaTime,0,0);
            var size=furnaceGauge.localScale; size.y=.11f+.62f*fullness; furnaceGauge.localScale=size;
            if(basin) furnaceGauge.localPosition=new Vector3(Furnace.x+.48f,.705f+size.y*.5f,Furnace.z+.698f);
        }

        void OnDestroy() { ReleaseHearth(); ReleaseAccessModels(); if(apronMesh) Destroy(apronMesh); if(basinStone) Destroy(basinStone); if(sky) Destroy(sky); if(lettering) Destroy(lettering); if(platePaint) Destroy(platePaint); if(wordmarkPrint) Destroy(wordmarkPrint); foreach(var m in paints.Values) Destroy(m); }
    }
}
