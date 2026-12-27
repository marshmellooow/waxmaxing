using System;
using System.IO;
using System.Linq;
using WaxMaxing.Domain;

internal static class EconomyChecks
{
    static int assertions;
    static void Check(bool ok, string description)
    {
        if (!ok) throw new Exception(description);
        assertions++;
    }

    static void Transfer(Economy e, string id, int material, int wu)
    {
        int amount = wu * Economy.Wu;
        e.CreditWax(id, material, amount);
        Check(e.Deposit(id) == amount, "Transfer in vollständiger Höhe");
    }

    // Matches the brief's ideal loop: 16s walking, 1s unloading, upper-layer wax.
    // Uses actual inventory, buffered melt and purchase rules. No human timings are simulated.
    static void CheckEarlyPriceModel()
    {
        var game = new Economy("solo");
        var order = new[] { UpgradeId.Scraper, UpgradeId.Bag1, UpgradeId.Run1, UpgradeId.Edge1,
            UpgradeId.Shovel, UpgradeId.Bag2, UpgradeId.FurnaceSpeed1, UpgradeId.Lighter,
            UpgradeId.FurnaceYield1, UpgradeId.Bag3 };
        var at = new int[order.Length];
        int bought = 0, travelMs = 0, cutCarry = 0;
        bool toOven = false;
        for (int ms = 50; ms <= 30 * 60000 && bought < order.Length; ms += 50)
        {
            game.Tick(50);
            if (travelMs > 0)
            {
                travelMs -= 50;
                if (travelMs == 0 && toOven)
                {
                    game.Deposit("solo");
                    travelMs = 8000;
                    toOven = false;
                }
            }
            else
            {
                int rate = game.Has("solo", UpgradeId.Lighter) ? 3300 : game.Has("solo", UpgradeId.Shovel) ? 2600 :
                    game.Has("solo", UpgradeId.Scraper) ? game.Get("solo").ScraperRate : 800;
                int budget = rate * 50 + cutCarry;
                int amount = Math.Min(game.Free("solo"), budget / 1000);
                game.CreditWax("solo", 0, amount);
                cutCarry = budget % 1000;
                if (game.Free("solo") == 0) { toOven = true; travelMs = 9000; cutCarry = 0; }
            }
            if (game.Buy("solo", order[bought])) { at[bought] = ms; bought++; }
        }
        Check(bought == order.Length, "10 geplante Käufe innerhalb 30 Modellminuten");
        Check(at[0] >= 120000 && at[0] <= 240000, "erstes Upgrade im Modell in zwei bis vier Minuten");
        Check(at[4] >= 600000 && at[4] <= 900000, "neues Werkzeug im Modell in zehn bis fünfzehn Minuten");
        Console.WriteLine("Model only (minutes): scraper {0:F2}, shovel {1:F2}, bag III {2:F2}.", at[0] / 60000d, at[4] / 60000d, at[9] / 60000d);
    }

