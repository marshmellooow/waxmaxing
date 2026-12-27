using System;

namespace WaxMaxing.Domain
{
    public sealed partial class PadState
    {
        internal readonly int[] Cargo=new int[Economy.MaterialCount];
        public bool Placed { get; internal set; }
        public int Xcm { get; internal set; }
        public int Ycm { get; internal set; }
        public int Zcm { get; internal set; }
        public int Face { get; internal set; }
        public int Stored { get { return Cargo[0]+Cargo[1]+Cargo[2]+Cargo[3]; } }
    }

    public sealed partial class Economy
    {
        readonly long[] extracted=new long[MaterialCount];
        // Fixed prototype targets in WU. Research counts real removed wax, including filled pads.
        static readonly int[] TotalWu={0,900,7000,19000,42000,77000};
        bool preservedMidgame;
        static readonly int[] SampleMaterial={0,0,1,2,2,2};
        static readonly int[] SampleWu={0,0,380,950,3500,8500};
        readonly PadState[] pads={new PadState(),new PadState(),new PadState(),new PadState()};
        public PadState[] Pads { get { return pads; } }
        public int BuildStage { get; private set; }
        public bool Completed { get; private set; }
        public long Extracted(int material) { return extracted[material]; }
        public void AdvanceBuild(int stage)
        {
            if(stage<0 || stage>6) throw new ArgumentOutOfRangeException("stage");
            if(BuildStage==4 && stage>4 && Phase>=2) preservedMidgame=true;
            BuildStage=Math.Max(BuildStage,stage);
        }
        public long TotalExtracted { get { return extracted[0]+extracted[1]+extracted[2]+extracted[3]; } }
        public int PhaseLimit { get { return BuildStage>=5 ? 5 : BuildStage>=4 ? 2 : 0; } }
        public int Phase
        {
            get
            {
                int phase=0;
                for(int next=1;next<=PhaseLimit;next++)
                {
                    if(TotalExtracted<(long)TargetWu(next)*Wu || extracted[SampleMaterial[next]]<(long)SampleWu[next]*Wu) break;
                    phase=next;
                }
                return phase;
            }
        }
        int TargetWu(int next) { return next==2 && (BuildStage==4 || preservedMidgame) ? 4700 : TotalWu[next]; }
        // A blueprint can open one phase before the full chapter reward.
        // Use the same earliest phase for unlocks and for the hint shown to new crews.
        public int PlanPhase(Offer offer)
        {
            return BuildStage>=6 && offer.BlueprintWu>0 ? offer.RequiredPhase-1 : offer.RequiredPhase;
        }

        // Round the remaining amount up. Even one milli-WU short must
        // never show "0 WU" while the blueprint is still locked.
        public long MissingBlueprintWu(Offer offer)
        {
            return Math.Max(0L,offer.BlueprintWu-TotalExtracted/Wu);
        }

        // Smaller plans can ship during a chapter. The chapter reward itself
        // still needs its samples. Old saves keep every completed chapter.
        PurchaseState ResearchStatus(Offer offer)
        {
            int current=Phase;
            if(current>=offer.RequiredPhase) return PurchaseState.Ready;
            if(current<PlanPhase(offer)) return PurchaseState.Research;
            return MissingBlueprintWu(offer)>0 ? PurchaseState.Blueprint : PurchaseState.Ready;
        }

        public bool Researched(Offer offer)
        {
            return offer!=null && ResearchStatus(offer)==PurchaseState.Ready;
        }

        public Offer UpcomingPlan()
        {
            if(BuildStage<6) return null;
            int next=Phase+1;
            long total=TotalExtracted/Wu;
            Offer first=null;
            foreach(var item in ShopCatalog.All)
                if(item.RequiredPhase==next && item.BlueprintWu>total &&
                   (first==null || item.BlueprintWu<first.BlueprintWu)) first=item;
            return first;
        }

