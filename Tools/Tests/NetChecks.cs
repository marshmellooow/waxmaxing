using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using WaxMaxing.Domain;
using WaxMaxing.Network;
using WaxMaxing.World;

// Simulates the reliable/ordered and unreliable channels NGO offers the actual application protocol.
// Lost reliable packets cost another RTT. This exercises replication, not UTP's retransmit implementation.
class NetChecks
{
    sealed class Packet { public ulong From, To; public byte[] Data; public double At; public int Order; }
    sealed class Game
    {
        public CoopProtocol Net;
        public WaxField Field;
        public Economy Economy;
        public int Restores, Presence;
        public bool RepairNext;
    }
    static readonly Random rng = new Random(20261129);
    static readonly List<Packet> network = new List<Packet>();
    static readonly Dictionary<string,double> ordered = new Dictionary<string,double>();
    static readonly Dictionary<ulong,Game> games = new Dictionary<ulong,Game>();
    static readonly Dictionary<ulong,string> rejected = new Dictionary<ulong,string>();
    static readonly byte[] padding = new byte[72000];
    static readonly CoopIdentity[] keys = new CoopIdentity[4];
    static double now;
    static int sends, lost, retry, cutCount, accepted;
    static Game host;
    static void Check(bool pass, string message) { if (!pass) throw new Exception(message); }

    static void Transmit(ulong from, ulong to, byte[] data, bool reliable)
    {
        double at = now + .075;
        while (rng.NextDouble() < .02)
        {
            lost++;
            if (!reliable) return;
            retry++;
            at += .15;
        }
        if (reliable)
        {
            string lane = from + "/" + to;
            double previous;
            if (ordered.TryGetValue(lane, out previous)) at = Math.Max(previous, at);
            ordered[lane] = at;
        }
        network.Add(new Packet { From = from, To = to, Data = data, At = at, Order = ++sends });
    }

    static void Run(double seconds)
    {
        for (int i = 0; i < Math.Ceiling(seconds * 100); i++)
        {
            now += .01;
            host.Net.Tick();
            var due = network.Where(p => p.At <= now).OrderBy(p => p.At).ThenBy(p => p.Order).ToArray();
            foreach (var pkt in due)
            {
                network.Remove(pkt);
                Game receiver;
                if (games.TryGetValue(pkt.To, out receiver)) receiver.Net.Receive(pkt.From, pkt.Data);
            }
        }
    }

    static byte[] State(byte[] world, bool snapshot)
    {
        using (var memory = new MemoryStream())
        using (var writer = new BinaryWriter(memory))
        {
            writer.Write(world.Length);
            writer.Write(world);
            var economy = host.Economy.Encode();
            writer.Write(economy.Length);
            writer.Write(economy);
            if (snapshot) writer.Write(padding);
            return memory.ToArray();
        }
    }

    static void Load(Game game, byte[] data, bool snapshot)
    {
        if (game.RepairNext && !snapshot)
        {
            game.RepairNext = false;
            game.Net.RequestSnapshot();
            return;
        }
        using (var reader = new BinaryReader(new MemoryStream(data)))
        {
            var world = reader.ReadBytes(reader.ReadInt32());
            if (snapshot) game.Field = WaxField.Restore(world);
            else if (world.Length > 0) Check(game.Field.ApplyDelta(world), "revisions");
            game.Economy = Economy.Decode(reader.ReadBytes(reader.ReadInt32()));
            if (snapshot)
            {
                Check(reader.ReadBytes(padding.Length).SequenceEqual(padding), "fragmentation");
                game.Restores++;
            }
        }
    }

