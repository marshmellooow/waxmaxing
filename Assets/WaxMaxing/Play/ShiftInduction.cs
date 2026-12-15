using System.Collections.Generic;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const float ShotLength=5.8f, FilmLength=3*ShotLength;
        static readonly string[] FilmTitles={"Die Wachssenke", "Ofen 01", "Unter der Kruste"};
        static readonly string[] FilmLines={
            "Seit der letzten Schicht hat der Wind den alten Gießhof fast begraben. Heute heizt du ihn wieder an.",
            "Schabe Wachs von den Kuppen. Am Ofen wird deine Ladung zu Münzen für besseres Werkzeug.",
            "Unter den Dünen pulsiert ein Signal. Ab Stufe 3 zeigt dir die Karte, woher es kommt. Folge dem Hauptziel im Gussbuch."
        };
        enum Lesson { Cut, Pour, Skill, Heat, Find, Pad, Cast, Pocket, Vein, Spin, Boost, Casino, FirstShift, Imprint, Freight, Map, PressPost, Roll }
        // Values 0–5 are already on disk in older profiles.
        enum TutorialStep { Ask, Cut, WalkToKiln, Pour, Done, Skipped, Earn, Return, Smelt, Buy, Wheel, TryTool }
        TutorialStep tutorialStep;
        float tutorialChangedAt;
        bool GuidedTutorialActive => teachPlayer && !developerTest &&
            tutorialStep!=TutorialStep.Done && tutorialStep!=TutorialStep.Skipped && tutorialStep!=TutorialStep.Ask;
        bool TutorialAtKiln=>tutorialStep==TutorialStep.WalkToKiln || tutorialStep==TutorialStep.Pour || tutorialStep==TutorialStep.Return;
        bool TutorialAtWax=>tutorialStep==TutorialStep.Cut || tutorialStep==TutorialStep.Earn || tutorialStep==TutorialStep.TryTool;
        int TutorialNumber=>tutorialStep==TutorialStep.Cut?1:
            tutorialStep==TutorialStep.WalkToKiln || tutorialStep==TutorialStep.Pour?2:
            tutorialStep==TutorialStep.Buy?4:tutorialStep==TutorialStep.Wheel?5:tutorialStep==TutorialStep.TryTool?6:3;
        static Offer FirstTool=>ShopCatalog.Find(UpgradeId.Scraper);
        bool FillingFirstBag=>GuidedTutorialActive && tutorialStep==TutorialStep.Cut &&
            economy.Get(net.LocalPlayerId).Inventory<economy.Get(net.LocalPlayerId).Capacity;
        WaxField tutorialField;
        int tutorialRevision;
        Vector3 tutorialWax;
        bool hasTutorialWax;
        readonly Queue<Lesson> lessons=new Queue<Lesson>();
        int seenLessons;
        Lesson currentLesson;
        float lessonLeft, filmStarted;
        Vector3 filmPlayerAim;
        Page filmReturn;
        bool teachPlayer;
        string GuideKey => "guide.1.seat"+localSeat+"."+
            (field!=null && field.LayoutSeed!=0?field.LayoutSeed.ToString("X8")+".":"");

        void BeginInduction()
        {
            lessons.Clear(); lessonLeft=0; tutorialStep=TutorialStep.Ask; tutorialField=null;
            teachPlayer=Stage>=6 && !Application.isBatchMode && !smoke && !visualCheck && !shiftCheck &&
                !scaleCheck && !campaignCheck && !benchmarking && !crewCheck;
            if(!teachPlayer) return;
            OpenFirstRunGuide();
        }

        void OpenFirstRunGuide()
        {
            seenLessons=ShiftPrefs.GetInt(GuideKey+"lessons",0);
            tutorialStep=(TutorialStep)ShiftPrefs.GetInt(GuideKey+"tutorial",0);
            if(!ShiftPrefs.HasKey(GuideKey+"tutorial") && (seenLessons!=0 || ShiftPrefs.GetInt(GuideKey+"film",0)!=0))
                SaveTutorialStep(TutorialStep.Done);
            teachPlayer=tutorialStep!=TutorialStep.Skipped;
            if(tutorialStep==TutorialStep.Ask) SetPage(Page.TutorialChoice);
            else UpdateTutorialRoute();
        }

        void SaveTutorialStep(TutorialStep step)
        {
            if(tutorialStep==step) return;
            tutorialStep=step;
            tutorialChangedAt=Time.unscaledTime;
            tutorialField=null;
            ShiftPrefs.SetInt(GuideKey+"tutorial",(int)step);
            ShiftPrefs.Save();
        }

        void ChooseTutorial(bool start)
        {
            teachPlayer=start;
            lessons.Clear(); lessonLeft=0;
            SaveTutorialStep(start?TutorialStep.Cut:TutorialStep.Skipped);
            if(start) StartInductionFilm(Page.Game);
            else SetPage(Page.Game);
        }

        void UpdateTutorialRoute()
        {
            if(!GuidedTutorialActive) return;
            var a=economy.Get(net.LocalPlayerId);
            bool full=a.Inventory>=a.Capacity;
            bool atOven=Near(rig.transform.position,Workshop.Furnace);
            if(tutorialStep==TutorialStep.Cut || tutorialStep==TutorialStep.WalkToKiln || tutorialStep==TutorialStep.Pour)
            {
                // Capacity can grow right after a teammate rescues a pilot.
                if(full || a.Inventory>0 && tutorialStep!=TutorialStep.Cut)
                    SaveTutorialStep(atOven?TutorialStep.Pour:TutorialStep.WalkToKiln);
                else SaveTutorialStep(TutorialStep.Cut);
                return;
            }
            if(a.Owns(UpgradeId.Scraper) && !full)
            {
                if(tutorialStep!=TutorialStep.TryTool) SaveTutorialStep(TutorialStep.Wheel);
                return;
            }
            if(full) { SaveTutorialStep(TutorialStep.Return);return; }
            long need=FirstTool.Price*Economy.Coin-a.Money;
            if(need<=0) SaveTutorialStep(TutorialStep.Buy);
            else
            {
                long pending=economy.Queued==0?0:economy.PendingWages(a.Id);
                if(pending>=need) SaveTutorialStep(TutorialStep.Smelt);
                else if(a.Inventory>0 && (tutorialStep==TutorialStep.Return || economy.CargoWages(a)>=need-pending))
                    SaveTutorialStep(TutorialStep.Return);
                else SaveTutorialStep(TutorialStep.Earn);
            }
        }

        void ConfirmTutorialCut(int tool)
        {
            if(!GuidedTutorialActive) return;
            if((tutorialStep!=TutorialStep.Wheel && tutorialStep!=TutorialStep.TryTool) || tool!=1)
            { UpdateTutorialRoute(); return; }
            seenLessons|=(1<<(int)Lesson.Cut)|(1<<(int)Lesson.Pour)|(1<<(int)Lesson.Skill)|(1<<(int)Lesson.FirstShift);
            ShiftPrefs.SetInt(GuideKey+"lessons",seenLessons);
            SaveTutorialStep(TutorialStep.Done);
            currentLesson=Lesson.FirstShift; lessonLeft=9;
        }

        bool TutorialTarget(out Vector3 target,out Sign symbol)
        {
            if(TutorialAtKiln)
            { target=Workshop.Furnace;symbol=Sign.Fire;return true; }
            if(tutorialStep==TutorialStep.Buy)
            { target=Workshop.Terminal;symbol=Sign.Tools;return true; }
            target=default;symbol=Sign.Tools;
            if(!TutorialAtWax || Time.unscaledTime-lastContactAt<3.25f) return false;
            if(field!=tutorialField || field.Revision!=tutorialRevision)
            {
                tutorialField=field; tutorialRevision=field.Revision;
                hasTutorialWax=LocateTutorialWax(out tutorialWax);
            }
            target=tutorialWax;
            return hasTutorialWax;
        }

        void DrawTutorialWaypoint(float cx,float cy)
        {
            if(!TutorialTarget(out var target,out var symbol)) return;
            if(!TutorialAtWax)
            {
                if(Near(rig.transform.position,target)) return;
                target+=Vector3.up*.35f;
            }
            DrawWaypoint(target,symbol,cx,cy);
        }

        bool LocateTutorialWax(out Vector3 target)
        {
            // Start at the edge of the deck, then search the entry strip of an already mined world.
            for(int ring=0;ring<=20;ring++)
            for(int dz=0;dz<=ring;dz++)
            for(int dx=-ring;dx<=ring;dx++)
            {
                if(dz!=ring && Mathf.Abs(dx)!=ring) continue;
                float x=Workshop.Spawn.x+.125f+dx*1.5f,z=.625f+dz*1.5f;
                int cx=Mathf.FloorToInt(x/WaxField.Cell), cz=Mathf.FloorToInt(z/WaxField.Cell);
                if(cx<0 || cx>=field.Width || cz>=field.Depth) continue;
                float y=FindGround(x,z);
                int row=field.ZeroRow+Mathf.FloorToInt((y-.001f)/WaxField.Cell);
                if(row<0 || row>=field.Height || field.GetDensity(cx,row,cz)<25 || field.MaterialAt(cx,row,cz)!=0) continue;
                target=new Vector3(x,y+.08f,z); return true;
            }
            target=default; return false;
        }

        void TutorialInstruction(out string title,out string detail,out string icon)
        {
            var a=economy.Get(net.LocalPlayerId);
            bool toggle=ShiftPrefs.GetInt("work.toggle",0)==1;
            string use=ActionHint("Work")+(toggle?" drücken":" halten");
            string bag=Wu(a.Inventory)+" / "+Wu(a.Capacity)+" WU";
            string purse=Money(a.Money)+" / "+FirstTool.Price+" Münzen";
            string dial=ActionHint("ToolWheel")+" halten";
            icon="tool";
            switch(tutorialStep)
            {
                case TutorialStep.Cut:
                case TutorialStep.Earn:
                    bool first=tutorialStep==TutorialStep.Cut;
                    title=first?"Fülle deine Tasche   ·   "+bag:"Spare für den Handschaber   ·   "+purse;
                    if(selected==3) detail=dial+" und die Klinge oben wählen.";
                    else if(!first && (a.Inventory==0 || Near(rig.transform.position,Workshop.Furnace)))
                        detail=economy.Queued>0?"Der Ofen zahlt automatisch. Hol die nächste Ladung.":"Schabe mehr Wachs und bring es zu Ofen 01.";
                    else if(a.Inventory==0)
                        detail=use+" und über helles Wachs ziehen. Gehen mit "+(gamepad.Active?"dem linken Stick":
                            ActionHint("Forward")+ActionHint("Left")+ActionHint("Back")+ActionHint("Right"))+".";
                    else detail=a.Momentum>=100?ActionHint("Fan")+" auf Wachs drücken. Der Fächer löst einen breiten Streifen.":
                        (toggle && toggled?"Beim Schaben":use+" und die Klinge")+" seitlich ziehen. Schwung   "+a.Momentum+" / 100";
                    break;
                case TutorialStep.WalkToKiln:
                case TutorialStep.Return:
                case TutorialStep.Pour:
                    icon="fire";
                    if(Near(rig.transform.position,Workshop.Furnace))
                    {
                        title="Wirf dein Wachs ein";
                        detail=economy.Queued>=economy.BufferCapacity?"Der Ofen ist voll. Warte kurz auf Platz.":
                            ActionHint("Use")+" drücken   ·   Der Ofen schmilzt dein Wachs zu Münzen.";
                    }
                    else
                    {
                        title=a.Inventory>=a.Capacity?"Tasche voll   ·   zu Ofen 01":"Bring dein Wachs zu Ofen 01";
                        detail=DistanceInk(Vector3.Distance(rig.transform.position,Workshop.Furnace))+"   ·   Folge der Flamme.";
                    }
                    break;
                case TutorialStep.Smelt:
                    icon="coin";title="Der Ofen zahlt aus   ·   "+purse;
                    detail="Die Ladung reicht. Gleich geht’s zur Werkbank.";
                    break;
                case TutorialStep.Buy:
                    title="Hol den Handschaber   ·   "+FirstTool.Price+" Münzen";
                    detail=Near(rig.transform.position,Workshop.Terminal)?ActionHint("Use")+"   Werkbank öffnen":
                        "Zur Werkbank   ·   "+DistanceInk(Vector3.Distance(rig.transform.position,Workshop.Terminal));
                    break;
                case TutorialStep.Wheel:
                    title="Öffne dein Werkzeugrad";
                    detail=dial+"   ·   Oben rechts den Handschaber wählen und loslassen.";
                    break;
                default:
                    title="Teste den Handschaber";
                    detail=selected==1?use+" und eine dünne Scheibe vom hellen Wachs ziehen.":
                        dial+"   ·   Oben rechts den Handschaber wählen.";
                    break;
            }
        }

        void StartInductionFilm(Page returnTo)
        {
            filmReturn=returnTo; filmStarted=Time.unscaledTime; filmPlayerAim=rig.Eye.transform.eulerAngles;
            SetPage(Page.Intro); rig.Overview(true); PoseInductionFilm();
        }
        void EndInductionFilm()
        {
            if(teachPlayer && !visualCheck) { ShiftPrefs.SetInt(GuideKey+"film",1); ShiftPrefs.Save(); }
            SetPage(filmReturn);
            if(filmReturn==Page.Game && GuidedTutorialActive && tutorialStep==TutorialStep.Cut &&
               (rig.transform.position-Workshop.Spawn).sqrMagnitude<.26f &&
               LocateTutorialWax(out var wax) && (wax-rig.Eye.transform.position).sqrMagnitude<7.9f)
                rig.FaceFirstCut(wax-Vector3.up*.08f);
        }
        void PoseInductionFilm()
        {
            float t=Mathf.Clamp(Time.unscaledTime-filmStarted,0,FilmLength-.001f);
            int shot=(int)(t/ShotLength);
            float travel=StillWax?.5f:Mathf.SmoothStep(0,1,(t-shot*ShotLength)/ShotLength);
            rig.Eye.fieldOfView=shot==1?54:62;
            float width=field.Width*WaxMaxing.World.WaxField.Cell, depth=field.Depth*WaxMaxing.World.WaxField.Cell;
            Vector3 eye,target;
            if(shot==0)
            {
                eye=new Vector3(width*(.64f-.10f*travel),10+1.5f*travel,depth*.68f);
                target=new Vector3(width*.18f,1.1f,0);
            }
            else if(shot==1)
            {
                eye=Workshop.Furnace+new Vector3(2.4f-travel*.85f,.95f+travel*.18f,2.7f);
                target=Workshop.Furnace+new Vector3(-.2f,.17f,0);
            }
            else
            {
                eye=new Vector3(width*.17f+2.5f*travel,4.7f+travel,depth*.26f);
                target=new Vector3(width*.55f,2,depth*.80f);
            }
            rig.Eye.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
        }
        void DrawInductionFilm()
        {
            float t=Mathf.Clamp(Time.unscaledTime-filmStarted,0,FilmLength-.001f);
            int shot=(int)(t/ShotLength);
            float local=t-shot*ShotLength;
            var ink=new Color32(35,24,28,253);
            Fill(new Rect(0,0,canvasW,47),ink);
            Fill(new Rect(0,canvasH-135,canvasW,135),ink);
            if(!StillWax)
            {
                float fade=1-Mathf.Clamp01(Mathf.Min(local,ShotLength-local)/.35f);
                Fill(new Rect(0,47,canvasW,canvasH-182),new Color(.095f,.06f,.065f,fade));
            }
            float left=Mathf.Max(39,(canvasW-1120)*.5f);
            Write(left,7,500,31,"WAXMAXING    /    SCHICHTFILM",caption);
            if(Button(canvasW-left-205,4,205,38,gamepad.Active?"Film überspringen · B":"Film überspringen · Esc")) EndInductionFilm();
            Write(left,canvasH-120,canvasW-left*2,42,FilmTitles[shot],heading);
            Write(left,canvasH-76,canvasW-left*2,35,FilmLines[shot],text);
            for(int i=0;i<3;i++)
            {
                var line=new Rect(left+i*47,canvasH-19,39,3);
                Fill(line,BronzeRim);
                line.width*=Mathf.Clamp01((t-i*ShotLength)/ShotLength); Fill(line,HotCore);
            }
        }

        void Teach(Lesson lesson)
        {
            if(!teachPlayer || developerTest || GuidedTutorialActive || (seenLessons & (1<<(int)lesson))!=0 || lessons.Contains(lesson)) return;
            lessons.Enqueue(lesson);
        }
        void TeachAction(Act action,int amount)
        {
            if(GuidedTutorialActive)
            {
                if((action==Act.Deposit || action==Act.Dispatch) && amount>0)
                {
                    if(tutorialStep==TutorialStep.Pour || tutorialStep==TutorialStep.WalkToKiln || tutorialStep==TutorialStep.Cut)
                        SaveTutorialStep(TutorialStep.Return);
                    UpdateTutorialRoute();
                }
                if(action==Act.Buy && amount==(int)UpgradeId.Scraper)
                {
                    UpdateTutorialRoute();
                    if(page==Page.Shop) SetPage(Page.Game);
                }
                return;
            }
            switch(action)
            {
                case Act.Deposit: if(amount>0) { Teach(Lesson.Pour); if(GoldEnabled && economy.Delivered>=12000) Teach(Lesson.Map); } break;
                case Act.Buy: Teach(Lesson.Skill); break;
                case Act.Find: Teach(Lesson.Find); break;
                case Act.PlacePad: Teach(Lesson.Pad); break;
                case Act.CastBlade: Teach(Lesson.Cast); break;
                case Act.PocketPick: break; // The pocket itself shows the effect and the film key.
                case Act.Wick: if((amount&7)==0) Teach(Lesson.Vein); break;
                case Act.Spin: Teach(Lesson.Spin); break;
                case Act.Boost: Teach(Lesson.Boost); break;
                case Act.Casino: Teach(Lesson.Casino); break;
            }
        }
        void AdvanceLesson()
        {
            if(developerTest || FollowingRoute) return;
            lessonLeft-=Time.unscaledDeltaTime;
            if(lessonLeft>0 || lessons.Count==0) return;
            currentLesson=lessons.Dequeue(); lessonLeft=7.5f;
            seenLessons|=1<<(int)currentLesson;
            if(!visualCheck) { ShiftPrefs.SetInt(GuideKey+"lessons",seenLessons); ShiftPrefs.Save(); }
        }
        bool DrawLesson(ref string title,ref string detail,out string icon)
        {
            icon="tool";
            if(lessonLeft<=0 || developerTest) return false;
            switch(currentLesson)
            {
                case Lesson.FirstShift: icon="mark"; title="Erste Schicht geschafft"; detail=ActionHint("Orders")+"   Hauptziel   ·   Ab Forschungsstufe 3 kannst du das Signal orten."; break;
                case Lesson.Imprint: icon="gear"; title="Eine neue Prägung"; detail="Wähle mit "+ActionHint("Orders")+" das Schwungrad für mehr Schwung oder den breiten Fächer."; break;
                case Lesson.Freight: icon="pack"; title="Die Talpost fliegt für dich"; detail="Halbvolle Tasche und voller Schwung? "+ActionHint("Dispatch")+" schickt das Wachs zum Ofen."; break;
                case Lesson.PressPost: icon="pad"; title="Abholung am Abbau-Pad"; detail=ActionHint("Chart")+" öffnet die Karte. Wähle ein zu einem Viertel gefülltes Pad und sende es mit vollem Schwung zum Ofen."; break;
                case Lesson.Roll: icon="tool"; title="Rollschnitt"; detail="Zieh die Klinge seitlich weiter. Mit goldenem Span und vollem Schwung löst "+ActionHint("Fan")+" eine größere Bahn."; break;
                case Lesson.Map: icon="mark"; title="Unterwegs im Kerzental"; detail=ActionHint("Chart")+" öffnet die Revierkarte. Mit "+ActionHint("View")+" wechselst du die Kameraperspektive."; break;
                case Lesson.Cut: title="Dein erster Span"; detail="Bring das Wachs zum Ofen. Mit "+ActionHint("Use")+" wirfst du es ein."; break;
                case Lesson.Pour: icon="fire"; title="Der Ofen übernimmt"; detail="Deine Ladung schmilzt von selbst. Die Münzen landen in deiner Tasche."; break;
                case Lesson.Skill: title="Erster Ausbau"; detail=ActionHint("Skills")+" öffnet den Skillbaum. Werkzeugtraining wirkt auch nach dem Wechsel."; break;
                case Lesson.Heat: icon="fire"; title="Das Wachs ist jetzt weich"; detail=(gamepad.Active?"Mit LB / RB":"Mit dem Mausrad")+" zur Klinge oder Schaufel wechseln und die Stelle abtragen."; break;
                case Lesson.Find: icon="mark"; title="Fund geborgen"; detail="Manche Funde verraten mehr über das Revier. Halte die nächste Schicht im Blick."; break;
                case Lesson.Pad: icon="pad"; title="Dein Pad arbeitet"; detail=ActionHint("Use")+" leert es. "+ActionHint("PlacePad")+" nimmt es mit. "+ActionHint("Chart")+" zeigt die Talpost ab zehn Stempeln."; break;
                case Lesson.Cast: title="Deine eigene Gussklinge"; detail="Probiere die Form mit Handklinge oder Handschaber am Wachs aus."; break;
                case Lesson.Pocket: icon="pack"; title="Fund in der Tasche"; detail=ActionHint("Pocket")+" verbraucht die Pastille und aktiviert ihren Effekt."; break;
                case Lesson.Vein: icon="fire"; title="Eine Dochtader liegt frei"; detail="Zünde den Docht an. Ziele dann auf einen Ring und bestätige mit "+ActionHint("Use")+"."; break;
                case Lesson.Spin: icon="mark"; title="Schatzkiste geöffnet"; detail="Jede Kassette lässt sich einmal drehen. Vermessungsstäbe weisen zu weiteren Kisten."; break;
                case Lesson.Boost: icon="fire"; title="Der Ofen brennt heißer"; detail="Fülle Wachs nach, solange der Schmelzboost läuft."; break;
                default: icon="pack"; title="Einsatz am Automaten"; detail="Prüfe das Ergebnis am Gerät, bevor du erneut Wachs setzt."; break;
            }
            return true;
        }
    }
}
