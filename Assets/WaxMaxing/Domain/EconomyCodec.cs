using System;
using System.IO;
using System.Text;

namespace WaxMaxing.Domain
{
    public sealed partial class Economy
    {
        const int Schema = 12, MaxAccounts = 4096, MaxFinds = 4096, MaxBatches = 8192;
        const int MaxCargo = (PlayerAccount.MaxBaseWu + 4*MaxFinds)*Wu;
        internal int LoadedSchema { get; private set; }
        internal const int MaxEncoded = 8 * 1024 * 1024;

        int EncodedCapacity(out int pendingPlans)
        {
            pendingPlans = 0;
            // This estimate only avoids resizing. The writer determines the final length.
            // Schema 11 has 297 fixed bytes including counts. Schema 12 adds the seed.
            int size = 297 + (ExpeditionSeed == 0 ? 0 : sizeof(int)) + 1 + HostId.Length;
            // Each account also contributes two bytes to orders and one to rush.
            foreach (var id in accounts.Keys) size += 48 + id.Length;
            foreach (var id in online) size += 1 + id.Length;
            size += finds.Count * 5 + treasureResults.Count;
            foreach (var batch in batches)
            {
                size += 20;
                foreach (var id in batch.Recipients) size += 1 + id.Length;
            }
            foreach (var pad in pads)
                if (pad.Placed) size += 32 + 4 * pad.RouteCount;

            foreach (var id in casinoVaults.Keys) size += 33 + id.Length;
            foreach (var id in waxTins.Keys) size += 5 + id.Length;
            if (MotorPool)
            {
                size += 18 + MotorCount * 64;
                foreach (var id in satchels) size += 2 + id.Length;
                // Reuse the exact count in WriteMotors so we only check ownership twice.
                foreach (var pair in purchasePlans)
                {
                    if (Has(pair.Key, pair.Value)) continue;
                    pendingPlans++;
                    size += 2 + pair.Key.Length;
                }
                foreach (var motor in motors)
                {
                    if (motor.Pilot != null) size += 5 + motor.Pilot.Length + (motor.GoldLine ? 24 : 0);
                    if (motor.Job != MotorJob.None) size += 17;
                }
                if (Plan.Status != PlanStatus.None) size += 23;
            }
            return Math.Min(size, MaxEncoded);
        }

        public byte[] Encode()
        {
            int pendingPlans;
            using (var stream = new MemoryStream(EncodedCapacity(out pendingPlans)))
            using (var writer = new BinaryWriter(stream, Encoding.ASCII))
            {
                // Keep the byte format of older worlds unchanged, even after re-saving.
                writer.Write(ExpeditionSeed==0?11:Schema);
                if(ExpeditionSeed!=0) writer.Write(ExpeditionSeed);
                WriteId(writer, HostId);
                writer.Write(WorkshopMoney);
                writer.Write(sharedUpgrades);
                writer.Write(BoostCharges);
                writer.Write(BoostRemainingMs);
                writer.Write(millisecondCarry);
                writer.Write(nextBatchId);
                writer.Write(accounts.Count);
                foreach (var player in accounts.Values)
                {
                    WriteId(writer, player.Id);
                    writer.Write(player.Money);
                    writer.Write(player.LastAction);
                    writer.Write(player.Upgrades);
                    foreach (int amount in player.Cargo) writer.Write(amount);
                    writer.Write(player.Blade.Bits);
                }
                writer.Write(online.Count);
                foreach (var id in online) WriteId(writer, id);
                writer.Write(finds.Count);
                foreach (var find in finds)
                {
                    writer.Write(find.Key); writer.Write((byte)find.Value);
                    if(find.Value==FindKind.Treasure) writer.Write((sbyte)treasureResults[find.Key]);
                }
                writer.Write(batches.Count);
                foreach (var batch in batches)
                {
                    writer.Write(batch.Id);
                    writer.Write(batch.Material);
                    writer.Write(batch.Remaining);
                    writer.Write(batch.Recipients.Length);
                    foreach (var id in batch.Recipients) WriteId(writer, id);
                }
                writer.Write(BuildStage);
                writer.Write(preservedMidgame);
                foreach(long amount in extracted) writer.Write(amount);
                writer.Write(Completed);
                foreach(var pad in pads)
                {
                    writer.Write(pad.Placed);
                    if(!pad.Placed) continue;
                    writer.Write(pad.Xcm); writer.Write(pad.Ycm); writer.Write(pad.Zcm); writer.Write(pad.Face);
                    foreach(int amount in pad.Cargo) writer.Write(amount);
                }
                writer.Write(LastCasting.Bits);
                WriteCasino(writer);
                WriteWicks(writer);
                WriteFinds(writer);
                WriteOrders(writer);
                WriteRush(writer);
                foreach(var pad in pads) pad.WriteRoute(writer);
                foreach(ulong beacon in beacons) writer.Write(beacon);
                WriteMotors(writer, pendingPlans);
                writer.Flush();
                // Only hand off the stream's own array when every byte belongs to this snapshot.
                byte[] buffer = stream.GetBuffer();
                return buffer.Length == stream.Length ? buffer : stream.ToArray();
            }
        }

