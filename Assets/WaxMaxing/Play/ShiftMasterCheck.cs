using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator MasterFrames(string dir,StringBuilder report)
        {
            UnityEngine.Random.InitState(80241);
            yield return StartQuarryCheck();
            surface.Flush();
            if(!proofTarget || !GoldEnabled) throw new InvalidDataException("Baupläne brauchen die gerenderte Schicht.");
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            var me=economy.Get(id);
            // Advance only the test ledger to the fourth chapter. Never edit
            // the field so we can exercise the flying stroke on real wax.
            for(int i=0;i<3001;i++)
            {
                economy.CreditWax(id,i<25?1:i<425?2:0,economy.Free(id));
                economy.Deposit(id); economy.Tick(20000);
            }
            if(economy.Phase!=4) throw new InvalidDataException("Vorlage für die späten Baupläne.");
            foreach(var offer in ShopCatalog.All)
                if(offer.MinimumStage<6 && offer.RequiredPhase<=4 && !economy.Buy(id,offer.Id))
                    throw new InvalidDataException("Vorstufe "+offer.Name);
            GoldFrame();
            OpenSkillTree(Page.Game);
            int buys=0;
            foreach(var offer in ShopCatalog.All)
            {
                if(offer.Id<UpgradeId.HoneyRack || offer.Expert) continue;
                int branch=Array.FindIndex(SkillPlans,plan=>Array.IndexOf(plan,offer.Id)>=0);
                if(branch<0) throw new InvalidDataException("Bildfeld "+offer.Name);
                yield return PadClick(230+BranchStep*branch,146);
                var center=PlanPoint(new Rect(180,198,570,400),Array.IndexOf(SkillPlans[branch],offer.Id));
                yield return PadClick(center.x,center.y);
                if(skillBranch!=branch || skillSelected!=offer.Id) throw new InvalidDataException("Auswahl "+offer.Name);
                yield return GalleryFrame(dir,"0"+(++buys)+"-"+offer.Name+".png",report);
                yield return PadClick(930,560);
                if(!economy.Has(id,offer.Id)) throw new InvalidDataException("Kauf "+offer.Id+" · "+economy.LockedReason(id,offer.Id));
            }
            if(buys!=6 || me.Capacity!=660000 || me.Postage!=60 || me.RushHits!=28)
                throw new InvalidDataException("Ausbauwerte.");
            yield return PadClick(1011,642);
            gamepad.Clear();
            if(page!=Page.Game) throw new InvalidDataException("Fähigkeitenbaum offen.");
            var cc=rig.GetComponent<CharacterController>(); cc.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(3.21f,.04f,-.41f),Quaternion.identity);
            cc.enabled=true; Physics.SyncTransforms();
            Equip(5);
            for(int k=0;k<14;k++)
            {
                rig.Navigate(default,me.Speed,true,me.JumpHeight,me.JetSeconds,false);
                yield return null;
            }
            for(int i=0;i<20;i++) economy.WindUp(id,10,10,true);
            bool start=true;
            float deadline=Time.unscaledTime+2;
            while(rig.JetFuel>me.JetSeconds-.30f && Time.unscaledTime<deadline)
            {
                rig.Navigate(new WorkerRig.Motion{Jump=start,Burn=true},me.Speed,true,me.JumpHeight,me.JetSeconds,false);
                start=false; yield return null;
            }
            var eye=rig.Eye.transform;
            eye.localRotation=Quaternion.Euler(8,0,0);
            noticeUntil=0;
            ToggleShoulder();
            yield return new WaitForSeconds(.47f);
            if(!shoulderShown || !localBody.Stride.PackMount.Find("Druckluftrucksack/SkyWing") ||
                !localBody.Stride.PackMount.Find("HoneyRack")) throw new InvalidDataException("Flugausrüstung fehlt.");
            yield return GalleryFrame(dir,"07-Flugwerk.png",report);
            ToggleShoulder(); ReturnToEye();
            eye.LookAt(new Vector3(3.2f,0,.62f));
            float before=rig.JetFuel;
            if(cc.isGrounded || before>me.JetSeconds-.29f) throw new InvalidDataException("Kein Flug "+before);
            Send(Act.Fan,5); GoldFrame();
            if(me.Inventory<=0 || rig.JetFuel<=before || rig.JetFuel>me.JetSeconds || regainedAt<0)
                throw new InvalidDataException("Kein Aufwind. "+rig.transform.position+" / "+me.Inventory+" / "+rig.JetFuel);
            yield return new WaitForSeconds(.14f);
            yield return GalleryFrame(dir,"07-Aufwind.png",report);
            report.AppendLine("Sechs Baupläne in Stufe 4 per Controller gekauft. Fächerschnitt in der Luft mit "+me.Inventory+
                " mWU und "+(rig.JetFuel-before).ToString("0.00",WorkshopCulture)+" Sekunden zurückgewonnenem Schub.");
            cc.enabled=false; rig.ResetToDeck();
            var marks=new[]{5,9,13,17};
            for(int i=0;i<4;i++)
            {
                if(!economy.PlacePad(id,i,marks[i]*100,30,220,0)) throw new InvalidDataException("Testpad.");
                economy.CreditPad(i,i,48000+i*500);
            }
            for(int i=0;i<20;i++) economy.WindUp(id,10,10,true);
            RefreshDig(); GoldFrame(); noticeUntil=0;
            ToggleOrdersKey(true); padSlot=2; chartPresses=true;
            int amount=economy.PadDispatchAmount(id,padSlot);
            if(amount!=195000) throw new InvalidDataException("Ladung "+amount);
            yield return GalleryFrame(dir,"08-Abholroute.png",report);
            yield return PadClick(atlasSide.x+115,atlasSide.y+380);
            gamepad.Clear();
            if(page!=Page.Game || economy.Queued!=amount || me.Momentum!=40 ||
                Array.Exists(economy.Pads,pad=>pad.Stored!=0))
                throw new InvalidDataException("Fracht "+economy.Queued+" / "+me.Momentum+" / "+notice);
            if(!Save()) throw new InvalidDataException("Baupläne nicht gespeichert.");
            var saved=GameSave.Load(savePath).Game;
            if(!saved.Has(id,UpgradeId.TwinRoller) || saved.Queued!=amount || saved.Get(id).Momentum!=40)
                throw new InvalidDataException("Baupläne nicht wiederhergestellt.");
            report.AppendLine("Vier Padladungen zu einer Lieferung von "+amount+" mWU vereint. Restschwung, Ofen und Baupläne nach dem Laden erhalten.");
            EndSession();
        }
    }
}
