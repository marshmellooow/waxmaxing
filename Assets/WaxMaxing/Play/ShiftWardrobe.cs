using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const int WardrobeLayer=30;
        static readonly int StudioLight=Shader.PropertyToID("_StudioPortrait");
        WorkerLook localLook, fitting;
        Page wardrobeBack;
        GameObject fittingRoom, mannequin;
        Camera fittingCamera;
        WorkerStride fittingStride;
        RenderTexture portrait;
        Material studioFinish;
        float mannequinYaw,fittingEpoch;
        float? sampledFittingClock;
        bool closeup, draggingLook, walkingPreview,fittingHand;
        Texture2D castFaces;
        GameObject fittingTool;
        int toolPreview=-1;
        float beforeHandYaw,handBlend,handTilt,wantedTilt;
        float wantedYaw,yawSpeed,zoomBlend,previewGait;
        Vector2 lastPortraitPointer;
        float followPointerUntil;

        void InitAppearance()
        {
            localLook=WorkerLook.Load(profile);
            InitHonours();
            rig.SetLook(localLook);
        }
        void OpenWardrobe(Page returnTo)
        {
            wardrobeBack=returnTo;
            fitting=localLook;
            closeup=false; mannequinYaw=wantedYaw=13; draggingLook=false; yawSpeed=zoomBlend=previewGait=0;
            walkingPreview=fittingHand=false; fittingEpoch=Time.unscaledTime; sampledFittingClock=null;
            beforeHandYaw=13; handBlend=0; handTilt=wantedTilt=12;toolPreview=-1;
            followPointerUntil=0; lastPortraitPointer=new Vector2(-1,-1);
            SetPage(Page.Wardrobe);
            MakeFittingRoom();
            FitModel(fitting);
        }
        void CloseWardrobe() { SetPage(wardrobeBack); }
        bool WearLook()
        {
            if(!CanWear(fitting.Hat) || !CommitLook(fitting)) return false;
            CloseWardrobe(); return true;
        }
        bool CommitLook(WorkerLook chosen)
        {
            try { if(!chosen.Equals(localLook)) chosen.Save(profile); }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException)
            { Say("Die Kleidung konnte nicht gespeichert werden. "+e.Message); return false; }
            localLook=chosen;
            rig.SetLook(localLook);
            nextLookPresence=0;
            if(networked && playing && net.IsConnected) net.SendPresence(PoseBytes());
            return true;
        }
        void MakeFittingRoom()
        {
            rig.ShowHands(false);
            fittingRoom=new GameObject("Umkleideatelier");
            // Beyond the complete game camera's far plane, also isolated in its own render layer.
            fittingRoom.transform.position=new Vector3(380,-100,300);
            var cameraObject=new GameObject("Spiegelkamera");
            cameraObject.transform.SetParent(fittingRoom.transform,false);
            fittingCamera=cameraObject.AddComponent<Camera>();
            fittingCamera.clearFlags=CameraClearFlags.SolidColor;
            fittingCamera.backgroundColor=new Color32(68,46,42,255);
            fittingCamera.cullingMask=1<<WardrobeLayer;
            fittingCamera.orthographic=true;
            fittingCamera.nearClipPlane=.15f; fittingCamera.farClipPlane=9;
            fittingCamera.depth=-8; fittingCamera.allowHDR=false;
            fittingCamera.useOcclusionCulling=false;
            var urp=fittingCamera.GetUniversalAdditionalCameraData();
            // Static studio occlusion is part of the tailoring. Use the clean
            // forward renderer for a noise-free close-up at every quality level.
            if(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline &&
                pipeline.rendererDataList.Length>1) urp.SetRenderer(1);
            urp.renderPostProcessing=false; urp.renderShadows=false;
            urp.requiresColorOption=CameraOverrideOption.Off; urp.requiresDepthOption=CameraOverrideOption.Off;
            // Two texture samples per displayed pixel in each direction. Mips also smooth
            // the fitted portrait on UI scales between whole pixels, including on small screens.
            float uiScale=Mathf.Min(Screen.width/1000f,Screen.height/720f);
            int pixels=Mathf.Clamp(Mathf.CeilToInt(384*uiScale*2/4)*4,640,1080);
            portrait=new RenderTexture(pixels,pixels*5/4,24,RenderTextureFormat.ARGB32)
                { name="Anprobe",useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear };
            portrait.Create(); fittingCamera.targetTexture=portrait;
            var backdrop=GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdrop.name="Messingfond"; backdrop.layer=WardrobeLayer;
            backdrop.transform.SetParent(fittingRoom.transform,false);
            backdrop.transform.localPosition=new Vector3(0,1,-.9f);
            backdrop.transform.localRotation=Quaternion.Euler(0,180,0);
            backdrop.transform.localScale=new Vector3(2.3f,2.6f,1);
            var collider=backdrop.GetComponent<Collider>(); collider.enabled=false; Destroy(collider);
            studioFinish=new Material(Resources.Load<Shader>("WardrobeBackdrop"));
            var panel=backdrop.GetComponent<Renderer>(); panel.sharedMaterial=studioFinish;
            panel.shadowCastingMode=ShadowCastingMode.Off; panel.receiveShadows=false;
            var plate=site.Part("Drehteller",PrimitiveType.Cylinder,new Vector3(0,-.054f,0),
                new Vector3(.95f,.056f,.77f),new Color32(93,66,50,255),fittingRoom.transform);
            plate.layer=WardrobeLayer;
            var top=plate.GetComponent<Renderer>();
            top.sharedMaterial=studioFinish;
            var shading=new MaterialPropertyBlock();
            shading.SetFloat("_Pedestal",1);
            top.SetPropertyBlock(shading);
            site.Part("Messingfassung",PrimitiveType.Cylinder,new Vector3(0,-.076f,0),
                new Vector3(.962f,.010f,.78f),new Color32(216,163,88,255),fittingRoom.transform).layer=WardrobeLayer;
            FrameLook();
        }
        void FrameLook()
        {
            zoomBlend=closeup?1:0;
            handBlend=fittingHand?1:0;
            SetFittingZoom(zoomBlend);
        }
        void SetFittingZoom(float blend)
        {
            float t=Mathf.SmoothStep(0,1,blend);
            float hands=Mathf.SmoothStep(0,1,handBlend);
            float height=Mathf.Lerp(.91f,1.50f,t);
            float size=Mathf.Lerp(1.055f,fitting.Hat>=BeeHat?.489f:.434f,t);
            var at=fittingRoom.transform.position+Vector3.up*height;
            if(hands>0 && fittingStride)
            {
                var grip=fittingStride.Hands;
                bool free=grip.Empty;
                var detail=free?grip.Wrist+Vector3.down*.068f:grip.Tool.TransformPoint(new Vector3(.013f,.004f,.007f));
                at=Vector3.Lerp(at,detail,hands);
                size=Mathf.Lerp(size,free?.179f:.203f,hands);
            }
            fittingCamera.orthographicSize=size;
            var arm=new Vector3(0,.13f,3.2f);
            if(hands>0)
            {
                float tilt=Mathf.Lerp(2.33f,handTilt,hands);
                arm=Quaternion.AngleAxis(-tilt,Vector3.right)*(Vector3.forward*3.2f);
            }
            fittingCamera.transform.position=at+arm;
            fittingCamera.transform.LookAt(at);
        }
        void FittingLens(int mode)
        {
            bool hand=mode==2;
            if(fittingHand!=hand)
            {
                if(hand)
                {
                    beforeHandYaw=mannequinYaw;
                    PresentGrip(toolPreview>=0);
                    walkingPreview=false;
                }
                else wantedYaw=beforeHandYaw;
                yawSpeed=0;
            }
            fittingHand=hand;
            closeup=mode==1;
        }
        bool InnerGrip=>Mathf.DeltaAngle(0,wantedYaw)>0;
        void PresentGrip(bool inside)
        {
            wantedYaw=inside?toolPreview<0?34:toolPreview==3?47:57:toolPreview<0?-53:-76;
            wantedTilt=inside?toolPreview==3?27:toolPreview<0?14:36:toolPreview<0?12:-16;
            yawSpeed=0;
        }
        void TurnFitting(float amount,bool direct,float vertical=0)
        {
            float from=direct?mannequinYaw:wantedYaw;
            // The camera can look beneath the handle as well as over it.
            // Limit the rear arc where the sleeve would hide the hand.
            float yaw=fittingHand?Mathf.Clamp(Mathf.DeltaAngle(0,from)+amount,-119,toolPreview<0?38:61):from+amount;
            if(fittingHand && direct && vertical!=0)
                handTilt=wantedTilt=Mathf.Clamp(handTilt+vertical,-43,44);
            if(direct) TurnLook(yaw); else wantedYaw=yaw;
        }
        void TryTool(int tool)
        {
            if(fittingTool)
            {
                fittingTool.SetActive(false);
                Destroy(fittingTool);
                fittingTool=null;
            }
            int previous=toolPreview;
            toolPreview=tool;
            if(fittingHand && previous!=tool &&
                (previous<0 || tool<0 || InnerGrip && (previous==3 || tool==3))) PresentGrip(tool>=0);
            if(tool<0) fittingStride.HoldTool(null);
            else fittingTool=WorkerToolModels.AttachTool(site,fittingStride.Hands.Tool,tool);
            LightFitting(mannequin.transform);
            AnimateFitting();
        }
        static void LightFitting(Transform model)
        {
            var light=new MaterialPropertyBlock();
            foreach(var part in model.GetComponentsInChildren<Transform>(true)) part.gameObject.layer=WardrobeLayer;
            foreach(var surface in model.GetComponentsInChildren<Renderer>(true))
            {
                surface.GetPropertyBlock(light);
                light.SetFloat(StudioLight,1);
                surface.SetPropertyBlock(light);
            }
        }
        void FitModel(WorkerLook look)
        {
            if(mannequin)
            {
                if(fitting.Equals(look)) return;
                if(fitting.Body==look.Body)
                {
                    WorkerToolModels.SetAvatarDyes(mannequin.transform,look);
                    fitting=look;
                    SetFittingZoom(zoomBlend);
                    return;
                }
                mannequin.SetActive(false); Destroy(mannequin); fittingTool=null; fittingStride=null;
            }
            fitting=look;
            SetFittingZoom(zoomBlend);
            mannequin=new GameObject("Arbeitskleidung auf dem Drehteller");
            mannequin.transform.SetParent(fittingRoom.transform,false);
            WorkerToolModels.BuildAvatar(site,mannequin.transform,fitting);
            fittingStride=mannequin.GetComponent<WorkerStride>();
            TurnLook(mannequinYaw);
            TryTool(toolPreview);
        }
        void AnimateFitting()
        {
            if(!fittingStride) return;
            float gait=walkingPreview?1:0;
            if(!sampledFittingClock.HasValue)
            {
                float dt=Time.unscaledDeltaTime;
                bool steady=StillWax;
                float zoom=closeup?1:0;
                zoomBlend=steady?zoom:Mathf.MoveTowards(zoomBlend,zoom,dt/.34f);
                float desiredHand=fittingHand?1:0;
                handTilt=steady?wantedTilt:Mathf.Lerp(handTilt,wantedTilt,1-Mathf.Exp(-16*dt));
                handBlend=steady?desiredHand:Mathf.MoveTowards(handBlend,desiredHand,dt/.36f);
                if(Mathf.Abs(Mathf.DeltaAngle(mannequinYaw,wantedYaw))>.01f)
                {
                    mannequinYaw=steady?wantedYaw:Mathf.SmoothDampAngle(mannequinYaw,wantedYaw,ref yawSpeed,.09f,1000,dt);
                    mannequin.transform.localRotation=Quaternion.Euler(0,mannequinYaw,0);
                }
                previewGait=steady?gait:Mathf.MoveTowards(previewGait,gait,dt/.22f);
                gait=Mathf.SmoothStep(0,1,previewGait);
            }
            else if(fittingHand)
            {
                TurnLook(wantedYaw); handTilt=wantedTilt;
            }
            float palm=toolPreview<0?Mathf.SmoothStep(0,1,handBlend)*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(-44,32,Mathf.DeltaAngle(0,mannequinYaw))):0;
            fittingStride.PreviewPose(sampledFittingClock??(Time.unscaledTime-fittingEpoch),gait,palm);
            SetFittingZoom(zoomBlend);
        }
        void TurnLook(float degrees)
        {
            mannequinYaw=wantedYaw=Mathf.Repeat(degrees,360); yawSpeed=0;
            mannequin.transform.localRotation=Quaternion.Euler(0,mannequinYaw,0);
        }
        void LeaveWardrobePage()
        {
            draggingLook=false;
            if(rig) rig.ShowHands(!shoulderShown);
            if(fittingCamera) {fittingCamera.enabled=false; fittingCamera.targetTexture=null;}
            if(fittingRoom) {fittingRoom.SetActive(false); Destroy(fittingRoom);}
            if(portrait) {portrait.Release(); Destroy(portrait);}
            if(studioFinish) Destroy(studioFinish);
            fittingRoom=mannequin=null; fittingCamera=null; portrait=null; studioFinish=null;
            fittingStride=null; fittingTool=null;
        }

        void DrawWardrobe()
        {
            if(!fittingRoom) { MakeFittingRoom(); FitModel(fitting); }
            const float width=964,height=684;
            float x=(canvasW-width)*.5f,y=(canvasH-height)*.5f;
            WaxInterface.Panel(new Rect(x,y,width,height),true);
            WaxInterface.Seal(new Rect(x+29,y+15,45,45),"crew");
            Write(x+87,y+9,480,55,"Umkleide",heading);
            if(Stage>=3 && Button(x+717,y+15,215,42,"Fähigkeitenbaum"))
            {OpenSkillTree(Page.Wardrobe); return;}
            WaxInterface.Rule(new Rect(x+27,y+66,width-54,2));
            var photo=new Rect(x+32,y+82,384,480);
            WaxInterface.Well(new Rect(photo.x-5,photo.y-5,photo.width+10,photo.height+10));
            if(portrait) GUI.DrawTexture(photo,portrait,ScaleMode.ScaleToFit,false);
            var e=PadPointer.Current;
            if(e.type==EventType.Repaint && !visualCheck && fittingStride)
            {
                var pointer=e.mousePosition;
                bool visible=photo.Contains(pointer) && !draggingLook && !fittingHand &&
                    Vector3.Dot(mannequin.transform.forward,-fittingCamera.transform.forward)>.35f;
                if(visible && (pointer-lastPortraitPointer).sqrMagnitude>1)
                    followPointerUntil=Time.unscaledTime+1.6f;
                lastPortraitPointer=pointer;
                if(visible && Time.unscaledTime<followPointerUntil)
                {
                    var offset=pointer-photo.center;
                    var view=fittingCamera.transform;
                    fittingStride.LookDirection(-view.forward+view.right*(offset.x/photo.width*1.65f)
                        -view.up*(offset.y/photo.height*1.15f));
                }
                else fittingStride.ClearLookDirection();
            }
            float turnY=fittingHand?photo.yMax-31:photo.center.y;
            bool arrows=Mathf.Abs(e.mousePosition.y-turnY)<23 &&
                Mathf.Abs(e.mousePosition.x-photo.center.x)>photo.width*.5f-50;
            var flip=new Rect(photo.center.x-63,turnY-18,126,37);
            if(e.type==EventType.MouseDown && e.button==0 && !arrows &&
                (!fittingHand || !flip.Contains(e.mousePosition)) && photo.Contains(e.mousePosition))
            {draggingLook=true; e.Use();}
            else if(draggingLook && e.type==EventType.MouseDrag)
            {TurnFitting(-e.delta.x*.65f,true,e.delta.y*.38f); e.Use();}
            else if(draggingLook && e.rawType==EventType.MouseUp) draggingLook=false;
            if(Button(photo.x+7,turnY-20,39,41,"‹")) TurnFitting(25,false);
            if(Button(photo.xMax-46,turnY-20,39,41,"›")) TurnFitting(-25,false);
            if(fittingHand && Button(flip.x,flip.y,flip.width,flip.height,"Wenden")) PresentGrip(!InnerGrip);
            if(MenuButton(x+32,y+573,123,40,"Figur","crew",!closeup && !fittingHand)) FittingLens(0);
            if(Button(x+162,y+573,123,40,"Gesicht",closeup)) FittingLens(1);
            if(MenuButton(x+292,y+573,124,40,"Hand","tool",fittingHand)) FittingLens(2);
            if(fittingHand)
            {
                if(Button(x+32,y+621,46,39,"‹")) TryTool(toolPreview<0?ToolNames.Length-1:toolPreview-1);
                Write(x+85,y+622,278,36,toolPreview<0?"Ohne Werkzeug":ToolNames[toolPreview],quiet);
                if(Button(x+370,y+621,46,39,"›")) TryTool(toolPreview==ToolNames.Length-1?-1:toolPreview+1);
            }
            else
            {
                if(Button(x+32,y+621,188,39,"Stehen",!walkingPreview)) walkingPreview=false;
                if(MenuButton(x+228,y+621,188,39,"Gehen","boot",walkingPreview)) walkingPreview=true;
            }

            float left=x+448;
            DrawCast(left,y+80);
            int hat=fitting.Hat;
            int count=Stage>=6?WorkerLook.HatNames.Length:BeeHat;
            Write(left,y+200,163,40,"Kopf   "+(hat+1)+" / "+count,hudTitle);
            if(Button(left+174,y+200,43,40,"‹")) hat=(hat+count-1)%count;
            if(Button(left+441,y+200,43,40,"›")) hat=(hat+1)%count;
            Write(left+221,y+202,216,36,WorkerLook.HatNames[hat],quiet);
            if(Stage>=6 && hat>=BeeHat) Write(left,y+244,484,24,HonourGoal(hat),small);
            int coat=Swatches(left,y+270,"Arbeitsjacke",WorkerLook.CoatNames,WorkerLook.Coats,fitting.Coat);
            int skin=Swatches(left,y+368,"Hautton",WorkerLook.SkinNames,WorkerLook.Skins,fitting.Skin);
            int hair=Swatches(left,y+466,"Haarfarbe",WorkerLook.HairNames,WorkerLook.Hairs,fitting.Hair);
            if(coat!=fitting.Coat || skin!=fitting.Skin || hair!=fitting.Hair || hat!=fitting.Hat)
                FitModel(new WorkerLook(fitting.Body,coat,skin,hair,hat));
            WaxInterface.Rule(new Rect(left,y+565,484,2));
            if(Button(left,y+591,173,54,"Zurück")) CloseWardrobe();
            if(CanWear(hat))
            {
                if(MenuButton(left+186,y+591,298,54,"Übernehmen","mark",true)) WearLook();
            }
            else
            {
                WaxInterface.Well(new Rect(left+186,y+591,298,54));
                Write(left+196,y+601,278,34,"Nur zur Anprobe",keycap);
            }
        }

        void CastPortrait(Rect area,int body)
        {
            if(!castFaces) castFaces=Resources.Load<Texture2D>("WaxInterface/Belegschaft");
            if(castFaces)
            {
                float span=1f/WorkerLook.Models.Length;
                GUI.DrawTextureWithTexCoords(area,castFaces,new Rect(body*span+.002f,.01f,span-.004f,.98f));
            }
            else Write(area.x,area.y,area.width,area.height,WorkerLook.Names[body],quiet);
        }

        void DrawCast(float x,float y)
        {
            int show=fitting.Body;
            for(int i=0;i<WorkerLook.Models.Length;i++)
            {
                var cell=new Rect(x+i*61,y+41,57,57);
                bool on=PadPointer.Button(cell);
                KeySoundAt(cell,on);
                if(on && i!=fitting.Body)
                {
                    if(fittingHand) FittingLens(0);
                    var next=i==localLook.Body
                        ?new WorkerLook(i,localLook.Coat,localLook.Skin,localLook.Hair,fitting.Hat)
                        :WorkerLook.Original(i,fitting.Hat);
                    FitModel(next);
                    show=i;
                }
                bool hover=cell.Contains(PadPointer.Position);
                if(hover) show=i;
                if(Event.current.type!=EventType.Repaint) continue;
                bool active=fitting.Body==i;
                GUI.DrawTexture(cell,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,
                    active?Gold:hover?Paper:new Color32(133,86,60,255),0,7);
                var inner=new Rect(cell.x+3,cell.y+3,51,51);
                CastPortrait(inner,i);
                if(active) Fill(new Rect(cell.x+16,cell.yMax+2,25,3),Gold);
            }
            Write(x,y,290,34,WorkerLook.Names[show]+"  ·  "+WorkerLook.Roles[show],hudTitle);
            var original=WorkerLook.Original(fitting.Body,fitting.Hat);
            var own=new WorkerLook(fitting.Body,localLook.Coat,localLook.Skin,localLook.Hair,fitting.Hat);
            bool mine=fitting.Equals(original) && !own.Equals(original);
            if(Button(x+307,y,177,34,mine?"Meine Farben":"Originalfarben"))
                FitModel(mine?own:original);
        }
        int Swatches(float x,float y,string label,string[] names,Color32[] colors,int selectedIndex)
        {
            Write(x,y,230,33,label,hudTitle);
            Write(x+231,y,253,33,names[selectedIndex],rightValue);
            for(int i=0;i<colors.Length;i++)
            {
                var hit=new Rect(x+i*61,y+37,57,44);
                bool chosen=i==selectedIndex;
                bool on=PadPointer.Button(hit);
                KeySoundAt(hit,on);
                if(on) selectedIndex=i;
                if(Event.current.type!=EventType.Repaint) continue;
                bool hover=hit.Contains(PadPointer.Position);
                var rim=chosen?Gold:hover?Muted:new Color32(119,79,55,255);
                GUI.DrawTexture(hit,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,rim,0,10);
                var cast=new Rect(hit.x+3,hit.y+3,hit.width-6,hit.height-6);
                GUI.DrawTexture(cast,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,colors[i],0,8);
                Fill(new Rect(hit.x+10,hit.y+6,hit.width-20,1),new Color(1,.90f,.66f,.52f));
                if(!chosen) continue;
                var stud=new Rect(hit.xMax-16,hit.yMax-16,12,12);
                GUI.DrawTexture(stud,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Dark,0,6);
                GUI.DrawTexture(new Rect(stud.x+3,stud.y+3,6,6),Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Gold,0,3);
            }
            return selectedIndex;
        }
    }
}
