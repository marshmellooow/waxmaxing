using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Sign destinationSign=Sign.Flag;
        string destinationLabel,teamTarget;
        int flowerTarget=-1,pocketTarget=-1,motorTarget=-1,pocketTurn;
        int pinCount,visibleFounds;
        struct MapPin
        {
            public Vector3 World;
            public Sign Icon;
            public int Slot;
            public string Name,Friend;
            public Color32 Paint;
            public PocketWax Kind;
            public DigFind Locker;
            public Vector2 Dot,Point;
            public Rect Caption;
            public float Size;
            public bool Visible,Named,Goal;
        }
        // One cluster per grove or machine. No extra scene objects for markers.
        readonly MapPin[] pins=new MapPin[48];
        static string DistanceInk(float metres)=>Mathf.RoundToInt(metres)+" m";
        string DestinationName()
        {
            if(markedLocker!=null) return markedLocker.Kind==FindKind.Secret?"Postkapsel":
                markedLocker.Kind==FindKind.Treasure?"Fundlot":"Fundort";
            if(surveyLayer>=0) return StrataNames[surveyLayer];
            if(padMarker>=0) return "Pad "+(padMarker+1);
            return destinationLabel??"Wegpunkt";
        }
        void ClearDestination()
        {
            waypoint=null; markedLocker=null; padMarker=surveyLayer=wickRoute=-1;
            tracingSignal=false; signalRevision=signalZone=-1;
            destinationLabel=teamTarget=null; destinationSign=Sign.Flag;
            flowerTarget=pocketTarget=motorTarget=-1;
        }
        void MarkDestination(Vector3 p,string label,Sign sign)
        {
            MarkRoute(p);destinationSign=sign;destinationLabel=label;
        }
        void MarkPastille(int slot)
        {
            int turn=economy.FindTurn(slot);
            MarkDestination(findSites[slot],PocketNames[(int)Economy.WaxAt(slot,turn)],Sign.Pastille);
            pocketTarget=slot;pocketTurn=turn;
        }
        void MarkFlower(int slot)
        {
            MarkDestination(flowers[slot]+Vector3.up*.12f,"Bernsteinblüte",Sign.Bloom);
            flowerTarget=slot;
        }
        // A deliberately chosen route takes priority over the introductory prompt.
        // Looking up a point does not change progress in the tutorial.
        bool FollowingRoute=>waypoint.HasValue && !trial && !Racing;
        void TrackDestination()
        {
            if(!waypoint.HasValue) return;
            if(tracingSignal) { UpdateSignalRoute(); return; }
            if(wickRoute>=0) { TrackWickRoute();return; }
            if(teamTarget!=null)
            {
                if(!peers.TryGetValue(teamTarget,out var partner) || !partner.Model) ClearDestination();
                else {waypoint=partner.Feet;destinationLabel=PeerTag(teamTarget);}
            }
            else if(pocketTarget>=0)
            {
                if(economy.FindTurn(pocketTarget)!=pocketTurn) ClearDestination();
                else waypoint=findSites[pocketTarget];
            }
            else if(flowerTarget>=0)
            {
                if((economy.Picked(flowerTarget/3)&(1<<(flowerTarget%3)))!=0) ClearDestination();
                else waypoint=flowers[flowerTarget]+Vector3.up*.12f;
            }
            else if(motorTarget>=0)
            {
                var m=economy.Motor(motorTarget);
                if(!economy.MotorPool || economy.Phase<m.UnlockPhase) ClearDestination();
                else waypoint=new Vector3(m.X,FindGround(m.X,m.Z)+.6f,m.Z);
            }
            else if(page==Page.Game && FollowingRoute && markedLocker==null && surveyLayer<0)
            {
                var feet=rig.transform.position;
                if((feet-waypoint.Value).sqrMagnitude<2.1f ||
                   (destinationSign==Sign.Fire || destinationSign==Sign.Tools) && Near(feet,waypoint.Value))
                    ClearDestination();
            }
        }
        // Stable numbering among guests, with no network identifiers in the UI.
        static readonly string[] GuestNames={"Host","Gast 1","Gast 2","Gast 3"};
        string PeerTag(string id)
        {
            if(id==economy.HostId) return GuestNames[0];
            int order=1;
            foreach(string peer in peers.Keys)
                if(peer!=economy.HostId && string.CompareOrdinal(peer,id)<0) order++;
            if(net.LocalPlayerId!=economy.HostId && string.CompareOrdinal(net.LocalPlayerId,id)<0) order++;
            return GuestNames[Mathf.Min(3,order)];
        }
        Vector3 SurfacePin(float x,float z)=>new Vector3(x,relief.Level(x,z),z);
        Vector2 RoutePin(RailPoint point)=>atlas.Pin(SurfacePin(point.X*.01f,point.Z*.01f));
        int FreeBloom(int grove)
        {
            int picked=economy.Picked(grove);
            int k=-1;float min=float.PositiveInfinity;
            for(int j=grove*3;j<grove*3+3;j++)
            {
                if((picked&(1<<(j%3)))!=0) continue;
                if(j==flowerTarget && waypoint.HasValue) return j;
                float sq=(rig.transform.position-flowers[j]).sqrMagnitude;
                if(sq>=min) continue;
                min=sq;k=j;
            }
            return k;
        }

        void CollectPins()
        {
            pinCount=visibleFounds=0;
            Vector3 me=MapOrigin;
            void Push(Vector3 where,Sign icon,string label,Color32 paint,bool named=false,int slot=-1,
                PocketWax wax=PocketWax.Empty,DigFind find=null,float size=30,string friend=null)
            {
                if(pinCount>=pins.Length) return;
                Vector2 dot=atlas.Pin(where);
                bool visible=Inset(atlasArea,1).Contains(dot);
                bool tracked=vehicleMap?icon==Sign.Flag:waypoint.HasValue && (icon==Sign.Flag ||
                    friend!=null && teamTarget==friend || find!=null && find==markedLocker || icon==Sign.Pad && padMarker==slot ||
                    icon==Sign.Motor && motorTarget==slot || icon==Sign.Pastille && pocketTarget==slot ||
                    icon==Sign.Bloom && flowerTarget==slot ||
                    friend==null && slot<0 && icon==destinationSign && (where-waypoint.Value).sqrMagnitude<.25f);
                if(tracked) size=Mathf.Max(size,34);
                pins[pinCount++]=new MapPin{World=where,Icon=icon,Slot=slot,Name=label,Paint=paint,Kind=wax,Locker=find,Friend=friend,
                    Dot=dot,Point=dot,Visible=visible,Named=named || tracked,Goal=tracked,Size=size};
            }
            Push(me,Sign.Pointer,vehicleMap && MotorVisible(mapMachine)?economy.Motor(mapMachine).Name:"Du",SeaGlass,true,size:36);
            if(!plotting)
            {
                if(filter==MapLayer.Overview)
                {
                    Push(Workshop.Furnace,Sign.Fire,"Schmelzofen",new Color32(255,155,83,255),true,size:36);
                    Push(new Vector3(-1.5f,-3.3f,8.1f),Sign.Layers,"Westrampe",Paper,true);
                    Push(new Vector3(22.3f,.6f,-5.76f),Sign.Star,"Spielhalle",Gold,true);
                    Push(new Vector3(50,0,61),Sign.Route,"Nordsteg",Paper,true,size:25);
                    if(mapZoom>1.3f)
                    {
                        Push(Workshop.Terminal,Sign.Tools,"Werkbank",Paper,true);
                        Push(WorkshopReceiver.Place+Vector3.up*.62f,Sign.Bell,"Radio",Paper,true);
                    }
                    if(economy.Phase>=3 && finalSurvey!=null)
                    {
                        var reveal=SignalTarget();
                        Push(SurfacePin(reveal.X,reveal.Z),finalSurvey.Revealed?Sign.Rocket:Sign.Locate,
                            finalSurvey.Revealed?"Startplatz":economy.FinaleUnlocked?"Signal":"Funksignal",Mint,true);
                    }
                }
                else if(filter==MapLayer.Finds)
                {
                    foreach(var f in digSite.Finds)
                    {
                        if(f.Kind!=FindKind.Treasure || economy.Found(f.Id)) continue;
                        var s=digSite.SurveyStake(f);
                        Push(new Vector3(s.X,s.Y,s.Z),Sign.Chest,f.Label,MapInks[1],false,f.Id,find:f);
                        visibleFounds++;
                    }
                }
                else if(filter==MapLayer.Groves)
                {
                    for(int i=0;i<Economy.GroveCount;i++)
                    {
                        int k=FreeBloom(i);
                        if(k>=0) Push(flowers[k],Sign.Bloom,"Bernsteinblüte",MapInks[2],false,k,size:26);
                    }
                }
                else if(filter==MapLayer.Pastilles)
                {
                    for(int i=0;i<Economy.PocketSites;i++)
                    {
                        PocketWax wax=Economy.WaxAt(i,economy.FindTurn(i));
                        Push(findSites[i],Sign.Pastille,PocketNames[(int)wax],MapInks[3],false,i,wax,size:37);
                    }
                }
            }
            if(filter==MapLayer.Works || chartPresses || plotting || filter==MapLayer.Overview)
            {
                for(int i=0;i<economy.PadLimit;i++)
                {
                    var p=economy.Pads[i];
                    if(p.Placed) Push(PadWorld(p),Sign.Pad,"Pad "+(i+1),p.Stored>=economy.PadCapacity?Mint:Paper,
                        chartPresses && !plotting,i);
                }
                if(economy.MotorPool && !plotting)
                    for(int i=0;i<3;i++)
                    {
                        var m=economy.Motor(i);
                        if(economy.Phase>=m.UnlockPhase && (!vehicleMap || mapMachine!=i)) Push(SurfacePin(m.X,m.Z),Sign.Motor,m.Name,FleetPaint[i],
                            filter==MapLayer.Works && !chartPresses,i);
                    }
            }
            if(!plotting)
            {
                foreach(var pair in peers)
                {
                    var other=pair.Value;
                    if(!other.Model) continue;
                    Color32 tint=Color.Lerp(other.Look.CoatColor,Silk,.37f);
                    Push(other.Feet,Sign.Person,PeerTag(pair.Key),tint,filter==MapLayer.Overview,friend:pair.Key);
                }
                bool drawn=false;
                for(int i=1;i<pinCount;i++) drawn|=pins[i].Goal;
                var selection=MapSelection;
                if(!drawn && selection.HasValue) Push(selection.Value,Sign.Flag,vehicleMap?atWheel?"Fahrziel":"Ziel":DestinationName(),Gold,true);
            }
            SeparatePins();
        }

        static void SeparatePinFaces(MapPin[] pins,int pinCount,Rect bounds,Rect compass,Rect scale)
        {
            for(int i=0;i<pinCount;i++)
            {
                ref var p=ref pins[i];
                if(!p.Visible) continue;
                var area=Inset(bounds,p.Size*.5f);
                for(int n=0;n<65;n++)
                {
                    float r= n==0?0:Mathf.Sqrt(n)*13;
                    var point=p.Dot+new Vector2(Mathf.Sin(n*2.4f),Mathf.Cos(n*2.4f))*r;
                    point.x=Mathf.Clamp(point.x,area.x,area.xMax);
                    point.y=Mathf.Clamp(point.y,area.y,area.yMax);
                    bool clear=!compass.Overlaps(Square(point,p.Size)) && !scale.Overlaps(Square(point,p.Size));
                    for(int j=0;j<i && clear;j++)
                        if(pins[j].Visible)
                        {
                            float radius=(p.Size+pins[j].Size)*.5f+3;
                            clear=(point-pins[j].Point).sqrMagnitude>radius*radius;
                        }
                    if(clear || n==0) p.Point=point;
                    if(clear) break;
                }
            }
        }

        void SeparatePins()
        {
            Rect bounds=Inset(atlasArea,4);
            var compass=new Rect(atlasArea.x+7,atlasArea.y+2,61,73);
            var scale=new Rect(atlasArea.xMax-180,atlasArea.yMax-46,180,46);
            SeparatePinFaces(pins,pinCount,bounds,compass,scale);
            // Text is secondary to icon hit areas. If no label fits, hovering
            // still identifies the icon and the distance in the side pane.
            for(int i=0;i<pinCount;i++)
            {
                ref var p=ref pins[i];
                if(!p.Visible || !p.Named || plotting) continue;
                float w=Mathf.Clamp(18+(signCentre!=null?LineSize(p.Name,signCentre):p.Name.Length*8.6f),43,215);
                float r=p.Size*.5f+4;
                for(int k=0;k<6;k++)
                {
                    // Prefer the outside of the ramp so its label clears the starting view.
                    bool ramp=p.Icon==Sign.Layers;
                    float x=k<2 ? ((k==0)!=ramp?r:-w-r) : k==4?r:k==5?-w-r:-w*.5f;
                    float y=k==2?-r-25:k==3?r:k>3?-r-15:-12.5f;
                    var box=new Rect(p.Point.x+x,p.Point.y+y,w,25);
                    if(!bounds.Contains(box.min) || !bounds.Contains(box.max) || compass.Overlaps(box) || scale.Overlaps(box)) continue;
                    bool clear=true;
                    for(int j=0;j<pinCount && clear;j++)
                        if(j!=i && pins[j].Visible) clear=!box.Overlaps(Square(pins[j].Point,pins[j].Size+6)) &&
                            (j>i || !box.Overlaps(Inset(pins[j].Caption,-2)));
                    if(clear) {p.Caption=box;break;}
                }
            }
        }

        int HitPin(Vector2 point)
        {
            if(!atlasArea.Contains(point) || plotting) return -1;
            int pick=-1;
            float best=9999;
            for(int i=0;i<pinCount;i++)
            {
                ref var p=ref pins[i];
                if(!p.Visible) continue;
                if(p.Caption.Contains(point)) return i;
                float r=p.Size*.5f+3;
                float sq=(p.Point-point).sqrMagnitude;
                if(sq<r*r && sq<best) { best=sq;pick=i; }
            }
            return pick;
        }

        int NearestPin()
        {
            int best=-1;
            float nearest=float.MaxValue;
            for(int i=1;i<pinCount;i++)
            {
                var p=pins[i];
                Sign match=filter==MapLayer.Overview?Sign.Fire:FilterSigns[(int)filter];
                if(p.Icon!=match) continue;
                float sq=(p.World-rig.transform.position).sqrMagnitude;
                if(sq>=nearest) continue;
                best=i;nearest=sq;
            }
            return best;
        }

        void UsePin(int index)
        {
            var p=pins[index];
            if(p.Icon==Sign.Pointer || p.Icon==Sign.Flag) { FocusChart(p.World);return; }
            if(p.Icon==Sign.Pad) { filter=MapLayer.Works;MarkPress(p.Slot); }
            else if(p.Icon==Sign.Bloom) MarkFlower(p.Slot);
            else if(p.Icon==Sign.Chest && p.Locker!=null) MarkLocker(p.Locker,false);
            else if(p.Icon==Sign.Pastille) MarkPastille(p.Slot);
            else
            {
                MarkDestination(p.World,p.Icon==Sign.Fire?"Schmelzofen":p.Name,p.Icon);
                if(p.Icon==Sign.Locate || p.Icon==Sign.Rocket) tracingSignal=!economy.Completed && finalSurvey!=null && !finalSurvey.Ready;
                if(p.Icon==Sign.Motor) {motorTarget=p.Slot;filter=MapLayer.Works;}
                if(p.Icon==Sign.Person) teamTarget=p.Friend;
            }
            if(!p.Visible) DefaultView();
        }

        static bool ClipBorder(float delta,float room,ref float near,ref float far)
        {
            if(Mathf.Abs(delta)<.00001f) return room>=0;
            float fraction=room/delta;
            if(delta<0) near=Mathf.Max(near,fraction);
            else far=Mathf.Min(far,fraction);
            return near<=far;
        }

        void MapLine(Vector2 a,Vector2 b,Color paint,bool pulse=false,bool dashed=false)
        {
            Vector2 v=b-a;
            float s=0,e=1;
            var r=Inset(atlasArea,4);
            if(!ClipBorder(-v.x,a.x-r.x,ref s,ref e) || !ClipBorder(v.x,r.xMax-a.x,ref s,ref e) ||
               !ClipBorder(-v.y,a.y-r.y,ref s,ref e) || !ClipBorder(v.y,r.yMax-a.y,ref s,ref e)) return;
            b=a+v*e; a+=v*s;
            if(!dashed) { Spur(a,b,paint,pulse && !StillWax);return; }
            float d=Vector2.Distance(a,b);
            for(float x=4;x<d-2;x+=11)
            {
                Vector2 pos=Vector2.Lerp(a,b,x/d);
                CastFace(Square(pos,6),JadeInk,3);
                CastFace(Square(pos,3),paint,2);
            }
        }

        void DrawWorkingArea(WaxMotor m,Color color)
        {
            if(m.Job==MotorJob.None) return;
            DrawArea(m.Area,color,m.Job==MotorJob.Series);
        }
        void DrawArea(MotorPlot area,Color color,bool series=false)
        {
            float x=area.Left*.25f,z=area.Near*.25f,w=area.Width*.25f,d=area.Depth*.25f;
            Vector2 last=atlas.Pin(SurfacePin(x,z));
            // Follow the dune instead of using a flat rectangle in the tilted view.
            void Edge(float sx,float sz,float dx,float dz)
            {
                int count=Mathf.Max(2,Mathf.CeilToInt(Mathf.Abs(dx+dz)/3));
                for(int n=1;n<=count;n++)
                {
                    Vector2 next=atlas.Pin(SurfacePin(sx+dx*n/count,sz+dz*n/count));
                    MapLine(last,next,color);
                    last=next;
                }
            }
            Edge(x,z,w,0);Edge(x+w,z,0,d);Edge(x+w,z+d,-w,0);Edge(x,z+d,0,-d);
            if(series) for(int i=1;i<=2;i++)
            {
                float split=x+i*w/3f;
                last=atlas.Pin(SurfacePin(split,z));
                Edge(split,z,0,d);
            }
        }

        void PaintPins()
        {
            if(pinCount==0) return;
            int hot=HitPin(PadPointer.Position);
            if(filter==MapLayer.Works && economy.MotorPool && !chartPresses)
                for(int i=0;i<3;i++) DrawWorkingArea(economy.Motor(i),FleetPaint[i]);
            if(filter==MapLayer.Works || chartPresses || plotting) TracePresses(atlasArea);
            if(SelectableField && economy.CanPlan(mapMachine,garageJob))
                DrawArea(MapProposal,economy.Overlap(mapMachine,MapProposal)<0?Mint:MapRed,garageJob==MotorJob.Series);
            var selection=MapSelection;
            if(selection.HasValue && !plotting)
                MapLine(pins[0].Dot,atlas.Pin(selection.Value),Mint,false,true);
            for(int i=0;i<pinCount;i++)
            {
                var p=pins[i];
                if(!p.Visible || (p.Dot-p.Point).sqrMagnitude<25) continue;
                MapLine(p.Dot,p.Point,p.Paint);
                MapSymbol(p.Dot,p.Paint,3.8f);
            }
            for(int i=pinCount-1;i>=0;i--)
            {
                var p=pins[i];
                if(!p.Visible) continue;
                var point=p.Point;
                float size=p.Size;
                bool chosen=p.Goal || p.Icon==Sign.Pad && chartPresses && p.Slot==padSlot;
                bool bright=hot==i || chosen;
                CastFace(Square(point+Vector2.up*2,size+3),new Color32(27,15,29,100),size);
                if(bright) CastFace(Square(point,size+6),chosen?Silk:Color.white,size);
                CastFace(Square(point,size+1),PlateBlue,size);
                CastFace(Square(point,size-3),bright?Gold:p.Paint,size);
                if(p.Icon==Sign.Pastille)
                    DrawFindSeal(Square(point,size-4),p.Kind);
                else if(p.Icon==Sign.Pointer)
                {
                    CastFace(Square(point,size-7),JadeInk,size);
                    var matrix=GUI.matrix;
                    Vector3 forward=vehicleMap && MotorVisible(mapMachine)?
                        Quaternion.Euler(0,economy.Motor(mapMachine).Heading,0)*Vector3.forward:rig.transform.forward;
                    float direction=Mathf.Atan2(Vector3.Dot(atlas.Right,forward),Vector3.Dot(atlas.Up,forward))*Mathf.Rad2Deg;
                    WaxInterface.RotateAbout(point,direction);
                    Glyph(Square(point,23),Sign.Pointer,SeaGlass);
                    GUI.matrix=matrix;
                }
                else
                {
                    Glyph(Square(point,size*.635f),p.Icon,PressInk);
                    if(p.Icon==Sign.Pad && !p.Named)
                    {
                        Vector2 mark=point+new Vector2(11,-11);
                        CastFace(Square(mark,18),Brass,9);
                        Write(mark.x-9,mark.y-9,18,18,(p.Slot+1).ToString(),signNumber);
                    }
                }
                if(p.Caption.width>0)
                {
                    CastFace(p.Caption,bright?Gold:new Color32(26,35,42,242),7);
                    Write(p.Caption.x+1,p.Caption.y,p.Caption.width-2,25,p.Name,bright?signNumber:signCentre);
                }
            }
            if(hot>=0 && pins[hot].Caption.width==0)
            {
                var pin=pins[hot];
                string name=hot==0?pin.Name:pin.Name+"   ·   "+DistanceInk(Vector3.Distance(pin.World,MapOrigin));
                float w=Mathf.Clamp(24+LineSize(name,signCentre),104,337);
                var rect=new Rect(Mathf.Clamp(pin.Point.x-w*.5f,atlasArea.x+7,atlasArea.xMax-w-7),
                    pin.Point.y<atlasArea.y+70?pin.Point.y+29:pin.Point.y-65,w,32);
                CastFace(Inset(rect,-1),pin.Paint,9);
                CastFace(rect,PressInk,8);
                Write(rect.x+2,rect.y,rect.width-4,32,name,signCentre);
            }
        }
    }
}
