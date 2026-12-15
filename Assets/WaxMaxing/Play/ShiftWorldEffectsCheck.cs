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
        IEnumerator WorldEffectFrames(string dir,StringBuilder report,Vector3 findPos,Vector3 padPos)
        {
            var camera=rig.Eye.transform;
            float previousFov=rig.Eye.fieldOfView;
            var hand=camera.Find("Werkzeughand"); bool showHand=hand && hand.gameObject.activeSelf;
            if(hand) hand.gameObject.SetActive(false);
            string room=Path.Combine(dir,"Welt"),id=net.LocalPlayerId;
            var original=economy;
            economy=new Economy(id,Stage);
            try
            {
                digView.SampleClock=0;
                digView.SetPad(0,false,Vector3.zero,Vector3.up,1,0);
                rig.Eye.fieldOfView=Mathf.Min(previousFov,52f);
                camera.position=findPos+new Vector3(.42f,.73f,.72f);
                camera.LookAt(findPos+Vector3.up*.12f);
                if(!digSite.FindExposed(1) || !economy.Claim(id,1,FindKind.Chest))
                    throw new InvalidOperationException("Freigelegte Probenkassette konnte nicht angenommen werden.");
                ShowEvent(id,Act.Find,1,findPos);
                digView.Refresh(economy.Found);
                var lid=digView.transform.Find("Probenkassette/Deckelscharnier");
                if(!lid || !lid.gameObject.activeInHierarchy) throw new InvalidOperationException("Deckel vor dem Öffnen verschwunden.");
                yield return CaptureSequence(Path.Combine(room,"Probenkassette"),33,(i,t)=>digView.SampleClock=t*DigSiteView.FindSeconds);
                if(lid.gameObject.activeInHierarchy || Quaternion.Angle(Quaternion.identity,lid.localRotation)<90 ||
                    economy.Claim(id,1,FindKind.Chest)) throw new InvalidOperationException("Kassette wurde zu früh versteckt oder doppelt ausgezahlt.");

                // Prepare a funded stage-one workshop. The pictured commands use the actual pad account.
                for(int i=0;i<40;i++) {economy.CreditWax(id,0,24000); economy.Deposit(id); economy.Tick(20000);}
                if(!economy.Buy(id,UpgradeId.Pad1)) throw new InvalidOperationException("Thermopresse gesperrt.");
                Vector3 feet=padPos+new Vector3(-.49f,.01f,.44f);
                camera.position=padPos+new Vector3(1.01f,.79f,1.03f);
                camera.LookAt(padPos+Vector3.up*.17f);
                if(!economy.PlacePad(id,0,Mathf.RoundToInt(padPos.x*100),26,Mathf.RoundToInt(padPos.z*100),0))
                    throw new InvalidOperationException("Thermopresse kann nicht andocken.");
                digView.SampleClock=0;
                ShowEvent(id,Act.PlacePad,0,feet);
                yield return CaptureSequence(Path.Combine(room,"Pad-Andocken"),18,(i,t)=>digView.SampleClock=t*DigSiteView.DockSeconds);
                var press=digView.transform.Find("Thermopresse 1");
                if(!press.gameObject.activeInHierarchy || (press.position-padPos).sqrMagnitude>.0004f)
                    throw new InvalidOperationException("Aufgesetzte Presse schwebt über der Wachsfläche.");
                var drawer=economy.Pads[0];
                int sample=0;
                yield return CaptureSequence(Path.Combine(room,"Pad-Arbeit"),13,(i,t)=>{
                    digView.SampleClock=1+t*.5f;
                    if(i%6!=0) return;
                    var cut=CutPad(field,drawer,ref sample,180,economy.PadHardness,ClearWorkDistance);
                    if(cut.MilliWu>0) economy.CreditPad(0,cut.Material,cut.MilliWu);
                    digView.SetPad(0,true,PadFoot(drawer),Vector3.up,1,(float)drawer.Stored/economy.PadCapacity);
                });
                int stored=drawer.Stored;
                if(stored<=0 || economy.PackPad(id,0) || economy.CollectPad(id,0)!=stored)
                    throw new InvalidOperationException("Pressladung im Betrieb ungültig.");
                digView.SampleClock=2;
                ShowEvent(id,Act.CollectPad,0,feet);
                yield return CaptureSequence(Path.Combine(room,"Pad-Leeren"),18,(i,t)=>digView.SampleClock=2+t*DigSiteView.EmptySeconds);
                if(economy.CollectPad(id,0)!=0 || !economy.PackPad(id,0))
                    throw new InvalidOperationException("Leere Presse kann nicht gepackt werden.");
                digView.SampleClock=3;
                ShowEvent(id,Act.PackPad,0,feet);
                yield return CaptureSequence(Path.Combine(room,"Pad-Einpacken"),16,(i,t)=>digView.SampleClock=3+t*(DigSiteView.FoldSeconds+.001f));
                if(press.gameObject.activeInHierarchy || economy.Get(id).Inventory!=stored)
                    throw new InvalidOperationException("Presse nach Einpacken sichtbar oder Ausbeute verändert.");
                report.AppendLine("Funddeckel und Markenaufstieg 33 Bilder. Presse beim Andocken, Arbeiten, Leeren und Einpacken 65 Bilder. Einmalig "+stored+" milliWU übergeben, Packversuch mit Ladung abgelehnt.");
            }
            finally
            {
                rig.Eye.fieldOfView=previousFov;
                economy=original; digView.SampleClock=null;
                digView.Bind(site,digSite); digView.Refresh(economy.Found);
                if(hand) hand.gameObject.SetActive(showHand);
            }
        }

        IEnumerator LaunchEffectFrames(string dir,StringBuilder report)
        {
            var ship=digView.transform.Find("Bergungsschiff");
            var plumes=ship.Find("Ionentriebwerke");
            var wake=plumes.GetComponentInChildren<LineRenderer>(true);
            int wakeSamples=0;
            yield return CaptureSequence(Path.Combine(dir,"Welt","Bergungsstart"),217,(i,t)=>{
                SetGalleryCamera(t);
                if(wake.enabled && wake.gameObject.activeInHierarchy && wake.startWidth>.015f) wakeSamples++;
            });
            if(wakeSamples<26 || plumes.gameObject.activeSelf)
                throw new InvalidOperationException("Startwind oder Ausglühen fehlt.");
            digView.EndLaunch(); digView.BeginLaunch();
            report.AppendLine("Bergungsstart über neun Sekunden mit allen 217 Bildern bei 24 Hz einschließlich Endlage, aktive Kondensstreifen in "+wakeSamples+" Bildern. Triebwerke nach dem Abklingen aus.");
        }
    }
}
