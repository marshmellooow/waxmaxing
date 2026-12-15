using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator OpponentFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            EndSession();
            byte[] baseline=File.ReadAllBytes(savePath);
            OpenTrials();
            VerifyShift(OpponentReady(1) && OpponentReady(2) && !lines.Any(l=>l!=null),"Sechs geprüfte Fahrten fehlen");
            for(int i=0;i<Trails.Length;i++)
                VerifyShift(staff[0,i].Score>0 && staff[1,i].Score>staff[0,i].Score,"Schwierigkeit von "+Trails[i].Name);
            for(int who=1;who<=2;who++)
            {
                yield return PadClick(955,122);
                VerifyShift(showEcho && opponent==who,"Renngeistwahl mit dem Controller");
                string name=RivalNames[who];
                yield return GalleryFrame(dir,name+"-Wahl.png",report);
                for(int i=0;i<Trails.Length;i++)
                {
                    yield return CheckStart(i);
                    var other=staff[who-1,i];
                    VerifyShift(opponentLine==other && echo!=null && bestLine==null && echo.Model.name==name,
                        "Fremde Bestmarke");
                    AdvanceSprint(3+(who==1?4.07:2.08));
                    var at=other.At(sprint.Elapsed,out _);
                    VerifyShift(echo.Model.activeSelf && (echo.Model.transform.position-at.Feet).sqrMagnitude<.0001f,
                        "Geist fährt außerhalb der Aufzeichnung");
                    rig.Eye.transform.LookAt(at.Feet+Vector3.up*.92f);
                    yield return new WaitForSecondsRealtime(.18f);
                    yield return GalleryFrame(dir,name+"-Fahrt-"+i+".png",report);
                    SetPage(Page.TrailPause);
                    double stopped=sprint.Elapsed;
                    AdvanceSprint(10);
                    VerifyShift(sprint.Elapsed==stopped && echoPoints==at.Score,"Geist während der Pause");
                    if(i==0) yield return GalleryFrame(dir,name+"-Pause.png",report);
                    SetPage(Page.Game);
                    for(int step=0;step<7;step++)
                    {
                        AdvanceSprint(11.25);
                        var expected=other.At(sprint.Elapsed,out _);
                        VerifyShift(echoPoints==expected.Score && Vector3.Distance(echoFeet,expected.Feet)<.0001f,
                            "Linie oder Zwischenstand");
                    }
                    AdvanceSprint(90);
                    VerifyShift(page==Page.TrailResult && echoPoints==other.Score && !recordBeaten &&
                        lines[i]==null && !File.Exists(TrialPath(i)),"Wertung ohne eigene Fahrt");
                    if(i==0) yield return GalleryFrame(dir,name+"-Ergebnis.png",report);
                    report.AppendLine(name+" · "+Track.Name+" · "+other.Score+" Pkt. · Position, Zwischenstände, Pause und Endstand stimmen.");
                    OpenTrials();
                }
            }
            yield return PadClick(955,122);
            VerifyShift(!showEcho,"Renngeist aus");
            yield return PadClick(862,122);
            VerifyShift(showEcho && opponent==2,"Zurück zu Bruno");
            yield return PadClick(862,122);
            VerifyShift(showEcho && opponent==1,"Zurück zu Leni");
            yield return CheckStart(0);
            var rider=new Rider();
            while(Racing && sprint.Rings<23)
            {
                RideFrame(ref rider);
                if(rider.Since>8 || sprint.Elapsed>55) throw new InvalidDataException("Strecke stockt am Ring "+course);
                yield return null;
            }
            AdvanceSprint(90);
            int score=sprint.Points;
            VerifyShift(score>opponentLine.Score && lines[0].Score==score && recordBeaten && trialSaved,"Sieg gegen Leni");
            yield return GalleryFrame(dir,"Sieg.png",report);
            yield return ReviewFrames(dir,report);
            OpenTrials();
            VerifyShift(lines[0].Score==score && Challenger(0)==staff[0,0],"Getrennte Rekorde");
            yield return GalleryFrame(dir,"Bestzeiten.png",report);
            yield return PadClick(862,122);
            VerifyShift(showEcho && opponent==0 && Challenger(0)==lines[0] &&
                baseline.SequenceEqual(File.ReadAllBytes(savePath)),"Eigene Fahrt oder Kampagne überschrieben");
            report.AppendLine("Echte Fahrsteuerung gegen Leni, Uhr nach 23 Ringen bis zum Ziel vorgespult. Sieg mit "+
                score+" Punkten. Eigene Fahrt separat gespeichert, Kampagne bytegleich.");
        }

        IEnumerator ReviewFrames(string dir,StringBuilder report)
        {
            var before=File.ReadAllBytes(TrialPath(0));
            int revision=field.Revision;
            Vector3 eye=rig.Eye.transform.position;
            float fov=rig.Eye.fieldOfView;
            yield return PadClick(779,480);
            VerifyShift(Reviewing && !filmStopped && !watchRival && filmPosition==0,"Start der Wiederholung");
            VerifyShift(lap.gameObject.activeSelf && homeSplits.Count==sprint.Rings && currentGates.Count==sprint.Rings+1 &&
                otherSplits.Count>0 && homeSplits[0].Gain==160,"Treffer der beiden Rennspuren");
            yield return PadClick(283,651);
            yield return PadClick(456,651);
            yield return PadClick(532,651);
            VerifyShift(filmStopped && Mathf.Approximately(filmPosition,5) && filmSpeed==1,"Pause, Schritt oder halbe Geschwindigkeit");
            Vector3 original=filmRunner.Model.transform.position;
            VerifyShift(Vector3.Distance(original,recording.At(5,out _).Feet)<.01f,"Falsche Position bei 5 s");
            yield return GalleryFrame(dir,"Film-Verfolgung.png",report);
            float next=homeSplits.Skip(5,true);
            yield return PadClick(767,65);
            VerifyShift(filmPosition>5 && Mathf.Abs(filmPosition-next)<.001f,"Anlauf vor dem nächsten Treffer");
            yield return PadClick(508,65);
            VerifyShift(filmPosition<5 && Mathf.Abs(filmPosition-homeSplits.Skip(next,false))<.001f,"Zurück zum letzten Anlauf");
            SeekRun(homeSplits[4].Time+.25f);
            yield return null;
            yield return new WaitForEndOfFrame();
            VerifyShift(framedGate==5 && (lap.transform.position-new Vector3(currentGates[5].x,lap.transform.position.y,
                currentGates[5].y)).sqrMagnitude<.0001f,"Leuchtring am falschen Ort");
            yield return GalleryFrame(dir,"Film-Treffer.png",report);
            SeekRun(5);
            yield return PadClick(662,651);
            VerifyShift(filmView==1 && filmPosition==5,"Seitenkamera verändert die Filmzeit");
            yield return GalleryFrame(dir,"Film-Seite.png",report);
            yield return PadClick(662,651);
            yield return PadClick(811,651);
            VerifyShift(watchRival && filmView==2,"Gegnerkamera");
            yield return GalleryFrame(dir,"Film-Luft.png",report);
            yield return PadClick(713,604);
            VerifyShift(filmPosition>43 && filmPosition<47,"Zeitleiste");
            yield return PadClick(662,651);
            yield return GalleryFrame(dir,"Film-Leni.png",report);
            SeekRun(5);
            // Seeking invalidates the camera and both poses. Wait for their LateUpdate.
            yield return null;
            yield return new WaitForEndOfFrame();
            VerifyShift(framedTime==5 && Vector3.Distance(filmRunner.Model.transform.position,original)<.01f,
                "Rücksprung bei "+framedTime+" s · Soll "+original+", Ist "+filmRunner.Model.transform.position);
            yield return PadClick(973,651);
            VerifyShift(!Reviewing && !trace && !lap.gameObject.activeSelf && !echo.Model.activeSelf && field.Revision==revision &&
                Mathf.Abs(rig.Eye.fieldOfView-fov)<.01f && Vector3.Distance(rig.Eye.transform.position,eye)<.01f &&
                File.ReadAllBytes(TrialPath(0)).SequenceEqual(before),"Rückkehr zur Wertung");
            report.AppendLine("Wiederholung mit Pause, Zeitlupe, drei Kameras, Fahrerwechsel, Zwischenzeiten und Sprüngen zu Treffern geprüft. Wertung, Feld und Kamera bleiben erhalten.");
        }
    }
}
