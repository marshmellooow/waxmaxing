using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator StartQuarryCheck()
        {
            BeginSoloShift();
            float until=Time.realtimeSinceStartup+75;
            while(page==Page.Loading && Time.realtimeSinceStartup<until) yield return null;
            if(!owner || !playing || page!=Page.Game) throw new InvalidDataException("Revier konnte nicht bezogen werden: "+notice);
        }
        int pairChest;
        IEnumerator PrepareQuarryPair()
        {
            if(!field.Dunes) throw new InvalidDataException("Koop-Revier ohne Dünen.");
            var find=digSite.Finds.First(f=>{
                if(f.Kind!=FindKind.Treasure) return false;
                var test=Economy.Decode(economy.Encode());
                return test.SpinTreasure(net.LocalPlayerId,f.Id,field.Seed) &&
                    test.TryTreasureResult(f.Id,out int reward) && reward>0;
            });
            pairChest=find.Id;
            var p=find.Position;
            int x=Mathf.FloorToInt(p.X/WaxField.Cell),y=field.ZeroRow+Mathf.FloorToInt(p.Y/WaxField.Cell);
            int z=Mathf.FloorToInt(p.Z/WaxField.Cell);
            yield return GalleryExcavation(x-5,y-2,z-5,x+9,field.Height,z+10);
            surface.Flush();
            if(!digSite.FindExposed(pairChest)) throw new InvalidDataException("Host-Kassette noch verdeckt.");
            CrewWrite("quarry-id",pairChest.ToString());
            CrewWrite("quarry-host",QuarryFingerprint());
        }
        string QuarryFingerprint()
        {
            using(var bytes=new MemoryStream())
            using(var writer=new BinaryWriter(bytes))
            using(var digest=System.Security.Cryptography.SHA256.Create())
            {
                writer.Write(field.Capture());
                foreach(var f in digSite.Finds)
                { writer.Write(f.Id); writer.Write(f.Position.X); writer.Write(f.Position.Y); writer.Write(f.Position.Z); }
                writer.Flush();
                return Convert.ToBase64String(digest.ComputeHash(bytes.ToArray()));
            }
        }
        IEnumerator SpinQuarryPair(bool leader)
        {
            if(leader)
            {
                string guest=peers.Keys.Single();
                yield return CrewWait(()=>CrewMark("quarry-ticket"),"Gast-Drehversuch vom Gießhof");
                long ticket=long.Parse(File.ReadAllText(Path.Combine(crewDirectory,"quarry-ticket")));
                yield return CrewWait(()=>economy.Get(guest).LastAction>=ticket,"Befehl am Host");
                if(economy.Found(pairChest)) throw new InvalidDataException("Fernöffnung einer Schatzkiste angenommen.");
                var p=digSite.TreasureRest(digSite.Find(pairChest));
                var controller=rig.GetComponent<CharacterController>();
                controller.enabled=false;
                rig.transform.position=new Vector3(p.X+.67f,p.Y-.67f,p.Z+1.28f);
                rig.Eye.transform.LookAt(new Vector3(p.X,p.Y,p.Z)); Send(Act.Spin,pairChest);
                rig.ResetToDeck();
                if(!economy.TryTreasureResult(pairChest,out int result) || result<=0)
                    throw new InvalidDataException("Freigelegter Koop-Ausrüstungsfund fehlt.");
                CrewWrite("quarry-prize",result.ToString());
            }
            else
            {
                pairChest=int.Parse(File.ReadAllText(Path.Combine(crewDirectory,"quarry-id")));
                if(QuarryFingerprint()!=File.ReadAllText(Path.Combine(crewDirectory,"quarry-host")) || !digSite.FindExposed(pairChest))
                    throw new InvalidDataException("Geologie, Grabung oder Fundorte weichen beim Gast ab.");
                Send(Act.Spin,pairChest); CrewWrite("quarry-ticket",sequence.ToString());
                yield return CrewWait(()=>CrewMark("quarry-prize") && economy.Found(pairChest),"Übertragung des Schatzfundes");
                VerifyQuarryPrize();
            }
        }
        void VerifyQuarryPrize()
        {
            int expected=int.Parse(File.ReadAllText(Path.Combine(crewDirectory,"quarry-prize")));
            if(!economy.TryTreasureResult(pairChest,out int actual) || actual!=expected ||
                !economy.Has(economy.HostId,(UpgradeId)actual) || economy.Has(net.LocalPlayerId,(UpgradeId)actual))
                throw new InvalidDataException("Schatzgewinn oder Empfänger beim Gast abweichend.");
        }
        float QuarryGround(float x,float z)
        {
            if(!Physics.Raycast(new Vector3(x,9,z),Vector3.down,out var hit,32,1<<9,QueryTriggerInteraction.Ignore))
                throw new InvalidDataException("Wachsoberfläche fehlt bei "+x+"/"+z);
            return hit.point.y;
        }
        void CheckKilnClearance(StringBuilder report)
        {
            var tank=site.transform.Find("Chargenspeicher am Ofen");
            var fittings=tank.GetComponentsInChildren<MeshRenderer>();
            if(fittings.Length==0) throw new InvalidDataException("Gekaufter Chargenspeicher ohne sichtbare Armaturen.");
            var bounds=fittings[0].bounds;
            foreach(var fitting in fittings) bounds.Encapsulate(fitting.bounds);
            var kiln=site.transform.Find("BasinKiln/Modell").GetComponent<Renderer>().bounds;
            var rack=site.transform.Find("OilRack/Modell");
            if(!rack || !rack.TryGetComponent<Renderer>(out var rackRenderer))
                throw new InvalidDataException("Neues Materialregal am Ofen fehlt.");
            var shelf=rackRenderer.bounds;
            if(bounds.size.x>.80f || bounds.size.z>.80f || bounds.Intersects(kiln) || bounds.Intersects(shelf))
                throw new InvalidDataException("Der Chargenspeicher überschneidet sich mit Ofen oder Materialregal: "+bounds);
            report.AppendLine($"Ausgebauter Chargenspeicher {bounds.size.x:F2} × {bounds.size.z:F2} m. Ofen und Materialregal haben freie Stellflächen.");
        }
        IEnumerator QuarryShot(string dir,string name,Vector3 eye,Vector3 target,StringBuilder report)
        {
            rig.Eye.transform.position=eye; rig.Eye.transform.LookAt(target);
            yield return GalleryFrame(dir,name,report);
        }
        IEnumerator WaitForFolio(int slot,bool damaged=false)
        {
            double deadline=Time.realtimeSinceStartupAsDouble+12;
            while(sketch==null && Time.realtimeSinceStartupAsDouble<deadline) yield return null;
            VerifyShift(sketch!=null && sketch.Number==slot && sketch.Version==folioVersion &&
                (damaged?sketch.Error!=null:sketch.Error==null && previewMap),"Reviervorschau "+slot+" · "+sketch?.Error);
        }

        IEnumerator QuarryFrames(string dir,StringBuilder report)
        {
            if(Stage<6) throw new InvalidDataException("Revierprüfung benötigt M6.");
            UnityEngine.Random.InitState(930217);
            OpenQuarries();
            if(NextQuarryNumber()!=1) throw new InvalidDataException("Bildprofil ist nicht leer.");
            SelectQuarry(1); SetPage(Page.Title);
            LoadStep("Deine Schicht beginnt","Dünen und Wachsadern gießen",1,4);
            SetPage(Page.Loading);
            yield return GalleryFrame(dir,"01-Ladebild.png",report);
            SetPage(Page.Title);
            yield return StartQuarryCheck();
            if(!field.Dunes || field.Width!=400 || field.Depth!=240 || field.ZeroRow!=64)
                throw new InvalidDataException("Neues Revier ohne Dünengeologie.");
            int seed=field.Seed;
            var bay=economy.Landing;
            VerifyShift(field.LayoutSeed!=0 && bay.Equals(digSite.Landing),"Position der Bergung im ersten Revier");
            surface.Flush(); Physics.SyncTransforms();
            float low=9,high=-20,highestClimb=0,maxError=0;
            var crest=Vector3.zero; var foot=Vector3.zero; var climb=Vector3.zero;
            foreach(int x in Enumerable.Range(1,21).Select(i=>i*4))
            for(int z=4;z<=52;z+=4)
            {
                float floor=QuarryGround(x,z);
                maxError=Mathf.Max(maxError,Mathf.Abs(floor-field.InitialSurfaceY(x,z)));
                low=Mathf.Min(low,floor);
                if(floor>high) { high=floor; crest=new Vector3(x,floor,z); }
                foreach(var step in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})
                {
                    var end=new Vector3(x,0,z)+step*4;
                    if(end.x<=1 || end.z<=1) continue;
                    float rise=QuarryGround(end.x,end.z)-floor;
                    if(rise<2.7f && rise>highestClimb)
                    { highestClimb=rise; foot=new Vector3(x,floor,z); climb=step; }
                }
            }
            if(high-low<1.8f || maxError>.33f || highestClimb<.36f)
                throw new InvalidDataException($"Dünenprofil unplausibel: {low:F2} bis {high:F2}, Fehler {maxError:F2}, Anstieg {highestClimb:F2}.");
            var body=rig.GetComponent<CharacterController>();
            body.enabled=false; rig.transform.position=foot+Vector3.up*.10f; body.enabled=true;
            for(int i=0;i<38;i++) body.Move(climb*.11f+Vector3.down*.065f);
            float walked=Vector3.Dot(rig.transform.position-foot,climb),gained=rig.transform.position.y-foot.y;
            if(walked<3.4f || gained<.25f) throw new InvalidDataException($"Hang nicht begehbar ({walked:F2} m, Anstieg {gained:F2} m).");
            int rev=field.Revision;
            var feet=rig.transform.position;
            var ahead=feet+climb*.8f;
            body.enabled=false;
            rig.Eye.transform.position=feet+Vector3.up*1.45f;
            rig.Eye.transform.LookAt(new Vector3(ahead.x,QuarryGround(ahead.x,ahead.z),ahead.z));
            Send(Act.Cut,0);
            if(field.Revision!=rev+1 || economy.Get(net.LocalPlayerId).Inventory<=0)
                throw new InvalidDataException("Kein bestätigter Wachsschnitt am Hang.");
            surface.Flush();
            report.AppendLine($"Revier 01, Seed {seed}. 273 PhysX-Stichproben von {low:F2} bis {high:F2} m. Größte Abweichung zur generierten Oberfläche {maxError:F2} m. Figur lief {walked:F2} m hangaufwärts und gewann {gained:F2} m Höhe. Die Handklinge traf Wachs.");

            var hand=rig.Eye.transform.Find("Werkzeughand");
            galleryCloseup=true; hand.gameObject.SetActive(false);
            yield return QuarryShot(dir,"02-Duenenrevier.png",new Vector3(91,13,53),new Vector3(34,-.2f,14),report);
            yield return QuarryShot(dir,"02b-Duenenpass.png",new Vector3(11,6,7),new Vector3(37,3,61),report);
            yield return CaptureSequence(Path.Combine(dir,"Duenenfahrt"),121,(i,t)=>{
                var eye=Vector3.Lerp(new Vector3(14,4.4f,8),new Vector3(39,4.4f,32),t);
                eye.y+=field.InitialSurfaceY(eye.x,eye.z);
                rig.Eye.transform.position=eye;
                rig.Eye.transform.LookAt(Vector3.Lerp(new Vector3(40,2,57),new Vector3(67,2,65),t));
            });
            yield return QuarryShot(dir,"03-Auf-dem-Kamm.png",crest+Vector3.up*1.62f,new Vector3(5,2,-5),report);
            float standardFov=rig.Eye.fieldOfView;
            rig.Eye.fieldOfView=58;
            yield return QuarryShot(dir,"04-Giesshof.png",new Vector3(26,7,8),new Vector3(9,3,-7),report);
            yield return CaptureSequence(Path.Combine(dir,"Giesshof-Fahrt"),73,(i,t)=>{
                var eye=Vector3.Lerp(new Vector3(26,7,8),new Vector3(5.9f,2.2f,-1.5f),t);
                rig.Eye.transform.position=eye;
                rig.Eye.transform.LookAt(Vector3.Lerp(new Vector3(9,3,-7),Workshop.Furnace+Vector3.up*.3f,t));
            });
            rig.Eye.fieldOfView=standardFov;
            yield return QuarryShot(dir,"05-Schmelzofen.png",Workshop.Furnace+new Vector3(1.4f,1.2f,2.85f),Workshop.Furnace+Vector3.up*.42f,report);
            // A cutaway through the generated material exposes the strata in an isolated QA save.
            yield return GalleryExcavation(52,field.ZeroRow-45,46,98,field.Height,80);
            surface.Flush();
            // This cutaway replaces multiple chunks in one frame. Settle the
            // flowers and finds just as normal gameplay does after each cut.
            refreshBlossoms=0; GoldFrame(); RefreshFindSites(); digView.Refresh(economy.Found);
            yield return QuarryShot(dir,"06-Wachsadern.png",new Vector3(14.1f,-3.6f,12.3f),new Vector3(22,-3.1f,20.1f),report);
            galleryCloseup=false; hand.gameObject.SetActive(true); body.enabled=true; rig.ResetToDeck();
            yield return TreasureFrames(dir,report);
            int firstRevision=field.Revision;
            byte[] firstWorld=field.Capture(),firstBook=economy.Encode();
            if(!Save()) throw new IOException("Erstes Revier nicht gespeichert.");
            EndSession(); OpenQuarries();
            if(NextQuarryNumber()!=2) throw new InvalidDataException("Revierliste nach dem Speichern fehlerhaft.");
            SelectQuarry(2); SetPage(Page.Title);
            yield return StartQuarryCheck();
            int seed2=field.Seed;
            VerifyShift(economy.Landing.Equals(digSite.Landing) && field.LayoutSeed==economy.ExpeditionSeed,
                "Unabhängiger Startplatz im zweiten Revier");
            report.AppendLine("Standorte in Zellen. Erstes Revier "+bay.Left+"/"+bay.Near+
                ", zweites Revier "+economy.Landing.Left+"/"+economy.Landing.Near+".");
            if(seed2==seed || !field.Dunes || field.Revision!=0 || firstWorld.SequenceEqual(field.Capture()))
                throw new InvalidDataException("Zweites Revier ist keine unabhängige Welt.");
            float different=0;
            var original=WaxField.Restore(firstWorld);
            for(int x=9;x<99;x+=10) for(int z=6;z<60;z+=7)
                different=Mathf.Max(different,Mathf.Abs(field.InitialSurfaceY(x,z)-original.InitialSurfaceY(x,z)));
            if(different<.7f) throw new InvalidDataException("Zweites Revier unterscheidet sich kaum.");
            galleryCloseup=true; hand.gameObject.SetActive(false);
            yield return QuarryShot(dir,"07-Zweites-Revier.png",new Vector3(91,13,53),new Vector3(34,-.2f,14),report);
            galleryCloseup=false; hand.gameObject.SetActive(true);
            EndSession(); OpenQuarries();
            yield return WaitForFolio(2);
            VerifyShift(sketch.Revision==0,"Zweites Revier nicht frisch");
            SelectFolio(1); SelectFolio(2); SelectFolio(1); SelectFolio(2);
            yield return WaitForFolio(2);
            yield return PadClick(376,237);
            yield return WaitForFolio(1);
            VerifyShift(sketch.Revision==firstRevision && quarryNumber==2,"Falscher Stand in Vorschau");
            yield return GalleryFrame(dir,"08-Revierwahl.png",report);
            yield return PadClick(866,607);
            VerifyShift(quarryNumber==1 && page==Page.Title && !previewMap,"Revierkarte nicht übernommen");
            gamepad.Clear();
            yield return StartQuarryCheck();
            if(field.Seed!=seed || field.Revision!=firstRevision || !field.Capture().SequenceEqual(firstWorld) ||
                !economy.Encode().SequenceEqual(firstBook)) throw new InvalidDataException("Revierwechsel hat den ersten Spielstand verändert.");
            var snapshot=ReadSnapshot(Capture(),out var ledger);
            VerifyShift(ledger.Landing.Equals(bay) && new DigSite(snapshot,6).Landing.Equals(bay) &&
                economy.Landing.Equals(bay),"Fundort nach Wiederladen und Koop-Beitritt");
            if(!snapshot.Capture().SequenceEqual(firstWorld) || !ledger.Encode().SequenceEqual(firstBook))
                throw new InvalidDataException("Koop-Snapshot des Dünenreviers ist abweichend.");
            EndSession(); OpenQuarries(); SelectQuarry(NextQuarryNumber()); SetPage(Page.Title);
            var old=NewField(1948); int legacy=old.Cut(3.125f,1.1f,.625f,0,-1,0,0,100).MilliWu;
            var oldBook=new Economy(net.LocalPlayerId,Stage); oldBook.CreditWax(net.LocalPlayerId,0,legacy);
            // Start with the one-account ledger from before the Goldschicht.
            byte[] oldLedger=oldBook.Encode();
            Array.Resize(ref oldLedger,oldLedger.Length-1-8*BeaconDesign.Count-4*5-2-8-4-Economy.GroveCount-2);
            oldLedger[0]=6;
            GameSave.WriteEncoded(savePath,oldLedger,old.Seed,old.Capture(),null);
            byte[] source=File.ReadAllBytes(savePath);
            string permanent=savePath+".vor-goldschicht";
            OpenQuarries();
            yield return WaitForFolio(3);
            VerifyShift(sketch.Classic && sketch.Revision==1 && !File.Exists(permanent) && File.ReadAllBytes(savePath).SequenceEqual(source),
                "Vorschau verändert altes Revier");
            SetPage(Page.Title);
            yield return StartQuarryCheck();
            if(legacy<=0 || !field.KeepsClassicFinds || field.Depth!=WaxField.DuneDepth || field.Revision!=1 ||
                economy.Get(net.LocalPlayerId).Inventory!=legacy || field.GetDensity(12,field.ZeroRow-1,2)!=old.GetDensity(12,47,2))
                throw new InvalidDataException("Alter Spielstand nicht verlustfrei geladen.");
            EndSession();
            VerifyShift(File.ReadAllBytes(permanent).SequenceEqual(source) && GameSave.Load(savePath).Game.LoadedSchema==11,
                "Ursprüngliches Format nicht erhalten");
            // Corrupt an isolated copy only. A preview must read its spare but
            // leave both files untouched, even when no valid spare exists.
            File.Copy(savePath,QuarryPath(4)+".bak");
            File.WriteAllBytes(QuarryPath(4),new byte[]{7});
            File.WriteAllBytes(QuarryPath(5),new byte[]{5});
            OpenQuarries(); SelectFolio(4); yield return WaitForFolio(4);
            VerifyShift(sketch.Recovered && sketch.Revision==1 && new FileInfo(QuarryPath(4)).Length==1,"Vorschau der Sicherung");
            yield return GalleryFrame(dir,"08b-Sicherung.png",report);
            SelectFolio(5); yield return WaitForFolio(5,true);
            VerifyShift(!previewMap && new FileInfo(QuarryPath(5)).Length==1,"Defektes Revier in Vorschau verändert");
            yield return GalleryFrame(dir,"08c-Lesefehler.png",report);
            SetPage(Page.Title);
            report.AppendLine("Reviervorschau mit schnellem Wechsel. Ursprüngliches Format 6 bytegleich gesichert, auf Format 10 umgestellt. Sicherungsstand und defekte Testkopie in der Vorschau ohne Schreibzugriff erkannt.");
            report.AppendLine($"Zweites Revier, Seed {seed2}, maximale Höhendifferenz an den Vergleichspunkten {different:F2} m. Revierwechsel, gespeicherte Schatzbuchungen und Koop-Snapshot bitgleich. Separater alter 100 × 50-m-Spielstand mit bestehendem Schnitt wiederhergestellt.");
            var args=Environment.GetCommandLineArgs();
            int archived=Array.IndexOf(args,"-waxQuarryArchive");
            if(archived>=0 && archived+1<args.Length)
            {
                var saved=GameSave.Load(args[archived+1]);
                var previous=ReadOwnerWorld(args[archived+1],saved.Game.HostId,0);
                SetWorld(previous.field,previous.accounts);
                if(!field.KeepsClassicFinds || field.Revision!=WaxField.Restore(saved.World).Revision ||
                    !economy.FinaleUnlocked || !digSite.Survey(true).Ready)
                    throw new InvalidDataException("Historische Kampagne hat ihren Bergungsfortschritt verloren.");
                report.AppendLine($"Früherer M6-Kampagnenspielstand aus dem Windows-Player: Dünen ergänzt, {field.Revision} Revisionen und Startfreigabe erhalten.");
            }
        }
    }
}
