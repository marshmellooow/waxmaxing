using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly Color32[] RouteDyes={
            new Color32(165,69,34,255), new Color32(23,110,113,255),new Color32(143,43,76,255)
        };

        // The printed diagram and the live position use the same points as NextGate.
        void RoutePrint(Rect area,int index,bool live=false)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Vector2 size=Vector2.zero;
            var gates=Trails[index].Gates;
            foreach(var p in gates) size=Vector2.Max(size,p);
            float scale=Mathf.Min(area.width/(size.x+2),area.height/(size.y+2));
            Vector2 origin=area.center-new Vector2(size.x,-size.y)*scale*.5f;
            Vector2 Plot(Vector2 v) => origin+new Vector2(v.x,-v.y)*scale;
            var route=live?Muted:(Color)RouteDyes[index];
            var prior=GUI.matrix;
            for(int i=0;i<gates.Length;i++)
            {
                var p=Plot(gates[i]);
                var q=Plot(gates[(i+1)%gates.Length]);
                var dir=q-p;
                WaxInterface.RotateAbout(p,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                CastFace(new Rect(p.x-1,p.y-1.6f,dir.magnitude+2,3.2f),route,1.3f);
                GUI.matrix=prior;
            }
            int target=live?sprint.Rings%gates.Length:0;
            for(int i=0;i<gates.Length;i++)
            {
                var pt=Plot(gates[i]);
                float r=i==target?6:live?1.8f:3.1f;
                CastFace(new Rect(pt.x-r,pt.y-r,2*r,2*r),i==target?(live?Mint:Dark):route,r);
                if(!live || i==target) CastFace(new Rect(pt.x-r*.48f,pt.y-r*.48f,r*.96f,r*.96f),i==target?Gold:Paper,r);
            }
            if(!live) return;
            if(echo!=null && sprint.Elapsed>=0)
            {
                var other=Plot(new Vector2(echoFeet.x,echoFeet.z));
                other.x=Mathf.Clamp(other.x,area.x,area.xMax);
                other.y=Mathf.Clamp(other.y,area.y,area.yMax);
                EchoMark(other);
            }
            var feet=rig.transform.position;
            Vector2 at=Plot(new Vector2(feet.x,feet.z));
            at.x=Mathf.Clamp(at.x,area.x,area.xMax); at.y=Mathf.Clamp(at.y,area.y,area.yMax);
            WaxInterface.RotateAbout(at,rig.transform.eulerAngles.y);
            CastFace(new Rect(at.x-2,at.y-10,4,10),Mint,2);
            CastFace(new Rect(at.x-5.8f,at.y-5.8f,11.6f,11.6f),Dark,6);
            CastFace(new Rect(at.x-4,at.y-4,8,8),Mint,4);
            GUI.matrix=prior;
        }

        void DrawTrials()
        {
            PrepareGoldInk(); SkillStyles();
            if(Reviewing) { DrawRun(); return; }
            Fill(new Rect(0,0,canvasW,canvasH),new Color32(29,17,26,podium?(byte)17:(byte)134));
            if(page!=Page.Trails)
            {
                if(cup!=null) DrawCup(); else DrawTrialScore();
                return;
            }
            float x=(canvasW-944)*.5f,y=(canvasH-610)*.5f;
            WaxInterface.Panel(new Rect(x,y,944,610),true);
            Write(x+31,y+16,391,52,"Zeitrennen im Kerzental",heading);
            if(Button(x+435,y+19,61,44,"Solo",trialSeats==1)) trialSeats=1;
            for(int n=2;n<=4;n++)
                if(Button(x+502+(n-2)*54,y+19,48,44,n.ToString(),trialSeats==n)) trialSeats=n;
            Write(x+33,y+65,635,29,trialSeats>1?
                "Werkspokal   /   "+trialSeats+" Spieler an einem PC   /   Je 90 Sekunden, gleiche Startbedingungen.":
                "90 Sekunden   /   Wähle 2 bis 4 für den Werkspokal an einem PC.",small);
            OpponentChoice(x+672,y+16);
            WaxInterface.Rule(new Rect(x+30,y+103,884,2));
            for(int i=0;i<Trails.Length;i++)
            {
                var tr=Trails[i];
                float a=x+28+i*300;
                GUI.DrawTexture(new Rect(a,y+121,288,289),planPaper,ScaleMode.StretchToFill);
                Write(a+25,y+139,240,32,tr.Name,paperHead);
                Write(a+25,y+171,238,24,tr.Style,paperBody);
                CastFace(new Rect(a+22,y+206,242,1.3f),new Color32(145,102,57,125),.5f);
                BookPrint(new Rect(a+28,y+222,84,84),tr.Print);
                RoutePrint(new Rect(a+135,y+215,125,101),i);
                Write(a+24,y+313,251,26,tr.Equipment,paperBody);
                int pts=lines[i]?.Score??0;
                Write(a+24,y+338,245,26,pts==0?"Noch kein Rekord":"Du   "+Points(pts)+" Pkt.   ·   "+Medals[ExpressShift.Medal(pts)],paperBody);
                var other=showEcho?Challenger(i):null;
                string goal=other!=null && opponent>0 ? RivalNames[opponent]+"   "+Points(other.Score)+" Pkt."+(pts>other.Score?"   ·   besiegt":""):
                    showEcho && pts>0?"Jage deinen Rekord":showEcho?"Fahre deine erste Bestzeit":"Freie Fahrt";
                Write(a+24,y+363,247,26,goal,paperBody);
                if(Button(a+2,y+418,284,52,"Strecke "+(i+1)+" starten",true)) { ChooseRace(i); return; }
            }
            WaxInterface.Rule(new Rect(x+30,y+489,884,2));
            if(trialSeats>1) CupLineup(x+32,y+498);
            else
            {
                Write(x+36,y+502,676,29,ActionHint("Work")+"   Triff die Leuchtringe. In Serie gibt es bis zu 500 Punkte pro Ring.",text);
                Write(x+36,y+539,684,30,ActionHint("Fan")+"   Fächerschnitt im Ring gibt 60 extra. Die weiße Kante zeigt zum nächsten Ring.",small);
            }
            if(Button(x+739,y+516,171,50,"Zurück")) SetPage(Page.Title);
        }

        void DrawTrialScore()
        {
            bool paused=page==Page.TrailPause;
            float x=(canvasW-584)*.5f,y=(canvasH-435)*.5f;
            WaxInterface.Panel(new Rect(x,y,584,435),true);
            BookPrint(new Rect(x+34,y+33,77,77),Track.Print);
            string title=paused?"Rennpause":recordBeaten?"Neuer Rekord!":"Zeit abgelaufen";
            Write(x+138,y+28,419,50,title,heading);
            Write(x+140,y+77,413,31,Track.Name+"   /   "+(paused?"noch "+RaceTime(sprint.Remaining):Medals[ExpressShift.Medal(sprint.Points)]),caption);
            WaxInterface.Rule(new Rect(x+30,y+132,524,2));
            Write(x+33,y+148,270,42,Points(sprint.Points)+" Punkte",hudTitle);
            Write(x+302,y+150,246,39,"Bisher   "+Points(bestLine?.Score??0)+" Pkt.",rightValue);
            Write(x+33,y+195,517,32,sprint.Rings+" Ringe   /   längste Serie "+sprint.Longest+"   /   "+sprint.Fans+" Fächer",text);
            int next=ExpressShift.Medal(sprint.Points)+1;
            string result=next<4?"Noch "+Points(Thresholds[next]-sprint.Points)+" Punkte bis "+Medals[next]+".":
                "Gold erreicht. Jeder weitere Ring zählt für den Rekord.";
            if(opponent>0 && opponentLine!=null)
            {
                int gap=sprint.Points-(paused?echoPoints:opponentLine.Score);
                string rival=RivalNames[opponent];
                result=paused?rival+"   "+Points(echoPoints)+" Pkt.   /   Ziel   "+Points(opponentLine.Score)+" Pkt.":
                    gap==0?"Gleichstand mit "+rival+".":gap>0?rival+" geschlagen!   "+Points(gap)+" Punkte Vorsprung.":
                    rival+" liegt "+Points(-gap)+" Punkte vor dir.";
            }
            Write(x+33,y+235,520,27,!paused && !trialSaved?"Rekord konnte nicht gespeichert werden.":result,small);
            Meter(new Rect(x+35,y+278,513,13),sprint.Points/(float)ExpressShift.Gold);
            if(Button(x+29,y+316,paused?526:257,51,paused?"Weiterfahren":"Noch einmal",true))
            { if(paused) SetPage(Page.Game); else BeginTrial(trailNumber); return; }
            if(!paused && Button(x+296,y+316,259,51,"Wiederholung")) { WatchRun(); return; }
            if(Button(x+29,y+373,257,39,"Streckenauswahl")) { OpenTrials(); return; }
            if(Button(x+296,y+373,259,39,paused?"Neu starten":"Hauptmenü"))
            { if(paused) BeginTrial(trailNumber); else EndSession(); }
        }

        void DrawTrialHud()
        {
            if(!Racing) return;
            var a=economy.Get(net.LocalPlayerId);
            float cx=canvasW*.5f,cy=canvasH*.5f;
            ProjectShoulderSight(a,ref cx,ref cy);
            DrawWorkSight(a,cx,cy);
            DrawRaceTracker();
            int len=Track.Gates.Length;
            bool compare=echo!=null;
            bool split=compare && sprint.Rings>0 && sprint.Rings<=otherSplits.Count && sprint.Elapsed-lastGateAt<2.8;
            WaxInterface.Panel(new Rect(22,20,273,compare?split?164:139:110));
            RoutePrint(new Rect(37,36,82,76),trailNumber,true);
            Write(132,31,159,31,Track.Name,hudTitle);
            Write(133,60,145,25,"Runde "+(sprint.Rings/len+1),caption);
            int range=Mathf.RoundToInt((rig.transform.position-raceTarget).magnitude);
            Write(133,82,148,25,"Ring "+(sprint.Rings%len+1)+" / "+len+"   ·   "+range+" m",small);
            float age=Time.unscaledTime-scoreAt;
            if(showReceipts && age<.64f && sprint.Elapsed>.74 && age>=0)
                FloatingYield(cx,cy-66-(StillWax?0:age*33),"+"+sprint.LastBonus,Mint,22,StillWax?1:Mathf.Clamp01((.64f-age)*6));
            if(compare)
            {
                int delta=sprint.Points-echoPoints;
                EchoMark(new Vector2(45,133));
                Write(59,120,229,25,(opponent==0?"Zum Geist":"Zu "+RivalNames[opponent])+"   "+(delta>0?"+":"")+Points(delta)+" Punkte",caption);
                if(split) Write(41,143,239,24,"Ring "+sprint.Rings+"    ·    "+TrialSplits.Gap(lastGateAt,otherSplits[sprint.Rings-1].Time),small);
            }
            float b=canvasH-112;
            WaxInterface.Panel(new Rect(22,b,337,90));
            Write(41,b+9,212,29,ToolNames[selected],hudTitle);
            Write(224,b+12,115,23,a.Momentum+" %",rightValue);
            Meter(new Rect(42,b+43,295,9),a.Momentum*.01f);
            string hint=ActionHint("Work")+"   Im Ring schneiden";
            if(sprint.Rings>0 && a.Momentum>=100) hint=ActionHint("Fan")+"   Fächerschnitt  +60 Punkte";
            else if(sprint.Rings>0 && trailNumber==2) hint=ActionHint("Back")+"   Bremsen beim Gleiten";
            else if(sprint.Rings>0 && trailNumber==1) hint=ActionHint("Jump")+"   Jetpack halten";
            Write(42,b+55,299,26,hint,small);
            if(a.JetSeconds>0)
            {
                WaxInterface.Panel(new Rect(canvasW-251,canvasH-90,229,68));
                Write(canvasW-233,canvasH-82,198,26,ActionHint("Jump")+"    Jetpack",caption);
                Meter(new Rect(canvasW-233,canvasH-51,192,11),rig.JetFuel/a.JetSeconds);
            }
        }
    }
}
