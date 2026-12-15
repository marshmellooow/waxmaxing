using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator PocketHelpCheck(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Pastillenprofil");
            teachPlayer=false;tutorialStep=TutorialStep.Skipped;
            string id=net.LocalPlayerId;
            surface.Flush();noticeUntil=0;showFps=false;
            var body=rig.GetComponent<CharacterController>();body.enabled=false;
            int revision=field.Revision;
            VerifyShift(WorkerRig.Bind("PocketInfo")==KeyCode.I && WorkerRig.Bind("Pocket")==KeyCode.V,"I und V müssen getrennt sein");
            ShiftPrefs.SetInt("bind.Pocket",(int)KeyCode.I);
            PrepareFilmKey();
            VerifyShift(WorkerRig.Bind("PocketInfo")!=KeyCode.I && !ShortcutInUse(WorkerRig.Bind("PocketInfo")) &&
                WorkerRig.Bind("Pocket")==KeyCode.I,"Bestehende Tastenbelegung respektiert");
            ShiftPrefs.DeleteKey("bind.Pocket");
            WorkerRig.FilmFallback=KeyCode.None;
            VerifyShift(!BindShortcut("Pocket",KeyCode.I) && !BindShortcut("PocketInfo",KeyCode.V),
                "Film und Benutzung können nicht zusammenfallen");
            VerifyShift(BindShortcut("PocketInfo",KeyCode.RightControl) && Tapped("PocketInfo")==false,
                "Frei wählbare Filmtaste");
            ShiftPrefs.DeleteKey("bind.PocketInfo"); noticeUntil=0;
            sampledSteadyUi=false;
            for(int i=0;i<3;i++)
            {
                RefreshFindSites();var goal=findSites[i];
                rig.transform.SetPositionAndRotation(goal+new Vector3(0,-.52f,-.58f),Quaternion.identity);
                rig.Eye.transform.localPosition=Vector3.up*1.52f;rig.Eye.transform.LookAt(goal);
                Physics.SyncTransforms();
                var kind=(PocketWax)(i+1);
                VerifyShift(FindUse(rig.transform.position,false) && looseWax==kind && PocketTopic()==kind,"Vorschau am Fundort "+kind);
                yield return GalleryFrame(dir,i==0?"00-Vor-dem-Einstecken.png":"00-"+PocketNames[i+1]+"-Siegel.png",report);
                int turn=economy.FindTurn(i);
                TogglePocketFilm();
                VerifyShift(page==Page.Handbook && LessonWax==kind,"Vorschau vor der Aufnahme");
                TogglePocketFilm();
                VerifyShift(page==Page.Game && economy.Pocket(id)==PocketWax.Empty && turn==economy.FindTurn(i),
                    "Vorschau hebt keine Pastille auf");
                VerifyShift(FindUse(rig.transform.position,true) && economy.Pocket(id)==kind,"Tatsächliche Aufnahme "+kind);
                context="";noticeUntil=0;
                rig.Eye.transform.localRotation=Quaternion.Euler(12,0,0);
                yield return GalleryFrame(dir,"01-"+PocketNames[i+1]+"-Dose.png",report);
                var before=economy.Encode();
                gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)(PadKey.Select|PadKey.B)},false,false);
                VerifyShift(gamepad.Action("PocketInfo") && !gamepad.Action("Pocket") && !gamepad.Cancel,"Film löst keine Benutzung aus");
                TogglePocketFilm();gamepad.Clear();
                VerifyShift(page==Page.Handbook && LessonWax==kind && strip && strip.height==3456 && !strip.isReadable && !frozen,
                    "Richtigen Film laden "+kind);
                yield return new WaitForSecondsRealtime(.26f);
                VerifyShift(LessonFrame>1,"Film läuft");
                yield return ClickAt(GuideToggle.center);
                int stoppedAt=LessonFrame;
                yield return new WaitForSecondsRealtime(.18f);
                VerifyShift(frozen && LessonFrame==stoppedAt,"Pause");
                var track=GuideTrack;
                var target=track.x+track.width*(i==0?.685f:i==1?.56f:.84f);
                yield return AtlasGesture(new Vector2(track.x+20,track.center.y),new Vector2(target,track.center.y),PadKey.A);
                VerifyShift(frozen && LessonFrame>=50 && LessonFrame<92,"Zeitleiste");
                int seeked=LessonFrame;
                yield return ClickAt(GuideSpeed.center);
                VerifyShift(slowLesson && frozen && LessonFrame==seeked && LessonSpeed==7.5f,"Halbes Tempo ohne Bildsprung");
                for(int s=0;s<3;s++)
                {
                    yield return ClickAt(FilmStep(s).center);
                    VerifyShift(frozen && CurrentStep==s,"Schritt "+s+" bei Pause");
                }
                gamepad.Clear();yield return null;
                yield return GalleryFrame(dir,"02-"+PocketNames[i+1]+"-Wirkung.png",report);
                gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)PadKey.LB},true,false);
                VerifyShift(StepFilmKey() && CurrentStep==1 && frozen,"Voriger Schritt am Controller");
                gamepad.Clear();
                yield return ClickAt(GuideReplay.center);
                VerifyShift(!frozen && LessonFrame<20,"Wiederholen");
                yield return ClickAt(FilmStep(2).center);
                VerifyShift(!frozen && CurrentStep==2,"Abschnitt zum Nachspielen");
                yield return ClickAt(GuideSpeed.center);
                VerifyShift(!frozen && !slowLesson && LessonSpeed==15,"Normaltempo");
                ToggleHandbook();gamepad.Clear();
                VerifyShift(page==Page.Game && !strip && economy.Pocket(id)==kind && field.Revision==revision &&
                    System.Linq.Enumerable.SequenceEqual(before,economy.Encode()),"Beim Nachschlagen wurde etwas verbraucht");
                if(i==1)
                {
                    VerifyShift(economy.FindEffect(id)==PocketWax.Glide && PocketTopic()==PocketWax.Split,"Neue Dose hat Vorrang");
                    TickFinds(31000);
                }
                Send(Act.PocketUse);
                VerifyShift(economy.Pocket(id)==PocketWax.Empty && economy.FindEffect(id)==kind && PocketTopic()==kind,"Aktivieren "+kind);
                yield return GalleryFrame(dir,"03-"+PocketNames[i+1]+"-Aktiv.png",report);
                if(i==1)
                {
                    // Simulate the end of the three contacts. The live cuts are
                    // checked by FindFrames and by baking the split-wax shot.
                    for(int j=0;j<3;j++) economy.SpendFindStrike(id,kind);
                    VerifyShift(economy.FindEffect(id)==PocketWax.Empty,"Alle Platten eingesetzt");
                }
            }
            sampledSteadyUi=true;
            TogglePocketFilm();
            yield return new WaitForSecondsRealtime(.2f);
            VerifyShift(frozen && LessonFrame==18 && LessonWax==PocketWax.Bell,"Ruhige Effekte laden ein Standbild");
            yield return ClickAt(GuideLink.center);
            VerifyShift(page==Page.Orders && filter==MapLayer.Pastilles && pocketTarget>=0 &&
                Economy.WaxAt(pocketTarget,economy.FindTurn(pocketTarget))==PocketWax.Bell,"Nächstes passendes Glockenwachs");
            yield return GalleryFrame(dir,"04-Passende-Pastille.png",report);
            ToggleOrdersKey(true);gamepad.Clear();sampledSteadyUi=null;
            VerifyShift(page==Page.Game && economy.FindRemaining(id)==3,"Alle Ladungen nach Nachschlagen erhalten");
            report.AppendLine("Drei echte Aufnahmen, drei zugeordnete Filme, keine automatische Aktivierung. Spulen, Pausieren, Wiederholen, ruhige Effekte und Rückweg zur Karte. Doseninhalt und Ladungen geprüft.");
            body.enabled=true;EndSession();
        }

        Color32[] GainPatch()
        {
            DrawProof();
            var previous=RenderTexture.active;
            RenderTexture.active=proofTarget;
            var block=new Texture2D(136,32,TextureFormat.RGB24,false);
            try
            {
                block.ReadPixels(new Rect(572,Screen.height-326,136,32),0,0);
                return block.GetPixels32();
            }
            finally {RenderTexture.active=previous;Destroy(block);}
        }

        IEnumerator SwitchHudOptions(bool wanted,string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && proofTarget && page==Page.Game,"Testprofil für die Spielansicht");
            SetPage(Page.Pause);
            yield return ClickAt(BreakKey(3,0).center);
            VerifyShift(page==Page.Settings,"Einstellungen in der Pause");
            float left=(canvasW-780)*.5f,top=(canvasH-632)*.5f;
            yield return ClickAt(new Vector2(left+35+3.5f*(780-64)/SettingsTabs.Length,top+124));
            VerifyShift(settingsTab==3,"Spielansicht öffnen");
            yield return ClickAt(new Vector2(left+660,top+177+193));
            yield return ClickAt(new Vector2(left+660,top+177+279));
            VerifyShift(showShortcuts==wanted && showReceipts==wanted &&
                ShiftPrefs.GetInt("view.shortcuts",-1)==(wanted?1:0) &&
                ShiftPrefs.GetInt("view.receipt",-1)==(wanted?1:0),"Schalter für Tastenleiste und Menge");
            if(!wanted) yield return GalleryFrame(dir,"03a-Spielansicht.png",report);
            yield return ClickAt(new Vector2(left+650,top+584));
            VerifyShift(page==Page.Pause,"Spielansicht schließen");
            yield return ClickAt(BreakKey(0).center);
            gamepad.Clear();yield return null;
            VerifyShift(page==Page.Game,"Zurück in der Schicht");
        }

        IEnumerator CompactCheck(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(proofTarget && AudioListener.volume==0,"Stummes HUD-Profil");
            teachPlayer=false;tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;var me=economy.Get(id);
            yield return null;
            noticeUntil=0;context="";showFps=false;
            yield return GalleryFrame(dir,"01-Ankunft.png",report);
            surface.Flush();
            var body=rig.GetComponent<CharacterController>();body.enabled=false;
            var cam=rig.Eye.transform;
            rig.transform.SetPositionAndRotation(new Vector3(12.125f,.035f,-.39f),Quaternion.identity);
            cam.localPosition=Vector3.up*1.52f;
            cam.LookAt(new Vector3(12.125f,0,1.125f));
            Physics.SyncTransforms();Equip(0);lastTool.Remove(id);
            rig.WorkInput(true,false);
            float wait=Time.unscaledTime+2;
            while(me.Inventory==0 && Time.unscaledTime<wait) {GoldFrame();yield return null;}
            VerifyShift(me.Inventory>0 && gainAmount>0,"Abbau liefert WU");
            rig.CancelWork();surface.Flush();sampledSteadyUi=true;
            yield return new WaitForSecondsRealtime(.21f);
            gainAt=Time.unscaledTime;
            yield return GalleryFrame(dir,"02-Nur-WU.png",report);
            // Same frame, camera and geometry. Pixels around the text must be
            // identical with receipts toggled or a backing card has crept in.
            showReceipts=true; var with=GainPatch();
            showReceipts=false; var without=GainPatch();
            int changed=0,edge=0;
            for(int n=0;n<with.Length;n++)
            {
                if(PixelDistance(with[n],without[n])<18) continue;
                changed++;
                if(n%136<12 || n%136>=124) edge++;
            }
            report.AppendLine("WU-Schrift im selben Bild, geänderte Pixel "+changed+" von "+with.Length+", Rand "+edge+".");
            VerifyShift(changed>95 && changed<2310 && edge<12,"Freistellung der Menge "+changed+" / "+edge);
            showReceipts=true;
            yield return SwitchHudOptions(false,dir,report);
            gainAt=Time.unscaledTime;
            VerifyShift(!showShortcuts && !showReceipts,"Tastenleiste und Menge ausblenden");
            yield return GalleryFrame(dir,"03-Menge-aus.png",report);
            yield return SwitchHudOptions(true,dir,report);
            VerifyShift(showShortcuts && showReceipts,"Anzeige wiederherstellen");
            showReceipts=largeSight=true;sampledSteadyUi=false;
            gainAt=Time.unscaledTime;
            yield return GalleryFrame(dir,"04-Grosse-Sicht.png",report);
            largeSight=false;gainAt=-30;
            rig.transform.position=new Vector3(4.8f,.03f,-3.6f);cam.LookAt(Workshop.Furnace);
            yield return GalleryFrame(dir,"05-Ofen.png",report);
            rig.transform.position=new Vector3(1.5f,.03f,-3.72f);cam.LookAt(Workshop.Terminal);
            context="Werkbank öffnen";
            yield return GalleryFrame(dir,"06-Werkbank.png",report);
            context="";rig.ResetToDeck();body.enabled=false;
            rig.transform.position=new Vector3(23,FindGround(23,19)+.05f,19);
            cam.LookAt(Workshop.Furnace);
            MarkDestination(Workshop.Furnace,"Schmelzofen",Sign.Fire);
            yield return GalleryFrame(dir,"07-Ziel-im-Revier.png",report);
            SetPage(Page.Pause);
            yield return ClickAt(BreakKey(3,1).center);
            VerifyShift(page==Page.Pause && pauseExtras,"Mehr in der Pause");
            yield return GalleryFrame(dir,"08-Mehr.png",report);
            yield return ClickAt(BreakKey(0).center);
            VerifyShift(page==Page.Pause && !pauseExtras,"Zurück in der Pause");
            yield return ClickAt(BreakKey(1,0).center);
            VerifyShift(AtlasOpen && !atlas3D,"Direkter Kartenzugriff");
            ToggleOrdersKey(true);
            VerifyShift(page==Page.Pause,"Zurück aus der Karte");
            yield return ClickAt(BreakKey(2,0).center);
            VerifyShift(page==Page.Orders && leaf==BookPart.Orders,"Direkt ins Gussbuch");
            yield return GalleryFrame(dir,"09-Gussbuch.png",report);
            yield return ClickAt(OrdersFilm.center);
            VerifyShift(page==Page.Handbook && chapter==1,"Fächerschnitt erklärt");
            ToggleHandbook();
            VerifyShift(page==Page.Orders && leaf==BookPart.Orders && !strip,"Zurück ins Gussbuch");
            ToggleOrders();
            VerifyShift(page==Page.Pause,"Gussbuch in der Pause");
            yield return ClickAt(BreakKey(0).center);
            VerifyShift(page==Page.Game && waypoint.HasValue,"Nach der Pause mit Ziel weiterspielen");
            sampledSteadyUi=null;body.enabled=true;EndSession();
        }
    }
}
