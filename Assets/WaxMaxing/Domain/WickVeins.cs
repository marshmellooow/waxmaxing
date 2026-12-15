using System;
using System.IO;

namespace WaxMaxing.Domain
{
    public enum WickPhase : byte { Buried, Exposed, Fork, ShortBurn, LongBurn, ShortCore, LongCore, Spent }

    public struct WickVein
    {
        public WickPhase Phase;
        public int Milliseconds, Honey;
        public bool Core { get { return Phase==WickPhase.ShortCore || Phase==WickPhase.LongCore; } }
        public bool Long { get { return Phase==WickPhase.LongCore || Phase==WickPhase.LongBurn; } }
    }

    public sealed partial class Economy
    {
        public const int WickCount=6, WickChoiceTime=25000, ShortWickTime=2600, LongWickTime=5000;
        public const int ShortWickYield=8*Wu, LongWickYield=18*Wu;
        readonly WickVein[] wicks=new WickVein[WickCount];

        public WickVein Wick(int index) { return wicks[index]; }

        public bool RevealWick(int index)
        {
            if(BuildStage<6 || (uint)index>=WickCount || wicks[index].Phase!=WickPhase.Buried) return false;
            wicks[index].Phase=WickPhase.Exposed;
            return true;
        }

        public bool LightWick(string who,int index)
        {
            if(BuildStage<6 || !IsOnline(who) || (uint)index>=WickCount || wicks[index].Phase!=WickPhase.Exposed) return false;
            wicks[index].Phase=WickPhase.Fork;
            wicks[index].Milliseconds=WickChoiceTime;
            return true;
        }

        public bool SteerWick(int index,bool longBranch)
        {
            if((uint)index>=WickCount || wicks[index].Phase!=WickPhase.Fork) return false;
            wicks[index].Phase=longBranch?WickPhase.LongBurn:WickPhase.ShortBurn;
            wicks[index].Milliseconds=longBranch?LongWickTime:ShortWickTime;
            return true;
        }

        public void AdvanceWicks(int ms)
        {
            if(ms<=0) return;
            for(int i=0;i<WickCount;i++)
            {
                if(wicks[i].Milliseconds==0) continue;
                int elapsed=ms;
                if(wicks[i].Phase==WickPhase.Fork && elapsed>=wicks[i].Milliseconds)
                {
                    elapsed-=wicks[i].Milliseconds;
                    SteerWick(i,false);
                }
                wicks[i].Milliseconds=Math.Max(0,wicks[i].Milliseconds-elapsed);
                if(wicks[i].Milliseconds!=0) continue;
                bool longBranch=wicks[i].Long;
                wicks[i].Phase=longBranch?WickPhase.LongCore:WickPhase.ShortCore;
                wicks[i].Honey=longBranch?LongWickYield:ShortWickYield;
            }
        }

        public int TakeWick(string who,int index)
        {
            if((uint)index>=WickCount || !IsOnline(who) || !wicks[index].Core) return 0;
            int amount=Math.Min(Free(who),wicks[index].Honey);
            if(amount<=0) return 0;
            CreditWax(who,1,amount);
            wicks[index].Honey-=amount;
            if(wicks[index].Honey==0) wicks[index].Phase=WickPhase.Spent;
            return amount;
        }

        public void WriteWicks(BinaryWriter writer)
        {
            foreach(var wick in wicks)
            {
                writer.Write((byte)wick.Phase);
                writer.Write((ushort)wick.Milliseconds);
                writer.Write((ushort)wick.Honey);
            }
        }

        public void ReadWicks(BinaryReader reader)
        {
            for(int i=0;i<WickCount;i++)
            {
                var wick=new WickVein { Phase=(WickPhase)reader.ReadByte(),Milliseconds=reader.ReadUInt16(),Honey=reader.ReadUInt16() };
                Require(wick.Phase<=WickPhase.Spent);
                int timer=wick.Phase==WickPhase.Fork?WickChoiceTime:wick.Phase==WickPhase.ShortBurn?ShortWickTime:
                    wick.Phase==WickPhase.LongBurn?LongWickTime:0;
                Require(timer==0?wick.Milliseconds==0:wick.Milliseconds>0 && wick.Milliseconds<=timer);
                Require(wick.Core?wick.Honey>0 && wick.Honey<=(wick.Long?LongWickYield:ShortWickYield):wick.Honey==0);
                Require(BuildStage>=6 || wick.Phase==WickPhase.Buried);
                wicks[i]=wick;
            }
        }
    }
}
