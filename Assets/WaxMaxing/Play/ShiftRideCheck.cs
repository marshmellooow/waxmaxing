using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Steer through an actual lap. No position assignment, collision bypass,
        // inventory grants or direct calls to the scoring / excavation routines.
        struct Rider
        {
            public float Since,Stalled,Burn,PreviousDistance,Length,Brakes,GateTime;
            public int Gate,Flights,Strokes;
            public bool Hold,Fan;
            public Vector3 Previous;
        }

        static Vector2 FaceDirection(Transform eye,Vector3 direction,float dt,float speed)
        {
            var desired=Quaternion.LookRotation(direction).eulerAngles;
            var current=eye.eulerAngles;
            var delta=new Vector2(Mathf.DeltaAngle(current.y,desired.y),-Mathf.DeltaAngle(current.x,desired.x));
            return Vector2.ClampMagnitude(delta*(1-Mathf.Exp(-16*dt)),dt*speed);
        }

        void RideFrame(ref Rider rider)
        {
            ReturnToEye();
            var a=economy.Get(net.LocalPlayerId);
            var position=rig.transform.position;
            var to=raceTarget-position;
            float dt=Time.deltaTime;
            var steering=new WorkerRig.Motion();
            bool active=sprint.Active;
            if(rider.Gate!=course)
            {
                rider.Previous=position;
                rider.Gate=course; rider.Since=rider.Burn=rider.Stalled=0;
                rider.PreviousDistance=100; rider.Fan=false;
            }
            if(active)
            {
                rider.Since+=dt;
                var forward=Vector3.ProjectOnPlane(to,Vector3.up);
                float flat=forward.magnitude;
                if(flat<rider.PreviousDistance-.013f) rider.Stalled=0; else rider.Stalled+=dt;
                var movement=position-rider.Previous;
                float speed=Vector3.Dot(movement,forward.normalized)/Mathf.Max(.001f,dt);
                rider.Length+=movement.magnitude;
                rider.Previous=position;
                rider.PreviousDistance=flat;
                var aim=to-Vector3.up*1.52f;
                steering.Look=FaceDirection(rig.Eye.transform,aim,dt,rider.GateTime>3?104:214);
                float face=Vector3.Angle(rig.transform.forward,forward);
                if(face<42 && flat>1.17f)
                {
                    if(trailNumber==2 && speed>0 && flat<1.38f+speed*speed/32)
                    { steering.Brake=true; rider.Brakes+=dt; }
                    else steering.Move.y=1;
                }
                else if(trailNumber==2) { steering.Brake=true; rider.Brakes+=dt; }
                if(face<33 && flat>8.3f && a.JetSeconds>0 && rider.Since<.62f && rider.Burn<=0)
                { steering.Jump=true; rider.Burn=.30f; rider.Flights++; }
                if(rider.Burn>0) { steering.Burn=true; rider.Burn-=dt; }
                if(rider.Stalled>.68f && flat>1.74f)
                { steering.Jump=true; rider.Stalled=0; }
                if(flat>1.17f && flat<1.95f && trailNumber!=2 && face<30) steering.Move.y=.57f;
                if(rider.GateTime>0 && rider.Since<rider.GateTime)
                {
                    float timeLeft=Mathf.Max(.1f,rider.GateTime-rider.Since);
                    steering.Move.y*=Mathf.Clamp((flat-1.44f)/(timeLeft*a.Speed),.225f,1);
                }
            }
            rig.Navigate(steering,a.Speed,true,a.JumpHeight,a.JetSeconds,active && trailNumber==2);
            surface.SetFocus(rig.transform.position,rig.Eye.transform.position+rig.Eye.transform.forward*2);
            field.AdvanceHeat(Time.unscaledDeltaTime);
            GoldFrame();
            if(!Racing || !sprint.Active) return;
            var line=raceTarget-rig.transform.position-Vector3.up*1.52f;
            bool lined=Vector3.Angle(rig.Eye.transform.forward,line)<13 && line.magnitude<3.12f;
            if(rider.Since<rider.GateTime) lined=false;
            if(!rider.Fan && a.Momentum>=100 && !rig.Switching && lined)
            { rig.RequestFan(); rider.Fan=true; }
            bool cut=lined && (!rider.Fan || a.Momentum<100 || rider.Since>1.6f);
            if(cut && !rider.Hold) rider.Strokes++;
            rig.WorkInput(cut && !rider.Hold,cut);
            rider.Hold=cut;
        }

        // Bake an actual 90-second line for a selectable workshop opponent.
        // This driver is only active during a dedicated asset recording pass.
        IEnumerator DriverFrames(string dir,StringBuilder report,bool pro)
        {
            showFps=false; OpenTrials(); showEcho=false;
            for(int i=0;i<Trails.Length;i++)
            {
                var rider=new Rider();
                yield return CheckStart(i);
                int last=-1;
                while(Racing)
                {
                    if(course!=last)
                    {
                        last=course;
                        float rhythm=Mathf.Sin(1.727f*course+.91f*i);
                        rider.GateTime=pro?1.50f+.30f*rhythm:4.29f+.68f*rhythm;
                    }
                    RideFrame(ref rider);
                    if(rider.Since>11) throw new InvalidDataException(Track.Name+" · Ring "+course+" nicht erreichbar bei "+rig.transform.position+" → "+raceTarget);
                    yield return null;
                }
                var run=lines[i];
                if(!trialSaved || run==null || run.Score!=sprint.Points || sprint.Rings<12 ||
                    rider.Length<55 || i==1 && rider.Flights<1 || i==2 && rider.Brakes<=0)
                    throw new InvalidDataException(Track.Name+" · Fahrt nicht vollständig.");
                var file=Path.Combine(dir,(pro?"Bruno":"Leni")+(i+1)+".bytes");
                run.Save(file,i,Track.Seed);
                VerifyShift(TrialEcho.Load(file,i,Track.Seed)?.Score==sprint.Points,"Prüfsumme der Werksfahrt");
                var summary=Track.Name+" · "+sprint.Points+" Punkte · "+sprint.Rings+" Ringe · "+sprint.Fans+
                    " Fächer · "+rider.Length.ToString("0.0",WorkshopCulture)+" m · "+rider.Flights+" Jetstarts.";
                report.AppendLine(summary);
                Debug.Log("WAX_DRIVER "+summary);
                yield return GalleryFrame(dir,"Ziel-"+i+".png",report);
                OpenTrials(); showEcho=false;
            }
        }

        IEnumerator RideFrames(string dir,StringBuilder report)
        {
            showFps=false; OpenTrials();
            for(int i=0;i<Trails.Length;i++)
            {
                var rider=new Rider();
                yield return CheckStart(i);
                if(i==1) ToggleShoulder();
                int goals=Track.Gates.Length;
                double last=0;
                int previous=0;
                float limit=Time.realtimeSinceStartup+100;
                while(Racing && sprint.Rings<goals)
                {
                    RideFrame(ref rider);
                    if(sprint.Elapsed-last>8.5 || Time.realtimeSinceStartup>limit)
                        throw new InvalidDataException(Track.Name+" · Ring "+course+" nicht erreicht. Stand "+rig.transform.position+", Ziel "+raceTarget+", Blick "+rig.Eye.transform.eulerAngles+", Meldung "+notice);
                    if(sprint.Rings!=previous)
                    {
                        last=sprint.Elapsed;
                        previous=sprint.Rings;
                        Debug.Log("WAX_RIDE "+Track.Name+" · "+previous+"/"+goals+" · "+last.ToString("0.00")+" s");
                    }
                    if(course==5 && rider.Since>=.25f && rider.Since-Time.deltaTime<.25f)
                        yield return GalleryFrame(dir,"Kurve-"+i+".png",report);
                    yield return null;
                }
                if(sprint.Rings!=goals || sprint.Fans<1 || rider.Length<55 || i==1 && rider.Flights<1 || i==2 && rider.Brakes<=0)
                    throw new InvalidDataException(Track.Name+" · Ziele "+sprint.Rings+", Fächer "+sprint.Fans+", Weg "+rider.Length+", Flug "+rider.Flights+", Bremsen "+rider.Brakes);
                report.AppendLine(Track.Name+" · "+sprint.Rings+" Ringe, "+sprint.Fans+" Fächer, "+rider.Length.ToString("0.0")+" m in "+sprint.Elapsed.ToString("0.00")+" s. Jetstarts "+rider.Flights+", Bremsen "+rider.Brakes.ToString("0.0")+" s.");
                SetPage(Page.TrailPause);
                OpenTrials();
            }
            report.AppendLine("Drei komplette Runden in einer Instanz, mit gesteuerten Blick- und Laufrichtungen, Figurenkollision, Handanimation und Werkzeugkontakt. Kein Versetzen.");
        }
    }
}