    static Game Add(ulong handle, int identity, bool compression=false)
    {
        bool isHost = handle == 0;
        var game = new Game();
        game.Net = new CoopProtocol(keys[identity], isHost, () => now, compression);
        game.Net.Transmit = (to,data,reliable) => Transmit(handle,to,data,reliable);
        game.Net.Disconnect = (to,reason) => rejected[to] = reason;
        game.Net.Presence = (id,data) => { Check(id == keys[1].Id, "presence ID"); game.Presence++; };
        game.Net.Capture = () => State(host.Field.Capture(), true);
        game.Net.Restore = data => Load(game,data,true);
        game.Net.Apply = data => Load(game,data,false);
        games[handle] = game;
        if (isHost)
        {
            host = game;
            game.Field = new WaxField(48,16,32,55);
            game.Economy = new Economy(keys[0].Id);
            game.Net.Joined = id => {
                Check(game.Economy.Join(id), "lobby full");
                game.Net.Publish(State(new byte[0],false));
            };
            game.Net.Left = id => {
                game.Economy.Leave(id);
                game.Net.Publish(State(new byte[0],false));
            };
            game.Net.Command = (id,packet) => {
                if (!game.Economy.BeginAction(id, BitConverter.ToInt64(packet,0))) return;
                accepted++;
                byte[] delta = new byte[0];
                if (packet[8] == 0)
                {
                    var cut = host.Field.Cut(2.04f,1,2.04f,0,-1,0,0,Math.Min(180, game.Economy.Free(id)));
                    if (cut.MilliWu > 0)
                    {
                        game.Economy.CreditWax(id,cut.Material,cut.MilliWu);
                        delta = cut.Delta;
                        cutCount++;
                    }
                }
                else game.Economy.Deposit(id);
                game.Net.Publish(State(delta,false));
            };
            game.Net.StartHost();
        }
        else host.Net.AddConnection(handle);
        return game;
    }

    static void Act(ulong handle, long seq, byte kind)
    {
        byte[] data = new byte[9];
        BitConverter.GetBytes(seq).CopyTo(data,0);
        data[8] = kind;
        games[handle].Net.Submit(data);
    }

    static void SameWorld()
    {
        foreach (var pair in games.Where(p => p.Key != 0))
        {
            Check(pair.Value.Net.Connected, "late join did not finish");
            Check(pair.Value.Net.HostId == keys[0].Id, "host identity");
            Check(pair.Value.Net.Members.SequenceEqual(host.Net.Members), "roster");
            Check(pair.Value.Economy.Encode().SequenceEqual(host.Economy.Encode()), "account mismatch");
            for (int x = 0; x < host.Field.Width; x++)
            for (int y = 0; y < host.Field.Height; y++)
            for (int z = 0; z < host.Field.Depth; z++)
                Check(pair.Value.Field.GetDensity(x,y,z) == host.Field.GetDensity(x,y,z), "density mismatch");
        }
    }

    // Four active tools at eight work ticks per second. No world repair or
    // account mutation is expected while we time the ordered delta stream.
    static void BusyWorkshop()
    {
        const int rounds=80;
        var latency=new List<double>();
        foreach(var game in games.Values.Where(g=>g!=host))
        {
            int seq=0;
            game.Net.Apply=data=>{
                Check(data.Length==3300 && BitConverter.ToInt32(data,8)==seq++,"busy workshop ordering");
                latency.Add(now-BitConverter.ToDouble(data,0));
            };
        }
        for(int i=0;i<rounds;i++)
        {
            for(int j=0;j<4;j++)
            {
                var frame=new byte[3300];
                BitConverter.GetBytes(now).CopyTo(frame,0);
                BitConverter.GetBytes(i*4+j).CopyTo(frame,8);
                host.Net.Publish(frame);
            }
            Run(i%2==0?.12:.13);
        }
        int outstanding=rounds*4*3-latency.Count;
        Run(12);
        Check(latency.Count==rounds*4*3,"busy workshop deliveries");
        latency.Sort();
        Check(latency[latency.Count*95/100]<.30 && latency.Last()<.45,"excessive delta backlog under load");
        Console.WriteLine("Busy workshop: 32 x 3300 B/s per guest for 10 s. P50 {0:F0} ms, P95 {1:F0} ms, max {2:F0} ms, in flight at 10 s {3}.",
            1000*latency[latency.Count/2],1000*latency[latency.Count*95/100],1000*latency.Last(),outstanding);
    }

