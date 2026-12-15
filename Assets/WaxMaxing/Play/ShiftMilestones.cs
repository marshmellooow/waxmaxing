using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        enum Milestone { None, Research, Pilot, Core, Hull, Ready }
        const float BadgeLife=4.2f;
        struct MilestoneNotice
        {
            public Milestone Kind;
            public int Stage;
            public bool Pilot;
        }
        MilestoneNotice activeAward,queuedAward;
        float badgeAge,badgeClearance;
        int previousChapter;
        bool pilotUnlocked;
        GUIStyle badgeTitle,badgeNumeral;

        void ClearMilestones()
        {
            activeAward=queuedAward=default;
            previousChapter=0;
            pilotUnlocked=false;
            badgeAge=badgeClearance=0;
        }

        void ReadMilestones()
        {
            if(economy.FinaleUnlocked && digSite!=null) finalSurvey=digSite.Survey(true);
            previousChapter=JourneyChapter;
            pilotUnlocked=economy.HasPilot;
        }

        void ObserveMilestones(bool level)
        {
            int chapter=JourneyChapter;
            bool pilot=economy.HasPilot;
            bool unlocked=pilot && !pilotUnlocked;
            var kind=Milestone.None;
            if(chapter>previousChapter && chapter>=6 && chapter<=8)
                kind=chapter==8?Milestone.Ready:chapter==7?Milestone.Hull:Milestone.Core;
            else if(level) kind=Milestone.Research;
            else if(unlocked) kind=Milestone.Pilot;
            previousChapter=chapter;
            pilotUnlocked=pilot;
            if(economy.Completed) { activeAward=queuedAward=default;return; }
            if(kind==Milestone.None || trial || rehearsalView) return;
            // Keep the latest useful milestone if automation progresses while
            // the book is open. Never replay a backlog when the player returns.
            if(kind==Milestone.Pilot && queuedAward.Kind==Milestone.Research)
            { queuedAward.Pilot=true; return; }
            queuedAward=new MilestoneNotice {Kind=kind,Stage=economy.Phase,Pilot=unlocked};
        }

        bool AwardVisible=>playing && GoldEnabled && !trial && !rehearsalView && !watching && !Racing &&
            photo==null && (page==Page.Game || page==Page.Driving) && !GuidedTutorialActive;

        void TickMilestones(float dt)
        {
            if(activeAward.Kind==Milestone.None && queuedAward.Kind==Milestone.None) return;
            if(LaunchPlaying || !playing) {activeAward=queuedAward=default;return;}
            if(!AwardVisible) return;
            if(activeAward.Kind!=Milestone.None)
            {
                badgeAge+=Mathf.Min(.1f,dt);
                if(badgeAge<BadgeLife) return;
                activeAward=default;
            }
            if(queuedAward.Kind==Milestone.None) return;
            activeAward=queuedAward;
            queuedAward=default;
            badgeAge=badgeClearance=0;
            sound.Cue(activeAward.Kind==Milestone.Research?"aufstieg":"fundsignal");
        }

        void AwardCopy(MilestoneNotice award,out Sign mark,out string title,out string subtitle,out string next)
        {
            mark=Sign.Layers;
            next=ActionHint("Orders")+"   Hauptziel im Gussbuch";
            switch(award.Kind)
            {
                case Milestone.Pilot:
                    mark=Sign.Auto;
                    title="Autopilot bereit";
                    subtitle="Die Flotte kann jetzt selbst abbauen.";
                    next=ActionHint("Garage")+(owner?"   Abbauplan erstellen":"   Fuhrpark ansehen");
                    break;
                case Milestone.Core:
                    mark=Sign.Locate;
                    title="Kern einsatzbereit";
                    subtitle="Die tiefste Wachsschicht lässt sich lösen.";
                    next=ActionHint("Chart")+"   Funksignal   ·   "+SignalRegion;
                    break;
                case Milestone.Hull:
                    mark=Sign.Rocket;
                    title="Schiff entdeckt";
                    subtitle="Lege Einstieg, Wachstanks und Schacht frei.";
                    break;
                case Milestone.Ready:
                    mark=Sign.Rocket;
                    title="Startplatz frei";
                    subtitle=economy.OnlineCount>1?ReadyCount+" / "+economy.OnlineCount+" Personen bereit":"Du entscheidest, wann es losgeht.";
                    next=ActionHint("Ready")+"   "+(LocalReady?"Bereitschaft zurückziehen":economy.OnlineCount>1?"Zum Start bereitmelden":"Schiff starten");
                    break;
                default:
                    title="Forschungsstufe "+award.Stage;
                    subtitle=StagePrizes[award.Stage];
                    if(award.Stage==1) next=ActionHint("Garage")+"   Fuhrpark aktivieren";
                    else if(award.Stage==3)
                    {
                        if(award.Pilot) subtitle="Walzenbär, Kaufplan und Autopilot";
                        next=ActionHint("Chart")+"   Funksignal   ·   "+SignalRegion;
                    }
                    else if(award.Pilot) next=ActionHint("Garage")+"   Autopilot jetzt verfügbar";
                    else if(award.Stage==5) next=ActionHint("Orders")+"   Hauptziel   ·   Zum Kern";
                    break;
            }
            if(page==Page.Driving && award.Kind!=Milestone.Pilot &&
                !(award.Kind==Milestone.Research && (award.Stage==1 || award.Stage==2 && award.Pilot)))
            {
                string hint=award.Kind==Milestone.Ready?ActionHint("Ready")+"   Startfreigabe":
                    award.Kind==Milestone.Core || award.Stage==3?ActionHint("Chart")+"   Funksignal":
                    ActionHint("Orders")+"   Hauptziel";
                next=ActionHint("Use")+"   Aussteigen   ·   "+hint;
            }
        }

        void DrawMilestone()
        {
            if(activeAward.Kind==Milestone.None || !AwardVisible || Event.current.type!=EventType.Repaint) return;
            SignStyles();
            if(badgeTitle==null)
            {
                badgeTitle=Label(heading.font,26,Silk,true);
                badgeNumeral=Label(heading.font,38,HotCore,true,TextAnchor.MiddleCenter);
            }
            AwardCopy(activeAward,out var mark,out var title,out var subtitle,out var next);
            bool level=activeAward.Kind==Milestone.Research;
            float t=badgeAge;
            bool still=StillWax;
            float enter=still?1:Mathf.SmoothStep(0,1,t/.31f);
            float fade=still?1:enter*Mathf.SmoothStep(0,1,(BadgeLife-t)/.41f);
            if(fade<=0) return;
            var old=GUI.color;
            Color tint=old*new Color(1,1,1,fade);
            GUI.color=tint;
            float w=Mathf.Max(458,Mathf.Max(LineSize(title,badgeTitle),Mathf.Max(LineSize(subtitle,signValue),LineSize(next,signFoot)))+151);
            // The track may be pushed down by a tall objective or the Goldspur
            // panel. Retain the gap even if the song card fades first.
            if(showSpotify && SpotifyInGame && spotifyCard.Active(Time.unscaledTime))
                badgeClearance=Mathf.Max(badgeClearance,Mathf.Max(spotifyCard.Top,spotifyTop)+94);
            float top=Mathf.Max(badgeClearance,canvasH*.5f-188+(1-enter)*18);
            var r=new Rect((canvasW-w)*.5f,top,w,123);
            // Rounded textures have an explicit colour independent of GUI.color.
            void Face(Rect box,Color colour,float radius)=>CastFace(box,tint*colour,radius);
            Face(new Rect(r.x+2,r.y+5,w,123),new Color32(32,14,26,107),19);
            Face(r,Brass,18);
            Face(Inset(r,2),new Color32(54,32,34,249),16);
            Face(new Rect(r.x+107,r.y+16,2,91),BronzeRim,1);
            Vector2 hub=new Vector2(r.x+56,r.center.y);
            float pulse=still?0:Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.18f)/.32f));
            float size=77+7*pulse;
            Face(Square(hub,size),HotCore,size*.5f);
            Face(Square(hub,size-4),BronzeRim,size*.5f);
            Face(Square(hub,size-10),JadeInk,size*.5f);
            if(level)
                Write(hub.x-31,hub.y-29,62,54,activeAward.Stage.ToString(),badgeNumeral);
            else Glyph(Square(hub,42),mark,HotCore);
            for(int i=0;i<5;i++)
            {
                float a=(i-2)*.36f;
                Vector2 dot=hub+new Vector2(Mathf.Sin(a),Mathf.Cos(a))*(size*.5f-3);
                bool on=i<activeAward.Stage && (still || t>.18f+.115f*i);
                Face(Square(dot,10),PressInk,5);
                Face(Square(dot,7),on?(Color)Mint:ColdPipe,4);
            }
            float tx=r.x+126,lane=r.width-142;
            Write(tx,r.y+12,lane,37,title,badgeTitle);
            Write(tx,r.y+49,lane,27,subtitle,signValue);
            Write(tx,r.y+80,lane,25,next,signFoot);
            if(!still)
            {
                Face(new Rect(tx,r.y+110,(lane-9)*(1-t/BadgeLife),2),BronzeRim,1);
                // The two groups of sparks follow the two high notes of the seal.
                for(int i=0;i<14;i++)
                {
                    float age=(t-(i%2==0?.532f:.763f)-.02f*(i%3))/.84f;
                    if(age<=0 || age>=1) continue;
                    float a=i*2.39996f;
                    float radius=38+age*(25+8*(i%3));
                    Vector2 at=hub+new Vector2(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius+24*age*age);
                    if(at.x>=r.x+105) continue;
                    float side=(i%2==0?8:6)*Mathf.Sin(age*Mathf.PI);
                    Glyph(Square(at,side+2),Sign.Star,i%2==0?HotCore:(Color)Mint);
                }
            }
            GUI.color=old;
        }
    }
}
