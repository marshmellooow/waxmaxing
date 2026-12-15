using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        string address="", rebind;
        bool relayLobby=true, commonShop;
        Vector2 catalogScroll, settingsScroll;
        static readonly Color Paper=new Color32(255,241,214,255), Dark=new Color32(51,29,23,255),
            Muted=new Color32(232,199,152,255), Gold=new Color32(255,192,85,255);
        static readonly CultureInfo WorkshopCulture=CultureInfo.GetCultureInfo("de-DE");
        static readonly string[] Actions={"Forward","Back","Left","Right","Jump","Work","Use","Boost","Ping","PlacePad","NextPad","Ready","Skills","Forge","Pocket","Fan","Orders","Dispatch","Chart","View","Garage","PocketInfo","ToolWheel"};
        static readonly string[] Labels={"Vorwärts","Rückwärts","Links","Rechts","Springen / Jetschub halten","Arbeiten","Benutzen","Schmelzboost","Markieren","Pad auf Wachs setzen","Anderes Pad wählen","Gruppe bereitmelden","Fähigkeitenbaum öffnen","Kühlrahmen / Klingenguss","Fund aus der Tasche benutzen","Fächerschnitt","Gussbuch","Talpost zum Ofen","Revierkarte","Schulterkamera umschalten","Fuhrpark öffnen","Pastille im Film erklären","Werkzeugrad halten / Wechsel antippen"};
        GUIStyle small, text, heading, press, quiet, caption, hudTitle, hudDetail, rightValue, entry, keycap, toastText;
        Texture2D wordmark, shiftPainting, findSeals;
        float canvasW, canvasH, displayedCargo;
        int lastBoostMs, boostScale=20000;
        bool cargoKnown;
        long minted;
        float mintStarted=-10, mintedAt=-10, boostedAt=-10;
        bool? sampledSteadyUi;
        bool StillWax => sampledSteadyUi ?? (ShiftPrefs.GetInt("look.steadyLight",0)!=0);

        void Styles()
        {
            if(small!=null) return;
            var body=Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Segoe UI","Arial"},18);
            var display=Font.CreateDynamicFontFromOSFont(new[]{"Georgia","Cambria","Arial"},30);
            small=Label(body,14,Muted); text=Label(body,19,Paper);
            hudDetail=new GUIStyle(small){wordWrap=true};
            heading=Label(display,31,Paper,true); hudTitle=Label(body,20,Paper,true);
            planHeadline=Label(display,23,Paper,true);
            press=Label(body,19,Dark,true,TextAnchor.MiddleCenter);
            quiet=Label(body,16,Paper,true,TextAnchor.MiddleCenter);
            toastText=new GUIStyle(quiet) {wordWrap=true};
            keycap=Label(body,15,Gold,true,TextAnchor.MiddleCenter);
            caption=Label(body,13,Gold,true);
            rightValue=Label(body,15,Paper,true,TextAnchor.MiddleRight);
            entry=new GUIStyle(text) { padding=new RectOffset(13,13,0,0) };
            wordmark=Resources.Load<Texture2D>("WaxPrint/Wordmark");
            shiftPainting=Resources.Load<Texture2D>("WaxPrint/Schmelzschicht");
        }

        void DrawFindSeal(Rect area,PocketWax kind)
        {
            if(kind==PocketWax.Empty) return;
            if(!findSeals) findSeals=Resources.Load<Texture2D>("WaxPrint/Fundpastillen");
            GUI.DrawTextureWithTexCoords(area,findSeals,new Rect(((int)kind-1)/3f,0,1f/3,1));
        }

        static GUIStyle Label(Font font,int size,Color color,bool bold=false,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var style=new GUIStyle(GUIStyle.none) {font=font,fontSize=size,fontStyle=bold?FontStyle.Bold:FontStyle.Normal,
                alignment=anchor,clipping=TextClipping.Clip,wordWrap=false};
            style.normal.textColor=style.hover.textColor=style.active.textColor=style.focused.textColor=color;
            return style;
        }
        static void Fill(Rect r,Color c)
        {
            if(Event.current.type==EventType.Repaint) GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,0);
        }
        static void Write(float x,float y,float w,float h,string value,GUIStyle style)
        {
            if(measuredLabels!=null) CheckPrintedLabel(x,y,w,h,value,style);
            GUI.Label(new Rect(x,y,w,h),value,style);
        }
        bool Button(float x,float y,float w,float h,string label,bool primary=false)
        { return MenuButton(x,y,w,h,label,null,primary); }
        Rect lastHovered;
        int lastHoveredFrame=-5;
        bool MenuButton(float x,float y,float w,float h,string label,string icon,bool primary=false)
        {
            var r=new Rect(x,y,w,h);
            bool click=WaxInterface.Button(r,label,primary,primary?press:quiet,StillWax,icon);
            KeySoundAt(r,click);
            return click;
        }
        static string KeyName(KeyCode key)
        {
            switch(key)
            {
                case KeyCode.Mouse0:return "LMT"; case KeyCode.Mouse1:return "RMT"; case KeyCode.Mouse2:return "Mausrad";
                case KeyCode.Space:return "Leertaste";case KeyCode.Escape:return "Esc";
                case KeyCode.LeftControl:return "Strg L";case KeyCode.RightControl:return "Strg R";
                case KeyCode.LeftShift:return "Shift L";case KeyCode.RightShift:return "Shift R";
                case KeyCode.LeftAlt:return "Alt L";case KeyCode.RightAlt:return "Alt R";
                case KeyCode.UpArrow:return "↑";case KeyCode.DownArrow:return "↓";
                case KeyCode.RightArrow:return "→";case KeyCode.LeftArrow:return "←";
                case KeyCode.Return:return "Enter";case KeyCode.KeypadEnter:return "Num Enter";
                case KeyCode.CapsLock:return "Feststell";case KeyCode.Backspace:return "Rücktaste";
                default:return key.ToString();
            }
        }
        static string Wu(int quantity) { return (quantity/1000f).ToString("0.#",WorkshopCulture); }
        static string Money(long amount) { return (amount/Economy.Coin).ToString("N0",WorkshopCulture); }
        void Meter(Rect r,float fraction)
        { WaxInterface.Meter(r,Mathf.Clamp01(fraction),Time.unscaledTime,StillWax); }

        void CoinReceipt(long coins)
        {
            if(coins<=0) return;
            float now=Time.unscaledTime;
            if(now-mintedAt>=.55f || now-mintStarted>=1 || minted==0) { minted=0; mintStarted=now; }
            minted+=coins;
            mintedAt=now;
            sound.Cue("coin");
        }

        void DrawPurse(float bottom,long balance)
        {
            float age=Time.unscaledTime-mintedAt;
            bool receipt=showReceipts && minted>0 && age>=0 && age<1.15f;
            float pressAge=Time.unscaledTime-mintStarted;
            float pulse=receipt && !StillWax?Mathf.Sin(Mathf.PI*Mathf.Clamp01(pressAge/.25f)):0;
            string value=Money(balance);
            float width=Mathf.Max(34,LineSize(value,signRight));
            float iconX=340-width-29;
            Glyph(iconX-pulse,bottom+13-pulse,22+pulse*2,Sign.Coins,Gold);
            Write(338-width,bottom+9,width+2,30,value,signRight);
            if(!receipt) return;
            if(GoldEnabled && !trial) bottom-=38;
            float t=StillWax?1:Mathf.Clamp01((1.15f-age)*4);
            var old=GUI.color;GUI.color=old*new Color(1,1,1,t);
            string income="+"+minted.ToString("N0",WorkshopCulture);
            float widthOfIncome=LineSize(income,signHot)+28;
            CastFace(new Rect(353-widthOfIncome,bottom-30,widthOfIncome,27),Cocoa,13);
            Write(341-widthOfIncome,bottom-30,widthOfIncome,27,income,signHot);
            GUI.color=old;
        }

        void OnGUI()
        {
            if(!proofTarget) PaintWithPointer();
        }

        void DrawInterface()
        {
            if((page!=Page.Loading && (!rig || !net)) || (visualCheck && galleryCloseup)) return;
            Styles();
            float scale=Mathf.Min(Screen.width/1000f,Screen.height/720f);
            if(scale<=0) return;
            var previous=GUI.matrix; GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            canvasW=Screen.width/scale; canvasH=Screen.height/scale;
            spotifyTop=19;
            if(watching) { GUI.matrix=previous; DrawCurtain(); return; }
            if(recordingWorkshop)
            {
                CompactStyles();
                if(toolDial) DrawToolWheel();
                else if(wickPrompt>=0 && economy.Wick(wickPrompt).Phase==WickPhase.Fork)
                    DrawWickFork(wickBeds[wickPrompt],economy.Wick(wickPrompt),new Vector2(canvasW,canvasH)*.5f,canvasH-186);
                GUI.matrix=previous;
                return;
            }
            if(toolDial && page==Page.Game && ShowToolWheel)
            {
                DrawToolWheel();
                GUI.matrix=previous;
                return;
            }
            if(photo!=null) { DrawPhoto(); GUI.matrix=previous; return; }
            if(page==Page.Loading || page==Page.Connecting)
            {
                DrawLoading(); DrawFps(); GUI.matrix=previous; return;
            }
            var backdrop=page==Page.Quarries && loadingPrint?loadingPrint:shiftPainting;
            if(!playing && backdrop) GUI.DrawTexture(new Rect(0,0,canvasW,canvasH),backdrop,ScaleMode.ScaleAndCrop);
            if(page==Page.Title && Stage>=6 && !playing && backdrop && !StillWax) TitleFire();
            if(page==Page.Trails || page==Page.TrailPause || page==Page.TrailResult) DrawTrials();
            else if(page==Page.TutorialChoice) DrawTutorialChoice();
            else if(page==Page.Intro) DrawInductionFilm();
            else if(page==Page.Game && playing)
            {
                if(trial) DrawTrialHud();
                else DrawHud();
            }
            else if(rehearsalView && (page==Page.FinalePreview || page==Page.Finished)) DrawFinalePreview();
            else if(page==Page.Finished) FinishedMenu();
            else if(page==Page.Shop && playing) DrawShop();
            else if(page==Page.Orders && playing) DrawOrders();
            else if(vehicleMap && playing) DrawAtlas();
            else if(page==Page.Developer && CanUseDeveloper) DrawDeveloper();
            else if(page==Page.SkillTree) DrawSkillTree();
            else if(page==Page.ResearchGuide) DrawResearchGuide();
            else if(page==Page.Treasure && playing) DrawTreasure();
            else if(page==Page.Forge && playing) DrawForge();
            else if(page==Page.Casino && playing) DrawCasino();
            else if(page==Page.Radio) DrawRadio();
            else if(page==Page.Colleague) DrawColleague();
            else if(page==Page.Fleet) DrawFleet();
            else if(page==Page.Garage) DrawGarage();
            else if(page==Page.Driving) DrawMotorHud();
            else if(page==Page.PurchasePlan) DrawPurchasePlan();
            else if(page==Page.Studio) DrawStudio();
            else if(page==Page.Handbook) DrawHandbook();
            else if(page==Page.Wardrobe) DrawWardrobe();
            else if(page==Page.Settings) Settings();
            else if(page==Page.Quarries) DrawQuarries();
            else if(page!=Page.Launch) DrawNavigation();
            if(page!=Page.Intro && page!=Page.TutorialChoice && page!=Page.Garage && page!=Page.Launch && page!=Page.Finished && ShowingNotice &&
               !(page==Page.Game && ShowingUnlock) && !AtlasOpen && page!=Page.Handbook)
                DrawNotice();
            if(playing && (page==Page.Game || page==Page.Shop)) DrawSkillUnlockToast();
            DrawMilestone();
            DrawSpotify();
            DrawFps();
            GUI.matrix=previous;
        }

        void DrawInvitation(float left,float y)
        {
            Write(left,y,202,40,net.JoinCode+"   ·   "+net.PlayerIds.Count+"/4",hudTitle);
            if(Button(left+204,y,169,40,"Code kopieren"))
            {
                GUIUtility.systemCopyBuffer=net.JoinCode;
                Say("Einladungscode kopiert. Teile ihn nur mit deiner Gruppe.");
            }
        }

        void SoloActions(float x,float y)
        {
            bool resume=File.Exists(savePath) || File.Exists(savePath+".bak");
            if(MenuButton(x,y,296,57,resume?"Soloschicht fortsetzen":"Soloschicht beginnen","play",true))
                BeginSoloShift();

            var plus=new Rect(x+305,y,57,57);
            if(Button(plus.x,plus.y,plus.width,plus.height,"")) BeginNewSoloShift();
            Glyph(plus.x+12,plus.y+11,33,Sign.Plus,Gold);
            if(page!=Page.Title || !plus.Contains(PadPointer.Position)) return;
            var hint=new Rect(plus.xMax+32,plus.center.y-38,389,76);
            WaxInterface.Panel(hint);
            Glyph(hint.x+15,hint.y+22,30,Sign.Save,Gold);
            Write(hint.x+56,hint.y+10,317,28,menuCursor?"A   Neue Soloschicht starten":"Neue Soloschicht starten",hudTitle);
            Write(hint.x+56,hint.y+36,317,26,"Legt sofort einen eigenen Spielstand an.",small);
        }

        void DrawNavigation()
        {
            float x=Mathf.Clamp(canvasW*.045f,36,88), top=(canvasH-604)*.5f;
            if(wordmark) GUI.DrawTexture(new Rect(x-5,top+4,423,145),wordmark,ScaleMode.ScaleToFit);
            else Write(x,top+18,415,100,"WaxMaxing",heading);
            if(page==Page.Title)
            {
                WaxInterface.Panel(new Rect(x,top+161,404,Stage>=6?463:434),true);
                Write(x+25,top+(Stage>=6?185:204),354,45,Stage>=6?"Lichtspiel · PT06b":"Die Wachswerkstatt",heading);
                if(Stage>=6)
                {
                    WaxInterface.Seal(new Rect(x+331,top+186,45,45),"mark");
                    Write(x+26,top+241,154,33,QuarryName(quarryNumber),text);
                    if(MenuButton(x+179,top+235,203,43,"Reviere verwalten","mark")) OpenQuarries();
                    WaxInterface.Rule(new Rect(x+25,top+291,354,2));
                    SoloActions(x+21,top+307);
                    if(MenuButton(x+21,top+372,362,49,"Gemeinsam spielen","crew")) SetPage(Page.Lobby);
                    if(MenuButton(x+21,top+429,362,49,"Zeitrennen   ·   90 Sekunden","flag")) OpenTrials();
                    if(MenuButton(x+21,top+486,362,48,"Charakter auswählen","pack")) OpenWardrobe(Page.Title);
                    if(Button(x+21,top+549,176,45,"Einstellungen")) { back=Page.Title; SetPage(Page.Settings); }
                    if(Button(x+206,top+549,177,45,"Spiel beenden")) Application.Quit();
                    return;
                }
                else
                {
                    Write(x+26,top+255,350,28,"Schneide Wachs, füttere den Ofen",text);
                    Write(x+26,top+281,350,28,"und bau deine Werkstatt aus.",text);
                }
                WaxInterface.Rule(new Rect(x+25,top+320,354,2));
                bool saved=File.Exists(savePath)||File.Exists(savePath+".bak");
                if(MenuButton(x+21,top+339,362,57,saved?"Soloschicht fortsetzen":"Soloschicht beginnen","play",true)) BeginSoloShift();
                if(Stage>=2 && MenuButton(x+21,top+405,362,50,"Gemeinsam spielen","crew")) SetPage(Page.Lobby);
                if(MenuButton(x+21,top+465,362,45,"Charakter auswählen","pack")) OpenWardrobe(Page.Title);
                if(Button(x+21,top+527,176,43,"Einstellungen")) { back=Page.Title; SetPage(Page.Settings); }
                if(Button(x+206,top+527,177,43,"Spiel beenden")) Application.Quit();
                return;
            }
            if(page==Page.Pause && GoldEnabled) { DrawShiftPause(x,top+161);return; }
            bool lobby=page==Page.Lobby;
            bool tutorialControl=page==Page.Pause && Stage>=6 && !developerTest;
            WaxInterface.Panel(new Rect(x,top+161,424,lobby?431:tutorialControl?466:415),true);
            float left=x+25, y=top+184;
            if(lobby)
            {
                Write(left,y,367,43,"Gemeinsame Schicht",heading);
                if(Button(left,y+59,178,42,"Direkt / LAN",!relayLobby)) { relayLobby=false; address="127.0.0.1"; }
                if(Button(left+188,y+59,185,42,"Online · Code",relayLobby) && !relayLobby) { relayLobby=true; address=""; }
                if(MenuButton(left,y+117,373,49,relayLobby?"Online-Schicht hosten":"Schicht hosten","crew",true)) Connect(true,relayLobby);
                Write(left,y+180,375,25,relayLobby?"Als Gast · Einladungscode des Hosts":"IP-Adresse des Hosts  ·  UDP 7777",small);
                var fieldBox=new Rect(left,y+211,relayLobby?236:373,44);
                WaxInterface.Well(fieldBox); address=GUI.TextField(fieldBox,address,64,entry);
                if(relayLobby && Button(left+245,y+211,128,44,"Einfügen"))
                {
                    string code=Network.CoopSession.NormalizeCode(GUIUtility.systemCopyBuffer);
                    if(code.Length==0) Say("Kopiere zuerst den Einladungscode.");
                    else { address=code; GUI.FocusControl(null); }
                }
                if(menuCursor) PadAddress(x+442,top+161);
                if(Button(left,y+268,373,46,"Beitreten") && (relayLobby || address.Trim().Length>0)) Connect(false,relayLobby);
                if(MenuButton(left,y+329,373,41,"Zurück","back")) SetPage(Page.Title);
            }
            else if(page==Page.Pause)
            {
                Write(left,y,375,43,networked?"Schicht läuft weiter":"Schicht pausiert",heading);
                if(networked && !string.IsNullOrEmpty(net.JoinCode)) DrawInvitation(left,y+45);
                else Write(left,y+50,375,28,networked?"Koop   ·   "+net.PlayerIds.Count+" / 4":"Solo   ·   Ofen und Boost pausiert",small);
                if(MenuButton(left,y+97,373,49,"Weiterarbeiten","play",true)) SetPage(Page.Game);
                if(Stage>=6 && Button(left,y+156,182,43,"Intro ansehen")) StartInductionFilm(Page.Pause);
                if(Button(left+192,y+156,181,43,"Meine Figur")) OpenWardrobe(Page.Pause);
                if(Button(left,y+207,373,43,"Zur Werkstatt zurückkehren")) { Recall(); SetPage(Page.Game); }
                if(Button(left,y+258,CanUseDeveloper?159:373,43,"Einstellungen")) { back=Page.Pause; SetPage(Page.Settings); }
                if(CanUseDeveloper && Button(left+169,y+258,204,43,"Entwicklermodus · F8")) OpenDeveloper();
                if(tutorialControl && Button(left,y+309,373,43,GuidedTutorialActive?"Tutorial beenden":"Tutorial spielen"))
                    ChooseTutorial(!GuidedTutorialActive);
                if(Button(left,y+(tutorialControl?360:309),373,43,developerTest?"Testschicht speichern und beenden":owner?"Speichern und Schicht beenden":"Schicht verlassen")) EndSession();
            }
        }

        bool pauseExtras;
        float BreakX=>Mathf.Clamp(canvasW*.045f,36,88)+25;
        float BreakY=>(canvasH-604)*.5f+184;
        Rect BreakKey(int row,int column=-1)=>new Rect(BreakX+(column==1?192:0),BreakY+97+row*56,
            column<0?373:181,46);

        void DrawShiftPause(float x,float y)
        {
            SignStyles();
            WaxInterface.Panel(new Rect(x,y,424,466),true);
            Write(BreakX,BreakY,375,43,networked?"Koop läuft weiter":developerTest?"Testschicht":"Schicht pausiert",heading);
            if(networked && !string.IsNullOrEmpty(net.JoinCode)) DrawInvitation(BreakX,BreakY+45);
            else
            {
                Glyph(BreakX,BreakY+54,20,networked?Sign.Crew:Sign.Clock,SeaGlass);
                Write(BreakX+28,BreakY+49,343,29,networked?net.PlayerIds.Count+" / 4 in deiner Gruppe":"Solo   ·   Ofen und Zeit pausiert",signHint);
            }
            if(!pauseExtras)
            {
                if(IconKey(BreakKey(0),Sign.Play,"Weiter",true)) SetPage(Page.Game);
                else if(IconKey(BreakKey(1,0),Sign.Map,"Revierkarte")) ToggleOrdersKey(true);
                else if(IconKey(BreakKey(1,1),Sign.Motor,"Fuhrpark")) OpenGarage();
                else if(IconKey(BreakKey(2,0),Sign.Book,"Gussbuch")) ToggleOrders();
                else if(IconKey(BreakKey(2,1),Sign.Film,"Lehrfilme"))
                {
                    if(HasFinds && (economy.Pocket(net.LocalPlayerId)!=PocketWax.Empty || economy.FindEffect(net.LocalPlayerId)!=PocketWax.Empty)) TogglePocketFilm();
                    else ToggleHandbook();
                }
                else if(IconKey(BreakKey(3,0),Sign.Settings,"Einstellungen",false,true))
                { back=Page.Pause;SetPage(Page.Settings); }
                else if(IconKey(BreakKey(3,1),Sign.Grid,"Mehr",false,true)) pauseExtras=true;
                WaxInterface.Rule(new Rect(BreakX,BreakY+332,373,2));
                if(IconKey(new Rect(BreakX,BreakY+352,373,48),owner?Sign.Save:Sign.Back,
                    !owner?"Schicht verlassen":developerTest?"Test speichern und beenden":"Speichern und beenden")) EndSession();
            }
            else
            {
                if(IconKey(BreakKey(0),Sign.Back,"Zurück",true)) pauseExtras=false;
                else if(IconKey(BreakKey(1),Sign.Home,"Zur Werkstatt zurückkehren")) { Recall();SetPage(Page.Game); }
                else if(IconKey(BreakKey(2,0),Sign.Person,"Meine Figur")) OpenWardrobe(Page.Pause);
                else if(IconKey(BreakKey(2,1),Sign.Replay,"Intro ansehen")) StartInductionFilm(Page.Pause);
                else if(!developerTest && IconKey(BreakKey(3),Sign.Book,GuidedTutorialActive?"Tutorial beenden":"Tutorial spielen"))
                    ChooseTutorial(!GuidedTutorialActive);
                else if(CanUseDeveloper && IconKey(BreakKey(developerTest?3:4),Sign.Tools,"Entwicklermodus   ·   F8")) OpenDeveloper();
                else PauseFeedback();
            }
            if(page==Page.Pause) DrawTimesheet(canvasW-x-424,y);
        }

        void FinishedMenu()
        {
            float phase=StillWax?1:Mathf.Clamp01((Time.unscaledTime-finishedAt)/.95f);
            if(GoldEnabled || rehearsalView) { DrawClosingCard(phase); return; }
            float x=(canvasW-512)*.5f,y=canvasH-237+16*(1-Mathf.SmoothStep(0,1,phase*3));
            WaxInterface.Panel(new Rect(x,y,512,202),true);
            WaxInterface.Impression(new Rect(x+22,y+27,53,53),"flag",phase);
            Write(x+88,y+23,400,52,"Schicht abgeschlossen",heading);
            Write(x+25,y+88,466,33,"Das Schiff ist gestartet. Deine Werkstatt bleibt.",text);
            WaxInterface.Rule(new Rect(x+25,y+123,462*Mathf.SmoothStep(0,1,Mathf.Clamp01((phase-.23f)/.63f)),2));
            if(Button(x+25,y+137,462,45,"In der Werkstatt weiterarbeiten",true)) LeavePresentation();
        }
        void DrawNotice()
        {
            var content=new GUIContent(notice);
            bool inGame=page==Page.Game;
            float w=Mathf.Clamp(quiet.CalcSize(content).x+42,205,inGame?canvasW*.53f:canvasW-52);
            float h=Mathf.Max(42,toastText.CalcHeight(content,w-34)+14);
            float y=page==Page.Driving?canvasH-208:inGame?20:canvasH-10-h;
            float x=inGame?20:(canvasW-w)*.5f;
            if(inGame || page==Page.Driving) HudPlate(new Rect(x,y,w,h),true);
            else WaxInterface.Panel(new Rect(x,y,w,h));
            Write(x+17,y+4,w-34,h-8,notice,toastText);
        }

        void FurnacePrompt(PlayerAccount account)
        {
            bool forge=ForgeAvailable && !GuidedTutorialActive;
            bool boost=economy.BoostCharges>0 && economy.BoostRemainingMs<=0 && !GuidedTutorialActive;
            float h=forge || boost?138:99;
            float leftKey=KeyWidth(ActionHint("Use"));
            float first=forge?KeyWidth(ActionHint("Forge"))+129:0;
            float second=boost?KeyWidth(ActionHint("Boost"))+97:0;
            float w=Mathf.Max(Mathf.Max(315,first+second+29),leftKey+232);
            float x=canvasW-w-20,y=canvasH-h-20;
            HudPlate(new Rect(x,y,w,h),true);
            Glyph(x+14,y+13,26,Sign.Fire,Brass);
            WaxLettering.Draw(WaxLabel.Schmelzofen,new Rect(x+48,y+7,185,36),false);
            int accepted=Math.Min(account.Inventory,economy.BufferCapacity-economy.Queued);
            float row=y+47;
            if(FillingFirstBag)
                Write(x+17,row,w-87,25,"Erst die Tasche füllen",signValue);
            else if(accepted>0)
            {
                float e=HintCap(x+14,row,ActionHint("Use"));
                Write(e,row,x+w-e-73,25,Wu(accepted)+" WU einwerfen",signValue);
            }
            else Write(x+17,row,w-32,25,economy.Queued>=economy.BufferCapacity?"Ofen voll":
                economy.Queued>0?"Wachs schmilzt":"Bereit für Wachs",signValue);
            Write(x+w-116,row,101,25,Mathf.RoundToInt(economy.Queued*100f/economy.BufferCapacity)+" %",signHot);
            Meter(new Rect(x+14,y+77,w-28,11),(float)economy.Queued/economy.BufferCapacity);
            if(forge)
            {
                float f=HintCap(x+14,y+98,ActionHint("Forge"));
                Write(f,y+98,106,25,forgeHolding?"Abdruck":"Klingenguss",briefDetail);
            }
            if(boost)
            {
                float b=HintCap(x+14+first,y+98,ActionHint("Boost"));
                Write(b,y+98,Mathf.Max(70,x+w-b-7),25,"Boost × "+economy.BoostCharges,briefDetail);
            }
        }

        void Interaction(string key,string action,float y)
        {
            CompactStyles();
            float w=Mathf.Min(canvasW-80,KeyWidth(key)+LineSize(action,signValue)+35);
            float x=(canvasW-w)*.5f;
            HudPlate(new Rect(x,y,w,39));
            float start=HintCap(x+8,y+7,key);
            Write(start,y,w-(start-x)-9,39,action,signValue);
        }

        bool FirstUpgradeReady(PlayerAccount a) => a.ToolTier==0 && !Racing &&
            a.Money>=ShopCatalog.Find(UpgradeId.Scraper).Price*Economy.Coin;
        bool FirstLoadDue(PlayerAccount a) => GuidedTutorialActive?TutorialAtKiln:
            a.ToolTier==0 && !Racing && economy.Delivered<12000 && a.Inventory+economy.Delivered>=12000;

        void EarlyGoal(PlayerAccount account,ref string goal,ref string detail)
        {
            if(account.Inventory>=account.Capacity || FirstLoadDue(account))
            {
                goal=FirstLoadDue(account)?"Erste Ladung zum Ofen":"Tasche voll   ·   zum Ofen";
                detail=ActionHint("Use")+"   Am Kessel einwerfen";
            }
            else if(FirstUpgradeReady(account))
            {
                goal="Handschaber kaufen";
                detail=ActionHint("Use")+"   Werkbank neben dem Ofen";
            }
            else if(!firstCut && account.Inventory==0 && economy.Delivered==0)
            {
                goal="Helles Wachs abschaben";
                detail="Nach unten zielen und "+ActionHint("Work")+
                    (ShiftPrefs.GetInt("work.toggle",0)==1?" drücken":" halten");
            }
            else if(economy.Sweeps==0 && economy.Stamps<2 && economy.Delivered<12000)
            {
                goal=account.Momentum>=100?"Fächerschnitt bereit":"Schwung aufbauen";
                detail=account.Momentum>=100?ActionHint("Fan")+"   Auf das Wachs zielen und drücken":
                    (gamepad.Active?"Beim Schaben RS seitlich bewegen":"Beim Schaben seitlich ziehen")+"   ·   "+account.Momentum+" / 100";
            }
            else if(economy.Delivered<12000)
            {
                goal="Erster Ofenauftrag   ·   12 WU";
                detail="Noch "+Wu((int)(12000-economy.Delivered)-account.Inventory)+" WU sammeln";
            }
            else
            {
                goal="Für den Handschaber sparen";
                detail=Money(account.Money)+" / "+ShopCatalog.Find(UpgradeId.Scraper).Price+" Münzen   ·   "+ActionHint("Orders")+" Aufträge";
            }
        }

        void DrawHud()
        {
            var account=economy.Get(net.LocalPlayerId);
            string goal=Stage==0?"Erkunde die Werkhalle":account.Inventory==account.Capacity?"Bring dein Wachs zum Ofen":account.Money>=65*Economy.Coin && !economy.Has(net.LocalPlayerId,UpgradeId.Scraper)?"Kaufe den Handschaber an der Werkbank":Stage>=3 && !economy.Found(1) && account.ToolTier>=1?"Lege die Fundkiste am Einstiegsstreifen frei":"Trage die helle Wachskante ab";
            string detail="";
            if(GoldEnabled && account.ToolTier==0) EarlyGoal(account,ref goal,ref detail);
            else if(Stage>=3 && account.ToolTier==0 && account.Inventory>=account.Capacity/2 && account.Money==0)
            {
                goal="Bring deine erste Ladung zum Ofen";
                detail="Auf dem Werkstattdeck am Kessel  ·  "+ActionHint("Use")+" zum Einwerfen";
            }
            if(Stage>=4 && (economy.Found(1) || economy.Phase>0 || GoldEnabled && account.ToolTier>0) && account.Inventory<account.Capacity &&
               (!GoldEnabled || account.ToolTier>0 || economy.Phase>0))
            {
                goal=economy.Phase==0?"Fülle den Ofen und baue dein erstes Pad":economy.Phase<3?"Untersuche die nächste Wachsschicht":"Arbeite dich zur tiefsten Schicht vor";
                detail=economy.ResearchHint;
                if(GoldEnabled) ResearchGoal(account,ref goal,ref detail);
                if(Stage>=5 && economy.Phase>=5)
                {
                    goal=economy.FinaleUnlocked?"Grabe am Funksignal bis zum Metall":"Kaufe den Hochtemperaturkern";
                    detail=economy.FinaleUnlocked?ActionHint("Chart")+"   Signal   ·   "+TargetBearing(digSite.RevealTarget):
                        ActionHint("Orders")+"   Hauptziel   ·   Zum Kern";
                    if(finalSurvey!=null && finalSurvey.Revealed) { goal="Lege den Startplatz frei"; detail=""; }
                }
            }
            if(GoldEnabled && economy.MotorPool && !trial)
            {
                var mole=economy.Motor(2);
                if(economy.FreightOn && economy.AutoSatchel(account.Id) &&
                    (account.Inventory>=account.Capacity || economy.WaitingForPickup(account.Id)))
                {
                    goal=economy.Queued>=economy.BufferCapacity?"Werkpost wartet auf den Ofen":"Werkpost holt deine Tasche ab";
                    detail="Automatische Abholung ab 75 %   ·   "+ActionHint("Garage")+"  Fuhrpark";
                }
                else if(mole.Job==MotorJob.Salvage)
                {
                    goal=mole.Paused || PlanOnHold(mole)?"Die Bergung pausiert":"Tiefenkrabbe   ·   Bergung "+mole.Percent+" %";
                    detail=ActionHint("Garage")+"   Auftrag und Kamera öffnen";
                }
                else if(economy.Plan.Active && account.Inventory<account.Capacity)
                {
                    var plan=economy.Plan;
                    goal=plan.Status==PlanStatus.Paused?"Abbauplan pausiert":"Abbauplan   ·   "+GoalName(plan.Goal);
                    detail=Weight(plan.Output)+" abgebaut   ·   "+ActionHint("Garage")+"  Schichtbericht";
                    if(plan.WithSalvage && !economy.FinaleUnlocked && economy.Phase>=3 &&
                        economy.PurchasePlan(account.Id)!=UpgradeId.FinalHeat && plan.Status!=PlanStatus.Paused)
                    {
                        if(WaitingForCore) goal="Bergung wartet auf den Kern";
                        detail=ActionHint("Garage")+"   Plan ansehen   ·   Hochtemperaturkern einplanen";
                    }
                }
                else if(economy.FinaleUnlocked && account.Inventory<account.Capacity)
                {
                    goal=finalSurvey!=null && finalSurvey.Revealed?"Lege den Startplatz frei":"Grabe am Funksignal bis zum Metall";
                    detail=ActionHint("Orders")+"   Hauptziel   ·   "+ActionHint("Garage")+"   Bergung starten";
                }
                else if(economy.Phase==1 && account.Inventory<account.Capacity &&
                    economy.Extracted(1)<380000 && economy.Motor(0).Raised>0)
                {
                    goal="Sammle Honigwachs mit dem Honigdachs";
                    detail=Weight(economy.Extracted(1))+" / 380 WU   ·   "+ActionHint("Garage")+"  Honigader suchen";
                }
            }
            if(finalSurvey!=null && finalSurvey.Ready)
            {
                goal=LocalReady?"Warte auf deine Schicht":"Melde dich zum Start bereit";
                detail="";
            }
            if(economy.Completed) { goal="Freie Schicht · räume die Werkstatt auf"; detail=""; }
            if(buildGoal!=null && account.Inventory<account.Capacity && !FirstLoadDue(account) && !developerTest)
                BuildDirections(ref goal,ref detail);
            bool tutorial=GuidedTutorialActive && !FollowingRoute;
            string lessonIcon=null;
            bool guiding=tutorial;
            if(FollowingRoute)
            {
                if(surveyLayer>=0) ProbeDirections(ref goal,ref detail);
                if(markedLocker!=null) PlumbDirections(ref goal,ref detail);
            }
            else if(tutorial) TutorialInstruction(out goal,out detail,out lessonIcon);
            else guiding=DrawLesson(ref goal,ref detail,out lessonIcon);
            if(Racing)
            {
                guiding=false;
                bool full=account.Inventory>=account.Capacity;
                goal=full?"Tasche leeren":sprint.Active?"Schneide in den Zielring":"Gleich geht’s los";
                detail=full?(economy.DispatchAmount(account.Id)>0?ActionHint("Dispatch")+"   Talpost rufen oder am Ofen abgeben":"Zurück zum Schmelzofen"):
                    sprint.Combo==0?"Triff das Wachs im leuchtenden Kreis.":sprint.Combo+" in Folge   ·   nächster Ring +"+(sprint.Multiplier*ExpressShift.ChargePerRing);
            }
            CompactStyles();
            GoalBadge(account,goal,detail,guiding,tutorial,lessonIcon);
            float cx=canvasW*.5f,cy=canvasH*.5f;
            ProjectShoulderSight(account,ref cx,ref cy);
            int wick=WickGuideIndex();
            if(GoldEnabled) { WorkStatus(account); if(!Inspecting) DrawWorkSight(account,cx,cy,wick>=0); }
            else { Fill(new Rect(cx-2,cy-2,4,4),Dark); Fill(new Rect(cx-1,cy-1,2,2),Paper); }
            if(tutorial && !Inspecting && wick<0) DrawTutorialWaypoint(cx,cy);
            bool kiln=Near(rig.transform.position,Workshop.Furnace);
            if(!kiln && wick>=0) DrawWickGuide(wick,account,cx,cy);
            else if(!kiln && context.Length!=0 && looseWax!=PocketWax.Empty) PocketPrompt(cy);
            else if(!kiln && wickPrompt<0 && context.Length!=0 && !(tutorial && tutorialStep==TutorialStep.Wheel)) Interaction(ActionHint("Use"),context,greeting?canvasH*.71f:cy+39);
            else if(!kiln && !GoldEnabled && Stage>0 && !tutorial && tutorialStep!=TutorialStep.Skipped &&
                !firstCut && account.ToolTier==0 && account.Inventory==0 && account.Money==0)
                Interaction(ActionHint("Work"),"Nach unten zielen und schaben",cy+60);
            DrawSatchel(account);
            RightEquipment(account,kiln);
            DrawJetMeter(account);
            lastBoostMs=economy.BoostRemainingMs;
        }
    }
}
