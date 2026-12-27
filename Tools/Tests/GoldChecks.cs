using System;
using System.IO;
using System.Linq;
using WaxMaxing.Domain;
using WaxMaxing.World;

static class GoldChecks
{
    static int checks;
    static void Check(bool valid,string reason)
    {
        if(!valid) throw new Exception(reason);
        checks++;
    }

    static long Mass(WaxField field)
    {
        long mass=0;
        for(int z=0;z<field.Depth;z++) for(int y=0;y<field.Height;y++) for(int x=0;x<field.Width;x++)
            mass+=field.GetDensity(x,y,z);
        return mass;
    }

    static void Orders()
    {
        var catchTest=new Economy("host",6);
        catchTest.Join("guest");
        Check(!catchTest.CatchCurl("guest","gone"),"Absent worker");
        Check(catchTest.CatchCurl("guest","guest") && catchTest.Get("guest").Momentum==36,"Solo span");
        Check(catchTest.CatchCurl("guest","host") && catchTest.Get("host").Momentum==27 &&
            catchTest.Get("guest").Momentum==63,"Cooperative catch");
        Check(catchTest.GoldThreads==2 && Economy.Decode(catchTest.Encode()).GoldThreads==2,"Saved streak");
        var rush=Economy.Decode(catchTest.Encode());
        Check(rush.CatchCurl("guest","host") && rush.GoldThreads==0 &&
            rush.Get("host").GoldenCuts==16 && rush.Get("guest").GoldenCuts==16,"Team rush");
        Check(rush.Get("host").EdgeBudget(0,1)==200 && rush.Get("host").EdgeWidth(0)>1.4f &&
            rush.Get("host").EdgeBudget(3,1)==0 && rush.Get("host").Inventory==0,"Physical budget");
        rush.SpendGoldenCut("host",0,false);
        rush.SpendGoldenCut("host",100,true);
        Check(rush.Get("host").GoldenCuts==16,"Heat and fan preserved");
        for(int i=0;i<24;i++) rush.SpendGoldenCut("host",100,false);
        Check(rush.Get("host").GoldenCuts==0 && rush.Get("host").EdgeBudget(0,1)==100 &&
            Economy.Decode(rush.Encode()).Get("guest").GoldenCuts==16,"Per-worker balance");
        for(int i=0;i<5;i++) catchTest.CatchCurl("guest","host");
        Check(!catchTest.CatchCurl("guest","host") && catchTest.Get("host").Momentum==100 &&
            catchTest.Get("guest").Momentum==100 && catchTest.Get("guest").Inventory==0 && catchTest.Get("host").Money==0,
            "Cap and no free cargo");
        var e=new Economy("host",6);
        e.Join("peer");
        Check(!e.CanSweep("peer") && !e.ChooseDie("peer",MakerDie.Courier),"New member has earned nothing");
        Check(!e.ChooseDie("ghost",MakerDie.Fan) && !e.ChooseDie("host",(MakerDie)255),"Invalid loadout");
        e.WindUp("host",0,200,true);
        e.WindUp("host",180,200,false);
        Check(e.Get("host").Momentum==2,"A short stroke cannot earn a full charge");
        for(int i=0;i<17;i++) e.WindUp("peer",100,100,true);
        Check(e.CanSweep("peer") && !e.CanSweep("host"),"Charge is personal");
        Check(e.SpendSweep("peer") && !e.SpendSweep("peer") && e.Sweeps==1,"Sweep replay");
        Check(e.Stamps==1 && e.Get("host").Money==Economy.Coin*3/2 && e.Get("peer").Money==e.Get("host").Money,"First stamp split");
        e.CreditWax("host",0,11999);
        Check(e.Deposit("host")==11999 && e.Stamps==1,"Delivery does not round up");
        e.CreditWax("peer",0,1);
        Check(e.Deposit("peer")==1 && e.Stamps==2 && e.Delivered==12000,"Delivery crosses threshold");
        Check(e.Deposit("peer")==0 && e.Delivered==12000 && e.Get("host").Money==Economy.Coin*7/2,"No repeated delivery");
        Check(e.ChooseDie("peer",MakerDie.Flywheel) && e.Get("host").Die==MakerDie.Fan,"Personal die");
        e.WindUp("peer",100,100,true);
        Check(e.Get("peer").Momentum==8,"Flywheel bonus");
        Check(e.PickBlossoms("ghost",0,7)==0 && e.PickBlossoms("host",24,1)==0 && e.PickBlossoms("host",1,8)==0,"Invalid grove");
        Check(e.PickBlossoms("peer",1,1)==1 && e.PickBlossoms("host",1,1)==0,"First picker wins");
        Check(e.PickBlossoms("host",1,7)==6 && e.Stamps==3 && e.Blossoms==3 && e.Picked(1)==7,"Remaining bloom chain");
        var now=e.Encode();
        e=Economy.Decode(now);
        Check(now.SequenceEqual(e.Encode()) && e.Get("peer").Die==MakerDie.Flywheel && e.Stamps==3,"Snapshot roundtrip");
        Check(e.PickBlossoms("host",1,7)==0 && e.Get("host").Money==Economy.Coin*6,"No replay after load");
        now[now.Length-1]=255;
        try { Economy.Decode(now); Check(false,"Invalid die accepted"); }
        catch(InvalidDataException) { Check(true,"Invalid die refused"); }
        for(int i=0;i<Economy.GroveCount;i++) e.PickBlossoms("host",i,7);
        Check(e.Blossoms==72 && e.Reward(OrderLine.Bloom)==0 && e.Stamps==13,"Final flower stamp");
        Check(e.ChooseDie("host",MakerDie.Courier) && e.Get("host").TravelSpeed==5,"Empty courier");
        e.CreditWax("host",0,12000);
        Check(e.Get("host").TravelSpeed==6.5f,"Full courier");
        e.Leave("peer");
        Check(!e.ChooseDie("peer",MakerDie.Fan) && !e.SpendSweep("peer"),"Offline player");
        e.Join("peer");
        Check(e.Get("peer").Die==MakerDie.Flywheel && e.Get("peer").Momentum==26,"Return loadout");
        long shipped=e.Delivered;
        int buffer=e.Queued;
        Check(e.DispatchAmount("host")==12000 && e.DispatchAmount("peer")==0 && e.DispatchAmount("ghost")==0,"Freight manifest");
        Check(e.Dispatch("host")==12000 && e.Dispatch("host")==0 && e.Get("host").Inventory==0 &&
            e.Get("host").Momentum==0 && e.Delivered==shipped+12000 && e.Queued==buffer+12000,"Dispatch replay and conservation");
        var courier=new Economy("host",6);
        courier.CreditWax("host",0,12000);
        for(int i=0;i<17;i++) courier.WindUp("host",100,100,true);
        Check(courier.CanSweep("host") && courier.Dispatch("host")==0 && courier.CanSweep("host"),"Dispatch before stamp five");
        for(int i=0;i<9;i++) courier.PickBlossoms("host",i,7);
        Check(courier.Dispatch("host")==12000 && courier.Stamps>=5,"Courier unlocked by shared orders");
        courier.CreditWax("host",0,11999);
        for(int i=0;i<17;i++) courier.WindUp("host",100,100,true);
        Check(courier.Dispatch("host")==0 && courier.CanSweep("host"),"Light parcel refused");
        courier.CreditWax("host",2,12001);
        Check(courier.Dispatch("host")==24000 && courier.Queued==36000,"Mixed parcel");
        for(int i=0;i<2;i++)
        {
            courier.CreditWax("host",0,24000);
            for(int j=0;j<17;j++) courier.WindUp("host",100,100,true);
            Check(courier.Dispatch("host")== (i==0?24000:0),"No partial shipment");
        }
        Check(courier.Queued==60000 && courier.Get("host").Inventory==24000 && courier.CanSweep("host") &&
            Economy.Decode(courier.Encode()).Delivered==60000,"Cannot lose freight when full");
        // Source a real schema-six payload by dropping only the appended section of a fresh ledger.
        var old=new Economy("crew",6);
        old.CreditWax("crew",0,1234);
        var bytes=old.Encode();
        Array.Resize(ref bytes,bytes.Length-1);
        BitConverter.GetBytes(10).CopyTo(bytes,0);
        Check(Economy.Decode(bytes).Get("crew").Inventory==1234 && !Economy.Decode(bytes).MotorPool,"Schema-ten migration");
        Array.Resize(ref bytes,bytes.Length-8*BeaconDesign.Count);
        bytes[0]=9;
        Check(Economy.Decode(bytes).Get("crew").Inventory==1234 && !Economy.Decode(bytes).Lantern(0).Made,"Schema-nine migration");
        Array.Resize(ref bytes,bytes.Length-4*5);
        bytes[0]=8;
        Check(Economy.Decode(bytes).Get("crew").Inventory==1234 && !Economy.Decode(bytes).Pads[0].Driving,"Schema-eight migration");
        Array.Resize(ref bytes,bytes.Length-2);
        bytes[0]=7;
        Check(Economy.Decode(bytes).Get("crew").GoldenCuts==0,"Schema-seven migration");
        Array.Resize(ref bytes,bytes.Length-8-4-Economy.GroveCount-2);
        bytes[0]=6;
        var migrated=Economy.Decode(bytes);
        Check(migrated.Stamps==0 && migrated.Get("crew").Inventory==1234 && migrated.Get("crew").Die==MakerDie.Fan,"Schema-six migration");
        Check(migrated.ValidMount(104,353,5900,0) && migrated.ValidMount(405,-1601,5700,4) &&
            !migrated.ValidMount(400,55,6990,0) && !new Economy("old",4).ValidMount(405,-1601,5700,4),"Dune mount bounds");
    }

