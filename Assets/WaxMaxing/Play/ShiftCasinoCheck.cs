using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator CasinoFrames(string dir,StringBuilder report)
        {
            string folder=Path.Combine(dir,"Gluecksgiesserei");Directory.CreateDirectory(folder);
            string id=net.LocalPlayerId;var body=rig.GetComponent<CharacterController>();
            bool enabledBefore=body.enabled,closeup=galleryCloseup;
            var oldFeet=rig.transform.position;var oldBody=rig.transform.rotation;
            var oldEye=rig.Eye.transform.localPosition;var oldAim=rig.Eye.transform.localRotation;
            float oldFov=rig.Eye.fieldOfView;
            body.enabled=false;
            try
            {
                rig.transform.position=Workshop.Spawn;
                var prior=economy.CasinoLast(0);Send(Act.Casino,2);
                if(economy.CasinoLast(0).Stake!=prior.Stake) throw new IOException("Einsatz aus der Ferne akzeptiert.");
                galleryCloseup=true;
                rig.transform.position=new Vector3(22.0f,.06f,-.14f);
                rig.Eye.transform.LookAt(new Vector3(22.3f,2.12f,-5.9f));rig.Eye.fieldOfView=52;
                yield return GalleryFrame(folder,"01-Gluecksgiesserei.png",report);
                for(int m=0;m<2;m++)
                {
                    var account=economy.Get(id);
                    if(account.Inventory<4000) economy.CreditWax(id,0,4000-account.Inventory);
                    rig.transform.position=WaxCasinoMachine.Place(m)+new Vector3(0,.06f,1.4f);
                    rig.Eye.transform.LookAt(WaxCasinoMachine.Place(m)+Vector3.up*1.52f);
                    galleryCloseup=false;
                    if(!CasinoUse(rig.transform.position,true) || page!=Page.Casino || casinoCabinet!=m)
                        throw new IOException("Spielgerät lässt sich am Hof nicht öffnen.");
                    casinoChoice=m==0?2:1;
                    int used=Economy.CasinoStake(account.Inventory,casinoChoice),oldBag=account.Inventory;
                    long wallet=economy.CasinoVault(id);
                    yield return GalleryFrame(folder,m==0?"02-Honigwalze-Einsatz.png":"05-Dochtrad-Einsatz.png",report);
                    RequestCasinoPlay(casinoChoice);
                    var slip=economy.CasinoLast(m);
                    if(slip.Stake!=used || !casinoHasFeedback || slip.Multiplier!=Economy.CasinoMultiplier(m,slip.Roll))
                        throw new IOException("Ungültiger Schein am "+WaxCasinoMachine.Names[m]+".");
                    long total=(long)oldBag+wallet-used+(long)used*slip.Multiplier;
                    if(account.Inventory+economy.CasinoVault(id)!=total) throw new IOException("Falscher Saldo nach Dreh.");
                    var saved=GameSave.Load(savePath).Game;
                    if(saved.Get(id).Inventory+saved.CasinoVault(id)!=total || saved.CasinoLast(m).Roll!=slip.Roll)
                        throw new IOException("Gespeicherter Spielschein stimmt nicht.");
                    var machine=casinoMachines[m];machine.TestTime=.76f;machine.Pose(.76f);
                    yield return GalleryFrame(folder,m==0?"03-Honigwalze-Dreh.png":"06-Dochtrad-Dreh.png",report);
                    galleryCloseup=true;
                    yield return CaptureSequence(Path.Combine(folder,WaxCasinoMachine.Names[m]),54,(frame,t)=>{
                        machine.TestTime=t*WaxCasinoMachine.Duration;
                        machine.Pose(machine.TestTime.Value);
                    });
                    galleryCloseup=false;
                    machine.TestTime=null;
                    while(Time.unscaledTime<casinoReadyAt[m]) yield return null;
                    yield return GalleryFrame(folder,m==0?"04-Honigwalze-Ergebnis.png":"07-Dochtrad-Ergebnis.png",report);
                    report.AppendLine(WaxCasinoMachine.Names[m]+" · Einsatz "+CasinoWu(used)+" WU · "+
                        slip.Multiplier+"×, Rucksack und Fach nach Laden vollständig.");
                    SetPage(Page.Game);
                }
                rig.transform.position=Workshop.Furnace+new Vector3(0,-.79f,1.37f);
                Send(Act.Deposit);Equip(0);
                if(economy.Get(id).Inventory!=0) throw new IOException("Rucksack nach der Automatenprüfung noch belegt.");
            }
            finally
            {
                foreach(var machine in casinoMachines) if(machine) machine.TestTime=null;
                SetPage(Page.Game);galleryCloseup=closeup;
                rig.transform.SetPositionAndRotation(oldFeet,oldBody);
                rig.Eye.transform.SetLocalPositionAndRotation(oldEye,oldAim);
                rig.Eye.fieldOfView=oldFov;body.enabled=enabledBefore;
            }
        }
    }
}
