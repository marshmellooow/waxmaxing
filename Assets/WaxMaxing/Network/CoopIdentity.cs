using System;
using System.IO;
using System.Security.Cryptography;

namespace WaxMaxing.Network
{
    // The save contains this key's fingerprint. Only this installation stores the signing key.
    public sealed class CoopIdentity : IDisposable
    {
        readonly RSA signingKey;
        readonly byte[] modulus;
        public string Id { get; private set; }

        CoopIdentity(RSA key)
        {
            signingKey = key;
            modulus = key.ExportParameters(false).Modulus;
            Id = Fingerprint(modulus);
        }

        public static CoopIdentity Open(string folder)
        {
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "coop-profile.key");
            if (!File.Exists(path))
            {
                string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    using (var key = NewKey())
                    using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    using (var writer = new BinaryWriter(file))
                    {
                        var p = key.ExportParameters(true);
                        if (p.Modulus.Length != 256 || !IsStandardExponent(p.Exponent))
                            throw new CryptographicException("RSA-2048 wird benötigt.");
                        writer.Write(p.Modulus); writer.Write(p.P); writer.Write(p.Q);
                        writer.Write(p.DP); writer.Write(p.DQ); writer.Write(p.InverseQ); writer.Write(p.D);
                        writer.Flush();
                        file.Flush(true);
                    }
                    try { File.Move(temporary, path); }
                    catch (IOException) { if (!File.Exists(path)) throw; }
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }

            using (var file = File.OpenRead(path))
            using (var reader = new BinaryReader(file))
            {
                if (file.Length != 1152) throw new InvalidDataException("Koop-Profil beschädigt.");
                var p = new RSAParameters {
                    Modulus = reader.ReadBytes(256), Exponent = new byte[] {1, 0, 1},
                    P = reader.ReadBytes(128), Q = reader.ReadBytes(128), DP = reader.ReadBytes(128),
                    DQ = reader.ReadBytes(128), InverseQ = reader.ReadBytes(128), D = reader.ReadBytes(256)
                };
                var rsa = NewKey();
                try { rsa.ImportParameters(p); return new CoopIdentity(rsa); }
                catch { rsa.Dispose(); throw; }
            }
        }

        static RSA NewKey()
        {
            // The Windows provider generates its key at construction and supports SHA-256.
            var key = new RSACryptoServiceProvider(2048);
            key.PersistKeyInCsp = false;
            return key;
        }

        static bool IsStandardExponent(byte[] exponent)
        {
            return exponent.Length == 3 && exponent[0] == 1 && exponent[1] == 0 && exponent[2] == 1;
        }

        static string Fingerprint(byte[] publicKey)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(publicKey)).Replace("-", "").ToLowerInvariant();
        }

        public static byte[] Challenge()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return bytes;
        }

        public byte[] Prove(byte[] challenge)
        {
            if (challenge.Length != 32) throw new InvalidDataException();
            var signature = signingKey.SignData(challenge, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            var proof = new byte[512];
            Buffer.BlockCopy(modulus, 0, proof, 0, 256);
            Buffer.BlockCopy(signature, 0, proof, 256, 256);
            return proof;
        }

        public static string Verify(byte[] challenge, byte[] proof)
        {
            if (challenge == null || challenge.Length != 32 || proof.Length != 512) return null;
            var publicKey = new byte[256];
            var signature = new byte[256];
            Buffer.BlockCopy(proof, 0, publicKey, 0, 256);
            Buffer.BlockCopy(proof, 256, signature, 0, 256);
            try
            {
                using (var rsa = NewKey())
                {
                    rsa.ImportParameters(new RSAParameters {Exponent = new byte[] {1, 0, 1}, Modulus = publicKey});
                    return rsa.VerifyData(challenge, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1)
                        ? Fingerprint(publicKey) : null;
                }
            }
            catch (CryptographicException) { return null; }
        }

        public void Dispose() { signingKey.Dispose(); }
    }
}
