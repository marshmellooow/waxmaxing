using System;
using UnityEngine;
using WaxMaxing.Domain;
using U=WaxMaxing.Domain.UpgradeId;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Offer buildGoal;
        string BuildGoalKey=>"ziel."+localSeat+"."+field.Seed.ToString("X8");
        enum ShopFilter { All, Next, Budget }
        ShopFilter shopFilter;
        readonly Offer[] benchRows=new Offer[ShopCatalog.All.Length];

        void RestoreBuildGoal()
        {
            buildGoal=null;
            commonShop=false; shopFilter=ShopFilter.All; catalogScroll=Vector2.zero;
            if(trial || developerTest || !GoldEnabled) return;
            var saved=ShopCatalog.Find((U)ShiftPrefs.GetInt(BuildGoalKey));
            if(saved!=null && saved.MinimumStage<=Stage && !economy.Has(net.LocalPlayerId,saved.Id))
                buildGoal=saved;
        }

        void SetBuildGoal(Offer plan)
        {
            buildGoal=plan;
            if(trial || developerTest) return;
            if(plan==null) ShiftPrefs.DeleteKey(BuildGoalKey);
            else ShiftPrefs.SetInt(BuildGoalKey,(int)plan.Id);
            ShiftPrefs.Save();
        }

        Offer NextPurchase()
        {
            var next=buildGoal;
            if(next==null || economy.Has(net.LocalPlayerId,next.Id)) return null;
            while(next.Prerequisite!=U.None && !economy.Has(net.LocalPlayerId,next.Prerequisite))
                next=ShopCatalog.Find(next.Prerequisite);
            return next;
        }

        void ShowPlan(U id)
        {
            skillSelected=id;
            if(Array.IndexOf(SkillPlans[skillBranch],id)>=0) return;
            for(int i=0;i<SkillPlans.Length;i++) if(Array.IndexOf(SkillPlans[i],id)>=0) {skillBranch=i;return;}
        }

        void GoalSwitch(float x,float y)
        {
            var o=ShopCatalog.Find(skillSelected);
            var active=NextPurchase();
            bool canPin=o!=null && !economy.Has(net.LocalPlayerId,skillSelected);
            if(active!=null && o!=buildGoal)
            {
                if(Button(x,y,120,42,"Zum Ziel")) ShowPlan(buildGoal.Id);
                if(canPin && Button(x+126,y,152,42,"Ziel ändern"))
                { SetBuildGoal(o); sound.Cue("die"); }
                return;
            }
            if(!canPin) return;
            if(Button(x+43,y,235,42,o==buildGoal?"Bauziel entfernen":"Als Bauziel setzen",o==buildGoal))
            { SetBuildGoal(o==buildGoal?null:o); sound.Cue("die"); }
        }

        void BuildDirections(ref string goal,ref string detail)
        {
            Offer next=NextPurchase();
            if(next==null) return;
            goal="Bauziel   ·   "+buildGoal.Name;
            string lead=next==buildGoal?"":"Zuerst "+next.Name+"   ·   ";
            string id=net.LocalPlayerId;
            long coins=next.Shared?economy.WorkshopMoney:economy.Get(id).Money;
            var state=economy.PurchaseStatus(id,next.Id);
            if(state==PurchaseState.Blueprint || state==PurchaseState.Research)
                detail=lead+PurchaseHint(economy,id,next,state)+
                    (state==PurchaseState.Research?"   ·   "+ActionHint("Orders")+" Forschung":"");
            else if(coins<next.Price*Economy.Coin)
                detail=lead+Money(coins)+" / "+next.Price.ToString("N0",WorkshopCulture)+
                    (next.Shared?" Münzen in der Werkstattkasse":" Münzen");
            else detail=lead+ActionHint("Skills")+(state==PurchaseState.Suggest?"   Dem Host vorschlagen":"   Jetzt freischalten");
        }

        static bool Reached(PurchaseState state) =>
            state==PurchaseState.Ready || state==PurchaseState.Suggest || state==PurchaseState.Funds;

        static string PurchaseHint(Economy book,string id,Offer offer,PurchaseState state)
        {
            if(state==PurchaseState.Research && offer.MinimumStage<=book.BuildStage)
                return ResearchRemainder(book.Study());
            if(state==PurchaseState.Blueprint)
                return "Noch "+book.MissingBlueprintWu(offer).ToString("N0",WorkshopCulture)+" WU abbauen";
            if(state==PurchaseState.Funds)
            {
                long balance=offer.Shared?book.WorkshopMoney:book.Get(id).Money;
                long missing=offer.Price-balance/Economy.Coin;
                return "Noch "+missing.ToString("N0",WorkshopCulture)+(missing==1?" Münze":" Münzen");
            }
            return book.LockedReason(id,offer.Id);
        }

        int CollectOffers(ShopFilter mode,bool common)
        {
            int rows=0;
            string id=net.LocalPlayerId;
            foreach(var offer in ShopCatalog.All)
            {
                if(offer.Shared!=common || offer.MinimumStage>Stage) continue;
                if(mode!=ShopFilter.All)
                {
                    if(!Reached(economy.PurchaseStatus(id,offer.Id))) continue;
                    if(mode==ShopFilter.Budget && (common?economy.WorkshopMoney:economy.Get(id).Money)<offer.Price*Economy.Coin)
                        continue;
                }
                benchRows[rows++]=offer;
            }
            return rows;
        }

        void FilterButton(float x,float y,float width,ShopFilter filter,string label)
        {
            if(Button(x,y,width,44,label,shopFilter==filter) && shopFilter!=filter)
            { shopFilter=filter; catalogScroll=Vector2.zero; }
        }

        void OfferPrint(float row,Offer offer,bool next)
        {
            var hit=new Rect(5,row+4,478,61);
            var frame=new Rect(6,row+6,53,53);
            bool hover=hit.Contains(PadPointer.Position);
            if(next || hover)
                CastFace(hit,next?new Color32(190,116,43,72):new Color32(255,215,119,24),8);
            CastFace(frame,next || hover?HotWax:LedgerBronze,8);
            CastFace(new Rect(frame.x+2,frame.y+2,49,49),LedgerInk,7);
            Print(new Rect(frame.x+3,frame.y+3,47,47),offer.Id,Color.white);
            if(PadPointer.Button(hit))
            {
                ShowPlan(offer.Id);
                OpenSkillTree(Page.Shop);
            }
        }
    }
}
