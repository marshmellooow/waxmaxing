using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Only a published response link can leave the game. The fragment must
        // reach CryptPad unchanged, including any '+' characters in the key.
        const string FormPrefix="https://cryptpad.fr/form/#/2/form/view/";
        const string FeedbackFile="Feedback.txt";
        const string BlankFeedback="FAQ-und-Feedback.pdf";
        string feedbackTarget;
        bool feedbackError;

        static bool ParticipantForm(string link)
        {
            if(string.IsNullOrEmpty(link) || link.Length>500) return false;
            return link.StartsWith(FormPrefix,StringComparison.Ordinal) &&
                Regex.IsMatch(link.Substring(FormPrefix.Length),@"\A[A-Za-z0-9+_-]{43,44}/?\z");
        }

        static string ReadFeedbackTarget(string streaming,string windows)
        {
            try
            {
                var info=new FileInfo(Path.Combine(streaming,FeedbackFile));
                if(info.Exists && info.Length<=512)
                {
                    string value=File.ReadAllText(info.FullName).Trim();
                    if(ParticipantForm(value)) return value;
                }
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {
                // A missing or unreadable link still permits the bundled form.
            }
            string pdf=Path.Combine(windows,BlankFeedback);
            return File.Exists(pdf)?new Uri(Path.GetFullPath(pdf)).AbsoluteUri:"";
        }

        string FeedbackTarget=>feedbackTarget??(feedbackTarget=ReadFeedbackTarget(
            Application.streamingAssetsPath,Path.GetDirectoryName(Application.dataPath)));
        bool FeedbackOnline=>FeedbackTarget.StartsWith(FormPrefix,StringComparison.Ordinal);

        partial void ClosingFeedback(bool open,ref bool available,ref string status)
        {
            string target=FeedbackTarget;
            available=target.Length!=0;
            if(!available) return;
            status=feedbackError?"Öffnen fehlgeschlagen. Den Feedbackbogen findest du im Spielordner.":
                FeedbackOnline?"Öffnet den Fragebogen in CryptPad. Dein Spielstand bleibt auf diesem Gerät.":
                "Öffnet den leeren PDF-Fragebogen. Speichere eine Kopie und schicke sie an die Testleitung.";
            if(!open || rehearsalView) return;
            // Gallery checks only inspect the selected destination. Never
            // start a browser or another application during a player test.
            if(visualCheck) { checkedFeedback=target; return; }
            try
            {
                Application.OpenURL(target);
                feedbackError=false;
            }
            catch(Exception)
            {
                feedbackError=true;
                Say("Feedbackbogen im Spielordner öffnen.");
            }
        }

        void PauseFeedback()
        {
            if(developerTest || FeedbackTarget.Length==0) return;
            if(!IconKey(BreakKey(5),Sign.Link,FeedbackOnline?"Feedback geben   ·   CryptPad":"Feedbackbogen öffnen   ·   PDF")) return;
            bool available=false;
            string status=null;
            ClosingFeedback(true,ref available,ref status);
        }
    }
}
