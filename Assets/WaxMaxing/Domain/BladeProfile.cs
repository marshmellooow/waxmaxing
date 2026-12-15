using System;

namespace WaxMaxing.Domain
{
    // One bit per impression in the mould, row by row from the grip towards the tip.
    public struct BladeProfile
    {
        public const int Columns=7, Rows=4;
        public readonly int Bits;

        public BladeProfile(int bits)
        {
            if(!IsValid(bits)) throw new ArgumentOutOfRangeException("bits");
            Bits=bits;
        }
        public static bool IsValid(int bits) { return (uint)bits<(1u<<(Columns*Rows)); }
        public bool IsEmpty { get { return Bits==0; } }
        public int CellCount
        {
            get
            {
                int count=0;
                for(int bits=Bits;bits!=0;bits&=bits-1) count++;
                return count;
            }
        }
        public bool Has(int x,int row)
        {
            return (uint)x<Columns && (uint)row<Rows && (Bits&(1<<(row*Columns+x)))!=0;
        }
        public BladeProfile WithCell(int x,int row,bool filled)
        {
            if((uint)x>=Columns || (uint)row>=Rows) return this;
            int bit=1<<(row*Columns+x);
            return new BladeProfile(filled?Bits|bit:Bits&~bit);
        }
    }
}
