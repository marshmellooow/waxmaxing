using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.Network;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift : MonoBehaviour
    {
        // Keep the stage selection in this assembly. Consumers of the scene
        // and its tools must not inline a milestone from a previous build.
        public static int Stage =>
#if WAX_M0
            0;
#elif WAX_M1
            1;
#elif WAX_M2
            2;
#elif WAX_M3
            3;
#elif WAX_M4
            4;
#elif WAX_M5
            5;
#else
            6;
#endif
        enum Page { Title, Lobby, Game, Shop, Pause, Settings, Connecting, Launch, Finished, Loading, Wardrobe, SkillTree, Quarries, Treasure, Forge, Radio, Casino, Intro, Developer, TutorialChoice, Orders, Trails, TrailPause, TrailResult, Colleague, Fleet, Studio, Handbook, FinalePreview, Garage, Driving, PurchasePlan, MotorMap, ResearchGuide }
        enum Act : byte { Cut, Deposit, Buy, Find, Boost, Donate, Ping, Recall, Suggest, PlacePad, CollectPad, PackPad, Ready, Learn, Spin, CastBlade, Casino, Wick, PocketPick, PocketUse, PirateFind, Fan, Die, Dispatch, DispatchPad, GuidePad, Beacon, Motor }
        static readonly string[] ToolNames = {"Handklinge","Handschaber","Breite Schaufel","Feuerzeug","Heißklinge","Flammenwerfer"};
        Page page=Page.Loading, back;
        Workshop site;
        WorkshopAudio sound;
        WorkerRig rig;
        WaxSurface surface;
        WaxField field;
        DigSite digSite;
        DigSiteView digView;
        int padSlot;
        Economy economy;
        Func<int,bool> foundInShift;
        CoopSession net;
        bool playing, owner, networked, toggled, smoke;
        int selected;
        int localSeat;
        long sequence;
        string profile, savePath, notice="", context="";
        float noticeUntil, nextPose, nextReport, saveAt, tickCarry;
        FileStream lease;
        readonly Dictionary<string,Visitor> peers = new Dictionary<string,Visitor>();
        readonly Dictionary<string,float> lastTool = new Dictionary<string,float>();
        sealed class Visitor
        {
            public Vector3 Feet=Workshop.Spawn;
            // The simulation always reads Feet. Only the rendered body travels between packets.
            public Vector3 DisplayVelocity;
            public float Duration;
            public float Seen, WalkCredit=1f, LiftCredit=1.2f, FallCredit=2f, GroundHeight=Workshop.Spawn.y, AirSince, CorrectAt, SignalAt;
            public float InvalidSince=-1, FallSpeed;
            public float JetLeft, LastGroundAt, CoastY;
            public WorkerLook Look=WorkerLook.Default;
            public float DressingAt;
            public float AimYaw, AimPitch, WalkFacingUntil;
            public int PoseNumber;
            public GameObject Model;
            public WorkerStride Stride;
            public Transform Hand, Tool;
            public MeshRenderer GaugePart;
            public int GaugeLevel=-1;
            public bool WithinCamera;
        }

        // Mute the test process before any scene or audio source starts. Source levels,
        // playback clocks, the user's mixer preferences and Windows audio stay untouched.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void QuietTestOutput()
        {
            bool test=Application.isBatchMode || Array.Exists(Environment.GetCommandLineArgs(),arg=>
                arg=="-waxSilent" || arg=="-waxSmoke" || arg=="-waxOffscreen" || arg=="-waxBenchmark" ||
                (arg.StartsWith("-wax",StringComparison.Ordinal) && arg.EndsWith("Check",StringComparison.Ordinal)));
            if(!test) return;
            AudioListener.volume=0f;
            AudioSettings.OnAudioConfigurationChanged+=_=>AudioListener.volume=0f;
            Debug.Log("WAX_TEST_AUDIO listener="+AudioListener.volume);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-waxNetCheck")>=0) return;
            if (!FindFirstObjectByType<Shift>()) new GameObject("WaxMaxing · Schicht").AddComponent<Shift>();
        }
        System.Collections.IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();
            foundInShift=id=>economy.Found(id);
            bool relayCheck=Application.isBatchMode && Array.IndexOf(args,"-waxRelayCheck")>=0;
            smoke=relayCheck || Array.IndexOf(args,"-waxSmoke")>=0;
            visualCheck=Array.IndexOf(args,"-waxVisualCheck")>=0;
            shiftCheck=Array.IndexOf(args,"-waxShiftCheck")>=0;
            scaleCheck=Array.IndexOf(args,"-waxScaleCheck")>=0;
            campaignCheck=Array.IndexOf(args,"-waxCampaignCheck")>=0;
            profile=Application.persistentDataPath;
            int seatArg=Array.IndexOf(args,"-waxLocalSeat");
            if(seatArg>=0 && seatArg+1<args.Length && int.TryParse(args[seatArg+1],out var seat) && seat>=1 && seat<=4)
            {
                localSeat=seat;
                profile=Path.Combine(profile,"LokalerKoop","Platz"+seat);
            }
            if(smoke) profile=Path.Combine(Application.temporaryCachePath,"Starttest",Guid.NewGuid().ToString("N"));
            if(visualCheck)
            {
                profile=Path.Combine(Application.temporaryCachePath,"Bildtest",Guid.NewGuid().ToString("N"));
                PrepareRehearsal(args,profile);
            }
            if(shiftCheck) profile=Path.Combine(Application.temporaryCachePath,"Schichttest",Guid.NewGuid().ToString("N"));
            if(scaleCheck) profile=Path.Combine(Application.temporaryCachePath,"Großflächentest",Guid.NewGuid().ToString("N"));
            if(campaignCheck) profile=Path.Combine(Application.temporaryCachePath,"Kampagnentest",Guid.NewGuid().ToString("N"));
            ConfigureBenchmark(args,ref profile);
            ConfigureCrew(args,ref profile);
            bool automated=visualCheck || campaignCheck || smoke || shiftCheck || scaleCheck || benchmarking || crewCheck;
            ShiftPrefs.Begin(automated);
            WorkerRig.FilmFallback=KeyCode.None;
            PrepareWheelKey();
            PrepareFilmKey();
            ReadCinemaChoice();
            showFps=ShiftPrefs.GetInt(ShowFpsKey,0)!=0;
            savePath=Path.Combine(profile,Stage>=4?"Werkstatt.wax":"Schicht-M"+Stage+".wax");
            if(Stage>=6) RestoreQuarrySelection();
            Application.targetFrameRate=60;
            QualitySettings.SetQualityLevel(Mathf.Clamp(ShiftPrefs.GetInt("graphics.quality",1),0,2),true);
            if(!Application.isBatchMode) QualitySettings.maxQueuedFrames=2;
            if(!Application.isBatchMode && !visualCheck && !benchmarking && localSeat==0) RestoreDisplay(args);
            Application.runInBackground=true;
            // Only publish the session once the selected profile and all scene objects are ready.
            var session=gameObject.AddComponent<CoopSession>();
            var preparing=session.PrepareProfile(profile);
            if(Stage>=6 && !Application.isBatchMode && localSeat==0 &&
                (!TemporaryRadio || (visualCheck && Array.IndexOf(args,"-waxOpeningCheck")>=0)))
                BeginOpening();
            LoadStep("Die Werkstatt öffnet","Werkhalle aufbauen",0,4);
            yield return null;
            while(opening!=null && !opening.CanLoad) yield return null;
            site=gameObject.AddComponent<Workshop>();
            // The title and locker room have their own artwork. Prepare the playable field only once, on entry.
            if(Stage<6 || visualCheck) field=NewField(1);
            site.Construct(field==null?100:field.Width*WaxField.Cell,field==null?60:field.Depth*WaxField.Cell,
                field==null?16:field.ZeroRow*WaxField.Cell,Stage>=6);
            LoadStep("Die Werkstatt öffnet","Wachsfläche gießen",1,4);
            yield return null;
            surface=new GameObject("Wachsbett").AddComponent<WaxSurface>();
            surface.gameObject.layer=9;
            if(field!=null) surface.Bind(field);
            sound=gameObject.AddComponent<WorkshopAudio>();
            sound.Init(site);
            if(Stage>=6) InitRadio();
            site.WaxLanded+=() => sound.Cue("deposit");
            LoadStep("Die Werkstatt öffnet","Arbeitskleidung anlegen",2,4);
            yield return null;
            rig=new GameObject("Fachkraft").AddComponent<WorkerRig>();
            rig.Initialize(site);
            rig.Gamepad=gamepad;
            rig.WorkContact+=CutFromHand;
            rig.FanContact+=FanFromHand;
            rig.Footfall+=sound.Step;
            rig.ToolDrawn+=sound.DrawTool;
            InitAppearance(); ReadCinemaChoice();
            rig.RecoveredToDeck+=() => { StopCinema(); footOrbit=default; toggled=false; if(playing) Send(Act.Recall); };
            rig.Overview(true);
            LoadStep("Die Werkstatt öffnet","Spielerprofil öffnen",3,4);
            yield return null;
            bool retried=false;
            for(;;)
            {
                while(!preparing.IsCompleted) yield return null;
                try
                {
                    session.ConfigurePrepared(Capture,Restore,ApplyChange,HandleCommand);
                    break;
                }
                catch(Exception error)
                {
                    FinishOpening();
                    Debug.LogError("WAX_PROFILE_FAIL "+error.GetType().Name);
                    if(Application.isBatchMode || automated) { Application.Quit(1); yield break; }
                    Cursor.visible=true;
                    profileFailed=true;
                    LoadStep("Profil nicht verfügbar",error is InvalidDataException ?
                        "Das Koop-Profil ist beschädigt." : "Bitte prüfe den Zugriff auf das Profil.",3,4);
                }
                while(profileFailed)
                {
                    yield return null;
                    if(!Application.isFocused) continue;
                    gamepad.Poll(true,Input.anyKeyDown);
                    if(CancelKey) { Application.Quit(1); yield break; }
                    if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                        gamepad.Press(WorkshopPad.Key.A)) profileFailed=false;
                }
                LoadStep("Die Werkstatt öffnet","Spielerprofil öffnen",3,4);
                retried=true;
                preparing=session.PrepareProfile(profile);
            }
            if(retried) ReadRecoveredProfile();
            net=session;
            net.PlayerJoined+=Joined; net.PlayerLeft+=Left;
            net.StatusChanged+=message=>{
                if(page==Page.Connecting && connectionStarting && net.IsBusy) loadingDetail=message;
                Say(message);
            };
            net.PresenceReceived+=ReceivePose;
            LoadStep("Die Werkstatt öffnet","Werkstatt bereit",4,4);
            yield return null;
            SetPage(Page.Title);
            if(opening!=null)
            {
                while(!opening.Done) yield return null;
                // Consume the entire skip frame, including its later IMGUI mouse event.
                yield return null;
                FinishOpening();
            }
            if((crewCheck || benchmarking) && !Application.isBatchMode && Array.IndexOf(args,"-waxOffscreen")>=0)
                SetProofTarget(Screen.width,Screen.height);
            if(crewCheck) StartCoroutine(RunCrewCheck());
            else if(benchmarking) StartCoroutine(RunBenchmark());
            else if(campaignCheck) StartCoroutine(RunCampaignCheck());
            else if(scaleCheck) StartCoroutine(RunScaleCheck());
            else if(visualCheck) StartCoroutine(RunVisualCheck(args));
            else if(shiftCheck) StartCoroutine(RunShiftCheck());
            else if(relayCheck) StartCoroutine(RelayCheck());
            else if (smoke) StartCoroutine(SmokeCheck());
            else if(localSeat>0) Connect(localSeat==1,false);
        }

        // The entire folder may have been unavailable during the initial scan.
        void ReadRecoveredProfile()
        {
            if(Stage>=6) RestoreQuarrySelection();
            InitAppearance();
        }

        System.Collections.IEnumerator SmokeCheck()
        {
            StartOwner();
            for(int i=0;i<8;i++) yield return null;
            if(!playing || rig.Eye==null || field==null || !economy.IsOnline(net.LocalPlayerId))
            { Application.Quit(2); yield break; }
            if (Stage>0)
            {
                rig.Eye.transform.LookAt(new Vector3(3f,0,.65f));
                Equip(0);
                var command=CommandBytes(Act.Cut,0,++sequence);
                HandleCommand(net.LocalPlayerId,command);
                HandleCommand(net.LocalPlayerId,command);
                if(economy.Get(net.LocalPlayerId).Inventory!=100 || field.Revision!=1)
                { Application.Quit(3); yield break; }
                var snapshot=Capture();
                var check=ReadSnapshot(snapshot,out var ledger);
                if(check.Revision!=field.Revision || ledger.Get(net.LocalPlayerId).Inventory!=100)
                { Application.Quit(5); yield break; }
                if(Stage>=3 && (!Save() || GameSave.Load(savePath).Game.Get(net.LocalPlayerId).Inventory!=100))
                { Application.Quit(4); yield break; }
            }
            Debug.Log("WAX_READY_M"+Stage);
            Application.Quit(0);
        }

        static WaxField NewField(int seed)
        {
            if(Stage>=6 && WaxField.IsDuneSeed(seed)) return new WaxField(WaxField.DuneWidth,WaxField.DuneHeight,WaxField.DuneDepth,seed);
            return Stage>=4?new WaxField(400,48,200,seed):new WaxField(seed:seed);
        }
        static int NewWorldSeed()
        {
            int seed=UnityEngine.Random.Range(1,int.MaxValue);
            return Stage>=6?WaxField.ExpeditionSeed(seed):seed;
        }
        void Say(string message) { notice=message; noticeUntil=Time.unscaledTime+4f; }
        void SetPage(Page dest)
        {
            if(dest!=Page.Shop) donation=0;
            if(dest!=Page.Game) CancelToolWheel();
            if(dest!=Page.Game) StopCinema();
            if((page==Page.Driving || atWheel) && dest!=Page.Driving && dest!=Page.MotorMap) LeaveMotor();
            if(page==Page.Garage && dest!=page) waitingForWheel=-1;
            if(photo!=null && page!=dest) ClosePhoto();
            if(page==Page.Quarries && page!=dest) ClearFolio();
            if(dest!=Page.Orders && dest!=Page.MotorMap) { plotting=false;LeaveMap(); }
            if(dest!=Page.Game && rig) { ReturnToEye(); footOrbit=default; ShoulderVisibility(false); }
            if(page==Page.Intro && dest!=page && rig)
            {
                rig.Eye.fieldOfView=Mathf.Clamp(ShiftPrefs.GetFloat("look.fov",70),50,105);
                rig.Overview(dest==Page.Launch || dest==Page.Title);
            }
            if(page==Page.Forge && dest!=page) LeaveForge();
            if(page==Page.Casino && dest!=page) LeaveCasino();
            if(page==Page.Colleague && dest!=page) EndTalk();
            if(page==Page.Fleet && dest!=page) LeaveFleet();
            if(page==Page.Studio && dest!=page) LeaveStudio();
            if(page==Page.Handbook && dest!=page) CloseStrip();
            if(page==Page.Game && dest!=page && rig) rig.CancelWork();
            if(dest==Page.Finished && page!=dest) finishedAt=Time.unscaledTime;
            if(page==Page.Wardrobe && dest!=page) LeaveWardrobePage();
            if(dest!=Page.SkillTree && dest!=Page.ResearchGuide) skillPreview=null;
            if(dest!=Page.Pause) pauseExtras=false;
            page=dest; toggled=false;
            bool captured=dest==Page.Game || dest==Page.Driving;
            Cursor.lockState=captured ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible=opening==null && !captured && !gamepad.Active;
            if(dest!=Page.Game) gamepad.StopFeedback();
        }
        void StartOwner()
        {
            try { ClaimWorkshop(); ApplyOwnerWorld(ReadOwnerWorld(savePath,net.LocalPlayerId,NewWorldSeed())); Enter(); }
            catch(Exception e) { ReleaseWorkshop(); Say("Schicht konnte nicht geöffnet werden. "+e.Message); }
        }
        async void Connect(bool host,bool relay)
        {
            if(page==Page.Connecting || page==Page.Loading) return;
            if(relay && !host && CoopSession.NormalizeCode(address).Length==0)
            { Say("Bitte gib den vollständigen Einladungscode des Hosts ein."); return; }
            int attempt=++loadGeneration;
            connectionStarting=true;
            connectDeadline=Time.realtimeSinceStartupAsDouble+55;
            SetPage(Page.Connecting); networked=true;
            LoadStep("Gemeinsame Schicht",host?"Werkstatt öffnen":"Host suchen",0,3);
            try
            {
                await System.Threading.Tasks.Task.Yield();
                if(attempt!=loadGeneration) return;
                if(host) { if(!await ReadWorkshopAsync(attempt,"Gemeinsame Schicht")) return; }
                else owner=false;
                LoadStep("Gemeinsame Schicht",relay?"Einladung verbinden":"LAN-Verbindung herstellen",host?3:1,host?4:3);
                bool ok;
                if(relay) ok=host ? await net.HostRelayAsync() : await net.JoinRelayAsync(address.Trim());
                else ok=host ? net.HostDirect(lanPort,localSeat>0 || crewCheck) : net.JoinDirect(address.Trim(),lanPort);
                if(attempt!=loadGeneration || !networked) return;
                if(!ok) { EndSession(); SetPage(Page.Lobby); return; }
                if(host)
                {
                    Enter();
                    if(relay && page==Page.Game) SetPage(Page.Pause);
                }
                else LoadStep("Gemeinsame Schicht","Weltstand vom Host empfangen",2,3);
            }
            catch(Exception e) { if(attempt==loadGeneration) { EndSession(); SetPage(Page.Lobby); Say(e.Message); } }
            finally { if(attempt==loadGeneration) connectionStarting=false; }
        }
        void SetWorld(WaxField next,Economy balances)
        {
            if(next.LayoutSeed!=balances.ExpeditionSeed) throw new InvalidDataException("Der Startplatz gehört zu einem anderen Revier.");
            cargoKnown=false; minted=0; mintedAt=boostedAt=-10;
            if(field!=null) field.DeltaCommitted-=WorldChanged;
            site.SetBasinDimensions(next.Width*WaxField.Cell,next.Depth*WaxField.Cell,next.ZeroRow*WaxField.Cell);
            field=next; field.DeltaCommitted+=WorldChanged; surface.Bind(field); economy=balances;
            if(Stage>=4)
            {
                economy.AdvanceBuild(Stage);
                digSite=new DigSite(field,Stage);
                if(!digView) digView=new GameObject("Fundstellen").AddComponent<DigSiteView>();
                digView.Bind(site,digSite);
                digView.gameObject.SetActive(true);
                finalSurvey=null;
                padSlot=padMillis=0;
                Array.Clear(padSample,0,padSample.Length);
                ResetPresses();
            }
            if(Stage>=6) { BindCasino(); BindWicks(); BindFinds(); BindGold(); }
            reportedBalance=null;
        }
        void Enter()
        {
            if(playing) return;
            playing=true; sequence=economy.Get(net.LocalPlayerId).LastAction;
            joinedBeforeLaunch=!economy.Completed;
            completionLine=null;
            rig.Overview(false); rig.ResetToDeck(); Equip(Stage==1||Stage==2?1:economy.Get(net.LocalPlayerId).ToolTier);
            ResetToolBelt();
            savedAt=-1; saveError=false;
            saveAt=Time.unscaledTime+30; SetPage(Page.Game);
            OpenJournal();
            BeginInduction();
        }
        void EndSession()
        {
            if(playing && owner && !Save()) return;
            ResetForge();
            if(Stage>=6) { ResetWicks(); ResetFinds(); EndGold(); }
            ClearTrial();
            loadGeneration++; connectionStarting=false;
            if(playing) Record("Ende");
            CloseJournal();
            if(localDouble) Destroy(localDouble.gameObject);
            localDouble=null;
            finalePresented=false;
            joinedBeforeLaunch=false;
            currentRun=null;
            completionLine=null;
            if(developerTest && radio && radio.LastStation==3 && !rememberedTape) radio.Tune(0);
            developerTest=false;
            playing=false; networked=false; owner=false;
            net.Close(); lease?.Dispose(); lease=null;
            foreach(var peer in peers.Values) if(peer.Model) Destroy(peer.Model);
            peers.Clear(); lastTool.Clear(); economy=null;
            ResetReady();
            if(digView) digView.gameObject.SetActive(false);
            rig.Overview(true); site.StopFurnace(); sound.SetFurnace(false); site.FindBox.SetActive(false); SetPage(Page.Title);
        }
        void OnApplicationQuit() { gamepad.Clear(); loadGeneration++; if(playing&&owner) Save(); if(playing) Record("Ende"); CloseJournal(); lease?.Dispose(); lease=null; }
        void Joined(string id)
        {
            nextLookPresence=0;
            if(owner && economy!=null) economy.Join(id);
            if(id!=net.LocalPlayerId && !peers.ContainsKey(id)) peers[id]=new Visitor { Seen=Time.unscaledTime };
        }
        void Left(string id)
        {
            if(owner && economy!=null) economy.Leave(id);
            if(peers.TryGetValue(id,out var p) && p.Model) Destroy(p.Model);
            if(teamTarget==id) ClearDestination();
            peers.Remove(id); lastTool.Remove(id); previousCut.Remove(id);
            ClearMark(MarkFor(id));
            ForgetReady(id);
        }
        void Equip(int tool)
        {
            if(selected!=tool) { toggled=false; previousTool=selected; }
            selected=tool; rig.Equip(tool);
        }
        bool Near(Vector3 feet,Vector3 station) { return (feet+Vector3.up*.9f-station).sqrMagnitude<5.4f; }
        bool FindVisible()
        {
            if(economy==null || economy.Found(1)) return false;
            var p=Workshop.FindPosition;
            int x=Mathf.FloorToInt(p.x/WaxField.Cell), z=Mathf.FloorToInt(p.z/WaxField.Cell);
            return field.GetDensity(x,field.ZeroRow-1,z)==0 && field.GetDensity(x,field.ZeroRow-2,z)<65;
        }
        void LateUpdate()
        {
            if(survey!=null) FinishSurvey();
            if(rig) rig.CoverScene(Stage>=6 && !playing && shiftPainting && !galleryCloseup &&
                page!=Page.Game && page!=Page.Launch && page!=Page.Intro);
            if(Filming) ShowCinema();
            else if(shoulderView || shoulderShown) ShowShoulder();
            if(trial) ClearTrialView();
            if(guide && showBee && page==Page.Game && !galleryCloseup) guide.ClearSight(rig.Eye.transform);
            if(crewCameraTarget.HasValue) rig.Eye.transform.LookAt(crewCameraTarget.Value);
            AnimateFitting();
            if(Stage>=6) ForgeLateUpdate();
            if(page==Page.Casino) PoseCasinoCamera();
            if(page==Page.Driving) AimMotorCamera();
            if(page==Page.Intro && !visualCheck) PoseInductionFilm();
            if(podium) FramePodium();
            if(Reviewing) FrameRun();
            if(friends!=null) YardFrame();
            if(page==Page.Fleet) FrameFleet();
            if(page==Page.Studio) FrameStudio();
            if(Stage>=6) SkateFrame();
            KeepCameraClear();
            if(motorYard!=null && rig && rig.Eye) motorYard.ClearSight(rig.Eye.transform,watchSlot);
            if(radio)
            {
                SpotifyTick();
                radio.InFinale=page==Page.Launch;
                radio.Pirate=TapeKnown;
                radio.Course(Racing && sprint.Active,networked || page==Page.Game,Racing?(float)sprint.Elapsed:0);
            }
            if(sound && rig) sound.Listen(rig.transform.position,playing && page==Page.Game,rig.Thrusting,
                Time.unscaledTime-streakAt<.5f?Mathf.Clamp01(streakCount/20f):0,
                showBee && guide && guide.Body && guide.Body.gameObject.activeSelf?guide.Body:null,currentPilot);
            if(sound && rig) sound.Skid(playing && page==Page.Game?rig.SkateSpeed:0,rig.SlideBrake);
            if(sound && rig && Stage>=6) HearRoller();
            if(photo!=null) PrintPhoto();
            AtlasFrame();
            TickMilestones(Time.unscaledDeltaTime);
            if(proofTarget && !reelRolling) DrawProof();
        }
        void Update()
        {
            if(opening!=null) { TickOpening(); return; }
            RestoreMotorEye();
            ReturnToEye();
            ReturnFromTalk();
            if(showFps) SampleFps(Time.unscaledDeltaTime);
            if(!rig || !net) return;
            if(visualCheck || shiftCheck || scaleCheck || campaignCheck) return;
            if(!smoke && !benchmarking && !crewCheck && !Application.isBatchMode)
            {
                PaceWindow(Application.isFocused);
                if(Stage>=6) ReadGamepad();
                HonourMessage();
            }
            if(page==Page.Loading) return;
            if(trial) { TrialInput(); return; }
            if(networked && page==Page.Connecting && connectionStarting && Time.realtimeSinceStartupAsDouble>connectDeadline)
            { EndSession(); SetPage(Page.Lobby); Say("Keine Antwort. Prüfe dein Netz und versuche es erneut."); return; }
            if(networked && page==Page.Connecting && !connectionStarting && !net.IsBusy)
            { EndSession(); SetPage(Page.Lobby); return; }
            if(networked && !owner && !playing && net.IsConnected && economy!=null) Enter();
            if(!playing)
            {
                if(CancelKey && rebind==null)
                {
                    if(page==Page.Radio) CloseRadio();
                    else if(page==Page.Wardrobe) CloseWardrobe();
                    else if(page==Page.SkillTree) CloseSkillTree();
                    else if(page==Page.ResearchGuide) SetPage(researchReturn);
                    else if(page==Page.Settings) SetPage(back);
                    else if(page==Page.Quarries && removal!=null) removal=null;
                    else if(page==Page.Lobby || page==Page.Quarries || page==Page.Trails) SetPage(Page.Title);
                    else if(page==Page.Connecting) { EndSession(); SetPage(Page.Lobby); }
                }
                return;
            }
            if(networked && !net.IsConnected && !net.IsHost) { EndSession(); Say("Verbindung beendet."); return; }
            if(rehearsalView)
            {
                if(CancelKey || Input.GetKeyDown(KeyCode.F8)) CloseFinalePreview();
                else if(page==Page.Launch) RunLaunchCamera();
                else if(Tapped("Ready")) PlayFinalePreview();
                return;
            }
            if(page==Page.Launch || page==Page.Finished)
            {
                if(page==Page.Launch) RunLaunchCamera();
                else if(photo!=null && CancelKey) ClosePhoto();
                return;
            }
            foreach(var visitor in peers.Values)
                if(visitor.Model) AdvanceVisitorFacing(visitor,Time.unscaledDeltaTime);
            bool active=page==Page.Game;
            bool woke=ReadCinemaInput();
            bool usingWheel=active && !woke && !watching && GoldEnabled && !benchmarking && !crewCheck && ReadToolWheel();
            bool beganInWorld=active && !woke && !watching && !usingWheel;
            bool motorControls=page==Page.Driving || page==Page.Garage || vehicleMap;
            if(woke || watching || usingWheel) { /* Only the current interaction receives this input. */ }
            else if(vehicleMap) VehicleMapInput();
            else if(page==Page.Driving) MotorInput();
            else if(page==Page.Garage) GarageInput();
            else if(photo!=null)
            {
                if(CancelKey) ClosePhoto();
            }
            else if(page==Page.TutorialChoice)
            {
                if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { ChooseTutorial(true); return; }
            }
            else if(page==Page.Intro)
            {
                if(Time.unscaledTime-filmStarted>=FilmLength || Input.GetKeyDown(KeyCode.Space) || CancelKey)
                { EndInductionFilm(); return; }
            }
            else if(CancelKey && rebind==null)
            {
                if(page==Page.Radio) CloseRadio();
                else if(page==Page.Wardrobe) CloseWardrobe();
                else if(page==Page.SkillTree) CloseSkillTree();
                else if(page==Page.ResearchGuide) SetPage(researchReturn);
                else if(page==Page.Developer) SetPage(developerReturn);
                else if(page==Page.PurchasePlan) ClosePurchasePlan();
                else if(page==Page.Fleet) BackFromFleet();
                else if(page==Page.Studio) BackFromStudio();
                else if(page==Page.Forge && tryingBlade) EndSample();
                else if(page==Page.Handbook) ToggleHandbook();
                else if(page==Page.Orders) ToggleOrders();
                else if(page==Page.Pause && pauseExtras) pauseExtras=false;
                else SetPage(active?Page.Pause:page==Page.Settings?back:Page.Game);
            }
            else if(page==Page.Handbook && Input.GetKeyDown(KeyCode.Space) && WorkerRig.Bind("PocketInfo")!=KeyCode.Space)
                TogglePlayback();
            else if(!trial && GoldEnabled && rebind==null && (page==Page.Game || page==Page.Pause || page==Page.Handbook) &&
                !crewCheck && !benchmarking && Tapped("PocketInfo")) TogglePocketFilm();
            else if(page==Page.Handbook && StepFilmKey()) { /* A step changes only playback. */ }
            else if(Input.GetKeyDown(KeyCode.F1) && !trial && GoldEnabled && rebind==null &&
                    (page==Page.Game || page==Page.Pause || page==Page.Handbook) &&
                    !Array.Exists(Actions,name=>WorkerRig.Bind(name)==KeyCode.F1)) ToggleHandbook();
            else if(Input.GetKeyDown(KeyCode.F8) && CanUseDeveloper)
            {
                if(page==Page.Game || page==Page.Pause) OpenDeveloper();
                else if(page==Page.Developer) SetPage(developerReturn);
            }
            else if(GoldEnabled && !crewCheck && !benchmarking && (active || page==Page.Pause) && Tapped("Garage")) OpenGarage();
            else if(GoldEnabled && !crewCheck && !benchmarking && Tapped("Orders")) ToggleOrdersKey(false);
            else if(GoldEnabled && !crewCheck && !benchmarking && Tapped("Chart")) ToggleOrdersKey(true);
            else if(Stage>=3 && !crewCheck && !benchmarking && Tapped("Skills"))
            {
                if(page==Page.Game || page==Page.Shop) OpenSkillTree(page);
                else if(page==Page.SkillTree) CloseSkillTree();
                else if(page==Page.ResearchGuide) SetPage(researchReturn);
            }
            active=page==Page.Game;
            if(active) { UpdateTutorialRoute(); AdvanceLesson(); }
            bool simulate=active || networked || page==Page.Driving || page==Page.Garage;
            if (owner && simulate)
            {
                tickCarry+=Time.unscaledDeltaTime*1000f;
                int ms=(int)tickCarry; tickCarry-=ms;
                TickWorkshop(ms);
                if(networked && Time.unscaledTime>=nextReport)
                { nextReport=Time.unscaledTime+(MotorActive?.14f:.35f); SendState(); }
            }
            if(owner) StepAutosave();
            site.FurnaceActivity(simulate && economy.Queued>0,Mathf.Clamp01((float)economy.Queued/economy.BufferCapacity),
                economy.Has(economy.HostId,UpgradeId.FurnaceBuffer1),economy.FurnaceYieldPercent>100,economy.BoostRemainingMs>0);
            sound.SetFurnace(simulate && economy.Queued>0);
            site.FindBox.SetActive(Stage==3 && FindVisible());
            active=page==Page.Game;
            var account=economy.Get(net.LocalPlayerId);
            bool inControl=active && !benchmarking && !crewCheck && !watching;
            var movement=rig.ReadMovement(inControl && simulate);
            if(woke) {movement.Look=Vector2.zero;movement.Jump=movement.Burn=false;}
            if(usingWheel) movement.Look=Vector2.zero;
            bool aim=inControl && !woke && !usingWheel && !waitForWorkRelease && (Input.GetKey(WorkerRig.Bind("Work")) || gamepad.Using(WorkshopPad.Key.RT) ||
                Tapped("Fan") || Tapped("Ping") || Tapped("PlacePad") || Tapped("Use"));
            if(!watching) CaptureOrbit(ref movement,aim,Time.deltaTime);
            rig.Navigate(movement,account.TravelSpeed,simulate,account.JumpHeight,account.JetSeconds,
                Stage>=6 && economy.FindEffect(account.Id)==PocketWax.Glide);
            if(Stage>=4) RefreshDig();
            if(Stage>=6) { WickFrame(); FindFrame(); GoldFrame(); }
            if(GoldEnabled && !trial) MotorFrame(simulate);
            CountTime(Time.unscaledDeltaTime);
            if(rig.transform.position.y < -field.ZeroRow*WaxField.Cell-3 || rig.transform.position.x < -4 || rig.transform.position.x>field.Width*WaxField.Cell+4 || rig.transform.position.z < -8.4f || rig.transform.position.z>field.Depth*WaxField.Cell+2.4f)
                Recall();
            if(networked && Time.unscaledTime>=nextPose) SendMovement();
            // A button that closes a menu must never also use a pastille, place a pad or start a cut.
            if(!beganInWorld || !active || motorControls || benchmarking || crewCheck) return;
            if(GoldEnabled && Tapped("View")) ToggleShoulder();
            if(Stage>=6 && Tapped("Forge") && UseForge()) return;
            if(Stage>=6 && Tapped("Pocket")) Send(Act.PocketUse);
            if(GoldEnabled && Tapped("Dispatch")) TryDispatch(account);
            int allowed=Stage<=2?2:economy.Get(net.LocalPlayerId).ToolTier;
            for(int i=0;i<=allowed;i++) if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) Equip(i);
            float wheel=Input.mouseScrollDelta.y;
            if(gamepad.Wheel!=0) wheel=gamepad.Wheel;
            if(wheel!=0) Equip((selected+(wheel>0?1:allowed))%(allowed+1));
            Interact(Tapped("Use"));
            if(Tapped("Ping")) Send(Act.Ping);
            ReadWorkKeys();
        }
        void Interact(bool use)
        {
            context=""; greeting=false;looseWax=PocketWax.Empty; wickPrompt=wickRing=-1;
            var feet=rig.transform.position;
            if(Near(feet,Workshop.Furnace))
            {
                if(use && !FillingFirstBag) Send(Act.Deposit);
            }
            else if(Stage>=3 && Near(feet,Workshop.Terminal))
            { context="Werkbank öffnen"; if(use) SetPage(Page.Shop); }
            else if(Stage>=6 && RadioInReach(feet))
            { context="Werksradio bedienen"; if(use) OpenRadio(); }
            else if(GoldEnabled && !trial && MotorUse(feet,use)) { if(use) return; }
            else if(friends!=null && Greet(feet,use)) return;
            else if(Stage==3 && FindVisible() && Near(feet,Workshop.FindPosition))
            { context="Fundkiste öffnen"; if(use) Send(Act.Find); }
            else if(Stage>=4 && (Stage<6 || !(CasinoUse(feet,use) || WickUse(feet,use) || FindUse(feet,use))))
                DigUse(feet,use);
            if(Stage>=5 && finalSurvey!=null && finalSurvey.Ready && !economy.Completed && Tapped("Ready"))
                Send(Act.Ready,LocalReady?0:1);
            if(Stage>=4 && economy.PadLimit>0)
            {
                if(Tapped("NextPad")) { padSlot=(padSlot+1)%economy.PadLimit;padPickedAt=Time.unscaledTime; }
                if(Tapped("PlacePad") && !use)
                {
                    padPickedAt=Time.unscaledTime;
                    if(GoldEnabled) PressKey(feet);
                    else Send(Act.PlacePad,padSlot);
                }
            }
            if(Stage>=3 && Tapped("Boost")) Send(Act.Boost);
        }
        void ReadWorkKeys(bool begin=false)
        {
            if(waitForWorkRelease) return;
            var workKey=WorkerRig.Bind("Work");
            bool held=Input.GetKey(workKey) || gamepad.Using(WorkshopPad.Key.RT);
            bool press=Input.GetKeyDown(workKey) || gamepad.Action("Work") || (begin && held);
            if(press) toggled=!toggled;
            bool toggleMode=ShiftPrefs.GetInt("work.toggle",0)==1;
            bool work=toggleMode?toggled:held;
            if(GoldEnabled && page==Page.Game && Tapped("Fan")) TryFan();
            if(Stage>0 && page==Page.Game) rig.WorkInput(press && (!toggleMode || work),work);
        }
        void CutFromHand(int tool)
        {
            if(playing && page==Page.Game && tool==selected) Send(Act.Cut,tool);
        }
        void Recall() { StopCinema(); toggled=false; footOrbit=default; rig.ResetToDeck(); Send(Act.Recall); }
        void TickWorkshop(int ms)
        {
            if(owner && !developerTest && !trial && !rehearsalView && !economy.Completed) currentRun?.Advance(ms);
            field.AdvanceHeat(ms*.001f);
            if(Stage>=4) TickPads(ms);
            if(!trial && economy.MotorPool) motorWorks.StepFleet(economy,field,Math.Min(500,ms));
            if(Stage>=6) { TickWicks(ms); TickFinds(ms); }
            var localAccount=economy.Get(net.LocalPlayerId);
            long coinsBefore=localAccount.Money/Economy.Coin;
            economy.Tick(ms);
            CoinReceipt(localAccount.Money/Economy.Coin-coinsBefore);
        }
        void RefreshDig()
        {
            var feet=rig.transform.position;
            if(page==Page.Driving && motorView!=null) surface.SetFocus(motorView.position,motorView.position+motorView.forward*2);
            else surface.SetFocus(feet,rig.Eye.transform.position+rig.Eye.transform.forward*2);
            bool finaleEnabled=Stage>=5 && economy.FinaleUnlocked;
            if(Stage>=5) finalSurvey=digSite.Survey(finaleEnabled);
            digView.Refresh(foundInShift,finaleEnabled,economy.Completed);
            for(int i=0;i<economy.Pads.Length;i++)
            {
                var pad=economy.Pads[i];
                if(GoldEnabled) UpdatePress(i,pad);
                digView.SetPad(i,pad.Placed,PadFoot(pad),-PadDirection(pad.Face),economy.PadLimit,(float)pad.Stored/economy.PadCapacity,Heading(pad));
            }
        }
        void DigUse(Vector3 feet,bool use)
        {
            int chosen=GoldEnabled?NearbyPress(feet):-1;
            for(int i=0;i<economy.PadLimit;i++)
            {
                var pad=economy.Pads[i];
                if(!pad.Placed || (GoldEnabled?i!=chosen:!Near(feet,PadWorld(pad)))) continue;
                int space=economy.Free(net.LocalPlayerId);
                context=pad.Stored==0?"Pad einpacken":"Pad leeren · "+Wu(pad.Stored)+" WU";
                if(GoldEnabled && i==padSlot && space>=pad.Stored && pad.Stored>0)
                    context+="   /   "+ActionHint("PlacePad")+" samt Ladung mitnehmen";
                if(use)
                {
                    if(pad.Stored>0 && space==0) Say("Die Tasche ist voll. Erst Wachs am Ofen abgeben.");
                    else Send(pad.Stored==0?Act.PackPad:Act.CollectPad,i);
                }
                return;
            }
            foreach(var find in digSite.Finds)
            {
                var p=digSite.TreasureRest(find);
                if(economy.Found(find.Id)||!Near(feet,new Vector3(p.X,p.Y,p.Z))||!digSite.FindExposed(find.Id)) continue;
                if(find.Kind==FindKind.Treasure)
                {
                    if(!Reachable(rig.Eye.transform.position,new Vector3(p.X,p.Y,p.Z))) continue;
                    context=find.Label+" untersuchen"; if(use) OpenTreasure(find);
                }
                else
                {
                    int pilot=GoldEnabled?Pilots.Index(find.Id):0;
                    context=pilot>0?Pilots.Names[pilot]+" befreien":find.Label+" öffnen";
                    if(use) Send(Act.Find,find.Id);
                }
                return;
            }
            if(field.Dunes) ReadSurveyStake(feet,use);
        }
    }
}
