using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly string[] Lessons={"Kante","Faecher","Ofen","Hitze","Talpost","Fahrspur","Flugteam","Tallicht","Klingenguss","Zeitrennen","Kufen","Fuhrpark",
            "Gleitwachs","Spaltwachs","Glockenwachs","Werkzeugwahl","Dochtgabel"};
        static readonly string[] Chapters={
            "Die erste Ladung","Fächer & Rollschnitt","Ofen & Ausbau","Harte Schichten","Talpost & Schwung",
            "Pads & Fahrspuren","Funde & Flugteam","Tallichter gießen","Die eigene Klinge","Rennen im Tal","Gleiten & Fliegen","Fuhrpark & Automatik",
            "Gleitwachs","Spaltwachs","Glockenwachs","Werkzeugrad","Docht & Honigwachs"};
        Texture2D strip;
        int chapter,pausedOn;
        float startedLesson;
        bool frozen;
        Page readFrom;
        BookPart readLeaf;
        (MapLayer layer, bool orbit) readingMap;
        void ShowLesson(int number)
        {
            readFrom=page;
            readLeaf=leaf;
            if(AtlasOpen) readingMap=(filter,atlas3D);
            SetPage(Page.Handbook);
            ReadChapter(number);
        }
        GUIStyle guideCopy,guideStatus;
        const int PocketChapter=12,WheelChapter=15,WickChapter=16;
        static bool PocketPage(int number)=>number>=PocketChapter && number<WheelChapter;
        bool IsPocketFilm=>PocketPage(chapter);
        bool HasFilmSteps=>chapter>=PocketChapter;
        int LessonFrames=>HasFilmSteps?96:48;
        bool slowLesson;
        float LessonSpeed=>HasFilmSteps && slowLesson?7.5f:15;
        int LessonFrame=>frozen?pausedOn:Mathf.FloorToInt(Mathf.Max(0,Time.unscaledTime-startedLesson)*LessonSpeed+.001f)%LessonFrames;
        PocketWax LessonWax=>IsPocketFilm?(PocketWax)(chapter-PocketChapter+1):PocketWax.Empty;

        void CloseStrip()
        {
            seeking=slowLesson=false;
            if(strip) Resources.UnloadAsset(strip);
            strip=null;
        }

        void ReadChapter(int index)
        {
            if(index==chapter && strip) return;
            chapter=index;
            CloseStrip();
            strip=Resources.Load<Texture2D>("Lehrfilme/"+Lessons[chapter]);
            startedLesson=Time.unscaledTime;
            frozen=StillWax; pausedOn=StillWax?18:0;
        }

        void ToggleHandbook()
        {
            if(page==Page.Handbook)
            {
                SetPage(readFrom);
                if(readFrom==Page.Orders)
                {
                    leaf=readLeaf;
                    if(readLeaf==BookPart.Map)
                    {
                        // Returning from a clip resumes the same crop and viewpoint.
                        // LeaveMap released the texture but kept the camera parameters.
                        (filter,atlas3D)=readingMap;
                        atlasShowing=true;
                    }
                }
                return;
            }
            if(!GoldEnabled || trial || page!=Page.Game && page!=Page.Pause) return;
            int focus=WickGuideIndex();
            bool tools=GuidedTutorialActive && (tutorialStep==TutorialStep.Wheel || tutorialStep==TutorialStep.TryTool);
            ShowLesson(focus>=0?WickChapter:tools?WheelChapter:chapter);
        }

        void Description(out string copy,out string status,out string link)
        {
            var a=economy.Get(net.LocalPlayerId);
            string key=ActionHint("Use");
            if(IsPocketFilm) { PocketDescription(out copy,out status,out link);return; }
            if(chapter==WheelChapter)
            {
                copy=gamepad.Active?"Halte LB. Wähle mit dem rechten Stick. Lass LB los. Tippe LB oder RB zum Durchschalten. B bricht ab.":
                    "Halte "+ActionHint("ToolWheel")+" und bewege die Maus zum Werkzeug. Loslassen wählt es aus. Tippe die Taste kurz an, um zurückzuwechseln.";
                status=(a.ToolTier+1)+" von 6 Werkzeugen   ·   "+ToolNames[selected];
                link=a.ToolTier<5?"Nächstes Werkzeug":"Meine Werkzeuge";return;
            }
            if(chapter==WickChapter)
            {
                copy="Schabe am Fuß des Dochts. Zünde ihn mit "+key+" an. Ziele auf 8 oder 18 WU und drücke "+key+". Folge der Glut und sammle das Honigwachs mit "+key+" ein.";
                status="Nach 25 Sekunden ohne Auswahl nimmt der Funke den Weg zu 8 WU.";
                link=NearestWick()>=0?"Docht markieren":"Alle Dochte geerntet";return;
            }
            switch(chapter)
            {
                case 0:
                    copy="Halte "+ActionHint("Work")+" auf dem hellen Wachs und zieh seitlich über die Kuppe. Im Tutorial füllst du die erste Tasche ganz. Folge dann der Flamme zu Ofen 01. Dort wirfst du dein Wachs mit "+key+" ein.";
                    status=Wu(a.Inventory)+" / "+Wu(a.Capacity)+" WU in der Tasche";
                    link="Ofen markieren"; break;
                case 1:
                    copy="Bei vollem Schwung löst "+ActionHint("Fan")+" einen Fächerschnitt aus. Triff den Goldspan zügig mit "+ActionHint("Work")+". Nach drei Fängen folgt ein Goldrausch. Für einen Rollschnitt brauchst du acht seitliche Züge in Folge und einen vollen Fächer.";
                    status=a.Momentum+" / 100 Schwung   ·   "+economy.GoldThreads+" Goldspäne";
                    link="Prägung wählen"; break;
                case 2:
                    copy="Der Ofen zahlt beim Schmelzen automatisch aus. Mit "+ActionHint("Skills")+" öffnest du den Fähigkeitenbaum. Markiere einen Ausbau als Bauziel. Eine volle Ofenschlange lässt das restliche Wachs in deiner Tasche. Im Koop teilt ihr die Einnahmen.";
                    status=(a.Money/Economy.Coin)+" Münzen   ·   "+Wu(economy.Queued)+" WU im Ofen";
                    link="Zum Fähigkeitenbaum"; break;
                case 3:
                    copy="Jeder Abbau zählt für alle, auch aus Pads und Fahrzeugen. Die Wachsprobe ist Teil der Gesamtmenge. Wähle eine Sorte in der Sonde und markiere den Fundort. Mit "+ActionHint("Orders")+" findest du unter Hauptziel die Spur des Signals.";
                    status="Forschungsstufe "+economy.Phase+" von 5";
                    link="Zur Forschung"; break;
                case 4:
                    copy="Erfüllt Aufträge im Gussbuch. Ab fünf Stempeln verschickt "+ActionHint("Dispatch")+" eine mindestens halbvolle Tasche. Dafür brauchst du "+a.Postage+" Schwung und genug Platz im Ofen. Ab zehn Stempeln holt die Talpost auch Wachs von Pads ab.";
                    status=economy.Stamps+" Stempel   ·   "+a.Momentum+" / "+a.Postage+" Schwung";
                    link="Aufträge ansehen"; break;
                case 5:
                    copy=ActionHint("PlacePad")+" setzt ein Pad auf nahes Wachs. Wähle auf der Karte Betrieb, Abbau-Pads und Fahrspur. Zeichne bis zu acht Punkte. Bei voller Ladung hält das Pad. "+key+" leert es vor Ort, "+ActionHint("PlacePad")+" packt es mit der Restladung ein.";
                    status=economy.PadLimit==0?"Das erste Pad gibt es im Fähigkeitenbaum.":economy.PadLimit+" Abbau-Pads im Revier";
                    link=economy.PadLimit==0?"Zum Fähigkeitenbaum":"Fahrspur planen"; break;
                case 6:
                    copy="Wähle auf der Karte unter Funde eine Kiste. Miss am Messingstab mit "+key+" die Grabtiefe. Grabe in der Raute und öffne den Fund mit "+key+". In den drei Postkapseln warten Fips, Rosi und Luma.";
                    status="Flugteam   ·   "+FleetCount+" von 4 im Revier";
                    link="Flugteam ansehen"; break;
                case 7:
                    copy="Nach 12 WU am Ofen kannst du bei Bruno ein Tallicht gießen. Ziehe an der Kerzenkontur, suche Farben aus und wähle Tallicht gießen. Halte "+(gamepad.Active?"A":"die linke Maustaste")+" auf der Glasform. Loslassen pausiert. Dein Licht sieht die ganze Gruppe.";
                    status=LightsInValley+" von 6 Tallichtern gegossen";
                    link="Zur Kerzenstube"; break;
                case 8:
                    copy="Drücke am Ofen "+ActionHint("Forge")+" und ritze deine Klinge. Du kannst auch einen Abdruck aus dem Wachs mitbringen. Mit "+(gamepad.Active?"X":"Rechtsklick")+" schließt du Kerben. Halte "+(gamepad.Active?"A":"die linke Maustaste")+" über jeder Mulde. Zwei getrennte Zinken lassen einen Steg stehen.";
                    status=forgeHolding?"Ein Abdruck ist unterwegs.":a.Blade.IsEmpty?"Werksklinge eingesetzt":"Eigene Klinge im Griff";
                    link=Near(rig.transform.position,Workshop.Furnace)?"Zur Gießerei":"Ofen markieren";break;
                case 9:
                    copy="Die Eilschicht dauert 90 Sekunden. Schneide in den leuchtenden Ring und bleib in Serie. Nur frisch verdientes Wachs zählt bei der Abgabe. Im Hauptmenü findest du drei Zeitrennen, deinen Renngeist und den Werkspokal für 2 bis 4 am selben PC.";
                    status="Kesselrunde   ·   Höhenpost   ·   Glutspur";
                    link="Zur Eilschicht"; break;
                case 11:
                    copy="Ab Stufe 1 öffnet "+ActionHint("Garage")+" den Fuhrpark. Fahre mit "+(gamepad.Active?"dem linken Stick":
                        ActionHint("Forward")+ActionHint("Left")+ActionHint("Back")+ActionHint("Right"))+". "+ActionHint("Work")+
                        " fräst, "+ActionHint("Fan")+" hebt das Schild. Der Autopilot wird auf Stufe 2 mit 600 Fahrzeug-WU frei, ab Stufe 3 auch ohne Fahrten. Starte einen Auftrag oder einen Abbauplan.";
                    status=!economy.FleetAvailable?"Erste Maschine ab 900 WU":!economy.MotorPool?"Honigdachs verfügbar   ·   Kostenlos aktivieren":
                        economy.Phase>=3?"Tasche und Kaufplan separat einschalten":Weight(economy.MotorWax)+" mit der Flotte abgebaut";
                    link="Zum Fuhrpark"; break;
                default:
                    copy="Stecke eine türkisfarbene Pastille mit "+key+" ein. Mit "+ActionHint("Pocket")+" aktivierst du die Kufen. Bergab nimmst du Tempo auf, mit "+(gamepad.Active?"Stick zurück":ActionHint("Back"))+" bremst du. Mit dem Jetpack hältst du "+ActionHint("Jump")+" in der Luft. "+ActionHint("View")+" wechselt die Kamera.";
                    status=a.JetSeconds>0?"Jetpack ausgerüstet":"Jetpack und Zusatztank im Fähigkeitenbaum";
                    link="Zum Fähigkeitenbaum"; break;
            }
        }

        void VisitLesson()
        {
            int target=chapter;
            if(IsPocketFilm) { RouteToLesson();return; }
            if(readFrom==Page.Orders) readFrom=orderReturn;
            SetPage(readFrom);
            if(target==WheelChapter)
            {
                int next=Mathf.Min(economy.Get(net.LocalPlayerId).ToolTier+1,5);
                OpenSkillTree(readFrom); ShowPlan(ToolPlans[next]);return;
            }
            if(target==WickChapter)
            {
                int index=NearestWick();
                if(index<0) return;
                SetPage(Page.Game); MarkDestination(wickBeds[index].Root,"Dochtader",Sign.Fire);
                wickRoute=index;TrackWickRoute();return;
            }
            if(target==11) { OpenGarage(); return; }
            if(target==8 && Near(rig.transform.position,Workshop.Furnace))
            {
                SetPage(Page.Game);OpenForgeKiln();return;
            }
            if(target==0 || target==8)
            {
                SetPage(Page.Game); MarkDestination(Workshop.Furnace,"Schmelzofen",Sign.Fire);
                return;
            }
            if(target==2 || target==10 || target==5 && economy.PadLimit==0)
            {
                OpenSkillTree(readFrom);
                if(target==5) ShowPlan(UpgradeId.Pad1);
                if(target==10) ShowPlan(UpgradeId.Jet1);
                return;
            }
            ToggleOrders();
            leaf=BookPart.Orders;
            if(target==3) { leaf=BookPart.Research; FindLayer(surveyLayer>=0?surveyLayer:economy.Study().Sample); }
            if(target==5) { leaf=BookPart.Map; chartPresses=true; }
            if(target==6) OpenFleet();
            if(target==7) OpenStudio();
            if(target==9) leaf=BookPart.Sprint;
        }

        static readonly string[] ReadingGroups={"Erste Schritte","Abbau & Guss","Unterwegs","Entdecken","Pastillen"};
        static readonly Sign[] GroupIcons={Sign.Book,Sign.Tools,Sign.Motor,Sign.Compass,Sign.Pastille};
        static readonly int[][] Subjects={
            new[]{0,2,WheelChapter,4},new[]{1,3,8},new[]{10,5,11},new[]{6,WickChapter,7,9},new[]{12,13,14}};
        static readonly Sign[] SubjectIcons={Sign.Tools,Sign.Bolt,Sign.Fire,Sign.Layers,Sign.Send,Sign.Pad,Sign.Chest,
            Sign.Sun,Sign.Drop,Sign.Clock,Sign.Glide,Sign.Motor,Sign.Glide,Sign.Split,Sign.Bell,Sign.Tools,Sign.Fire};
        static int SubjectGroup(int number)
        {
            for(int i=0;i<5;i++)
                for(int k=0;k<Subjects[i].Length;k++) if(Subjects[i][k]==number) return i;
            return 0;
        }
        Rect GuideBox
        {
            get
            {
                float w=Mathf.Min(canvasW-32,1098);
                return new Rect((canvasW-w)*.5f,(canvasH-684)*.5f,w,684);
            }
        }
        Rect GuidePlayer
        {
            get
            {
                Rect box=GuideBox;
                float w=Mathf.Min(616,box.width-366);
                return new Rect(box.xMax-37-w,box.y+94,w,w*9f/16);
            }
        }
        Rect GuideGroup(int i)
        {
            Rect box=GuideBox;
            float w=GuidePlayer.x-box.x-59;
            int group=SubjectGroup(chapter);
            return new Rect(box.x+29,box.y+96+46*i+(i>group?5+42*Subjects[group].Length:0),w,41);
        }
        Rect GuideItem(int k)
        {
            Rect group=GuideGroup(SubjectGroup(chapter));
            return new Rect(group.x+13,group.yMax+5+42*k,group.width-13,38);
        }
        Rect GuideToggle=>new Rect(GuidePlayer.x,GuidePlayer.yMax+8,44,38);
        Rect GuideReplay=>new Rect(GuidePlayer.x+52,GuidePlayer.yMax+8,44,38);
        Rect GuideTrack=>new Rect(GuidePlayer.x+119,GuidePlayer.yMax+9,GuidePlayer.width-183,37);
        Rect GuideLink=>new Rect(GuidePlayer.xMax-283,GuideBox.yMax-73,283,45);
        bool seeking,playAfterSeek;

        void SetLessonFrame(int k,bool play)
        {
            pausedOn=Mathf.Clamp(k,0,LessonFrames-1);
            startedLesson=Time.unscaledTime-pausedOn/LessonSpeed;
            frozen=!play;
        }
        void TogglePlayback()
        {
            SetLessonFrame(LessonFrame,frozen);
        }
        void SeekLesson()
        {
            var e=PadPointer.Current;
            Rect track=GuideTrack;
            if(e.type==EventType.MouseDown && e.button==0 && track.Contains(e.mousePosition))
            { seeking=true;playAfterSeek=!frozen; }
            if(!seeking || e.type!=EventType.MouseDrag && e.type!=EventType.MouseDown && e.type!=EventType.MouseUp) return;
            int k=Mathf.RoundToInt((LessonFrames-1)*Mathf.InverseLerp(track.x,track.xMax,e.mousePosition.x));
            seeking=e.type!=EventType.MouseUp;
            SetLessonFrame(k,!seeking && playAfterSeek);
            e.Use();
        }
        void DrawFilmshelf()
        {
            int group=SubjectGroup(chapter);
            for(int i=0;i<5;i++)
            {
                var tab=GuideGroup(i);
                if(IconKey(tab,GroupIcons[i],ReadingGroups[i],i==group,i!=group,true) && i!=group)
                {
                    ReadChapter(i==4?PocketChapter+(int)PocketTopic()-1:Subjects[i][0]);return;
                }
                if(i!=group) continue;
                for(int k=0;k<Subjects[i].Length;k++)
                {
                    int number=Subjects[i][k];
                    Rect row=GuideItem(k);
                    bool chosen=number==chapter;
                    bool hot=row.Contains(PadPointer.Position);
                    bool click=PadPointer.Button(row);
                    KeySoundAt(row,click);
                    if(chosen || hot)
                    {
                        CastFace(row,chosen?new Color32(33,69,69,255):new Color32(102,61,55,255),8);
                        CastFace(new Rect(row.x-9,row.y+7,4,row.height-14),chosen?SeaGlass:Brass,2);
                    }
                    if(PocketPage(number)) DrawFindSeal(Square(new Vector2(row.x+23,row.center.y),34),(PocketWax)(number-PocketChapter+1));
                    else Glyph(row.x+12,row.y+10,21,SubjectIcons[number],chosen?SeaGlass:Muted);
                    Write(row.x+48,row.y,row.width-56,row.height,Chapters[number],chosen?signMint:signValue);
                    if(click)
                    {
                        if(chosen) SetLessonFrame(0,true);
                        else ReadChapter(number);
                        return;
                    }
                }
            }
        }
        void DrawLessonPlayer()
        {
            Rect frame=GuidePlayer;
            CastFace(Inset(frame,-4),new Color32(149,100,65,255),9);
            CastFace(Inset(frame,-3),PressInk,8);
            int k=LessonFrame;
            if(strip)
            {
                int rows=LessonFrames/8;
                GUI.DrawTextureWithTexCoords(frame,strip,new Rect((k%8+.001f)/8,(k/8+.002f)/rows,.998f/8,.996f/rows));
                if(PadPointer.Button(frame)) TogglePlayback();
            }
            if(HasFilmSteps)
            {
                string message=IsPocketFilm?PocketSubtitle(k):WorkshopSubtitle(k);
                glyphCaption.text=message;
                float width=Mathf.Min(frame.width-20,signCentre.CalcSize(glyphCaption).x+32);
                Rect note=new Rect(frame.center.x-width*.5f,frame.yMax-43,width,32);
                CastFace(note,new Color32(22,28,34,223),15);
                Write(note.x+6,note.y,note.width-12,note.height,message,signCentre);
            }
            if(frozen)
            {
                Rect stop=new Rect(frame.x+13,frame.y+13,91,30);
                CastFace(stop,new Color32(31,35,43,223),9);
                Glyph(stop.x+9,stop.y+6,18,Sign.Pause,Brass);
                Write(stop.x+33,stop.y,56,30,"Pause",signCentre);
            }
            if(IconKey(GuideToggle,frozen?Sign.Play:Sign.Pause,null,true)) TogglePlayback();
            if(IconKey(GuideReplay,Sign.Replay)) SetLessonFrame(0,true);
            SeekLesson();
            Rect track=GuideTrack;
            float y=track.center.y;
            float progress=(float)k/(LessonFrames-1);
            float widthDone=track.width*progress;
            CastFace(new Rect(track.x,y-3,track.width,6),new Color32(126,84,66,255),3);
            if(widthDone>0) CastFace(new Rect(track.x,y-3,widthDone,6),Gold,3);
            var position=new Vector2(track.x+widthDone,y);
            CastFace(Square(position,track.Contains(PadPointer.Position)?17:13),Paper,9);
            Write(track.xMax+7,track.y,52,track.height,(k/15f).ToString("0.0",WorkshopCulture)+" s",signRight);
        }

        void DrawHandbook()
        {
            SignStyles();
            Rect panel=GuideBox,frame=GuidePlayer;
            Fill(new Rect(0,0,canvasW,canvasH),new Color(.066f,.046f,.042f,.62f));
            WaxInterface.Panel(panel,true);
            Glyph(panel.x+32,panel.y+31,34,Sign.Book,Gold);
            Write(panel.x+79,panel.y+19,277,56,"Werkstattwissen",heading);
            if(HasFilmSteps)
            {
                if(IsPocketFilm) DrawFindSeal(new Rect(frame.x,panel.y+23,48,48),LessonWax);
                else Glyph(frame.x+3,panel.y+31,34,SubjectIcons[chapter],Gold);
                if(IconKey(GuideSpeed,Sign.Speed,slowLesson?"0,5×":"1×",slowLesson))
                {
                    int here=LessonFrame;
                    slowLesson=!slowLesson;
                    SetLessonFrame(here,!frozen);
                }
            }
            else Glyph(frame.x+3,panel.y+31,34,SubjectIcons[chapter],Gold);
            Write(frame.x+57,panel.y+18,frame.width-(HasFilmSteps?179:65),58,Chapters[chapter],planHeadline);
            WaxInterface.Rule(new Rect(panel.x+27,panel.y+79,panel.width-54,2));
            DrawFilmshelf();
            DrawLessonPlayer();
            Description(out string help,out string condition,out string visit);
            if(guideCopy==null) guideCopy=new GUIStyle(text){wordWrap=true,alignment=TextAnchor.UpperLeft,fontSize=17};
            if(HasFilmSteps) DrawFilmSteps();
            float baseY=frame.yMax+(HasFilmSteps?94:55);
            float room=GuideLink.y-9-baseY;
            Write(frame.x,baseY,frame.width,room,help,guideCopy);
            float left=panel.x+33,side=frame.x-left-31;
            WaxInterface.Rule(new Rect(left,panel.y+510,side,2));
            Glyph(left+2,panel.y+533,22,Sign.Locate,SeaGlass);
            if(guideStatus==null) guideStatus=new GUIStyle(signMint){wordWrap=true};
            Write(left+34,panel.y+520,side-36,56,condition,guideStatus);
            if(IconKey(new Rect(left,GuideLink.y,side,45),Sign.Back,readFrom!=Page.Orders?"Zurück":readLeaf==BookPart.Map?"Zur Karte":"Zum Gussbuch"))
            { ToggleHandbook();return; }
            if(IsPocketFilm)
            {
                var kind=LessonWax;
                string id=net.LocalPlayerId;
                bool held=economy.Pocket(id)==kind;
                var running=economy.FindEffect(id);
                bool active=running!=PocketWax.Empty;
                string helpKey=held && !active?ActionHint("Pocket")+"   Im Spiel benutzen":
                    active && held?running==PocketWax.Glide?"Erst Gleitwachs auslaufen lassen":
                        "Erst "+PocketNames[(int)running]+" aufbrauchen":
                    running==kind?networked?"Koop läuft weiter":"Gerade aktiv":
                    economy.Pocket(id)!=PocketWax.Empty?"Dose belegt":ActionHint("Use")+"   Im Revier einstecken";
                Glyph(frame.x,GuideLink.y+11,22,held?Sign.Bag:Sign.Pastille,Gold);
                Write(frame.x+31,GuideLink.y,frame.width-326,45,helpKey,signFoot);
            }
            else
            {
                Glyph(frame.x,GuideLink.y+11,22,Sign.Film,Brass);
                string toggle=gamepad.Active?"A   Aufs Bild klicken":WorkerRig.Bind("PocketInfo")==KeyCode.Space?
                    "Aufs Bild klicken":frozen?"Leertaste   Abspielen":"Leertaste   Pause";
                Write(frame.x+33,GuideLink.y,frame.width-335,45,toggle,signHint);
            }
            bool enabled=GUI.enabled;
            GUI.enabled=enabled && (!IsPocketFilm || ClosestWax(LessonWax)>=0) && (chapter!=WickChapter || NearestWick()>=0);
            bool visitTarget=IconKey(GuideLink,IsPocketFilm?Sign.Map:Sign.Arrow,visit,true);
            GUI.enabled=enabled;
            if(visitTarget) VisitLesson();
        }
    }
}
