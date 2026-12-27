using System;
using System.IO;
using System.Linq;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static uint SnapshotVersion => Stage>=6?0x42534D57u:0x31534D57u;
        const int FixedWorld = 1 << 8;
        const int SolidSurfaces = FixedWorld | 1 << 9;
        static readonly Func<WaxPoint,WaxPoint,float,float> ClearWorkDistance=CheckFixture;
        enum Change : byte { Balance, World, Contact, Feedback, Correction, Readiness, Launch }
        int poseNumber;
        bool inCut;
        byte[] reportedBalance;

        static byte[] Packet(Action<BinaryWriter> fill)
        {
            using (var bytes = new MemoryStream())
            using (var writer = new BinaryWriter(bytes))
            {
                fill(writer);
                writer.Flush();
                return bytes.ToArray();
            }
        }

        static void PutBlob(BinaryWriter w, byte[] bytes) { w.Write(bytes.Length); w.Write(bytes); }
        static byte[] GetBlob(BinaryReader r, int limit)
        {
            int n=r.ReadInt32();
            if(n<0 || n>limit || n>r.BaseStream.Length-r.BaseStream.Position)
                throw new InvalidDataException("Ungültige Datenlänge im Werkstattstand.");
            return r.ReadBytes(n);
        }
        static void EndOfPacket(BinaryReader r)
        {
            if(r.BaseStream.Position!=r.BaseStream.Length) throw new InvalidDataException("Unerwartete Zusatzdaten.");
        }

        byte[] Capture() { return EncodeSnapshot(field,economy,launchReady.ToArray(),curls); }

        static byte[] EncodeSnapshot(WaxField world,Economy ledger,string[] ready,GoldCurl[] visible)
        {
            return Packet(w => {
                w.Write(SnapshotVersion); w.Write((byte)Stage);
                PutBlob(w,world.Capture()); PutBlob(w,ledger.Encode());
                if(Stage>=5) WriteReadiness(w,ready);
                if(Stage>=6)
                {
                    var active=visible.Where(c=>c.Maker!=null && ledger.IsOnline(c.Maker)).ToArray();
                    w.Write((byte)active.Length);
                    foreach(var curl in active) WriteCurl(w,curl);
                }
            });
        }
        static WaxField ReadSnapshot(byte[] bytes,out Economy balances)
        { return ReadSnapshot(bytes,out balances,out _,out _); }
        static WaxField ReadSnapshot(byte[] bytes,out Economy balances,out string[] ready,out GoldCurl[] visible)
        {
            using(var r=new BinaryReader(new MemoryStream(bytes,false)))
            {
                if(r.ReadUInt32()!=SnapshotVersion || r.ReadByte()!=Stage)
                    throw new InvalidDataException("Die Werkstatt verwendet eine andere Spielversion.");
                var wax=GetBlob(r,26*1024*1024);
                balances=Economy.Decode(GetBlob(r,Economy.MaxEncoded));
                ready=Stage>=5 ? ReadReadiness(r,balances) : Array.Empty<string>();
                visible=Stage>=6?ReadCurls(r,balances):Array.Empty<GoldCurl>();
                EndOfPacket(r);
                if(wax.Length<32) throw new InvalidDataException("Unvollständige Werkstatt.");
                int width=BitConverter.ToInt32(wax,4), height=BitConverter.ToInt32(wax,8), depth=BitConverter.ToInt32(wax,12);
                bool legacy=width==(Stage>=4?400:48) && height==(Stage>=4?48:16) && depth==(Stage>=4?200:32);
                bool basin=Stage>=6 && width==WaxField.DuneWidth && height==WaxField.DuneHeight && depth==WaxField.DuneDepth;
                if(!legacy && !basin) throw new InvalidDataException("Unpassende Werkstattgröße.");
                var world=WaxField.Restore(wax);
                if(world.Dunes!=basin || world.LayoutSeed!=balances.ExpeditionSeed) throw new InvalidDataException("Unpassendes Geländeformat.");
                return world;
            }
        }
        void Restore(byte[] bytes)
        {
            var wax=ReadSnapshot(bytes,out var balances,out var ready,out var visible);
            ConfirmRoster(balances);
            bool onMap=vehicleMap;
            bool driving=playing && (page==Page.Driving || atWheel);
            int spectator=driving && watchOnly?watchSlot:-1;
            SetWorld(wax,balances);
            Array.Copy(visible,curls,visible.Length);
            ResetReady(); launchReady.UnionWith(ready);
            sequence=Math.Max(sequence,economy.Get(net.LocalPlayerId).LastAction);
            if(driving)
            {
                int seat=economy.Driving(net.LocalPlayerId);
                if(seat>=0) WatchMotor(seat,false);
                else if(spectator>=0 && economy.MotorPool && economy.Phase>=economy.Motor(spectator).UnlockPhase)
                    WatchMotor(spectator,true);
                else SetPage(Page.Garage);
                if(onMap && page==Page.Driving) ShowVehicleMap();
            }
        }
        void ConfirmRoster(Economy balances)
        {
            if(balances.HostId!=net.HostPlayerId || !balances.IsOnline(net.LocalPlayerId))
                throw new InvalidDataException("Werkstatt und angemeldetes Profil stimmen nicht überein.");
        }

        void Publish(Change kind,Action<BinaryWriter> fill)
        {
            if(owner && networked && net.IsConnected)
                net.PublishDelta(Packet(w=>{ w.Write((byte)kind); fill(w); }));
        }
        void WorldChanged(byte[] wax)
        {
            // A tool contact includes its wax delta and credit together after both have committed.
            if(!inCut && mirrorField!=null && !mirrorField.ApplyDelta(wax))
                throw new InvalidDataException("Der Abgleich des Wachsfelds ist fehlgeschlagen.");
            if(!inCut) Publish(Change.World,w=>PutBlob(w,wax));
        }
        void SendState()
        {
            if(!networked || !owner || !net.IsConnected || net.PlayerIds.Count<2) return;
            var bytes=economy.Encode();
            if(reportedBalance!=null && bytes.AsSpan().SequenceEqual(reportedBalance)) return;
            Publish(Change.Balance,w=>PutBlob(w,bytes));
            reportedBalance=bytes;
        }
        void AcceptBalance(Economy balances)
        {
            ConfirmRoster(balances);
            if(balances.ExpeditionSeed!=field.LayoutSeed) throw new InvalidDataException("Abweichender Startplatz.");
            var previous=economy.Get(net.LocalPlayerId);
            var next=balances.Get(net.LocalPlayerId);
            CoinReceipt(next.Money/Economy.Coin-previous.Money/Economy.Coin);
            if(next.ToolTier>previous.ToolTier) Equip(next.ToolTier);
            economy=balances;
            sequence=Math.Max(sequence,next.LastAction);
        }
        void ApplyChange(byte[] bytes)
        {
            using(var r=new BinaryReader(new MemoryStream(bytes,false)))
            {
                switch((Change)r.ReadByte())
                {
                    case Change.Balance:
                        var book=Economy.Decode(GetBlob(r,Economy.MaxEncoded));
                        EndOfPacket(r); AcceptBalance(book);
                        break;
                    case Change.World:
                        var wax=GetBlob(r,8192); EndOfPacket(r);
                        if(!field.ApplyDelta(wax)) net.RequestSnapshot();
                        break;
                    case Change.Contact:
                        ApplyContact(ReadContact(r));
                        break;
                    case Change.Feedback:
                        var id=r.ReadString();
                        var act=(Act)r.ReadByte();
                        int value=r.ReadInt32();
                        var at=ReadPoint(r); EndOfPacket(r);
                        ShowEvent(id,act,value,at);
                        break;
                    case Change.Correction:
                        string who=r.ReadString(); var feet=ReadPoint(r); EndOfPacket(r);
                        if(who==net.LocalPlayerId && playing) rig.ReconcileFeet(feet);
                        break;
                    case Change.Readiness:
                        var ready=ReadReadiness(r,economy); EndOfPacket(r);
                        ResetReady(); launchReady.UnionWith(ready); break;
                    case Change.Launch:
                        var finish=CompletionRun.Read(r,true);
                        EndOfPacket(r);
                        if(!owner) BeginConfirmedLaunch(finish);
                        break;
                    default: throw new InvalidDataException("Unbekannte Weltänderung.");
                }
            }
        }

        // Centimetres and hundredths of a degree fit the entire planned dig site into shorts.
        static void WritePoint(BinaryWriter w,Vector3 p)
        {
            w.Write((short)Mathf.Clamp(Mathf.RoundToInt(p.x*100),short.MinValue,short.MaxValue));
            w.Write((short)Mathf.Clamp(Mathf.RoundToInt(p.y*100),short.MinValue,short.MaxValue));
            w.Write((short)Mathf.Clamp(Mathf.RoundToInt(p.z*100),short.MinValue,short.MaxValue));
        }
        static Vector3 ReadPoint(BinaryReader r) { return new Vector3(r.ReadInt16(),r.ReadInt16(),r.ReadInt16())*.01f; }
        void WritePose(BinaryWriter w)
        {
            w.Write(++poseNumber); WritePoint(w,rig.transform.position);
            var angles=page==Page.Intro?filmPlayerAim:page==Page.Driving?motorAim:PlayAim.eulerAngles;
            w.Write((short)Mathf.RoundToInt(Mathf.DeltaAngle(0,angles.y)*100));
            w.Write((short)Mathf.RoundToInt(Mathf.DeltaAngle(0,angles.x)*100));
            w.Write((byte)(selected | (rig.Thrusting ? 128 : 0)));
        }
        struct Pose
        {
            public int Number, Tool;
            public bool Thrusting;
            public Vector3 Feet;
            public float Yaw, Pitch;
            public Vector3 Aim { get { return Quaternion.Euler(Pitch,Yaw,0)*Vector3.forward; } }
            public bool Valid { get { return Number>0 && Mathf.Abs(Pitch)<=89 && Mathf.Abs(Yaw)<=180 && Tool<ToolNames.Length; } }
        }
        static Pose ReadPose(BinaryReader r)
        {
            var pose=new Pose { Number=r.ReadInt32(), Feet=ReadPoint(r), Yaw=r.ReadInt16()*.01f, Pitch=r.ReadInt16()*.01f };
            int gear=r.ReadByte(); pose.Tool=gear&127; pose.Thrusting=(gear&128)!=0;
            return pose;
        }
        // A periodic extended pose refreshes cosmetics for late joiners. All other poses and
        // gameplay commands retain their original format, including for older peers.
        float nextLookPresence;
        byte[] PoseBytes()
        {
            if(Time.unscaledTime<nextLookPresence) return Packet(WritePose);
            nextLookPresence=Time.unscaledTime+1.2f;
            return Packet(w=>{WritePose(w); w.Write(localLook.Packed);});
        }
        byte[] CommandBytes(Act act,int arg,long ticket)
        {
            return Packet(w=>{ w.Write((byte)act); w.Write(arg); w.Write(ticket); WritePose(w); });
        }
        void Send(Act action,int arg=0)
        {
            if(!playing || economy==null) return;
            sequence=Math.Max(sequence,economy.Get(net.LocalPlayerId).LastAction)+1;
            var bytes=CommandBytes(action,arg,sequence);
            if(networked) net.SendCommand(bytes);
            else HandleCommand(net.LocalPlayerId,bytes);
        }

        bool Place(string id,Visitor visitor,Pose pose,WorkerLook? appearance=null)
        { return PlaceAt(id,visitor,pose,appearance,Time.unscaledTime); }

        bool PlaceAt(string id,Visitor visitor,Pose pose,WorkerLook? appearance,float now)
        {
            if(pose.Number<=visitor.PoseNumber) return (visitor.Feet-pose.Feet).sqrMagnitude<.56f;
            visitor.PoseNumber=pose.Number;
            var p=pose.Feet;
            if(p.x< -4 || p.z< -8.5f || p.y< -field.ZeroRow*WaxField.Cell-3 || p.y>(Stage>=4?64f:3.2f) ||
               p.x>field.Width*WaxField.Cell+4 || p.z>field.Depth*WaxField.Cell+2.5f) return false;
            float dt=Mathf.Clamp(now-visitor.Seen,0,.65f);
            visitor.Seen=now;
            var step=p-visitor.Feet;
            if(owner && !AllowGuestStep(id,visitor,pose,step,now,dt)) return false;
            visitor.InvalidSince=-1;
            visitor.Feet=p;
            var heading=visitor.Model ? visitor.Model.transform.rotation : Quaternion.Euler(0,pose.Yaw,0);
            if(appearance.HasValue && !appearance.Value.Equals(visitor.Look) && Time.unscaledTime>=visitor.DressingAt)
            {
                var next=appearance.Value;
                if(visitor.Model && visitor.Look.Body==next.Body)
                    WorkerToolModels.SetAvatarDyes(visitor.Model.transform,next);
                else if(visitor.Model)
                {
                    visitor.Model.SetActive(false); Destroy(visitor.Model);
                    visitor.Model=null; visitor.Hand=visitor.Tool=null;
                }
                visitor.Look=next; visitor.DressingAt=now+.35f;
            }
            if(!visitor.Model)
            {
                BuildVisitor(visitor);
                visitor.Model.transform.SetPositionAndRotation(p,heading);
                visitor.Duration=0;
            }
            else if(step.sqrMagnitude>1e-8f)
            {
                if(visitor.Duration==0) visitor.DisplayVelocity=Vector3.zero;
                visitor.Duration=Mathf.Clamp(.055f+dt*.25f,.055f,.095f);
                if((p-visitor.Model.transform.position).sqrMagnitude>16f)
                {
                    visitor.Model.transform.position=p;
                    visitor.Duration=0;
                }
            }
            visitor.AimYaw=pose.Yaw; visitor.AimPitch=pose.Pitch;
            if(step.x*step.x+step.z*step.z>.000025f || pose.Thrusting) visitor.WalkFacingUntil=now+.18f;
            visitor.Stride.LookDirection(pose.Aim);
            AdvanceVisitorFacing(visitor,0);
            PoseEquipment(visitor,economy.IsOnline(id)?economy.Get(id):null,pose.Tool,pose.Thrusting);
            return true;
        }
        static void AdvanceVisitorFacing(Visitor visitor,float dt)
        {
            var body=visitor.Model.transform;
            if(visitor.Duration>0 && dt>0)
            {
                body.position=Vector3.SmoothDamp(body.position,visitor.Feet,ref visitor.DisplayVelocity,
                    visitor.Duration,Mathf.Infinity,dt);
                if((body.position-visitor.Feet).sqrMagnitude<.000016f)
                {
                    body.position=visitor.Feet;
                    visitor.Duration=0;
                }
            }
            float yaw=body.eulerAngles.y;
            float gap=Mathf.DeltaAngle(yaw,visitor.AimYaw);
            // Planted feet allow a sideways glance. A walking worker turns into the aim.
            float freeAngle=Time.unscaledTime<visitor.WalkFacingUntil ? 0f : 32f;
            float follow=gap-Mathf.Clamp(gap,-freeAngle,freeAngle);
            yaw+=Mathf.Clamp(follow,-240f*dt,240f*dt);
            body.rotation=Quaternion.Euler(0,yaw,0);
            float wristYaw=Mathf.Clamp(Mathf.DeltaAngle(yaw,visitor.AimYaw),-40f,40f);
            visitor.Stride.AimGrip(visitor.AimPitch,wristYaw);
        }
        void BuildVisitor(Visitor v,string casting=null)
        {
            v.WithinCamera=false;
            v.Model=new GameObject("Fachkraft");
            v.Hand=WorkerToolModels.BuildAvatar(site,v.Model.transform,v.Look,casting);
            v.Stride=v.Model.GetComponent<WorkerStride>();
        }
        void Correct(string id,Visitor v)
        {
            if(!owner || !playing || !CorrectionDue(v,Time.unscaledTime)) return;
            v.CorrectAt=Time.unscaledTime+.5f;
            Publish(Change.Correction,w=>{ w.Write(id); WritePoint(w,v.Feet); });
        }
        void ReceivePose(string id,byte[] bytes)
        {
            if(id==net.LocalPlayerId || bytes==null || (bytes.Length!=15 && bytes.Length!=17) || economy==null || LaunchPlaying || !peers.TryGetValue(id,out var v)) return;
            using(var r=new BinaryReader(new MemoryStream(bytes,false)))
            {
                var pose=ReadPose(r);
                if(!pose.Valid || pose.Number<=v.PoseNumber || owner && !economy.IsOnline(id)) return;
                WorkerLook? appearance=null;
                if(bytes.Length==17)
                {
                    if(!WorkerLook.TryUnpack(r.ReadUInt16(),out var look)) return;
                    appearance=look;
                }
                if(!Place(id,v,pose,appearance)) Correct(id,v);
            }
        }

        void HandleCommand(string id,byte[] bytes)
        {
            if(!owner || economy==null || !economy.IsOnline(id) || bytes==null || bytes.Length<28) return;
            bool course=bytes[0]==(byte)Act.GuidePad;
            if(course?(bytes.Length<32 || bytes.Length>32+4*PadState.MaxPoints || bytes.Length%4!=0):
                bytes.Length!=(bytes[0]==(byte)Act.Beacon?44:28)) return;
            using(var r=new BinaryReader(new MemoryStream(bytes,false)))
            {
                var action=(Act)r.ReadByte(); int arg=r.ReadInt32(); long ticket=r.ReadInt64();
                var pose=ReadPose(r);
                if(!pose.Valid || action>Act.Motor || ticket<=0 || ticket==long.MaxValue) return;
                if(LaunchPlaying && action!=Act.Recall) return;
                var person=economy.Get(id);
                if(ticket-person.LastAction>1024 || !economy.BeginAction(id,ticket)) return;
                var feet=rig.transform.position;
                if(id!=net.LocalPlayerId)
                {
                    if(!peers.TryGetValue(id,out var v)) return;
                    if(action==Act.Recall)
                    {
                        v.Feet=Workshop.Spawn; v.GroundHeight=v.Feet.y; v.AirSince=v.FallSpeed=0;
                        v.InvalidSince=-1; v.JetLeft=person.JetSeconds; v.LastGroundAt=Time.unscaledTime;
                        v.PoseNumber=Math.Max(v.PoseNumber,pose.Number); v.Seen=Time.unscaledTime;
                        v.Duration=0;
                        if(v.Model) v.Model.transform.position=v.Feet; return;
                    }
                    // Radio controls do not move the operator. In particular a
                    // reconnect may carry the last pose from the previous session.
                    // Only ordinary presence packets can move a remote driver.
                    // A reliable action may arrive after newer, unordered movement.
                    // Its old aim must never pull a walking guest back.
                    bool older=pose.Number<=v.PoseNumber;
                    if(action!=Act.Motor && !Place(id,v,pose)) { if(!older) Correct(id,v); return; }
                    feet=v.Feet;
                    if(action==Act.Suggest || action==Act.Ping)
                    {
                        if(Time.unscaledTime<v.SignalAt) return;
                        v.SignalAt=Time.unscaledTime+1;
                    }
                }
                if(action==Act.Recall) return;
                if(action==Act.Motor)
                {
                    if(!GoldEnabled || trial || rehearsalView) return;
                    bool ok=economy.Operate(id,arg);
                    if(MotorCommand.Action(arg)==MotorAction.Input) return;
                    if(ok && MotorCommand.Action(arg)!=MotorAction.Blade)
                        saveAt=Mathf.Min(saveAt,Time.unscaledTime+2.2f);
                    SendState();
                    BroadcastEvent(id,Act.Motor,ok?arg:-1,feet);
                    return;
                }
                if(economy.Driving(id)>=0) return;
                var eye=feet+Vector3.up*1.52f;
                if(action==Act.Cut || action==Act.Fan)
                {
                    if(trial && (!Racing || !sprint.Active || page!=Page.Game || arg!=Track.Tool)) return;
                    if(action==Act.Fan && (!GoldEnabled || !economy.CanSweep(id))) return;
                    if(Stage>0 && arg==pose.Tool && arg<=(Stage<=2?2:person.ToolTier))
                        Work(id,eye,pose.Aim,arg,person,ticket,action==Act.Fan);
                    return;
                }
                if(action==Act.Ping)
                {
                    bool solid=Physics.Raycast(eye,pose.Aim,out var hit,28,SolidSurfaces,QueryTriggerInteraction.Ignore);
                    int face=0;
                    if(solid)
                        for(int i=1;i<PadAxes.Length;i++)
                            if(Vector3.Dot(PadAxes[i],hit.normal)>Vector3.Dot(PadAxes[face],hit.normal)) face=i;
                    BroadcastEvent(id,action,solid?face+1:0,solid?hit.point:eye+pose.Aim*4); return;
                }
                int value=arg;
                long purseBefore=economy.Get(net.LocalPlayerId).Money/Economy.Coin;
                switch(action)
                {
                    case Act.Beacon:
                        if(!GoldEnabled || trial) return;
                        var beforeLight=economy.Encode();
                        if(!economy.TurnBeacon(id,arg,r.ReadUInt64(),new BeaconDesign(r.ReadUInt64())))
                        { BroadcastEvent(id,action,-1,feet); return; }
                        if(!Save())
                        {
                            economy=Economy.Decode(beforeLight);
                            BroadcastEvent(id,action,-2,feet);
                            return;
                        }
                        SendState(); BroadcastEvent(id,action,arg,feet);
                        return;
                    case Act.GuidePad:
                        if(!GoldEnabled || trial) return;
                        int edition=r.ReadInt32();
                        var nodes=new RailPoint[(bytes.Length-32)/4];
                        for(int i=0;i<nodes.Length;i++) nodes[i]=RailPoint.Read(r);
                        var previous=economy.Encode();
                        if(!economy.GuidePad(id,arg,edition,nodes)) { BroadcastEvent(id,action,-1,feet); return; }
                        if(!Save())
                        {
                            economy=Economy.Decode(previous);
                            BroadcastEvent(id,action,-2,feet);
                            return;
                        }
                        SendState(); BroadcastEvent(id,action,arg,feet);
                        return;
                    case Act.Die:
                        if(!GoldEnabled || arg<0 || arg>(int)MakerDie.Courier || (int)person.Die==arg ||
                            !economy.ChooseDie(id,(MakerDie)arg)) return;
                        break;
                    case Act.Casino: if(Stage>=6) CasinoCommand(id,arg,feet); return;
                    case Act.Wick: if(Stage>=6 && !trial) WickCommand(id,arg,feet,pose.Aim); return;
                    case Act.PocketPick:
                    case Act.PocketUse:
                    case Act.PirateFind: if(Stage>=6) FindCommand(id,action,arg,feet); return;
                    case Act.CastBlade:
                        if(Stage<6) return;
                        if(!Near(feet,Workshop.Furnace)) {BroadcastEvent(id,action,-1,feet);return;}
                        var beforeCast=economy.Encode();
                        if(!economy.CastBlade(id,arg)) {BroadcastEvent(id,action,-1,feet);return;}
                        if(!Save()) { economy=Economy.Decode(beforeCast); BroadcastEvent(id,action,-1,feet);return; }
                        SendState(); BroadcastEvent(id,action,arg,Workshop.Furnace);
                        return;
                    case Act.Deposit:
                        if(!Near(feet,Workshop.Furnace)) return;
                        value=economy.Deposit(id); break;
                    case Act.Dispatch:
                    case Act.DispatchPad:
                        bool press=action==Act.DispatchPad;
                        if(!GoldEnabled || trial || (press?economy.PadDispatchAmount(id,arg)==0:
                            arg!=0 || economy.DispatchAmount(id)==0))
                        {
                            if(GoldEnabled && !trial) BroadcastEvent(id,action,0,feet);
                            return;
                        }
                        var from=press?PadFoot(economy.Pads[arg]):feet;
                        var beforeCargo=economy.Encode();
                        value=press?economy.DispatchPad(id,arg):economy.Dispatch(id);
                        if(value==0 || !Save())
                        {
                            economy=Economy.Decode(beforeCargo);
                            BroadcastEvent(id,action,0,feet);
                            return;
                        }
                        CoinReceipt(economy.Get(net.LocalPlayerId).Money/Economy.Coin-purseBefore);
                        previousCut.Remove(id);
                        SendState(); BroadcastEvent(id,action,value,from);
                        return;
                    case Act.Find:
                        if(Stage<3 || !ClaimAt(id,Stage==3?1:arg,feet,eye)) return;
                        value=Stage==3?1:arg;
                        break;
                    case Act.Spin: SpinAt(id,arg,eye,feet); return;
                    case Act.Boost:
                        if(Stage<3 || !economy.ActivateBoost()) { if(id==net.LocalPlayerId) Say("Der Boost braucht eine Ladung und Wachs im Ofen."); return; }
                        break;
                    case Act.Buy:
                    case Act.Learn:
                        if(Stage<3 || (action==Act.Buy && !Near(feet,Workshop.Terminal)) || !economy.Buy(id,(UpgradeId)arg)) return;
                        action=Act.Buy;
                        if(id==net.LocalPlayerId && person.ToolTier>selected &&
                           (arg==(int)UpgradeId.Scraper || arg==(int)UpgradeId.Shovel || arg==(int)UpgradeId.Lighter ||
                            arg==(int)UpgradeId.HotTool || arg==(int)UpgradeId.Flame)) Equip(person.ToolTier);
                        break;
                    case Act.Suggest:
                        if(Stage<3 || economy.PurchaseStatus(id,(UpgradeId)arg)!=PurchaseState.Suggest) return;
                        BroadcastEvent(id,action,arg,Workshop.Terminal); return;
                    case Act.Donate:
                        if(Stage<3 || !Near(feet,Workshop.Terminal) || !economy.Donate(id,arg)) return;
                        break;
                    case Act.PlacePad:
                    case Act.CollectPad:
                    case Act.PackPad:
                        if(!PadCommand(id,action,arg,feet,eye,pose.Aim))
                        {
                            if(GoldEnabled && arg>=0 && arg<economy.PadLimit) BroadcastEvent(id,action,-1,feet);
                            return;
                        }
                        break;
                    case Act.Ready: SetReady(id,arg); return;
                    default: return;
                }
                if(value!=0 || action!=Act.Deposit) Save();
                CoinReceipt(economy.Get(net.LocalPlayerId).Money/Economy.Coin-purseBefore);
                SendState(); BroadcastEvent(id,action,value,feet);
            }
        }

        static float CheckFixture(WaxPoint eye,WaxPoint direction,float reach)
        {
            return Physics.Raycast(new Vector3(eye.X,eye.Y,eye.Z),new Vector3(direction.X,direction.Y,direction.Z),
                out var fixture,reach,FixedWorld,QueryTriggerInteraction.Ignore) ? fixture.distance-.005f : reach;
        }

        void Work(string id,Vector3 eye,Vector3 aim,int tool,PlayerAccount person,long ticket,bool fan=false)
        {
            // Eight tool samples per second. One queued sample may arrive late with its successor.
            float now=shiftCheck || campaignCheck ? shiftCheckSeconds : Time.unscaledTime;
            if(!lastTool.TryGetValue(id,out float scheduled)) scheduled=now;
            if(!fan && scheduled>now+.125f) return;
            lastTool[id]=fan ? now+.24f : Mathf.Max(scheduled,now-.125f)+.125f;
            bool burst=GoldEnabled && !trial && !fan && tool!=3 && person.GoldenCuts==1;
            int nominal=fan?person.SweepBudget(tool):burst?person.SunBudget(tool):person.EdgeBudget(tool,ticket);
            float spanTime=shiftCheck || campaignCheck?now:rollClock;
            bool roll=fan && !trial && tool!=3 && previousCut.TryGetValue(id,out var trace) &&
                trace.Tool==tool && trace.Roll==RollingPass.Threshold && spanTime-trace.Time<=RollingPass.FullTime;
            if(roll) nominal=RollingPass.Budget(nominal);
            int space=economy.Free(id);
            int budget=Math.Min(space,nominal);
            WaxCutResult hit;
            inCut=true;
            long cutStart=WaxMeasurements.Start();
            try { hit=field.Cut(eye.x,eye.y,eye.z,aim.x,aim.y,aim.z,tool,budget,person.Hardness(tool),
                clearDistance:ClearWorkDistance,widthScale:fan?person.WidthScale(tool)*person.SweepWidth:person.EdgeWidth(tool),
                blade:person.Blade,reachBonus:person.ReachBonus,sweep:fan,roll:roll,cargoSpace:GoldEnabled && !trial?space:0,sunburst:burst); }
            finally { WaxMeasurements.Density(cutStart); inCut=false; }
            if(hit.Delta==null)
            {
                if(fan && hit.Status==WaxCutStatus.Miss)
                    BroadcastEvent(id,Act.Fan,0,eye);
                else if(hit.Status==WaxCutStatus.Full || hit.Status==WaxCutStatus.TooHard)
                    BroadcastEvent(id,Act.Cut,hit.Status==WaxCutStatus.TooHard ? -1-hit.Material : (int)hit.Status,eye);
                return;
            }
            int oldBlooms=economy.Blossoms;
            long oldPurse=economy.Get(net.LocalPlayerId).Money/Economy.Coin;
            economy.CreditWax(id,hit.Material,hit.MilliWu);
            economy.SpendGoldenCut(id,hit.MilliWu,fan);
            int band=RegisterCut(id,hit,fan,nominal,spanTime,aim,tool,roll);
            if(campaignCheck && band==RollingPass.Released) campaignRolls++;
            if(campaignCheck && hit.Fracture!=null)
            {
                campaignPlates++;
                if(hit.Fracture.Length>1) campaignLargePlates++;
                foreach(int cell in hit.Fracture) campaignBreakWeight+=cell&255;
            }
            CoinReceipt(economy.Get(net.LocalPlayerId).Money/Economy.Coin-oldPurse);
            if(id==net.LocalPlayerId) MarkLocalWork(hit.MilliWu>0,tool);
            var curl=CurlForCut(id,hit,fan,eye,aim,tool);
            ShareContact(id,hit,tool,fan?default:person.Blade,fan,economy.Blossoms-oldBlooms,curl,band);
            if(trial)
            {
                // Loan equipment feeds the return belt directly. No accounting or
                // transfers into the selected campaign take place in a time trial.
                Array.Clear(person.Cargo,0,person.Cargo.Length);
            }
            else if(Stage>=6)
            {
                WickCut(id,hit);
                OnFindCut(id,hit,tool,eye,aim);
            }
        }
        void ShareContact(string id,WaxCutResult hit,int tool,BladeProfile blade=default,bool fan=false,int blooms=0,CurlUpdate curl=default,int band=0)
        {
            ReceiveCurl(curl,id);
            surface.Feedback(hit,tool,sound:Stage<6 || id.Length!=0,worker:ContactSource(id),blade:blade,sweep:fan,local:id==net.LocalPlayerId);
            if(peers.TryGetValue(id,out var worker) && worker.Stride) worker.Stride.ConfirmStroke(tool);
            if(Stage>=6) GoldContact(id,new Vector3(hit.X,hit.Y,hit.Z),hit.Material,tool,hit.MilliWu,fan,blooms);
            if(Stage>=6) ShowRoll(id,new Vector3(hit.X,hit.Y,hit.Z),hit.Material,tool,band,fan);
            if(hit.Fracture!=null) ShowBreak(id,hit.Fracture,hit.Material);
            if(hit.Sunburst) ShowSun(id,new Vector3(hit.X,hit.Y,hit.Z),hit.Delta,hit.Material,hit.MilliWu);
            bool send=owner && networked && net.IsConnected && net.PlayerIds.Count>=2;
            if(!send && mirrorField==null) return;
            var balances=economy.Encode();
            var receipt=WriteContact(id,hit,tool,fan,blooms,curl,band,balances);
            if(mirrorField!=null) CompareContact(receipt,hit,id,band);
            if(send)
            {
                net.PublishDelta(receipt);
                reportedBalance=balances;
            }
        }
        Vector3? ContactSource(string id)
        {
            if(id==net.LocalPlayerId) return rig.transform.position;
            return peers.TryGetValue(id,out var visitor)?visitor.Feet:(Vector3?)null;
        }

        void BroadcastEvent(string id,Act action,int arg,Vector3 at)
        {
            ShowEvent(id,action,arg,at);
            Publish(Change.Feedback,w=>{ w.Write(id); w.Write((byte)action); w.Write(arg); WritePoint(w,at); });
        }
        void ShowEvent(string id,Act action,int amount,Vector3 at)
        {
            bool local=id==net.LocalPlayerId;
            if(action==Act.CastBlade && amount<0)
            {
                if(local) CastFailed();
                return;
            }
            if(amount<0 && (action==Act.PlacePad || action==Act.CollectPad || action==Act.PackPad))
            {
                if(local) Say(action==Act.PlacePad?"Ziele auf nahes Wachs mit Platz für das Pad.":
                    "Komm näher ans Pad und prüfe den Platz in deiner Tasche.");
                return;
            }
            if(local) TeachAction(action,amount);
            if(local && (action==Act.Deposit || action==Act.Dispatch) && amount>0) BankRace(amount);
            ConfirmedDigEffect(action,amount,at);
            if(crewWorking && local && action==Act.Deposit && amount>0) crewDrops++;
            if(local && action==Act.Deposit && amount>0) Record("Abgabe",amount);
            if(local && action==Act.Buy) Record("Kauf",0,((UpgradeId)amount).ToString());
            if(local && action==Act.Find) Record("Fund");
            if(local && action==Act.Boost) Record("Boost");
            switch(action)
            {
                case Act.Fan: if(local) Say("Näher ans Wachs · der Schwung bleibt erhalten."); break;
                case Act.Die: if(local) sound.Cue("die"); break;
                case Act.Dispatch: DispatchFeedback(local,amount,at); break;
                case Act.DispatchPad: DispatchFeedback(local,amount,at,true); break;
                case Act.Beacon: LightReceipt(local,amount); break;
                case Act.Motor: if(local) MotorReceipt(amount); break;
                case Act.GuidePad:
                    if(local && amount<0) Say(amount==-1?"Die Presse wurde versetzt. Öffne die Karte erneut.":"Fahrspur konnte nicht gespeichert werden.");
                    if(local && (uint)amount<economy.PadLimit)
                    {
                        var pad=economy.Pads[amount];
                        sound.Cue(pad.Driving?"study":"pressfold");
                        Say("Pad "+(amount+1)+(pad.Driving?(pad.Stored>=economy.PadCapacity?" fährt nach dem Leeren los.":" folgt der Fahrspur."):" arbeitet wieder am Platz."));
                    }
                    break;
                case Act.Casino: CasinoEvent(id,amount,at); break;
                case Act.Wick: WickEvent(id,amount,at); break;
                case Act.PocketPick:
                case Act.PocketUse:
                case Act.PirateFind: FindEvent(id,action,amount,at); break;
                case Act.Spin: TreasureEvent(id,amount); break;
                case Act.CastBlade: CastForgeEvent(id); break;
                case Act.Cut:
                    if(local && Time.unscaledTime-refusalAt>.9f)
                    {
                        refusalAt=Time.unscaledTime;
                        sound.Cue(amount==(int)WaxCutStatus.Full?"full":"hard");
                        Say(amount==(int)WaxCutStatus.Full ? "Tasche voll. Zum Ofen bringen." :
                        amount==-4 ? "Tiefenisolierung. Baue den Hochtemperaturkern für den Flammenwerfer aus." :
                        amount==-3 ? "Diese Schicht braucht die Heißklinge oder den Flammenwerfer." :
                        "Diese Schicht zuerst mit dem Feuerzeug erwärmen.");
                    }
                    break;
                case Act.Deposit:
                    if(amount>0 && !Application.isBatchMode)
                    {
                        var carrier=local?localBody:peers.TryGetValue(id,out var visitor)?visitor:null;
                        bool byHand=local && !shoulderShown;
                        Transform source=byHand?rig.TipLoad():carrier?.Hand;
                        if(!byHand && carrier?.Stride) source=carrier.Stride.TipLoad(carrier.Hand,carrier.Tool);
                        site.TipWax(at,amount,source,byHand);
                    }
                    if(local && (!GuidedTutorialActive || amount<=0)) Say(amount>0?(amount/1000f).ToString("0.##",WorkshopCulture)+" WU eingeworfen.":"Tasche leer oder Ofenpuffer voll.");
                    break;
                case Act.Find:
                    var found=Stage>=4?digSite.Find(amount):null;
                    int pilot=GoldEnabled?Pilots.Index(amount):0;
                    if(pilot>0 && found!=null && economy.Found(amount))
                    {
                        Say(Pilots.Names[pilot]+" befreit   ·   +4 WU Tragkraft für alle   ·   "+ActionHint("Orders")+"   Flugteam");
                        sound.Cue(Pilots.Sounds[pilot]);
                        break;
                    }
                    string reward=found==null || found.Kind==FindKind.Chest ? "18 Münzen für die Gruppe und 1 Schmelzladung" :
                        found.Kind==FindKind.Secret ? "dauerhaft +4 WU Tragkraft für alle" :
                        found.Kind==FindKind.Coins ? "14 Münzen für die Gruppe" : "1 Schmelzladung";
                    Say((found==null?"Fundkiste geöffnet":found.Label)+" · "+reward); sound.Cue("find"); break;
                case Act.PlacePad: if(local) { sound.Cue("presslock"); Say("Abbau-Pad platziert."); } break;
                case Act.CollectPad: if(local) { sound.Cue("pressunload"); Say("Padladung übernommen."); } break;
                case Act.PackPad: if(local) { sound.Cue("pressfold"); Say("Pad eingepackt. An einer freien Wachsfläche platzieren."); } break;
                case Act.Boost: boostedAt=Time.unscaledTime; Say("Gemeinsamer Schmelzboost aktiv."); sound.Cue("boost"); break;
                case Act.Buy:
                    var offer=ShopCatalog.Find((UpgradeId)amount);
                    if(offer!=null && (local || offer.Shared)) { StampSkillUnlock(offer.Id); sound.Cue("upgrade"); }
                    break;
                case Act.Donate: Say(amount.ToString("N0",WorkshopCulture)+" Münzen für die Werkstatt."); break;
                case Act.Suggest:
                    var suggested=ShopCatalog.Find((UpgradeId)amount);
                    if(suggested!=null) Say((local?"Dem Host vorgeschlagen · ":"Ausbauwunsch der Gruppe · ")+suggested.Name);
                    break;
                case Act.Ping:
                    site.MarkSpot(id,at,amount>0 && amount<=PadAxes.Length?PadAxes[amount-1]:Vector3.up);
                    break;
            }
        }
    }
}
