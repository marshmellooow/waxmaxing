using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        sealed class Trail
        {
            public readonly string Name,Style,Equipment;
            public readonly int Seed,Tool,Print;
            public readonly Vector2[] Gates;
            public readonly UpgradeId[] Kit;
            public Trail(string name,string style,string equipment,int seed,int tool,int print,UpgradeId[] kit,params Vector2[] gates)
            {
                Name=name; Style=style; Equipment=equipment; Seed=WaxField.DuneSeed(seed);
                Tool=tool; Print=print; Kit=kit; Gates=gates;
            }
        }

        static readonly Trail[] Trails={
            new Trail("Kesselrunde","Einstieg   ·   weite Kurven","Handschaber & Laufschuhe",41702,1,0,
                new[]{UpgradeId.Scraper,UpgradeId.Run1,UpgradeId.Edge1,UpgradeId.Reach1},
                new Vector2(4.65f,3.2f),new Vector2(7,7),new Vector2(11,10),new Vector2(15,12),
                new Vector2(19,13),new Vector2(23,16),new Vector2(26,20),new Vector2(27,25),
                new Vector2(26,30),new Vector2(23,34),new Vector2(19,36),new Vector2(14,36),
                new Vector2(10,34),new Vector2(7,31),new Vector2(6,27),new Vector2(7,23),
                new Vector2(9,19),new Vector2(10,15),new Vector2(8,12),new Vector2(4,10),
                new Vector2(2,7),new Vector2(2,3.5f)),
            new Trail("Höhenpost","Flug   ·   lange Geraden","Heißklinge & Jetpack",72359,4,3,
                new[]{UpgradeId.HotTool,UpgradeId.Run2,UpgradeId.Jump2,UpgradeId.Jet2,UpgradeId.Reach3,UpgradeId.Edge2},
                new Vector2(5,4),new Vector2(11,12),new Vector2(21,17),new Vector2(32,18),
                new Vector2(44,16),new Vector2(55,12),new Vector2(67,9),new Vector2(79,12),
                new Vector2(89,19),new Vector2(94,31),new Vector2(90,44),new Vector2(79,52),
                new Vector2(67,54),new Vector2(54,50),new Vector2(43,42),new Vector2(33,34),
                new Vector2(22,31),new Vector2(11,33),new Vector2(4,27),new Vector2(3,16)),
            new Trail("Glutspur","Drift   ·   enge Kehren","Breite Flamme & Gleitwachs",30795,5,1,
                new[]{UpgradeId.Flame,UpgradeId.Run3,UpgradeId.Jump1,UpgradeId.WideFlame,UpgradeId.FinalHeat,UpgradeId.Reach2},
                new Vector2(5,3),new Vector2(10,7),new Vector2(17,8),new Vector2(22,5),new Vector2(29,3),
                new Vector2(36,6),new Vector2(38,13),new Vector2(34,19),new Vector2(27,21),new Vector2(22,26),
                new Vector2(23,33),new Vector2(29,37),new Vector2(36,39),new Vector2(39,45),new Vector2(36,52),
                new Vector2(29,55),new Vector2(21,52),new Vector2(17,45),new Vector2(10,43),new Vector2(4,38),
                new Vector2(5,31),new Vector2(12,27),new Vector2(15,20),new Vector2(10,15),new Vector2(3,12),new Vector2(2,6))
        };
        bool trial,showEcho=true,trialSaved;
        int trailNumber,echoFrame,echoPoints;
        byte echoAction;
        TrialEcho recording,bestLine;
        TrialSplits otherSplits;
        readonly System.Collections.Generic.List<Vector2> currentGates=new System.Collections.Generic.List<Vector2>(64);
        float lastGateAt;
        readonly TrialEcho[] lines=new TrialEcho[Trails.Length];
        Visitor echo;
        Material echoLight;
        float ghostOpacity;
        Trail Track => Trails[trailNumber];
        string TrialPath(int i) => Path.Combine(profile,"Zeitrennen-"+(i+1)+".wmr");

        void ClearTrial()
        {
            CloseRun();
            if(cup!=null)
            {
                LeavePodium();
                rig.SetLook(localLook);
                cup=null;
            }
            if(echo?.Model) { echo.Model.SetActive(false); Destroy(echo.Model); }
            if(echoLight) Destroy(echoLight);
            echo=null; echoLight=null; recording=bestLine=opponentLine=null;
            otherSplits=null; currentGates.Clear(); lastGateAt=-10;
            echoPoints=0; echoFrame=-1; echoAction=0;
            trial=false;
        }

        void OpenTrials()
        {
            if(trial) EndSession();
            if(playing) return;
            cup=null;
            for(int i=0;i<Trails.Length;i++)
                lines[i]=TrialEcho.Load(TrialPath(i),i,Trails[i].Seed);
            ReadOpponents();
            SetPage(Page.Trails);
        }

        async void BeginTrial(int number)
        {
            if(number<0 || number>=Trails.Length ||
                !(page==Page.Trails || page==Page.TrailResult || page==Page.TrailPause)) return;
            var contest=cup;
            if(trial) EndSession();
            if(playing || lease!=null) return;
            cup=contest;
            if(cup!=null && cup.Complete) cup=new WorkshopCup(cup.Count);
            trailNumber=number;
            int attempt=++loadGeneration,seed=Track.Seed;
            SetPage(Page.Loading);
            LoadStep(Track.Name,"Strecke gießen",0,3);
            try
            {
                await Task.Yield();
                if(attempt!=loadGeneration) return;
                var next=await Task.Run(()=>NewField(seed));
                if(attempt!=loadGeneration || !this) return;
                LoadStep(Track.Name,"Leihausrüstung anlegen",1,3);
                trial=true; owner=true; networked=false;
                var funds=new Economy(net.LocalPlayerId,Stage);
                var a=funds.Get(net.LocalPlayerId);
                foreach(var kit in Track.Kit) a.Upgrades|=ShopCatalog.Flag(kit);
                a.Momentum=100;
                SetWorld(next,funds);
                playing=true; sequence=0;
                if(cup!=null) rig.SetLook(CupUniforms[cup.Finished]);
                teachPlayer=false; tutorialStep=TutorialStep.Skipped;
                context=""; noticeUntil=0;
                rig.Overview(false); rig.ResetToDeck(); Equip(Track.Tool);
                LoadStep(Track.Name,"Startlinie einrichten",2,3);
                await Task.Yield();
                if(attempt!=loadGeneration || !this) return;
                DropSprint();
                sprint=new ExpressShift();
                course=0;
                currentGates.Clear(); lastGateAt=-10;
                var light=new GameObject("Zielring im Zeitrennen");
                light.transform.SetParent(garden.transform,false);
                lap=light.AddComponent<ExpressRing>();
                NextGate();
                // Every competitor chases exactly the same pre-cup ghost.
                bestLine=lines[trailNumber];
                opponentLine=showEcho?Challenger(trailNumber):null;
                otherSplits=opponentLine==null?null:new TrialSplits(opponentLine);
                recording=new TrialEcho();
                if(opponentLine!=null) SpawnEcho(a);
                SetPage(Page.Game);
                guide.Follow(flowers,economy,rig.transform.position,false,raceTarget,StillWax);
                sound.Cue("count");
            }
            catch(Exception e)
            {
                if(attempt!=loadGeneration) return;
                Debug.LogException(e);
                if(trial) EndSession();
                cup=null;
                SetPage(Page.Trails); Say("Die Strecke konnte nicht starten. "+e.Message);
            }
        }

        // Each lap moves to the next strip of wax. When previous cuts expose
        // a hard layer the next reachable point is selected in a fixed order.
        Vector2 LaneGate(int index)
        {
            int length=Track.Gates.Length,turn=index/length;
            var gate=Track.Gates[index%length];
            if(turn>0)
            {
                float a=turn*2.399963f;
                gate+=new Vector2(Mathf.Sin(a),Mathf.Cos(a))*Mathf.Min(.89f,.45f+.16f*turn);
            }
            return gate;
        }

        void NextGate()
        {
            var a=economy.Get(net.LocalPlayerId);
            var p=LaneGate(course);
            float y=0;
            Vector2 point=p;
            for(int tryAt=0;tryAt<60;tryAt++)
            {
                if(tryAt>0)
                    point=p+new Vector2(Mathf.Cos(tryAt*2.4f),Mathf.Sin(tryAt*2.4f))*(.28f*Mathf.Sqrt(tryAt));
                if(TrialPoint(point.x,point.y,a,out y)) break;
                if(tryAt==59) { point=p; y=FindGround(p.x,p.y); }
            }
            raceTarget=new Vector3(point.x,y,point.y);
            currentGates.Add(point);
            if(course>0) lastGateAt=(float)sprint.Elapsed;
            course++;
            lap.Place(raceTarget,FindGround,true);
            lap.Direction(LaneGate(course)-point);
            lap.Track(sprint.Elapsed,sprint.Multiplier,StillWax,true);
            trackRevision=field.Revision;
        }

        void TrialInput()
        {
            if(Reviewing) { FilmKeys(); return; }
            if(cup!=null && page==Page.TrailResult)
            {
                if(CancelKey)
                {
                    if(cup.Complete) OpenTrials();
                    else cupExit=!cupExit;
                }
                else if(!cupExit && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) BeginTrial(trailNumber);
                return;
            }
            if(CancelKey)
            {
                if(page==Page.TrailResult) { OpenTrials(); return; }
                if(cupExit) { cupExit=false; return; }
                SetPage(page==Page.Game?Page.TrailPause:Page.Game);
            }
            else if(page==Page.TrailResult && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            { BeginTrial(trailNumber); return; }
            bool active=page==Page.Game;
            var me=economy.Get(net.LocalPlayerId);
            bool before=sprint.Active;
            rig.Drive(me.TravelSpeed,active && before,active,me.JumpHeight,me.JetSeconds,before && trailNumber==2);
            if(!active) return;
            surface.SetFocus(rig.transform.position,rig.Eye.transform.position+rig.Eye.transform.forward*2);
            field.AdvanceHeat(Time.unscaledDeltaTime);
            GoldFrame();
            if(!Racing) return;
            if(Tapped("View")) ToggleShoulder();
            if(sprint.Active) ReadWorkKeys(!before);
        }

        void SpawnEcho(PlayerAccount a)
        {
            echo=new Visitor{Look=opponent==0?localLook:StaffLooks[opponent]};
            BuildVisitor(echo,StaffModel(opponent));
            echo.Model.name=opponent==0?"Deine Rekordspur":RivalNames[opponent];
            PoseEquipment(echo,a,Track.Tool,false);
            echoLight=new Material(Resources.Load<Shader>("TrailEcho")){name="Rekordspur"};
            echoLight.SetFloat("_Opponent",opponent);
            foreach(var part in echo.Model.GetComponentsInChildren<Renderer>(true))
            {
                part.sharedMaterial=echoLight;
                part.shadowCastingMode=ShadowCastingMode.Off;
                part.receiveShadows=false;
            }
            echo.Model.SetActive(false);
        }

        void RecordTrialPose()
        {
            if(sprint.Elapsed<0 || recording==null) return;
            var aim=rig.Eye.transform.eulerAngles;
            recording.Record(sprint.Elapsed,new TrialEcho.Pose{
                Feet=rig.transform.position,Yaw=aim.y,Pitch=Mathf.DeltaAngle(0,aim.x),
                Score=sprint.Points,Actions=(byte)((rig.Thrusting?1:0)|echoAction)
            });
            echoAction=0;
        }

        void TraceTrial()
        {
            if(sprint.Elapsed<0 || recording==null) return;
            RecordTrialPose();
            if(echo==null) return;
            var pose=opponentLine.At(sprint.Elapsed,out int frame);
            echoFeet=pose.Feet;
            echoPoints=pose.Score;
            float d=Vector3.Distance(rig.transform.position,pose.Feet);
            bool visible=d>.7f && d<67 && !sprint.Finished;
            if(visible!=echo.Model.activeSelf) echo.Model.SetActive(visible);
            if(visible)
            {
                ghostOpacity=Mathf.SmoothStep(0,1,(d-.7f)/.85f)*Mathf.Clamp01((67-d)*.1f);
                echoLight.SetFloat("_Visibility",ghostOpacity);
                echo.Model.transform.SetPositionAndRotation(pose.Feet,Quaternion.Euler(0,pose.Yaw,0));
                echo.Stride.AimGrip(pose.Pitch);
                echo.Stride.LookDirection(Quaternion.Euler(pose.Pitch,pose.Yaw,0)*Vector3.forward);
                echo.Stride.Jetting((pose.Actions&1)!=0);
                if(echoFrame!=frame)
                {
                    if((pose.Actions&4)!=0) echo.Stride.ConfirmSweep();
                    else if((pose.Actions&2)!=0) echo.Stride.ConfirmStroke(Track.Tool);
                }
            }
            echoFrame=frame;
        }

        // The translucent headgear has many overlapping surfaces. Fade it
        // before it passes across the boom between the camera and local body.
        void ClearTrialView()
        {
            if(!Racing || !echoLight || echo==null || !echo.Model.activeSelf || !shoulderShown) return;
            Vector3 eye=rig.Eye.transform.position;
            Vector3 body=rig.transform.position+Vector3.up*.99f;
            Vector3 ray=body-eye;
            Vector3 near=echoFeet+Vector3.up*1.22f-eye;
            float along=Vector3.Dot(ray,near)/Mathf.Max(.01f,ray.sqrMagnitude);
            float gap=(near-ray*Mathf.Clamp01(along)).magnitude;
            float fade=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.82f,1.59f,gap));
            echoLight.SetFloat("_Visibility",ghostOpacity*fade);
        }

        void FinishTrial()
        {
            if(cup!=null)
            {
                if(!cup.Submit(cup.Finished,sprint)) throw new InvalidOperationException("Ungültige Pokalfahrt.");
                SetPage(Page.TrailResult);
                SetPodium();
                return;
            }
            trialSaved=true;
            if(sprint.Points>=ExpressShift.Silver) Award(RaceHat);
            if(sprint.Points>(bestLine?.Score??0))
            {
                recordBeaten=true;
                lines[trailNumber]=recording;
                try { recording.Save(TrialPath(trailNumber),trailNumber,Track.Seed); }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
                {
                    trialSaved=false;
                    Debug.LogWarning("Rekordfahrt nicht gespeichert. "+e.Message);
                }
            }
            SetPage(Page.TrailResult);
        }
    }
}
