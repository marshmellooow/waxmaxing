using System.Collections;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator LetteringFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            yield return null;
            for(int i=0;i<16;i++)
            {
                var ink=WaxLettering.Texture((WaxLabel)i);
                VerifyShift(ink && ink.width>=512 && ink.height==ink.width,"Fehlende Beschriftung "+i);
            }
            galleryCloseup=true;
            teachPlayer=false;
            rig.ShowHands(false);
            rig.GetComponent<CharacterController>().enabled=false;
            var eye=rig.Eye;
            var was=eye.fieldOfView;
            var here=rig.transform.position;
            eye.fieldOfView=55;
            yield return QuarryShot(dir,"01-Giesshof.png",new Vector3(3.47f,1.58f,1.125f),new Vector3(3.85f,2.49f,-4.58f),report);
            yield return QuarryShot(dir,"02-Schmelzofen.png",new Vector3(4.27f,1.62f,-2.36f),new Vector3(4.75f,1.31f,-4.89f),report);
            yield return QuarryShot(dir,"03-Werkbank.png",new Vector3(2.27f,1.55f,-1.38f),new Vector3(1.48f,1.73f,-4.72f),report);
            yield return QuarryShot(dir,"04-Verladung.png",new Vector3(12.81f,1.46f,-1.4f),new Vector3(12,1.545f,-5.27f),report);
            yield return QuarryShot(dir,"05-Spielhalle.png",new Vector3(6.07f,1.49f,-2.56f),new Vector3(6.81f,1.76f,-4.48f),report);
            var west=GameObject.Find(WaxLabel.West04.ToString());
            VerifyShift(west,"Westabstieg ohne Schriftzug.");
            var p=west.transform.position;
            yield return QuarryShot(dir,"06-West.png",p+new Vector3(-.2f,-.2f,-2.02f),p,report);
            radio.Tune(0,false);
            var dial=WorkshopReceiver.Place+new Vector3(0,1.205f,.23f);
            yield return QuarryShot(dir,"07-Werksradio.png",dial+new Vector3(-.18f,.09f,1.04f),dial,report);
            galleryCloseup=false; rig.ShowHands(true); eye.fieldOfView=was;
            rig.transform.position=new Vector3(4.53f,0,-3.415f);
            rig.Eye.transform.position=rig.transform.position+Vector3.up*1.52f;
            rig.Eye.transform.LookAt(new Vector3(4.72f,1.13f,-4.81f));
            economy.CreditWax(net.LocalPlayerId,0,15850);
            yield return GalleryFrame(dir,"08-Abgabe.png",report);
            rig.transform.position=here;
            rig.GetComponent<CharacterController>().enabled=true;
            rig.ResetToDeck();
            report.AppendLine("Vier Schrifttafeln mit 16 Aufdrucken geladen. Gießhof, Ofen, Werkbank, Verladung, Spielhalle, Westabstieg, Sender und Abgabe aus der 3D-Szene.");
            EndSession();
        }
    }
}
