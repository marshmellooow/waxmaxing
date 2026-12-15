using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator ExpertFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            var p=economy.Get(id);
            VerifyShift(AudioListener.volume==0 && p.Money==0,"Stummes, neues Revier");
            OpenSkillTree(Page.Game);
            yield return PadClick(230+BranchStep*ExpertBranch,146);
            VerifyShift(skillBranch==ExpertBranch && skillSelected==UpgradeId.PowerGrip,"Meister bei Forschungsstufe 0");
            yield return GalleryFrame(dir,"00-Meisterzweig.png",report);
            CloseSkillTree();

            VerifyShift(economy.IssueTestFleet(),"Werkzeuge bis zum Kern im separaten Profil");
            economy.FundTestPurse(false,25000);
            foreach(var idBuy in new[]{UpgradeId.Edge2,UpgradeId.Edge3,UpgradeId.Bag1,UpgradeId.Bag2,
                UpgradeId.Bag3,UpgradeId.Bag4,UpgradeId.Bag5,UpgradeId.Bag6,UpgradeId.HoneyRack})
                VerifyShift(economy.Buy(id,idBuy),"Voraussetzung "+idBuy);
            p.Money=11003*Economy.Coin;
            Equip(5); GoldFrame();
            OpenSkillTree(Page.Game);
            yield return GalleryFrame(dir,"01-Kraftgriff.png",report);
            yield return PadClick(933,558);
            VerifyShift(p.HandRank==1 && p.Money==1003*Economy.Coin,"Kraftgriff im Testbudget");
            yield return PadClick(601,556);
            VerifyShift(economy.AutoSatchel(id) && economy.FreightOn,"Werkpost über Meisterseite aktivieren");
            economy.FundTestPurse(false,205000);
            economy.FundTestPurse(true,82000);
            var map=new Rect(180,198,570,400);
            var illustrations=new System.Collections.Generic.HashSet<Rect>();
            for(int i=0;i<6;i++)
            {
                var wanted=SkillPlans[ExpertBranch][i];
                VerifyShift(FindPrint(wanted,out var sheet,out var uv) && skillPrints[sheet] &&
                    uv.xMin>=0 && uv.xMax<=1 && uv.yMin>=0 && uv.yMax<=1 && illustrations.Add(uv),"Illustration "+wanted);
                if(i==0) continue;
                var point=PlanPoint(map,i);
                yield return PadClick(point.x,point.y);
                VerifyShift(skillSelected==wanted,"Auswahl "+wanted);
                yield return GalleryFrame(dir,"0"+(i+1)+"-"+ShopCatalog.Find(wanted).Name+".png",report);
                yield return PadClick(933,558);
                VerifyShift(economy.Has(id,wanted)==(i<5),"Kauf aus richtiger Kasse "+wanted);
            }
            VerifyShift(p.HandRank==3 && p.Capacity==1320000 && p.Money==51003*Economy.Coin &&
                economy.WorkshopMoney==50000*Economy.Coin && economy.FurnaceRate==173400,"Ausbau wirkt, Restgeld stimmt");
            CloseSkillTree();
            var cc=rig.GetComponent<CharacterController>(); cc.enabled=false;
            rig.transform.position=Workshop.Terminal+new Vector3(0,-Workshop.Terminal.y,1.53f);
            rig.Eye.transform.LookAt(Workshop.Terminal);
            Interact(true);
            VerifyShift(page==Page.Shop,"Werkbank besuchen");
            if(!commonShop) yield return PadClick(539,178);
            yield return PadClick(783,627);
            VerifyShift(donation==50000 && p.Money==51003*Economy.Coin,"Vor Spende bestätigen");
            yield return GalleryFrame(dir,"07-Spende.png",report);
            yield return PadClick(609,629);
            VerifyShift(donation==0 && p.Money==51003*Economy.Coin,"Spende verwerfen");
            yield return PadClick(783,627);
            yield return PadClick(776,627);
            VerifyShift(donation==0 && p.Money==1003*Economy.Coin &&
                economy.WorkshopMoney==100000*Economy.Coin,"Großspende gebucht");
            SetPage(Page.Game); gamepad.Clear();
            OpenSkillTree(Page.Game); ShowPlan(UpgradeId.DeepMill);
            yield return GalleryFrame(dir,"08-Tiefenfraese.png",report);
            yield return PadClick(933,558);
            VerifyShift(economy.Has(id,UpgradeId.DeepMill) && economy.WorkshopMoney==0,"Tiefenfräse eingebaut");
            CloseSkillTree();
            foreach(int chapter in new[]{3,4,5})
            {
                OpenResearchGuide(null,chapter);
                yield return GalleryFrame(dir,"09-Stufe-"+chapter+".png",report);
                SetPage(Page.Game);
            }

            // Held cuts take the same command path as the real player and then
            // pass through the normal 75% pickup and furnace ledger.
            int before=p.Inventory; long mined=economy.TotalExtracted;
            VerifyShift(before==0 && p.ToolRate(5)==47625,"Meisterwert");
            for(int i=0;i<12;i++)
            {
                float x=17.125f,z=8.125f+i*.375f;
                var feet=new Vector3(x,FindGround(x,z)+.035f,z);
                rig.transform.SetPositionAndRotation(feet,Quaternion.identity);
                rig.Eye.transform.localPosition=Vector3.up*1.52f;
                rig.Eye.transform.LookAt(feet+Vector3.forward*.91f);
                Physics.SyncTransforms();
                Send(Act.Cut,5);
                yield return new WaitForSecondsRealtime(.129f);
            }
            int gain=p.Inventory-before;
            VerifyShift(gain>35000 && economy.TotalExtracted-mined==gain,"Handabbau im Spieler "+gain);
            GoldFrame();RefreshDig();surface.Flush();noticeUntil=0;
            yield return GalleryFrame(dir,"10-Handabbau.png",report);
            economy.CreditWax(id,0,1000000-p.Inventory);
            for(int i=0;i<20;i++) TickWorkshop(100);
            VerifyShift(p.Inventory==0 && economy.FreightSent>=1000000,"Automatische Abholung nach Kauf");
            rig.ResetToDeck();
            OpenGarage(); PickMachine(0);
            garageJob=MotorJob.Quarry;
            garageTargets[0]=MotorCommand.Point(72,206);
            MotorFrame(true);
            yield return GalleryFrame(dir,"11-Tiefentagebau.png",report);
            var m=economy.Motor(0);
            VerifyShift(estimate.Core>0,"Tiefenwachs in der Vorschau");
            yield return PadClick(913,544); gamepad.Clear();
            VerifyShift(m.Job==MotorJob.Quarry && m.Passes==20,"Tagebau im Fuhrpark bis zum Grund");
            for(int i=0;i<50;i++) TickWorkshop(100);
            VerifyShift(m.Raised>0 && Save(),"Speichern mit frischem Auftrag");
            var restored=GameSave.Load(savePath).Game;
            VerifyShift(restored.Motor(0).Stripe==m.Stripe && restored.Motor(0).Passes==20 &&
                restored.Get(id).HandRank==3 && restored.AutoSatchel(id),"Auftrag und Meisterwerte nach Neustart");
            report.AppendLine("Drei Meisterstufen, Lastenrahmen, Ofenstraße und Tiefenfräse im Menü gekauft. Werkpost, Abbruch und Bestätigung von 50.000 Münzen, Abbau mit "+gain+" mWU in zwölf Schnitten, Abholung und Speichern im Tagebau geprüft.");
            EndSession();
        }
    }
}
