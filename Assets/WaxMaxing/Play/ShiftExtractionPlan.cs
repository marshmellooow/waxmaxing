using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool showExtraction,draftPlan;
        int targetChoice,machineChoices;
        float stopPlanUntil;
        PlanStatus lastPlanStatus;
        static readonly int[] PlanGoals={3,4,5,ExtractionPlan.LaunchSite,10,25,50};
        bool WaitingForCore=>economy.Plan.Active && economy.Plan.WithSalvage &&
            economy.Phase>=5 && !economy.FinaleUnlocked;

        void ShowExtraction(bool renew=false)
        {
            if(!economy.MotorPool || !economy.HasPilot) return;
            showExtraction=true;
            stopPlanUntil=0;
            draftPlan=renew || economy.Plan.Status==PlanStatus.None;
            targetChoice=economy.Phase<5?5:10;
            machineChoices=7;
            garageMessageUntil=0;
        }
        static string GoalName(int goal)=>goal==ExtractionPlan.LaunchSite?"Startplatz":
            goal<=5?"Stufe "+goal:Weight(goal*1000000L);
        static string PlanLabel(PlanStatus state)
        {
            switch(state)
            {
                case PlanStatus.Working:return "Läuft";
                case PlanStatus.Paused:return "Pausiert";
                case PlanStatus.Reached:return "Ziel erreicht";
                case PlanStatus.Stopped:return "Beendet";
                case PlanStatus.Exhausted:return "Kein freies Feld";
                default:return "Vorschau";
            }
        }
        static string PlanClock(long ms)=>(ms/60000).ToString("00")+" min "+(ms/1000%60).ToString("00")+" s";

        void ObservePlan(bool first)
        {
            var p=economy.Plan;
            if(p.Active) draftPlan=false;
            if(first || lastPlanStatus==p.Status) { lastPlanStatus=p.Status; return; }
            lastPlanStatus=p.Status;
            if(p.Status==PlanStatus.Reached || p.Status==PlanStatus.Exhausted || p.Status==PlanStatus.Stopped)
            {
                MotorNotice("Abbauplan   ·   "+PlanLabel(p.Status)+"   ·   "+Weight(p.Output));
                if(p.Status==PlanStatus.Reached) sound.Cue("study");
                if(owner) saveAt=Mathf.Min(saveAt,Time.unscaledTime+2.2f);
            }
        }

        void DrawExtractionPlan()
        {
            var plan=economy.Plan;
            bool preview=draftPlan && !plan.Active;
            if(preview && targetChoice<=economy.Phase) targetChoice=economy.Phase<5?5:10;
            int goal=preview?targetChoice:plan.Goal, slots=preview?machineChoices:plan.Slots;
            bool siteGoal=goal==ExtractionPlan.LaunchSite;
            bool research=goal<=5 || siteGoal;
            bool cleared=economy.Completed || finalSurvey!=null && finalSurvey.Ready;
            bool mayStart=owner && preview && economy.CanStartPlan(goal,slots) && !(siteGoal && cleared);
            const float width=974,height=660;
            float x=(canvasW-width)*.5f,y=(canvasH-height)*.5f;
            Fill(new Rect(0,0,canvasW,canvasH),new Color(.106f,.065f,.087f,.58f));
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            Write(x+30,y+14,221,54,"Abbauplan",heading);
            Write(x+275,y+19,475,23,preview?"SCHICHTLEITUNG   /   ZIEL WÄHLEN":"SCHICHTLEITUNG   /   "+PlanLabel(plan.Status).ToUpperInvariant(),caption);
            Write(x+275,y+43,477,22,"Forschung   ·   Stufe "+economy.Phase+"      /      Werkpost "+(economy.FreightOn?"aktiv":"aus"),small);
            if(Button(x+758,y+19,186,45,gamepad.Active?"Fuhrpark   ·   B":"Fuhrpark   ·   Esc"))
            { showExtraction=false; return; }
            WaxInterface.Rule(new Rect(x+30,y+76,914,2));
            if(preview)
            {
                Write(x+30,y+92,417,30,"Forschung und Bergung",hudTitle);
                Write(x+30,y+122,420,24,"Startplatz schließt die Bergung nach Stufe 5 ein.",small);
                Write(x+30,y+213,417,30,"Feste Fördermenge",hudTitle);
                Write(x+30,y+243,430,24,"Hier zählt nur der Abbau dieses Plans.",small);
                for(int i=0;i<PlanGoals.Length;i++)
                {
                    int n=PlanGoals[i];
                    GUI.enabled=owner && n>economy.Phase && !(n==ExtractionPlan.LaunchSite && cleared);
                    bool click=i<4?Button(x+30+i*100,y+155,i==3?127:92,46,GoalName(n),goal==n):
                        Button(x+30+(i-4)*145,y+276,137,46,GoalName(n),goal==n);
                    if(click)
                    {
                        targetChoice=n;
                        if(n==ExtractionPlan.LaunchSite) machineChoices|=4;
                    }
                }
                GUI.enabled=true;
            }
            else
            {
                Write(x+30,y+92,185,35,"Schichtbericht",hudTitle);
                Write(x+220,y+93,235,35,PlanForecast(plan),rightValue);
                PlanLine(x+30,y+140,"Abgebaut",Weight(plan.Output));
                PlanLine(x+30,y+181,"Laufzeit",PlanClock(plan.ElapsedMs));
                float rate=plan.ElapsedMs>0?plan.Output/(float)plan.ElapsedMs:0;
                PlanLine(x+30,y+222,"Im Schnitt",SpeedLabel(rate));
                PlanLine(x+30,y+263,"Felder begonnen",plan.Plots.ToString("N0",WorkshopCulture));
            }
            float col=x+490;
            WaxInterface.Well(new Rect(col,y+93,454,229));
            Write(col+19,y+106,416,28,siteGoal?"Stufe 5   /   Startplatz":
                (research?"Forschung   /   ":"Förderziel   /   ")+GoalName(goal),hudTitle);
            if(siteGoal && economy.Phase>=5) PlanSalvage(col+19,y+145);
            else
            {
                long progress=research?economy.Study().Gathered:preview?0:plan.Output;
                PlanMeter(col+19,y+149,research?"Im Revier":"Im Plan",progress,economy.PlanTarget(goal));
                if(research) PlanMeter(col+19,y+214,"Salbei",economy.Extracted(2),economy.PlanSage(goal));
                else Write(col+19,y+217,414,68,"Die Flotte hält bei der gewählten Menge an. Die Werkpost liefert Restladungen danach weiter aus.",hudDetail);
            }
            if(siteGoal && !preview && plan.Active && PlanAvailable && !economy.FinaleUnlocked)
            {
                bool ordered=economy.PurchasePlan(net.LocalPlayerId)==UpgradeId.FinalHeat;
                if(Button(col+19,y+270,416,41,ordered?"Kaufplan für den Kern ansehen":"Hochtemperaturkern einplanen",!ordered))
                { OpenPurchasePlan(UpgradeId.FinalHeat); return; }
            }
            else Write(col+19,y+283,418,23,!siteGoal?"Ohne automatische Käufe. Der Kaufplan bleibt separat.":
                economy.FinaleUnlocked?"Kern bereit. Ihr löst den Start selbst aus.":"Hochtemperaturkern ab Stufe 3 separat einplanen.",small);

            Write(x+30,y+345,352,29,preview?"Fahrzeuge einteilen":plan.Active?"Fahrzeuge im Einsatz":"Fahrzeuge im Plan",hudTitle);
            Write(x+397,y+347,545,26,preview?"Klicke zum Einteilen oder Freigeben.":"Deine Einzelaufträge bleiben unabhängig.",rightValue);
            for(int i=0;i<3;i++)
                DrawPlanCard(i,x+30+i*308,y+383,(slots & (1<<i))!=0,preview,siteGoal && economy.Phase==5 && i!=2 && (preview || plan.Active));

            string hint=!owner?"Der Host steuert den gemeinsamen Abbauplan. Du kannst im Fuhrpark mitfahren.":
                !economy.FreightOn?"Die Werkpost ist aus. Schalte sie im Fuhrpark ein, damit volle Behälter wieder frei werden.":
                preview && siteGoal && cleared?"Der Startplatz ist bereits offen. Wähle eine Fördermenge für die freie Schicht.":
                preview && siteGoal && (slots&4)==0?"Teile die Tiefenkrabbe für die Bergung ein. Sie kommt ab Stufe 4 dazu.":
                preview && !mayStart?"Teile mindestens ein bereits freigeschaltetes Fahrzeug ein.":
                preview && siteGoal?"Die Flotte forscht bis Stufe 5. Mit dem Kern legt die Tiefenkrabbe danach das Schiff frei. Du bestätigst Käufe und Start selbst.":
                preview?"Freie Maschinen suchen selbst neue Felder. Neu freigeschaltete Fahrzeuge kommen dazu, wenn du sie hier einteilst.":
                plan.Status==PlanStatus.Exhausted?"Kein geeignetes Feld mehr frei. Wähle im Fuhrpark eine Fläche von Hand.":
                siteGoal && plan.Status==PlanStatus.Reached?"Der Startplatz ist frei. Kehre zur Figur zurück und melde dich mit "+ActionHint("Ready")+" bereit.":
                siteGoal && plan.Active?SalvageHint():
                plan.Active?"Fahrten, Einzelaufträge und der Startplatz haben Vorrang. Die Pause gilt nur für die eingeteilten Aufträge.":
                "Die Maschinen sind wieder frei. Ladung und abgebaute Flächen bleiben erhalten.";
            if(Time.unscaledTime<garageMessageUntil) hint=garageMessage;
            Write(x+31,y+496,909,54,hint,hudDetail);
            WaxInterface.Rule(new Rect(x+30,y+560,914,2));
            if(IconKey(new Rect(x+30,y+580,224,53),Sign.Map,"Zur Revierkarte")) { ShowVehicleMap(); return; }
            if(!owner) return;
            if(preview)
            {
                GUI.enabled=mayStart;
                if(Button(x+547,y+580,397,53,siteGoal?"Bis zum Startplatz arbeiten":
                    research?"Bis "+GoalName(goal)+" abbauen":GoalName(goal)+" abbauen",true))
                    MotorSend(MotorAction.Plan,0,ExtractionPlan.Order(goal,siteGoal && economy.Phase==5?4:slots));
                GUI.enabled=true;
            }
            else if(plan.Active)
            {
                bool paused=plan.Status==PlanStatus.Paused;
                if(Button(x+292,y+580,349,53,Time.unscaledTime<stopPlanUntil?"Wirklich stoppen? Erneut drücken":"Abbauplan stoppen"))
                {
                    if(Time.unscaledTime<stopPlanUntil) { stopPlanUntil=0; MotorSend(MotorAction.Plan); }
                    else stopPlanUntil=Time.unscaledTime+3;
                    return;
                }
                if(Button(x+653,y+580,291,53,paused?"Plan fortsetzen":"Plan pausieren",paused))
                { stopPlanUntil=0; MotorSend(MotorAction.PlanPause,0,paused?0:1); }
            }
            else if(Button(x+547,y+580,397,53,"Neuen Abbauplan erstellen",true)) ShowExtraction(true);
        }

        string PlanForecast(ExtractionPlan p)
        {
            if(!p.Active) return "";
            if(p.Status==PlanStatus.Paused) return "Pausiert";
            if(WaitingForCore) return "Kern fehlt";
            bool running=false,paused=false,full=false;
            for(int i=0;i<3;i++)
            {
                if(!p.Assigned(i)) continue;
                var m=economy.Motor(i);
                if(m.Paused) paused=true;
                else if(m.Full) full=true;
                else running=true;
            }
            if(!running) return full?"Behälter voll":paused?"Fahrzeuge pausieren":"Wartet auf Fahrzeug";
            if(p.WithSalvage && economy.Phase>=5) return "Bergung läuft";
            if(!economy.FreightOn) return "Werkpost aus";
            var study=economy.Study();
            if(p.Research && study.Gathered>=study.Goal*(long)Economy.Wu) return "Sucht Salbeiwachs";
            int seconds=economy.PlanSeconds();
            if(seconds<0) return "Wartet auf Fahrzeug";
            return (p.Research?"Menge":"Rest")+(seconds<60?" < 1 min":" ca. "+((seconds+59)/60)+" min");
        }

        string SalvageHint()
        {
            if(economy.Plan.Status==PlanStatus.Paused) return "Der Abbauplan pausiert. Dein Kaufplan und die Werkpost laufen unabhängig weiter.";
            if(economy.Phase<3) return "Ab Stufe 3 kannst du hier den Kauf des Hochtemperaturkerns samt Vorstufen bestätigen.";
            if(!economy.FinaleUnlocked)
            {
                if(economy.PurchasePlan(net.LocalPlayerId)!=UpgradeId.FinalHeat)
                    return "Für die Bergung braucht die Flotte einen Hochtemperaturkern. Kaufe ihn selbst oder bestätige einen Kaufplan.";
                return economy.Phase<5?"Kaufplan aktiv. Die Bergung beginnt nach Stufe 5, sobald der Kern gekauft ist.":
                    "Die Flotte wartet auf den Kern. Prüfe im Kaufplan die nächste Stufe und deine Münzen.";
            }
            var m=economy.Motor(2);
            if(economy.Plan.Assigned(2)) return m.Paused?"Die Tiefenkrabbe pausiert. Setze ihre Fahrt im Fuhrpark fort.":
                "Die Tiefenkrabbe legt das Schiff frei. Im Fuhrpark kannst du mitfahren. Die beiden anderen Maschinen sind frei.";
            if(m.Busy || m.Paused) return "Die Tiefenkrabbe ist belegt. Nach der Fahrt übernimmt sie den Startplatz.";
            if(economy.Overlap(2,economy.Landing)>=0)
                return "Ein Einzelauftrag belegt den Startplatz. Die Tiefenkrabbe wartet auf ein freies Feld.";
            return "Die Tiefenkrabbe übernimmt die Bergung, sobald der Startplatz frei ist.";
        }

        void PlanSalvage(float x,float y)
        {
            if(!economy.FinaleUnlocked)
            {
                Write(x,y+5,412,30,"Stufe 5 erreicht",hudTitle);
                Write(x,y+40,412,79,"Sobald jemand den Hochtemperaturkern besitzt, kann die Tiefenkrabbe den Startplatz freilegen.",hudDetail);
                return;
            }
            var survey=digSite.Survey(true);
            for(int i=0;i<3;i++)
            {
                int percent=survey.ZonePercent[i];
                Write(x,y+39*i,247,26,survey.ZoneNames[i],small);
                Meter(new Rect(x+216,y+39*i+8,124,11),percent*.01f);
                Write(x+344,y+39*i,70,26,percent+" %",rightValue);
            }
        }

        void PlanLine(float x,float y,string title,string value)
        {
            Write(x,y,190,28,title,text);
            Write(x+190,y,234,28,value,rightValue);
            WaxInterface.Rule(new Rect(x,y+35,425,1));
        }
        void PlanMeter(float x,float y,string label,long amount,long total)
        {
            Write(x,y,114,25,label,caption);
            Write(x+115,y,298,25,Weight(amount)+" / "+Weight(total),rightValue);
            Meter(new Rect(x,y+30,415,13),total>0?amount/(float)total:0);
        }
        void DrawPlanCard(int slot,float x,float y,bool chosen,bool preview,bool released)
        {
            var m=economy.Motor(slot);
            if(released) chosen=false;
            bool selectable=preview && owner && !released;
            var bounds=new Rect(x,y,298,99);
            bool hover=selectable && bounds.Contains(PadPointer.Position);
            if(selectable && PadPointer.Button(bounds)) machineChoices^=1<<slot;
            Color color=FleetPaint[slot];
            CastFace(bounds,chosen?color:hover?Muted:new Color32(117,76,55,255),13);
            CastFace(new Rect(x+2,y+2,294,95),hover?GarageLit:chosen?Color.Lerp(GarageBase,color,.11f):GarageBase,11);
            Texture photo=motorYard?.Print(slot);
            if(photo && Event.current.type==EventType.Repaint)
            {
                var old=GUI.color;
                if(!chosen) GUI.color=old*new Color(1,1,1,.43f);
                GUI.DrawTexture(new Rect(x+2,y+11,106,77),photo,ScaleMode.ScaleToFit,true);
                GUI.color=old;
            }
            var plan=economy.Plan;
            string state=!chosen?"Frei für dich":m.UnlockPhase>economy.Phase?"Ab Stufe "+m.UnlockPhase:
                !preview && !plan.Active?"Freigegeben":plan.Assigned(slot)?MachineStatus(m):
                m.Busy || m.Paused?"Nach aktueller Fahrt":"Einsatzbereit";
            Write(x+115,y+8,177,23,chosen?!preview && !plan.Active?"IM PLAN":"EINGETEILT":"NICHT EINGETEILT",caption);
            Write(x+115,y+31,177,30,m.Name,hudTitle);
            Write(x+115,y+62,177,26,state,small);
        }
    }
}