    static void PadFreight()
    {
        var e=new Economy("host",6);
        for(int i=0;i<40;i++) { e.CreditWax("host",0,24000); e.Deposit("host"); e.Tick(20000); }
        Check(e.Buy("host",UpgradeId.Pad1) && e.PlacePad("host",0,400,26,302,0),"Deploy shared pad");
        e.CreditPad(0,0,9999);
        for(int i=0;i<17;i++) e.WindUp("host",100,100,true);
        Check(e.DispatchPad("host",0)==0 && e.CanSweep("host"),"Pad shipment locked");
        for(int i=0;i<16;i++) e.PickBlossoms("host",i,7);
        Check(e.Stamps>=Economy.PadFreightStamps && e.DispatchPad("host",0)==0 && e.CanSweep("host"),"Pad minimum enforced");
        e.CreditPad(0,1,1);
        Check(e.PadDispatchAmount("host",0)==10000 && e.PadDispatchAmount("host",1)==0 &&
            e.PadDispatchAmount("ghost",0)==0 && e.DispatchPad("host",-1)==0 &&
            e.DispatchPad("host",int.MaxValue)==0,"Invalid pad index or offline worker");
        for(int i=0;i<3;i++) { e.CreditWax("host",0,24000); e.Deposit("host"); }
        Check(e.DispatchPad("host",0)==0 && e.CanSweep("host") && e.Pads[0].Stored==10000,"No room preserves wax and charge");
        e.Tick(7100);
        Check(e.DispatchPad("host",0)==0 && e.CanSweep("host") && e.Pads[0].Stored==10000,"Never partially unload a pad");
        e.Tick(60000);
        e.Join("visitor");
        e.CreditWax("visitor",0,23767);
        for(int i=0;i<17;i++) e.WindUp("visitor",100,100,true);
        long baseline=e.Delivered,first=e.Extracted(0),second=e.Extracted(1);
        Check(e.DispatchPad("visitor",0)==10000 && e.Pads[0].Placed && e.Pads[0].Stored==0 &&
            e.Get("visitor").Inventory==23767 && !e.CanSweep("visitor") && e.CanSweep("host"),"Pad to furnace bypasses the bag");
        Check(e.DispatchPad("host",0)==0 && e.CollectPad("host",0)==0 && e.CanSweep("host"),"Simultaneous pickup refused");
        e=Economy.Decode(e.Encode());
        Check(e.Extracted(0)==first && e.Extracted(1)==second && e.Queued==10000 &&
            e.Delivered==baseline+10000 && e.Pads[0].Stored==0,"Pad shipment conservation after load");
        e.CreditPad(0,1,234);
        Check(!e.RecoverPad("visitor",0) && e.Pads[0].Placed && e.Pads[0].Stored==234 &&
            e.Get("visitor").Inventory==23767,"Not enough room to pack means no transfer");
        Check(e.RecoverPad("host",0) && !e.RecoverPad("visitor",0) && !e.Pads[0].Placed &&
            e.Pads[0].Stored==0 && e.Get("host").Inventory==234,"Packing accepts the residual load exactly once");
    }