    static void CompareUpdates(bool hostSupport)
    {
        // Same workshop, one legacy guest, two guests with packed updates.
        // Initial snapshots, roster changes and presence keep the old format.
        games.Clear();network.Clear();ordered.Clear();rejected.Clear();
        Add(0,0,hostSupport);Add(1,1);Add(2,2,true);Add(3,3,true);Run(8);
        SameWorld();
        Check(rejected.Count==0,"legacy negotiation");
        var book=new Economy(keys[0].Id,6);
        for(int i=1;i<=3;i++) Check(book.Join(keys[i].Id),"co-op ledger setup");
        var field=new WaxField(48,16,32,55);
        var expected=new List<byte[]>();
        var received=new int[4];
        var bytes=new long[4];
        var sentAt=new double[320];
        var delays=new List<double>[4];
        for(int i=1;i<=3;i++)
        {
            int slot=i;
            bytes[i]=games[(ulong)i].Net.BytesReceived;
            delays[i]=new List<double>(320);
            games[(ulong)i].Net.Apply=data=>{
                int index=received[slot]++;
                Check(data.SequenceEqual(expected[index]),"compressed update round trip");
                if(index<sentAt.Length) delays[slot].Add(now-sentAt[index]);
            };
        }
        var timer=new System.Diagnostics.Stopwatch();
        for(int i=0;i<320;i++)
        {
            var id=keys[i%4].Id;
            var cut=field.Cut(1+i%10,1,1+(i/10)%6,0,-1,0,0,180);
            if(cut.MilliWu>0) book.CreditWax(id,cut.Material,cut.MilliWu);
            if(i%12<4) book.Deposit(id);
            book.Tick(31);
            using(var buffer=new MemoryStream())
            using(var writer=new BinaryWriter(buffer))
            {
                var world=cut.Delta??new byte[0];
                byte[] ledger=book.Encode();
                writer.Write(world.Length);writer.Write(world);
                writer.Write(ledger.Length);writer.Write(ledger);
                writer.Write(id);writer.Write(i);
                byte[] receipt=buffer.ToArray();
                expected.Add(receipt);
                sentAt[i]=now;
                timer.Start();host.Net.Publish(receipt);timer.Stop();
            }
            if(i%4==3) Run(i%8==3?.12:.13);
        }
        int pendingLegacy=320-received[1],pendingNew=320-received[2];
        Run(12);
        for(int i=1;i<=3;i++)
        {
            Check(received[i]==320,"missing ledger updates");
            bytes[i]=games[(ulong)i].Net.BytesReceived-bytes[i];
            delays[i].Sort();
        }
        Check(bytes[2]==bytes[3],"compressed payload differs between guests");
        Check(hostSupport ? bytes[2]*2<bytes[1] : bytes[2]==bytes[1],"compression negotiation or savings");
        Console.WriteLine("Four-person ledger, 320 changes. Compression host={0}, legacy guest={1} B, new guest={2} B, host publish={3:F3} ms/change.",
            hostSupport,bytes[1],bytes[2],timer.Elapsed.TotalMilliseconds/320);
        Console.WriteLine("Ledger P95: legacy={0:F0} ms, new={1:F0} ms, outstanding after ten seconds: legacy={2}, new={3}.",
            1000*delays[1][304],1000*delays[2][304],pendingLegacy,pendingNew);
        if(hostSupport) Check(delays[2][304]<.30 && delays[3][304]<.30 && pendingNew<=8,"ledger latency");
        long packed=host.Net.PayloadBytesSaved;
        // Exercise both the raw fallback and a multi-fragment compressed change.
        foreach(int length in new[]{17,511,512,3300,65536,65537})
        {
            byte[] data=new byte[length]; rng.NextBytes(data);
            expected.Add(data);host.Net.Publish(data);
        }
        Check(packed==host.Net.PayloadBytesSaved,"packed a random payload without a saving");
        var repeat=(byte[])expected.Last().Clone();repeat[0]^=1;
        expected.Add(repeat);host.Net.Publish(repeat);
        Check((host.Net.PayloadBytesSaved>packed)==hostSupport,"large update negotiation");
        packed=host.Net.PayloadBytesSaved;
        var mixed=new byte[65536];Array.Copy(padding,mixed,6000);
        expected.Add(mixed);host.Net.Publish(mixed);Run(12);
        Check((host.Net.PayloadBytesSaved>packed)==hostSupport,"fragmented compressed frame");
        Check(received.Skip(1).All(n=>n==expected.Count) && rejected.Count==0,"fallback ordering");
        foreach(var game in games.Values.Where(g=>g!=host))
            game.Net.Apply=data=>Load(game,data,false);
        games[2].RepairNext=true;
        int restores=games[2].Restores;
        host.Net.Publish(State(new byte[0],false));Run(6);
        Check(games[2].Restores==restores+1,"repair after packed changes");
        SameWorld();
    }

