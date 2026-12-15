using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    // FBX calibration preserves authoring units and the handle pivot in first and third person.
    public static class WorkerToolModels
    {
        static readonly string[] Tools={"BenchKnife","DrawScraper","WaxScoop","PilotLighter","ThermalScraper","MeltLance"};
        sealed class Form { public Mesh Mesh; public Vector3 Position,Scale; public Quaternion Rotation; }
        static readonly Dictionary<string,Form> Library=new Dictionary<string,Form>();
        static Material finish,gripFinish;
        static readonly int CoatDye=Shader.PropertyToID("_CoatDye");
        static readonly int SkinDye=Shader.PropertyToID("_SkinDye");
        static readonly int HairDye=Shader.PropertyToID("_HairDye");
        static MaterialPropertyBlock lookBlock;
        static readonly int Tension=Shader.PropertyToID("_Tension");
        static readonly int Rush=Shader.PropertyToID("_Rush");
        internal static void SetGauge(Renderer renderer,int bars,bool rush=false)
        {
            if(lookBlock==null) lookBlock=new MaterialPropertyBlock();
            renderer.GetPropertyBlock(lookBlock);
            lookBlock.SetFloat(Tension,Mathf.Clamp(bars,0,5)*.2f);
            lookBlock.SetFloat(Rush,rush?1:0);
            renderer.SetPropertyBlock(lookBlock);
        }

        static Material Finish()
        {
            if(!finish)
            {
                finish=new Material(Resources.Load<Shader>("WorkerModels/ToolFinish")) {name="Werkzeuglack und Metall"};
                finish.SetTexture("_SurfaceGrain",Resources.Load<Texture2D>("WorkerModels/WorkshopGrain"));
                finish.SetTexture("_MetalWear",Resources.Load<Texture2D>("WorkerModels/MetalWear"));
            }
            return finish;
        }
        // The broad occlusion kernel is sized for the yard. At 30 cm it
        // covers the entire width of the palm and produces crawling black
        // freckles. Draw only the held props after that pass, still opaque,
        // writing and testing depth, before glass, flames and particles.
        static Material InHand()
        {
            if(!gripFinish)
            {
                gripFinish=new Material(Finish()) {name="Grifflicht",renderQueue=(int)RenderQueue.GeometryLast+1};
                gripFinish.SetFloat("_HandLight",1);
            }
            return gripFinish;
        }
        static Matrix4x4 Calibration(GameObject source)
        {
            Vector3 pivot=default, forward=default, up=default, right=default;
            foreach(var part in source.GetComponentsInChildren<Transform>(true))
            {
                var v=source.transform.InverseTransformPoint(part.position);
                switch(part.name)
                {
                    case "WaxPivot": pivot=v; break;
                    case "WaxForward": forward=v; break;
                    case "WaxUp": up=v; break;
                    case "WaxRight": right=v; break;
                }
            }
            forward-=pivot; up-=pivot; right-=pivot;
            if(forward.sqrMagnitude<1e-9f || up.sqrMagnitude<1e-9f || right.sqrMagnitude<1e-9f)
                throw new InvalidOperationException("Modellachsen fehlen: "+source.name);
            var basis=Matrix4x4.identity;
            basis.SetColumn(0,new Vector4(right.x*10,right.y*10,right.z*10,0));
            basis.SetColumn(1,new Vector4(up.x*10,up.y*10,up.z*10,0));
            basis.SetColumn(2,new Vector4(forward.x*10,forward.y*10,forward.z*10,0));
            basis.SetColumn(3,new Vector4(pivot.x,pivot.y,pivot.z,1));
            return basis.inverse;
        }
        static Form Placement(Matrix4x4 m,Mesh mesh)
        {
            var x=m.MultiplyVector(Vector3.right); var y=m.MultiplyVector(Vector3.up); var z=m.MultiplyVector(Vector3.forward);
            return new Form { Mesh=mesh,Position=m.MultiplyPoint3x4(Vector3.zero),
                Rotation=Quaternion.LookRotation(z,y),Scale=new Vector3(x.magnitude*Mathf.Sign(Vector3.Dot(x,Vector3.Cross(y,z))),y.magnitude,z.magnitude) };
        }
        static Form Read(string path)
        {
            if(Library.TryGetValue(path,out var form)) return form;
            var source=Resources.Load<GameObject>(path);
            if(!source) throw new InvalidOperationException("Werkstattmodell fehlt: "+path);
            var filter=source.GetComponentInChildren<MeshFilter>(true);
            var m=Calibration(source)*source.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            form=Placement(m,filter.sharedMesh);
            Library.Add(path,form); return form;
        }
        static GameObject Model(string name,Transform parent,bool shadows,string folder="WorkerModels/")
        {
            var data=Read(folder+name);
            var root=new GameObject(name); root.transform.SetParent(parent,false);
            var geometry=new GameObject("Modell"); geometry.transform.SetParent(root.transform,false);
            geometry.transform.localPosition=data.Position; geometry.transform.localRotation=data.Rotation; geometry.transform.localScale=data.Scale;
            geometry.AddComponent<MeshFilter>().sharedMesh=data.Mesh;
            var renderer=geometry.AddComponent<MeshRenderer>(); renderer.sharedMaterial=shadows?Finish():InHand();
            renderer.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;
            return root;
        }
        public static GameObject Build(Transform hand,GameObject[] models)
        {
            for(int id=0;id<Math.Min(Tools.Length,models.Length);id++)
            {
                models[id]=Model(Tools[id],hand,false); models[id].SetActive(false);
            }
            Model("LighterGlove",models[3].transform,false);
            return ShaftGlove(hand);
        }
        static GameObject ShaftGlove(Transform grip)
        {
            var glove=Model("GloveSleeve",grip,false);
            glove.transform.localRotation=Quaternion.AngleAxis(-24f,Vector3.forward);
            return glove;
        }
        static void Dye(Renderer renderer,WorkerLook look)
        {
            if(lookBlock==null) lookBlock=new MaterialPropertyBlock();
            renderer.GetPropertyBlock(lookBlock);
            lookBlock.SetVector(CoatDye,(Vector4)look.CoatColor.linear);
            lookBlock.SetVector(SkinDye,(Vector4)look.SkinColor.linear);
            lookBlock.SetVector(HairDye,(Vector4)look.HairColor.linear);
            renderer.SetPropertyBlock(lookBlock);
        }
        public static void Glove(Transform grip,WorkerLook look)
        {
            var sleeve=ShaftGlove(grip);
            Dye(sleeve.GetComponentInChildren<MeshRenderer>(),look);
        }
        public static void DyeGlove(Transform grip,WorkerLook look)
        {
            var sleeve=grip ? grip.Find("GloveSleeve/Modell") : null;
            if(sleeve) Dye(sleeve.GetComponent<MeshRenderer>(),look);
            var lighter=grip ? grip.Find("PilotLighter/LighterGlove/Modell") : null;
            if(lighter) Dye(lighter.GetComponent<MeshRenderer>(),look);
        }
        public static void SetAvatarDyes(Transform feet,WorkerLook look)
        {
            var renderer=feet.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if(!renderer) return;
            Dye(renderer,look);
            var head=Array.Find(renderer.bones,b=>b.name=="Head");
            ApplyHat(head.Find("Helmhalter"),renderer,look);
        }
        static readonly string[] Helmets={"Goggles","MinersCap","Wreath",null,"BumbleCap","SignalPhones","SpeedVisor","SunCrown"};
        static void ApplyHat(Transform mount,SkinnedMeshRenderer skin,WorkerLook look)
        {
            if(!mount) return;
            Transform chosen=null;
            for(int i=0;i<mount.childCount;i++)
            {
                var part=mount.GetChild(i);
                bool wear=look.Hat<Helmets.Length && part.name==Helmets[look.Hat];
                part.gameObject.SetActive(wear);
                if(wear) chosen=part;
            }
            if(look.Hat>=Helmets.Length || Helmets[look.Hat]==null) return;
            if(!chosen) chosen=Model(Helmets[look.Hat],mount,true).transform;
            var mesh=chosen.GetComponentInChildren<MeshRenderer>();
            chosen.gameObject.layer=mesh.gameObject.layer=skin.gameObject.layer;
            skin.GetPropertyBlock(lookBlock); mesh.SetPropertyBlock(lookBlock);
        }
        public static Transform BuildAvatar(Workshop workshop,Transform feet)
        { return BuildAvatar(workshop,feet,WorkerLook.Default); }
        internal static Vector3 Seat(Transform actor,string name)
        {
            return Array.Find(actor.GetComponentsInChildren<Transform>(true),t=>t.name==name).position;
        }
        public static Transform BuildAvatar(Workshop workshop,Transform feet,WorkerLook look,string casting=null)
        {
            var source=Resources.Load<GameObject>("WorkerModels/"+(casting??WorkerLook.Models[look.Body]));
            var operatorModel=UnityEngine.Object.Instantiate(source,feet,false);
            var pose=Placement(Calibration(source),null);
            operatorModel.transform.SetLocalPositionAndRotation(pose.Position,pose.Rotation); operatorModel.transform.localScale=pose.Scale;
            var renderer=operatorModel.GetComponentInChildren<SkinnedMeshRenderer>();
            renderer.sharedMaterial=Finish();
            Dye(renderer,look);
            var hatMount=new GameObject("Helmhalter").transform;
            hatMount.SetParent(feet,false);
            hatMount.position=Seat(operatorModel.transform,"HatSeat");
            hatMount.SetParent(Array.Find(renderer.bones,b=>b.name=="Head"),true);
            ApplyHat(hatMount,renderer,look);
            var stride=feet.GetComponent<WorkerStride>();
            if(!stride) stride=feet.gameObject.AddComponent<WorkerStride>();
            stride.Configure(renderer.bones,(look.Body&1)!=0);
            var pack=new GameObject("Tragegestell").transform;
            pack.SetParent(feet,false);
            pack.position=Seat(operatorModel.transform,"PackSeat");
            pack.SetParent(Array.Find(renderer.bones,b=>b.name=="Chest"),true);
            stride.PackMount=pack;
            stride.Hands=new WorkerHands(feet,operatorModel.transform,
                Array.Find(renderer.bones,b=>b.name=="ForearmLeft"),
                Array.Find(renderer.bones,b=>b.name=="ForearmRight"));
            return stride.Hands.Tool;
        }
        internal static Transform GloveModel(string name,Transform parent)=>Model(name,parent,true).transform;
        public static GameObject AttachTool(Workshop workshop,Transform grip,int id)
        {
            var tool=Model(Tools[Mathf.Clamp(id,0,Tools.Length-1)],grip,true);
            var wearer=grip.GetComponentInParent<WorkerStride>(true);
            if(wearer && wearer.Hands!=null && wearer.Hands.Tool==grip)
                wearer.HoldTool(tool.transform,id);
            return tool;
        }
        public static Transform CreateLadle(Transform grip,out Transform bowl,bool firstPerson=false)
        {
            var ladle=Model("Ladle",grip,!firstPerson,"Foundry/").transform;
            bowl=new GameObject("Kellenmitte").transform;
            bowl.SetParent(ladle,false);
            bowl.localPosition=new Vector3(0,.018f,.239f);
            return ladle;
        }
        public static GameObject Scenery(string name,Transform parent) { return Model(name,parent,true,"Foundry/"); }
    }
}
