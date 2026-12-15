using System;

namespace WaxMaxing.Domain
{
    // Values are save-file identifiers. Add new items at the end.
    public enum UpgradeId
    {
        None, Scraper, Bag1, Run1, Edge1, Shovel, Bag2, FurnaceSpeed1,
        Lighter, FurnaceYield1, Bag3, FurnaceBuffer1,
        Pad1, Jump1, Bag4, Run2, HotTool, Jet1, FurnaceSpeed2, FurnaceBuffer2,
        Jet2, Flame, Pad2, Jump2, Bag5, FurnaceYield2, Run3, WideFlame, Pad4, Jet3,
        FurnaceSpeed3, FurnaceYield3, Bag6, FinalHeat, Edge2, Edge3, Reach1, Reach2, Reach3,
        HoneyRack, Updraft, MailSpool, FreightHook, GoldCore, TwinRoller,
        PowerGrip, Flywheel, MasterDrive, CargoFrame, KilnLine, DeepMill
    }

    public enum FindKind { Coins, Boost, Secret, Chest, Treasure }

    // Both shop views and the host use the same result. Suggesting an
    // unlocked group item never grants access to the workshop purse.
    public enum PurchaseState { Unavailable, Research, Blueprint, Owned, Prerequisite, Suggest, Funds, Ready }

    public sealed class Offer
    {
        public readonly UpgradeId Id, Prerequisite;
        public readonly string Name, Effect;
        public readonly int Price, RequiredPhase, MinimumStage, BlueprintWu;
        public readonly bool Shared;
        // These late purchases are optional. Lockboxes only award regular plans.
        public bool Expert { get { return Id>=UpgradeId.PowerGrip && Id<=UpgradeId.DeepMill; } }

        internal Offer(UpgradeId id, string name, string effect, int price,
                       UpgradeId prerequisite = UpgradeId.None, bool shared = false, int phase = 0, int blueprintWu = 0)
        {
            Id = id;
            Name = name;
            Effect = effect;
            Price = price;
            Prerequisite = prerequisite;
            Shared = shared;
            RequiredPhase = phase;
            BlueprintWu = blueprintWu;
            MinimumStage = id >= UpgradeId.HoneyRack ? 6 : phase == 0 ? 3 : phase <= 2 ? 4 : 5;
        }
    }

