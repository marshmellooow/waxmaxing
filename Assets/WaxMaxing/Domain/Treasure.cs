using System;
using System.Collections.Generic;

namespace WaxMaxing.Domain
{
    public sealed partial class Economy
    {
        public const int FirstTreasure=101, TreasureCount=16;
        public const int Slag=0, LooseChange=-1, HeatCell=-2, FullPurse=-3;
        public const int SmallTreasureCoins=6, LargeTreasureCoins=64;
        readonly Dictionary<int,int> treasureResults=new Dictionary<int,int>();

        public static bool IsTreasureId(int id) { return id>=FirstTreasure && id<FirstTreasure+TreasureCount; }
        public bool TryTreasureResult(int id,out int result) { return treasureResults.TryGetValue(id,out result); }

        // Only the host supplies the world seed and proves the physical chest is in reach.
        public bool SpinTreasure(string who,int id,int seed)
        {
            if(BuildStage<6 || !IsTreasureId(id) || !online.Contains(who) || Found(id) || finds.Count>=MaxFinds) return false;
            uint mix=unchecked((uint)seed*0x9E3779B9u);
            mix^=mix>>16;
            // An odd stride permutes all sixteen lockers. Every map contains several upgrade rolls.
            int draw=((int)(mix&15)+(id-FirstTreasure)*((int)(mix>>8&15)|1))&15;
            int result=draw<2?Slag:draw<6?LooseChange:draw<9?HeatCell:FullPurse;
            var player=Get(who);
            if(draw>=12)
            {
                int choices=0;
                var random=new Random(unchecked(seed*397^id*7919));
                int phase=Phase;
                foreach(var offer in ShopCatalog.All)
                {
                    if(offer.Expert || offer.Shared || offer.RequiredPhase>phase || offer.MinimumStage>BuildStage || player.Owns(offer.Id) ||
                       offer.Prerequisite!=UpgradeId.None && !Has(who,offer.Prerequisite)) continue;
                    if(random.Next(++choices)==0) result=(int)offer.Id;
                }
            }
            if(result==HeatCell && BoostCharges>=3) result=FullPurse;
            if(result>0) player.Upgrades|=ShopCatalog.Flag((UpgradeId)result);
            else if(result==HeatCell) BoostCharges++;
            else if(result==LooseChange || result==FullPurse)
                player.Money+=(result==FullPurse?LargeTreasureCoins:SmallTreasureCoins)*Coin;
            treasureResults.Add(id,result);
            finds.Add(id,FindKind.Treasure);
            return true;
        }
    }
}
