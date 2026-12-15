using System;
using System.IO;
using WaxMaxing.World;

namespace WaxMaxing.Domain
{
    // Independent QA tool for replaying a finished campaign's launch with another connected crew.
    public sealed partial class Economy
    {
        public static void Main(string[] args)
        {
            string source=args[0], destination=args[1];
            var save=GameSave.Load(Path.Combine(source,"Werkstatt.wax"));
            var field=WaxField.Restore(save.World);
            if(!save.Game.Completed || !save.Game.FinaleUnlocked || !new DigSite(field).Survey(true).Ready)
                throw new InvalidDataException("A completed and excavated campaign is required.");
            save.Game.Completed=false;
            Directory.CreateDirectory(destination);
            GameSave.Write(Path.Combine(destination,"Werkstatt.wax"),save.Game,save.Seed,save.World,null);
            File.Copy(Path.Combine(source,"coop-profile.key"),Path.Combine(destination,"coop-profile.key"));
            Console.WriteLine(destination);
        }
    }
}
