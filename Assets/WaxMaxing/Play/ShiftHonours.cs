using System;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const int BeeHat=4, RadioHat=5, RaceHat=6, CrownHat=7;
        const int BlossomAward=12;
        const int MeritHeader=0x314D5857; // WXM1
        byte honours, announcedLater;
        string HonoursPath=>Path.Combine(profile,"Auszeichnungen.wxm");

        // Permanent local unlocks, separate from the current save and from the outfit.
        // A world copied to a new slot can confer an honour, never take one away.
        static byte ReadHonours(string path)
        {
            try
            {
                if(!File.Exists(path)) return 0;
                using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete))
                using(var r=new BinaryReader(f))
                {
                    if(f.Length!=6 || r.ReadInt32()!=MeritHeader) return 0;
                    byte bits=r.ReadByte();
                    return (bits&15)==0 && r.ReadByte()==(bits^255)?bits:(byte)0;
                }
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException) { return 0; }
        }
        byte ReadHonours()=> (byte)(ReadHonours(HonoursPath)|ReadHonours(HonoursPath+".bak"));
        bool CanWear(int hat)=>hat<BeeHat || (honours&(1<<hat))!=0;

        void InitHonours()
        {
            if(Stage<6) return;
            honours=ReadHonours();
            if(localLook.Hat>=BeeHat) Award(localLook.Hat,false);
            if(rememberedTape) Award(RadioHat,false);
            if(CanWear(RaceHat)) return;
            ReadRecord();
            if(highScore>=ExpressShift.Silver) Award(RaceHat,false);
            for(int i=0;i<Trails.Length && !CanWear(RaceHat);i++)
                if((TrialEcho.Load(TrialPath(i),i,Trails[i].Seed)?.Score??0)>=ExpressShift.Silver)
                    Award(RaceHat,false);
        }

        void Award(int hat,bool announce=true)
        {
            if(Stage<6 || developerTest || CanWear(hat) || cup!=null) return;
            byte bit=(byte)(1<<hat);
            honours|=bit;
            string file=HonoursPath;
            string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                Directory.CreateDirectory(profile);
                honours|=ReadHonours();
                using(var f=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var w=new BinaryWriter(f))
                {
                    w.Write(MeritHeader); w.Write(honours); w.Write((byte)(honours^255)); w.Flush(); f.Flush(true);
                }
                if(File.Exists(file)) File.Replace(temp,file,ReadHonours(file)==0?null:file+".bak");
                else File.Move(temp,file);
                if(announce) announcedLater|=bit;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("Auszeichnung konnte nicht gespeichert werden. "+e.Message);
                Say(WorkerLook.HatNames[hat]+" freigeschaltet. Profil konnte nicht gespeichert werden.");
            }
            finally
            {
                try { if(File.Exists(temp)) File.Delete(temp); }
                catch(Exception e) when(e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning(e.Message); }
            }
        }

        void RevierHonours()
        {
            if(trial || developerTest || !GoldEnabled) return;
            if(economy.Blossoms>=BlossomAward) Award(BeeHat);
            if(economy.PirateTape) Award(RadioHat);
            if(economy.Completed) Award(CrownHat);
        }
        void HonourMessage()
        {
            if(announcedLater==0 || Time.unscaledTime<noticeUntil || Racing || RaceRecap ||
                !(page==Page.Game || page==Page.Title || page==Page.TrailResult) || cup!=null) return;
            for(int hat=BeeHat;hat<=CrownHat;hat++)
                if((announcedLater&(1<<hat))!=0)
                {
                    announcedLater=(byte)(announcedLater&~(1<<hat));
                    Say("Neu in der Umkleide · "+WorkerLook.HatNames[hat]);
                    sound.Cue("order");
                    return;
                }
        }
        string HonourGoal(int hat)
        {
            if(CanWear(hat)) return hat>=BeeHat?"Für dein Profil freigeschaltet":"Für alle verfügbar";
            switch(hat)
            {
                case BeeHat:
                    return playing && !trial && !developerTest && economy!=null ?
                        economy.Blossoms+" / "+BlossomAward+" Bernsteinblüten im Revier gesammelt":
                        BlossomAward+" Bernsteinblüten in einem Revier sammeln";
                case RadioHat: return "Die versteckte Kassette im Tal bergen";
                case RaceHat: return "Silber im Zeitrennen oder in der Eilschicht holen";
                case CrownHat: return "Die Kampagne im Kerzental abschließen";
                default: return "";
            }
        }
    }
}