    static void Geometry()
    {
        var field=new WaxField();
        var copy=WaxField.Restore(field.Capture());
        var eye=new WaxPoint(4,1.52f,2.4f);
        WaxPoint contact; int material; bool workable; float heat;
        Check(field.Probe(eye,new WaxPoint(0,-1,1),0,0,0,null,out contact,out material,out workable,out heat) &&
            workable && material==0 && field.Revision==0,"Non-mutating preview");
        Check(!field.Probe(eye,new WaxPoint(0,-1,1),0,0,0,(p,d,r)=>.1f,out contact,out material,out workable,out heat),"Occluded reticle");
        long mass=Mass(field);
        Check(field.Cut(4,1.52f,2.4f,0,-1,1,1,0,sweep:true).Status==WaxCutStatus.Full && Mass(field)==mass,"Full inventory");
        var blocked=field.Cut(4,1.52f,2.4f,0,-1,1,1,3000,clearDistance:(p,d,r)=>.7f,sweep:true);
        Check(blocked.Status==WaxCutStatus.Miss && Mass(field)==mass,"No drill through fixture");
        var sweep=field.Cut(4,1.52f,2.4f,0,-1,1,0,2600,widthScale:1.28f,sweep:true);
        Check(sweep.MilliWu>=1700 && sweep.MilliWu<=2600 && field.Revision==1,"Starter span "+sweep.MilliWu);
        Check(copy.ApplyDelta(sweep.Delta) && copy.ApplyDelta(sweep.Delta) && Mass(copy)==mass-sweep.MilliWu &&
            copy.Capture().SequenceEqual(field.Capture()),"Fan at chunk seam reconciles");
        var random=new Random(731);
        long removed=sweep.MilliWu;
        for(int i=0;i<600;i++)
        {
            int tool=i%6;
            int room=i%17==0?1:random.Next(30,19000);
            var shot=field.Cut(4,1.52f,2.4f,(float)random.NextDouble()-.5f,-1,(float)random.NextDouble(),tool,room,2,
                widthScale:1.7f,sweep:true);
            Check(shot.MilliWu>=0 && shot.MilliWu<=room,"Remaining capacity");
            if(shot.Delta==null) continue;
            Check(copy.ApplyDelta(shot.Delta) && copy.Revision==field.Revision,"Delta budget");
            if(tool==3) Check(shot.MilliWu==0,"Heat created wax");
            removed+=shot.MilliWu;
        }
        Check(Mass(copy)==mass-removed && Mass(field)==mass-removed,"Conservation of mass after 600 sweeps");
        Check(copy.Capture().SequenceEqual(field.Capture()),"Late join and heat");
        Console.WriteLine("Starter fan "+sweep.MilliWu+" mWU. Total "+removed+" mWU, revisions "+field.Revision+".");
    }
    static void Express()
    {
        var rush=new ExpressShift();
        Check(!rush.Active && rush.Cut(1500,true,true)==0 && rush.Deliver(1500)==0,"No head start");
        rush.Advance(-44); rush.Advance(double.PositiveInfinity); rush.Advance(double.NaN);
        Check(rush.Elapsed==-3,"Time only goes forward");
        rush.Advance(3);
        Check(rush.Active && rush.Deliver(480000)==0 && rush.Cut(0,true,true)==0,"No score for old wax or heat");
        Check(rush.Cut(1140,false,true)==100 && rush.Cut(10,false,false)==0,"First target");
        Check(rush.Cut(2600,true,true)==260 && rush.Cut(0,false,true)==0,"Fan + target");
        Check(rush.Deliver(49)==0 && rush.Deliver(1)==1 && rush.Deliver(50000)==74 && rush.Deliver(5)==0 &&
            rush.Banked==3750,"Fractional and duplicate delivery");
        rush.Advance(6.4999);
        Check(rush.Cut(400,false,true)==300 && rush.Cut(60,false,true)==400 && rush.Cut(100,true,true)==560 &&
            rush.Cut(18000,false,true)==500 && rush.Longest==6 && rush.Fans==2,"Time chain and ceiling");
        rush.Advance(6.5);
        Check(rush.Combo==0 && rush.Cut(300,false,true)==100 && rush.Combo==1 && rush.Longest==6,"Chain reset");
        rush.Advance(90);
        int old=rush.Points;
        Check(!rush.Active && rush.Finished && rush.Cut(100,true,true)==0 && rush.Deliver(500)==0 &&
            rush.Points==old && rush.Rings==7 && rush.Remaining==0,"No overtime");
        Check(ExpressShift.Medal(1499)==0 && ExpressShift.Medal(1500)==1 && ExpressShift.Medal(4000)==2 && ExpressShift.Medal(9000)==3,"Podium thresholds");
        var late=new ExpressShift(); late.Advance(3);
        Check(late.Cut(26520,true,true)==160 && late.Cut(21600,false,true)==200,
            "Late roll and sunburst both score");
        Check(late.Cut(CutLimits.Receipt,true,true)==360 && late.Cut(CutLimits.Receipt+1,true,true)==0 &&
            late.Longest==3 && late.Fans==2,"A roll may bring the entire detached plate along");
        Check(late.Deliver(int.MaxValue)==1705 && late.Banked==85260 && late.Deliver(1)==0,
            "Large deliveries receive the exact confirmed weight once");
    }
    static void Cup()
    {
        var c=new WorkshopCup(4);
        var a=new ExpressShift();
        Check(c.Rank(0)==0 && c.SeatAt(0)==-1 && !c.Submit(0,a),"No early cup result");
        a.Advance(3); a.Cut(50,false,true); a.Cut(500,false,true); a.Advance(90);
        Check(!c.Submit(1,a) && c.Submit(0,a) && !c.Submit(1,a),"One finish per turn");
        var b=new ExpressShift();
        b.Advance(3);
        for(int i=0;i<3;i++) { b.Cut(50,false,true); b.Advance(7); }
        b.Advance(90);
        Check(c.Submit(1,b) && c.Rank(1)==2 && b.Points==a.Points,"Longest combo breaks a tie");
        for(int i=2;i<4;i++)
        {
            var x=new ExpressShift(); x.Advance(3);
            for(int n=0;n<3;n++) x.Cut(150,n==0,true);
            x.Advance(90); Check(c.Submit(i,x),"Remaining seats");
        }
        Check(c.Rank(2)==1 && c.Rank(3)==1 && c.Rank(0)==3 && c.Rank(1)==4 &&
            c.SeatAt(0)==2 && c.SeatAt(1)==3 && c.SeatAt(2)==0 && c.SeatAt(3)==1,"Shared podium");
        Check(c.Complete && !c.Submit(4,a) && c.SeatAt(4)==-1 && c.Run(4)==null,"End of local cup");
    }
    static void Supply(Economy book,int material,int amount,string id="host")
    {
        while(amount>0)
        {
            int batch=Math.Min(amount,book.Free(id));
            book.CreditWax(id,material,batch);
            if(batch<=0 || book.Deposit(id)!=batch) throw new Exception("Test deposit");
            amount-=batch;
            book.Tick(500000);
        }
    }

