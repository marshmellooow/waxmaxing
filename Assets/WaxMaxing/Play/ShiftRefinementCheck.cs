using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator FinalePreviewFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(Save(),"Kein Testrevier.");
            string id=net.LocalPlayerId;
            var before=File.ReadAllBytes(savePath);
            var honoursBefore=honours;
            for(int pass=0;pass<2;pass++)
            {
                OpenDeveloper();
                if(pass==1)
                {
                    StartDeveloperTest();
                    yield return new WaitUntil(()=>page!=Page.Loading);
                    VerifyShift(developerTest,"F8-Testschicht fehlt.");
                    economy.FundTestPurse(false,250);
                    VerifyShift(Save(),"F8-Testschicht nicht gespeichert.");
                }
                var test=pass==1?File.ReadAllBytes(DeveloperSavePath):null;
                var original=field;
                var wax=field.Capture();
                var books=economy.Encode();
                var feet=rig.transform.position;
                yield return GalleryFrame(dir,pass==0?"01-F8.png":"05-Testschicht.png",report);
                OpenFinalePreview();
                yield return new WaitUntil(()=>page!=Page.Loading);
                VerifyShift(page==Page.FinalePreview && rehearsalView && rehearsalView.transform.Find("Bergungsschiff"),"Schiff fehlt. "+notice);
                VerifyShift(rehearsalView.LandingOrigin==digView.LandingOrigin && rehearsalView.Gauge>.99f,"Abweichende Generalprobe oder leere Tanks");
                if(pass==0)
                {
                    yield return GalleryFrame(dir,"02-Startbereit.png",report);
                    yield return PadClick(canvasW*.5f+177,canvasH-139);
                    VerifyShift(viewingTanks,"Kamera der Wachstanks");
                    yield return GalleryFrame(dir,"02b-Wachstanks.png",report);
                    yield return PadClick(canvasW*.5f+177,canvasH-139);
                    VerifyShift(!viewingTanks,"Rückkehr zur Startrampe");
                    PlayFinalePreview();
                    VerifyShift(page==Page.Launch && localDouble,"Generalprobe startet nicht.");
                    liftedAt=Time.unscaledTime-.71f;RunLaunchCamera();
                    yield return GalleryFrame(dir,"02c-Mannschaft.png",report);
                    liftedAt=Time.unscaledTime-2.22f;RunLaunchCamera();
                    VerifyShift(rehearsalView.Gauge<.86f && rehearsalView.Gauge>.13f,"Umpumpen beim Start");
                    yield return GalleryFrame(dir,"02d-Tankvorgang.png",report);
                    liftedAt=Time.unscaledTime-4.1f; RunLaunchCamera();
                    yield return GalleryFrame(dir,"03-Abheben.png",report);
                    liftedAt=Time.unscaledTime-10; RunLaunchCamera();
                    VerifyShift(page==Page.Finished,"Abschluss fehlt.");
                    finishedAt=Time.unscaledTime-1;
                    yield return GalleryFrame(dir,"04-Wiederholen.png",report);
                    yield return PadClick(canvasW*.5f+284,canvasH-65);
                    gamepad.Clear();
                    VerifyShift(page==Page.Launch,"Wiederholung fehlt.");
                }
                CloseFinalePreview();
                yield return null;
                VerifyShift(!rehearsalView && !localDouble && page==Page.Developer &&
                    rig.GetComponent<CharacterController>().enabled && rig.transform.position==feet &&
                    original==field && wax.SequenceEqual(field.Capture()) && books.SequenceEqual(economy.Encode()) &&
                    honours==honoursBefore && !finalePresented && digView.gameObject.activeSelf &&
                    before.SequenceEqual(File.ReadAllBytes(savePath)) &&
                    (pass==0?!File.Exists(DeveloperSavePath):test.SequenceEqual(File.ReadAllBytes(DeveloperSavePath))),
                    "Die Generalprobe hat die Schicht verändert.");
                SetPage(Page.Game);
            }
            EndSession();
            report.AppendLine("F8 aus Solo und Testschicht, Start, Wiederholung, Abbruch, Rückkehr und bytegleiche Spielstände geprüft.");
            SelectQuarry(4);
            var ready=DigSite.FinaleRehearsal();
            GameSave.Write(savePath,Economy.FinaleRehearsal(id),ready.Seed,ready.Capture(),null);
            yield return StartQuarryCheck();
            RefreshDig();
            VerifyShift(!economy.Completed && economy.FinaleUnlocked && finalSurvey.Ready,"Revier nicht bereit.");
            yield return GalleryFrame(dir,"06-Revier.png",report);
            Send(Act.Ready,1);
            VerifyShift(page==Page.Launch && economy.Completed && GameSave.Load(savePath).Game.Completed &&
                finalePresented && CanWear(CrownHat),"Regulärer Start oder Auszeichnung fehlt.");
            liftedAt=Time.unscaledTime-10; RunLaunchCamera();
            VerifyShift(page==Page.Finished && !rehearsalView,"Reguläre Abschlusskarte fehlt.");
            finishedAt=Time.unscaledTime-1;
            yield return GalleryFrame(dir,"07-Abschlusskarte.png",report);
            yield return PadClick(canvasW*.5f+284,canvasH-65);
            gamepad.Clear();
            VerifyShift(page==Page.Game && rig.GetComponent<CharacterController>().enabled,"Rückkehr nach Finale fehlt.");
            EndSession();
            report.AppendLine("Separates Revier 04 geladen, regulärer Start mit einer Stimme, Krone, Abschlusskarte und Speicherung. Wiederholen und Weiterspielen per Controller bestätigt.");
        }

        IEnumerator RefinementFrames(string dir,StringBuilder report)
        {
            UnityEngine.Random.InitState(80241);
            yield return StartQuarryCheck();
            surface.Flush();
            var camera=rig.Eye.transform;
            var hand=camera.Find("Werkzeughand");
            string id=net.LocalPlayerId;
            yield return CheckFirstRunTutorial(dir,report);
            StartInductionFilm(Page.Game);
            for(int shot=0;shot<3;shot++)
            {
                filmStarted=Time.unscaledTime-ShotLength*(shot+.45f); PoseInductionFilm();
                yield return GalleryFrame(dir,"Intro-"+(shot+1)+".png",report);
            }
            EndInductionFilm();
            if(page!=Page.Game || !hand.gameObject.activeSelf || camera.localPosition.sqrMagnitude>4)
                throw new InvalidDataException("Schichtfilm hat die Spielkamera nicht zurückgegeben.");
            galleryCloseup=true; hand.gameObject.SetActive(false);
            site.FurnaceActivity(true,.65f,true,true);
            CheckKilnClearance(report);
            yield return QuarryShot(dir,"Ofen-mit-Ausbau.png",Workshop.Furnace+new Vector3(.42f,1.08f,2.7f),Workshop.Furnace+Vector3.up*.29f,report);
            site.FurnaceActivity(false,0,false,false);
            galleryCloseup=false; rig.Overview(false); rig.ResetToDeck();
            var account=economy.Get(id);
            // Confirm all three fill states through the same HUD that the player sees.
            foreach(int quantity in new[]{100,account.Capacity/2,account.Capacity})
            {
                economy.CreditWax(id,0,quantity-account.Inventory); cargoKnown=false;
                Color32[] pixels=null;
                yield return CaptureFrame(dir,"Rucksack-"+quantity+".png",p=>pixels=p);
                var gauge=SatchelGauge;
                int y=Screen.height-1-Mathf.FloorToInt(gauge.center.y);
                int first=-1,last=-1,breaks=0;
                for(int x=Mathf.CeilToInt(gauge.x);x<gauge.xMax;x++)
                {
                    var c=pixels[y*Screen.width+x];
                    if(c.r>195 && c.g>112 && c.r>c.b*1.35f)
                    { if(last>=0 && x!=last+1) breaks++; if(first<0) first=x; last=x; }
                }
                float expected=gauge.width*quantity/account.Capacity;
                if(first<0 || first>gauge.x+5 || breaks!=0 || Mathf.Abs(last-first+1-expected)>7)
                    throw new InvalidDataException("Wachsleiste bei "+quantity+": "+first+"–"+last+" / "+breaks+" Lücken, Soll ca. "+expected+" px");
                report.AppendLine("Rucksack "+quantity+" mWU · "+(last-first+1)+" px durchgehend.");
            }
            teachPlayer=true;
            MarkLocalWork(true); AdvanceLesson();
            if(currentLesson!=Lesson.Cut || lessonLeft<=0) throw new InvalidDataException("Erster Schnitt ohne Einweisung.");
            Teach(Lesson.Cut);
            if(lessons.Count!=0) throw new InvalidDataException("Einweisung wird doppelt abgespielt.");
            yield return GalleryFrame(dir,"Erster-Span.png",report);
            var beforePour=camera.localPosition; var beforeAim=camera.localRotation;
            camera.position=Workshop.Furnace+new Vector3(.18f,.75f,1.82f);
            camera.LookAt(Workshop.Furnace+Vector3.up*.38f);
            ShowEvent(id,Act.Deposit,1200,Workshop.Furnace); lessonLeft=0; AdvanceLesson();
            if(currentLesson!=Lesson.Pour) throw new InvalidDataException("Einwurf ohne Schmelzerklärung.");
            yield return new WaitForSeconds(.23f);
            yield return GalleryFrame(dir,"Erstes-Schmelzen.png",report);
            camera.SetLocalPositionAndRotation(beforePour,beforeAim);
            teachPlayer=false; lessonLeft=0; noticeUntil=0;
            foreach(var look in new[]{WorkerLook.Default,new WorkerLook(1,2,3,1)})
            {
                OpenWardrobe(Page.Game); FitModel(look);
                sampledFittingClock=0; AnimateFitting();
                yield return GalleryFrame(dir,look.Body==0?"Figur-1.png":"Figur-2.png",report);
                closeup=true; FrameLook(); yield return GalleryFrame(dir,look.Body==0?"Portraet-1.png":"Portraet-2.png",report);
                yield return CheckCrewGaze(dir,look.Body,report);
                CloseWardrobe();
            }
            OpenSkillTree(Page.Game); skillSelected=UpgradeId.Lighter;
            yield return GalleryFrame(dir,"Feuerzeug-vor-Kauf.png",report); CloseSkillTree();
            SetPage(Page.Settings); settingsTab=0;
            yield return GalleryFrame(dir,"Anzeige.png",report);
            settingsTab=3;
            yield return GalleryFrame(dir,"Spielansicht.png",report);
            settingsTab=0;
            SetPage(Page.Game); OpenDeveloper(); StartDeveloperTest();
            yield return new WaitUntil(()=>page!=Page.Loading);
            if(!developerTest) throw new InvalidDataException("Testwerkbank nicht geöffnet.");
            economy.FundTestPurse(false,1000);
            if(!economy.IssueTestTool(UpgradeId.Flame) || !Save()) throw new IOException("Werkzeugausgabe im Testprofil fehlgeschlagen.");
            yield return GalleryFrame(dir,"Entwicklerwerkbank.png",report);
            EndSession(); yield return StartQuarryCheck();
            if(economy.Get(id).Money!=0 || economy.Get(id).ToolTier!=0)
                throw new InvalidDataException("Testgeschenke im normalen Spielstand.");
            OpenDeveloper(); StartDeveloperTest();
            yield return new WaitUntil(()=>page!=Page.Loading);
            if(!developerTest || economy.Get(id).Money!=1000*Economy.Coin || economy.Get(id).ToolTier!=5)
                throw new InvalidDataException("Testschicht nicht fortsetzbar.");
            SetPage(Page.Game);
            OpenSkillTree(Page.Game); skillBranch=4; skillSelected=UpgradeId.Reach1;
            Send(Act.Learn,(int)UpgradeId.Reach1);
            Send(Act.Learn,(int)UpgradeId.Edge2);
            var trained=economy.Get(id);
            if(!Mathf.Approximately(trained.ReachBonus,.2f) || trained.ToolRate(0)!=1500 ||
               trained.ToolRate(5)!=9700 || !Mathf.Approximately(trained.WidthScale(3),1.4f))
                throw new InvalidDataException("Feinschliff oder Langgriff fehlt nach dem Kauf auf einer Werkzeugstufe.");
            yield return GalleryFrame(dir,"Alle-Werkzeuge-Feinschliff.png",report);
            yield return CheckScaledSkillMarks(dir,report);
            CloseSkillTree();
            yield return HandEffectsFrames(dir,report);
            CheckShavingSounds(dir,report);
            yield return CheckWindowMode(dir,report);
            EndSession();
            report.AppendLine("Drei Filmaufnahmen und Rückkehr zur Hand, Tankausbau, fortlaufende Wachsanzeige bei erster Ladung, halb und voll, einmalige Schnitt-/Ofenhilfe, beide Figuren, sechs Werkzeuge und isolierter F8-Spielstand geprüft.");
        }

        IEnumerator CheckCrewGaze(string dir,int body,StringBuilder report)
        {
            var bones=mannequin.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            var left=Array.Find(bones,b=>b.name=="EyeLeft"); var right=Array.Find(bones,b=>b.name=="EyeRight");
            var lid=Array.Find(bones,b=>b.name=="LidLeft"); var head=Array.Find(bones,b=>b.name=="Head");
            var eyeHome=left.localRotation; var otherHome=right.localRotation;
            var lidHome=lid.localRotation; var headHome=head.localRotation;
            var identity=body==0?"Mann":"Frau";
            float firstGlance=0, headAtGlance=0, otherGlance=0, closed=0, reopened=0;
            yield return CaptureSequence(Path.Combine(dir,"Augen",identity),97,(i,t)=>{
                sampledFittingClock=i/24f; AnimateFitting();
                if(i==26)
                {
                    firstGlance=Quaternion.Angle(eyeHome,left.localRotation);
                    otherGlance=Quaternion.Angle(otherHome,right.localRotation);
                    headAtGlance=Quaternion.Angle(headHome,head.localRotation);
                }
                if(i==54) closed=Quaternion.Angle(lidHome,lid.localRotation);
                if(i==60) reopened=Quaternion.Angle(lidHome,lid.localRotation);
            });
            if(Mathf.Min(firstGlance,otherGlance)<14 || headAtGlance>6 || closed<72 || reopened>1)
                throw new InvalidDataException($"Augenprüfung {identity}: {firstGlance}/{otherGlance}, Kopf {headAtGlance}, Lid {closed}/{reopened}");
            report.AppendLine($"{identity}: 97 Porträtbilder, Augen gehen dem Kopf voraus, beide Augen separat bewegt, Lid schließt und öffnet wieder.");
        }

        IEnumerator CheckWindowMode(string dir,StringBuilder report)
        {
            int width=Screen.width,height=Screen.height;
            SetDisplayMode(FullScreenMode.FullScreenWindow);
            yield return new WaitForSecondsRealtime(.6f);
            if(Screen.fullScreenMode!=FullScreenMode.FullScreenWindow) throw new InvalidDataException("Randlosmodus wurde nicht aktiv.");
            report.AppendLine("Randloser Windows-Player: "+Screen.width+" × "+Screen.height+".");
            SetFramePacing(true,60);
            if(QualitySettings.vSyncCount!=1) throw new InvalidDataException("VSync fehlt.");
            SetFramePacing(false,30);
            Screen.SetResolution(1056,768,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.6f);
            if(Screen.width!=1056 || Screen.height!=768) throw new InvalidDataException("Schmales Fenster nicht erreicht.");
            Equip(2); rig.AdvanceHands(1); rig.AdvanceHands(1);
            rig.Eye.transform.LookAt(new Vector3(8,0,9)); noticeUntil=0; skillUnlock=UpgradeId.None;
            bool savedCounter=showFps;
            try
            {
                showFps=false;
                Color32[] off=null,on=null;
                yield return CaptureFrame(dir,"Schaufel-im-Fenster.png",p=>off=p);
                fpsFrames=0; fpsSeconds=0; fpsLabel=null;
                for(int i=0;i<32;i++) SampleFps(1f/64);
                if(fpsLabel!="64 FPS") throw new InvalidDataException("FPS-Messung zählt das Zeitfenster falsch.");
                fpsLabel=null; showFps=true;
                yield return new WaitForSecondsRealtime(.8f);
                if(string.IsNullOrEmpty(fpsLabel)) throw new InvalidDataException("Kein Messwert im laufenden Spiel.");
                yield return CaptureFrame(dir,"FPS-Anzeige.png",p=>on=p);
                float scale=Mathf.Min(Screen.width/1000f,Screen.height/720f);
                int changed=0;
                for(int x=Screen.width-(int)(104*scale);x<Screen.width-(int)(31*scale);x++)
                for(int y=(int)(14*scale);y<(int)(30*scale);y++)
                {
                    int pixel=(Screen.height-1-y)*Screen.width+x;
                    if(PixelDistance(off[pixel],on[pixel])>54) changed++;
                }
                if(changed<220) throw new InvalidDataException("FPS-Anzeige fehlt rechts oben.");
                report.AppendLine("FPS anzeigen: Messfenster mit 64 FPS bestätigt, in der Spielansicht ein- und ausgeblendet.");
            }
            finally { showFps=savedCounter; fpsFrames=0; fpsSeconds=0; fpsLabel=null; }
            Screen.SetResolution(width,height,FullScreenMode.Windowed);
            yield return new WaitForSecondsRealtime(.6f);
            if(Screen.fullScreenMode!=FullScreenMode.Windowed || Screen.width!=width || Screen.height!=height ||
               QualitySettings.vSyncCount!=0 || Application.targetFrameRate!=30) throw new InvalidDataException("Fenster oder Bildratenlimit nicht wiederhergestellt.");
            SetFramePacing(false,45);
            if(Application.targetFrameRate!=45) throw new InvalidDataException("45 FPS nicht auswählbar.");
            SetFramePacing(false,30);
            report.AppendLine("Bildratenlimit von 30 auf 45 FPS umgestellt und zurückgesetzt.");
        }

        static void CheckShavingSounds(string dir,StringBuilder report)
        {
            const int hz=22050;
            using(var samples=new MemoryStream())
            using(var pcm=new BinaryWriter(samples))
            {
                var clips=Resources.FindObjectsOfTypeAll<AudioClip>();
                for(int tool=0;tool<6;tool++)
                for(int take=0;take<WaxMaxing.World.WaxContactEffects.Takes;take++)
                {
                    var clip=Array.Find(clips,c=>c.name=="Wachskontakt "+tool+"-"+take);
                    if(!clip || clip.frequency!=hz) throw new InvalidDataException("Wachskontakt fehlt.");
                    var data=new float[clip.samples];
                    if(!clip.GetData(data,0)) throw new InvalidDataException("Werkzeuggeräusch nicht lesbar.");
                    float peak=0; double energy=0,steps=0;
                    for(int i=1;i<data.Length;i++)
                    {
                        peak=Mathf.Max(peak,Mathf.Abs(data[i]));
                        energy+=data[i]*data[i];
                        float delta=data[i]-data[i-1]; steps+=delta*delta;
                        pcm.Write((short)Mathf.RoundToInt(Mathf.Clamp(data[i],-1,1)*32767));
                    }
                    if(peak>.98f || peak<.045f || steps/energy>.35 || Mathf.Abs(data[data.Length-1])>.001f)
                        throw new InvalidDataException("Transienten oder Pegel im Wachskontakt "+tool+"/"+take);
                    pcm.Write(new byte[(take==WaxMaxing.World.WaxContactEffects.Takes-1?hz/3:hz/10)*2]);
                }
                using(var wave=new BinaryWriter(File.Create(Path.Combine(dir,"Wachsschaben.wav"))))
                {
                    int bytes=(int)samples.Length;
                    wave.Write(Encoding.ASCII.GetBytes("RIFF")); wave.Write(bytes+36);
                    wave.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); wave.Write(16); wave.Write((short)1);
                    wave.Write((short)1); wave.Write(hz); wave.Write(hz*2); wave.Write((short)2); wave.Write((short)16);
                    wave.Write(Encoding.ASCII.GetBytes("data")); wave.Write(bytes); wave.Write(samples.ToArray());
                }
            }
            report.AppendLine("36 Klänge auf Pegel, Höhenanteil und weich auslaufende Enden geprüft. Hörprobe aus den PCM-Samples aller sechs Werkzeuge.");
        }
    }
}
