using System;
using System.Collections.Generic;

namespace WaxMaxing.Domain
{
    // One explicit, revocable order per profile and quarry. Pinning a goal or
    // accepting a catalogue suggestion never authorizes spending.
    public sealed partial class Economy
    {
        readonly SortedDictionary<string,UpgradeId> purchasePlans=
            new SortedDictionary<string,UpgradeId>(StringComparer.Ordinal);
        public UpgradeId PurchasePlan(string id)
        {
            UpgradeId goal;
            return purchasePlans.TryGetValue(id,out goal) && !Has(id,goal)?goal:UpgradeId.None;
        }
        public List<Offer> PlanSteps(string id,UpgradeId goal)
        {
            var steps=new List<Offer>();
            if(!MotorPool || Phase<3 || !accounts.ContainsKey(id)) return steps;
            Offer item=ShopCatalog.Find(goal);
            while(item!=null && !Has(id,item.Id))
            {
                if(item.MinimumStage>BuildStage || (item.Shared && id!=HostId))
                { steps.Clear(); return steps; }
                steps.Add(item);
                item=ShopCatalog.Find(item.Prerequisite);
            }
            steps.Reverse();
            return steps;
        }
        bool SetPurchasePlan(string id,UpgradeId goal)
        {
            if(goal==UpgradeId.None) { purchasePlans.Remove(id); return true; }
            if(PlanSteps(id,goal).Count==0) return false;
            purchasePlans[id]=goal;
            return true;
        }

        // A disconnected profile keeps its plan but spends nothing until rejoining.
        // Buy() is the same transaction used by the workbench, including research,
        // ownership, shared treasury permissions and the current prerequisite.
        internal void AdvancePurchases(Action<string,UpgradeId> bought)
        {
            if(purchasePlans.Count==0) return;
            foreach(string id in online)
            {
                UpgradeId goal;
                if(!purchasePlans.TryGetValue(id,out goal)) continue;
                var steps=PlanSteps(id,goal);
                if(steps.Count==0) { purchasePlans.Remove(id); continue; }
                var item=steps[0];
                if(!Buy(id,item.Id)) continue;
                if(item.Id==goal) purchasePlans.Remove(id);
                if(bought!=null) bought(id,item.Id);
            }
        }
    }
}
