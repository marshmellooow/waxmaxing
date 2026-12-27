using System;
using System.Diagnostics;
using System.Linq;
using WaxMaxing.Domain;

namespace WaxMaxing.Domain
{
    public sealed partial class Economy
    {
        // Original lookup, compiled only into this comparison.
        internal bool ScanFinale()
        {
            return Completed || accounts.Values.Any(player=>player.Owns(UpgradeId.FinalHeat));
        }
    }
}

internal static class FinaleTiming
{
    static string Measure(Func<bool> read,bool expected)
    {
        if(read()!=expected) throw new Exception("Falsche Finalfreigabe");
        var samples=new double[5];
        int calls=128;
        long bytes=0;
        for(int run=0;run<samples.Length;)
        {
            int hits=0;
            long before=GC.GetAllocatedBytesForCurrentThread();
            long start=Stopwatch.GetTimestamp();
            for(int i=0;i<calls;i++) if(read()) hits++;
            long elapsed=Stopwatch.GetTimestamp()-start;
            long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            if(hits!=(expected?calls:0)) throw new Exception("Abweichende Finalfreigabe");
            // Choose a useful batch size independently for each lookup. No timing pass/fail limit.
            if(run==0 && elapsed<Stopwatch.Frequency/100 && calls<(1<<24)) { calls*=2; continue; }
            samples[run++]=elapsed*1e9/Stopwatch.Frequency/calls;
            bytes+=allocated;
        }
        Array.Sort(samples);
        return String.Format("{0,10:F2} ns {1,5:F1} B",samples[samples.Length/2],(double)bytes/calls/samples.Length);
    }

    static void Compare(Economy game,int profiles,bool last)
    {
        Console.WriteLine("{0,7} {1,6} {2,-10} {3}  {4}",profiles,game.OnlineCount,last?"letztes":"keins",
            Measure(game.ScanFinale,last),Measure(()=>game.FinaleUnlocked,last));
    }

    static void Main()
    {
        Console.WriteLine("Laufzeit (Median) und im Mittel zugewiesene Bytes pro Abfrage");
        Console.WriteLine("{0,7} {1,6} {2,-10} {3,21}  {4,21}","Profile","Online","Kernprofil","Profilsuche","FinaleUnlocked");
        ulong heat=ShopCatalog.Flag(UpgradeId.FinalHeat);
        foreach(int count in new[]{1,4,64,512,4096})
        {
            var game=Economy.FinaleRehearsal("p0000");
            var host=game.Get(game.HostId);
            ulong kit=host.Upgrades;
            host.Upgrades&=~heat;
            string last=game.HostId;
            for(int i=1;i<count;i++)
            {
                last="p"+i.ToString("D4");
                if(!game.Join(last)) throw new Exception("Profil fehlt");
                game.Leave(last);
            }
            for(int i=1;i<Math.Min(count,Economy.MaxPlayers);i++)
                if(!game.Join("p"+i.ToString("D4"))) throw new Exception("Wiederbeitritt fehlgeschlagen");
            Compare(game,count,false);
            game.Get(last).Upgrades=kit;
            byte[] bytes=game.Encode();
            game=Economy.Decode(bytes);
            if(!game.Encode().SequenceEqual(bytes)) throw new Exception("Veränderter Spielstand");
            Compare(game,count,true);
            game.Get(last).Upgrades&=~heat;
            if(game.FinaleUnlocked) throw new Exception("Finale trotz entferntem Kern freigegeben");
        }
    }
}
