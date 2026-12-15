using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WaxMaxing.Play
{
    public sealed class WorkerRig : MonoBehaviour
    {
        const float EyeHeight = 1.52f;
        internal const float Gravity=19.6f, JetSpeed=5.3f, FallLimit=32f;
        Vector3 networkOffset;
        static readonly Vector3 Grip = new Vector3(.235f, -.20f, .39f);
        readonly GameObject[] models = new GameObject[6];
        CharacterController body;
        Workshop worksite;
        Transform hand;
        GameObject shaftGrip;
        Transform pilotFlame,heatLip,hotAir;
        Material pilotFinish;
        Renderer airRenderer;
        MaterialPropertyBlock airFlow;
        MeshRenderer[] gauges;
        int displayedBars=-1;
        Transform ladleHand, ladleBowl;
        WorkerLook workwear;
        float tippedAt;
        float pitch = 38f, vertical, step, strokeTime=1, holster;
        float walkingBlend, sidestep, flight, landing;
        float fanTime=1, impact, fanShock, jumpGrace, jumpPending, footTravel;
        Vector2 wristDrag;
        bool fanDue;
        const float WorkTick=.125f;
        float nextWorkTick;
        bool queuedPress,firstContact,sustaining;
        int selected = -1, shown = -1;
        bool overhead, handsPaused;
        float tankCapacity;
        public float JetFuel { get; private set; }
        public float CatchUpdraft(WaxMaxing.Domain.PlayerAccount worker)
        {
            float before=JetFuel;
            JetFuel=Mathf.Min(tankCapacity,worker.Refuel(before));
            return JetFuel-before;
        }
        public bool Thrusting { get; private set; }
        internal WorkshopPad Gamepad;
        internal bool Switching => shown!=selected || holster>0;
        internal int ShownTool => Mathf.Max(0,shown);
        internal Transform EquippedGrip(int tool)=>shown==tool && !Switching?models[shown].transform:null;
        internal bool Pouring => ladleHand && ladleHand.gameObject.activeSelf;
        internal bool Working=>queuedPress || firstContact || sustaining || fanDue ||
            fanTime<ToolGesture.FanDuration || shown>=0 && strokeTime<ToolGesture.For(shown).Duration;
        internal bool Planted=>body && body.enabled && body.isGrounded &&
            !Thrusting && jumpPending<=0 && SkateSpeed<.07f;
        internal float AimPitch=>pitch;
        internal void ShowHands(bool show) { hand.gameObject.SetActive(show && !overhead); }
        public event System.Action RecoveredToDeck;
        internal event System.Action<int> WorkContact;
        internal event System.Action<int> FanContact;
        internal event System.Action<bool,float> Footfall;
        internal event System.Action<int> ToolDrawn;
        public Camera Eye { get; private set; }
        Volume motionVolume,foundryVolume;
        VolumeProfile portraitLight;
        Bloom halation;
        UniversalAdditionalCameraData cameraData;

        internal static KeyCode FilmFallback,WheelFallback;
        public static KeyCode Bind(string action)
        {
            switch (action)
            {
                case "Ready": return (KeyCode)ShiftPrefs.GetInt("bind.Ready",(int)KeyCode.R);
                case "Forge": return (KeyCode)ShiftPrefs.GetInt("bind.Forge",(int)KeyCode.F);
                case "Pocket": return (KeyCode)ShiftPrefs.GetInt("bind.Pocket",(int)KeyCode.V);
                case "PocketInfo": return FilmFallback!=KeyCode.None?FilmFallback:(KeyCode)ShiftPrefs.GetInt("bind.PocketInfo",(int)KeyCode.I);
                case "Skills": return (KeyCode)ShiftPrefs.GetInt("bind.Skills",(int)KeyCode.Tab);
                case "ToolWheel": return WheelFallback!=KeyCode.None?WheelFallback:(KeyCode)ShiftPrefs.GetInt("bind.ToolWheel",(int)KeyCode.X);
                case "Forward": return (KeyCode)ShiftPrefs.GetInt("bind.Forward", (int)KeyCode.W);
                case "Back": return (KeyCode)ShiftPrefs.GetInt("bind.Back", (int)KeyCode.S);
                case "Left": return (KeyCode)ShiftPrefs.GetInt("bind.Left", (int)KeyCode.A);
                case "Right": return (KeyCode)ShiftPrefs.GetInt("bind.Right", (int)KeyCode.D);
                case "Jump": return (KeyCode)ShiftPrefs.GetInt("bind.Jump", (int)KeyCode.Space);
                case "Work": return (KeyCode)ShiftPrefs.GetInt("bind.Work", (int)KeyCode.Mouse0);
                case "Fan": return (KeyCode)ShiftPrefs.GetInt("bind.Fan", (int)KeyCode.Mouse1);
                case "Orders": return (KeyCode)ShiftPrefs.GetInt("bind.Orders", (int)KeyCode.J);
                case "Garage": return (KeyCode)ShiftPrefs.GetInt("bind.Garage", (int)KeyCode.H);
                case "Dispatch": return (KeyCode)ShiftPrefs.GetInt("bind.Dispatch", (int)KeyCode.T);
                case "Chart": return (KeyCode)ShiftPrefs.GetInt("bind.Chart", (int)KeyCode.M);
                case "View": return (KeyCode)ShiftPrefs.GetInt("bind.View", (int)KeyCode.C);
                case "Use": return (KeyCode)ShiftPrefs.GetInt("bind.Use", (int)KeyCode.E);
                case "Boost": return (KeyCode)ShiftPrefs.GetInt("bind.Boost", (int)KeyCode.B);
                case "Ping": return (KeyCode)ShiftPrefs.GetInt("bind.Ping", (int)KeyCode.Mouse2);
                case "PlacePad": return (KeyCode)ShiftPrefs.GetInt("bind.PlacePad", (int)KeyCode.G);
                case "NextPad": return (KeyCode)ShiftPrefs.GetInt("bind.NextPad", (int)KeyCode.Q);
                default: return KeyCode.None;
            }
        }

        public void Initialize(Workshop workshop)
        {
            worksite=workshop;
            body = GetComponent<CharacterController>();
            if (!body) body = gameObject.AddComponent<CharacterController>();
            body.height = 1.74f;
            body.radius = .27f;
            body.center = new Vector3(0, body.height * .5f, 0);
            body.stepOffset = .29f;
            body.slopeLimit = 53f;
            body.skinWidth = .028f;
            body.minMoveDistance = 0;

            Eye = new GameObject("Arbeitsblick").AddComponent<Camera>();
            Eye.tag = "MainCamera";
            Eye.transform.SetParent(transform, false);
            Eye.nearClipPlane = .045f;
            Eye.farClipPlane = Shift.Stage>=6?220f:155f;
            Eye.clearFlags = CameraClearFlags.Skybox;
            Eye.backgroundColor = new Color32(190, 217, 201, 255);
            Eye.fieldOfView = ShiftPrefs.GetFloat("look.fov", 70f);
            Eye.gameObject.AddComponent<AudioListener>();
            cameraData=Eye.GetUniversalAdditionalCameraData();
            motionVolume=Eye.gameObject.AddComponent<Volume>();
            motionVolume.isGlobal=true;
            motionVolume.priority=5;
            motionVolume.sharedProfile=Resources.Load<VolumeProfile>("CameraMotion");
            if(Shift.Stage>=6 && !Application.isBatchMode)
            {
                foundryVolume=Eye.gameObject.AddComponent<Volume>();
                foundryVolume.isGlobal=true;
                foundryVolume.priority=4;
                portraitLight=ScriptableObject.CreateInstance<VolumeProfile>();
                portraitLight.name="Abendsonne über dem Gießhof";
                foundryVolume.sharedProfile=portraitLight;
                halation=portraitLight.Add<Bloom>();
                halation.threshold.Override(.92f);
                halation.scatter.Override(.63f);
                var glass=portraitLight.Add<Vignette>();
                glass.intensity.Override(.16f);
                glass.smoothness.Override(.64f);
                glass.rounded.Override(false);
                glass.color.Override(new Color(.12f,.047f,.097f));
                var print=portraitLight.Add<ColorAdjustments>();
                print.saturation.Override(5.5f);
                print.contrast.Override(5.5f);
            }
            ApplyMotionPreference();
            hand = new GameObject("Werkzeughand").transform;
            hand.SetParent(Eye.transform, false);
            hand.localPosition = Grip;
            shaftGrip=WorkerToolModels.Build(hand,models);
            gauges=hand.GetComponentsInChildren<MeshRenderer>(true);
            pilotFlame=workshop.Turned("Zunge der Zündflamme",models[3].transform,new Vector3(.012f,.110f,.008f),
                new Color32(255,170,46,255),9,0,0,.010f,.006f,.012f,.020f,.006f,.042f,0,.056f);
            pilotFinish=new Material(Resources.Load<Shader>("WorkerModels/PilotFlame")) {name="Zündflamme"};
            pilotFlame.GetComponent<MeshRenderer>().sharedMaterial=pilotFinish;
            heatLip=workshop.Part("Wärme in der Messkante",PrimitiveType.Cube,new Vector3(0,.020f,.350f),
                new Vector3(.184f,.004f,.005f),new Color32(255,185,74,255),models[4].transform).transform;
            hotAir=workshop.Turned("Schmelzluft am Verteiler",models[5].transform,new Vector3(0,.061f,.464f),
                Workshop.Cream,16,0,-.15f,.012f,-.12f,.03f,-.07f,.048f,-.025f,.059f,0,0,0);
            hotAir.localRotation=Quaternion.Euler(-90,0,0);
            workshop.SetExhaust(hotAir);
            airRenderer=hotAir.GetComponent<MeshRenderer>();
            airFlow=new MaterialPropertyBlock();
            airFlow.SetFloat("_FixedFlow",1);
            foreach(var part in new[]{pilotFlame,heatLip,hotAir})
                part.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            pilotFlame.gameObject.SetActive(false); heatLip.gameObject.SetActive(false); hotAir.gameObject.SetActive(false);
            SetLook(WorkerLook.Default);
            Equip(0);
            ResetToDeck();
        }
        void OnDestroy()
        {
            if(pilotFinish) Destroy(pilotFinish);
            if(portraitLight)
            {
                foreach(var effect in portraitLight.components) if(effect) Destroy(effect);
                Destroy(portraitLight);
            }
        }

        internal void WindGauge(int amount,bool rush=false)
        {
            int bars=Mathf.Clamp(amount/20,0,5);
            int state=bars+(rush?8:0);
            if(displayedBars==state || gauges==null) return;
            displayedBars=state;
            for(int i=0;i<gauges.Length;i++) WorkerToolModels.SetGauge(gauges[i],bars,rush);
        }

        public void SetLook(WorkerLook look)
        {
            workwear=look;
            WorkerToolModels.DyeGlove(hand,look);
            WorkerToolModels.DyeGlove(ladleHand,look);
        }

        bool covered,savedShadows;
        int sceneMask;
        CameraClearFlags sceneClear;
        // A full-screen painted menu covers the scene. The wardrobe portrait
        // has its own camera and is the only geometry visible in that menu.
        internal void CoverScene(bool hide)
        {
            if(covered==hide || !Eye || !cameraData) return;
            covered=hide;
            if(hide)
            {
                sceneMask=Eye.cullingMask;
                sceneClear=Eye.clearFlags;
                savedShadows=cameraData.renderShadows;
                Eye.cullingMask=0;
                Eye.clearFlags=CameraClearFlags.SolidColor;
                cameraData.renderShadows=false;
                cameraData.renderPostProcessing=false;
            }
            else
            {
                Eye.cullingMask=sceneMask;
                Eye.clearFlags=sceneClear;
                cameraData.renderShadows=savedShadows;
                ApplyMotionPreference();
            }
        }

        DepthOfField cinemaFocus;
        bool macroLens;
        internal void FocusCinema(float distance,float range,bool macro=false)
        {
            if(macro!=macroLens && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline &&
                pipeline.rendererDataList.Length>1)
            {
                cameraData.SetRenderer(macro?1:-1);
                macroLens=macro;
            }
            if(!portraitLight || !foundryVolume || !foundryVolume.enabled || distance<=0)
            {
                if(cinemaFocus) cinemaFocus.active=false;
                return;
            }
            if(!cinemaFocus)
            {
                cinemaFocus=portraitLight.Add<DepthOfField>();
                cinemaFocus.mode.Override(DepthOfFieldMode.Gaussian);
                cinemaFocus.gaussianMaxRadius.Override(1.46f);
                cinemaFocus.highQualitySampling.Override(QualitySettings.GetQualityLevel()>1);
            }
            cinemaFocus.active=true;
            cinemaFocus.gaussianStart.Override(distance+range*.16f);
            cinemaFocus.gaussianEnd.Override(distance+range);
        }

        public void ApplyMotionPreference()
        {
            bool calm=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            bool blur=!calm && ShiftPrefs.GetInt("look.blur",0)!=0 && motionVolume.sharedProfile;
            motionVolume.enabled=blur;
            int quality=QualitySettings.GetQualityLevel();
            bool enhanced=foundryVolume && quality>=1;
            if(foundryVolume)
            {
                foundryVolume.enabled=enhanced;
                halation.intensity.Override(calm?.055f:quality==2?.295f:.225f);
                halation.highQualityFiltering.Override(quality==2);
            }
            cameraData.renderPostProcessing=!covered && (blur || enhanced);
            cameraData.antialiasing=enhanced?AntialiasingMode.FastApproximateAntialiasing:AntialiasingMode.None;
        }

        public void Equip(int tool)
        {
            if (tool < 0 || tool >= models.Length || selected == tool) return;
            CancelWork();
            selected = tool;
            if(shown<0 || overhead) ShowSelected();
        }

        void ShowSelected()
        {
            if(shown>=0 && !overhead) ToolDrawn?.Invoke(selected);
            if(shown>=0) models[shown].SetActive(false);
            shown=selected; models[shown].SetActive(true); shaftGrip.SetActive(shown!=3); strokeTime=1;
        }

        public void Stroke()
        {
            if(!overhead && shown==selected && strokeTime>=ToolGesture.For(shown).Duration) strokeTime=0;
        }

        internal void WorkInput(bool pressed,bool held)
        {
            if(overhead) return;
            if(pressed) { queuedPress=true; sustaining=held; }
            if(!held) sustaining=false;
        }

        internal void CancelWork()
        {
            queuedPress=firstContact=sustaining=fanDue=false;
            strokeTime=fanTime=1; nextWorkTick=jumpPending=impact=fanShock=0;
        }

        internal void RequestFan()
        {
            if(overhead || Switching || fanTime<ToolGesture.FanDuration) return;
            queuedPress=firstContact=false;
            fanDue=true; fanTime=0; strokeTime=1;
        }
        internal void ConfirmFan() { fanShock=1; }
        internal void ContactImpulse(int tool,bool sweep)
        {
            impact=sweep?1f:tool==3?.12f:tool==2?.68f:tool==5?.27f:.45f;
        }

        internal void AdvanceHands(float dt)
        {
            if(overhead || shown<0) return;
            bool calm=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            impact=Mathf.MoveTowards(impact,0,dt*4.8f);
            fanShock=Mathf.MoveTowards(fanShock,0,dt*3.1f);
            fanTime=Mathf.Min(1,fanTime+dt);
            if(shown!=selected)
            {
                holster=Mathf.MoveTowards(holster,1,dt/.11f);
                if(holster>=1) ShowSelected();
            }
            else holster=Mathf.MoveTowards(holster,0,dt/.17f);
            var gesture=ToolGesture.For(shown);
            bool raking=fanDue || fanTime<ToolGesture.FanDuration;
            if(!raking && !Switching && strokeTime>=gesture.Duration && !firstContact)
            {
                if(queuedPress) { queuedPress=false; firstContact=true; strokeTime=0; }
                else if(sustaining) strokeTime=0;
            }
            strokeTime=Mathf.Min(1,strokeTime+dt);
            gesture.Sample(strokeTime,out var movement,out var angle);
            if(raking) ToolGesture.Rake(fanTime,out movement,out angle);
            float lowered=Mathf.SmoothStep(0,1,holster);
            float stride=ShiftPrefs.GetInt("look.bob",1)!=0 ? walkingBlend : 0;
            var carry=new Vector3(Mathf.Cos(step)*.015f*stride+sidestep*.014f,
                -.009f*Mathf.Cos(2*step)*stride-.021f*flight-.024f*landing,-.028f*flight);
            carry+=new Vector3(-wristDrag.x*.009f,wristDrag.y*.006f+.008f*impact,-.019f*impact);
            angle+=new Vector3(2.4f*impact+wristDrag.y,1.3f*wristDrag.x,-2.8f*wristDrag.x+impact*1.6f);
            if(calm) { movement*=.62f; angle*=.55f; carry*=.35f; }
            // The long scoop and lance both pass below the camera before the held model changes.
            var tucked=new Vector3(.045f,-.48f,-.17f)*(calm?.86f:1);
            // Pull the wrist inward on narrow windows or a zoomed-in field of view.
            float framing=Mathf.Min(1,Mathf.Tan(Eye.fieldOfView*Mathf.Deg2Rad*.5f)/.70021f);
            var anchor=new Vector3(Grip.x*framing*Mathf.Min(1,Eye.aspect/(16f/9)),Grip.y*framing,Grip.z);
            hand.localPosition=anchor+carry+Vector3.Lerp(movement,tucked,lowered);
            // Present the broad face and cutting edge in profile; the standing lighter keeps its own wrist angle.
            Vector3 atRest=shown==3 ? new Vector3(-3,-22,4) : new Vector3(-12,-34,11);
            hand.localRotation=Quaternion.Euler(Vector3.Lerp(atRest+angle,new Vector3(59,10,23),lowered)+
                new Vector3(2*flight-3*landing,0,-sidestep*2));
            if(shown>=3)
            {
                float t=raking?fanTime/ToolGesture.FanDuration:strokeTime/ToolGesture.For(shown).Duration;
                float heat=Mathf.SmoothStep(0,1,t/.16f)*Mathf.SmoothStep(1,0,(t-.64f)/.36f);
                var accent=shown==3?pilotFlame:shown==4?heatLip:hotAir;
                bool active=heat>.013f;
                if(accent.gameObject.activeSelf!=active) accent.gameObject.SetActive(active);
                if(active && shown==3)
                {
                    accent.localScale=new Vector3(.76f+heat*.24f,heat,1);
                    accent.localRotation=Quaternion.Euler(0,0,calm?0:Mathf.Sin(t*9)*9);
                }
                else if(active && shown==4) accent.localScale=new Vector3(.184f*heat,.004f,.005f);
                else if(active)
                {
                    accent.localScale=new Vector3(1.18f,heat,.58f);
                    airFlow.SetFloat("_FlowClock",calm?0:strokeTime);
                    airRenderer.SetPropertyBlock(airFlow);
                }
            }
            nextWorkTick-=dt;
            if(raking)
            {
                if(fanDue && fanTime>=ToolGesture.FanContact)
                {
                    fanDue=false;
                    FanContact?.Invoke(shown);
                }
                nextWorkTick=0;
                return;
            }
            if(Switching || nextWorkTick>0) return;
            if(firstContact)
            {
                if(strokeTime<gesture.ContactTime) return;
                firstContact=false; nextWorkTick=WorkTick;
            }
            else if(sustaining && !queuedPress)
            {
                // Keep the 8 Hz accounting clock independent of the tool's longer draw stroke.
                nextWorkTick=WorkTick+Mathf.Clamp(nextWorkTick,-WorkTick,0);
            }
            else { nextWorkTick=0; return; }
            WorkContact?.Invoke(shown);
        }

        public Transform TipLoad()
        {
            if(overhead) return null;
            if(!ladleHand)
            {
                ladleHand=new GameObject("Gießhand").transform;
                ladleHand.SetParent(Eye.transform,false);
                ladleHand.localScale=new Vector3(-1,1,1);
                WorkerToolModels.Glove(ladleHand,workwear);
                WorkerToolModels.CreateLadle(ladleHand,out ladleBowl,true);
                foreach(var renderer in ladleHand.GetComponentsInChildren<MeshRenderer>())
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            tippedAt=Time.time;
            ladleHand.gameObject.SetActive(true);
            PoseLadle(0);
            return ladleBowl;
        }

        void PoseLadle(float elapsed)
        {
            float raise=Mathf.SmoothStep(0,1,elapsed/.23f);
            float tip=Mathf.SmoothStep(0,1,(elapsed-.20f)/.22f);
            float lower=Mathf.SmoothStep(0,1,(elapsed-.58f)/.32f);
            bool steady=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            float balance=steady?0:Mathf.Sin(Mathf.PI*raise)*(1-tip);
            float shakeTime=Mathf.Clamp01((elapsed-.43f)/.17f);
            float tap=steady?0:Mathf.Sin(2*Mathf.PI*shakeTime)*Mathf.Sin(Mathf.PI*shakeTime);
            var hidden=new Vector3(-.32f,-.49f,.285f);
            var held=new Vector3(-.195f,-.14f,.365f);
            var lip=Vector3.Lerp(hidden,held,raise)+new Vector3(.055f,.055f,.105f)*tip;
            lip+=new Vector3(-.021f,-.012f,0)*balance+Vector3.up*.015f*tap;
            ladleHand.localPosition=Vector3.Lerp(lip,hidden,lower);
            // Pour over the side of the bowl. The grip and forearm turn together below the eye.
            ladleHand.localRotation=Quaternion.Euler(-15f+22f*tip+3*tap,15f+17f*tip-3*balance,
                -7f+82f*tip+4*tap+7*balance);
        }

        void LateUpdate()
        {
            if(!handsPaused) AdvanceHands(Time.deltaTime);
            if(!ladleHand || !ladleHand.gameObject.activeSelf) return;
            float elapsed=Time.time-tippedAt;
            if(elapsed>=.9f || overhead) ladleHand.gameObject.SetActive(false);
            else PoseLadle(elapsed);
        }

        public void ResetToDeck()
        {
            CancelWork();
            networkOffset=Vector3.zero;
            if(ladleHand) ladleHand.gameObject.SetActive(false);
            body.enabled = false;
            transform.SetPositionAndRotation(Workshop.Spawn, Shift.Stage>=6?Quaternion.Euler(0,21,0):Quaternion.identity);
            body.enabled = true;
            pitch = Shift.Stage>=6 ? 13f : 38f;
            step=vertical=walkingBlend=sidestep=flight=landing=holster=0; strokeTime=1;
            jumpPending=jumpGrace=footTravel=SkateSpeed=SlideBrake=0; wristDrag=Vector2.zero; waxSlide=Vector3.zero;
            if(selected>=0 && shown!=selected) ShowSelected();
            JetFuel=tankCapacity; Thrusting=false;
            if (!overhead) SetEyePose(0, 0);
        }

        // A small correction uses the normal collision-aware movement path.
        // Only a genuine discontinuity needs a new controller origin.
        internal void ReconcileFeet(Vector3 feet)
        {
            var delta=feet-transform.position;
            networkOffset=Vector3.zero;
            if(delta.sqrMagnitude<.0025f) return;
            if(body.enabled && delta.sqrMagnitude<=2.25f)
            {
                networkOffset=delta;
                return;
            }
            bool enabledBefore=body.enabled;
            if(enabledBefore) body.enabled=false;
            transform.position=feet;
            if(enabledBefore) body.enabled=true;
            vertical=jumpGrace=jumpPending=0;
            waxSlide=Vector3.zero;
        }

        internal void FaceFirstCut(Vector3 wax)
        {
            var angles=Quaternion.LookRotation(wax-(transform.position+Vector3.up*EyeHeight)).eulerAngles;
            transform.rotation=Quaternion.Euler(0,angles.y,0);
            pitch=Mathf.Clamp(Mathf.DeltaAngle(0,angles.x),-87,87);
            SetEyePose(0,0);
        }

        public void Overview(bool enabled)
        {
            CancelWork();
            overhead = enabled;
            handsPaused=false;
            hand.gameObject.SetActive(!enabled);
            if (enabled)
            {
                Eye.transform.position = new Vector3(11, 4.6f, 6);
                Eye.transform.LookAt(new Vector3(6.2f,.85f,-5.05f));
            }
            else SetEyePose(0, 0);
        }

        Vector3 waxSlide;
        internal float SkateSpeed { get; private set; }
        internal float SlideBrake { get; private set; }
        internal Vector3 SkateDirection=>waxSlide.normalized;
        internal static Vector3 SlideVelocity(Vector3 current,Vector3 steer,Vector3 groundNormal,float speed,float dt,bool brake)
        {
            var downhill=Vector3.ProjectOnPlane(Vector3.down,groundNormal);
            downhill.y=0;
            var target=Vector3.ClampMagnitude(steer*speed+downhill*10.5f,speed+4.6f);
            if(brake) target=Vector3.zero;
            return Vector3.MoveTowards(current,target,dt*(brake?16:steer.sqrMagnitude>.01f?7.6f:4.4f));
        }

        internal struct Motion
        {
            public Vector2 Move,Look;
            public bool Jump,Burn,Brake;
        }

        public void Drive(float speed,bool active,bool simulate=true,float jumpHeight=1f,float jetSeconds=0f,bool gliding=false)
        {
            Navigate(ReadMovement(active && simulate),speed,simulate,jumpHeight,jetSeconds,gliding);
        }

        internal Motion ReadMovement(bool active)
        {
            var control=new Motion();
            if(active && !overhead && Time.deltaTime>0)
            {
                float sensitivity=Mathf.Clamp(ShiftPrefs.GetFloat("look.sensitivity",1.7f),.3f,6f);
                control.Look=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*sensitivity;
                control.Brake=Input.GetKey(Bind("Back"));
                control.Move.x=(Input.GetKey(Bind("Right"))?1:0)-(Input.GetKey(Bind("Left"))?1:0);
                control.Move.y=(Input.GetKey(Bind("Forward"))?1:0)-(control.Brake?1:0);
                control.Jump=Input.GetKeyDown(Bind("Jump"));
                control.Burn=Input.GetKey(Bind("Jump"));
                Gamepad?.Apply(ref control,Time.deltaTime);
            }
            return control;
        }

        // Real input, automated play and captured replays use the same controller.
        internal void Navigate(Motion control,float speed,bool simulate,float jumpHeight,float jetSeconds,bool gliding)
        {
            Eye.fieldOfView=Mathf.Clamp(ShiftPrefs.GetFloat("look.fov",70f),50f,105f);
            Thrusting=false;
            handsPaused=!simulate;
            if(overhead || !simulate) return;
            float dt=Time.deltaTime;
            jetSeconds=Mathf.Max(0,jetSeconds);
            if(jetSeconds!=tankCapacity)
            {
                JetFuel=Mathf.Clamp(JetFuel+jetSeconds-tankCapacity,0,jetSeconds);
                tankCapacity=jetSeconds;
            }
            var mouse=control.Look;
            transform.Rotate(0f,mouse.x,0f);
            pitch=Mathf.Clamp(pitch-mouse.y,-87f,87f);
            var wish=Vector3.ClampMagnitude(transform.right*control.Move.x+transform.forward*control.Move.y,1f);
            wristDrag=Vector2.Lerp(wristDrag,Vector2.ClampMagnitude(mouse/Mathf.Max(.001f,dt)/180f,1.7f),1-Mathf.Exp(-14*dt));
            jumpPending=control.Jump?.125f:Mathf.Max(0,jumpPending-dt);
            jumpGrace=body.isGrounded?.105f:Mathf.Max(0,jumpGrace-dt);
            if(body.isGrounded)
            {
                if(vertical<0) vertical=-1.5f;
                JetFuel=Mathf.MoveTowards(JetFuel,tankCapacity,dt*1.35f);
            }
            if(jumpPending>0 && jumpGrace>0 && vertical<=0)
            {
                jumpGrace=jumpPending=0;
                vertical=Mathf.Sqrt(2f*Gravity*Mathf.Max(.1f,jumpHeight));
            }
            else if(!body.isGrounded && control.Burn && JetFuel>0 && dt>0)
            {
                float burn=Mathf.Min(JetFuel,dt);
                vertical=Mathf.MoveTowards(vertical,JetSpeed,34f*burn);
                JetFuel-=burn; Thrusting=true;
            }
            if(!Thrusting) vertical=Mathf.Max(vertical-Gravity*dt,-FallLimit);
            bool falling=!body.isGrounded && vertical< -2.2f;
            var travel=wish*speed;
            if(gliding && !Thrusting && Physics.Raycast(transform.position+Vector3.up*.23f,Vector3.down,
                out var skiGround,.62f,(1<<8)|(1<<9),QueryTriggerInteraction.Ignore) && skiGround.collider.gameObject.layer==9)
            {
                waxSlide=SlideVelocity(waxSlide,wish,skiGround.normal,speed,dt,control.Brake);
                travel=waxSlide;
            }
            else waxSlide=Vector3.zero;
            var beforeMove=transform.position;
            var travelStep=(travel+Vector3.up*vertical)*dt;
            if(networkOffset.sqrMagnitude>1e-6f)
            {
                var correction=networkOffset*(1-Mathf.Exp(-19f*dt));
                travelStep+=correction;
                networkOffset-=correction;
            }
            CollisionFlags collision = body.Move(travelStep);
            if ((collision & CollisionFlags.Above) != 0 && vertical > 0f) vertical = 0f;
            if (!worksite.InWorkArea(transform.position))
            { ResetToDeck(); RecoveredToDeck?.Invoke(); return; }

            var displacement=transform.position-beforeMove;
            displacement.y=0;
            float covered=displacement.magnitude;
            bool skating=gliding && waxSlide.sqrMagnitude>.001f;
            SkateSpeed=skating?Mathf.Min(15,covered/Mathf.Max(.001f,dt)):0;
            SlideBrake=skating?control.Brake?1:Mathf.Clamp01((1-Vector3.Dot(waxSlide.normalized,wish))*.74f):0;
            bool walking=!skating && covered>.00005f && body.isGrounded && wish.sqrMagnitude>.01f;
            if(skating) footTravel=0;
            walkingBlend=Mathf.MoveTowards(walkingBlend,walking?1:0,dt*6);
            sidestep=Mathf.MoveTowards(sidestep,Vector3.Dot(wish,transform.right),dt*6);
            flight=Mathf.MoveTowards(flight,Thrusting?1:0,dt*6);
            landing=falling && body.isGrounded ? Mathf.Clamp01(-vertical/8) : Mathf.MoveTowards(landing,0,dt*5);
            bool landed=falling && body.isGrounded;
            if(walking)
            {
                step+=covered*2.15f;
                footTravel+=covered;
            }
            if(landed || footTravel>=1.43f)
            {
                footTravel=0;
                bool wax=Physics.Raycast(transform.position+Vector3.up*.27f,Vector3.down,out var ground,.65f,
                    (1<<8)|(1<<9),QueryTriggerInteraction.Ignore) && ground.collider.gameObject.layer==9;
                Footfall?.Invoke(wax,landed?Mathf.Clamp01(landing):0);
            }
            float bob = ShiftPrefs.GetInt("look.bob",1)!=0 ? walkingBlend*Mathf.Sin(step)*.017f : 0;
            float shake=0;
            if(shown>=0 && ShiftPrefs.GetInt("look.shake",1)!=0 && ShiftPrefs.GetInt("look.steadyLight",0)==0)
            {
                float progress=strokeTime/ToolGesture.For(shown).Duration;
                shake=.19f*Mathf.Max(0,1-Mathf.Abs(progress-.44f)/.14f)+landing*.42f+
                    .12f*impact+Mathf.Sin(fanShock*6.28f)*fanShock*.65f;
            }
            SetEyePose(bob, shake);
        }

        public static void SetBackpack(Workshop workshop,Transform actor,bool equipped,bool thrust,float load=0,
            bool winged=false,bool frame=false)
        {
            var pack=actor.GetComponent<JetpackView>();
            if(!pack)
            {
                pack=actor.gameObject.AddComponent<JetpackView>();
                pack.Initialize(workshop);
            }
            pack.Show(equipped,thrust,load,winged,frame);
        }

        void SetEyePose(float bob, float shake)
        {
            Eye.transform.localPosition = new Vector3(0, EyeHeight + bob, 0);
            Eye.transform.localRotation = Quaternion.Euler(pitch + shake, 0, 0);
        }
    }
}
