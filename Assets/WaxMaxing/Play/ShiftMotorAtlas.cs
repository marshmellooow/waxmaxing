using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    // The operator stays on foot in the network simulation. Driving is a
    // remote view. Keep the vehicle lease and send neutral input on its map.
    public sealed partial class Shift
    {
        bool vehicleMap=>page==Page.MotorMap;
        bool atWheel=>vehicleMap && watchSlot>=0;
        int planViewer;
        bool viewingFleet=>vehicleMap && !atWheel && showExtraction;
        int mapMachine=>atWheel?watchSlot:viewingFleet?planViewer:garageSlot;
        int mapProposal;
        Vector3? driveWaypoint;
        bool motorHelp;
        int mapProspectKey=-1,mapProspectRevision=-1;
        MotorProspect mapProspect;
        float prospectAt;
        bool SelectableField
        {
            get
            {
                if(!vehicleMap || atWheel || showExtraction || garageJob==MotorJob.Salvage || !economy.MotorPool) return false;
                var m=economy.Motor(garageSlot);
                return economy.Phase>=m.UnlockPhase && m.Pilot==null && m.Job==MotorJob.None;
            }
        }
        bool MotorVisible(int i)=>economy.MotorPool && economy.Phase>=economy.Motor(i).UnlockPhase;
        MotorPlot MapProposal=>economy.Plot(garageJob,mapProposal&511,mapProposal>>9);
        Vector3 MapOrigin
        {
            get
            {
                if(!vehicleMap || !MotorVisible(mapMachine)) return rig.transform.position;
                var m=economy.Motor(mapMachine);
                return SurfacePin(m.X,m.Z);
            }
        }
        Vector3? MapSelection
        {
            get
            {
                if(!vehicleMap) return waypoint;
                if(atWheel) return driveWaypoint;
                if(!SelectableField) return null;
                if(!economy.CanPlan(mapMachine,garageJob)) return SurfacePin((mapProposal&511)*.25f,(mapProposal>>9)*.25f);
                var p=MapProposal;
                return SurfacePin((p.Left+p.Width*.5f)*.25f,(p.Near+p.Depth*.5f)*.25f);
            }
        }
        void NeutralDrive()
        {
            if(watchOnly || watchSlot<0 || economy.Motor(watchSlot).Pilot!=net.LocalPlayerId) return;
            int stop=MotorCommand.Stick(watchSlot,0,0,false,false);
            if(lastStick==stop && Time.unscaledTime<sendStickAt) return;
            Send(Act.Motor,stop);lastStick=stop;sendStickAt=Time.unscaledTime+.25f;
        }
        void ShowVehicleMap()
        {
            if(page!=Page.Driving && page!=Page.Garage || waitingForWheel>=0) return;
            if(page==Page.Driving) { NeutralDrive();sound.DriveMotor(-1,0,0); }
            if(page==Page.Garage && showExtraction)
            {
                planViewer=MotorVisible(garageSlot)?garageSlot:0;
                if(!economy.Plan.Assigned(planViewer))
                    for(int i=0;i<3;i++)
                        if(MotorVisible(i) && economy.Plan.Assigned(i)) { planViewer=i;break; }
            }
            mapProposal=garageTargets[garageSlot];
            mapProspectKey=-1;
            filter=MapLayer.Works;
            chartPresses=false;
            SetPage(Page.MotorMap);
        }
        // Inspect an assignment without changing the garage selection, its
        // pending field or any orders on the shared workshop.
        void InspectPlanMotor(int slot)
        {
            if(!viewingFleet || !MotorVisible(slot)) return;
            planViewer=slot;
            if(!Inset(atlasArea,26).Contains(atlas.Pin(MapOrigin))) mapCentre=MapOrigin;
        }
        void CloseVehicleMap(bool apply=false)
        {
            if(atWheel)
            {
                if(!watchOnly && economy.Motor(watchSlot).Pilot!=net.LocalPlayerId)
                { SetPage(Page.Garage);return; }
                lastStick=-1;sendStickAt=0;orbitIdle=Time.unscaledTime+.4f;
                SetPage(Page.Driving);
                return;
            }
            if(apply && SelectableField)
            {
                garageTargets[garageSlot]=mapProposal;
                garageMessageUntil=0;
            }
            SetPage(Page.Garage);
        }
        void VehicleMapInput()
        {
            if(CancelKey || Tapped("Chart"))
                CloseVehicleMap();
            else if(atWheel && networked) NeutralDrive();
        }
        static int FieldPoint(Vector3 p)=>MotorCommand.Point(Mathf.Clamp((int)(p.x*4),0,399),Mathf.Clamp((int)(p.z*4),0,239));
        void VehicleMapPoint(Vector3 p)
        {
            if(!RevierRelief.OnWax(p)) return;
            if(atWheel) driveWaypoint=p;
            else if(SelectableField)
                mapProposal=FieldPoint(p);
            else return;
            sound.Cue("die");
        }

        void VehicleSide()
        {
            var m=economy.Motor(mapMachine);
            float x=atlasSide.x,y=atlasSide.y;
            bool available=MotorVisible(mapMachine);
            Glyph(x+3,y+10,25,Sign.Motor,FleetPaint[mapMachine]);
            Write(x+37,y+1,192,42,m.Name,planHeadline);
            var shot=motorYard?.Print(mapMachine);
            if(shot) GUI.DrawTexture(new Rect(x+7,y+48,216,122),shot,ScaleMode.ScaleToFit,true);
            Write(x+4,y+179,224,29,available?MachineStatus(m):"Ab Stufe "+m.UnlockPhase,signValue);
            if(available)
            {
                Write(x+5,y+212,220,25,Wu(m.Stored)+" / "+Weight(m.Capacity),signHint);
                TrackLine(new Rect(x+5,y+241,216,8),m.Stored/(float)m.Capacity,FleetPaint[mapMachine]);
            }
            WaxInterface.Rule(new Rect(x,y+265,230,2));
            if(atWheel)
            {
                Write(x+3,y+279,223,31,driveWaypoint.HasValue?"Fahrziel":"Punkt auf Karte wählen",signLabel);
                if(driveWaypoint.HasValue)
                {
                    Write(x+4,y+314,218,26,DistanceInk(Vector3.Distance(MapOrigin,driveWaypoint.Value))+" entfernt",signMint);
                    if(IconKey(new Rect(x,y+369,230,44),Sign.Erase,"Ziel löschen")) driveWaypoint=null;
                }
                else Write(x+3,y+315,223,50,"Deine Markierung erscheint auf der kleinen Karte.",hudDetail);
            }
            else if(showExtraction)
            {
                bool assigned=economy.Plan.Assigned(mapMachine);
                Write(x+3,y+277,224,31,assigned?"Im Abbauplan":"Abbauplan",signLabel);
                Write(x+3,y+312,224,72,!economy.Plan.Active?
                    "Beim Start sucht die Flotte selbst freie Felder.":assigned?
                    "Der Umriss zeigt das Feld. Das nächste sucht die Maschine selbst.":
                    "Diese Maschine arbeitet gerade nicht am Plan.",hudDetail);
                if(MotorVisible(1) && IconKey(new Rect(x,atlasSide.yMax-107,230,46),Sign.Motor,"Nächstes Fahrzeug"))
                    InspectPlanMotor(MotorVisible((planViewer+1)%3)?(planViewer+1)%3:0);
            }
            else if(SelectableField)
            {
                if(economy.CanPlan(mapMachine,garageJob))
                {
                    var plan=MapProposal;
                    int overlap=economy.Overlap(mapMachine,plan);
                    int key=mapProposal | ((int)garageJob<<18) | (m.HardnessFor(garageJob)<<22) | (m.PassesFor(garageJob)<<24);
                    if(mapProspectKey!=key || field.Revision!=mapProspectRevision && Time.unscaledTime>prospectAt)
                    {
                        mapProspect=field.Prospect(plan,garageJob,m);
                        mapProspectKey=key;
                        mapProspectRevision=field.Revision;
                        prospectAt=Time.unscaledTime+1.6f;
                    }
                    Write(x+3,y+278,224,31,JobName(garageJob)+"   "+plan.Width/4+" × "+plan.Depth/4+" m",signLabel);
                    Write(x+3,y+312,224,25,overlap>=0?"Belegt von "+economy.Motor(overlap).Name:Weight(mapProspect.Total)+" erreichbar",signMint);
                    Write(x+3,y+341,224,51,m.ToBedrock(garageJob)?
                        "Mit Tiefenfräse bis zum Grund. Im Fuhrpark starten.":"Wähle die Fläche hier. Starte den Auftrag im Fuhrpark.",hudDetail);
                }
                else
                {
                    Write(x+3,y+278,224,31,"Einsatzort",signLabel);
                    Write(x+3,y+312,224,52,"Wähle einen Punkt auf dem Wachs für die Anlieferung.",hudDetail);
                }
                if(IconKey(new Rect(x,atlasSide.yMax-107,230,46),Sign.Check,"Übernehmen",true))
                { CloseVehicleMap(true);return; }
            }
            else Write(x+3,y+286,224,65,!available?"Nach der Freischaltung kannst du hier einen Einsatzort wählen.":
                m.Working?"Der Auftrag läuft. Im Fuhrpark kannst du ihn ändern.":"Den Einsatzort für die Bergung gibt das Revier vor.",hudDetail);
            if(IconKey(new Rect(x,atlasSide.yMax-51,230,46),Sign.Back,atWheel?"Zur Fahrt":showExtraction?"Zum Abbauplan":"Zum Fuhrpark",atWheel))
                CloseVehicleMap();
        }
    }
}
