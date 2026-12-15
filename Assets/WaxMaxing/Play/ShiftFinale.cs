using System;
using System.Collections.Generic;
using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        FinaleSurvey finalSurvey;
        float liftedAt,finishedAt;
        WorkerStride localDouble;

        void StartFinalePresentation()
        {
            if(!playing || !digView || page==Page.Launch || page==Page.Finished) return;
            confirmClosingExit=false;
            if(!rehearsalView) Record("Gemeinsamer Start");
            motorYard?.Visible(false);
            var launchView=rehearsalView?rehearsalView:digView;
            var crew=new List<string>(net.PlayerIds);
            if(!crew.Contains(net.LocalPlayerId)) crew.Add(net.LocalPlayerId);
            foreach(var pair in peers)
                if(pair.Value.Model && economy.IsOnline(pair.Key) && !crew.Contains(pair.Key)) crew.Add(pair.Key);
            crew.Sort(StringComparer.Ordinal);
            rig.Overview(true);
            var body=rig.GetComponent<CharacterController>(); body.enabled=false;
            for(int i=0;i<crew.Count;i++)
            {
                var place=launchView.AssemblyPoint(i,crew.Count);
                var facing=Quaternion.Euler(0,180+(crew.Count==1 || crew.Count==3 && i==2?0:i%2==0?-12:12),0);
                if(crew[i]==net.LocalPlayerId)
                {
                    rig.transform.position=place;
                    var actor=new GameObject("Fachkraft am Startplatz");
                    actor.transform.SetPositionAndRotation(place,facing);
                    var hand=WorkerToolModels.BuildAvatar(site,actor.transform,localLook);
                    localDouble=actor.GetComponent<WorkerStride>();
                    WorkerToolModels.AttachTool(site,hand,selected);
                    var equipped=economy.Get(crew[i]);
                    WorkerRig.SetBackpack(site,localDouble.transform,equipped.JetSeconds>0,false,0,
                        equipped.Owns(WaxMaxing.Domain.UpgradeId.Updraft),equipped.Owns(WaxMaxing.Domain.UpgradeId.HoneyRack));
                }
                else if(peers.TryGetValue(crew[i],out var visitor) && visitor.Model)
                {
                    visitor.Duration=0;
                    visitor.Model.transform.SetPositionAndRotation(place,facing);
                }
            }
            sound.LiftOff(radio && radio.Station>=0?radio.Volume:0);
            liftedAt=Time.unscaledTime;
            SetPage(Page.Launch);
            launchView.BeginLaunch(crew.Count);
            RunLaunchCamera();
        }

        void RunLaunchCamera()
        {
            float t=Mathf.Clamp01((Time.unscaledTime-liftedAt)/9f);
            (rehearsalView?rehearsalView:digView).LaunchCamera(t,out var position,out var target);
            rig.Eye.transform.position=position;
            rig.Eye.transform.LookAt(target);
            var focus=t<.165f ? position : target;
            WatchLaunch(localDouble,focus,t);
            int i=0;
            foreach(var visitor in peers.Values) WatchLaunch(visitor.Stride,focus,t-.016f*++i);
            if(t>=1) SetPage(Page.Finished);
        }
        static void WatchLaunch(WorkerStride worker,Vector3 point,float progress)
        {
            if(!worker) return;
            worker.CrewPose(true,progress);
            worker.LookDirection(point-(worker.transform.position+Vector3.up*1.52f));
        }

        void LeavePresentation()
        {
            if(localDouble) Destroy(localDouble.gameObject);
            localDouble=null;
            if(digView) digView.EndLaunch();
            motorYard?.Visible(true);
            rig.Overview(false);
            rig.ResetToDeck();
            foreach(var visitor in peers.Values)
                if(visitor.Model)
                {
                    visitor.Duration=0;
                    visitor.Stride.CrewPose(false);
                    visitor.Model.transform.position=visitor.Feet;
                    visitor.Stride.LookDirection(Quaternion.Euler(visitor.AimPitch,visitor.AimYaw,0)*Vector3.forward);
                }
            SetPage(Page.Game);
            Send(Act.Recall);
        }

        string TargetBearing(WaxPoint target)
        {
            var offset=new Vector3(target.X,0,target.Z)-new Vector3(rig.transform.position.x,0,rig.transform.position.z);
            float dy=target.Y-rig.transform.position.y;
            if(offset.sqrMagnitude<1.6f)
            {
                if(Mathf.Abs(dy)<1.9f) return "Am Ziel   ·   Wachs lösen";
                return (dy>0?"Über dir":"Unter dir")+"   ·   noch "+DistanceInk(Mathf.Abs(dy));
            }
            float angle=Vector3.SignedAngle(rig.transform.forward,offset,Vector3.up);
            string dir=Mathf.Abs(angle)<23f?"voraus":Mathf.Abs(angle)>155f?"hinter dir":angle>0?"rechts":"links";
            return DistanceInk(offset.magnitude)+" "+dir+(Mathf.Abs(dy)<1.3f?"":"   ·   "+DistanceInk(Mathf.Abs(dy))+(dy>0?" höher":" tiefer"));
        }

        void FinalePanel()
        {
            if(Stage<5 || Racing || RaceRecap || finalSurvey==null || !finalSurvey.Revealed || economy.Completed) return;
            if(activeAward.Kind==Milestone.Ready && AwardVisible) return;
            int target=0;
            while(target<finalSurvey.ZonePercent.Length && finalSurvey.ZonePercent[target]>=100) target++;
            float x=canvasW-352,y=RightHudTop;
            WaxInterface.Panel(new Rect(x,y,330,116));
            Glyph(x+15,y+17,30,target==0?Sign.Person:target==1?Sign.Drop:Sign.Rocket,finalSurvey.Ready?SeaGlass:Brass);
            if(finalSurvey.Ready)
            {
                WaxLettering.Draw(WaxLabel.Startklar,new Rect(x+60,y+7,240,36),false);
                Write(x+60,y+42,252,24,economy.OnlineCount>1?ReadyCount+" / "+economy.OnlineCount+" bereit":"Alle drei Bereiche frei",small);
                WaxInterface.Rule(new Rect(x+17,y+70,295,1));
                Write(x+17,y+76,295,25,ActionHint("Ready")+"    "+(LocalReady?"Bereitschaft zurückziehen":
                    economy.OnlineCount>1?"Zum Start bereitmelden":"Schiff starten"),small);
                return;
            }
            if(target>=finalSurvey.ZonePercent.Length) return;
            WaxLettering.Draw((WaxLabel)((int)WaxLabel.Einstieg+target),new Rect(x+60,y+5,162,39),false);
            Write(x+229,y+11,81,27,(target+1)+" / 3",rightValue);
            Write(x+60,y+42,260,25,TargetBearing(finalSurvey.ZoneTargets[target]),small);
            int percent=finalSurvey.ZonePercent[target];
            Meter(new Rect(x+17,y+80,237,15),percent/100f);
            Write(x+259,y+73,51,27,percent+" %",rightValue);
        }
    }
}
