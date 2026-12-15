using System;
using System.IO;

namespace WaxMaxing.Domain
{
    public enum MakerDie : byte { Fan, Flywheel, Courier }
    public enum OrderLine : byte { Delivery, Sweep, Bloom }

    // A single confirmed cut can include one plate in addition to the tool budget.
    public static class CutLimits
    {
        public const int PlateCells=28, Roll=30000;
        public const int Receipt=Roll+PlateCells*byte.MaxValue;
    }

    // Transient technique, earned by actually cutting across fresh surfaces.
    // A turn at the end of a pass may briefly hold still without breaking it.
    public static class RollingPass
    {
        public const int Threshold=8, Released=9;
        public const float FullTime=3.1f, Window=.62f;
        public static int Advance(int prior,float age,bool lateral,bool sameTool)
        {
            if(!sameTool || age<0) return 0;
            if(prior==Threshold && age<=FullTime) return Threshold;
            if(age>Window) return 0;
            return lateral?Math.Min(Threshold,prior+1):Math.Max(0,prior-1);
        }
        public static int Budget(int ordinary)
        {
            return Math.Min(CutLimits.Roll,ordinary+ordinary*2/3);
        }
    }

    // One shared order book per quarry. Each completed row pays exactly once, inside the
    // transaction that crossed its threshold. Loading, UI effects and reconnects never pay.
    public sealed partial class Economy
    {
        public const int GroveCount=24, BlossomsPerGrove=3, ChargeLimit=100;
        readonly byte[] picked=new byte[GroveCount];
        public long Delivered { get; private set; }
        public int Sweeps { get; private set; }
        public int Blossoms { get; private set; }
        public int Stamps { get; private set; }

        static readonly int[][] Targets={
            new[]{12,60,180,500,1200,2600,5000,9000,15000,24000,36000,52000,72000,100000},
            new[]{1,5,12,25,50,100,180,300,480,750,1100,1600,2300,3200},
            new[]{3,6,12,18,24,33,42,51,60,66,72}
        };
        static readonly int[][] Purses={
            new[]{4,7,12,24,46,74,115,170,250,360,480,600,850,1200},
            new[]{3,5,9,15,24,45,75,120,190,270,380,530,750,1000},
            new[]{5,9,18,27,42,70,100,150,225,360,500}
        };
        public int Progress(OrderLine line)
        {
            return line==OrderLine.Delivery?(int)(Delivered/Wu):line==OrderLine.Sweep?Sweeps:Blossoms;
        }
        public int Tier(OrderLine line)
        {
            int value=Progress(line),i=0;
            var limits=Targets[(int)line];
            while(i<limits.Length && value>=limits[i]) i++;
            return i;
        }
        public int Target(OrderLine line)
        {
            var limits=Targets[(int)line];
            return limits[Math.Min(Tier(line),limits.Length-1)];
        }
        public int Reward(OrderLine line)
        {
            int i=Tier(line);
            var amounts=Purses[(int)line];
            return i<amounts.Length?amounts[i]:0;
        }
        public static int UnlockCost(MakerDie die)
        {
            return die==MakerDie.Fan?0:die==MakerDie.Flywheel?2:5;
        }
        public bool ChooseDie(string id,MakerDie die)
        {
            if(BuildStage<6 || !IsOnline(id) || die>MakerDie.Courier || Stamps<UnlockCost(die)) return false;
            accounts[id].Die=die;
            return true;
        }

