using System;
using System.Collections.Generic;
using System.IO;

namespace WaxMaxing.Domain
{
    public enum PocketWax : byte { Empty, Glide, Split, Bell }

    public sealed partial class Economy
    {
        public const int PocketSites=9;
        readonly int[] pocketTurns=new int[PocketSites];
        readonly SortedDictionary<string,WaxTin> waxTins=new SortedDictionary<string,WaxTin>(StringComparer.Ordinal);
        sealed class WaxTin { public PocketWax Held,Active; public int Left; }
        int beaconSecond,findCarry;
        public bool PirateTape {get;private set;}
        public bool PirateSignalAt(int quarrySeed)
        {
            // One transmission per four minutes of worked time. The quarry and broadcast number
            // determine both its start and its length, so loading keeps the same frequency window.
            uint noise=unchecked((uint)quarrySeed+((uint)(beaconSecond/240)+1)*2654435761u);
            noise=unchecked((noise^(noise>>16))*2246822519u);
            noise^=noise>>13;
            int start=18+(int)(noise%96),duration=82+(int)((noise>>12)%30);
            int second=beaconSecond%240;
            return !PirateTape && second>=start && second<start+duration;
        }
        public int FindTurn(int slot){return pocketTurns[slot];}
        public static PocketWax WaxAt(int slot,int turn){return (PocketWax)(1+(slot+turn)%3);}
        public PocketWax Pocket(string id){WaxTin tin;return waxTins.TryGetValue(id,out tin)?tin.Held:PocketWax.Empty;}
        public PocketWax FindEffect(string id){WaxTin tin;return waxTins.TryGetValue(id,out tin)?tin.Active:PocketWax.Empty;}
        public int FindRemaining(string id)
        {
            WaxTin tin;
            if(!waxTins.TryGetValue(id,out tin)) return 0;
            return tin.Active==PocketWax.Glide?(tin.Left+999)/1000:tin.Left;
        }

        public bool PickPastille(string id,int slot,int turn)
        {
            if(!IsOnline(id) || (uint)slot>=PocketSites || turn!=pocketTurns[slot] || turn>=1000000 || Pocket(id)!=PocketWax.Empty) return false;
            WaxTin tin;
            if(!waxTins.TryGetValue(id,out tin)) waxTins[id]=tin=new WaxTin();
            tin.Held=WaxAt(slot,turn);
            pocketTurns[slot]++;
            return true;
        }

        public bool UsePastille(string id)
        {
            WaxTin tin;
            if(!IsOnline(id) || !waxTins.TryGetValue(id,out tin) || tin.Held==PocketWax.Empty || tin.Active!=PocketWax.Empty) return false;
            tin.Active=tin.Held; tin.Held=PocketWax.Empty; tin.Left=tin.Active==PocketWax.Glide?30000:3;
            return true;
        }
        public bool SpendFindStrike(string id,PocketWax kind)
        {
            WaxTin tin;
            if((kind!=PocketWax.Bell && kind!=PocketWax.Split) || !IsOnline(id) ||
               !waxTins.TryGetValue(id,out tin) || tin.Active!=kind) return false;
            if(--tin.Left==0) tin.Active=PocketWax.Empty;
            return true;
        }
        public bool RecoverPirateTape(string id)
        {
            if(!IsOnline(id) || PirateTape) return false;
            PirateTape=true;return true;
        }
        public void StepFinds(int milliseconds)
        {
            if(milliseconds<=0) return;
            long ms=(long)milliseconds+findCarry;
            int seconds=(int)(ms/1000);findCarry=(int)(ms%1000);
            if(!PirateTape) beaconSecond=(beaconSecond+seconds)%604800;
            foreach(var id in online)
            {
                WaxTin tin;
                if(!waxTins.TryGetValue(id,out tin) || tin.Active!=PocketWax.Glide) continue;
                tin.Left=Math.Max(0,tin.Left-milliseconds);
                if(tin.Left==0) tin.Active=PocketWax.Empty;
            }
        }

        internal void WriteFinds(BinaryWriter w)
        {
            foreach(int turn in pocketTurns) w.Write(turn);
            w.Write(PirateTape);w.Write(beaconSecond);
            w.Write(waxTins.Count);
            foreach(var item in waxTins)
            {
                WriteId(w,item.Key);w.Write((byte)item.Value.Held);w.Write((byte)item.Value.Active);w.Write((ushort)item.Value.Left);
            }
        }
        internal void ReadFinds(BinaryReader r)
        {
            for(int i=0;i<pocketTurns.Length;i++) pocketTurns[i]=ReadRange(r,0,1000000);
            PirateTape=ReadRangeByte(r);beaconSecond=ReadRange(r,0,604799);
            int count=ReadRange(r,0,accounts.Count);
            for(int i=0;i<count;i++)
            {
                string id=ReadId(r);
                var tin=new WaxTin {Held=(PocketWax)r.ReadByte(),Active=(PocketWax)r.ReadByte(),Left=r.ReadUInt16()};
                Require(accounts.ContainsKey(id) && !waxTins.ContainsKey(id) && tin.Held<=PocketWax.Bell && tin.Active<=PocketWax.Bell &&
                    (tin.Active==PocketWax.Empty?tin.Left==0:tin.Left>0 && tin.Left<=(tin.Active==PocketWax.Glide?30000:3)));
                waxTins.Add(id,tin);
            }
        }
    }
}
