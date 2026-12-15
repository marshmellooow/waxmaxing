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
        IEnumerator ExpressFrames(string dir,StringBuilder report)
        {
            UnityEngine.Random.InitState(80241);
            showFps=false;
            yield return StartQuarryCheck();
            surface.Flush(); teachPlayer=false;
            if(highScore!=0) throw new InvalidDataException("Bestwert im frischen Profil.");
            ToggleOrders();
            leaf=BookPart.Sprint;
            yield return GalleryFrame(dir,"01-Ausschreibung.png",report);
            StartSprint();
            if(!Racing || page!=Page.Game || !lap || !lap.gameObject.activeSelf)
                throw new InvalidDataException("Kein erreichbarer Start. "+notice);
            var camera=rig.Eye.transform;
            camera.LookAt(raceTarget+Vector3.up*.29f);
            yield return new WaitForSeconds(.3f);
            yield return GalleryFrame(dir,"02-Start.png",report);
            AdvanceSprint(3.9);
            yield return new WaitForSecondsRealtime(.55f);
            if(!radio.ExpressMusic || !radio.ExpressMusic.isPlaying || radio.ExpressMusic.clip.channels!=2 ||
                Mathf.Abs(radio.ExpressMusic.clip.length-90)>.05f || radio.Voice.volume>.001f)
                throw new InvalidDataException("Eilschicht-Musik oder Überblendung fehlt.");
            var beforePause=radio.Voice.time;
            var restingTitle=radio.CurrentTitle;
            ToggleOrders(); double check=sprint.Elapsed;
            yield return new WaitForSecondsRealtime(.3f);
            if(radio.ExpressMusic.isPlaying) throw new InvalidDataException("Eilschicht-Musik läuft im Pausenmenü.");
            if(radio.Voice.isPlaying || radio.Voice.volume>.001f || Mathf.Abs(radio.Voice.time-beforePause)>.08f)
                throw new InvalidDataException("Ein anderes Lied schiebt sich in die Rennpause.");
            AdvanceSprint(20);
            if(check!=sprint.Elapsed) throw new InvalidDataException("Zeitverlust im Buch.");
            ToggleOrders();
            yield return GalleryFrame(dir,"03-Ring.png",report);
            var body=rig.GetComponent<CharacterController>(); body.enabled=false;
            int attempts=0;
            while(sprint.Rings<20 && attempts++<30)
            {
                var target=raceTarget;
                var dirTo=target-rig.transform.position;
                var v=Vector3.ProjectOnPlane(dirTo,Vector3.up).normalized;
                var feet=target-v*.89f;
                feet.y=FindGround(feet.x,feet.z)+.04f;
                rig.transform.SetPositionAndRotation(feet,Quaternion.LookRotation(v));
                camera.localPosition=Vector3.up*1.52f;
                camera.LookAt(target);
                Send(Act.Cut,0);
                if(!Racing) throw new InvalidDataException("Runde brach beim Ring ab. "+notice);
                AdvanceSprint(1.81);
                if(attempts==1 || attempts==8)
                {
                    camera.LookAt(raceTarget);
                    yield return new WaitForSeconds(.16f);
                    AdvanceSprint(0);
                    yield return GalleryFrame(dir,"04-Serie-"+attempts+".png",report);
                }
                yield return new WaitForSeconds(.129f);
            }
            if(sprint.Rings<20 || sprint.Points!=9000 || sprint.Longest<20 || ExpressShift.Medal(sprint.Points)!=3)
                throw new InvalidDataException("Abweichende Wertung "+sprint.Rings+"/"+sprint.Points+" / "+notice);
            AdvanceSprint(60);
            if(!sprint.Finished || highScore!=9000 || !recordBeaten || lap.gameObject.activeSelf)
                throw new InvalidDataException("Abschluss der Runde fehlerhaft.");
            int old=sprint.Points;
            yield return new WaitForSeconds(.719f);
            if(!radio.Voice.isPlaying || radio.Voice.volume<=.1f || radio.ExpressMusic.isPlaying)
                throw new InvalidDataException("Werksradio nach Eilschicht nicht wieder hörbar.");
            if(radio.CurrentTitle!=restingTitle || Mathf.Abs(radio.Voice.time-beforePause) > 1.65f)
                throw new InvalidDataException("Nach dem Rennen war die Stelle im Lied verloren.");
            report.AppendLine("Musikpause ohne Titelwechsel. "+restingTitle+" läuft nach der Eilschicht an derselben Stelle weiter.");
            yield return GalleryFrame(dir,"05-Gold.png",report);
            ToggleOrders();
            yield return GalleryFrame(dir,"06-Ergebnis.png",report);
            ToggleOrders();
            StartSprint();
            if(!Racing || sprint.Points!=0 || sprint.Combo!=0) throw new InvalidDataException("Neustart.");
            AdvanceSprint(94);
            if(recordBeaten || highScore!=old) throw new InvalidDataException("Schwächere Runde überschreibt Rekord.");
            EndSession();
            yield return StartQuarryCheck();
            if(highScore!=old || Racing || lap || sprint!=null || economy.Get(net.LocalPlayerId).Inventory<=0 || !CanWear(RaceHat))
                throw new InvalidDataException("Bestwert oder Ladung nach Neustart verloren.");
            report.AppendLine("Eilschicht, 20 Treffer in "+attempts+" Schnitten, "+old+" Punkte und Gold. Simulierte Laufzeit, echte Werkzeugeingaben über das Kommandoformat. Pause, Wiederholung, Rekord und Ladung nach Neustart geprüft.");
            EndSession();
        }
    }
}
