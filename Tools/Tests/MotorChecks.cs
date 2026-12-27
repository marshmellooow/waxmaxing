using System;
using System.IO;
using System.Linq;
using WaxMaxing.Domain;
using WaxMaxing.World;

static partial class MotorChecks
{
    static int checks;
    static void Check(bool ok,string reason)
    {
        checks++;
        if(!ok) throw new Exception(reason);
    }
    static WaxField World(int seed)
    {
        return new WaxField(400,80,240,WaxField.DuneSeed(seed));
    }
    static bool Order(Economy book,MotorAction action,int slot=0,int value=0,string id="a")
    { return book.Operate(id,MotorCommand.Make(action,slot,value)); }
    static void Tick(MotorWorks line,Economy book,WaxField w,int n=1)
    {
        for(int i=0;i<n;i++) { line.StepFleet(book,w,100); book.Tick(100); }
    }

    static void Session()
    {
        var b=new Economy("a",6);
        Check(!Order(b,MotorAction.Commission),"No early unlock");
        Check(b.IssueTestFleet() && b.Join("b") && b.Join("c") && b.Join("d"),"Four crew");
        Check(!Order(b,MotorAction.Commission) && !Order(b,MotorAction.Freight,0,0,"c"),"Cannot rearm freight");
        Check(!b.Operate("b",-1) && !b.Operate("e",0) && !b.Operate("a",127),"Unknown request");
        Check(!Order(b,MotorAction.Quarry,1,400) && !Order(b,MotorAction.Deploy,2,240<<9),"Out of bounds");
        Check(Order(b,MotorAction.TakeWheel,0,0,"b") && !Order(b,MotorAction.TakeWheel,0),"Exclusive");
        Check(!Order(b,MotorAction.TakeWheel,1,0,"b") && !Order(b,MotorAction.LetGo),"One machine per crew member");
        var w=World(345);
        var mirror=WaxField.Restore(w.Capture());
        w.DeltaCommitted+=bytes=>Check(mirror.ApplyDelta(bytes),"Remote cell delta");
        var line=new MotorWorks();
        Check(!b.Operate("a",MotorCommand.Stick(0,100,10,false,false)),"No remote hijack");
        Check(b.Operate("b",MotorCommand.Stick(0,100,0,true,false)),"Steer");
        Tick(line,b,w,5);
        var m=b.Motor(0);
        Check(m.Z>6 && m.Raised>0 && m.Charge==2500,"Vehicle moves / uses boost");
        Check(!Order(b,MotorAction.Blade,0,0) && Order(b,MotorAction.Blade,0,0,"b"),"Blade owner");
        long old=m.Raised;
        Tick(line,b,w,8);
        Check(m.Raised==old && m.Speed==0,"Coast and watchdog brake");
        Check(Order(b,MotorAction.Blade,0,1,"b") && b.Operate("b",MotorCommand.Stick(0,0,0,false,true)),"Mill");
        Tick(line,b,w,2);
        Check(m.Raised>old && m.Milling,"Stationary milling");
        var net=Economy.Decode(b.Encode());
        Check(net.Driving("b")==0 && net.Motor(0).Stored==m.Stored && net.Motor(0).Milling,"Mirror state");
        b.Leave("b");
        Check(m.Pilot==null && !m.Milling && Order(b,MotorAction.TakeWheel),"Release on disconnect");
        Tick(line,b,w,51);
        Check(m.Pilot==null && m.Stored==0 && b.Delivered==m.Raised,"Release on timeout");
        Check(Order(b,MotorAction.Quarry,0,MotorCommand.Point(50,90)),"Plan");
        Check(!Order(b,MotorAction.Series,1,MotorCommand.Point(70,80)) && !Order(b,MotorAction.Salvage,2),"No overlap");
        Check(!Order(b,MotorAction.Deploy) && !Order(b,MotorAction.TakeWheel),"No clobber");
        Check(Order(b,MotorAction.Pause) && Order(b,MotorAction.Pause),"Pause then resume");
        Tick(line,b,w,100);
        int stripe=m.Stripe;
        Check(stripe>0 && Order(b,MotorAction.Pause),"Active pause");
        Tick(line,b,w,40);
        Check(stripe==m.Stripe && Order(b,MotorAction.TakeWheel,2,0,"d"),"No progress during pause");
        Check(w.Capture().SequenceEqual(mirror.Capture()),"Identical terrain");
        string path=Path.Combine(Path.GetTempPath(),"WaxMotor-"+Guid.NewGuid().ToString("N")+".probe");
        try
        {
            GameSave.Write(path,b,w.Seed,w.Capture(),null);
            var save=GameSave.Load(path);
            var restored=save.Game;
            Check(restored.OnlineCount==1 && restored.Motor(2).Pilot==null && restored.Motor(0).Paused &&
                restored.Motor(0).Stripe==stripe && restored.MotorWax==b.MotorWax,"Save cargo / job, not the driver");
            Check(Order(restored,MotorAction.Pause),"Continue saved job");
            Tick(new MotorWorks(),restored,WaxField.Restore(save.World),80);
            Check(restored.Motor(0).Stripe>stripe && restored.MotorWax>b.MotorWax,"Saved route continued");
        }
        finally { File.Delete(path); File.Delete(path+".lock"); }
        Check(Order(b,MotorAction.Cancel) && m.Job==MotorJob.None,"Abort job");
        Check(Order(b,MotorAction.TakeWheel) && Order(b,MotorAction.Freight,0,0),"Freight off");
        for(int i=0;i<130;i++)
        {
            b.Operate("a",MotorCommand.Stick(0,100,0,false,false));
            Tick(line,b,w);
        }
        Check(m.Full,"Cap respected");
        long full=m.Raised;
        Tick(line,b,w,3);
        Check(full==m.Raised && Order(b,MotorAction.Unload) && m.Stored==0 && !Order(b,MotorAction.Unload),"Full stop and single delivery");
        Check(Order(b,MotorAction.Satchel,0,1,"c"),"Independent bag");
        b.CreditWax("a",0,20000); b.CreditWax("c",1,20000);
        Tick(line,b,w,21);
        Check(b.Get("c").Inventory==20000,"Freight really off");
        Check(Order(b,MotorAction.Freight,0,1),"Freight back on");
        Tick(line,b,w,21);
        Check(b.Get("c").Inventory==20000,"Below threshold");
        b.CreditWax("c",1,b.Get("c").Capacity*3/4-20000);
        Tick(line,b,w,21);
        Check(b.Get("a").Inventory==20000 && b.Get("c").Inventory==0,"Own satchel opt-in");
        byte[] corrupt=b.Encode(); corrupt[corrupt.Length-1]=255;
        try { Economy.Decode(corrupt); throw new Exception("Invalid order accepted"); } catch(InvalidDataException) {}
    }

