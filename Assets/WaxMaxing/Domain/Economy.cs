using System;
using System.Collections.Generic;

namespace WaxMaxing.Domain
{
    public sealed class PlayerAccount
    {
        internal readonly int[] Cargo = new int[Economy.MaterialCount];
        readonly Economy book;
        ulong upgrades;
        internal ulong Upgrades
        {
            get { return upgrades; }
            set
            {
                book.OnUpgradesChanged(upgrades, value);
                upgrades = value;
            }
        }
        internal int SecretCapacity;

        public string Id { get; private set; }
        public long LastAction { get; internal set; }
        public long Money { get; internal set; }
        public BladeProfile Blade { get; internal set; }
        public int Momentum { get; internal set; }
        public int GoldenCuts { get; internal set; }
        public int EdgeBudget(int tool,long ticket)
        {
            int rate=ToolRate(tool);
            int tick=rate/8+(ticket%8<rate%8?1:0);
            return GoldenCuts>0 && tool!=3 ? tick*2 : tick;
        }
        public float EdgeWidth(int tool)
        {
            return WidthScale(tool)*(GoldenCuts>0 && tool!=3 ? 1.42f : 1f);
        }
        public MakerDie Die { get; internal set; }
        public float TravelSpeed { get { return Speed*(Die==MakerDie.Courier && Inventory>=Capacity/2?1.30f:1f); } }
        public float SweepWidth { get { return Die==MakerDie.Fan?1.28f:1f; } }
        public int SweepBudget(int tool) { return Math.Min(18000+2000*HandRank,1800+ToolRate(tool)); }
        public int SunBudget(int tool) { return SweepBudget(tool)*6/5; }
        public int Inventory { get { return Cargo[0] + Cargo[1] + Cargo[2] + Cargo[3]; } }
        internal const int FrameWu=660, MaxBaseWu=660+FrameWu;
        public int Capacity
        {
            get
            {
                int wu = Owns(UpgradeId.HoneyRack) ? 660 : Owns(UpgradeId.Bag6) ? 480 : Owns(UpgradeId.Bag5) ? 280 : Owns(UpgradeId.Bag4) ? 170 :
                    Owns(UpgradeId.Bag3) ? 110 : Owns(UpgradeId.Bag2) ? 70 : Owns(UpgradeId.Bag1) ? 40 : 24;
                if (Owns(UpgradeId.CargoFrame)) wu+=FrameWu;
                return (wu + SecretCapacity) * Economy.Wu;
            }
        }
        public int ToolTier { get { return Owns(UpgradeId.Flame) ? 5 : Owns(UpgradeId.HotTool) ? 4 : Owns(UpgradeId.Lighter) ? 3 : Owns(UpgradeId.Shovel) ? 2 : Owns(UpgradeId.Scraper) ? 1 : 0; } }
        public float Speed { get { return Owns(UpgradeId.Run3) ? 6.5f : Owns(UpgradeId.Run2) ? 6f : Owns(UpgradeId.Run1) ? 5.5f : 5f; } }
        public int Postage { get { return Owns(UpgradeId.MailSpool) ? 60 : Economy.ChargeLimit; } }
        public int RushHits { get { return Owns(UpgradeId.GoldCore) ? 28 : Economy.RushLength; } }
        public float Refuel(float remaining)
        {
            return Owns(UpgradeId.Updraft) ? Math.Min(JetSeconds,remaining+3f) : remaining;
        }
        public float JumpHeight { get { return Owns(UpgradeId.Jump2) ? 1.55f : Owns(UpgradeId.Jump1) ? 1.25f : 1f; } }
        public float JetSeconds { get { return Owns(UpgradeId.Jet3) ? 7 : Owns(UpgradeId.Jet2) ? 5 : Owns(UpgradeId.Jet1) ? 3 : 0; } }
        public int HandRank { get { return Owns(UpgradeId.MasterDrive)?3:Owns(UpgradeId.Flywheel)?2:Owns(UpgradeId.PowerGrip)?1:0; } }
        public static int HandPercent(int rank) { return rank==3?250:rank==2?175:rank==1?135:100; }
        public int ToolRate(int tool) { return ToolRateAt(tool,HandRank); }
        public int ToolRateAt(int tool,int rank)
        {
            return BaseToolRate(tool)*HandPercent(rank)/100;
        }
        int BaseToolRate(int tool)
        {
            int bonus = 350 * EdgeRank;
            switch (tool)
            {
                case 0: return 800 + bonus;
                case 1: return 1150 + bonus;
                case 2: return 2600 + bonus;
                case 4: return 5800 + bonus;
                case 5: return (Owns(UpgradeId.FinalHeat) ? 18000 : Owns(UpgradeId.WideFlame) ? 14000 : 9000) + bonus;
                default: return 0;
            }
        }
        public int Hardness(int tool) { return tool==5 && Owns(UpgradeId.FinalHeat) ? 3 : tool==4 || tool==5 ? 2 : 0; }
        int EdgeRank { get { return Owns(UpgradeId.Edge3) ? 3 : Owns(UpgradeId.Edge2) ? 2 : Owns(UpgradeId.Edge1) ? 1 : 0; } }
        public float ReachBonus { get { return Owns(UpgradeId.Reach3) ? .6f : Owns(UpgradeId.Reach2) ? .4f : Owns(UpgradeId.Reach1) ? .2f : 0; } }
        public float WidthScale(int tool)
        {
            float basis=tool==3 ? 1f+.2f*EdgeRank : tool==5 && Owns(UpgradeId.WideFlame)?1.55f:1f;
            return Math.Min(2f,basis+.15f*HandRank);
        }
        public int ScraperRate { get { return ToolRate(1); } }
        internal bool Owns(UpgradeId id) { return (Upgrades & ShopCatalog.Flag(id)) != 0; }
        internal PlayerAccount(string id, Economy owner) { Id = id; book = owner; }
    }

