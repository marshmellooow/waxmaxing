using System;
using System.IO;
using System.Linq;
using WaxMaxing.Domain;
using WaxMaxing.World;

// Offline check and optional local rehearsal save. Reuse only the owner's public
// player ID from an existing save. Never copy a key, guest list or campaign data.
static class FinaleSave
{
    static void Check(string path,string host)
    {
        var loaded=GameSave.Load(path);
        var book=loaded.Game;
        var field=WaxField.Restore(loaded.World);
        var survey=new DigSite(field,6).Survey(book.FinaleUnlocked);
        if(loaded.FromBackup || !CompletionRun.Load(loaded).Practice || loaded.Seed!=field.Seed || book.HostId!=host ||
           book.OnlineCount!=1 || book.Phase!=5 || book.Completed || !book.FinaleUnlocked ||
           !survey.Revealed || !survey.Ready || survey.ZonePercent.Any(value=>value!=100) ||
           !book.CompleteFinale() || book.CompleteFinale())
            throw new InvalidDataException("Finale nicht startbereit.");
        // Completion above only affected the disposable in-memory copy.
        if(GameSave.Load(path).Game.Completed) throw new InvalidDataException("Finale bereits ausgelöst.");
        Console.WriteLine("PASS 3 zones at 100%, research 5, ship ready, launch once, save still unplayed.");
    }
    static void Main(string[] args)
    {
        if(args.Length!=0 && args.Length!=2) throw new ArgumentException("Expected an owner save and a new save path.");
        bool local=args.Length==2;
        string host=local?GameSave.Load(args[0]).Game.HostId:"finale-check";
        string destination=local?Path.GetFullPath(args[1]):null;
        string folder=local?Path.GetDirectoryName(destination):Path.GetTempPath();
        if(local && (Path.GetExtension(destination)!=".wax" || Directory.GetFiles(folder,Path.GetFileName(destination)+"*").Length!=0))
            throw new IOException("Der Speicherplatz ist schon in Benutzung.");
        string pending=Path.Combine(folder,"Finale-"+Guid.NewGuid().ToString("N")+".tmp");
        try
        {
            var book=Economy.FinaleRehearsal(host);
            var field=DigSite.FinaleRehearsal();
            GameSave.Write(pending,book,field.Seed,field.Capture(),CompletionRun.Begin(practice:true).Encode());
            Check(pending,host);
            if(!local) return;
            // Do not change the default selected quarry or replace an existing save.
            File.SetLastWriteTimeUtc(pending,File.GetLastWriteTimeUtc(args[0]).AddSeconds(-1));
            File.Move(pending,destination);
            Check(destination,host);
        }
        finally { if(File.Exists(pending)) File.Delete(pending); }
    }
}
