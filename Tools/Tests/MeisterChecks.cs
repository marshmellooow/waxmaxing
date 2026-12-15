using System;
using System.Linq;
using WaxMaxing.Domain;
using WaxMaxing.World;

static partial class MotorChecks
{
    static readonly UpgradeId[] Drive={UpgradeId.PowerGrip,UpgradeId.Flywheel,UpgradeId.MasterDrive};
    const int TestSeconds=120;
    static WaxField Valley(int seed)
    { return new WaxField(400,80,240,WaxField.ExpeditionSeed(seed)); }

    static void Pay(Economy book,UpgradeId id)
    {
        Offer offer=ShopCatalog.Find(id);
        long purse=book.Get("a").Money, workshop=book.WorkshopMoney;
        long cost=offer.Price*Economy.Coin;
        Check(book.Buy("a",id) && book.Has("a",id) && !book.Buy("a",id),"Purchase once: "+id);
        Check(book.Get("a").Money==purse-(offer.Shared?0:cost) &&
              book.WorkshopMoney==workshop-(offer.Shared?cost:0),"Exact purse: "+id);
    }

    static Economy Late(int seed)
    {
        var b=new Economy("a",6,WaxField.ExpeditionSeed(seed));
        Check(b.IssueTestFleet(),"Prepare F5");
        b.FundTestPurse(false,250000); b.FundTestPurse(true,180000);
        foreach(var id in new[]{UpgradeId.Edge2,UpgradeId.Edge3,
            UpgradeId.Bag1,UpgradeId.Bag2,UpgradeId.Bag3,UpgradeId.Bag4,UpgradeId.Bag5,
            UpgradeId.Bag6,UpgradeId.HoneyRack,UpgradeId.FurnaceSpeed1,UpgradeId.FurnaceSpeed2,
            UpgradeId.FurnaceSpeed3}) Pay(b,id);
        return b;
    }

    // The test profile owns its normal tools and has already sent 24,000 WU
    // through the fleet. Only new cuts count toward the two-minute comparison.
    static Economy Graded(int seed)
    {
        var b=Late(seed);
        var m=b.Motor(0);
        for(int i=0;i<100;i++)
        {
            b.BookCut(m,0,m.Capacity);
            b.CollectFreight(0); b.Tick(10000);
        }
        Check(b.FleetGrade==2 && b.Queued==0 && m.Stored==0 && b.PilotPower(0)==39520,"Experienced pilot");
        return Economy.Decode(b.Encode());
    }

    static long BenchPilot(int seed)
    {
        var b=Graded(seed);
        var field=Valley(seed);
        long start=b.TotalExtracted, raised=b.Motor(0).Raised;
        Check(Order(b,MotorAction.Quarry,0,MotorCommand.Point(80,96)),"Dispatch first vehicle");
        Tick(new MotorWorks(),b,field,10*TestSeconds);
        long delta=b.TotalExtracted-start;
        Check(delta==b.Motor(0).Raised-raised && delta>0,"Only the first machine");
        return delta;
    }

    static long BenchHand(int seed,int rank,int tool,out int pickups,out int stops)
    {
        var b=Graded(seed);
        for(int i=0;i<rank;i++) Pay(b,Drive[i]);
        var p=b.Get("a");
        var field=Valley(seed);
        var line=new MotorWorks();
        Check(Order(b,MotorAction.Satchel,0,1),"Enable bag courier");
        long start=b.TotalExtracted, sent=b.FreightSent, sum=0;
        pickups=stops=0;
        // Walk fresh, parallel 24-m runs at 3 m/s, changing lanes for one
        // second every eight seconds. No aim assist, fans, rolls, gold or boost.
        for(int tick=0;tick<TestSeconds*8;tick++)
        {
            int row=tick/72, step=tick%72;
            if(step<64)
            {
                float sign=row%2==0?1:-1;
                float x=8.125f+row*3.25f, z=7.125f+(sign>0?step:63-step)*.375f;
                float y=field.MotorGround(x,z)+1.52f;
                int space=b.Free("a"),budget=Math.Min(space,p.EdgeBudget(tool,tick+1));
                var hit=field.Cut(x,y,z,0,-1.52f,sign*.91f,tool,budget,p.Hardness(tool),
                    widthScale:p.EdgeWidth(tool),blade:p.Blade,reachBonus:p.ReachBonus,cargoSpace:space);
                if(space==0) stops++;
                if(hit.MilliWu>0)
                {
                    Check(hit.Delta!=null && hit.MilliWu<=space && hit.MilliWu<=CutLimits.Receipt,"Real cut");
                    sum+=hit.MilliWu; b.CreditWax("a",hit.Material,hit.MilliWu);
                }
            }
            int cargo=p.Inventory;
            line.StepFleet(b,field,125); b.Tick(125);
            if(p.Inventory<cargo) pickups++;
        }
        Check(sum==b.TotalExtracted-start && sum==b.FreightSent-sent+p.Inventory,"Hand and freight balance");
        return sum;
    }

