using System;
using System.IO;

namespace WaxMaxing.Domain
{
    public sealed partial class Economy
    {
        void WriteMotors(BinaryWriter w)
        {
            w.Write(MotorPool);
            if(!MotorPool) return;
            w.Write(FreightOn); w.Write(FreightSent);
            w.Write(satchels.Count);
            foreach(string id in satchels) { WriteId(w,id); w.Write(WaitingForPickup(id)); }
            int count=0;
            foreach(var pair in purchasePlans) if(!Has(pair.Key,pair.Value)) count++;
            w.Write(count);
            foreach(var pair in purchasePlans)
            {
                if(Has(pair.Key,pair.Value)) continue;
                WriteId(w,pair.Key); w.Write((byte)pair.Value);
            }
            foreach(var m in motors)
            {
                w.Write(m.Raised); w.Write(m.Runs);
                w.Write(m.Gates); w.Write(m.BestStreak);
                foreach(int n in m.Cargo) w.Write(n);
                w.Write(m.X); w.Write(m.Z); w.Write(m.Heading); w.Write(m.Speed);
                w.Write(m.Charge); w.Write(m.Blade); w.Write(m.HardStop); w.Write(m.LiftMs);
                w.Write(m.Pilot!=null);
                if(m.Pilot!=null)
                {
                    WriteId(w,m.Pilot);
                    w.Write(m.Turbo); w.Write(m.Milling); w.Write((byte)m.Runup);
                    w.Write(m.GoldLine);
                    if(m.GoldLine)
                    {
                        w.Write(m.GateX); w.Write(m.GateZ); w.Write(m.GateYaw);
                        w.Write(m.GateMs); w.Write(m.GoldMs); w.Write(m.Streak);
                    }
                }
                w.Write((byte)m.Job);
                if(m.Job==MotorJob.None) continue;
                w.Write(m.Area.Left+m.Area.Width/2);
                w.Write(m.Area.Near+m.Area.Depth/2);
                w.Write(m.Paused); w.Write(m.Stripe); w.Write(m.TurningMs);
            }
            WritePlan(w);
        }

        static float MotorNumber(BinaryReader r,float low,float high)
        {
            float n=r.ReadSingle();
            Require(n>=low && n<=high);
            return n;
        }

        void ReadMotors(BinaryReader r)
        {
            MotorPool=ReadRangeByte(r);
            if(!MotorPool) return;
            Require(FleetAvailable);
            FreightOn=ReadRangeByte(r); FreightSent=r.ReadInt64();
            Require(FreightSent>=0 && FreightSent<=Delivered);
            int count=ReadRange(r,0,Phase>=3?accounts.Count:0);
            for(int i=0;i<count;i++)
            {
                string id=ReadId(r);
                Require(accounts.ContainsKey(id) && satchels.Add(id));
                if(ReadRangeByte(r)) Require(accounts[id].Inventory>0 && remainingBags.Add(id));
            }
            count=ReadRange(r,0,Phase>=3?accounts.Count:0);
            for(int i=0;i<count;i++)
            {
                string id=ReadId(r);
                var goal=(UpgradeId)r.ReadByte();
                Require(goal!=UpgradeId.None && !purchasePlans.ContainsKey(id) && SetPurchasePlan(id,goal));
            }
            long shipped=0;
            foreach(var m in motors)
            {
                bool active=Phase>=m.UnlockPhase;
                m.Raised=r.ReadInt64();
                Require(m.Raised>=0 && m.Raised<=(active?TotalExtracted:0));
                m.Runs=ReadRange(r,0,active?1000000000:0);
                m.Gates=ReadRange(r,0,active?1000000000:0);
                m.BestStreak=ReadRange(r,0,m.Gates);
                for(int i=0;i<MaterialCount;i++) m.Cargo[i]=ReadRange(r,0,m.Capacity);
                Require(m.Stored<=m.Capacity && m.Stored<=m.Raised);
                shipped+=m.Raised-m.Stored;
                m.X=MotorNumber(r,0,100); m.Z=MotorNumber(r,0,60);
                m.Heading=MotorNumber(r,0,360); m.Speed=MotorNumber(r,-16,16);
                m.Charge=ReadRange(r,0,3000); m.Blade=ReadRangeByte(r);
                m.HardStop=ReadRangeByte(r); m.LiftMs=ReadRange(r,0,active?WaxMotor.LiftTime:0);
                if(ReadRangeByte(r))
                {
                    string id=ReadId(r);
                    Require(active && online.Contains(id) && Driving(id)<0);
                    m.Pilot=id; m.LeaseMs=5000;
                    m.Turbo=ReadRangeByte(r); m.Milling=ReadRangeByte(r);
                    m.Runup=r.ReadByte(); Require(m.Runup<=50);
                    m.GoldLine=ReadRangeByte(r);
                    if(m.GoldLine)
                    {
                        m.GateX=MotorNumber(r,0,100); m.GateZ=MotorNumber(r,0,60);
                        m.GateYaw=MotorNumber(r,0,360);
                        m.GateMs=ReadRange(r,0,WaxMotor.GateDuration);
                        m.GoldMs=ReadRange(r,0,WaxMotor.GoldDuration);
                        m.Streak=ReadRange(r,0,m.BestStreak);
                    }
                }
                m.Job=(MotorJob)r.ReadByte();
                if(m.Job==MotorJob.None)
                {
                    Require(m.Pilot!=null || m.Speed==0);
                    continue;
                }
                Require(m.Pilot==null && m.Blade && CanPlan(m.Slot,m.Job));
                int x=ReadRange(r,0,399),z=ReadRange(r,0,239);
                m.Area=Plot(m.Job,x,z);
                Require(m.Area.Left+m.Area.Width/2==x && m.Area.Near+m.Area.Depth/2==z && Overlap(m.Slot,m.Area)<0);
                m.Paused=ReadRangeByte(r);
                m.Stripe=ReadRange(r,0,m.Total-1); m.TurningMs=ReadRange(r,0,1200);
            }
            Require(MotorWax<=TotalExtracted && shipped<=FreightSent);
            ReadPlan(r);
        }
    }
}