        void Settle(OrderLine line,int previous)
        {
            int next=Tier(line);
            if(next<=previous) return;
            long coins=0;
            for(int i=previous;i<next;i++) coins+=Purses[(int)line][i];
            long share=coins*Coin/online.Count;
            foreach(string id in online) accounts[id].Money+=share;
            Stamps+=next-previous;
        }
        // Only a successful transfer to the furnace advances the delivery book.
        void Deliver(int amount)
        {
            if(amount<=0 || BuildStage<6) return;
            int before=Tier(OrderLine.Delivery);
            Delivered+=amount;
            Settle(OrderLine.Delivery,before);
        }
        public int Picked(int grove) { return picked[grove]; }
        public int PickBlossoms(string id,int grove,int mask)
        {
            if(BuildStage<6 || !IsOnline(id) || (uint)grove>=GroveCount || mask<1 || mask>7) return 0;
            int fresh=mask & ~picked[grove];
            if(fresh==0) return 0;
            int before=Tier(OrderLine.Bloom);
            picked[grove]|=(byte)fresh;
            int count=BitCount(fresh);
            Blossoms+=count;
            Charge(id,18*count);
            Settle(OrderLine.Bloom,before);
            return fresh;
        }
        static int BitCount(int bits) { return (bits&1)+((bits>>1)&1)+((bits>>2)&1); }
        void Charge(string id,int amount)
        {
            var player=accounts[id];
            player.Momentum=Math.Min(ChargeLimit,player.Momentum+amount);
        }
        // Bounded by actual removed mass. A continuous lateral stroke builds faster than
        // holding the tool still. Heat-only pulses and automated tools never build charge.
        public void WindUp(string id,int removed,int budget,bool lateral)
        {
            if(BuildStage<6 || !IsOnline(id) || removed<=0 || budget<=0) return;
            int gain=(lateral?6:3)+(accounts[id].Die==MakerDie.Flywheel?2:0);
            Charge(id,(int)Math.Max(1L,(long)gain*Math.Min(removed,budget)/budget));
        }
        public bool CanSweep(string id)
        {
            return BuildStage>=6 && IsOnline(id) && accounts[id].Momentum==ChargeLimit;
        }
        public const int SoloCatch=36, TeamCatch=27;
        public const int StreakGoal=3, RushLength=16, RushCapacity=48;
        public int GoldThreads { get; private set; }
        // This is invoked only on the host after consuming a short-lived target
        // through a confirmed cut. It never credits material or pays money.
        internal bool CatchCurl(string maker,string cutter,bool inWorkshop=true)
        {
            if(BuildStage<6 || !IsOnline(maker) || !IsOnline(cutter)) return false;
            if(CanSweep(maker) && CanSweep(cutter)) return false;
            if(maker==cutter) Charge(cutter,SoloCatch);
            else { Charge(cutter,TeamCatch); Charge(maker,TeamCatch); }
            if(inWorkshop && ++GoldThreads==StreakGoal)
            {
                GoldThreads=0;
                foreach(string id in online)
                    accounts[id].GoldenCuts=Math.Min(RushCapacity,accounts[id].GoldenCuts+accounts[id].RushHits);
            }
            return true;
        }
        // A charge expands the allowed physical stroke. It pays no invented wax.
        // Misses, heating and raking leave the charge for another normal stroke.
        internal void SpendGoldenCut(string id,int removed,bool fan)
        {
            if(!fan && removed>0 && IsOnline(id) && accounts[id].GoldenCuts>0) accounts[id].GoldenCuts--;
        }
        internal void WriteRush(BinaryWriter w)
        {
            w.Write((byte)GoldThreads);
            foreach(var p in accounts.Values) w.Write((byte)p.GoldenCuts);
        }
        internal void ReadRush(BinaryReader r)
        {
            GoldThreads=r.ReadByte();
            Require(GoldThreads<StreakGoal);
            foreach(var p in accounts.Values)
            {
                p.GoldenCuts=r.ReadByte();
                Require(p.GoldenCuts<=RushCapacity);
            }
        }
        public bool SpendSweep(string id,bool roll=false)
        {
            if(!CanSweep(id)) return false;
            accounts[id].Momentum=roll && accounts[id].Owns(UpgradeId.TwinRoller)?60:0;
            int before=Tier(OrderLine.Sweep);
            Sweeps++;
            Settle(OrderLine.Sweep,before);
            return true;
        }

        public const int FreightStamps=5, PadFreightStamps=10;
        bool FitsParcel(int[] cargo,int weight)
        {
            if(weight<=0 || BufferCapacity-Queued<weight) return false;
            int batchesNeeded=0;
            for(int i=0;i<MaterialCount;i++) if(cargo[i]>0) batchesNeeded++;
            return batches.Count+batchesNeeded<=MaxBatches;
        }