    static void IncompleteUpdate()
    {
        games.Clear();network.Clear();ordered.Clear();rejected.Clear();
        Add(0,0,true);Add(1,1,true);Add(2,2,true);Add(3,3,true);Run(8);
        SameWorld();
        var closed=new bool[4];
        int applied=0;
        for(int i=1;i<=3;i++)
        {
            int slot=i;
            games[(ulong)i].Net.Disconnect=(to,why)=>closed[slot]=true;
            games[(ulong)i].Net.Apply=data=>applied++;
        }
        // Use the real encoded message with a mismatched size, an incomplete
        // trailer or a damaged gzip header. No partial data may reach Apply.
        host.Net.Publish(new byte[4096]);
        host.Net.Tick();
        Check(network.Count==3 && host.Net.PayloadBytesSaved>0,"single-piece receipt");
        foreach(var packet in network)
        {
            const int header=17;
            if(packet.To==1) packet.Data[header]^=1;
            if(packet.To==2) packet.Data[packet.Data.Length-1]^=1;
            if(packet.To==3) packet.Data[header+4]^=1;
        }
        Run(1);
        Check(closed[1] && closed[2] && closed[3] && applied==0,"damaged workshop receipt");
    }

    static void LargeLedger()
    {
        games.Clear();network.Clear();ordered.Clear();rejected.Clear();
        Add(0,0,true);
        // Hold the sparse offer so guest one initially uses gzip only.
        byte[] offer=null;
        Add(1,1,true).Net.Transmit=(to,data,reliable)=>{
            if(data[0]==10 && data.Length==3) offer=data;
            else Transmit(1,to,data,reliable);
        };
        Add(2,2,true);Add(3,3,true);Run(8);
        SameWorld();
        for(int i=0;i<256;i++)
        {
            string id=keys[i%4].Id;
            host.Economy.CreditWax(id,i%4,40);
            Check(host.Economy.Deposit(id)==40,"queued batch");
        }
        var expected=new List<byte[]>();
        var received=new int[4];
        var bytes=new long[4];
        for(int i=1;i<=3;i++)
        {
            int slot=i;
            var game=games[(ulong)i];
            bytes[i]=game.Net.BytesReceived;
            game.Net.Apply=data=>{
                Check(data.SequenceEqual(expected[received[slot]++]),"large ledger order or bytes");
                Load(game,data,false);
            };
        }
        int retries=retry;
        for(int i=0;i<32;i++)
        {
            string id=keys[i%4].Id;
            Check(host.Economy.BeginAction(id,i+1),"large ledger action");
            host.Economy.CreditWax(id,i/4%4,100);
            var receipt=State(new byte[0],false);
            expected.Add(receipt);
            host.Net.Publish(receipt);
            Run(.14);
        }
        Check(received[2]>=30 && received[3]>=30 && retry>retries,"large ledger backlog or no loss");
        Run(30);
        for(int i=1;i<=3;i++)
        {
            var game=games[(ulong)i];
            Check(received[i]==expected.Count,"missing large receipt");
            bytes[i]=game.Net.BytesReceived-bytes[i];
            game.Net.Apply=data=>Load(game,data,false);
        }
        Check(bytes[1]>=32*65537 && bytes[2]*10<bytes[1] && bytes[2]==bytes[3],"large ledger savings");
        SameWorld();
        Console.WriteLine("Large ledger, 32 changes under loss: gzip-only {0} B, sparse {1} B per guest.",bytes[1],bytes[2]);

        // Lose a whole revision, then reference a stale base. Each time only the
        // affected guest needs a snapshot and another full receipt.
        foreach(bool drop in new[]{true,false})
        {
            int restores=games[2].Restores;
            host.Net.Publish(State(new byte[0],false));host.Net.Tick();
            var packet=network.Single(p=>p.To==2);
            if(drop) network.Remove(packet);
            else packet.Data[17]^=1; // Base revision follows the transfer header.
            host.Economy.CreditWax(keys[0].Id,0,1);
            host.Net.Publish(State(new byte[0],false));Run(8);
            Check(games[2].Restores==restores+1 && games[3].Restores==1,"sparse revision repair");
            CheckFreshBase();
        }
        host.Net.DropConnection(2);games[2].Net.Close();
        host.Net.AddConnection(2);Run(8);
        CheckFreshBase();
        DelayedSparseOffer(offer);
    }

