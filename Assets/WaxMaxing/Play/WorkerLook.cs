using System;
using System.IO;
using UnityEngine;

namespace WaxMaxing.Play
{
    public readonly struct WorkerLook : IEquatable<WorkerLook>
    {
        public readonly int Body, Coat, Skin, Hair, Hat;
        internal static readonly string[] HatNames={"Fliegerbrille","Grubenhelm","Blumenkranz","Freier Docht",
            "Hummelhaube","Funkfuchs","Rennflügel","Sonnenkrone"};
        public static WorkerLook Default => default;
        internal static readonly string[] Models={"Operator","OperatorF","OperatorTeo","OperatorNia",
            "OperatorBosse","OperatorSvea","OperatorIvo","OperatorEnna"};
        internal static readonly string[] Names={"Jaro","Mira","Teo","Nia","Bosse","Svea","Ivo","Enna"};
        internal static readonly string[] Roles={"Ofenmeister","Gießerin","Uhrmacher","Imkerin",
            "Schmied","Pilotin","Vermesser","Kerzenmalerin"};
        // Each portrait is a starting point. Hats are independent of the cast,
        // so choosing a new face never puts on a locked reward.
        internal static WorkerLook Original(int body,int hat=3)
        {
            switch(body)
            {
                case 0: return new WorkerLook(body,0,0,0,hat);
                case 1: return new WorkerLook(body,2,6,3,hat);
                case 2: return new WorkerLook(body,6,3,5,hat);
                case 3: return new WorkerLook(body,1,7,1,hat);
                case 4: return new WorkerLook(body,7,4,0,hat);
                case 5: return new WorkerLook(body,3,1,3,hat);
                case 6: return new WorkerLook(body,5,5,1,hat);
                case 7: return new WorkerLook(body,4,2,6,hat);
                default: throw new ArgumentOutOfRangeException(nameof(body));
            }
        }
        internal static readonly string[] CoatNames={"Petrol","Safran","Ziegelrot","Kobalt","Brombeere","Salbei","Nachtblau","Schiefer"};
        internal static readonly string[] SkinNames={"Sand","Porzellan","Ocker","Kupfer","Kastanie","Umbra","Aprikose","Karamell"};
        internal static readonly string[] HairNames={"Walnuss","Kohle","Honigblond","Kupferrot","Kastanie","Silber","Pflaume","Eisblau"};
        internal static readonly Color32[] Coats={new Color32(40,117,120,255),new Color32(228,157,59,255),new Color32(185,76,57,255),
            new Color32(67,103,160,255),new Color32(135,74,126,255),new Color32(112,142,111,255),
            new Color32(42,72,110,255),new Color32(70,80,89,255)};
        internal static readonly Color32[] Skins={new Color32(223,166,123,255),new Color32(249,203,169,255),new Color32(205,148,92,255),
            new Color32(178,112,77,255),new Color32(137,82,58,255),new Color32(99,62,47,255),
            new Color32(242,178,142,255),new Color32(158,97,62,255)};
        internal static readonly Color32[] Hairs={new Color32(93,57,39,255),new Color32(46,40,42,255),new Color32(209,163,92,255),
            new Color32(166,78,43,255),new Color32(119,63,47,255),new Color32(174,176,165,255),
            new Color32(111,55,102,255),new Color32(128,176,193,255)};
        public Color CoatColor=>Coats[Coat];
        public Color SkinColor=>Skins[Skin];
        public Color HairColor=>Hairs[Hair];

        public WorkerLook(int body,int coat,int skin,int hair,int hat=0)
        {
            if((uint)body>=Models.Length || (uint)coat>=Coats.Length || (uint)skin>=Skins.Length || (uint)hair>=Hairs.Length || (uint)hat>=HatNames.Length)
                throw new ArgumentOutOfRangeException("Ungültige Arbeitskleidung.");
            Body=body; Coat=coat; Skin=skin; Hair=hair; Hat=hat;
        }
        // WKL1 and the network presence frame both reserve one ushort. The
        // original body bit and all four colour/hat fields stay in place.
        // Bits 13 and 14 extend the body. Bit 15 remains invalid.
        public ushort Packed=>(ushort)((Body&1) | Coat<<1 | Skin<<4 | Hair<<7 | Hat<<10 | (Body>>1)<<13);
        public static bool TryUnpack(ushort value,out WorkerLook look)
        {
            int body=(value&1)|((value>>12)&14);
            int coat=(value>>1)&7,skin=(value>>4)&7,hair=(value>>7)&7,hat=(value>>10)&7;
            if(body>=Models.Length || coat>=Coats.Length || skin>=Skins.Length ||
                hair>=Hairs.Length || hat>=HatNames.Length) {look=Default;return false;}
            look=new WorkerLook(body,coat,skin,hair,hat); return true;
        }
        public bool Equals(WorkerLook other)=>Packed==other.Packed;
        public override bool Equals(object obj)=>obj is WorkerLook other && Equals(other);
        public override int GetHashCode()=>Packed;

        const int Header=0x314C4B57;
        const string FileName="Arbeitskleidung.wxl";
        static bool TryRead(string path,out WorkerLook look)
        {
            look=Default;
            if(!File.Exists(path)) return false;
            try
            {
                using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
                using(var reader=new BinaryReader(file))
                    return file.Length==6 && reader.ReadInt32()==Header && TryUnpack(reader.ReadUInt16(),out look);
            }
            catch(IOException) {return false;}
            catch(UnauthorizedAccessException) {return false;}
        }
        internal static WorkerLook Load(string directory)
        {
            string path=Path.Combine(directory,FileName);
            return TryRead(path,out var result) || TryRead(path+".bak",out result) ? result : Default;
        }
        internal void Save(string directory)
        {
            Directory.CreateDirectory(directory);
            var path=Path.Combine(directory,FileName);
            var temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using(var file=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var writer=new BinaryWriter(file))
                { writer.Write(Header); writer.Write(Packed); writer.Flush(); file.Flush(true); }
                if(!File.Exists(path))
                {
                    try { File.Move(temporary,path); return; }
                    catch(IOException) when(File.Exists(path)) { }
                }
                // When the last load used the backup, keep that good copy for the next recovery.
                File.Replace(temporary,path,TryRead(path,out _)?path+".bak":null);
            }
            finally { if(File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
