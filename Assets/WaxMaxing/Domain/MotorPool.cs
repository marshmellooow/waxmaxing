using System;
using System.Collections.Generic;

namespace WaxMaxing.Domain
{
    public sealed partial class Economy
    {
        public const int MotorCount=3;
        readonly WaxMotor[] motors=new WaxMotor[MotorCount];
        readonly SortedSet<string> satchels=new SortedSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> remainingBags=new HashSet<string>(StringComparer.Ordinal);
        public bool MotorPool { get; private set; }
        public bool FreightOn { get; private set; }
        public long FreightSent { get; private set; }
        public long MotorWax { get { return motors[0].Raised+motors[1].Raised+motors[2].Raised; } }
        public const int PilotWu=600;
        public long PilotRemainingWu { get { return Phase>=3?0:Math.Max(0L,PilotWu-MotorWax/Wu); } }
        public bool HasPilot { get { return Phase>=2 && PilotRemainingWu==0; } }
        const long FirstGrade=6000L*Wu,SecondGrade=24000L*Wu;
        static int GradeAt(long amount) { return amount>=SecondGrade?2:amount>=FirstGrade?1:0; }
        public int FleetGrade { get { return GradeAt(MotorWax); } }
        public bool FleetAvailable { get { return BuildStage>=6 && Phase>=1; } }
        public WaxMotor Motor(int slot) { return motors[slot]; }
        public int Driving(string id)
        {
            if(id!=null && MotorPool)
                for(int i=0;i<MotorCount;i++) if(motors[i].Pilot==id) return i;
            return -1;
        }
        public int MotorPower(int slot) { return MotorPowerAt(slot,Phase,FleetGrade); }
        public int PilotPower(int slot) { return MotorPower(slot)*8/10; }
        static int MotorPowerAt(int slot,int phase,int grade)
        {
            if(slot==0 && phase==1) return 10000;
            return (slot==0?38:slot==1?58:84)*(100+15*grade)*10;
        }
        // The extra crucible has its own hopper. Existing furnace improvements,
        // multipliers and the normal recipient ledger still apply to every batch.
        static int FleetHeatAt(int phase,int grade)
        { return phase==1?10000:(phase>=4?82:phase>=3?56:30)*(100+15*grade)*10; }
        public int FleetHeat { get { return !MotorPool?0:FleetHeatAt(Phase,FleetGrade); } }
        public bool AutoSatchel(string id) { return satchels.Contains(id); }
        public bool WaitingForPickup(string id)
        { return AutoSatchel(id) && accounts[id].Inventory>0 && remainingBags.Contains(id); }
        internal int FreightSources { get { return MotorCount+4+(satchels.Count==0?0:online.Count); } }
        public int Overlap(int except,MotorPlot area)
        {
            foreach(var m in motors)
                if(m.Slot!=except && m.Job!=MotorJob.None && area.Overlaps(m.Area)) return m.Slot;
            return -1;
        }

