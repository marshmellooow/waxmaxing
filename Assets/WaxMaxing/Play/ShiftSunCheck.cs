using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator SunFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            string id=net.LocalPlayerId;
            for(int i=0;i<3;i++) VerifyShift(economy.CatchCurl(id,id),"Goldspan");
            teachPlayer=false;
            rig.GetComponent<CharacterController>().enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(6.7f,.03f,-.27f),Quaternion.identity);
            Transform cam=rig.Eye.transform;
            cam.localPosition=Vector3.up*1.52f;
            GoldFrame();
            yield return null;
            StartMirror();
            var me=economy.Get(id);
            for(int i=0;i<Economy.RushLength-1;i++)
            {
                cam.LookAt(new Vector3(5.83f+(i%5)*.331f,-.014f,.49f+.32f*(i/5)));
                Send(Act.Cut,0); GoldFrame();
                yield return new WaitForSecondsRealtime(.137f);
            }
            VerifyShift(me.GoldenCuts==1 && me.Inventory>0 && sunYield==0,"Letzter Goldschnitt steht aus");
            int before=me.Inventory;
            CheckMirror(report,false);
            EndSession();
            yield return StartQuarryCheck();
            me=economy.Get(id); teachPlayer=false;
            VerifyShift(me.GoldenCuts==1 && me.Inventory==before,"Goldrausch nach Rückkehr");
            rig.GetComponent<CharacterController>().enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(12.13f,.06f,-.16f),Quaternion.identity);
            cam.localPosition=Vector3.up*1.52f;
            cam.LookAt(cam.position+Vector3.up+Vector3.forward);
            Send(Act.Cut,0);
            VerifyShift(me.GoldenCuts==1 && sunYield==0,"Fehlschnitt");
            yield return new WaitForSecondsRealtime(.15f);
            StartMirror();
            noticeUntil=0;
            cam.LookAt(new Vector3(12.13f,0,1.25f));
            GoldFrame();
            yield return GalleryFrame(dir,"01-Aufgeladen.png",report);
            int revision=field.Revision;
            Send(Act.Cut,0);
            GoldFrame(); surface.Flush();
            VerifyShift(me.GoldenCuts==0 && me.Inventory==before+sunYield && sunYield>900 &&
                field.Revision==revision+1 && garden.SunPieces>=4,"Sonnenbruch "+sunYield+" / "+garden.SunPieces);
            int one=sunYield;
            int shapes=garden.SunPieces;
            yield return new WaitForSecondsRealtime(.16f);
            yield return GalleryFrame(dir,"02-Waben.png",report);
            yield return new WaitForSecondsRealtime(.19f);
            yield return GalleryFrame(dir,"03-Sonnenbruch.png",report);
            yield return new WaitForSecondsRealtime(.23f);
            yield return GalleryFrame(dir,"04-Zurueck.png",report);
            cam.LookAt(new Vector3(12.97f,0,.68f));
            int carried=me.Inventory;
            Send(Act.Cut,0); GoldFrame();
            VerifyShift(me.Inventory-carried==100 && sunYield==one,"Regulärer Folgeschnitt");
            CheckMirror(report,false);
            report.AppendLine("Drei Goldspäne, 15 echte Kontakte, Rückkehr mit einem verbleibenden Goldschnitt und Fehlschlag ohne Verbrauch. Sonnenbruch mit "+
                shapes+" Waben und "+one+" mWU. Der nächste Treffer trägt wieder 100 mWU ab.");
            EndSession();
        }
    }
}
