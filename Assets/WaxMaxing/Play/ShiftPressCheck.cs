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
        IEnumerator PressFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            if(!proofTarget || !GoldEnabled) throw new InvalidDataException("Padprüfung braucht eine gerenderte Goldschicht.");
            teachPlayer=false;
            var id=net.LocalPlayerId;
            var me=economy.Get(id);
            // Set up an established workshop in the temporary profile. All pad
            // operation, shipping, pickup and saving below use actual game actions.
            for(int i=0;i<40;i++) { economy.CreditWax(id,0,24000); economy.Deposit(id); economy.Tick(20000); }
            for(int i=2;i<18;i++) economy.PickBlossoms(id,i,7);
            if(!economy.Buy(id,UpgradeId.Pad1) || economy.Stamps<Economy.PadFreightStamps)
                throw new InvalidDataException("Abbau-Pad oder Talpost gesperrt.");
            var controller=rig.GetComponent<CharacterController>(); controller.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(3.83f,.04f,-.41f),Quaternion.identity);
            var cam=rig.Eye.transform;
            cam.localPosition=Vector3.up*1.52f;
            cam.LookAt(new Vector3(3.83f,0,1.14f));
            var pad=economy.Pads[0];
            GoldFrame(); RefreshDig(); PressKey(rig.transform.position);
            yield return new WaitForSeconds(.83f);
            if(!pad.Placed) throw new InvalidDataException("Abbau-Pad ließ sich nicht aufsetzen. "+notice);
            var anchor=PadFoot(pad);
            int steps=0;
            while(pad.Stored<economy.PadCapacity*.63f && steps++<200)
            {
                TickPads(250); RefreshDig();
                yield return null;
            }
            int amount=pad.Stored;
            long total=economy.Delivered;
            long extracted=economy.Extracted(0);
            if(economy.PadDispatchAmount(id,0)!=amount || amount==0) throw new InvalidDataException("Kein Paket im Pad. "+amount);
            galleryCloseup=true; rig.ShowHands(false);
            cam.position=anchor+new Vector3(.62f,.72f,.81f);
            cam.LookAt(anchor+Vector3.up*.21f);
            yield return GalleryFrame(dir,"01-Thermopresse.png",report);
            galleryCloseup=false; rig.ShowHands(true);
            rig.transform.position=new Vector3(3.23f,.04f,-.43f);
            cam.localPosition=Vector3.up*1.52f; cam.LookAt(anchor+Vector3.up*.31f);
            noticeUntil=0; ToggleOrdersKey(true);
            yield return GalleryFrame(dir,"02-Karte.png",report);
            // Activate the marker using the same gamepad pointer as in a real menu.
            var pin=CheckPin(Sign.Pad,0);
            yield return PadClick(pin.x,pin.y);
            if(!chartPresses || padMarker!=0 || !waypoint.HasValue) throw new InvalidDataException("Pad auf der Karte verfehlt.");
            yield return GalleryFrame(dir,"03-Verladung.png",report);
            yield return PadClick(atlasSide.x+115,atlasSide.y+380);
            gamepad.Clear();
            if(page!=Page.Game || pad.Stored>0 || !pad.Placed || economy.Queued!=amount || economy.Delivered!=total+amount ||
                economy.Extracted(0)!=extracted || me.Inventory!=0 || me.Momentum!=0)
                throw new InvalidDataException("Bestellung fehlerhaft. "+page+" / "+pad.Stored+" / "+economy.Queued+" / "+notice);
            RefreshDig(); GoldFrame();
            if(economy.Queued!=amount || economy.Delivered!=total+amount) throw new InvalidDataException("Doppelter Versand.");
            cam.LookAt(anchor+Vector3.up*1.18f);
            yield return new WaitForSeconds(.21f);
            yield return GalleryFrame(dir,"04-Abholung.png",report);
            Send(Act.DispatchPad,0);
            if(economy.Queued!=amount || economy.Delivered!=total+amount) throw new InvalidDataException("Doppelter Versand nach Beleg.");
            int count=0;
            while(pad.Stored==0 && count++<25) TickPads(250);
            if(pad.Stored==0) throw new InvalidDataException("Pad nahm die Arbeit nicht wieder auf.");
            int remains=pad.Stored;
            RefreshDig();
            cam.LookAt(PadWorld(pad)); PressKey(rig.transform.position);
            if(pad.Placed || pad.Stored!=0 || me.Inventory!=remains) throw new InvalidDataException("Restladung beim Abholen verloren. "+notice);
            RefreshDig();
            if(waypoint.HasValue) throw new InvalidDataException("Markierung blieb am abgebauten Pad hängen.");
            controller.enabled=true; EndSession();
            yield return StartQuarryCheck();
            if(economy.Pads[0].Stored!=0 || economy.Pads[0].Placed || economy.Queued!=amount ||
                economy.Delivered!=total+amount || economy.Get(id).Inventory!=remains)
                throw new InvalidDataException("Versand und Restladung nach dem Laden falsch.");
            report.AppendLine("Pad über "+steps+" Viertelsekunden mit echtem Abbau gefüllt. "+amount+
                " mWU unmittelbar an den Ofen, erneuter Versand abgelehnt. Pad mit "+remains+
                " mWU Restladung geborgen. Kartenklick, Wegpunkt und erneutes Laden geprüft.");
            EndSession();
        }
    }
}