        public bool CanPlan(int slot,MotorJob job)
        {
            if(!FleetAvailable || slot<0 || slot>=MotorCount || Phase<motors[slot].UnlockPhase) return false;
            switch(job)
            {
                case MotorJob.Skim:
                case MotorJob.Quarry: return HasPilot;
                case MotorJob.Series: return Phase>=4;
                case MotorJob.Salvage: return slot==2 && FinaleUnlocked;
            }
            return false;
        }
        internal void ReleaseDriver(string id)
        {
            int slot=Driving(id);
            if(slot>=0) motors[slot].Detach();
        }
        public bool Operate(string id,int bits)
        {
            int slot=MotorCommand.Slot(bits), data=bits>>7;
            MotorAction action=MotorCommand.Action(bits);
            if(!FleetAvailable || !online.Contains(id) || slot>=MotorCount || data<0 || data>0x3ffff) return false;
            WaxMotor m=motors[slot];
            if(Phase<m.UnlockPhase) return false;
            if(action==MotorAction.Commission)
            {
                if(MotorPool || slot!=0 || data!=0) return false;
                MotorPool=FreightOn=true;
                return true;
            }
            if(!MotorPool) return false;
            if(action==MotorAction.Plan)
                return slot==0 && id==HostId && ManagePlan(data);
            if(action==MotorAction.PlanPause)
                return slot==0 && id==HostId && PausePlan(data);
            if(action==MotorAction.Purchase)
                return slot==0 && Phase>=3 && SetPurchasePlan(id,(UpgradeId)data);
            if(action==MotorAction.Freight || action==MotorAction.Satchel)
            {
                if(data>1 || slot!=0) return false;
                if(action==MotorAction.Freight)
                {
                    if(id!=HostId) return false;
                    FreightOn=data!=0;
                }
                else
                {
                    if(Phase<3) return false;
                    if(data==0) { satchels.Remove(id); remainingBags.Remove(id); }
                    else satchels.Add(id);
                }
                return true;
            }
            if(m.Pilot!=null && m.Pilot!=id) return false;
            if(action==MotorAction.Input)
            {
                if(m.Pilot!=id || (data&255)>200 || ((data>>8)&255)>200) return false;
                m.Throttle=(data&255)-100; m.Steer=((data>>8)&255)-100;
                m.Push=(data&65536)!=0; m.Drill=(data&131072)!=0; m.LeaseMs=5000;
                return true;
            }
            if(action==MotorAction.Unload)
                return data==0 && Ship(m.Cargo)>0;
            if(action==MotorAction.LetGo)
            {
                if(m.Pilot!=id || data!=0) return false;
                m.Detach(); return true;
            }
            if(action==MotorAction.Blade)
            {
                if(m.Pilot!=id || data>1) return false;
                m.Blade=data!=0; return true;
            }
            if(action==MotorAction.GoldLine)
            {
                if(m.Pilot!=id || data>1 || m.GoldLine==(data!=0)) return false;
                m.ResetLine(data!=0); return true;
            }
            if(m.Pilot!=null || Driving(id)>=0) return false;
            if(action==MotorAction.Pause || action==MotorAction.Cancel)
            {
                if(m.Job==MotorJob.None || data!=0) return false;
                if(Plan.Assigned(slot) && id!=HostId) return false;
                if(action==MotorAction.Cancel && Plan.Assigned(slot)) Withdraw(m);
                else if(action==MotorAction.Cancel) m.StopJob();
                else { m.Paused=!m.Paused; m.Speed=0; }
                return true;
            }
            // Replacing a job requires a separate, explicit cancellation.
            if(m.Job!=MotorJob.None) return false;
            if(action==MotorAction.TakeWheel)
            {
                if(data!=0) return false;
                m.Pilot=id; m.LeaseMs=5000; m.HardStop=false;
                return true;
            }
            int x=data&511,z=data>>9;
            if(x>=400 || z>=240) return false;
            if(action==MotorAction.Deploy)
            {
                m.X=(x+.5f)*.25f; m.Z=(z+.5f)*.25f;
                m.Heading=z>120?180:0; m.LiftMs=WaxMotor.LiftTime; m.HardStop=false;
                return true;
            }
            if(action<MotorAction.Skim || action>MotorAction.Salvage) return false;
            var kind=(MotorJob)(1+(int)action-(int)MotorAction.Skim);
            if(!CanPlan(slot,kind) || (kind==MotorJob.Salvage && data!=0)) return false;
            var plot=Plot(kind,x,z);
            if(Overlap(slot,plot)>=0) return false;
            AssignJob(m,kind,plot);
            return true;
        }

        static void AssignJob(WaxMotor m,MotorJob kind,MotorPlot plot)
        {
            m.Job=kind; m.Area=plot;
            m.HardStop=false; m.Blade=true; m.LiftMs=WaxMotor.LiftTime;
            m.Align();
        }

        // All the debits here go through the same capacity check and payout path
        // as a hand delivery. Any surplus stays in its original container.
        int Ship(int[] cargo)
        {
            int moved=QueueWax(cargo);
            FreightSent+=moved;
            return moved;
        }
        internal int CollectFreight(int first)
        {
            if(!MotorPool || !FreightOn) return 0;
            int sent=0;
            // All sources share one round-robin. A full hopper may split a
            // pickup across intervals, even below the usual 75% bag trigger.
            int sources=FreightSources;
            for(int i=0;i<sources;i++)
            {
                int slot=(i+first)%sources;
                if(slot<MotorCount)
                {
                    var m=motors[slot];
                    if(m.Stored>0) sent+=Ship(m.Cargo);
                }
                else if(slot<MotorCount+4)
                {
                    var pad=pads[slot-MotorCount];
                    if(pad.Placed && pad.Stored>0) sent+=Ship(pad.Cargo);
                }
                else
                {
                    int index=slot-MotorCount-4;
                    foreach(string id in online)
                    {
                        if(index--!=0) continue;
                        var p=accounts[id];
                        if(AutoSatchel(id) && (p.Inventory*4>=p.Capacity*3 || remainingBags.Contains(id)))
                        {
                            sent+=Ship(p.Cargo);
                            if(p.Inventory>0) remainingBags.Add(id); else remainingBags.Remove(id);
                        }
                        break;
                    }
                }
            }
            return sent;
        }

        internal void BookCut(WaxMotor m,int material,int amount)
        {
            if(amount<=0 || amount>m.Capacity-m.Stored) throw new InvalidOperationException("Ungültige Schaberladung.");
            m.Cargo[material]+=amount;
            m.Raised+=amount;
            if(Plan.Assigned(m.Slot)) Plan.Output+=amount;
            extracted[material]+=amount;
        }
    }
}