    public sealed partial class Economy
    {
        // Exact for all four material values, hundredth multipliers, 20/80 split and 1–4 recipients.
        public const long Coin = 150000000L;
        public const int Wu = 1000, MaterialCount = 4, MaxPlayers = 4;
        static readonly int[] MaterialPercent = { 100, 140, 185, 260 };
        readonly SortedDictionary<string, PlayerAccount> accounts = new SortedDictionary<string, PlayerAccount>(StringComparer.Ordinal);
        readonly SortedSet<string> online = new SortedSet<string>(StringComparer.Ordinal);
        readonly SortedDictionary<int, FindKind> finds = new SortedDictionary<int, FindKind>();
        readonly Queue<Batch> batches = new Queue<Batch>();
        ulong sharedUpgrades;
        int millisecondCarry, secretCapacity;
        long nextBatchId = 1;

        sealed class Batch
        {
            public long Id;
            public int Material, Remaining;
            public string[] Recipients;
        }

        public string HostId { get; private set; }
        public long WorkshopMoney { get; private set; }
        public int Queued { get; private set; }
        public int BoostCharges { get; private set; }
        public int BoostRemainingMs { get; private set; }
        public int FurnaceRate { get { return FleetHeat+(Has(HostId,UpgradeId.KilnLine)?90000:0)+(Has(HostId,UpgradeId.FurnaceSpeed3) ? 24000 : Has(HostId,UpgradeId.FurnaceSpeed2) ? 8000 : Has(HostId, UpgradeId.FurnaceSpeed1) ? 2600 : 1400); } }
        public int FurnaceYieldPercent { get { return Has(HostId,UpgradeId.FurnaceYield3) ? 142 : Has(HostId,UpgradeId.FurnaceYield2) ? 128 : Has(HostId, UpgradeId.FurnaceYield1) ? 115 : 100; } }
        public int BufferCapacity
        {
            get
            {
                int total = 0;
                foreach (string id in online) total += accounts[id].Capacity;
                return FleetHeat*12+total * (Has(HostId,UpgradeId.FurnaceBuffer2) ? 7 : Has(HostId, UpgradeId.FurnaceBuffer1) ? 5 : 3);
            }
        }