    static void ExpertLedger()
    {
        const int seed=99;
        var empty=new Economy("a",6);
        empty.FundTestPurse(false,250000); empty.FundTestPurse(true,250000);
        foreach(var offer in ShopCatalog.All.Where(o=>o.Expert))
            Check(empty.PurchaseStatus("a",offer.Id)==PurchaseState.Research && !empty.Buy("a",offer.Id),
                "No early master recipe "+offer.Name);
        var b=Late(seed);
        Check(b.PurchaseStatus("a",UpgradeId.MasterDrive)==PurchaseState.Prerequisite &&
            !b.Buy("a",UpgradeId.MasterDrive),"Can't skip first two tiers");
        var p=b.Get("a");
        long old=p.Money;
        p.Money=10000*Economy.Coin-1;
        Check(!b.Buy("a",Drive[0]) && p.HandRank==0,"One fraction short");
        p.Money=old;
        Check(b.Join("b") && b.Join("c") && b.Join("d"),"Four crew");
        long initial=b.WorkshopMoney;
        Check(b.PurchaseStatus("b",UpgradeId.DeepMill)==PurchaseState.Suggest &&
            !b.Buy("b",UpgradeId.DeepMill) && b.WorkshopMoney==initial &&
            !Order(b,MotorAction.Purchase,0,(int)UpgradeId.DeepMill,"b"),"Crew can't charge workshop");
        int[] rates=Enumerable.Range(0,6).Select(p.ToolRate).ToArray();
        for(int i=0;i<Drive.Length;i++)
        {
            Pay(b,Drive[i]);
            Check(p.HandRank==i+1 && b.Get("b").HandRank==0 && p.ToolRate(3)==0 &&
                p.WidthScale(3)>1.6f,"Personal grip, no wax from heating");
            foreach(int tool in new[]{0,1,2,4,5})
            {
                int rate=p.ToolRate(tool);
                Check(rate>rates[tool] && rate==Enumerable.Range(0,8).Sum(n=>p.EdgeBudget(tool,n)),
                    "Exact eight samples: "+tool);
                rates[tool]=rate;
                Check(p.SunBudget(tool)<=CutLimits.Roll && RollingPass.Budget(p.SweepBudget(tool))<=CutLimits.Roll,
                    "Sweep packet budget");
            }
        }
        Check(p.Money==old-145000*Economy.Coin && p.ToolRate(5)==47625,"Top hand price and rate");
        Pay(b,UpgradeId.CargoFrame);
        int rateBefore=b.FurnaceRate;
        Pay(b,UpgradeId.KilnLine);
        Check(p.Capacity==1320000 && b.Get("b").Capacity!=p.Capacity &&
            b.FurnaceRate-rateBefore==90000,"Storage personal, furnace shared");
        Check(b.Donate("a",50000) && !b.Donate("a",50000),"Large donation checks actual purse");
        b.CreditWax("a",3,p.Capacity);
        b=Economy.Decode(b.Encode());
        Check(b.Get("a").Inventory==1320000 && b.Deposit("a")==1320000,"Large personal bag save");
        b=Economy.Decode(b.Encode());
        Check(b.Queued==1320000 && b.OnlineCount==4 && b.Get("a").HandRank==3 && b.Get("c").HandRank==0,
            "Large load and profile save");
        // Even a new player opening every chest cannot randomly get an expensive drive.
        for(int k=0;k<Economy.TreasureCount;k++)
        {
            int id=Economy.FirstTreasure+k, prize;
            Check(b.SpinTreasure("b",id,seed) && b.TryTreasureResult(id,out prize) &&
                (prize<=0 || !ShopCatalog.Find((UpgradeId)prize).Expert),"No master prizes");
        }
        Console.WriteLine("Four profiles | 145000 personal | 1320 WU bag | +90 WU/s furnace | deferred crew rights OK");
    }

