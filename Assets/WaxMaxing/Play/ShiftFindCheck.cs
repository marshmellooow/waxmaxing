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
        IEnumerator FindFrames(string dir,StringBuilder report)
        {
            if(!visualCheck || !HasFinds || !owner) throw new InvalidDataException("Fundprüfung benötigt ein isoliertes Dünenrevier.");
            string folder=Path.Combine(dir,"Pastillen-und-Piratenfunk");Directory.CreateDirectory(folder);
            string id=net.LocalPlayerId;
            var body=rig.GetComponent<CharacterController>();
            var hand=rig.Eye.transform.Find("Werkzeughand").gameObject;
            var pose=rig.transform.position;var facing=rig.transform.rotation;
            var head=rig.Eye.transform.localPosition;var look=rig.Eye.transform.localRotation;
            bool enabled=body.enabled,showHand=hand.activeSelf,clean=galleryCloseup;
            float fov=rig.Eye.fieldOfView;int channel=radio.Station;
            void RequireFind(bool valid,string reason){if(!valid) throw new InvalidDataException(reason);}
            void AimAt(Vector3 at,float back=.56f)
            {
                rig.transform.rotation=Quaternion.identity;
                rig.transform.position=at+new Vector3(0,-.52f,-back);
                rig.Eye.transform.localPosition=Vector3.up*1.52f;rig.Eye.transform.LookAt(at);
                Physics.SyncTransforms();
            }
            void Pick(int slot)
            {
                AimAt(findSites[slot]);context="";
                RequireFind(FindUse(rig.transform.position,true),"Fundstück ließ sich nicht auswählen: "+slot);
                RequireFind(economy.Pocket(id)==Economy.WaxAt(slot,economy.FindTurn(slot)-1),"Aufnahme wurde nicht vom Host gebucht: "+slot);
            }
            try
            {
                SetPage(Page.Game);body.enabled=false;hand.SetActive(false);surface.Flush();Physics.SyncTransforms();
                RefreshFindSites();
                int g=0,s=1,b=2;
                // Previous fixtures may have left reward wax in the bag.
                rig.transform.position=Workshop.Furnace-Vector3.up*.85f;Send(Act.Deposit);
                if(rig.Pouring) yield return new WaitForSeconds(.95f);
                AimAt(findSites[g]);rig.Eye.fieldOfView=32;galleryCloseup=true;noticeUntil=0;
                yield return GalleryFrame(folder,"01-Gleitwachssiegel.png",report);
                AimAt(findSites[s]);yield return GalleryFrame(folder,"01b-Spaltwachssiegel.png",report);
                AimAt(findSites[b]);yield return GalleryFrame(folder,"01c-Glockenwachssiegel.png",report);
                int oldToken=Token(g);Pick(g);FindCommand(id,Act.PocketPick,oldToken,rig.transform.position);
                RequireFind(economy.FindTurn(g)==oldToken/16+1,"Pastille zweimal vergeben.");
                Send(Act.PocketUse);RequireFind(economy.FindEffect(id)==PocketWax.Glide,"Gleitfilm wurde nicht aktiviert.");
                var downhill=new Vector3(.60f,.8f,0);
                var waxVelocity=WorkerRig.SlideVelocity(Vector3.zero,Vector3.right,downhill,5,2,false);
                RequireFind(waxVelocity.x>5.5f && WorkerRig.SlideVelocity(waxVelocity,Vector3.zero,downhill,5,2,true).sqrMagnitude<.001f,
                    "Der Stiefel beschleunigt oder bremst im Hang nicht.");
                Pick(s);galleryCloseup=false;rig.Eye.fieldOfView=63;
                TickFinds(6000);AimAt(findSites[b],1.45f);noticeUntil=0;
                context="";FindUse(rig.transform.position,false);
                yield return GalleryFrame(folder,"02-Dose-und-Gleitfilm.png",report);
                TickFinds(31000);Send(Act.PocketUse);
                RequireFind(economy.FindEffect(id)==PocketWax.Split && economy.FindRemaining(id)==3,"Spaltwachs aus der Dose fehlt.");
                Equip(0);lastTool.Remove(id);
                foreach(float x in new[]{13.125f,13.625f})
                {
                    var basePoint=new Vector3(x,FindGround(x,1.625f),1.625f);
                    AimAt(basePoint,.22f);Send(Act.Cut,0);yield return new WaitForSecondsRealtime(.15f);
                }
                RequireFind(economy.FindRemaining(id)<3,"Zwei benachbarte Rinnen haben keine Wachsplatte gelöst.");
                // Exercise all three charges before the next tin can be opened.
                for(int n=0;n<4 && economy.FindEffect(id)==PocketWax.Split;n++)
                {
                    yield return new WaitForSecondsRealtime(.76f);
                    foreach(float x in new[]{14.125f+n,14.625f+n})
                    {
                        AimAt(new Vector3(x,FindGround(x,1.625f),1.625f),.22f);
                        Send(Act.Cut,0);yield return new WaitForSecondsRealtime(.15f);
                    }
                }
                RequireFind(economy.FindEffect(id)==PocketWax.Empty,"Spaltwachs blieb nach drei Platten aktiv.");
                Pick(b);Send(Act.PocketUse);lastTool.Remove(id);
                var strike=new Vector3(6.125f,FindGround(6.125f,1.625f),1.625f);
                AimAt(strike,.25f);Send(Act.Cut,0);
                RequireFind(economy.FindRemaining(id)==2 && soundWave,"Der echte Werkzeugkontakt hat keinen Schallring ausgelöst.");
                galleryCloseup=true;rig.Eye.transform.position=strike+new Vector3(-2.7f,3.4f,-3.6f);
                rig.Eye.transform.LookAt(strike+Vector3.forward*2.2f);
                chimeTime=Time.unscaledTime-.22f;RunChime();
                yield return GalleryFrame(folder,"03-Schallring.png",report);
                galleryCloseup=false;
                for(int t=0;t<302 && !economy.PirateSignalAt(field.Seed);t++) TickFinds(1000);
                OpenRadio();BeginPirateTune();
                RequireFind(pirateTuning && page==Page.Game,"Keine abstimmbare Suchfrequenz.");
                var buried=findSites[PirateSlot];AimAt(buried);
                Send(Act.PirateFind);RequireFind(!economy.PirateTape,"Verdecktes Band angenommen.");
                int px=Mathf.FloorToInt(buried.x/WaxField.Cell),pz=Mathf.FloorToInt(buried.z/WaxField.Cell);
                int py=field.ZeroRow+Mathf.FloorToInt(buried.y/WaxField.Cell);
                yield return GalleryExcavation(px-2,py-1,pz-3,px+3,field.Height,pz+3);
                surface.Flush();Physics.SyncTransforms();RefreshFindSites();
                var cassette=findSites[PirateSlot];AimAt(cassette);rig.Eye.fieldOfView=39;
                FindFrame();FindUse(rig.transform.position,false);noticeUntil=0;
                yield return GalleryFrame(folder,"04-Piratenspur.png",report);
                RequireFind(FindUse(rig.transform.position,true) && economy.PirateTape && GameSave.Load(savePath).Game.PirateTape,
                    "Geborgenes Piratenband wurde nicht dauerhaft freigeschaltet.");
                RequireFind(CanWear(RadioHat),"Kopfhörer fehlen nach Kassettenfund.");
                OpenRadio();float until=Time.realtimeSinceStartup+6;
                while(!(radio.Voice && radio.Voice.isPlaying && radio.Voice.time>.06f) && Time.realtimeSinceStartup<until) yield return null;
                RequireFind(radio.Station==3 && radio.Voice && radio.Voice.isPlaying && radio.Voice.clip.channels==2 && radio.Voice.clip.length>90,
                    "Freigeschaltete vierte Aufnahme läuft nicht.");
                noticeUntil=0;yield return GalleryFrame(folder,"05-Kanal-108.png",report);
                foreach(string side in new[]{"Flimmern","Nordlicht","Sendemast"})
                {
                    radio.NextSong();
                    yield return new WaitForSecondsRealtime(.48f);
                    RequireFind(radio.Pirate && radio.Station==3 && radio.Voice.clip.name==side && radio.Voice.isPlaying &&
                        radio.Voice.time>.05f && radio.Voice.clip.channels==2,"Falscher Titel auf 108 MHz.");
                }
                radio.AllStations=true;
                TuneRadio(2); radio.NextSong();
                RequireFind(radio.Station==3,"Kanal 108 fehlt nach Freischaltung in der Senderfolge.");
                radio.AllStations=false;
                report.AppendLine("Gleit-, Spalt- und Glockenwachs im Revier eingesteckt und aktiviert. Hangbeschleunigung und Bremse, zweite Pastille während der Wirkung, drei echte Plattenschnitte, Schallring nach Werkzeugkontakt, versteckte und geborgene Kassette geprüft. Alle drei Titel von 108 MHz und Senderfolge nach Freischaltung bestätigt.");
            }
            finally
            {
                TuneRadio(channel);SetPage(Page.Game);galleryCloseup=clean;hand.SetActive(showHand);
                rig.transform.SetPositionAndRotation(pose,facing);rig.Eye.transform.SetLocalPositionAndRotation(head,look);
                rig.Eye.fieldOfView=fov;body.enabled=enabled;
            }
        }
    }
}
