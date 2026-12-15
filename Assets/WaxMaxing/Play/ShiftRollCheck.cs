using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator RollFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            if(!proofTarget || !GoldEnabled) throw new InvalidDataException("Rollschnitt braucht eine gerenderte Schicht.");
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            var me=economy.Get(id);
            var controller=rig.GetComponent<CharacterController>(); controller.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(8,.03f,-.21f),Quaternion.identity);
            var cam=rig.Eye.transform;
            cam.localPosition=Vector3.up*1.52f;
            cam.LookAt(new Vector3(7.7f,0,.51f));
            StartMirror();
            // First unlock a standard fan through a series of real strokes.
            for(int i=0;i<36 && me.Momentum<100;i++)
            {
                cam.LookAt(new Vector3(8+Mathf.Sin(i*.51f)*1.12f,0,.51f));
                Send(Act.Cut,0);
                GoldFrame();
                yield return new WaitForSeconds(.118f);
            }
            if(RollReady || me.Momentum!=100) throw new InvalidDataException("Vor dem ersten Fächer darf kein Rollschnitt ausgelöst werden.");
            cam.LookAt(new Vector3(8,0,.76f));
            int before=me.Inventory;
            Send(Act.Fan,0);
            int usual=me.Inventory-before;
            if(usual<=0 || economy.Sweeps!=1) throw new InvalidDataException("Fächer im Vorlauf fehlgeschlagen.");
            for(int i=0;i<12;i++) { GoldFrame(); yield return null; }

            int step=0;
            while((me.Momentum<100 || !RollReady) && step<43)
            {
                float dx=Mathf.PingPong(step*.321f,2.52f)-1.26f;
                cam.LookAt(new Vector3(8+dx,0,1.614f+step*.024f));
                Send(Act.Cut,0);
                for(int f=0;f<4;f++) { GoldFrame(); yield return null; }
                if(step==4) yield return GalleryFrame(dir,"01-Anrollen.png",report);
                step++;
            }
            if(!RollReady || me.Momentum!=100 || !mill || mill.Visible<1) throw new InvalidDataException("Wachsrolle ohne Ladung. "+me.Momentum+" / "+localBand);
            surface.Flush();
            yield return GalleryFrame(dir,"02-Rollschnitt.png",report);
            var origin=cam.position;
            var rotation=cam.rotation;
            galleryCloseup=true; rig.ShowHands(false);
            var wax=previousCut[id].Position;
            cam.position=wax+new Vector3(.35f,.48f,-.51f);
            cam.LookAt(wax+Vector3.up*.121f);
            yield return GalleryFrame(dir,"03-Span.png",report);
            cam.SetPositionAndRotation(origin,rotation);
            galleryCloseup=false; rig.ShowHands(true);
            SetPage(Page.Pause);
            float freeze=rollClock;
            for(int f=0;f<12;f++) { GoldFrame(); yield return null; }
            if(freeze!=rollClock || !RollReady) throw new InvalidDataException("Die Solopause muss das Rollen anhalten.");
            SetPage(Page.Game);
            cam.LookAt(cam.position+Vector3.up);
            Send(Act.Fan,0);
            if(!RollReady || me.Momentum!=100) throw new InvalidDataException("Fehlschnitt entlädt die Rolle.");
            noticeUntil=0;
            before=me.Inventory;
            int revision=field.Revision;
            long actual=economy.Extracted(0);
            cam.LookAt(new Vector3(8,0,1.32f));
            TryFan();
            for(int frame=0;frame<32 && economy.Sweeps==1;frame++) { GoldFrame(); yield return null; }
            if(RollReady || me.Momentum==100 || previousCut[id].Roll!=0 || economy.Sweeps!=2 ||
               field.Revision!=revision+1 || me.Inventory-before<=usual || me.Inventory-before!=economy.Extracted(0)-actual)
                throw new InvalidDataException("Falsche Bilanz. Vorher "+before+" jetzt "+me.Inventory+" normal "+usual+" / "+economy.Sweeps);
            surface.Flush();
            for(int frame=0;frame<5;frame++) { GoldFrame(); yield return null; }
            yield return GalleryFrame(dir,"04-Ablösen.png",report);
            if(mill.Visible==0) throw new InvalidDataException("Ablösebewegung fehlt.");
            for(int frame=0;frame<40;frame++) { GoldFrame(); yield return null; }
            if(mill.Visible>0) throw new InvalidDataException("Wachsrollen blieben im Revier liegen.");
            CheckMirror(report,true);
            report.AppendLine("Handklinge "+usual+" mWU Fächer und "+(me.Inventory-before)+" mWU Rollschnitt. "+step+" Züge. Eine Revision, exakte Gutschrift. Pause und Fehlversuch behielten die Rolle.");
        }
    }
}