    static void Purchases()
    {
        var b=new Economy("a",6);
        Check(b.IssueTestFleet(),"Purchasing crew");
        var world=World(23973);
        var line=new MotorWorks();
        int receipts=0;
        line.Purchased=(id,item)=>{ receipts++; Check(b.Has(id,item),"Purchase confirmation"); };
        b.FundTestPurse(false,25000);
        b.FundTestPurse(true,25000);
        Check(b.Join("b") && b.WorkshopMoney==25000*Economy.Coin,"Fund before joining");
        b.Get("b").Money=20000*Economy.Coin;
        Check(!Order(b,MotorAction.Purchase,0,(int)UpgradeId.FurnaceSpeed3,"b"),"Guest cannot schedule workshop money");
        Check(!Order(b,MotorAction.Purchase,0,5598),"Unknown offer");
        Check(!Order(b,MotorAction.Purchase,0,(int)UpgradeId.FinalHeat),"Already owned");
        Check(Order(b,MotorAction.Purchase,0,(int)UpgradeId.FurnaceSpeed3),"Workshop plan");
        Check(Order(b,MotorAction.Purchase,0,(int)UpgradeId.Flame,"b"),"Personal plan");
        long wallet=b.Get("b").Money;
        long till=b.WorkshopMoney;
        b.Leave("b");
        b=Economy.Decode(b.Encode());
        Check(b.PlanSteps("a",UpgradeId.FurnaceSpeed3).Count==3 && b.Get("b").Money==wallet,"No prepayment");
        Tick(line,b,world,80);
        Check(b.Has("a",UpgradeId.FurnaceSpeed3) && b.WorkshopMoney==till-(150+430+2700)*Economy.Coin &&
            b.PurchasePlan("a")==UpgradeId.None && receipts==3,"Only required upgrades");
        Check(!b.Has("b",UpgradeId.Flame) && b.PurchasePlan("b")==UpgradeId.Flame &&
            b.Get("b").Money==wallet && b.Join("b"),"No spending offline");
        Tick(line,b,world,20);
        Check(b.Has("b",UpgradeId.Flame) && b.Get("b").Money==wallet-4200*Economy.Coin &&
            b.PurchasePlan("b")==UpgradeId.None && receipts==4,"Resume once");
        Check(Order(b,MotorAction.Purchase,0,(int)UpgradeId.Bag6) && Order(b,MotorAction.Purchase),"Start and cancel");
        Tick(line,b,world,60);
        Check(!b.Has("a",UpgradeId.Bag1) && receipts==4,"No charges after cancellation");
        var poor=new Economy("a",6);
        poor.IssueTestFleet();
        Check(Order(poor,MotorAction.Purchase,0,(int)UpgradeId.Bag6),"Defer purchase");
        Tick(new MotorWorks(),poor,world,30);
        Check(!poor.Has("a",UpgradeId.Bag1) && poor.PurchasePlan("a")==UpgradeId.Bag6,"No debt");
    }

    static void Gates()
    {
        var b=new Economy("a",6);
        b.IssueTestFleet(); b.Join("b");
        var w=World(903);
        var line=new MotorWorks();
        for(int i=0;i<3;i++)
        {
            Check(Order(b,MotorAction.TakeWheel,i) && !Order(b,MotorAction.GoldLine,i,1,"b") &&
                !Order(b,MotorAction.GoldLine,i,2) && Order(b,MotorAction.GoldLine,i,1),"Gold line owner");
            var m=b.Motor(i);
            Tick(line,b,w);
            Check(m.GoldLine && m.GateMs>0,"Live target");
            Order(b,MotorAction.Blade,i,0);
            for(int t=0;t<42;t++)
            {
                b.Operate("a",MotorCommand.Stick(i,100,0,false,false));
                Tick(line,b,w);
            }
            Check(m.Gates==0 && m.Raised==0,"No reward for a lifted blade");
            Order(b,MotorAction.Blade,i,1);
            int elapsed=0;
            while(m.Gates<9 && elapsed++<700)
            {
                double bearing=Math.Atan2(m.GateX-m.X,m.GateZ-m.Z)*180/Math.PI;
                double delta=(bearing-m.Heading+540)%360-180;
                int gas=Math.Abs(delta)>70?0:Math.Abs(delta)>27?43:91;
                b.Operate("a",MotorCommand.Stick(i,gas,(int)(delta*7),false,false));
                Tick(line,b,w);
                Check(m.X>=0 && m.X<=100 && m.Z>=0 && m.Z<=60 && m.GateX>=3 && m.GateX<=97 &&
                    m.GateZ>=3 && m.GateZ<=57,"Target on the map");
            }
            Check(m.Streak>=6 && m.Gates>=9 && m.GoldMs>0 && m.Charge==3000,"Steer through gates");
            var copy=Economy.Decode(b.Encode());
            Check(copy.Motor(i).GateMs==m.GateMs && copy.Motor(i).GoldLine && copy.Motor(i).GateX==m.GateX &&
                copy.Motor(i).GoldMs==m.GoldMs && copy.Motor(i).BestStreak==m.BestStreak,"Share driving challenge");
            long old=m.Raised;
            for(int t=0;t<130;t++)
            {
                b.Operate("a",MotorCommand.Stick(i,0,0,false,false));
                Tick(line,b,w);
            }
            Check(m.Streak==0 && m.GoldMs==0 && m.Gates==9 && m.Raised-old<70000,"Timed bonus and streak end");
            Check(Order(b,MotorAction.LetGo,i) && m.BestStreak>=6 && !m.GoldLine,"Record kept after driving");
            Console.WriteLine("Slalom "+i+" | "+m.Gates+" gates | streak "+m.BestStreak+" | "+elapsed/10f+" s");
        }
    }

