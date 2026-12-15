using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator ToolWheelFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(playing && visualCheck && proofTarget && AudioListener.volume==0,"Werkzeugrad im stummen Testprofil");
            teachPlayer=false; tutorialStep=TutorialStep.Skipped;
            showFps=false; noticeUntil=0; surface.Flush();
            var a=economy.Get(net.LocalPlayerId);
            VerifyShift(a.ToolTier==0 && selected==0,"Neue Tasche mit Handklinge");
            VerifyShift(WorkerRig.Bind("ToolWheel")==KeyCode.X && !BindShortcut("ToolWheel",KeyCode.E) &&
                !BindShortcut("Pocket",KeyCode.X) && !BindShortcut("ToolWheel",KeyCode.Alpha2),"Belegte Taste gesperrt");
            ShiftPrefs.SetInt("bind.Work",(int)KeyCode.X);
            PrepareWheelKey();
            VerifyShift(WorkerRig.Bind("ToolWheel")!=KeyCode.X && WorkerRig.Bind("Work")==KeyCode.X,"Alte Taste behalten");
            ShiftPrefs.DeleteKey("bind.Work");PrepareWheelKey();
            VerifyShift(BindShortcut("ToolWheel",KeyCode.RightControl) && WorkerRig.Bind("ToolWheel")==KeyCode.RightControl,
                "Frei belegbares Werkzeugrad");
            ShiftPrefs.DeleteKey("bind.ToolWheel");noticeUntil=0;
            VerifyShift(ToolDirection(Vector2.zero,3)==-1 && ToolDirection(new Vector2(.5f,.866f),0)==0 &&
                ToolDirection(new Vector2(.62f,.785f),0)==1,"Mitte und Sektorgrenze");
            BeginToolWheel(false); dialStart-=.35f;
            AimToolWheel(ToolVector(1));
            VerifyShift(hoverTool==1 && !rig.Working,"Arbeit während der Auswahl beenden");
            yield return GalleryFrame(dir,"01-Gesperrt.png",report);
            ReleaseToolWheel(.35f);
            VerifyShift(selected==0 && !toolDial,"Kein gesperrtes Werkzeug ausrüsten");
            VerifyShift(economy.IssueTestTool(UpgradeId.Scraper),"Schaber ausgeben");
            Equip(1);
            BeginToolWheel(false);ReleaseToolWheel(.08f);
            VerifyShift(selected==0,"Kurztaste zurück zur Klinge");
            BeginToolWheel(false);ReleaseToolWheel(.08f);
            VerifyShift(selected==1,"Kurztaste zurück zum Handschaber");
            BeginToolWheel(false);ReleaseToolWheel(.71f);
            VerifyShift(selected==1,"Neutrale Mitte abwählen");
            BeginToolWheel(false);AimToolWheel(Vector2.up);SetPage(Page.Pause);
            VerifyShift(!toolDial && selected==1,"Pause hebt Auswahl auf");
            SetPage(Page.Game);
            yield return GalleryFrame(dir,"02-Leiste.png",report);
            VerifyShift(economy.IssueTestTool(UpgradeId.Flame) && a.ToolTier==5,"Sechs Werkzeuge verfügbar");
            var before=field.Revision;
            Vector3 eye=rig.Eye.transform.forward;
            for(int i=0;i<6;i++)
            {
                var dirXY=ToolVector(i);
                gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.LB},false,false);
                VerifyShift(ReadToolWheel() && toolDial,"LB öffnen");
                dialStart-=.4f;
                gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.LB,
                    RX=(short)(dirXY.x*30100),RY=(short)(dirXY.y*30100)},false,false);
                VerifyShift(ReadToolWheel() && hoverTool==i && !CanFilm,"Am Stick anpeilen "+i);
                if(i==3) yield return GalleryFrame(dir,"03-Werkzeugrad-Pad.png",report);
                gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.LB},false,false);
                VerifyShift(ReadToolWheel() && hoverTool==i,"Federweg am Stick");
                gamepad.Sample(default,false,false);
                VerifyShift(ReadToolWheel() && !toolDial && selected==i,"Mit LB bestätigen "+i);
            }
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.LB},false,false);
            ReadToolWheel();
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)(PadKey.LB|PadKey.B)},false,false);
            VerifyShift(ReadToolWheel() && !toolDial && selected==5,"B bricht ab");
            gamepad.Sample(default,false,false);
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.LB},false,false);
            ReadToolWheel();gamepad.Sample(default,false,false);
            VerifyShift(ReadToolWheel() && selected==4,"Kurzes LB bleibt Rückwärtsschritt");
            gamepad.Clear();
            for(int i=5;i>=0;i--)
            {
                BeginToolWheel(false);
                dialStart-=.3f;
                AimToolWheel(ToolVector(i)*2);
                VerifyShift(hoverTool==i && ShowToolWheel,"Mausrichtung "+i);
                if(i==2) yield return GalleryFrame(dir,"04-Werkzeugrad.png",report);
                ReleaseToolWheel(.36f);
                VerifyShift(selected==i && !toolDial,"Sektor ausrüsten "+i);
            }
            VerifyShift(toolIcons && toolSector && Vector3.Angle(eye,rig.Eye.transform.forward)<.1f &&
                field.Revision==before && waitForWorkRelease,"Werkzeugwahl bewegt weder Blick noch Wachs");
            yield return GalleryFrame(dir,"05-Alle-Werkzeuge.png",report);
            report.AppendLine("Handklinge, gesperrte Plätze, alte Belegung, neue Taste, sechs Maus- und Stickrichtungen, Grenze, Loslassen, Abbruch, Doppeltausch und LB geprüft.");
            EndSession();
        }
    }
}
