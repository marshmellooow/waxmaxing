using System;
using System.IO;
using System.Linq;
using WaxMaxing.Domain;
using WaxMaxing.World;

// Run by SaveUpgradeChecks.ps1 in an empty scratch folder. This test is
// compiled against the older player's API and used with each version's
// shipped game assembly, without booting Unity or opening a player profile.
static class SaveUpgradeChecks
{
    const UpgradeId A=UpgradeId.FurnaceSpeed1, B=UpgradeId.FurnaceSpeed2;
    static void Check(bool yes,string what)
    {
        if(!yes) throw new Exception(what);
    }
    static void Supply(Economy book,string who,int amount,int material=0)
    {
        while(amount>0)
        {
            int load=Math.Min(book.Free(who),amount);
            Check(load>0,"capacity");
            book.CreditWax(who,material,load);
            Check(book.Deposit(who)==load,"deposit");
            book.Tick(500000);
            amount-=load;
        }
    }
    static void CompareOffers(string output)
    {
        int checks=0;
        using(var log=new StreamWriter(output,false))
        foreach(int stage in new[]{3,4,5,6}) foreach(bool samples in new[]{true,false})
        {
            var e=new Economy("host",stage);
            Check(e.Join("guest"),"join");
            var levels=new[]{0,900,2350,4700,7000,19000,42000,77000,81000}
                .Concat(ShopCatalog.All.Select(s=>s.BlueprintWu)).Distinct().OrderBy(v=>v);
            foreach(int level in levels)
            foreach(int tick in new[]{-1,0,1})
            {
                int amount=level*1000+tick-(int)e.Study().Gathered;
                if(amount<0)continue;
                int material=samples && level>7000 ? 2 : samples && level>900 ? 1 : 0;
                Supply(e,tick==1?"guest":"host",amount,material);
                foreach(string id in new[]{"host","guest"})
                // This probe is compiled against the older player's catalogue.
                foreach(var item in ShopCatalog.All.Where(o=>o.Id<=UpgradeId.TwinRoller))
                {
                    bool ready=e.LockedReason(id,item.Id)=="";
                    bool bought=e.Buy(id,item.Id);
                    Check(bought==ready,"transaction disagrees with purchase state");
                    log.WriteLine(stage+" "+samples+" "+level+"/"+tick+" "+id+" "+item.Id+" "+
                        e.Researched(item)+" "+bought+" "+e.Has(id,item.Id)+" "+e.Get(id).Money+" "+e.WorkshopMoney);
                    checks++;
                }
            }
        }
        Console.WriteLine(checks+" transaction decisions");
    }
    static int Main(string[] args)
    {
        try
        {
            Check(args.Length==2,"test mode and scratch path required");
            Run(args);
            return 0;
        }
        catch(Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }

    static void Run(string[] args)
    {
        Check(args[0]=="offers" || args[0]=="write" || args[0]=="upgrade" || args[0]=="read","unknown test");
        if(args[0]=="offers") { CompareOffers(args[1]); return; }
        string prior=Path.Combine(args[1],"older.wax"), after=Path.Combine(args[1],"newer.wax");
        string host="sample-host",guest="sample-peer";
        if(args[0]=="write")
        {
            int seed=WaxField.DuneSeed(513);
            var dunes=new WaxField(WaxField.DuneWidth,WaxField.DuneHeight,WaxField.DuneDepth,seed);
            var firstCut=dunes.Cut(4,1.52f,2.4f,0,-1,1,0,100);
            Check(firstCut.MilliWu>0 && firstCut.Material==0 && dunes.Revision==1,"entrance cut");
            var first=new Economy(host,6);
            Check(first.Join(guest),"join");
            first.CreditWax(host,firstCut.Material,firstCut.MilliWu);
            Check(first.Deposit(host)==firstCut.MilliWu,"first deposit");
            first.Tick(10000);
            Supply(first,host,1150000-firstCut.MilliWu);
            Supply(first,guest,1200000);
            Check(first.Donate(host,278) && first.Donate(guest,278),"funds");
            foreach(var u in new[]{A,UpgradeId.FurnaceYield1,UpgradeId.FurnaceBuffer1,UpgradeId.Pad1})
                Check(first.Buy(host,u),"purchase");
            GameSave.Write(prior,first,seed,dunes.Capture(),null);
        }
        var original=GameSave.Load(prior);
        var e=original.Game;
        Check(e.OnlineCount==1 && e.Join(guest),"reconnect after host loads world");
        Check(e.WorkshopMoney==516*Economy.Coin && e.Study().Gathered==2350000 && e.Phase==1,"reported balances");
        Check(!original.FromBackup && e.Has(guest,A) && e.Has(host,A) && !e.Buy(host,B) &&
              !e.Buy(guest,B) && e.LockedReason(guest,B).Contains("2050"),"shared step");
        if(args[0]=="write")
        {
            Console.WriteLine("Older player wrote a synthetic two-profile world at 2350 WU and 516 coins.");
            return;
        }
        var loaded=WaxField.Restore(original.World);
        Check(loaded.Seed==original.Seed && loaded.Revision==1 && loaded.Capture().SequenceEqual(original.World),"world preservation");
        if(args[0]=="upgrade")
        {
            e.Leave(guest);
            Supply(e,host,2049999);
            Check(e.Join(guest) && !e.Buy(host,B) && e.Has(guest,A),"returning guest");
            e.CreditWax(guest,0,1);
            long before=e.WorkshopMoney;
            Check(!e.Buy(guest,B) && e.Buy(host,B) && !e.Buy(host,B) &&
                  before-e.WorkshopMoney==430*Economy.Coin,"deduct once");
            GameSave.Write(after,e,original.Seed,loaded.Capture(),null);
        }
        var changed=GameSave.Load(after);
        var t=changed.Game;
        Check(t.OnlineCount==1 && t.Join(guest),"reconnect after purchase");
        Check(!changed.FromBackup && t.Study().Gathered==4400000 && t.Get(guest).Inventory==1 &&
              t.FurnaceRate==8000 && t.Has(guest,B) && t.Has(host,B) && !t.Buy(host,B) &&
              original.World.SequenceEqual(changed.World) && t.HostId==host,"save and rejoin");
        Console.WriteLine(args[0]+" PASS | 4400 WU | two profiles | 8 WU/s | dues once | world bytes preserved: "+changed.World.Length);
    }
}