    static void Freight()
    {
        var b=new Economy("a",6);
        b.IssueTestFleet();
        b.FundTestPurse(true,6000);
        Check(b.Buy("a",UpgradeId.Pad1) && b.Buy("a",UpgradeId.Pad2) && b.Buy("a",UpgradeId.Pad4) &&
            b.Join("b") && b.Join("c") && b.Join("d"),"Four press workshop");
        long start=b.WorkshopMoney;
        int baseLoad=b.BufferCapacity-9000;
        for(int left=baseLoad;left>0;)
        {
            int amount=Math.Min(left,b.Free("a"));
            b.CreditWax("a",0,amount);
            Check(b.Deposit("a")==amount,"Prime furnace");
            left-=amount;
        }
        int guestLoad=b.Get("b").Capacity*3/4;
        b.CreditWax("b",1,guestLoad);
        Check(Order(b,MotorAction.Satchel,0,1,"b") && b.CollectFreight(8)==9000 &&
            b.WaitingForPickup("b") && b.Get("b").Inventory==guestLoad-9000,"Partial satchel stays in queue");
        b=Economy.Decode(b.Encode());
        Check(b.WaitingForPickup("b") && b.Queued==b.BufferCapacity,"Save blocked pickup");
        for(int i=0;i<4;i++)
        {
            Check(b.PlacePad("a",i,1000+500*i,25,2200,1),"Place pad");
            b.CreditPad(i,0,45000); b.CreditPad(i,2,65000);
        }
        int onboard=0;
        for(int i=0;i<3;i++)
        {
            var m=b.Motor(i);
            b.BookCut(m,3,m.Capacity);
            onboard+=m.Capacity;
        }
        Check(b.CollectFreight(0)==0 && b.Pads.All(p=>p.Stored==110000),"Full means zero movement");
        var line=new MotorWorks();
        var w=World(325);
        for(int i=0;i<40;i++)
        {
            Tick(line,b,w,20);
            int stored=b.Pads.Sum(p=>p.Stored)+Enumerable.Range(0,3).Sum(n=>b.Motor(n).Stored)+b.Get("b").Inventory;
            Check(stored+b.FreightSent==onboard+440000+guestLoad && b.Queued<=b.BufferCapacity,"Conservation during overload");
            if(i==10) Check(b.Pads.All(p=>p.Stored==0) && b.Get("b").Inventory==0 &&
                !b.WaitingForPickup("b"),"No starved small sources or stranded remainder");
        }
        long expected=(baseLoad*100L+guestLoad*140L+4*(45000L*100+65000L*185)+onboard*260L)*(Economy.Coin/100000);
        Check(b.Queued==0 && b.Delivered==baseLoad+b.FreightSent && b.FreightSent==onboard+440000+guestLoad &&
            b.WorkshopMoney-start==expected/5,"Exact mixed-cargo furnace credit");
        long contracts=(4+7+12+24+46+74)*Economy.Coin;
        Check(b.Tier(OrderLine.Delivery)==6 && new[]{"a","b","c","d"}.All(id=>b.Get(id).Money==expected/5+contracts/4),
            "Four equal personal shares plus six delivery bonuses");
        Console.WriteLine("Mixed freight | 3 vehicles + 4 pads + partial bag | "+b.Delivered+" mWU | 4 accounts + workshop balanced");
    }

    static void Plans()
    {
        var b=new Economy("a",6);
        var w=World(2384);
        var line=new MotorWorks();
        int ten=ExtractionPlan.Order(10,7);
        Check(!Order(b,MotorAction.Plan,0,ten),"No plan without vehicles");
        Check(b.IssueTestFleet() && b.Join("b"),"Plan crew");
        Check(!Order(b,MotorAction.Plan,0,ten,"b") && !Order(b,MotorAction.Plan,1,ten) &&
            !Order(b,MotorAction.Plan,0,7) && !Order(b,MotorAction.Plan,0,511),"No unauthorised plans");
        Check(Order(b,MotorAction.TakeWheel,1,0,"b"),"Guest takes wheel first");
        Check(Order(b,MotorAction.Quarry,2,MotorCommand.Point(190,90)) && Order(b,MotorAction.Pause,2),"Own assignment");
        Check(Order(b,MotorAction.Plan,0,ten) && !Order(b,MotorAction.Plan,0,ten),"No replacement");
        Tick(line,b,w,30);
        Check(b.Plan.Output>0 && b.Plan.Plots==1 && b.Plan.Assigned(0) && b.Motor(1).Pilot=="b" &&
            !b.Plan.Assigned(2) && b.Motor(2).Paused,"Keep drivers and separate jobs");
        Check(!Order(b,MotorAction.PlanPause,0,1,"b") && !Order(b,MotorAction.Cancel,0,0,"b"),"Host control");
        Check(Order(b,MotorAction.PlanPause,0,1) && b.PlanSeconds()<0,"Pause entire schedule");
        byte[] snap=b.Encode();
        b=Economy.Decode(snap);
        Check(snap.SequenceEqual(b.Encode()),"Keep plan after reload");
        long start=b.Plan.Output;
        Tick(line,b,w,80);
        Check(b.Plan.Output==start && b.Plan.ElapsedMs==3000 && b.Plan.Status==PlanStatus.Paused,"Saved pause");
        Check(Order(b,MotorAction.PlanPause) && b.Motor(1).Pilot==null,"Resume after vacant seat");
        Tick(line,b,w,40);
        Check(b.Plan.Assigned(1) && b.Plan.Output>start && b.Motor(2).Paused,"Free vehicle joins");
        Check(Order(b,MotorAction.Cancel,1) && !b.Plan.Includes(1),"Withdraw a machine");
        Tick(line,b,w,6700);
        Check(b.Plan.Status==PlanStatus.Reached && b.Plan.Output==10000000 && b.MotorWax==b.Plan.Output &&
            b.Motor(0).Job==MotorJob.None && b.Motor(1).Job==MotorJob.None && b.Motor(2).Paused,"Exact 10,000 WU, no spill");
        Check(Order(b,MotorAction.Plan,0,ExtractionPlan.Order(25,1)),"Replace finished plan");
        Tick(line,b,w,100);
        Check(Order(b,MotorAction.Plan) && b.Plan.Status==PlanStatus.Stopped && b.Motor(0).Job==MotorJob.None &&
            b.Motor(2).Paused,"Stop leaves manual work intact");
        Check(Order(b,MotorAction.Cancel,2) && Order(b,MotorAction.Plan,0,ExtractionPlan.Order(50,7)),"Three machines");
        int fixedForecast=b.PlanSeconds();
        Tick(line,b,w,8000);
        Check(b.Plan.Status==PlanStatus.Reached && b.Plan.Output==50000000 && b.Plan.Plots>=3,"Exact three-seat limit");
        Check(fixedForecast>0 && Math.Abs(fixedForecast*1000-b.Plan.ElapsedMs)<30000,"Furnace limits the time estimate");
        Console.WriteLine("Fixed target | 50000.000 WU from "+b.Plan.Plots+" plots | "+b.Plan.ElapsedMs+" ms");
    }