    public static class ShopCatalog
    {
        public static readonly Offer[] All = {
            new Offer(UpgradeId.Scraper, "Handschaber", "0,8 → 1,15 WU/s · dünne Scheiben", 65),
            new Offer(UpgradeId.Bag1, "Wachstasche I", "24 → 40 WU", 48, UpgradeId.Scraper),
            new Offer(UpgradeId.Run1, "Arbeitsschuhe", "5 → 5,5 m/s", 56, UpgradeId.Scraper),
            new Offer(UpgradeId.Edge1, "Feinschliff I", "Abbau +0,35 WU/s · Feuerzeug +20 % Heizbreite", 80, UpgradeId.Scraper),
            new Offer(UpgradeId.Shovel, "Breite Schaufel", "Breiter Schnitt · 2,6 WU/s plus Feinschliff", 144, UpgradeId.Edge1),
            new Offer(UpgradeId.Bag2, "Wachstasche II", "40 → 70 WU", 160, UpgradeId.Bag1),
            new Offer(UpgradeId.FurnaceSpeed1, "Ofentempo I", "1,4 → 2,6 WU/s", 150, UpgradeId.None, true),
            new Offer(UpgradeId.Lighter, "Feuerzeug", "Weicht Schicht 2 für 18 s auf. Mit der Schaufel ernten.", 260, UpgradeId.Shovel),
            new Offer(UpgradeId.FurnaceYield1, "Ofenausbeute I", "1 → 1,15 Münzen pro WU Einstiegswachs", 90, UpgradeId.FurnaceSpeed1, true),
            new Offer(UpgradeId.Bag3, "Wachstasche III", "70 → 110 WU", 320, UpgradeId.Bag2),
            new Offer(UpgradeId.FurnaceBuffer1, "Ofenspeicher I", "3 → 5 Gruppenladungen", 90, UpgradeId.None, true),
            new Offer(UpgradeId.Pad1, "Abbau-Pad", "1 gemeinsamer Platz · 0,8 WU/s · 40 WU Sammelraum", 180, UpgradeId.None, true, 1),
            new Offer(UpgradeId.Jump1, "Federstege", "1 → 1,25 m Sprunghöhe", 350, UpgradeId.Run1, false, 1),
            new Offer(UpgradeId.Bag4, "Wachskraxe", "110 → 170 WU", 580, UpgradeId.Bag3, false, 1),
            new Offer(UpgradeId.Run2, "Laufsohlen II", "5,5 → 6 m/s", 420, UpgradeId.Run1, false, 1),
            new Offer(UpgradeId.HotTool, "Heißklinge", "Harte Schichten direkt schneiden · 5,8 WU/s plus Feinschliff", 1550, UpgradeId.Lighter, false, 2),
            new Offer(UpgradeId.Jet1, "Werkstatt-Jetpack", "3 Sekunden Schub · lädt am Boden", 950, UpgradeId.Jump1, false, 2, 5600),
            new Offer(UpgradeId.FurnaceSpeed2, "Doppelschnecke", "2,6 → 8 WU/s", 430, UpgradeId.FurnaceSpeed1, true, 2, 4400),
            new Offer(UpgradeId.FurnaceBuffer2, "Chargensilo", "5 → 7 Gruppenladungen", 350, UpgradeId.FurnaceBuffer1, true, 2, 3600),
            new Offer(UpgradeId.Jet2, "Schubtank II", "3 → 5 Sekunden Schub", 2200, UpgradeId.Jet1, false, 3, 17000),
            new Offer(UpgradeId.Flame, "Flammenwerfer", "Durchgehende Schmelzfront · 9 WU/s plus Feinschliff", 4200, UpgradeId.HotTool, false, 3),
            new Offer(UpgradeId.Pad2, "Doppelstation", "2 Padplätze · je 1,4 WU/s und 70 WU", 1050, UpgradeId.Pad1, true, 3, 10000),
            new Offer(UpgradeId.Jump2, "Federstege II", "1,25 → 1,55 m Sprunghöhe", 1100, UpgradeId.Jump1, false, 3, 8500),
            new Offer(UpgradeId.Bag5, "Transportgestell", "170 → 280 WU", 1500, UpgradeId.Bag4, false, 3, 15000),
            new Offer(UpgradeId.FurnaceYield2, "Kondensator", "1,15 → 1,28 Münzen pro WU Einstiegswachs", 900, UpgradeId.FurnaceYield1, true, 3, 13300),
            new Offer(UpgradeId.Run3, "Laufsohlen III", "6 → 6,5 m/s", 1600, UpgradeId.Run2, false, 3, 11600),
            new Offer(UpgradeId.WideFlame, "Fächerdüse", "9 → 14 WU/s · 55 % breitere Schmelzfront", 6100, UpgradeId.Flame, false, 4),
            new Offer(UpgradeId.Pad4, "Vierfachstation", "4 Padplätze · je 2,2 WU/s und 110 WU", 2600, UpgradeId.Pad2, true, 4, 34000),
            new Offer(UpgradeId.Jet3, "Schubtank III", "5 → 7 Sekunden Schub", 3100, UpgradeId.Jet2, false, 4, 30000),
            new Offer(UpgradeId.FurnaceSpeed3, "Mehrkammerofen", "8 → 24 WU/s", 2700, UpgradeId.FurnaceSpeed2, true, 4, 22800),
            new Offer(UpgradeId.FurnaceYield3, "Wärmerückgewinnung", "1,28 → 1,42 Münzen pro WU Einstiegswachs", 2400, UpgradeId.FurnaceYield2, true, 4, 38200),
            new Offer(UpgradeId.Bag6, "Großraumträger", "280 → 480 WU", 3400, UpgradeId.Bag5, false, 4, 26400),
            new Offer(UpgradeId.FinalHeat, "Hochtemperaturkern", "18 WU/s plus Feinschliff · löst die tiefste Isolierschicht", 6900, UpgradeId.WideFlame, false, 5),
            new Offer(UpgradeId.Edge2, "Feinschliff II", "Abbau insgesamt +0,70 WU/s · Feuerzeug +40 % Heizbreite", 175, UpgradeId.Edge1),
            new Offer(UpgradeId.Edge3, "Feinschliff III", "Abbau insgesamt +1,05 WU/s · Feuerzeug +60 % Heizbreite", 480, UpgradeId.Edge2, false, 1),
            new Offer(UpgradeId.Reach1, "Langgriff I", "Alle Werkzeuge erreichen 20 cm weiter.", 24),
            new Offer(UpgradeId.Reach2, "Langgriff II", "Alle Werkzeuge erreichen 40 cm weiter.", 105, UpgradeId.Reach1),
            new Offer(UpgradeId.Reach3, "Langgriff III", "Alle Werkzeuge erreichen 60 cm weiter.", 290, UpgradeId.Reach2, false, 1),
            new Offer(UpgradeId.HoneyRack, "Wabenrahmen", "480 → 660 WU für große Ladungen", 3600, UpgradeId.Bag6, false, 5, 47000),
            new Offer(UpgradeId.Updraft, "Aufwind", "Fächerschnitte mit Ertrag laden bis zu 3 Sekunden Jetschub nach.", 3950, UpgradeId.Jet3, false, 5, 52000),
            new Offer(UpgradeId.MailSpool, "Frachtspule", "Talpost für Tasche und Pads kostet nur noch 60 Schwung.", 3150, UpgradeId.HoneyRack, false, 5, 57000),
            new Offer(UpgradeId.FreightHook, "Sammelfracht", "Eine Fahrt holt auch weitere versandbereite Pads ab.", 3400, UpgradeId.Pad4, true, 5, 62000),
            new Offer(UpgradeId.GoldCore, "Goldkern", "Goldrausch stärkt 28 statt 16 deiner Schnitte.", 4400, UpgradeId.Edge3, false, 5, 67000),
            new Offer(UpgradeId.TwinRoller, "Doppelwalze", "Ein Rollschnitt gibt dir sofort 60 Schwung zurück.", 4950, UpgradeId.WideFlame, false, 5, 72000),
            new Offer(UpgradeId.PowerGrip, "Kraftgriff", "Alle Handwerkzeuge · 35 % mehr Abbau und breitere Schnitte.", 10000, UpgradeId.None, false, 3),
            new Offer(UpgradeId.Flywheel, "Schwungrad", "Handabbau insgesamt +75 % · breitere Schnitte.", 35000, UpgradeId.PowerGrip, false, 4),
            new Offer(UpgradeId.MasterDrive, "Meisterantrieb", "Handabbau insgesamt +150 % · bis zu 47,6 WU/s.", 100000, UpgradeId.Flywheel, false, 5),
            new Offer(UpgradeId.CargoFrame, "Lastenrahmen", "Deine Tasche fasst zusätzlich 660 WU.", 20000, UpgradeId.None, false, 4),
            new Offer(UpgradeId.KilnLine, "Ofenstraße", "Der Ofen schmilzt zusätzlich 90 WU/s für das ganze Team.", 32000, UpgradeId.None, true, 4),
            new Offer(UpgradeId.DeepMill, "Tiefenfräse", "Tagebau und Serie holen auch das letzte Tiefenwachs.", 100000, UpgradeId.None, true, 5)
        };
        public static Offer Find(UpgradeId id)
        {
            int index = (int)id - 1;
            return index >= 0 && index < All.Length ? All[index] : null;
        }

        internal static ulong Flag(UpgradeId id) { return 1UL << (int)id; }
    }
}