    static void CooperativeFurnace()
    {
        const UpgradeId first=UpgradeId.FurnaceSpeed1, second=UpgradeId.FurnaceSpeed2;
        var plan=ShopCatalog.Find(second);
        var e=new Economy("host",6);
        Check(e.Join("peer"),"Second furnace operator");
        Check(e.PlanPhase(plan)==1 && e.PurchaseStatus("peer",second)==PurchaseState.Research &&
              e.LockedReason("peer",second)=="Stufe 1 · 0/900 WU abgebaut","Early plan shows the earliest research target");
        Supply(e,0,1150*Economy.Wu);
        Supply(e,0,1200*Economy.Wu,"peer");
        Check(e.Donate("host",278) && e.Donate("peer",278),"Both fund the workshop");
        Check(!e.Buy("peer",first) && e.Buy("host",first),"Only the host spends shared money");
        Check(e.Buy("host",UpgradeId.FurnaceYield1) && e.Buy("host",UpgradeId.FurnaceBuffer1) &&
              e.Buy("host",UpgradeId.Pad1),"Other shared purchases");
        e=Economy.Decode(e.Encode());
        Check(e.Has("host",first) && e.Has("peer",first) && e.Phase==1 && e.FurnaceRate==2600,
              "Shared predecessor survived sync");
        Check(e.TotalExtracted==2350*Economy.Wu && e.WorkshopMoney==516*Economy.Coin &&
              plan.Price==430 && plan.BlueprintWu==4400,"Reported workshop balances");
        var before=e.Encode();
        foreach(string who in new[]{"host","peer"})
            Check(e.PurchaseStatus(who,second)==PurchaseState.Blueprint && e.MissingBlueprintWu(plan)==2050 &&
                  e.LockedReason(who,second).Contains("2050 WU") && !e.Buy(who,second),
                  "Shared wax, independent of buyer: "+who);
        Check(before.SequenceEqual(e.Encode()),"Neither blocked click spends or changes progress");
        Supply(e,0,2050*Economy.Wu-1);
        Check(!e.Buy("host",second) && !e.Researched(plan) && e.MissingBlueprintWu(plan)==1 &&
              e.PurchaseStatus("peer",second)==PurchaseState.Blueprint,"One milli-WU is still missing");
        e.Leave("peer");
        e=Economy.Decode(e.Encode());
        Check(e.PurchaseStatus("peer",second)==PurchaseState.Unavailable,"Disconnected guest cannot suggest");
        Check(e.Join("peer") && e.Has("peer",first),"Rejoin before blueprint");
        e.CreditWax("peer",0,1);
        var sync=Economy.Decode(e.Encode());
        Check(e.Phase==1 && sync.Phase==1 && e.Researched(plan) && sync.Researched(plan) &&
              sync.Get("peer").Inventory==1,"Guest's last cut counts before deposit or stage two");
        Check(sync.PurchaseStatus("host",second)==PurchaseState.Ready &&
              sync.PurchaseStatus("peer",second)==PurchaseState.Suggest && sync.MissingBlueprintWu(plan)==0,
              "Buy and suggest actions appear at the same threshold");
        long balance=e.WorkshopMoney,host=e.Get("host").Money,guest=e.Get("peer").Money;
        Check(!e.Buy("peer",second) && e.Buy("host",second) && !e.Buy("host",second),
              "One authoritative purchase");
        sync=Economy.Decode(e.Encode());
        Check(sync.WorkshopMoney==balance-430*Economy.Coin && sync.Get("host").Money==host &&
              sync.Get("peer").Money==guest && sync.FurnaceRate==8000 && sync.Has("host",second) &&
              sync.Has("peer",second),"One debit from the workshop, 8 WU/s for both");
        Check(sync.PurchaseStatus("host",second)==PurchaseState.Owned &&
              sync.PurchaseStatus("peer",second)==PurchaseState.Owned,"No stale suggestion after purchase");
        var late=new Economy("host",6);
        Supply(late,0,4401*Economy.Wu);
        Check(late.Join("peer") && late.MissingBlueprintWu(plan)==0 &&
              late.PurchaseStatus("host",second)==PurchaseState.Prerequisite &&
              late.PurchaseStatus("peer",second)==PurchaseState.Prerequisite &&
              !late.Buy("host",second),"Neither role can skip Ofentempo I after 4400 WU");
        Check(late.Buy("host",first) && late.PurchaseStatus("peer",second)==PurchaseState.Suggest &&
              late.PurchaseStatus("host",second)==PurchaseState.Ready,"Buying the predecessor last also works");
        Console.WriteLine("PASS Doppelschnecke: 2350/4400 WU, 516/430 coins, last guest cut, rejoin, one shared purchase");
    }

