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
        bool SeesLook(WorkerLook look)
        {
            if(peers.Count!=1) return false;
            foreach(var guest in peers.Values)
            {
                if(!guest.Look.Equals(look) || !guest.Model) return false;
                var skin=guest.Model.GetComponentInChildren<SkinnedMeshRenderer>();
                var source=Resources.Load<GameObject>("WorkerModels/"+WorkerLook.Models[look.Body]);
                if(!skin || !source || skin.sharedMesh!=source.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh) return false;
                var mount=Array.Find(skin.bones,b=>b.name=="Head")?.Find("Helmhalter");
                if(!mount) return false;
                var hats=mount.GetComponentsInChildren<MeshRenderer>();
                if(look.Hat==3 ? hats.Length!=0 :
                    hats.Length!=1 || hats[0].transform.parent.name!=new[]{"Goggles","MinersCap","Wreath",null,
                        "BumbleCap","SignalPhones","SpeedVisor","SunCrown"}[look.Hat]) return false;
                var dye=new MaterialPropertyBlock(); skin.GetPropertyBlock(dye);
                bool Dyed(string property,Color expected) =>
                    (dye.GetVector(property)-(Vector4)expected.linear).sqrMagnitude<.0005f;
                return Dyed("_CoatDye",look.CoatColor) && Dyed("_SkinDye",look.SkinColor) && Dyed("_HairDye",look.HairColor);
            }
            return false;
        }
        IEnumerator LookPairScene()
        {
            if(!Application.isBatchMode || crewRole<0 || crewRole>1) throw new InvalidOperationException("Die Paarprüfung erwartet zwei grafiklose Teilnehmer.");
            Application.targetFrameRate=25;
            var host=new WorkerLook(0,3,4,5);
            var guest=new WorkerLook(1,4,1,2,2);
            var dyed=new WorkerLook(1,1,3,3,1);
            bool leader=crewRole==0;
            bool quarryPair=Array.IndexOf(Environment.GetCommandLineArgs(),"-waxQuarryPair")>=0;
            bool forgePair=Array.IndexOf(Environment.GetCommandLineArgs(),"-waxForgePair")>=0;
            bool arcadePair=Array.IndexOf(Environment.GetCommandLineArgs(),"-waxArcadePair")>=0;
            bool goldPair=Array.IndexOf(Environment.GetCommandLineArgs(),"-waxGoldPair")>=0;
            if(!CommitLook(leader?host:guest)) throw new IOException("Auswahl im Testprofil konnte nicht gespeichert werden.");
            address="127.0.0.1"; Connect(leader,false);
            yield return CrewWait(()=>playing && net.IsConnected && economy!=null,"Verbindung");
            if(CanUseDeveloper) throw new InvalidOperationException("Entwicklerwerkbank in einer Netzwerkschicht erreichbar.");
            if(leader)
            {
                yield return CrewWalk(new Vector3(3.1f,0,-.46f));
                for(int i=0;i<8;i++)
                {
                    rig.Eye.transform.LookAt(new Vector3(3.05f+i*.065f,-.08f,.54f+i%2*.07f));
                    Send(Act.Cut,0);
                    yield return new WaitForSecondsRealtime(.18f);
                }
                if(field.Revision<1) throw new InvalidOperationException("Der Gast braucht einen bereits bearbeiteten Weltstand.");
                if(quarryPair) yield return PrepareQuarryPair();
                CrewWrite("host-ready",field.Revision.ToString());
                yield return CrewWait(()=>SeesLook(guest),"Körper und drei Farben des beigetretenen Gasts");
                var colleague=peers.Values.Single();
                var skeleton=colleague.Model.GetComponentInChildren<SkinnedMeshRenderer>().bones;
                var eye=Array.Find(skeleton,b=>b.name=="EyeLeft");
                var head=Array.Find(skeleton,b=>b.name=="Head");
                if(!eye || !head) throw new InvalidDataException("Kopf oder Auge am Gastmodell fehlt.");
                var eyeBefore=eye.localRotation;
                var headBefore=head.localRotation;
                float feetYaw=colleague.Model.transform.eulerAngles.y;
                CrewWrite("host-first","Gastkörper und Farbkanäle gesehen");
                yield return CrewWait(()=>Mathf.DeltaAngle(feetYaw,colleague.AimYaw)>16 &&
                    Mathf.Abs(Mathf.DeltaAngle(feetYaw,colleague.Model.transform.eulerAngles.y))<1 &&
                    Quaternion.Angle(eyeBefore,eye.localRotation)>3f && Quaternion.Angle(headBefore,head.localRotation)>4f,
                    "seitlicher Gastblick bei ruhenden Füßen");
                CrewWrite("gaze-seen","Gastkamera, Kopf und Augen im Stand auf dem Host verglichen.");
                if(quarryPair) yield return SpinQuarryPair(true);
                if(goldPair) yield return GoldPair(true);
                if(forgePair) yield return ForgePair(true);
                if(arcadePair) yield return ArcadePair(true);
                yield return CrewWait(()=>CrewMark("guest-first") && peers.Count==0 && net.PlayerIds.Count==1,"Gast verlassen");
                CrewWrite("host-alone","Gastmodell entfernt");
                yield return CrewWait(()=>SeesLook(guest),"gespeicherte Kleidung nach Wiederbeitritt");
                CrewWrite("host-again","wiederkehrende Fachkraft gesehen");
                GameObject returningModel=null;
                foreach(var visitor in peers.Values) returningModel=visitor.Model;
                yield return CrewWait(()=>SeesLook(dyed),"neue Schichtfarben während des Spiels");
                foreach(var visitor in peers.Values)
                    if(visitor.Model!=returningModel) throw new InvalidOperationException("Umfärben hat die Figur und ihren laufenden Gang ersetzt.");
                CrewWrite("host-updated","Schichtfarben an tatsächlichem SkinnedMeshRenderer bestätigt");
                yield return CrewWait(()=>CrewMark("guest-done"),"Abschluss beider Rollen");
            }
            else
            {
                yield return CrewWait(()=>SeesLook(host) && field.Revision>0,"Hostkörper und bereits bearbeitete Welt");
                CrewWrite("guest-first","Vorhandene Welt, Hostkörper und drei Farben gesehen");
                yield return CrewWait(()=>CrewMark("host-first"),"erster Farbenvergleich");
                var facing=rig.transform.rotation;
                rig.transform.Rotate(0,20,0);
                yield return CrewWait(()=>CrewMark("gaze-seen"),"Blickrichtung beim Host");
                rig.transform.rotation=facing;
                if(quarryPair) yield return SpinQuarryPair(false);
                if(goldPair) yield return GoldPair(false);
                if(forgePair) yield return ForgePair(false);
                if(arcadePair) yield return ArcadePair(false);
                EndSession();
                yield return CrewWait(()=>CrewMark("host-alone"),"Abmeldung beim Host");
                InitAppearance();
                if(!localLook.Equals(guest)) throw new InvalidOperationException("Gastprofilfarbe beim Wiederbeitritt verloren.");
                Connect(false,false);
                yield return CrewWait(()=>playing && net.IsConnected && SeesLook(host) && CrewMark("host-again"),"Wiederbeitritt");
                if(quarryPair)
                {
                    VerifyQuarryPrize();
                    CrewWrite("quarry-return","Gleiche Dünen, Freilegung und Fundorte. Dreh aus der Ferne abgewiesen. Ausrüstung am Host gutgeschrieben und nach Wiederbeitritt beim Gast bestätigt.");
                }
                if(!CommitLook(dyed)) throw new IOException("Umfärben während der Schicht fehlgeschlagen.");
                if(goldPair)
                {
                    if(economy.Sweeps!=1 || economy.Picked(0)!=7 || economy.Stamps<5 ||
                       economy.Get(net.LocalPlayerId).Die!=WaxMaxing.Domain.MakerDie.Flywheel ||
                       economy.Delivered!=long.Parse(File.ReadAllText(Path.Combine(crewDirectory,"gold-sent"))))
                        throw new IOException("Talpost oder Fächer nach Wiederbeitritt verloren.");
                    CrewWrite("gold-return","Gast schneidet drei Blüten, beide erhalten den Stempelanteil. Prägung, einmalige Talpost und Gruppenbuch nach Wiederbeitritt bestätigt.");
                }
                if(arcadePair)
                {
                    if(ArcadeReceipt(net.LocalPlayerId)!=File.ReadAllText(Path.Combine(crewDirectory,"casino-saved")) || !ArcadeCrewFinds())
                        throw new IOException("Wette oder Fundzustand beim Wiederbeitritt verändert.");
                    CrewWrite("arcade-return","Gast setzt seinen Rucksack am Automaten. Einsatz, Gewinnfach und Ergebnis stimmen beim Host und nach Wiederbeitritt überein. Ein zweites Einreichen desselben Drehs blieb ohne Wirkung. Gemeinsamer Docht und persönliches Glockenwachs des Hosts vor und nach Wiederbeitritt bestätigt.");
                }
                if(forgePair)
                {
                    if(economy.Get(net.LocalPlayerId).Blade.Bits!=TestFork.Bits || economy.Get(economy.HostId).Blade.Bits!=TestFork.Bits ||
                        QuarryFingerprint()!=File.ReadAllText(Path.Combine(crewDirectory,"blade-field")))
                        throw new InvalidDataException("Gussklingen oder Schnittspuren nach Wiederbeitritt abweichend.");
                    CrewWrite("blade-return","Guss aus der Ferne abgewiesen, eigene Klinge am Ofen gegossen, am Gast geschnitten, Werkstattform vom Host übernommen. Gelände und beide Klingen nach Wiederbeitritt bestätigt.");
                }
                yield return CrewWait(()=>CrewMark("host-updated"),"Farbwechsel beim Host");
                CrewWrite("guest-done","Gastprofil und bestätigter Farbwechsel");
            }
            Debug.Log("WAX_LOOK_PAIR_PASS role="+crewRole+" profile="+localLook.Packed);
            crewCheck=false; Application.Quit(0);
        }

        IEnumerator WardrobeFrames(string folder,StringBuilder report)
        {
            if(!visualCheck) throw new InvalidOperationException("Umkleideprüfung benötigt ein isoliertes Bildprofil.");
            Directory.CreateDirectory(folder);
            var priorPage=page;
            var priorLook=localLook;
            var male=new WorkerLook(0,0,0,0);
            var female=new WorkerLook(1,2,3,1);
            var seatA=Path.Combine(profile,"Sitzprobe-A");
            var seatB=Path.Combine(profile,"Sitzprobe-B");
            var alternate=new WorkerLook(0,3,5,5,1);
            alternate.Save(seatA); male.Save(seatA); female.Save(seatB);
            if(!WorkerLook.Load(seatA).Equals(male) || !WorkerLook.Load(seatB).Equals(female))
                throw new InvalidOperationException("Sitzprofile wurden verwechselt.");
            File.WriteAllText(Path.Combine(seatA,"Arbeitskleidung.wxl"),"defekt");
            if(!WorkerLook.Load(seatA).Equals(alternate)) throw new InvalidOperationException("Sicherung konnte nicht geladen werden.");
            female.Save(seatA);
            File.WriteAllText(Path.Combine(seatA,"Arbeitskleidung.wxl"),"defekt");
            if(!WorkerLook.Load(seatA).Equals(alternate)) throw new InvalidOperationException("Speichern hat die letzte gültige Sicherung verdrängt.");
            int checkedLooks=0;
            for(int body=0;body<WorkerLook.Models.Length;body++)
                for(int coat=0;coat<WorkerLook.Coats.Length;coat++)
                    for(int skin=0;skin<WorkerLook.Skins.Length;skin++)
                        for(int hair=0;hair<WorkerLook.Hairs.Length;hair++)
                        for(int hat=0;hat<WorkerLook.HatNames.Length;hat++)
                        {
                            var choice=new WorkerLook(body,coat,skin,hair,hat);
                            if(!WorkerLook.TryUnpack(choice.Packed,out var received) || !choice.Equals(received))
                                throw new InvalidOperationException("Übertragene Kleidung stimmt nicht.");
                            checkedLooks++;
                        }
            if(WorkerLook.TryUnpack(ushort.MaxValue,out _)) throw new InvalidOperationException("Ungültige Kleidung angenommen.");
            foreach(var look in new[]{male,female})
            {
                OpenWardrobe(priorPage); FitModel(look);
                if(!WearLook() || !WorkerLook.Load(profile).Equals(look)) throw new InvalidOperationException("Anprobe wurde nicht übernommen.");
                OpenWardrobe(priorPage);
                var name=look.Body==0?"Mann":"Frau";
                var skin=mannequin.GetComponentInChildren<SkinnedMeshRenderer>();
                if(!skin || skin.bones.Length<6 || skin.sharedMesh.vertexCount<500) throw new InvalidOperationException("Körper oder Skelett fehlt.");
                var stride=mannequin.GetComponent<WorkerStride>();
                if(!stride) throw new InvalidOperationException("Körperanimation fehlt.");
                sampledFittingClock=0;
                yield return null;
                yield return GalleryFrame(folder,name+"-Ganzfigur.png",report);
                closeup=true; FrameLook();
                yield return GalleryFrame(folder,name+"-Gesicht.png",report);
                closeup=false; FrameLook();
                yield return CaptureSequence(Path.Combine(folder,name+"-Drehung"),24,(i,t)=>{
                    TurnLook(13+i*15); sampledFittingClock=i/24f;
                });
                TurnLook(0);
                yield return CaptureSequence(Path.Combine(folder,name+"-Stand"),193,(i,t)=>sampledFittingClock=i/24f);
                TurnLook(-17); walkingPreview=true;
                yield return CaptureSequence(Path.Combine(folder,name+"-Gang"),24,(i,t)=>sampledFittingClock=i/24f);
                CloseWardrobe();
            }
            OpenWardrobe(priorPage);
            FitModel(new WorkerLook(1,4,5,1)); closeup=true; FrameLook(); sampledFittingClock=0;
            yield return GalleryFrame(folder,"Porträt-Umbra.png",report);
            CloseWardrobe();
            report.AppendLine("Umkleide: "+checkedLooks+" über Netzformat geprüfte Kombinationen, getrennte Sitzprofile und Wiederherstellung der Sicherung. Die beiden ersten Figuren als Ganzfigur und Porträt, dazu je 24 Dreh-, 193 Stand- und 24 Gangbilder. Der Standzyklus zeigt acht komplette Sekunden bei 24 Bildern/s und den Endpunkt.");
            OpenWardrobe(priorPage); FitModel(priorLook);
            if(!WearLook()) throw new InvalidOperationException("Testprofil konnte nicht zurückgesetzt werden.");
        }
    }
}
