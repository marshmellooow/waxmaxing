using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator PourFrames(string dir,StringBuilder report)
        {
            if(!playing || !owner || networked || economy==null) throw new InvalidOperationException("Die Einwurfprüfung braucht eine lokale Soloschicht.");
            var account=economy.Get(net.LocalPlayerId);
            int carried=account.Inventory, queued=economy.Queued;
            if(carried<=0 || economy.BufferCapacity-queued<carried) throw new InvalidOperationException("Keine vollständige Testladung für den Ofen.");
            var camera=rig.Eye.transform;
            var body=rig.GetComponent<CharacterController>(); bool controllerWasEnabled=body.enabled;
            Vector3 feet=rig.transform.position,eye=camera.localPosition;
            Quaternion facing=rig.transform.rotation,aim=camera.localRotation;
            float speed=Time.timeScale,frameStep=Time.captureDeltaTime;
            string hint=context,priorNotice=notice; float priorExpiry=noticeUntil;
            bool hideHud=galleryCloseup;
            int impacts=0; Action landed=()=>impacts++;
            site.WaxLanded+=landed;
            var folder=Path.Combine(dir,"Ofenfolge"); Directory.CreateDirectory(folder);
            try
            {
                var furnace=Workshop.Furnace;
                var spot=new Vector3(furnace.x+.18f,.08f,furnace.z+1.82f);
                body.enabled=false;
                rig.transform.SetPositionAndRotation(spot,Quaternion.LookRotation(new Vector3(furnace.x-spot.x,0,furnace.z-spot.z)));
                camera.localPosition=new Vector3(0,1.52f,0);
                camera.LookAt(furnace+Vector3.up*.38f);
                context="Wachs einwerfen"; galleryCloseup=false; noticeUntil=0;
                Time.captureDeltaTime=1f/30f;
                Time.timeScale=1;
                Color32[] before=null,loaded=null;
                yield return CaptureFrame(folder,"00-Ofen-bereit.png",pixels=>before=pixels);
                Send(Act.Deposit);
                if(account.Inventory!=0 || economy.Queued!=queued+carried)
                    throw new InvalidOperationException("Die bestätigte Ofenabgabe hat eine abweichende Menge.");
                // Shift.Update is disabled by the gallery. Reflect the real queue in the model.
                sound.SetFurnace(true);
                site.FurnaceActivity(true,(float)economy.Queued/economy.BufferCapacity,
                    economy.Has(economy.HostId,Domain.UpgradeId.FurnaceBuffer1),economy.FurnaceYieldPercent>100);
                var ladle=camera.Find("Gießhand");
                var sparks=site.transform.Find("Feuerraum und Schmelzbad/Aufsteigende Glutfunken").GetComponent<ParticleSystem>();
                if(!ladle || !ladle.gameObject.activeSelf) throw new InvalidOperationException("Einwurfkelle fehlt an der Hand.");
                float start=Time.time;
                var end=new WaitForEndOfFrame();
                int peak=0;
                string[] names={"01-Anheben","02-Anheben","03-Kelle-gefuellt","04-Kippen","05-Loesen","06-Flug","07-Flug",
                    "08-Einschlag","09-Flamme-und-Funken","10-Ringwelle","11-Nachglut","12-Nachglut","13-Ausklang","14-Ausklang"};
                for(int i=0;i<names.Length;i++)
                {
                    float target=(i+1)*.09f;
                    while(Time.time-start<target) yield return end;
                    Time.timeScale=0;
                    peak=Math.Max(peak,sparks.particleCount);
                    int index=i;
                    yield return CaptureFrame(folder,names[i]+".png",pixels=>{ if(index==2) loaded=pixels; });
                    Time.timeScale=1;
                }
                int changed=0;
                for(int y=94;y<430;y+=2) for(int x=290;x<670;x+=2)
                {
                    int pixel=y*Screen.width+x;
                    if(PixelDistance(before[pixel],loaded[pixel])>34) changed++;
                }
                if(changed<150 || peak==0 || impacts!=1 || ladle.gameObject.activeSelf)
                    throw new InvalidOperationException($"Einwurf nicht bestätigt: {changed} Bildpunkte, {peak} Funken, {impacts} Einschläge, Kelle {ladle.gameObject.activeSelf}.");
                int after=economy.Queued;
                Send(Act.Deposit);
                float wait=Time.time+1.1f;
                while(Time.time<wait) yield return end;
                if(economy.Queued!=after || impacts!=1 || sparks.particleCount!=0 || ladle.gameObject.activeSelf)
                    throw new InvalidOperationException("Der leere Einwurf hat Wachs oder einen zweiten Effekt erzeugt.");
                report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "Ofenfolge: {0:F3} WU einmal bestätigt, 1 Aufschlag, bis zu {1} Glutfunken. Bei 0,27 s änderten sich {2} Stichproben im Kellenbereich. Vorher, Flug, Feuer und Ausklang bei 1,26 s fotografiert. Leerversuch nach Ausklang ohne Mengenänderung und Effekt.",
                    carried/1000d,peak,changed));
            }
            finally
            {
                site.WaxLanded-=landed; site.StopFurnace(); sound.SetFurnace(false);
                Time.timeScale=speed; Time.captureDeltaTime=frameStep;
                rig.transform.SetPositionAndRotation(feet,facing); camera.SetLocalPositionAndRotation(eye,aim);
                body.enabled=controllerWasEnabled;
                galleryCloseup=hideHud; context=hint; notice=priorNotice; noticeUntil=priorExpiry;
            }
        }
    }
}