    static void Blueprints()
    {
        CooperativeFurnace();
        var old=new Economy("host",5);
        Supply(old,0,6000000);
        Check(old.Phase==1 && old.UpcomingPlan()==null && !old.Researched(ShopCatalog.Find(UpgradeId.Jet1)) &&
              old.PlanPhase(ShopCatalog.Find(UpgradeId.FurnaceSpeed2))==2,"Older build");
        var flat=new Economy("host",6);
        Supply(flat,0,80000000);
        Check(flat.Phase==1 && flat.Researched(ShopCatalog.Find(UpgradeId.Jet1)) &&
              !flat.Researched(ShopCatalog.Find(UpgradeId.Jet2)) && !flat.Researched(ShopCatalog.Find(UpgradeId.HotTool)),
              "Samples cannot be bypassed");
        var e=new Economy("host",6);
        e.FundTestPurse(false,250000); e.FundTestPurse(true,250000);
        Supply(e,1,380000);
        Supply(e,2,900000);
        e.Join("peer");
        int count=0;
        foreach(var plan in ShopCatalog.All.Where(o=>o.BlueprintWu>0).OrderBy(o=>o.BlueprintWu))
        {
            int goal=plan.BlueprintWu*Economy.Wu;
            Supply(e,2,goal-1-(int)e.Study().Gathered);
            Check(e.Phase==plan.RequiredPhase-1 && e.UpcomingPlan()==plan && !e.Researched(plan),"One mWU short "+plan.Name);
            // Check the original blueprint progression without optional late purchases.
            foreach(var unlocked in ShopCatalog.All.Where(o=>!o.Expert))
                if(e.LockedReason("host",unlocked.Id)=="") e.Buy("host",unlocked.Id);
            Check(!e.Buy("host",plan.Id) && e.LockedReason("host",plan.Id).Contains("1 WU"),"Too soon");
            Supply(e,2,1);
            Check(e.Researched(plan) && e.UpcomingPlan()!=plan && (!plan.Shared || !e.Buy("peer",plan.Id)),"Unlock "+plan.Name);
            Check(e.Buy("host",plan.Id) && !e.Buy("host",plan.Id),"Purchase "+plan.Name);
            e=Economy.Decode(e.Encode());
            Check(e.Has("host",plan.Id) && (e.Has("peer",plan.Id)==plan.Shared),"Retain plan after save "+plan.Name);
            count++;
        }
        Check(count==20,"Blueprint count");
        Check(e.Get("host").Capacity==660000 && e.Get("host").Postage==60 && e.Get("peer").Postage==100,"Equipment and cost");
        Check(e.Get("host").Refuel(.25f)==3.25f && e.Get("host").Refuel(6)==7,"Jet clip");
        var host=e.Get("host");
        host.Momentum=100;
        Check(e.SpendSweep("host",true) && host.Momentum==60 && !e.SpendSweep("host",true),"Double roller");
        for(int i=0;i<3;i++)
        {
            host.Momentum=0;
            Check(e.CatchCurl("host","host"),"Latch");
        }
        Check(host.GoldenCuts==28 && e.Get("peer").GoldenCuts==16,"Independent rush perks");
        for(int i=0;i<4;i++)
        {
            Check(e.PlacePad("host",i,100+i*100,0,100,0),"Four presses");
            e.CreditPad(i,i,80000);
        }
        host.Momentum=59;
        Check(e.DispatchPad("host",2)==0,"Not enough charge");
        host.Momentum=100;
        int manifest;
        Check(e.PadDispatchAmount("host",2,out manifest)==320000 && manifest==15,"Full route");
        int toFill=e.BufferCapacity-239999;
        while(toFill>0)
        {
            e.CreditWax("host",2,Math.Min(host.Capacity,toFill));
            int shipped=e.Deposit("host");
            if(shipped<=0) throw new Exception("Stalled oven");
            toFill-=shipped;
        }
        long stock=e.Delivered;
        Check(e.PadDispatchAmount("host",2,out manifest)==160000 && manifest==12,"One mWU shy of three");
        Check(e.DispatchPad("host",2)==160000 && host.Momentum==40 && e.Delivered==stock+160000 &&
            e.Pads[0].Stored==80000 && e.Pads[1].Stored==80000 && e.Pads[3].Stored==0 && e.Pads[2].Stored==0,
            "Selected first, complete parcels and one stamp fee");
        e=Economy.Decode(e.Encode());
        Check(e.DispatchPad("host",0)==0 && e.Pads[1].Stored==80000,"Duplicate freight blocked after load");
        e.Tick(1000000);
        e.Get("host").Momentum=60;
        Check(e.DispatchPad("host",0)==160000 && e.Get("host").Momentum==0,"Exact postage");
        e.Get("host").Momentum=87; e.CreditWax("host",0,330000);
        Check(e.Dispatch("host")==330000 && e.Get("host").Momentum==27,"Personal dispatch retains reserve");
        Check(e.Buy("host",UpgradeId.CargoFrame),"Cargo frame after the ordinary blueprint chain");
        e=Economy.Decode(e.Encode());
        host=e.Get("host");
        Check(host.Capacity==1320000 && !e.Has("peer",UpgradeId.CargoFrame),"Personal capacity after loading");
        host.Momentum=100;
        e.CreditWax("host",0,659999);
        Check(e.Dispatch("host")==0 && host.Momentum==100,"Larger parcel one mWU below half capacity");
        e.CreditWax("host",0,1);
        Check(e.Dispatch("host")==660000 && host.Momentum==40,"Larger parcel with the same postage");
    }

    static void RejectUpgrade(byte[] ledger,string reason)
    {
        bool rejected=false;
        try { Economy.Decode(ledger); } catch(InvalidDataException) { rejected=true; }
        Check(rejected,reason);
    }

    static void LockedUpgrades()
    {
        var book=new Economy("host",5);
        book.Join("peer");
        book.Leave("peer");
        var peer=book.Get("peer");
        peer.Upgrades=ShopCatalog.Flag(UpgradeId.Scraper)|ShopCatalog.Flag(UpgradeId.Run1);
        var bytes=book.Encode();
        // In schema 11 the shared flags follow the version, host ID and workshop balance.
        int shared=sizeof(int)+1+book.HostId.Length+sizeof(long);
        BitConverter.GetBytes(ShopCatalog.Flag(UpgradeId.Pad1)).CopyTo(bytes,shared);
        RejectUpgrade(bytes,"Shared pad before research");
        peer.Upgrades|=ShopCatalog.Flag(UpgradeId.Jump1);
        RejectUpgrade(book.Encode(),"Offline worker with an unresearched upgrade");

        Supply(book,1,380*Economy.Wu);
        Supply(book,2,18620*Economy.Wu);
        Check(book.Phase==3 && book.Buy("host",UpgradeId.Pad1) &&
            Economy.Decode(book.Encode()).Has("peer",UpgradeId.Jump1),"Researched upgrades survive together");
        peer.Upgrades|=ShopCatalog.Flag(UpgradeId.PowerGrip);
        RejectUpgrade(book.Encode(),"Research alone cannot unlock a later build's upgrade");
        book.AdvanceBuild(6);
        var loaded=Economy.Decode(book.Encode());
        Check(!loaded.IsOnline("peer") && loaded.Has("peer",UpgradeId.PowerGrip) &&
            loaded.Has("peer",UpgradeId.Pad1),"Personal and shared upgrades after a build change");
    }