        public struct ResearchPlan
        {
            public int Stage,Goal,Sample,Required;
            public long Gathered,Tested;
            public bool Done;
            // Samples are part of the total. Display the two balances separately,
            // rounding even a single missing milli-WU up to one visible WU.
            public long MissingWu { get { return Math.Max(0L,Goal-Gathered/Wu); } }
            public long MissingSampleWu { get { return Math.Max(0L,Required-Tested/Wu); } }
        }
        // The log and the unlock rules read the same objectives, including
        // the lower second target retained by already upgraded classic saves.
        public ResearchPlan Study()
        {
            int current=Phase;
            return StudyAt(Math.Min(current+1,PhaseLimit),current);
        }
        public ResearchPlan Study(int stage)
        {
            if(stage<1 || stage>PhaseLimit) throw new ArgumentOutOfRangeException("stage");
            return StudyAt(stage,Phase);
        }
        ResearchPlan StudyAt(int next,int current)
        {
            return new ResearchPlan {
                Stage=next, Goal=TargetWu(next), Gathered=TotalExtracted,
                Sample=SampleMaterial[next], Required=SampleWu[next],
                Tested=extracted[SampleMaterial[next]], Done=current>=next
            };
        }
        // Departed profiles still count. Loading their upgrades rebuilds the count.
        int finalHeatOwners;
        internal void OnUpgradesChanged(ulong before,ulong after)
        {
            ulong heat=ShopCatalog.Flag(UpgradeId.FinalHeat);
            if((before & heat)==(after & heat)) return;
            finalHeatOwners+=(after & heat)!=0 ? 1 : -1;
        }
        public bool FinaleUnlocked { get { return Completed || finalHeatOwners>0; } }
        public int OnlineCount { get { return online.Count; } }
        public string ResearchHint
        {
            get
            {
                var plan=Study();
                if(plan.Done) return "Verfügbare Forschung abgeschlossen";
                string total=String.Format("Stufe {0} · {1}/{2} WU abgebaut",plan.Stage,Math.Min(plan.Goal,plan.Gathered/Wu),plan.Goal);
                if(plan.Required==0) return total;
                return total+String.Format(" · davon {0}/{1} WU {2}",Math.Min(plan.Required,plan.Tested/Wu),
                    plan.Required,plan.Sample==1?"Honigwachs":"Salbeiwachs");
            }
        }
        // Geometry and connected players' readiness are checked by the host's launch command.
        public bool CompleteFinale()
        {
            if(Completed || Phase<5 || !FinaleUnlocked) return false;
            Completed=true;
            if(Plan.Active && Plan.WithSalvage) ClosePlan(PlanStatus.Reached);
            return true;
        }
        public int PadLimit { get { return Has(HostId,UpgradeId.Pad4)?4:Has(HostId,UpgradeId.Pad2)?2:Has(HostId,UpgradeId.Pad1)?1:0; } }
        public int PadCapacity { get { return (PadLimit==4?110:PadLimit==2?70:40)*Wu; } }
        public int PadRate { get { return PadLimit==4?2200:PadLimit==2?1400:800; } }
        public int PadHardness { get { return PadLimit==4?2:Phase>=2?1:0; } }
        internal bool ValidMount(int x,int y,int z,int face)
        {
            // Mounts sit 26 cm outside the volume. A dune field spans z=0..60 and y=-16..4.
            return x>=-100 && x<=10100 && z>=-100 && z<=(BuildStage>=6?6100:5100) &&
                y>=(BuildStage>=6?-1700:-1300) && y<=(BuildStage>=6?500:100) && face>=0 && face<6;
        }
        public bool PlacePad(string id,int slot,int xcm,int ycm,int zcm,int face)
        {
            if(!IsOnline(id) || slot<0 || slot>=PadLimit || !ValidMount(xcm,ycm,zcm,face) || pads[slot].Stored!=0) return false;
            var pad=pads[slot];
            pad.Route(null,0);
            pad.Placed=true; pad.Xcm=xcm; pad.Ycm=ycm; pad.Zcm=zcm; pad.Face=face;
            return true;
        }
        public int PadRoom(int slot)
        {
            return slot>=0 && slot<PadLimit && pads[slot].Placed ? PadCapacity-pads[slot].Stored : 0;
        }
        public bool PackPad(string id,int slot)
        {
            if(!IsOnline(id) || slot<0 || slot>=PadLimit || !pads[slot].Placed || pads[slot].Stored!=0) return false;
            pads[slot].Route(null,0);
            pads[slot].Placed=false;
            return true;
        }
        public bool RecoverPad(string id,int slot)
        {
            if(!IsOnline(id) || slot<0 || slot>=PadLimit || !pads[slot].Placed || pads[slot].Stored>Free(id)) return false;
            // A press can refill between two button presses. Taking it down transfers
            // the entire remaining load in the same authoritative operation.
            CollectPad(id,slot);
            return PackPad(id,slot);
        }
        public void CreditPad(int slot,int material,int milliWu)
        {
            if(slot<0 || slot>=PadLimit || !pads[slot].Placed || material<0 || material>=MaterialCount ||
                milliWu<0 || milliWu>PadRoom(slot)) throw new ArgumentOutOfRangeException("milliWu");
            pads[slot].Cargo[material]+=milliWu;
            extracted[material]+=milliWu;
        }
        public int CollectPad(string id,int slot)
        {
            if(!IsOnline(id) || slot<0 || slot>=PadLimit || !pads[slot].Placed) return 0;
            int room=Free(id), moved=0;
            var pad=pads[slot];
            for(int material=0;material<MaterialCount;material++)
            {
                int take=Math.Min(pad.Cargo[material],room-moved);
                accounts[id].Cargo[material]+=take;
                pad.Cargo[material]-=take; moved+=take;
            }
            return moved;
        }
    }
}
