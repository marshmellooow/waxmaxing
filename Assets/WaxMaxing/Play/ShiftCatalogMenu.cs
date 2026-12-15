using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly Color LedgerHoney = new Color32(244, 182, 86, 255);
        static readonly Color LedgerCream = new Color32(255, 231, 176, 255);
        static readonly Color LedgerBronze = new Color32(116, 77, 53, 255);
        static readonly Color LedgerInk = new Color32(52, 31, 31, 255);
        static readonly string[] SettingsTabs = { "Bild & Effekte", "Ton", "Bedienung", "Spielansicht", "Controller" };
        int settingsTab;
        GUIStyle ledgerThumb, scrollThumb, ledgerValue, ledgerCaption;

        void LedgerStyles()
        {
            if (ledgerThumb != null) return;
            ledgerThumb = new GUIStyle(GUIStyle.none) { fixedWidth = 23, fixedHeight = 28 };
            scrollThumb = new GUIStyle(GUIStyle.none) { fixedWidth = 13 };
            ledgerValue = new GUIStyle(small) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Bold };
            ledgerValue.normal.textColor = LedgerCream;
            ledgerCaption = new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
        }

        static void Lozenge(Rect r, Color color)
        {
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, color, 0, r.height * .5f);
        }

        // Keep Unity's wheel handling and move the same scroll position with the cast-brass thumb.
        void BeginLedgerScroll(Rect area, float contentHeight, ref Vector2 offset)
        {
            const float railWidth = 18;
            var view = new Rect(area.x, area.y, area.width - railWidth, area.height);
            float range = Mathf.Max(0, contentHeight - view.height);
            offset.y=PadPointer.Scroll(offset.y,range);
            offset.x = 0;
            offset.y = Mathf.Clamp(offset.y, 0, range);
            if (range > 0)
            {
                var rail = new Rect(view.xMax + 3, area.y + 6, 13, area.height - 12);
                float grip = Mathf.Max(36, rail.height * view.height / contentHeight);
                scrollThumb.fixedHeight = grip;
                offset.y = GUI.VerticalSlider(rail, offset.y, 0, range, GUIStyle.none, scrollThumb);
                float y = rail.y + (rail.height - grip) * offset.y / range;
                Lozenge(new Rect(rail.x + 3, rail.y, 7, rail.height), LedgerInk);
                Lozenge(new Rect(rail.x + 1, y, 11, grip), LedgerBronze);
                Lozenge(new Rect(rail.x + 3, y + 2, 7, grip - 4), LedgerHoney);
                Lozenge(new Rect(rail.x + 4, y + 4, 2, Mathf.Max(8, grip * .32f)), LedgerCream);
            }
            offset = GUI.BeginScrollView(view, offset, new Rect(0, 0, view.width, Mathf.Max(view.height, contentHeight)),
                false, false, GUIStyle.none, GUIStyle.none);
            PadPointer.Group(view,offset);
        }

        static string OfferIcon(UpgradeId id)
        {
            switch (id)
            {
                case UpgradeId.HoneyRack: case UpgradeId.MailSpool: case UpgradeId.CargoFrame: return "pack";
                case UpgradeId.Updraft: return "jet";
                case UpgradeId.FreightHook: return "pad";
                case UpgradeId.GoldCore: return "coin";
                case UpgradeId.TwinRoller: return "tool";
                case UpgradeId.Bag1: case UpgradeId.Bag2: case UpgradeId.Bag3:
                case UpgradeId.Bag4: case UpgradeId.Bag5: case UpgradeId.Bag6: return "pack";
                case UpgradeId.Run1: case UpgradeId.Run2: case UpgradeId.Run3:
                case UpgradeId.Jump1: case UpgradeId.Jump2: return "boot";
                case UpgradeId.Jet1: case UpgradeId.Jet2: case UpgradeId.Jet3: return "jet";
                case UpgradeId.Pad1: case UpgradeId.Pad2: case UpgradeId.Pad4: return "pad";
                case UpgradeId.FurnaceYield1: case UpgradeId.FurnaceYield2: case UpgradeId.FurnaceYield3: return "coin";
                case UpgradeId.Lighter: case UpgradeId.HotTool: case UpgradeId.Flame: case UpgradeId.WideFlame:
                case UpgradeId.FinalHeat: case UpgradeId.FurnaceSpeed1: case UpgradeId.FurnaceSpeed2:
                case UpgradeId.FurnaceSpeed3: case UpgradeId.KilnLine: return "fire";
                case UpgradeId.FurnaceBuffer1: case UpgradeId.FurnaceBuffer2: return "wax";
                default: return "tool";
            }
        }

        int donation;
        static readonly int[] DonationSteps={10,1000,10000,50000};

        void DonationBar(float x,float y)
        {
            long available=economy.Get(net.LocalPlayerId).Money/Economy.Coin;
            if(economy.Phase<3)
            {
                if(Button(x,y,260,43,"10 Münzen spenden")) Send(Act.Donate,10);
                return;
            }
            if(donation>available) donation=0;
            if(donation>0)
            {
                Write(x+3,y,317,43,donation.ToString("N0",WorkshopCulture)+" eigene Münzen spenden?",text);
                if(Button(x+326,y,137,43,"Abbrechen")) donation=0;
                else if(Button(x+469,y,143,43,"Spenden",true))
                {
                    Send(Act.Donate,donation);
                    donation=0;
                }
                return;
            }
            Write(x+3,y,151,43,"Münzen spenden",small);
            for(int i=0;i<DonationSteps.Length;i++)
            {
                int amount=DonationSteps[i];
                GUI.enabled=available>=amount;
                if(Button(x+144+i*117,y,111,43,amount.ToString("N0",WorkshopCulture)))
                {
                    if(amount==10) Send(Act.Donate,amount);
                    else donation=amount;
                }
            }
            GUI.enabled=true;
        }

        void Wallet(float x, float y, string label, long balance)
        {
            WaxInterface.Well(new Rect(x, y, 175, 62));
            WaxInterface.Seal(new Rect(x + 10, y + 14, 35, 35), "coin");
            Write(x + 52, y + 7, 113, 21, label, small);
            Write(x + 52, y + 27, 114, 28, Money(balance), text);
        }

        void PurchaseStamp(float row, UpgradeId item)
        {
            WaxInterface.Well(new Rect(622, row + 13, 154, 42));
            WaxInterface.Impression(new Rect(629,row+23,30,30),MakerMark(ShopCatalog.Find(item)),CastingPhase(item));
            Write(662, row + 16, 106, 34, "Gekauft", quiet);
        }

        string LighterGuide()
        {
            if(gamepad.Active) return "Mit RT erwärmen. Mit LB zur Schaufel\nwechseln und binnen 18 s abschaufeln.";
            return "[4] + ["+ActionHint("Work")+"] erwärmt Schicht 2.\nMit [3] binnen 18 s abschaufeln.";
        }

        void DrawShop()
        {
            LedgerStyles(); SkillStyles();
            if(GuidedTutorialActive && tutorialStep==TutorialStep.Buy && economy.Get(net.LocalPlayerId).ToolTier==0)
            {
                DrawFirstPurchase();
                return;
            }
            const float width = 880, height = 636, rowHeight = 72;
            float x = (canvasW - width) * .5f, y = (canvasH - height) * .5f;
            WaxInterface.Panel(new Rect(x, y, width, height), true);
            WaxInterface.Seal(new Rect(x + 32, y + 32, 58, 58), "tool");
            Write(x + 103, y + 29, 270, 62, "Werkbank", heading);
            Wallet(x + 486, y + 31, "Meine Münzen", economy.Get(net.LocalPlayerId).Money);
            Wallet(x + 670, y + 31, "Werkstattkasse", economy.WorkshopMoney);
            Offer step=NextPurchase();
            if(step!=null && Button(x+310,y+38,157,48,"Mein Bauziel"))
            { ShowPlan(buildGoal.Id); OpenSkillTree(Page.Shop); return; }
            if (Button(x + 33, y + 116, 204, 44, "Ausrüstung", !commonShop) && commonShop)
            { commonShop = false; donation=0; catalogScroll = Vector2.zero; }
            if (Button(x + 244, y + 116, 213, 44, "Gemeinsam", commonShop) && !commonShop)
            { commonShop = true; catalogScroll = Vector2.zero; }
            FilterButton(x+485,y+116,83,ShopFilter.All,"Alle");
            FilterButton(x+575,y+116,132,ShopFilter.Next,"Erreichbar");
            FilterButton(x+714,y+116,132,ShopFilter.Budget,"Bezahlbar");
            WaxInterface.Rule(new Rect(x + 34, y + 177, width - 68, 2));

            int rows=CollectOffers(shopFilter,commonShop);
            var area = new Rect(x + 34, y + 191, width - 68, 347);
            BeginLedgerScroll(area, rows * rowHeight, ref catalogScroll);
            if(rows==0)
            {
                bool done=true;
                foreach(var o in ShopCatalog.All)
                    if(o.Shared==commonShop && o.MinimumStage<=Stage && !economy.Has(net.LocalPlayerId,o.Id))
                    { done=false; break; }
                WaxInterface.Seal(new Rect(365,57,65,65),done?"flag":"coin");
                Write(43,142,705,37,done?"Alle Pläne in diesem Bereich sind gebaut.":
                    shopFilter==ShopFilter.Budget?"Im Moment ist kein weiterer Plan bezahlbar.":"Unter „Alle“ siehst du, was für die nächsten Pläne fehlt.",quiet);
                if(Button(271,202,252,44,"Alle Pläne anzeigen")) shopFilter=ShopFilter.All;
            }
            float row = 0;
            for(int index=0;index<rows;index++)
            {
                var offer=benchRows[index];
                if (row + rowHeight >= catalogScroll.y && row <= catalogScroll.y + area.height)
                {
                    OfferPrint(row,offer,step==offer);
                    Write(72,row+4,415,35,offer.Name,text);
                    if(step==offer) Write(340,row+9,130,23,step==buildGoal?"BAUZIEL":"VORSTUFE",rightValue);
                    Write(72,row+29,419,40,offer.Id==UpgradeId.Lighter?LighterGuide():offer.Effect,small);
                    var state=economy.PurchaseStatus(net.LocalPlayerId,offer.Id);
                    string price = offer.Price.ToString("N0", WorkshopCulture);
                    if (state==PurchaseState.Ready)
                    {
                        if (Button(513, row + 12, 263, 44, "Kaufen · " + price + " Münzen", true))
                            Send(Act.Buy, (int)offer.Id);
                    }
                    else if (state==PurchaseState.Suggest)
                    {
                        if (Button(513, row + 12, 263, 44, "Host vorschlagen · " + price))
                            Send(Act.Suggest, (int)offer.Id);
                    }
                    else if (state==PurchaseState.Owned)
                    {
                        PurchaseStamp(row, offer.Id);
                    }
                    else if (state==PurchaseState.Research && economy.PhaseLimit>0)
                    {
                        Write(492,row+1,280,22,PlanCondition(economy,offer)+"   ·   "+price+" Münzen",ledgerValue);
                        if(ResearchKey(new Rect(494,row+24,282,43),economy.Study())) OpenResearchGuide(offer);
                    }
                    else
                    {
                        string progress=state==PurchaseState.Blueprint?Gathered(economy.TotalExtracted,offer.BlueprintWu)+" · ":"";
                        Write(495,row+6,277,31,progress+price+" Münzen",ledgerValue);
                        Write(495,row+34,277,25,PurchaseHint(economy,net.LocalPlayerId,offer,state),ledgerCaption);
                    }
                    WaxInterface.Rule(new Rect(8, row + rowHeight - 3, 770, 1));
                }
                row += rowHeight;
            }
            GUI.EndScrollView(); PadPointer.EndGroup();
            WaxInterface.Rule(new Rect(x + 34, y + 551, width - 68, 2));
            if(commonShop) DonationBar(x+33,y+565);
            if(!commonShop) Write(x+37,y+568,530,34,"Wähle ein Bild für den Bauplan und seine Vorstufen.",small);
            if (Button(x + width - 209, y + 565, 175, 43, "Zurück")) SetPage(Page.Game);
        }

        // Keep the new shortcut distinct even on older profiles that already
        // assigned I to another action. No existing binding is overwritten.
        static bool ShortcutInUse(KeyCode key,string except="PocketInfo")
        {
            foreach(string name in Actions)
                if(name!=except && WorkerRig.Bind(name)==key) return true;
            return false;
        }
        static void PrepareWheelKey()
        {
            WorkerRig.WheelFallback=KeyCode.None;
            if(!ShortcutInUse(WorkerRig.Bind("ToolWheel"),"ToolWheel")) return;
            foreach(char c in "xzryuopnklqabcdefghijmstvw")
                if(!ShortcutInUse((KeyCode)c,"ToolWheel")) { WorkerRig.WheelFallback=(KeyCode)c;return; }
        }
        static void PrepareFilmKey()
        {
            if(!ShortcutInUse(WorkerRig.Bind("PocketInfo"))) return;
            foreach(char c in "iopuynklqzxabcdefghjmrstvw")
            {
                var key=(KeyCode)c;
                if(!ShortcutInUse(key)) { WorkerRig.FilmFallback=key;return; }
            }
        }
        bool BindShortcut(string name,KeyCode key)
        {
            if(name=="ToolWheel"?ShortcutInUse(key,"ToolWheel") || key>=KeyCode.Alpha1 && key<=KeyCode.Alpha6 ||
                key==KeyCode.F1 || key==KeyCode.F8:key==WorkerRig.Bind("ToolWheel"))
            { Say("Taste belegt. Wähle eine freie Taste für das Werkzeugrad.");return false; }
            if(name=="PocketInfo"?ShortcutInUse(key):key==WorkerRig.Bind("PocketInfo"))
            { Say("Taste belegt. Wähle eine freie Taste für den Pastillenfilm.");return false; }
            ShiftPrefs.SetInt("bind."+name,(int)key);
            if(name=="PocketInfo") WorkerRig.FilmFallback=KeyCode.None;
            if(name=="ToolWheel") WorkerRig.WheelFallback=KeyCode.None;
            return true;
        }

        void Settings()
        {
            LedgerStyles();
            if (rebind != null && (Event.current.type == EventType.KeyDown || Event.current.type == EventType.MouseDown))
            {
                var e = Event.current;
                var key = e.isKey ? e.keyCode : (KeyCode)((int)KeyCode.Mouse0 + e.button);
                if (key != KeyCode.Escape && key != KeyCode.None) BindShortcut(rebind,key);
                rebind = null;
                e.Use();
            }
            const float width = 780, fullHeight = 632;
            float height = settingsTab == 1 && Stage<6 ? 590 : fullHeight;
            float x = (canvasW - width) * .5f, y = (canvasH - fullHeight) * .5f;
            WaxInterface.Panel(new Rect(x, y, width, height), true);
            WaxInterface.Seal(new Rect(x + 33, y + 29, 56, 56), "gear");
            Write(x + 102, y + 26, 550, 60, "Einstellungen", heading);
            int tabs=Stage>=6?SettingsTabs.Length:3;
            float span=(width-64)/tabs;
            for (int i = 0; i < tabs; i++)
            {
                if (Button(x + 35 + i * span, y + 102, span-9, 43, SettingsTabs[i], settingsTab == i) && settingsTab != i)
                {
                    settingsTab = i;
                    settingsScroll = Vector2.zero;
                    rebind = null;
                }
            }
            WaxInterface.Rule(new Rect(x + 35, y + 160, width - 70, 2));
            int bindings = Stage >= 6 ? Actions.Length : Stage >= 5 ? 13 : Stage >= 4 ? 11 : 9;
            // Both ends of the list and the paging stops land between rows.
            float visible=settingsTab==2?320:settingsTab==0 || settingsTab==4?330:height-283;
            var area = new Rect(x + 40, y + 177, 700, visible);
            float content = settingsTab == 2 ? 112 + bindings * 52 : settingsTab == 0 ? 552 : settingsTab==4 ? 620 : area.height;
            BeginLedgerScroll(area, content, ref settingsScroll);
            switch (settingsTab)
            {
                case 0:
                    DisplayOptions();
                    Slider(278, "Sichtfeld", "look.fov", 70, 50, 105);
                    Toggle(332, "Kopfbewegung", "look.bob", true);
                    Toggle(386, "Kameraerschütterung", "look.shake", true);
                    Toggle(440, "Bewegungsunschärfe", "look.blur", false);
                    Toggle(494, "Ruhige Lichteffekte", "look.steadyLight", false);
                    Write(7, 222, 238, 42, "Grafikqualität", text);
                    string[] tiers = QualitySettings.names;
                    float tabWidth = 359f / tiers.Length;
                    for (int i = 0; i < tiers.Length; i++)
                    {
                        int q = QualitySettings.GetQualityLevel();
                        if (Button(312 + i * tabWidth, 222, tabWidth - 7, 42, tiers[i], q == i) && q != i)
                        { QualitySettings.SetQualityLevel(i, true); ShiftPrefs.SetInt("graphics.quality", i); ApplyFramePacing(); rig.ApplyMotionPreference(); }
                    }
                    break;
                case 1:
                    Slider(0, "Maschinen", "audio.machines", .7f, 0, 1);
                    Slider(43, "Werkzeuge und Effekte", "audio.effects", .8f, 0, 1);
                    Slider(86, "Musik", "audio.music", .35f, 0, 1);
                    if(Stage>=6)
                    {
                        Slider(129, "Wind und Umgebung", "audio.nature", .6f, 0, 1);
                        Slider(172, "Menüs und Hinweise", WorkshopAudio.FeedbackKey, WorkshopAudio.FeedbackDefault, 0, 1);
                        RadioSettingsButton(215);
                        SpotifyOptions();
                    }
                    break;
                case 2:
                    Slider(0, "Mausempfindlichkeit", "look.sensitivity", 1.7f, .3f, 6);
                    Toggle(54, "Arbeitstaste umschalten", "work.toggle", false);
                    for (int i = 0; i < bindings; i++)
                    {
                        float row = 112 + i * 52;
                        Write(7, row, 410, 40, Labels[i], text);
                        if (Button(444, row, 219, 39, rebind == Actions[i] ? "Taste drücken …" : KeyName(WorkerRig.Bind(Actions[i]))))
                        {
                            if(gamepad.Active) Say("Wähle die Taste mit der Maus. Die Controller-Belegung steht unter Controller.");
                            else rebind=Actions[i];
                        }
                        WaxInterface.Rule(new Rect(7, row + 46, 656, 1));
                    }
                    break;
                case 3:
                    Toggle(0,"Schulterkamera   ·   "+ActionHint("View"),"view.shoulder",false);
                    Toggle(43,"Über die linke Schulter blicken","view.left",false);
                    Toggle(86,"Flugbegleitung   ·   "+Pilots.Names[currentPilot],"view.postbee",true);
                    Toggle(129,"Großes Fadenkreuz","view.large",false);
                    Toggle(172,"Abbaumenge am Fadenkreuz","view.receipt",true);
                    Toggle(215,"Auftrag und Ofenfüllstand","view.orders",true);
                    Toggle(258,"Tastenleiste oben rechts","view.shortcuts",true);
                    CinemaOptions(303);
                    break;
                case 4:
                    PadSettings();
                    break;
            }
            GUI.EndScrollView(); PadPointer.EndGroup();
            WaxInterface.Rule(new Rect(x + 35, y + height - 84, width - 70, 2));
            if(content>visible)
            {
                float travel=content-visible,step=settingsTab==2?312:travel;
                bool enabled=GUI.enabled;
                GUI.enabled=enabled && settingsScroll.y>.5f;
                if(Button(x+35,y+height-67,149,43,"↑  Nach oben"))
                    settingsScroll.y=Mathf.Max(0,settingsScroll.y-step);
                GUI.enabled=enabled && settingsScroll.y<travel-.5f;
                if(Button(x+193,y+height-67,149,43,"Nach unten  ↓"))
                    settingsScroll.y=Mathf.Min(travel,settingsScroll.y+step);
                GUI.enabled=enabled;
                Write(x+359,y+height-67,206,43,gamepad.Active?"Rechter Stick scrollt":"Mit Mausrad scrollen",small);
            }
            else if(settingsTab==3)
            {
                SignStyles();
                bool film=new Rect(area.x,area.y+303,675,43).Contains(PadPointer.Position);
                string cue=film
                    ?CanFilm?"Eine Eingabe holt dich zurück. Die Schicht läuft weiter.":"Vorschau im Revier möglich, wenn du zu Fuß stillstehst."
                    :gamepad.Active?"Im Stand den rechten Stick seitlich bewegen.":"Im Stand mit der Maus um die Figur drehen.";
                Glyph(x+41,y+height-57,23,film?Sign.Film:Sign.Orbit,SeaGlass);
                Write(x+76,y+height-67,479,43,cue,signValue);
            }
            if (Button(x + width - 206, y + height - 67, 172, 43, "Fertig", true))
            { rebind = null; ShiftPrefs.Save(); SetPage(back); }
        }

        void Slider(float y, string name, string key, float def, float min, float max)
        {
            float value = ShiftPrefs.GetFloat(key, def);
            Write(7, y, 280, 42, name, text);
            var hit = new Rect(301, y + 7, 292, 31);
            float next = PadPointer.Slider(hit,value,min,max,ledgerThumb);
            if (!Mathf.Approximately(next, value))
            {
                value = next;
                ShiftPrefs.SetFloat(key, next);
                if (key == "audio.effects" && surface) surface.EffectsVolume = next;
            }
            float fraction = Mathf.InverseLerp(min, max, value);
            var track = new Rect(hit.x + 11, y + 13, hit.width - 22, 17);
            WaxInterface.Meter(track, fraction, Time.unscaledTime, ShiftPrefs.GetInt("look.steadyLight", 0) != 0);
            float center = track.x + fraction * track.width;
            Lozenge(new Rect(center - 10, y + 7, 20, 29), LedgerInk);
            Lozenge(new Rect(center - 8, y + 8, 16, 25), LedgerHoney);
            Lozenge(new Rect(center - 5, y + 10, 4, 11), LedgerCream);
            string valueText = min == 0 && max == 1 ? Mathf.RoundToInt(value * 100) + " %" :
                key == "look.fov" ? Mathf.RoundToInt(value) + "°" : value.ToString("0.##", WorkshopCulture);
            Write(598, y, 65, 42, valueText, ledgerValue);
            WaxInterface.Rule(new Rect(7, y + 46, 656, 1));
        }

        bool Toggle(float y, string label, string key, bool def)
        {
            bool on = ShiftPrefs.GetInt(key, def ? 1 : 0) != 0;
            Write(7, y, 425, 42, label, text);
            var hit = new Rect(530, y + 1, 137, 42);
            if (PadPointer.Button(hit))
            {
                on = !on;
                ShiftPrefs.SetInt(key, on ? 1 : 0);
                if (key == "look.blur" || key=="look.steadyLight") rig.ApplyMotionPreference();
                if (key.StartsWith("view.",System.StringComparison.Ordinal) && GoldEnabled) RestoreViewChoices();
            }
            Write(526, y, 57, 42, on ? "Ein" : "Aus", ledgerValue);
            var channel = new Rect(600, y + 9, 63, 25);
            Lozenge(channel, hit.Contains(PadPointer.Position) ? LedgerCream : LedgerBronze);
            Lozenge(new Rect(channel.x + 2, channel.y + 2, 59, 21), on ? LedgerHoney : LedgerInk);
            float gripX = channel.x + (on ? 39 : 3);
            Lozenge(new Rect(gripX, channel.y + 3, 20, 20), on ? LedgerInk : LedgerBronze);
            Lozenge(new Rect(gripX + 1, channel.y + 3, 18, 17), LedgerCream);
            WaxInterface.Rule(new Rect(7, y + (settingsTab==3?42:46), 656, 1));
            return on;
        }
    }
}
