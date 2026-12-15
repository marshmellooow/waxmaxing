using System;
using System.Collections;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using PadKey=WaxMaxing.Play.WorkshopPad.Key;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator ProofPress(Vector2 screen,bool down)
        {
            yield return null;
            padCursor=screen;cursorStarted=true;
            gamepad.Sample(new WorkshopPad.State{Buttons=down?(ushort)PadKey.A:(ushort)0},true,false);
            PadCursorStep(.0333f);
            yield return null;
        }

        IEnumerator PadClick(float x,float y)
        {
            // A capture returns after LateUpdate. Begin the press on the next
            // Update so the down and up edges each get a complete repaint.
            yield return null;
            padCursor=new Vector2(x,y);
            cursorStarted=true;
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.A},true,false);
            PadCursorStep(.0333f);
            yield return null;
            gamepad.Sample(default,true,false);
            PadCursorStep(.0333f);
            yield return null;
        }

        IEnumerator GamepadFrames(string dir,StringBuilder report)
        {
            if(!proofTarget) throw new InvalidDataException("Der Controller-Menütest benötigt den internen Bildspeicher.");
            showFps=false;
            yield return null;
            if(Marshal.SizeOf<WorkshopPad.State>()!=16) throw new InvalidDataException("XInput-Datenformat.");
            gamepad.Sample(new WorkshopPad.State{LX=1980,RY=3351},false,false);
            if(gamepad.Active || gamepad.Move!=Vector2.zero || gamepad.Look!=Vector2.zero)
                throw new InvalidDataException("Drift in der Totzone.");
            gamepad.Sample(new WorkshopPad.State{LX=-32768,RY=32767,Buttons=(ushort)PadKey.A,R=140},false,false);
            var motion=new WorkerRig.Motion(); gamepad.Apply(ref motion,.031f);
            if(motion.Move.x>-.98f || !motion.Jump || !motion.Burn || Mathf.Abs(motion.Look.y)<.2f ||
                !gamepad.Action("Work") || ActionHint("Work")!="RT") throw new InvalidDataException("Achse oder Trigger.");
            gamepad.Sample(new WorkshopPad.State{R=67},false,false);
            if(!gamepad.Held(PadKey.RT) || gamepad.Action("Work")) throw new InvalidDataException("RT wiederholt beim Halten.");
            gamepad.Sample(new WorkshopPad.State{R=34},false,false);
            if(!gamepad.Release(PadKey.RT)) throw new InvalidDataException("RT blieb hängen.");
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)(PadKey.Select|PadKey.Down)},false,false);
            if(!gamepad.Action("PlacePad") || gamepad.Action("Dispatch"))
                throw new InvalidDataException("Mehrfachbelegung der Richtungstaste.");
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)(PadKey.Select|PadKey.Y)},false,false);
            VerifyShift(gamepad.Action("Garage") && !gamepad.Action("Orders"),"Fuhrpark verwechselt Gussbuch");
            gamepad.Sample(default,false,true);
            if(gamepad.Active) throw new InvalidDataException("Kein Wechsel zur Maus.");
            gamepad.Sample(new WorkshopPad.State{LX=32767},true,false);
            PadCursorStep(.033f);
            if(padCursor.x<=640) throw new InvalidDataException("Keine Cursorbewegung.");
            gamepad.Sample(default,true,false); PadCursorStep(.0333f);
            padCursor=new Vector2(155,626);
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.A},true,false);
            PadCursorStep(.0333f);
            yield return null;
            padCursor=new Vector2(628,288);
            gamepad.Sample(default,true,false);
            PadCursorStep(.0333f);
            yield return null;
            if(page!=Page.Title) throw new InvalidDataException("Loslassen neben der Taste löst einen Klick aus.");
            yield return PadClick(155,626);
            if(page!=Page.Settings) throw new InvalidDataException("Einstellungen mit A nicht erreicht. "+page+" / "+padCursor+" / "+padClick);
            yield return PadClick(924,170);
            if(settingsTab!=4) throw new InvalidDataException("Controller-Tab nicht erreicht. "+settingsTab);
            yield return GalleryFrame(dir,"01-Controller.png",report);
            yield return PadClick(846,282);
            if(ShiftPrefs.GetFloat("pad.speed",0)<2.05f) throw new InvalidDataException("Blickregler wurde nicht verschoben.");
            yield return PadClick(901,332);
            if(ShiftPrefs.GetInt("pad.invert")!=1) throw new InvalidDataException("Blickumkehr nicht übernommen.");
            yield return PadClick(901,332);
            ShiftPrefs.DeleteKey("pad.speed");
            if(ShiftPrefs.GetInt("pad.invert")!=0) throw new InvalidDataException("Schalter nicht zurückgesetzt.");
            for(int i=0;i<9;i++)
            {
                padCursor=new Vector2(740,374);
                gamepad.Sample(new WorkshopPad.State{RY=-32767},true,false);
                PadCursorStep(.041f);
                yield return null;
            }
            if(settingsScroll.y<40) throw new InvalidDataException("Scrollen mit dem rechten Stick. "+settingsScroll);
            yield return GalleryFrame(dir,"02-Belegung.png",report);
            yield return PadClick(360,627);
            if(settingsScroll.y>.5f) throw new InvalidDataException("Zurück zu den Controller-Einstellungen.");
            yield return PadClick(520,627);
            if(settingsScroll.y<205) throw new InvalidDataException("Tastenbelegung über die untere Schaltfläche.");
            yield return PadClick(360,627);
            report.AppendLine("Controller-Tastenliste mit Stick und beiden Schaltflächen bis zum letzten Eintrag und zurück durchlaufen.");
            yield return PadClick(906,630);
            if(page!=Page.Title) throw new InvalidDataException("Einstellungen schließen. "+page+" / "+back+" / "+padCursor+" / "+padClick);
            yield return PadClick(249,454);
            if(page!=Page.Lobby) throw new InvalidDataException("Koop-Auswahl mit dem Controller.");
            if(!relayLobby) throw new InvalidDataException("Online-Reiter beim ersten Öffnen.");
            yield return PadClick(173,323);
            yield return PadClick(565,331);
            yield return PadClick(565,454);
            yield return PadClick(562,518);
            yield return PadClick(722,518);
            if(address!="17.0") throw new InvalidDataException("Adressfeld der Direktschicht. "+address);
            yield return PadClick(618,598);
            if(address!="17.") throw new InvalidDataException("Letzte Stelle löschen.");
            yield return PadClick(359,323);
            yield return PadClick(548,414);
            if(!relayLobby || address!="C") throw new InvalidDataException("Zeichentafel für Einladungscodes. "+address);
            yield return GalleryFrame(dir,"02b-Einladung.png",report);
            yield return PadClick(821,596);
            if(address!="") throw new InvalidDataException("Code löschen.");
            yield return PadClick(199,590);
            if(page!=Page.Title) throw new InvalidDataException("Koop-Menü verlassen.");
            yield return PadClick(250,508);
            if(page!=Page.Trails) throw new InvalidDataException("Zeitrennen öffnen.");
            yield return PadClick(337,500);
            float limit=Time.realtimeSinceStartup+30;
            while(page==Page.Loading && Time.realtimeSinceStartup<limit) yield return null;
            if(!trial || !Racing || page!=Page.Game) throw new InvalidDataException("Kesselrunde mit A starten.");
            AdvanceSprint(3.21);
            rig.FaceFirstCut(new Vector3(3.125f,0,.625f));
            gamepad.Sample(new WorkshopPad.State{R=131},false,false);
            ReadWorkKeys();
            yield return new WaitForSeconds(.59f);
            gamepad.Sample(default,false,false);
            ReadWorkKeys();
            if(field.Revision<1) throw new InvalidDataException("RT schneidet kein Wachs.");
            yield return GalleryFrame(dir,"03-Trigger.png",report);
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.Menu},false,false);
            TrialInput();
            if(page!=Page.TrailPause) throw new InvalidDataException("Menü öffnet keine Pause.");
            gamepad.Sample(default,true,false);
            gamepad.Sample(new WorkshopPad.State{Buttons=(ushort)PadKey.B},true,false);
            TrialInput();
            if(page!=Page.Game) throw new InvalidDataException("B setzt die Runde nicht fort.");
            gamepad.Clear(); EndSession();
            report.AppendLine("Simulierte XInput-Zustände in einem Windows-Player. Ruhezone, beide Sticks, A-Klick, Regler, Blickumkehr, Scrollen, Triggerhysterese, Zweitbelegung, Einstellungsmenü, Streckenstart, echter Werkzeugkontakt, Pause, Rückkehr und Gerätewechsel geprüft. Kein physischer Controller und keine Vibration ausgelöst.");
        }
    }
}
