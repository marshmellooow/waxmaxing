using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        StreamWriter journal;
        float shiftTime,workTime,walkingTime,menuTime,idleTime;
        bool firstCut;
        Vector3 previousFeet;

        void OpenJournal()
        {
            BeginTimesheet();
            shiftTime=workTime=walkingTime=menuTime=idleTime=0;
            firstCut=false; lastContactAt=float.NegativeInfinity;
            previousFeet=rig.transform.position;
            try
            {
                var folder=Path.Combine(profile,"Schichtprotokolle");
                Directory.CreateDirectory(folder);
                var path=Path.Combine(folder,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+"-"+Guid.NewGuid().ToString("N").Substring(0,6)+".csv");
                journal=new StreamWriter(path);
                journal.WriteLine("Ereignis;Schicht_s;Arbeit_s;Bewegung_s;Menue_s;Leerlauf_s;Gruppe;Menge_mWU;Muenzen;Kauf");
                Record("Beginn");
            }
            catch(IOException) { journal=null; }
            catch(UnauthorizedAccessException) { journal=null; }
        }
        void CountTime(float elapsed)
        {
            if(page==Page.Game) AdvanceTimesheet(elapsed);
            var feet=rig.transform.position;
            shiftTime+=elapsed;
            if(page!=Page.Game) menuTime+=elapsed;
            else if(Time.unscaledTime<lastContactAt+.2f) workTime+=elapsed;
            else if((previousFeet-feet).sqrMagnitude>.000004f) walkingTime+=elapsed;
            else idleTime+=elapsed;
            previousFeet=feet;
        }
        float lastContactAt=float.NegativeInfinity;
        void MarkLocalWork(bool removed,int tool=-1)
        {
            if(crewWorking) { if(removed) crewCuts++; else crewHeat++; }
            lastContactAt=Time.unscaledTime;
            if(removed) ConfirmTutorialCut(tool);
            if(!removed) Teach(Lesson.Heat);
            if(!removed || firstCut) return;
            firstCut=true;
            Teach(Lesson.Cut);
            Record("Erster Schnitt");
        }
        void Record(string eventName,int wax=0,string purchase="")
        {
            if(journal==null) return;
            try
            {
                journal.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "{0};{1:0.0};{2:0.0};{3:0.0};{4:0.0};{5:0.0};{6};{7};{8};{9}",eventName,
                    shiftTime,workTime,walkingTime,menuTime,idleTime,networked?net.PlayerIds.Count:1,wax,
                    economy.Get(net.LocalPlayerId).Money/Economy.Coin,purchase));
                journal.Flush();
            }
            catch(IOException) { CloseJournal(); }
        }
        void CloseJournal()
        {
            try { journal?.Dispose(); } catch(IOException) { }
            journal=null;
        }
    }
}