        internal readonly int ExpeditionSeed;
        public MotorPlot Landing { get { return MotorPlot.Landing(ExpeditionSeed); } }
        public MotorPlot Plot(MotorJob job,int x,int z) { return MotorPlot.At(job,x,z,ExpeditionSeed); }

        public Economy(string hostId,int stage=3) : this(hostId,stage,0) { }
        public Economy(string hostId,int stage,int worldSeed)
        {
            ValidateId(hostId);
            for (int i=0;i<MotorCount;i++) motors[i]=new WaxMotor(i,this);
            ExpeditionSeed=MotorPlot.IsExpedition(worldSeed)?worldSeed:0;
            AdvanceBuild(stage);
            HostId = hostId;
            Join(hostId);
        }

        internal static void ValidateId(string id)
        {
            if (String.IsNullOrEmpty(id) || id.Length > 96) throw new ArgumentException("Ungültige Spieler-ID.");
            foreach (char c in id)
                if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_' || c == '.'))
                    throw new ArgumentException("Ungültige Spieler-ID.");
        }

        public bool Join(string id)
        {
            ValidateId(id);
            if (online.Contains(id)) return true;
            if (online.Count >= MaxPlayers) return false;
            if (!accounts.ContainsKey(id))
            {
                if (accounts.Count >= MaxAccounts) return false;
                var player=new PlayerAccount(id,this) { SecretCapacity=secretCapacity };
                // A profile receives its starting kit only once in this world.
                if(Phase>=2) player.Upgrades=ShopCatalog.Flag(UpgradeId.Scraper)|ShopCatalog.Flag(UpgradeId.Edge1)|
                    ShopCatalog.Flag(UpgradeId.Shovel)|ShopCatalog.Flag(UpgradeId.Bag1);
                if(Phase>=3) player.Upgrades|=ShopCatalog.Flag(UpgradeId.Lighter)|ShopCatalog.Flag(UpgradeId.HotTool);
                accounts.Add(id,player);
            }
            online.Add(id);
            return true;
        }

        public void Leave(string id) { if (id != HostId && online.Remove(id)) ReleaseDriver(id); }
        public bool IsOnline(string id) { return online.Contains(id); }
        public PlayerAccount Get(string id) { return accounts[id]; }
        public BladeProfile LastCasting { get; private set; }

        public bool CastBlade(string id,int bits)
        {
            if(BuildStage<6 || !IsOnline(id) || !BladeProfile.IsValid(bits)) return false;
            var blade=new BladeProfile(bits);
            accounts[id].Blade=blade;
            if(!blade.IsEmpty) LastCasting=blade;
            return true;
        }

        // Called once before dispatch on the authoritative, ordered connection. Persisted on save.
        public bool BeginAction(string id, long sequence)
        {
            if (!online.Contains(id)) return false;
            var account = accounts[id];
            if (sequence <= account.LastAction) return false;
            account.LastAction = sequence;
            return true;
        }

        public int Free(string id)
        {
            var account = accounts[id];
            return account.Capacity - account.Inventory;
        }

        // A cut must be bounded by Free() before it mutates the world, on the same host tick.
        public void CreditWax(string id, int material, int milliWu)
        {
            if (!online.Contains(id) || material < 0 || material >= MaterialCount || milliWu < 0 || milliWu > Free(id))
                throw new ArgumentOutOfRangeException("milliWu", "Unbestätigter oder zu großer Wachsertrag.");
            accounts[id].Cargo[material] += milliWu;
            extracted[material]+=milliWu;
        }

