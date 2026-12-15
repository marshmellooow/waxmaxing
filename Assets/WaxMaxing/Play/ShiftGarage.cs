using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly Color32[] FleetPaint={
            new Color32(255,182,54,255),new Color32(84,218,191,255),new Color32(190,157,251,255)};
        static readonly string[] MotorClass={"RADSCHABER","KETTENFRÄSE","SCHWEBEMÜHLE"};
        static readonly string[] MotorMark={"01","02","03"};
        static readonly Color32 GarageBase=new Color32(46,27,26,255),GarageLit=new Color32(83,48,35,255);
        MotorProspect estimate;
        WaxField surveySource;
        int surveyedField,surveyedKey=-1;
        float estimateTime;

        void CheckPlanArea(WaxMotor m,MotorPlot p)
        {
            int heat=m.HardnessFor(garageJob);
            int key=garageTargets[m.Slot] | ((int)garageJob<<18) | (heat<<22) | (m.PassesFor(garageJob)<<24);
            if(surveySource==field && surveyedKey==key && (surveyedField==field.Revision || Time.unscaledTime<estimateTime))
                return;
            estimate=field.Prospect(p,garageJob,m);
            surveyedKey=key; surveyedField=field.Revision; surveySource=field;
            estimateTime=Time.unscaledTime+1.6f;
        }
        static string JobName(MotorJob job)
        {
            switch(job)
            {
                case MotorJob.Skim:return "Deckschicht";
                case MotorJob.Quarry:return "Tagebau";
                case MotorJob.Series:return "Serie";
                case MotorJob.Salvage:return "Bergung";
                default:return "Frei";
            }
        }
        static string Weight(long wax)=>(wax/1000L).ToString("N0",WorkshopCulture)+" WU";
        static string SpeedLabel(float wu)=>wu.ToString("0.#",WorkshopCulture)+" WU/s";
        bool PlanOnHold(WaxMotor m)=>economy.Plan.Assigned(m.Slot) && economy.Plan.Status==PlanStatus.Paused;
        string MachineStatus(WaxMotor m)
        {
            if(m.Paused || PlanOnHold(m)) return "Pausiert   ·   "+m.Percent+" %";
            if(m.LiftMs>0) return "Im Anflug";
            if(m.Full) return "Behälter voll";
            if(m.Pilot!=null) return "Ferngesteuert";
            if(m.Working) return JobName(m.Job)+"   ·   "+m.Percent+" %";
            return m.Runs>0?"Auftrag fertig":"Einsatzbereit";
        }
        void PickMachine(int i)
        {
            garageSlot=i; cancelSlot=-1; garageMessageUntil=0;
            if(garageJob==MotorJob.Salvage && i!=2) garageJob=MotorJob.Quarry;
        }

        void DrawGarage()
        {
            SignStyles();
            if(showExtraction) { DrawExtractionPlan(); return; }
            if(fleetHelp) { DrawFleetHelp();return; }
            const float width=974,height=682;
            float x=(canvasW-width)*.5f,y=(canvasH-height)*.5f;
            Fill(new Rect(0,0,canvasW,canvasH),new Color(.106f,.065f,.087f,.58f));
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            Write(x+31,y+16,195,54,"Fuhrpark",heading);
            Write(x+221,y+20,182,21,developerTest?"TESTSCHICHT   /   F8":"FORSCHUNG   "+economy.Phase+" / 5",caption);
            Write(x+221,y+42,182,22,economy.MotorPool?Weight(economy.MotorWax)+" abgebaut":"Gemeinsame Flotte",small);
            if(IconKey(new Rect(x+402,y+21,167,43),Sign.Help,"Automatik"))
            { fleetHelp=true; return; }
            if(economy.MotorPool)
            {
                int grade=economy.FleetGrade;
                bool basic=economy.Phase==1;
                Write(x+590,y+19,173,23,basic?"GRUNDANTRIEB":grade==2?"AUSBAU   /   MAX":"AUSBAU   /   "+(grade+1)+" VON 2",caption);
                Write(x+590,y+41,181,23,basic?"38 WU/s ab Stufe 2":grade==2?"+30 % Leistung":(grade==0?"6.000":"24.000")+" WU   ·   +15 %",small);
            }
            if(Button(x+789,y+21,156,43,gamepad.Active?"Zurück   ·   B":"Zurück   ·   Esc"))
            { SetPage(Page.Game); return; }
            WaxInterface.Rule(new Rect(x+30,y+74,914,2));
            for(int i=0;i<3;i++) GarageCard(x+30+308*i,y+88,i);
            var m=economy.Motor(garageSlot);
            if(garageSlot!=2 && garageJob==MotorJob.Salvage) garageJob=MotorJob.Quarry;
            var target=garageTargets[garageSlot];
            var preview=economy.Plot(garageJob,target&511,target>>9);
            int overlap=economy.Overlap(garageSlot,preview);
            bool selectable=economy.MotorPool && economy.Phase>=m.UnlockPhase && m.Pilot==null && m.Job==MotorJob.None;
            var map=new Rect(x+32,y+239,502,301);
            bool survey=selectable && economy.CanPlan(m.Slot,garageJob);
            if(survey) CheckPlanArea(m,preview);
            if(IconKey(new Rect(x+31,y+199,152,34),Sign.Map,"Revierkarte")) { ShowVehicleMap();return; }
            if(selectable && economy.Phase==1)
            {
                if(Button(x+350,y+199,185,34,"Honigader suchen")) { LocateHoney(m); return; }
            }
            else if(survey && garageJob!=MotorJob.Salvage)
            {
                if(Button(x+350,y+199,185,34,"Feld empfehlen")) { SuggestPlot(m); return; }
            }
            else Write(x+345,y+204,186,26,survey?"Bergung am Startplatz":selectable?"Ziel wählen":"100 × 60 m   ·   live",rightValue);
            if(IconKey(new Rect(x+188,y+199,82,34),Sign.Layers,"2,5D",!garage3D)) garage3D=false;
            if(IconKey(new Rect(x+275,y+199,70,34),Sign.Cube,"3D",garage3D)) garage3D=true;
            if(GarageMap(map,m,preview,selectable,overlap)) return;
            Write(x+34,y+545,494,26,MapFooter(m,preview,overlap),small);
            float column=x+558;
            if(economy.Phase<m.UnlockPhase || !economy.MotorPool)
                GarageIntro(column,y+203,m);
            else if(m.Job!=MotorJob.None || m.Pilot!=null)
                GarageWorking(column,y+203,m);
            else GarageReady(column,y+203,m,overlap);
            if(page!=Page.Garage) return;
            WaxInterface.Rule(new Rect(x+30,y+578,914,2));
            FreightStrip(x+30,y+589);
            string hint=Time.unscaledTime<garageMessageUntil?garageMessage:
                Time.unscaledTime<noticeUntil && !string.IsNullOrEmpty(notice)?notice:
                !economy.MotorPool?"Die Flotte gehört dem ganzen Revier. Bereits erreichte Forschungsstufen zählen sofort.":
                !economy.FreightOn?"Abholung aus. Volle Maschinen bleiben stehen.":
                WaitingForCore?"Bergung wartet auf den Hochtemperaturkern. Siehe Plan.":
                economy.Plan.Active?"Abbauplan   ·   "+PlanLabel(economy.Plan.Status)+"   ·   "+GoalName(economy.Plan.Goal)+"   /   "+Weight(economy.Plan.Output)+" gefördert":
                economy.HasPilot?"Ein Auftrag räumt ein Feld. Der Abbauplan sucht selbst neue Felder.":
                "Autopilot ab Stufe 2 mit 600 WU aus Fahrzeugen oder ab Stufe 3 ohne Mindestmenge.";
            bool plans=economy.Phase>=3 && economy.MotorPool;
            bool automate=economy.MotorPool && economy.HasPilot;
            float space=automate?(plans?548:734):910;
            Write(x+32,y+635,space,34,hint,small);
            if(automate && Button(x+(plans?592:776),y+633,plans?176:166,31,
                economy.Plan.Active?"Plan ansehen":"Abbauplan",economy.Plan.Active))
            { ShowExtraction(); return; }
            if(plans && Button(x+776,y+633,166,31,gamepad.Active?"Kaufplan":"Kaufplan  ·  "+ActionHint("Skills")))
                GaragePlan();
        }

        void GaragePlan()
        {
            if(!PlanAvailable) return;
            var active=economy.PurchasePlan(net.LocalPlayerId);
            OpenSkillTree(Page.Garage);
            if(active!=UpgradeId.None)
            {
                ShowPlan(active); OpenPurchasePlan(active);
            }
            else if(economy.Has(net.LocalPlayerId,skillSelected) || skillSelected==UpgradeId.None)
                foreach(var item in ShopCatalog.All)
                    if(economy.PlanSteps(net.LocalPlayerId,item.Id).Count>0) { ShowPlan(item.Id); break; }
        }

        void GarageCard(float x,float y,int slot)
        {
            var m=economy.Motor(slot);
            bool enabled=economy.Phase>=m.UnlockPhase, selected=slot==garageSlot;
            var r=new Rect(x,y,298,106);
            bool hover=r.Contains(PadPointer.Position);
            if(PadPointer.Button(r)) PickMachine(slot);
            Color tint=FleetPaint[slot];
            CastFace(r,selected?tint:hover?Muted:new Color32(117,76,55,255),13);
            CastFace(new Rect(x+2,y+2,294,102),selected?Color.Lerp(GarageBase,tint,.125f):hover?GarageLit:GarageBase,11);
            CastFace(new Rect(x+123,y+18,3,68),selected?tint:new Color32(112,69,46,255),1);
            Texture photo=motorYard?.Print(slot);
            if(photo && Event.current.type==EventType.Repaint)
            {
                var old=GUI.color;
                if(!enabled) GUI.color=old*new Color(.86f,.86f,.86f,.55f);
                GUI.DrawTexture(new Rect(x+3,y+11,120,85),photo,ScaleMode.ScaleToFit,true);
                GUI.color=old;
            }
            Write(x+139,y+12,154,21,MotorMark[slot]+"   "+MotorClass[slot],caption);
            Write(x+139,y+34,154,31,m.Name,hudTitle);
            Write(x+139,y+64,154,26,!enabled?"Ab Stufe "+m.UnlockPhase:
                economy.MotorPool?MachineStatus(m):"Verfügbar",small);
            if(m.Job!=MotorJob.None) CastFace(new Rect(x+139,y+90,139*m.Percent/100f,4),tint,2);
        }
        // The large map, job picker and driving inset share the same height mesh,
        // projection and render target. Only one of the three runs in a frame.
        bool compactRelief,garage3D;
        float garageBlend;
        readonly MapPin[] garagePins=new MapPin[6];
        int garagePinCount;

        void GaragePin(Vector2 point,Sign icon,Color32 paint,int size,int slot=-1)
        {
            garagePins[garagePinCount++]=new MapPin {
                Dot=point,Point=point,Icon=icon,Paint=paint,Size=size,Slot=slot,Visible=true
            };
        }

        void VehicleOverviewFrame()
        {
            bool driving=page==Page.Driving;
            if(!GoldEnabled || !driving && (page!=Page.Garage || showExtraction || fleetHelp))
            {
                if(compactRelief) relief?.Release();
                compactRelief=false;
                return;
            }
            float scale=Mathf.Min(Screen.width/1000f,Screen.height/720f);
            float w=Screen.width/scale,h=Screen.height/scale;
            atlasArea=driving?new Rect(w-235,RightHudTop+9,206,123.6f):
                new Rect((w-974)*.5f+32,(h-682)*.5f+239,502,301);
            float goal=garage3D?1:0;
            if(!driving)
                garageBlend=StillWax?goal:Mathf.MoveTowards(garageBlend,goal,Time.unscaledDeltaTime*3.5f);
            float tilt=driving?0:Mathf.SmoothStep(0,1,garageBlend);
            atlas=new RevierView(atlasArea,RevierView.Home,Mathf.Lerp(67,35,tilt),-23*tilt,
                driving?1.49f:Mathf.Lerp(1.13f,1.08f,tilt));
            PrepareChart();
            if(relief==null) relief=new RevierRelief(ChartWidth,ChartHeight);
            relief.Draw(atlas,elevations,chartRevision,Vector4.zero);
            compactRelief=true;
        }

        bool OverviewReady(Rect area)=>compactRelief && relief!=null && relief.Picture && area==atlasArea;

        Vector2 FleetPin(float x,float z)=>atlas.Pin(SurfacePin(x,z));

        static Vector2 KeepPin(Vector2 pos,Rect area,float radius)
        {
            return new Vector2(Mathf.Clamp(pos.x,area.x+radius,area.xMax-radius),
                Mathf.Clamp(pos.y,area.y+radius,area.yMax-radius));
        }

        bool GarageMap(Rect r,WaxMotor selected,MotorPlot plan,bool canSelect,int overlap)
        {
            if(!OverviewReady(r)) return false;
            bool salvage=garageJob==MotorJob.Salvage;
            if(canSelect && !salvage && PadPointer.Button(r))
            {
                if(relief.Pick(atlas,PadPointer.Position,out var hit) && RevierRelief.OnWax(hit))
                {
                    garageTargets[garageSlot]=FieldPoint(hit);
                    garageMessageUntil=0;
                    sound.KeySound(true);
                    return true;
                }
                MotorNotice("Wähle ein Ziel auf dem Wachs.");
            }
            if(Event.current.type!=EventType.Repaint) return false;
            MapPaper(r,true);
            garagePinCount=0;
            for(int i=0;i<3;i++)
                if(MotorVisible(i)) DrawWorkingArea(economy.Motor(i),FleetPaint[i]);
            if(canSelect)
            {
                var color=overlap<0?Mint:MapRed;
                int point=garageTargets[garageSlot];
                var target=FleetPin((point&511)*.25f,(point>>9)*.25f);
                if(economy.CanPlan(garageSlot,garageJob))
                {
                    DrawArea(plan,color,garageJob==MotorJob.Series);
                    target=FleetPin((plan.Left+plan.Width*.5f)*.25f,(plan.Near+plan.Depth*.5f)*.25f);
                }
                GaragePin(target,overlap<0?Sign.Locate:Sign.Warning,color,23);
            }
            GaragePin(atlas.Pin(rig.transform.position),Sign.Pointer,SeaGlass,22);
            if(economy.Phase>=3 && finalSurvey!=null && !salvage)
            {
                var signal=SignalTarget();
                GaragePin(FleetPin(signal.X,signal.Z),finalSurvey.Revealed?Sign.Rocket:Sign.Locate,HotWax,23);
            }
            foreach(var pad in economy.Pads)
                if(pad.Placed) MapSymbol(FleetPin(pad.Xcm*.01f,pad.Zcm*.01f),Paper,4,true);
            for(int i=0;i<3;i++)
            {
                if(!MotorVisible(i)) continue;
                var m=economy.Motor(i);
                GaragePin(FleetPin(m.X,m.Z),Sign.Motor,FleetPaint[i],i==selected.Slot?26:23,i);
            }
            var hub=new Vector2(r.x+22,r.y+23);
            // Keep the field centre fixed. Offset crowded number tags, drawing
            // their leader lines first so the target always stays legible.
            SeparatePinFaces(garagePins,garagePinCount,Inset(r,2),Square(hub,33),default);
            for(int i=0;i<garagePinCount;i++)
            {
                var p=garagePins[i];
                if((p.Point-p.Dot).sqrMagnitude>9) MapLine(p.Dot,p.Point,p.Paint);
            }
            for(int i=0;i<garagePinCount;i++)
            {
                var p=garagePins[i];
                var pos=p.Point;
                if(p.Icon==Sign.Pointer)
                {
                    var heading=rig.transform.forward;
                    DrawMapArrow(pos,Mathf.Atan2(Vector3.Dot(heading,atlas.Right),Vector3.Dot(heading,atlas.Up))*Mathf.Rad2Deg,20);
                }
                else if(p.Icon==Sign.Motor)
                {
                    CastFace(Square(pos,p.Size),p.Paint,12);
                    CastFace(Square(pos,19),PlateBlue,10);
                    Write(pos.x-10,pos.y-11,20,22,(p.Slot+1).ToString(),quiet);
                }
                else
                {
                    CastFace(Square(pos,p.Size),PlateBlue,12);
                    Glyph(Square(pos,18),p.Icon,p.Paint);
                }
            }
            CastFace(Square(hub,32),PlateBlue,16);
            var old=GUI.matrix;
            WaxInterface.RotateAbout(hub,Mathf.Atan2(atlas.Right.z,atlas.Up.z)*Mathf.Rad2Deg);
            Glyph(Square(hub,22),Sign.North,Gold);
            GUI.matrix=old;
            return false;
        }
        string MapFooter(WaxMotor m,MotorPlot p,int overlap)
        {
            if(m.Job!=MotorJob.None) return m.Name+"   /   "+m.Area.Width/4+" × "+m.Area.Depth/4+" m   ·   "+m.Percent+" % der Strecke";
            if(!economy.MotorPool) return "Nach der Aktivierung kannst du Einsatzorte wählen.";
            if(economy.Phase<m.UnlockPhase || m.Pilot!=null) return "Pfeil   ·   Du                 Nummern   ·   Fahrzeuge";
            if(economy.CanPlan(m.Slot,garageJob))
            {
                // The ship has a fixed position in this world. Only regular jobs can move.
                if(garageJob==MotorJob.Salvage)
                {
                    if(overlap>=0) return "Startplatz belegt. Auftrag abwarten oder abbrechen.";
                    if(estimate.Total<=0) return "Startplatz frei. Öffne das Hauptziel für den nächsten Schritt.";
                }
                if(overlap>=0) return "Schon belegt durch "+economy.Motor(overlap).Name+". Bitte ein freies Feld markieren.";
                if(estimate.Total<=0) return "Hier ist nichts mehr erreichbar. Wähle eine andere Fläche.";
                int seconds=estimate.Seconds(m,garageJob,economy.MotorPower(m.Slot));
                string minerals=garageJob==MotorJob.Skim?Weight(estimate.Honey)+" Honig":Weight(estimate.Sage)+" Salbei";
                return Weight(estimate.Total)+" verfügbar    ·    "+minerals+"    ·    ca. "+Mathf.CeilToInt(seconds/60f)+" min solo";
            }
            int pt=garageTargets[garageSlot];
            var loc="Ziel   "+((pt&511)*.25f).ToString("0.#",WorkshopCulture)+" / "+((pt>>9)*.25f).ToString("0.#",WorkshopCulture)+" m";
            return loc+"     ·     Pfeil   Standort     ·     Grün   Auftrag";
        }

        void GarageIntro(float x,float y,WaxMotor m)
        {
            bool open=economy.Phase>=m.UnlockPhase;
            Write(x,y,385,29,open?"Flotte in Betrieb nehmen":"Ab Forschungsstufe "+m.UnlockPhase,hudTitle);
            Write(x,y+31,385,53,m.Slot==0?"Über die Dünen fahren, Wachs schaben und mit der Fräse im Stand in die Tiefe arbeiten.":
                m.Slot==1?"Die breite Schnecke gräbt bis ins Salbeiwachs. Zwei Flächen können gleichzeitig laufen.":
                "Die schwerste Maschine fliegt über Spalten und legt mit dem Hochtemperaturkern den Startplatz frei.",hudDetail);
            WaxInterface.Well(new Rect(x,y+97,385,102));
            Write(x+15,y+104,353,26,"Stufe 1   ·   Selbst fahren und schaben",signValue);
            Write(x+15,y+134,353,26,"Stufe 2   ·   Autopilot mit 600 Fahrzeug-WU",signValue);
            Write(x+15,y+164,353,26,"Stufe 3   ·   Autopilot auch ohne Fahrten",signValue);
            if(open)
            {
                Write(x,y+208,385,74,"Die Werkpost holt Wachs aus allen Pads und Fahrzeugen. Eine zusätzliche Schmelzlinie verarbeitet die Fracht. Der Fuhrpark kostet keine Münzen.",hudDetail);
                if(Button(x,y+294,385,55,"Fuhrpark aktivieren",true)) MotorSend(MotorAction.Commission);
            }
            else
            {
                var next=economy.Study();
                Write(x,y+211,385,29,"Nächster Schritt   ·   Stufe "+next.Stage,hudTitle);
                Write(x,y+244,385,34,ResearchRemainder(next),hudDetail);
                if(IconKey(new Rect(x,y+294,385,55),Sign.Layers,"Forschung und Fundorte",true))
                    OpenResearchGuide(null,m.UnlockPhase);
            }
        }
        void GarageSpec(float x,float y,WaxMotor m)
        {
            Write(x,y,385,29,m.Name+"   /   "+(m.Swath*.25f).ToString("0.#",WorkshopCulture)+" m breit",hudTitle);
            string spec=SpeedLabel(economy.MotorPower(m.Slot)*.001f)+" Nennleistung   ·   "+Weight(m.Capacity)+" Behälter";
            if(m.BestStreak>0) spec=SpeedLabel(economy.MotorPower(m.Slot)*.001f)+"   ·   "+Weight(m.Capacity)+"   ·   Goldspur-Rekord "+m.BestStreak;
            Write(x,y+30,385,24,spec,small);
        }

        void GarageReady(float x,float y,WaxMotor m,int overlap)
        {
            GarageSpec(x,y,m);
            bool waiting=waitingForWheel>=0;
            GUI.enabled=!waiting;
            if(MenuButton(x,y+62,200,45,waiting?"Übernahme …":"Selbst fahren","play",true)) { RequestWheel(); GUI.enabled=true; return; }
            GUI.enabled=!waiting && garageJob!=MotorJob.Salvage;
            if(Button(x+209,y+62,176,45,"Am Ziel absetzen"))
                MotorSend(MotorAction.Deploy,m.Slot,garageTargets[m.Slot]);
            GUI.enabled=true;
            WaxInterface.Rule(new Rect(x,y+121,385,2));
            if(economy.Phase==1)
            {
                var study=economy.Study();
                Write(x,y+130,385,27,"Autopilot ab Stufe 2",hudTitle);
                PilotMeter(x,y+163,"Gesamter Abbau",study.Gathered,study.Goal);
                PilotMeter(x,y+205,"Davon Honigwachs",study.Tested,study.Required);
                PilotMeter(x,y+247,"Mit Fahrzeugen",economy.MotorWax,Economy.PilotWu);
                Write(x,y+291,385,58,"„Honigader suchen“ und „Am Ziel absetzen“ wählen. Selbst fahren und mit der Fräse abbauen.",hudDetail);
                return;
            }
            if(!economy.HasPilot)
            {
                Write(x,y+137,385,26,"Autopilot   ·   Noch "+economy.PilotRemainingWu+" WU abbauen",hudTitle);
                Write(x,y+168,385,53,"Baue mit dem Honigdachs Wachs ab. Ab Stufe 3 ist der Autopilot auch ohne eigene Fahrten frei.",hudDetail);
                PilotMeter(x,y+230,"Mit Fahrzeugen",economy.MotorWax,Economy.PilotWu);
                Write(x,y+283,385,63,"Das Schild schabt beim Fahren. Halte "+ActionHint("Work")+" für tiefe Schnitte im Stand.",hudDetail);
                return;
            }
            Write(x,y+132,207,26,"Autopilot bereit",hudTitle);
            Write(x+203,y+132,180,25,garageJob==MotorJob.Salvage?"Startplatz":"Fläche markieren",rightValue);
            for(int i=0;i<4;i++)
            {
                var job=(MotorJob)(i+1);
                bool unlocked=economy.CanPlan(m.Slot,job);
                GUI.enabled=unlocked && !waiting;
                string tag=unlocked?JobName(job):i==2?"Serie ab Stufe 4":m.Slot==2?"Kern benötigt":"Nur Tiefenkrabbe";
                if(Button(x+196*(i%2),y+165+42*(i/2),189,38,tag,garageJob==job))
                { garageJob=job; garageMessageUntil=0; GUI.enabled=true; return; }
            }
            GUI.enabled=true;
            string description=garageJob==MotorJob.Skim?"18 × 10 m   ·   Die oberen 2 m abtragen.":
                m.ToBedrock(garageJob)?(garageJob==MotorJob.Series?"3 Felder":"18 × 10 m")+"   ·   Tiefenfräse bis zum Grund.":
                garageJob==MotorJob.Quarry?"18 × 10 m   ·   Bis 10 m tief zum Salbeiwachs.":
                garageJob==MotorJob.Series?"54 × 10 m   ·   Drei Tagebaue nacheinander.":"Startplatz räumen. Abheben entscheidest du.";
            Write(x,y+247,385,40,description,hudDetail);
            if(overlap>=0 && garageJob==MotorJob.Salvage)
            {
                if(Button(x,y+297,385,49,economy.Motor(overlap).Name+"   ·   Auftrag ansehen",true))
                    PickMachine(overlap);
            }
            else if((overlap>=0 || estimate.Total<=0) && garageJob!=MotorJob.Salvage)
            {
                if(Button(x,y+297,385,49,"Freie Fläche suchen",true)) SuggestPlot(m);
            }
            else
            {
                GUI.enabled=!waiting && overlap<0 && estimate.Total>0 && economy.CanPlan(m.Slot,garageJob);
                if(Button(x,y+297,385,49,estimate.Total<=0?"Bereich frei":JobName(garageJob)+" starten",true))
                    MotorSend((MotorAction)((int)MotorAction.Skim+(int)garageJob-1),m.Slot,garageJob==MotorJob.Salvage?0:garageTargets[m.Slot]);
                GUI.enabled=true;
            }
        }
        void LocateHoney(WaxMotor m)
        {
            var feet=new WaxPoint(m.X,field.MotorGround(m.X,m.Z),m.Z);
            if(!WaxProspector.Recommend(field,feet,1,out var bore))
            { MotorNotice("In dieser Düne ist kein Honigwachs mehr erreichbar."); return; }
            garageTargets[m.Slot]=MotorCommand.Point(bore.X,bore.Z);
            MotorNotice("Honigwachs in "+bore.Overburden.ToString("0.#",WorkshopCulture)+" m Tiefe markiert. Setze den Honigdachs am Ziel ab.");
        }

        void SuggestPlot(WaxMotor m)
        {
            var study=economy.Study();
            bool needSage=!study.Done && study.Sample==2 && study.Tested<study.Required*Economy.Wu;
            int pick=field.Recommend(economy,m,garageJob,needSage);
            if(pick<0) { MotorNotice("Kein freier Platz. Versuche ein kleineres Feld."); return; }
            garageTargets[m.Slot]=pick;
            MotorNotice(needSage && garageJob!=MotorJob.Skim?"Feld mit viel Salbeiwachs markiert. Starte den Auftrag oder verschiebe das Ziel.":
                "Ertragreiches Feld markiert. Starte den Auftrag oder verschiebe das Ziel.");
        }

        void GarageWorking(float x,float y,WaxMotor m)
        {
            bool managed=economy.Plan.Assigned(m.Slot);
            Write(x,y,385,29,(m.Job==MotorJob.None?"":managed?"Abbauplan   ·   ":"Autopilot   ·   ")+MachineStatus(m),hudTitle);
            Write(x,y+34,385,24,SpeedLabel(motorRate[m.Slot])+"   ·   "+Weight(m.Raised)+" insgesamt",small);
            if(m.Job!=MotorJob.None)
            {
                Meter(new Rect(x,y+65,384,13),m.Percent*.01f);
                string part=managed?"Abbauplan   ·   ":m.Job==MotorJob.Series?"Feld "+(m.PlotIndex+1)+" von 3    ·    ":"";
                Write(x,y+83,385,25,part+"Schicht "+(m.Bench+1)+" von "+m.Passes+"    ·    "+JobName(m.Job),small);
            }
            else Write(x,y+69,385,32,"Ein Teammitglied steuert gerade.",small);
            WaxInterface.Well(new Rect(x,y+116,385,73));
            Write(x+13,y+123,157,24,"BEHÄLTER",caption);
            Write(x+176,y+123,194,24,Wu(m.Stored)+" / "+Weight(m.Capacity),rightValue);
            Meter(new Rect(x+13,y+154,358,15),m.Stored/(float)m.Capacity);
            if(m.Job!=MotorJob.None)
            {
                GUI.enabled=m.Stored>0 && economy.BufferCapacity>economy.Queued;
                if(Button(x,y+199,185,39,"Jetzt entladen")) MotorSend(MotorAction.Unload,m.Slot);
                GUI.enabled=true;
                if(managed && (!owner || PlanOnHold(m)))
                {
                    if(Button(x+194,y+199,191,39,"Plan ansehen")) { ShowExtraction(); return; }
                }
                else if(Button(x+194,y+199,191,39,m.Paused?"Fortsetzen":"Pausieren")) MotorSend(MotorAction.Pause,m.Slot);
                GUI.enabled=!managed || owner;
                if(Button(x,y+245,385,40,cancelSlot==m.Slot && Time.unscaledTime<cancelUntil?"Wirklich abbrechen? Erneut drücken":
                    managed && economy.Plan.WithSalvage && m.Slot==2?"Gesamten Abbauplan stoppen":
                    managed?"Maschine aus Plan nehmen":"Auftrag abbrechen"))
                {
                    if(cancelSlot==m.Slot && Time.unscaledTime<cancelUntil)
                    { cancelSlot=-1; MotorSend(MotorAction.Cancel,m.Slot); }
                    else { cancelSlot=m.Slot; cancelUntil=Time.unscaledTime+3; }
                    return;
                }
                GUI.enabled=true;
            }
            else Write(x,y+203,385,75,"Du kannst die Fahrt aus der Nähe verfolgen. Die Steuerung bleibt bei der Person am Lenkrad.",hudDetail);
            if(Button(x,y+293,385,52,"Mitfahren",true)) WatchMotor(m.Slot,true);
        }

        void FreightStrip(float x,float y)
        {
            if(!economy.MotorPool)
            {
                Write(x,y+1,901,45,economy.FleetAvailable?"Im Honigdachs kannst du jetzt losfahren.":"Die erste Maschine kommt bei 900 WU auf Forschungsstufe 1.",text);
                return;
            }
            GUI.enabled=owner;
            if(Button(x,y,218,43,"Werkpost   ·   "+(economy.FreightOn?"Ein":"Aus")))
                MotorSend(MotorAction.Freight,0,economy.FreightOn?0:1);
            bool mine=economy.AutoSatchel(net.LocalPlayerId);
            GUI.enabled=economy.Phase>=3;
            if(Button(x+228,y,244,43,economy.Phase<3?"Tasche ab Stufe 3":"Meine Tasche   ·   "+(mine?"ab 75 %":"Manuell")))
                MotorSend(MotorAction.Satchel,0,mine?0:1);
            GUI.enabled=true;
            Write(x+497,y,402,22,"OFEN   /   "+SpeedLabel(economy.FurnaceRate*.001f),caption);
            Write(x+683,y,229,22,Weight(economy.Queued)+" / "+Weight(economy.BufferCapacity),rightValue);
            Meter(new Rect(x+497,y+27,412,12),economy.Queued/(float)economy.BufferCapacity);
        }
    }
}
