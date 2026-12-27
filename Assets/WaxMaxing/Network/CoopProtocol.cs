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
            Compression, PackedDelta, SparseDelta, SpliceDelta }
        const int MinPackBytes=512, MaxPackBytes=64*1024, MinSaving=64;
        const int PieceBytes = 920;
        const int PieceHeader = sizeof(long) + 2 * sizeof(int);
        const int TotalIndex = 1 + sizeof(long), OffsetIndex = TotalIndex + sizeof(int);
        // Keep one large receipt per endpoint. Allow a second piece for inserted bytes.
        const int MaxBaseBytes = 4 * 1024 * 1024;
        const int SparseOverhead = sizeof(long) + sizeof(int) + sizeof(uint);
        const int EditBytes = sizeof(int) + 1;
        const int SpliceOverhead = SparseOverhead + sizeof(int), MaxSpliceBytes = 2 * PieceBytes;
        const int MaxInsertion = MaxSpliceBytes - SpliceOverhead;
        const byte SparseWithConfirmation = 2, SparseWithSplice = 3;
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
            public bool RepairPending, PackedUpdates;
            public byte SparseMode;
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
        int baseLength; // Only this prefix is valid after a receipt shrinks.
        long baseRevision;
        long revision, receivedFrames;
        bool awaitingSnapshot;
        byte sparseMode;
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
            if (peer.SparseMode != 0 && !peers.Values.Any(p => p.SparseMode != 0)) largeBase = null;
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
            awaitingSnapshot = false;
            sparseMode = 0;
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
            if (!host && Connected && ShouldDefer(frame, owned))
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

        bool MayCompleteLargeReceipt(byte[] frame)
        {
            var kind = (Kind)frame[0];
            if (kind == Kind.SpliceDelta)
            {
                // Only the final piece uses an application slot.
                return frame.Length < 1 + PieceHeader || BitConverter.ToInt32(frame, TotalIndex) <= PieceBytes ||
                    BitConverter.ToInt32(frame, OffsetIndex) != 0;
            }
            // A full receipt cannot finish in its first piece. Let the other
            // fragments through immediately to keep the ACK window moving.
            return kind == Kind.SparseDelta ||
                (kind == Kind.Delta && receiving != null && receiving.Kind == kind &&
                 receiving.Data.Length > MaxPackBytes && receiving.Data.Length - receiving.Offset <= PieceBytes);
        }

        bool ShouldDefer(byte[] frame, bool owned)
        {
            if (deferred == null || deferred.Count == 0) return owned && !awaitingSnapshot && MayCompleteLargeReceipt(frame);
            var kind = (Kind)frame[0];
            // Direct calls cannot overtake owned pieces that already earned ACKs.
            // A departure must follow any queued readiness vote for that player.
            return IsPiece(kind) || kind == Kind.Compression || kind == Kind.Roster;
        }

        static bool IsPiece(Kind kind)
        {
            return kind == Kind.Delta || kind == Kind.PackedDelta || kind == Kind.SparseDelta ||
                kind == Kind.SpliceDelta || kind == Kind.Snapshot;
        }

        static bool AckDue(Kind kind, long number, int total, int offset, int count)
        {
            // Both pieces of a split patch earn credit even if its tail has to wait.
            return kind == Kind.SpliceDelta || number % 8 == 0 || offset + count == total;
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
                if (!AckDue(kind, receivedFrames + position, total, offset, count)) continue;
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
                if (!awaitingSnapshot && MayCompleteLargeReceipt(deferred.Peek()))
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
                    if (compression && peer.SparseMode == 0 && size == 2 && reader.ReadByte() == (byte)Kind.SparseDelta)
                    {
                        // The first sparse guests cache without waiting for confirmation.
                        byte mode = reader.ReadByte();
                        if (mode == 1) peer.SparseMode = mode;
                        else if (mode == SparseWithConfirmation || mode == SparseWithSplice)
                        {
                            peer.SparseMode = mode;
                            peer.ConfirmFrom = revision + 1;
                        }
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
                        // First supported sparse mode wins for this connection.
                        Send(0,Kind.Compression,new byte[]{(byte)Kind.SparseDelta,SparseWithSplice});
                        Send(0,Kind.Compression,new byte[]{(byte)Kind.SparseDelta,SparseWithConfirmation});
                    }
                    HostId = roster[0];
                    foreach (var id in members.ToArray()) if (!roster.Contains(id)) RemoveMember(id);
                    foreach (var id in roster) AddMember(id);
                    break;
                case Kind.Compression:
                    if (compression && HostId != null && sparseMode == 0 &&
                        size == 2 && reader.ReadByte() == (byte)Kind.SparseDelta)
                    {
                        byte mode = reader.ReadByte();
                        if (mode == SparseWithConfirmation || mode == SparseWithSplice) sparseMode = mode;
                    }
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
                case Kind.SpliceDelta:
                    ReadPiece(kind, reader, size);
                    break;
            }
        }

        bool ValidPiece(Kind kind, long version, int total, int offset, int count)
        {
            if (kind == Kind.PackedDelta && (!compression || total < 24 || total > MaxPackBytes - MinSaving))
                return false;
            if (kind == Kind.SparseDelta && (sparseMode == 0 || offset != 0 || total < SparseOverhead ||
                total > PieceBytes || (total - SparseOverhead) % EditBytes != 0))
                return false;
            if (kind == Kind.SpliceDelta && (sparseMode != SparseWithSplice || total < SpliceOverhead ||
                total > MaxSpliceBytes || offset >= total || (offset != 0 && offset != PieceBytes)))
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
            else if (AckDue(kind, receivedFrames, total, offset, count))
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
                int length = data.Length;
                if (kind == Kind.SparseDelta || kind == Kind.SpliceDelta)
                {
                    if (largeBase == null || BitConverter.ToInt64(data, 0) != baseRevision)
                    {
                        RequestSnapshot();
                        return;
                    }
                    data = ExpandSparse(data, kind == Kind.SpliceDelta, out length);
                }
                if (sparseMode != 0 && CanCache(length))
                {
                    largeBase = data;
                    baseLength = length;
                    baseRevision = version;
                    // Apply may retain or modify its input, or request a repair.
                    data = new byte[length];
                    Buffer.BlockCopy(largeBase, 0, data, 0, length);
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

        // Moving the cut left replaces an unshifted comparison with a shifted one.
        // Keep the cut that saves the most edits. Stop when the suffix alone is too big.
        int FindSplice(byte[] data, int change, int maxEdits)
        {
            var shorter = change > 0 ? largeBase : data;
            var longer = change > 0 ? data : largeBase;
            int gap = Math.Abs(change), length = Math.Min(baseLength, data.Length), cut = length;
            int unshifted = 0, shifted = 0, best = 0;
            int i = cut - 1;
            for (; i >= 0; i--)
            {
                if (shorter[i] != longer[i + gap] && ++shifted > maxEdits) break;
                if (shorter[i] != longer[i]) unshifted++;
                if (unshifted - shifted <= best) continue;
                best = unshifted - shifted;
                cut = i;
            }

            // Every viable cut leaves [0, i] unshifted. If a bounded sample
            // of that prefix alone exceeds the budget, no single cut fits.
            if (i < maxEdits || gap < 2 || gap > MaxInsertion) return cut;
            int step = 1 + i / MaxSpliceBytes;
            for (int p = 0; p <= i; p += step)
                if (shorter[p] != longer[p] && --maxEdits < 0)
                    return FindEdgeCut(shorter, longer, length, gap);
            return cut;
        }

        // Contact and balance receipts can wrap a shared ledger in different
        // headers and trailers. Pick one candidate, then compare every byte.
        static int FindEdgeCut(byte[] shorter, byte[] longer, int length, int gap)
        {
            const int samples = 16;
            // Vary the spacing to avoid sampling the same field in repeated records.
            int stride = (length - samples * samples) / (samples + 1), head = 1, best = -1;
            for (int d = 1; d < gap; d++)
            {
                int matches = 0;
                for (int k = 1; k <= samples; k++)
                {
                    int at = k * (stride + k);
                    if (shorter[at] == longer[at + d]) matches++;
                }
                if (matches == samples) return ~d;
                if (matches > best) { best = matches; head = d; }
            }
            return ~head;
        }

        // A nonnegative cut inserts or removes one run. A negative cut
        // splits it between the ends, with ~cut bytes at the front.
        // Copy the prefix unchanged and [Start, End) from the shifted base.
        struct Splice
        {
            public readonly int Prefix, Start, End, Shift;

            public Splice(int before, int after, int cut)
            {
                int common = Math.Min(before, after), gap = Math.Abs(after - before);
                int head = cut < 0 ? ~cut : gap;
                if (cut > common || (cut < 0 && (gap > MaxInsertion || head == 0 || head >= gap)))
                    throw new InvalidDataException();
                Prefix = Math.Max(0, cut);
                Shift = after > before ? head : -head;
                Start = Prefix + Math.Max(0, Shift);
                End = common + Math.Max(0, Shift);
            }
        }

        // Base revision, decoded size, optional cut and literal insertion,
        // ordered (offset, value) edits, decoded checksum.
        byte[] PackSparse(byte[] data)
        {
            int change = data.Length - baseLength;
            int inserted = Math.Max(0, change);
            int limit = change == 0 ? PieceBytes : MaxSpliceBytes;
            if (inserted > MaxInsertion) return data;
            using (var buffer = new MemoryStream(limit))
            using (var writer = new BinaryWriter(buffer))
            {
                writer.Write(baseRevision);
                writer.Write(data.Length);
                int cut = change == 0 ? data.Length :
                    FindSplice(data, change, (limit - SpliceOverhead - inserted) / EditBytes);
                var copy = new Splice(baseLength, data.Length, cut);
                if (change != 0)
                {
                    writer.Write(cut);
                    writer.Write(data, copy.Prefix, copy.Start - copy.Prefix);
                    writer.Write(data, copy.End, data.Length - copy.End);
                }
                uint hash = InitialHash;
                for (int i = 0; i < data.Length; i++)
                {
                    hash = HashByte(hash, data[i]);
                    if (i < copy.Prefix)
                    {
                        if (data[i] == largeBase[i]) continue;
                    }
                    else if (i < copy.Start || i >= copy.End || data[i] == largeBase[i - copy.Shift]) continue;
                    if (buffer.Position + EditBytes + sizeof(uint) > limit) return data;
                    writer.Write(i);
                    writer.Write(data[i]);
                }
                writer.Write(hash);
                return buffer.ToArray();
            }
        }

        byte[] ExpandSparse(byte[] patch, bool splice, out int size)
        {
            var data = largeBase;
            largeBase = null;
            size = BitConverter.ToInt32(patch, sizeof(long));
            if (!CanCache(size) || (splice ? size == baseLength : size != baseLength))
                throw new InvalidDataException();
            int first = sizeof(long) + sizeof(int);
            int cut = splice ? BitConverter.ToInt32(patch, first) : size;
            var copy = new Splice(baseLength, size, cut);
            int end = patch.Length - sizeof(uint);
            if (splice)
            {
                first += sizeof(int);
                int inserted = Math.Max(0, size - baseLength);
                if (first + inserted > end || (end - first - inserted) % EditBytes != 0)
                    throw new InvalidDataException();
                // Move the shared bytes before writing literals in case the ranges overlap.
                var resized = size <= data.Length ? data : new byte[size];
                if (resized != data) Buffer.BlockCopy(data, 0, resized, 0, copy.Prefix);
                Buffer.BlockCopy(data, copy.Start - copy.Shift, resized, copy.Start, copy.End - copy.Start);
                int literals = copy.Start - copy.Prefix;
                Buffer.BlockCopy(patch, first, resized, copy.Prefix, literals);
                Buffer.BlockCopy(patch, first + literals, resized, copy.End, size - copy.End);
                data = resized;
                first += inserted;
            }
            int previous = -1;
            for (int i = first; i < end; i += EditBytes)
            {
                int at = BitConverter.ToInt32(patch, i);
                if (at <= previous || at >= copy.End || (at >= copy.Prefix && at < copy.Start))
                    throw new InvalidDataException();
                data[at] = patch[i + sizeof(int)];
                previous = at;
            }
            uint hash = InitialHash;
            for (int i = 0; i < size; i++) hash = HashByte(hash, data[i]);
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
                else if (peer.SparseMode != 0 && CanCache(data.Length))
                {
                    // Reliable delivery preserves queue order even before the ACK.
                    // A join or repair invalidates only that peer's queued history.
                    var update = data;
                    if (largeBase != null && peer.BaseRevision == baseRevision &&
                        (baseLength == data.Length || peer.SparseMode == SparseWithSplice))
                    {
                        if (sparse == null) sparse = PackSparse(data);
                        update = sparse;
                    }
                    if (update == data)
                    {
                        if (raw == null) raw = (byte[])data.Clone();
                        Enqueue(peer, Kind.Delta, raw);
                    }
                    else Enqueue(peer, baseLength == data.Length ? Kind.SparseDelta : Kind.SpliceDelta, update);
                    peer.BaseRevision = revision;
                    PayloadBytesSaved += data.Length - update.Length;
                }
                else Enqueue(peer, Kind.Delta, data);
            }
            if (raw != null || sparse != null)
            {
                // Reuse the comparison buffer without mutating queued full receipts.
                if (largeBase == null || largeBase.Length < data.Length) largeBase = new byte[data.Length];
                Buffer.BlockCopy(data, 0, largeBase, 0, data.Length);
                baseLength = data.Length;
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
                        Send(pair.Key, Kind.Compression, new byte[] { (byte)Kind.SparseDelta, peer.SparseMode });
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
