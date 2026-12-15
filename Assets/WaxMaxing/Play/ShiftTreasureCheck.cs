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
        IEnumerator TreasureFrames(string dir,StringBuilder report)
        {
            string who=net.LocalPlayerId;
            DigFind chest=null;
            int count=0;
            float best=float.MaxValue;
            foreach(var find in digSite.Finds)
            {
                if(find.Kind!=FindKind.Treasure) continue;
                count++;
                var preview=Economy.Decode(economy.Encode()); int candidate;
                float overburden=field.InitialSurfaceY(find.Position.X,find.Position.Z)-find.Position.Y;
                if(overburden<best && preview.SpinTreasure(who,find.Id,field.Seed) &&
                    preview.TryTreasureResult(find.Id,out candidate) && candidate>0)
                { chest=find; best=overburden; }
            }
            if(chest==null || count!=Economy.TreasureCount || digSite.FindExposed(chest.Id))
                throw new InvalidDataException("Kein geschlossenes Prägelos unter der Düne.");
            var body=rig.GetComponent<CharacterController>();
            var camera=rig.Eye.transform;
            var feet=rig.transform.position; var facing=rig.transform.rotation;
            var eye=camera.localPosition; var aim=camera.localRotation;
            float fov=rig.Eye.fieldOfView;
            bool controller=body.enabled,oldCloseup=galleryCloseup;
            var hand=camera.Find("Werkzeughand");
            bool shown=hand.gameObject.activeSelf;
            var p=chest.Position;
            Vector3 center=new Vector3(p.X,p.Y,p.Z);
            try
            {
                body.enabled=false; hand.gameObject.SetActive(false); galleryCloseup=true;
                var stake=digSite.SurveyStake(chest);
                var stakeSpot=new Vector3(stake.X,stake.Y,stake.Z);
                rig.transform.position=stakeSpot+new Vector3(.26f,.04f,-1.34f);
                camera.position=stakeSpot+Quaternion.Euler(0,chest.Id*23,0)*new Vector3(.48f,1.11f,1.48f);
                camera.LookAt(stakeSpot+Vector3.up*.51f);
                digView.Refresh(economy.Found);
                yield return GalleryFrame(dir,"10-Fundlot.png",report);
                galleryCloseup=false;
                ToggleOrders();leaf=BookPart.Map;
                yield return null;yield return null;
                if(proofTarget)
                {
                    var tab=FilterTab((int)MapLayer.Finds).center;
                    yield return PadClick(tab.x,tab.y);yield return null;
                    var pin=CheckPin(Sign.Chest,chest.Id);
                    yield return PadClick(pin.x,pin.y);
                }
                else MarkLocker(chest,false);
                if(markedLocker!=chest || !waypoint.HasValue) throw new InvalidDataException("Losmarke auf der Karte.");
                yield return GalleryFrame(dir,"10a-Lotkarte.png",report);
                ToggleOrders();gamepad.Clear();
                if(digSite.StakeSupported(stake))
                {
                    ReadSurveyStake(rig.transform.position,false);
                    VerifyShift(context=="Grabtiefe messen","Die Aktion am Fundlot fehlt.");
                    ReadSurveyStake(rig.transform.position,true);
                    ReadSurveyStake(rig.transform.position,false);
                    VerifyShift(context.Length==0,"Fundlot fordert trotz bekannter Tiefe erneut zum Messen auf.");
                }
                if(!plumbRead || plumbDepth<=0 || plumbOpen) throw new InvalidDataException("Lot nicht abgelesen.");
                camera.localPosition=Vector3.up*1.52f;
                camera.LookAt(waypoint.Value+Vector3.right*.46f);
                noticeUntil=0;
                yield return GalleryFrame(dir,"10b-Tiefenmessung.png",report);
                galleryCloseup=true;
                rig.transform.position=center+new Vector3(.67f,-.67f,1.28f);
                camera.localPosition=Vector3.up*1.52f;camera.LookAt(center);
                Send(Act.Spin,chest.Id);
                if(economy.Found(chest.Id)) throw new InvalidDataException("Verschüttete Truhe ließ sich drehen.");
                int cx=Mathf.FloorToInt(p.X/WaxField.Cell),cz=Mathf.FloorToInt(p.Z/WaxField.Cell);
                int cy=field.ZeroRow+Mathf.FloorToInt(p.Y/WaxField.Cell);
                yield return GalleryExcavation(cx-5,Mathf.Max(0,cy-2),cz-5,cx+9,field.Height,cz+10);
                surface.SetFocus(rig.transform.position,center); surface.Flush(); Physics.SyncTransforms();
                digView.Refresh(economy.Found);
                UpdatePlumb();
                center.y=digSite.TreasureRest(chest).Y;
                if(!plumbOpen || !waypoint.HasValue || Mathf.Abs(waypoint.Value.y-center.y-.16f)>.01f)
                    throw new InvalidDataException("Fundlot folgt der freigelegten Kassette nicht.");
                rig.transform.position=center+new Vector3(.67f,-.67f,1.28f);
                // View the front dials from the same yaw used by the actual field model.
                var visibleChest=digView.transform.Find(chest.Label);
                if(Mathf.Abs(visibleChest.position.y-center.y)>.03f || Mathf.Abs(center.y-p.Y)<.06f)
                    throw new InvalidDataException("Die freigegrabene Kassette hat keinen Bodenkontakt.");
                var offset=visibleChest.rotation*new Vector3(.66f,.57f,.98f);
                camera.position=center+offset; camera.LookAt(center);rig.Eye.fieldOfView=47;
                yield return GalleryFrame(dir,"11-Schatzkassette.png",report);
                camera.localPosition=Vector3.up*1.52f;camera.LookAt(center);
                galleryCloseup=false; OpenTreasure(chest);
                yield return GalleryFrame(dir,"12-Praegewerk.png",report);
                digView.SampleClock=0;
                PullLockerLever();
                int prize;
                if(!lockerStopped || !economy.TryTreasureResult(chest.Id,out prize) || prize<=0 ||
                    !economy.Has(who,(UpgradeId)prize) || markedLocker!=null || waypoint.HasValue)
                    throw new InvalidDataException("Bestätigter Ausrüstungsfund oder Abmeldung des Lots fehlt.");
                camera.position=center+offset; camera.LookAt(center); galleryCloseup=true;
                digView.SampleClock=.24f;
                yield return null;
                yield return GalleryFrame(dir,"12a-Loshebel.png",report);
                digView.SampleClock=2.49f;
                camera.LookAt(center+Vector3.up*.135f);
                yield return null;
                yield return GalleryFrame(dir,"12b-Losdeckel.png",report);
                digView.SampleClock=null;
                camera.localPosition=Vector3.up*1.52f;camera.LookAt(center);
                galleryCloseup=false;
                yield return CaptureSequence(Path.Combine(dir,"Revierlos-Drehung"),67,(i,t)=>sampleReels=i/30f);
                yield return GalleryFrame(dir,"13-Gewinn.png",report);
                Send(Act.Spin,chest.Id);
                int saved;
                var reopened=GameSave.Load(savePath).Game;
                if(!reopened.TryTreasureResult(chest.Id,out saved) || saved!=prize || !reopened.Has(who,(UpgradeId)prize) ||
                   reopened.SpinTreasure(who,chest.Id,field.Seed)) throw new InvalidDataException("Doppeldreh oder fehlender gespeicherter Gewinn.");
                report.AppendLine("16 vergrabene Loskassetten. Karte, Fundlot, Tiefenmessung, abgestützter Koffer und gelöschte Route im Player, 67 Walzenbilder bei 30 Hz. "+
                    "Fund "+chest.Id+" ergab "+PrizeName(prize)+", nach Laden bestätigt. Der verdeckte und der wiederholte Dreh wurden abgewiesen.");
            }
            finally
            {
                digView.SampleClock=null; sampleReels=null; SetPage(Page.Game); galleryCloseup=oldCloseup; hand.gameObject.SetActive(shown);
                rig.transform.SetPositionAndRotation(feet,facing); camera.SetLocalPositionAndRotation(eye,aim);
                rig.Eye.fieldOfView=fov; body.enabled=controller;
            }
        }
    }
}
