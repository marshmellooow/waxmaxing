using System;
using System.Collections.Generic;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        struct TracePoint { public Vector3 Position; public float Time; public int Tool,Roll; }
        readonly Dictionary<string,TracePoint> previousCut=new Dictionary<string,TracePoint>();
        readonly Vector3[] flowers=new Vector3[Economy.GroveCount*Economy.BlossomsPerGrove];
        readonly byte[] shownBlooms=new byte[Economy.GroveCount];
        GoldGarden garden;
        int blossomRevision;
        float refreshBlossoms;
        int lastStamps;
        Page orderReturn;
        int trackedOrder=-1;
        float goldAt=-40,chargeAt=-40,gainAt=-40,gainStart=-40,refusalAt=-40;
        int gainAmount,gainMaterial,lastCharge;
        int lastRush;
        float rushAt=-40;
        float regainedAt=-40,recoveredFuel;
        bool gainSweep;
        string orderNotice;
        int streakCount;
        int gainBlooms;
        PostBee guide;
        WaxFilaments melt;
        WaxRails rails;
        float skidSpray;
        float streakAt=-40;
        bool GoldEnabled => Stage>=6 && economy!=null && field!=null && field.Dunes;

        void EndGold()
        {
            ClearMotors();
            padPickedAt=-20;
            if(talking!=null) EndTalk();
            if(postStage) LeaveFleet();
            if(turntable) LeaveStudio();
            friends=null;
            CloseShoulder();
            DropSprint();
            previousCut.Clear();
            Array.Clear(curls,0,curls.Length); caughtAt=-10;
            if(garden) { garden.gameObject.SetActive(false); Destroy(garden.gameObject); }
            garden=null;
            guide=null;
            melt=null;
            rails=null; skidSpray=0;
            FreeMap();
            chartSource=null; leaf=BookPart.Orders; waypoint=null; markedLocker=null;
            buildGoal=null;
            ClearSurvey();
            ClearMilestones();
            ResetRolling();
            gainAt=goldAt=chargeAt=streakAt=refusalAt=rushAt=-40;
            gainAmount=gainBlooms=streakCount=0;
            breakAt=-40; brokenWeight=0;
            sunAt=-40; sunYield=0;
            trackedOrder=-1;
        }

        void BindGold()
        {
            EndGold();
            if(!GoldEnabled) return;
            lastStamps=economy.Stamps;
            RestoreBuildGoal();
            RevierHonours();
            regainedAt=-40;
            previousPhase=economy.Phase;
            ReadMilestones();
            pendingPlan=economy.UpcomingPlan();
            ReadRecord();
            site.HangSeals(lastStamps);
            lastCharge=economy.Get(net.LocalPlayerId).Momentum;
            lastRush=economy.Get(net.LocalPlayerId).GoldenCuts;
            rig.WindGauge(lastCharge,lastRush>0);
            blossomRevision=-1; refreshBlossoms=0;
            var random=new System.Random(unchecked(field.Seed*45793+165887));
            for(int i=0;i<Economy.GroveCount;i++)
            {
                // Three pressed wax blossoms grow together. The first is visible from
                // the deck. Other trios are distributed over the entire 100 x 60 m field.
                float x=(i%6+(float)random.NextDouble()*.57f+.215f)*100/6;
                float z=(i/6+(float)random.NextDouble()*.58f+.21f)*15;
                if(i==0) { x=4.97f; z=1.48f; }
                if(i==1) { x=10.6f; z=7.8f; }
                if(i==6) { x=5.1f; z=13.4f; }
                if(i==7) { x=20.1f; z=13.6f; }
                if(i==2) { x=24.6f; z=5.3f; }
                float turn=i==0?.1f:(float)random.NextDouble()*Mathf.PI*2;
                shownBlooms[i]=(byte)economy.Picked(i);
                for(int j=0;j<3;j++)
                {
                    float a=turn+j*Mathf.PI*2/3;
                    float px=x+Mathf.Cos(a)*.59f,pz=z+Mathf.Sin(a)*.49f;
                    flowers[i*3+j]=new Vector3(px,FindGround(px,pz),pz);
                }
            }
            if(!Application.isBatchMode)
            {
                garden=new GameObject("Bernsteinblüten der Goldschicht").AddComponent<GoldGarden>();
                garden.transform.SetParent(site.transform,false);
                garden.Plant(flowers,shownBlooms,field.Seed,rig.transform);
                guide=garden.gameObject.AddComponent<PostBee>();
                RestorePilot();
                RestoreViewChoices();
                if(!trial) OpenYard();
                DressValley();
                guide.Follow(flowers,economy,rig.transform.position,false,null,StillWax);
            }
        }

        void SkateFrame()
        {
            if(!garden || !playing || page!=Page.Game || StillWax) return;
            void TrailFor(string id,Vector3 feet,Vector3 forward,float brake)
            {
                if(!rails)
                {
                    rails=new GameObject("Kufenspuren").AddComponent<WaxRails>();
                    rails.transform.SetParent(garden.transform,false);
                }
                rails.Print(id,feet,forward,brake);
            }
            if(rig.SkateSpeed>.19f)
            {
                TrailFor(net.LocalPlayerId,rig.transform.position,rig.SkateDirection,rig.SlideBrake);
                if(rig.SlideBrake>.57f && rig.SkateSpeed>2.7f && Time.time>=skidSpray && QualitySettings.GetQualityLevel()>0)
                {
                    skidSpray=Time.time+.135f;
                    garden.Skid(rig.transform.position,rig.SkateDirection,rig.SkateSpeed);
                }
            }
            foreach(var pair in peers)
            {
                var v=pair.Value;
                if(!v.Model || !v.Stride || v.Stride.GlideWeight<.5f || (v.Feet-rig.transform.position).sqrMagnitude>26*26) continue;
                TrailFor(pair.Key,v.Model.transform.position,v.Model.transform.forward,0);
            }
        }

        int ClosestBloom(Vector3 at,float radius)
        {
            float best=radius*radius;
            int result=-1;
            for(int i=0;i<flowers.Length;i++)
            {
                if((economy.Picked(i/3)&(1<<(i%3)))!=0) continue;
                var point=flowers[i];
                float dx=at.x-point.x,dz=at.z-point.z;
                float flat=dx*dx+dz*dz;
                if(flat>=best) continue;
                float dy=FindGround(point.x,point.z)-at.y;
                float d=flat+dy*dy*.55f;
                if(d<best && Mathf.Abs(dy)<.75f) { result=i; best=d; }
            }
            return result;
        }

        int RegisterCut(string id,WaxCutResult hit,bool sweep,int nominal,float clock,Vector3 aim,int tool,bool roll)
        {
            if(!GoldEnabled) return 0;
            var at=new Vector3(hit.X,hit.Y,hit.Z);
            if(sweep) economy.SpendSweep(id,roll && hit.MilliWu>0);
            if(hit.MilliWu<=0)
            {
                if(sweep) previousCut.Remove(id);
                return 0;
            }
            int segments=0;
            if(!sweep)
            {
                bool sliding=false;
                if(previousCut.TryGetValue(id,out var previous))
                {
                    var path=Vector3.ProjectOnPlane(at-previous.Position,aim);
                    float age=clock-previous.Time;
                    sliding=age<.56f && path.sqrMagnitude>.0072f && path.sqrMagnitude<1.6f;
                    if(!trial && economy.Sweeps>0)
                        segments=RollingPass.Advance(previous.Roll,age,sliding,previous.Tool==tool);
                }
                economy.WindUp(id,hit.MilliWu,nominal,sliding);
            }
            previousCut[id]=new TracePoint{Position=at,Time=clock,Tool=tool,Roll=segments};
            int bloom=ClosestBloom(at,sweep?.85f:.47f);
            if(bloom>=0) economy.PickBlossoms(id,bloom/3,sweep?7:1<<(bloom%3));
            return roll?RollingPass.Released:segments;
        }

        void GoldFrame()
        {
            if(!GoldEnabled) return;
            RevierHonours();
            if(buildGoal!=null && economy.Has(net.LocalPlayerId,buildGoal.Id)) SetBuildGoal(null);
            float now=Time.unscaledTime;
            if(!trial && economy.Stamps>lastStamps)
            {
                int count=economy.Stamps-lastStamps;
                bool firstDie=lastStamps<2 && economy.Stamps>=2;
                bool secondDie=lastStamps<5 && economy.Stamps>=5;
                bool padPost=lastStamps<Economy.PadFreightStamps && economy.Stamps>=Economy.PadFreightStamps;
                orderNotice=padPost?"Talpost für Abbau-Pads":secondDie?"Kurier und Talpost bereit":firstDie?"Schwungrad freigeschaltet":
                    count==1?"Auftrag erfüllt  ·  +1 Stempel":"Aufträge erfüllt  ·  +"+count+" Stempel";
                goldAt=now; sound.Cue("order");
                if(padPost) Teach(Lesson.PressPost);
                else if(secondDie) Teach(Lesson.Freight);
                else if(firstDie) Teach(Lesson.Imprint);
                site.HangSeals(economy.Stamps);
                Record("Auftrag",0,economy.Stamps.ToString());
            }
            lastStamps=economy.Stamps;
            if(!trial) { SurveyFrame(); UpdatePlumb(); TrackDestination(); PilotFrame(); if(!Application.isBatchMode) WarmMap(); }
            if(garden) DressValley();
            int charge=economy.Get(net.LocalPlayerId).Momentum;
            if(charge>=100 && lastCharge<100)
            {
                chargeAt=now;
                sound.Cue("ready");
            }
            lastCharge=charge;
            int rush=economy.Get(net.LocalPlayerId).GoldenCuts;
            if(rush>lastRush)
            {
                rushAt=now;
                sound.Cue("goldrush");
                Record("Goldrausch",0,rush.ToString());
            }
            lastRush=rush;
            UpdateRolling();
            rig.WindGauge(charge,rush>0);
            CurlFrame(page==Page.Game || networked ? Time.unscaledDeltaTime : 0);
            if(!garden) return;
            AdvanceSprint(Time.unscaledDeltaTime);
            var pack=economy.Get(net.LocalPlayerId);
            if(showBee && (!trial || Racing))
            {
                Vector3? goal=Racing?raceTarget:waypoint;
                if(!goal.HasValue && GuidedTutorialActive && TutorialTarget(out var lessonTarget,out _)) goal=lessonTarget;
                if(!goal.HasValue && !GuidedTutorialActive && FirstUpgradeReady(pack)) goal=Workshop.Terminal;
                if(!goal.HasValue && !trial && !GuidedTutorialActive && !Racing) goal=pilotLead;
                guide.Follow(flowers,economy,rig.transform.position,!FollowingRoute && (pack.Inventory>=pack.Capacity || FirstLoadDue(pack)),goal,StillWax);
            }
            bool ground=field.Revision!=blossomRevision && now>=refreshBlossoms;
            if(ground) { refreshBlossoms=now+.17f; blossomRevision=field.Revision; }
            for(int i=0;i<Economy.GroveCount;i++)
            {
                int bits=economy.Picked(i);
                if(bits==shownBlooms[i] && !ground) continue;
                for(int j=0;j<3;j++)
                {
                    int flag=1<<j,index=3*i+j;
                    if((bits&flag)!=0)
                    {
                        if((shownBlooms[i]&flag)==0) garden.Harvest(index,StillWax);
                        continue;
                    }
                    var p=flowers[index];
                    if(ground) { p.y=FindGround(p.x,p.z); flowers[index]=p; garden.Place(index,p); }
                }
                shownBlooms[i]=(byte)bits;
            }
        }

        void GoldContact(string id,Vector3 at,int material,int tool,int amount,bool sweep,int blooms)
        {
            if(!GoldEnabled) return;
            if(sweep && amount>0 && id.Length>0 && economy.Has(id,UpgradeId.Updraft))
            {
                var user=economy.Get(id);
                if(id==net.LocalPlayerId)
                {
                    float gained=rig.CatchUpdraft(user);
                    if(gained>.15f && !Application.isBatchMode)
                    {
                        regainedAt=Time.unscaledTime;
                        recoveredFuel=gained;
                        sound.Cue("updraft");
                    }
                }
                else if(owner && peers.TryGetValue(id,out var pilot))
                    pilot.JetLeft=user.Refuel(pilot.JetLeft);
            }
            if(Application.isBatchMode) return;
            if(id.Length==0) { sound.PressPulse(at,rig.Eye.transform.position); return; }
            bool local=id==net.LocalPlayerId;
            if(tool>=4 && amount>0)
            {
                if(local) sound.Liquid(material,amount,sweep);
                if(garden && !StillWax && (rig.Eye.transform.position-at).sqrMagnitude<17*17)
                {
                    Transform receiver=local?(shoulderShown?localBody?.Tool:rig.EquippedGrip(tool)):
                        peers.TryGetValue(id,out var worker)?worker.Tool:null;
                    if(receiver && receiver.gameObject.activeInHierarchy)
                    {
                        if(!melt)
                        {
                            melt=new GameObject("Schmelzfäden").AddComponent<WaxFilaments>();
                            melt.transform.SetParent(garden.transform,false);
                        }
                        melt.Draw(at,receiver,tool,material,amount,sweep);
                    }
                }
            }
            if(sweep)
            {
                if(garden) garden.Fan(at,material,StillWax,ContactSource(id)??at-Vector3.forward);
                if(peers.TryGetValue(id,out var peer) && peer.Stride) peer.Stride.ConfirmSweep();
            }
            if(!local) return;
            gamepad.Impact(sweep?.51f:tool>=4?.25f:.12f,sweep?.36f:tool==3?.045f:.162f,sweep?.175f:.061f);
            if(shoulderShown && localBody?.Stride)
            {
                if(sweep) localBody.Stride.ConfirmSweep();
                else localBody.Stride.ConfirmStroke(tool);
            }
            float now=Time.unscaledTime;
            if(sweep) { rig.ConfirmFan(); sound.Cue("fan"); Record("Fächerschnitt",amount); }
            if(blooms>0) { sound.Cue(blooms>1?"chord":"bloom"); Record("Wachsblüte",0,blooms.ToString()); }
            if(amount<=0) return;
            if(!trial) { TallyCut(amount,sweep); SurveyHit(at,material); }
            if(!sweep && garden && !StillWax && !trial)
                garden.Collect(at,material,tool,amount,lastRush>0);
            if(trial) echoAction|=(byte)(sweep?4:2);
            TakeRing(at,amount,sweep);
            // Contact happens in the hand's LateUpdate. Latch its score now, even
            // when the next input frame arrives several samples later.
            if(trial) RecordTrialPose();
            if(now-streakAt>.85f) streakCount=0;
            streakAt=now;
            streakCount=Mathf.Min(999,streakCount+1);
            if(now-gainAt>.42f || now-gainStart>1.3f || sweep || material!=gainMaterial)
            {
                gainStart=now; gainSweep=sweep; gainAmount=0; gainBlooms=0;
            }
            gainAt=now; gainAmount+=amount; gainMaterial=material; gainBlooms+=blooms;
            rig.ContactImpulse(tool,sweep);
            sound.CutSucceeded();
        }

        void TryFan()
        {
            var a=economy.Get(net.LocalPlayerId);
            if(!economy.CanSweep(a.Id)) { Say("Schwung sammeln · beim Schaben seitlich ziehen."); return; }
            if(a.Inventory>=a.Capacity && selected!=3) { Say("Tasche voll. Der Schwung bleibt erhalten."); return; }
            rig.RequestFan();
        }
        void FanFromHand(int tool)
        {
            if(playing && page==Page.Game && tool==selected && GoldEnabled) Send(Act.Fan,tool);
        }
        void ToggleOrders()
        {
            if(page==Page.Orders) SetPage(orderReturn);
            else if(GoldEnabled && (page==Page.Game || page==Page.Pause))
            { orderReturn=page; leaf=Racing || RaceRecap?BookPart.Sprint:BookPart.Orders; SetPage(Page.Orders); }
        }
        void ToggleOrdersKey(bool map)
        {
            if(page!=Page.Orders || map==(leaf==BookPart.Map)) ToggleOrders();
            if(page==Page.Orders) leaf=map?BookPart.Map:BookPart.Orders;
        }
    }
}
