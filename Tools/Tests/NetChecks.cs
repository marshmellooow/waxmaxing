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
            if(data[0]==10 && data.Length==3)
            {
                if(data[2]==3) offer=data;
            }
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
            if(!drop) host.Economy.Tick(30); // Complete a batch so the stale base is in a splice.
            host.Net.Publish(State(new byte[0],false));host.Net.Tick();
            var packet=network.Single(p=>p.To==2);
            Check(packet.Data[0]==(drop?12:13),"expected sparse or resized update");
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
        int confirmations=0,patches=0,splices=0,restores=games[1].Restores;
        host.Net.Transmit=(to,data,reliable)=>{
            if(to==1 && data[0]==10)
            {
                Check(reliable && data.SequenceEqual(offer),"sparse confirmation");
                confirmations++;
            }
            if(to==1 && data[0]==12) patches++;
            if(to==1 && data[0]==13) splices++;
            Transmit(0,to,data,reliable);
        };
        // A partially sent receipt and one still queued predate the offer.
        host.Net.Publish(State(new byte[0],false));
        host.Net.Publish(State(new byte[0],false));host.Net.Tick();
        host.Net.Receive(1,offer);Run(4);
        Check(confirmations==0 && cache.GetValue(guest)==null,"premature sparse confirmation");
        host.Net.Publish(State(new byte[0],false));
        host.Economy.CreditWax(keys[0].Id,0,1);
        host.Net.Publish(State(new byte[0],false));
        host.Economy.Tick(30);
        host.Net.Publish(State(new byte[0],false));Run(4);
        Check(confirmations==1 && patches==1 && splices==1 && cache.GetValue(guest)!=null &&
            games[1].Restores==restores,"confirmed sparse stream");
        SameWorld();

        // The same handle now connects without negotiating sparse updates.
        host.Net.DropConnection(1);guest.Close();
        host.Net.AddConnection(1);Run(8);
        host.Net.Publish(State(new byte[0],false));
        host.Economy.Tick(30);
        host.Net.Publish(State(new byte[0],false));Run(4);
        Check(confirmations==1 && patches==1 && splices==1 && cache.GetValue(guest)==null,"stale sparse confirmation");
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

    // Restrict the guest's announcements to gzip only (0) or fixed-size sparse (2).
    static void LimitedGuest(ulong handle, int mode)
    {
        Add(handle,(int)handle,true).Net.Transmit=(to,data,reliable)=>{
            if(data[0]==10 && data.Length==3 && data[1]==12 && data[2]>mode) return;
            Transmit(handle,to,data,reliable);
        };
    }

    // Five batches for a full crew need a second piece for the inserted bytes.
    static void GrowLedger(Economy book)
    {
        for(int batch=0;batch<5;batch++)
        {
            book.CreditWax(book.HostId,batch%4,40);
            Check(book.Deposit(book.HostId)==40,"grow ledger");
        }
    }

    static void ChangingLedger()
    {
        games.Clear();network.Clear();ordered.Clear();rejected.Clear();
        Add(0,0,true);LimitedGuest(1,0);LimitedGuest(2,2);Add(3,3,true);Run(8);
        SameWorld();
        var book=new Economy(keys[0].Id,6);
        host.Economy=book;
        for(int i=4;i<1024;i++)
        {
            string id=i.ToString("x64");
            Check(book.Join(id),"retained account");book.Leave(id);
        }
        for(int i=1;i<=3;i++) Check(book.Join(keys[i].Id),"active account");

        var expected=new List<byte[]>();
        var seen=new int[4];
        var bytes=new long[4];
        for(int i=1;i<=3;i++)
        {
            int slot=i;
            var game=games[(ulong)i];
            bytes[i]=game.Net.BytesReceived;
            game.Net.Apply=data=>{
                Check(data.SequenceEqual(expected[seen[slot]++]),"interleaved update order or bytes");
                if(data.Length>65536) Load(game,data,false);
                else Check(game.Field.ApplyDelta(data),"interleaved terrain");
            };
        }
        Action<byte[]> send=data=>{expected.Add(data);host.Net.Publish(data);};
        host.Field.DeltaCommitted+=send;
        send(State(new byte[0],false));
        // A later offer cannot change the mode while the first base is in flight.
        host.Net.Tick();host.Net.Receive(2,new byte[]{10,12,3});
        for(int i=0;i<16;i++)
        {
            var cut=host.Field.Cut(1+i%8,1,1+i/8,0,-1,0,0,180);
            Check(cut.MilliWu>0,"active terrain edit");
            if(i%2==0) GrowLedger(book);
            else book.Tick(1000);
            send(State(new byte[0],false));Run(.15);
        }
        int fixedPending=expected.Count-seen[2],splicePending=expected.Count-seen[3];
        Check(splicePending<fixedPending && splicePending<=4,"resized ledger backlog");
        book.CreditWax(book.HostId,0,1);
        send(State(new byte[0],false));Run(30);
        for(int i=1;i<=3;i++)
        {
            Check(seen[i]==34 && games[(ulong)i].Restores==1,"lost or repaired ledger");
            bytes[i]=games[(ulong)i].Net.BytesReceived-bytes[i];
        }
        Check(rejected.Count==0 && bytes[1]>bytes[2]+65536 && bytes[2]>8*bytes[3],"negotiated splice savings");
        SameWorld();
        Console.WriteLine("1024 profiles, 18 receipts and 16 terrain changes. Gzip-only {0} B, fixed sparse {1} B, splice {2} B per guest.",
            bytes[1],bytes[2],bytes[3]);
        Console.WriteLine("Pending updates after 2.4 s under modeled loss: fixed sparse {0}, splice {1}.",fixedPending,splicePending);
    }

    static void SparseLimits()
    {
        games.Clear();network.Clear();ordered.Clear();rejected.Clear();
        Add(0,0,true);LimitedGuest(1,2);LimitedGuest(2,2);LimitedGuest(3,2);Run(8);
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

    static Economy BudgetLedger(int accounts)
    {
        var book=new Economy(keys[0].Id,6);
        var random=new Random(345);
        for(int i=4;i<accounts;i++)
        {
            var bytes=new byte[32];random.NextBytes(bytes);
            string id=BitConverter.ToString(bytes).Replace("-","").ToLowerInvariant();
            Check(book.Join(id),"history");book.Leave(id);
        }
        for(int i=1;i<=3;i++) Check(book.Join(keys[i].Id),"budget crew");
        return book;
    }

    static void SpliceLimits()
    {
        const int maxBase=4*1024*1024;
        games.Clear();network.Clear();ordered.Clear();rejected.Clear();
        Add(0,0,true);
        var setup=new List<byte[]>();
        host.Net.Transmit=(to,data,reliable)=>{
            if(data[0]!=1) setup.Add(data);
            Transmit(0,to,data,reliable);
        };
        var guest=Add(1,1,true);Run(8);
        var original=new byte[65537];rng.NextBytes(original);
        int applied=0;
        Func<byte[],int,byte[]> publish=(data,kind)=>{
            int before=applied;
            guest.Net.Apply=copy=>{
                Check(copy.SequenceEqual(data),"resize round trip");
                if(copy.Length>0) copy[0]^=1;
                applied++;
            };
            host.Net.Publish(data);host.Net.Tick();
            var first=network.First(p=>p.Data[0]!=10).Data;
            Check(first[0]==kind,"unexpected transfer kind");
            Run(data.Length>=maxBase?60:4);
            Check(applied==before+1 && rejected.Count==0,"missing resized receipt");
            return first;
        };
        publish(original,7);
        host.Net.Transmit=(to,data,reliable)=>Transmit(0,to,data,reliable);

        var grown=new byte[original.Length+7];
        Array.Copy(original,grown,32000);
        Array.Copy(original,32000,grown,32007,original.Length-32000);
        grown[0]^=1;grown[grown.Length-1]^=1;
        var patch=publish(grown,13);
        Check(patch.Length==17+20+7+2*5,"literal insertion and two edits");
        RejectSplices(setup,patch);
        setup.Add(patch);
        setup.Add(publish(original,13));

        // A contact adds a terrain header before the ledger and tool details
        // after it. Only two bytes in the ledger itself have changed.
        var contact=new byte[original.Length+110];
        original.CopyTo(contact,29);
        contact[0]=2;contact[contact.Length-1]=7;
        contact[29]^=1;contact[29+original.Length-1]^=1;
        var edges=publish(contact,13);
        Check(edges.Length==17+20+110+2*5 && BitConverter.ToInt32(edges,17+12)==~29,"split literals");
        RejectSplices(setup,edges,3);
        Check(publish(original,13).Length==17+20+2*5,"remove both ends");
        publish(original,12); // The cache has spare capacity after shrinking.
        publish(new byte[0],7);
        publish(new byte[65536],11);
        foreach(int n in new[]{1,900,901,1820,1821})
        {
            var larger=new byte[original.Length+n];
            original.CopyTo(larger,n%2==0?0:n);
            var frame=publish(larger,n<=1820?13:7);
            if(n<=1820) Check(BitConverter.ToInt32(frame,9)==20+n,"literal size at piece limit");
            publish(original,13);
        }
        publish(new byte[original.Length+1],7); // Dense change.
        publish(new byte[maxBase],7);
        publish(new byte[maxBase+1],7); // Uncached traffic must not become the base.
        publish(new byte[maxBase-1],13);
        publish(new byte[maxBase],13);
        publish(original,7);

        // The second piece goes missing. The next revision must trigger a repair.
        var split=new byte[original.Length+901];original.CopyTo(split,0);
        int delivered=applied,restores=guest.Restores;
        host.Net.Publish(split);host.Net.Tick();
        Check(network.Count==2 && network.All(p=>p.Data[0]==13),"two-piece splice");
        network.RemoveAt(1);Run(1);
        host.Net.Publish(original);Run(4);
        Check(applied==delivered && guest.Restores==restores+1,"incomplete splice reached Apply");
        publish(original,7);

        // An edit just past the shortened receipt still fits in the cache and
        // leaves its decoded checksum unchanged. It must nevertheless be rejected.
        publish(grown,13);
        delivered=applied;
        host.Net.Publish(original);host.Net.Tick();
        var shrink=network.Single();
        InsertEdit(shrink,shrink.Data.Length-4,original.Length,0);
        Run(1);
        Check(applied==delivered && rejected.ContainsKey(0),"edit beyond shortened receipt");
    }

    static void InsertEdit(Packet packet,int at,int index,byte value)
    {
        int size=packet.Data.Length;
        Array.Resize(ref packet.Data,size+5);
        Array.Copy(packet.Data,at,packet.Data,at+5,size-at);
        BitConverter.GetBytes(index).CopyTo(packet.Data,at);
        packet.Data[at+4]=value;
        BitConverter.GetBytes(packet.Data.Length-17).CopyTo(packet.Data,9);
    }

    static void RejectSplices(List<byte[]> setup,byte[] patch,int prior=1)
    {
        // Replay the real roster, snapshot, confirmation and preceding receipts.
        const int length=17+8,cut=length+4;
        int size=BitConverter.ToInt32(patch,length),inserted=size-65537,firstEdit=cut+4+inserted;
        var invalid=new List<Action<Packet>> {
            p=>Array.Resize(ref p.Data,p.Data.Length-1),
            p=>BitConverter.GetBytes(0).CopyTo(p.Data,9),
            p=>BitConverter.GetBytes(1841).CopyTo(p.Data,9),
            p=>BitConverter.GetBytes(1).CopyTo(p.Data,13),
            p=>BitConverter.GetBytes(0).CopyTo(p.Data,length),
            p=>BitConverter.GetBytes(65536).CopyTo(p.Data,length),
            p=>BitConverter.GetBytes(65537).CopyTo(p.Data,length),
            p=>BitConverter.GetBytes(65538).CopyTo(p.Data,length),
            p=>BitConverter.GetBytes(65599).CopyTo(p.Data,length),
            p=>BitConverter.GetBytes(int.MaxValue).CopyTo(p.Data,length),
            p=>BitConverter.GetBytes(-1).CopyTo(p.Data,cut),
            p=>BitConverter.GetBytes(~inserted).CopyTo(p.Data,cut),
            p=>BitConverter.GetBytes(int.MinValue).CopyTo(p.Data,cut),
            p=>BitConverter.GetBytes(65538).CopyTo(p.Data,cut),
            p=>BitConverter.GetBytes(BitConverter.ToInt32(p.Data,cut)).CopyTo(p.Data,firstEdit),
            p=>BitConverter.GetBytes(0).CopyTo(p.Data,firstEdit+5),
            p=>BitConverter.GetBytes(size).CopyTo(p.Data,firstEdit+5),
            p=>p.Data[cut+4]^=1,
            p=>p.Data[p.Data.Length-1]^=1
        };
        if(BitConverter.ToInt32(patch,cut)<0)
        {
            // Redundant edits to either literal leave the checksum intact.
            invalid.Add(p=>InsertEdit(p,firstEdit,0,p.Data[cut+4]));
            invalid.Add(p=>InsertEdit(p,p.Data.Length-4,size-1,p.Data[firstEdit-1]));
        }
        for(int i=prior==1?-2:0;i<invalid.Count;i++)
        {
            var client=new CoopProtocol(keys[1],false,()=>now);
            int closed=0,applied=0;
            client.Transmit=(to,data,reliable)=>{};
            client.Restore=data=>{};
            client.Apply=data=>applied++;
            client.Disconnect=(to,why)=>closed++;
            foreach(var frame in setup)
            {
                if(frame[0]!=10 || i>=0) client.Receive(0,frame);
                else if(i==-1) client.Receive(0,new byte[]{10,12,2}); // Fixed-size only.
            }
            Check(client.Connected && applied==prior && closed==0,"replay base");
            var packet=new Packet { Data=(byte[])patch.Clone() };
            if(i>=0) invalid[i](packet);
            client.Receive(0,packet.Data);
            Check(closed==1 && applied==prior,"accepted damaged or unconfirmed splice "+i);
        }
    }

    // NGO can deliver an entire reliable window before the guest's Update.
    static void GuestReceiveBudget(bool resize)
    {
        double guestTime=0;
        var server=new CoopProtocol(keys[0],true,()=>now);
        var guest=new CoopProtocol(keys[1],false,()=>guestTime);
        var visitor=new CoopProtocol(keys[2],false,()=>now);
        var book=BudgetLedger(4);
        var expected=new Queue<byte[]>();
        var held=new Queue<byte[]>();
        bool hold=false,repair=false,damage=false;
        byte[] patch=null;
        int large=0,restores=0,poses=0,commands=0,closed=0,sparse=0,splices=0;
        long sent=0,ack=0;
        server.Capture=()=>book.Encode();
        server.Command=(id,data)=>commands++;
        server.Disconnect=(to,why)=>{ throw new Exception(why); };
        server.Transmit=(to,frame,reliable)=>{
            if(to==2) { visitor.ReceiveOwned(0,frame);return; }
            if(frame[0]==6 || frame[0]==7 || frame[0]>=11) sent++;
            if(frame[0]==13 && BitConverter.ToInt32(frame,13)==0) splices++;
            if(frame[0]==12)
            {
                sparse++;
                if(patch==null) patch=(byte[])frame.Clone();
                if(damage) { frame[frame.Length-1]^=1;damage=false; }
            }
            if(hold) held.Enqueue(frame);
            else guest.ReceiveOwned(0,frame);
        };
        visitor.Transmit=(to,frame,reliable)=>server.ReceiveOwned(2,frame);
        guest.Transmit=(to,frame,reliable)=>{
            if(frame[0]==8) ack=BitConverter.ToInt64(frame,1);
            server.ReceiveOwned(1,frame);
        };
        guest.Disconnect=(to,why)=>{closed++;guest.Close();};
        guest.Presence=(id,data)=>poses++;
        guest.Restore=data=>{
            Check(data.SequenceEqual(book.Encode()),"budget snapshot");
            expected.Clear();restores++;
        };
        guest.Apply=data=>{
            Check(data.SequenceEqual(expected.Dequeue()),"budget order or bytes");
            if(data.Length>65536)
            {
                Check(Economy.Decode(data).Encode().SequenceEqual(data),"budget balance");
                guestTime+=.018;
                large++;
            }
            if(repair) {repair=false;guest.RequestSnapshot();}
        };
        Action<byte[]> send=data=>{expected.Enqueue(data);server.Publish(data);};
        Action pump=()=>{for(int i=0;i<16;i++) server.Tick();};
        server.StartHost();server.AddConnection(1);pump();
        send(book.Encode());send(new byte[17]);send(new byte[0]);pump();
        Check(restores==1 && expected.Count==0 && ack==sent,"small updates delayed");

        book=BudgetLedger(1024);
        for(int i=0;i<256;i++)
        {
            book.CreditWax(book.HostId,i%4,40);
            Check(book.Deposit(book.HostId)==40,"budget setup");
        }
        hold=true;send(book.Encode());pump();
        for(int i=0;i<8;i++)
        {
            now+=.14;
            if(!resize) book.CreditWax(book.HostId,i%4,1);
            else if(i%2==0) GrowLedger(book);
            else book.Tick(140);
            send(book.Encode());send(i==0 ? new byte[4096] : new byte[]{(byte)i});
        }
        pump();
        Check(sent-ack==56 && held.Count==57,"unsaturated window or leaked frames");
        hold=false;
        while(held.Count>0) guest.ReceiveOwned(0,held.Dequeue());
        pump();
        Check(resize ? splices==8 : sparse==8,"unexpected budget fixture");
        Check(large==0 && guest.BytesReceived==server.BytesSent,"work before Update or wrong byte count");
        server.SubmitPresence(new byte[]{1});guest.Submit(new byte[]{1});server.AddConnection(2);
        Check(poses==1 && commands==1 && guest.Members.Count==2,"live traffic or roster order");
        server.DropConnection(2);
        for(int i=0;i<9;i++)
        {
            guest.Tick();
            Check(large==i+1 && expected.Count==2*(8-i),"guest budget or trailing small update");
        }
        Check(ack==sent && restores==1,"budget acknowledgements");

        var steady=book.Encode();
        for(int i=0;i<128;i++) send(steady);
        pump();
        Check(sent-ack==56 && large==9,"window before guest update");
        guest.Tick();
        Check(sent==ack && large==10,"buffered window not acknowledged");
        pump();
        Check(sent-ack==56 && large==10,"second window before repair");
        repair=true;guest.Tick();
        Check(large==11 && sent==ack,"repair must acknowledge stale pieces without applying them");
        pump();send(steady);send(steady);pump();guest.Tick();guest.Tick();
        Check(restores==2 && large==13 && expected.Count==0,"fresh base after deferred repair");

        // A rejection while draining closes the guest and must discard the tail.
        damage=true;send(steady);send(steady);pump();guest.Tick();
        Check(closed==1 && large==13 && !guest.Connected,"damaged deferred receipt");
        server.DropConnection(1);ack=sent=0;
        server.AddConnection(1);pump();send(steady);send(steady);pump();
        guest.Tick();guest.Tick();
        Check(closed==1 && restores==3 && large==15 && expected.Count==0 && ack==sent,"deferred reconnect");

        // Even a sender ignoring the ACK window cannot grow the guest queue.
        for(int i=0;i<57;i++) guest.ReceiveOwned(0,(byte[])patch.Clone());
        Check(closed==1,"premature queue limit");
        guest.ReceiveOwned(0,patch);guest.Tick();
        Check(closed==2 && !guest.Connected && large==15,"unbounded guest queue");
        Console.WriteLine("PASS 9 large balances in 9 guest updates ({0}), ordered small changes, live controls, ACK window, repair and reconnect.",
            resize ? "splice" : "sparse");
    }

    static void GuestFlow(bool resize)
    {
        int frame=0,recorded=-1,within=0,balances=0,restores=0,joins=0,leaves=0;
        double time=0,applySeconds=.003;
        int voteAt=-1,leftAt=-1,split=0,splices=0;
        long sent=0,ack=0;
        bool hold=false,ready=false;
        byte[] join=null,leave=null;
        var held=new Queue<byte[]>();
        var expected=new Queue<byte[]>();
        var ledger=BudgetLedger(1024);
        var server=new CoopProtocol(keys[0],true,()=>time);
        var guest=new CoopProtocol(keys[1],false,()=>time);
        var visitor=new CoopProtocol(keys[2],false,()=>time);
        server.Capture=ledger.Encode;
        server.Disconnect=guest.Disconnect=visitor.Disconnect=(to,why)=>{ throw new Exception(why); };
        server.Transmit=(to,data,reliable)=>{
            if(to==2) { visitor.Receive(0,data);return; }
            if(data[0]==3)
            {
                if(server.Members.Count==3) join=data;
                else leave=data;
            }
            if(data[0]==6 || data[0]==7 || data[0]>=11) sent++;
            if(data[0]==13)
            {
                if(BitConverter.ToInt32(data,13)==0) splices++;
                else split++;
            }
            if(hold) held.Enqueue(data);else guest.ReceiveOwned(0,data);
        };
        visitor.Transmit=(to,data,reliable)=>server.Receive(2,data);
        visitor.Restore=visitor.Apply=data=>{};
        guest.Transmit=(to,data,reliable)=>{
            if(!resize && data[0]==10 && data.Length==3 && data[1]==12 && data[2]==3) return;
            if(data[0]==8)
            {
                long next=BitConverter.ToInt64(data,1);
                Check(next>ack && next<=sent,"duplicate or excessive ACK");
                ack=next;
            }
            server.Receive(1,data);
        };
        guest.Restore=data=>{
            Check(data.SequenceEqual(ledger.Encode()),"roster repair state");
            expected.Clear();restores++;
        };
        guest.Joined=id=>{ if(id==keys[2].Id) joins++; };
        guest.Left=id=>{ if(id==keys[2].Id) { leaves++;leftAt=balances;ready=false; } };
        guest.Apply=data=>{
            if(data.Length==1)
            {
                Check(data[0]==5 && guest.Members.Contains(keys[2].Id),"vote overtaken by departure");
                voteAt=balances;ready=true;return;
            }
            Check(data.SequenceEqual(expected.Dequeue()),"receipt order or bytes");
            if(recorded!=frame) { recorded=frame;within=0; }
            Check(++within<=4,"too many receipts per frame");
            balances++;
            time+=applySeconds;
        };
        Action<byte[]> send=data=>{ expected.Enqueue(data);server.Publish(data); };
        Action publish=()=>{
            if(!resize) ledger.CreditWax(ledger.HostId,0,1);
            else if(ledger.Queued==0) GrowLedger(ledger);
            else ledger.Tick(1000);
            send(ledger.Encode());
        };
        Action step=()=>{ time=++frame/30.0;server.Tick();guest.Tick(); };
        Action fillWindow=()=>{ for(int i=0;i<4;i++) server.Tick(); };
        server.StartHost();server.AddConnection(1);
        for(int i=0;i<8;i++) step();
        publish();
        for(int i=0;i<8;i++) step();
        Check(balances==1 && ledger.Encode().Length>96*1024,"flow setup");
        // Four simultaneous changes at 8 Hz on a 30 FPS guest.
        for(int i=0;i<300;i++)
        {
            if(i*8%30<8) for(int j=0;j<4;j++) publish();
            step();
            if(i==149 || i==299) Check(balances==1+(i+1)*32/30,"growing guest backlog");
        }
        Check(split==(resize ? 160 : 0) && sent==ack,"split receipt count or ACK");
        int beforeSlow=balances;
        applySeconds=.018;publish();publish();step();
        Check(balances==beforeSlow+1 && sent==ack,"slow decode or deferred receipt ACK");
        applySeconds=.003;step();
        Check(balances==beforeSlow+2 && ack==sent,"delayed receipt stalled");

        // A single burst can drain slowly without holding up new work.
        applySeconds=.013;
        int beforeBurst=balances;
        for(int i=0;i<9;i++) publish();
        for(int i=0;i<9;i++)
        {
            step();
            Check(balances==beforeBurst+i+1,"unnecessary work during an isolated burst");
        }
        // Staggered tools need a second application twice per second at 30 FPS.
        for(int i=0;i<60;i++)
        {
            if(i%15==0) publish();
            publish();step();
        }
        Check(expected.Count==0 && ack==sent,"sustained single-receipt ceiling");
        applySeconds=.003;

        int beforeVote=balances;
        server.AddConnection(2);step();
        publish();server.Publish(new byte[]{5});server.Tick();
        server.DropConnection(2);visitor.Close();publish();step();
        Check(voteAt==beforeVote+1 && leftAt==voteAt && balances==beforeVote+2,"vote and departure order");
        Check(!ready && joins==1 && leaves==1,"departed player still ready");

        // Replay real membership transitions behind an entire unacknowledged window.
        applySeconds=0; // Even a clock that does not advance must not release the whole window.
        foreach(int cycles in new[]{5,129})
        {
            int before=joins,delivered=balances;
            hold=true;
            for(int i=0;i<56;i++) publish();
            fillWindow();
            Check(held.Count==56 && sent-ack==56,"churn window");
            hold=false;
            while(held.Count!=0) guest.ReceiveOwned(0,held.Dequeue());
            if(cycles==129) guest.Tick(); // Overflow also has to discard credited pieces.
            for(int i=0;i<cycles;i++)
            {
                guest.ReceiveOwned(0,(byte[])join.Clone());
                guest.ReceiveOwned(0,(byte[])leave.Clone());
            }
            if(cycles==5) Check(joins==before,"roster bypassed queued state");
            for(int i=0;i<32;i++) step();
            Check(joins==before+cycles && leaves==joins && guest.Members.Count==2,"lost membership transition");
            Check(guest.Connected && sent==ack && restores==(cycles==5 ? 1 : 2),"churn recovery");
            if(cycles==5) Check(balances==delivered+56,"lost receipt during churn");
        }
        int after=balances;
        publish();
        for(int i=0;i<8;i++) step();
        Check(balances==after+1 && sent==ack,"stream after roster recovery");
        if(resize)
        {
            // The first split receipt uses just one slot. Both pieces of the
            // fifth receipt earn credit, but its tail must wait for a slot.
            int before=balances,priorSplit=split;
            long first=sent;
            var data=ledger.Encode();
            var wrapped=new byte[data.Length+901];
            data.CopyTo(wrapped,29);
            send(data);send(data);send(wrapped);send(data);send(wrapped);step();
            Check(split==priorSplit+2 && sent==first+7 && sent==ack,"uncredited splice tail");
            Check(balances==before+4 && expected.Count==1,"credited tail bypassed the frame budget");
            step();
            Check(balances==before+5 && expected.Count==0 && sent==ack,"missed splice completion");

            // Hold the tail behind a fifth queued receipt. The first piece
            // earns its own ACK even off the regular eight-piece boundary.
            if(((sent+6)&7)==0) { send(wrapped);step(); }
            for(int i=0;i<5;i++) send(data);
            send(wrapped);
            hold=true;server.Tick();hold=false;
            Check(held.Count==7,"split window");
            while(held.Count>1) guest.ReceiveOwned(0,held.Dequeue());
            time=++frame/30.0;guest.Tick();
            Check(sent-ack==1 && expected.Count==2,"queued first piece did not earn credit");
            guest.Receive(0,held.Dequeue());
            Check(expected.Count==2 && sent-ack==1,"direct tail overtook the fifth receipt");
            step();
            Check(expected.Count==0 && sent==ack,"split window did not drain");
        }

        // A fresh contact, three patches, then a different-length furnace report.
        // The next report's fragments must keep earning ACKs after the fourth contact.
        applySeconds=.0034;
        foreach(int batches in new[]{1,351})
        {
            var furnace=BudgetLedger(batches==1 ? 620 : 4);
            for(int i=0;i<batches;i++)
            {
                furnace.CreditWax(furnace.HostId,i%4,40);
                Check(furnace.Deposit(furnace.HostId)==40,"furnace setup");
            }
            int beforeReport=balances,priorSplices=splices;
            for(int i=0;i<4;i++)
            {
                furnace.CreditWax(furnace.HostId,i,1);
                var data=furnace.Encode();
                var contact=new byte[data.Length+110];
                contact[0]=2;data.CopyTo(contact,29);send(contact);
            }
            send(furnace.Encode());
            time=++frame/30.0;
            for(int i=0;i<16;i++) server.Tick();
            guest.Tick();
            Check(balances==beforeReport+4 && sent-ack<8,"mixed receipts blocked fragment ACKs");
            for(int i=0;i<8;i++) step();
            Check(splices==priorSplices+(resize ? 1 : 0),"mixed furnace report format");
            Check(balances==beforeReport+5 && expected.Count==0 && ack==sent,"delayed furnace report");
        }

        // Keep the length fixed for the exact fragment counts below in both modes.
        publish=()=>{ ledger.CreditWax(ledger.HostId,0,1);send(ledger.Encode()); };
        // Put both a small and a deep patch backlog in front of a fragmented raw update.
        // Start on ordinal 3 modulo 8 so the last regular ACK covers 53 of the 56 pieces.
        var noise=new byte[65537];
        var random=new Random(726);
        foreach(int patches in new[]{5,49})
        {
            publish();
            for(int i=0;i<12;i++) step();
            for(int i=(int)((3-sent)&7);i>0;i--) publish();
            step();step();
            Check(ack==sent && (sent&7)==3 && expected.Count==0,"fragment setup");
            long first=sent;
            int before=balances;
            for(int i=0;i<patches;i++) publish();
            random.NextBytes(noise);send(noise);
            hold=true;fillWindow();hold=false;
            Check(held.Count==56 && sent-ack==56,"fragment window");
            time=++frame/30.0;
            while(held.Count!=0) guest.ReceiveOwned(0,held.Dequeue());
            guest.Tick();
            Check(balances==before+4 && ack==first+53,"application budget delayed fragment ACKs");
            if(patches==49)
            {
                // A direct caller can reuse buffers without bypassing the credited queue.
                hold=true;fillWindow();hold=false;
                while(held.Count!=0)
                {
                    var packet=held.Dequeue();
                    guest.Receive(0,packet);
                    packet[0]=0;
                }
                time=++frame/30.0;
                guest.Tick();
                Check(balances==before+8 && ack==first+109,"second window blocked by queued patches");
            }
            for(int i=0;i<24;i++) step();
            Check(balances==before+patches+1 && expected.Count==0 && ack==sent,"fragment backlog");
        }

        // With single-piece updates the sender must stop after two full windows.
        publish();
        for(int i=0;i<12;i++) step();
        long start=sent;
        int applied=balances;
        for(int i=0;i<160;i++) publish();
        for(int i=0;i<3;i++)
        {
            time=++frame/30.0;
            fillWindow();
            guest.Tick();
        }
        fillWindow();
        Check(sent-ack==56 && sent-start-(balances-applied)==112,"unbounded receive credit");
        for(int i=0;i<44;i++) step();
        Check(ack==sent && balances==applied+160 && expected.Count==0,"credit did not recover");

        // Do not acknowledge an invalid header or any later piece in the queue.
        start=sent;
        hold=true;
        for(int i=0;i<7;i++) publish();
        server.Tick();hold=false;
        BitConverter.GetBytes(int.MaxValue).CopyTo(held.ElementAt(5),9);
        guest.Disconnect=(to,why)=>guest.Close();
        time=++frame/30.0;
        while(held.Count!=0) guest.ReceiveOwned(0,held.Dequeue());
        guest.Tick();
        Check(guest.Connected && ack==start+5,"ACK crossed an invalid piece");
        step();
        Check(!guest.Connected && ack==start+5 && expected.Count==2,"invalid deferred header");
        Console.WriteLine("PASS 32 receipts/s at 30 FPS ({0}), bounded fragment ACKs, timed budget, ordered membership and recovery.",
            resize ? "splice" : "sparse");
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
        LargeLedger();SparseLimits();ChangingLedger();SpliceLimits();
        Console.WriteLine("PASS large ledger, mixed negotiation, sparse and splice limits, missing revisions, repair and rejoin.");
        GuestReceiveBudget(false);GuestReceiveBudget(true);
        GuestFlow(false);GuestFlow(true);
        foreach (var key in keys) key.Dispose();
    }
}