    static void DelayedSparseOffer(byte[] offer)
    {
        var guest=games[1].Net;
        var cache=typeof(CoopProtocol).GetField("largeBase",System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic);
        Check(offer!=null && cache.GetValue(guest)==null,"gzip-only connection retained a large receipt");
        int confirmations=0,patches=0,restores=games[1].Restores;
        host.Net.Transmit=(to,data,reliable)=>{
            if(to==1 && data[0]==10)
            {
                Check(reliable && data.SequenceEqual(offer),"sparse confirmation");
                confirmations++;
            }
            if(to==1 && data[0]==12) patches++;
            Transmit(0,to,data,reliable);
        };
        // A partially sent receipt and one still queued predate the offer.
        host.Net.Publish(State(new byte[0],false));
        host.Net.Publish(State(new byte[0],false));host.Net.Tick();
        host.Net.Receive(1,offer);Run(4);
        Check(confirmations==0 && cache.GetValue(guest)==null,"premature sparse confirmation");
        host.Net.Publish(State(new byte[0],false));
        host.Economy.CreditWax(keys[0].Id,0,1);
        host.Net.Publish(State(new byte[0],false));Run(4);
        Check(confirmations==1 && patches==1 && cache.GetValue(guest)!=null &&
            games[1].Restores==restores,"confirmed sparse stream");
        SameWorld();

        // The same handle now connects without negotiating sparse updates.
        host.Net.DropConnection(1);guest.Close();
        host.Net.AddConnection(1);Run(8);
        host.Net.Publish(State(new byte[0],false));Run(4);
        Check(confirmations==1 && patches==1 && cache.GetValue(guest)==null,"stale sparse confirmation");
        Check(games[1].Restores==restores+1 && rejected.Count==0,"sparse negotiation rejected");
        SameWorld();
    }

    static void CheckFreshBase()
    {
        SameWorld();
        for(int i=0;i<2;i++)
        {
            long fresh=games[2].Net.BytesReceived, steady=games[3].Net.BytesReceived;
            host.Economy.CreditWax(keys[0].Id,0,1);
            host.Net.Publish(State(new byte[0],false));Run(4);
            long bytes=games[2].Net.BytesReceived-fresh;
            Check(i==0 ? bytes>65536 : bytes<1024,"new base after snapshot");
            Check(games[3].Net.BytesReceived-steady<1024 && rejected.Count==0,"unaffected sparse peer");
            SameWorld();
        }
    }

    static void SparseLimits()
    {
        games.Clear();network.Clear();ordered.Clear();rejected.Clear();
        Add(0,0,true);Add(1,1,true);Add(2,2,true);Add(3,3,true);Run(8);
        var expected=new List<byte[]>();
        var seen=new int[4];
        for(int i=1;i<=3;i++)
        {
            int slot=i;
            games[(ulong)i].Net.Apply=data=>{
                Check(data.SequenceEqual(expected[seen[slot]++]),"sparse fallback bytes");
                data[0]^=1; // The application does not own the protocol's cached copy.
            };
        }
        Action<byte[],bool> publish=(data,saves)=>{
            long before=host.Net.PayloadBytesSaved;
            expected.Add((byte[])data.Clone());
            host.Net.Publish(data);
            Check((host.Net.PayloadBytesSaved>before)==saves,"sparse size or density limit");
        };
        var limit=new byte[4*1024*1024];
        publish(limit,false);
        publish(limit,true);
        var uncached=new byte[limit.Length+1];
        publish(uncached,false);
        publish(uncached,false);
        var large=new byte[65537];
        publish(large,false);
        publish(new byte[17],false);
        publish(new byte[65536],true);
        for(int i=0;i<180;i++) large[i]=1;
        publish(large,true); // 180 edits fit in a piece, 181 do not.
        for(int i=0;i<181;i++) large[i]=2;
        publish(large,false);
        large[large.Length-1]=3;
        publish(large,true);
        large=new byte[65538];
        publish(large,false);
        publish(large,true);
        Run(120);
        Check(seen.Skip(1).All(n=>n==expected.Count) && rejected.Count==0,"mixed sparse traffic");

        // Corrupt real one-piece updates. Reject impossible output sizes, duplicate
        // offsets and changed values with a bad checksum before calling Apply.
        var closed=new bool[4];
        for(int i=1;i<=3;i++)
        {
            int slot=i;
            games[(ulong)i].Net.Disconnect=(to,why)=>closed[slot]=true;
        }
        large[0]=large[large.Length-1]=1;
        host.Net.Publish(large);host.Net.Tick();
        Check(network.Count==3,"expected one sparse piece per peer");
        foreach(var p in network)
        {
            const int header=17, firstEdit=header+12;
            if(p.To==1) BitConverter.GetBytes(int.MaxValue).CopyTo(p.Data,header+8);
            if(p.To==2) BitConverter.GetBytes(0).CopyTo(p.Data,firstEdit+5);
            if(p.To==3) p.Data[firstEdit+4]^=1;
        }
        Run(1);
        Check(closed.Skip(1).All(value=>value) && seen.Skip(1).All(n=>n==expected.Count),"invalid sparse edits");
    }