    static void DeepRoute()
    {
        int seed=2320, target=MotorCommand.Point(72,206);
        var b=Graded(seed);
        var w=Valley(seed);
        var line=new MotorWorks();
        var m=b.Motor(0);
        var plot=b.Plot(MotorJob.Quarry,target&511,target>>9);
        Check(!plot.Overlaps(b.Landing),"Free test site");
        var ordinary=w.Prospect(plot,MotorJob.Quarry,m);
        int skim=w.Prospect(plot,MotorJob.Skim,m).Total;
        int rescue=w.Prospect(b.Landing,MotorJob.Salvage,b.Motor(2)).Total;
        long before=m.Raised,core=b.Extracted(3);
        Check(ordinary.Core==0 && Order(b,MotorAction.Quarry,0,target) && m.Passes==10,"Ordinary surface job");
        for(int n=0;n<2000 && m.Working;n++) Tick(line,b,w,10);
        Check(m.Job==MotorJob.None && m.Raised-before==ordinary.Total && w.Prospect(plot,MotorJob.Quarry,m).Total==0 &&
            b.Extracted(3)==core && skim>0,"Old quarry finished at ten metres");
        int slot=FloorMass(w,plot);
        Check(slot>0,"Bedrock still covered");
        Pay(b,UpgradeId.DeepMill);
        Check(b.Motor(2).PassesFor(MotorJob.Salvage)==16 && b.Motor(2).PassesFor(MotorJob.Skim)==2 &&
            w.Prospect(b.Landing,MotorJob.Salvage,b.Motor(2)).Total==rescue,"Salvage route and skim unchanged");
        var deeper=w.Prospect(plot,MotorJob.Quarry,m);
        Check(deeper.Core>0 && deeper.Total>=deeper.Core && deeper.Total==w.Prospect(plot,MotorJob.Quarry,b.Motor(1)).Total &&
            deeper.Total==w.Prospect(plot,MotorJob.Quarry,b.Motor(2)).Total,"All three can revisit and finish old pits");
        before=m.Raised;
        Check(Order(b,MotorAction.Quarry,0,target) && m.Passes==20,"Revisit old location");
        bool reloaded=false;
        for(int n=0;n<2400 && m.Working;n++)
        {
            Tick(line,b,w,10);
            if(!reloaded && m.Bench>=12)
            {
                int at=m.Stripe;
                b=Economy.Decode(b.Encode());
                w=WaxField.Restore(w.Capture()); m=b.Motor(0);
                line=new MotorWorks();
                Check(m.Stripe==at && m.Bench>=12 && w.Prospect(plot,MotorJob.Quarry,m).Total==deeper.Total-(m.Raised-before),
                    "Exact save below layer 10");
                reloaded=true;
            }
        }
        Check(reloaded && !m.Working && m.Raised-before==deeper.Total &&
            b.Extracted(3)-core==deeper.Core && FloorMass(w,plot)==0 &&
            w.Prospect(plot,MotorJob.Quarry,m).Total==0,"Deep bore exact mass including final row");
        Console.WriteLine("Reopened quarry | {0:F3} WU extra, {1:F3} WU deep | all {2} floor cells empty",
            deeper.Total*.001,deeper.Core*.001,plot.Width*plot.Depth);
    }

    static int FloorMass(WaxField field,MotorPlot p)
    {
        int total=0;
        for(int x=p.Left;x<p.Right;x++)
            for(int z=p.Near;z<p.Far;z++) total+=field.GetDensity(x,0,z);
        return total;
    }

    static void MidSeries()
    {
        for(int slot=0;slot<3;slot++)
        {
            var b=Late(777);
            var m=b.Motor(slot);
            int point=MotorCommand.Point(189,213);
            Check(Order(b,MotorAction.Series,slot,point) && m.Passes==10,"Start normal series");
            // Position an existing route partway through its last plot. Check that
            // fitting the new equipment doesn't replay a completed plot or jump a lane.
            m.Stripe=2*m.PerPlot+7*m.Lanes*m.Length+59;
            m.Align();
            int x,z0,z1,dir;
            m.NextStrip(out x,out z0,out z1,out dir);
            Pay(b,UpgradeId.DeepMill);
            b=Economy.Decode(b.Encode()); m=b.Motor(slot);
            int a,c,d,e;
            m.NextStrip(out a,out c,out d,out e);
            Check(m.PlotIndex==2 && m.Bench==7 && m.Passes==20 && x==a && z0==c && z1==d && dir==e,
                "Preserve exact strip of running series");
        }
    }

    static void ExpertChecks()
    {
        ExpertLedger();
        DeepRoute();
        MidSeries();
        long pilot=0;
        long[] hand=new long[4];
        int worlds=0;
        foreach(int seed in new[]{17,337,8123,42,9834,10733})
        {
            worlds++;
            long machine=BenchPilot(seed);
            pilot+=machine;
            Console.WriteLine("seed {0} | Honigdachs auto {1:F2} WU/s",seed,machine/(TestSeconds*1000.0));
            for(int rank=0;rank<=3;rank++)
            {
                int pickups,stops;
                long amount=BenchHand(seed,rank,5,out pickups,out stops);
                hand[rank]+=amount;
                if(rank==3) Check(amount*100>=machine*91 && amount*100<=machine*109,
                    "Manual master must be close to Honigdachs auto");
                Console.WriteLine("hand {0} | {1:F2} WU/s | {2:F1}% | {3} pickups | {4} blocked",rank,
                    amount/(TestSeconds*1000.0),100.0*amount/machine,pickups,stops);
                Check(stops==0,"Courier keeps up");
            }
        }
        Check(hand[1]*10>hand[0]*12 && hand[2]*10>hand[1]*11 && hand[3]*10>hand[2]*12,"Each stage pays off");
        double t=worlds*TestSeconds*1000.0;
        Console.WriteLine("Mean | pilot {0:F2} | hand {1:F2} > {2:F2} > {3:F2} > {4:F2} WU/s | {5:F1}%",
            pilot/t,hand[0]/t,hand[1]/t,hand[2]/t,hand[3]/t,100.0*hand[3]/pilot);
    }
}
