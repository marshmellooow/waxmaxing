using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        MotorWorks motorWorks=new MotorWorks();
        MotorYard motorYard;
        int garageSlot,watchSlot=-1,waitingForWheel=-1,lastStick=-1;
        MotorJob garageJob=MotorJob.Quarry;
        readonly int[] garageTargets={MotorCommand.Point(130,100),MotorCommand.Point(305,102),MotorCommand.Point(203,175)};
        int cancelSlot=-1;
        float cancelUntil,wheelDeadline,sendStickAt,orbit,tilt,zoom=1,watchYaw,watchTilt,orbitIdle;
        float motorCameraHeight;
        int lastMotorPhase=-1,lastMotorGrade;
        bool watchOnly,fromAbove,haveMotorFrame,hadPilot,wasBoosting,wasFull,wasBlocked;
        int previousFlow,previousGates;
        bool followingLine;
        Vector3 motorAim,footLocal;
        Quaternion footTurn;
        float footFov;
        readonly int[] observedRuns=new int[3];
        readonly long[] sampledWax=new long[3];
        readonly float[] motorRate=new float[3];
        float sampledAt;
        string garageMessage="";
        float garageMessageUntil;
        Transform motorView=>motorYard!=null && watchSlot>=0?motorYard.At(watchSlot):null;
        bool MotorActive=>economy!=null && economy.MotorPool &&
            (economy.Motor(0).Busy || economy.Motor(1).Busy || economy.Motor(2).Busy);

        void ClearMotors()
        {
            RestoreMotorEye();
            if(rig && watchSlot>=0) rig.ShowHands(true);
            if(motorYard!=null) motorYard.Dispose();
            motorYard=null;
            surveySource=null; surveyedKey=-1;
            motorWorks=new MotorWorks();
            motorWorks.Purchased=AutomaticPurchase;
            watchSlot=waitingForWheel=cancelSlot=lastMotorPhase=-1;
            garageSlot=lastMotorGrade=0;
            motorHelp=fleetHelp=garage3D=false; garageBlend=0; driveWaypoint=null;
            garageJob=MotorJob.Quarry;
            garageTargets[0]=MotorCommand.Point(130,100);
            garageTargets[1]=MotorCommand.Point(305,102);
            garageTargets[2]=MotorCommand.Point(203,175);
            garageMessageUntil=0; sampledAt=0; hadPilot=false;
            showExtraction=draftPlan=false; lastPlanStatus=PlanStatus.None;
            for(int i=0;i<3;i++) { observedRuns[i]=0; sampledWax[i]=0; motorRate[i]=0; }
            if(sound) sound.DriveMotor(-1,0,0);
        }

        void MotorFrame(bool simulate)
        {
            if(!GoldEnabled || trial || rehearsalView || Application.isBatchMode) return;
            int phase=economy.Phase;
            if(page==Page.Garage && lastMotorPhase>=0 && phase>lastMotorPhase && phase>=1)
            {
                MotorNotice("Stufe "+phase+" erreicht   ·   "+StagePrizes[phase]);
            }
            lastMotorPhase=phase;
            if(!economy.MotorPool && page!=Page.Garage) return;
            bool first=motorYard==null;
            float meterClock=owner?motorWorks.ElapsedMs*.001f:Time.unscaledTime;
            if(first)
            {
                motorYard=new MotorYard();
                sampledAt=meterClock;
            }
            if(page==Page.Garage) motorYard.Catalogue(economy);
            motorYard.Frame(field,economy,simulate?Mathf.Min(Time.unscaledDeltaTime,.1f):0,StillWax,watchSlot);
            ObservePlan(first);
            if(!first && !hadPilot && economy.HasPilot && page==Page.Garage)
                MotorNotice("Autopilot bereit   ·   Wähle eine Fläche oder erstelle einen Abbauplan.");
            if(!first && phase>=2 && economy.FleetGrade>lastMotorGrade)
                MotorNotice("Werkstattbonus   ·   +"+(15*economy.FleetGrade)+" % Leistung für Flotte und Schmelzlinie");
            hadPilot=economy.HasPilot;
            lastMotorGrade=economy.FleetGrade;
            float age=meterClock-sampledAt;
            for(int i=0;i<3;i++)
            {
                var m=economy.Motor(i);
                if(!first && m.Runs>observedRuns[i]) MotorNotice(m.Name+"   ·   Auftrag beendet");
                observedRuns[i]=m.Runs;
                if(first || age>=.6f)
                {
                    motorRate[i]=first?0:Mathf.Max(0,(m.Raised-sampledWax[i])/(1000f*age));
                    sampledWax[i]=m.Raised;
                }
            }
            if(age>=.6f) sampledAt=meterClock;
            if(page==Page.Driving && watchSlot>=0)
            {
                var m=economy.Motor(watchSlot);
                if(!watchOnly && m.Pilot!=net.LocalPlayerId)
                { SetPage(Page.Garage); MotorNotice("Steuerung freigegeben."); return; }
                sound.DriveMotor(watchSlot,Mathf.Abs(m.Speed)/m.MaxSpeed,
                    Mathf.Clamp01(motorRate[watchSlot]*1000/economy.MotorPower(watchSlot)));
                if(m.Gates>previousGates)
                {
                    bool triple=m.Streak>0 && m.Streak%3==0;
                    sound.Cue(triple?"boost":"study");
                    if(!watchOnly && gamepad.Active && !visualCheck)
                        gamepad.Impact(triple?.42f:.16f,.19f,triple?.18f:.065f);
                }
                if(!watchOnly && followingLine && !m.GoldLine && m.Pilot==net.LocalPlayerId)
                    MotorNotice("Keine freie Goldspur. Probiere einen anderen Hang.");
                previousGates=m.Gates; followingLine=m.GoldLine;
                if(!watchOnly && gamepad.Active && !visualCheck)
                {
                    if(m.HardStop && !wasBlocked) gamepad.Impact(.28f,.22f,.13f);
                    else if(m.Full && !wasFull) gamepad.Impact(.12f,.31f,.10f);
                    else if(m.Turbo && !wasBoosting) gamepad.Impact(.29f,.08f,.16f);
                    else if(m.FlowBonus>previousFlow) gamepad.Impact(.11f,.17f,.07f);
                }
                previousFlow=m.FlowBonus; wasBoosting=m.Turbo; wasBlocked=m.HardStop; wasFull=m.Full;
            }
        }

        void MotorNotice(string note)
        {
            if(page==Page.Garage)
            { garageMessage=note; garageMessageUntil=Time.unscaledTime+4; }
            else Say(note);
        }
        void OpenGarage()
        {
            if(!GoldEnabled || trial || rehearsalView) return;
            cancelSlot=-1; waitingForWheel=-1;
            showExtraction=fleetHelp=garage3D=false;
            garageBlend=0;
            garageMessageUntil=0;
            SetPage(Page.Garage);
        }
        bool MotorUse(Vector3 feet,bool use)
        {
            if(motorYard==null) return false;
            for(int i=0;i<3;i++)
            {
                var t=motorYard.At(i);
                if(!t || (t.position-feet).sqrMagnitude>8.5f) continue;
                var m=economy.Motor(i);
                context=m.Name+"   ·   "+(m.Busy || m.Paused?"Fuhrpark":"Steuern");
                if(use)
                {
                    garageSlot=i; OpenGarage();
                    if(!m.Busy && !m.Paused) RequestWheel();
                }
                return true;
            }
            return false;
        }
        void MotorSend(MotorAction act,int slot=0,int value=0)
        {
            Send(Act.Motor,MotorCommand.Make(act,slot,value));
        }
        void RequestWheel()
        {
            waitingForWheel=garageSlot; wheelDeadline=Time.unscaledTime+5;
            MotorSend(MotorAction.TakeWheel,garageSlot);
        }
        void MotorReceipt(int bits)
        {
            if(bits<0)
            {
                waitingForWheel=-1;
                MotorNotice("Auftrag abgelehnt. Fahrzeug, freie Fläche und Ofen prüfen.");
                return;
            }
            MotorAction cmd=MotorCommand.Action(bits);
            int i=MotorCommand.Slot(bits);
            if(cmd==MotorAction.TakeWheel)
            {
                if(waitingForWheel==i && page==Page.Garage && economy.Motor(i).Pilot==net.LocalPlayerId) WatchMotor(i,false);
                else if(page!=Page.Driving) MotorSend(MotorAction.LetGo,i);
                return;
            }
            if(cmd==MotorAction.LetGo || cmd==MotorAction.Blade) return;
            if(cmd==MotorAction.GoldLine)
            {
                followingLine=(bits>>7)!=0;
                MotorNotice(followingLine?"Schabe durch drei Tore für +50 % Abtrag und vollen Schub.":"Goldspur beendet.");
                return;
            }
            if(cmd==MotorAction.Plan || cmd==MotorAction.PlanPause)
            {
                draftPlan=false;
                MotorNotice("Abbauplan   ·   "+PlanLabel(economy.Plan.Status)+"   ·   "+GoalName(economy.Plan.Goal));
                return;
            }
            if(cmd==MotorAction.Purchase)
            {
                if(page==Page.PurchasePlan) ClosePurchasePlan();
                MotorNotice((bits>>7)==0?"Kaufplan beendet.":"Kaufplan aktiv. Gekauft wird nur bei genügend Münzen und Forschung.");
                return;
            }
            var m=economy.Motor(i);
            if(cmd==MotorAction.Unload) { sound.Cue("deposit"); return; }
            string info=cmd==MotorAction.Commission?"Flotte bereit. Werkpost holt alle 2 Sekunden ab.":
                cmd==MotorAction.Pause?(m.Paused?"Auftrag pausiert.":"Fahrt fortgesetzt."):
                cmd==MotorAction.Freight?(economy.FreightOn?"Werkpost und automatische Abholung aktiv.":"Werkpost ausgeschaltet."):
                cmd==MotorAction.Satchel?(economy.AutoSatchel(net.LocalPlayerId)?"Abholung ab 75 % Taschenfüllung.":"Taschendienst aus."):
                cmd==MotorAction.Cancel?"Auftrag beendet. Die Ladung bleibt erhalten.":
                cmd==MotorAction.Deploy?m.Name+" wird abgesetzt.":m.Name+"   ·   "+JobName(m.Job)+" gestartet";
            MotorNotice(info);
        }
        void GarageInput()
        {
            if(fleetHelp)
            {
                if(CancelKey || Tapped("Garage")) fleetHelp=false;
                return;
            }
            if(showExtraction)
            {
                if(CancelKey || Tapped("Garage")) showExtraction=false;
                else if(Tapped("Chart")) ShowVehicleMap();
                return;
            }
            if(CancelKey || Tapped("Garage"))
            { SetPage(Page.Game); return; }
            if(Tapped("Chart")) { ShowVehicleMap();return; }
            if(PlanAvailable && Input.GetKeyDown(WorkerRig.Bind("Skills"))) { GaragePlan(); return; }
            if(waitingForWheel>=0 && Time.unscaledTime>wheelDeadline) waitingForWheel=-1;
            if(gamepad.Press(PadKey.LB) || Input.GetKeyDown(KeyCode.LeftArrow)) PickMachine((garageSlot+2)%3);
            if(gamepad.Press(PadKey.RB) || Input.GetKeyDown(KeyCode.RightArrow)) PickMachine((garageSlot+1)%3);
        }

        void WatchMotor(int slot,bool spectate)
        {
            garageSlot=watchSlot=slot;
            motorHelp=false;
            watchOnly=spectate;
            orbit=orbitIdle=0; tilt=28; zoom=1; fromAbove=false;
            watchYaw=economy.Motor(slot).Heading; watchTilt=tilt;
            lastStick=-1; sendStickAt=0; motorCameraHeight=float.NaN;
            wasBoosting=wasBlocked=wasFull=false; previousFlow=0;
            previousGates=economy.Motor(slot).Gates; followingLine=economy.Motor(slot).GoldLine;
            SetPage(Page.Driving);
            motorAim=rig.Eye.transform.eulerAngles;
            rig.ShowHands(false);
            if(motorYard==null) MotorFrame(false);
        }
        void LeaveMotor()
        {
            gamepad.StopFeedback();
            RestoreMotorEye();
            if(rig) rig.ShowHands(true);
            if(sound) sound.DriveMotor(-1,0,0);
            int i=watchSlot;
            watchSlot=-1;
            if(playing && economy!=null && i>=0 && !watchOnly && economy.Motor(i).Pilot==net.LocalPlayerId)
                MotorSend(MotorAction.LetGo,i);
        }

        void MotorInput()
        {
            if(CancelKey || Tapped("Garage") || gamepad.Press(PadKey.B)) { OpenGarage(); return; }
            if(Tapped("Use")) { SetPage(Page.Game); return; }
            if(Tapped("Chart")) { ShowVehicleMap();return; }
            if(gamepad.Press(PadKey.RB) || Input.GetKeyDown(KeyCode.F1)) motorHelp=!motorHelp;
            if(Tapped("View")) fromAbove=!fromAbove;
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            float sensitivity=Mathf.Clamp(ShiftPrefs.GetFloat("look.sensitivity",1.7f),.3f,6f);
            Vector2 padLook=gamepad.Look;
            if(ShiftPrefs.GetInt("pad.invert",0)==1) padLook.y=-padLook.y;
            float padSpeed=Mathf.Clamp(ShiftPrefs.GetFloat("pad.speed",1),.35f,2.4f);
            Vector2 look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*sensitivity+padLook*(125*dt*padSpeed);
            if(look.sqrMagnitude>.002f)
            {
                orbit+=look.x;
                tilt=Mathf.Clamp(tilt-look.y,9,65);
                orbitIdle=Time.unscaledTime+1.6f;
            }
            else if(Time.unscaledTime>orbitIdle && !watchOnly)
                orbit=Mathf.MoveTowardsAngle(orbit,0,dt*90);
            zoom=Mathf.Clamp(zoom-Input.mouseScrollDelta.y*.1f,.72f,1.52f);
            if(watchOnly || watchSlot<0) return;
            var m=economy.Motor(watchSlot);
            if(m.Pilot!=net.LocalPlayerId) return;
            if(Tapped("Forge")) MotorSend(MotorAction.GoldLine,watchSlot,m.GoldLine?0:1);
            if(Tapped("Fan")) MotorSend(MotorAction.Blade,watchSlot,m.Blade?0:1);
            if(Tapped("Dispatch"))
            {
                if(m.Stored==0) MotorNotice("Der Behälter ist leer.");
                else if(economy.Queued>=economy.BufferCapacity) MotorNotice("Ofen voll. Die Ladung bleibt an Bord.");
                else MotorSend(MotorAction.Unload,watchSlot);
            }
            int gas=(Input.GetKey(WorkerRig.Bind("Forward"))?100:0)-(Input.GetKey(WorkerRig.Bind("Back"))?100:0);
            int turn=(Input.GetKey(WorkerRig.Bind("Right"))?100:0)-(Input.GetKey(WorkerRig.Bind("Left"))?100:0);
            int stick=MotorCommand.Stick(watchSlot,gas+Mathf.RoundToInt(gamepad.Move.y*100),turn+Mathf.RoundToInt(gamepad.Move.x*100),
                Input.GetKey(WorkerRig.Bind("Jump")) || gamepad.Held(PadKey.A),
                Input.GetKey(WorkerRig.Bind("Work")) || gamepad.Held(PadKey.RT));
            float now=Time.unscaledTime;
            if(now>=sendStickAt || (stick!=lastStick && now>=sendStickAt-.19f))
            {
                Send(Act.Motor,stick);
                lastStick=stick; sendStickAt=now+.23f;
            }
        }

        // The camera is borrowed only for rendering. The operator stays at their
        // real position, so guests cannot use a vehicle to move their character.
        void RestoreMotorEye()
        {
            if(!haveMotorFrame || !rig || !rig.Eye) return;
            var eye=rig.Eye.transform;
            eye.localPosition=footLocal; eye.localRotation=footTurn;
            rig.Eye.fieldOfView=footFov; haveMotorFrame=false;
        }

        void AimMotorCamera()
        {
            Transform target=motorView;
            if(!target || !rig || !rig.Eye) return;
            var eye=rig.Eye.transform;
            if(!haveMotorFrame)
            {
                footLocal=eye.localPosition; footTurn=eye.localRotation;
                footFov=rig.Eye.fieldOfView; haveMotorFrame=true;
            }
            float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
            bool snap=float.IsNaN(motorCameraHeight);
            var m=economy.Motor(watchSlot);
            float follow=snap?1:1-Mathf.Exp(-dt*12);
            watchYaw=Mathf.LerpAngle(watchYaw,target.eulerAngles.y+orbit,follow);
            var forward=Quaternion.Euler(0,watchYaw,0)*Vector3.forward;
            var drive=Quaternion.Euler(0,target.eulerAngles.y,0)*Vector3.forward;
            Vector3 pivot=target.position+Vector3.up*(.73f+.12f*watchSlot);
            pivot+=drive*(.25f+Mathf.Clamp(m.Speed*.105f,-.5f,.95f));
            motorCameraHeight=snap?pivot.y:Mathf.Lerp(motorCameraHeight,pivot.y,follow);
            pivot.y=motorCameraHeight;
            float range=(6.62f+1.04f*watchSlot)*zoom*(fromAbove?1.38f:1);
            float pitch=fromAbove?73:tilt;
            // Tilt up over the rim of a pit instead of dropping the lens below
            // the field. Read live density, even before a mesh collider is rebuilt.
            for(int i=1;i<=9;i++)
            {
                float dist=range*i/9f;
                Vector3 p=pivot-forward*dist;
                float rise=field.MotorGround(p.x,p.z)+.48f-pivot.y;
                if(rise>0 && dist<range*Mathf.Cos(pitch*Mathf.Deg2Rad)+.5f)
                    pitch=Mathf.Max(pitch,Mathf.Min(80,Mathf.Atan2(rise,dist)*Mathf.Rad2Deg+2));
            }
            watchTilt=snap?pitch:Mathf.Lerp(watchTilt,pitch,1-Mathf.Exp(-dt*(pitch>watchTilt?20:6)));
            var orientation=Quaternion.Euler(watchTilt,watchYaw,0);
            Vector3 camera=pivot-orientation*Vector3.forward*range;
            camera.y=Mathf.Max(camera.y,field.MotorGround(camera.x,camera.z)+.42f);
            eye.SetPositionAndRotation(camera,Quaternion.LookRotation(pivot-camera));
            rig.Eye.fieldOfView=Mathf.Clamp(footFov*.65f+17,52,76)+(m.Turbo && !StillWax?4:0);
        }
    }
}
