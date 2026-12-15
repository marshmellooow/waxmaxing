using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator ColleagueFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            var a=economy.Get(id);
            long money=a.Money;
            int revision=field.Revision;
            VerifyShift(friends!=null && friends.Length==2,"Fehlende Kollegen");
            var cc=rig.GetComponent<CharacterController>(); cc.enabled=false;
            rig.transform.position=new Vector3(6.41f,.035f,-.2f);
            rig.Eye.transform.LookAt(new Vector3(9.78f,1.08f,-5));
            yield return new WaitForSecondsRealtime(.52f);
            yield return GalleryFrame(dir,"01-Hof.png",report);
            void WalkTo(int i)
            {
                var person=friends[i];
                rig.transform.position=person.Body.position+Vector3.forward*1.67f;
                rig.Eye.transform.LookAt(person.Face);
                Interact(false);
                VerifyShift(context.Contains(RivalNames[person.Pilot]),"Ansprechen von "+RivalNames[person.Pilot]+" · "+context);
            }
            WalkTo(0);
            yield return new WaitForSecondsRealtime(.63f);
            yield return GalleryFrame(dir,"02-Ansprechen.png",report);
            var prior=rig.Eye.transform.position;
            float priorFov=rig.Eye.fieldOfView;
            Interact(true);
            VerifyShift(page==Page.Colleague && nextParcel!=null && nextParcel==NearestParcel(),"Talpost");
            var first=nextParcel;
            yield return new WaitForSecondsRealtime(.5f);
            yield return GalleryFrame(dir,"03-Leni.png",report);
            yield return PadClick(780,545);
            VerifyShift(talkStory,"Lenis Geschichte");
            yield return GalleryFrame(dir,"04-Muehle.png",report);
            yield return PadClick(873,445);
            yield return PadClick(873,445);
            VerifyShift(page==Page.Game && markedLocker==first && waypoint.HasValue && !talkLens &&
                Vector3.Distance(rig.Eye.transform.position,prior)<.01f && Mathf.Abs(rig.Eye.fieldOfView-priorFov)<.01f,"Weg zur Kassette oder Kamerarückgabe");
            GoldFrame();
            yield return GalleryFrame(dir,"05-Lot.png",report);
            WalkTo(0);
            Interact(true);
            yield return PadClick(853,494);
            VerifyShift(page==Page.Game && markedLocker==null && waypoint.HasValue,"Blütenroute");
            WalkTo(1);
            Interact(true);
            VerifyShift(page==Page.Colleague && suggestion?.Id==UpgradeId.Scraper,"Brunos erster Tipp");
            yield return new WaitForSecondsRealtime(.48f);
            yield return GalleryFrame(dir,"06-Bruno.png",report);
            yield return PadClick(785,543);
            VerifyShift(talkStory,"Brunos Geschichte");
            yield return GalleryFrame(dir,"07-Strecke.png",report);
            yield return PadClick(852,444);
            yield return PadClick(854,445);
            VerifyShift(page==Page.Game && buildGoal?.Id==UpgradeId.Scraper && a.Money==money &&
                !a.Owns(UpgradeId.Scraper) && field.Revision==revision,"Beratung verändert den Spielstand");
            WalkTo(1); Interact(true);
            yield return PadClick(845,445);
            VerifyShift(page==Page.SkillTree && skillSelected==UpgradeId.Scraper && !talkLens,"Vorschau der Empfehlung");
            CloseSkillTree();
            a.Money=65*Economy.Coin;
            VerifyShift(economy.Buy(id,UpgradeId.Scraper),"Kauf");
            WalkTo(1); Interact(true);
            VerifyShift(suggestion!=null && suggestion.Id!=UpgradeId.Scraper && !economy.Has(id,suggestion.Id),"Neue Empfehlung");
            yield return new WaitForSecondsRealtime(.65f);
            yield return GalleryFrame(dir,"08-Tipp.png",report);
            SetPage(Page.Game);
            gamepad.Clear();
            cc.enabled=true; rig.ResetToDeck();
            report.AppendLine("Leni führt zur ersten Fundkassette und zur nächsten Bernsteinblüte. Bruno empfiehlt den Handschaber und nach dem Kauf "+Advice()?.Name+".");
            report.AppendLine("Beide Geschichten und Controller-Aktionen durchlaufen. Kamera, Wachsfeld und Guthaben nach der Beratung unverändert.");
            EndSession();
        }
    }
}
