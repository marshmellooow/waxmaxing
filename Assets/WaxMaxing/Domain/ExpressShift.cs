using System;

namespace WaxMaxing.Domain
{
    // A personal score card. The host still owns excavation, money and deliveries.
    // Only receipts from real cuts and real transfers reach this scorer.
    public sealed class ExpressShift
    {
        public const int Seconds=90, CountIn=3, ChargePerRing=100, FanBonus=60, PerWu=20;
        public const double ChainWindow=6.5;
        public const int Bronze=1500, Silver=4000, Gold=9000;
        public double Elapsed { get; private set; }
        public int Points { get; private set; }
        public int Rings { get; private set; }
        public int Fans { get; private set; }
        public int Longest { get; private set; }
        public int Banked { get; private set; }
        public int LastBonus { get; private set; }
        double lastRing=-99;
        int line,unclaimed;
        public ExpressShift() { Elapsed=-CountIn; }
        public bool Active { get { return Elapsed>=0 && Elapsed<Seconds; } }
        public bool Finished { get { return Elapsed>=Seconds; } }
        public double Remaining { get { return Seconds-Math.Max(0,Elapsed); } }
        public double Window { get { return Math.Max(0,ChainWindow-(Elapsed-lastRing)); } }
        public int Combo { get { return Window>0?line:0; } }
        public static int Medal(int points) { return points>=Gold?3:points>=Silver?2:points>=Bronze?1:0; }
        public int Multiplier { get { return Math.Min(5,Combo+1); } }
        public void Advance(double seconds)
        {
            if(seconds>0 && !double.IsInfinity(seconds)) Elapsed=Math.Min(Seconds,Elapsed+seconds);
        }
        public int Cut(int amount,bool swept,bool inside)
        {
            if(!Active || amount<=0 || amount>CutLimits.Receipt) return 0;
            unclaimed+=amount;
            int earned=0;
            if(swept) { earned+=FanBonus; Fans++; }
            if(inside)
            {
                earned+=ChargePerRing*Multiplier;
                Rings++;
                line=Combo+1;
                lastRing=Elapsed;
                Longest=Math.Max(Longest,line);
            }
            Points+=earned;
            if(earned>0) LastBonus=earned;
            return earned;
        }
        public int Deliver(int amount)
        {
            if(!Active || amount<=0) return 0;
            // Preloaded cargo, winnings and previously scored wax cannot add points.
            int credited=Math.Min(unclaimed,amount);
            unclaimed-=credited;
            int old=Banked;
            Banked+=credited;
            int earned=Banked*PerWu/Economy.Wu-old*PerWu/Economy.Wu;
            Points+=earned;
            if(earned>0) LastBonus=earned;
            return earned;
        }
    }
}