        public int Deposit(string id)
        {
            if (!online.Contains(id) || accounts[id].Inventory == 0) return 0;
            int delivered=QueueWax(accounts[id].Cargo);
            if(accounts[id].Inventory==0) remainingBags.Remove(id);
            return delivered;
        }

        int QueueWax(int[] cargo)
        {
            int capacity = Math.Max(0, BufferCapacity - Queued);
            if (capacity == 0) return 0;
            var recipients = new string[online.Count];
            online.CopyTo(recipients);
            int moved = 0;
            for (int i = 0; i < cargo.Length && moved < capacity; i++)
            {
                int amount = Math.Min(cargo[i], capacity - moved);
                if (amount == 0) continue;
                if (batches.Count >= MaxBatches) break;
                batches.Enqueue(new Batch { Id = nextBatchId++, Recipients = recipients, Material = i, Remaining = amount });
                cargo[i] -= amount;
                moved += amount;
            }
            Queued += moved;
            Deliver(moved);
            return moved;
        }

        public bool Has(string id, UpgradeId upgrade)
        {
            var offer = ShopCatalog.Find(upgrade);
            return offer != null && (offer.Shared ? (sharedUpgrades & ShopCatalog.Flag(upgrade)) != 0 : accounts[id].Owns(upgrade));
        }

        public PurchaseState PurchaseStatus(string id, UpgradeId upgrade)
        {
            var offer = ShopCatalog.Find(upgrade);
            if (offer == null || !online.Contains(id)) return PurchaseState.Unavailable;
            if (offer.MinimumStage > BuildStage) return PurchaseState.Research;
            var research = ResearchStatus(offer);
            if (research != PurchaseState.Ready) return research;
            if (Has(id, upgrade)) return PurchaseState.Owned;
            if (offer.Prerequisite != UpgradeId.None && !Has(id, offer.Prerequisite))
                return PurchaseState.Prerequisite;
            if (offer.Shared && id != HostId) return PurchaseState.Suggest;
            long balance = offer.Shared ? WorkshopMoney : accounts[id].Money;
            return balance < offer.Price * Coin ? PurchaseState.Funds : PurchaseState.Ready;
        }

        public string LockedReason(string id, UpgradeId upgrade)
        {
            var offer=ShopCatalog.Find(upgrade);
            switch(PurchaseStatus(id,upgrade))
            {
                case PurchaseState.Ready: return "";
                case PurchaseState.Owned: return "Gekauft";
                case PurchaseState.Research:
                    if(offer.MinimumStage>BuildStage) return "In dieser Version nicht verfügbar";
                    return (PlanPhase(offer)>Phase+1?"Ab Stufe "+PlanPhase(offer)+" · ":"")+ResearchHint;
                case PurchaseState.Blueprint: return "Noch "+MissingBlueprintWu(offer)+" WU bis zum Bauplan";
                case PurchaseState.Prerequisite: return "Benötigt " + ShopCatalog.Find(offer.Prerequisite).Name;
                case PurchaseState.Suggest: return "Der Host kauft für die Werkstatt";
                case PurchaseState.Funds: return "Münzen fehlen";
                default: return "Nicht verfügbar";
            }
        }

        public bool Buy(string id, UpgradeId upgrade)
        {
            if (PurchaseStatus(id, upgrade) != PurchaseState.Ready) return false;
            var offer = ShopCatalog.Find(upgrade);
            if (offer.Shared)
            {
                WorkshopMoney -= offer.Price * Coin;
                if (upgrade==UpgradeId.DeepMill)
                    foreach (var motor in motors) motor.ExtendSeries();
                sharedUpgrades |= ShopCatalog.Flag(upgrade);
            }
            else
            {
                accounts[id].Money -= offer.Price * Coin;
                accounts[id].Upgrades |= ShopCatalog.Flag(upgrade);
            }
            return true;
        }

