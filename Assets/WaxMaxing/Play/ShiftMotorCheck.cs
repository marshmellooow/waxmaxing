using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using System;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator MotorFrames(string dir,StringBuilder report)
        {
            VerifyShift(AudioListener.volume==0,"Motorprüfung muss stumm sein.");
            yield return StartQuarryCheck();
            VerifyShift(Save(),"Kein Testrevier.");
            OpenDeveloper(); StartDeveloperTest();
            yield return new WaitUntil(()=>page!=Page.Loading);
            VerifyShift(developerTest,"F8-Testschicht erforderlich.");
            var main=File.ReadAllBytes(savePath);
            string id=net.LocalPlayerId;
            yield return GalleryFrame(dir,"01-Testschicht.png",report);
            OpenGarage(); MotorFrame(false);
            yield return GalleryFrame(dir,"02-Vorschau.png",report);
            for(int i=0;i<45;i++)
            {
                economy.CreditWax(id,0,20000);
                VerifyShift(economy.Deposit(id)==20000,"Startlieferung");
                economy.Tick(15000);
            }
            VerifyShift(economy.Phase==1 && !economy.HasPilot,"Stufe eins fehlt.");
            MotorFrame(false);
            yield return GalleryFrame(dir,"03-Bereit.png",report);
            yield return PadClick(639,61);
            VerifyShift(fleetHelp && !economy.MotorPool,"Automatikhilfe ohne Flottenstart");
            yield return GalleryFrame(dir,"03-Automatik.png",report);
            yield return PadClick(985,618);
            VerifyShift(!fleetHelp && page==Page.Garage,"Automatikhilfe verlassen");
            yield return PadClick(904,524);
            gamepad.Clear();
            MotorFrame(true);
            VerifyShift(economy.MotorPool && economy.FreightOn,"Flotte nicht bestätigt.");
            yield return PadClick(593,236); gamepad.Clear();
            VerifyShift(garageTargets[0]!=MotorCommand.Point(130,100),"Honigader nicht markiert");
            yield return GalleryFrame(dir,"03-Honig.png",report);
            int honey=garageTargets[0];
            yield return PadClick(262,235);yield return null;
            VerifyShift(vehicleMap && !atWheel && !atlas3D,"Fuhrparkkarte öffnen");
            yield return ClickAt(ModeTab(true).center);
            yield return ClickAt(atlas.Pin(SurfacePin(51,32)));
            VerifyShift(mapProposal!=honey && garageTargets[0]==honey,"Einsatzort erst vorschlagen");
            CloseVehicleMap();
            VerifyShift(page==Page.Garage && garageTargets[0]==honey,"Einsatzort verwerfen");
            yield return PadClick(995,304);
            yield return PadClick(813,308);
            VerifyShift(page==Page.Driving && economy.Driving(id)==0,"Fahrt am Aderziel");
            var first=economy.Motor(0);
            gamepad.Clear();
            gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)PadKey.Up},false,false);
            MotorInput();gamepad.Clear();yield return null;yield return null;
            VerifyShift(atWheel && economy.Driving(id)==0 && !atlas3D,"Fahrzeugkarte ohne Fahrerwechsel");
            yield return ClickAt(ModeTab(true).center);
            yield return ClickAt(atlas.Pin(SurfacePin(49,25)));
            VerifyShift(driveWaypoint.HasValue && !waypoint.HasValue,"Fahrziel und Wegpunkt getrennt");
            yield return GalleryFrame(dir,"03-Fahrtziel.png",report);
            yield return ClickAt(new Vector2(atlasSide.x+114,atlasSide.yMax-26));
            VerifyShift(page==Page.Driving && economy.Driving(id)==0 && driveWaypoint.HasValue,"Zum Fahrerplatz zurück");
            gamepad.Clear();
            for(int tick=0;tick<55;tick++)
            {
                gamepad.Sample(new WorkshopPad.State {R=255},false,false);
                sendStickAt=0;
                MotorInput(); TickWorkshop(100); MotorFrame(true);
                if(tick%8==0) yield return null;
            }
            VerifyShift(first.Milling && first.Raised>10000 && !economy.HasPilot,"RT fräst im Stand");
            RefreshDig(); surface.Flush(); noticeUntil=0; motorCameraHeight=float.NaN;
            yield return GalleryFrame(dir,"03-Fraese.png",report);
            gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)PadKey.RB},false,false);
            MotorInput();gamepad.Clear();
            VerifyShift(motorHelp,"Bedienhilfe im Fahrzeug");
            yield return GalleryFrame(dir,"03-Fahrhilfe.png",report);
            motorHelp=false;
            long firstCut=first.Raised;
            gamepad.Sample(new WorkshopPad.State {L=155,Buttons=(ushort)PadKey.LS},false,false);
            sendStickAt=0; MotorInput();
            VerifyShift(!first.Blade && fromAbove,"Schild und Ansicht am Controller");
            gamepad.Sample(new WorkshopPad.State {LX=8700,LY=30200,Buttons=(ushort)PadKey.A},false,false);
            sendStickAt=0; MotorInput(); TickWorkshop(300); MotorFrame(true);
            VerifyShift(first.Speed>0 && first.Turbo && first.Raised==firstCut && first.Heading!=0,"Lenken und Schub mit angehobenem Schild");
            gamepad.Sample(new WorkshopPad.State {L=165},false,false);
            sendStickAt=0; MotorInput();
            gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)PadKey.B},false,false);
            MotorInput(); gamepad.Clear();
            VerifyShift(first.Blade && page==Page.Garage && first.Pilot==null,"B öffnet den Fuhrpark");
            report.AppendLine("Stufe eins. Honigader, Absetzen, echter Eingabepfad mit RT, LT, LS, A, Lenkachse und B. "+first.Raised+" mWU.");
            VerifyShift(economy.IssueTestTool(UpgradeId.HotTool) && economy.Phase==2,"Stufe zwei fehlt.");
            MotorFrame(true);
            yield return GalleryFrame(dir,"04-Pilot.png",report);
            SetPage(Page.Game); OpenDeveloper();
            yield return PadClick(794,405);
            VerifyShift(page==Page.Garage && economy.FinaleUnlocked,"Testflotte fehlt.");
            gamepad.Clear();
            MotorFrame(true);
            Vector3 feet=rig.transform.position;
            GaragePlan();
            ShowPlan(UpgradeId.FurnaceSpeed3);
            yield return GalleryFrame(dir,"04-Kaufziel.png",report);
            OpenPurchasePlan(UpgradeId.FurnaceSpeed3);
            VerifyShift(page==Page.PurchasePlan,"Automatischer Einkauf fehlt.");
            yield return GalleryFrame(dir,"04-Kaufplan.png",report);
            yield return PadClick(735,547);
            gamepad.Clear();
            VerifyShift(economy.PurchasePlan(id)==UpgradeId.FurnaceSpeed3 && page==Page.SkillTree,"Kaufplan nicht angenommen.");
            economy.FundTestPurse(true,4000);
            CloseSkillTree();
            VerifyShift(page==Page.Garage,"Rückkehr zur Garage.");
            for(int i=0;i<3;i++)
            {
                PickMachine(i);
                MotorSend(MotorAction.Deploy,i,MotorCommand.Point(134+i*42,52));
                for(int n=0;n<19;n++) { TickWorkshop(100); MotorFrame(true); }
                if(i==0)
                {
                    yield return PadClick(816,305);
                    gamepad.Clear();
                }
                else RequestWheel();
                VerifyShift(page==Page.Driving && economy.Driving(id)==i,"Fernsteuerung fehlt.");
                var m=economy.Motor(i);
                var rev=field.Revision;
                for(int n=0;n<27;n++)
                {
                    if(n%2==0) Send(Act.Motor,MotorCommand.Stick(i,78,6,false,false));
                    TickWorkshop(100); MotorFrame(true);
                    if(n%5==0) yield return null;
                }
                VerifyShift(m.Raised>50000 && field.Revision>rev && economy.FreightSent>0,"Kein Abbau mit "+m.Name);
                report.AppendLine(m.Name+"  "+m.Raised+" mWU, Akku "+m.Charge);
                RefreshDig(); surface.Flush(); noticeUntil=0;
                motorCameraHeight=float.NaN;
                yield return GalleryFrame(dir,"05-"+i+"-Fahrt.png",report);
                orbit=146; tilt=16; zoom=.83f;
                motorCameraHeight=float.NaN;
                yield return GalleryFrame(dir,"06-"+i+"-Front.png",report);
                MotorSend(MotorAction.Blade,i,0);
                long keep=m.Raised;
                Send(Act.Motor,MotorCommand.Stick(i,100,-18,true,true));
                TickWorkshop(300);
                VerifyShift(m.Raised==keep && !m.Blade,"Schild anheben.");
                MotorSend(MotorAction.Blade,i,1);
                OpenGarage();
                VerifyShift(m.Pilot==null && rig.transform.position==feet,"Steuerung nicht abgegeben.");
            }
            yield return GoldLineFrames(dir,report);
            yield return PadClick(290,159);
            yield return null;
            VerifyShift(compactRelief && relief.Picture && !garage3D,"Kleine Revierkarte in 2,5D");
            yield return ClickAt(atlas.Pin(SurfacePin(32.6f,25.1f)));
            VerifyShift(garageSlot==0 && Mathf.Abs((garageTargets[0]&511)-130)<2 && Mathf.Abs((garageTargets[0]>>9)-100)<2,
                "Feld mit Controller setzen.");
            gamepad.Clear();
            garageJob=MotorJob.Quarry; MotorFrame(true);
            yield return GalleryFrame(dir,"07-Garage.png",report);
            yield return PadClick(459,235);
            yield return new WaitForSecondsRealtime(.42f);
            VerifyShift(garage3D && garageBlend==1 && compactRelief,"Fuhrpark zeigt das 3D-Relief");
            yield return ClickAt(atlas.Pin(SurfacePin(49.2f,25.1f)));
            VerifyShift(Mathf.Abs((garageTargets[0]&511)-196)<=1 && Mathf.Abs((garageTargets[0]>>9)-100)<=1,
                "Feld auf der geneigten Karte");
            yield return GalleryFrame(dir,"07-Feldplanung-3D.png",report);
            VerifyShift(garagePinCount==6 && garagePins[0].Point==garagePins[0].Dot,"Feldmitte hat Vorrang");
            for(int i=1;i<garagePinCount;i++)
                for(int j=0;j<i;j++)
                    VerifyShift(Vector2.Distance(garagePins[i].Point,garagePins[j].Point)>
                        (garagePins[i].Size+garagePins[j].Size)*.5f,"Keine Überdeckung von Ziel und Fahrzeugnummern");
            report.AppendLine("Kleine und große Revierkarte verwenden dieselben Höhen. Felder in 2,5D und 3D per Controller gewählt.");
            ShowVehicleMap();yield return null;yield return null;
            yield return ClickAt(ModeTab(true).center);
            yield return ClickAt(atlas.Pin(SurfacePin(33.1f,25.1f)));
            VerifyShift(SelectableField && Mathf.Abs((mapProposal&511)-132)<=1,"Auftrag trifft die gewählte Fläche "+(mapProposal&511)+" / "+(mapProposal>>9)+" ("+SelectableField+")");
            yield return GalleryFrame(dir,"07-Tagebaukarte.png",report);
            int proposal=mapProposal;
            yield return ClickAt(new Vector2(atlasSide.x+110,atlasSide.yMax-83));
            VerifyShift(page==Page.Garage && garageTargets[0]==proposal && economy.Motor(0).Job==MotorJob.None,"Auftrag zuerst bestätigen");
            report.AppendLine("Drehbare Fahrzeugkarte, Fahrerplatz, Abbruch, Fahrziel, Tastenhilfe und Position des Auftrags im Fuhrpark geprüft.");
            yield return PadClick(913,544);
            gamepad.Clear();
            VerifyShift(economy.Motor(0).Job==MotorJob.Quarry,"Auftrag per Controller.");
            // Deliberately reserve the ship's actual position, even on a new expedition.
            MotorSend(MotorAction.Cancel,0);
            var bay=economy.Landing;
            MotorSend(MotorAction.Quarry,0,MotorCommand.Point(bay.Left+bay.Width/2,bay.Near+bay.Depth/2));
            VerifyShift(economy.Overlap(2,bay)==0,"Der Honigdachs belegt den Startplatz.");
            PickMachine(2); garageJob=MotorJob.Salvage;
            yield return GalleryFrame(dir,"08-Belegt.png",report);
            yield return PadClick(913,544); gamepad.Clear();
            VerifyShift(garageSlot==0 && economy.Motor(0).Working && !economy.Motor(2).Working,
                "Der Hinweis öffnet nur den blockierenden Auftrag.");
            yield return PadClick(913,486);
            VerifyShift(economy.Motor(0).Working && cancelSlot==0,"Abbruch braucht Bestätigung.");
            yield return PadClick(913,486); gamepad.Clear();
            VerifyShift(economy.Overlap(2,bay)<0 && !economy.Motor(0).Working,"Startplatz freigegeben.");
            // Use the live recommendations so neither plot overlaps the variable bay.
            SuggestPlot(economy.Motor(0));
            MotorSend(MotorAction.Quarry,0,garageTargets[0]);
            PickMachine(1); garageJob=MotorJob.Skim;
            SuggestPlot(economy.Motor(1));
            MotorSend(MotorAction.Skim,1,garageTargets[1]);
            VerifyShift(economy.Motor(0).Working && economy.Motor(1).Working && economy.Overlap(2,bay)<0,
                "Beide Feldempfehlungen halten den Startplatz frei.");
            PickMachine(2); garageJob=MotorJob.Salvage;
            yield return GalleryFrame(dir,"08-Bergung.png",report);
            yield return PadClick(913,544); gamepad.Clear();
            VerifyShift(economy.Motor(2).Job==MotorJob.Salvage,"Bergung am freigegebenen Startplatz.");
            report.AppendLine("Belegten Startplatz geprüft, Auftrag erst nach Bestätigung beendet und drei getrennte Einsätze gestartet.");
            MotorSend(MotorAction.Satchel,0,1);
            for(int i=0;i<320;i++)
            {
                TickWorkshop(100);
                if(i%20==0) { MotorFrame(true); RefreshDig(); yield return null; }
            }
            for(int i=0;i<3;i++) VerifyShift(economy.Motor(i).Working && economy.Motor(i).Stripe>0,
                "Keine parallele Fahrt für "+economy.Motor(i).Name+" ("+economy.Motor(i).Job+").");
            MotorFrame(true); RefreshDig(); surface.Flush();
            yield return GalleryFrame(dir,"09-Auftraege.png",report);
            WatchMotor(1,true);
            yield return MeasureFleet(report);
            fromAbove=true; motorCameraHeight=float.NaN;
            yield return GalleryFrame(dir,"10-Mitfahrt.png",report);
            OpenGarage(); PickMachine(0); MotorSend(MotorAction.Pause);
            int stripe=economy.Motor(0).Stripe;
            for(int i=0;i<32;i++) TickWorkshop(100);
            VerifyShift(economy.Motor(0).Stripe==stripe && economy.Motor(0).Paused,"Pause ignoriert.");
            MotorFrame(true);
            yield return GalleryFrame(dir,"11-Pause.png",report);
            var view=ReadSnapshot(Capture(),out var replica);
            VerifyShift(view.Revision==field.Revision && replica.Encode().SequenceEqual(economy.Encode()),"Fuhrpark-Snapshot");
            VerifyShift(Save() && main.SequenceEqual(File.ReadAllBytes(savePath)),"Hauptschicht angefasst.");
            var loaded=GameSave.Load(DeveloperSavePath);
            VerifyShift(loaded.Game.Motor(0).Paused && loaded.Game.Motor(0).Stripe==stripe && loaded.Game.AutoSatchel(id) &&
                loaded.Game.Motor(2).Working,"Fuhrpark nicht gespeichert.");
            VerifyShift(loaded.Game.Has(id,UpgradeId.FurnaceSpeed3) && loaded.Game.PurchasePlan(id)==UpgradeId.None,"Kaufplan unvollständig.");
            report.AppendLine("Drei Schaber, Fracht, Einzelsteuerung, Pause und Auftragsspeicher. "+Weight(economy.MotorWax)+" abgetragen.");
            SetPage(Page.Game); noticeUntil=0;
            RefreshDig(); yield return GalleryFrame(dir,"12-Werkstatt.png",report);
            EndSession();
            yield return StartQuarryCheck();
            VerifyShift(!economy.MotorPool && !developerTest,"Fahrzeuge in die normale Schicht übernommen.");
            OpenDeveloper(); StartDeveloperTest();
            yield return new WaitUntil(()=>page!=Page.Loading);
            VerifyShift(developerTest && economy.Motor(0).Paused && economy.Motor(0).Stripe==stripe &&
                economy.Motor(2).Working,"Aufträge beim Wiedereinstieg verändert.");
            OpenGarage(); MotorFrame(false);
            yield return GalleryFrame(dir,"13-Rueckkehr.png",report);
            for(int i=0;i<3;i++) MotorSend(MotorAction.Cancel,i);
            yield return PadClick(830,667);
            VerifyShift(showExtraction && targetChoice==10,"Fester Förderauftrag ab Stufe 5");
            yield return PadClick(375,327);
            yield return PadClick(286,464); gamepad.Clear();
            VerifyShift(machineChoices==6 && targetChoice==25,"Fördermenge und Fahrzeuge wählen");
            yield return GalleryFrame(dir,"14-Mengenplan.png",report);
            yield return PadClick(872,633); gamepad.Clear();
            for(int i=0;i<25;i++) TickWorkshop(400);
            MotorFrame(true);
            VerifyShift(economy.Plan.Assigned(1) && economy.Plan.Assigned(2) &&
                !economy.Plan.Assigned(0) && economy.Plan.Output>0,"Nur für den Plan freigegebene Fahrzeuge");
            yield return GalleryFrame(dir,"15-Abbau.png",report);
            int priorSlot=garageSlot, priorField=garageTargets[garageSlot];
            yield return PadClick(272,630); yield return null;
            VerifyShift(viewingFleet && !atlas3D && economy.Plan.Assigned(mapMachine),"Eingeteilte Maschine im Plan zeigen");
            int initial=mapMachine;
            yield return ClickAt(new Vector2(atlasSide.x+110,atlasSide.yMax-84));
            yield return null;
            VerifyShift(mapMachine==(initial+1)%3,"Nächstes Fahrzeug auf der Abbaukarte");
            int pin=-1;
            for(int i=0;i<pinCount;i++)
                if(pins[i].Icon==Sign.Motor && pins[i].Slot==initial) pin=i;
            VerifyShift(pin>=0 && pins[pin].Visible,"Fahrzeugsymbol auf dem Abbauplan");
            yield return ClickAt(pins[pin].Point);
            VerifyShift(mapMachine==initial,"Fahrzeug auf der Karte ansehen");
            yield return GalleryFrame(dir,"15-Flottenkarte.png",report);
            yield return ClickAt(new Vector2(atlasSide.x+110,atlasSide.yMax-26));
            VerifyShift(showExtraction && garageSlot==priorSlot && garageTargets[garageSlot]==priorField &&
                economy.Plan.Assigned(1) && economy.Plan.Assigned(2) && !economy.Plan.Assigned(0),"Ansicht lässt den Abbauplan unverändert");
            yield return PadClick(600,631);
            VerifyShift(economy.Plan.Active,"Stopp braucht Bestätigung");
            yield return PadClick(600,631); gamepad.Clear();
            VerifyShift(economy.Plan.Status==PlanStatus.Stopped && !MotorActive && main.SequenceEqual(File.ReadAllBytes(savePath)),
                "Abbauplan nur in der Testschicht anhalten");
            EndSession();
            report.AppendLine("Abbauplan per Controller eingerichtet, zwei Maschinen eingeteilt und mit Bestätigung angehalten.");
        }

        IEnumerator MeasureFleet(StringBuilder report)
        {
            // Same offscreen render target and 30 Hz cap as the visual suite.
            // Exclude the screenshots and the initial vehicle/texture creation.
            const int count=150;
            var logic=new double[count];
            var geometry=new double[count];
            var frames=new double[count];
            int peak=0;
            for(int i=0;i<12;i++) { MotorFrame(true); yield return null; }
            long start=economy.MotorWax;
            WaxMeasurements.ConsumeFrame();
            WaxMeasurements.Enabled=true;
            try
            {
                for(int i=0;i<count;i++)
                {
                    var stamp=System.Diagnostics.Stopwatch.GetTimestamp();
                    TickWorkshop(i%3==2?34:33);
                    RefreshDig(); MotorFrame(true);
                    logic[i]=(System.Diagnostics.Stopwatch.GetTimestamp()-stamp)*1000.0/System.Diagnostics.Stopwatch.Frequency;
                    yield return null;
                    var part=WaxMeasurements.ConsumeFrame();
                    peak=Math.Max(peak,part.MeshPeak);
                    geometry[i]=part.MeshMs+part.ColliderMs;
                    frames[i]=Time.unscaledDeltaTime*1000;
                }
            }
            finally { WaxMeasurements.Enabled=false; WaxMeasurements.ConsumeFrame(); }
            int after=surface.PendingChunks;
            for(int i=0;i<90 && surface.PendingChunks>0;i++) yield return null;
            VerifyShift(surface.PendingChunks==0 && economy.MotorWax>start,"Geometrie der Flotte kommt nicht nach");
            Array.Sort(logic); Array.Sort(geometry); Array.Sort(frames);
            int p95=Mathf.CeilToInt(.95f*count)-1;
            report.AppendLine(string.Format(WorkshopCulture,
                "Fuhrpark mit drei laufenden Aufträgen, 150 Bilder bei 30 Hz. P95 CPU für Spiellogik und Fahrzeuge {0:0.00} ms, Netzgeometrie und Kollision {1:0.00} ms, Bildabstand {2:0.00} ms. Geometriewarteschlange Spitze {3}, am Messende {4}, danach leer. Förderung {5} mWU.",
                logic[p95],geometry[p95],frames[p95],peak,after,economy.MotorWax-start));
        }

        IEnumerator GoldLineFrames(string dir,StringBuilder report)
        {
            var m=economy.Motor(0);
            PickMachine(0);
            MotorSend(MotorAction.Deploy,0,MotorCommand.Point(299,47));
            for(int i=0;i<20;i++) { TickWorkshop(100); MotorFrame(true); }
            RequestWheel();
            VerifyShift(m.Pilot==net.LocalPlayerId,"Goldspur am Steuer");
            gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)PadKey.Right},false,false);
            MotorInput(); gamepad.Clear();
            TickWorkshop(100); MotorFrame(true);
            VerifyShift(m.GoldLine && m.GateMs>0,"Goldspur über Controller");
            noticeUntil=0;
            orbit=0; tilt=22; zoom=1.24f; motorCameraHeight=float.NaN;
            for(int t=0;t<6;t++)
            {
                Send(Act.Motor,MotorCommand.Stick(0,81,0,false,false));
                TickWorkshop(100); MotorFrame(true);
                yield return null;
            }
            RefreshDig(); surface.Flush();
            yield return GalleryFrame(dir,"06-Goldspur.png",report);
            for(int tick=0;tick<205 && m.Gates<3;tick++)
            {
                float angle=Mathf.DeltaAngle(m.Heading,Mathf.Atan2(m.GateX-m.X,m.GateZ-m.Z)*Mathf.Rad2Deg);
                int gas=Mathf.Abs(angle)>70?0:Mathf.Abs(angle)>25?40:90;
                Send(Act.Motor,MotorCommand.Stick(0,gas,Mathf.RoundToInt(angle*7),false,false));
                TickWorkshop(100); MotorFrame(true);
                if(tick%4==0) { RefreshDig(); yield return null; }
            }
            VerifyShift(m.Gates==3 && m.Streak==3 && m.GoldMs>0 && m.Charge==3000,"Drittes Tor gibt Schub");
            noticeUntil=0;
            for(int i=0;i<10;i++) { MotorFrame(true); yield return null; }
            RefreshDig(); surface.Flush(); motorCameraHeight=float.NaN;
            yield return GalleryFrame(dir,"06-Schub.png",report);
            OpenGarage();
            VerifyShift(!m.GoldLine && m.GoldMs==0 && m.BestStreak==3,"Beim Aussteigen endet nur der Bonus");
            report.AppendLine("Drei Goldtore per Schabfahrt. Voller Schub und zeitlich begrenzter Bonus, Rekord bleibt nach dem Aussteigen.");
        }

        IEnumerator WireMotors(WireGuest[] crew,StringBuilder report)
        {
            var one=crew[0]; var two=crew[1]; var three=crew[2];
            one.Motor(MotorCommand.Make(MotorAction.Commission));
            yield return WireWait(crew,()=>crew.All(g=>g.Book.MotorPool),"Gast aktiviert den Fuhrpark");
            one.Motor(MotorCommand.Make(MotorAction.TakeWheel,0));
            yield return WireWait(crew,()=>crew.All(g=>g.Book.Driving(one.Id)==0),"Fahrersitz");
            long stolen=two.Motor(MotorCommand.Make(MotorAction.TakeWheel,0));
            yield return WireWait(crew,()=>economy.Get(two.Id).LastAction==stolen,"Konkurrierende Übernahme");
            VerifyShift(economy.Driving(two.Id)==-1 && economy.Driving(one.Id)==0,"Gast verdrängt Fahrer");
            two.Motor(MotorCommand.Make(MotorAction.Quarry,1,MotorCommand.Point(270,162)));
            Vector3 position=peers[three.Id].Feet;
            three.Motor(MotorCommand.Make(MotorAction.Skim,2,MotorCommand.Point(119,88)));
            yield return WireWait(crew,()=>crew.All(g=>g.Book.Motor(1).Working && g.Book.Motor(2).Working),"Zwei Gastaufträge");
            VerifyShift(peers[three.Id].Feet==position,"Funkbefehl bewegt die Spielfigur eines Rückkehrers.");
            one.Motor(MotorCommand.Stick(0,93,0,true,false));
            yield return WireWait(crew,()=>economy.Motor(0).Throttle==93,"Gas vom Gast");
            long before=economy.MotorWax;
            for(int i=0;i<28;i++)
            {
                TickWorkshop(100);
                if(i%2==0) { SendState(); yield return null; }
            }
            VerifyShift(economy.MotorWax>before && economy.Motor(0).Raised>0 && economy.Motor(1).Stripe>0 &&
                economy.Motor(2).Stripe>0 && economy.FreightSent>0,"Fahrt und Werkpost");
            one.Motor(MotorCommand.Make(MotorAction.LetGo));
            yield return WireWait(crew,()=>economy.Driving(one.Id)<0 && crew.All(g=>g.World.Revision==field.Revision &&
                g.Book.Encode().SequenceEqual(economy.Encode())),"Gemeinsamer Fuhrpark nach der Fahrt",25);
            // Only the host counts down a warm patch between heat events. The
            // replicated state contains the same cells and the last signalled TTL.
            var snapshot=field.Capture();
            int heated=field.WarmCount,offset=snapshot.Length-8*heated;
            foreach(var g in crew)
            {
                var guest=g.World.Capture();
                VerifyShift(guest.Length==snapshot.Length && g.World.WarmCount==heated &&
                    guest.Take(offset).SequenceEqual(snapshot.Take(offset)),"Abweichende Dichte nach der Fahrt");
                for(int p=offset;p<guest.Length;p+=8)
                {
                    float difference=BitConverter.ToSingle(guest,p+4)-BitConverter.ToSingle(snapshot,p+4);
                    VerifyShift(BitConverter.ToInt32(guest,p)==BitConverter.ToInt32(snapshot,p) &&
                        Mathf.Abs(difference-2.8f)<.001f,"Abweichende Wärmequelle");
                }
            }
            field.AdvanceHeat(19);
            yield return WireWait(crew,()=>crew.All(g=>g.World.Revision==field.Revision),"Abkühlen nach der Fahrt");
            snapshot=field.Capture();
            VerifyShift(crew.All(g=>g.World.Capture().SequenceEqual(snapshot)),"Abweichende Fahrspur nach Abkühlung");
            report.AppendLine("Dichte und "+heated+" Wärmequellen nach 2,8 s Fahrzeit identisch. Nach dem Abkühlen sind alle vier Weltdateien bytegleich.");
            report.AppendLine("Drei Gäste, zwei parallele Aufträge und eine Gastfahrt. Steuerung exklusiv, Fracht, Konten und Gelände identisch. "+economy.MotorWax+" mWU.");
        }

        IEnumerator MotorFilm(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(proofTarget && AudioListener.volume==0,"Stummer Kameratest erforderlich");
            OpenDeveloper(); StartDeveloperTest();
            yield return new WaitUntil(()=>page!=Page.Loading);
            VerifyShift(developerTest && economy.IssueTestFleet(),"Filmrevier");
            surface.Flush();
            OpenGarage(); MotorFrame(false);
            PickMachine(1);
            MotorSend(MotorAction.Deploy,1,MotorCommand.Point(175,45));
            for(int i=0;i<20;i++) TickWorkshop(100);
            RequestWheel();
            VerifyShift(page==Page.Driving,"Filmfahrt");
            int previous=Time.captureFramerate;
            Time.captureFramerate=30;
            galleryCloseup=true;
            try
            {
                yield return LessonShot(dir,"Fuhrpark",(frame,t)=>
                {
                    if(frame%4==0) Send(Act.Motor,MotorCommand.Stick(1,87,frame>47?14:0,false,false));
                    TickWorkshop(frame%3==2?34:33);
                    MotorFrame(true); RefreshDig();
                    orbit=Mathf.Lerp(148,52,Mathf.SmoothStep(0,1,t));
                    tilt=17+15*t; zoom=.91f;
                    if(frame==0) motorCameraHeight=float.NaN;
                });
            }
            finally { galleryCloseup=false; Time.captureFramerate=previous; }
            VerifyShift(economy.Motor(1).Raised>75000,"Kein Ertrag im Fuhrparkfilm");
            report.AppendLine("48 Bilder, Schabfahrt im Walzenbär, "+Weight(economy.MotorWax)+" abgetragen.");
            SetPage(Page.Game); EndSession();
        }
    }
}
