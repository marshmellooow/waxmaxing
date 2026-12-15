using System;

namespace WaxMaxing.Domain
{
    // One networked wax turning fits into eight bytes. The twelve radii are
    // stored bottom to top. Bits 59..62 are reserved, the top bit marks a cast.
    public struct BeaconDesign
    {
        public const int Count=6, Steps=12, Palettes=8, Finishes=5, Twists=4;
        const ulong Mark=1UL<<63, Contour=(1UL<<48)-1;
        public readonly ulong Bits;
        public BeaconDesign(ulong bits) { Bits=bits; }
        public bool Made { get { return (Bits&Mark)!=0; } }
        public int Ground { get { return (int)(Bits>>48)&7; } }
        public int Trim { get { return (int)(Bits>>51)&7; } }
        public int Pattern { get { return (int)(Bits>>54)&7; } }
        public int Twist { get { return (int)(Bits>>57)&3; } }
        public bool Valid { get { return Made && (Bits&0x7800000000000000UL)==0 && Pattern<Finishes; } }
        public int Width(int index)
        {
            if((uint)index>=Steps) throw new ArgumentOutOfRangeException("index");
            return (int)(Bits>>(index*4))&15;
        }
        public BeaconDesign Turn(int index,int value)
        {
            if((uint)index>=Steps || (uint)value>=16) throw new ArgumentOutOfRangeException();
            return new BeaconDesign((Bits&~(15UL<<(index*4)))|Mark|((ulong)value<<(index*4)));
        }
        public BeaconDesign Dye(int ground,int trim,int pattern,int twist)
        {
            if((uint)ground>=Palettes || (uint)trim>=Palettes || (uint)pattern>=Finishes || (uint)twist>=Twists)
                throw new ArgumentOutOfRangeException();
            return new BeaconDesign(Mark|(Bits&Contour)|((ulong)ground<<48)|((ulong)trim<<51)|
                ((ulong)pattern<<54)|((ulong)twist<<57));
        }
    }

    public sealed partial class Economy
    {
        readonly ulong[] beacons=new ulong[BeaconDesign.Count];
        public BeaconDesign Lantern(int index) { return new BeaconDesign(beacons[index]); }
        public bool MayCast(int slot)
        {
            return BuildStage>=6 && (uint)slot<BeaconDesign.Count &&
                (slot==0?Delivered>=12*Wu || Phase>=1:Phase>=slot);
        }
        // Co-op drafts are optimistic. If someone else made a cast while
        // the workbench was open, do not overwrite their work in silence.
        public bool TurnBeacon(string id,int slot,ulong original,BeaconDesign next)
        {
            if(!IsOnline(id) || !MayCast(slot) || beacons[slot]!=original || next.Bits==original || !next.Valid) return false;
            beacons[slot]=next.Bits;
            return true;
        }
    }
}