        public bool Donate(string id, int wholeCoins)
        {
            if (!online.Contains(id) || wholeCoins <= 0) return false;
            long value = Coin * wholeCoins;
            var account = accounts[id];
            if (value > account.Money) return false;
            WorkshopMoney += value;
            account.Money -= value;
            return true;
        }

        public bool Found(int findId) { return finds.ContainsKey(findId); }

        // Spatial eligibility and the find's identity/kind are established by the host.
        public bool Claim(string id, int findId, FindKind kind)
        {
            if (!online.Contains(id) || findId < 0 || finds.Count >= MaxFinds || finds.ContainsKey(findId) ||
                kind < FindKind.Coins || kind > FindKind.Chest) return false;
            if (kind == FindKind.Boost && BoostCharges >= 3) return false;
            if (kind == FindKind.Secret)
            {
                secretCapacity += 4;
                foreach (var player in accounts.Values) player.SecretCapacity = secretCapacity;
            }
            if (kind == FindKind.Boost || kind == FindKind.Chest) BoostCharges = Math.Min(3, BoostCharges + 1);
            if (kind == FindKind.Coins || kind == FindKind.Chest)
            {
                long share = (kind == FindKind.Chest ? 18 : 14) * Coin / online.Count;
                foreach (var player in online) accounts[player].Money += share;
            }
            finds.Add(findId, kind);
            return true;
        }

        public bool ActivateBoost()
        {
            if (BoostCharges <= 0 || Queued <= 0 || BoostRemainingMs >= 40000) return false;
            BoostCharges--;
            BoostRemainingMs = Math.Min(40000, BoostRemainingMs + 20000);
            return true;
        }

        static long MeltValue(int amount,int material,int yieldPercent)
        {
            return amount*(Coin/(Wu*100*100))*MaterialPercent[material]*yieldPercent;
        }

        internal long CargoWages(PlayerAccount account)
        {
            if(!online.Contains(account.Id)) return 0;
            long total=0;
            int yieldPercent=FurnaceYieldPercent;
            for(int i=0;i<account.Cargo.Length;i++)
            {
                long earned=MeltValue(account.Cargo[i],i,yieldPercent);
                total+=(earned-earned/5)/online.Count;
            }
            return total;
        }

        // A guest who arrived after a batch was deposited has no share in it.
        // The guide uses the same fixed-point arithmetic and recipients as Tick.
        internal long PendingWages(string id)
        {
            long total=0;
            int yieldPercent=FurnaceYieldPercent;
            foreach(var batch in batches)
            {
                if(Array.IndexOf(batch.Recipients,id)<0) continue;
                long earned=MeltValue(batch.Remaining,batch.Material,yieldPercent);
                total+=(earned-earned/5)/batch.Recipients.Length;
            }
            return total;
        }

        public void Tick(int milliseconds)
        {
            if (milliseconds < 0) throw new ArgumentOutOfRangeException("milliseconds");
            int boosted = Math.Min(milliseconds, BoostRemainingMs);
            BoostRemainingMs -= boosted;
            if (Queued == 0 || milliseconds == 0) return;
            long budget = ((long)milliseconds + boosted) * FurnaceRate + millisecondCarry;
            int work = (int)Math.Min(Queued, budget / 1000);
            millisecondCarry = (int)(budget % 1000);
            int yieldPercent = FurnaceYieldPercent;
            while (work > 0)
            {
                var batch = batches.Peek();
                int consumed = Math.Min(work, batch.Remaining);
                long earned = MeltValue(consumed,batch.Material,yieldPercent);
                long workshop = earned / 5;
                WorkshopMoney += workshop;
                long personal = (earned - workshop) / batch.Recipients.Length;
                foreach (var player in batch.Recipients) accounts[player].Money += personal;
                work -= consumed;
                batch.Remaining -= consumed;
                Queued -= consumed;
                if (batch.Remaining == 0) batches.Dequeue();
            }
            if (Queued == 0) millisecondCarry = 0;
        }
    }
}
