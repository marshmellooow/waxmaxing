using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool campaignCheck;
        int campaignCuts,campaignAttempts,campaignTrips,campaignBuys,finalZone,finalRow;
        long campaignWax,campaignDeposits,campaignPadWax;
        int[,] campaignFront,finalFront;
        int campaignProfile,campaignAirMail,campaignCurls,campaignRolls;
        int campaignPlates,campaignBreakWeight,campaignLargePlates;
        float campaignTransit,campaignWalkMetres;
        readonly int[] padMoves=new int[4];
        FinaleSurvey campaignSurvey;
        static readonly int[] ZoneY={16,16,48}, ZoneZ={100,100,76}, ZoneEndX={24,56,56};

        IEnumerator RunCampaignCheck()
        {
            yield return null;
            var run=CampaignShift();
            for(;;)
            {
                bool more;
                try { more=run.MoveNext(); }
                catch(Exception ex)
                {
                    Debug.LogError("WAX_CAMPAIGN_FAIL seconds="+shiftCheckSeconds+" zone="+finalZone+
                        " progress="+(economy==null?"":economy.ResearchHint)+" "+ex);
                    Application.Quit(11); yield break;
                }
                if(!more) break;
                yield return run.Current;
            }
            Application.Quit(0);
        }
        void CampaignTime(float seconds)
        {
            shiftCheckSeconds+=seconds;
            if(campaignProfile==2) CurlFrame(seconds);
            TickWorkshop(Mathf.RoundToInt(seconds*1000));
        }
        void CampaignAt(Vector3 eye,Vector3 target)
        {
            rig.transform.position=eye-Vector3.up*1.52f;
            rig.Eye.transform.rotation=Quaternion.LookRotation(target-eye);
        }
        void CampaignWalk(float x,float z)
        {
            var body=rig.GetComponent<CharacterController>();
            for(int step=0;step<400;step++)
            {
                var prior=rig.transform.position;
                var to=new Vector3(x-prior.x,0,z-prior.z);
                if(to.sqrMagnitude<.0144f) return;
                body.Move(Vector3.ClampMagnitude(to,CheckAccount.Speed*.125f)+Vector3.down*.34f);
                campaignWalkMetres+=Vector3.Distance(prior,rig.transform.position);
                campaignTransit+=.125f; CampaignTime(.125f);
            }
            throw new InvalidOperationException("Transportweg blockiert "+rig.transform.position+" -> "+x+"/"+z);
        }
        void CampaignPads()
        {
            if(economy.FinaleUnlocked) return;
            for(int slot=0;slot<economy.PadLimit && economy.Free(net.LocalPlayerId)>0;slot++)
            {
                var pad=economy.Pads[slot];
                if(pad.Placed)
                {
                    var mount=PadWorld(pad);
                    CampaignWalk(mount.x,-.43f);
                    rig.Eye.transform.LookAt(mount);
                    int before=CheckAccount.Inventory, stored=pad.Stored;
                    if(stored>0) Send(Act.CollectPad,slot);
                    campaignPadWax+=CheckAccount.Inventory-before;
                    if(stored>economy.PadCapacity/4 || pad.Stored>0) continue;
                    Send(Act.PackPad,slot);
                    if(!pad.Placed) padMoves[slot]++;
                }
                float x=6.125f+slot*1.5f+(padMoves[slot]%10)*1.25f;
                CampaignWalk(x,-.43f);
                rig.Eye.transform.LookAt(new Vector3(x,-.01f,.625f));
                Send(Act.PlacePad,slot);
            }
        }
        void CampaignShop()
        {
            // Tool samples use the exposed faces; transport traverses the actual ramp, deck and station colliders.
            float rampZ=Mathf.Clamp(rig.transform.position.z,.5f,29.5f);
            if(!Physics.Raycast(new Vector3(-1.35f,2,rampZ),Vector3.down,out var floor,18,FixedWorld))
                throw new InvalidOperationException("Keine Rampenoberfläche am Arbeitsabschnitt.");
            var body=rig.GetComponent<CharacterController>();
            rig.transform.position=floor.point+Vector3.up*.07f; body.enabled=true;
            CampaignWalk(-1.35f,-.88f); CampaignWalk(Workshop.Furnace.x,-3.83f);
            int prior=CheckAccount.Inventory;
            Send(Act.Deposit); campaignDeposits+=prior-CheckAccount.Inventory; campaignTrips++;
            bool visiting=false;
            foreach(var offer in ShopCatalog.All)
            {
                // The ordinary story must remain completable without the optional master branch.
                if(offer.Expert || economy.LockedReason(net.LocalPlayerId,offer.Id)!="") continue;
                if(!visiting) { CampaignWalk(Workshop.Terminal.x,-3.83f); visiting=true; }
                Send(Act.Buy,(int)offer.Id);
                if(economy.Has(net.LocalPlayerId,offer.Id))
                {
                    campaignBuys++;
                    Debug.Log("WAX_CAMPAIGN_BUY id="+offer.Id+" seconds="+shiftCheckSeconds.ToString("F2"));
                }
            }
            if(economy.BoostCharges>0 && economy.Queued>0) Send(Act.Boost);
            if(campaignTrips%3==0 || campaignBuys<18) CampaignPads();
            CampaignWalk(-1.35f,-.88f); CampaignWalk(-1.35f,rampZ);
            body.enabled=false;
        }
        // A second route tests the full campaign with the charged tool and
        // freight. It obeys the host's line of sight, cooldown and cargo checks.
        void CampaignWork(Vector3 eye,Vector3 target,int tool)
        {
            string id=net.LocalPlayerId;
            if(campaignProfile!=2 || !economy.CanSweep(id) || economy.Free(id)<1200)
            {
                CampaignTime(.125f); Send(Act.Cut,tool); campaignAttempts++;
                return;
            }
            int before=economy.Sweeps;
            CampaignTime(.24f);
            Send(Act.Fan,tool); campaignAttempts++;
            if(before==economy.Sweeps) return;
            int slot=MarkFor(id);
            if(slot<0 || economy.Free(id)==0) return;
            var curl=curls[slot].At;
            CampaignTime(.35f);
            CampaignAt(eye,curl); Send(Act.Cut,tool); campaignAttempts++;
            if(MarkFor(id)<0) campaignCurls++;
            CampaignAt(eye,target);
        }

        void CampaignUnload()
        {
            string id=net.LocalPlayerId;
            if(campaignProfile==2 && campaignAirMail<campaignTrips && economy.DispatchAmount(id)>0)
            {
                CampaignTime(.5f);
                int before=CheckAccount.Inventory;
                Send(Act.Dispatch);
                if(CheckAccount.Inventory<before)
                {
                    campaignDeposits+=before-CheckAccount.Inventory;
                    campaignAirMail++;
                    return;
                }
            }
            CampaignShop();
        }

        bool CampaignStroke(int row,int z,int limit,int[,] front)
        {
            int x=front[row,z];
            while(x<limit && field.GetDensity(x,row,z)==0) x++;
            front[row,z]=x;
            if(x>=limit) return false;
            float height=(row+.5f-field.ZeroRow)*WaxField.Cell;
            var target=new Vector3((x+.1f)*WaxField.Cell,height,(z+.5f)*WaxField.Cell);
            var eye=target+new Vector3(height< -10.4f?-1.65f:-.8f,Mathf.Max(0,-10.4f-height),0);
            CampaignAt(eye,target);
            int tool=CheckAccount.ToolTier==3?2:CheckAccount.ToolTier;
            int before=CheckAccount.Inventory;
            if(selected!=tool) Equip(tool);
            CampaignWork(eye,target,tool);
            if(before==CheckAccount.Inventory && field.MaterialAt(x,row,z)==1 && CheckAccount.ToolTier==3)
            {
                Equip(3); CampaignTime(.125f); Send(Act.Cut,3);
                Equip(tool); CampaignTime(.125f); Send(Act.Cut,tool); campaignAttempts+=2;
            }
            int removed=CheckAccount.Inventory-before;
            if(removed>0) { campaignWax+=removed; campaignCuts++; }
            return removed>0;
        }
        // Expedition sites need a vertical approach. Use the same paid cutting
        // actions as ordinary play, first on the signal, then inside each area.
        bool CampaignColumn(int x,int z)
        {
            int y=field.Height-1, floor=field.ZeroRow-48;
            while(y>=floor && field.GetDensity(x,y,z)==0) y--;
            if(y<floor) return false;
            var target=new Vector3((x+.5f)*.25f,(y+.8f-field.ZeroRow)*.25f,(z+.5f)*.25f);
            CampaignAt(target+new Vector3(-.12f,1.66f,0),target);
            Equip(5); int before=CheckAccount.Inventory;
            CampaignWork(rig.Eye.transform.position,target,5);
            int gain=CheckAccount.Inventory-before;
            if(gain<=0) return false;
            campaignWax+=gain; campaignCuts++; return true;
        }

        bool CampaignFinalStroke()
        {
            var bay=digSite.Landing;
            // Classic ships retain the direct approach from the west ramp.
            if(campaignSurvey==null || !campaignSurvey.Revealed)
            {
                campaignSurvey=digSite.Survey(true);
                if(!campaignSurvey.Revealed)
                {
                    if(field.LayoutSeed!=0)
                    {
                        var at=digSite.RevealTarget;
                        if(CampaignColumn((int)(at.X/WaxField.Cell),(int)(at.Z/WaxField.Cell))) return true;
                    }
                    else if(CampaignStroke(field.ZeroRow-44,96,52,finalFront)) return true;
                }
            }
            for(;finalZone<3;finalZone++,finalRow=0)
            {
                if(campaignSurvey.ZonePercent[finalZone]==100) continue;
                if(field.LayoutSeed!=0 || finalZone==2)
                {
                    int w=finalZone==0?24:32;
                    int x0=bay.Left+(finalZone==0?0:24),z0=bay.Near+(finalZone==2?0:24);
                    for(;finalRow<w*24;finalRow++)
                        if(CampaignColumn(x0+finalRow%w,z0+finalRow/w)) return true;
                    continue;
                }
                int rows=ZoneY[finalZone]*24;
                for(;finalRow<rows;finalRow++)
                {
                    int y=(finalRow%ZoneY[finalZone]+4)%ZoneY[finalZone]+field.ZeroRow-48;
                    int z=ZoneZ[finalZone]+finalRow/ZoneY[finalZone];
                    if(CampaignStroke(y,z,ZoneEndX[finalZone],finalFront)) return true;
                }
            }
            return false;
        }
        void CampaignMine(int step)
        {
            int band=step/32+Math.Min(1,campaignProfile)*19;
            if(!economy.Found(1) && step<2500)
            {
                var fp=digSite.Find(1).Position; var crate=new Vector3(fp.X,fp.Y,fp.Z);
                var eye=new Vector3(fp.X,1.52f,fp.Z-.14f);
                CampaignAt(eye,crate);
                if(digSite.FindExposed(1))
                {
                    surface.Flush(); Physics.SyncTransforms();
                    Send(Act.Find,1);
                    if(economy.Found(1)) return;
                }
                int before=CheckAccount.Inventory;
                CampaignTime(.125f); Send(Act.Cut,0); campaignAttempts++;
                int gain=CheckAccount.Inventory-before;
                if(gain>0) { campaignCuts++; campaignWax+=gain; }
                return;
            }
            int m=economy.Phase>=2 && CheckAccount.ToolTier>=4 && band%100<60?2:
                economy.Phase>=1 && CheckAccount.ToolTier>=3 && band%100<85?1:0;
            int z=8+(band*37%65); // Accessible western working faces, south of the final area.
            int row=field.ZeroRow-48+(m==2?18+band%8:m==1?29+band%7:39+band%8);
            if(field.Dunes)
            {
                int top=field.Height-1;
                while(top>0 && (field.InitialDensity(0,top,z)<128 || field.MaterialAt(0,top,z)!=m)) top--;
                row=Math.Max(0,top-1-band%3);
            }
            if(!CampaignStroke(row,z,field.Width,campaignFront))
                CampaignStroke(row,132+(band*13%60),field.Width,campaignFront);
        }
        void CampaignReadyTest()
        {
            // Keep a real pre-vote save for the four-player LAN acceptance, alongside the isolated QA profile.
            string staged=Path.Combine(profile,"Startbereit");
            Directory.CreateDirectory(staged);
            GameSave.Write(Path.Combine(staged,"Werkstatt.wax"),economy,field.Seed,field.Capture(),null);
            File.Copy(Path.Combine(profile,"coop-profile.key"),Path.Combine(staged,"coop-profile.key"),true);
            Debug.Log("WAX_CAMPAIGN_CREW_PROFILE "+staged);
            string guest="campaign-check-guest";
            VerifyShift(economy.Join(guest),"Could not join completed excavation.");
            peers[guest]=new Visitor { Seen=Time.unscaledTime };
            CampaignAt(Workshop.Spawn+Vector3.up*1.52f,Workshop.Terminal);
            Send(Act.Ready,1); Send(Act.Ready,1);
            VerifyShift(!economy.Completed && ReadyCount==1,"Duplicate readiness or premature launch.");
            Send(Act.Ready,0); VerifyShift(ReadyCount==0,"Readiness withdrawal failed.");
            Send(Act.Ready,1);
            HandleCommand(guest,CommandBytes(Act.Ready,1,1));
            VerifyShift(economy.Completed && finalePresented,"Missing unanimous launch.");
            var saved=GameSave.Load(savePath);
            VerifyShift(saved.Game.Completed && saved.Game.FinaleUnlocked,"Saved launch lost.");
            var copy=ReadSnapshot(Capture(),out var ledger);
            VerifyShift(ledger.Completed && copy.Revision==field.Revision,"Completed late-join state lost.");
        }
        IEnumerator CrewVoteBarrier(string stage)
        {
            CrewWrite("vote-"+stage+"-"+crewRole,net.LocalPlayerId);
            yield return CrewWait(()=>Enumerable.Range(0,4).All(i=>CrewMark("vote-"+stage+"-"+i)),stage);
        }
        IEnumerator FinishCrewSession()
        {
            VerifyShift(economy.FinaleUnlocked && !economy.Completed && digSite.Survey(true).Ready,
                "LAN-Startfixture ist kein vollständig freigeräumter Vorstartstand.");
            yield return CrewVoteBarrier("prepared");
            if(crewRole==0) Send(Act.Ready,1);
            yield return CrewWait(()=>ReadyCount==1 && !economy.Completed,"erste Einzelstimme");
            yield return CrewVoteBarrier("one");
            if(crewRole==0) Send(Act.Ready,0);
            yield return CrewWait(()=>ReadyCount==0 && !economy.Completed,"Rücknahme");
            yield return CrewVoteBarrier("withdrawn");
            if(crewRole<3) Send(Act.Ready,1);
            yield return CrewWait(()=>ReadyCount==3 && !economy.Completed,"drei Stimmen");
            yield return CrewVoteBarrier("three");
            if(crewRole==3) Send(Act.Ready,1);
            yield return CrewWait(()=>economy.Completed && finalePresented && LaunchPlaying,"bestätigter Gruppenstart");
            yield return CrewVoteBarrier("launch");
            if(crewRole==0)
            {
                VerifyShift(GameSave.Load(savePath).Game.Completed,"Host-Abschluss nicht gespeichert.");
                yield return CaptureFrame(crewDirectory,"Vier-Spieler-Start.png",pixels=>
                    VerifyShift(pixels.Length==Screen.width*Screen.height,"Finale-Bildauflösung"));
            }
            yield return CrewWait(()=>page==Page.Finished,"Abschlussansicht",25);
            yield return CrewVoteBarrier("finished");
            LeavePresentation();
            VerifyShift(playing && page==Page.Game && economy.Completed,"Rückkehr zur Werkstatt misslungen.");
            Debug.Log("WAX_CREW_LAUNCH role="+crewRole+" members="+net.PlayerIds.Count+
                " votes_observed=1/0/3/4 saved="+economy.Completed+" returned="+(page==Page.Game));
        }
        IEnumerator CampaignShift()
        {
            VerifyShift(Stage>=5,"Campaign requires M5.");
            var args=Environment.GetCommandLineArgs();
            campaignProfile=Array.IndexOf(args,"-waxCraft")>=0?2:Array.IndexOf(args,"-waxFamiliar")>=0?1:0;
            UnityEngine.Random.InitState(8203+Math.Min(1,campaignProfile));
            var wall=System.Diagnostics.Stopwatch.StartNew();
            StartOwner();
            VerifyShift(playing && field.Revision==0 && CheckAccount.Money==0,"Fresh campaign profile required.");
            campaignFront=new int[field.Height,field.Depth]; finalFront=new int[field.Height,field.Depth];
            var body=rig.GetComponent<CharacterController>();
            body.enabled=false;
            Send(Act.Ready,1);
            VerifyShift(ReadyCount==0 && !economy.Completed,"Start accepted inside unexcavated site.");
            int idle=0,previousPhase=0;
            for(int step=0;step<1400000;step++)
            {
                if(economy.Free(net.LocalPlayerId)==0) CampaignUnload();
                if(economy.FinaleUnlocked && (step%128==0 || finalZone>=3))
                { campaignSurvey=digSite.Survey(true); if(campaignSurvey.Ready) break; }
                if(finalZone>=3) throw new InvalidOperationException("Excavation planner exhausted its sites.");
                if(economy.FinaleUnlocked) CampaignFinalStroke();
                else CampaignMine(step);
                if(++idle==4 && campaignProfile==0 || idle==10)
                { CampaignTime(.125f); idle=0; }
                if(economy.Phase!=previousPhase) { previousPhase=economy.Phase; Debug.Log("WAX_CAMPAIGN_PHASE n="+previousPhase+" seconds="+shiftCheckSeconds.ToString("F2")); }
                if(step%1800==0) yield return null;
                if(step%16000==15999) Debug.Log("WAX_CAMPAIGN_WORK seconds="+shiftCheckSeconds.ToString("F2")+
                    " phase="+economy.Phase+" cuts="+campaignCuts+" WU="+campaignWax/1000+" zone="+finalZone);
            }
            VerifyShift(digSite.Survey(true).Ready,"Final work areas incomplete.");
            CampaignShop();
            foreach(var offer in ShopCatalog.All)
                if(offer.MinimumStage<=Stage) VerifyShift(economy.Has(net.LocalPlayerId,offer.Id)!=offer.Expert,
                    "Unexpected story purchases: "+offer.Id);
            body.enabled=true;
            if(campaignProfile==2)
            {
                VerifyShift(economy.Sweeps>25 && campaignCurls>15 && campaignAirMail>0,"Charged route inactive.");
                Debug.Log("WAX_CAMPAIGN_CRAFT sweeps="+economy.Sweeps+" rolls="+campaignRolls+
                    " curls="+campaignCurls+" packages="+campaignAirMail);
            }
            CampaignReadyTest();
            Debug.Log("WAX_CAMPAIGN_PLATES count="+campaignPlates+" large="+campaignLargePlates+" mass_mWu="+campaignBreakWeight);
            Debug.Log("WAX_CAMPAIGN_PASS profile="+campaignProfile+" modeled_min="+(shiftCheckSeconds/60).ToString("F2")+
                " transport_min="+(campaignTransit/60).ToString("F2")+" walked_m="+campaignWalkMetres.ToString("F0")+
                " pad_mWu="+campaignPadWax+" crate="+economy.Found(1)+" wall_sec="+wall.Elapsed.TotalSeconds.ToString("F2")+
                " cuts="+campaignCuts+" attempts="+campaignAttempts+" bought="+campaignBuys+" trips="+campaignTrips+
                " harvested_mWu="+campaignWax+" deposited_mWu="+campaignDeposits+" zone_percent="+
                String.Join("/",digSite.Survey(true).ZonePercent.Select(n=>n.ToString()).ToArray())+" completed="+economy.Completed);
        }
    }
}