    static void Supply(Economy game,int material,int wu)
    {
        int remaining=wu*Economy.Wu;
        while(remaining>0)
        {
            int part=Math.Min(remaining,game.Free("host"));
            if(part==0) throw new Exception("Test inventory blocked");
            game.CreditWax("host",material,part);
            game.Deposit("host"); game.Tick(3600000); remaining-=part;
        }
    }
    static void CheckScaledWorkshop()
    {
        // Exported using the shipped pre-arcade Windows player's Encode method.
        var previous=Economy.Decode(Convert.FromBase64String("BQAAAARwcmV2AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAgAAAARjcmV3AAAAAAAAAAA1AAAAAAAAAAAAAAAAAAAAAAAAAJEHAAAAAAAAAAAAACUAAAAEcHJldgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAgAAAARjcmV3BHByZXYAAAAAAAAAAAYAAAAAAAAAAAAAAACRBwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACUAAAA="));
        Check(previous.Get("crew").LastAction==53 && previous.Get("crew").Inventory==1937 &&
            previous.Get("crew").Blade.Bits==37 && previous.LastCasting.Bits==37 && previous.Extracted(1)==1937,
            "Geladener Schema-5-Abdruck, Gastkonto und Ladung aus dem letzten Windows-Build");
        var legacy=Economy.Decode(Convert.FromBase64String("AQAAAARob3N0gCyAAAAAAAAAAAAAAAAAALxNAAAAAAAAAgAAAAAAAAACAAAABWd1ZXN0gLZ3UQAAAAAHAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABGhvc3SAtndRAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACAAAABWd1ZXN0BGhvc3QBAAAACwAAAAMBAAAAAQAAAAAAAAAAAAAAbAIAAAIAAAAFZ3Vlc3QEaG9zdA=="));
        Check(legacy.BuildStage==3 && legacy.Get("guest").LastAction==7 && legacy.BoostRemainingMs==19900 &&
            legacy.Extracted(0)==620 && legacy.Queued==620,"Migration eines echten Schema-1-Snapshots");
        legacy.AdvanceBuild(4);
        Check(legacy.BuildStage==4 && legacy.Get("guest").Inventory==0 && legacy.PadLimit==0,"Upgrade auf große Werkstatt");
        var game=new Economy("host",4);
        Check(!game.PlacePad("host",0,50,0,20,0) && !game.Buy("host",UpgradeId.Pad1),"M4-Anfang ohne Forschung");
        Supply(game,0,900);
        Check(game.Phase==1 && game.Buy("host",UpgradeId.Pad1) && game.PadLimit==1,"Erster gemeinsamer Padplatz");
        Check(!game.PlacePad("host",1,10,0,10,0) && !game.PlacePad("host",0,10,0,10,7) &&
            !game.PlacePad("host",0,20000,0,10,0) && game.PlacePad("host",0,50,0,25,0),"Slot, Raum und Arbeitsrichtung");
        game.CreditPad(0,1,40000);
        Check(game.PadRoom(0)==0 && !game.PlacePad("host",0,300,0,400,0) && !game.PackPad("host",0),"Volles Pad bleibt vor Ort");
        bool full=false;
        try { game.CreditPad(0,0,1); } catch(ArgumentOutOfRangeException) { full=true; }
        Check(full && game.Extracted(1)==40000,"Kein Ertrag über Padkapazität");
        var snap=Economy.Decode(game.Encode());
        snap.Tick(3600000);
        Check(game.Encode().SequenceEqual(snap.Encode()) && snap.Pads[0].Stored==40000,"Padzustand restauriert; keine Offline-Förderung");
        Check(game.CollectPad("host",0)==24000 && game.Pads[0].Stored==16000 && game.Extracted(1)==40000,"Teilabholung ohne zweite Forschungsgutschrift");
        game.Deposit("host"); game.Tick(60000);
        Check(game.CollectPad("host",0)==16000 && game.PackPad("host",0) && game.PadRoom(0)==0 &&
            game.PlacePad("host",0,3200,-50,1500,3),"Pad einpacken und an neuer Fläche platzieren");
        game.Deposit("host"); game.Tick(60000);
        Supply(game,0,4500);
        Check(game.Phase==1,"Tiefenforschung braucht Materialproben");
        Supply(game,1,360);
        Check(game.Phase==2 && !game.ResearchHint.Contains("Schiff"),"Verlässliche Forschung ohne Geheimfund");
        foreach(var id in new[]{UpgradeId.Scraper,UpgradeId.Run1,UpgradeId.Jump1,UpgradeId.Edge1,UpgradeId.Shovel,UpgradeId.Lighter,UpgradeId.HotTool,UpgradeId.Jet1})
            Check(game.Buy("host",id),"M4-Kauf "+id);
        var worker=game.Get("host");
        Check(worker.JumpHeight==1.25f && worker.JetSeconds==3 && worker.ToolTier==4 && worker.ToolRate(4)==6150 &&
            worker.Hardness(4)==2,"Bewegung und Heißklinge");
        Check(game.Join("late") && game.Get("late").ToolTier==2 && game.Get("late").Money==0,"Aufholhilfe ist Ausrüstung");
        game.Leave("late"); game.Join("late");
        Check(game.Get("late").Money==0 && game.Get("late").ToolTier==2,"Aufholhilfe nicht erneut auszahlbar");
        Check(!game.Buy("host",UpgradeId.Flame) && !game.CompleteFinale(),"M4 endet vor der Kampagne");
        Check(game.Claim("host",234,FindKind.Secret) && game.Claim("host",235,FindKind.Secret) && worker.Capacity==32000,
            "Zwei eindeutige Geheimfächer");
        Check(Economy.Decode(game.Encode()).Encode().SequenceEqual(game.Encode()),"M4-Endstand mit mehreren Geheimfunden");
    }

