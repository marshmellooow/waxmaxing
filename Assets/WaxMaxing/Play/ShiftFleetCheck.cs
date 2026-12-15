using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator FleetFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            var cam=rig.Eye;
            var cc=rig.GetComponent<CharacterController>(); cc.enabled=false;
            var original=cam.fieldOfView;
            int capacity=economy.Get(id).Capacity;
            VerifyShift(FleetCount==1 && currentPilot==0 && guide.Pilot==0,"Startbegleitung");
            rig.transform.position=friends[0].Body.position+Vector3.forward*1.72f;
            cam.transform.LookAt(friends[0].Face);
            Interact(true);
            yield return PadClick(895,542);
            VerifyShift(page==Page.Fleet && displayPilot==0,"Flugteam bei Leni");
            yield return new WaitForSecondsRealtime(.41f);
            yield return GalleryFrame(dir,"00-Melli.png",report);
            yield return PadClick(850,548);
            VerifyShift(page==Page.Colleague && talking==friends[0],"Zurück zu Leni");
            SetPage(Page.Game);
            for(int i=1;i<=3;i++)
            {
                string name=Pilots.Names[i];
                int seal=Pilots.Seals[i];
                var f=digSite.Find(seal);
                VerifyShift(f.Kind==FindKind.Secret && !AvailablePilot(i) && !digSite.FindExposed(seal),"Versiegelte Post");
                ToggleOrders();
                yield return PadClick(797,629);
                yield return PadClick(724+105*i,197);
                VerifyShift(page==Page.Fleet && displayPilot==i && samplePilot.Pilot==i && currentPilot==i-1,name+" Vorschau");
                yield return new WaitForSecondsRealtime(.52f);
                yield return GalleryFrame(dir,i+"-"+name+".png",report);
                yield return PadClick(857,492);
                VerifyShift(page==Page.Game && markedLocker==f && plumbRead && !plumbOpen && plumbDepth>0 && !postStage &&
                    Mathf.Abs(cam.fieldOfView-original)<.01f,name+" Weg zur Kapsel");
                if(i==1)
                {
                    noticeUntil=0;
                    GoldFrame();
                    yield return GalleryFrame(dir,"1-Spur.png",report);
                }
                var p=f.Position;
                var center=new Vector3(p.X,p.Y,p.Z);
                rig.transform.position=center+new Vector3(.43f,-.41f,1.26f);
                cam.transform.localPosition=Vector3.up*1.52f;
                cam.transform.LookAt(center);
                Send(Act.Find,seal);
                VerifyShift(!economy.Found(seal),"Kapsel vor dem Freilegen");
                int x=Mathf.FloorToInt(p.X/WaxField.Cell),y=field.ZeroRow+Mathf.FloorToInt(p.Y/WaxField.Cell),
                    z=Mathf.FloorToInt(p.Z/WaxField.Cell);
                yield return GalleryExcavation(Mathf.Max(0,x-3),Mathf.Max(0,y-1),z-4,x+7,field.Height,z+10);
                surface.SetFocus(rig.transform.position,center); surface.Flush(); Physics.SyncTransforms();
                digView.Refresh(economy.Found); UpdatePlumb();
                VerifyShift(plumbOpen && digSite.FindExposed(seal),"Freilegung");
                digView.SampleClock=0;
                galleryCloseup=true; rig.ShowHands(false);
                cam.transform.position=center+new Vector3(.39f,.48f,1.21f); cam.transform.LookAt(center+Vector3.up*.21f);
                cam.fieldOfView=43;
                if(i==1) yield return GalleryFrame(dir,"1-Postkapsel.png",report);
                Send(Act.Find,seal);
                Send(Act.Find,seal);
                GoldFrame(); UpdatePlumb();
                VerifyShift(AvailablePilot(i) && economy.Get(id).Capacity==capacity+4000*i && FleetCount==i+1 &&
                    !waypoint.HasValue && markedLocker==null,name+" doppelte Buchung, fehlende Freigabe oder Route");
                var pocket=digView.transform.Find(f.Label);
                VerifyShift(pocket && pocket.GetComponent<PostBee>().Body.gameObject.activeSelf,name+" nicht im Siegel");
                digView.SampleClock=1.65f;
                yield return null;
                yield return GalleryFrame(dir,i+"-Abflug.png",report);
                digView.SampleClock=3.63f;
                yield return null; yield return null;
                VerifyShift(!pocket.gameObject.activeSelf,"Geöffnete Kapsel noch sichtbar");
                digView.SampleClock=null;
                galleryCloseup=false; rig.ShowHands(true); cam.fieldOfView=original;
                cam.transform.localPosition=Vector3.up*1.52f;
                ToggleOrders();
                yield return PadClick(797,629);
                yield return PadClick(724+105*i,197);
                if(i==3) yield return GalleryFrame(dir,"3-Team.png",report);
                yield return PadClick(752,492);
                VerifyShift(page==Page.Game && guide.Pilot==i && showBee && guide.Body.gameObject.activeSelf,name+" begleitet");
                GoldFrame();
                VerifyShift(pilotLead.HasValue,name+" fehlt die richtige Route");
                report.AppendLine(name+" · Postkapsel in einer vorbereiteten Grabung geöffnet, Doppelversuch abgewiesen. Neues Ziel "+pilotLead.Value);
            }
            gamepad.Clear(); cc.enabled=true; rig.ResetToDeck(); EndSession();
            yield return StartQuarryCheck();
            VerifyShift(currentPilot==3 && guide.Pilot==3 && FleetCount==4 && economy.Get(id).Capacity==capacity+12000,"Flugteam nach Rückkehr");
            ToggleOrders();
            yield return GalleryFrame(dir,"4-Gussbuch.png",report);
            yield return PadClick(797,629);
            yield return PadClick(843,492);
            VerifyShift(page==Page.Game && markedLocker!=null && markedLocker.Kind!=FindKind.Treasure && plumbRead,"Metallfund");
            ToggleOrders();
            yield return PadClick(797,629);
            yield return PadClick(720,197);
            yield return PadClick(753,492);
            VerifyShift(page==Page.Game && guide.Pilot==0 && currentPilot==0,"Melli zurück");
            report.AppendLine("Gussbuch, Leni, alle vier Vorschauen, drei Fundrouten, Wiederaufnahme mit Luma und Rückwechsel zu Melli.");
            EndSession();
        }
    }
}