    static void ResearchLedger()
    {
        var book=new Economy("host",6);
        Check(book.PhaseLimit==5 && book.Join("peer"),"Five shared stages");
        Supply(book,0,6620*Economy.Wu);
        Supply(book,1,380*Economy.Wu-1,"peer");
        var honey=book.Study(2);
        Check(book.Study(1).Done && !honey.Done && honey.Gathered==6999999 && honey.Tested==379999 &&
            honey.MissingWu==1 && honey.MissingSampleWu==1 && book.ResearchHint.Contains("379/380 WU Honigwachs"),
            "One guest cut short in both bars");
        book.CreditWax("peer",1,1);
        var synced=Economy.Decode(book.Encode());
        honey=synced.Study(2);
        Check(honey.Done && honey.MissingWu==0 && honey.MissingSampleWu==0 && synced.Phase==2 &&
            synced.Study().Stage==3 && synced.Study(3).MissingWu==12000 && synced.Study(3).MissingSampleWu==950,
            "Honey is included in total before depositing");
        var skipped=new Economy("host",6);
        Supply(skipped,2,77000*Economy.Wu);
        Check(skipped.Phase==1 && skipped.Study(2).MissingWu==0 && skipped.Study(2).MissingSampleWu==380 &&
            skipped.Study(5).MissingSampleWu==0 && !skipped.Study(5).Done,
            "Even when later samples are ready, the missing earlier stage remains necessary");
        Supply(skipped,1,380*Economy.Wu);
        Check(skipped.Study().Done && skipped.Study().Stage==5 && skipped.Study(5).Done,"All research complete");
        var classic=new Economy("host",4);
        Supply(classic,1,4700*Economy.Wu);
        classic.AdvanceBuild(6);
        var restored=Economy.Decode(classic.Encode());
        Check(restored.Study(2).Goal==4700 && restored.Study(2).Done && restored.Phase==2 && book.Study(2).Goal==7000,
            "Retain classic research targets across upgrade and save");
        Check(new Economy("host",3).Study().Done && new Economy("host",3).Study().Stage==0,"No chapters in legacy build");
    }

    static void Research()
    {
        Blueprints();
        LockedUpgrades();
        ResearchLedger();
        var e=new Economy("host",6);
        var starter=e.Study();
        Check(starter.Gathered==0 && !starter.Done && starter.Goal==900 && starter.Stage==1,"First research");
        for(int i=0;i<38;i++) { e.CreditWax("host",0,24000); e.Deposit("host"); e.Tick(20000); }
        var first=e.Study();
        Check(first.Gathered==912000 && first.Required==380 && first.Sample==1 && first.Goal==7000,"Honey sample");
        for(int i=0;i<257;i++) { e.CreditWax("host",1,24000); e.Deposit("host"); e.Tick(20000); }
        Check(e.Study().Stage==3 && e.Study().Sample==2 && e.Study().Required==950,"Sage sample");
        WaxBore bore;
        var feet=new WaxPoint(2,0,-1);
        var field=new WaxField(400,80,240,WaxField.DuneSeed(35761));
        long start=Mass(field);
        for(int layer=0;layer<=3;layer++)
        {
            Check(WaxProspector.Recommend(field,feet,layer,out bore),"Found layer");
            Check(bore.Roof>=bore.Ore && bore.Layer==layer && field.MaterialAt(bore.X,bore.Ore,bore.Z)==layer &&
                  field.GetDensity(bore.X,bore.Ore,bore.Z)>0,"Real core");
            for(int y=bore.Roof+1;y<field.Height;y++) Check(field.GetDensity(bore.X,y,bore.Z)==0,"Top of core");
        }
        Check(!WaxProspector.Core(field,-1,1,1,out bore) && !WaxProspector.Core(field,1,field.Depth,2,out bore) &&
              !WaxProspector.Recommend(field,feet,9,out bore),"Invalid probe");
        Check(field.Revision==0 && Mass(field)==start,"Non-invasive survey");
    }

    static void Rolling()
    {
        int count=0;
        for(int i=1;i<=8;i++)
        {
            count=RollingPass.Advance(count,.125f,true,true);
            Check(count==i,"Roll grows on lateral cuts");
        }
        Check(RollingPass.Advance(count,2.4f,false,true)==8 && RollingPass.Advance(count,3.2f,true,true)==0 &&
            RollingPass.Advance(count,.1f,true,false)==0 && RollingPass.Advance(4,.3f,false,true)==3,"Turns, expiry, tool swap");
        var book=new Economy("host",6);
        var player=book.Get("host");
        foreach(int tool in new[]{0,1,2,4,5,5})
        {
            var field=new WaxField();
            var replica=WaxField.Restore(field.Capture());
            int budget=player.SweepBudget(tool);
            var usual=replica.Cut(4,1.52f,2.4f,0,-1,1,tool,budget,3,widthScale:1.28f,sweep:true);
            replica=WaxField.Restore(field.Capture());
            int amount=RollingPass.Budget(budget);
            long m=Mass(field);
            var full=field.Cut(4,1.52f,2.4f,0,-1,1,tool,amount,3,widthScale:1.28f,sweep:true,roll:true);
            Check(full.MilliWu>usual.MilliWu && full.MilliWu<=amount && m-Mass(field)==full.MilliWu,"Stronger pass with real material");
            Check(replica.ApplyDelta(full.Delta) && replica.Revision==1 && replica.Capture().SequenceEqual(field.Capture()),"Roll fits a single delta");
            var rest=field.Cut(4,1.52f,2.4f,.77f,-1,1,tool,37,3,widthScale:1.7f,sweep:true,roll:true);
            Check(rest.MilliWu<=37 && Mass(field)==m-full.MilliWu-rest.MilliWu,"Nearly full");
            Console.WriteLine("Tool "+tool+"   "+usual.MilliWu+" -> "+full.MilliWu+" mWU");
            if(tool==5) player.Upgrades|=ShopCatalog.Flag(UpgradeId.FinalHeat);
        }
    }

    static WaxField Bridge(bool secondPost,int size)
    {
        var pit=new WaxField(8,6,8,7);
        using(var bytes=new MemoryStream())
        using(var writer=new BinaryWriter(bytes))
        {
            writer.Write(0x31444d57); writer.Write(7); writer.Write(1); writer.Write(0);
            int count=0;
            for(int z=0;z<8;z++)
            for(int y=2;y<6;y++)
            for(int x=0;x<8;x++)
            {
                if(y==2 && z==2 && (x==2 || secondPost && x==3)) continue;
                if(y==3 && x>=2 && z>=2 && (z-2)*6+x-2<size) continue;
                writer.Write((z*6+y)*8+x);writer.Write((byte)0);writer.Write(0f);count++;
            }
            bytes.Position=12; writer.Write(count);
            Check(pit.ApplyDelta(bytes.ToArray()),"Undercut setup");
        }
        return pit;
    }