    static void CheckPendingPurchases()
    {
        var game = new Economy("host", 6);
        Check(game.IssueTestFleet() && game.Join("a") && game.Join("b"), "Kaufpläne für zwei Gäste");
        int order = MotorCommand.Make(MotorAction.Purchase, 0, (int)UpgradeId.Bag2);
        Check(game.Operate("a", order) && game.Operate("b", order), "Zwei offene Kaufpläne");
        game.Get("a").Money = 200 * Economy.Coin;
        Check(game.Buy("a", UpgradeId.Bag2), "Erster Gast kauft vor der Ausführung des Plans");
        game.Leave("b");
        byte[] bytes = game.Encode();
        var copy = Economy.Decode(bytes);
        Check(copy.Has("a", UpgradeId.Bag2) && copy.PurchasePlan("a") == UpgradeId.None &&
            copy.PurchasePlan("b") == UpgradeId.Bag2 && copy.Encode().SequenceEqual(bytes),
            "Nur der offene Kaufplan des abgemeldeten Gasts bleibt im Spielstand");
    }

    static void CheckSnapshotIds()
    {
        string host = new string('x', 64), guest = new string('z', 96);
        var game = new Economy(host, 6);
        byte[] first = game.Encode();
        Check(game.BeginAction(host, 1), "Aktion nach dem ersten Snapshot");
        byte[] second = game.Encode();
        Check(Economy.Decode(first).Get(host).LastAction == 0 && Economy.Decode(second).Get(host).LastAction == 1,
            "Gleich große Snapshots behalten ihren eigenen Stand");
        Check(game.Join(guest) && game.PickPastille(guest, 0, 0), "Pastille für den Gast mit längster Spieler-ID");
        Transfer(game, host, 0, 2);
        Check(Economy.Decode(game.Encode()).IsOnline(guest), "Vollständige Spieler-ID mit 96 Zeichen");
        game.Leave(guest);
        Check(game.Join("a.b-0_"), "Nachrücker mit Sonderzeichen in der Spieler-ID");
        byte[] later = game.Encode();
        var copy = Economy.Decode(later);
        Check(copy.Pocket(guest) == PocketWax.Glide && copy.Encode().SequenceEqual(later),
            "Gemischte Spieler-IDs und Gastinventar ohne Füllbytes");
        copy.Tick(3000);
        Check(copy.Get(guest).Money > 0 && copy.Get("a.b-0_").Money == 0, "Charge behält die ursprünglichen Empfänger");
    }

