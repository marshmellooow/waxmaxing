using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WaxMaxing.Domain
{
    // One id per new save, independent of the slot number and short terrain seed.
    // The existing checksummed session section carries the clock across sessions.
    internal sealed class CompletionRun
    {
        const int Magic=0x31435857; // WXC1
        const int PracticeMagic=0x31545857; // WXT1, follows exported rehearsal saves across renames
        const long MaxTime=315360000000; // ten years of simulated time
        public readonly Guid Id;
        public readonly bool SinceUpdate;
        public readonly bool Practice;
        public long ElapsedMs { get; private set; }
        public long FinishedUtc { get; private set; }

        CompletionRun(Guid id,bool sinceUpdate,long elapsed,long finished,bool practice=false)
        {
            Id=id; SinceUpdate=sinceUpdate; ElapsedMs=elapsed; FinishedUtc=finished; Practice=practice;
        }

        public static CompletionRun Begin(bool practice=false)
        {
            return new CompletionRun(Guid.NewGuid(),false,0,0,practice);
        }

        public void Advance(int milliseconds)
        {
            if(milliseconds>0 && FinishedUtc==0)
                ElapsedMs=Math.Min(MaxTime,ElapsedMs+milliseconds);
        }

        public CompletionRun Finish()
        {
            return new CompletionRun(Id,SinceUpdate,ElapsedMs,DateTime.UtcNow.Ticks,Practice);
        }

        public CompletionRun AsPractice()
        {
            return Practice?this:new CompletionRun(Id,SinceUpdate,ElapsedMs,FinishedUtc,true);
        }

        public void Write(BinaryWriter writer)
        {
            writer.Write(Practice?PracticeMagic:Magic);
            writer.Write(Id.ToByteArray());
            writer.Write(SinceUpdate);
            writer.Write(ElapsedMs);
            writer.Write(FinishedUtc);
        }

        public byte[] Encode()
        {
            using(var stream=new MemoryStream())
            using(var writer=new BinaryWriter(stream))
            {
                Write(writer);
                return stream.ToArray();
            }
        }

        public static CompletionRun Read(BinaryReader reader,bool requireFinish)
        {
            int kind=reader.ReadInt32();
            if(kind!=Magic && kind!=PracticeMagic) throw new InvalidDataException("Unbekannte Revierzeit.");
            var bytes=reader.ReadBytes(16);
            if(bytes.Length!=16) throw new InvalidDataException("Unvollständige Revierkennung.");
            var id=new Guid(bytes);
            byte partialFlag=reader.ReadByte();
            long elapsed=reader.ReadInt64(), finished=reader.ReadInt64();
            if(id==Guid.Empty || partialFlag>1 || elapsed<0 || elapsed>MaxTime ||
                finished<0 || finished>DateTime.MaxValue.Ticks || requireFinish && finished==0)
                throw new InvalidDataException("Ungültige Revierzeit.");
            return new CompletionRun(id,partialFlag==1,elapsed,finished,kind==PracticeMagic);
        }

        public static CompletionRun Load(LoadedGame saved)
        {
            var bytes=saved.SessionData;
            int kind=bytes!=null && bytes.Length>=4?BitConverter.ToInt32(bytes,0):0;
            if(kind==Magic || kind==PracticeMagic)
            {
                using(var stream=new MemoryStream(bytes,false))
                using(var reader=new BinaryReader(stream))
                {
                    var value=Read(reader,false);
                    if(stream.Position!=stream.Length || !saved.Game.Completed && value.FinishedUtc!=0)
                        throw new InvalidDataException("Unpassende Revierzeit.");
                    return value;
                }
            }
            // Old primary and backup copies must agree on the same legacy id,
            // even if both are restored separately after a successful launch.
            using(var hash=SHA256.Create())
            {
                var name=Encoding.UTF8.GetBytes(saved.Game.HostId+"."+saved.Seed.ToString("X8"));
                byte[] key=new byte[16];
                Array.Copy(hash.ComputeHash(name),key,key.Length);
                return new CompletionRun(new Guid(key),true,0,0);
            }
        }
    }

    // One immutable receipt per run in the player's own profile. Replacing,
    // restoring or deleting a quarry never renumbers completed runs. The
    // short-lived lock prevents conflicting writes across local game sessions.
    internal static class CompletionHistory
    {
        public static int Record(string directory,ref CompletionRun run)
        {
            if(run.FinishedUtc==0 || run.Practice) throw new InvalidOperationException("Kein gewerteter Abschluss.");
            Directory.CreateDirectory(directory);
            string file=Path.Combine(directory,run.Id.ToString("N")+".wxc");
            using(var guard=new FileStream(Path.Combine(directory,"index.lock"),FileMode.OpenOrCreate,
                FileAccess.ReadWrite,FileShare.None,1,FileOptions.DeleteOnClose))
            {
                if(File.Exists(file))
                {
                    using(var reader=new BinaryReader(File.OpenRead(file)))
                    {
                        int prior=reader.ReadInt32();
                        var saved=CompletionRun.Read(reader,true);
                        if(prior<1 || saved.Id!=run.Id || reader.BaseStream.Position!=reader.BaseStream.Length)
                            throw new InvalidDataException("Ungültiger Abschlusseintrag.");
                        run=saved;
                        return prior;
                    }
                }
                int number=1;
                foreach(string entry in Directory.EnumerateFiles(directory,"*.wxc"))
                {
                    Guid key;
                    if(Guid.TryParseExact(Path.GetFileNameWithoutExtension(entry),"N",out key)) number++;
                }
                string temporary=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                try
                {
                    using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                    using(var writer=new BinaryWriter(stream))
                    {
                        writer.Write(number);
                        run.Write(writer);
                        writer.Flush();
                        stream.Flush(true);
                    }
                    File.Move(temporary,file);
                    return number;
                }
                finally { if(File.Exists(temporary)) File.Delete(temporary); }
            }
        }
    }
}
