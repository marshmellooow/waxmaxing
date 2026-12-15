using System.Collections;
using System.Text;
using WaxMaxing.Domain;
using WaxMaxing.World;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool RouteInView()
        {
            var inside=Inset(atlasArea,24);
            return waypoint.HasValue && inside.Contains(atlas.Pin(rig.transform.position)) &&
                inside.Contains(atlas.Pin(waypoint.Value));
        }

        IEnumerator CheckJourneyPage(int chapter,string dir,string name,StringBuilder report)
        {
            if(page==Page.Game) ToggleOrders();
            if(leaf!=BookPart.Journey) yield return PadClick(430,100);
            gamepad.Clear();
            VerifyShift(page==Page.Orders && leaf==BookPart.Journey && JourneyChapter==chapter,
                "Hauptziel "+chapter+" im Gussbuch, aktuell "+JourneyChapter+" / "+page+" / "+leaf);
            yield return GalleryFrame(dir,name+".png",report);
        }

        IEnumerator CheckJourneyAward(Milestone kind,int stage,string dir,string name,StringBuilder report)
        {
            VerifyShift(queuedAward.Kind==kind && activeAward.Kind==Milestone.None,
                "Meilenstein wartet hinter dem Menü "+kind+" / "+queuedAward.Kind+" / "+activeAward.Kind);
            ToggleOrders();
            gamepad.Clear();
            noticeUntil=0;
            yield return null;
            yield return null;
            VerifyShift(page==Page.Game && activeAward.Kind==kind && activeAward.Stage==stage &&
                queuedAward.Kind==Milestone.None,"Meilenstein im Spiel "+kind+" / "+stage);
            badgeAge=.86f;
            yield return GalleryFrame(dir,name+".png",report);
            if(stage==1)
            {
                sampledSteadyUi=true;
                yield return GalleryFrame(dir,"02-Ruhige-Anzeige.png",report);
                sampledSteadyUi=null;
            }
            badgeAge=BadgeLife;
            // A capture may resume at end of frame, after LateUpdate ran.
            // Let the game consume the expiry before checking for another cue.
            yield return new UnityEngine.WaitForEndOfFrame();
            yield return null;
            GoldFrame();
            VerifyShift(activeAward.Kind==Milestone.None && queuedAward.Kind==Milestone.None,
                "Keine doppelte Stufenmeldung nach Ablauf "+activeAward.Kind+" / "+queuedAward.Kind+" / "+badgeAge);
        }

        IEnumerator CheckBoardingDeck(string dir,StringBuilder report)
        {
            // No wax floor to hide a missing collider. Drop onto both levels and
            // walk across the raised tread using the actual player capsule.
            int x=economy.Landing.Left,z=economy.Landing.Near;
            yield return GalleryExcavation(x,0,z+24,x+24,field.ZeroRow-48,z+48);
            Vector3 deck=digView.AssemblyPoint(0,1);
            surface.SetFocus(deck,deck+Vector3.forward);
            surface.Flush();
            var body=rig.GetComponent<CharacterController>();
            void Drop(Vector3 target)
            {
                body.enabled=false;
                rig.transform.SetPositionAndRotation(target+Vector3.up*1.75f,Quaternion.identity);
                body.enabled=true;
                Physics.SyncTransforms();
                body.Move(Vector3.down*2.7f);
                body.Move(Vector3.down*.12f);
                VerifyShift(body.isGrounded && Mathf.Abs(rig.transform.position.y-target.y)<.055f,
                    "Stand auf dem Steg "+(target-deck)+" bei "+(rig.transform.position-deck));
                VerifyShift(Physics.Raycast(target+Vector3.up*.23f,Vector3.down,out var floor,.39f,SolidSurfaces,
                    QueryTriggerInteraction.Ignore) && floor.collider.gameObject.layer==8,"Metallboden statt Wachs");
            }
            foreach(float side in new[]{-1f,0,1f})
                foreach(float along in new[]{-2.27f,-.55f,1.06f})
                {
                    // The player's radius + skin is 29.8 cm. Keep the
                    // capsule just clear of the handrail when testing the tread.
                    float width=along< -2?1.26f:along<0?1.06f:.98f;
                    Drop(deck+new Vector3(side*width,along>0?.15f:0,along));
                }
            foreach(float side in new[]{-1f,1f})
            {
                Drop(deck-Vector3.forward*.6f);
                for(int i=0;i<20;i++) body.Move(new Vector3(side*.1f,-.06f,0));
                float travelled=(rig.transform.position.x-deck.x)*side;
                VerifyShift(travelled>=.99f && travelled<1.23f && body.isGrounded,"Seitengeländer "+travelled);
            }
            Drop(deck+Vector3.back*2.28f);
            var guest=new Visitor { Feet=rig.transform.position,GroundHeight=rig.transform.position.y };
            for(int i=1;i<=41;i++)
            {
                body.Move(new Vector3(0,-.047f,.08f));
                var p=rig.transform.position;
                VerifyShift(AllowGuestStep(net.LocalPlayerId,guest,new Pose{Feet=p},p-guest.Feet,i*.05f,.05f),
                    "Koop-Schritt auf dem Steg "+i);
                guest.Feet=p;
            }
            VerifyShift(body.isGrounded && guest.AirSince==0 && guest.Feet.z>deck.z+.87f && guest.Feet.y>deck.y+.10f,
                "Hintere Stufe des Stegs ist begehbar "+(guest.Feet-deck));
            Drop(deck+Vector3.back*2.24f);
            rig.Eye.transform.LookAt(deck+Vector3.forward*.6f+Vector3.up*.44f);
            yield return GalleryFrame(dir,"12b-Einstiegsplattform.png",report);
            rig.ResetToDeck();
            report.AppendLine("Einstiegsplattform ohne Wachs darunter. Neun Landungen an Rand und Mitte, beide Ebenen, beide Seitengeländer und 41 Schritte mit Koop-Bodenprüfung.");
        }

        IEnumerator JourneyFrames(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            surface.Flush();
            showFps=teachPlayer=false;
            tutorialStep=TutorialStep.Skipped;
            var id=net.LocalPlayerId;
            GoldFrame();
            VerifyShift(queuedAward.Kind==Milestone.None && activeAward.Kind==Milestone.None,"Kein Aufstieg beim Laden");
            yield return CheckJourneyPage(0,dir,"01-Hauptziel",report);
            for(int stage=1;stage<=5;stage++)
            {
                var p=economy.Study(stage);
                if(p.MissingSampleWu>0) BenchWax(economy,id,(int)p.MissingSampleWu*Economy.Wu,p.Sample);
                BenchWax(economy,id,(int)economy.Study(stage).MissingWu*Economy.Wu);
                RefreshDig();
                GoldFrame();
                VerifyShift(economy.Phase==stage && (stage<3 || economy.HasPilot),"Freischaltung "+stage);
                yield return CheckJourneyPage(stage,dir,"03-Kapitel-"+stage,report);
                if(stage==3)
                {
                    VerifyShift(queuedAward.Pilot,"Forschung und Autopilot zusammengefasst");
                    yield return PadClick(1044,540);
                    yield return null;
                    gamepad.Clear();
                    VerifyShift(AtlasOpen && tracingSignal && RouteInView() && !finalSurvey.Revealed,
                        "Signal ab Stufe 3 ohne vorzeitige Enthüllung");
                    yield return GalleryFrame(dir,"04-Funksignal.png",report);
                    ToggleOrders(); ClearDestination();
                    ToggleOrders();
                }
                if(stage==5)
                {
                    yield return PadClick(805,540);
                    VerifyShift(page==Page.SkillTree && skillSelected==UpgradeId.FinalHeat && !economy.FinaleUnlocked,
                        "Hauptziel verlinkt den Kern ohne Kauf");
                    CloseSkillTree();
                    VerifyShift(page==Page.Orders && leaf==BookPart.Journey,"Rückkehr zum Hauptziel");
                }
                yield return CheckJourneyAward(Milestone.Research,stage,dir,"05-Aufstieg-"+stage,report);
                if(stage<5) ToggleOrders();
            }
            report.AppendLine("Alle fünf Stufen nacheinander. Stufe 3 mit Autopilot und Signal, Stufe 5 mit Link zum Kern. Keine Wiederholung beim Schließen des Buchs.");
            ToggleOrders();
            VerifyShift(economy.IssueTestFleet(),"Kern im isolierten Prüfprofil");
            RefreshDig(); GoldFrame();
            yield return CheckJourneyPage(6,dir,"06-Kern",report);
            yield return PadClick(805,540);
            VerifyShift(AtlasOpen && tracingSignal && signalZone<0 && waypoint.HasValue,"Fundstelle auf der Karte");
            yield return CheckJourneyAward(Milestone.Core,5,dir,"07-Kern-aktiv",report);
            ToggleOrders();
            int offset=field.ZeroRow-48;
            var bay=economy.Landing;
            int x=bay.Left,z=bay.Near;
            VerifyShift(field.LayoutSeed!=0 && x==digSite.Landing.Left && z==digSite.Landing.Near,"Standort des neuen Reviers");
            yield return GalleryExcavation(28,offset+3,88,32,offset+6,91);
            RefreshDig();
            VerifyShift(!finalSurvey.Revealed && signalZone<0,"Der alte Fundort darf kein Schiff auslösen");
            var point=digSite.RevealTarget;
            int sx=(int)(point.X/WaxField.Cell),sz=(int)(point.Z/WaxField.Cell);
            VerifyShift(waypoint.HasValue && Mathf.Abs(waypoint.Value.x-point.X)<.3f &&
                Mathf.Abs(waypoint.Value.z-point.Z)<.3f,"Freilegung über dem kartierten Signal");
            yield return GalleryExcavation(sx-2,offset+3,sz-2,sx+3,offset+7,sz+3);
            RefreshDig(); GoldFrame();
            VerifyShift(tracingSignal && signalZone==0 && waypoint.HasValue && !finalSurvey.Ready,"Erstes Teilziel nach Fund");
            yield return CheckJourneyPage(7,dir,"08-Bergung",report);
            yield return CheckJourneyAward(Milestone.Hull,5,dir,"09-Entdeckt",report);
            ToggleOrders();
            yield return GalleryExcavation(x,offset,z+24,x+24,offset+16,z+48);
            RefreshDig(); GoldFrame();
            VerifyShift(signalZone==1 && NextZone()==1,"Wegpunkt zu den Wachstanks");
            yield return GalleryExcavation(x+24,offset,z+24,x+56,offset+16,z+48);
            RefreshDig(); GoldFrame();
            VerifyShift(signalZone==2 && NextZone()==2,"Wegpunkt zum Startschacht");
            yield return CheckJourneyPage(7,dir,"10-Abschnitte",report);
            yield return GalleryExcavation(x+24,offset,z,x+56,field.Height,z+24);
            RefreshDig(); GoldFrame();
            VerifyShift(!tracingSignal && !waypoint.HasValue && !LocalReady && !economy.Completed && !LaunchPlaying,
                "Markierung endet, Start bleibt freiwillig");
            yield return CheckJourneyPage(8,dir,"11-Startfreigabe",report);
            yield return CheckJourneyAward(Milestone.Ready,5,dir,"12-Bereit",report);
            yield return GalleryFrame(dir,"12-Nach-dem-Siegel.png",report);
            ClearMilestones(); ReadMilestones(); GoldFrame();
            VerifyShift(activeAward.Kind==Milestone.None && queuedAward.Kind==Milestone.None,"Keine Meldung beim Wiedereinstieg");
            yield return CheckBoardingDeck(dir,report);
            VerifyShift(economy.CompleteFinale(),"Abschluss des Testprofils");
            GoldFrame();
            yield return CheckJourneyPage(9,dir,"13-Freie-Schicht",report);
            report.AppendLine("Hülle und alle drei Zonen im Prüffeld freigelegt. Wegpunkt wechselt automatisch bis zur freiwilligen Startfreigabe. Danach freie Schicht.");
        }
    }
}
