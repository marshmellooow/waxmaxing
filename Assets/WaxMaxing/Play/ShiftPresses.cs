using System;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        readonly int[] lastPadLoad=new int[4];
        readonly float[] pressIdle=new float[4];
        bool chartPresses;
        int padMarker=-1;

        void ResetPresses()
        {
            chartPresses=plotting=false; padMarker=-1;
            for(int i=0;i<lastPadLoad.Length;i++) { lastPadLoad[i]=-1; pressIdle[i]=0; }
        }

        // Even a healthy pad may spend several pulses over a hole. Wait longer
        // than the entire 25-sample scan before suggesting a change of position.
        void UpdatePress(int i,PadState pad)
        {
            if(padMarker==i && !pad.Placed) { padMarker=-1; waypoint=null; }
            if(padMarker==i && pad.Placed && waypoint.HasValue) waypoint=PadWorld(pad);
            int next=pad.Placed?pad.Stored:-1;
            int last=lastPadLoad[i];
            if(next>=0 && last>=0 && next==economy.PadCapacity && next>last && page==Page.Game)
            {
                sound.Cue("pressfull");
                if(!Racing && Time.unscaledTime>=noticeUntil)
                    Say(economy.FreightOn?"Pad "+(i+1)+" wartet auf die Werkpost.":"Pad "+(i+1)+" ist voll.  "+ActionHint("Chart")+" öffnet die Revierkarte.");
            }
            if(next!=last || next<0 || next==economy.PadCapacity) pressIdle[i]=0;
            else if(networked || page==Page.Game) pressIdle[i]=Mathf.Min(8,pressIdle[i]+Time.unscaledDeltaTime);
            lastPadLoad[i]=next;
        }

        int NearbyPress(Vector3 feet)
        {
            var eye=feet+Vector3.up*1.52f;
            int result=-1;
            float best=float.MaxValue;
            for(int i=0;i<economy.PadLimit;i++)
            {
                var pad=economy.Pads[i];
                if(!pad.Placed) continue;
                var point=PadWorld(pad);
                if(!Near(feet,point)) continue;
                var ray=point-eye;
                float rank=ray.magnitude-Vector3.Dot(ray.normalized,rig.Eye.transform.forward)*1.25f;
                if(rank<best && Reachable(eye,point)) { result=i; best=rank; }
            }
            return result;
        }

        void PressKey(Vector3 feet)
        {
            var p=economy.Pads[padSlot];
            if(!p.Placed) { Send(Act.PlacePad,padSlot); return; }
            if(Near(feet,PadWorld(p)) && Reachable(feet+Vector3.up*1.52f,PadWorld(p)))
            {
                if(economy.Free(net.LocalPlayerId)<p.Stored) Say("Für die Restladung fehlt Platz in der Tasche.");
                else Send(Act.PackPad,padSlot);
                return;
            }
            MarkPress(padSlot);
            Say("Pad "+(padSlot+1)+" markiert.  "+ActionHint("Chart")+" zeigt die Talpost.");
        }

        void MarkPress(int slot)
        {
            var pad=economy.Pads[slot];
            if(!pad.Placed) return;
            MarkRoute(PadWorld(pad));
            padMarker=padSlot=slot;
            chartPresses=true;
        }

        string PressInfo(int slot,bool brief)
        {
            var pad=economy.Pads[slot];
            if(!pad.Placed) return brief?"Frei":ActionHint("PlacePad")+"   Auf Wachs setzen";
            if(pad.Stored==economy.PadCapacity) return brief?"Voll":ActionHint("Chart")+"    Voll  ·  "+Wu(pad.Stored)+" WU";
            if(pad.Driving) return brief?"Fährt":"Fahrt  ·  "+pad.RouteCount+(pad.RouteCount==1?" Ziel":" Ziele")+"  ·  "+Wu(pad.Stored)+" WU";
            if(pressIdle[slot]>=7.5f) return brief?"Ruht":"Pad versetzen  ·  "+Wu(pad.Stored)+" WU";
            return Wu(pad.Stored)+(brief?" WU":" / "+Wu(economy.PadCapacity)+" WU");
        }

        void ChartPressList(float x,float y)
        {
            var id=net.LocalPlayerId;
            var user=economy.Get(id);
            for(int n=0;n<economy.PadLimit;n++)
            {
                var p=economy.Pads[n];
                float row=y+55+n*53;
                if(!p.Placed)
                {
                    WaxInterface.Well(new Rect(x,row,230,49));
                    Write(x+13,row,204,49,"Pad "+(n+1)+"   ·   frei",small);
                    continue;
                }
                bool target=n==padSlot;
                var dist=Mathf.RoundToInt(Vector3.Distance(PadWorld(p),rig.transform.position));
                if(Button(x,row,230,48,"Pad "+(n+1)+"  ·  "+dist+" m  ·  "+PressInfo(n,true),target))
                    MarkPress(n);
                Meter(new Rect(x+16,row+36,198,6),(float)p.Stored/economy.PadCapacity);
            }
            WaxInterface.Rule(new Rect(x,y+278,230,2));
            var selectedPad=economy.Pads[padSlot];
            int parcel=economy.PadDispatchAmount(id,padSlot,out int manifest);
            int stops=0;
            for(int bits=manifest;bits!=0;bits>>=1) stops+=bits&1;
            bool open=economy.Stamps>=Economy.PadFreightStamps;
            string message=!open?"Frei ab "+Economy.PadFreightStamps+" Stempeln":
                !selectedPad.Placed?"Wähle ein belegtes Pad.":
                selectedPad.Stored<economy.PadCapacity/4?"Ab "+Wu(economy.PadCapacity/4)+" WU versandbereit":
                user.Momentum<user.Postage?"Schwung   "+user.Momentum+" / "+user.Postage:
                parcel==0?"Zu wenig Platz im Ofen":Wu(parcel)+" WU  ·  "+user.Postage+" Schwung";
            Write(x+3,y+287,226,28,stops>1?"Sammelfracht  ·  "+stops:"Pad "+(padSlot+1)+"   /   Talpost",hudTitle);
            Write(x+3,y+316,226,30,message,small);
            if(parcel>0)
            {
                if(MenuButton(x,y+356,230,48,stops>1?"Zusammen senden":"Zum Ofen","fire",true))
                {
                    Send(Act.DispatchPad,padSlot);
                    if(page==Page.Orders) SetPage(Page.Game);
                }
            }
            else Write(x+3,y+352,225,47,"Der Versand leert das Pad vollständig.",hudDetail);
        }
    }
}
