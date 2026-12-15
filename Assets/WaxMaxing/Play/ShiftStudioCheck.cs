using System;
using System.Collections;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        IEnumerator StudioFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(site.HasTowers && proofTarget && friends!=null,"Kerzenstube benötigt den Gießhof.");
            teachPlayer=false;
            var id=net.LocalPlayerId;
            var cc=rig.GetComponent<CharacterController>(); cc.enabled=false;
            var bruno=friends[1];
            rig.transform.position=bruno.Body.position+Vector3.forward*1.67f;
            rig.Eye.transform.LookAt(bruno.Face);
            Interact(true);
            yield return PadClick(891,546);
            VerifyShift(page==Page.Studio && !economy.MayCast(0),"Vorschau nicht über Bruno erreichbar");
            yield return GalleryFrame(dir,"01-Kerzenstube.png",report);
            BackFromStudio();
            VerifyShift(page==Page.Colleague && !turntable,"Bruno nach Vorschau");
            SetPage(Page.Game);
            // Commission and colour unlocks are staged. All sculpting and casts
            // below go through the menu, pose, command and save paths.
            economy.CreditWax(id,0,12000); economy.Deposit(id);
            int queued=economy.Queued;
            long coins=economy.Get(id).Money;
            int revision=field.Revision;
            Vector3 eye=rig.Eye.transform.position;
            ToggleOrders();
            yield return PadClick(609,632);
            VerifyShift(page==Page.Studio && commission==0 && economy.MayCast(0),"Gussbuch");
            yield return PadClick(744,249);
            yield return PadClick(832,294);
            VerifyShift(shapePage==1 && working.Width(5)==13,"Weitere Formen");
            ulong pearl=working.Bits;
            yield return PadClick(247,664);
            VerifyShift(working.Bits!=pearl,"Handkontur glätten");
            yield return PadClick(889,249);
            VerifyShift(working.Bits==pearl,"Glätten zurück");
            yield return PadClick(1024,249);
            VerifyShift(working.Bits!=pearl,"Glätten vor");
            var smooth=working;
            yield return PadClick(369,665);
            for(int j=0;j<BeaconDesign.Steps;j++) VerifyShift(working.Width(j)==smooth.Width(BeaconDesign.Steps-1-j),"Umdrehen");
            yield return PadClick(991,423);
            VerifyShift(working.Trim==smooth.Ground && working.Ground==smooth.Trim,"Farben tauschen");
            var draft=working.Bits;
            yield return PadClick(1070,122);
            yield return PadClick(691,122);
            VerifyShift(commission==0 && draft==working.Bits,"Entwurf bleibt beim Wechsel erhalten");
            yield return PadClick(724,249);
            yield return PadClick(828,294);
            yield return PadClick(951,341);
            yield return PadClick(834,386);
            yield return PadClick(968,459);
            yield return PadClick(827,505);
            var prior=working;
            VerifyShift(prior.Width(2)==15 && prior.Ground==4 && prior.Trim==1 && prior.Pattern==3 && prior.Twist==1,
                "Farbe, Form oder Muster · "+prior.Width(2)+" / "+prior.Ground+" / "+prior.Trim+" / "+prior.Pattern+" / "+prior.Twist);
            yield return PadClick(493,421);
            VerifyShift(working.Bits!=prior.Bits && working.Width(5)>9,"Werkzeugdruck");
            yield return PadClick(891,252);
            VerifyShift(working.Bits==prior.Bits,"Rückgängig");
            yield return PadClick(464,421);
            yield return GalleryFrame(dir,"02-Formen.png",report);
            ulong cast=working.Bits;
            yield return PadClick(965,634);
            VerifyShift(castingLight && !panoramic && !economy.Lantern(0).Made && candleGlass.Volume>30,"Glasform aufsetzen");
            float previous=-1;
            for(int i=0;i<=200;i++)
            {
                float high=candleGlass.HeightAt(i/200f);
                VerifyShift(high>previous && high<12.2f,"Volumenkurve "+i);
                previous=high;
            }
            yield return GalleryFrame(dir,"02a-Glasform.png",report);
            yield return ProofPress(new Vector2(446,342),true);
            for(int i=0;i<180 && lightAmount<.37f;i++) yield return null;
            VerifyShift(lightHand && candleGlass.Flowing && lightAmount>.3f && lightAmount<.75f,"Kanne halten");
            yield return GalleryFrame(dir,"02b-Wachsguss.png",report);
            yield return ProofPress(new Vector2(446,342),false);
            float pause=lightAmount;
            yield return new WaitForSecondsRealtime(.32f);
            VerifyShift(lightAmount==pause && !candleGlass.Flowing && !economy.Lantern(0).Made,"Guss hält an");
            yield return GalleryFrame(dir,"02c-Pause.png",report);
            yield return PadClick(829,553);
            VerifyShift(!castingLight && working.Bits==cast && !economy.Lantern(0).Made,"Zurück zum Entwurf");
            yield return PadClick(965,634);
            yield return ProofPress(new Vector2(790,409),true);
            for(int i=0;i<80 && lightAmount<.1f;i++) yield return null;
            VerifyShift(castingLight && lightHand && lightAmount>0,"Gießtaste halten");
            yield return ProofPress(new Vector2(790,409),false);
            yield return PadClick(825,479);
            for(int i=0;i<310 && castingLight;i++) yield return null;
            VerifyShift(panoramic && economy.Lantern(0).Bits==cast && LightsInValley==1,"Guss quittieren · "+castNotice);
            yield return new WaitForSecondsRealtime(1.76f);
            yield return GalleryFrame(dir,"03-Seilbahn.png",report);
            VerifyShift(economy.Queued==queued && economy.Get(id).Money==coins && field.Revision==revision,"Doppelte Entnahme beim Guss");
            yield return PadClick(817,653);
            VerifyShift(page==Page.Game && Vector3.Distance(eye,rig.Eye.transform.position)<.01f,"Kamerarückgabe nach Guss");
            cc.enabled=true; rig.ResetToDeck(); EndSession();
            yield return StartQuarryCheck();
            VerifyShift(economy.Lantern(0).Bits==cast && !economy.MayCast(1) && LightsInValley==1,"Tallicht nach Laden");
            report.AppendLine("Bruno und Gussbuch, Vorschau, Handkontur, Rückgängig, Muster, Farbe, erster Guss. Kasse, Ofen und Feld beim Gestalten identisch.");
            for(int i=0;i<3220;i++)
            {
                economy.CreditWax(id,i<400?2:i<425?1:0,24000);
                economy.Deposit(id); economy.Tick(20000);
            }
            VerifyShift(economy.Phase==5,"Prüfauftrag Stufe 5");
            ToggleOrders(); OpenStudio();
            VerifyShift(commission==1,"Nächster freier Platz");
            for(int i=1;i<BeaconDesign.Count;i++)
            {
                LoadCommission(i);
                yield return GalleryFrame(dir,"04-Entwurf-"+i+".png",report);
                yield return PadClick(947,631);
                VerifyShift(castingLight && !panoramic,"Gussbereit "+i);
                yield return PadClick(825,479);
                for(int j=0;j<310 && castingLight;j++) yield return null;
                VerifyShift(panoramic && economy.Lantern(i).Bits==working.Bits,"Tallicht "+i);
                yield return new WaitForSecondsRealtime(.86f);
                yield return GalleryFrame(dir,"05-Licht-"+i+".png",report);
                yield return PadClick(641,654);
                VerifyShift(!panoramic,"Am Drehrad "+i);
            }
            VerifyShift(LightsInValley==6,"Lichter im Tal");
            var snapshot=ReadSnapshot(Capture(),out var ledger);
            for(int i=0;i<BeaconDesign.Count;i++)
                VerifyShift(ledger.Lantern(i).Bits==economy.Lantern(i).Bits,"Übertragung Licht "+i);
            VerifyShift(snapshot.Revision==field.Revision,"Wachs nach Guss");
            // A second artist can finish while this player's jug is in hand.
            // Check the optimistic conflict without launching another game.
            LoadCommission(1);
            var old=economy.Lantern(1);
            ChangeLamp(old.Turn(3,(old.Width(3)+3)%16));
            BeginLightPour();
            VerifyShift(castingLight,"Zweiter Entwurf vor der Änderung");
            lightHand=true;
            for(int j=0;j<20;j++) AdvanceLightPour(.0333f);
            var replacement=old.Turn(3,(old.Width(3)+5)%16);
            VerifyShift(lightAmount>0 && economy.TurnBeacon(id,1,old.Bits,replacement),"Anderer Entwurf");
            AdvanceLightPour(.0333f);
            VerifyShift(!castingLight && !candleGlass.Flowing && !panoramic &&
                economy.Lantern(1).Bits==replacement.Bits && working.Bits!=replacement.Bits,"Anderer Guss bleibt bestehen");
            yield return PadClick(959,632);
            VerifyShift(!castingLight && working.Bits==replacement.Bits && priorCast==replacement.Bits,
                "Neuen Guss übernehmen");
            report.AppendLine("Während des Eingießens geänderter Stand erkannt. Die Kanne stoppt. Die geänderte Kerze bleibt im Tal.");
            report.AppendLine("Formen auf beiden Seiten, Glätten, Umdrehen, Farben tauschen, Entwurfswechsel, Glasform, Kanne direkt und per Gießtaste, Pause, Abbruch, Automatik und 201 Messpunkte am Wachsstand.");
            report.AppendLine("Alle sechs Tallichter gegossen und als Teil des Beitrittsstands eingelesen. Jeweils dieselbe vollständige Kontur.");
            gamepad.Clear(); EndSession();
        }
    }
}
