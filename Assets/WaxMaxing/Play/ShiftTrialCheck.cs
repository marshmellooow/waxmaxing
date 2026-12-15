using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator CheckStart(int index)
        {
            BeginTrial(index);
            float limit=Time.realtimeSinceStartup+35;
            while(page==Page.Loading && Time.realtimeSinceStartup<limit) yield return null;
            if(page!=Page.Game || !Racing || !trial || !playing || lease!=null || selected!=Track.Tool)
                throw new InvalidDataException("Streckenstart fehlgeschlagen. "+notice);
            surface.Flush();
            yield return null;
        }

        IEnumerator TrialFrames(string dir,StringBuilder report)
        {
            UnityEngine.Random.InitState(80241);
            showFps=false;
            yield return StartQuarryCheck();
            EndSession();
            byte[] baseline=File.ReadAllBytes(savePath);
            OpenTrials();
            if(lines.Any(x=>x!=null)) throw new InvalidDataException("Fremde Bestmarke.");
            yield return GalleryFrame(dir,"01-Streckenauswahl.png",report);
            var controller=rig.GetComponent<CharacterController>();
            var camera=rig.Eye.transform;
            for(int i=0;i<Trails.Length;i++)
            {
                yield return CheckStart(i);
                var a=economy.Get(net.LocalPlayerId);
                int revision=field.Revision;
                Send(Act.Cut,selected);
                if(revision!=field.Revision || sprint.Points!=0) throw new InvalidDataException("Frühstart.");
                if(i==0)
                {
                    yield return new WaitForSeconds(.46f);
                    AdvanceSprint(.46);
                    yield return GalleryFrame(dir,"02-Kesselrunde.png",report);
                }
                AdvanceSprint(3.1);
                int normalRate=Application.targetFrameRate,normalSync=QualitySettings.vSyncCount;
                PaceWindow(false);
                if(page!=Page.TrailPause || Application.targetFrameRate!=12 || QualitySettings.vSyncCount!=0)
                    throw new InvalidDataException("Hintergrundbetrieb im Zeitrennen.");
                PaceWindow(true);
                if(page!=Page.TrailPause || Application.targetFrameRate!=normalRate || QualitySettings.vSyncCount!=normalSync)
                    throw new InvalidDataException("Rückkehr zur gespeicherten Bildrate.");
                double hold=sprint.Elapsed;
                AdvanceSprint(10);
                if(sprint.Elapsed!=hold) throw new InvalidDataException("Rennpause.");
                if(i==0) yield return GalleryFrame(dir,"03-Pause.png",report);
                SetPage(Page.Game);
                controller.enabled=false;
                int total=Track.Gates.Length+3,tries=0;
                while(sprint.Rings<total && tries++<total+5)
                {
                    var p=raceTarget;
                    var aim=Vector3.ProjectOnPlane(p-rig.transform.position,Vector3.up).normalized;
                    if(aim.sqrMagnitude<.25f) aim=Vector3.forward;
                    var feet=p-aim*(tries>course?.27f:.91f);
                    feet.y=FindGround(feet.x,feet.z)+.05f;
                    rig.transform.SetPositionAndRotation(feet,Quaternion.LookRotation(aim));
                    camera.localPosition=Vector3.up*1.52f;
                    camera.LookAt(p);
                    Send(tries==1?Act.Fan:Act.Cut,selected);
                    AdvanceSprint(2.08);
                    if(a.Inventory!=0 || !Racing) throw new InvalidDataException("Rücktransport.");
                    if(tries==5)
                    {
                        surface.Flush();
                        camera.LookAt(raceTarget);
                        yield return new WaitForSeconds(.17f);
                        AdvanceSprint(.1);
                        yield return GalleryFrame(dir,"04-Rennen-"+(i+1)+".png",report);
                    }
                    yield return new WaitForSeconds(tries==1?.25f:.129f);
                }
                if(sprint.Rings!=total || sprint.Fans!=1 || sprint.Points!=total*500-1000+60)
                    throw new InvalidDataException(Track.Name+" · Ring "+sprint.Rings+"/"+total+", Fächer "+sprint.Fans+", "+sprint.Points+" Punkte. "+raceTarget+" "+notice);
                int score=sprint.Points;
                AdvanceSprint(90);
                if(!trialSaved || page!=Page.TrailResult || !recordBeaten || !Save() || lines[i]?.Score!=score || !CanWear(RaceHat))
                    throw new InvalidDataException("Ergebnis.");
                if(i==0) yield return GalleryFrame(dir,"05-Ergebnis.png",report);
                OpenTrials();
                if(lines[i]?.Score!=score || trial || playing) throw new InvalidDataException("Rekord nach Auswahl.");
                report.AppendLine(Track.Name+" · "+score+" Punkte, "+total+" Ziele in "+tries+" Schnitten, davon ein Fächer. Echte Abbauvorgänge mit gesetzter Position und simulierter Zeit.");
            }
            int top=lines[0].Score;
            if(lines[0].At(.5,out _).Score!=0 || lines[0].At(.6,out _).Score!=160)
                throw new InvalidDataException("Der erste Treffer ab 0,56 s ist nicht dem nächsten 100-ms-Sample zugeordnet.");
            yield return GalleryFrame(dir,"06-Rekorde.png",report);
            yield return CheckStart(0);
            AdvanceSprint(5.2);
            if(echo==null || !echo.Model.activeSelf) throw new InvalidDataException("Rekordgeist nicht sichtbar.");
            if(echoPoints!=160) throw new InvalidDataException("Punktestand des Rekordgeists bei 2,2 s. "+echoPoints);
            camera.LookAt(echo.Model.transform.position+Vector3.up*.83f);
            yield return new WaitForSeconds(.3f);
            yield return GalleryFrame(dir,"07-Geist.png",report);
            AdvanceSprint(90);
            if(recordBeaten || lines[0].Score!=top) throw new InvalidDataException("Schwächerer Versuch.");
            showEcho=false;
            yield return CheckStart(0);
            if(echo!=null || sprint.Points!=0) throw new InvalidDataException("Neustart ohne Geist.");
            SetPage(Page.TrailPause);
            OpenTrials();
            if(!baseline.SequenceEqual(File.ReadAllBytes(savePath)) || File.Exists(RecordPath))
                throw new InvalidDataException("Kampagne oder Eilschicht verändert.");
            string path=TrialPath(0);
            File.Copy(path,path+".bak",true);
            byte[] data=File.ReadAllBytes(path);
            data[data.Length/2]^=127;
            File.WriteAllBytes(path,data);
            if(TrialEcho.Load(path,0,Trails[0].Seed)?.Score!=top || TrialEcho.Load(path,1,Trails[0].Seed)!=null)
                throw new InvalidDataException("Prüfsumme oder Streckenzuordnung.");
            SetPage(Page.Title);
            yield return StartQuarryCheck();
            if(trial || Racing || economy.Get(net.LocalPlayerId).ToolTier!=0 || highScore!=0)
                throw new InvalidDataException("Ausrüstung beim Wechsel.");
            EndSession();
            report.AppendLine("Rekordgeist, Wiederholung, Pause, Prüfsumme, Reservekopie, unabhängige Bestwerte und bytegleicher Spielstand nach Wechsel geprüft.");
        }
    }
}
