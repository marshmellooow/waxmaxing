using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace WaxMaxing.Network
{
    // All entry points run on the simulation thread. Reliable sends must retain order per connection.
    public sealed class CoopProtocol
    {
        enum Kind : byte { Challenge = 1, Proof, Roster, Command, Presence, Snapshot, Delta, Ack, Repair,
            Compression, PackedDelta, SparseDelta }
        const int MinPackBytes=512, MaxPackBytes=64*1024, MinSaving=64;
        const int PieceBytes = 920;
        const int PieceHeader = sizeof(long) + 2 * sizeof(int);
        const int TotalIndex = 1 + sizeof(long), OffsetIndex = TotalIndex + sizeof(int);
        // Keep one large receipt per endpoint. A patch must fit in a single piece.
        const int MaxBaseBytes = 4 * 1024 * 1024;
        const int SparseOverhead = sizeof(long) + sizeof(int) + sizeof(uint);
        const int EditBytes = sizeof(int) + 1;
        const byte SparseWithConfirmation = 2;
        const int MaxStateBytes = 32 * 1024 * 1024;
        // Keep joins conservative. Live changes need enough room for four
        // tools at 8 Hz and a delayed acknowledgement on long Relay paths.
        // The per-tick burst limit and the bounded per-peer queue stay intact.
        const int SnapshotWindow=32, LiveWindow=56;
        // One unacknowledged window plus the compression confirmation.
        const int MaxUnacked = LiveWindow + 1;
        // Rosters use no ACK slots. Allow up to 64 KiB of valid roster bodies.
        const int MaxDeferredRosters = 256;
        // Four tools can produce 32 contacts/s, plus periodic balance reports.
        // Limit the number of large applications and the time spent starting more.
        const int MaxLargePerFrame = 4;
        const double ReceiptSeconds = .011;
        // At 30 FPS allow an occasional second receipt if new updates keep
        // arriving and the first took less than half a frame. A lone burst can wait.
        const int CatchUpAfter = 4;
        const double CatchUpSeconds = .016;
        public const int MaxPacket = 1024;
        public const int MaxCommand = 896;

        sealed class Transfer
        {
            public Kind Kind;
            public long Revision;
            public int Offset;
            public byte[] Data;
        }
        sealed class Peer
        {
            public string Id;
            public byte[] Challenge;
            public double ConnectedAt, LastTrafficWindow, LastRepair = -60;
            public bool RepairPending, PackedUpdates, SparseUpdates;
            public int Commands, Poses;
            public readonly Queue<Transfer> Stream = new Queue<Transfer>();
            public int WaitingBytes;
            public long Sent, Ack, BaseRevision, ConfirmFrom;
        }

        readonly CoopIdentity identity;
        readonly bool host;
        readonly bool compression;
        readonly Func<double> clock;
        readonly Dictionary<ulong,Peer> peers = new Dictionary<ulong,Peer>();
        readonly List<string> members = new List<string>(4);
        Transfer receiving;
        Queue<byte[]> deferred;
        int deferredRosters, singleFrames;
        // Number of pieces already covered by a cumulative ACK, still queued in order.
        int ackedAhead;
        bool discardingPieces, queuedThisFrame;
        byte[] largeBase;
        long baseRevision;
        long revision, receivedFrames;
        bool awaitingSnapshot, sparseConfirmed;
        public bool Connected { get; private set; }
        public string HostId { get; private set; }
        public IList<string> Members { get { return members.AsReadOnly(); } }
        public long BytesSent { get; private set; }
        public long BytesReceived { get; private set; }
        // Counts savings when queued, even if a later snapshot replaces the transfer.
        public long PayloadBytesSaved { get; private set; }

        public Func<byte[]> Capture;
        public Action<byte[]> Restore, Apply;
        public Action<string,byte[]> Command, Presence;
        public Action<string> Joined, Left, Status;
        public Action<ulong,byte[],bool> Transmit;
        public Action<ulong,string> Disconnect;

        public CoopProtocol(CoopIdentity identity, bool host, Func<double> clock, bool compression=true)
        {
            this.identity = identity;
            this.host = host;
            this.clock = clock;
            this.compression = compression;
        }

        public void StartHost()
        {
            if (!host || Connected) return;
            Connected = true;
            HostId = identity.Id;
            AddMember(identity.Id);
        }

        public void AddConnection(ulong handle)
        {
            if (!host || handle == 0 || peers.ContainsKey(handle)) return;
            if (peers.Count >= 3) { Disconnect(handle, "Die Werkstatt ist voll."); return; }
            var peer = new Peer { Challenge = CoopIdentity.Challenge(), ConnectedAt = clock() };
            peers.Add(handle, peer);
            Send(handle, Kind.Challenge, peer.Challenge);
        }

        public void DropConnection(ulong handle)
        {
            Peer peer;
            if (!host || !peers.TryGetValue(handle, out peer)) return;
            peers.Remove(handle);
            if (peer.SparseUpdates && !peers.Values.Any(p => p.SparseUpdates)) largeBase = null;
            if (peer.Id == null) return;
            RemoveMember(peer.Id);
            BroadcastRoster();
        }

        public void Close()
        {
            Connected = false;
            HostId = null;
            peers.Clear();
            receiving = null;
            if (deferred != null) deferred.Clear();
            deferredRosters = singleFrames = 0;
            queuedThisFrame = false;
            largeBase = null;
            awaitingSnapshot = sparseConfirmed = false;
            receivedFrames = 0;
            ackedAhead = 0;
            foreach (var id in members.ToArray()) RemoveMember(id);
        }

        void AddMember(string id)
        {
            if (members.Contains(id)) return;
            members.Add(id);
            if (Joined != null) Joined(id);
        }

        void RemoveMember(string id)
        {
            if (members.Remove(id) && Left != null) Left(id);
        }

        void Send(ulong to, Kind kind, byte[] body, bool reliable = true)
        {
            var frame = new byte[body.Length + 1];
            frame[0] = (byte)kind;
            Buffer.BlockCopy(body, 0, frame, 1, body.Length);
            BytesSent += frame.Length;
            Transmit(to, frame, reliable);
        }

        public void Receive(ulong from, byte[] frame)
        {
            Receive(from, frame, false);
        }

        // The session transfers ownership of its buffer. Direct callers may reuse
        // theirs immediately and do not have to tick a guest.
        internal void ReceiveOwned(ulong from, byte[] frame)
        {
            Receive(from, frame, true);
        }

        void Receive(ulong from, byte[] frame, bool owned)
        {
            if (frame == null || frame.Length == 0 || frame.Length > MaxPacket || (!host && from != 0)) return;
            BytesReceived += frame.Length;
            if (!host && Connected && ShouldDefer((Kind)frame[0], owned))
            {
                if (deferred == null) deferred = new Queue<byte[]>(MaxUnacked);
                if (frame[0] == (byte)Kind.Roster)
                {
                    if (deferredRosters == MaxDeferredRosters)
                    {
                        ResyncAfterRosterOverflow();
                        if (Connected) ReadFrame(0, frame);
                        return;
                    }
                    deferredRosters++;
                }
                else if (deferred.Count - deferredRosters - ackedAhead >= MaxUnacked) { Disconnect(0, "Ungültige Koop-Daten."); return; }
                else queuedThisFrame = true;
                deferred.Enqueue(owned ? frame : (byte[])frame.Clone());
                return;
            }
            ReadFrame(from, frame);
        }

        bool MayCompleteLargeReceipt(Kind kind)
        {
            // A full receipt cannot finish in its first piece. Let the other
            // fragments through immediately to keep the ACK window moving.
            return kind == Kind.SparseDelta ||
                (kind == Kind.Delta && receiving != null && receiving.Kind == kind &&
                 receiving.Data.Length > MaxPackBytes && receiving.Data.Length - receiving.Offset <= PieceBytes);
        }

        bool ShouldDefer(Kind kind, bool owned)
        {
            if (deferred == null || deferred.Count == 0) return owned && !awaitingSnapshot && MayCompleteLargeReceipt(kind);
            // Direct calls cannot overtake owned pieces that already earned ACKs.
            // A departure must follow any queued readiness vote for that player.
            return IsPiece(kind) || kind == Kind.Compression || kind == Kind.Roster;
        }

        static bool IsPiece(Kind kind)
        {
            return kind == Kind.Delta || kind == Kind.PackedDelta || kind == Kind.SparseDelta || kind == Kind.Snapshot;
        }

        static bool AckDue(long number, int total, int offset, int count)
        {
            return number % 8 == 0 || offset + count == total;
        }

        // Grant one window of regular ACKs. Every completion costs a slot, as does
        // each eighth fragment, so at most 56 receipts or 448 pieces get ahead.
        // Reassembly, decoding and callbacks stay in FIFO order.
        void AckDeferred()
        {
            if (deferred.Count - deferredRosters == ackedAhead) return;
            int position = 0, through = 0, slots = LiveWindow;
            foreach (var frame in deferred)
            {
                var kind = (Kind)frame[0];
                if (kind == Kind.Roster) continue;
                int count = frame.Length - 1 - PieceHeader;
                if (!IsPiece(kind) || count < 0) break;
                int total = BitConverter.ToInt32(frame, TotalIndex);
                int offset = BitConverter.ToInt32(frame, OffsetIndex);
                if (!ValidPiece(kind, BitConverter.ToInt64(frame, 1), total, offset, count)) break;
                position++;
                if (!AckDue(receivedFrames + position, total, offset, count)) continue;
                through = position;
                if (--slots == 0) break;
            }
            if (through <= ackedAhead) return;
            ackedAhead = through;
            Send(0, Kind.Ack, BitConverter.GetBytes(receivedFrames + through));
        }

        void ReadDeferred()
        {
            var frame = deferred.Dequeue();
            if (frame[0] == (byte)Kind.Roster) deferredRosters--;
            ReadFrame(0, frame);
        }

        void ResyncAfterRosterOverflow()
        {
            // Preserve every join and leave even during prolonged churn. ACK
            // superseded pieces and replace them with one fresh snapshot.
            discardingPieces = true;
            try { while (deferred.Count != 0) ReadDeferred(); }
            finally { discardingPieces = false; }
            awaitingSnapshot = false;
            RequestSnapshot();
        }

        void DrainReceipts()
        {
            if (deferred == null) return;
            bool catchUp = queuedThisFrame && singleFrames == CatchUpAfter;
            queuedThisFrame = false;
            // Only completed receipts call Apply. Reassemble up to the next
            // completion, then acknowledge buffered pieces even if it has to wait.
            int large = 0;
            double start = 0;
            for (int i = deferred.Count; i > 0 && deferred.Count != 0; i--)
            {
                var kind = (Kind)deferred.Peek()[0];
                if (!awaitingSnapshot && MayCompleteLargeReceipt(kind))
                {
                    double budget = catchUp && large == 1 ? CatchUpSeconds : ReceiptSeconds;
                    if (large == 0) start = clock();
                    else if (large >= MaxLargePerFrame || clock() - start >= budget) break;
                    large++;
                }
                ReadDeferred();
            }
            singleFrames = large == 1 && deferred.Count != 0 ? Math.Min(singleFrames + 1, CatchUpAfter) : 0;
            AckDeferred();
        }

        void ReadFrame(ulong from, byte[] frame)
        {
            var kind = (Kind)frame[0];
            using (var reader = new BinaryReader(new MemoryStream(frame, 1, frame.Length - 1, false)))
            {
                try
                {
                    if (host) ReadOnHost(from, kind, reader, frame.Length - 1);
                    else ReadOnClient(kind, reader, frame.Length - 1);
                }
                catch (InvalidDataException) { Disconnect(from, "Ungültige Koop-Daten."); }
                catch (EndOfStreamException) { Disconnect(from, "Unvollständige Koop-Daten."); }
            }
        }

        void ReadOnHost(ulong from, Kind kind, BinaryReader reader, int size)
        {
            Peer peer;
            if (!peers.TryGetValue(from, out peer)) return;
            if (peer.Id == null)
            {
                if (kind != Kind.Proof) return;
                var id = CoopIdentity.Verify(peer.Challenge, reader.ReadBytes(size));
                peer.Challenge = null;
                if (id == null || members.Contains(id))
                {
                    Disconnect(from, "Das Koop-Profil ist ungültig oder bereits verbunden.");
                    return;
                }
                peer.Id = id;
                AddMember(id);
                BroadcastRoster();
                QueueSnapshot(peer);
                return;
            }
            if (clock() - peer.LastTrafficWindow >= 1)
            {
                peer.Commands = peer.Poses = 0;
                peer.LastTrafficWindow = clock();
            }
            switch (kind)
            {
                case Kind.Command:
                    if (size > 0 && size <= MaxCommand && ++peer.Commands <= 64)
                        Command(peer.Id, reader.ReadBytes(size));
                    break;
                case Kind.Presence:
                    if (size > 0 && size <= 192 && ++peer.Poses <= 40)
                        RelayPresence(peer.Id, reader.ReadBytes(size), from);
                    break;
                case Kind.Ack:
                    if (size != sizeof(long)) throw new InvalidDataException();
                    long ack = reader.ReadInt64();
                    if (ack > peer.Sent || ack < peer.Ack) throw new InvalidDataException();
                    peer.Ack = ack;
                    break;
                case Kind.Repair:
                    peer.RepairPending = true;
                    break;
                case Kind.Compression:
                    if (compression && size==1 && reader.ReadByte()==1) peer.PackedUpdates=true;
                    if (compression && !peer.SparseUpdates && size == 2 && reader.ReadByte() == (byte)Kind.SparseDelta)
                    {
                        // The first sparse guests cache without waiting for confirmation.
                        byte mode = reader.ReadByte();
                        peer.SparseUpdates = mode == 1 || mode == SparseWithConfirmation;
                        if (mode == SparseWithConfirmation) peer.ConfirmFrom = revision + 1;
                    }
                    break;
            }
        }

        void BroadcastRoster()
        {
            var body = Encoding.ASCII.GetBytes(string.Join("", members.ToArray()));
            foreach (var pair in peers)
                if (pair.Value.Id != null) Send(pair.Key, Kind.Roster, body);
        }

        void ReadOnClient(Kind kind, BinaryReader reader, int size)
        {
            switch (kind)
            {
                case Kind.Challenge:
                    if (size != 32 || HostId != null) throw new InvalidDataException();
                    Send(0, Kind.Proof, identity.Prove(reader.ReadBytes(32)));
                    break;
                case Kind.Roster:
                    if (size < 128 || size > 256 || size % 64 != 0) throw new InvalidDataException();
                    var roster = new List<string>();
                    while (roster.Count * 64 < size)
                    {
                        string id = Encoding.ASCII.GetString(reader.ReadBytes(64));
                        if (roster.Contains(id) || id.Any(c => !(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')))
                            throw new InvalidDataException();
                        roster.Add(id);
                    }
                    if (!roster.Contains(identity.Id)) throw new InvalidDataException();
                    // Advertise each format independently. Older hosts recognize
                    // only the original one-byte gzip announcement.
                    if (compression && HostId==null)
                    {
                        Send(0,Kind.Compression,new byte[]{1});
                        Send(0,Kind.Compression,new byte[]{(byte)Kind.SparseDelta,SparseWithConfirmation});
                    }
                    HostId = roster[0];
                    foreach (var id in members.ToArray()) if (!roster.Contains(id)) RemoveMember(id);
                    foreach (var id in roster) AddMember(id);
                    break;
                case Kind.Compression:
                    if (compression && HostId != null && size == 2 && reader.ReadByte() == (byte)Kind.SparseDelta &&
                        reader.ReadByte() == SparseWithConfirmation) sparseConfirmed = true;
                    break;
                case Kind.Presence:
                    if (size <= 64 || size > 256 || Presence == null) break;
                    string sender = Encoding.ASCII.GetString(reader.ReadBytes(64));
                    if (members.Contains(sender)) Presence(sender, reader.ReadBytes(size - 64));
                    break;
                case Kind.Snapshot:
                case Kind.Delta:
                case Kind.PackedDelta:
                case Kind.SparseDelta:
                    ReadPiece(kind, reader, size);
                    break;
            }
        }

        bool ValidPiece(Kind kind, long version, int total, int offset, int count)
        {
            if (kind == Kind.PackedDelta && (!compression || total < 24 || total > MaxPackBytes - MinSaving))
                return false;
            if (kind == Kind.SparseDelta && (!sparseConfirmed || offset != 0 || total < SparseOverhead ||
                total > PieceBytes || (total - SparseOverhead) % EditBytes != 0))
                return false;
            return HostId != null && version >= 0 && total >= 0 && total <= MaxStateBytes &&
                offset >= 0 && offset <= total && count == Math.Min(PieceBytes, total - offset);
        }

        void ReadPiece(Kind kind, BinaryReader reader, int size)
        {
            if (size < PieceHeader) throw new InvalidDataException();
            long version = reader.ReadInt64();
            int total = reader.ReadInt32();
            int offset = reader.ReadInt32();
            int count = size - PieceHeader;
            if (!ValidPiece(kind, version, total, offset, count)) throw new InvalidDataException();

            receivedFrames++;
            if (ackedAhead != 0) ackedAhead--;
            else if (AckDue(receivedFrames, total, offset, count))
                Send(0, Kind.Ack, BitConverter.GetBytes(receivedFrames));
            if (discardingPieces) return;
            if (kind != Kind.Snapshot && (awaitingSnapshot || !Connected || version != revision + 1))
            {
                RequestSnapshot();
                return;
            }
            if (offset == 0)
                receiving = new Transfer { Kind = kind, Revision = version, Data = new byte[total] };
            if (receiving == null || receiving.Kind != kind || receiving.Revision != version ||
                receiving.Data.Length != total || receiving.Offset != offset)
            {
                RequestSnapshot();
                return;
            }
            if (reader.Read(receiving.Data, offset, count) != count) throw new EndOfStreamException();
            receiving.Offset += count;
            if (receiving.Offset != total) return;
            var data = receiving.Data;
            receiving = null;
            if (kind == Kind.Snapshot)
            {
                awaitingSnapshot = false;
                largeBase = null;
                Restore(data);
                Connected = true;
                if (Status != null) Status("Mit der Werkstatt verbunden.");
            }
            else
            {
                if (kind == Kind.PackedDelta) data = UnpackUpdate(data);
                if (kind == Kind.SparseDelta)
                {
                    if (largeBase == null || BitConverter.ToInt64(data, 0) != baseRevision)
                    {
                        RequestSnapshot();
                        return;
                    }
                    data = ExpandSparse(data);
                }
                if (sparseConfirmed && CanCache(data.Length))
                {
                    largeBase = data;
                    baseRevision = version;
                    // Apply may retain or modify its input, or request a repair.
                    data = (byte[])data.Clone();
                }
                Apply(data);
            }
            revision = version;
        }

        static bool CanCache(int length)
        {
            return length > MaxPackBytes && length <= MaxBaseBytes;
        }

        // FNV-1a over the decoded receipt catches a bad edit before it carries over.
        const uint InitialHash = 2166136261;
        static uint HashByte(uint hash, byte value)
        {
            return unchecked((hash ^ value) * 16777619);
        }

        // Base revision, decoded size, ordered (offset, value) edits, decoded checksum.
        byte[] PackSparse(byte[] data)
        {
            using (var buffer = new MemoryStream(PieceBytes))
            using (var writer = new BinaryWriter(buffer))
            {
                writer.Write(baseRevision);
                writer.Write(data.Length);
                uint hash = InitialHash;
                for (int i = 0; i < data.Length; i++)
                {
                    hash = HashByte(hash, data[i]);
                    if (data[i] == largeBase[i]) continue;
                    if (buffer.Position + EditBytes + sizeof(uint) > PieceBytes) return data;
                    writer.Write(i);
                    writer.Write(data[i]);
                }
                writer.Write(hash);
                return buffer.ToArray();
            }
        }

        byte[] ExpandSparse(byte[] patch)
        {
            // Only a previously received raw update can establish the size.
            var data = largeBase;
            largeBase = null;
            if (BitConverter.ToInt32(patch, sizeof(long)) != data.Length) throw new InvalidDataException();
            int previous = -1;
            int end = patch.Length - sizeof(uint);
            for (int i = sizeof(long) + sizeof(int); i < end; i += EditBytes)
            {
                int at = BitConverter.ToInt32(patch, i);
                if (at <= previous || at >= data.Length) throw new InvalidDataException();
                data[at] = patch[i + sizeof(int)];
                previous = at;
            }
            uint hash = InitialHash;
            for (int i = 0; i < data.Length; i++) hash = HashByte(hash, data[i]);
            if (hash != BitConverter.ToUInt32(patch, end)) throw new InvalidDataException();
            return data;
        }

        // Work receipts include the full crew ledger. Compress a receipt only
        // once per work tick and share its immutable bytes among capable peers.
        // Never compress movement, commands or the large initial snapshot.
        static byte[] PackUpdate(byte[] data)
        {
            using (var buffer=new MemoryStream(data.Length))
            {
                byte[] size=BitConverter.GetBytes(data.Length);
                buffer.Write(size,0,size.Length);
                using (var gzip=new GZipStream(buffer,CompressionLevel.Fastest,true))
                    gzip.Write(data,0,data.Length);
                return buffer.Length+MinSaving<=data.Length ? buffer.ToArray() : data;
            }
        }

        static byte[] UnpackUpdate(byte[] data)
        {
            int size=BitConverter.ToInt32(data,0);
            // This wire format carries a single gzip member. Verify the size
            // in its trailer too. Some runtimes accept a truncated stream
            // when the decoded bytes happen to fill the supplied buffer.
            if (size<MinPackBytes || size>MaxPackBytes || size<data.Length+MinSaving ||
                BitConverter.ToInt32(data,data.Length-4)!=size)
                throw new InvalidDataException();
            var result=new byte[size];
            try
            {
                using (var input=new MemoryStream(data,4,data.Length-4,false))
                using (var gzip=new GZipStream(input,CompressionMode.Decompress))
                {
                    int at=0;
                    while(at<size)
                    {
                        int count=gzip.Read(result,at,size-at);
                        if(count==0) throw new InvalidDataException();
                        at+=count;
                    }
                    if(gzip.ReadByte()!=-1) throw new InvalidDataException();
                }
            }
            // Mono's inflater may report a corrupt member as an IOException.
            catch(IOException error) { throw new InvalidDataException("Ungültige Werkstattänderung.",error); }
            return result;
        }

        public void RequestSnapshot()
        {
            if (host || awaitingSnapshot || HostId == null) return;
            awaitingSnapshot = true;
            singleFrames = 0;
            queuedThisFrame = false;
            receiving = null;
            largeBase = null;
            Send(0, Kind.Repair, new byte[0]);
        }

        public void Submit(byte[] data)
        {
            if (!Connected || data == null || data.Length == 0 || data.Length > MaxCommand) return;
            if (host) Command(identity.Id, data);
            else Send(0, Kind.Command, data);
        }

        public void SubmitPresence(byte[] data)
        {
            if (!Connected || data == null || data.Length == 0 || data.Length > 192) return;
            if (host) RelayPresence(identity.Id, data, 0);
            else Send(0, Kind.Presence, data, false);
        }

        void RelayPresence(string id, byte[] data, ulong from)
        {
            if (from != 0 && Presence != null) Presence(id, data);
            var body = new byte[64 + data.Length];
            Encoding.ASCII.GetBytes(id, 0, 64, body, 0);
            Buffer.BlockCopy(data, 0, body, 64, data.Length);
            foreach (var pair in peers)
                if (pair.Value.Id != null && pair.Key != from) Send(pair.Key, Kind.Presence, body, false);
        }

        public void Publish(byte[] data)
        {
            if (!host || !Connected) return;
            if (data == null || data.Length > MaxStateBytes) throw new ArgumentOutOfRangeException("data");
            revision++;
            byte[] packed=null, raw=null, sparse=null;
            foreach (var peer in peers.Values)
            {
                if (peer.Id == null) continue;
                if (peer.WaitingBytes > MaxStateBytes || peer.Stream.Count >= 2048)
                    QueueSnapshot(peer);
                else if (peer.PackedUpdates && data.Length>=MinPackBytes && data.Length<=MaxPackBytes)
                {
                    if (packed==null) packed=PackUpdate(data);
                    Enqueue(peer,packed==data ? Kind.Delta : Kind.PackedDelta,packed);
                    PayloadBytesSaved+=data.Length-packed.Length;
                }
                else if (peer.SparseUpdates && CanCache(data.Length))
                {
                    // Reliable delivery preserves queue order even before the ACK.
                    // A join or repair invalidates only that peer's queued history.
                    var update = data;
                    if (largeBase != null && largeBase.Length == data.Length && peer.BaseRevision == baseRevision)
                    {
                        if (sparse == null) sparse = PackSparse(data);
                        update = sparse;
                    }
                    if (update == data)
                    {
                        if (raw == null) raw = (byte[])data.Clone();
                        Enqueue(peer, Kind.Delta, raw);
                    }
                    else Enqueue(peer, Kind.SparseDelta, update);
                    peer.BaseRevision = revision;
                    PayloadBytesSaved += data.Length - update.Length;
                }
                else Enqueue(peer, Kind.Delta, data);
            }
            if (raw != null || sparse != null)
            {
                // Reuse the comparison buffer without mutating queued full receipts.
                if (largeBase == null || largeBase.Length != data.Length) largeBase = new byte[data.Length];
                Buffer.BlockCopy(data, 0, largeBase, 0, data.Length);
                baseRevision = revision;
            }
        }

        void QueueSnapshot(Peer peer)
        {
            var snapshot = Capture();
            if (snapshot == null || snapshot.Length > MaxStateBytes) throw new InvalidDataException("Weltstand zu groß.");
            peer.Stream.Clear();
            peer.WaitingBytes = 0;
            peer.BaseRevision = 0;
            Enqueue(peer, Kind.Snapshot, snapshot);
        }

        void Enqueue(Peer peer, Kind kind, byte[] data)
        {
            peer.Stream.Enqueue(new Transfer { Kind = kind, Revision = revision, Data = data });
            peer.WaitingBytes += data.Length;
        }

        public void Tick()
        {
            if (!host) { DrainReceipts(); return; }
            if (peers.Count == 0) return;
            foreach (var pair in peers.ToArray())
            {
                var peer = pair.Value;
                if (peer.RepairPending && clock() - peer.LastRepair >= 1)
                {
                    QueueSnapshot(peer);
                    peer.RepairPending = false;
                    peer.LastRepair = clock();
                }
                if (peer.Id == null && clock() - peer.ConnectedAt > 12)
                {
                    Disconnect(pair.Key, "Zeitüberschreitung beim Koop-Beitritt.");
                    continue;
                }
                for (int i = 0; i < 16 && peer.Stream.Count > 0; i++)
                {
                    var transfer = peer.Stream.Peek();
                    if(peer.Sent-peer.Ack >= (transfer.Kind==Kind.Snapshot?SnapshotWindow:LiveWindow)) break;
                    // Confirm on the ordered stream just before the first eligible base.
                    // Older transfers may already be queued when the offer arrives.
                    if (peer.ConfirmFrom != 0 && transfer.Revision >= peer.ConfirmFrom &&
                        transfer.Kind == Kind.Delta && CanCache(transfer.Data.Length))
                    {
                        peer.ConfirmFrom = 0;
                        Send(pair.Key, Kind.Compression, new byte[] { (byte)Kind.SparseDelta, SparseWithConfirmation });
                        continue;
                    }
                    int count = Math.Min(PieceBytes, transfer.Data.Length - transfer.Offset);
                    using (var bytes = new MemoryStream(PieceHeader + count))
                    using (var writer = new BinaryWriter(bytes))
                    {
                        writer.Write(transfer.Revision);
                        writer.Write(transfer.Data.Length);
                        writer.Write(transfer.Offset);
                        writer.Write(transfer.Data, transfer.Offset, count);
                        peer.Sent++;
                        Send(pair.Key, transfer.Kind, bytes.ToArray());
                    }
                    transfer.Offset += count;
                    peer.WaitingBytes -= count;
                    if (transfer.Offset == transfer.Data.Length) peer.Stream.Dequeue();
                }
            }
        }
    }
}