    // Two automated blades, a third one passed between real seats. An exact
    // target must not advance when the only wax comes from a driver.
    static void MixedShift()
    {
        var b=new Economy("a",6);
        var w=World(57832);
        var line=new MotorWorks();
        var random=new Random(3419);
        string[] crew={"b","c","d"};
        Check(b.IssueTestFleet() && crew.All(id=>b.Join(id)),"Mixed crew");
        Check(Order(b,MotorAction.Plan,0,ExtractionPlan.Order(25,6)),"Reserve the Honigdachs");
        int elapsed=0,changes=0,snapshots=0,nextSwap=0;
        long pausedAt=-1,ownAt=-1,held=-1;
        string driver=null;
        while(b.Plan.Active && elapsed<720000)
        {
            if(elapsed>=nextSwap)
            {
                if(driver!=null)
                {
                    if(changes%2==0)
                    {
                        b.Leave(driver);
                        Check(b.Motor(0).Pilot==null && b.Join(driver),"Seat released on disconnect");
                    }
                    else Check(Order(b,MotorAction.LetGo,0,0,driver),"Return seat");
                }
                driver=crew[changes++%3];
                Check(Order(b,MotorAction.TakeWheel,0,0,driver) && Order(b,MotorAction.GoldLine,0,1,driver),"Next guest drives");
                nextSwap=elapsed+11000;
            }
            if(elapsed>=5000 && pausedAt<0)
            {
                Check(Order(b,MotorAction.PlanPause,0,1) && b.Plan.Assigned(1) && b.Plan.Assigned(2),"Pause both pilots");
                pausedAt=b.Plan.Output; ownAt=b.Motor(0).Raised;
            }
            if(elapsed>=12000 && b.Plan.Status==PlanStatus.Paused)
            {
                Check(b.Plan.Output==pausedAt && b.Motor(0).Raised>ownAt,"Driving during a pause");
                Check(Order(b,MotorAction.PlanPause),"Resume pilots");
            }
            if(elapsed>=31000 && held<0)
            {
                held=b.FreightSent;
                Check(Order(b,MotorAction.Freight,0,0),"Suspend collection");
            }
            if(elapsed>=58000 && !b.FreightOn)
            {
                Check(b.FreightSent==held && b.Motor(1).Full && b.Motor(2).Full,"Full machines wait without loss");
                Check(Order(b,MotorAction.Freight,0,1),"Resume collection");
            }
            var m=b.Motor(0);
            double bearing=Math.Atan2(m.GateX-m.X,m.GateZ-m.Z)*180/Math.PI;
            double turn=(bearing-m.Heading+540)%360-180;
            Check(b.Operate(driver,MotorCommand.Stick(0,Math.Abs(turn)>54?20:95,(int)(turn*7),false,false)),"Steer reserved vehicle");
            int dt=random.Next(14,79);
            line.StepFleet(b,w,dt); b.Tick(dt); elapsed+=dt;
            Check(b.Plan.Output==b.Motor(1).Raised+b.Motor(2).Raised && !b.Plan.Assigned(0),"Manual cuts never count toward the fixed order");
            Check(b.MotorWax==b.FreightSent+m.Stored+b.Motor(1).Stored+b.Motor(2).Stored,"Cargo preserved at every frame");
            if(elapsed/500>snapshots)
            {
                byte[] snapshot=b.Encode();
                Check(Economy.Decode(snapshot).Encode().SequenceEqual(snapshot),"Mixed session snapshot");
                snapshots++;
            }
        }
        Check(b.Plan.Status==PlanStatus.Reached && b.Plan.Output==25000000 && b.Driving(driver)==0 &&
            b.Motor(0).Raised>1000000 && b.Motor(0).Gates>=3,"Exact 25,000 WU beside a live race");
        Check(Order(b,MotorAction.LetGo,0,0,driver),"Return after goal");
        Tick(line,b,w,500);
        Check(b.Queued==0 && b.Delivered==b.MotorWax && b.MotorWax==25000000+b.Motor(0).Raised,"Mixed shift paid once");
        Console.WriteLine("Mixed shift | 25000 WU planned | "+b.Motor(0).Raised+" mWU driven | "+b.Motor(0).Gates+
            " gates | "+changes+" drives | "+snapshots+" snapshot round trips | "+elapsed+" ms");
    }

