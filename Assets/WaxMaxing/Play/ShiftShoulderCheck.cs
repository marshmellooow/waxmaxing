using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator ShoulderFrames(string dir,StringBuilder report)
        {
            UnityEngine.Random.InitState(80241);
            showFps=false;
            yield return StartQuarryCheck();
            surface.Flush(); teachPlayer=false;
            var eye=rig.Eye.transform;
            var hand=eye.Find("Werkzeughand");
            var me=economy.Get(net.LocalPlayerId);
            var controller=rig.GetComponent<CharacterController>(); controller.enabled=false;
            var original=eye.localPosition;
            eye.localRotation=Quaternion.identity;
            ToggleShoulder();
            yield return new WaitForSecondsRealtime(.55f);
            yield return GalleryFrame(dir,"01-Schulter.png",report);
            if(!shoulderShown || !localBody.Model.activeInHierarchy || hand.gameObject.activeInHierarchy)
                throw new InvalidDataException("Schulteransicht beim Start fehlt.");
            float foot=rig.Eye.WorldToViewportPoint(rig.transform.position).y;
            if(foot<.042f || foot>.19f) throw new InvalidDataException("Standfläche liegt außerhalb des Bildes "+foot);
            var lateral=Vector3.Dot(eye.position-rig.transform.position,eye.right);
            leftShoulder=true; largeSight=true;
            yield return new WaitForSecondsRealtime(.26f);
            yield return GalleryFrame(dir,"01-Links.png",report);
            if(lateral<.67f || Vector3.Dot(eye.position-rig.transform.position,eye.right)>-.67f)
                throw new InvalidDataException("Schulterseite unverändert.");
            leftShoulder=false; largeSight=false;
            rig.transform.SetPositionAndRotation(new Vector3(5,.04f,-.46f),Quaternion.identity);
            ReturnToEye(); eye.LookAt(new Vector3(5,-.03f,.77f));
            var p=eye.position; var aim=eye.forward;
            if(!field.Probe(new WaxPoint(p.x,p.y,p.z),new WaxPoint(aim.x,aim.y,aim.z),
                0,me.Hardness(0),0,ClearWorkDistance,out var sample,out _,out bool ok,out _) || !ok)
                throw new InvalidDataException("Wachskante fehlt.");
            yield return new WaitForSecondsRealtime(.24f);
            yield return GalleryFrame(dir,"02-Ziel.png",report);
            float cx=canvasW*.5f,cy=canvasH*.5f;
            ProjectShoulderSight(me,ref cx,ref cy);
            var ray=rig.Eye.ViewportPointToRay(new Vector3(cx/canvasW,1-cy/canvasH,0));
            float miss=Vector3.Cross(ray.direction,new Vector3(sample.X,sample.Y,sample.Z)-ray.origin).magnitude;
            if(!shoulderShown || miss>.008f || Vector3.Angle(aim,eye.forward)>.02f)
                throw new InvalidDataException("Abweichende Blickrichtung "+miss);
            int before=field.Revision;
            Send(Act.Cut,0);
            if(me.Inventory<=0 || field.Revision!=before+1) throw new InvalidDataException("Schulterschnitt blieb ohne Wirkung.");
            yield return new WaitForSecondsRealtime(.081f);
            yield return GalleryFrame(dir,"03-Schnitt.png",report);
            ToggleShoulder(); ReturnToEye();
            if(!hand.gameObject.activeInHierarchy || shoulderShown || (eye.localPosition-original).magnitude>.001f)
                throw new InvalidDataException("Werkzeughand nicht wiederhergestellt.");
            rig.transform.SetPositionAndRotation(new Vector3(5,.04f,-3.52f),Quaternion.Euler(0,180,0));
            eye.LookAt(Workshop.Furnace+Vector3.up*.29f);
            ToggleShoulder();
            yield return new WaitForSecondsRealtime(.5f);
            Send(Act.Deposit);
            yield return new WaitForSecondsRealtime(.236f);
            yield return GalleryFrame(dir,"04-Kessel.png",report);
            var ladle=localBody.Hand.Find("Ladle");
            if(!shoulderShown || me.Inventory!=0 || localBody.Tool.gameObject.activeSelf || !ladle ||
                !ladle.gameObject.activeInHierarchy) throw new InvalidDataException("Abgabe mit Schulterkamera fehlgeschlagen.");
            var block=new GameObject("Testwand") {layer=8};
            block.transform.position=rig.transform.position+Vector3.up*1.65f+Vector3.forward*.81f;
            block.AddComponent<BoxCollider>().size=new Vector3(6,4,.34f);
            Physics.SyncTransforms();
            yield return new WaitForSecondsRealtime(.14f);
            if(shoulderShown || !hand.gameObject.activeInHierarchy) throw new InvalidDataException("Kamera dringt durch die Wand.");
            block.SetActive(false); Destroy(block);
            yield return new WaitForSecondsRealtime(.56f);
            if(!shoulderShown) throw new InvalidDataException("Kein Wiederausfahren der Kamera.");
            if(!localBody.Tool.gameObject.activeSelf || ladle.gameObject.activeSelf)
                throw new InvalidDataException("Werkzeug nach Einwurf nicht wieder in der Hand.");
            ToggleOrders();
            if(shoulderShown || eyeOffset) throw new InvalidDataException("Aktiver Ausleger im Buch.");
            ToggleOrders();
            yield return new WaitForSecondsRealtime(.46f);
            if(!shoulderShown) throw new InvalidDataException("Kamera nach Menü verloren.");
            // A step only the right boot can reach. Neither the controller nor the camera may climb it.
            var actor=localBody.Model.transform;
            var stair=new GameObject("Prüfstufe") {layer=8};
            stair.transform.SetPositionAndRotation(actor.TransformPoint(new Vector3(.136f,.039f,0)),actor.rotation);
            stair.AddComponent<BoxCollider>().size=new Vector3(.18f,.18f,.42f);
            Physics.SyncTransforms();
            int bag=me.Cargo[0];
            me.Cargo[0]=me.Capacity;
            yield return new WaitForSecondsRealtime(.6f);
            var bones=actor.GetComponentInChildren<SkinnedMeshRenderer>().bones;
            float rise=Array.Find(bones,b=>b.name=="FootRight").position.y-Array.Find(bones,b=>b.name=="FootLeft").position.y;
            yield return GalleryFrame(dir,"05-Stufe.png",report);
            if(Mathf.Abs(rise-.169f)>.025f) throw new InvalidDataException("Die Stiefel treffen die Stufe nicht. Differenz "+rise);
            var holder=localBody.Stride.PackMount;
            var cache=holder.Find("WaxChurn/WaxCache");
            if(!cache || !cache.gameObject.activeInHierarchy || cache.localPosition.y<.25f)
                throw new InvalidDataException("Die volle Tasche ist nicht sichtbar.");
            me.Cargo[0]=bag;
            stair.SetActive(false); Destroy(stair);
            yield return new WaitForSecondsRealtime(.52f);
            if(cache.gameObject.activeInHierarchy) throw new InvalidDataException("Die leere Tasche zeigt noch Ladung.");
            report.AppendLine("Stufenhöhe der beiden Stiefel "+(100*rise).ToString("F1",WorkshopCulture)+" cm. Leere und volle Wachstasche.");
            report.AppendLine("Schulterkamera, Schnitt, Abgabe, Wandabstand, Menü und Rückkehr zur Werkzeughand. Zielabweichung "+
                (miss*1000).ToString("F2",WorkshopCulture)+" mm.");
            EndSession();
        }
    }
}