        public static Economy Decode(byte[] encoded)
        {
            if (encoded == null || encoded.Length > MaxEncoded) throw new InvalidDataException("Ungültige Zustandsgröße.");
            try
            {
                using (var stream = new MemoryStream(encoded, false))
                using (var reader = new BinaryReader(stream))
                {
                    var game = ReadState(reader);
                    Require(stream.Position == stream.Length);
                    return game;
                }
            }
            catch (EndOfStreamException e) { throw new InvalidDataException("Unvollständiger Wirtschaftszustand.", e); }
            catch (ArgumentException e) { throw new InvalidDataException("Ungültige Spieler-ID.", e); }
        }

        static Economy ReadState(BinaryReader reader)
        {
            int schema=ReadRange(reader,1,Schema);
            int seed=schema>=12?reader.ReadInt32():0;
            Require(schema<12 || MotorPlot.IsExpedition(seed));
            var game = new Economy(ReadId(reader),3,seed);
            game.LoadedSchema=schema;
            game.accounts.Clear();
            game.finalHeatOwners=0;
            game.online.Clear();
            game.WorkshopMoney = ReadBalance(reader);
            game.sharedUpgrades = ReadUpgrades(reader, true, schema);
            game.BoostCharges = ReadRange(reader, 0, 3);
            game.BoostRemainingMs = ReadRange(reader, 0, 40000);
            game.millisecondCarry = ReadRange(reader, 0, 999);
            game.nextBatchId = reader.ReadInt64();
            Require(game.nextBatchId >= 1 && game.nextBatchId < long.MaxValue - MaxBatches);
            int count = ReadRange(reader, 1, MaxAccounts);
            for (int i = 0; i < count; i++)
            {
                var player = new PlayerAccount(ReadId(reader), game);
                Require(!game.accounts.ContainsKey(player.Id));
                player.Money = ReadBalance(reader);
                player.LastAction = reader.ReadInt64();
                Require(player.LastAction >= 0);
                player.Upgrades = ReadUpgrades(reader, false, schema);
                for (int m = 0; m < MaterialCount; m++) player.Cargo[m] = ReadRange(reader, 0, MaxCargo);
                if(schema>=5) player.Blade=ReadBlade(reader);
                game.accounts.Add(player.Id, player);
            }
            count = ReadRange(reader, 1, MaxPlayers);
            for (int i = 0; i < count; i++)
            {
                string id = ReadId(reader);
                Require(game.accounts.ContainsKey(id) && game.online.Add(id));
            }
            Require(game.online.Contains(game.HostId));
            count = ReadRange(reader, 0, MaxFinds);
            for (int i = 0; i < count; i++)
            {
                int id = reader.ReadInt32();
                var kind = (FindKind)reader.ReadByte();
                Require(id >= 0 && !game.Found(id) && kind <= (schema>=4?FindKind.Treasure:FindKind.Chest));
                game.finds.Add(id, kind);
                if(kind==FindKind.Treasure)
                {
                    int prize=reader.ReadSByte();
                    var offer=ShopCatalog.Find((UpgradeId)prize);
                    Require(IsTreasureId(id) && (prize>=FullPurse && prize<=Slag || offer!=null && !offer.Shared && !offer.Expert));
                    game.treasureResults.Add(id,prize);
                }
                if (kind == FindKind.Secret) game.secretCapacity+=4;
            }
            foreach (var player in game.accounts.Values)
            {
                player.SecretCapacity = game.secretCapacity;
                Require(player.Inventory <= player.Capacity);
            }
            count = ReadRange(reader, 0, MaxBatches);
            long lastId = 0;
            for (int i = 0; i < count; i++)
            {
                var batch = new Batch();
                batch.Id = reader.ReadInt64();
                Require(batch.Id > lastId && batch.Id < game.nextBatchId);
                lastId = batch.Id;
                batch.Material = ReadRange(reader, 0, MaterialCount - 1);
                batch.Remaining = ReadRange(reader, 1, MaxCargo);
                batch.Recipients = new string[ReadRange(reader, 1, MaxPlayers)];
                string previous = null;
                for (int j = 0; j < batch.Recipients.Length; j++)
                {
                    string id = ReadId(reader);
                    Require(game.accounts.ContainsKey(id) && String.CompareOrdinal(previous, id) < 0);
                    batch.Recipients[j] = id;
                    previous = id;
                }
                game.Queued += batch.Remaining;
                Require(game.Queued <= MaxPlayers * MaxCargo*7);
                game.batches.Enqueue(batch);
            }
            Require(game.Queued != 0 || game.millisecondCarry == 0);
            if(schema>=2)
            {
                game.BuildStage=ReadRange(reader,0,6);
                if(schema>=3) game.preservedMidgame=ReadRangeByte(reader);
                for(int i=0;i<MaterialCount;i++)
                {
                    game.extracted[i]=reader.ReadInt64();
                    Require(game.extracted[i]>=0 && game.extracted[i]<=1000000000L*Wu);
                }
                game.Completed=ReadRangeByte(reader);
                Require(!game.Completed || game.Phase==5);
                for(int slot=0;slot<game.pads.Length;slot++)
                {
                    var pad=game.pads[slot]; pad.Placed=ReadRangeByte(reader);
                    if(!pad.Placed) continue;
                    Require(slot<game.PadLimit);
                    pad.Xcm=reader.ReadInt32(); pad.Ycm=reader.ReadInt32(); pad.Zcm=reader.ReadInt32(); pad.Face=reader.ReadInt32();
                    Require(game.ValidMount(pad.Xcm,pad.Ycm,pad.Zcm,pad.Face));
                    for(int i=0;i<MaterialCount;i++) pad.Cargo[i]=ReadRange(reader,0,game.PadCapacity);
                    Require(pad.Stored<=game.PadCapacity);
                }
                ulong lockedUpgrades=0;
                foreach(var offer in ShopCatalog.All)
                    if(!game.Researched(offer) || offer.MinimumStage>Math.Max(3,game.BuildStage))
                        lockedUpgrades|=ShopCatalog.Flag(offer.Id);
                if(lockedUpgrades!=0)
                {
                    Require((game.sharedUpgrades&lockedUpgrades)==0);
                    foreach(var player in game.accounts.Values) Require((player.Upgrades&lockedUpgrades)==0);
                }
            }
            else
            {
                // Legacy saves did not record sold wax. Count outstanding material exactly once.
                foreach(var player in game.accounts.Values)
                    for(int i=0;i<MaterialCount;i++) game.extracted[i]+=player.Cargo[i];
                foreach(var batch in game.batches) game.extracted[batch.Material]+=batch.Remaining;
            }
            if(schema>=5) game.LastCasting=ReadBlade(reader);
            if(schema>=6)
            {
                game.ReadCasino(reader);
                game.ReadWicks(reader);
                game.ReadFinds(reader);
            }
            if(schema>=7) game.ReadOrders(reader);
            if(schema>=8) game.ReadRush(reader);
            if(schema>=9)
                foreach(var pad in game.pads)
                    Require(pad.ReadRoute(reader) && (!pad.Driving || game.BuildStage>=6));
            if(schema>=10)
                for(int i=0;i<BeaconDesign.Count;i++)
                {
                    game.beacons[i]=reader.ReadUInt64();
                    Require(game.beacons[i]==0 || game.Lantern(i).Valid && game.MayCast(i));
                }
            Require(schema<12 || game.BuildStage>=6);
            if(schema>=11) game.ReadMotors(reader);
            return game;
        }

