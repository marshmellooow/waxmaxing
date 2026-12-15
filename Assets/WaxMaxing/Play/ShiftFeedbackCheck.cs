using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        string checkedFeedback;

        IEnumerator FeedbackFrames(string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && AudioListener.volume==0,"Stummer Fragebogentest");
            string sample=FormPrefix+new string('A',40)+"x+-/";
            VerifyShift(ParticipantForm(sample),"Teilnahmelink mit Plus im Schlüssel");
            foreach(string rejected in new[]{"",sample.Replace("/view/","/edit/"),sample+"results/",
                sample+"#edit",sample+"?profile=1",sample.Replace("https://","http://"),
                sample.Replace("cryptpad.fr","cryptpad.fr.example.invalid"),
                "file:///test.pdf",sample+"\n"+sample,FormPrefix+"tiny/"})
                VerifyShift(!ParticipantForm(rejected),"Nur veröffentlichte Antwortlinks");
            var staging=Directory.CreateDirectory(Path.Combine(dir,"Form-"+Guid.NewGuid().ToString("N"))).FullName;
            string file=Path.Combine(staging,FeedbackFile),pdf=Path.Combine(staging,BlankFeedback);
            try
            {
                VerifyShift(ReadFeedbackTarget(staging,staging)=="","Kein Scheinlink ohne Ziel");
                File.WriteAllText(pdf,"");
                File.WriteAllText(file,sample.Replace("/view/","/edit/"));
                VerifyShift(ReadFeedbackTarget(staging,staging)==new Uri(pdf).AbsoluteUri,"PDF bei ungültigem Link");
                File.WriteAllText(file,sample+"\r\n",Encoding.UTF8);
                VerifyShift(ReadFeedbackTarget(staging,staging)==sample,"Teilnahme hat Vorrang vor PDF");
            }
            finally
            {
                File.Delete(file); File.Delete(pdf); Directory.Delete(staging);
            }

            yield return StartQuarryCheck();
            surface.Flush();
            bool available=false;
            string status=null;
            string original=FeedbackTarget;
            if(original.Length==0) feedbackTarget=sample;
            ClosingFeedback(false,ref available,ref status);
            VerifyShift(available && !string.IsNullOrEmpty(status) && checkedFeedback==null,"Keine automatische Weiterleitung");
            SetPage(Page.Pause);
            yield return ClickAt(BreakKey(3,1).center);
            VerifyShift(page==Page.Pause && pauseExtras && checkedFeedback==null,"Feedback wartet auf Bestätigung");
            yield return GalleryFrame(dir,"01-Feedback.png",report);
            yield return ClickAt(BreakKey(5).center);
            VerifyShift(page==Page.Pause && checkedFeedback==FeedbackTarget,"Exakt der gewählte Link ohne Spielerdaten");
            report.AppendLine("Feedback über Pause und Abschlusskarte. Ziel im Paket   ·   "+(original.Length==0?"Testmuster":
                FeedbackOnline?"CryptPad":"lokale PDF")+". Keine externe Anwendung gestartet.");
            feedbackTarget=original;
            checkedFeedback=null;
            gamepad.Clear();
            EndSession();
        }
    }
}
