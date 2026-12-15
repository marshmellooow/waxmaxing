using System;

namespace WaxMaxing.Domain
{
    // Commands share the normal sequenced, host-authoritative action channel. A client
    // can ask for a plot or move the controls. It can never submit a cut or a yield.
    public enum MotorAction
    {
        Commission, TakeWheel, LetGo, Input, Blade, Unload, Deploy,
        Skim, Quarry, Series, Salvage, Pause, Cancel, Freight, Satchel, Purchase,
        Plan, PlanPause, GoldLine
    }

    public enum MotorJob : byte { None, Skim, Quarry, Series, Salvage }

    public static class MotorCommand
    {
        public static int Make(MotorAction action,int slot=0,int value=0)
        {
            if(slot<0 || slot>=Economy.MotorCount || value<0 || value>0x3ffff)
                throw new ArgumentOutOfRangeException();
            return (int)action | (slot<<5) | (value<<7);
        }
        public static MotorAction Action(int bits) { return (MotorAction)(bits&31); }
        public static int Slot(int bits) { return (bits>>5)&3; }
        public static int Point(int x,int z)
        {
            return Math.Max(0,Math.Min(399,x)) | (Math.Max(0,Math.Min(239,z))<<9);
        }
        public static int Stick(int slot,int gas,int turn,bool boost,bool mill)
        {
            int g=Math.Max(-100,Math.Min(100,gas)), t=Math.Max(-100,Math.Min(100,turn));
            return Make(MotorAction.Input,slot,g+100 | ((t+100)<<8) | (boost?65536:0) | (mill?131072:0));
        }
    }

    // Half-open bounds in quarter-metre cells. Work is divided into one-metre
    // benches. Each successive bench reverses its lanes, avoiding a long return trip.
    public struct MotorPlot
    {
        public readonly int Left,Near,Width,Depth;
        public int Right { get { return Left+Width; } }
        public int Far { get { return Near+Depth; } }
        public MotorPlot(int x,int z,int width,int depth)
        { Left=x; Near=z; Width=width; Depth=depth; }
        public bool Overlaps(MotorPlot other)
        { return Left<other.Right && Right>other.Left && Near<other.Far && Far>other.Near; }

        // D6 basins and all upgraded classic worlds retain their original bay.
        // D7 reserves one of 60 interior sites. Use only integer cell coordinates
        // so the server, map, excavation and saved motor strips always agree.
        public static bool IsExpedition(int seed) { return unchecked((uint)seed>>24)==0xd7; }
        public static MotorPlot Landing(int seed)
        {
            if(!IsExpedition(seed)) return new MotorPlot(0,76,56,48);
            int index=(seed&0xffffff)%60;
            return new MotorPlot(24+32*(index%10),24+28*(index/10),56,48);
        }

        public bool InSalvageCut(int x,int z) { return x>=Left+24 || z>=Near+24; }

        public static MotorPlot At(MotorJob job,int cx,int cz) { return At(job,cx,cz,0); }
        public static MotorPlot At(MotorJob job,int cx,int cz,int seed)
        {
            if(job==MotorJob.Salvage) return Landing(seed);
            int w=job==MotorJob.Series?216:72;
            return new MotorPlot(Math.Max(0,Math.Min(400-w,cx-w/2)),
                Math.Max(0,Math.Min(200,cz-20)),w,40);
        }
    }

