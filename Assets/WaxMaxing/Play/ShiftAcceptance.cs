using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool shiftCheck;
        float shiftCheckSeconds;
        const float CheckStep=.125f;
        int checkDeposits, checkCuts, checkBought, checkCell;
        long checkHarvest, checkDelivered;
        bool checkRestored;
        static readonly UpgradeId[] CheckPurchases={UpgradeId.Scraper,UpgradeId.Bag1,UpgradeId.Run1,
            UpgradeId.Edge1,UpgradeId.Shovel,UpgradeId.Bag2,UpgradeId.FurnaceSpeed1,UpgradeId.Lighter};
        PlayerAccount CheckAccount { get { return economy.Get(net.LocalPlayerId); } }

        IEnumerator RunShiftCheck()
        {
            var clock=System.Diagnostics.Stopwatch.StartNew();
            var test=ExerciseShift();
            while(true)
            {
                bool more;
                try { more=test.MoveNext(); }
                catch(Exception e)
                {
                    Debug.LogError("WAX_SHIFT_FAIL modeled_sec="+shiftCheckSeconds+" cell="+checkCell+
                        " feet="+rig.transform.position+" deposits="+checkDeposits+" "+e);
                    Application.Quit(7); yield break;
                }
                if(!more) break;
                yield return test.Current;
            }
            Debug.Log("WAX_SHIFT_PASS modeled_sec="+shiftCheckSeconds+" wall_sec="+clock.Elapsed.TotalSeconds.ToString("F2")+
                " successful_cuts="+checkCuts+" harvested_milliWU="+checkHarvest+" deposited_milliWU="+checkDelivered+
                " loads="+checkDeposits+" purchases="+checkBought+" found="+economy.Found(1)+" resumed_boost="+checkRestored+
                " remaining_cargo="+CheckAccount.Inventory+" furnace_milliWU="+economy.Queued);
            Application.Quit(0);
        }
        static void VerifyShift(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); }
        void CheckTimeStep()
        {
            shiftCheckSeconds+=CheckStep;
            TickWorkshop(125);
        }
        void WalkCheck(float x,float z)
        {
            var body=rig.GetComponent<CharacterController>();
            surface.Flush();
            Physics.SyncTransforms();
            for(int i=0;i<140;i++)
            {
                var feet=rig.transform.position;
                var offset=new Vector3(x-feet.x,0,z-feet.z);
                if(offset.sqrMagnitude<.012f) return;
                body.Move(Vector3.ClampMagnitude(offset,CheckAccount.Speed*CheckStep)+Vector3.down*.15f);
                CheckTimeStep();
            }
            throw new InvalidOperationException("Walkway obstructed on route to "+x+", "+z);
        }
        void CheckSouthDeck()
        {
            var feet=rig.transform.position;
            if(feet.z>8.1f) WalkCheck(-.65f,8.55f);
            if(rig.transform.position.z>0) WalkCheck(-.65f,-.75f);
            else WalkCheck(rig.transform.position.x,-.75f);
        }
        void WalkToCheckBay(int side,float along)
        {
            var feet=rig.transform.position;
            if(side==0)
            {
                if(feet.z>0) CheckSouthDeck();
                WalkCheck(along,-.35f);
            }
            else if(side==1)
            {
                if(feet.z<0 || feet.z>8.1f) WalkCheck(-.65f,feet.z);
                WalkCheck(-.65f,along);
            }
            else
            {
                if(feet.z<8.1f)
                {
                    if(feet.z<0) WalkCheck(-.65f,feet.z);
                    WalkCheck(-.65f,8.55f);
                }
                WalkCheck(along,8.55f);
            }
        }
        bool CheckStroke(Vector3 point)
        {
            var before=CheckAccount.Inventory;
            rig.Eye.transform.LookAt(point);
            rig.Stroke();
            Send(Act.Cut,selected);
            var gain=CheckAccount.Inventory-before;
            VerifyShift(gain>=0 && CheckAccount.Inventory<=CheckAccount.Capacity,"Invalid cut credit.");
            if(gain>0) { checkHarvest+=gain; checkCuts++; }
            CheckTimeStep();
            return gain>0;
        }
        void CheckReload()
        {
            var before=Capture(); int boost=economy.BoostRemainingMs;
            VerifyShift(boost>0 && economy.Queued>0 && economy.Found(1),"Expected active batch, boost and opened chest.");
            VerifyShift(Save(),"Save failed.");
            EndSession();
            StartOwner(); surface.Flush(); Physics.SyncTransforms();
            VerifyShift(playing && Capture().SequenceEqual(before) && economy.BoostRemainingMs==boost,
                "Saved wax, accounts, chest, pending batch or boost changed on resume.");
            Debug.Log("WAX_SHIFT_RESUME modeled_sec="+shiftCheckSeconds+" boost_ms="+boost+" pending_milliWU="+economy.Queued);
            checkRestored=true;
        }
        void CheckDelivery()
        {
            CheckSouthDeck();
            WalkCheck(Workshop.Furnace.x,-3.95f);
            VerifyShift(Near(rig.transform.position,Workshop.Furnace),"Test outside furnace reach.");
            int oldCargo=CheckAccount.Inventory;
            Send(Act.Deposit);
            int accepted=oldCargo-CheckAccount.Inventory;
            VerifyShift(accepted>=0,"Deposit increased cargo.");
            if(accepted>0) { checkDelivered+=accepted; checkDeposits++; }
            if(!checkRestored && economy.Found(1) && economy.BoostCharges>0 && economy.Queued>0)
            { Send(Act.Boost); CheckReload(); }
            if(checkBought<CheckPurchases.Length && economy.LockedReason(net.LocalPlayerId,CheckPurchases[checkBought]).Length==0)
            {
                WalkCheck(Workshop.Terminal.x,-3.95f);
                VerifyShift(Near(rig.transform.position,Workshop.Terminal),"Test outside workbench reach.");
                SetPage(Page.Shop);
                while(checkBought<CheckPurchases.Length)
                {
                    var id=CheckPurchases[checkBought];
                    if(economy.LockedReason(net.LocalPlayerId,id).Length!=0) break;
                    Send(Act.Buy,(int)id);
                    VerifyShift(economy.Has(net.LocalPlayerId,id),"Purchase failed: "+id);
                    checkBought++;
                    Debug.Log("WAX_SHIFT_BUY id="+id+" modeled_sec="+shiftCheckSeconds);
                }
                SetPage(Page.Game);
            }
            WalkCheck(rig.transform.position.x,-.75f);
            if(CheckAccount.ToolTier>0 && FindVisible() && !economy.Found(1))
            {
                WalkCheck(Workshop.FindPosition.x,-.28f);
                VerifyShift(Near(rig.transform.position,Workshop.FindPosition),"Test outside chest reach.");
                Send(Act.Find);
                VerifyShift(economy.Found(1) && economy.BoostCharges==1,"Chest did not grant its reward.");
                var balance=CheckAccount.Money;
                Send(Act.Find);
                VerifyShift(economy.BoostCharges==1 && CheckAccount.Money==balance,"Chest granted a second reward.");
                Debug.Log("WAX_SHIFT_FIND modeled_sec="+shiftCheckSeconds);
            }
        }
        IEnumerator ExerciseShift()
        {
            VerifyShift(Stage==3,"Requires the M3 player.");
            StartOwner();
            VerifyShift(playing && CheckAccount.Money==0 && CheckAccount.Inventory==0 && CheckAccount.ToolTier==0,"Fresh solo profile required.");
            yield return null;
            WalkToCheckBay(0,Workshop.FindPosition.x);
            for(int i=0;i<60 && !FindVisible();i++) CheckStroke(Workshop.FindPosition);
            VerifyShift(FindVisible(),"Starter blade did not expose the guaranteed find.");
            float nextLog=180;
            // Each bay is worked from a fixed walkway, leaving a navigable path for every delivery.
            // 48 southern, 32 western and 48 northern positions per row of cells.
            while(shiftCheckSeconds<18*60)
            {
                if(CheckAccount.Inventory>=CheckAccount.Capacity-250) CheckDelivery();
                if(shiftCheckSeconds>=nextLog)
                {
                    Debug.Log("WAX_SHIFT_PROGRESS modeled_sec="+shiftCheckSeconds+" loads="+checkDeposits+
                        " purchases="+checkBought+" mined_milliWU="+checkHarvest);
                    nextLog+=180;
                }
                int ring=checkCell/128%8, spot=checkCell%128;
                int side=spot<48?0:spot<80?1:2;
                int index=side==0?spot:side==1?spot-48:spot-80;
                if(side==0 || side==2) index=47-index;
                float along=(index+.5f)*.25f, inward=(ring+.5f)*.25f;
                WalkToCheckBay(side,along);
                var target=side==0?new Vector3(along,-.04f,inward):
                    side==1?new Vector3(inward,-.04f,along):new Vector3(along,-.04f,8-inward);
                Equip(Math.Min(CheckAccount.ToolTier,2));
                for(int i=0;i<24 && CheckAccount.Inventory<CheckAccount.Capacity-250;i++)
                    if(!CheckStroke(target)) break;
                checkCell++;
                if(checkCell%3==0) yield return null;
            }
            VerifyShift(checkCuts>300 && checkDeposits>=8 && checkBought>=5 && economy.Found(1) && checkRestored,
                "Incomplete early progression. Purchases="+checkBought+", loads="+checkDeposits);
            VerifyShift(checkHarvest-checkDelivered==CheckAccount.Inventory,"Harvest and delivered wax do not reconcile.");
        }
    }
}