    static void CheckInterruptedTransactions()
    {
        var e=new Economy("host",5);
        e.Join("visitor");
        Supply(e,0,480);
        var p=e.Get("visitor");
        e.CreditWax("visitor",1,17600);
        Check(e.BeginAction("visitor",1) && e.Deposit("visitor")==17600,"Abgabe vor Verbindungsverlust");
        e.Leave("visitor");
        long before=p.Money;
        e.Tick(2000);
        Check(e.Queued==14800 && p.Money>before,"Laufende Teilcharge verarbeitet nach Abbruch");
        e=Economy.Decode(e.Encode());
        Check(e.Join("visitor") && !e.BeginAction("visitor",1) && e.Queued==14800 && e.Get("visitor").Inventory==0,
            "Erneute Abgabenachricht nach Wiederanmeldung bleibt wirkungslos");
        e.Tick(60000); p=e.Get("visitor");
        Check(e.Queued==0 && e.BeginAction("visitor",2) && e.Buy("visitor",UpgradeId.Scraper),"Kauf vor Abbruch akzeptiert");
        long paid=p.Money; e.Leave("visitor");
        e=Economy.Decode(e.Encode()); e.Join("visitor");
        Check(!e.BeginAction("visitor",2) && e.Has("visitor",UpgradeId.Scraper) && e.Get("visitor").Money==paid,"Kauf nach Beitritt genau einmal abgerechnet");
        Check(e.BeginAction("visitor",3) && e.Claim("visitor",25,FindKind.Chest),"Fund vor Abbruch bestätigt");
        long rewarded=e.Get("visitor").Money; int boost=e.BoostCharges; e.Leave("visitor");
        e=Economy.Decode(e.Encode()); e.Join("visitor");
        Check(!e.BeginAction("visitor",3) && !e.Claim("visitor",25,FindKind.Chest) && e.BoostCharges==boost &&
            e.Get("visitor").Money==rewarded,"Fund, Ladung und Geld nach Wiederbeitritt unverändert");
    }
    static void CheckCampaignProgress()
    {
        // Extracted from the passing M4 Windows player's actual savefile.
        var old=Economy.Decode(Convert.FromBase64String("AgAAAEBiNTJlMmU2MzA0YTAzYmM0ZmRhOTdmYTgzNjc2NDY4MzE4ZTQ0MGQwYmE4Y2Y3ZTNhZmQxZWQ4MzgxYmZiMzdhAIagbh8AAAAAEAAAAAAAAAAAAAAAAAAAAAAAANgAAAAAAAAAAQAAAEBiNTJlMmU2MzA0YTAzYmM0ZmRhOTdmYTgzNjc2NDY4MzE4ZTQ0MGQwYmE4Y2Y3ZTNhZmQxZWQ4MzgxYmZiMzdhgOGzNR4AAAAPAAAAAAAAADohAwAAAAAAVQ8AAGQAAAAAAAAAAAAAAAEAAABAYjUyZTJlNjMwNGEwM2JjNGZkYTk3ZmE4MzY3NjQ2ODMxOGU0NDBkMGJhOGNmN2UzYWZkMWVkODM4MWJmYjM3YQAAAAAAAAAABAAAAJ2kRQAAAAAAJCgJAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAGcAQAAGgAAAD4AAAAAAAAAyAAAAAAAAAAAAAAAAAAAAAAAAA=="));
        old.AdvanceBuild(5);
        old=Economy.Decode(old.Encode());
        Check(old.Phase==2 && old.Pads[0].Stored==200 && old.Get(old.HostId).JetSeconds==3,"Schema-2-M4-Save behält Forschungsstufe, Padladung und Jetpack");
        var game=new Economy("host",5);
        Supply(game,0,4800); Supply(game,1,1000);
        Check(game.Phase==1,"Neuer Durchlauf verwendet kalibriertes Forschungsziel");
        Supply(game,2,8500); Supply(game,0,69000);
        Check(game.Phase==5 && !game.CompleteFinale(),"Forschung ohne Kern genügt nicht zum Start");
        foreach(var offer in ShopCatalog.All)
            Check(game.Buy("host",offer.Id)==(offer.MinimumStage<=5),"M5-Angebote und Versionsgrenze: "+offer.Id);
        Check(game.Get("host").Capacity==480000,"Klassisches Tragegestell");
        Check(game.FinaleUnlocked && game.Get("host").ToolRate(5)==19050 && game.Get("host").Hardness(5)==3 &&
            game.Get("host").JetSeconds==7 && game.PadLimit==4,"Später Werkzeug-, Pad- und Mobilitätsstand");
        Check(game.Join("guest") && game.Get("guest").ToolTier==4 && game.Get("guest").Money==0,"Späte Hilfe nur Ausrüstung");
        Check(game.CompleteFinale() && !game.CompleteFinale(),"Abschluss genau einmal");
        var saved=Economy.Decode(game.Encode());
        Check(saved.Completed && saved.Get("host").ToolRate(5)==19050 && saved.Has("host",UpgradeId.FinalHeat),"64-Bit-Upgrade und Abschluss gespeichert");
        saved.AdvanceBuild(6);
        foreach(var offer in ShopCatalog.All)
            if(offer.MinimumStage>5 && !offer.Expert) Check(saved.Buy("host",offer.Id),"Neue Baupläne nach Migration: "+offer.Id);
        var gold=Economy.Decode(saved.Encode());
        Check(gold.Completed && gold.Get("host").Capacity==660000 && gold.Has("host",UpgradeId.TwinRoller),"Abschluss und neuer Wabenrahmen erhalten");
        gold.Leave("guest");
        gold.FundTestPurse(false,250000); gold.FundTestPurse(true,150000);
        foreach(var offer in ShopCatalog.All)
            if(offer.Expert) Check(gold.Buy("host",offer.Id),"Zusatzpläne nach Migration: "+offer.Id);
        var expert=Economy.Decode(gold.Encode());
        Check(expert.Completed && expert.Get("host").Capacity==1320000 && expert.Get("host").HandRank==3 &&
            expert.Motor(0).ToBedrock(MotorJob.Quarry),"Abschluss und Meisterausbauten erhalten");
    }
    static void CheckFinaleUnlock()
    {
        ulong heat=ShopCatalog.Flag(UpgradeId.FinalHeat);
        var trial=new Economy("host",6);
        trial.Get("host").Upgrades|=heat;
        Check(trial.FinaleUnlocked && !trial.CompleteFinale(),"Leihausrüstung gibt den Kern auch vor Stufe 5 frei");
        trial.Get("host").Upgrades=0;
        Check(!trial.FinaleUnlocked && trial.IssueTestFleet() && trial.FinaleUnlocked,"Testflotte liefert den Kern");

        var game=Economy.FinaleRehearsal("host");
        Check(game.FinaleUnlocked && game.Join("gast"),"Generalprobe mit Kern");
        var host=game.Get("host");
        var guest=game.Get("gast");
        guest.Upgrades=host.Upgrades;
        guest.Upgrades|=heat;
        guest.Upgrades|=ShopCatalog.Flag(UpgradeId.Reach1);
        game.Leave("gast");
        host.Upgrades&=~heat;
        Check(game.FinaleUnlocked && !game.Has("host",UpgradeId.FinalHeat),"Kern des abgemeldeten Gasts gilt für alle");
        var bytes=game.Encode();
        var loaded=Economy.Decode(bytes);
        Check(loaded.FinaleUnlocked && !loaded.IsOnline("gast") && bytes.SequenceEqual(loaded.Encode()),
            "Kern eines abgemeldeten Profils nach dem Laden");
        guest.Upgrades=0;
        Check(!game.FinaleUnlocked && loaded.FinaleUnlocked,"Auch nach mehrfacher Vergabe zählt jedes Profil nur einmal");
        Check(loaded.Join("gast") && loaded.FinaleUnlocked,"Wiederbeitritt mit Kern");
        loaded.Get("gast").Upgrades&=~heat;
        Check(!loaded.FinaleUnlocked && !Economy.Decode(loaded.Encode()).FinaleUnlocked,"Letzten Kern nach Laden entfernen");

        game.FundTestPurse(false,10000);
        Check(game.Buy("host",UpgradeId.FinalHeat) && game.FinaleUnlocked && game.CompleteFinale(),"Kern kaufen und starten");
        host.Upgrades&=~heat;
        Check(game.FinaleUnlocked && Economy.Decode(game.Encode()).FinaleUnlocked,"Abschluss bleibt auch ohne Kern erhalten");
    }