    static void Starter(int seed,int players=4,bool expedition=false)
    {
        var w=expedition?new WaxField(400,80,240,WaxField.ExpeditionSeed(seed)):World(seed);
        var b=new Economy("a",6,w.LayoutSeed);
        var crew=new[]{"a","b","c","d"}.Take(players).ToArray();
        Check(crew.All(id=>b.Join(id)) && b.OnlineCount==players,"All profiles present from the start");
        // A real hand blade removes the first 900 WU. Follow the surface from
        // above and make small deliveries. No starter kit or developer credit.
        int samples=0;
        var person=b.Get("a");
        for(int i=0;i<45;i++)
        {
            while(person.Inventory<20000 && samples<18000)
            {
                int column=samples/4;
                float x=1.125f+(column%112)*.25f,z=1.125f+(column/112)*.25f;
                int amount=Math.Min(20000-person.Inventory,person.EdgeBudget(0,++samples));
                var hit=w.Cut(x,w.MotorGround(x,z)+1.52f,z,0,-1,0,0,amount,person.Hardness(0));
                if(hit.MilliWu>0)
                {
                    Check(hit.Material==0 && hit.Delta!=null && hit.MilliWu<=amount,"Hand blade and cell delta");
                    b.CreditWax("a",hit.Material,hit.MilliWu);
                }
                b.Tick(125);
            }
            Check(b.Deposit("a")==20000,"Clear starter loads");
            b.Tick(15000);
        }
        Check(b.Phase==1 && Order(b,MotorAction.Commission) && !b.HasPilot &&
            b.MotorPower(0)==10000 && !Order(b,MotorAction.Quarry),"Manual starter at 900 WU");
        var line=new MotorWorks();
        int t=0;
        var m=b.Motor(0);
        // Use the same button and server inputs as a player looking for an amber vein.
        for(int i=0;i<12 && b.Extracted(1)<380000;i++)
        {
            WaxBore bore;
            Check(WaxProspector.Recommend(w,new WaxPoint(m.X,w.MotorGround(m.X,m.Z),m.Z),1,out bore),"Honey route");
            Check(Order(b,MotorAction.Deploy,0,MotorCommand.Point(bore.X,bore.Z)) && Order(b,MotorAction.TakeWheel),"Deposit");
            for(int j=0;j<190 && b.Extracted(1)<380000;j++)
            {
                b.Operate("a",MotorCommand.Stick(0,0,0,false,true));
                Tick(line,b,w); t++;
            }
            Check(Order(b,MotorAction.LetGo),"Leave starter");
        }
        Check(b.Extracted(1)>=380000 && b.Extracted(2)==0,"Honey without early sage");
        Check(Order(b,MotorAction.Deploy,0,MotorCommand.Point(165,165)) && Order(b,MotorAction.TakeWheel),"Start circuit");
        while(b.Phase==1 && t<10000)
        {
            b.Operate("a",MotorCommand.Stick(0,100,24,false,false));
            Tick(line,b,w); t++;
            if(b.Phase==1 && t%400==0)
                Check(!b.HasPilot && Economy.Decode(b.Encode()).MotorWax==b.MotorWax,"No early automation, safe save");
        }
        Check(b.Phase==2 && b.HasPilot && b.MotorPower(0)>=38000 && b.MotorWax>=6100000,"First full motor");
        Console.WriteLine("Starter "+seed+" | "+samples+" hand samples | 900 WU to F2 "+t/10+"s | honey "+b.Extracted(1)/1000+" WU | starter to full power");
        Check(Order(b,MotorAction.LetGo) && !b.Has("a",UpgradeId.Scraper),"No test upgrades");
        int site=ExtractionPlan.Order(ExtractionPlan.LaunchSite,7);
        Check(!b.CanStartPlan(ExtractionPlan.LaunchSite,3) && !Order(b,MotorAction.Plan,0,site,"b") &&
            Order(b,MotorAction.Plan,0,site),"Host and future recovery vehicle required");
        int fromTwo=b.PlanSeconds(),fromThree=0,fromFour=0;
        long start=b.MotorWax;
        bool confirmed=false,reloaded=false;
        int ms=0,stage5=0;
        int[] timing={16,17,33,45,144,72,5,109,50,21};
        for(int frame=0;ms<2200000 && b.Plan.Active;frame++)
        {
            int dt=timing[frame%timing.Length];
            line.StepFleet(b,w,dt);
            b.Tick(dt); ms+=dt;
            if(b.Phase>=3 && !confirmed)
            {
                fromThree=ms/1000+b.PlanSeconds();
                Check(!b.Has("a",UpgradeId.Scraper) && b.PlanSteps("a",UpgradeId.FinalHeat).Count==8,
                    "No purchase without consent, all eight steps from scratch");
                confirmed=Order(b,MotorAction.Purchase,0,(int)UpgradeId.FinalHeat);
                Check(confirmed,"Explicit authorisation");
            }
            if(b.Phase==4 && fromFour==0) fromFour=ms/1000+b.PlanSeconds();
            if(b.Phase==5 && stage5==0) stage5=ms;
            if(!reloaded && b.Motor(2).Job==MotorJob.Salvage && b.Motor(2).Bench>=5)
            {
                Check(b.Plan.Assigned(2) && !b.Plan.Assigned(0) && !b.Plan.Assigned(1) &&
                    !b.Motor(0).Busy && !b.Motor(1).Busy && b.FinaleUnlocked,"Only the recovery vehicle after F5");
                Check(Order(b,MotorAction.PlanPause,0,1),"Pause during recovery");
                long before=b.Plan.Output;
                b=Economy.Decode(b.Encode()); b.RestoreHostSession();
                Check(b.OnlineCount==1 && crew.All(id=>b.Join(id)) && b.OnlineCount==players,"Restore crew");
                w=WaxField.Restore(w.Capture()); line=new MotorWorks();
                var saved=new DigSite(w,6);
                Check(b.ExpeditionSeed==w.LayoutSeed && b.LoadedSchema==(expedition?12:11) &&
                    b.Motor(2).Area.Equals(saved.Landing) && b.Landing.Equals(saved.Landing),
                    "Same recovery strip, book and terrain after loading");
                Tick(line,b,w,30);
                Check(b.Plan.Output==before && b.Motor(2).Bench>=5 && b.Plan.Assigned(2) &&
                    Order(b,MotorAction.PlanPause),"Pause survives recovery save and reconnect");
                reloaded=true;
            }
        }
        Check(reloaded && b.Plan.Status==PlanStatus.Reached && b.Plan.Output==b.MotorWax-start &&
            b.Motor(2).Job==MotorJob.None && new DigSite(w,6).Survey(true).Ready && !b.Completed,
            "One order to a real open launch site across reload, no automatic launch. Balance: "+b.Get("a").Money/Economy.Coin);
        Check(new[]{fromTwo,fromThree,fromFour}.All(estimate=>Math.Abs(estimate*1000-stage5)<stage5*.15),
            "Stage estimates diverge: "+fromTwo+" / "+fromThree+" / "+fromFour+" vs "+stage5/1000);
        Console.WriteLine("Research ETA from phases 2, 3, 4 | "+fromTwo+"s / "+fromThree+"s / "+fromFour+"s | actual "+stage5/1000+"s");
        Tick(line,b,w,250);
        Check(b.Delivered==b.MotorWax+900000 && b.Queued==0 && b.FreightSent==b.MotorWax &&
            crew.Skip(1).Select(id=>b.Get(id).Money).Distinct().Count()<=1,"All personal shares");
        Check(Order(b,MotorAction.Plan,0,site),"Try an already cleared site");
        Tick(line,b,w,20);
        Check(b.Plan.Status==PlanStatus.Reached && b.Plan.Output==0 && b.Plan.Plots==0,"No repeat digging once unlocked");
        Check(b.CompleteFinale() && !Order(b,MotorAction.Plan,0,site),"Cannot repeat a completed campaign");
        Console.WriteLine("Crew "+seed+" | players "+players+" | one plan after F2 | F5 "+stage5+" ms | ready "+ms+" ms | "+
            (b.MotorWax-start)+" mWU autonomous | 8 purchases | host after purchase "+b.Get("a").Money/Economy.Coin+" coins");
    }

