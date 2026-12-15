using System;
using System.IO;
using System.Linq;
using WaxMaxing.Domain;

static class CasinoChecks
{
    static int checkedItems;
    static void Expect(bool rule,string label)
    {
        checkedItems++;
        if(!rule) throw new Exception(label);
    }
    static void Check()
    {
        for(int m=0;m<2;m++)
        {
            int count=m==0?64:8,expected=0;
            var counts=new int[8];
            for(int roll=0;roll<count;roll++)
            {
                int multiple=Economy.CasinoMultiplier(m,roll);
                expected+=multiple;counts[multiple]++;
                for(int choice=0;choice<3;choice++)
                {
                    var game=new Economy("host",6);game.Join("guest");
                    int[] input={3807,9248,1104,9841};
                    for(int mat=0;mat<4;mat++) game.CreditWax("guest",mat,input[mat]);
                    int bet=Economy.CasinoStake(24000,choice);
                    Expect(game.CasinoWager("guest",m,choice,roll),"spin");
                    Expect(game.CasinoVault("host")==0 && game.Get("host").Inventory==0,"separate profiles");
                    var guest=game.Get("guest");
                    long final=24000L-bet+(long)bet*multiple;
                    Expect(guest.Inventory<=guest.Capacity && guest.Inventory+game.CasinoVault("guest")==final,"inventory and vault");
                    var slip=game.CasinoLast(m);
                    Expect(slip.Stake==bet && slip.Multiplier==multiple && slip.Roll==roll,"receipt");
                    var reload=Economy.Decode(game.Encode());
                    Expect(reload.CasinoVault("guest")==game.CasinoVault("guest") && reload.CasinoLast(m).Stake==bet,"ledger survives load");
                    Expect(reload.WithdrawCasino("guest")==0,"locked if bag full or vault empty");
                    long[] received=new long[4];
                    int prior=0,cumulative=0;
                    for(int mat=0;mat<4;mat++)
                    {
                        cumulative+=input[mat];int taken=cumulative*bet/24000-prior;prior+=taken;
                        received[mat]=input[mat]+taken*(multiple-1);
                    }
                    var amounts=new long[4];
                    do
                    {
                        var cargo=reload.Get("guest").Cargo;
                        for(int mat=0;mat<4;mat++) {amounts[mat]+=cargo[mat];cargo[mat]=0;}
                    } while(reload.WithdrawCasino("guest")>0);
                    Expect(amounts.SequenceEqual(received),"material grades preserved");
                }
            }
            Expect(expected==count,"return over all equally likely drawings");
            Expect(m==0?counts[0]==24 && counts[1]==36 && counts[7]==4:
                counts[0]==4 && counts[1]==2 && counts[2]==1 && counts[4]==1,"posted odds");
        }
        var empty=new Economy("host",6);
        Expect(!empty.CasinoWager("host",0,2,0),"empty backpack");
        empty.CreditWax("host",0,1);
        Expect(!empty.CasinoWager("host",0,3,0) && !empty.CasinoWager("host",1,0,8)
            && !empty.CasinoWager("host",2,0,0) && !empty.CasinoWager("stranger",0,0,0),"validation");
        Expect(empty.CasinoWager("host",0,0,36) && empty.Get("host").Inventory==0,"one milli-WU can be staked");
    }
    public static int Main()
    {
        try {Check();Console.WriteLine("WAX_CASINO_PASS: "+checkedItems+" checks, every outcome and stake, mixed wax, payouts, vault, published odds.");return 0;}
        catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
    }
}
