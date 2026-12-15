using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class DigSiteView
    {
        internal const float FindSeconds=1.34f, DockSeconds=.70f, EmptySeconds=.70f, FoldSeconds=.59f;

        public void ShowFind(int id)
        {
            if(!objects.TryGetValue(id,out var obj) || obj.Collected) return;
            obj.Collected=true; obj.OpenedAt=Clock;
            if(obj.Passenger)
            {
                var viewer=Camera.main;
                var toward=viewer?viewer.transform.position-obj.Root.position:Vector3.forward;
                var heading=Vector3.ProjectOnPlane(toward,Vector3.up).normalized;
                obj.Root.rotation=Quaternion.LookRotation(heading.sqrMagnitude<.01f?Vector3.forward:heading);
                obj.Passenger.Body.gameObject.SetActive(true);
            }
            obj.Root.gameObject.SetActive(true);
        }

        public void ShowPad(int slot,PadMotion motion,Vector3 receiver)
        {
            if(!pads.TryGetValue(slot,out var pad)) return;
            pad.Receiver=receiver;
            pad.Motion=motion; pad.ActionAt=Clock;
            pad.Root.gameObject.SetActive(true);
        }

        void BuildPadClamps(Pad p)
        {
            p.Clamps=new Transform[3]; p.Wax=new Transform[3];
            for(int i=0;i<3;i++)
            {
                float angle=i*120+25;
                var hinge=new GameObject("Spannhebel "+(i+1)).transform;
                hinge.SetParent(p.Root,false);
                hinge.localPosition=Quaternion.Euler(0,angle,0)*new Vector3(0,.09f,.266f);
                hinge.localRotation=Quaternion.Euler(0,angle,0);
                var arm=new GameObject("Klappschuh").transform;
                arm.SetParent(hinge,false);
                WorkerToolModels.Scenery("PressArm",arm);
                p.Clamps[i]=arm;
                var axis=hinge.localRotation*Vector3.forward*.369f;
                p.Shafts[i]=WorkerToolModels.Scenery("PressJack",p.Root).transform;
                p.Shafts[i].localPosition=axis+Vector3.up*.034f;
                p.Shoes[i]=WorkerToolModels.Scenery("PressShoe",p.Root).transform;
                p.Wax[i]=workshop.Turned("Ausgeworfener Wachsling",p.Root,Vector3.zero,
                    i==1?Workshop.Cream:Amber,7,0,-.042f,.062f,-.042f,.079f,-.03f,.078f,.039f,.054f,.05f,0,.05f);
                p.Wax[i].gameObject.SetActive(false);
            }
            p.Shafts[3]=WorkerToolModels.Scenery("PressScrew",p.Root).transform;
            p.Shafts[3].localPosition=Vector3.up*.053f;
            p.Shoes[3]=WorkerToolModels.Scenery("PressPlunger",p.Root).transform;
        }

        static void SetPressDepth(Pad p,float now,Quaternion orient,float deploy,float angle,float stroke)
        {
            // The saved mount remains fixed while the real mesh recedes under
            // each clamp. Only the rendered cylinders follow the work surface.
            if(now>=p.NextGround)
            {
                for(int i=0;i<4;i++)
                {
                    var start=p.Foot+orient*p.Shafts[i].localPosition+p.Normal*.103f;
                    p.Gap[i]=Physics.Raycast(start,-p.Normal,out var hit,3.33f,1<<9,QueryTriggerInteraction.Ignore)
                        ?Mathf.Max(.014f,hit.distance-.096f):Mathf.Min(1.86f,p.Gap[i]+.23f);
                }
                p.NextGround=now+.15f;
            }
            for(int i=0;i<4;i++)
            {
                bool centre=i==3;
                var shaft=p.Shafts[i];
                p.Extension[i]=Mathf.MoveTowards(p.Extension[i],p.Gap[i],Time.unscaledDeltaTime*3.7f);
                float depth=Mathf.Max(.002f,(p.Extension[i]+(centre?.032f*stroke:0))*deploy);
                shaft.localScale=new Vector3(1,depth,1);
                var shoe=p.Shoes[i];
                shoe.localPosition=shaft.localPosition-Vector3.up*depth;
                shoe.localScale=Vector3.one*Mathf.Clamp01(depth/.106f);
                if(centre) shaft.localRotation=shoe.localRotation=Quaternion.Euler(0,angle*2.7f,0);
            }
        }

        void Update()
        {
            if(Application.isBatchMode) return;
            float now=Clock;
            bool calm=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            foreach(var obj in objects.Values)
            {
                if(obj.OpenedAt>=0) PoseFind(obj,now-obj.OpenedAt,calm);
                else if(obj.Plumb && obj.Stake.gameObject.activeSelf)
                    obj.Plumb.localRotation=Quaternion.Euler(0,0,calm?0:Mathf.Sin(now*4.9f+obj.Sway)*9f);
            }
            foreach(var pad in pads.Values)
                if(pad.Root.gameObject.activeSelf) PosePad(pad,now,calm);
        }

        static float Ease(float from,float to,float age)
        { return Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,age)); }

        static void PoseFind(FindView obj,float age,bool calm)
        {
            if(obj.Passenger)
            {
                PoseCapsule(obj,age,calm);
                return;
            }
            if(obj.Reels!=null)
            {
                PoseLocker(obj,age,calm);
                if(!calm) age=Mathf.Max(0,age-1.76f);
            }
            float t=age/FindSeconds;
            float lift=Ease(.06f,.51f,t);
            float finish=Ease(.74f,1,t);
            if(obj.Hinge)
            {
                float open=Ease(.055f,.44f,t);
                float latch=calm?0:Mathf.Sin(Mathf.PI*Mathf.InverseLerp(0,.1f,t))*5f;
                float settle=calm?0:Mathf.Sin(Mathf.PI*Mathf.InverseLerp(.36f,.57f,t))*5f;
                obj.Hinge.localRotation=Quaternion.Euler(latch-106*open-settle,0,0);
                for(int i=0;i<obj.Marks.Length;i++)
                {
                    var mark=obj.Marks[i];
                    float rise=Ease(.23f+i*.044f,.64f+i*.047f,t);
                    mark.gameObject.SetActive(rise>0 && t<1);
                    mark.localScale=Vector3.one*(.68f*Mathf.Clamp01(rise*4));
                    mark.localPosition=new Vector3((i-1)*(.035f+.089f*rise),
                        .091f+rise*(calm?.135f:.34f-i*.034f)+.055f*finish,(i%2)*.023f);
                    mark.localRotation=Quaternion.Euler(68*rise,calm?0:rise*(38+i*32),14*(i-1));
                }
            }
            else
            {
                obj.Root.position=obj.Home+Vector3.up*(calm?.075f:.27f)*lift;
                obj.Root.rotation=obj.Facing*Quaternion.Euler(0,(calm?15:135)*lift,0);
            }
            obj.Root.localScale=Vector3.one*(1-finish);
            if(t>=1)
            {
                obj.Root.gameObject.SetActive(false);
                obj.OpenedAt=-1;
            }
        }

        static void PosePad(Pad p,float now,bool calm)
        {
            float age=now-p.ActionAt;
            var motion=p.Motion;
            float dock=motion==PadMotion.Dock?Ease(.04f,.48f,age/DockSeconds):1;
            float fold=motion==PadMotion.Fold?Ease(.03f,.89f,age/FoldSeconds):0;
            float kick=now-p.StrokeAt;
            float stroke=kick>=0 && kick<.25f?Mathf.Sin(kick*Mathf.PI/.25f):0;
            var orient=Quaternion.FromToRotation(Vector3.up,p.Normal);
            var home=p.Foot+p.Normal*((calm?.045f:.32f)*(1-dock)+.12f*fold);
            float suspension=0;
            if(p.Rover!=null && p.Rover.Rolling)
                suspension=p.Rover.Pose(now,ref home,ref orient,calm);
            var lifted=calm?home:Vector3.Lerp(home,p.Receiver,Ease(.27f,.98f,age/FoldSeconds)*fold*.6f);
            p.Root.SetPositionAndRotation(lifted,orient);
            p.Root.localScale=Vector3.one*Mathf.Lerp(1,.06f,fold);
            float latch=Mathf.Max(suspension,motion==PadMotion.Dock?1-Ease(.35f,.86f,age/DockSeconds):fold);
            for(int i=0;i<p.Clamps.Length;i++)
                p.Clamps[i].localRotation=Quaternion.Euler(-78*latch-(calm?0:5)*stroke*(1-latch),0,0);
            p.Rotor.localPosition=Vector3.up*(calm?0:.013f*stroke);
            p.Motor.localPosition=p.MotorRest+Vector3.up*(calm?0:.014f*stroke);
            p.Rotor.localRotation=Quaternion.Euler(0,p.Phase-(calm?0:18)*(1-Ease(0,.25f,kick)),0);
            float rotation=p.Phase-18*(1-Mathf.Clamp01(kick/.25f));
            if(suspension<1) SetPressDepth(p,now,orient,1-latch,calm?0:rotation,calm?0:stroke);
            p.Wheel.localRotation=Quaternion.Euler(0,0,calm?0:-rotation*4);
            for(int i=0;i<p.Wax.Length;i++)
            {
                var wax=p.Wax[i];
                float travel=Mathf.InverseLerp(i*.105f,.49f+i*.105f,age);
                bool show=motion==PadMotion.Empty && travel>0 && travel<1;
                if(wax.gameObject.activeSelf!=show) wax.gameObject.SetActive(show);
                if(!show) continue;
                var start=p.Foot+orient*new Vector3((i-1)*.065f,.20f,.12f);
                var end=calm?start+p.Normal*.15f:p.Receiver;
                wax.position=Vector3.Lerp(start,end,Ease(0,1,travel))+
                    p.Normal*Mathf.Sin(travel*Mathf.PI)*(calm?.035f:.22f);
                wax.localScale=Vector3.one*(Ease(0,.15f,travel)*(1-Ease(.71f,1,travel)));
                wax.localRotation=Quaternion.Euler(13,18+i*37+(calm?0:110)*travel,i*17);
            }
            if(motion==PadMotion.Dock && age>=DockSeconds || motion==PadMotion.Empty && age>=EmptySeconds ||
               motion==PadMotion.Fold && age>=FoldSeconds)
            {
                p.Motion=PadMotion.Rest;
                if(!p.Placed) p.Root.gameObject.SetActive(false);
            }
        }
    }
}