    static void AutoResearch(int seed)
    {
        var b=new Economy("a",6);
        var w=World(seed);
        var line=new MotorWorks();
        b.IssueTestTool(UpgradeId.HotTool);
        Check(Order(b,MotorAction.Commission) && !b.CanStartPlan(5,7) && Order(b,MotorAction.TakeWheel),"Learn first");
        for(int i=0;i<400 && !b.HasPilot;i++)
        {
            b.Operate("a",MotorCommand.Stick(0,95,34,false,false));
            Tick(line,b,w);
        }
        Check(Order(b,MotorAction.LetGo) && !Order(b,MotorAction.Plan,0,ExtractionPlan.Order(5,6)),"Need a usable machine");
        Check(Order(b,MotorAction.Plan,0,ExtractionPlan.Order(5,7)),"Single research order");
        long hand=b.MotorWax;
        int t=0;
        while(b.Plan.Active && t++<20000)
        {
            Tick(line,b,w);
            if(t%500==0) b=Economy.Decode(b.Encode());
        }
        Check(b.Phase==5 && b.Plan.Status==PlanStatus.Reached && !b.FinaleUnlocked && b.Plan.Plots>=3 &&
            b.MotorWax-hand==b.Plan.Output && b.Motor(2).Raised>0,"F5 from a single order");
        Check(!Order(b,MotorAction.Plan,0,ExtractionPlan.Order(5,7)) && b.Get("a").Inventory==0 &&
            b.WorkshopMoney>0 && b.Get("a").Money>0 && !b.Completed,"No unrequested purchases or launch");
        Tick(line,b,w,400);
        Check(b.MotorWax==b.Delivered && b.Queued==0,"All loads accounted for");
        Console.WriteLine("Plan seed "+seed+" | F5 "+t/10+"s | "+b.Plan.Plots+" plots | "+b.Plan.Output+" mWU | sage "+b.Extracted(2)/1000+" WU");
        int launch=ExtractionPlan.Order(ExtractionPlan.LaunchSite,4);
        Check(Order(b,MotorAction.Plan,0,launch),"Append recovery after research");
        Tick(line,b,w,45);
        Check(b.Plan.Active && b.Plan.Output==0 && b.Plan.Plots==0 && !b.FinaleUnlocked &&
            b.PurchasePlan("a")==UpgradeId.None,"Recovery waits for a separate authorisation");
        Check(Order(b,MotorAction.Quarry,0,MotorCommand.Point(26,93)) && Order(b,MotorAction.Pause,0) &&
            Order(b,MotorAction.Purchase,0,(int)UpgradeId.FinalHeat),"Independent claim on the site");
        Tick(line,b,w,90);
        Check(b.FinaleUnlocked && b.Plan.Plots==0 && b.Motor(0).Paused && b.Join("b") &&
            Order(b,MotorAction.TakeWheel,2,0,"b"),"No overlap");
        Check(Order(b,MotorAction.Cancel,0),"Free excavation");
        Tick(line,b,w,25);
        Check(b.Motor(2).Pilot=="b" && b.Plan.Output==0 && Order(b,MotorAction.LetGo,2,0,"b"),"Plan respects a driver");
        Tick(line,b,w,12);
        Check(b.Plan.Assigned(2) && b.Motor(2).Job==MotorJob.Salvage,"Dispatch on the next free cycle");
        for(int i=0;i<1200 && b.Plan.Output==0;i++) Tick(line,b,w);
        Check(b.Plan.Output>0 && b.Plan.Assigned(2) && Order(b,MotorAction.Cancel,2) &&
            b.Plan.Status==PlanStatus.Stopped && b.Motor(2).Job==MotorJob.None,"Withdraw required recovery vehicle");
        Check(Economy.Decode(b.Encode()).Plan.Status==PlanStatus.Stopped,"Stopped plan reloads");
    }

