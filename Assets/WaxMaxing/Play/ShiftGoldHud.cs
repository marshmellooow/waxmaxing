using System;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly string[] OrderTitles={"Ofenlieferung","Fächerschnitte","Bernsteinblüten"};
        static readonly string[] OrderMarks={"fire","tool","mark"};
        static readonly string[] DieNames={"Fächer","Schwungrad","Kurier"};
        static readonly string[] DieOffers={"+28 % Schnittbreite beim Fächerschnitt.","Jeder volle Schnitt lädt 2 Punkte extra.","Ab halber Tasche läufst du 30 % schneller."};
        static readonly string[] DieMarks={"tool","gear","boot"};
        static readonly string[] StrataNames={"Helles Wachs","Honigwachs","Salbeiwachs","Tiefenwachs"};
        static readonly Color32[] LayerInk={
            new Color32(255,215,126,255),new Color32(255,159,104,255),
            new Color32(146,239,205,255),new Color32(226,186,255,255)};
        static readonly Color32 Mint=new Color32(140,238,211,255), DarkGlass=new Color32(39,23,26,209);
        GUIStyle amountInk,amountOutline,sightInk,paperHead,paperBody;
        enum BookPart { Orders,Research,Map,Sprint,Journey }
        BookPart leaf;
        Texture2D enamelPrints;
        Vector3? waypoint;

        void PrepareGoldInk()
        {
            if(amountInk!=null) return;
            amountInk=Label(text.font,19,Paper,true,TextAnchor.MiddleCenter);
            amountOutline=Label(text.font,19,Dark,true,TextAnchor.MiddleCenter);
            sightInk=Label(text.font,14,Paper,true,TextAnchor.MiddleCenter);
            paperHead=Label(heading.font,21,DraftInk,true);
            paperBody=Label(text.font,16,DraftInk,true);
            enamelPrints=Resources.Load<Texture2D>("Foundry/Gussmarken");
        }

        void BookPrint(Rect pos,int index)
        {
            var old=GUI.matrix;
            WaxInterface.RotateAbout(pos.center,index%2==0?-3:3);
            CastFace(new Rect(pos.x-3,pos.y-1,pos.width+6,pos.height+6),new Color32(38,17,13,139),3);
            CastFace(new Rect(pos.x-2,pos.y-2,pos.width+4,pos.height+4),Paper,3);
            GUI.DrawTextureWithTexCoords(pos,enamelPrints,Workshop.PrintArea(index),false);
            GUI.matrix=old;
        }

        string OrderProgress(OrderLine line)
        {
            int target=economy.Target(line);
            return Math.Min(economy.Progress(line),target).ToString("N0",WorkshopCulture)+" / "+
                target.ToString("N0",WorkshopCulture)+(line==OrderLine.Delivery?" WU":"");
        }

        void DrawOrders()
        {
            PrepareGoldInk(); SkillStyles(); SignStyles();
            if(leaf==BookPart.Map) { DrawAtlas();return; }
            Fill(new Rect(0,0,canvasW,canvasH),new Color32(31,21,28,119));
            const float width=944,height=632;
            float x=(canvasW-width)*.5f,y=(canvasH-height)*.5f;
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            Write(x+31,y+22,167,45,"Gussbuch",heading);
            Write(x+33,y+64,166,20,QuarryName(quarryNumber)+"   /   "+economy.Stamps+" Stempel",caption);
            if(IconKey(new Rect(x+200,y+34,140,46),Sign.Flag,"Hauptziel",leaf==BookPart.Journey)) leaf=BookPart.Journey;
            if(IconKey(new Rect(x+347,y+34,126,46),Sign.Jobs,"Aufträge",leaf==BookPart.Orders)) leaf=BookPart.Orders;
            if(IconKey(new Rect(x+480,y+34,137,46),Sign.Layers,"Forschung",leaf==BookPart.Research))
            {
                leaf=BookPart.Research;
                FindLayer(surveyLayer>=0?surveyLayer:economy.Study().Sample);
            }
            if(IconKey(new Rect(x+624,y+34,147,46),Sign.Map,"Revierkarte")) { leaf=BookPart.Map;return; }
            if(IconKey(new Rect(x+778,y+34,134,46),Sign.Clock,"Eilschicht",leaf==BookPart.Sprint)) leaf=BookPart.Sprint;
            WaxInterface.Rule(new Rect(x+29,y+99,885,2));
            bool raceBook=leaf==BookPart.Sprint,research=leaf==BookPart.Research;
            plotting=false;
            if(raceBook) DrawSprintBook(x+32,y+118);
            else if(research) DrawResearch(x+32,y+118);
            else if(leaf==BookPart.Journey)
            {
                DrawJourney(x+32,y+118);
                if(page!=Page.Orders || leaf!=BookPart.Journey) return;
                WaxInterface.Rule(new Rect(x+29,y+546,885,2));
                Write(x+35,y+560,667,43,JourneyFooter(),signValue);
                if(IconKey(new Rect(x+734,y+562,178,46),Sign.Back,"Zurück")) ToggleOrders();
                return;
            }
            else DrawStamps(x+32,y+118);
            WaxInterface.Rule(new Rect(x+29,y+546,885,2));
            bool main=leaf==BookPart.Orders;
            Write(x+33,y+557,main?327:research?413:680,28,research?"Klicke in den Schnitt, um die Sonde zu setzen.":raceBook?"Du behältst Wachs und Münzen.":
                networked?economy.OnlineCount+" am Ofen   ·   Gemeinsame Münzen":Money(economy.Get(net.LocalPlayerId).Money)+" Münzen",small);
            string post=economy.Stamps<Economy.FreightStamps?"Talpost ab fünf Stempeln":ActionHint("Dispatch")+"   Talpost  ·  "+economy.Get(net.LocalPlayerId).Postage+" Schwung";
            Write(x+33,y+585,main?327:research?413:680,30,research?"Abbau von allen, Pads und Fahrzeugen zählt sofort.":raceBook?(networked?"Die Uhr läuft im Koop weiter.":"Die Uhr pausiert im Menü."):post,caption);
            if(research && IconKey(new Rect(x+465,y+562,258,46),Sign.Layers,"Stufen und Baupläne"))
            { OpenResearchGuide(); return; }
            if(main && IconKey(new Rect(x+367,y+562,174,46),Sign.Drop,"Tallichter  "+LightsInValley+"/6")) { OpenStudio(); return; }
            if(main && IconKey(new Rect(x+551,y+562,173,46),Sign.Crew,"Flugteam  "+FleetCount+"/4")) { OpenFleet(); return; }
            if(IconKey(new Rect(x+734,y+562,178,46),Sign.Back,"Zurück")) ToggleOrders();
        }

        Rect OrdersFilm=>new Rect((canvasW-944)*.5f+488,(canvasH-632)*.5f+470,424,49);
        void DrawStamps(float x,float y)
        {
            GUI.DrawTexture(new Rect(x,y,436,410),planPaper,ScaleMode.StretchToFill);
            Write(x+24,y+12,389,39,"Deine Aufträge",paperHead);
            for(int i=0;i<3;i++)
            {
                var line=(OrderLine)i;
                float top=y+56+i*113;
                bool done=economy.Reward(line)==0;
                CastFace(new Rect(x+22,top,390,1.3f),new Color32(145,102,57,125),.5f);
                BookPrint(new Rect(x+23,top+25,54,54),i);
                Write(x+88,top+11,241,28,OrderTitles[i],paperBody);
                Write(x+88,top+36,301,23,OrderProgress(line),paperBody);
                if(!done)
                {
                    bool tracking=trackedOrder==i;
                    if(IconKey(new Rect(x+275,top+13,137,42),tracking?Sign.Check:Sign.Flag,tracking?"Verfolgt":"Verfolgen",tracking)) trackedOrder=tracking?-1:i;
                    Meter(new Rect(x+89,top+64,320,13),(float)economy.Progress(line)/economy.Target(line));
                    Write(x+88,top+80,300,23,"+"+economy.Reward(line)+" Münzen",paperBody);
                }
                else Write(x+88,top+64,300,26,"Alle Stempel eingesammelt",paperBody);
            }
            float rhs=x+456;
            Write(rhs,y+2,426,35,"Deine Prägung",planHeadline);
            Write(rhs,y+39,427,23,"Ein Effekt aktiv   ·   Wechsel kostenlos",small);
            var me=economy.Get(net.LocalPlayerId);
            for(int i=0;i<3;i++)
            {
                var die=(MakerDie)i;
                int required=Economy.UnlockCost(die);
                float top=y+73+i*86;
                bool locked=economy.Stamps<required,active=die==me.Die;
                WaxInterface.Well(new Rect(rhs,top,424,79));
                WaxInterface.Seal(new Rect(rhs+11,top+15,46,46),DieMarks[i]);
                Write(rhs+68,top+8,205,28,DieNames[i],hudTitle);
                Write(rhs+68,top+39,350,28,DieOffers[i],small);
                if(active || locked) Write(rhs+251,top+8,154,24,active?"AKTIV":required+" Stempel nötig",planLink);
                else if(Button(rhs+286,top+3,126,37,"Wählen")) Send(Act.Die,i);
            }
            if(IconKey(OrdersFilm,Sign.Film,"Fächer & Rollschnitt ansehen",false,true))
                ShowLesson(1);
        }

        void SightLabel(string label,float cx,float y,Color color)
        {
            float width=Mathf.Ceil(sightInk.CalcSize(new GUIContent(label)).x)+23;
            float x=Mathf.Clamp(cx-width*.5f,12,canvasW-width-12);
            CastFace(new Rect(x,y,width,26),DarkGlass,8);
            sightInk.normal.textColor=color;
            Write(x,y-1,width,26,label,sightInk);
        }
        // Draw the glyphs themselves, with a narrow stroke for sunlit wax.
        // No panel or coloured rectangle occupies the middle of the scene.
        void FloatingYield(float cx,float y,string value,Color tint,int size,float alpha)
        {
            amountInk.fontSize=amountOutline.fontSize=size;
            amountInk.normal.textColor=tint;
            amountOutline.normal.textColor=new Color32(42,24,22,242);
            float w=Mathf.Max(116,LineSize(value,amountInk)+14);
            float x=cx-w*.5f;
            float radius=size>=24?1.55f:1.26f;
            var old=GUI.color;
            GUI.color=old*new Color(1,1,1,alpha);
            for(int i=0;i<4;i++)
                Write(x+((i&1)==0?-radius:radius),y+((i&2)==0?-radius:radius),w,35,value,amountOutline);
            Write(x,y+2.35f,w,35,value,amountOutline);
            Write(x,y,w,35,value,amountInk);
            GUI.color=old;
        }

        void DrawWorkSight(PlayerAccount player,float cx,float cy,bool atWick=false)
        {
            if(Event.current.type!=EventType.Repaint) return;
            PrepareGoldInk();
            var eye=rig.transform.position+Vector3.up*1.52f;
            var aim=rig.Eye.transform.forward;
            bool hit=field.Probe(new WaxPoint(eye.x,eye.y,eye.z),new WaxPoint(aim.x,aim.y,aim.z),
                selected,player.Hardness(selected),player.ReachBonus,ClearWorkDistance,
                out var point,out int mat,out bool canCut,out float hot);
            bool full=player.Inventory>=player.Capacity && selected!=3;
            float now=Time.unscaledTime,age=now-gainAt;
            bool charged=player.Momentum==Economy.ChargeLimit;
            bool curlTarget=hit && selected!=3 && NearCurl(new Vector3(point.X,point.Y,point.Z))>=0;
            var dotColor=full?LayerInk[1]:!hit?Paper:canCut?charged?Mint:LayerInk[mat]:new Color32(255,117,75,255);
            float dot=largeSight?5.8f:3;
            CastFace(new Rect(cx-dot,cy-dot,dot*2,dot*2),Dark,dot);
            dot*=largeSight?.642f:.57f;
            CastFace(new Rect(cx-dot,cy-dot,dot*2,dot*2),dotColor,dot);
            bool examining=context.Length!=0 && looseWax!=PocketWax.Empty;
            if(!examining && (!GuidedTutorialActive || TutorialAtWax && (player.Inventory>0 || charged)) && !full && (hit || age<.64f))
            {
                float radius=15+(StillWax?0:Mathf.Max(0,1-age/.17f)*(gainSweep?12:3)+4*Mathf.Clamp01(1-(now-chargeAt)/.32f));
                var original=GUI.matrix;
                for(int i=0;i<12;i++)
                {
                    float angle=-112.5f+i*(225f/11);
                    WaxInterface.RotateAbout(new Vector2(cx,cy),angle);
                    CastFace(new Rect(cx-3.1f,cy+radius-1.7f,6.2f,3.4f),DarkGlass,1);
                    if((i+.5f)*100<=player.Momentum*12)
                        CastFace(new Rect(cx-2.5f,cy+radius-1,5,2),charged?Mint:Gold,1);
                    GUI.matrix=original;
                }
                if(!trial && !atWick && !GuidedTutorialActive && context.Length==0 && !Near(rig.transform.position,Workshop.Furnace) &&
                    (age>.91f || hit && !canCut || charged && !gainSweep))
                {
                    bool flower=hit && ClosestBloom(new Vector3(point.X,point.Y,point.Z),charged?.85f:.47f)>=0;
                    string msg=null;
                    if(hit && !canCut) msg=selected==3?"Nur Honigwachs lässt sich erweichen":mat==1?"Erst mit dem Feuerzeug wärmen":mat==2?"Heißklinge nötig":"Hochtemperaturkern nötig";
                    else if(player.GoldenCuts==1 && selected!=3) msg=ActionHint("Work")+"   Sonnenbruch";
                    else if(curlTarget) msg=ActionHint("Work")+"   Goldspan";
                    else if(charged) msg=ActionHint("Fan")+"   "+(selected==3?"Heizfächer":RollReady?"Rollschnitt":flower?"Blütengruppe lösen":"Fächerschnitt");
                    else if(RollReady && age<1.45f) msg="Rollschnitt   "+player.Momentum+" %";
                    else if(hot>0 && mat==1) msg="Weich  ·  "+Mathf.CeilToInt(hot)+" s";
                    else if(flower) msg="Wurzel anschneiden";
                    else if(hit && mat!=0 && age>1.2f) msg=StrataNames[mat];
                    if(msg!=null) SightLabel(msg,cx,cy+31,hit && !canCut?LayerInk[1]:charged?Mint:Paper);
                }
            }
            bool yielding=showReceipts && !trial && age>=0 && age<.91f && gainAmount>0;
            if(yielding)
            {
                float fade=StillWax?1:Mathf.Clamp01((.91f-age)*4.4f);
                float rise=StillWax?0:Mathf.SmoothStep(0,22,age/.91f);
                string gain="+"+(gainAmount/1000f).ToString(gainAmount<100?"0.###":"0.##",WorkshopCulture)+" WU";
                Color ink=gainSweep?Mint:Color.Lerp(LayerInk[gainMaterial],Silk,.46f);
                FloatingYield(cx,cy-68-rise,gain,ink,(gainSweep?24:20)+(largeSight?3:0),fade);
            }
            if(atWick || GuidedTutorialActive && !FollowingRoute) return;
            bool available=context.Length==0 && !Near(rig.transform.position,Workshop.Furnace);
            if(!yielding && available && !trial && !GuidedTutorialActive)
            {
                string award=null;
                if(now-sunAt<1.4f) award="Sonnenbruch";
                else if(rollClock-releasedAt<1.26f) award=player.Owns(UpgradeId.TwinRoller)?"Doppelwalze   +60":"Rollschnitt";
                else if(now-rushAt<1.6f && player.GoldenCuts>1) award="Goldrausch   × "+player.GoldenCuts;
                else if(now-caughtAt<1.5f) award=sharedCatch?"Doppelzug":"Goldspan";
                else if(showReceipts && now-breakAt<1.35f && brokenWeight>=410) award="Bruchkante   +"+Wu(brokenWeight)+" WU";
                else if(!curlTarget && !Racing && !full && economy.Sweeps<=3 && MarkFor(player.Id)>=0 && age>1.08f) award="Goldspan treffen";
                if(award!=null) FloatingYield(cx,cy-77,award,Gold,17,1);
                else if((full || age>1.05f && !hit) && economy.DispatchAmount(player.Id)>0)
                    SightLabel(ActionHint("Dispatch")+"   Talpost   "+Wu(player.Inventory)+" WU",cx,cy+38,Mint);
            }
            if(!FollowingRoute && (full || FirstLoadDue(player)) && !Near(rig.transform.position,Workshop.Furnace))
                DrawWaypoint(Workshop.Furnace+Vector3.up,Sign.Fire,cx,cy);
            else if(Racing)
            {
                var v=rig.Eye.WorldToViewportPoint(raceTarget);
                if(v.z<.1f || v.x<.1f || v.x>.9f || v.y<.14f || v.y>.9f || v.z>16)
                    DrawWaypoint(raceTarget+Vector3.up*.52f,Sign.Flag,cx,cy);
            }
            else if(waypoint.HasValue)
            {
                var p=waypoint.Value;
                var dist=rig.transform.position-p;
                if(tracingSignal && economy.FinaleUnlocked && (BuriedSignal-rig.transform.position).sqrMagnitude<18*18)
                    DrawWaypoint(BuriedSignal,Sign.Rocket,cx,cy);
                else if(markedLocker!=null) PlumbSight(p,cx,cy);
                else if(surveyLayer>=0)
                {
                    if(dist.sqrMagnitude>4f) DrawWaypoint(p,Sign.Layers,cx,cy);
                }
                else if(dist.sqrMagnitude>=2.1f) DrawWaypoint(p,padMarker>=0?Sign.Pad:destinationSign,cx,cy);
            }
            else if(FirstUpgradeReady(player) && !Near(rig.transform.position,Workshop.Terminal))
                DrawWaypoint(Workshop.Terminal+Vector3.up*.83f,Sign.Tools,cx,cy);
        }

    }
}
