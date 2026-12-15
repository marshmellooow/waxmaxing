using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;
using Watch=System.Diagnostics.Stopwatch;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static string Readout(double[] times)
        {
            Array.Sort(times);
            return string.Format(CultureInfo.InvariantCulture,"Median {0:F2} ms, Maximum {1:F2} ms",
                times[times.Length/2],times[times.Length-1]);
        }
        IEnumerator SaveFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(Application.temporaryCachePath.Replace('\\','/')==
                Path.GetFullPath(Path.Combine(profile,"../..")).Replace('\\','/'),"Nur Testprofile");
            VerifyShift(!trial && playing && owner && economy.Phase==5 && field.Revision>1000,"Großes Revier fehlt");
            var watch=new Watch();
            var id=net.LocalPlayerId;
            var a=economy.Get(id);
            if(a.Inventory>0)
            {
                economy.Tick(90000); economy.Deposit(id); economy.Tick(90000);
            }
            byte[] baseline=field.Capture();
            int revision=field.Revision;
            yield return null;
            var encode=new double[11];
            var store=new double[11];
            var enqueue=new double[11];
            VerifyShift(Save(),"Speichern vorbereiten");
            for(int i=0;i<encode.Length;i++)
            {
                watch.Restart();
                byte[] bytes=field.Capture();
                watch.Stop(); encode[i]=watch.Elapsed.TotalMilliseconds;
                VerifyShift(bytes.SequenceEqual(baseline),"Revierdaten variieren");
                watch.Restart();
                bool ok=Save();
                watch.Stop(); store[i]=watch.Elapsed.TotalMilliseconds;
                VerifyShift(ok,"Sicherung");
                yield return null;
                saveAt=0;
                watch.Restart();
                StepAutosave();
                watch.Stop(); enqueue[i]=watch.Elapsed.TotalMilliseconds;
                VerifyShift(saving!=null,"Automatischer Auftrag fehlt");
                while(!saving.IsCompleted) yield return null;
                StepAutosave();
                VerifyShift(saving==null && !saveError && savedAt>=0,"Automatische Sicherung nicht bestätigt");
            }
            report.AppendLine("Spielstand mit "+revision+" Änderungen, "+baseline.Length+" Byte Weltzustand, je elf Messungen im Player. Wachs komprimieren · "+
                Readout(encode)+". Gesamter synchroner Speicherpfad inklusive Komprimierung und Rücklesen · "+Readout(store)+".");
            report.AppendLine("Automatisches Speichern, nur Hauptthread inklusive Feld und Konten · "+Readout(enqueue)+".");
            var read=GameSave.Load(savePath);
            VerifyShift(!read.FromBackup && baseline.SequenceEqual(read.World),"Gespiegelter Stand");
            var mirrored=WaxField.Restore(read.World);
            chartSource=null;
            watch.Restart(); PrepareChart(); watch.Stop();
            double fullMap=watch.Elapsed.TotalMilliseconds;
            int before=a.Inventory;
            saveAt=0; StepAutosave();
            VerifyShift(saving!=null,"Automatischer Erststand fehlt");
            for(int i=0;i<4;i++)
            {
                var feet=new Vector3(CrewLane(i,2),.05f,-.46f);
                if(!CrewAim(a,feet,7,4,out var aim)) continue;
                rig.GetComponent<CharacterController>().enabled=false;
                rig.transform.SetPositionAndRotation(feet,Quaternion.identity);
                rig.Eye.transform.LookAt(aim);
                Equip(4); Send(Act.Cut,4);
                yield return new WaitForSecondsRealtime(.137f);
            }
            VerifyShift(field.Revision>revision && a.Inventory>0,"Änderung an der Wachskante");
            mapRefresh=0;
            watch.Restart(); PrepareChart(); watch.Stop();
            double patchMap=watch.Elapsed.TotalMilliseconds;
            VerifyShift(repaints>0 && repaints<chartTiles.Length/2,"Keine lokale Kartenänderung");
            var patched=(float[])elevations.Clone();
            for(int j=0;j<ChartHeight;j++)
            for(int i=0;i<ChartWidth;i++)
                elevations[i+ChartWidth*j]=FindGround((i+.5f)*100/ChartWidth,(j+.5f)*60/ChartHeight);
            VerifyShift(patched.SequenceEqual(elevations),"Gelände nach Teilaktualisierung abweichend");
            report.AppendLine("Revierkarte nach vier Schnitten · "+repaints+" von "+chartTiles.Length+
                " Flächen aktualisiert. "+patchMap.ToString("0.00",WorkshopCulture)+" ms, voller Neuaufbau "+
                fullMap.ToString("0.00",WorkshopCulture)+" ms. Alle "+patched.Length+" Bildpunkte übereinstimmend.");
            VerifyShift(Save() && saving==null,"Aktueller Stand");
            var now=GameSave.Load(savePath);
            var prior=GameSave.Load(savePath+".bak");
            VerifyShift(prior.Game.Get(id).Inventory==before && prior.World.SequenceEqual(baseline) && mirrored.Capture().SequenceEqual(prior.World) &&
                !now.World.SequenceEqual(prior.World) && now.World.SequenceEqual(field.Capture()) &&
                WaxField.Restore(now.World).Capture().SequenceEqual(now.World) &&
                now.Game.Get(id).Inventory==a.Inventory,"Wiederanlauf");
            File.WriteAllText(savePath,"Absichtlich beschädigte Kopie im Prüfprofil");
            var fallback=GameSave.Load(savePath);
            VerifyShift(fallback.FromBackup && fallback.World.SequenceEqual(baseline),"Sicherungsdatei");
            VerifyShift(Save() && now.World.SequenceEqual(GameSave.Load(savePath).World) &&
                baseline.SequenceEqual(GameSave.Load(savePath+".bak").World),"Wiederherstellung");
            report.AppendLine("Echte Folgeschnitte, geänderter Hauptstand, bytegleicher Vorzustand, absichtlich defekte Kopie und Erhalt der letzten gültigen Sicherung bestätigt.");
            EndSession();
        }
    }
}