    static void Overhang()
    {
        foreach(int size in new[]{1,2,6,12,19,28,29,36})
        foreach(bool anchored in new[]{false,true})
        foreach(int slack in new[]{-1,0,5000})
        {
            var f=Bridge(anchored,size);
            long before=Mass(f);
            int space=(size+1)*255+slack;
            var copy=WaxField.Restore(f.Capture());
            int commits=0; f.DeltaCommitted+=d=>commits++;
            var c=f.Cut(.625f,-.875f,-.05f,0,0,1,0,255,cargoSpace:space);
            bool falls=(!anchored || size==1) && size<=WaxField.PlateLimit && slack>=0;
            Check((c.Fracture!=null)==falls && c.MilliWu==255*(falls?size+1:1) && c.MilliWu<=space,
                "Only a loose whole plate "+size+" "+anchored+" "+slack+" "+c.MilliWu);
            if(falls) Check(c.Fracture.Length==size && c.Fracture.Select(i=>i>>8).Distinct().Count()==size &&
                c.Fracture.Sum(i=>i&255)==size*255,"Shape carries the old density");
            Check(commits==1 && f.Revision==2 && copy.ApplyDelta(c.Delta) && copy.ApplyDelta(c.Delta) &&
                before-Mass(f)==c.MilliWu && f.Capture().SequenceEqual(copy.Capture()),"No lost mass or double harvest");
        }
        var post=Bridge(false,9);
        var partial=post.Cut(.625f,-.875f,-.05f,0,0,1,0,254,cargoSpace:10000);
        Check(partial.Fracture==null && partial.MilliWu==254,"One point of support stays");
        var tip=post.Cut(.625f,-.875f,-.05f,0,0,1,0,100,cargoSpace:10000);
        Check(tip.Fracture.Length==9 && tip.MilliWu==2296,"Last point releases exact mass");
    }
    static void Sun()
    {
        var book=new Economy("host",6);
        var worker=book.Get("host");
        foreach(int tool in new[]{0,1,2,4,5,5})
        {
            int budget=worker.SunBudget(tool);
            var field=new WaxField();
            var replica=WaxField.Restore(field.Capture());
            long before=Mass(field);
            var blocked=field.Cut(4,1.52f,2.4f,0,-1,.3f,tool,budget,3,clearDistance:(o,d,r)=>.1f,sunburst:true);
            Check(!blocked.Sunburst && blocked.Delta==null && field.Revision==0,"Ray through workshop");
            var star=field.Cut(4,1.52f,2.4f,0,-1,.3f,tool,budget,3,sunburst:true);
            Check(star.Sunburst && star.MilliWu>worker.EdgeBudget(tool,1)*2 &&
                star.MilliWu<=budget && before-Mass(field)==star.MilliWu,"Sun mass");
            Check(replica.ApplyDelta(star.Delta) && replica.ApplyDelta(star.Delta) && replica.Revision==1 &&
                replica.Capture().SequenceEqual(field.Capture()),"Sun sync");
            var end=field.Cut(8,1.52f,2.4f,0,-1,.3f,tool,11,3,cargoSpace:11,sunburst:true);
            Check(end.MilliWu==11 && before-Mass(field)==11+star.MilliWu,"Sun into 11 mWU of free space");
            Console.WriteLine("Sun tool "+tool+"   "+star.MilliWu+" / "+budget+" mWU");
            if(tool==5) worker.Upgrades|=ShopCatalog.Flag(UpgradeId.FinalHeat);
        }
    }

    static void PressRoute()
    {
        var e=new Economy("host",6);
        for(int i=0;i<40;i++) { e.CreditWax("host",0,24000); e.Deposit("host"); e.Tick(20000); }
        Check(e.Buy("host",UpgradeId.Pad1) && e.PlacePad("host",0,400,26,302,0),"Route setup");
        var p=e.Pads[0]; int edition=p.Edition;
        var path=new[]{new RailPoint(1310,905),new RailPoint(1190,500),new RailPoint(420,914)};
        Check(!e.GuidePad("host",0,edition,new RailPoint[0]) && !e.GuidePad("guest",0,edition,path) &&
            !e.GuidePad("host",2,edition,path) && !e.GuidePad("host",0,edition,new RailPoint[9]),"Invalid press order");
        foreach(var point in new[]{new RailPoint(0,51),new RailPoint(400,310),new RailPoint(9800,5900),
                                     new RailPoint(500,5987),new RailPoint(int.MinValue,int.MaxValue)})
            Check(!e.GuidePad("host",0,edition,new[]{point}),"Invalid path point");
        Check(e.GuidePad("host",0,edition,path) && !e.GuidePad("host",0,edition,path),"Stale edition");
        path[0]=new RailPoint(110,110);
        Check(p.Point(0).X==1310 && p.RouteCount==3,"Copy route");
        int steps=0;
        while(p.Driving && ++steps<200)
        {
            double remaining=p.Point(0).DistanceTo(p.Xcm,p.Zcm);
            int count=p.RouteCount;
            var next=p.Next();
            Check(next.DistanceTo(p.Xcm,p.Zcm)<=20.71 && e.DrivePad(0,26,true) &&
                p.Xcm==next.X && p.Zcm==next.Z,"Bounded movement");
            Check(p.RouteCount<count || p.Point(0).DistanceTo(p.Xcm,p.Zcm)<remaining,"Positive progress");
            var bytes=e.Encode();
            e=Economy.Decode(bytes); p=e.Pads[0];
            Check(e.Encode().SequenceEqual(bytes),"Press route roundtrip");
        }
        Check(steps<200 && steps>100 && !p.Driving && p.Xcm==420 && p.Zcm==914,"All stops reached");
        Check(e.GuidePad("host",0,p.Edition,path) && !e.DrivePad(0,400,true) && !p.Driving,"Steep ledge");
        Check(e.GuidePad("host",0,p.Edition,path) && !e.DrivePad(0,26,false) && !p.Driving,"No supporting wax");
        Check(e.GuidePad("host",0,p.Edition,path),"Reassign");
        e.CreditPad(0,0,e.PadCapacity);
        Check(!e.DrivePad(0,26,true) && p.Driving && p.Xcm==420,"Full cargo suspends route");
        Check(e.CollectPad("host",0)>0 && e.DrivePad(0,26,true),"Collect resumes route");
        Check(!e.RecoverPad("host",0) && p.Driving && e.Deposit("host")==24000,"Full bag cannot lose rest cargo or route");
        Check(e.RecoverPad("host",0) && !p.Driving && !p.Placed,"Packing clears route");
        Check(e.PlacePad("host",0,500,130,320,2) && !e.GuidePad("host",0,p.Edition,path),"No driving on wall");
        var damaged=e.Encode(); damaged[damaged.Length-1-16-8*BeaconDesign.Count]=255;
        bool rejected=false;
        try { Economy.Decode(damaged); } catch(System.IO.InvalidDataException) { rejected=true; }
        Check(rejected,"Reject truncated paths");
    }

