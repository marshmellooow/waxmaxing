using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // The entire tournament lives in one process. Each runner receives a new
        // field from the same seed. No local profile or other runner's replay is written.
        int trialSeats=1;
        WorkshopCup cup;
        bool cupExit;
        Transform podium;
        float podiumStart;
        // Local cup entrants keep their slot colours between races. The
        // clothing on disk and the solo player's appearance stay untouched.
        readonly WorkerLook[] CupUniforms={
            WorkerLook.Default,WorkerLook.Original(1,2),new WorkerLook(4,1,4,0,1),new WorkerLook(6,3,5,1,3)
        };

        void CupLineup(float x,float y)
        {
            SignStyles();
            Write(x,y,690,25,"Porträts wechseln die Figur.    "+ActionHint("Work")+"   Ringe treffen     "+
                ActionHint("Fan")+"   Fächerschnitt",small);
            for(int i=0;i<trialSeats;i++)
            {
                var cell=new Rect(x+i*173,y+28,164,58);
                bool hit=PadPointer.Button(cell);
                KeySoundAt(cell,hit);
                var suit=CupUniforms[i];
                if(hit)
                {
                    var next=WorkerLook.Original((suit.Body+1)%WorkerLook.Models.Length);
                    suit=CupUniforms[i]=new WorkerLook(next.Body,suit.Coat,next.Skin,next.Hair,suit.Hat);
                }
                if(Event.current.type!=EventType.Repaint) continue;
                bool hover=cell.Contains(PadPointer.Position);
                CastFace(cell,hover?Gold:new Color32(121,85,65,255),8);
                CastFace(new Rect(cell.x+2,cell.y+2,160,54),new Color32(55,36,37,255),7);
                CastPortrait(new Rect(cell.x+6,cell.y+5,48,48),suit.Body);
                CastFace(new Rect(cell.x+56,cell.y+8,4,42),suit.CoatColor,2);
                Write(cell.x+68,cell.y+6,74,20,"Platz "+(i+1),signHint);
                Write(cell.x+68,cell.y+25,74,26,WorkerLook.Names[suit.Body],signLabel);
                Glyph(cell.x+137,cell.y+19,19,Sign.Replay,hover?Gold:Silk);
            }
        }
        static readonly float[] Plinths={.54f,.355f,.265f,.201f};
        bool CupWin => cup.Complete && cup.Run(cup.SeatAt(0)).Points>0;
        readonly WorkerStride[] cupCrew=new WorkerStride[4];
        readonly Transform[] prizes=new Transform[4];

        void ChooseRace(int track)
        {
            cup=trialSeats>1?new WorkshopCup(trialSeats):null;
            cupExit=false;
            BeginTrial(track);
        }

        void SetPodium()
        {
            rig.Overview(true);
            if(guide && guide.Body) guide.Body.gameObject.SetActive(false);
            podiumStart=Time.unscaledTime;
            podium=new GameObject("Siegertreppe im Gießhof").transform;
            podium.position=new Vector3(5.91f,.015f,-1.62f);
            WorkerToolModels.Scenery("CupCloth",podium).transform.localPosition=new Vector3(-.2f,0,-1.073f);
            if(CupWin && !StillWax && garden) garden.Celebrate(podium.position,cup.Count);
            for(int i=0;i<cup.Finished;i++)
            {
                int seat=cup.SeatAt(i),place=cup.Rank(seat);
                int column=cup.Finished>=3 && i<=1?1-i:i;
                float height=Plinths[place-1];
                var foot=new Vector3((.5f*(cup.Finished-1)-column)*1.025f,0,0);
                var basePlate=WorkerToolModels.Scenery("Podium",podium).transform;
                basePlate.localPosition=foot;
                basePlate.localScale=new Vector3(1,height/.4f,1);
                var plate=WorkerToolModels.Scenery("PodiumSeal",podium).transform;
                plate.localPosition=foot+new Vector3(0,height*.488f,.45f);
                plate.localScale=Vector3.one*Mathf.Min(1.05f,height*3);
                var actor=new GameObject("Spieler "+(seat+1)).transform;
                actor.SetParent(podium,false);
                actor.localPosition=foot+Vector3.up*height;
                actor.localRotation=Quaternion.Euler(0,Mathf.Clamp(6-foot.x*7,-13,22),0);
                var grip=WorkerToolModels.BuildAvatar(site,actor,CupUniforms[seat]);
                cupCrew[seat]=actor.GetComponent<WorkerStride>();
                if(place==1 && CupWin)
                {
                    var prize=WorkerToolModels.Scenery("HoneyCup",grip).transform;
                    prize.localScale=Vector3.one*.76f;
                    prizes[seat]=prize;
                    cupCrew[seat].HoldTool(prize,0);
                }
            }
            FramePodium();
        }

        void FramePodium()
        {
            var cam=rig.Eye;
            cam.fieldOfView=35;
            float w=Screen.width,h=Mathf.Max(1,Screen.height);
            float aside=444*Mathf.Min(w/1000f,h/720f);
            float viewHeight=Mathf.Max(3.29f,(cup.Finished*1.04f+.56f)*h/Mathf.Max(1,w-aside));
            var pos=podium.position+new Vector3(.5f*viewHeight*aside/h,1.31f,.5f*viewHeight/Mathf.Tan(17.5f*Mathf.Deg2Rad));
            cam.transform.SetPositionAndRotation(pos,Quaternion.Euler(0,180,0));
            for(int i=0;i<cup.Finished;i++)
            {
                float t=Time.unscaledTime-podiumStart-.17f*i;
                WatchLaunch(cupCrew[i],pos,StillWax?0:Mathf.Repeat(Mathf.Max(0,t),7)/8);
                var prize=prizes[i];
                if(prize)
                    prize.SetPositionAndRotation(prize.parent.position-Vector3.up*.167f,Quaternion.identity);
            }
        }

        void LeavePodium()
        {
            cupExit=false;
            if(!podium) return;
            podium.gameObject.SetActive(false);
            Destroy(podium.gameObject);
            podium=null;
            for(int i=0;i<cupCrew.Length;i++) { cupCrew[i]=null; prizes[i]=null; }
            rig.Eye.fieldOfView=Mathf.Clamp(ShiftPrefs.GetFloat("look.fov",70),50,105);
        }

        void DrawCup()
        {
            bool paused=page==Page.TrailPause;
            float x=paused?(canvasW-400)*.5f:24,y=(canvasH-554)*.5f;
            WaxInterface.Panel(new Rect(x,y,400,554),true);
            Write(x+27,y+20,348,24,"WERKSPOKAL    /    "+Track.Name.ToUpperInvariant(),caption);
            int top=cup.SeatAt(0);
            bool shared=cup.Finished>1 && cup.Rank(cup.SeatAt(1))==1;
            string title=paused?"Rennpause":!cup.Complete?"Zwischenstand":!CupWin?"Kein Ring getroffen":shared?"Geteilter Sieg":"Spieler "+(top+1)+" gewinnt!";
            Write(x+26,y+43,352,47,title,heading);
            Write(x+27,y+93,347,25,paused?"Spieler "+(cup.Finished+1)+" fährt   ·   "+RaceTime(sprint.Remaining)+" übrig":
                  "Bei Gleichstand zählt die längste Serie.",small);
            WaxInterface.Rule(new Rect(x+24,y+131,352,2));
            for(int i=0;i<cup.Count;i++)
            {
                bool ranked=i<cup.Finished;
                int seat=ranked?cup.SeatAt(i):i;
                var run=ranked?cup.Run(seat):paused && i==cup.Finished?sprint:null;
                float r=y+144+i*56;
                if(ranked && cup.Rank(seat)==1)
                    CastFace(new Rect(x+22,r,356,51),new Color32(130,87,41,131),8);
                Write(x+25,r+5,35,41,ranked?cup.Rank(seat)+".":"–",keycap);
                CastFace(new Rect(x+61,r+12,9,27),CupUniforms[seat].CoatColor,4);
                Write(x+80,r+5,124,39,"Spieler "+(seat+1),text);
                if(run!=null)
                {
                    Write(x+175,r+5,83,39,"Serie "+run.Longest,small);
                    Write(x+249,r+5,113,39,Points(run.Points)+" Pkt.",rightValue);
                }
                else Write(x+191,r+5,171,39,i==cup.Finished?"Als Nächstes":"Wartet",rightValue);
            }
            WaxInterface.Rule(new Rect(x+24,y+375,352,2));
            string message=cupExit?"Der ganze Pokal wird abgebrochen.":paused?"Die Zeit steht. Du kannst direkt weiterfahren.":
                cup.Complete?"Eure Einzelrekorde bleiben erhalten.":"Gebt die Steuerung an Spieler "+(cup.Finished+1)+" weiter.";
            Write(x+27,y+389,350,28,message,small);
            if(Button(x+24,y+429,352,51,cupExit?"Im Pokal bleiben":paused?"Weiterfahren":
                cup.Complete?"Revanche":"Spieler "+(cup.Finished+1)+" starten",true))
            {
                if(cupExit) cupExit=false;
                else if(paused) SetPage(Page.Game);
                else BeginTrial(trailNumber);
                return;
            }
            if(cup.Complete)
            {
                if(Button(x+24,y+489,171,41,"Streckenauswahl")) { OpenTrials(); return; }
                if(Button(x+204,y+489,172,41,"Hauptmenü")) EndSession();
            }
            else if(Button(x+24,y+489,352,41,cupExit?"Pokal wirklich abbrechen":"Pokal abbrechen"))
            {
                if(cupExit) OpenTrials();
                else cupExit=true;
            }
        }
    }
}
