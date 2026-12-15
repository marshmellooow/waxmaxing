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
        // Compare a historic save with a new expedition. From here the real
        // controls, order book, production clock and arrival conditions do the work.
        IEnumerator FleetCampaign(string dir,StringBuilder report,bool toSite=false)
        {
            VerifyShift(AudioListener.volume==0,"Kampagnentest muss stumm sein.");
            string id=net.LocalPlayerId;
            var dunes=NewField(toSite?WaxField.ExpeditionSeed(19389):WaxField.DuneSeed(19389));
            var old=new Economy(id,6,dunes.LayoutSeed);
            old.IssueTestTool(UpgradeId.HotTool);
            var baseline=old.Encode();
            if(!toSite) { Array.Resize(ref baseline,baseline.Length-1); baseline[0]=10; }
            VerifyShift(dunes.Dunes,"Startfeld fehlt");
            GameSave.WriteEncoded(savePath,baseline,dunes.Seed,dunes.Capture(),null);
            var original=File.ReadAllBytes(savePath);
            yield return StartQuarryCheck();
            VerifyShift(!economy.MotorPool && economy.Phase==2 && !economy.FinaleUnlocked &&
                (toSite?field.LayoutSeed!=0 && economy.Landing.Equals(digSite.Landing):
                File.ReadAllBytes(savePath+".vor-fuhrpark").SequenceEqual(original)),"Standort und Übernahme");
            OpenGarage(); MotorFrame(false);
            MotorSend(MotorAction.Commission);
            MotorFrame(false); RequestWheel();
            VerifyShift(page==Page.Driving && economy.Driving(id)==0,"Fahrt anfordern");
            int ms=0,steps=0;
            long hand=0;
            while(!economy.HasPilot && ms<50000)
            {
                Send(Act.Motor,MotorCommand.Stick(0,98,33,false,false));
                TickWorkshop(200); ms+=200;
                if(ms%2000==0) { MotorFrame(true); RefreshDig(); yield return null; }
            }
            VerifyShift(economy.HasPilot && economy.Phase==2,"Autopilot fehlt");
            hand=economy.MotorWax;
            report.AppendLine((toSite?"PT06a mit wechselndem Startplatz. ":"PT02b bleibt als Original erhalten. ")+"7.000 WU, Honigdachs bis zum Autopiloten "+ms+" ms, "+hand+" mWU.");
            OpenGarage();
            yield return PadClick(1001,667);
            VerifyShift(showExtraction && draftPlan && machineChoices==7,"Abbauplan aus dem Fuhrpark öffnen");
            yield return PadClick(905,454);
            VerifyShift(machineChoices==3,"Drittes Fahrzeug für eigene Strecken freigeben");
            yield return PadClick(905,454); gamepad.Clear();
            VerifyShift(machineChoices==7 && targetChoice==5,"Alle Maschinen für das Forschungsziel einplanen");
            if(toSite)
            {
                yield return PadClick(546,208);
                yield return PadClick(905,454);
                VerifyShift(targetChoice==ExtractionPlan.LaunchSite && machineChoices==3,"Startplatz ohne Tiefenkrabbe");
                yield return PadClick(865,635);
                VerifyShift(!economy.Plan.Active,"Startplatz braucht die Tiefenkrabbe");
                yield return PadClick(905,454); gamepad.Clear();
            }
            yield return GalleryFrame(dir,"00-Abbauplan.png",report);
            yield return PadClick(865,635);
            VerifyShift(economy.Plan.Active && economy.Plan.Goal==(toSite?ExtractionPlan.LaunchSite:5),"Forschungsziel über Controller starten");
            for(int i=0;i<14;i++) { TickWorkshop(400); ms+=400; }
            long stock=economy.Plan.Output;
            yield return PadClick(895,635);
            VerifyShift(economy.Plan.Status==PlanStatus.Paused && Save(),"Gesamtplan pausieren");
            for(int i=0;i<8;i++) TickWorkshop(400);
            var stored=GameSave.Load(savePath);
            VerifyShift(stock>0 && economy.Plan.Output==stock && stored.Game.Plan.Status==PlanStatus.Paused &&
                stored.Game.Plan.Output==stock,"Pause und Ladung erhalten");
            yield return PadClick(895,635);
            VerifyShift(economy.Plan.Status==PlanStatus.Working,"Gesamtplan fortsetzen");
            yield return PadClick(272,630); yield return null;
            VerifyShift(vehicleMap && showExtraction && !SelectableField && !atlas3D,"Aus dem Abbauplan direkt zur Revierkarte");
            yield return ClickAt(ModeTab(true).center);
            yield return GalleryFrame(dir,"00-Plan-Karte.png",report);
            yield return ClickAt(new Vector2(atlasSide.x+110,atlasSide.yMax-26));
            VerifyShift(page==Page.Garage && showExtraction && economy.Plan.Active,"Zurück zum laufenden Plan");
            yield return PadClick(989,70); gamepad.Clear();
            VerifyShift(!showExtraction && page==Page.Garage,"Abbauplan schließen");
            int phase=2;
            while(!economy.FinaleUnlocked && ms<2400000)
            {
                TickWorkshop(400); ms+=400;
                if(economy.Phase>phase)
                {
                    phase=economy.Phase;
                    report.AppendLine("Stufe "+phase+" bei "+ms+" ms, "+Weight(economy.MotorWax)+" aus der Flotte.");
                    if(phase<5) report.AppendLine("Geschätzte Restzeit für die Wachsmenge "+economy.PlanSeconds()+" s.");
                    if(phase==3 && !toSite) MotorSend(MotorAction.Purchase,0,(int)UpgradeId.FinalHeat);
                    if(phase==3 && toSite)
                    {
                        MotorFrame(true); garageMessageUntil=0;
                        yield return PadClick(832,667);
                        VerifyShift(showExtraction && economy.PurchasePlan(id)==UpgradeId.None,"Kein vorzeitiger Kauf");
                        yield return GalleryFrame(dir,"00-Kern-anbieten.png",report);
                        yield return PadClick(865,320);
                        VerifyShift(page==Page.PurchasePlan && planChoice==UpgradeId.FinalHeat,"Einkauf aus dem Abbauplan");
                        yield return GalleryFrame(dir,"00-Kosten.png",report);
                        VerifyShift(new Rect(353,526,184,47).Contains(padCursor),"Kaufvorschau muss auf Zurück beginnen");
                        yield return PadClick(padCursor.x,padCursor.y);
                        VerifyShift(page==Page.Garage && showExtraction && economy.PurchasePlan(id)==UpgradeId.None,"Kernvorschau schließen");
                        yield return PadClick(865,320);
                        yield return PadClick(735,547);
                        VerifyShift(page==Page.Garage && showExtraction && economy.PurchasePlan(id)==UpgradeId.FinalHeat,"Kernkauf bestätigen");
                        yield return PadClick(989,70); gamepad.Clear();
                        report.AppendLine("Kaufplan erst nach ausdrücklicher Bestätigung ab Stufe 3 aktiv.");
                    }
                    if(phase==4)
                    {
                        for(int i=0;i<14;i++) { TickWorkshop(400); ms+=400; }
                        PickMachine(2);
                        VerifyShift(economy.Motor(2).Working && economy.Plan.Assigned(2),"Neuzugang im Abbauplan fehlt");
                        MotorFrame(true); garageMessageUntil=noticeUntil=0;
                        yield return GalleryFrame(dir,"01-Grossbetrieb.png",report);
                        ShowExtraction();
                        yield return GalleryFrame(dir,"01-Planstatus.png",report);
                        showExtraction=false;
                    }
                }
                if(++steps%55==0)
                {
                    RefreshDig(); MotorFrame(true);
                    yield return null;
                }
            }
            VerifyShift(economy.FinaleUnlocked && economy.Has(id,UpgradeId.WideFlame) &&
                economy.PurchasePlan(id)==UpgradeId.None && economy.Get(id).Inventory==0,"Kaufplan bis zum Kern");
            VerifyShift((toSite?economy.Plan.Active:economy.Plan.Status==PlanStatus.Reached && !MotorActive) &&
                economy.Plan.Output==economy.MotorWax-hand && economy.Plan.Plots>=3 &&
                !economy.Motor(0).Busy && !economy.Motor(1).Busy,"Stufe fünf gibt Forschungsfelder frei");
            MotorFrame(true); ShowExtraction();
            yield return GalleryFrame(dir,"01-Ziel.png",report);
            report.AppendLine("Ein Abbauplan bis Stufe fünf. "+economy.Plan.Plots+" Felder, "+economy.Plan.Output+" mWU, Laufzeit "+economy.Plan.ElapsedMs+" ms.");
            showExtraction=false;
            PickMachine(2); garageJob=MotorJob.Salvage;
            var forecast=field.Prospect(economy.Landing,MotorJob.Salvage,3);
            long prior=economy.MotorWax;
            if(toSite)
            {
                for(int i=0;i<15 && !economy.Motor(2).Working;i++) { TickWorkshop(100); ms+=100; }
                VerifyShift(economy.Plan.Assigned(2) && economy.Motor(2).Job==MotorJob.Salvage,"Automatische Bergung");
            }
            else MotorSend(MotorAction.Salvage,2);
            VerifyShift(economy.Motor(2).Working && !digSite.Survey(true).Ready,"Bergung gestartet");
            bool tookPicture=false;
            while((toSite?economy.Plan.Active:economy.Motor(2).Working) && ms<3600000)
            {
                TickWorkshop(400); ms+=400;
                if(!tookPicture && economy.Motor(2).Bench>=11 && economy.Motor(2).TurningMs==0)
                {
                    MotorFrame(true); WatchMotor(2,true);
                    for(int i=0;i<18;i++) { MotorFrame(true); RefreshDig(); yield return null; }
                    surface.Flush(); motorCameraHeight=float.NaN; noticeUntil=0;
                    yield return GalleryFrame(dir,"02-Schacht.png",report);
                    tookPicture=true; OpenGarage();
                    if(toSite)
                    {
                        ShowExtraction();
                        yield return GalleryFrame(dir,"02-Bergungsplan.png",report);
                        VerifyShift(Save() && GameSave.Load(savePath).Game.Plan.Assigned(2),"Bergungsauftrag speichern");
                        showExtraction=false;
                    }
                }
                if(++steps%55==0) { RefreshDig(); MotorFrame(true); yield return null; }
            }
            long uncut=field.Prospect(economy.Landing,MotorJob.Salvage,3).Total;
            VerifyShift(tookPicture && (toSite || uncut==0) && forecast.Total-uncut==economy.MotorWax-prior,"Vorschau der Bergung");
            for(int i=0;i<80;i++) TickWorkshop(400);
            RefreshDig(); MotorFrame(true); surface.Flush();
            VerifyShift(economy.Queued==0 && economy.Delivered==economy.MotorWax && finalSurvey.Ready &&
                !economy.Completed && Save(),"Bergung und Ofenbilanz");
            var loaded=GameSave.Load(savePath);
            if(toSite)
            {
                VerifyShift(loaded.Game.Plan.Status==PlanStatus.Reached && loaded.Game.Plan.WithSalvage &&
                    !MotorActive && loaded.Game.Plan.Output==economy.MotorWax-hand,"Ein Abbauplan bis zur Startfreigabe");
                ShowExtraction(); garageMessageUntil=0;
                yield return GalleryFrame(dir,"02-Bericht.png",report);
                showExtraction=false;
                report.AppendLine("Ein Abbauplan bis zum Startplatz. "+economy.Plan.Plots+" Felder, "+economy.Plan.Output+" mWU, Laufzeit "+economy.Plan.ElapsedMs+" ms.");
            }
            VerifyShift(loaded.Game.MotorWax==economy.MotorWax && loaded.Game.LoadedSchema==(toSite?12:11) && loaded.Game.Landing.Equals(digSite.Landing) &&
                new DigSite(WaxField.Restore(loaded.World),6).Survey(true).Ready,"Bergung nicht gespeichert");
            report.AppendLine("Startbereit bei "+ms+" ms. Von "+economy.MotorWax+" mWU aus Fahrzeugen sind "+(economy.MotorWax-hand)+" mWU autonom. Alle Fracht am Ofen, keine Handentnahme. Zonen "+string.Join("/",finalSurvey.ZonePercent)+".");
            SetPage(Page.Game); noticeUntil=0;
            yield return GalleryFrame(dir,"03-Startbereit.png",report);
            Send(Act.Ready,1);
            VerifyShift(economy.Completed && page==Page.Launch,"Gruppenstart erforderlich");
            liftedAt=Time.unscaledTime-3.4f;
            RunLaunchCamera();
            yield return GalleryFrame(dir,"04-Flug.png",report);
            liftedAt=Time.unscaledTime-10;
            RunLaunchCamera(); LeavePresentation();
            EndSession();
        }
    }
}
