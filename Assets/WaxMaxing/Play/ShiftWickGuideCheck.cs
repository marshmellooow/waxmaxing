using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator CheckWickGuide(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            var body=rig.GetComponent<CharacterController>();
            var path=wickBeds[0];
            var who=net.LocalPlayerId;
            var camera=rig.Eye.transform;
            var forward=Vector3.ProjectOnPlane(path.Knot-path.Root,Vector3.up).normalized;
            var savedFeet=rig.transform.position; var savedLook=camera.localRotation;
            bool walking=body.enabled;
            void Look(Vector3 foot,Vector3 target)
            {
                rig.transform.position=new Vector3(foot.x,FindGround(foot.x,foot.z)+.055f,foot.z);
                camera.LookAt(target);
                Physics.SyncTransforms();
                WickFrame(); Interact(false); noticeUntil=0;
            }
            try
            {
                body.enabled=false;
                surface.Flush();Physics.SyncTransforms();
                var root=path.Root;
                Look(root-forward*1.1f,root);
                VerifyShift(WickGuideIndex()==0 && economy.Wick(0).Phase==WickPhase.Buried,"Freilegen am Dochtfuß");
                yield return GalleryFrame(dir,"01-Freilegen.png",report);
                Send(Act.Cut,0);
                surface.Flush();Physics.SyncTransforms();
                Look(root-forward*1.1f,path.Root);
                VerifyShift(WickGuideIndex()==0 && economy.Wick(0).Phase==WickPhase.Exposed,"Den freigelegten Docht anzünden");
                yield return GalleryFrame(dir,"02-Anzuenden.png",report);
                Interact(true); TickWicks(2800);
                gainAt=-10;
                VerifyShift(economy.Wick(0).Phase==WickPhase.Fork,"Gabel aktiv");
                var fork=path.Knot-forward*1.69f;
                Look(fork,path.Knot+forward*.42f);
                VerifyShift(WickGuideIndex()==0 && wickRing<0,"Beide Zweige ohne Vorwahl");
                Interact(true);
                VerifyShift(economy.Wick(0).Phase==WickPhase.Fork,"Keine blinde Auswahl mit E");
                yield return GalleryFrame(dir,"03-Dochtgabel.png",report);
                var forkState=economy.Encode();
                TickWicks(Economy.WickChoiceTime);
                VerifyShift(economy.Wick(0).Phase==WickPhase.ShortCore &&
                    economy.Wick(0).Honey==Economy.ShortWickYield,"Zeitablauf gibt den kurzen Weg");
                economy=Economy.Decode(forkState);
                var remote=path.Root-forward*6+Vector3.up*1.52f;
                WickCommand(who,3*Economy.WickCount,remote-Vector3.up*1.52f,(WickRing(path,true)-remote).normalized);
                VerifyShift(economy.Wick(0).Phase==WickPhase.Fork,"Auswahl außerhalb der Reichweite abweisen");
                for(int gate=0;gate<2;gate++)
                {
                    bool far=gate==1;
                    if(far)
                    {
                        economy=Economy.Decode(forkState);
                        // Cancel the test-only animation from the alternate short ending.
                        wickPullAt[0]=-10;
                    }
                    Vector3 marker=WickRing(path,far);
                    var toward=Vector3.ProjectOnPlane(marker-path.Knot,Vector3.up).normalized;
                    Look(marker-toward*1.58f,marker);
                    VerifyShift(wickRing==gate,"Ring mit dem Blick markieren "+gate);
                    int wrong=(far?2:3)*Economy.WickCount;
                    Send(Act.Wick,wrong);
                    VerifyShift(economy.Wick(0).Phase==WickPhase.Fork,"Abweichenden Zielring ablehnen");
                    if(!far) gamepad.Sample(new WorkshopPad.State {Buttons=(ushort)WorkshopPad.Key.X},false,false);
                    yield return GalleryFrame(dir,far?"05-Lang.png":"04-Kurz-Pad.png",report);
                    Interact(far || gamepad.Action("Use"));
                    gamepad.Clear();
                    var lit=far?WickPhase.LongBurn:WickPhase.ShortBurn;
                    VerifyShift(economy.Wick(0).Phase==lit,"Auswahl mit Benutzen "+gate);
                    Send(Act.Wick,wrong);
                    VerifyShift(economy.Wick(0).Phase==lit,"Verspätete Auswahl darf den Funken nicht umlenken");
                    int duration=far?Economy.LongWickTime:Economy.ShortWickTime;
                    int yieldWu=far?Economy.LongWickYield:Economy.ShortWickYield;
                    TickWicks(duration/2);
                    var flame=path.Point(far?2:1,.5f);
                    Look(marker-toward*1.4f,flame);
                    VerifyShift(WickGuideIndex()==0,"Den Funken verfolgen");
                    if(far) yield return GalleryFrame(dir,"06-Folgen.png",report);
                    TickWicks(duration/2);
                    var end=path.End(far);
                    Look(end-forward*1.31f,end+Vector3.up*.15f);
                    var reward=economy.Wick(0);
                    VerifyShift(wickPrompt==0 && reward.Core && reward.Honey==yieldWu,"Richtiger Ertrag am Kern");
                    if(far) yield return GalleryFrame(dir,"07-Honigwachs.png",report);
                    var before=economy.Get(who).Inventory;
                    Interact(true); Interact(true);
                    VerifyShift(economy.Get(who).Inventory==before+yieldWu && economy.Wick(0).Phase==WickPhase.Spent &&
                        WickGuideIndex()<0 && GameSave.Load(savePath).Game.Wick(0).Phase==WickPhase.Spent,"Honigwachs nur einmal gutschreiben und speichern");
                }
                report.AppendLine("Docht vom ersten Schnitt über die Gabel bis zur Entnahme. Beide Ringe mit Blickwahl, E und Controller-X, Zeitablauf auf 8 WU, 18 WU am langen Ast. Fehlauswahl, zu große Entfernung, späte Gegenstimme und doppelte Entnahme abgefangen.");
            }
            finally
            {
                gamepad.Clear();rig.transform.position=savedFeet;camera.localRotation=savedLook;body.enabled=walking;
                EndSession();
            }
        }
    }
}
