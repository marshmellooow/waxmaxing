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
        IEnumerator CreateManagedSlot(int number)
        {
            VerifyShift(page==Page.Quarries && NextQuarryNumber()==number,"Nächster freier Platz "+number);
            yield return PadClick(489,614);
            float timeout=Time.realtimeSinceStartup+30;
            while(page==Page.Loading && Time.realtimeSinceStartup<timeout) yield return null;
            VerifyShift(page==Page.Title && lease==null && !playing && !owner && quarryNumber==number &&
                savePath==QuarryPath(number) && File.Exists(savePath) && GameSave.Load(savePath).Game.HostId==net.LocalPlayerId,
                "Neues Revier für Solo und Koop vor dem ersten Start speichern · "+notice);
            gamepad.Clear(); noticeUntil=0;
        }

        IEnumerator AskManagedSlot(int number)
        {
            VerifyShift(page==Page.Quarries && browsing==number && sketch!=null && removal==null,"Ausgewähltes Revier "+number);
            yield return PadClick(933,108);
            VerifyShift(removal!=null && removal.Slot==number,"Löschabfrage "+number);
        }

        IEnumerator ScrollManagedSlots()
        {
            VerifyShift(VisibleQuarryRows(30,336,4096)==(0,6) && VisibleQuarryRows(30.5f,336,4096)==(0,7) &&
                VisibleQuarryRows(51,336,4096)==(1,7) && VisibleQuarryRows(4096*61-336,336,4096)==(4090,4096),
                "Angeschnittene Reviere und Abstände am Rand der Liste");
            foreach(int slot in new[]{2,3,4,7,9,16,24,90,900,int.MaxValue}) File.Copy(savePath,QuarryPath(slot));
            OpenQuarries();
            yield return WaitForFolio(1);
            VerifyShift(quarryRows.Count==11 && NextQuarryNumber()==6,"Testschicht 5 belegt einen Platz ohne eigene Zeile");

            var point=new Vector2(370,300);
            yield return ProofPress(point,true);
            quarryScroll.y=61;
            yield return ProofPress(point,false);
            VerifyShift(browsing==1,"Scrollen beim Drücken darf das nachgerückte Revier nicht auswählen");
            yield return ProofPress(point,true);
            quarryScroll.y=122;
            yield return ProofPress(new Vector2(370,239),false);
            yield return WaitForFolio(3);

            quarryScroll.y=40;
            yield return ProofPress(new Vector2(370,547),true);
            quarryScroll.y=61;
            yield return ProofPress(new Vector2(270,614),false);
            VerifyShift(page==Page.Quarries && browsing==3,"Die siebte sichtbare Zeile darf nicht Zurück auslösen");
            quarryScroll.y=40;
            yield return PadClick(370,547);
            yield return WaitForFolio(16);
            quarryScroll.y=4096*61;
            yield return PadClick(370,520);
            yield return WaitForFolio(int.MaxValue);
            yield return AskManagedSlot(int.MaxValue);
            yield return PadClick(935,613);
            VerifyShift(!File.Exists(QuarryPath(int.MaxValue)) && File.Exists(QuarryPath(900)) && quarryRows.Count==10,
                "Nur das letzte Revier löschen und die Liste neu aufbauen");
            yield return WaitForFolio(1);
            SetPage(Page.Title);
        }

        IEnumerator SaveSlotsFrames(string dir,StringBuilder report)
        {
            var sandbox=Path.GetFullPath(Path.Combine(Application.temporaryCachePath,"Bildtest"))+Path.DirectorySeparatorChar;
            VerifyShift(visualCheck && proofTarget && Stage>=6 && AudioListener.volume==0 && !playing && page==Page.Title &&
                Path.GetFullPath(profile).StartsWith(sandbox,StringComparison.OrdinalIgnoreCase),
                "Die Löschprüfung darf nur in einem isolierten Bildtest laufen.");
            UnityEngine.Random.InitState(612152);
            showFps=false;
            OpenQuarries();
            VerifyShift(quarrySaves.Count==0 && quarryNumber==1,"Leeres Testprofil erwartet");
            yield return GalleryFrame(dir,"01-Leer.png",report);
            yield return CreateManagedSlot(1);
            string first=savePath;
            int firstSeed=GameSave.Load(first).Seed;
            yield return StartQuarryCheck();
            OpenQuarries();
            VerifyShift(playing && page==Page.Game && owner && lease!=null && firstSeed==field.Seed,
                "Keine Revierverwaltung in einer laufenden Schicht");
            economy.CreditWax(net.LocalPlayerId,0,2643);
            EndSession();
            var primary=File.ReadAllBytes(first);
            var backup=File.ReadAllBytes(first+".bak");
            var identity=Path.Combine(profile,"coop-profile.key");
            var key=File.ReadAllBytes(identity);
            File.Copy(first,first+".probe");
            File.Copy(first,first+".probe.bak");
            File.Copy(first,first+".vor-fuhrpark");
            File.WriteAllText(first+".notiz","Keep");
            OpenQuarries();
            VerifyShift(quarryRows.Count==1 && quarryRows[0]==1,"Erstes Revier ohne weitere Spielstände");
            yield return WaitForFolio(1);
            yield return CreateManagedSlot(2);
            string second=savePath;
            byte[] keep=File.ReadAllBytes(second);
            VerifyShift(GameSave.Load(second).Seed!=firstSeed && GameSave.Load(second).Game.Get(net.LocalPlayerId).Inventory==0,
                "Die zweite Welt braucht einen eigenen Startwert und eine leere Tasche.");
            var damaged=QuarryPath(3);
            File.WriteAllBytes(damaged,new byte[]{3});
            File.Copy(second,QuarryPath(4)+".bak");
            File.Copy(second,QuarryPath(5)+".probe.bak");
            File.Copy(second,Path.Combine(Path.GetDirectoryName(second),"06.wax"));
            var written=File.GetLastWriteTimeUtc(second);
            File.Copy(second,second+".bak");
            File.SetLastWriteTimeUtc(second+".bak",written.AddSeconds(3).AddTicks(1));
            ScanQuarries();
            VerifyShift(quarrySaves[2]==File.GetLastWriteTimeUtc(second+".bak") &&
                testSlots.Contains(5) && !quarrySaves.ContainsKey(5),"Neuere Sicherung und Testschicht ohne eigene Zeile");
            File.SetLastWriteTimeUtc(second+".bak",written.AddSeconds(-3));
            OpenQuarries();
            VerifyShift(quarrySaves[2]==written && NextQuarryNumber()==6,"Hauptstand wieder neuer, 06.wax belegt Platz 6 nicht");
            yield return WaitForFolio(2);
            yield return PadClick(370,237);
            yield return WaitForFolio(1);
            yield return GalleryFrame(dir,"02-Verwaltung.png",report);
            yield return AskManagedSlot(1);
            yield return GalleryFrame(dir,"03-Bestaetigung.png",report);
            yield return PadClick(324,611);
            VerifyShift(removal==null && browsing==1 && File.ReadAllBytes(first).SequenceEqual(primary) &&
                File.ReadAllBytes(first+".bak").SequenceEqual(backup),"Abbruch unangetastet");
            yield return AskManagedSlot(1);
            using(new FileStream(first+".session",FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                yield return PadClick(935,613);
            VerifyShift(page==Page.Quarries && removal==null && File.ReadAllBytes(first).SequenceEqual(primary) &&
                File.ReadAllBytes(first+".bak").SequenceEqual(backup),"Revier einer anderen Sitzung geschützt");
            SelectFolio(3);
            yield return WaitForFolio(3,true);
            yield return AskManagedSlot(3);
            File.WriteAllBytes(damaged,new byte[]{3,4});
            yield return PadClick(935,613);
            VerifyShift(File.ReadAllBytes(damaged).Length==2,"Austausch seit Bestätigung erkennen");
            SelectFolio(3);
            yield return WaitForFolio(3,true);
            File.WriteAllBytes(damaged,new byte[]{3,4,5});
            yield return PadClick(933,108);
            VerifyShift(removal==null && browsing==2 && File.ReadAllBytes(damaged).Length==3,
                "Keine Löschabfrage für eine veraltete Vorschau");
            SelectFolio(3);
            yield return WaitForFolio(3,true);
            noticeUntil=0;
            yield return AskManagedSlot(3);
            yield return GalleryFrame(dir,"04-Lesefehler.png",report);
            yield return PadClick(935,613);
            VerifyShift(!File.Exists(damaged) && quarryNumber==2,"Beschädigten Spielstand gezielt löschen");
            SelectFolio(4);
            yield return WaitForFolio(4);
            VerifyShift(sketch.Recovered && !File.Exists(QuarryPath(4)),"Nur Sicherung verfügbar");
            yield return AskManagedSlot(4);
            yield return PadClick(935,613);
            VerifyShift(!File.Exists(QuarryPath(4)+".bak") && quarryNumber==2,"Sicherung ohne Hauptdatei löschen");
            yield return WaitForFolio(2);
            yield return AskManagedSlot(2);
            yield return PadClick(935,613);
            VerifyShift(!File.Exists(second) && quarryNumber==1 && savePath==first &&
                File.ReadAllBytes(first).SequenceEqual(primary) && File.ReadAllBytes(first+".bak").SequenceEqual(backup) &&
                GameSave.Load(first).Game.Get(net.LocalPlayerId).Inventory==2643,"Nach Löschen des aktuellen Reviers zum verbliebenen wechseln");
            yield return WaitForFolio(1);
            noticeUntil=0;
            yield return AskManagedSlot(1);
            yield return GalleryFrame(dir,"05-Letztes-Revier.png",report);
            yield return PadClick(935,613);
            VerifyShift(!File.Exists(first) && !File.Exists(first+".bak") && !File.Exists(first+".probe") &&
                !File.Exists(first+".probe.bak") && !File.Exists(first+".vor-fuhrpark") && File.ReadAllText(first+".notiz")=="Keep" &&
                quarrySaves.Count==0 && quarryNumber==1 && browsing==1 && !previewMap && sketch==null &&
                key.SequenceEqual(File.ReadAllBytes(identity)) && keep.SequenceEqual(File.ReadAllBytes(QuarryPath(5)+".probe.bak")),
                "Nur Revierdateien, Testschicht und Sicherungen löschen");
            yield return CreateManagedSlot(1);
            VerifyShift(firstSeed!=GameSave.Load(first).Seed && !File.Exists(first+".bak") &&
                !File.Exists(first+".probe") && !File.Exists(second) && !keep.SequenceEqual(File.ReadAllBytes(first)),
                "Freigewordener Platz enthält keine frühere Schicht");
            yield return ScrollManagedSlots();
            report.AppendLine("Spielstandverwaltung mit Testprofil. Frische Reviere für Solo und Koop, gezieltes Löschen, " +
                "Abbruch, Sitzungsschutz, Dateiaustausch, Lesefehler, Sicherung ohne Hauptstand, Testschicht, " +
                "letzter Platz, Neuanlage und Scrollen bei gedrückter Taste geprüft. Koop-Identität und fremde Dateien unverändert.");
            gamepad.Clear();
        }
    }
}