    static void Campaign(int seed)
    {
        var b=new Economy("a",6);
        var w=World(seed);
        var site=new DigSite(w,6);
        var line=new MotorWorks();
        b.IssueTestTool(UpgradeId.HotTool);
        Check(b.Phase==2 && Order(b,MotorAction.Commission),"Real phase two");
        long[] start=Enumerable.Range(0,4).Select(b.Extracted).ToArray();
        Check(!Order(b,MotorAction.Quarry) && !Order(b,MotorAction.TakeWheel,1),"Early gates");
        Check(!Order(b,MotorAction.Satchel,0,1),"Early satchel");
        Check(Order(b,MotorAction.TakeWheel),"First drive");
        int t=0;
        while(!b.HasPilot && t<400)
        {
            b.Operate("a",MotorCommand.Stick(0,95,34,false,false));
            Tick(line,b,w); t++;
        }
        Check(b.HasPilot && Order(b,MotorAction.LetGo),"Pilot learned");
        Check(Order(b,MotorAction.Quarry,0,MotorCommand.Point(130,105)),"First unattended pit");
        int stage=2;
        Console.Write("seed "+seed+" | driving "+(t/10f)+"s");
        while(t<30000 && b.Phase<5)
        {
            Tick(line,b,w);
            t++;
            if(t%500==0) Check(Economy.Decode(b.Encode()).Encode().SequenceEqual(b.Encode()),"Ledger during run");
            if(stage!=b.Phase)
            {
                stage=b.Phase; Console.Write(" | F"+stage+" "+t/10+"s");
                if(stage==3)
                {
                    Check(Order(b,MotorAction.Quarry,1,MotorCommand.Point(325,110)),"Second pilot");
                    Check(b.Buy("a",UpgradeId.Flame),"Buy flame");
                }
                if(stage==4)
                {
                    Check(!Order(b,MotorAction.Salvage,2),"No free finish");
                    Check(Order(b,MotorAction.Series,2,MotorCommand.Point(210,185)),"Series");
                    Check(b.Buy("a",UpgradeId.WideFlame),"Buy wide");
                }
            }
            if(b.Motor(0).Job==MotorJob.None && b.Motor(0).Runs==1)
                Check(Order(b,MotorAction.Quarry,0,MotorCommand.Point(226,95)),"Second deep pit");
        }
        Check(b.Phase==5 && b.Buy("a",UpgradeId.FinalHeat),"Kernel earned by crew");
        for(int i=0;i<3;i++) if(b.Motor(i).Working) Order(b,MotorAction.Cancel,i);
        long before=b.MotorWax;
        var estimate=w.Prospect(MotorPlot.At(MotorJob.Salvage,0,0),MotorJob.Salvage,3);
        Check(Order(b,MotorAction.Salvage,2),"Salvage with kernel");
        Check(!site.Survey(true).Ready,"Before salvage");
        while(t<45000 && b.Motor(2).Working) { Tick(line,b,w); t++; }
        Check(site.Survey(true).Ready && !b.Completed && b.Motor(2).Runs>0,"Only real clearance enables manual finale");
        Check(estimate.Total==b.MotorWax-before &&
            w.Prospect(MotorPlot.At(MotorJob.Salvage,0,0),MotorJob.Salvage,3).Total==0,"Forecast matches recovered mass");
        Tick(line,b,w,400);
        long[] cut=new long[4];
        for(int z=0;z<w.Depth;z++)
        for(int x=0;x<w.Width;x++)
        for(int y=0;y<w.Height;y++)
        {
            int diff=w.InitialDensity(x,y,z)-w.GetDensity(x,y,z);
            Check(diff>=0,"No added wax");
            if(diff>0) cut[w.MaterialAt(x,y,z)]+=diff;
        }
        for(int i=0;i<4;i++) Check(cut[i]==b.Extracted(i)-start[i],"Precise strata");
        Check(b.FreightSent==b.MotorWax && b.MotorWax==cut.Sum() && b.Queued==0 && b.FreightSent==b.Delivered,"No lost or duplicated wax");
        Check(new DigSite(WaxField.Restore(w.Capture()),6).Survey(true).Ready,"Excavation durable");
        Console.WriteLine(" | ready "+t/10+"s | "+b.MotorWax/1000+" WU | sage "+cut[2]/1000+" WU | ledger "+b.Encode().Length+" B");
    }
    // Independent reference: find the original roof and visit every reachable voxel.
    static MotorProspect ScanPlot(WaxField w,MotorPlot p,MotorJob job,int hardness,int stride,int passes)
    {
        var result=new MotorProspect();
        for(int z=p.Near+stride/2;z<p.Far;z+=stride)
        for(int x=p.Left+stride/2;x<p.Right;x+=stride)
        {
            if(job==MotorJob.Salvage && !p.InSalvageCut(x,z)) continue;
            int roof=w.Height-1;
            while(roof>=0 && w.InitialDensity(x,roof,z)==0) roof--;
            int bottom=job==MotorJob.Salvage?w.ZeroRow-48:roof+1-(job==MotorJob.Skim?8:4*passes);
            for(int y=roof;y>=Math.Max(0,bottom);y--)
            {
                int amount=w.GetDensity(x,y,z);
                if(amount==0) continue;
                int type=w.MaterialAt(x,y,z);
                if(type>hardness) break;
                result.Total+=amount;
                if(type==1) result.Honey+=amount;
                if(type==2) result.Sage+=amount;
                if(type==3) result.Core+=amount;
            }
        }
        return result;
    }

    static void CheckPlot(WaxField w,MotorPlot p,MotorJob job,int hardness,int stride,int passes)
    {
        var expected=ScanPlot(w,p,job,hardness,stride,passes);
        var actual=w.Prospect(p,job,hardness,stride,passes);
        Check(actual.Total==expected.Total && actual.Honey==expected.Honey && actual.Sage==expected.Sage &&
            actual.Core==expected.Core,"Plot mass "+job+" at "+p.Left+","+p.Near+" stride "+stride+" passes "+passes);
    }

    static void CheckRecommendation(WaxField w,Economy b,WaxMotor motor,MotorJob job,bool needSage)
    {
        int width=job==MotorJob.Series?216:72,pick=-1;
        long best=0;
        for(int z=0;z<=200;z+=20)
        for(int x=0;x<400-width+36;x+=36)
        {
            var p=new MotorPlot(Math.Min(x,400-width),z,width,40);
            if(p.Overlaps(b.Landing) || b.Overlap(motor.Slot,p)>=0 ||
                b.Pads.Any(pad=>pad.Placed && p.Overlaps(new MotorPlot(pad.Xcm/25-3,pad.Zcm/25-3,7,7)))) continue;
            var value=ScanPlot(w,p,job,motor.HardnessFor(job),4,motor.PassesFor(job));
            long score=value.Total*100L+value.Honey*40L+value.Sage*(needSage?300L:85L)+value.Core*160L;
            if(score<=best) continue;
            best=score;
            pick=MotorCommand.Point(p.Left+width/2,z+20);
        }
        Check(w.Recommend(b,motor,job,needSage)==pick,"Survey winner for "+job+" with sage priority "+needSage);
    }

