using System;
using System.IO;

namespace WaxMaxing.Domain
{
    public enum PlanStatus : byte { None, Working, Paused, Reached, Stopped, Exhausted }

    // One finite order for the shared fleet. A mask of participating vehicles is
    // separate from the mask of jobs this order actually owns. A hand-assigned
    // route or a player at the controls can never be interrupted by the planner.
    public sealed class ExtractionPlan
    {
        // The extra goal requests a real excavation after stage five. It never
        // grants a core, authorizes purchases or marks a player ready to launch.
        public const int LaunchSite=6;
        public PlanStatus Status { get; internal set; }
        public int Goal { get; internal set; }
        public int Slots { get; internal set; }
        internal int Managed;
        public long Output { get; internal set; }
        public long ElapsedMs { get; internal set; }
        public int Plots { get; internal set; }
        public bool Active { get { return Status==PlanStatus.Working || Status==PlanStatus.Paused; } }
        public bool Research { get { return Goal>=3 && Goal<=LaunchSite; } }
        public bool WithSalvage { get { return Goal==LaunchSite; } }
        public bool Includes(int slot) { return (Slots & (1<<slot))!=0; }
        public bool Assigned(int slot) { return (Managed & (1<<slot))!=0; }
        public static bool Valid(int target)
        { return target==3 || target==4 || target==5 || target==LaunchSite || target==10 || target==25 || target==50; }
        public static int Order(int target,int slots)
        {
            if(!Valid(target) || slots<1 || slots>7) throw new ArgumentOutOfRangeException();
            return (target<<3) | slots;
        }
    }

    public sealed partial class Economy
    {
        public readonly ExtractionPlan Plan=new ExtractionPlan();

        public long PlanTarget(int goal)
        {
            if(!ExtractionPlan.Valid(goal)) return 0;
            return (goal<=ExtractionPlan.LaunchSite?TotalWu[Math.Min(goal,5)]:goal*1000L)*Wu;
        }
        public long PlanSage(int goal)
        { return goal>=3 && goal<=ExtractionPlan.LaunchSite?(long)SampleWu[Math.Min(goal,5)]*Wu:0; }

        // Forecast only the requested mass. Future sample locations, the time
        // to acquire a core and the evacuation of the shaft are not predictable.
        // Split at research and power thresholds so a newly unlocked machine
        // affects the estimate immediately, even after a long, slow opening.
        public int PlanSeconds()
        {
            if(Plan.Status!=PlanStatus.Working || !FreightOn) return -1;
            long total=TotalExtracted,raised=MotorWax;
            long left=PlanTarget(Plan.Goal)-(Plan.Research?total:Plan.Output);
            int stove=FurnaceRate-FleetHeat,phase=Phase;
            double seconds=0;
            while(left>0)
            {
                int grade=GradeAt(raised),rate=0,other=0;
                for(int i=0;i<MotorCount;i++)
                {
                    var m=motors[i];
                    if(m.Paused || m.UnlockPhase>phase) continue;
                    int power=MotorPowerAt(i,phase,grade)*8/10;
                    if(Plan.Assigned(i) || Plan.Includes(i) && m.Pilot==null && m.Job==MotorJob.None) rate+=power;
                    else if(m.Working) other+=power;
                }
                if(rate==0) return -1;
                double available=(stove+FleetHeatAt(phase,grade))*(double)rate/(rate+other);
                long amount=left;
                if(grade<2) amount=Math.Min(amount,(grade==0?FirstGrade:SecondGrade)-raised);
                long next=phase<5?(long)TargetWu(phase+1)*Wu:long.MaxValue;
                if(next>total) amount=Math.Min(amount,next-total);
                seconds+=amount/Math.Min(rate,available);
                total+=amount; raised+=amount; left-=amount;
                if(total==next) phase++;
            }
            return (int)Math.Ceiling(seconds);
        }

        public bool CanStartPlan(int goal,int slots)
        {
            if(!MotorPool || !HasPilot || Plan.Active || !ExtractionPlan.Valid(goal) ||
                goal<=Phase || slots<1 || slots>7) return false;
            if(goal==ExtractionPlan.LaunchSite && (Completed || (slots&4)==0)) return false;
            for(int i=0;i<MotorCount;i++)
                if((slots & (1<<i))!=0 && Phase>=motors[i].UnlockPhase) return true;
            return false;
        }
        bool ManagePlan(int data)
        {
            if(data==0)
            {
                if(!Plan.Active) return false;
                ClosePlan(PlanStatus.Stopped);
                return true;
            }
            int goal=data>>3, slots=data&7;
            if(!CanStartPlan(goal,slots)) return false;
            Plan.Status=PlanStatus.Working;
            Plan.Goal=goal; Plan.Slots=slots; Plan.Managed=0;
            Plan.Plots=0; Plan.Output=Plan.ElapsedMs=0;
            return true;
        }

        bool PausePlan(int data)
        {
            if(!Plan.Active || data>1) return false;
            Plan.Status=data==1?PlanStatus.Paused:PlanStatus.Working;
            for(int i=0;i<MotorCount;i++)
                if(Plan.Assigned(i)) motors[i].Speed=0;
            return true;
        }

