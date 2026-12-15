using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator CheckFirstRunTutorial(string dir,StringBuilder report)
        {
            string id=net.LocalPlayerId;
            int savedSeat=localSeat,oldTool=selected,oldPrevious=previousTool;
            var oldUnlock=skillUnlock; float oldUnlockAt=skillUnlockAt;
            bool oldRelease=waitForWorkRelease,oldToggled=toggled;
            var savedStep=tutorialStep; var savedPage=page;
            bool savedTeaching=teachPlayer, savedCut=firstCut;
            int savedSeen=seenLessons; var savedLessons=lessons.ToArray();
            var savedLesson=currentLesson; float savedLeft=lessonLeft, savedContact=lastContactAt;
            var savedField=field; var savedEconomy=economy; long savedSequence=sequence; int savedPose=poseNumber;
            bool hadSchedule=lastTool.TryGetValue(id,out float savedSchedule);
            var savedLease=lease; var savedJournal=journal;
            string savedNotice=notice; float savedNoticeUntil=noticeUntil;
            var camera=rig.Eye.transform; var body=rig.GetComponent<CharacterController>();
            var feet=rig.transform.position; var facing=rig.transform.rotation;
            var eye=camera.localPosition; var aim=camera.localRotation; bool controller=body.enabled;
            var random=UnityEngine.Random.state;

            // Real seats are 0–4. A failed earlier test may have left its own key behind.
            localSeat=-1;
            while(ShiftPrefs.HasKey(GuideKey+"tutorial") || ShiftPrefs.HasKey(GuideKey+"film") ||
                  ShiftPrefs.HasKey(GuideKey+"lessons")) localSeat--;
            try
            {
                lease=null; journal=null;
                economy=new Economy(id,Stage,field.LayoutSeed); sequence=0; lastTool.Remove(id);
                field=WaxField.Restore(savedField.Capture()); surface.Bind(field); surface.Flush();
                firstCut=false; seenLessons=0; lessonLeft=0; lessons.Clear();
                OpenTestTutorial();
                if(tutorialStep!=TutorialStep.Ask || page!=Page.TutorialChoice)
                    throw new InvalidDataException("Der erste Run zeigt keine Tutorialauswahl.");
                yield return GalleryFrame(dir,"Tutorial-Auswahl.png",report);
                ChooseTutorial(false);
                ExpectTutorial(TutorialStep.Skipped,Page.Game);
                OpenTestTutorial();
                ExpectTutorial(TutorialStep.Skipped,Page.Game);
                Teach(Lesson.Cut);
                if(GuidedTutorialActive || lessons.Count!=0)
                    throw new InvalidDataException("Trotz übersprungenem Tutorial ist eine Einweisung aktiv.");
                report.AppendLine("Überspringen führt sofort ins Spiel und bleibt beim nächsten Einstieg erhalten.");

                ShiftPrefs.DeleteKey(GuideKey+"tutorial");
                ShiftPrefs.DeleteKey(GuideKey+"film");
                ShiftPrefs.DeleteKey(GuideKey+"lessons");
                OpenTestTutorial();
                rig.ResetToDeck();
                ChooseTutorial(true);
                ExpectTutorial(TutorialStep.Cut,Page.Intro);
                EndInductionFilm();
                ExpectTutorial(TutorialStep.Cut,Page.Game);
                body.enabled=false;
                Vector3 target;
                if(!LocateTutorialWax(out target)) throw new InvalidDataException("Der Wegweiser findet kein Startwachs.");
                if(Vector3.Angle(camera.forward,target-Vector3.up*.08f-camera.position)>.35f)
                    throw new InvalidDataException("Blick nach dem Film liegt nicht auf der ersten Wachskante.");
                yield return GalleryFrame(dir,"Tutorial-Erster-Schnitt.png",report);
                MarkPastille(2);
                VerifyShift(FollowingRoute && pocketTarget==2 && GuidedTutorialActive,"Gewähltes Ziel während der Einführung");
                yield return GalleryFrame(dir,"Tutorial-Eigenes-Ziel.png",report);
                ClearDestination();
                ExpectTutorial(TutorialStep.Cut,Page.Game);

                MarkLocalWork(false);
                ExpectTutorial(TutorialStep.Cut,Page.Game);
                Send(Act.Cut,0);
                int cargo=economy.Get(id).Inventory;
                if(cargo<=0) throw new InvalidDataException("Der erste Schnitt hat kein Wachs gelöst.");
                ExpectTutorial(TutorialStep.Cut,Page.Game);
                yield return GalleryFrame(dir,"Tutorial-Erste-Ladung.png",report);
                rig.transform.position=new Vector3(target.x,.08f,target.z-1);
                bool fanDone=false;
                const int partial=5*Economy.Wu;
                for(int n=0;n<85 && economy.Get(id).Inventory<partial;n++)
                {
                    yield return new WaitForSeconds(.126f);
                    camera.LookAt(new Vector3(target.x+Mathf.Sin(n*.432f)*1.13f,-.05f,.52f+n*.013f));
                    if(economy.CanSweep(id) && !fanDone)
                    {
                        yield return GalleryFrame(dir,"Tutorial-Faecher.png",report);
                        Send(Act.Fan,0); fanDone=economy.Sweeps>0;
                        yield return new WaitForSeconds(.145f);
                    }
                    else Send(Act.Cut,0);
                }
                cargo=economy.Get(id).Inventory;
                if(!fanDone || cargo<partial) throw new InvalidDataException("Erste Fächerladung fehlt. "+cargo);
                ExpectTutorial(TutorialStep.Cut,Page.Game);
                var edge=rig.transform.position;
                rig.transform.position=new Vector3(Workshop.Furnace.x,.08f,Workshop.Furnace.z+1.6f);
                UpdateTutorialRoute(); Interact(true);
                if(economy.Get(id).Inventory!=cargo || economy.Queued!=0)
                    throw new InvalidDataException("Eine halbe Starttasche wurde versehentlich eingeworfen.");
                ExpectTutorial(TutorialStep.Cut,Page.Game);
                rig.transform.position=edge;
                economy.CreditWax(id,0,economy.Free(id)); cargo=economy.Get(id).Inventory;
                UpdateTutorialRoute();
                ExpectTutorial(TutorialStep.WalkToKiln,Page.Game);
                OpenTestTutorial();
                ExpectTutorial(TutorialStep.WalkToKiln,Page.Game);
                UpdateTutorialRoute(); Send(Act.Deposit);
                ExpectTutorial(TutorialStep.WalkToKiln,Page.Game);
                if(economy.Get(id).Inventory!=cargo) throw new InvalidDataException("Wachs fern vom Ofen abgegeben.");
                camera.LookAt(Workshop.Furnace+Vector3.up*.38f);
                gainAt=Time.unscaledTime;
                yield return GalleryFrame(dir,"Tutorial-Weg-zum-Ofen.png",report);
                MarkDestination(Workshop.Furnace,"Schmelzofen",Sign.Fire);
                VerifyShift(FollowingRoute,"Zum Ofen während der ersten Ladung");

                rig.transform.position=new Vector3(Workshop.Furnace.x+.18f,.08f,Workshop.Furnace.z+1.82f);
                camera.LookAt(Workshop.Furnace+Vector3.up*.38f);
                TrackDestination();UpdateTutorialRoute();
                VerifyShift(!FollowingRoute,"Am Kessel wieder zur Einführung");
                ExpectTutorial(TutorialStep.Pour,Page.Game);
                yield return GalleryFrame(dir,"Tutorial-Einwerfen.png",report);
                ShowEvent(id,Act.Deposit,0,Workshop.Furnace);
                ShowEvent("anderer-testgast",Act.Deposit,100,Workshop.Furnace);
                ExpectTutorial(TutorialStep.Pour,Page.Game);
                Send(Act.Deposit);
                if(economy.Get(id).Inventory!=0 || economy.Queued!=cargo)
                    throw new InvalidDataException("Die erste Ladung ist nicht vollständig im Ofen angekommen.");
                ExpectTutorial(TutorialStep.Earn,Page.Game);
                noticeUntil=0;
                yield return GalleryFrame(dir,"Tutorial-Muenzen.png",report);
                OpenTestTutorial();
                ExpectTutorial(TutorialStep.Earn,Page.Game);
                var local=economy.Get(id);
                const string late="late";
                var owed=economy.PendingWages(id); long purse=local.Money;
                if(!economy.Join(late) || economy.PendingWages(late)!=0 || owed<=0)
                    throw new InvalidDataException("Falsche Auszahlung für später beigetretene Gäste.");
                economy.Tick(45000);
                if(local.Money!=purse+owed || economy.Get(late).Money!=0)
                    throw new InvalidDataException("Ofenprognose stimmt nicht mit der Auszahlung überein.");
                economy.Leave(late);
                for(int trip=0;trip<6 && tutorialStep==TutorialStep.Earn;trip++)
                {
                    economy.CreditWax(id,0,economy.Free(id));
                    UpdateTutorialRoute(); ExpectTutorial(TutorialStep.Return,Page.Game);
                    Interact(true);
                    if(tutorialStep==TutorialStep.Smelt) break;
                    economy.Tick(45000);UpdateTutorialRoute();
                }
                ExpectTutorial(TutorialStep.Smelt,Page.Game);
                yield return GalleryFrame(dir,"Tutorial-Auszahlung.png",report);
                economy.Tick(45000); UpdateTutorialRoute();
                ExpectTutorial(TutorialStep.Buy,Page.Game);
                camera.LookAt(Workshop.Terminal);
                yield return GalleryFrame(dir,"Tutorial-Werkbank.png",report);
                rig.transform.position=new Vector3(Workshop.Terminal.x,.08f,Workshop.Terminal.z+1.6f);
                camera.LookAt(Workshop.Terminal);
                Interact(true); ExpectTutorial(TutorialStep.Buy,Page.Shop);
                yield return GalleryFrame(dir,"Tutorial-Kauf.png",report);
                yield return PadClick(canvasW*.5f+120,canvasH*.5f+114);
                ExpectTutorial(TutorialStep.Wheel,Page.Game);
                if(selected!=1 || !local.Owns(UpgradeId.Scraper))
                    throw new InvalidDataException("Handschaber nicht ausgerüstet.");
                skillUnlockAt=-100;
                OpenTestTutorial(); ExpectTutorial(TutorialStep.Wheel,Page.Game);
                yield return GalleryFrame(dir,"Tutorial-Werkzeugrad.png",report);
                BeginToolWheel(false);AimToolWheel(ToolVector(3));ReleaseToolWheel(.4f);
                ExpectTutorial(TutorialStep.Wheel,Page.Game);
                BeginToolWheel(false);AimToolWheel(ToolVector(1));
                yield return GalleryFrame(dir,"Tutorial-Auswahl-Handschaber.png",report);
                ReleaseToolWheel(.4f); ExpectTutorial(TutorialStep.TryTool,Page.Game);
                MarkLocalWork(true,0); ExpectTutorial(TutorialStep.TryTool,Page.Game);
                rig.transform.position=new Vector3(8.4f,.08f,-.5f);
                var edgeTarget=new Vector3(8.4f,FindGround(8.4f,.65f)-.02f,.65f);
                camera.LookAt(edgeTarget);
                yield return GalleryFrame(dir,"Tutorial-Erster-Handschaber.png",report);
                yield return new WaitForSeconds(.23f);
                Send(Act.Cut,1);
                ExpectTutorial(TutorialStep.Done,Page.Game);
                if(currentLesson!=Lesson.FirstShift || lessonLeft<=0 || local.Inventory==0)
                    throw new InvalidDataException("Der Handschaber hat keinen Abschluss ausgelöst.");
                yield return GalleryFrame(dir,"Tutorial-Abgeschlossen.png",report);
                OpenTestTutorial();
                ExpectTutorial(TutorialStep.Done,Page.Game);
                report.AppendLine("Tutorial bis zur vollen Tasche ("+cargo+" mWU), Ofenweg nach Wiedereinstieg, Auszahlung ohne späten Gast, "+
                    "Kauf, Werkzeugrad und erster Handschaberschnitt bestätigt. Abschluss beim nächsten Einstieg beibehalten.");

                ShiftPrefs.DeleteKey(GuideKey+"tutorial");
                ShiftPrefs.SetInt(GuideKey+"film",1); ShiftPrefs.DeleteKey(GuideKey+"lessons");
                OpenTestTutorial();
                ExpectTutorial(TutorialStep.Done,Page.Game);
                ShiftPrefs.DeleteKey(GuideKey+"tutorial");
                ShiftPrefs.DeleteKey(GuideKey+"film"); ShiftPrefs.SetInt(GuideKey+"lessons",1);
                OpenTestTutorial();
                ExpectTutorial(TutorialStep.Done,Page.Game);
                report.AppendLine("Ältere Profile mit gesehenem Intro oder bekanntem Hinweis starten direkt im Spiel.");
            }
            finally
            {
                ShiftPrefs.DeleteKey(GuideKey+"tutorial"); ShiftPrefs.DeleteKey(GuideKey+"film");
                ShiftPrefs.DeleteKey(GuideKey+"lessons"); ShiftPrefs.Save();
                localSeat=savedSeat; tutorialStep=savedStep; teachPlayer=savedTeaching;
                firstCut=savedCut; lastContactAt=savedContact; seenLessons=savedSeen;
                currentLesson=savedLesson; lessonLeft=savedLeft; lessons.Clear();
                foreach(var lesson in savedLessons) lessons.Enqueue(lesson);
                field=savedField; economy=savedEconomy; sequence=savedSequence; poseNumber=savedPose;
                Equip(oldTool); previousTool=oldPrevious; skillUnlock=oldUnlock; skillUnlockAt=oldUnlockAt;
                CancelToolWheel(); waitForWorkRelease=oldRelease; toggled=oldToggled;
                lease=savedLease; journal=savedJournal;
                if(hadSchedule) lastTool[id]=savedSchedule; else lastTool.Remove(id);
                surface.Bind(field); surface.Flush();
                SetPage(savedPage); rig.ResetToDeck(); body.enabled=false;
                rig.transform.SetPositionAndRotation(feet,facing); camera.SetLocalPositionAndRotation(eye,aim);
                body.enabled=controller; notice=savedNotice; noticeUntil=savedNoticeUntil;
                cargoKnown=false; UnityEngine.Random.state=random;
            }
        }

        void OpenTestTutorial()
        {
            SetPage(Page.Game); tutorialStep=TutorialStep.Ask; teachPlayer=true; lessons.Clear(); lessonLeft=0;
            OpenFirstRunGuide();
        }

        void ExpectTutorial(TutorialStep wanted,Page wantedPage)
        {
            int stored=ShiftPrefs.GetInt(GuideKey+"tutorial",-1);
            if(tutorialStep!=wanted || page!=wantedPage || stored!=(int)wanted)
                throw new InvalidDataException("Tutorial erwartet "+wanted+"/"+wantedPage+", erhalten "+
                    tutorialStep+"/"+page+" (gespeichert "+stored+").");
        }
    }
}
