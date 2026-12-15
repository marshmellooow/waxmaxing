using System;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        enum MapLayer { Overview, Finds, Groves, Pastilles, Works }
        static readonly string[] FilterNames={"Überblick","Funde","Blüten","Pastillen","Betrieb"};
        static readonly Sign[] FilterSigns={Sign.Map,Sign.Chest,Sign.Bloom,Sign.Pastille,Sign.Motor};
        static readonly Color32[] MapInks={new Color32(255,194,88,255),new Color32(131,244,223,255),
            new Color32(255,219,92,255),new Color32(205,167,255,255),new Color32(145,208,255,255)};
        RevierRelief relief;
        RevierView atlas;
        MapLayer filter;
        bool atlasShowing,atlas3D,atlasDragged,focusNewRoute;
        float mapPitch,mapYaw,mapZoom;
        const float MapTurnTime=.34f;
        bool mapTurning;
        float turnAt,turnPitch,turnYaw;
        int grabButton=-1;
        Vector3 mapCentre;
        Vector2 grabStart,grabLast;
        Rect atlasBox,atlasArea,atlasSide;
        bool AtlasOpen=>GoldEnabled && (vehicleMap || page==Page.Orders && leaf==BookPart.Map);
        Rect NorthKey=>new Rect(atlasArea.x+9,atlasArea.y+8,58,66);
        Rect FocusGoal=>new Rect(atlasSide.x,atlasSide.yMax-45,49,43);
        Rect FilterTab(int i)=>new Rect(atlasSide.x,atlasSide.y+46+i*49,230,43);
        Rect ModeTab(bool orbit)=>new Rect(Mathf.Max(atlasArea.center.x,atlasBox.x+408)+(orbit?5:-111),atlasBox.y+23,106,43);
        Rect MapControl(int i)=>new Rect(atlasArea.xMax-4*47+47*i,atlasArea.yMax+12,42,40);
        static Rect Inset(Rect r,float border)=>new Rect(r.x+border,r.y+border,r.width-2*border,r.height-2*border);

        void FreeMap()
        {
            relief?.Dispose();
            relief=null;atlasShowing=mapTurning=compactRelief=false;
            Array.Clear(pins,0,pins.Length);pinCount=0;
            ClearDestination();
        }
        void LeaveMap()
        {
            focusNewRoute=false;
            if(!atlasShowing) return;
            relief?.Release();
            if(mapTurning) SettleMap();
            atlasShowing=atlas3D=atlasDragged=chartPresses=plotting=false;
            grabButton=-1;filter=MapLayer.Overview;
        }
        void DefaultView()
        {
            mapCentre=RevierView.Home;mapZoom=1;
            SettleMap();
        }
        void SettleMap()
        {
            mapPitch=atlas3D?35:67;mapYaw=atlas3D?-23:0;
            mapTurning=false;
        }
        void TurnMap(bool orbit)
        {
            if(orbit==atlas3D) return;
            atlas3D=orbit;
            grabButton=-1;
            turnPitch=mapPitch;turnYaw=mapYaw;
            turnAt=Time.unscaledTime;
            mapTurning=!StillWax && !plotting;
            if(!mapTurning) SettleMap();
        }
        void UpdateTurn()
        {
            // Every intermediate view uses the same transform for the image,
            // pins and picking. Hold it still for the duration of a click.
            if(!mapTurning || grabButton>=0) return;
            float t=(Time.unscaledTime-turnAt)/MapTurnTime;
            if(t>=1 || StillWax) {SettleMap();return;}
            float eased=Mathf.SmoothStep(0,1,t);
            mapPitch=Mathf.Lerp(turnPitch,atlas3D?35:67,eased);
            mapYaw=Mathf.LerpAngle(turnYaw,atlas3D?-23:0,eased);
        }
        void AtlasFrame()
        {
            if(Application.isBatchMode || !rig || Screen.width<1 || Screen.height<1)
            { LeaveMap();return; }
            if(!AtlasOpen)
            {
                LeaveMap();
                VehicleOverviewFrame();
                return;
            }
            compactRelief=false;
            if(!atlasShowing)
            {
                atlasShowing=true; atlas3D=false;
                DefaultView();
                if(vehicleMap || chartPresses && economy.PadLimit>0) filter=MapLayer.Works;
                else if(markedLocker!=null) filter=MapLayer.Finds;
                else if(destinationSign==Sign.Pastille && waypoint.HasValue) filter=MapLayer.Pastilles;
                else if(destinationSign==Sign.Bloom && waypoint.HasValue) filter=MapLayer.Groves;
            }
            float scale=Mathf.Min(Screen.width/1000f,Screen.height/720f);
            float w=Screen.width/scale,h=Screen.height/scale;
            float bw=Mathf.Min(w-28,1440),bh=Mathf.Min(h-28,842);
            atlasBox=new Rect((w-bw)*.5f,(h-bh)*.5f,bw,bh);
            atlasArea=new Rect(atlasBox.x+23,atlasBox.y+87,bw-298,bh-163);
            atlasSide=new Rect(atlasArea.xMax+21,atlasArea.y,230,atlasArea.height);
            PrepareChart();
            if(relief==null) relief=new RevierRelief(ChartWidth,ChartHeight);
            UpdateTurn();
            if(focusNewRoute)
            {
                if(waypoint.HasValue) FrameRoute(rig.transform.position,waypoint.Value);
                focusNewRoute=false;
            }
            atlas=new RevierView(atlasArea,mapCentre,mapPitch,mapYaw,mapZoom);
            // A moving remote vehicle already has a heading arrow. Keep its map
            // cached while it travels, without repainting a cone on every tick.
            Vector4 observer=default;
            if(!vehicleMap)
            {
                var feet=rig.transform.position;
                var forward=rig.transform.forward;
                observer=new Vector4(feet.x,feet.z,forward.x,forward.z);
            }
            relief.Draw(atlas,elevations,chartRevision,observer);
            CollectPins();
        }

        void FocusChart(Vector3 place)
        {
            mapCentre=place;
            mapZoom=Mathf.Max(2.15f,mapZoom);
        }
        void FrameRoute(Vector3 start,Vector3 goal)
        {
            // Fit both ends in the actual screen projection. Keep the route
            // away from the compass and scale, even on a narrow display.
            var home=new RevierView(atlasArea,RevierView.Home,mapPitch,mapYaw,1);
            Vector2 size=home.Pin(goal)-home.Pin(start);
            size=new Vector2(Mathf.Abs(size.x),Mathf.Abs(size.y));
            Vector2 space=atlasArea.size-new Vector2(188,166);
            float fit=Mathf.Min(space.x/Mathf.Max(1,size.x),space.y/Mathf.Max(1,size.y));
            mapZoom=Mathf.Clamp(fit,1,2.25f);
            mapCentre=(start+goal)*.5f;
            // Bias spare space toward the valley rather than empty sky at its edge.
            var offset=atlasArea.center-home.Pin(mapCentre);
            Vector2 shift=Vector2.Max(Vector2.zero,(space/mapZoom-size)*.25f);
            mapCentre+=home.Offset(Vector2.Min(shift,Vector2.Max(-shift,offset)));
        }
        void ZoomChart(float factor,Vector2 pixel)
        {
            float next=Mathf.Clamp(mapZoom*factor,1,6);
            if(next==mapZoom) return;
            if(next<=1.001f) mapCentre=RevierView.Home;
            else if(pixel!=atlasArea.center)
            {
                if(!relief.Pick(atlas,pixel,out var p)) p=atlas.AtLevel(pixel,0);
                mapCentre=BoundMapCentre(Vector3.LerpUnclamped(mapCentre,p,1-mapZoom/next));
            }
            mapZoom=next;
        }
        static Vector3 BoundMapCentre(Vector3 p)=>new Vector3(Mathf.Clamp(p.x,-3,103),
            Mathf.Clamp(p.y,-16,4),Mathf.Clamp(p.z,-8,62));
        void MapInput()
        {
            Event ev=PadPointer.Current;
            var at=ev.mousePosition;
            bool over=atlasArea.Contains(at);
            if(ev.type==EventType.ScrollWheel && over)
            {
                ZoomChart(Mathf.Pow(1.11f,-ev.delta.y),at);ev.Use();return;
            }
            if(plotting && ev.button!=2) { PlotPress(atlasArea,ev);return; }
            if(ev.type==EventType.MouseDown && over && ev.button>=0 && ev.button<=2)
            {
                grabButton=ev.button; grabLast=grabStart=at; atlasDragged=false;
                ev.Use();return;
            }
            if(grabButton<0 || ev.button!=grabButton) return;
            if(ev.type==EventType.MouseDrag)
            {
                atlasDragged|=(at-grabStart).sqrMagnitude>16;
                if(atlasDragged)
                {
                    Vector2 drag=at-grabLast;
                    if(atlas3D && grabButton==0)
                    {
                        mapTurning=false;
                        mapYaw=Mathf.DeltaAngle(0,mapYaw-drag.x*.39f);
                        mapPitch=Mathf.Clamp(mapPitch+drag.y*.3f,19,80);
                    }
                    else mapCentre=BoundMapCentre(mapCentre-atlas.Offset(drag));
                    grabLast=at;
                }
                ev.Use();return;
            }
            if(ev.type!=EventType.MouseUp) return;
            int button=grabButton;grabButton=-1;
            if(!atlasDragged && over && (at-grabStart).sqrMagnitude<=16)
            {
                if(button==1)
                {
                    if(atWheel) driveWaypoint=null;
                    else if(vehicleMap) mapProposal=garageTargets[garageSlot];
                    else ClearDestination();
                }
                else if(button==0)
                {
                    int hit=HitPin(at);
                    if(viewingFleet)
                    {
                        if(hit>=0 && pins[hit].Icon==Sign.Motor) InspectPlanMotor(pins[hit].Slot);
                    }
                    else if(vehicleMap)
                    {
                        // Allow moving a proposed field by a single cell, even beneath
                        // the old flag. The Locate button centres the vehicle.
                        if(relief.Pick(atlas,at,out var cell)) VehicleMapPoint(cell);
                    }
                    else if(hit>=0) UsePin(hit);
                    else if(relief.Pick(atlas,at,out var point))
                    {
                        if(RevierRelief.OnWax(point)) point.y=FindGround(Mathf.Min(99.99f,point.x),Mathf.Min(59.99f,point.z));
                        MarkRoute(point+Vector3.up*.14f);
                    }
                }
            }
            ev.Use();
        }

        void DrawAtlas()
        {
            if(!atlasShowing || relief==null || !relief.Picture) return;
            SignStyles();
            Rect box=atlasBox,map=atlasArea;
            Fill(new Rect(0,0,canvasW,canvasH),new Color32(18,16,24,174));
            WaxInterface.Panel(box,true);
            Glyph(box.x+29,box.y+24,39,Sign.Map,Brass);
            Write(box.x+81,box.y+15,238,37,"Revierkarte",heading);
            Write(box.x+82,box.y+51,222,21,QuarryName(quarryNumber),signFoot);
            for(int k=0;k<2;k++)
            {
                if(IconKey(ModeTab(k==1),k==0?Sign.Layers:Sign.Cube,k==0?"2,5D":"3D",atlas3D==(k==1)))
                    TurnMap(k==1);
            }
            if(!vehicleMap && IconKey(new Rect(box.xMax-258,box.y+23,163,43),Sign.Book,"Gussbuch"))
            { leaf=BookPart.Orders;LeaveMap();return; }
            if(IconKey(new Rect(box.xMax-81,box.y+23,52,43),Sign.Close))
            { if(vehicleMap) CloseVehicleMap(); else ToggleOrders();return; }
            WaxInterface.Rule(new Rect(box.x+22,box.y+77,box.width-44,2));
            if(Event.current.type==EventType.Repaint)
            {
                MapPaper(map);
                PaintPins();
            }
            bool north=PadPointer.Button(NorthKey);
            KeySoundAt(NorthKey,north);
            if(north) { if(mapTurning) SettleMap(); mapYaw=0;grabButton=-1; }
            MapInput();
            if(vehicleMap) VehicleSide();
            else if(plotting) PlottingPanel(atlasSide.x,atlasSide.y);
            else if(chartPresses && economy.PadLimit>0) AtlasPresses();
            else AtlasFilters();
            float y=map.yMax+12;
            bool pad=gamepad.Active;
            Sign icon=atlas3D && !plotting?Sign.Orbit:plotting?Sign.Route:Sign.Drag;
            string drag=plotting?"Spur zeichnen":atlas3D?"Drehen":"Verschieben";
            Glyph(map.x+3,y+10,20,icon,Gold);
            if(pad) drag=plotting?"A+LS   Zeichnen":atlas3D?"A+LS   Drehen":"A+LS   Ziehen";
            Write(map.x+33,y,154,40,drag,signValue);
            if(!vehicleMap || atWheel || SelectableField || viewingFleet && MotorVisible(1))
            {
                Glyph(map.x+194,y+10,20,Sign.Pointer,Gold);
                string pick=plotting?"Punkt":viewingFleet?"Fahrzeug":SelectableField?"Feld":"Ziel";
                Write(map.x+222,y,143,40,(pad?"A   ":"Klick   ")+pick,signValue);
            }
            if(map.width>753)
            {
                Glyph(map.x+365,y+10,20,Sign.Wheel,Gold);
                Write(map.x+392,y,125,40,pad?"RS   Zoom":"Rad   Zoom",signValue);
            }
            if(IconKey(MapControl(0),Sign.Minus)) ZoomChart(.75f,map.center);
            if(IconKey(MapControl(1),Sign.Plus)) ZoomChart(1.33333f,map.center);
            if(IconKey(MapControl(2),Sign.Locate)) FocusChart(MapOrigin);
            if(IconKey(MapControl(3),Sign.Fit)) DefaultView();
            string tip=MapTip();
            Write(atlasSide.x,y,230,40,tip,signCentre);
        }
        string MapTip()
        {
            var mouse=PadPointer.Position;
            if(NorthKey.Contains(mouse)) return "Nach Norden ausrichten";
            if(!vehicleMap && !chartPresses && waypoint.HasValue && FocusGoal.Contains(mouse)) return "Auf Ziel zentrieren";
            for(int i=0;i<4;i++) if(MapControl(i).Contains(mouse))
                return i==0?"Verkleinern":i==1?"Vergrößern":i==2?
                    vehicleMap && MotorVisible(mapMachine)?"Fahrzeug zentrieren":"Auf dich zentrieren":"Ganzes Revier zeigen";
            if(plotting) return gamepad.Active?"X   Punkt zurück":"Rechtsklick   Punkt zurück";
            if(atlas3D) return gamepad.Active?"X halten   Verschieben":"RMT halten   Verschieben";
            if(MapSelection.HasValue) return vehicleMap && !atWheel?"Auswahl zurücksetzen":gamepad.Active?"X   Ziel löschen":"Rechtsklick   Ziel löschen";
            return ActionHint("Chart")+"   Karte schließen";
        }
        void MapPaper(Rect map,bool compact=false)
        {
            CastFace(Inset(map,-2),new Color32(147,98,71,255),12);
            CastFace(map,new Color32(24,49,59,255),11);
            Color line=new Color32(115,192,186,25);
            for(float x=map.center.x%38+Mathf.Floor(map.x/38)*38;x<map.xMax-4;x+=38)
                if(x>map.x+4) Fill(new Rect(x,map.y+3,1,map.height-6),line);
            for(float y=map.center.y%38+Mathf.Floor(map.y/38)*38;y<map.yMax-4;y+=38)
                if(y>map.y+4) Fill(new Rect(map.x+3,y,map.width-6,1),line);
            GUI.DrawTexture(map,relief.Picture,ScaleMode.StretchToFill,true,0,Color.white,0,10);
            if(compact) return;
            // The compass and scale stay upright and readable under rotation.
            Vector2 hub=new Vector2(map.x+38,map.y+44);
            if(NorthKey.Contains(PadPointer.Position)) CastFace(Square(hub,59),Brass,30);
            CastFace(Square(hub,55),new Color32(12,31,42,237),28);
            var matrix=GUI.matrix;
            WaxInterface.RotateAbout(hub,Mathf.Atan2(atlas.Right.z,atlas.Up.z)*Mathf.Rad2Deg);
            Glyph(Square(hub,30),Sign.North,Gold);
            GUI.matrix=matrix;
            Write(hub.x-12,hub.y-41,24,20,"N",signCentre);
            float metre=atlas.Scale;
            int span=metre>31?2:metre>15?5:10;
            float px=metre*span;
            float bx=map.xMax-px-19,by=map.yMax-19;
            CastFace(new Rect(bx-11,by-26,px+22,38),new Color32(10,30,40,198),7);
            Fill(new Rect(bx,by,px,2),Silk);
            Fill(new Rect(bx,by-4,2,6),Silk);
            Fill(new Rect(bx+px-2,by-4,2,6),Silk);
            Write(bx-8,by-24,px+16,20,span+" m",signCentre);
        }

        void AtlasPresses()
        {
            float x=atlasSide.x,y=atlasSide.y;
            if(IconKey(new Rect(x+179,y,51,43),Sign.Back))
            { chartPresses=false; return; }
            if(economy.Pads[padSlot].Placed)
            {
                if(IconKey(new Rect(x,y,169,43),Sign.Route,"Fahrspur",true)) BeginPlot();
            }
            else Write(x,y,162,43,"Abbau-Pads",planHeadline);
            ChartPressList(x,y);
            if(IconKey(new Rect(x,y+atlasSide.height-50,230,47),Sign.Map,"Zur Übersicht"))
            { chartPresses=false;filter=MapLayer.Overview; }
        }

        string SurfaceDescription(Vector3 at)
        {
            int x=Mathf.Clamp((int)(at.x/WaxField.Cell),0,field.Width-1);
            int z=Mathf.Clamp((int)(at.z/WaxField.Cell),0,field.Depth-1);
            int y=field.Height-1;
            while(y>=0 && field.GetDensity(x,y,z)<25) y--;
            if(y<0) return "Gussboden";
            return StrataNames[field.MaterialAt(x,y,z)];
        }

        bool MapPreview(float x,float top)
        {
            var mouse=PadPointer.Position;
            if(grabButton>=0 || !atlasArea.Contains(mouse) || NorthKey.Contains(mouse)) return false;
            int hot=HitPin(mouse);
            if(hot>=0)
            {
                var p=pins[hot];
                if(p.Icon==Sign.Pastille) DrawFindSeal(new Rect(x,top+138,32,32),p.Kind);
                else Glyph(x+4,top+142,24,p.Icon,p.Paint);
                string name=p.Icon==Sign.Person && peers.TryGetValue(p.Friend,out var other)?
                    p.Name+" · "+WorkerLook.CoatNames[other.Look.Coat]:p.Name;
                if(LineSize(name,signValue)>189) name=p.Name;
                Write(x+39,top+136,190,36,name,signValue);
                Write(x+3,top+176,225,36,hot==0?"Hier zentrieren":
                    DistanceInk(Vector3.Distance(p.World,MapOrigin))+"   ·   Als Ziel markieren",signHint);
                return true;
            }
            if(!relief.Pick(atlas,mouse,out var hit)) return false;
            bool wax=RevierRelief.OnWax(hit);
            Glyph(x+4,top+142,24,wax?Sign.Layers:Sign.Flag,Brass);
            Write(x+39,top+136,190,36,wax?SurfaceDescription(hit):"Steg",signLabel);
            string height=hit.y.ToString("+0.0;-0.0;0.0",WorkshopCulture);
            Write(x+3,top+176,225,36,DistanceInk(Vector3.Distance(MapOrigin,hit))+"   ·   Höhe "+height+" m",signHint);
            return true;
        }

        void AtlasFilters()
        {
            float x=atlasSide.x,y=atlasSide.y;
            Write(x+3,y,228,40,"Auf der Karte",planHeadline);
            for(int i=0;i<FilterNames.Length;i++)
                if(IconKey(FilterTab(i),FilterSigns[i],FilterNames[i],i==(int)filter,false,true)) filter=(MapLayer)i;
            float top=atlasSide.yMax-226;
            WaxInterface.Rule(new Rect(x,top,230,2));
            if(filter==MapLayer.Works)
            {
                if(economy.PadLimit>0)
                {
                    if(IconKey(new Rect(x,top+14,230,44),Sign.Pad,"Abbau-Pads",true)) chartPresses=true;
                }
                else Write(x+3,top+14,224,40,"Noch keine Abbau-Pads",signHint);
                if(IconKey(new Rect(x,top+65,230,44),Sign.Motor,"Fuhrpark"))
                {
                    if(destinationSign==Sign.Motor && motorTarget>=0) garageSlot=motorTarget;
                    OpenGarage();return;
                }
            }
            else
            {
                int near=NearestPin();
                string quick=filter==MapLayer.Overview?"Zum Ofen":filter==MapLayer.Finds?"Nächster Fund":
                    filter==MapLayer.Groves?"Nächste Blüte":"Nächste Pastille";
                Sign sign=filter==MapLayer.Overview?Sign.Fire:FilterSigns[(int)filter];
                if(near>=0)
                {
                    if(IconKey(new Rect(x,top+14,230,46),sign,quick,true)) UsePin(near);
                }
                else Write(x+4,top+15,220,43,"Alles eingesammelt",signMint);
                if(filter==MapLayer.Pastilles)
                {
                    if(IconKey(new Rect(x,top+67,230,43),Sign.Film,"Wirkung ansehen"))
                        FilmFromMap();
                }
                else if(filter==MapLayer.Overview)
                {
                    if(IconKey(new Rect(x,top+67,230,43),Sign.Tools,"Zur Werkbank"))
                        MarkDestination(Workshop.Terminal,"Werkbank",Sign.Tools);
                }
                else Write(x+4,top+63,225,47,filter==MapLayer.Finds?visibleFounds+" Fundorte offen":
                    economy.Blossoms+" / 72 Blüten gepflückt",signHint);
            }
            if(!waypoint.HasValue)
            {
                if(MapPreview(x,top)) return;
                Glyph(x+4,top+142,24,Sign.Flag,Brass);
                Write(x+39,top+136,190,36,"Ziel wählen",signLabel);
                Write(x+3,top+176,225,36,gamepad.Active?"A   Punkt markieren":"Auf die Karte klicken",signHint);
                return;
            }
            string destination=DestinationName();
            float distance=Vector3.Distance(rig.transform.position,waypoint.Value);
            var symbol=markedLocker!=null?Sign.Chest:surveyLayer>=0?Sign.Layers:padMarker>=0?Sign.Pad:destinationSign;
            if(pocketTarget>=0)
                DrawFindSeal(new Rect(x-3,top+125,32,32),Economy.WaxAt(pocketTarget,pocketTurn));
            else Glyph(x+3,top+131,21,symbol,SeaGlass);
            Write(x+31,top+125,142,32,destination,signValue);
            Write(x+171,top+125,57,32,DistanceInk(distance),signRight);
            if(surveyLayer>=0) Write(x+3,top+150,224,26,"Schicht "+(surveyLayer+1)+"   ·   "+CoreDepth(trackedBore),signHint);
            else if(tracingSignal) Write(x+3,top+150,224,26,SignalInstruction(),signHint);
            else if(markedLocker!=null) Write(x+3,top+150,224,26,plumbRead?plumbOpen?"Freigelegt":WaxDepth:"Zum Fundlot gehen",signHint);
            else if(teamTarget!=null && peers.TryGetValue(teamTarget,out var guest))
                Write(x+3,top+150,224,26,"Jacke   ·   "+WorkerLook.CoatNames[guest.Look.Coat],signHint);
            else if(symbol==Sign.Flag && RevierRelief.OnWax(waypoint.Value))
                Write(x+3,top+150,225,26,SurfaceDescription(waypoint.Value),signHint);
            if(IconKey(FocusGoal,Sign.Locate)) FocusChart(waypoint.Value);
            if(IconKey(new Rect(x+58,top+181,172,43),Sign.Erase,"Ziel löschen")) ClearDestination();
        }
    }
}
