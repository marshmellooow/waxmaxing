using System.Collections;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator OpenLesson(int number)
        {
            int group=SubjectGroup(number);
            if(SubjectGroup(chapter)!=group) yield return ClickAt(GuideGroup(group).center);
            for(int k=0;k<Subjects[group].Length;k++)
                if(Subjects[group][k]==number)
                {
                    if(chapter!=number) yield return ClickAt(GuideItem(k).center);
                    break;
                }
            VerifyShift(chapter==number && strip,"Kapitelauswahl "+number);
        }
        IEnumerator HandbookFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            teachPlayer=false;
            surface.Flush();
            int revision=field.Revision;
            int money=economy.Queued;
            SetPage(Page.Pause);
            yield return GalleryFrame(dir,"00-Schichtzettel.png",report);
            yield return ClickAt(BreakKey(2,1).center);
            VerifyShift(page==Page.Handbook && strip,"Handbuch im Pausenmenü");
            for(int i=0;i<Lessons.Length;i++)
            {
                yield return OpenLesson(i);
                VerifyShift(chapter==i && strip && strip.width==4096 && strip.height==(i<PocketChapter?1728:3456) &&
                    strip.name==Lessons[i] && !strip.isReadable,"Film im Werkstattwissen "+i);
                int prior=LessonFrame;
                yield return new WaitForSecondsRealtime(.29f);
                VerifyShift(LessonFrame!=prior,"Filmzeit steht");
                yield return ClickAt(GuideToggle.center);
                int paused=LessonFrame;
                yield return new WaitForSecondsRealtime(.14f);
                VerifyShift(frozen && LessonFrame==paused,"Pause nicht übernommen");
                yield return ClickAt(GuidePlayer.center);
                VerifyShift(!frozen,"Film nicht fortgesetzt");
                yield return GalleryFrame(dir,"01-"+Lessons[i]+".png",report);
                gamepad.Clear(); yield return null;
                if(i==1 || i==5) yield return GalleryFrame(dir,"02-"+Lessons[i]+"-Tasten.png",report);
            }
            yield return OpenLesson(3);
            yield return ClickAt(GuideLink.center);
            VerifyShift(page==Page.Orders && leaf==BookPart.Research && !strip,"Forschungsziel");
            ToggleOrders();
            VerifyShift(page==Page.Pause,"Zurück zur Pause");
            ToggleHandbook();yield return OpenLesson(7);
            yield return ClickAt(GuideLink.center);
            VerifyShift(page==Page.Studio && turntable,"Kerzenstube aus Handbuch");
            BackFromStudio(); ToggleOrders();
            VerifyShift(page==Page.Pause,"Rückkehr zur Pause");
            ToggleHandbook();yield return OpenLesson(0); yield return ClickAt(GuideLink.center);
            VerifyShift(page==Page.Game && waypoint.HasValue && !strip,"Ofenweg");
            ToggleHandbook(); ToggleHandbook();
            VerifyShift(page==Page.Game && revision==field.Revision && economy.Queued==money,"Handbuch verändert die Schicht");
            var cc=rig.GetComponent<CharacterController>();cc.enabled=false;
            rig.transform.position=new Vector3(4.8f,.02f,-3.7f);
            ToggleHandbook();yield return OpenLesson(8);yield return ClickAt(GuideLink.center);
            VerifyShift(page==Page.Forge && forgeAtKiln && !strip,"Direkt vom Lehrfilm an den Ofen");
            SetPage(Page.Game);cc.enabled=true;
            ToggleHandbook();yield return OpenLesson(11);yield return ClickAt(GuideLink.center);
            VerifyShift(page==Page.Garage && !strip,"Fuhrpark aus dem Handbuch");
            SetPage(Page.Game);
            ToggleHandbook();yield return OpenLesson(WheelChapter);
            yield return ClickAt(GuideToggle.center);
            yield return ClickAt(FilmStep(1).center);
            VerifyShift(frozen && LessonFrame==44 && CurrentStep==1,"Werkzeugwahl in Einzelbildern");
            yield return GalleryFrame(dir,"03-Werkzeugwahl.png",report);
            yield return ClickAt(GuideLink.center);
            VerifyShift(page==Page.SkillTree && skillSelected==ToolPlans[1] && !strip,"Werkzeug direkt aus dem Film öffnen");
            CloseSkillTree();
            cc.enabled=false;
            var root=wickBeds[0].Root;
            var spot=root-Vector3.forward*1.25f;
            rig.transform.position=new Vector3(spot.x,FindGround(spot.x,spot.z)+.05f,spot.z);
            rig.Eye.transform.LookAt(root);
            WickFrame(); Interact(false);
            VerifyShift(WickGuideIndex()==0,"Ziel am Docht");
            ToggleHandbook();
            VerifyShift(page==Page.Handbook && chapter==WickChapter && strip,"F1 öffnet die aktuelle Dochtader");
            yield return ClickAt(GuideToggle.center);
            yield return ClickAt(FilmStep(1).center);
            VerifyShift(frozen && LessonFrame==44 && CurrentStep==1,"Gabel zeigt die Ringwahl");
            yield return GalleryFrame(dir,"04-Ringwahl.png",report);
            yield return ClickAt(FilmStep(2).center);
            VerifyShift(frozen && LessonFrame==86 && CurrentStep==2,"Gabel zeigt die Ernte");
            yield return GalleryFrame(dir,"05-Ernte.png",report);
            yield return ClickAt(GuideLink.center);
            VerifyShift(page==Page.Game && wickRoute==0 && waypoint.HasValue && !strip,"Markierung am Docht");
            VerifyShift(economy.RevealWick(0) && economy.LightWick(net.LocalPlayerId,0),"Funke");
            TrackWickRoute();
            VerifyShift((waypoint.Value-wickBeds[0].Knot).sqrMagnitude<.01f,"Markierung an der Gabel");
            VerifyShift(economy.SteerWick(0,true),"Doppelring");
            TickWicks(WaxMaxing.Domain.Economy.LongWickTime);
            TrackWickRoute();
            VerifyShift((waypoint.Value-wickBeds[0].End(true)).sqrMagnitude<.01f &&
                economy.TakeWick(net.LocalPlayerId,0)>0,"Markierung am Honigwachs");
            TrackWickRoute();
            VerifyShift(!waypoint.HasValue && wickRoute<0,"Markierung endet mit der Entnahme");
            rig.ResetToDeck();
            SetPage(Page.Game);
            report.AppendLine("Zwölf Filme mit jeweils 48 Bildern, drei Pastillenfilme und zwei Werkstattfilme mit jeweils 96 Bildern. Pause über Taste, Start über Bild, Kapitelwechsel, Maus- und Controllerhinweise, Forschungsansicht, Kerzenstube, Gießerei, Fuhrpark und Ofenweg geprüft.");
            gamepad.Clear(); EndSession();
        }
    }
}
