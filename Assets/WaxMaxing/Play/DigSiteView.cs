using System;
using System.Collections.Generic;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class DigSiteView : MonoBehaviour
    {
        static readonly Color Brass=new Color32(200,155,77,255), BrassDark=new Color32(116,86,54,255);
        static readonly Color Enamel=new Color32(31,92,88,255), Graphite=new Color32(53,62,61,255);
        static readonly Color Amber=new Color32(243,148,51,255);
        Workshop workshop;
        DigSite site;
        sealed class FindView
        {
            public Transform Root,Hinge,Stake,Plumb,Lever;
            public Transform Capsule,Cradle;
            public PostBee Passenger;
            public Transform[] Reels;
            public float Sway;
            public WaxPoint StakeFoot;
            public float DropSpeed;
            public Transform[] Marks;
            public Vector3 Home;
            public Quaternion Facing;
            public float OpenedAt=-1;
            public bool Collected;
        }
        sealed class Pad
        {
            public Transform Root,Rotor,Needle,Motor,Wheel;
            public Renderer Gauge;
            public int Bars=-1;
            public Transform[] Clamps,Wax;
            public readonly Transform[] Shafts=new Transform[4],Shoes=new Transform[4];
            public readonly float[] Gap=new float[4],Extension=new float[4];
            public float NextGround;
            public GameObject[] Lamps,HeatSinks;
            public Vector3 Foot,Normal,Receiver,MotorRest;
            public float Fill,StrokeAt=-10,ActionAt,Phase;
            public bool Placed;
            public int Tier=-1;
            public PadMotion Motion;
            public Runner Rover;
        }
        public enum PadMotion { Rest, Dock, Empty, Fold }
        internal float? SampleClock;
        float Clock => SampleClock??Time.unscaledTime;
        readonly Dictionary<int,Pad> pads=new Dictionary<int,Pad>();
        readonly Dictionary<int,FindView> objects=new Dictionary<int,FindView>();
        public void Bind(Workshop workshop,DigSite site)
        {
            ResetFinaleView();
            foreach(var obj in objects.Values)
            {
                obj.Root.gameObject.SetActive(false); Destroy(obj.Root.gameObject);
                if(obj.Stake) {obj.Stake.gameObject.SetActive(false); Destroy(obj.Stake.gameObject);}
            }
            foreach(var pad in pads.Values) { pad.Root.gameObject.SetActive(false); Destroy(pad.Root.gameObject); }
            pads.Clear(); objects.Clear();
            this.workshop=workshop; this.site=site; workshop.FindBox.SetActive(false);
            foreach(var find in site.Finds)
            {
                var root=new GameObject(find.Label).transform;
                root.SetParent(transform,false); root.position=Vector(find.Position);
                var obj=new FindView{Root=root,Home=root.position};
                if(find.Kind==FindKind.Treasure) BuildLocker(obj,find);
                else if(Shift.Stage>=6 && find.Kind==FindKind.Secret && Pilots.Index(find.Id)>0 && !Application.isBatchMode)
                    BuildCapsule(obj,Pilots.Index(find.Id));
                else BuildFind(obj,find.Kind);
                obj.Facing=Quaternion.Euler(find.Kind==FindKind.Boost?8:0,find.Id*29,find.Kind==FindKind.Boost?-14:0);
                root.rotation=obj.Facing;
                root.gameObject.SetActive(false); objects.Add(find.Id,obj);
            }
        }
        static Vector3 Vector(WaxPoint p) { return new Vector3(p.X,p.Y,p.Z); }
        public void Refresh(Func<int,bool> found,bool finaleEnabled=false,bool completed=false)
        {
            if(site==null) return;
            foreach(var find in site.Finds)
            {
                var obj=objects[find.Id];
                bool visible=obj.OpenedAt>=0 || !obj.Collected && !found(find.Id) && site.FindExposed(find.Id);
                if(visible && obj.Stake && !obj.Collected)
                {
                    var target=Vector(site.TreasureRest(find));
                    if(!obj.Root.gameObject.activeSelf || obj.Root.position.y<=target.y+.001f)
                    {obj.Root.position=target;obj.DropSpeed=0;}
                    else
                    {
                        obj.DropSpeed=Mathf.Min(16,obj.DropSpeed+9.81f*Time.deltaTime);
                        obj.Root.position=Vector3.MoveTowards(obj.Root.position,target,obj.DropSpeed*Time.deltaTime);
                    }
                }
                if(obj.Root.gameObject.activeSelf!=visible) obj.Root.gameObject.SetActive(visible);
                if(obj.Stake)
                {
                    bool marked=!visible && !found(find.Id) && site.StakeSupported(obj.StakeFoot);
                    if(obj.Stake.gameObject.activeSelf!=marked) obj.Stake.gameObject.SetActive(marked);
                }
            }
            RefreshFinale(finaleEnabled,completed);
        }
        void BuildFind(FindView obj,FindKind kind)
        {
            var root=obj.Root;
            if(kind==FindKind.Chest)
            {
                WorkerToolModels.Scenery("SurveyCase",root);
                obj.Hinge=new GameObject("Deckelscharnier").transform;
                obj.Hinge.SetParent(root,false);
                obj.Hinge.localPosition=new Vector3(0,.069f,-.145f);
                var lid=WorkerToolModels.Scenery("SurveyLid",obj.Hinge).transform;
                lid.localPosition=-obj.Hinge.localPosition;
                obj.Marks=new Transform[3];
                for(int i=0;i<obj.Marks.Length;i++)
                {
                    var mark=WorkerToolModels.Scenery("MintCoin",root);
                    mark.SetActive(false); obj.Marks[i]=mark.transform;
                }
            }
            else if(kind==FindKind.Coins)
            {
                for(int j=0;j<4;j++)
                {
                    var coin=WorkerToolModels.Scenery("MintCoin",root).transform;
                    coin.localPosition=new Vector3((j-1.5f)*.023f,-.054f+.032f*j,.017f*j);
                    coin.localRotation=Quaternion.Euler(0,39*j,0);
                }
            }
            else if(kind==FindKind.Secret)
            {
                var seal=WorkerToolModels.Scenery("GrandSeal",root).transform;
                seal.localRotation=Quaternion.Euler(52,0,-9);
                seal.localScale=Vector3.one*1.25f;
            }
            else WorkerToolModels.Scenery("HeatVial",root);
        }
        public void SetPad(int slot,bool active,Vector3 pos,Vector3 normal,int tier,float fill,Vector3 course=default)
        {
            if(!pads.TryGetValue(slot,out var pad))
            {
                if(!active) return;
                pads.Add(slot,pad=MakePad(slot));
            }
            bool placing=active && (!pad.Placed || (pad.Foot-pos).sqrMagnitude>2.25f || pad.Normal!=normal);
            pad.Placed=active;
            bool visible=active || pad.Motion==PadMotion.Fold;
            if(pad.Root.gameObject.activeSelf!=visible) pad.Root.gameObject.SetActive(visible);
            if(!active) { if(pad.Rover!=null) pad.Rover.Engaged=false; return; }
            pad.Foot=pos; pad.Normal=normal.sqrMagnitude>.01f?normal.normalized:Vector3.up;
            if(course.sqrMagnitude>.01f && pad.Rover==null) pad.Rover=new Runner(pad.Root);
            if(pad.Rover!=null) pad.Rover.Guide(pos,course,placing);
            if(placing) { pad.NextGround=0; Array.Clear(pad.Extension,0,pad.Extension.Length); }
            if(fill>pad.Fill+.00001f && pad.Tier>=0)
            { pad.StrokeAt=Clock; pad.Phase=Mathf.Repeat(pad.Phase+18,360); }
            pad.Fill=Mathf.Clamp01(fill);
            if(pad.Motion==PadMotion.Rest && (pad.Rover==null || !pad.Rover.Rolling))
                pad.Root.SetPositionAndRotation(pos,Quaternion.FromToRotation(Vector3.up,pad.Normal));
            pad.Needle.localRotation=Quaternion.Euler(0,Mathf.Lerp(-70,70,pad.Fill),0);
            int bars=pad.Fill>=1?5:Mathf.Min(4,Mathf.CeilToInt(pad.Fill*5));
            if(pad.Bars!=bars)
            {
                pad.Bars=bars;
                WorkerToolModels.SetGauge(pad.Gauge,bars);
            }
            if(tier==pad.Tier) return;
            pad.Tier=tier;
            int level=tier>=4?2:tier>=2?1:0;
            for(int i=0;i<pad.Lamps.Length;i++) pad.Lamps[i].SetActive(i<=level);
            for(int i=0;i<pad.HeatSinks.Length;i++) pad.HeatSinks[i].SetActive(i<level);
        }
        Pad MakePad(int slot)
        {
            var p=new Pad { Root=new GameObject("Thermopresse "+(slot+1)).transform,Lamps=new GameObject[3],HeatSinks=new GameObject[2] };
            p.Root.SetParent(transform,false);
            WorkerToolModels.Scenery("PressSkirt",p.Root);
            p.Rotor=workshop.Turned("Pressenrotor",p.Root,Vector3.zero,Brass,24,0,.129f,.226f,.129f,.234f,.138f,.22f,.148f,0,.148f);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4;
                workshop.Turned("Pressenbolzen",p.Rotor,new Vector3(Mathf.Cos(a)*.215f,.147f,Mathf.Sin(a)*.215f),Graphite,6,0,0,.011f,0,.011f,.009f,0,.011f);
            }
            p.Motor=new GameObject("Motoraufnahme").transform;
            p.Motor.SetParent(p.Root,false);
            p.MotorRest=p.Motor.localPosition=Vector3.up*.145f;
            var head=WorkerToolModels.Scenery("PressHead",p.Motor);
            p.Gauge=head.GetComponentInChildren<MeshRenderer>();
            p.Wheel=WorkerToolModels.Scenery("PressValve",p.Motor).transform;
            p.Wheel.localPosition=new Vector3(0,.149f,.146f);
            p.Needle=new GameObject("Manometer").transform;
            p.Needle.SetParent(p.Root,false);
            p.Needle.localPosition=new Vector3(0,.176f,.254f);
            workshop.Part("Zeiger",PrimitiveType.Cube,new Vector3(0,0,.026f),new Vector3(.005f,.004f,.055f),Workshop.Coral,p.Needle);
            for(int i=0;i<p.Lamps.Length;i++)
                p.Lamps[i]=workshop.Part("Leistungsfenster",PrimitiveType.Sphere,new Vector3((i-1)*.046f,.132f,-.281f),new Vector3(.028f,.017f,.028f),Amber,p.Root);
            for(int i=0;i<p.HeatSinks.Length;i++)
            {
                var cooler=WorkerToolModels.Scenery("PressSink",p.Root);
                cooler.transform.localPosition=new Vector3(i==0?-.242f:.242f,.13f,0);
                p.HeatSinks[i]=cooler;
            }
            BuildPadClamps(p);
            return p;
        }
    }
}
