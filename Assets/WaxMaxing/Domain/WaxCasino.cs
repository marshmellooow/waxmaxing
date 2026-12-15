using System;
using System.Collections.Generic;
using System.IO;

namespace WaxMaxing.Domain
{
    public struct CasinoReceipt
    {
        public int Roll, Stake, Multiplier;
    }

    public sealed partial class Economy
    {
        readonly SortedDictionary<string,long[]> casinoVaults=new SortedDictionary<string,long[]>(StringComparer.Ordinal);
        readonly CasinoReceipt[] casinoReceipts=new CasinoReceipt[2];
        static readonly int[] wheelPayouts={0,1,0,2,0,1,0,4};
        const long CasinoVaultLimit=1000000000000L;

        public CasinoReceipt CasinoLast(int machine) { return casinoReceipts[machine]; }
        public long CasinoVault(string id)
        {
            long[] v;
            if(!casinoVaults.TryGetValue(id,out v)) return 0;
            return v[0]+v[1]+v[2]+v[3];
        }
        public static int CasinoStake(int inventory,int choice)
        {
            if(inventory<=0 || choice<0 || choice>2) return 0;
            return Math.Max(1,inventory/(4>>choice));
        }
        public static int CasinoMultiplier(int machine,int roll)
        {
            if(machine==1) return roll>=0 && roll<8?wheelPayouts[roll]:-1;
            if(machine!=0 || roll<0 || roll>=64) return -1;
            int a=roll&3,b=(roll>>2)&3,c=(roll>>4)&3;
            if(a==b && b==c) return 7;
            return a==b || a==c || b==c?1:0;
        }

        public bool CasinoWager(string id,int machine,int choice,int roll)
        {
            int multiple=CasinoMultiplier(machine,roll);
            if(BuildStage<6 || !IsOnline(id) || multiple<0) return false;
            var account=accounts[id];
            int inventory=account.Inventory,stake=CasinoStake(inventory,choice);
            if(stake==0) return false;
            long[] vault;
            casinoVaults.TryGetValue(id,out vault);
            if(vault!=null && CasinoVault(id)>CasinoVaultLimit-7L*stake) return false;

            // Apportion the exact wager across the original materials, including sub-WU remainders.
            int cumulative=0,removed=0;
            int[] parts=new int[MaterialCount];
            for(int m=0;m<parts.Length;m++)
            {
                cumulative+=account.Cargo[m];
                int target=(int)((long)cumulative*stake/inventory);
                parts[m]=target-removed;
                account.Cargo[m]-=parts[m]; removed=target;
            }
            int room=account.Capacity-account.Inventory;
            for(int m=0;m<parts.Length;m++)
            {
                int won=parts[m]*multiple,bag=Math.Min(won,room);
                account.Cargo[m]+=bag; room-=bag;
                if(won==bag) continue;
                if(vault==null) {vault=new long[MaterialCount];casinoVaults.Add(id,vault);}
                vault[m]+=won-bag;
            }
            casinoReceipts[machine]=new CasinoReceipt {Roll=roll,Stake=stake,Multiplier=multiple};
            return true;
        }
        public int WithdrawCasino(string id)
        {
            long[] vault;
            if(BuildStage<6 || !IsOnline(id) || !casinoVaults.TryGetValue(id,out vault)) return 0;
            int room=Free(id),moved=0;
            for(int m=0;m<vault.Length;m++)
            {
                int n=(int)Math.Min(vault[m],room);
                accounts[id].Cargo[m]+=n; room-=n; moved+=n; vault[m]-=n;
            }
            if(CasinoVault(id)==0) casinoVaults.Remove(id);
            return moved;
        }
        internal void WriteCasino(BinaryWriter writer)
        {
            foreach(var receipt in casinoReceipts) {writer.Write((byte)receipt.Roll);writer.Write(receipt.Stake);}
            writer.Write(casinoVaults.Count);
            foreach(var entry in casinoVaults)
            {
                WriteId(writer,entry.Key);
                foreach(long amount in entry.Value) writer.Write(amount);
            }
        }
        internal void ReadCasino(BinaryReader reader)
        {
            for(int i=0;i<casinoReceipts.Length;i++)
            {
                int roll=reader.ReadByte(),stake=ReadRange(reader,0,MaxCargo);
                int multiplier=CasinoMultiplier(i,roll);
                Require(multiplier>=0 && (stake!=0 || roll==0));
                casinoReceipts[i]=new CasinoReceipt {Roll=roll,Stake=stake,Multiplier=stake==0?0:multiplier};
            }
            int count=ReadRange(reader,0,accounts.Count);
            for(int i=0;i<count;i++)
            {
                var id=ReadId(reader);
                Require(accounts.ContainsKey(id) && !casinoVaults.ContainsKey(id));
                var v=new long[MaterialCount];
                for(int m=0;m<v.Length;m++) {v[m]=reader.ReadInt64();Require(v[m]>=0 && v[m]<=CasinoVaultLimit);}
                casinoVaults.Add(id,v);
                Require(CasinoVault(id)>0 && CasinoVault(id)<=CasinoVaultLimit);
            }
        }
    }
}
