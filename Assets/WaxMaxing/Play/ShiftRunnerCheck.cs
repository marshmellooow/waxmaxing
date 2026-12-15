using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator RunnerFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            if(!proofTarget || !GoldEnabled) throw new InvalidDataException("Rollwerk benötigt eine gerenderte Goldschicht.");
            teachPlayer=false;
            var id=net.LocalPlayerId;
            for(int i=0;i<40;i++) { economy.CreditWax(id,0,24000); economy.Deposit(id); economy.Tick(20000); }
            for(int i=2;i<18;i++) economy.PickBlossoms(id,i,7);
            VerifyShift(economy.Buy(id,UpgradeId.Pad1),"Presse nicht verfügbar");
            var controller=rig.GetComponent<CharacterController>(); controller.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(3.83f,.04f,-.41f),Quaternion.identity);
            var cam=rig.Eye.transform;
            cam.localPosition=Vector3.up*1.52f;
            cam.LookAt(new Vector3(3.83f,0,1.14f));
            var pad=economy.Pads[0];
            GoldFrame(); RefreshDig(); PressKey(rig.transform.position);
            yield return new WaitForSeconds(.85f);
            VerifyShift(pad.Placed && pad.Face==0,"Thermopresse nicht montiert");
            noticeUntil=0; ToggleOrdersKey(true);
            yield return null;yield return null;
            Vector2 pin=CheckPin(Sign.Pad,0);
            yield return PadClick(pin.x,pin.y);
            VerifyShift(chartPresses && padMarker==0,"Presse nicht markiert");
            yield return PadClick(atlasSide.x+70,atlasSide.y+22);
            VerifyShift(plotting,"Zeichnung nicht begonnen");
            foreach(var p in new[]{new RailPoint(1980,290),new RailPoint(2780,1270),new RailPoint(2030,2420),new RailPoint(850,2600)})
            {
                pin=RoutePin(p); yield return PadClick(pin.x,pin.y);
            }
            VerifyShift(stops==4,"Stützpunkte "+stops);
            yield return PadClick(atlasSide.x+115,atlasSide.y+200);
            VerifyShift(stops==3,"Zurücknehmen fehlgeschlagen");
            yield return GalleryFrame(dir,"01-Fahrplan.png",report);
            var end=itinerary[2];
            yield return PadClick(atlasSide.x+115,atlasSide.y+258);
            gamepad.Clear();
            VerifyShift(!plotting && page==Page.Game && pad.RouteCount==3,"Route abgewiesen · "+notice);
            var plan=GameSave.Load(savePath).Game.Pads[0];
            VerifyShift(plan.RouteCount==3 && plan.Point(2).X==end.X,"Keine gespeicherte Route");
            StartMirror();
            int clock=0;
            long old=economy.Extracted(0),recovered=0;
            galleryCloseup=true; rig.ShowHands(false);
            while(pad.Driving && pad.Stored<economy.PadCapacity && clock<330)
            {
                TickPads(250); RefreshDig(); clock++;
                if(clock<14) { surface.Flush(); yield return new WaitForSecondsRealtime(.185f); }
                else yield return null;
                if(clock==6 || clock==13)
                {
                    cam.position=PadFoot(pad)+new Vector3(clock==6?.93f:1.86f,.91f,clock==6?1.41f:-1.6f);
                    cam.LookAt(PadFoot(pad)+Vector3.up*.29f);
                    rig.Eye.fieldOfView=47;
                    yield return GalleryFrame(dir,clock==6?"02-Rollwerk.png":"03-Schneise.png",report);
                }
            }
            VerifyShift(digView.DrumSpin(0)>.001f,"Kein Walzenantrieb");
            VerifyShift(pad.Driving && pad.Stored==economy.PadCapacity && waypoint.HasValue &&
                Vector3.Distance(waypoint.Value,PadWorld(pad))<.1f,"Presse hielt nicht voll und markiert · "+
                clock+"  ·  "+pad.Stored+" mWU · "+PadWorld(pad));
            var halt=PadWorld(pad);
            int left=pad.RouteCount;
            for(int j=0;j<20;j++) TickPads(250);
            VerifyShift(halt==PadWorld(pad) && Save(),"Volles Rollwerk ließ sich nicht anhalten");
            CheckMirror(report,false);
            galleryCloseup=false; rig.ShowHands(true);
            controller.enabled=true; EndSession();
            yield return StartQuarryCheck();
            pad=economy.Pads[0];
            VerifyShift(left==pad.RouteCount && PadWorld(pad)==halt && pad.Stored==economy.PadCapacity,
                "Fahrspur nach Laden beschädigt");
            StartMirror();
            int shipments=0;
            while(pad.Driving && clock<370)
            {
                if(pad.Stored==economy.PadCapacity)
                {
                    for(int i=0;i<17;i++) economy.WindUp(id,100,100,true);
                    int parcel=pad.Stored; economy.Tick(20000); Send(Act.DispatchPad,0);
                    VerifyShift(pad.Stored==0,"Versand beim Zwischenstopp abgelehnt");
                    recovered+=parcel; shipments++;
                }
                TickPads(250); RefreshDig(); clock++;
                yield return null;
            }
            long wax=economy.Extracted(0)-old;
            VerifyShift(!pad.Driving && pad.Xcm==end.X && pad.Zcm==end.Z && shipments>0,
                "Endpunkt verpasst · "+PadWorld(pad)+" / "+end.X+" / "+end.Z);
            VerifyShift(wax==recovered+pad.Stored && wax>40000,"Ertrag weicht ab · "+wax+" / "+(recovered+pad.Stored));
            CheckMirror(report,false);
            MarkPress(0); ToggleOrdersKey(true);
            yield return GalleryFrame(dir,"04-Ankunft.png",report);
            report.AppendLine("Drei Wegpunkte im Kartenmenü. "+(clock*.25).ToString("F2")+" Sekunden und "+shipments+
                (shipments==1?" unterwegs verschickte Ladung. ":" unterwegs verschickte Ladungen. ")+
                "Fahrt nach Halt, Speichern, Laden und Versand fortgesetzt. "+
                wax+" mWU real abgetragen, "+pad.Stored+" mWU am Ziel.");
            EndSession();
        }
    }
}
