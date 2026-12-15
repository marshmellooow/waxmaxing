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
        IEnumerator UnlockEffectsFrames(string folder,StringBuilder report)
        {
            if(!visualCheck || !playing || !owner || networked) throw new InvalidOperationException("Die Prägeprüfung benötigt eine lokale Bildtestschicht.");
            string id=net.LocalPlayerId;
            if(economy.Has(id,UpgradeId.Scraper)) throw new InvalidOperationException("Die Prüfschicht hat bereits einen Handschaber.");
            string dir=Path.Combine(folder,"Praegerei");
            Directory.CreateDirectory(dir);
            var oldSteady=sampledSteadyUi;
            try
            {
                sampledSteadyUi=false;
                SetPage(Page.Pause);
                yield return CaptureSequence(Path.Combine(dir,"Menütaste"),12,(i,t)=>
                    WaxInterface.sampledKey=("Weiterarbeiten",i==0 || i==11 ? -1 : (i-1)/30f,i==7 || i==8 || i==9));
                WaxInterface.sampledKey=null;
                SetPage(Page.Loading);
                LoadStep("Deine Schicht beginnt","Wachsschichten und Fortschritt laden",2,4);
                yield return CaptureSequence(Path.Combine(dir,"Ladeventil"),37,(i,t)=>sampledLoadClock=t*1.2f);
                sampledLoadClock=null;
                SetPage(Page.Game);
                rig.ResetToDeck();
                var account=economy.Get(id);
                account.Money=1000*Economy.Coin;
                skillUnlock=UpgradeId.None;
                Send(Act.Learn,(int)UpgradeId.Edge1);
                if(skillUnlock!=UpgradeId.None || account.Money!=1000*Economy.Coin)
                    throw new InvalidOperationException("Abgelehnter Kauf hat einen Abdruck oder Kosten ausgelöst.");
                var controller=rig.GetComponent<CharacterController>();
                controller.enabled=false;
                rig.transform.position=Workshop.Terminal+new Vector3(0,-Workshop.Terminal.y,1.58f);
                controller.enabled=true;
                rig.Eye.transform.LookAt(Workshop.Terminal);
                SetPage(Page.Shop);
                commonShop=false; catalogScroll=Vector2.zero; noticeUntil=0;
                Send(Act.Buy,(int)UpgradeId.Scraper);
                if(skillUnlock!=UpgradeId.Scraper || !economy.Has(id,skillUnlock))
                    throw new InvalidOperationException("Werkbankkauf hat keinen bestätigten Abdruck.");
                yield return CaptureSequence(Path.Combine(dir,"Werkbank"),37,(i,t)=>sampleUnlock=t*UnlockDuration);
                SetPage(Page.Game);
                yield return CaptureSequence(Path.Combine(dir,"HUD"),70,(i,t)=>sampleUnlock=i/30f);
                rig.ResetToDeck();
                if(!economy.Donate(id,150)) throw new InvalidOperationException("Werkstattkasse konnte nicht befüllt werden.");
                var orders=new[]{UpgradeId.Edge1,UpgradeId.Bag1,UpgradeId.Run1,UpgradeId.FurnaceSpeed1};
                OpenSkillTree(Page.Game);
                for(int branch=0;branch<orders.Length;branch++)
                {
                    skillBranch=branch;
                    skillSelected=orders[branch];
                    sampleUnlock=-1;
                    Send(Act.Learn,(int)skillSelected);
                    if(skillUnlock!=skillSelected || !economy.Has(id,skillSelected))
                        throw new InvalidOperationException("Bestätigung im Zweig "+PlanNames[branch]+" fehlt.");
                    yield return CaptureSequence(Path.Combine(dir,PlanNames[branch]),37,(i,t)=>sampleUnlock=t*UnlockDuration);
                }
                sampledSteadyUi=true;
                yield return CaptureSequence(Path.Combine(dir,"Ruhige-Praegung"),2,(i,t)=>{
                    sampleUnlock=t*UnlockDuration;
                    if(CastingPhase(skillSelected)!=1) throw new InvalidOperationException("Ruhige Effekte zeigen noch den Prägevorgang.");
                });
                report.AppendLine("Prägerei · vier bestätigte Zweigkäufe, Werkbankabdruck, HUD-Abzeichen und Ladeventil. 37 Bilder pro Prägevorgang und Ventilzyklus bei 30 Bildern/s, 70 HUD-Bilder inklusive Ausblenden, 12 Menütastenbilder und zwei ruhige Endabdrücke. Abgelehnter Fernkauf blieb ohne Prägung.");
            }
            finally
            {
                skillUnlock=UpgradeId.None; sampleUnlock=-1; sampledLoadClock=null; sampledSteadyUi=oldSteady;
                WaxInterface.sampledKey=null;
                skillBranch=0; skillSelected=UpgradeId.Scraper;
                SetPage(Page.Game); rig.ResetToDeck(); noticeUntil=0;
            }
        }
    }
}
