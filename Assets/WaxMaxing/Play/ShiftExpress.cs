using System;
using System.IO;
using System.Globalization;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        ExpressShift sprint;
        ExpressRing lap;
        Vector3 raceTarget,route;
        bool recordBeaten;
        float lastRingY,refreshTrack,scoreAt=-40,finishAt=-40;
        double targetSince;
        int highScore,course,trackRevision;
        bool Racing => sprint!=null && !sprint.Finished;
        bool RaceRecap => sprint!=null && sprint.Finished && Time.unscaledTime-finishAt<7;
        string RecordPath => Path.Combine(profile,"Eilschicht.txt");
        static readonly string[] Medals={"Mitgemacht","Bronze","Silber","Gold"};
        static readonly int[] Thresholds={0,ExpressShift.Bronze,ExpressShift.Silver,ExpressShift.Gold};

        void ReadRecord()
        {
            highScore=0;
            foreach(string path in new[]{RecordPath,RecordPath+".bak"})
            {
                try
                {
                    if(File.Exists(path) && new FileInfo(path).Length<=12 &&
                       int.TryParse(File.ReadAllText(path),NumberStyles.None,CultureInfo.InvariantCulture,out int score)
                       && score>highScore && score<1000000) highScore=score;
                }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
                { Debug.LogWarning("Eilschicht konnte nicht gelesen werden. "+e.Message); }
            }
        }

        void SetRecord()
        {
            if(sprint.Points<=highScore || developerTest) return;
            highScore=sprint.Points; recordBeaten=true;
            if(highScore>=ExpressShift.Silver) Award(RaceHat);
            string temp=RecordPath+"."+Guid.NewGuid().ToString("N");
            try
            {
                Directory.CreateDirectory(profile);
                File.WriteAllText(temp,highScore.ToString(CultureInfo.InvariantCulture));
                if(File.Exists(RecordPath)) File.Replace(temp,RecordPath,RecordPath+".bak");
                else File.Move(temp,RecordPath);
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            { Say("Die Bestmarke konnte nicht gespeichert werden. "+e.Message); }
        }

        void DropSprint()
        {
            if(lap) { lap.gameObject.SetActive(false); Destroy(lap.gameObject); }
            lap=null; sprint=null;
            scoreAt=finishAt=-40; recordBeaten=false;
        }

        void StartSprint()
        {
            if(!GoldEnabled || !garden || GuidedTutorialActive || Racing) return;
            DropSprint();
            course=0; sprint=new ExpressShift();
            var hoop=new GameObject("Zielring der Eilschicht");
            hoop.transform.SetParent(garden.transform,false);
            lap=hoop.AddComponent<ExpressRing>();
            route=rig.transform.forward;
            if(!PlaceRing(rig.transform.position,true)) { DropSprint(); Say("Suche eine offene, abbaubare Fläche für den Start."); return; }
            leaf=BookPart.Orders; toggled=false; noticeUntil=0;
            SetPage(Page.Game); sound.Cue("count");
        }

        // Probe the same voxels as the hand and follow uncut ground. When the current
        // tool is the lighter, choose the last unlocked tool that actually removes wax.
        bool TrialPoint(float x,float z,PlayerAccount a,out float y)
        {
            if(x<1.1f || z<1.1f || x>98.9f || z>58.9f) { y=0; return false; }
            y=FindGround(x,z);
            int tool=selected==3?2:selected;
            return field.Probe(new WaxPoint(x,y+1.18f,z),new WaxPoint(0,-1,0),tool,a.Hardness(tool),a.ReachBonus,
                ClearWorkDistance,out _,out _,out bool ok,out _) && ok;
        }

        bool PlaceRing(Vector3 from,bool restart)
        {
            var a=economy.Get(net.LocalPlayerId);
            var heading=Vector3.ProjectOnPlane(restart?rig.transform.forward:route,Vector3.up).normalized;
            if(heading.sqrMagnitude<.5f) heading=Vector3.forward;
            var recent=raceTarget;
            float drift=restart?0:Mathf.Sin(course*2.39f+.85f)*48;
            float best=float.MaxValue;
            Vector3 next=default;
            for(int i=0;i<36;i++)
            {
                float arc=i==0?0:((i+1)/2)*(i%2==1?-1:1)*19;
                float length=restart?4.7f:3.85f+.85f*Mathf.Sin(course*4.06f+i*1.12f);
                var dir=Quaternion.Euler(0,arc+drift,0)*heading;
                var p=from+dir*length;
                if(!TrialPoint(p.x,p.z,a,out float y)) continue;
                p.y=y;
                float slope=Mathf.Abs(y-from.y);
                if(slope>1.91f || !restart && (p-recent).sqrMagnitude<5.3f) continue;
                bool clear=true;
                for(int s=1;s<=4;s++)
                {
                    var q=Vector3.Lerp(from,p,s*.2f);
                    if(q.z>.1f && q.x>.1f && Mathf.Abs(FindGround(q.x,q.z)-q.y)>1.05f) { clear=false; break; }
                }
                if(!clear) continue;
                float cost=Mathf.Abs(arc)*.019f+slope*.6f;
                if(cost>=best) continue;
                next=p; best=cost;
                if(best<.4f) break;
            }
            if(best==float.MaxValue)
            {
                // Reachable from a deck, an excavated pit or a long flight. The marker
                // remains directional if no intact shelf surrounds the player.
                for(int i=0;i<112;i++)
                {
                    float x=2+(i*23%96),z=1.35f+(i*13%56);
                    if(!TrialPoint(x,z,a,out float y)) continue;
                    var p=new Vector3(x,y,z);
                    float d=(from-p).sqrMagnitude;
                    if(d>=best || d<5.3f) continue;
                    next=p; best=d;
                }
            }
            if(best==float.MaxValue) return false;
            raceTarget=next;
            route=Vector3.ProjectOnPlane(next-from,Vector3.up).normalized;
            course++;
            lastRingY=next.y; targetSince=sprint.Elapsed;
            lap.Place(next,FindGround,true);
            lap.Track(sprint.Elapsed,sprint.Multiplier,StillWax,true);
            trackRevision=field.Revision;
            return true;
        }

        void TakeRing(Vector3 hit,int amount,bool sweep)
        {
            if(!Racing || !sprint.Active || amount<=0) return;
            var offset=hit-raceTarget;
            bool inside=offset.x*offset.x+offset.z*offset.z<=ExpressRing.Radius*ExpressRing.Radius && Mathf.Abs(offset.y)<.96f;
            if(sprint.Cut(amount,sweep && (!trial || inside),inside)<=0) return;
            scoreAt=Time.unscaledTime;
            if(!inside) return;
            sound.ComboHit(sprint.Combo);
            if(!StillWax) garden.RingBurst(raceTarget);
            if(trial) NextGate();
            else if(!PlaceRing(raceTarget,false)) StopCourse();
        }

        void BankRace(int delivered)
        {
            if(!Racing || sprint.Deliver(delivered)<=0) return;
            scoreAt=Time.unscaledTime;
            if((rig.transform.position-raceTarget).sqrMagnitude>144) PlaceRing(rig.transform.position,true);
        }

        void StopCourse()
        {
            DropSprint();
            Say("Kein erreichbarer Ring für dieses Werkzeug. Versuche es auf weicherem Wachs.");
        }

        void AdvanceSprint(double dt)
        {
            if(!Racing || !lap || !(page==Page.Game || networked)) return;
            int oldBeat=(int)Math.Ceiling(sprint.Elapsed<0?-sprint.Elapsed:sprint.Remaining);
            bool countIn=sprint.Elapsed<0;
            sprint.Advance(dt);
            if(trial) TraceTrial();
            if(sprint.Finished)
            {
                lap.gameObject.SetActive(false);
                finishAt=Time.unscaledTime;
                if(trial) FinishTrial(); else SetRecord();
                sound.Cue(cup!=null && CupWin?"cup":"medal");
                Record("Eilschicht",0,sprint.Points.ToString(CultureInfo.InvariantCulture));
                return;
            }
            if(countIn && sprint.Active) sound.Cue("race");
            else if((countIn || sprint.Remaining<=5) &&
                oldBeat!=(int)Math.Ceiling(countIn?-sprint.Elapsed:sprint.Remaining)) sound.Cue("count");
            var me=economy.Get(net.LocalPlayerId);
            if(trial)
            {
                if(trackRevision!=field.Revision)
                {
                    raceTarget.y=FindGround(raceTarget.x,raceTarget.z);
                    lap.Place(raceTarget,FindGround,false); trackRevision=field.Revision;
                }
                lap.Track(sprint.Elapsed,sprint.Multiplier,StillWax,true);
                return;
            }
            if(Time.unscaledTime>=refreshTrack)
            {
                refreshTrack=Time.unscaledTime+.21f;
                bool far=(raceTarget-rig.transform.position).sqrMagnitude>144f;
                bool valid=TrialPoint(raceTarget.x,raceTarget.z,me,out float y);
                if(!valid || Mathf.Abs(lastRingY-y)>1.28f || far && sprint.Elapsed-targetSince>7.5)
                {
                    if(!PlaceRing(rig.transform.position,true)) { StopCourse(); return; }
                }
                else if(trackRevision!=field.Revision)
                {
                    raceTarget.y=y; lap.Place(raceTarget,FindGround,false); trackRevision=field.Revision;
                }
            }
            lap.Track(sprint.Elapsed,sprint.Multiplier,StillWax,me.Inventory<me.Capacity);
        }
    }
}
