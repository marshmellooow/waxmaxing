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
        bool motionCheck;

        IEnumerator MotionFrames(string folder,StringBuilder report)
        {
            StartOwner();
            if(!owner || !playing) throw new InvalidOperationException("Effektprüfung braucht eine spielbare Soloschicht.");
            yield return UnlockEffectsFrames(folder,report);
            OpenWardrobe(Page.Game);
            float originalStep=Time.captureDeltaTime;
            try
            {
                Time.captureDeltaTime=1f/24;
                for(int body=0;body<2;body++)
                {
                    FitModel(body==0?WorkerLook.Default:new WorkerLook(1,2,4,2));
                    TurnLook(13);
                    yield return CaptureSequence(Path.Combine(folder,body==0?"Anprobe":"Anprobe-Frau"),49,(i,t)=>{
                        if(i==2) { wantedYaw+=25; walkingPreview=true; }
                        if(i==12) closeup=true;
                        if(i==28) { closeup=false; wantedYaw-=25; walkingPreview=false; }
                    });
                    if(zoomBlend!=0 || previewGait!=0 || Mathf.Abs(Mathf.DeltaAngle(mannequinYaw,13))>.05f)
                        throw new InvalidDataException("Anprobe hat die Ausgangsstellung nicht erreicht.");
                }
                report.AppendLine("Beide Körpermodelle durchliefen Drehen, Gehen, Porträtfahrt und Rückkehr zur Ganzfigur in je 49 Bildern.");
            }
            finally { Time.captureDeltaTime=originalStep; CloseWardrobe(); }
            yield return FoundryMotionFrames(folder,report);
            yield return HandEffectsFrames(folder,report);
            EndSession();
            context=""; noticeUntil=0;
        }

        IEnumerator FoundryMotionFrames(string folder,StringBuilder report)
        {
            string id=net.LocalPlayerId;
            var account=economy.Get(id);
            var body=rig.GetComponent<CharacterController>();
            var camera=rig.Eye.transform;
            float step=Time.captureDeltaTime;
            int impacts=0;
            Action landing=()=>impacts++;
            site.WaxLanded+=landing;
            try
            {
                Time.captureDeltaTime=1f/24;
                body.enabled=false;
                var furnace=Workshop.Furnace;
                var feet=new Vector3(furnace.x+.18f,.08f,furnace.z+1.82f);
                rig.transform.SetPositionAndRotation(feet,Quaternion.Euler(0,180,0));
                camera.localPosition=Vector3.up*1.52f;
                camera.LookAt(furnace+Vector3.up*.38f);
                int load=Math.Min(16000,economy.Free(id));
                if(load<=0 || economy.Queued!=0) throw new InvalidDataException("Ungültige Ausgangsladung.");
                economy.CreditWax(id,0,load);
                int cargo=account.Inventory;
                var heat=site.transform.Find("Feuerraum und Schmelzbad").GetComponent<MeshRenderer>().sharedMaterial;
                var sparks=site.transform.Find("Feuerraum und Schmelzbad/Aufsteigende Glutfunken").GetComponent<ParticleSystem>();
                Send(Act.Deposit);
                if(economy.Queued!=cargo || account.Inventory!=0) throw new InvalidDataException("Abgabe fehlt.");
                site.FurnaceActivity(true,(float)cargo/economy.BufferCapacity,false,false);
                int peak=0;
                yield return CaptureSequence(Path.Combine(folder,"Kesselguss"),39,(i,t)=>peak=Math.Max(peak,sparks.particleCount));
                Send(Act.Deposit);
                if(impacts!=1 || peak==0 || economy.Queued!=cargo || rig.Eye.transform.Find("Gießhand").gameObject.activeSelf)
                    throw new InvalidDataException("Abgabefolge oder Leerversuch fehlerhaft.");

                if(!economy.Claim(id,651,FindKind.Boost)) throw new InvalidDataException("Schmelzladung fehlt.");
                long moneyBefore=account.Money;
                Send(Act.Boost);
                if(economy.BoostRemainingMs<=0) throw new InvalidDataException("Boost wurde nicht bestätigt.");
                yield return CaptureSequence(Path.Combine(folder,"Schmelzschub"),34,(i,t)=>{
                    TickWorkshop(42);
                    site.FurnaceActivity(economy.Queued>0,(float)economy.Queued/economy.BufferCapacity,false,false,economy.BoostRemainingMs>0);
                });
                if(heat.GetFloat("_Heat")<=1 || account.Money<=moneyBefore || minted<=0)
                    throw new InvalidDataException("Ofenzug oder Rückmeldung der Münzgutschrift fehlt.");

                rig.ResetToDeck(); body.enabled=false;
                var markTarget=new Vector3(3.6f,-.02f,1.24f);
                camera.LookAt(markTarget);
                Send(Act.Ping);
                var pin=site.transform.Find("Arbeitsmarkierung");
                if(!pin || !pin.gameObject.activeSelf || (markTarget-pin.position).sqrMagnitude>.12f)
                    throw new InvalidDataException("Arbeitsmarke fehlt am Trefferpunkt.");
                var fixedAt=pin.position;
                camera.position=fixedAt+new Vector3(.86f,.9f,-1.22f);
                camera.LookAt(fixedAt+Vector3.up*.24f);
                galleryCloseup=true;
                yield return CaptureSequence(Path.Combine(folder,"Arbeitsmarke"),99,(i,t)=>{});
                if(pin.gameObject.activeSelf) throw new InvalidDataException("Die Arbeitsmarke blieb nach Schichtzeit stehen.");
                report.AppendLine($"Ofen: {cargo/1000f:0.##} WU, ein bestätigter Einschlag, bis zu {peak} Funken, kein zweiter Einwurf bei leerem Gepäck. Boost mit höherem Ofenzug und persönlicher Münzquittung. Treffermarke gesetzt und nach vier Sekunden eingezogen.");
            }
            finally
            {
                site.WaxLanded-=landing; Time.captureDeltaTime=step;
                galleryCloseup=false; site.StopFurnace(); body.enabled=true; rig.ResetToDeck();
                camera.localPosition=new Vector3(0,1.52f,0); noticeUntil=0;
            }
        }
    }
}
