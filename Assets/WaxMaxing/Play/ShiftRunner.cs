using System;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        readonly RailPoint[] itinerary=new RailPoint[PadState.MaxPoints];
        bool plotting;
        int stops,booking;
        string terrainHint;

        void BeginPlot()
        {
            var pad=economy.Pads[padSlot];
            booking=pad.Edition; stops=0; plotting=true; terrainHint=null;
        }

        void OrderRoute(int count)
        {
            if(!playing || !plotting || count>PadState.MaxPoints || count<0 || trial) return;
            var id=net.LocalPlayerId;
            sequence=Math.Max(sequence,economy.Get(id).LastAction)+1;
            var data=Packet(w=>
            {
                w.Write((byte)Act.GuidePad); w.Write(padSlot); w.Write(sequence); WritePose(w); w.Write(booking);
                for(int i=0;i<count;i++) itinerary[i].Write(w);
            });
            if(networked) net.SendCommand(data);
            else HandleCommand(id,data);
            plotting=false;
            if(page==Page.Orders) SetPage(Page.Game);
        }


        void PlotPress(Rect map,Event e)
        {
            if(e.type!=EventType.MouseDown && e.type!=EventType.MouseDrag || !map.Contains(e.mousePosition)) return;
            bool down=e.type==EventType.MouseDown;
            if(e.button==0 && stops<PadState.MaxPoints)
            {
                if(!relief.Pick(atlas,e.mousePosition,out var hit) || !RevierRelief.OnWax(hit))
                {
                    if(down) terrainHint="Wähle die Wachsfläche.";
                    e.Use();return;
                }
                var point=new RailPoint(Mathf.Clamp(Mathf.RoundToInt(hit.x*100),50,9950),
                    Mathf.Clamp(Mathf.RoundToInt(hit.z*100),50,5950));
                var pad=economy.Pads[padSlot];
                var before=stops==0?new RailPoint(pad.Xcm,pad.Zcm):itinerary[stops-1];
                double length=point.DistanceTo(before.X,before.Z);
                if(down || length>=460)
                {
                    itinerary[stops]=point;
                    if(!pad.Accepts(itinerary,stops+1))
                        terrainHint=length<60?"Zu nah am letzten Punkt":"Höchstens 80 m";
                    else
                    {
                        terrainHint=null;
                        stops++; sound.Cue("sample");
                    }
                }
            }
            else if(stops>0 && e.button==1 && down) { stops--; terrainHint=null; }
            e.Use();
        }

        static void Spur(Vector2 start,Vector2 end,Color tint,bool turns)
        {
            Vector2 v=end-start;
            float d=v.magnitude;
            if(d<1) return;
            var matrix=GUI.matrix;
            WaxInterface.RotateAbout(start,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);
            Fill(new Rect(start.x,start.y-2.65f,d,5.3f),DraftInk);
            Fill(new Rect(start.x,start.y-1.6f,d,3.2f),tint);
            if(turns && d>14)
            {
                float advance=Mathf.Repeat(Time.unscaledTime*18,d);
                for(float x=advance%21;x<d-3;x+=21)
                    Fill(new Rect(start.x+x,start.y-1.4f,3,2.8f),Paper);
            }
            GUI.matrix=matrix;
        }

        void TracePresses(Rect map)
        {
            for(int i=0;i<economy.PadLimit;i++)
            {
                var pad=economy.Pads[i];
                bool draft=plotting && i==padSlot;
                if(!pad.Placed || !draft && !pad.Driving) continue;
                var pos=atlas.Pin(PadWorld(pad));
                var ink=draft?(Color)Gold:(Color)Mint;
                int count=draft?stops:pad.RouteCount;
                for(int n=0;n<count;n++)
                {
                    var q=RoutePin(draft?itinerary[n]:pad.Point(n));
                    MapLine(pos,q,ink,true);
                    if(Inset(map,9).Contains(q)) MapSymbol(q,ink,n+1==count?6:3.5f);
                    pos=q;
                }
            }
        }

        void PlottingPanel(float x,float y)
        {
            var p=economy.Pads[padSlot];
            bool online=p.Edition==booking && p.Placed;
            bool valid=online && p.Face==0;
            var before=new RailPoint(p.Xcm,p.Zcm);
            double metres=0;
            for(int i=0;i<stops;i++)
            {
                metres+=itinerary[i].DistanceTo(before.X,before.Z)*.01;
                before=itinerary[i];
            }
            Write(x,y,230,39,"Fahrspur  /  Pad "+(padSlot+1),planHeadline);
            WaxInterface.Well(new Rect(x,y+47,230,119));
            Write(x+13,y+54,111,33,stops+"/8 Punkte",small);
            Write(x+118,y+54,97,33,metres.ToString("0.#",WorkshopCulture)+" m",rightValue);
            Meter(new Rect(x+13,y+93,203,8),Mathf.Clamp01((float)metres/80));
            string tip=!online?"Der Auftrag hat sich geändert. Wähle das Pad neu.":
                !valid?"Nur auf der Oberseite. Setze das Pad von oben auf.":
                terrainHint??(p.Driving?"Ein neuer Weg ersetzt die aktuelle Fahrt.":p.Stored>=economy.PadCapacity?
                    "Pad voll. Nach dem Leeren fährt es los.":"Wähle die Ziele auf der Karte der Reihe nach.");
            Write(x+13,y+108,205,53,tip,hudDetail);
            if(stops>0)
            {
                if(Button(x,y+178,230,45,"Letzter Punkt zurück")) { stops--; terrainHint=null; }
            }
            else if(valid && p.Driving)
            {
                if(Button(x,y+178,230,45,"Fahrt anhalten")) { OrderRoute(0); return; }
            }
            else Write(x+5,y+177,225,49,"Bis zu 80 m pro Fahrt.",small);
            if(valid && stops>0 && p.Accepts(itinerary,stops))
            {
                if(Button(x,y+235,230,46,p.Driving?"Spur ersetzen":"Fahrt starten",true)) { OrderRoute(stops); return; }
            }
            else Write(x+5,y+236,220,48,p.Driving?"Unterwegs · "+p.RouteCount+" Ziele":"Wartet am Platz",hudTitle);
            Write(x+5,y+293,220,53,"In Fahrt schafft das Pad bis zu doppelt so viel Wachs.",hudDetail);
            if(Button(x,y+357,230,47,"Zurück zu den Pads")) plotting=false;
        }

        static Vector3 Heading(PadState pad)
        {
            if(!pad.Driving) return Vector3.zero;
            var p=pad.Point(0);
            return new Vector3(p.X-pad.Xcm,0,p.Z-pad.Zcm).normalized;
        }

        void HearRoller()
        {
            Vector3? point=null;
            float best=144,fill=0;
            if(playing && economy!=null && page==Page.Game)
                for(int i=0;i<economy.PadLimit;i++)
                {
                    var p=economy.Pads[i];
                    if(!p.Driving || p.Stored>=economy.PadCapacity) continue;
                    var next=PadWorld(p);
                    float sq=(rig.Eye.transform.position-next).sqrMagnitude;
                    if(sq>=best) continue;
                    best=sq; point=next; fill=(float)p.Stored/economy.PadCapacity;
                }
            sound.Drive(point,fill);
        }
    }
}
