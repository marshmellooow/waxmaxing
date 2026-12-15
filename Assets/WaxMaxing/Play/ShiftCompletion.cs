using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        CompletionRun currentRun;
        bool joinedBeforeLaunch;
        string completionLine;
        string CompletionFolder => Path.Combine(profile,"Abschluesse",net.LocalPlayerId);

        // A future Steam integration may read an already confirmed server rank
        // for the active account and this run. No submission or network lookup.
        partial void ReadCachedSteamRank(Guid runId,ref long rank);

        void RememberCompletion(CompletionRun finish)
        {
            if(Stage<6 || !joinedBeforeLaunch || developerTest || trial || rehearsalView ||
                !economy.Completed || !economy.IsOnline(net.LocalPlayerId)) return;
            if(finish.Practice)
            {
                completionLine="Testspielstand   ·   Ohne Wertung";
                return;
            }
            int local;
            try { local=CompletionHistory.Record(CompletionFolder,ref finish); }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException ||
                e is InvalidDataException || e is System.Security.SecurityException)
            {
                Debug.LogWarning("Lokale Abschlussstatistik: "+e.Message);
                completionLine="Abschluss bestätigt   ·   Lokale Statistik nicht gespeichert";
                return;
            }

            var time=new DateTime(finish.FinishedUtc,DateTimeKind.Utc).ToLocalTime();
            string stamp=time.ToString("dd.MM.yyyy HH:mm",CultureInfo.InvariantCulture);
            string duration=(finish.SinceUpdate?"Seit Update ":"Revierzeit ")+ElapsedLabel(finish.ElapsedMs/1000d);
            long steam=0;
            ReadCachedSteamRank(finish.Id,ref steam);
            completionLine=steam>0
                ?"Lokal #"+local+" · Steam #"+steam+" · "+stamp+" · "+duration
                :"Lokal #"+local+"   ·   "+stamp+" Uhr   ·   "+duration;
        }

        // The card repaints several times per frame. Only the launch event
        // can write a receipt, never opening, replaying or drawing the card.
        partial void ClosingStatistics(ref string line)
        {
            if(!string.IsNullOrEmpty(completionLine)) line=completionLine;
        }
    }
}
