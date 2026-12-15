using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator WaitForCup(int seat)
        {
            float limit=Time.realtimeSinceStartup+35;
            while(page==Page.Loading && Time.realtimeSinceStartup<limit) yield return null;
            if(page!=Page.Game || !Racing || !trial || !playing || lease!=null || selected!=Track.Tool ||
               cup==null || cup.Finished!=seat || field.Revision!=0 || economy.Get(net.LocalPlayerId).Momentum!=100 ||
               sprint.Rings!=0 || sprint.Points!=0 || podium)
                throw new InvalidDataException("Startbedingungen im Pokal, Platz "+(seat+1)+", Seite "+page+" · "+notice);
            surface.Flush();
            yield return null;
        }

        IEnumerator CupFrames(string dir,StringBuilder report)
        {
            UnityEngine.Random.InitState(5127);
            showFps=false;
            yield return StartQuarryCheck();
            EndSession();
            byte[] baseline=File.ReadAllBytes(savePath);
            var look=localLook;
            OpenTrials();
            yield return PadClick(799,98);
            if(trialSeats!=4) throw new InvalidDataException("Spielerzahl.");
            yield return GalleryFrame(dir,"01-Pokalwahl.png",report);
            var prior=(WorkerLook[])CupUniforms.Clone();
            for(int i=0;i<8;i++) yield return PadClick(277,609);
            VerifyShift(prior[0].Equals(CupUniforms[0]),"Alle acht Porträts im Pokal");
            for(int seat=0;seat<4;seat++)
            {
                yield return PadClick(277+seat*173,609);
                var chosen=CupUniforms[seat];
                VerifyShift(chosen.Body==prior[seat].Body+1 && chosen.Coat==prior[seat].Coat &&
                    chosen.Hat==prior[seat].Hat && look.Equals(localLook),"Pokalfigur wählen "+seat);
            }
            yield return GalleryFrame(dir,"01-Mannschaft.png",report);
            yield return PadClick(337,500);
            var firstTarget=Vector3.zero;
            int[] targets={2,4,5,3};
            for(int i=0;i<targets.Length;i++)
            {
                yield return WaitForCup(i);
                if(i==0)
                {
                    firstTarget=raceTarget;
                    SetPage(Page.TrailPause);
                    yield return PadClick(632,590);
                    if(!cupExit) throw new InvalidDataException("Abbruch ohne Rückfrage.");
                    yield return GalleryFrame(dir,"02-Rueckfrage.png",report);
                    yield return PadClick(624,540);
                    if(cupExit) throw new InvalidDataException("Rücknahme.");
                    yield return PadClick(624,540);
                    if(page!=Page.Game || sprint.Active) throw new InvalidDataException("Neustart statt Weiterfahren.");
                }
                else if(firstTarget!=raceTarget) throw new InvalidDataException("Abweichende Piste.");
                var rider=new Rider();
                AdvanceSprint(3.12);
                float limit=Time.realtimeSinceStartup+23;
                while(sprint.Rings<targets[i] && Time.realtimeSinceStartup<limit)
                {
                    RideFrame(ref rider);
                    if(i==1 && sprint.Rings==1 && rider.Gate!=course)
                        yield return GalleryFrame(dir,"03-Schichtwechsel.png",report);
                    yield return null;
                }
                if(sprint.Rings!=targets[i]) throw new InvalidDataException("Fahrt "+i);
                AdvanceSprint(99);
                if(page!=Page.TrailResult || cup.Finished!=i+1 || !podium || cup.Run(i)!=sprint ||
                   File.Exists(TrialPath(trailNumber)) || lines[trailNumber]!=null)
                    throw new InvalidDataException("Zwischenstand oder Einzelrekord.");
                report.AppendLine("Spieler "+(i+1)+"   "+sprint.Points+" Punkte   "+sprint.Rings+" Ringe, Serie "+sprint.Longest+".");
                yield return new WaitForSeconds(.97f);
                yield return GalleryFrame(dir,"04-Podium-"+(i+1)+".png",report);
                for(int seat=0;seat<=i;seat++)
                {
                    var mesh=cupCrew[seat].GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
                    var expected=Resources.Load<GameObject>("WorkerModels/"+WorkerLook.Models[CupUniforms[seat].Body]);
                    VerifyShift(mesh==expected.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh,
                        "Gewählte Figur auf dem Podium "+seat);
                }
                yield return PadClick(197,538);
            }
            yield return WaitForCup(0);
            if(cup.Count!=4) throw new InvalidDataException("Revanche mit falscher Besetzung.");
            for(int i=0;i<4;i++)
            {
                if(i>0) { BeginTrial(0); yield return WaitForCup(i); }
                var replay=new Rider();
                AdvanceSprint(3.12);
                while(sprint.Rings==0 && sprint.Elapsed<6)
                {
                    RideFrame(ref replay);
                    yield return null;
                }
                AdvanceSprint(99);
            }
            if(!cup.Complete || cup.Rank(0)!=1 || cup.Rank(3)!=1 || !prizes[0] || !prizes[3])
                throw new InvalidDataException("Geteilter Sieg.");
            yield return new WaitForSeconds(1.34f);
            yield return GalleryFrame(dir,"05-Geteilter-Sieg.png",report);
            yield return PadClick(132,590);
            if(cup!=null || podium || page!=Page.Trails || !look.Equals(localLook) || trial || playing || CanWear(RaceHat) ||
               !baseline.SequenceEqual(File.ReadAllBytes(savePath)) || File.Exists(TrialPath(0)))
                throw new InvalidDataException("Pokal hat Einzelwertungen oder Kampagne verändert.");
            report.AppendLine("Vier lokale Figurenwahlen. Alle acht Porträts erreichbar. Platzfarben und ausgewählte Modelle auf dem Podium geprüft.");
            report.AppendLine("4 Fahrten auf derselben frischen Piste, Pause, Abbruchschutz, Revanche, geteilter Sieg. Kampagne bytegleich, Einzelrekorde und Kleidung unverändert.");
        }
    }
}
