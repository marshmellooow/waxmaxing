using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        PocketWax lastPocket,looseWax;
        float pocketShownAt=-20;
        PocketWax PocketTopic()
        {
            string id=net.LocalPlayerId;
            var kind=economy.Pocket(id);
            if(kind==PocketWax.Empty && page==Page.Game) kind=looseWax;
            if(kind==PocketWax.Empty) kind=economy.FindEffect(id);
            if(kind==PocketWax.Empty) kind=lastPocket;
            if(kind==PocketWax.Empty && pocketTarget>=0)
                kind=Economy.WaxAt(pocketTarget,economy.FindTurn(pocketTarget));
            return kind==PocketWax.Empty?PocketWax.Glide:kind;
        }

        void FilmFromMap()
        {
            int n=NearestPin();
            PocketWax k=pocketTarget>=0?Economy.WaxAt(pocketTarget,economy.FindTurn(pocketTarget)):
                n>=0?pins[n].Kind:PocketTopic();
            ShowPocketFilm(k);
        }
        void ShowPocketFilm(PocketWax kind)
        {
            if(!HasFinds || trial || kind==PocketWax.Empty) return;
            ShowLesson(PocketChapter+(int)kind-1);
        }
        void TogglePocketFilm()
        {
            if(page==Page.Handbook) { ToggleHandbook();return; }
            if(page==Page.Game || page==Page.Pause) ShowPocketFilm(PocketTopic());
        }
        int ClosestWax(PocketWax kind)
        {
            int slot=-1;float min=float.PositiveInfinity;
            for(int i=0;i<Economy.PocketSites;i++)
            {
                if(Economy.WaxAt(i,economy.FindTurn(i))!=kind) continue;
                float sq=(rig.transform.position-findSites[i]).sqrMagnitude;
                if(sq>=min) continue;
                slot=i; min=sq;
            }
            return slot;
        }
        void RouteToLesson()
        {
            int chosen=ClosestWax(LessonWax);
            if(chosen<0) return;
            if(readFrom!=Page.Orders) orderReturn=readFrom;
            SetPage(Page.Orders);leaf=BookPart.Map;filter=MapLayer.Pastilles;
            MarkPastille(chosen);
        }

        void PocketDescription(out string copy,out string status,out string link)
        {
            string who=net.LocalPlayerId;
            bool live=economy.FindEffect(who)==LessonWax;
            int units=economy.FindRemaining(who);
            status=live?LessonWax==PocketWax.Glide?"Noch "+units+" s":units==1?"Noch 1 Ladung":"Noch "+units+" Ladungen":
                economy.Pocket(who)==LessonWax?"In deiner Dose":LessonWax==PocketWax.Glide?"30 Sekunden":"3 Ladungen";
            link=ClosestWax(LessonWax)<0?"Derzeit vergriffen":"Auf Karte zeigen";
            switch(LessonWax)
            {
                case PocketWax.Glide:
                    copy="Du gleitest 30 Sekunden auf Kufen und wirst bergab schneller. Zum Bremsen "+
                        (gamepad.Active?"den linken Stick zurückziehen.":ActionHint("Back")+" halten.");
                    break;
                case PocketWax.Split:
                    copy="Schneide zwei Rinnen mit etwa 50 cm Abstand. Die Platte dazwischen löst sich. Mit der Gabelklinge reicht ein Schnitt. Drei Platten pro Pastille.";
                    break;
                default:
                    copy="Beim Schaben sucht ein goldener Ring im Umkreis von 24 m. Ein türkiser Kreis zeigt den nächsten Schatz oder Docht. Pro Pastille hast du drei Versuche.";
                    break;
            }
        }
        Rect GuideSpeed=>new Rect(GuidePlayer.xMax-104,GuideBox.y+24,104,42);
        Rect FilmStep(int step)
        {
            var f=GuidePlayer;
            float w=(f.width-14)/3;
            return new Rect(f.x+(w+7)*step,f.yMax+50,w,36);
        }
        int MiddleStart=>chapter==WickChapter?26:chapter==WheelChapter?22:18;
        int ResultStart=>chapter==WickChapter?58:chapter==WheelChapter?66:
            LessonWax==PocketWax.Glide?62:LessonWax==PocketWax.Split?52:63;
        int CurrentStep=>LessonFrame<MiddleStart?0:LessonFrame<ResultStart?1:2;
        void GoToStep(int n)
        {
            // Paused clips, including reduced-motion mode, land on a frame
            // showing the action. During playback give it its full lead-in.
            int k=n==0?0:n==1?MiddleStart:ResultStart;
            if(frozen && !IsPocketFilm) k=n==0?16:n==1?44:86;
            else if(frozen) k=n==0?6:n==1?LessonWax==PocketWax.Glide?40:43:
                LessonWax==PocketWax.Glide?73:LessonWax==PocketWax.Split?54:82;
            SetLessonFrame(k,!frozen);
        }
        bool StepFilmKey()
        {
            if(page!=Page.Handbook || !HasFilmSteps) return false;
            bool next=Input.GetKeyDown(KeyCode.RightArrow) || gamepad.Press(WorkshopPad.Key.RB);
            bool prev=Input.GetKeyDown(KeyCode.LeftArrow) || gamepad.Press(WorkshopPad.Key.LB);
            if(!next && !prev) return false;
            GoToStep((CurrentStep+(prev?2:1))%3);
            return true;
        }
        void DrawFilmSteps()
        {
            bool glide=LessonWax==PocketWax.Glide, split=LessonWax==PocketWax.Split;
            int current=CurrentStep;
            if(!IsPocketFilm) { WorkshopSteps(current);return; }
            if(IconKey(FilmStep(0),Sign.Pastille,"Aktivieren",current==0,true)) GoToStep(0);
            if(IconKey(FilmStep(1),glide?Sign.Glide:split?Sign.Tools:Sign.Bell,
                glide?"Abfahrt":split?"Zwei Rinnen":"Suchring",current==1,true)) GoToStep(1);
            if(IconKey(FilmStep(2),glide?Sign.Hold:split?Sign.Lift:Sign.Locate,
                glide?"Bremsen":split?"Platte lösen":"Echo",current==2,true)) GoToStep(2);
        }

        string PocketSubtitle(int frame)
        {
            if(frame<10) return ActionHint("Use")+"   Einstecken";
            if(frame<18) return ActionHint("Pocket")+"   Aktivieren";
            if(LessonWax==PocketWax.Glide)
                return frame<34?"Im Gefälle anrollen":frame<62?"Tempo aufnehmen und lenken":
                    gamepad.Active?"Stick zurück zum Bremsen":ActionHint("Back")+"   Bremsen";
            if(LessonWax==PocketWax.Split)
                return frame<29?ActionHint("Work")+"   Erste Rinne schneiden":frame<40?"Ein Stück zur Seite":
                    frame<52?ActionHint("Work")+"   Daneben schneiden":frame<65?"Die Platte löst sich":"Noch zwei Platten übrig";
            return frame<29?ActionHint("Work")+"   Wachs anschaben":frame<62?"Gold sucht im Umkreis von 24 m":
                frame<80?"Türkis zeigt den Fund":"Hier weitergraben";
        }
    }
}
