using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        // A blossom can sit on hard honeywax in a dune trough. Aim at a soft
        // lip in the same group, using the sight and the host's actual reach.
        bool AimForBloomGroup(int grove,PlayerAccount player)
        {
            var eye=rig.transform.position+Vector3.up*1.52f;
            var start=new WaxPoint(eye.x,eye.y,eye.z);
            for(int ring=0;ring<=3;ring++)
            for(int petal=0;petal<3;petal++)
            for(int step=0;step<(ring==0?1:8);step++)
            {
                var target=flowers[grove*3+(petal+1)%3];
                float angle=step*Mathf.PI/4;
                target+=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*ring*.23f;
                target.y=FindGround(target.x,target.z)-.04f;
                var dir=target-eye;
                if(!field.Probe(start,new WaxPoint(dir.x,dir.y,dir.z),0,player.Hardness(0),player.ReachBonus,
                    ClearWorkDistance,out var at,out _,out bool legal,out _) || !legal) continue;
                int bloom=ClosestBloom(new Vector3(at.X,at.Y,at.Z),.85f);
                if(bloom<0 || bloom/3!=grove) continue;
                rig.Eye.transform.LookAt(target);
                return true;
            }
            return false;
        }

        IEnumerator GoldFrames(string dir,StringBuilder report)
        {
            UnityEngine.Random.InitState(80241);
            showFps=false;
            yield return StartQuarryCheck();
            surface.Flush();
            if(!GoldEnabled || !garden) throw new InvalidDataException("Neues Revier ohne Bernsteinblüten.");
            var id=net.LocalPlayerId;
            var me=economy.Get(id);
            var camera=rig.Eye.transform;
            var hand=camera.Find("Werkzeughand");
            teachPlayer=false;
            yield return GalleryFrame(dir,"01-Ankunft.png",report);
            ToggleOrders();
            if(page!=Page.Orders) throw new InvalidDataException("Gussbuch blieb geschlossen.");
            yield return GalleryFrame(dir,"02-Gussbuch.png",report);
            leaf=BookPart.Map;
            yield return GalleryFrame(dir,"03-Revierkarte.png",report);
            leaf=BookPart.Orders; ToggleOrders();
            rig.ResetToDeck();
            var body=rig.GetComponent<CharacterController>(); body.enabled=false;
            rig.transform.SetPositionAndRotation(new Vector3(5,.04f,-.41f),Quaternion.identity);
            camera.localPosition=Vector3.up*1.52f;
            camera.LookAt(flowers[2]);
            yield return GalleryFrame(dir,"04-Bernsteinblueten.png",report);
            long prior=me.LastAction;
            Send(Act.Fan,0);
            if(me.LastAction!=prior+1 || field.Revision!=0 || economy.Sweeps!=0)
                throw new InvalidDataException("Fächerschnitt ohne Ladung.");
            // Hold the real hand input and sweep a succession of fresh, visible columns.
            rig.WorkInput(true,true);
            float start=Time.unscaledTime;
            while(me.Momentum<100 && Time.unscaledTime<start+12)
            {
                float t=Time.unscaledTime-start;
                camera.LookAt(new Vector3(5+Mathf.Sin(t*4.92f)*1.13f,-.03f,.42f+.08f*t));
                GoldFrame();
                yield return null;
            }
            rig.WorkInput(false,false);
            rig.CancelWork(); surface.Flush(); GoldFrame();
            if(me.Momentum!=100 || me.Inventory<=0) throw new InvalidDataException("Schwung blieb bei "+me.Momentum+".");
            int before=me.Inventory;
            report.AppendLine("Schwung nach "+(Time.unscaledTime-start).ToString("F2",WorkshopCulture)+" s, "+
                field.Revision+" Kontakten und "+before+" mWU.");
            camera.LookAt(flowers[1]);
            yield return GalleryFrame(dir,"05-Geladen.png",report);
            camera.LookAt(camera.position+Vector3.up+Vector3.forward);
            Send(Act.Fan,0);
            if(me.Momentum!=100 || me.Inventory!=before) throw new InvalidDataException("Schwungverlust beim Fehlschlag.");
            noticeUntil=0;
            camera.LookAt(flowers[1]);
            TryFan();
            float deadline=Time.unscaledTime+2;
            while(economy.Sweeps==0 && Time.unscaledTime<deadline) yield return null;
            surface.Flush(); GoldFrame();
            int gained=me.Inventory-before;
            if(gained<=0 || me.Momentum>=100 || economy.Sweeps!=1 || economy.Picked(0)!=7 || economy.Stamps<2)
                throw new InvalidDataException("Fehler im Fächerschnitt, Schwung "+me.Momentum+" / Blüten "+economy.Picked(0)+
                    " / Siegel "+economy.Stamps+" / Waren "+gained);
            yield return new WaitForSeconds(.09f);
            yield return GalleryFrame(dir,"06-Faecherschnitt.png",report);
            yield return new WaitForSeconds(.22f);
            yield return GalleryFrame(dir,"07-Ausloesen.png",report);
            var snap=ReadSnapshot(Capture(),out var ledger,out _,out var lateMarks);
            if(snap.Revision!=field.Revision || ledger.Sweeps!=1 || ledger.Picked(0)!=7 ||
                ledger.Get(id).Money!=me.Money || ledger.Get(id).Momentum!=me.Momentum)
                throw new InvalidDataException("Goldstand im Koop-Snapshot abweichend.");
            int curlSlot=MarkFor(id);
            if(curlSlot<0 || lateMarks.Length!=1 || lateMarks[0].Maker!=id ||
                (lateMarks[0].At-curls[curlSlot].At).magnitude>.012f) throw new InvalidDataException("Goldspan im Beitrittsstand fehlt");
            CurlFrame(.65f); camera.LookAt(curls[curlSlot].At);
            yield return GalleryFrame(dir,"07b-Goldspan.png",report);
            int wind=me.Momentum;
            Send(Act.Cut,0); GoldFrame();
            if(MarkFor(id)>=0 || me.Momentum<Mathf.Min(100,wind+Economy.SoloCatch))
                throw new InvalidDataException("Eigener Goldspan wurde nicht eingelöst: "+me.Momentum);
            yield return GalleryFrame(dir,"07c-Treffer.png",report);
            report.AppendLine("Goldspan im Beitrittsstand, echter Folgeschnitt und einmalige Gutschrift "+wind+" → "+me.Momentum+".");
            ToggleOrders(); Send(Act.Die,(int)MakerDie.Flywheel);
            if(me.Die!=MakerDie.Flywheel) throw new InvalidDataException("Schwungrad blieb gesperrt.");
            yield return GalleryFrame(dir,"08-Stempel.png",report);
            ToggleOrders();
            var total=me.Inventory;
            rig.transform.position=new Vector3(4.86f,.04f,-3.54f);
            camera.LookAt(Workshop.Furnace+Vector3.up*.39f); Send(Act.Deposit);
            site.FurnaceActivity(true,.53f,false,false);
            yield return new WaitForSeconds(.19f);
            yield return GalleryFrame(dir,"09-Abgabe.png",report);
            if(me.Inventory!=0 || economy.Queued!=total || economy.Delivered!=total)
                throw new InvalidDataException("Liefermenge im Gussbuch abweichend.");
            EndSession();
            yield return StartQuarryCheck();
            if(economy.Delivered!=total || economy.Picked(0)!=7 || economy.Get(id).Die!=MakerDie.Flywheel)
                throw new InvalidDataException("Spielstand verlor Gussbuch, Prägung oder Fund.");
            report.AppendLine("Fächer "+gained+" mWU, drei Blüten, "+economy.Stamps+" Stempel, Prägung und "+
                total+" mWU im Ofen nach Wiederaufnahme. Leerer und verfehlter Schnitt sowie Koop-Snapshot geprüft.");
            galleryCloseup=true; hand.gameObject.SetActive(false);
            yield return QuarryShot(dir,"10-Werkhof.png",new Vector3(11,3.8f,5.9f),new Vector3(5,.92f,-4),report);
            yield return QuarryShot(dir,"11-Revier.png",new Vector3(7,3.37f,1.3f),new Vector3(24,1,18),report);
            yield return QuarryShot(dir,"12-Werkbank.png",new Vector3(3.21f,1.45f,-2.61f),new Vector3(2.71f,1.14f,-5.7f),report);
            yield return QuarryShot(dir,"13-Muehlental.png",new Vector3(-6,2.2f,3.8f),new Vector3(-26,5,-4),report);
            if(!site.Airship || !site.DeliverySkip) throw new InvalidDataException("Talpost fehlt.");
            var origin=site.Airship.position;
            var carriage=site.DeliverySkip.position;
            yield return QuarryShot(dir,"15-Talpost.png",origin+new Vector3(3.2f,-1.69f,-14.5f),origin-Vector3.up*1.35f,report);
            yield return QuarryShot(dir,"16-Seilbahn.png",new Vector3(0,7,9),new Vector3(-7.3f,9,16),report);
            site.SampleDay=562f;
            yield return new WaitForSeconds(.16f);
            if(site.Sunset<.95f || origin==site.Airship.position || carriage==site.DeliverySkip.position)
                throw new InvalidDataException("Talpost oder Tageslicht steht still.");
            yield return QuarryShot(dir,"17-Abendlicht.png",new Vector3(16,3.8f,16),new Vector3(8,4,50),report);
            yield return QuarryShot(dir,"18-Feierabend.png",new Vector3(9,2,4.7f),new Vector3(5,2.1f,-4.78f),report);
            site.SampleDay=null;
            if(!guide || !guide.Body) throw new InvalidDataException("Posthummel fehlt.");
            var bee=guide.Body;
            yield return QuarryShot(dir,"19-Posthummel.png",bee.position+bee.forward*.604f+bee.right*.32f+Vector3.up*.112f,
                bee.position+Vector3.up*.027f,report);
            yield return QuarryShot(dir,"20-Verladung.png",new Vector3(12.82f,1.66f,-3.04f),new Vector3(12.1f,1.45f,-6.11f),report);
            galleryCloseup=false; noticeUntil=0; rig.Overview(false); rig.ResetToDeck();
            foreach(var look in new[]{WorkerLook.Default,new WorkerLook(1,2,3,1,2)})
            {
                OpenWardrobe(Page.Game); FitModel(look);
                sampledFittingClock=.6f; AnimateFitting();
                yield return GalleryFrame(dir,"13-Figur-"+(look.Body+1)+".png",report);
                closeup=true; FrameLook(); yield return GalleryFrame(dir,"14-Portraet-"+(look.Body+1)+".png",report);
                for(int hat=0;hat<WorkerLook.HatNames.Length;hat++)
                {
                    if(hat==look.Hat) continue;
                    var option=new WorkerLook(look.Body,look.Coat,look.Skin,look.Hair,hat);
                    if(!WorkerLook.TryUnpack(option.Packed,out var stored) || !stored.Equals(option)) throw new InvalidDataException("Helm stimmt nicht.");
                    FitModel(option); TurnLook(hat==3?0:18);
                    yield return GalleryFrame(dir,"21-Figur-"+(look.Body+1)+"-"+hat+".png",report);
                }
                CloseWardrobe();
            }
            rig.Overview(false); rig.ResetToDeck();
            body.enabled=false;
            me=economy.Get(id);
            int priorStamp=economy.Stamps;
            bool golden=false;
            foreach(int grove in new[]{1,6,7,2,-1})
            {
                // Some dune troughs expose hard honeywax and need a later tool.
                // Fill the last parcel on the open starter shelf.
                var target=grove<0 ? new Vector3(8,0,1.96f) : flowers[grove*3+1];
                rig.transform.SetPositionAndRotation(new Vector3(target.x,FindGround(target.x,target.z-1.5f)+.04f,target.z-1.5f),Quaternion.identity);
                camera.localPosition=Vector3.up*1.52f;
                float begin=Time.unscaledTime;
                while((me.Momentum<100 || grove<0 && me.Inventory<me.Capacity/2) && Time.unscaledTime<begin+(grove<0?18:8))
                {
                    float t=Time.unscaledTime-begin;
                    var touch=rig.transform.position+new Vector3(Mathf.Sin(t*4.85f)*1.13f,0,.47f+.06f*t);
                    touch.y=FindGround(touch.x,touch.z);
                    camera.LookAt(touch);
                    Send(Act.Cut,0); GoldFrame();
                    yield return new WaitForSeconds(.116f);
                }
                if(me.Momentum<100) throw new InvalidDataException("Schwung nach dem Laden blockiert. Gruppe "+
                    grove+", Fuß "+rig.transform.position+" / "+me.Momentum+" / "+me.Inventory+" / "+notice+" / "+me.LastAction+" / Werkzeug "+selected);
                if(economy.Stamps>=Economy.FreightStamps && me.Inventory>=me.Capacity/2) break;
                if(grove<0) throw new InvalidDataException("Stempel oder Versandmenge fehlen. "+economy.Stamps+" / "+me.Inventory);
                VerifyShift(AimForBloomGroup(grove,me),"Keine erreichbare Wachsfläche für Blütengruppe "+grove);
                Send(Act.Fan,0); GoldFrame();
                if(economy.Picked(grove)!=7) throw new InvalidDataException("Blütenreihe "+grove+" verfehlt. "+target+" / "+me.Momentum+" / "+me.Inventory+" / "+notice);
                int slot=MarkFor(id);
                if(!golden && slot>=0)
                {
                    yield return new WaitForSeconds(.265f);
                    camera.LookAt(curls[slot].At);
                    Send(Act.Cut,0); GoldFrame();
                    if(me.GoldenCuts==Economy.RushLength)
                    {
                        golden=true;
                        var stamp=ReadSnapshot(Capture(),out var rushLedger);
                        if(rushLedger.Get(id).GoldenCuts!=16 || stamp.Revision!=field.Revision)
                            throw new InvalidDataException("Goldrausch im Beitrittsstand fehlt.");
                        yield return new WaitForSeconds(.18f);
                        yield return GalleryFrame(dir,"21b-Goldrausch.png",report);
                        int carried=me.Inventory;
                        camera.LookAt(rig.transform.position+new Vector3(.435f,0,.91f));
                        Send(Act.Cut,0); GoldFrame();
                        int collected=me.Inventory-carried;
                        if(collected<=100 || collected>200 || me.GoldenCuts!=15)
                            throw new InvalidDataException("Goldrausch außerhalb der Schnittgrenzen. "+collected);
                        yield return new WaitForSeconds(.116f);
                        yield return GalleryFrame(dir,"21c-Spur.png",report);
                        report.AppendLine("Drei Goldspäne über den Speicherpunkt hinweg. Goldrausch mit "+collected+
                            " mWU Ertrag, 15 Schnitte übrig. Vollständiger Beitrittsstand.");
                    }
                }
                CurlFrame(CurlLife+.04f);
                if(MarkFor(id)>=0) throw new InvalidDataException("Abgelaufener Goldspan blieb aktiv.");
                yield return new WaitForSeconds(.28f);
            }
            camera.localRotation=Quaternion.identity; surface.Flush();
            if(!golden) throw new InvalidDataException("Dritter Goldspan fehlt, Stand "+economy.GoldThreads);
            if(economy.DispatchAmount(id)==0) throw new InvalidDataException("Keine passende Talpostladung.");
            yield return GalleryFrame(dir,"22-Talpost-bereit.png",report);
            int bag=me.Inventory,queued=economy.Queued;
            TryDispatch(me); GoldFrame();
            yield return new WaitForSeconds(.219f);
            yield return GalleryFrame(dir,"23-Expressflug.png",report);
            if(me.Inventory!=0 || me.Momentum!=0 || economy.Queued!=queued+bag || economy.Delivered!=total+bag)
                throw new InvalidDataException("Talpost-Lieferschein fehlerhaft.");
            Send(Act.Dispatch);
            if(economy.Queued!=queued+bag || me.Momentum!=0) throw new InvalidDataException("Doppelversand.");
            report.AppendLine("Talpost nach "+priorStamp+" → "+economy.Stamps+" Stempeln, "+bag+
                " mWU mit echten Schnitten verschickt. Leerer Folgeauftrag abgewiesen.");
            EndSession();
        }
    }
}