    static void ProspectChecks()
    {
        var w=Valley(7401);
        var b=Late(7401);
        var series=new MotorPlot(108,60,216,40);
        CheckPlot(w,new MotorPlot(0,0,400,240),MotorJob.Series,3,1,20);
        CheckPlot(w,series,MotorJob.Series,3,4,20);
        w.ClearPreviewZone(128,0,62,132,80,67);
        w.ClearPreviewZone(144,12,70,181,54,94);
        CheckPlot(w,series,MotorJob.Series,3,1,20);
        CheckPlot(w,series,MotorJob.Series,3,4,20);
        var saved=w.Capture();
        var peer=WaxField.Restore(saved);
        var random=new Random(7401);
        for(int i=0;i<96;i++)
        {
            int width=random.Next(1,217),depth=random.Next(1,65);
            var p=new MotorPlot(random.Next(401-width),random.Next(241-depth),width,depth);
            int stride=i%3==0?1:i%3==1?4:random.Next(1,9);
            CheckPlot(peer,p,(MotorJob)(1+i%4),random.Next(4),stride,random.Next(1,22));
        }
        CheckPlot(peer,b.Landing,MotorJob.Salvage,3,1,16);
        Check(saved.SequenceEqual(peer.Capture()),"Read-only survey after loading");
        foreach(int stride in new[]{1,4}) CheckPlot(peer,series,MotorJob.Series,3,stride,20);
        for(int i=0;i<12;i++)
        {
            float x=(186.5f+i%2+4*random.Next(30))*.25f,z=(62.5f+4*random.Next(10))*.25f;
            var cut=w.Cut(x,w.MotorGround(x,z)+1.5f,z,0,-1,0,0,random.Next(1,120),3);
            Check(cut.MilliWu>0 && peer.ApplyDelta(cut.Delta),"Survey cut reaches guest");
            CheckPlot(peer,series,MotorJob.Series,3,4,20);
            CheckPlot(w,series,MotorJob.Series,3,1,20);
        }
        Check(b.Buy("a",UpgradeId.Pad1) && b.PlacePad("a",0,8100,25,2100,1) &&
            Order(b,MotorAction.Quarry,0,MotorCommand.Point(72,190)),"Reserved survey areas");
        CheckRecommendation(w,b,b.Motor(1),MotorJob.Quarry,true);
        CheckRecommendation(w,b,b.Motor(2),MotorJob.Series,false);
        Pay(b,UpgradeId.DeepMill);
        CheckRecommendation(w,b,b.Motor(2),MotorJob.Series,true);
        CheckPlot(w,b.Motor(0).Area,MotorJob.Quarry,3,1,20);
        w.MillStrip(b,b.Motor(0),600);
        Check(b.Motor(0).Stored==600,"Partial strip before commit");
        CheckPlot(w,b.Motor(0).Area,MotorJob.Quarry,3,1,20);
        w.FinishMotorCut();
        CheckPlot(w,b.Motor(0).Area,MotorJob.Quarry,3,1,20);

        // Protect the flat classic roof over a hollow layer. All intact skim
        // candidates tie until a single unit is taken from the first sample.
        var old=new WaxField(400,48,200,1948);
        var legacy=new Economy("a",6);
        Check(legacy.IssueTestFleet() && old.Prospect(series,MotorJob.Series,3).Total==0 &&
            old.Recommend(legacy,legacy.Motor(0),MotorJob.Quarry,false)==-1,"Classic field has no motor plots");
        old.ClearPreviewZone(0,18,0,400,19,200);
        var upgraded=old.UpgradeClassicBasin(legacy.Pads);
        upgraded.ClearPreviewZone(0,40,208,400,80,240);
        CheckPlot(upgraded,series,MotorJob.Series,3,1,20);
        Check(upgraded.Recommend(legacy,legacy.Motor(0),MotorJob.Skim,false)==MotorCommand.Point(36,20),
            "First equally good plot wins");
        Check(upgraded.Cut(.625f,1.5f,.625f,0,-1,0,0,1).MilliWu==1 &&
            upgraded.Recommend(legacy,legacy.Motor(0),MotorJob.Skim,false)==MotorCommand.Point(72,20),
            "One sampled unit changes the winning plot");
    }

    static void LandingChecks()
    {
        var all=new System.Collections.Generic.HashSet<int>();
        var legacy=MotorPlot.At(MotorJob.Salvage,0,0);
        Check(legacy.Left==0 && legacy.Near==76 && legacy.Width==56 && legacy.Depth==48 &&
            legacy.Equals(MotorPlot.Landing(WaxField.DuneSeed(19389))),"Existing landing preserved");
        for(int i=0;i<60;i++)
        {
            int seed=WaxField.ExpeditionSeed(i);
            var b=new Economy("a",6,seed);
            var p=b.Landing;
            Check(all.Add(MotorCommand.Point(p.Left,p.Near)) && p.Left>=24 && p.Near>=24 &&
                p.Right<=400 && p.Far<=240 && p.Left%4==0 && p.Near%4==0,"Unique interior site");
            Check(!p.InSalvageCut(p.Left+23,p.Near+23) && p.InSalvageCut(p.Left+24,p.Near+23) &&
                p.InSalvageCut(p.Left+23,p.Near+24) && b.Plot(MotorJob.Salvage,0,0).Equals(p),"L-shaped cut");
            Check(b.IssueTestFleet() && Order(b,MotorAction.Salvage,2),"Start recovery");
            var payload=b.Encode();
            var guest=Economy.Decode(payload);
            Check(guest.ExpeditionSeed==seed && guest.Motor(2).Area.Equals(p) && guest.Encode().SequenceEqual(payload),
                "Unchanged survey and job after joining");
            // A well-formed seed for a different site must not silently move a saved job.
            payload[4]=(byte)((i+1)%60);
            bool rejected=false;
            try { Economy.Decode(payload); } catch(InvalidDataException) { rejected=true; }
            Check(rejected,"Wrong site rejected");
        }
        Console.WriteLine("PASS 60 distinct bays, restored routes and rejection of mismatched recovery coordinates");
    }

    static int Main(string[] args)
    {
        try
        {
            if(args.Length>0 && args[0]=="Meister")
            {
                ExpertChecks();
                Console.WriteLine("PASS "+checks+" expert checks");
                return 0;
            }
            LandingChecks();
            int worlds=args.Length==0?0:Int32.Parse(args[0]);
            if(worlds>0)
            {
                for(int i=0;i<worlds;i++)
                {
                    int seed=(int)((91237L+6717151L*i)&0xffffff);
                    seed=seed-seed%60+i%60;
                    if(seed>0xffffff) seed-=60;
                    Console.WriteLine("World "+(i+1)+" seed "+seed);
                    Starter(seed,1+i%4,true);
                }
                Console.WriteLine("PASS "+worlds+" full campaigns, "+checks+" checks");
                return 0;
            }
            ProspectChecks();
            ExpertChecks();
            Session();
            Purchases();
            Freight();
            Gates();
            Plans();
            MixedShift();
            foreach(int seed in new[]{17,337,8123}) Starter(seed);
            Starter(23,1,true); Starter(1779,3,true);
            foreach(int seed in new[]{17,337,8123}) AutoResearch(seed);
            foreach(int seed in new[]{17,337,8123}) Campaign(seed);
            Console.WriteLine("PASS "+checks+" checks incl. per-cell balances");
            return 0;
        }
        catch(Exception ex) { Console.WriteLine(ex.ToString()); return 1; }
    }
}