    static void CheckTreasure()
    {
        const int seed=-71821844;
        var e=new Economy("host",6); e.Join("guest");
        Check(!e.SpinTreasure("missing",101,seed) && !e.SpinTreasure("guest",1,seed) &&
            !e.Claim("guest",101,FindKind.Treasure),"Kassette nur als autorisierter Dreh");
        int blank=0,small=0,boost=0,purse=0,upgrades=0;
        for(int id=Economy.FirstTreasure;id<Economy.FirstTreasure+Economy.TreasureCount;id++)
        {
            long coins=e.Get("guest").Money;
            Check(e.SpinTreasure("guest",id,seed),"Vergrabenen Schatz drehen");
            int prize;
            Check(e.TryTreasureResult(id,out prize) && e.Found(id),"Endgültiger Prägeschein gespeichert");
            if(prize>0)
            {
                upgrades++;
                Check(e.Has("guest",(UpgradeId)prize) && !e.Has("host",(UpgradeId)prize) &&
                    e.Get("guest").Money==coins,"Kostenloser persönlicher Ausbau");
            }
            else if(prize==Economy.Slag) blank++;
            else if(prize==Economy.HeatCell) boost++;
            else
            {
                if(prize==Economy.LooseChange) small++; else purse++;
                int value=prize==Economy.LooseChange?Economy.SmallTreasureCoins:Economy.LargeTreasureCoins;
                Check(e.Get("guest").Money-coins==value*Economy.Coin,"Korrekte Fundmünzen");
            }
            var bytes=e.Encode();
            e=Economy.Decode(bytes); int persisted;
            Check(e.TryTreasureResult(id,out persisted) && persisted==prize && !e.SpinTreasure("host",id,seed) &&
                bytes.SequenceEqual(e.Encode()),"Exaktes Ergebnis nach Laden, keine Doppelzahlung an Mitspieler");
        }
        Check(blank==2 && small==4 && boost==3 && purse==3 && upgrades==4,"Vollständige Verteilung pro Karte");

        // Leave the core as the only possible upgrade in a phase-five locker.
        var late=Economy.FinaleRehearsal("host");
        var player=late.Get("host");
        foreach(var offer in ShopCatalog.All)
            if(!offer.Shared) player.Upgrades|=ShopCatalog.Flag(offer.Id);
        player.Upgrades&=~ShopCatalog.Flag(UpgradeId.FinalHeat);
        Check(!late.FinaleUnlocked,"Kein anderer Ausbau ersetzt den Kern");
        for(int id=Economy.FirstTreasure;id<Economy.FirstTreasure+Economy.TreasureCount;id++)
            late.SpinTreasure("host",id,seed);
        Check(late.Has("host",UpgradeId.FinalHeat) && late.FinaleUnlocked,"Schatzfund gibt das Finale frei");
    }

