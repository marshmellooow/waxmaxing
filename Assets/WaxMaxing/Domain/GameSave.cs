using System;
using System.IO;
using System.Security.Cryptography;

namespace WaxMaxing.Domain
{
    public sealed class LoadedGame
    {
        public Economy Game { get; internal set; }
        public int Seed { get; internal set; }
        public byte[] World { get; internal set; }
        public byte[] SessionData { get; internal set; }
        public bool FromBackup { get; internal set; }
    }

    public static class GameSave
    {
        const uint Magic = 0x534D5857; // WXMS, little endian
        public const int SchemaVersion = 1, GeneratorVersion = 1;
        const int MaxWorld = 64 * 1024 * 1024, MaxSession = 4 * 1024 * 1024, DigestSize = 32;
        const long MaxFile = MaxWorld + MaxSession + Economy.MaxEncoded + 128;
        static readonly object SaveLock = new object();

        public static void Write(string path, Economy game, int seed, byte[] world, byte[] sessionData)
        {
            if (game == null) throw new ArgumentNullException("game");
            WriteEncoded(path,game.Encode(),seed,world,sessionData);
        }

        // A background writer receives only a closed snapshot, never the running game.
        internal static void WriteEncoded(string path, byte[] accounts, int seed, byte[] world, byte[] sessionData, bool createOnly=false)
        {
            if (accounts == null || accounts.Length > Economy.MaxEncoded) throw new ArgumentException("Ungültiges Kontobuch.", "accounts");
            if (world == null || world.Length > MaxWorld) throw new ArgumentException("Ungültige Weltdaten.", "world");
            if (sessionData == null) sessionData = new byte[0];
            if (sessionData.Length > MaxSession) throw new ArgumentOutOfRangeException("sessionData");
            path = Path.GetFullPath(path);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            lock (SaveLock)
            using (var guard = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite,
                         FileShare.None, 1, FileOptions.DeleteOnClose))
            {
                string pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                    using (var writer = new BinaryWriter(file))
                    {
                        writer.Write(Magic);
                        writer.Write(SchemaVersion);
                        writer.Write(GeneratorVersion);
                        writer.Write(seed);
                        WriteBlob(writer, accounts);
                        WriteBlob(writer, world);
                        WriteBlob(writer, sessionData);
                        writer.Flush();
                        file.Position = 0;
                        byte[] checksum;
                        using (var sha = SHA256.Create()) checksum = sha.ComputeHash(file);
                        file.Write(checksum, 0, checksum.Length);
                        file.Flush(true);
                    }
                    ReadFile(pending);
                    // A fresh slot must never replace a file from another game
                    // process, including a recoverable save with just a backup.
                    if (createOnly && File.Exists(path+".bak"))
                        throw new IOException("Zu diesem Revier existiert bereits eine Sicherung.");
                    if (createOnly || !File.Exists(path)) File.Move(pending, path);
                    else
                    {
                        // After recovery the corrupt primary must never displace the good backup.
                        string backup = path + ".bak";
                        try { ReadFile(path); }
                        catch (InvalidDataException) { backup = null; }
                        File.Replace(pending, path, backup);
                    }
                }
                finally { if (File.Exists(pending)) File.Delete(pending); }
            }
        }

        public static LoadedGame Load(string path)
        {
            LoadedGame saved;
            try { saved = ReadFile(path); }
            catch (InvalidDataException)
            {
                if (!File.Exists(path + ".bak")) throw;
                saved = ReadFile(path + ".bak");
                saved.FromBackup = true;
            }
            catch (FileNotFoundException)
            {
                if (!File.Exists(path + ".bak")) throw;
                saved = ReadFile(path + ".bak");
                saved.FromBackup = true;
            }
            saved.Game.RestoreHostSession();
            return saved;
        }

        static LoadedGame ReadFile(string path)
        {
            using (var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                if (file.Length < DigestSize + 28 || file.Length > MaxFile) throw new InvalidDataException("Ungültige Spielstandgröße.");
                using (var reader = new BinaryReader(file))
                {
                    int length = (int)file.Length - DigestSize;
                    byte[] payload = reader.ReadBytes(length);
                    byte[] expected = reader.ReadBytes(DigestSize);
                    if (payload.Length != length || expected.Length != DigestSize) throw new InvalidDataException("Spielstand unvollständig.");
                    byte[] actual;
                    using (var sha = SHA256.Create()) actual = sha.ComputeHash(payload);
                    for (int i = 0; i < expected.Length; i++)
                        if (actual[i] != expected[i]) throw new InvalidDataException("Spielstand-Prüfsumme ungültig.");
                    using (var stream = new MemoryStream(payload, false))
                    using (var parts = new BinaryReader(stream))
                    {
                        if (parts.ReadUInt32() != Magic) throw new InvalidDataException("Unbekannter Dateityp.");
                        if (parts.ReadInt32() != SchemaVersion || parts.ReadInt32() != GeneratorVersion)
                            throw new NotSupportedException("Diese Spielstandversion wird nicht unterstützt.");
                        var saved = new LoadedGame();
                        saved.Seed = parts.ReadInt32();
                        saved.Game = Economy.Decode(ReadBlob(parts, Economy.MaxEncoded));
                        if(saved.Game.ExpeditionSeed!=0 && saved.Game.ExpeditionSeed!=saved.Seed)
                            throw new InvalidDataException("Der Startplatz passt nicht zum gespeicherten Revier.");
                        saved.World = ReadBlob(parts, MaxWorld);
                        saved.SessionData = ReadBlob(parts, MaxSession);
                        if (stream.Position != stream.Length) throw new InvalidDataException("Unerwartete Spielstanddaten.");
                        return saved;
                    }
                }
            }
        }

        static void WriteBlob(BinaryWriter writer, byte[] blob)
        {
            writer.Write(blob.Length);
            writer.Write(blob);
        }

        static byte[] ReadBlob(BinaryReader reader, int maximum)
        {
            var stream = reader.BaseStream;
            if (stream.Length - stream.Position < 4) throw new InvalidDataException("Fehlende Datenlänge.");
            int length = reader.ReadInt32();
            if (length < 0 || length > maximum || length > stream.Length - stream.Position)
                throw new InvalidDataException("Ungültige Datenlänge.");
            return reader.ReadBytes(length);
        }
    }
}