        bool CanShip(string id)
        {
            return BuildStage>=6 && IsOnline(id) && accounts[id].Momentum>=accounts[id].Postage;
        }
        public int PadDispatchAmount(string id,int slot)
        {
            int ignored;
            return PadDispatchAmount(id,slot,out ignored);
        }
        public int PadDispatchAmount(string id,int slot,out int mask)
        {
            mask=0;
            int limit=PadLimit;
            if(Stamps<PadFreightStamps || slot<0 || slot>=limit || !CanShip(id)) return 0;
            // Always load the selected press first. Each extra parcel remains
            // intact when its contents would exceed the available queue slots.
            int weight=0,kinds=0,space=BufferCapacity-Queued,threshold=PadCapacity/4;
            if(!Has(HostId,UpgradeId.FreightHook)) limit=1;
            for(int step=0;step<limit;step++)
            {
                int n=(slot+step)%PadLimit;
                var pad=pads[n];
                int amount=pad.Stored;
                if(!pad.Placed || amount<threshold || amount>space-weight)
                {
                    if(step==0) return 0;
                    continue;
                }
                int combined=kinds;
                for(int m=0;m<MaterialCount;m++) if(pad.Cargo[m]>0) combined|=1<<m;
                int count=0;
                for(int k=combined;k!=0;k>>=1) count+=k&1;
                if(batches.Count+count>MaxBatches)
                {
                    if(step==0) return 0;
                    continue;
                }
                kinds=combined; weight+=amount; mask|=1<<n;
            }
            return weight;
        }
        public int DispatchPad(string id,int slot)
        {
            int mask;
            if(PadDispatchAmount(id,slot,out mask)==0) return 0;
            // Pad output already counted towards extraction when the press cut it.
            // Never route it through a worker's bag or credit it a second time.
            var cargo=new int[MaterialCount];
            for(int i=0;i<pads.Length;i++) if((mask&(1<<i))!=0)
                for(int m=0;m<MaterialCount;m++) cargo[m]+=pads[i].Cargo[m];
            int moved=QueueWax(cargo);
            if(moved>0)
            {
                for(int i=0;i<pads.Length;i++) if((mask&(1<<i))!=0)
                    Array.Clear(pads[i].Cargo,0,MaterialCount);
                accounts[id].Momentum-=accounts[id].Postage;
            }
            return moved;
        }

        public int DispatchAmount(string id)
        {
            if(Stamps<FreightStamps || !CanShip(id)) return 0;
            var a=accounts[id];
            // A whole parcel or nothing. Never use a full charge to send the last
            // few grams that fit in a nearly full furnace buffer.
            return a.Inventory>=a.Capacity/2 && FitsParcel(a.Cargo,a.Inventory)?a.Inventory:0;
        }
        public int Dispatch(string id)
        {
            int accepted=DispatchAmount(id);
            if(accepted==0) return 0;
            int moved=Deposit(id);
            if(moved>0) accounts[id].Momentum-=accounts[id].Postage;
            return moved;
        }

        internal void WriteOrders(BinaryWriter w)
        {
            w.Write(Delivered);
            w.Write(Sweeps);
            w.Write(picked);
            // The account dictionary is ordered by ordinal player ID, as in the main ledger.
            foreach(var p in accounts.Values) { w.Write((byte)p.Momentum); w.Write((byte)p.Die); }
        }
        internal void ReadOrders(BinaryReader r)
        {
            Delivered=r.ReadInt64();
            Require(Delivered>=0 && Delivered<=1000000000L*Wu);
            Sweeps=ReadRange(r,0,1000000000);
            for(int i=0;i<picked.Length;i++)
            {
                picked[i]=r.ReadByte();
                Require(picked[i]<8);
                Blossoms+=BitCount(picked[i]);
            }
            Stamps=Tier(OrderLine.Delivery)+Tier(OrderLine.Sweep)+Tier(OrderLine.Bloom);
            foreach(var p in accounts.Values)
            {
                p.Momentum=r.ReadByte();
                p.Die=(MakerDie)r.ReadByte();
                Require(p.Momentum<=ChargeLimit && p.Die<=MakerDie.Courier && UnlockCost(p.Die)<=Stamps);
            }
        }
    }
}