    static void CheckToolTraining()
    {
        var game=new Economy("host",6);
        game.FundTestPurse(false,10000);
        Check(game.Buy("host",UpgradeId.Reach1) && game.Get("host").ToolTier==0 &&
            game.Get("host").ReachBonus==.2f,"Langgriff wirkt schon auf die erste Handklinge");
        Check(game.Buy("host",UpgradeId.Scraper) && game.Buy("host",UpgradeId.Edge1) &&
            game.Get("host").ToolRate(0)==1150 && game.Get("host").ToolRate(1)==1500,"Feinschliff I bleibt beim Wechsel zur Handklinge wirksam");
        Check(!game.Buy("host",UpgradeId.Edge3) && game.Buy("host",UpgradeId.Edge2) && game.Buy("host",UpgradeId.Reach2),
            "Voraussetzungen und schrittweiser Kauf");
        Check(game.IssueTestTool(UpgradeId.Flame) && game.Phase==3 && game.Get("host").ToolTier==5 &&
            game.Buy("host",UpgradeId.Edge3) && game.Buy("host",UpgradeId.Reach3),"Testwerkzeug bringt gültige Vorstufen und Forschung mit");
        game.IssueTestPastille(PocketWax.Split);
        var reload=Economy.Decode(game.Encode());
        var p=reload.Get("host");
        int[] expected={1850,2200,3650,0,6850,10050};
        for(int tool=0;tool<expected.Length;tool++) Check(p.ToolRate(tool)==expected[tool],"Alle Abbauwerkzeuge behalten Feinschliff "+tool);
        Check(p.ReachBonus==.6f && p.WidthScale(3)==1.6f && reload.Pocket("host")==PocketWax.Split &&
            reload.UsePastille("host"),"Feuerzeug, Langgriff und Testpastille nach Laden");
        reload.Join("gast");
        var guest=reload.Get("gast");
        long balance=p.Money;
        reload.FundTestPurse(false,1000);reload.IssueTestPastille(PocketWax.Glide);
        Check(!reload.IssueTestTool(UpgradeId.Flame) && p.Money==balance && reload.Pocket("host")==PocketWax.Empty,"Testausgabe bei mehreren Personen gesperrt");
        Check(guest.ReachBonus==0 && guest.ToolRate(4)==6150,"Werkzeugfortschritt gehört zum jeweiligen Profil");
    }

