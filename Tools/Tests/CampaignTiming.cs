using System;
using System.Collections.Generic;
using System.Globalization;
using WaxMaxing.Domain;

// Deterministic economy/route model. The model selects reachable materials and estimates travel
// and exploration. It does not render a scene, cut a voxel, or evaluate the finale's geometry.
internal static class CampaignTiming
{
    sealed class Worker
    {
        public string Id;
        public int Travel, PadVisit, ReturnTrips, NextPad;
        public bool Inbound;
    }
    static readonly UpgradeId[] Route={
        UpgradeId.Scraper,UpgradeId.Bag1,UpgradeId.Run1,UpgradeId.Edge1,UpgradeId.Shovel,UpgradeId.Bag2,
        UpgradeId.FurnaceSpeed1,UpgradeId.Lighter,UpgradeId.FurnaceYield1,UpgradeId.Bag3,UpgradeId.Pad1,
        UpgradeId.Run2,UpgradeId.Jump1,UpgradeId.Bag4,UpgradeId.FurnaceBuffer1,UpgradeId.HotTool,UpgradeId.Jet1,
        UpgradeId.FurnaceSpeed2,UpgradeId.FurnaceBuffer2,UpgradeId.Flame,UpgradeId.Pad2,UpgradeId.Bag5,
        UpgradeId.Jet2,UpgradeId.FurnaceYield2,UpgradeId.Jump2,UpgradeId.Run3,UpgradeId.WideFlame,
        UpgradeId.Pad4,UpgradeId.FurnaceSpeed3,UpgradeId.Jet3,UpgradeId.Bag6,UpgradeId.FurnaceYield3,UpgradeId.FinalHeat
    };
    static double Minutes(int ticks) { return ticks/240.0; }
    static string Moment(int ticks) { return Minutes(ticks).ToString("F2",CultureInfo.InvariantCulture); }
    static int OneWayTicks(int phase,PlayerAccount worker,double routeScale)
    {
        // Single-leg distance in metres: 40 at the start (the documented 16 s return trip).
        double metres=40+phase*7;
        if(worker.JetSeconds>0) metres*=.80;
        return (int)Math.Ceiling(4*metres*routeScale/worker.Speed);
    }
    static int Material(int phase,int tool,int decision)
    {
        int band=decision%100;
        if(phase>=5 && tool>=5 && band<50) return 3;
        if(phase>=2 && tool>=4 && band<55) return 2;
        if(phase>=1 && tool>=2 && band<85) return 1;
        return 0;
    }
    static void Shop(Economy e,Worker w,int step,List<string> milestones)
    {
        bool privateOpen=true, sharedOpen=w.Id==e.HostId;
        foreach(var id in Route)
        {
            var o=ShopCatalog.Find(id);
            if(e.Has(w.Id,id) || !e.Researched(o) || (o.Shared ? !sharedOpen : !privateOpen)) continue;
            if(o.Prerequisite!=UpgradeId.None && !e.Has(w.Id,o.Prerequisite)) continue;
            if(!e.Buy(w.Id,id))
            {
                if(o.Shared) sharedOpen=false; else privateOpen=false;
            }
            else if(w.Id==e.HostId && (id==UpgradeId.Scraper||id==UpgradeId.Shovel||id==UpgradeId.Pad1||
                id==UpgradeId.HotTool||id==UpgradeId.Jet1||id==UpgradeId.Flame||id==UpgradeId.WideFlame||id==UpgradeId.FinalHeat))
                milestones.Add(id+"@"+Moment(step));
        }
    }
    static void Run(string label,int workers,int engagement,double routeScale,int stagingWu)
    {
        var e=new Economy("host",5);
        var team=new Worker[workers];
        for(int i=0;i<workers;i++)
        {
            var id=i==0?"host":"guest"+i; e.Join(id);
            team[i]=new Worker { Id=id };
        }
        var result=new List<string>();
        int prior=0, finalAt=0, cutSteps=0, walkSteps=0, exploreSteps=0, directions=0;
        long finishMaterial=0;
        var patchLeft=new int[4];
        for(int ticks=1;ticks<=240*1800;ticks++) // Guard against a gated or economically stalled route.
        {
            e.Tick(250);
            for(int slot=0;slot<e.PadLimit;slot++)
            {
                if(!e.Pads[slot].Placed) { e.PlacePad("host",slot,100+slot*100,-90,400,0); patchLeft[slot]=30000; }
                int take=Math.Min(Math.Min(e.PadRoom(slot),e.PadRate/4),patchLeft[slot]);
                if(take>0) { e.CreditPad(slot,Math.Min(e.PadHardness,Math.Max(0,e.Phase-1)),take); patchLeft[slot]-=take; }
            }
            for(int i=0;i<team.Length;i++)
            {
                var worker=team[i]; var p=e.Get(worker.Id); int phase=e.Phase;
                if(worker.Travel>0)
                {
                    worker.Travel--; if(i==0) walkSteps++;
                    if(worker.Travel==0 && worker.Inbound)
                    {
                        e.Deposit(worker.Id); Shop(e,worker,ticks,result);
                        worker.Travel=OneWayTicks(phase,p,routeScale)+4; worker.Inbound=false; worker.ReturnTrips++;
                        if(e.BoostCharges>0 && e.Queued>0) e.ActivateBoost();
                    }
                    continue;
                }
                if(e.Free(worker.Id)==0)
                {
                    worker.Inbound=true; worker.Travel=OneWayTicks(phase,p,routeScale); continue;
                }
                // A visit to a pad needs time even when another player already collected its load.
                if(e.PadLimit>0 && i<e.PadLimit && ++worker.PadVisit>=120)
                {
                    int slot=(i+worker.NextPad*team.Length)%e.PadLimit;
                    worker.NextPad++; worker.PadVisit=0; e.CollectPad(worker.Id,slot);
                    if(e.Pads[slot].Stored==0 && patchLeft[slot]==0) { e.PackPad(worker.Id,slot); directions++; }
                    worker.Travel=6; continue;
                }
                int onTask=phase==0?96:engagement;
                if((ticks+i*29)%100>=onTask) { if(i==0) exploreSteps++; continue; }
                int tool=p.ToolTier==3?2:p.ToolTier;
                int mat=Material(phase,tool,ticks/24+i*13);
                if(mat==1 && !e.Has(worker.Id,UpgradeId.Lighter)) mat=0;
                if(mat==3 && !e.Has(worker.Id,UpgradeId.FinalHeat)) mat=2;
                int offer=p.ToolRate(tool)/4;
                // Every eighth mechanical sample in warm amber is spent preheating with the lighter.
                if(mat==1 && tool<=2 && ticks%8==0) offer=0;
                int mined=Math.Min(e.Free(worker.Id),offer);
                e.CreditWax(worker.Id,mat,mined);
                if(i==0) cutSteps++;
                if(!e.Found(1) && e.Extracted(0)>=65000) e.Claim(worker.Id,1,FindKind.Chest);
                if(finalAt>0) finishMaterial+=mined;
            }
            if(prior!=e.Phase) { prior=e.Phase; result.Add("R"+prior+"@"+Moment(ticks)); }
            if(finalAt==0 && e.Has("host",UpgradeId.FinalHeat)) finalAt=ticks;
            if(finalAt>0 && finishMaterial>=(long)stagingWu*Economy.Wu)
            {
                Console.WriteLine("{0} workers={1} engagement={2}% route={3:F2} final_volume_WU={4} min={5} after_core={6}",
                    label,workers,engagement,routeScale,stagingWu,Moment(ticks),Moment(ticks-finalAt));
                Console.WriteLine("  "+String.Join("  ",result.ToArray()));
                Console.WriteLine("  host_trips={0} host_work_ticks={1} host_travel_ticks={2} host_explore_ticks={3} pad_moves={4}",
                    team[0].ReturnTrips,cutSteps,walkSteps,exploreSteps,directions);
                return;
            }
        }
        throw new Exception("Progress stalled: "+label+" "+e.ResearchHint+" last="+String.Join(",",result.ToArray()));
    }
    static void Main(string[] args)
    {
        System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        // 751.2 cubic metres across the three designed zones, rounded up to whole WU.
        int finalVolume=args.Length==0?12260:Int32.Parse(args[0]);
        if(finalVolume<1) throw new ArgumentOutOfRangeException("finalVolume");
        Run("solo_first",1,78,1.0,finalVolume);
        Run("solo_familiar",1,90,.85,finalVolume);
        Run("coop_four",4,82,.92,finalVolume);
    }
}
