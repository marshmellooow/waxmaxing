using System;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.Network;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // Test-only peer. A transport, an identity and two plain data objects.
        // No second Shift, camera, physics scene, window or player process.
        sealed class WireGuest
        {
            public readonly CoopSession Link;
            public readonly WorkerLook Look;
            readonly System.Collections.Generic.Dictionary<string,(int pose,ushort packed,int tool)> clothing=
                new System.Collections.Generic.Dictionary<string,(int,ushort,int)>();
            public string Id => Link.LocalPlayerId;
            public WaxField World;
            public Economy Book;
            public Vector3 Feet=Workshop.Spawn;
            public int PoseNo,Snaps,Contacts,Proofs,Received,Corrections,Suns,Hits,Heat,Deposits,Volume;
            public long CommandNo;
            public UpgradeId Suggested;
            public string Status;
            public Exception Error;

            public WireGuest(int seat,string profile)
            {
                Link=new GameObject("UDP-Prüfplatz "+seat).AddComponent<CoopSession>();
                Look=new WorkerLook(seat==1?2:seat==2?5:7,seat+4,4-seat,seat+4,seat+3);
                Link.Configure(Path.Combine(profile,"Prüfplatz"+seat),null,ReceiveWorld,Receive,null);
                Link.StatusChanged+=s=>Status=s;
                Link.PresenceReceived+=(sender,pose)=>{
                    if(sender==Id || (pose.Length!=15 && pose.Length!=17)) return;
                    Received++;
                    if(pose.Length!=17) return;
                    using(var packet=new BinaryReader(new MemoryStream(pose,false)))
                    {
                        var move=ReadPose(packet);
                        if(move.Valid && WorkerLook.TryUnpack(packet.ReadUInt16(),out var look) &&
                            (!clothing.TryGetValue(sender,out var old) || old.pose<move.Number))
                            clothing[sender]=(move.Number,look.Packed,move.Tool);
                    }
                };
            }

            void ReceiveWorld(byte[] bytes)
            {
                try
                {
                    World=ReadSnapshot(bytes,out Book);
                    CommandNo=Book.Get(Id).LastAction;
                    Snaps++;
                }
                catch(Exception e) { Error=e; }
            }

            void Receive(byte[] data)
            {
                if(Error!=null) return;
                try
                {
                    using(var r=new BinaryReader(new MemoryStream(data,false)))
                    {
                        switch((Change)r.ReadByte())
                        {
                            case Change.Balance:
                                Book=Economy.Decode(GetBlob(r,Economy.MaxEncoded));
                                break;
                            case Change.World:
                                Apply(GetBlob(r,8192));
                                break;
                            case Change.Contact:
                                var c=ReadContact(r);
                                Apply(c.Delta); Book=c.Balances; Contacts++;
                                if(c.Sunburst) Suns++;
                                if(c.Maker==Id) { if(c.Amount>0) Hits++; else if(c.Tool==3) Heat++; }
                                break;
                            case Change.Correction:
                                string who=r.ReadString();
                                var p=ReadPoint(r);
                                if(who==Id) { Feet=p; Corrections++; }
                                break;
                            case Change.Feedback:
                                var owner=r.ReadString();
                                var act=(Act)r.ReadByte();
                                int value=r.ReadInt32();
                                ReadPoint(r);
                                if(owner==Id && act==Act.Deposit && value>0) { Deposits++; Volume+=value; }
                                if(owner==Id && act==Act.Suggest) Suggested=(UpgradeId)value;
                                break;
                            case Change.Readiness:
                                ReadReadiness(r,Book);
                                break;
                            case Change.Launch:
                                CompletionRun.Read(r,true);
                                break;
                            default: throw new InvalidDataException("Unbekannter Schichtwechsel im UDP-Test.");
                        }
                        EndOfPacket(r);
                    }
                }
                catch(Exception e) { Error=e; }
            }

            void Apply(byte[] delta)
            {
                if(World==null || !World.ApplyDelta(delta))
                    throw new InvalidDataException("Fehlende Wachsänderung bei "+World?.Revision);
            }

            void Pose(BinaryWriter w,Vector3 aim,int tool)
            {
                w.Write(++PoseNo);
                WritePoint(w,Feet);
                var e=Quaternion.LookRotation(aim).eulerAngles;
                w.Write((short)Mathf.RoundToInt(Mathf.DeltaAngle(0,e.y)*100));
                w.Write((short)Mathf.RoundToInt(Mathf.DeltaAngle(0,e.x)*100));
                w.Write((byte)tool);
            }
            public bool Sees(string player,WorkerLook look,int tool)=>
                clothing.TryGetValue(player,out var item) && item.packed==look.Packed && item.tool==tool;

            public void ShowLook(WorkerLook look,int tool)
            {
                Link.SendPresence(Packet(w=>{
                    Pose(w,Vector3.forward,tool);
                    w.Write(look.Packed);
                }));
            }

            public void Move(Vector3 to,float distance)
            {
                Vector3 v=to-Feet;
                Feet=Vector3.MoveTowards(Feet,to,distance);
                Link.SendPresence(Packet(w=>{
                    Pose(w,v.sqrMagnitude>.0001f?v:Vector3.forward,4);
                    w.Write(Look.Packed);
                }));
            }
            public void Issue(Act act,Vector3 target,int tool,bool duplicate=false,int arg=0)
            {
                var message=Packet(w=>{
                    w.Write((byte)act); w.Write(act==Act.Cut || act==Act.Fan?tool:arg); w.Write(++CommandNo);
                    Pose(w,target-Feet-Vector3.up*1.52f,tool);
                });
                Link.SendCommand(message);
                if(duplicate) { Link.SendCommand(message); Proofs++; }
                if(act==Act.Recall) Feet=Workshop.Spawn;
            }
            public long Motor(int order)
            {
                var message=Packet(w=>
                {
                    w.Write((byte)Act.Motor); w.Write(order); w.Write(++CommandNo);
                    Pose(w,Vector3.forward,0);
                });
                Link.SendCommand(message);
                Link.SendCommand(message);
                Proofs++;
                return CommandNo;
            }
            public long SendRoute(int edition,params RailPoint[] path)
            {
                var message=Packet(w=>
                {
                    w.Write((byte)Act.GuidePad); w.Write(0); w.Write(++CommandNo);
                    Pose(w,Vector3.forward,4);
                    w.Write(edition);
                    foreach(var node in path) node.Write(w);
                });
                Link.SendCommand(message);
                Link.SendCommand(message);
                Proofs++;
                return CommandNo;
            }
            public long Turn(int slot,ulong expected,ulong design)
            {
                var message=Packet(w=>
                {
                    w.Write((byte)Act.Beacon); w.Write(slot); w.Write(++CommandNo);
                    Pose(w,Vector3.forward,4);
                    w.Write(expected); w.Write(design);
                });
                Link.SendCommand(message);
                Link.SendCommand(message);
                Proofs++;
                return CommandNo;
            }
        }
    }
}
