using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator MeltFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            var me=economy.Get(id);
            for(int i=0;i<3001;i++)
            {
                economy.CreditWax(id,i<25?1:i<425?2:0,economy.Free(id));
                economy.Deposit(id); economy.Tick(20000);
            }
            foreach(var offer in ShopCatalog.All)
                if(offer.MinimumStage<6 && offer.RequiredPhase<=4) economy.Buy(id,offer.Id);
            var controller=rig.GetComponent<CharacterController>(); controller.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(9,.03f,-.21f),Quaternion.identity);
            Transform eye=rig.Eye.transform;
            eye.localPosition=Vector3.up*1.52f;
            void Aim(float x,float z) { ReturnToEye(); eye.LookAt(new Vector3(x,0,z)); }
            Aim(9,1.48f);
            GoldFrame();
            int peak=0;
            StartMirror();
            int before=me.Inventory;
            for(int i=0;i<2;i++)
            {
                int tool=i+4;
                Equip(tool);
                yield return new WaitForSecondsRealtime(.63f);
                VerifyShift(rig.EquippedGrip(tool) && me.ToolTier>=tool,"Werkzeugwechsel "+tool);
                for(int j=0;j<12;j++)
                {
                    Aim(7.61f+j*.244f,.91f+i*1.16f);
                    Send(Act.Cut,tool); GoldFrame();
                    yield return new WaitForSecondsRealtime(.114f);
                    VerifyShift(melt && melt.Visible>0 && melt.Visible<=18,"Schmelzfäden "+tool+" / "+j);
                    peak=Mathf.Max(peak,melt.Visible);
                    if(j==6) yield return GalleryFrame(dir,i==0?"01-Heissklinge.png":"02-Schmelzwachs.png",report);
                }
            }
            int collected=me.Inventory-before;
            VerifyShift(collected>0,"Kein geschmolzenes Wachs");
            yield return new WaitForSecondsRealtime(.683f);
            VerifyShift(melt.Visible==0 && !melt.enabled,"Nicht ausgeblendetes Schmelzwachs");
            ToggleShoulder();
            rig.transform.position=new Vector3(18,.03f,-.22f);
            Aim(17,1.6f);
            yield return new WaitForSecondsRealtime(.32f);
            VerifyShift(shoulderShown,"Schulterkamera fehlt");
            for(int j=0;j<8;j++)
            {
                Aim(17+j*.28f,1.41f);
                Send(Act.Cut,5); GoldFrame();
                yield return new WaitForSecondsRealtime(.128f);
            }
            VerifyShift(melt.Visible>0,"Schmelzwachs in Außenansicht fehlt");
            yield return GalleryFrame(dir,"03-Sammeln.png",report);
            ToggleShoulder();
            yield return new WaitForSecondsRealtime(.55f);
            sampledSteadyUi=true;
            int old=me.Inventory;
            Aim(18.14f,.46f);
            Send(Act.Cut,5); GoldFrame();
            yield return new WaitForSecondsRealtime(.16f);
            VerifyShift(melt.Visible==0 && old<me.Inventory,"Ruhige Effekte ändern den Ertrag");
            yield return GalleryFrame(dir,"04-Ruhig.png",report);
            sampledSteadyUi=null;
            CheckMirror(report,false);
            report.AppendLine("Heißklinge und Schmelzlanze · "+collected+" mWU · maximal "+peak+
                " Fäden in einem Zeichenaufruf. Wechsel, Schulterperspektive und ruhige Effekte geprüft.");
            EndSession();
        }
    }
}