    static void Beacons()
    {
        var e=new Economy("host",6);
        var d=new BeaconDesign().Dye(1,2,3,1);
        Check(d.Valid && !e.MayCast(0) && !e.TurnBeacon("host",0,0,d),"No free early commission");
        e.CreditWax("host",0,12000); e.Deposit("host");
        Check(e.MayCast(0) && !e.MayCast(1) && !e.MayCast(-1) && !e.MayCast(6),"First ribbon");
        int amount=e.Queued; long money=e.Get("host").Money;
        var rng=new Random(2581);
        ulong previous=0;
        for(int i=0;i<256;i++)
        {
            int a=rng.Next(8),b=rng.Next(8),c=rng.Next(5),twist=rng.Next(4);
            d=d.Dye(a,b,c,twist);
            var radii=new int[12];
            for(int j=0;j<12;j++) { radii[j]=rng.Next(16); d=d.Turn(j,radii[j]); }
            Check(d.Valid && d.Pattern==c && d.Ground==a && d.Trim==b && d.Twist==twist,"Inlay and colour");
            Check(!e.TurnBeacon("visitor",0,previous,d) && !e.TurnBeacon("host",1,previous,d) &&
                e.TurnBeacon("host",0,previous,d) && !e.TurnBeacon("host",0,previous,d.Turn(5,9)),"Commit exactly once");
            e=Economy.Decode(e.Encode()); var stored=e.Lantern(0);
            Check(stored.Bits==d.Bits && e.Queued==amount && e.Get("host").Money==money,"Cast preserved");
            for(int j=0;j<12;j++) Check(stored.Width(j)==radii[j],"Stored profile");
            previous=d.Bits;
        }
        Check(!e.TurnBeacon("host",0,previous,new BeaconDesign(ulong.MaxValue)) &&
              !e.TurnBeacon("host",0,previous,new BeaconDesign(previous|(7UL<<54))) &&
              !e.TurnBeacon("host",0,previous,default(BeaconDesign)),"Invalid profiles");
    }

    static int Casts()
    {
        int before=checks;
        var fill=new MouldFill();
        fill.Set(default(BladeProfile));
        Check(fill.Closest(0,0,10)==-1 && !fill.Full && !fill.HasRoom(2),"Empty bed");
        fill.Set(WorkshopPatterns.Samples[0]);
        Check(fill.Pockets==2 && fill.Closest(3,1,.6f)==-1,"Separate impressions");
        fill.Pour(-1,.3f); fill.Pour(1,float.NaN); fill.Pour(1,float.PositiveInfinity);
        fill.Pour(1,-1); fill.Pour(2,30);
        Check(fill.Fraction==0,"Invalid or missed pour");
        fill.Pour(1,fill.Duration*.25f);
        Check(Math.Abs(fill.Fraction-.25f)<.00001f && fill.Level(8)>0 && fill.Level(5)==0,"Conserved volume and no leakage");
        fill.Pour(22,2);
        Check(fill.FilledPockets==1 && !fill.Full && !fill.HasRoom(1) && fill.HasRoom(5) && fill.Fraction==.5f,"One full pocket");
        fill.Pour(1,2);
        Check(fill.Fraction==.5f,"No overfill");
        fill.Pour(5,2);
        Check(fill.Full && fill.Fraction==1 && fill.Closest(0,0,10)==-1,"Both full");
        fill.Set(new BladeProfile(1|(1<<8)));
        fill.Pour(0,2);
        Check(fill.Pockets==2 && !fill.Full && fill.Level(8)==0,"Diagonals stay separate");
        Check(fill.Pocket(0)!=fill.Pocket(8) && fill.Pocket(1)==0 && fill.Pocket(-1)==0,"Independent channel IDs");
        for(int start=0;start<MouldFill.Size;start++)
        for(int end=0;end<MouldFill.Size;end++)
        {
            var path=WorkshopPatterns.Stroke(default(BladeProfile),start,end,true,false);
            fill.Set(path);
            Check(fill.Pockets==1 && fill.Pocket(start)==fill.Pocket(end) &&
                path.CellCount==1+Math.Abs(start%7-end%7)+Math.Abs(start/7-end/7),"Connected line");
            Check(WorkshopPatterns.Stroke(path,end,start,false,false).IsEmpty,"Reversible stroke");
            var both=WorkshopPatterns.Stroke(default(BladeProfile),start,end,true,true);
            Check(both.Bits==(path.Bits|WorkshopPatterns.Reflect(path).Bits) &&
                WorkshopPatterns.Stroke(both,end,start,false,true).IsEmpty,"Reversible mirror");
        }
        var random=new Random(71041);
        for(int n=0;n<512;n++)
        {
            var shape=n<6?WorkshopPatterns.Samples[n]:new BladeProfile(random.Next(1,1<<28));
            Check(WorkshopPatterns.Reflect(WorkshopPatterns.Reflect(shape)).Bits==shape.Bits,"Mirror twice");
            fill.Set(shape);
            int visits=0;
            while(!fill.Full && visits++<28)
            {
                int current=fill.Closest(random.Next(7),random.Next(4),10);
                int pockets=fill.FilledPockets;
                float fraction=fill.Fraction;
                fill.Pour(current,fill.Duration);
                Check(fill.FilledPockets==pockets+1 && fill.Fraction>fraction && fill.Fraction<=1,"One connected pocket");
            }
            Check(fill.Full && fill.FilledPockets==fill.Pockets,"No unreachable pocket");
            for(int i=0;i<28;i++) Check(fill.Level(i)==(shape.Has(i%7,i/7)?1:0),"Mask and fill agree");
        }
        foreach(int hz in new[]{30,45,60,90,144})
        {
            fill.Set(new BladeProfile((1<<28)-1));
            for(int i=0;i<hz;i++) fill.Pour(24,1f/hz);
            Check(Math.Abs(fill.Fraction*fill.Duration-1)<.0001f,"Rate independent volume");
        }
        var history=new WorkshopHistory<int>();
        history.Clear(0);history.Edit(1);history.Edit(7,true);history.Edit(15,true);
        Check(history.Step(false)==0 && !history.CanUndo && history.Step(true)==15,"One drag, one undo");
        history.Step(false); history.Edit(2);
        Check(!history.CanRedo && history.Step(true)==2,"Branch discards redo");
        for(int n=1;n<=90;n++) history.Edit(n);
        for(int i=0;i<48;i++) history.Step(false);
        Check(!history.CanUndo && history.Step(false)==42 && history.Step(true)==43,"History bounded");
        return checks-before;
    }

    public static void Main() { Orders(); PadFreight(); PressRoute(); Beacons(); Geometry(); Express(); Cup(); Research(); Rolling(); Overhang(); Sun(); Console.WriteLine("PASS "+checks+" Goldschicht checks"); Console.WriteLine("PASS "+Casts()+" casting and history checks"); }
}
