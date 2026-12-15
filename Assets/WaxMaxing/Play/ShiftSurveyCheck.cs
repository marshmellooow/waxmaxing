using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator SurveyFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            if(!proofTarget || !GoldEnabled) throw new InvalidDataException("Schichtprofil braucht die Dünen.");
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            ToggleOrders();
            yield return PadClick(718,102);
            if(leaf!=BookPart.Research || !probeValid || probeLayer!=0) throw new InvalidDataException("Einstiegsprobe.");
            yield return GalleryFrame(dir,"01-Schichtsonde.png",report);
            yield return PadClick(363,531);
            if(page!=Page.SkillTree || skillSelected!=UpgradeId.Scraper) throw new InvalidDataException("Fähigkeitsplan.");
            CloseSkillTree();
            if(page!=Page.Orders || leaf!=BookPart.Research) throw new InvalidDataException("Rückkehr zur Forschung.");
            yield return PadClick(948,544);
            if(page!=Page.Game || surveyLayer!=0 || !waypoint.HasValue) throw new InvalidDataException("Wegpunkt zur Probe.");
            gamepad.Clear();
            GoldFrame();
            var point=waypoint.Value;
            var cam=rig.Eye.transform;
            var cc=rig.GetComponent<CharacterController>(); cc.enabled=false;
            var pos=point-Vector3.forward*1.14f;
            pos.y=pos.z<0?.04f:FindGround(pos.x,pos.z)+.04f;
            rig.transform.SetPositionAndRotation(pos,Quaternion.identity);
            cam.localPosition=Vector3.up*1.52f;
            cam.LookAt(point-Vector3.up*.11f);
            Send(Act.Cut,0); GoldFrame();
            if(economy.Extracted(0)==0 || waypoint.HasValue || surveyLayer!=-1)
                throw new InvalidDataException("Eine abgebaute Probe muss die Markierung entfernen. "+point+" · "+notice);
            cc.enabled=true; rig.ResetToDeck();
            report.AppendLine("Mit Controller die Sonde geöffnet, Verbesserung geprüft und Probe markiert. Tatsächlicher Schnitt entfernte das Ziel.");
            int revision=field.Revision;
            for(int stage=1;stage<=5;stage++)
            {
                while(economy.Phase<stage)
                {
                    var q=economy.Study();
                    int sample=q.Tested<q.Required*Economy.Wu?q.Sample:0;
                    economy.CreditWax(id,sample,economy.Free(id));
                    if(economy.Deposit(id)<=0) throw new InvalidDataException("Forschungsversuch.");
                    economy.Tick(20000);
                }
                GoldFrame();
                if(previousPhase!=stage) throw new InvalidDataException("Übergang Forschungsstufe.");
                noticeUntil=0;
                ToggleOrders();
                yield return PadClick(718,102);
                if(!probeValid || probeLayer!=economy.Study().Sample || field.Revision!=revision)
                    throw new InvalidDataException("Keine passende Sonde für die Forschung.");
                if(stage==1 || stage==2 || stage==5)
                    yield return GalleryFrame(dir,"02-Stufe-"+stage+".png",report);
                if(stage==1)
                {
                    yield return PadClick(732,630);
                    VerifyShift(page==Page.ResearchGuide && researchReturn==Page.Orders && seamMarks,"Stufenübersicht im Buch");
                    yield return GalleryFrame(dir,"04-Forschung.png",report);
                    yield return PadClick(726,306);
                    VerifyShift(page==Page.SkillTree && skillSelected==UpgradeId.HotTool && skillReturn==Page.Orders,
                        "Direkt aus der Übersicht zur Heißklinge");
                    yield return GalleryFrame(dir,"05-Abbauziel.png",report);
                    long saved=economy.Get(id).Money;
                    yield return PadClick(933,558);
                    VerifyShift(page==Page.ResearchGuide && guideOffer.Id==UpgradeId.HotTool && saved==economy.Get(id).Money,
                        "Anleitung ohne Kauf");
                    for(int i=1;i<=5;i++)
                    {
                        yield return PadClick(266+(i-1)*185,180);
                        VerifyShift((guideStage==0?economy.Study().Stage:guideStage)==i,"Forschungskarte "+i);
                        yield return GalleryFrame(dir,"06-Kapitel-"+i+".png",report);
                    }
                    yield return PadClick(451,180);
                    yield return PadClick(283,555);
                    yield return null;
                    VerifyShift(AtlasOpen && atlasShowing && !atlas3D && surveyLayer==1 && waypoint.HasValue &&
                        RouteInView() && field.Revision==revision,
                        "Honigwachs auf der Revierkarte ohne Abbau");
                    yield return GalleryFrame(dir,"07-Fundort.png",report);
                    ToggleOrders();
                    VerifyShift(page==Page.Game && FollowingRoute && surveyLayer==1,"Markierung bleibt beim Schließen erhalten");
                    ClearDestination();
                    SetPage(Page.Shop);
                    commonShop=false; shopFilter=ShopFilter.All;
                    int row=System.Array.IndexOf(benchRows,ShopCatalog.Find(UpgradeId.HotTool),0,CollectOffers(shopFilter,false));
                    catalogScroll=new Vector2(0,row*72);
                    yield return GalleryFrame(dir,"08-Werkbank.png",report);
                    yield return PadClick(878,278);
                    VerifyShift(page==Page.ResearchGuide && researchReturn==Page.Shop && guideOffer.Id==UpgradeId.HotTool,
                        "Werkbank erklärt die fehlende Wachsart");
                    yield return PadClick(997,643);
                    VerifyShift(page==Page.Shop && economy.Get(id).Money==saved,"Werkbank ohne Kauf wiederhergestellt");
                    SetPage(Page.Game); ToggleOrders();
                    yield return PadClick(718,102);
                    report.AppendLine("Fünf Stufen, Werkbank, Baum, Fundort, Kartenfokus und Wegpunkt per Controller geprüft.");
                }
                else if(stage==5)
                {
                    yield return PadClick(732,630);
                    VerifyShift(page==Page.ResearchGuide && economy.Study().Done,"Abgeschlossener Forschungsplan");
                    yield return GalleryFrame(dir,"09-Abgeschlossen.png",report);
                    yield return PadClick(997,643);
                    VerifyShift(page==Page.Orders && leaf==BookPart.Research,"Zurück zur Sonde");
                }
                yield return PadClick(1008,231);
                if(probeLayer!=3 || !probeValid) throw new InvalidDataException("Tiefenprobe.");
                if(stage==2)
                {
                    yield return PadClick(869,389);
                    if(pointed.X!=sliceX+((869-580)*144/494)) throw new InvalidDataException("Verschieben der Sonde.");
                    yield return GalleryFrame(dir,"03-Schnitt.png",report);
                }
                ToggleOrders();
            }
            if(waypoint.HasValue || !economy.Study().Done || field.Revision!=revision)
                throw new InvalidDataException("Die Sonde darf keine Geometrie ändern.");
            report.AppendLine("Alle fünf Stufen über Testlieferungen erreicht. Live-Profil und Tiefenwahl änderten keine Geometrie.");
        }
    }
}
