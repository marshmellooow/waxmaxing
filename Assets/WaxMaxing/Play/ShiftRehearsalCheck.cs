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
    // One renderer and one world. Guest commands go through the ordinary host
    // decoder and validator, with no socket traffic or extra player processes.
    public sealed partial class Shift
    {
        // Isolated density buffer only. Feed the exact sender bytes through
        // the normal receiver without opening a second client or UDP socket.
        WaxField mirrorField;
        int mirrorCount,mirrorRolls,mirrorPeak;
        void StartMirror()
        {
            mirrorField=ReadSnapshot(Capture(),out var ledger);
            mirrorCount=mirrorRolls=mirrorPeak=0;
            VerifyShift(ledger.Encode().SequenceEqual(economy.Encode()),"Beitrittsstand");
        }
        void CompareContact(byte[] packet,WaxCutResult hit,string id,int band)
        {
            using(var reader=new BinaryReader(new MemoryStream(packet,false)))
            {
                VerifyShift(reader.ReadByte()==(byte)Change.Contact,"Kontaktkennung");
                var c=ReadContact(reader);
                VerifyShift(hit.Fracture==null ? c.Fracture==null :
                    c.Fracture!=null && hit.Fracture.SequenceEqual(c.Fracture),"Form der Bruchkante");
                VerifyShift(c.Sunburst==hit.Sunburst && c.Maker==id && c.Amount==hit.MilliWu && c.Material==hit.Material && c.Band==band &&
                    (c.Point-new Vector3(hit.X,hit.Y,hit.Z)).sqrMagnitude<.0001f,"Rückmeldung zum Schnitt");
                VerifyShift(c.Balances.Encode().SequenceEqual(economy.Encode()),"Buchung und Wachsstand");
                VerifyShift(mirrorField.Revision+1==field.Revision && mirrorField.ApplyDelta(c.Delta) &&
                    mirrorField.ApplyDelta(c.Delta) && mirrorField.Revision==field.Revision,"Wachsänderung oder Wiederholung");
                mirrorCount++;
                if(c.Band==RollingPass.Released) mirrorRolls++;
                mirrorPeak=Math.Max(mirrorPeak,packet.Length);
            }
        }
        void CheckMirror(StringBuilder report,bool roll)
        {
            VerifyShift(mirrorCount>0 && mirrorField.Revision==field.Revision && (!roll || mirrorRolls>0),
                "Keine überprüfbaren Wachsdaten");
            for(int z=0;z<field.Depth;z++)
            for(int y=0;y<field.Height;y++)
            for(int x=0;x<field.Width;x++)
                if(field.GetDensity(x,y,z)!=mirrorField.GetDensity(x,y,z) || field.IsWarm(x,y,z)!=mirrorField.IsWarm(x,y,z))
                    throw new InvalidDataException("Wachspuffer weicht bei "+x+","+y+","+z+" ab.");
            mirrorField=null;
            report.AppendLine(mirrorCount+" Kontaktpakete mit Bestandsbuch über den normalen Empfänger gelesen. "+
                mirrorRolls+(mirrorRolls==1?" Rollschnitt":" Rollschnitte")+", höchstens "+mirrorPeak+
                " Byte je Kontakt. Dichte und Wärmezustand aller Zellen identisch.");
        }

        static void PrepareRehearsal(string[] args,string destination)
        {
            int k=Array.IndexOf(args,"-waxStagedCampaign");
            if(k<0 || k+1>=args.Length || !Guid.TryParseExact(args[k+1],"N",out var slot)) return;
            var source=Path.Combine(Application.temporaryCachePath,"Kampagnentest",slot.ToString("N"),"Startbereit");
            Directory.CreateDirectory(destination);
            foreach(string file in new[]{"Werkstatt.wax","coop-profile.key"})
                File.Copy(Path.Combine(source,file),Path.Combine(destination,file));
        }

        void RehearsalMove(string who,Vector3 there,int role)
        {
            var v=peers[who];
            var look=WorkerLook.Original(2*role+1,role);
            // Give every packet the credit for 100 ms of walking, as in the campaign check.
            for(int i=0;i<270;i++)
            {
                v.Seen=Time.unscaledTime-.10f;
                var p=Vector3.MoveTowards(v.Feet,there,.45f);
                var pose=new Pose { Feet=p,Number=v.PoseNumber+1,Tool=4,Yaw=0 };
                if(!Place(who,v,pose,look)) throw new InvalidDataException("Schritt abgewiesen "+v.Feet+" → "+p);
                AdvanceVisitorFacing(v,.1f);
                if((p-there).sqrMagnitude<.0001f) return;
            }
            throw new InvalidDataException("Weg zu lang");
        }

        void RehearsalSend(string who,Act action,int arg,Vector3 target)
        {
            var v=peers[who];
            var e=Quaternion.LookRotation(target-(v.Feet+Vector3.up*1.52f)).eulerAngles;
            int tool=action==Act.Cut || action==Act.Fan?arg:4;
            int number=v.PoseNumber+1;
            long ticket=economy.Get(who).LastAction+1;
            byte[] command=Packet(w=>{
                w.Write((byte)action); w.Write(arg); w.Write(ticket);
                w.Write(number); WritePoint(w,v.Feet);
                w.Write((short)Mathf.RoundToInt(Mathf.DeltaAngle(0,e.y)*100));
                w.Write((short)Mathf.RoundToInt(Mathf.DeltaAngle(0,e.x)*100));
                w.Write((byte)tool);
            });
            HandleCommand(who,command);
            if(v.PoseNumber!=number) throw new InvalidDataException("Gastposition abgewiesen "+who+" "+v.Feet);
            AdvanceVisitorFacing(v,.14f);
            int revision=field.Revision;
            int amount=economy.Get(who).Inventory;
            HandleCommand(who,command);
            if(field.Revision!=revision || economy.Get(who).Inventory!=amount)
                throw new InvalidDataException("Doppelter Befehl "+number);
        }

        IEnumerator RehearsalFrames(string dir,StringBuilder report)
        {
            showFps=false;
            yield return StartQuarryCheck();
            VerifyShift(economy.FinaleUnlocked && !economy.Completed && digSite.Survey(true).Ready,"Kampagnenprofil fehlt");
            rig.GetComponent<CharacterController>().enabled=false;
            var host=net.LocalPlayerId;
            var crew=new[]{host,"test_hand_A","test_hand_B","test_hand_C"};
            var station=new int[4]; var work=new int[4]; var heat=new int[4]; var cuts=new int[4];
            for(int role=1;role<4;role++)
            {
                Joined(crew[role]);
                RehearsalMove(crew[role],new Vector3(3,.05f,-.46f),role);
            }
            rig.transform.position=new Vector3(4.8f,.05f,-3.7f);
            if(economy.Get(host).Inventory>0) Send(Act.Deposit);
            rig.transform.position=new Vector3(10,.05f,-.46f);
            StartMirror();
            long old=economy.Delivered;
            for(int beat=0;beat<104;beat++)
            {
                bool full=true;
                for(int role=0;role<4;role++)
                {
                    var who=crew[role];
                    var account=economy.Get(who);
                    if(account.Inventory>=18000 && heat[role]>=2 && cuts[role]>=8) continue;
                    full=false;
                    var feet=new Vector3(CrewLane(role,station[role]),.05f,-.46f);
                    if(role!=0) RehearsalMove(who,feet,role);
                    int tool=work[role]%5==0?3:4;
                    if(!CrewAim(account,feet,work[role],tool,out var aim))
                    { station[role]++; continue; }
                    int before=field.Revision;
                    if(role==0)
                    {
                        rig.transform.SetPositionAndRotation(feet,Quaternion.identity);
                        rig.Eye.transform.LookAt(aim); Equip(tool); Send(Act.Cut,tool);
                    }
                    else RehearsalSend(who,Act.Cut,tool,aim);
                    if(field.Revision>before) { if(tool==3) heat[role]++; else cuts[role]++; }
                    if(++work[role]%30==0) station[role]++;
                }
                if(full) break;
                TickWorkshop(150);
                yield return new WaitForSecondsRealtime(.15f);
            }
            RefreshDig();
            ToggleOrdersKey(true);yield return null;yield return null;
            VerifyShift(finalSurvey.Ready && CheckPin(Sign.Rocket)!=CheckPin(Sign.Fire),"Startplatz einzeln erreichbar");
            int followed=-1,team=0;
            for(int pin=0;pin<pinCount;pin++)
            {
                var member=pins[pin];
                if(member.Friend==null) continue;
                VerifyShift(member.Visible && HitPin(member.Point)==pin,"Teammarke einzeln wählbar");
                if(member.Friend==crew[2]) followed=pin;
                team++;
            }
            VerifyShift(team==3 && followed>0,"Drei Gäste auf der Revierkarte");
            yield return ClickAt(pins[followed].Point);
            VerifyShift(teamTarget==crew[2] && waypoint==peers[crew[2]].Feet,"Gast statt statischem Wegpunkt");
            gamepad.Clear();yield return null;
            yield return GalleryFrame(dir,"00-Teamkarte.png",report);
            yield return ClickAt(ModeTab(true).center);
            gamepad.Clear();yield return null;
            VerifyShift(atlas3D && teamTarget==crew[2],"Gast in der 3D-Ansicht beibehalten");
            yield return GalleryFrame(dir,"00-Teamrelief.png",report);
            ToggleOrdersKey(true);gamepad.Clear();
            int expected=0;
            for(int role=0;role<4;role++)
            {
                var who=crew[role];
                int taken=economy.Get(who).Inventory;
                report.AppendLine("Platz "+(role+1)+" · "+cuts[role]+" Schnitte, "+heat[role]+" Wärmekontakte, "+taken+" mWU.");
                VerifyShift(taken>=18000 && cuts[role]>=8 && heat[role]>=2,"Werkstattschicht unvollständig "+report);
                var drop=new Vector3(4.8f,.05f,-3.78f);
                if(role==0) { rig.transform.position=drop; rig.Eye.transform.LookAt(Workshop.Furnace); Send(Act.Deposit); }
                else
                {
                    RehearsalMove(who,new Vector3(drop.x,drop.y,-.46f),role);
                    RehearsalMove(who,drop,role);
                    RehearsalSend(who,Act.Deposit,0,Workshop.Furnace);
                }
                expected+=taken;
                VerifyShift(economy.Get(who).Inventory==0 && economy.Delivered==old+expected,"Abgabe falsch "+who);
            }
            TrackDestination();
            VerifyShift(teamTarget==crew[2] && waypoint==peers[crew[2]].Feet,"Gast bis zum Ofen verfolgen");
            report.AppendLine("Drei einzelne Mannschaftsmarken, die gewählte Marke folgte Gast 2 bei der Rückkehr zum Ofen.");
            ClearDestination();
            var maker=crew[1]; var catcher=crew[2];
            var spot=new Vector3(CrewLane(1,2),.05f,-.46f);
            RehearsalMove(maker,new Vector3(4.8f,.05f,-.46f),1);
            RehearsalMove(maker,spot,1);
            RehearsalMove(catcher,new Vector3(4.8f,.05f,-.46f),2);
            RehearsalMove(catcher,spot,2);
            for(int i=0;i<25 && !economy.CanSweep(maker);i++)
            {
                if(!CrewAim(economy.Get(maker),spot,i,4,out var contact)) break;
                yield return new WaitForSecondsRealtime(.14f);
                RehearsalSend(maker,Act.Cut,4,contact);
            }
            VerifyShift(economy.CanSweep(maker),"Gast hat zu wenig Schwung");
            yield return new WaitForSecondsRealtime(.16f);
            var oldPoint=new Vector3(spot.x,0,.57f);
            var look=oldPoint-spot-Vector3.up*1.52f;
            bool reachable=field.Probe(new WaxMaxing.World.WaxPoint(spot.x,spot.y+1.52f,spot.z),
                new WaxMaxing.World.WaxPoint(look.x,look.y,look.z),4,economy.Get(maker).Hardness(4),
                economy.Get(maker).ReachBonus,ClearWorkDistance,out _,out _,out var legal,out _) && legal;
            report.AppendLine("Ursprüngliches Gruppenziel noch schneidbar: "+reachable+".");
            if(!CrewAim(economy.Get(maker),spot,21,4,out var sweeping))
                throw new InvalidDataException("Im bereits ausgeräumten Feld fehlt die Schnittkante: "+spot+" / "+reachable);
            int revision=field.Revision;
            RehearsalSend(maker,Act.Fan,4,sweeping);
            int slot=MarkFor(maker);
            VerifyShift(slot>=0,"Kein kooperativer Goldspan: "+spot+" → "+sweeping+" Revision "+revision+
                " → "+field.Revision+" / Schwung "+economy.Get(maker).Momentum+" / Erreichbar vorher "+reachable);
            CurlFrame(.62f);
            int prior=economy.Get(maker).Momentum;
            RehearsalSend(catcher,Act.Cut,4,curls[slot].At);
            VerifyShift(MarkFor(maker)<0 && economy.Get(maker).Momentum==prior+Economy.TeamCatch,"Doppelzug nicht bestätigt");
            report.AppendLine("Gast 1 setzt den Goldspan, Gast 2 löst ihn mit einem Schnitt aus. Doppelbefehl ignoriert.");
            CheckMirror(report,false);
            for(int role=1;role<4;role++)
            {
                var p=new Vector3(4.25f+(role-2)*1.12f,.05f,-1.47f);
                RehearsalMove(crew[role],p,role);
                RehearsalSend(crew[role],Act.Ready,0,new Vector3(4.25f,1.52f,-4f));
                AdvanceVisitorFacing(peers[crew[role]],1);
            }
            galleryCloseup=true;
            rig.Eye.transform.Find("Werkzeughand").gameObject.SetActive(false);
            rig.Eye.transform.position=new Vector3(4.25f,1.22f,-3.78f);
            rig.Eye.transform.LookAt(new Vector3(4.25f,.96f,-1.47f));
            yield return new WaitForSecondsRealtime(.7f);
            yield return GalleryFrame(dir,"01-Mannschaft.png",report);
            galleryCloseup=false;
            Send(Act.Ready,1); Send(Act.Ready,1);
            VerifyShift(ReadyCount==1 && !economy.Completed,"Doppelstimme");
            Send(Act.Ready,0); VerifyShift(ReadyCount==0,"Stimme blieb erhalten");
            Send(Act.Ready,1);
            for(int i=1;i<4;i++)
            {
                VerifyShift(ReadyCount==i && !economy.Completed,"Fehler bei der Abstimmung");
                RehearsalSend(crew[i],Act.Ready,1,Workshop.Terminal);
            }
            VerifyShift(economy.Completed && finalePresented && GameSave.Load(savePath).Game.Completed,"Abschluss fehlt");
            VerifyShift(CanWear(CrownHat),"Sonnenkrone fehlt");
            var snapshot=ReadSnapshot(Capture(),out var book);
            VerifyShift(snapshot.Revision==field.Revision && book.Completed && book.Delivered==old+expected,"Abweichung im Anschlusszustand");
            for(int i=0;i<=90;i++)
            {
                liftedAt=Time.unscaledTime-i*.1f;
                RunLaunchCamera();
                if(i==3 || i==13 || i==28 || i==39 || i==54 || i==70 || i==90)
                    yield return GalleryFrame(dir,"02-Start-"+i+".png",report);
                yield return null;
            }
            VerifyShift(page==Page.Finished,"Abschlussbild fehlt");
            yield return PortraitCheck(true,dir,report);
            LeavePresentation();
            VerifyShift(playing && page==Page.Game && economy.Completed,"Rückkehr misslungen");
            report.AppendLine("Eine Instanz mit drei simulierten Gästen. "+expected+
                " mWU abgegeben. Doppelbefehle verworfen. Rücknahme, vier Stimmen, Speicherstand, Start und Rückkehr.");
            EndSession();
        }
    }
}