        internal bool CheckPlan()
        {
            if(!Plan.Active) return false;
            if(Plan.WithSalvage)
            {
                if(Completed) { ClosePlan(PlanStatus.Reached); return true; }
                if(Phase<5 || Plan.Managed==0) return false;
                // Release the research plots immediately. No further production
                // is required while the player decides whether to buy the core.
                bool released=false;
                for(int i=0;i<MotorCount;i++)
                    if(Plan.Assigned(i) && motors[i].Job==MotorJob.Quarry)
                    {
                        Plan.Managed&=~(1<<i);
                        motors[i].StopJob();
                        released=true;
                    }
                return released;
            }
            if(Plan.Research?Phase<Plan.Goal:Plan.Output<PlanTarget(Plan.Goal)) return false;
            ClosePlan(PlanStatus.Reached);
            return true;
        }

        internal void ClosePlan(PlanStatus reason)
        {
            for(int i=0;i<MotorCount;i++)
                if(Plan.Assigned(i)) motors[i].StopJob();
            Plan.Managed=0;
            Plan.Status=reason;
        }
        internal void FinishRoute(WaxMotor m)
        {
            Plan.Managed&=~(1<<m.Slot);
            m.Runs++; m.StopJob();
        }
        void Withdraw(WaxMotor m)
        {
            if(Plan.WithSalvage && m.Slot==2) { ClosePlan(PlanStatus.Stopped); return; }
            Plan.Managed&=~(1<<m.Slot);
            Plan.Slots&=~(1<<m.Slot);
            m.StopJob();
            bool canContinue=false;
            for(int i=0;i<MotorCount;i++)
                if(Plan.Includes(i) && Phase>=motors[i].UnlockPhase) canContinue=true;
            if(!canContinue) ClosePlan(PlanStatus.Stopped);
        }

        internal bool Dispatch(int slot,int point)
        {
            if(Plan.Status!=PlanStatus.Working || !Plan.Includes(slot) || motors[slot].Busy ||
                motors[slot].Job!=MotorJob.None || !CanPlan(slot,MotorJob.Quarry) ||
                (Plan.WithSalvage && Phase>=5)) return false;
            // A driving host can still let the dispatcher run the other machines.
            var plot=MotorPlot.At(MotorJob.Quarry,point&511,point>>9);
            if(Overlap(slot,plot)>=0 || plot.Overlaps(Landing)) return false;
            AssignJob(motors[slot],MotorJob.Quarry,plot);
            Plan.Managed|=1<<slot;
            Plan.Plots++;
            return true;
        }

        internal bool DispatchSalvage()
        {
            var m=motors[2];
            if(!Plan.WithSalvage || !Plan.Includes(2) || Plan.Status!=PlanStatus.Working ||
                Phase<5 || !CanPlan(2,MotorJob.Salvage) || m.Busy || m.Full || m.Job!=MotorJob.None) return false;
            var plot=Landing;
            if(Overlap(2,plot)>=0) return false;
            AssignJob(m,MotorJob.Salvage,plot);
            Plan.Managed|=4;
            Plan.Plots++;
            return true;
        }

        void WritePlan(BinaryWriter w)
        {
            w.Write((byte)Plan.Status);
            if(Plan.Status==PlanStatus.None) return;
            w.Write((byte)Plan.Goal); w.Write((byte)Plan.Slots); w.Write((byte)Plan.Managed);
            w.Write(Plan.Output); w.Write(Plan.ElapsedMs); w.Write(Plan.Plots);
        }
        void ReadPlan(BinaryReader r)
        {
            Plan.Status=(PlanStatus)r.ReadByte();
            if(Plan.Status==PlanStatus.None) return;
            Require(HasPilot && Plan.Status<=PlanStatus.Exhausted);
            Plan.Goal=r.ReadByte(); Plan.Slots=r.ReadByte(); Plan.Managed=r.ReadByte();
            Require(ExtractionPlan.Valid(Plan.Goal) && Plan.Slots<=7 && (!Plan.Active || Plan.Slots!=0));
            Require((Plan.Managed & ~Plan.Slots)==0 && (Plan.Active || Plan.Managed==0));
            Plan.Output=r.ReadInt64(); Plan.ElapsedMs=r.ReadInt64(); Plan.Plots=ReadRange(r,0,1000000000);
            Require(Plan.ElapsedMs>=0 && Plan.ElapsedMs<=100000000000000L && Plan.Output>=0 &&
                Plan.Output<=MotorWax && (Plan.Research || Plan.Output<=PlanTarget(Plan.Goal)));
            bool canWork=false;
            for(int i=0;i<MotorCount;i++)
            {
                if(Plan.Includes(i) && Phase>=motors[i].UnlockPhase) canWork=true;
                if(Plan.Assigned(i))
                {
                    if(motors[i].Job==MotorJob.Salvage)
                        Require(i==2 && Plan.WithSalvage && Phase==5 && Plan.Managed==4);
                    else Require(motors[i].Job==MotorJob.Quarry &&
                        !motors[i].Area.Overlaps(Landing));
                }
            }
            Require(!Plan.WithSalvage || Plan.Includes(2));
            Require(!Plan.Active || canWork);
        }
    }
}