    public sealed class WaxMotor
    {
        public readonly int Slot;
        public string Name { get { return Slot==0?"Honigdachs":Slot==1?"Walzenbär":"Tiefenkrabbe"; } }
        public int UnlockPhase { get { return Slot==0?1:2+Slot; } }
        public int Swath { get { return Slot==0?10:Slot==1?14:20; } }
        public int Capacity { get { return (Slot==0?240:Slot==1?420:720)*Economy.Wu; } }
        public float MaxSpeed { get { return Slot==0?7.2f:Slot==1?5.7f:4.9f; } }
        public int Stored { get { return Cargo[0]+Cargo[1]+Cargo[2]+Cargo[3]; } }
        internal readonly int[] Cargo=new int[Economy.MaterialCount];
        public int Load(int material) { return Cargo[material]; }
        public long Raised { get; internal set; }
        public int Runs { get; internal set; }
        public string Pilot { get; internal set; }
        public float X { get; internal set; }
        public float Z { get; internal set; }
        public float Heading { get; internal set; }
        public float Speed { get; internal set; }
        public int Charge { get; internal set; }
        public bool Blade { get; internal set; }
        public bool Turbo { get; internal set; }
        public bool Milling { get; internal set; }
        public bool HardStop { get; internal set; }
        public int Runup { get; internal set; }
        public int FlowBonus { get { return Runup>=50?30:Runup>=25?15:0; } }
        public const int GateDuration=7500,GoldDuration=12000;
        public bool GoldLine { get; internal set; }
        public float GateX { get; internal set; }
        public float GateZ { get; internal set; }
        public float GateYaw { get; internal set; }
        public float GateRadius { get { return 1.65f+.35f*Slot; } }
        public int GateMs { get; internal set; }
        public int GoldMs { get; internal set; }
        public int Streak { get; internal set; }
        public int BestStreak { get; internal set; }
        public int Gates { get; internal set; }
        internal float SampleX,SampleZ;
        internal bool HasSample;
        public int LiftMs { get; internal set; }
        public const int LiftTime=1800;
        internal int Throttle,Steer,LeaseMs;
        internal bool Push,Drill;
        public MotorJob Job { get; internal set; }
        public MotorPlot Area { get; internal set; }
        public bool Paused { get; internal set; }
        public int Stripe { get; internal set; }
        public int TurningMs { get; internal set; }
        public int Lanes { get { return (Area.Depth+Swath-1)/Swath; } }
        public int Length { get { return Job==MotorJob.Series?72:Area.Width; } }
        public int Passes { get { return PassesFor(Job); } }
        public bool ToBedrock(MotorJob job)
        {
            return (job==MotorJob.Quarry || job==MotorJob.Series) && book.Has(book.HostId,UpgradeId.DeepMill);
        }
        public int PassesFor(MotorJob job)
        {
            return job==MotorJob.Salvage?16:job==MotorJob.Skim?2:ToBedrock(job)?20:10;
        }
        public int HardnessFor(MotorJob job)
        {
            return ToBedrock(job) || Slot==2 && book.FinaleUnlocked ? 3 : 2;
        }
        // The extra benches change the length of a plot. Carry a running
        // series over at the exact same lane, bench and direction. Plots
        // already delivered stay closed until the crew orders another cut.
        internal void ExtendSeries()
        {
            if(Job!=MotorJob.Series) return;
            int oldSize=PerPlot, plot=PlotIndex;
            Stripe+=plot*(Lanes*Length*20-oldSize);
        }
        public int PerPlot { get { return Lanes*Length*Passes; } }
        public int Total { get { return PerPlot*(Job==MotorJob.Series?3:1); } }
        public int PlotIndex { get { return Job==MotorJob.None?0:Stripe/PerPlot; } }
        public int Bench { get { return Job==MotorJob.None?0:Stripe/Length/Lanes%Passes; } }
        public int Percent { get { return Total==0?0:100*Stripe/Total; } }
        public bool Working { get { return Job!=MotorJob.None && !Paused; } }
        public bool Busy { get { return Pilot!=null || Working || LiftMs>0; } }
        public bool Full { get { return Stored>=Capacity; } }

        readonly Economy book;
        internal WaxMotor(int slot,Economy owner)
        {
            book=owner;
            Slot=slot; X=SampleX=44+6*slot; Z=SampleZ=5; Heading=0; Charge=3000; Blade=true;
        }
        internal void Detach()
        {
            Pilot=null;
            ResetLine(false);
            Runup=0; HasSample=false;
            Throttle=Steer=LeaseMs=0;
            Push=Turbo=Drill=Milling=false;
            Speed=0;
        }
        internal void ResetLine(bool active)
        {
            GoldLine=active;
            GateMs=GoldMs=Streak=0;
            GateX=GateZ=GateYaw=0;
        }
        internal void StopJob()
        {
            Stripe=TurningMs=LiftMs=0;
            Area=new MotorPlot();
            Job=MotorJob.None;
            Paused=HardStop=false;
            Speed=0;
        }

        // Every cell has exactly one assigned lane, including the short last lane.
        internal void NextStrip(out int x,out int z0,out int z1,out int direction)
        {
            int line=Stripe/Length;
            int lane=line%Lanes;
            if((Bench&1)==1) lane=Lanes-1-lane;
            z0=Area.Near+lane*Swath;
            z1=Math.Min(Area.Far,z0+Swath);
            direction=(line&1)==0?1:-1;
            int start=Area.Left+PlotIndex*Length;
            x=start+(direction==1?Stripe%Length:Length-1-Stripe%Length);
        }
        internal void Align()
        {
            int x,z0,z1,dir;
            NextStrip(out x,out z0,out z1,out dir);
            X=(x+.5f)*.25f; Z=(z0+z1)*.125f;
            Heading=dir>0?90:270;
        }
    }
}
