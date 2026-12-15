using System;
using System.IO;
using WaxMaxing.Domain;

internal static class WickChecks
{
    static int checks;
    static void Check(bool condition,string label)
    {
        if(!condition) throw new InvalidDataException(label);
        checks++;
    }
    static void Main()
    {
        var game=new Economy("host",6);
        game.Join("gast");
        Check(!game.LightWick("gast",0) && !game.RevealWick(-1),"Verdeckte und ungültige Ader");
        for(int site=0;site<Economy.WickCount;site++)
        {
            Check(game.RevealWick(site) && !game.RevealWick(site),"Docht einmal freigelegt");
            Check(!game.LightWick("unbekannt",site) && game.LightWick("gast",site),"Zündung durch aktive Person");
            game.AdvanceWicks(Economy.WickChoiceTime-120);
            game=Economy.Decode(game.Encode());
            Check(game.Wick(site).Milliseconds==120 && game.Wick(site).Phase==WickPhase.Fork,"Gabel im Spielstand");
            bool longPath=site%2==0;
            if(longPath)
            {
                Check(game.SteerWick(site,true) && !game.SteerWick(site,false),"Ast atomar gewählt");
                game.AdvanceWicks(800);
                game=Economy.Decode(game.Encode());
                Check(game.Wick(site).Milliseconds==Economy.LongWickTime-800,"Wanderfunke wiederhergestellt");
            }
            game.AdvanceWicks(Economy.WickChoiceTime+Economy.LongWickTime);
            var state=game.Wick(site);
            int yield=longPath?Economy.LongWickYield:Economy.ShortWickYield;
            Check(state.Core && state.Long==longPath && state.Honey==yield,"Langer Ast oder kurze Ausweichroute");
            game.CreditWax("gast",0,game.Free("gast"));
            Check(game.TakeWick("gast",site)==0 && game.Wick(site).Honey==yield,"Volle Tasche erhält den Kern");
            game.CreditWax("host",0,game.Free("host")-731);
            Check(game.TakeWick("host",site)==731 && game.Wick(site).Honey==yield-731,"Teilmenge entnommen");
            game=Economy.Decode(game.Encode());
            Check(game.Get("host").Cargo[1]==731 && game.Wick(site).Honey==yield-731,"Gutschrift und Rest zusammen geladen");
            game.Deposit("gast"); game.Deposit("host");
            Check(game.TakeWick("gast",site)==yield-731 && game.Wick(site).Phase==WickPhase.Spent,"Gruppe übernimmt Rest");
            Check(game.TakeWick("host",site)==0 && !game.LightWick("host",site),"Kein zweiter Bezug");
            game.Deposit("gast"); game.Tick(120000);
        }
        var invalid=new MemoryStream();
        using(var w=new BinaryWriter(invalid,System.Text.Encoding.ASCII,true))
        {
            game.WriteWicks(w); invalid.Position=0;
            w.Write((byte)WickPhase.LongCore); w.Write((ushort)0); w.Write((ushort)0);
        }
        invalid.Position=0;
        bool rejected=false;
        try {new Economy("host",6).ReadWicks(new BinaryReader(invalid));}
        catch(InvalidDataException) {rejected=true;}
        Check(rejected,"Ungültiger leerer Kern im Netzwerkstand");
        Console.WriteLine("Dochtader: "+checks+" Zustands-, Koop- und Speicherprüfungen bestanden.");
    }
}