    static void Main(string[] args)
    {
        for (int i = 0; i < keys.Length; i++) keys[i] = CoopIdentity.Open(Path.Combine(args[0],"identity" + i));
        using (var reopened = CoopIdentity.Open(Path.Combine(args[0],"identity1")))
            Check(reopened.Id == keys[1].Id, "profile persisted");
        byte[] nonce = CoopIdentity.Challenge(), proof = keys[1].Prove(nonce);
        Check(CoopIdentity.Verify(nonce,proof) == keys[1].Id, "signed identity");
        Check(CoopIdentity.Verify(CoopIdentity.Challenge(),proof) == null, "stale challenge");
        rng.NextBytes(padding);
        Add(0,0); Add(1,1); Add(2,2); Run(6);
        SameWorld();
        for (long i=1;i<=3;i++) { Act(0,i,0); Act(1,i,0); Act(2,i,0); Run(.35); }
        Add(3,3);
        // These mutations occur while the fourth participant's multi-frame snapshot is in flight.
        Run(.32); Act(1,4,0); Act(2,4,0); Act(0,4,0); Run(6);
        SameWorld();
        host.Net.AddConnection(4);
        Check(rejected.ContainsKey(4), "fifth participant admitted");
        for (long i=5;i<=7;i++) { foreach (var h in games.Keys) Act(h,i,0); Run(.3); }
        Run(4);
        int missing = 0, inventory = 0;
        for (int x=0;x<host.Field.Width;x++)
        for (int y=0;y<host.Field.Height;y++)
        for (int z=0;z<host.Field.Depth;z++) missing += 255-host.Field.GetDensity(x,y,z);
        foreach (var id in host.Net.Members) inventory += host.Economy.Get(id).Inventory;
        Check(cutCount >= 5 && missing == inventory, "overlap credited more than cut");
        for (int i=0;i<60;i++) { games[1].Net.SubmitPresence(new byte[] {12}); Run(.06); }
        Check(host.Presence > 0 && games[2].Presence > 0, "authenticated remote feedback");
        games[2].RepairNext = true;
        int restores = games[2].Restores;
        Act(1,8,1); Run(.61);
        host.Net.DropConnection(1); games.Remove(1);
        host.Economy.Tick(1600);
        host.Net.Publish(State(new byte[0],false));
        Run(5);
        Check(games[2].Restores == restores + 1, "revision repair");
        Add(11,1); Run(5);
        SameWorld();
        int before = accepted;
        Act(11,8,1); Run(1);
        Check(accepted == before, "reconnecting duplicated deposit");
        Act(11,9,0); Run(2);
        Check(accepted == before + 1,"reconnected player cannot work");
        SameWorld();
        Check(lost > 0 && retry > 0, "test never dropped packets");
        BusyWorkshop();
        Console.WriteLine("PASS 4 peers, 150 ms RTT / 2% modeled loss, 5th refused, " +
            "overlap, authenticated origin, fragmented late join, revision repair, reconnect and transaction replay.");
        Console.WriteLine("Seed 20261129. {0} sends, {1} lost attempts, {2} modeled reliable retries, {3} credited milliWU.",
            sends,lost,retry,missing);
        CompareUpdates(false);CompareUpdates(true);
        IncompleteUpdate();
        Console.WriteLine("PASS mixed versions, exact ledger, incompressible data, fragmented changes, revision repair, damaged receipts.");
        LargeLedger();SparseLimits();
        Console.WriteLine("PASS large ledger, mixed negotiation, sparse limits, missing revisions, repair and rejoin.");
        foreach (var key in keys) key.Dispose();
    }
}
