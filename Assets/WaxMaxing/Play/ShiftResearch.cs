using System;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const int SliceWidth=144;
        static readonly string[] SampleNames={"Hell","Honig","Salbei","Tiefe"};
        static readonly string[] SampleTools={
            "Schon die Handklinge löst dieses Wachs.",
            "Erst anwärmen, dann schaufeln. Die Heißklinge kann beides.",
            "Die Heißklinge schneidet direkt ins Salbeiwachs.",
            "Du brauchst den Hochtemperaturkern aus Stufe 5."
        };
        static readonly string[] StageNames={"","Erster Abbau","Honigadern","Unter Tage","Großbetrieb","Der Gussboden"};
        static readonly string[] StagePrizes={"","Honigdachs, Werkpost und Abbau-Pad","Schaberantrieb und Heißklinge","Walzenbär und Kaufplan","Tiefenkrabbe und Serienauftrag","Hochtemperaturkern für die Bergung"};
        static readonly Color32[] CoreInks={
            new Color32(249,194,110,255),new Color32(216,103,63,255),
            new Color32(44,139,133,255),new Color32(112,67,113,255)
        };
        static readonly UpgradeId[] UsefulSkills={UpgradeId.Scraper,UpgradeId.Bag1,UpgradeId.Edge1,UpgradeId.Shovel,
            UpgradeId.Lighter,UpgradeId.Pad1,UpgradeId.HotTool,UpgradeId.Jet1,UpgradeId.Flame,UpgradeId.WideFlame,UpgradeId.FinalHeat};
        Texture2D strataPaper;
        Color32[] bandPixels;
        int sliceX,sliceRevision=-1,probeLayer=-1,surveyLayer=-1,surveyRevision=-1,previousPhase;
        float redrawSection;
        WaxBore pointed,trackedBore;
        bool probeValid;
        Offer pendingPlan;

        void ClearSurvey()
        {
            if(strataPaper) Destroy(strataPaper);
            strataPaper=null;
            surveyLayer=probeLayer=surveyRevision=sliceRevision=-1;
            previousPhase=0;
            pendingPlan=null;
        }

        void FindLayer(int layer)
        {
            var p=rig.transform.position;
            probeLayer=layer;
            probeValid=WaxProspector.Recommend(field,new WaxPoint(p.x,p.y,p.z),layer,out pointed);
            if(!probeValid) return;
            sliceX=Mathf.Clamp(pointed.X-SliceWidth/2,0,field.Width-SliceWidth);
            sliceRevision=-1;
        }

        // Real section, 36 metres wide, one texel per density sample.
        void RedrawSection()
        {
            if(sliceRevision>=0 && (field.Revision==sliceRevision || Time.unscaledTime<redrawSection)) return;
            int h=field.Height;
            if(!strataPaper)
            {
                strataPaper=new Texture2D(SliceWidth,h,TextureFormat.RGBA32,false)
                    {name="Bohrprofil",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                if(bandPixels==null || bandPixels.Length!=SliceWidth*h) bandPixels=new Color32[SliceWidth*h];
            }
            int z=pointed.Z;
            for(int x=0;x<SliceWidth;x++)
            {
                int prev=-1;
                for(int y=h-1;y>=0;y--)
                {
                    int i=sliceX+x;
                    int density=field.GetDensity(i,y,z);
                    int material=density==0?-1:field.MaterialAt(i,y,z);
                    var ink=material<0?new Color32(57,42,51,255):CoreInks[material];
                    float shade=material<0?.035f:((i*71+y*53+z*13)%17)*.0046f+(material==probeLayer?.061f:0);
                    if(material!=prev && material>=0) shade+=.36f;
                    if((i%16==0 || y%16==0) && material>=0) shade-=.19f;
                    if(y==field.ZeroRow) shade+=.26f;
                    prev=material;
                    bandPixels[x+y*SliceWidth]=Color32.Lerp(ink,shade>0?Paper:DraftInk,Mathf.Abs(shade));
                }
            }
            strataPaper.SetPixels32(bandPixels);
            strataPaper.Apply(false);
            sliceRevision=field.Revision;
            redrawSection=Time.unscaledTime+.55f;
        }

        static string Gathered(long amount,int goal)
        {
            return Math.Min(goal,amount/Economy.Wu).ToString("N0",WorkshopCulture)+" / "+goal.ToString("N0",WorkshopCulture)+" WU";
        }

        Offer SuggestedOffer()
        {
            string id=net.LocalPlayerId;
            foreach(var item in UsefulSkills)
            {
                if(economy.Has(id,item)) continue;
                var offer=ShopCatalog.Find(item);
                if(!economy.Researched(offer)) continue;
                while(offer.Prerequisite!=UpgradeId.None && !economy.Has(id,offer.Prerequisite))
                    offer=ShopCatalog.Find(offer.Prerequisite);
                return offer;
            }
            foreach(var offer in ShopCatalog.All)
                if(economy.Researched(offer) && !economy.Has(id,offer.Id) &&
                    (offer.Prerequisite==UpgradeId.None || economy.Has(id,offer.Prerequisite))) return offer;
            return null;
        }

        void ResearchReceipt(float x,float y,float width,int layer,long amount,int goal)
        {
            MaterialMark(new Rect(x,y+6,39,39),layer);
            Write(x+51,y,width-51,25,layer<0?"Gesamter Abbau":"Davon "+StrataNames[layer],paperBody);
            Write(x+51,y+24,width-51,26,Gathered(amount,goal),paperHead);
            StudyBar(new Rect(x+1,y+57,width-3,11),amount,goal,layer<0?HotWax:(Color)LayerInk[layer]);
        }

        void DrawResearch(float x,float y)
        {
            var plan=economy.Study();
            if(probeLayer<0) FindLayer(plan.Sample);
            GUI.DrawTexture(new Rect(x,y,356,410),planPaper);
            Write(x+21,y+12,321,37,plan.Done?"Forschung abgeschlossen":"Ziel Stufe "+plan.Stage+" / "+StageNames[plan.Stage],paperHead);
            var upcoming=economy.UpcomingPlan();
            string prize=upcoming==null?StagePrizes[plan.Stage]:
                upcoming.BlueprintWu.ToString("N0",WorkshopCulture)+" WU   ·   "+upcoming.Name;
            Write(x+22,y+49,317,25,prize,paperBody);
            CastFace(new Rect(x+21,y+83,314,1),DraftInk,.5f);
            ResearchReceipt(x+22,y+92,313,-1,plan.Gathered,plan.Goal);
            if(plan.Required>0) ResearchReceipt(x+22,y+177,313,plan.Sample,plan.Tested,plan.Required);
            else
            {
                BookPrint(new Rect(x+24,y+186,58,58),1);
                Write(x+97,y+191,247,26,"Jede Wachsart zählt.",paperBody);
                Write(x+97,y+217,243,25,"Proben folgen ab Stufe 2.",paperBody);
            }
            CastFace(new Rect(x+21,y+264,314,1),DraftInk,.5f);
            var idea=SuggestedOffer();
            if(idea!=null)
            {
                Write(x+22,y+276,317,24,idea.Shared?"Nächster Ausbau für die Gruppe":"Deine nächste Verbesserung",paperBody);
                Write(x+22,y+304,317,25,idea.Name+"    ·    "+idea.Price.ToString("N0",WorkshopCulture)+" Münzen",paperBody);
                if(Button(x+21,y+343,314,46,"Im Fähigkeitenbaum zeigen"))
                {
                    ShowPlan(idea.Id);
                    OpenSkillTree(Page.Orders); return;
                }
            }
            else
            {
                Write(x+22,y+280,314,26,"Alle verfügbaren Ausbauten",paperHead);
                Write(x+22,y+311,314,26,"sind bereits in Betrieb.",paperBody);
            }

            x+=375;
            Write(x,y,510,35,"Schichtsonde",heading);
            Write(x+248,y+7,251,26,"36 m   /   West nach Ost",rightValue);
            for(int i=0;i<4;i++)
            {
                if(Button(x+i*127,y+48,120,40,SampleNames[i],probeLayer==i)) FindLayer(i);
                CastFace(new Rect(x+15+i*127,y+93,91,3),LayerInk[i],1);
            }
            var area=new Rect(x+5,y+111,494,164);
            WaxInterface.Well(new Rect(area.x-5,area.y-5,area.width+10,area.height+10));
            if(!probeValid)
            {
                Write(area.x,area.y,area.width,area.height,"Kein Vorkommen mehr gefunden",quiet);
                return;
            }
            if(Event.current.type==EventType.Repaint)
            {
                if(!WaxProspector.Core(field,pointed.X,pointed.Z,probeLayer,out var refreshed)) { FindLayer(probeLayer); return; }
                pointed=refreshed;
                RedrawSection();
            }
            var e=PadPointer.Current;
            if(e.type==EventType.MouseDown && e.button==0 && area.Contains(e.mousePosition))
            {
                int column=sliceX+Mathf.FloorToInt((e.mousePosition.x-area.x)/area.width*SliceWidth);
                int yCell=Mathf.Clamp(Mathf.FloorToInt((area.yMax-e.mousePosition.y)*field.Height/area.height),0,field.Height-1);
                int layer=field.GetDensity(column,yCell,pointed.Z)>0?field.MaterialAt(column,yCell,pointed.Z):probeLayer;
                if(WaxProspector.Core(field,column,pointed.Z,layer,out var chosen))
                {
                    if(layer!=probeLayer) sliceRevision=-1;
                    pointed=chosen; probeLayer=layer; sound.KeySound(true);
                }
                e.Use();
            }
            if(strataPaper) GUI.DrawTexture(area,strataPaper);
            float sx=area.x+(pointed.X+.5f-sliceX)*area.width/SliceWidth;
            float sy=area.yMax-(pointed.Ore+.5f)*area.height/field.Height;
            CastFace(new Rect(sx-2,area.y,4,sy-area.y),DarkGlass,1);
            CastFace(new Rect(sx-.8f,area.y,1.6f,sy-area.y),Paper,.75f);
            MapSymbol(new Vector2(sx,sy),Paper,7,true);
            MapSymbol(new Vector2(sx,sy),LayerInk[probeLayer],3);
            float distance=Vector3.Distance(rig.transform.position,SurfacePoint(pointed));
            MaterialMark(new Rect(x,y+287,32,32),probeLayer);
            Write(x+42,y+287,188,32,StrataNames[probeLayer],hudTitle);
            Write(x+198,y+292,301,25,Mathf.RoundToInt(distance)+" m entfernt   /   "+CoreDepth(pointed),rightValue);
            Write(x,y+317,504,25,SampleTools[probeLayer],small);
            if(IconKey(new Rect(x,y+358,146,49),Sign.Replay,"Neu suchen")) FindLayer(probeLayer);
            if(IconKey(new Rect(x+154,y+358,144,49),Sign.Map,"Auf Karte")) FollowBore(true);
            if(IconKey(new Rect(x+306,y+358,196,49),Sign.Flag,"Markieren",true)) FollowBore(false);
        }

        void FollowBore(bool showOnMap)
        {
            if(!probeValid) return;
            MarkDestination(SurfacePoint(pointed),StrataNames[probeLayer],Sign.Layers);
            surveyLayer=probeLayer;
            trackedBore=pointed;
            surveyRevision=-1;
            if(!showOnMap) { ToggleOrders(); return; }
            OpenWaypointMap();
        }

        void OpenWaypointMap()
        {
            orderReturn=Page.Game;
            chartPresses=false;
            filter=MapLayer.Overview;
            leaf=BookPart.Map;
            SetPage(Page.Orders);
            focusNewRoute=true;
        }

        Vector3 SurfacePoint(WaxBore bore)
        {
            var target=bore.Centre(field);
            return new Vector3(target.X,FindGround(target.X,target.Z)+.1f,target.Z);
        }

        static string CoreDepth(WaxBore bore)
        {
            return bore.Overburden<=0?"liegt frei":bore.Overburden.ToString("0.##",WorkshopCulture)+" m darunter";
        }

        void ResearchGoal(PlayerAccount player,ref string goal,ref string detail)
        {
            var plan=economy.Study();
            if(plan.Done) return;
            bool missing=plan.MissingSampleWu>0;
            string task=missing?Gathered(plan.Tested,plan.Required):Gathered(plan.Gathered,plan.Goal);
            if(missing)
            {
                if(plan.Sample==1 && player.ToolTier<3) goal="Baue das Feuerzeug für Honigwachs";
                else if(plan.Sample==2 && player.ToolTier<4) goal="Hole die Heißklinge für Salbeiwachs";
                else goal="Sammle "+StrataNames[plan.Sample]+" für Stufe "+plan.Stage;
                detail=task+"   ·   "+ActionHint("Orders")+"   Forschung zeigt den Fundort.";
            }
            else
            {
                if(pendingPlan!=null && plan.Gathered<(long)pendingPlan.BlueprintWu*Economy.Wu)
                {
                    goal="Nächster Bauplan   ·   "+pendingPlan.Name;
                    task=Gathered(plan.Gathered,pendingPlan.BlueprintWu);
                }
                else goal="Erreiche Stufe "+plan.Stage+"   ·   "+(plan.Stage==1?"Abbau-Pad":StageNames[plan.Stage]);
                detail=task+" insgesamt   ·   "+ActionHint("Orders")+"   Hauptziel";
            }
        }

        void ProbeDirections(ref string goal,ref string detail)
        {
            float d=Vector3.Distance(rig.transform.position,waypoint.Value);
            goal=StrataNames[surveyLayer]+"   ·   "+CoreDepth(trackedBore);
            detail=d>3.1f?"Folge der Markierung   ·   "+Mathf.RoundToInt(d)+" m":trackedBore.Overburden>0?
                "Trage das Wachs unter der Markierung ab.":SampleTools[surveyLayer];
        }

        void SurveyFrame()
        {
            int stage=economy.Phase;
            ObserveMilestones(stage>previousPhase);
            if(stage>previousPhase)
            {
                Record("Forschungsstufe",stage);
                pendingPlan=economy.UpcomingPlan();
            }
            else if(pendingPlan!=null && economy.Researched(pendingPlan))
            {
                sound.Cue("study");
                Say("Bauplan erhalten   ·   "+pendingPlan.Name+"   ·   "+ActionHint("Skills")+" Fähigkeitenbaum");
                Record("Bauplan",0,pendingPlan.Name);
                pendingPlan=economy.UpcomingPlan();
            }
            previousPhase=stage;
            if(!waypoint.HasValue) surveyLayer=-1;
            if(surveyLayer<0 || surveyRevision==field.Revision) return;
            surveyRevision=field.Revision;
            if(WaxProspector.Core(field,trackedBore.X,trackedBore.Z,surveyLayer,out var refreshed))
            {
                trackedBore=refreshed;
                waypoint=SurfacePoint(refreshed);
                return;
            }
            surveyLayer=-1; waypoint=null;
            Say("Vorkommen abgebaut   ·   "+ActionHint("Orders")+" öffnet die Schichtsonde.");
        }

        void SurveyHit(Vector3 contact,int layer)
        {
            if(surveyLayer!=layer || !waypoint.HasValue) return;
            var d=waypoint.Value-contact;
            if(d.x*d.x+d.z*d.z>5.76f) return;
            surveyLayer=-1; waypoint=null;
            sound.Cue("sample");
            Say("Probe gewonnen   ·   "+StrataNames[layer]);
        }
    }
}
