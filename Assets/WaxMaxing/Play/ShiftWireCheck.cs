using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static ushort TestPort()
        {
            using(var socket=new UdpClient(new IPEndPoint(IPAddress.Loopback,0)))
                return (ushort)((IPEndPoint)socket.Client.LocalEndPoint).Port;
        }

        void WireStep(WireGuest[] crew)
        {
            foreach(var peer in crew)
                if(peer!=null && peer.Error!=null) throw new InvalidDataException("UDP-Empfänger",peer.Error);
            foreach(var v in peers.Values) if(v.Model) AdvanceVisitorFacing(v,Time.unscaledDeltaTime);
            if(Time.unscaledTime>=nextPose)
            {
                nextPose=Time.unscaledTime+.094f;
                net.SendPresence(PoseBytes());
            }
            GoldFrame();
        }

        IEnumerator WireWait(WireGuest[] crew,Func<bool> ready,string stage,float seconds=12)
        {
            float until=Time.realtimeSinceStartup+seconds;
            do
            {
                yield return null;
                WireStep(crew);
                if(ready()) yield break;
            } while(Time.realtimeSinceStartup<until);
            var msg=new StringBuilder("UDP "+stage+" · Host "+net.PlayerIds.Count+" Plätze · Rev. "+field.Revision+" · "+notice);
            foreach(var g in crew)
                if(g!=null) msg.Append(" / "+g.Status+" · "+g.World?.Revision+" · "+g.Contacts+" Kontakte · "+g.Deposits+" Abgaben · "+g.Corrections+" Korrekturen");
            throw new InvalidDataException(msg.ToString());
        }

        IEnumerator WireWalk(WireGuest[] crew,Func<int,Vector3> goal)
        {
            float until=Time.realtimeSinceStartup+18;
            float last=Time.realtimeSinceStartup-.01f;
            while(Time.realtimeSinceStartup<until)
            {
                float now=Time.realtimeSinceStartup;
                if(now-last>=.075f)
                {
                    bool settled=true;
                    for(int i=0;i<crew.Length;i++)
                    {
                        var g=crew[i];
                        Vector3 target=goal(i);
                        g.Move(target,Mathf.Min(.4f,(now-last)*3.47f));
                        var v=peers[g.Id];
                        if(!v.Model || (v.Feet-target).sqrMagnitude>.0003f || !v.Look.Equals(g.Look)) settled=false;
                    }
                    last=now;
                    if(settled)
                    {
                        foreach(var guest in crew)
                        {
                            var v=peers[guest.Id];
                            var source=Resources.Load<GameObject>("WorkerModels/"+WorkerLook.Models[guest.Look.Body]);
                            VerifyShift(v.Model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh==
                                source.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh &&
                                v.Stride.Hands.Pose>=0,"Figur und Werkzeuggriff im Netz");
                        }
                        yield break;
                    }
                }
                yield return null;
                WireStep(crew);
            }
            foreach(var g in crew) Debug.Log("WAX_WIRE_WALK "+g.Feet+" / "+peers[g.Id].Feet+" · "+g.Corrections+" · "+g.Look.Packed+" / "+peers[g.Id].Look.Packed);
            throw new InvalidDataException("Gäste haben ihren Platz nicht erreicht.");
        }

        IEnumerator WireFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(economy.Phase==5 && field.Revision>1000,"Kampagnenprofil für die UDP-Prüfung fehlt");
            rig.GetComponent<CharacterController>().enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(4.8f,.05f,-3.78f),Quaternion.identity);
            teachPlayer=false;
            string host=net.LocalPlayerId;
            economy.Tick(90000);
            if(economy.Get(host).Inventory>0) Send(Act.Deposit);
            economy.Tick(90000);
            long previous=economy.Delivered;
            ushort port=TestPort();
            networked=true;
            var crew=new WireGuest[3];
            try
            {
                VerifyShift(net.HostDirect(port,true),"Lokaler UDP-Host");
                yield return WireWait(crew,()=>net.IsConnected && net.IsHost,"Hoststart");
                for(int i=0;i<crew.Length;i++)
                {
                    var g=crew[i]=new WireGuest(i+1,profile);
                    VerifyShift(g.Link.JoinDirect("127.0.0.1",port),"Beitritt "+i);
                    yield return WireWait(crew,()=>g.Link.IsConnected && g.Snaps==1 && net.PlayerIds.Count==i+2,
                        "Erstübertragung "+i,32);
                    VerifyShift(g.World.Capture().SequenceEqual(field.Capture()),"Erstes Revier "+i);
                }
                report.AppendLine("Ein Windows-Player mit einem Host und drei reinen Datenempfängern. Unity Transport auf 127.0.0.1, drei echte Erstbeitritte mit je "+field.Capture().Length+" Byte Wachsdaten.");
                var styles=CheckCrewStyles(crew);
                while(!styles.IsCompleted) yield return null;
                if(styles.IsFaulted) throw styles.Exception.GetBaseException();
                VerifyShift(!styles.IsCanceled,"Umkleide im Netz abgebrochen");
                report.AppendLine("Vier lokale Plätze, zwei Kostümrunden. Alle acht Figuren, Werkzeug und Griff an allen Gegenstellen bestätigt.");
                int baseRevision=field.Revision;
                var origin=new Vector3(3,.05f,-.46f);
                yield return WireWalk(crew,i=>origin);
                rig.transform.position=new Vector3(17,.05f,-5.7f);
                rig.Eye.transform.LookAt(new Vector3(19,1,-.46f));
                Equip(4); noticeUntil=0;
                var lane=new int[4];
                yield return WireWalk(crew,i=>new Vector3(CrewLane(i+1,0),.05f,-.46f));
                yield return GalleryFrame(dir,"01-Team.png",report);
                // The last golden charge is prepared on one profile so every receiver
                // has to decode the new sunburst receipt on the first successful cut.
                economy.Get(crew[0].Id).GoldenCuts=1;
                SendState();
                int[] shots=new int[4],heated=new int[4];
                int desired=18000;
                rig.transform.position=new Vector3(CrewLane(0,0),.05f,-.46f);
                for(int beat=0;beat<98;beat++)
                {
                    bool done=true,move=false;
                    for(int i=0;i<4;i++)
                    {
                        string id=i==0?host:crew[i-1].Id;
                        var p=economy.Get(id);
                        if(p.Inventory>=desired && shots[i]>=8 && heated[i]>=2) continue;
                        done=false;
                        int tool=beat%5==0?3:4;
                        var feet=new Vector3(CrewLane(i,lane[i]),.05f,-.46f);
                        if(!CrewAim(p,feet,beat,tool,out var aim))
                        { lane[i]++; move=true; continue; }
                        if(i==0)
                        {
                            rig.transform.position=feet; rig.Eye.transform.LookAt(aim);
                            Equip(tool); Send(Act.Cut,tool);
                        }
                        else crew[i-1].Issue(Act.Cut,aim,tool,beat%6==1);
                        if(tool==3) heated[i]++; else shots[i]++;
                        if(beat%30==29) { lane[i]++; move=true; }
                    }
                    if(done) break;
                    float next=Time.realtimeSinceStartup+.157f;
                    yield return WireWait(crew,()=>Time.realtimeSinceStartup>=next,"Werkzeugtakt");
                    if(move) yield return WireWalk(crew,i=>new Vector3(CrewLane(i+1,lane[i+1]),.05f,-.46f));
                }
                SendState();
                yield return WireWait(crew,()=>crew.All(g=>g.World.Revision==field.Revision &&
                    g.Book.Encode().SequenceEqual(economy.Encode())),"Abbau");
                int total=economy.Get(host).Inventory;
                VerifyShift(total>=desired,"Abbau des Hosts");
                report.AppendLine("Host · "+total+" mWU. "+(field.Revision-baseRevision)+" bestätigte Änderungen.");
                var expected=field.Capture();
                for(int i=0;i<crew.Length;i++)
                {
                    var g=crew[i];
                    int weight=economy.Get(g.Id).Inventory;
                    report.AppendLine("Gast "+(i+1)+" · "+g.Hits+" Schnitte · "+g.Heat+" Wärmekontakte · "+weight+
                        " mWU · "+g.Contacts+" empfangene Änderungen · "+g.Proofs+" erneut gesendete Befehle · "+g.Received+" Posen.");
                    VerifyShift(g.Hits>=8 && g.Heat>=2 && weight>=desired && g.Suns>=1 && g.Received>0 &&
                        g.Contacts==field.Revision-baseRevision && g.World.Capture().SequenceEqual(expected),"Abgleich Gast "+i+" · "+report);
                    total+=weight;
                    g.Issue(Act.Recall,Workshop.Furnace,4);
                }
                rig.transform.position=new Vector3(4.8f,.05f,-3.7f);
                rig.Eye.transform.LookAt(Workshop.Furnace);
                Send(Act.Deposit);
                yield return WireWalk(crew,i=>new Vector3(4.01f+i*.73f,.05f,-3.65f));
                foreach(var g in crew) g.Issue(Act.Deposit,Workshop.Furnace,4,true);
                yield return WireWait(crew,()=>crew.All(g=>g.Deposits==1) && economy.Delivered==previous+total,"Einwürfe");
                yield return GalleryFrame(dir,"02-Einwurf.png",report);
                var close=peers[crew[1].Id];
                VerifyShift(close.WithinCamera && close.Model.GetComponentInChildren<SkinnedMeshRenderer>().forceRenderingOff,
                    "Kamera im Kopf der Nachbarfigur");
                rig.transform.position=new Vector3(3.92f,.05f,-1.36f);
                rig.Eye.transform.LookAt(new Vector3(4.8f,1.15f,-3.78f));
                yield return null;
                yield return GalleryFrame(dir,"03-Am-Ofen.png",report);
                VerifyShift(!close.WithinCamera && !close.Model.GetComponentInChildren<SkinnedMeshRenderer>().forceRenderingOff,
                    "Abstand zur Kamera nicht wiederhergestellt");
                report.AppendLine("Nahbereich der Kamera bei gemeinsamer Abgabe frei. Figur und Ausrüstung werden nach einem Schritt zurück wieder eingeblendet.");
                economy.Tick(90000); SendState();
                yield return WireWait(crew,()=>crew.All(g=>g.Book.Encode().SequenceEqual(economy.Encode())),"Aufteilung");
                // Use a prepared surface mount. Only the data guests submit the two
                // conflicting courses. The first accepted edition must survive rejoin.
                var press=economy.Pads[0];
                if(press.Placed) VerifyShift(economy.RecoverPad(host,0),"Prüfpresse einholen");
                VerifyShift(economy.PlacePad(host,0,500,Mathf.RoundToInt(FindGround(5,5)*100)+26,500,0),"Prüfpresse bereit");
                SendState();
                yield return WireWait(crew,()=>crew.All(g=>g.Book.Pads[0].Edition==press.Edition),"Presse am Netz");
                int edition=press.Edition;
                crew[0].SendRoute(edition,new RailPoint(1400,510),new RailPoint(1580,875));
                yield return WireWait(crew,()=>press.Driving && crew.All(g=>g.Book.Pads[0].RouteCount==2),"Gastspur");
                long stale=crew[1].SendRoute(edition,new RailPoint(280,810));
                yield return WireWait(crew,()=>economy.Get(crew[1].Id).LastAction==stale,"Konkurrierende Route");
                VerifyShift(press.RouteCount==2 && press.Point(0).X==1400 && press.Edition==edition+1,"Veraltete Fahrspur verdrängt die aktuelle");
                report.AppendLine("Gast 1 hat eine Fahrspur mit zwei Punkten bestellt. Doppeltes Paket sowie eine veraltete Fahrspur von Gast 2 ändern sie nicht.");
                var custom=Blank(5,2).Turn(8,15);
                ulong baseLight=economy.Lantern(5).Bits;
                crew[1].Turn(5,baseLight,custom.Bits);
                yield return WireWait(crew,()=>crew.All(g=>g.Book.Lantern(5).Bits==custom.Bits),"Guss vom Gast");
                long outdated=crew[0].Turn(5,baseLight,Blank(5,3).Bits);
                yield return WireWait(crew,()=>economy.Get(crew[0].Id).LastAction==outdated,"Konkurrenz an der Drehbank");
                VerifyShift(economy.Lantern(5).Bits==custom.Bits,"Veralteter Guss verändert ein Tallicht");
                report.AppendLine("Tallicht von Gast 2 auf allen vier Konten identisch. Doppelter Guss und konkurrierender Auftrag mit altem Stand abgefangen.");
                var returning=crew[2];
                var before=economy.Get(returning.Id);
                long coins=before.Money,last=before.LastAction;
                returning.Link.Close();
                yield return WireWait(crew,()=>net.PlayerIds.Count==3 && !economy.IsOnline(returning.Id),"Abmeldung");
                yield return new WaitForSecondsRealtime(.32f);
                VerifyShift(returning.Link.JoinDirect("127.0.0.1",port),"Wiedereinwahl");
                yield return WireWait(crew,()=>returning.Link.IsConnected && returning.Snaps==2 && net.PlayerIds.Count==4,"Wiedereintritt",32);
                SendState();
                yield return WireWait(crew,()=>crew.All(g=>g.Book.Encode().SequenceEqual(economy.Encode())),"Aufholen");
                var restored=returning.Book.Get(returning.Id);
                VerifyShift(restored.Money==coins && restored.Inventory==0 && restored.LastAction==last &&
                    returning.Book.Pads[0].RouteCount==2 && returning.Book.Pads[0].Point(1).Z==875 &&
                    returning.Book.Lantern(5).Bits==custom.Bits &&
                    returning.World.Capture().SequenceEqual(expected) && Save(),"Eigentümer nach Rückkehr");
                var stored=GameSave.Load(savePath);
                VerifyShift(stored.Game.Delivered==previous+total && stored.World.SequenceEqual(expected),"Gespeicherte Sendung");
                report.AppendLine(total+" mWU genau einmal eingeworfen, Aufteilung und Rückkehr von Gast 3 bestätigt. Gespeicherte Geometrie, Konten und Auftragsstand stimmen überein. "+
                    net.BytesSent+" Nutzbytes gesendet, "+net.BytesReceived+" empfangen.");
                yield return WireMotors(crew,report);
            }
            finally
            {
                foreach(var g in crew) if(g!=null && g.Link) { g.Link.Close(); Destroy(g.Link.gameObject); }
                EndSession();
            }
            yield return new WaitForSecondsRealtime(.23f);
        }
    }
}
