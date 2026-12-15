using System;

namespace WaxMaxing.Domain
{
    public sealed partial class Economy
    {
        // Called only by the standalone test bench. These operations have no network command.
        internal void FundTestPurse(bool workshop,int coins)
        {
            if(BuildStage<6 || OnlineCount!=1 || coins<=0) return;
            long balance=workshop?WorkshopMoney:Get(HostId).Money;
            long next=Math.Min(1000000000L*Coin,balance+coins*Coin);
            if(workshop) WorkshopMoney=next;
            else Get(HostId).Money=next;
        }

        internal bool IssueTestTool(UpgradeId tool)
        {
            if(BuildStage<6 || OnlineCount!=1 || (tool!=UpgradeId.Scraper && tool!=UpgradeId.Shovel &&
               tool!=UpgradeId.Lighter && tool!=UpgradeId.HotTool && tool!=UpgradeId.Flame)) return false;
            GrantTestUpgrade(tool);
            return true;
        }

        internal bool IssueTestFleet()
        {
            if(BuildStage<6 || OnlineCount!=1) return false;
            GrantTestUpgrade(UpgradeId.FinalHeat);
            GrantTestUpgrade(UpgradeId.Jet3);
            return MotorPool || Operate(HostId,MotorCommand.Make(MotorAction.Commission));
        }

        internal static Economy FinaleRehearsal(string hostId)
        {
            var book=new Economy(hostId,6);
            book.GrantTestUpgrade(UpgradeId.FinalHeat);
            book.GrantTestUpgrade(UpgradeId.Jet3);
            return book;
        }

        void GrantTestUpgrade(UpgradeId tool)
        {
            var offer=ShopCatalog.Find(tool);
            // A saved test tool must satisfy the same phase and prerequisite checks as an earned one.
            for(int phase=1;phase<=offer.RequiredPhase;phase++)
            {
                int material=SampleMaterial[phase];
                extracted[material]=Math.Max(extracted[material],(long)SampleWu[phase]*Wu);
                extracted[0]+=Math.Max(0,(long)TargetWu(phase)*Wu-TotalExtracted);
            }
            var player=Get(HostId);
            while(offer!=null)
            {
                player.Upgrades|=ShopCatalog.Flag(offer.Id);
                offer=ShopCatalog.Find(offer.Prerequisite);
            }
        }

        internal void IssueTestPastille(PocketWax kind)
        {
            if(BuildStage<6 || OnlineCount!=1 || kind<PocketWax.Glide || kind>PocketWax.Bell) return;
            WaxTin tin;
            if(!waxTins.TryGetValue(HostId,out tin)) waxTins[HostId]=tin=new WaxTin();
            tin.Held=kind;
        }
    }
}
