using System;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Visitor filmRunner;
        RaceTrace trace;
        TrialSplits homeSplits;
        TrialSplits ViewedSplits=>watchRival?otherSplits:homeSplits;
        Vector3 filmHit;
        int framedGate;
        bool Reviewing => filmRunner!=null;
        float filmPosition,filmFov,framedTime;
        int filmSpeed,filmView;
        bool filmStopped,watchRival,filmGuide;
        Vector3 savedFilmEye;
        Quaternion savedFilmAim;
        static readonly float[] ReplayRates={1f,.5f,.25f,2f};
        static readonly string[] ReplayLabels={"1×","0,5×","0,25×","2×"};
        static readonly string[] ReplayViews={"Verfolgung","Seite","Vogelblick"};

        void WatchRun()
        {
            if(Reviewing || !trial || page!=Page.TrailResult || cup!=null || recording==null) return;
            var cam=rig.Eye;
            savedFilmEye=cam.transform.localPosition; savedFilmAim=cam.transform.localRotation;
            filmFov=cam.fieldOfView;
            filmPosition=0; framedTime=-1;
            filmStopped=watchRival=false;
            filmView=filmSpeed=0;
            homeSplits=new TrialSplits(recording);
            framedGate=-1;
            if(!StillWax) trace=new GameObject("Fahrspur und Zwischenzeiten").AddComponent<RaceTrace>();
            lap.gameObject.SetActive(true);
            filmGuide=guide && guide.Body && guide.Body.gameObject.activeSelf;
            if(filmGuide) guide.Body.gameObject.SetActive(false);
            rig.ShowHands(false);
            filmRunner=new Visitor {Look=localLook};
            BuildVisitor(filmRunner);
            filmRunner.Model.name="Deine Fahrt";
            FrameRun();
        }

        void CloseRun()
        {
            if(!Reviewing) return;
            filmRunner.Model.SetActive(false);
            Destroy(filmRunner.Model);
            filmRunner=null;
            if(lap) lap.gameObject.SetActive(false);
            if(trace) { trace.gameObject.SetActive(false); Destroy(trace.gameObject); }
            trace=null;
            homeSplits=null;
            if(echo?.Model) echo.Model.SetActive(false);
            var cam=rig.Eye;
            cam.fieldOfView=filmFov;
            cam.transform.SetLocalPositionAndRotation(savedFilmEye,savedFilmAim);
            rig.ShowHands(true);
            if(filmGuide && guide && guide.Body) guide.Body.gameObject.SetActive(true);
        }

        void SeekRun(float seconds)
        {
            filmPosition=Mathf.Clamp(seconds,0,ExpressShift.Seconds);
            framedTime=-1;
        }
        void ToggleRun()
        {
            if(filmStopped && filmPosition>=ExpressShift.Seconds) SeekRun(0);
            filmStopped=!filmStopped;
        }

        void FilmKeys()
        {
            if(CancelKey) { CloseRun(); return; }
            if(Input.GetKeyDown(KeyCode.Space)) ToggleRun();
            if(Input.GetKeyDown(KeyCode.LeftArrow)) SeekRun(filmPosition-5);
            if(Input.GetKeyDown(KeyCode.RightArrow)) SeekRun(filmPosition+5);
            if(Input.GetKeyDown(KeyCode.UpArrow)) SeekRun(ViewedSplits.Skip(filmPosition,true));
            if(Input.GetKeyDown(KeyCode.DownArrow)) SeekRun(ViewedSplits.Skip(filmPosition,false));
            if(!Application.isFocused) filmStopped=true;
            if(filmStopped) return;
            float prior=filmPosition;
            filmPosition=Mathf.Min(ExpressShift.Seconds,filmPosition+Time.unscaledDeltaTime*ReplayRates[filmSpeed]);
            if(filmPosition>=ExpressShift.Seconds) filmStopped=true;
            var line=watchRival?opponentLine:recording;
            var old=line.At(prior,out _);
            var next=line.At(filmPosition,out _);
            if(next.Score>old.Score) sound.ComboHit(Mathf.Clamp((next.Score-old.Score)/100,1,5));
        }

        void FrameRun()
        {
            if(!Reviewing || framedTime==filmPosition) return;
            float dt=framedTime<0?.25f:Mathf.Clamp(filmPosition-framedTime,.001f,.25f);
            var account=economy.Get(net.LocalPlayerId);
            void Actor(Visitor visitor,TrialEcho line)
            {
                var pose=line.At(filmPosition,out _);
                visitor.Model.transform.SetPositionAndRotation(pose.Feet,Quaternion.Euler(0,pose.Yaw,0));
                visitor.Stride.AimGrip(pose.Pitch);
                visitor.Stride.LookDirection(Quaternion.Euler(pose.Pitch,pose.Yaw,0)*Vector3.forward);
                PoseEquipment(visitor,account,Track.Tool,(pose.Actions&1)!=0);
                visitor.Stride.PlaybackPose(line,filmPosition,Track.Tool,dt);
            }
            Actor(filmRunner,recording);
            if(echo!=null)
            {
                echo.Model.SetActive(true);
                echoLight.SetFloat("_Visibility",.87f);
                Actor(echo,opponentLine);
            }
            var focus=watchRival?opponentLine:recording;
            var target=focus.At(filmPosition,out _);
            FrameGate();
            var camera=rig.Eye.transform;
            // Blend headings around the cursor rather than accumulating rotation.
            // Jumping to a given point therefore chooses the same camera angle.
            float heading=focus.At(filmPosition-.42f,out _).Yaw;
            for(int i=1;i<=8;i++)
                heading=Mathf.LerpAngle(heading,focus.At(filmPosition-.42f+.095f*i,out _).Yaw,1f/(i+1));
            var yaw=Quaternion.Euler(0,heading,0);
            Vector3 at=target.Feet+Vector3.up*.89f;
            Vector3 off=filmView==2?new Vector3(0,10,-4.2f):yaw*(filmView==0?
                new Vector3(.92f,1.48f,-3.9f):new Vector3(4.12f,1.02f,.75f));
            var body=at+Vector3.up*.38f;
            if(Physics.SphereCast(body,.22f,off.normalized,out var wall,off.magnitude,SolidSurfaces,QueryTriggerInteraction.Ignore))
                off=wall.distance>2.42f?off.normalized*(wall.distance-.22f):Vector3.up*5.9f+Vector3.back*.72f;
            camera.position=body+off;
            camera.LookAt(at+(filmView==2?Vector3.zero:yaw*Vector3.forward*.63f)-Vector3.up*.18f);
            rig.Eye.fieldOfView=filmView==2?58:45;
            framedTime=filmPosition;
        }

        Vector2 FilmGate(int index)=>!watchRival && index<currentGates.Count?currentGates[index]:LaneGate(index);

        void FrameGate()
        {
            var line=ViewedSplits;
            int n=line.Passed(filmPosition);
            var last=n>0?line[n-1]:default;
            float age=n==0?100:filmPosition-last.Time;
            if(framedGate!=n || framedTime<0)
            {
                var p=FilmGate(n);
                var center=new Vector3(p.x,FindGround(p.x,p.y),p.y);
                lap.Place(center,FindGround,false);
                lap.Direction(FilmGate(n+1)-p);
                framedGate=n;
                if(n>0)
                {
                    var hit=FilmGate(n-1);
                    filmHit=new Vector3(hit.x,FindGround(hit.x,hit.y),hit.y);
                }
            }
            lap.Track(filmPosition,age<ExpressShift.ChainWindow?last.Series+1:1,StillWax,
                filmPosition<ExpressShift.Seconds,age);
            if(trace) trace.Draw(filmPosition,recording,opponentLine,RivalColor,filmHit,age,watchRival);
        }

        void DrawSplitReview()
        {
            float x=canvasW*.5f-164;
            WaxInterface.Panel(new Rect(x,20,328,88));
            int pending=ViewedSplits.Passed(filmPosition);
            int n=Mathf.Min(pending+1,ViewedSplits.Count);
            if(pending>0 && filmPosition-ViewedSplits[pending-1].Time<.87f) n=pending;
            string value=n>0?"Ring "+n+"    ·    "+ViewedSplits[n-1].Time.ToString("0.0",WorkshopCulture)+" s":
                "Keine Treffer";
            Write(x+57,34,214,29,value,quiet);
            string gap=n>0 && otherSplits!=null && n<=homeSplits.Count && n<=otherSplits.Count?
                "Du   ·   "+TrialSplits.Gap(homeSplits[n-1].Time,otherSplits[n-1].Time):
                n>0?"+"+ViewedSplits[n-1].Gain+" Pkt.   ·   "+ViewedSplits[n-1].Series+" in Folge":"Freie Fahrt";
            Write(x+55,63,218,27,gap,keycap);
            if(n<=0) return;
            if(Button(x+14,43,42,42,"‹")) SeekRun(ViewedSplits.Skip(filmPosition,false));
            if(Button(x+272,43,42,42,"›")) SeekRun(ViewedSplits.Skip(filmPosition,true));
        }

        void RunTrack(TrialEcho line,Rect r,Color color)
        {
            if(line==null || Event.current.type!=EventType.Repaint) return;
            int previous=0;
            for(int i=0;i<=TrialEcho.LastFrame;i++)
            {
                int score=line.Frame(i).Score;
                if(score==previous) continue;
                float px=r.x+r.width*i/TrialEcho.LastFrame;
                Fill(new Rect(px-1,r.y,2,r.height),color);
                previous=score;
            }
        }

        void DrawRun()
        {
            LedgerStyles();
            float x=(canvasW-892)*.5f,y=canvasH-146;
            WaxInterface.Panel(new Rect(22,20,288,88));
            Write(44,32,249,27,"WIEDERHOLUNG  /  "+Track.Name.ToUpperInvariant(),caption);
            Write(44,60,238,32,"Du   "+Points(recording.At(filmPosition,out _).Score)+" Punkte",hudTitle);
            DrawSplitReview();
            if(echo!=null)
            {
                WaxInterface.Panel(new Rect(canvasW-306,20,284,88));
                EchoMark(new Vector2(canvasW-274,47));
                Write(canvasW-259,33,210,27,RivalNames[opponent].ToUpperInvariant(),caption);
                Write(canvasW-282,60,235,32,Points(opponentLine.At(filmPosition,out _).Score)+" Punkte",hudTitle);
            }
            WaxInterface.Panel(new Rect(x,y,892,124),true);
            Write(x+22,y+17,142,30,ElapsedLabel(filmPosition).Substring(3)+","+(Mathf.FloorToInt(filmPosition*10)%10)+"  /  01:30",quiet);
            var r=new Rect(x+169,y+17,701,31);
            float next=PadPointer.Slider(r,filmPosition,0,ExpressShift.Seconds,ledgerThumb);
            if(!Mathf.Approximately(next,filmPosition)) SeekRun(next);
            var bar=new Rect(r.x+11,y+29,r.width-22,7);
            float t=filmPosition/ExpressShift.Seconds;
            CastFace(bar,LedgerBronze,3);
            Fill(new Rect(bar.x,bar.y,bar.width*t,bar.height),LedgerHoney);
            RunTrack(recording,new Rect(bar.x,bar.y-7,bar.width,6),Mint);
            RunTrack(opponentLine,new Rect(bar.x,bar.yMax+1,bar.width,6),RivalColor);
            float cursor=bar.x+t*bar.width;
            Lozenge(new Rect(cursor-7,r.y,14,30),LedgerInk);
            Lozenge(new Rect(cursor-5,r.y+1,10,27),LedgerCream);
            float b=y+60;
            if(Button(x+23,b,134,42,filmStopped?filmPosition>=90?"Von vorn":"Abspielen":"Pause",true)) ToggleRun();
            if(Button(x+162,b,67,42,"−5 s")) SeekRun(filmPosition-5);
            if(Button(x+234,b,67,42,"+5 s")) SeekRun(filmPosition+5);
            if(Button(x+306,b,84,42,ReplayLabels[filmSpeed])) filmSpeed=(filmSpeed+1)%ReplayRates.Length;
            if(Button(x+395,b,159,42,ReplayViews[filmView])) { filmView=(filmView+1)%ReplayViews.Length; framedTime=-1; }
            if(echo!=null && Button(x+559,b,154,42,watchRival?RivalNames[opponent]:"Deine Figur"))
            { watchRival=!watchRival; framedTime=-1; }
            if(Button(x+(echo!=null?718:559),b,echo!=null?151:310,42,"Zum Ergebnis")) CloseRun();
        }
    }
}
