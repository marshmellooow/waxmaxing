using System;

namespace WaxMaxing.Domain
{
    // One finished run per seat, no persistent identity or local currency.
    // Rankings use only the receipts already accepted by the time trial.
    public sealed class WorkshopCup
    {
        readonly ExpressShift[] runs;
        public int Count { get { return runs.Length; } }
        public int Finished { get; private set; }
        public bool Complete { get { return Finished==Count; } }
        public WorkshopCup(int players)
        {
            if(players<2 || players>4) throw new ArgumentOutOfRangeException("players");
            runs=new ExpressShift[players];
        }
        public ExpressShift Run(int seat)
        {
            return seat>=0 && seat<Finished?runs[seat]:null;
        }
        public bool Submit(int seat,ExpressShift result)
        {
            if(seat!=Finished || Complete || result==null || !result.Finished || Array.IndexOf(runs,result)>=0) return false;
            runs[Finished++]=result;
            return true;
        }
        public int Rank(int seat)
        {
            var a=Run(seat);
            if(a==null) return 0;
            int rank=1;
            for(int i=0;i<Finished;i++)
            {
                var b=runs[i];
                if(b.Points>a.Points || (b.Points==a.Points && b.Longest>a.Longest)) rank++;
            }
            return rank;
        }
        // Break display-order ties by original seat only. Equal runs keep
        // their shared rank and share the first-place ceremony.
        public int SeatAt(int position)
        {
            if(position<0 || position>=Finished) return -1;
            for(int i=0;i<Finished;i++)
            {
                int rank=Rank(i),offset=rank-1;
                for(int j=0;j<i;j++) if(Rank(j)==rank) offset++;
                if(position==offset) return i;
            }
            return -1;
        }
    }
}