    static void Main()
    {
        CheckToolTraining();
        var air=new Economy("sender",6);
        int audible=0,distinct=0;
        for(int second=0;second<480;second++)
        {
            if(air.PirateSignalAt(17)) audible++;
            if(air.PirateSignalAt(17)!=air.PirateSignalAt(218)) distinct++;
            if(second==170) air=Economy.Decode(air.Encode());
            air.StepFinds(1000);
        }
        Check(audible>=164 && audible<=222 && distinct>0,"Revierspezifische Sendefenster nach Laden");
        var forge=new Economy("host",6); forge.Join("guest");
        const int fork=(1<<8)|(1<<12);
        Check(!forge.CastBlade("host",-1) && !forge.CastBlade("absent",fork) &&
            new Economy("host",5).CastBlade("host",fork)==false,"Guss nur in der aktiven M6-Schicht mit gültigem Abdruck");
        Check(forge.CastBlade("host",fork) && forge.Get("guest").Blade.IsEmpty && forge.LastCasting.Bits==fork,
            "Eigene Klinge und wiederverwendbare Werkstattform");
        Check(forge.CastBlade("guest",forge.LastCasting.Bits) && forge.CastBlade("host",0),"Crew-Abguss und Werksklinge");
        var persisted=Economy.Decode(forge.Encode());
        Check(persisted.Get("host").Blade.IsEmpty && persisted.Get("guest").Blade.Bits==fork &&
            persisted.LastCasting.Bits==fork,"Klingen und letzte Werkstattform bleiben unabhängig erhalten");
        CheckPendingPurchases();
        CheckSnapshotIds();
        CheckTreasure();
        CheckScaledWorkshop();
        CheckCampaignProgress();
        CheckFinaleUnlock();
        CheckInterruptedTransactions();
        var e = new Economy("host");
        Check(e.Free("host") == 24000 && e.BufferCapacity == 72000, "Startkapazität");
        Check(e.Join("a") && e.Join("b") && e.Join("c") && !e.Join("fifth"), "bis zu vier Verbindungen");
        Check(e.BeginAction("host", 1) && !e.BeginAction("host", 1), "Transaktion nur einmal");
        Transfer(e, "host", 0, 24);
        e.Leave("a");
        e.Leave("b");
        e.Leave("c");
        Check(!e.BeginAction("a", 10), "Getrennter Spieler kann nicht handeln");
        e.Join("late");
        e.Tick(1000);
        Check(e.Queued == 22600 && e.Get("a").Money == 42000000L, "Teilcharge nach Trennung");
        e.Tick(20000);
        Check(e.Queued == 0 && e.WorkshopMoney == 24 * Economy.Coin / 5, "exakt einmal ausgezahlt");
        foreach (string id in new[] { "host", "a", "b", "c" })
            Check(e.Get(id).Money == 24 * Economy.Coin / 5, "alle vier ursprünglichen Spieler gleich bezahlt");
        Check(e.Get("late").Money == 0, "keine rückwirkende Auszahlung");
        e.Leave("late");
        for (int i = 0; i < 3; i++) Transfer(e, "host", 0, 24);
        e.CreditWax("host", 0, 24000);
        Check(e.Free("host") == 0 && e.Deposit("host") == 0, "voller Ofen und volles Inventar");
        bool rejectedOverfill = false;
        try { e.CreditWax("host", 0, 1); } catch (ArgumentOutOfRangeException) { rejectedOverfill = true; }
        Check(rejectedOverfill && e.Get("host").Inventory == 24000, "ungültige Gutschrift lässt Inventar unverändert");
        e.Tick(1000);
        Check(e.Deposit("host") == 1400 && e.Get("host").Inventory == 22600, "nur freier Ofenpuffer befüllt");
        e.Tick(60000);
        e.Deposit("host");
        e.Tick(60000);
        long purse = e.Get("host").Money;
        Check(e.Buy("host", UpgradeId.Scraper) && !e.Buy("host", UpgradeId.Scraper), "Kauf genau einmal");
        Check(e.Get("host").Money == purse - 65 * Economy.Coin && e.Get("host").ToolTier == 1, "Kaufpreis und Effekt");
        Check(!e.Buy("host", UpgradeId.Shovel), "fehlende Voraussetzung");
        e.Join("a");
        Check(!e.Buy("a", UpgradeId.FurnaceSpeed1), "Host kauft Gruppenausbau");
        Check(e.Donate("host", 1) && !e.Donate("a", -1), "freiwillige Spende");
        Check(e.Claim("a", 0, FindKind.Chest) && !e.Claim("host", 0, FindKind.Chest), "einmaliger Gruppenfund");
        Check(e.BoostCharges == 1 && !e.ActivateBoost(), "kein Boost bei leerer Warteschlange");
        e.CreditWax("host", 3, 1);
        e.Deposit("host");
        Check(e.ActivateBoost(), "Boost bei voller Warteschlange");
        e.Tick(1);
        Check(e.Queued == 0 && e.BoostRemainingMs == 19999, "Boost entleert Ofen");
        e.Tick(777);
        Check(e.BoostRemainingMs == 19222, "leerer Ofen verbraucht Restzeit");
        Check(e.Claim("host", 1, FindKind.Secret) && e.Get("host").Capacity == 28000 && e.Get("late").Capacity == 28000,
              "versteckter Kapazitätsausbau für Werkstatt");
        Check(e.Claim("host", 10, FindKind.Boost) && e.Claim("host", 11, FindKind.Boost)
              && e.Claim("host", 12, FindKind.Boost) && !e.Claim("host", 13, FindKind.Boost), "Ladungslimit");
        e.CreditWax("a", 1, 1001);
        e.Deposit("a");
        Check(e.ActivateBoost() && e.ActivateBoost() && e.BoostRemainingMs == 40000 && !e.ActivateBoost(), "20/40-Sekunden-Limit");

        var roundTrip = Economy.Decode(e.Encode());
        Check(roundTrip.Encode().SequenceEqual(e.Encode()), "Snapshot-Roundtrip inkl. FIFO, Aktionen und Boost");
        roundTrip.Tick(1000);
        for (int i = 0; i < 1000; i++) e.Tick(1);
        Check(roundTrip.Encode().SequenceEqual(e.Encode()), "unabhängig von Tickfrequenz");

        var fairness = new Economy("a");
        fairness.Join("b");
        fairness.Join("c");
        for (int i = 0; i < 13; i++) { Transfer(fairness, "a", 3, 24); fairness.Tick(60000); }
        Check(fairness.Buy("a", UpgradeId.FurnaceSpeed1), "Ofenstufe aus gemeinsamen Mitteln");
        Check(fairness.Donate("a", 90) && fairness.Buy("a", UpgradeId.FurnaceYield1), "Ausbeutestufe");
        long sharedBefore = fairness.WorkshopMoney;
        long privateBefore = fairness.Get("a").Money;
        fairness.CreditWax("a", 2, 1);
        fairness.Deposit("a");
        fairness.Tick(1);
        long microscopicValue = 15L * 185 * 115;
        Check((fairness.WorkshopMoney - sharedBefore) + (fairness.Get("a").Money - privateBefore) * 3 == microscopicValue,
              "kleinste Einheit zu 115% auf drei Spieler und Werkstatt restlos verteilt");

        string dir = Path.Combine(Path.GetTempPath(), "WaxMaxing.Economy." + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(dir, "slot.wxm");
        try
        {
            e.CreditWax("a", 2, 197);
            e.Deposit("a");
            GameSave.Write(path, e, 1811, new byte[] { 1, 2, 3 }, new byte[] { 4, 5 });
            var saved = GameSave.Load(path);
            Check(saved.Seed == 1811 && saved.World.SequenceEqual(new byte[] { 1, 2, 3 }) &&
                  saved.SessionData.SequenceEqual(new byte[] { 4, 5 }) && !saved.FromBackup, "Weltdaten im selben Dateisatz");
            Check(saved.Game.BoostRemainingMs == e.BoostRemainingMs && saved.Game.Queued == 197, "kein Offline-Fortschritt");
            Check(!saved.Game.IsOnline("a") && saved.Game.IsOnline("host") && saved.Game.BeginAction("host", 1) == false,
                  "Wiederbeitritt mit altem Konto und Aktionsschutz");
            Check(saved.Game.Get("a").Money == e.Get("a").Money, "Guthaben restauriert");
            saved.Game.Tick(4000);
            Check(saved.Game.Get("a").Money > e.Get("a").Money, "offene Charge zahlt auch nach Neustart an getrennten Spieler");
            GameSave.Write(path, saved.Game, 123, new byte[] { 9 }, null);
            File.WriteAllBytes(path, new byte[] { 1, 2, 3, 4 });
            saved = GameSave.Load(path);
            Check(saved.FromBackup && saved.Seed == 1811 && saved.Game.Queued == 197, "beschädigte Hauptdatei ersetzt durch letzte gültige Version");
            GameSave.Write(path, saved.Game, 22, new byte[] { 6 }, null);
            Check(GameSave.Load(path).Seed == 22 && GameSave.Load(path + ".bak").Seed == 1811,
                "neue Speicherung nach Wiederherstellung erhält gültige Sicherung");
            byte[] malformed = e.Encode();
            Array.Resize(ref malformed, malformed.Length - 3);
            bool rejected = false;
            try { Economy.Decode(malformed); } catch (InvalidDataException) { rejected = true; }
            Check(rejected, "verkürzter Snapshot abgewiesen");
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            if (File.Exists(path + ".bak")) File.Delete(path + ".bak");
            if (Directory.Exists(dir)) Directory.Delete(dir);
        }
        CheckEarlyPriceModel();
        Console.WriteLine("PASS " + assertions + " economy/save checks");
    }
}
