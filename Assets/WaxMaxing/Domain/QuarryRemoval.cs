using System;
using System.Collections.Generic;
using System.IO;

namespace WaxMaxing.Domain
{
    // One confirmation refers to one snapshot of one local slot. Never use a
    // wildcard here. A quarry can share its directory with unrelated profiles.
    internal sealed class QuarryRemoval
    {
        static readonly string[] Parts={
            "",".bak",".vor-goldschicht",".vor-fahrspur",".vor-tallicht",".vor-fuhrpark",
            ".probe",".probe.bak",".probe.vor-goldschicht",".probe.vor-fahrspur",".probe.vor-tallicht",".probe.vor-fuhrpark"
        };
        readonly string path;
        readonly FileInfo[] files=new FileInfo[Parts.Length];
        public readonly int Slot;

        public QuarryRemoval(int slot,string savePath)
        {
            if(slot<1) throw new ArgumentOutOfRangeException("slot");
            Slot=slot;
            path=Path.GetFullPath(savePath);
            for(int i=0;i<Parts.Length;i++)
            {
                var file=new FileInfo(path+Parts[i]);
                file.Refresh(); // Cache the time and size until confirmation.
                if(file.Exists) files[i]=file;
            }
            if(files[0]==null && files[1]==null) throw new FileNotFoundException();
        }

        public void CheckSnapshot()
        {
            for(int i=0;i<Parts.Length;i++)
            {
                var previous=files[i];
                var current=new FileInfo(path+Parts[i]);
                if(current.Exists!=(previous!=null) || current.Exists &&
                    (current.LastWriteTimeUtc!=previous.LastWriteTimeUtc || current.Length!=previous.Length))
                    throw new IOException("Der Spielstand hat sich geändert.");
                if(current.Exists && (current.Attributes&(FileAttributes.ReadOnly|FileAttributes.ReparsePoint))!=0)
                    throw new UnauthorizedAccessException();
            }
        }

        public void Confirm()
        {
            // The session lease also protects F8's separate test workshop.
            using(new FileStream(path+".session",FileMode.OpenOrCreate,FileAccess.ReadWrite,
                FileShare.None,1,FileOptions.DeleteOnClose))
            using(new FileStream(path+".lock",FileMode.OpenOrCreate,FileAccess.ReadWrite,
                FileShare.None,1,FileOptions.DeleteOnClose))
            {
                CheckSnapshot();
                // Refuse the entire operation if any component is locked. Move
                // within the same directory so a failed rename can be undone.
                string folder=Path.GetDirectoryName(path);
                var staged=new Dictionary<string,string>();
                try
                {
                    foreach(var part in files)
                    {
                        if(part==null) continue;
                        // Keep the temporary name short even for older Windows
                        // profiles with deeply nested migration backups.
                        string pending=Path.Combine(folder,Path.GetRandomFileName()+".removing");
                        File.Move(part.FullName,pending);
                        staged.Add(part.FullName,pending);
                    }
                }
                catch
                {
                    foreach(var part in staged) File.Move(part.Value,part.Key);
                    throw;
                }
                foreach(string pending in staged.Values) File.Delete(pending);
            }
        }
    }
}
