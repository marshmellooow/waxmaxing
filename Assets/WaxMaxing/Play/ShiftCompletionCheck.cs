using System;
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
        IEnumerator CompletionFrames(string dir,StringBuilder report)
        {
            var sandbox=Path.GetFullPath(Path.Combine(Application.temporaryCachePath,"Bildtest"))+Path.DirectorySeparatorChar;
            VerifyShift(visualCheck && proofTarget && Stage>=6 && !playing && page==Page.Title &&
                AudioListener.volume==0 && Path.GetFullPath(profile).StartsWith(sandbox,StringComparison.OrdinalIgnoreCase),
                "Die Abschlussprüfung braucht einen stummen, isolierten Bildtest.");
            string id=net.LocalPlayerId, folder=CompletionFolder;
            SelectQuarry(1);
            var terrain=DigSite.FinaleRehearsal();
            var initial=CompletionRun.Begin();
            initial.Advance(1866000);
            GameSave.Write(savePath,Economy.FinaleRehearsal(id),terrain.Seed,terrain.Capture(),initial.Encode());
            yield return StartQuarryCheck();
            RefreshDig();
            long before=currentRun.ElapsedMs;
            TickWorkshop(1250);
            VerifyShift(currentRun.Id==initial.Id && currentRun.ElapsedMs==before+1250,"Laufende Revierzeit");

            OpenDeveloper(); OpenFinalePreview();
            yield return new WaitUntil(()=>page!=Page.Loading);
            VerifyShift(rehearsalView && page==Page.FinalePreview,"F8-Generalprobe");
            for(int i=0;i<2;i++)
            {
                PlayFinalePreview(); liftedAt=Time.unscaledTime-10; RunLaunchCamera();
                VerifyShift(page==Page.Finished && !finalePresented && !Directory.Exists(folder),"Vorschau ohne Abschluss");
            }
            CloseFinalePreview();
            StartDeveloperTest();
            yield return new WaitUntil(()=>page!=Page.Loading);
            VerifyShift(developerTest && currentRun.Practice && CompletionRun.Load(GameSave.Load(DeveloperSavePath)).Practice,
                "F8-Testschicht bleibt auch beim Kopieren als Test gekennzeichnet");
            SetPage(Page.Game); RefreshDig(); Send(Act.Ready,1);
            VerifyShift(page==Page.Launch && economy.Completed && !Directory.Exists(folder),"Testschicht ohne Abschluss");
            LeavePresentation(); EndSession();
            yield return StartQuarryCheck();
            RefreshDig();
            VerifyShift(!developerTest && !currentRun.Practice && !economy.Completed && currentRun.Id==initial.Id &&
                currentRun.ElapsedMs>=before+1250,"Ursprüngliche Schicht und Dauer fortsetzen");

            var held=lease;
            try
            {
                lease=null;
                Send(Act.Ready,1);
                VerifyShift(!economy.Completed && currentRun.FinishedUtc==0 && !Directory.Exists(folder),
                    "Fehlgeschlagener Speichervorgang ohne Abschluss");
            }
            finally { lease=held; }
            ResetReady(); Send(Act.Ready,1);
            var saved=GameSave.Load(savePath);
            var stamp=CompletionRun.Load(saved);
            string label="";
            ClosingStatistics(ref label);
            VerifyShift(page==Page.Launch && saved.Game.Completed && stamp.Id==initial.Id && stamp.FinishedUtc>0 &&
                label.StartsWith("Lokal #1 ") && label.Contains(" Uhr ") && label.Length<=68 &&
                label.EndsWith(ElapsedLabel(stamp.ElapsedMs/1000d)) && !label.Contains("Steam"),
                "Erste lokale Nummer, Abschlusszeit und Dauer");
            liftedAt=Time.unscaledTime-10; RunLaunchCamera(); finishedAt=Time.unscaledTime-1;
            yield return GalleryFrame(dir,"01-Abschluss.png",report);
            VerifyShift(page==Page.Finished && checkedFeedback==null,"Keine Weiterleitung beim Start");
            string link=FeedbackTarget;
            yield return ClickAt(new Vector2(canvasW*.5f-349,canvasH-67));
            VerifyShift(page==Page.Finished && checkedFeedback==(link.Length==0?null:link) &&
                Directory.GetFiles(folder,"*.wxc").Length==1,"Feedbackknopf im Finale ohne weiteren Abschluss");
            report.AppendLine("Feedback auf der Abschlusskarte   ·   "+(link.Length==0?"deaktiviert":
                FeedbackOnline?"CryptPad":"lokale PDF")+". Keine externe Anwendung gestartet.");
            checkedFeedback=null;
            LeavePresentation(); EndSession();
            yield return StartQuarryCheck();
            var duplicate=Packet(w=>{ w.Write((byte)Change.Launch); stamp.Write(w); });
            owner=false;
            try { ApplyChange(duplicate); }
            finally { owner=true; }
            VerifyShift(!finalePresented && page==Page.Game && completionLine==null &&
                Directory.GetFiles(folder,"*.wxc").Length==1,"Kein neuer Abschluss beim Wiedereinstieg");
            EndSession();
            new QuarryRemoval(quarryNumber,savePath).Confirm();
            var retry=initial.Finish();
            VerifyShift(!File.Exists(savePath) && CompletionHistory.Record(folder,ref retry)==1 &&
                retry.FinishedUtc==stamp.FinishedUtc && retry.ElapsedMs==stamp.ElapsedMs,
                "Alte Sicherung behält nach Löschen ihre erste Nummer, Zeit und Dauer");
            report.AppendLine("Solo, Fortsetzen, lokaler Zeitstempel, F8 mit Wiederholung, Testschicht, Fehlstart, Wiedereinstieg und Löschung geprüft.");

            // Exercise the real guest packet handler in this process only. The
            // host uses the same terrain seed but a different, newly created save.
            var next=CompletionRun.Begin();
            GameSave.Write(savePath,Economy.FinaleRehearsal(id),terrain.Seed,terrain.Capture(),next.Encode());
            yield return StartQuarryCheck();
            RefreshDig();
            var localBook=economy;
            var host=Economy.FinaleRehearsal("completion-host");
            VerifyShift(host.Join(id) && next.Id!=stamp.Id && currentRun.Id==next.Id,"Neues Revier im selben Slot");
            next.Advance(4321000);
            var confirmed=next.Finish();
            var launch=Packet(w=>{ w.Write((byte)Change.Launch); confirmed.Write(w); });
            try
            {
                owner=false; networked=true; economy=host;
                ApplyChange(launch);
                VerifyShift(!finalePresented && host.CompleteFinale(),"Start nur mit bestätigtem Abschluss");
                ApplyChange(launch); ApplyChange(launch);
                VerifyShift(page==Page.Launch && completionLine.StartsWith("Lokal #2 ") &&
                    completionLine.EndsWith("01:12:01") && Directory.GetFiles(folder,"*.wxc").Length==2,
                    "Gast erhält bei doppeltem Paket einmal die Nummer 2 und die Dauer des Hosts");
            }
            finally { networked=false; owner=true; economy=localBook; }
            LeavePresentation(); EndSession();
            string other=Path.Combine(profile,"Abschluesse","completion-host");
            VerifyShift(CompletionHistory.Record(other,ref confirmed)==1,"Getrennte Zählung je Profil");
            var legacy=new LoadedGame{Game=localBook,Seed=terrain.Seed};
            var migrated=CompletionRun.Load(legacy);
            VerifyShift(migrated.SinceUpdate && migrated.ElapsedMs==0 && migrated.Id==CompletionRun.Load(legacy).Id,
                "Bestandsrevier ohne erfundene Dauer und mit stabiler Kennung");
            legacy.SessionData=CompletionRun.Begin(practice:true).Encode();
            var practice=CompletionRun.Load(legacy).Finish();
            bool rejected=false;
            try { CompletionHistory.Record(folder,ref practice); }
            catch(InvalidOperationException) { rejected=true; }
            VerifyShift(rejected && practice.Practice && Directory.GetFiles(folder,"*.wxc").Length==2,
                "Exportierter Übungsstand nach erneutem Laden ohne Wertung");
            report.AppendLine("Neuer Spielstand am selben Platz, Gast im selben Prozess, verfrühtes und doppeltes Startpaket, getrennte Profilnummern und Altstand geprüft.");
        }
    }
}
