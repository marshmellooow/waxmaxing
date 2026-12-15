using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator WickFrames(string dir,StringBuilder report)
        {
            if(!playing || wickBeds==null) throw new InvalidDataException("Dochtadern fehlen im Dünenrevier.");
            int index=0;
            var path=wickBeds[index]; string who=net.LocalPlayerId;
            string folder=Path.Combine(dir,"Dochtader"); Directory.CreateDirectory(folder);
            var body=rig.GetComponent<CharacterController>();
            bool bodyWas=body.enabled,closeup=galleryCloseup;
            Quaternion savedLook=rig.Eye.transform.localRotation;
            float fov=rig.Eye.fieldOfView;
            Vector3 savedFeet=rig.transform.position;
            try
            {
                body.enabled=false; galleryCloseup=true;
                var forward=path.Knot-path.Root; forward.y=0; forward.Normalize();
                var side=Vector3.Cross(Vector3.up,forward);
                void Frame(Vector3 at,Vector3 camera)
                {
                    rig.transform.position=camera-rig.Eye.transform.localPosition;
                    rig.Eye.transform.LookAt(at);
                    WickFrame();
                }
                void Stand(Vector3 at)
                {
                    Frame(at,at-forward*.55f+Vector3.up*1.61f);
                    Physics.SyncTransforms();
                }
                rig.Eye.fieldOfView=56;
                surface.Flush(); Physics.SyncTransforms();
                Frame(path.Root+Vector3.up*.19f,path.Root-forward*1.43f+side*.29f+Vector3.up*.82f);
                yield return GalleryFrame(folder,"01-Faserzopf.png",report);
                Stand(path.Root);
                Send(Act.Cut,0);
                if(economy.Wick(index).Phase!=WickPhase.Exposed) throw new InvalidDataException("Der erste Schnitt hat die Dochtader nicht freigelegt.");
                surface.Flush(); Physics.SyncTransforms();
                if(!WickUse(rig.transform.position,true) || economy.Wick(index).Phase!=WickPhase.Fork)
                    throw new InvalidDataException("Der freigelegte Docht ließ sich nicht entzünden.");
                TickWicks(2880); Frame(path.Knot+forward*.32f,path.Knot-forward*2.7f+side*.45f+Vector3.up*2.55f);
                yield return GalleryFrame(folder,"02-Funkenweiche.png",report);
                Stand(path.Gate(true)); yield return new WaitForSecondsRealtime(.14f);
                Send(Act.Cut,0);
                if(economy.Wick(index).Phase!=WickPhase.LongBurn) throw new InvalidDataException("Am Doppelzahn bog der Funke nicht in den langen Ast ab.");
                TickWicks(Economy.LongWickTime);
                Frame(path.End(true),path.End(true)+forward*2.6f+side*.32f+Vector3.up*1.8f);
                yield return GalleryFrame(folder,"03-Bernsteinkern.png",report);
                surface.Flush(); Physics.SyncTransforms();
                int before=economy.Get(who).Inventory,expected=Mathf.Min(economy.Free(who),Economy.LongWickYield);
                Stand(path.End(true));
                if(expected==0 || !WickUse(rig.transform.position,true) || economy.Get(who).Inventory-before!=expected)
                    throw new InvalidDataException("Der Bernsteinkern hat seinen Wachsertrag nicht ausgegeben.");
                var saved=GameSave.Load(savePath);
                if(saved.Game.Wick(index).Honey!=Economy.LongWickYield-expected ||
                    saved.Game.Get(who).Inventory!=before+expected) throw new InvalidDataException("Docht und Wachsertrag im Spielstand nicht gemeinsam verbucht.");
                Vector3 end=path.End(true);
                Frame(Vector3.Lerp(end,path.Knot,.24f)+Vector3.up*.18f,end+forward*1.82f+side*1.86f+Vector3.up*1.58f);
                yield return CaptureSequence(Path.Combine(folder,"Wachsband"),36,(i,t)=>{
                    wickPullAt[index]=Time.unscaledTime-t*1.43f;
                    WickFrame();
                });
                report.AppendLine("Dochtader: echter Handschnitt am Faserzopf, örtliches Entzünden, bestätigter Schnitt am Doppelzahn, langer Brennweg und "+Wu(expected)+" WU Honigwachs im gemeinsam geschriebenen Spielstand. 36 Bilder vom Abziehen.");
            }
            finally
            {
                wickPullAt[index]=-10; galleryCloseup=closeup; rig.Eye.fieldOfView=fov;
                rig.transform.position=savedFeet; rig.Eye.transform.localRotation=savedLook; body.enabled=bodyWas;
                context=""; noticeUntil=0;
            }
        }
    }
}