        static BladeProfile ReadBlade(BinaryReader reader)
        {
            int bits=reader.ReadInt32();
            Require(BladeProfile.IsValid(bits));
            return new BladeProfile(bits);
        }

        static bool ReadRangeByte(BinaryReader reader)
        {
            byte value=reader.ReadByte();
            Require(value<=1); return value!=0;
        }

        internal void RestoreHostSession()
        {
            // Peers which were in a batch stay eligible. Only live connections receive future shares.
            online.Clear();
            online.Add(HostId);
            foreach(var m in motors) if(m.Pilot!=null) m.Detach();
        }

        static ulong ReadUpgrades(BinaryReader reader, bool shared,int schema)
        {
            ulong flags = schema==1 ? reader.ReadUInt32() : reader.ReadUInt64();
            ulong allowed = 0;
            foreach (var offer in ShopCatalog.All)
                if (offer.Shared == shared && (schema>=2 || offer.MinimumStage==3) && (schema>=8 || offer.MinimumStage<6))
                    allowed |= ShopCatalog.Flag(offer.Id);
            Require((flags & ~allowed) == 0);
            foreach (var offer in ShopCatalog.All)
                if ((flags & ShopCatalog.Flag(offer.Id)) != 0 && offer.Prerequisite != UpgradeId.None)
                    Require((flags & ShopCatalog.Flag(offer.Prerequisite)) != 0);
            return flags;
        }

        static long ReadBalance(BinaryReader reader)
        {
            long value = reader.ReadInt64();
            Require(value >= 0 && value <= 1000000000L * Coin);
            return value;
        }

        static void WriteId(BinaryWriter writer, string id)
        {
            // Valid IDs are 1–96 ASCII bytes, so the writer's length prefix is always one byte.
            writer.Write(id);
        }

        static string ReadId(BinaryReader reader)
        {
            int length = reader.ReadByte();
            Require(length > 0 && length <= 96);
            byte[] bytes = reader.ReadBytes(length);
            Require(bytes.Length == length);
            string id = Encoding.ASCII.GetString(bytes);
            ValidateId(id);
            return id;
        }

        static int ReadRange(BinaryReader reader, int minimum, int maximum)
        {
            int value = reader.ReadInt32();
            Require(value >= minimum && value <= maximum);
            return value;
        }

        internal static void Require(bool valid)
        {
            if (!valid) throw new InvalidDataException("Ungültiger Wirtschaftszustand.");
        }
    }
}
