using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool visualCheck,galleryCloseup,leanProof;
        // Optional QA pass. Measure the actual Windows fonts in each rendered
        // menu and report the first overflowing string at each layout position.
        static HashSet<int> measuredLabels;
        static GUIContent measureLabel;
        static void CheckPrintedLabel(float x,float y,float w,float h,string value,GUIStyle style)
        {
            if(Event.current.type!=EventType.Repaint || string.IsNullOrEmpty(value)) return;
            measureLabel.text=value;
            var size=style.CalcSize(measureLabel);
            if(style.wordWrap) size=new Vector2(w,style.CalcHeight(measureLabel,w));
            if(size.x<=w+1 && size.y<=h+1) return;
            int key=HashCode.Combine(Mathf.RoundToInt(x/20),Mathf.RoundToInt(y/20),w,h,style.fontSize);
            if(measuredLabels.Add(key))
                Debug.Log("WAX_TEXT "+w+"×"+h+" at "+x+","+y+" needs "+size+"   "+value.Replace('\n',' '));
        }
        // A hidden window has no presentable swap chain on Windows. The same URP camera
        // and IMGUI draw into this target during an explicitly requested offscreen check.
        RenderTexture proofTarget;
        int proofDraws;
        IDisposable proofGui;
        System.Reflection.MethodInfo openProof,closeProof;
        Event proofEvent;
        void DrawProof()
        {
            if(!proofTarget) return;
            SetProofTarget(Screen.width,Screen.height);
            rig.Eye.Render();
            if(page==Page.Wardrobe && fittingCamera) fittingCamera.Render();
            if(galleryCloseup && reelSign<=0) return;
            // A hidden player skips IMGUI repaint events as well as presentation. Use the
            // engine's IMGUI container to submit the exact same draw calls to the test RT.
            if(proofGui==null)
            {
                var type=typeof(GUIUtility);
                var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
                openProof=type.GetMethod("BeginContainer",flags);
                closeProof=type.GetMethod("EndContainer",flags);
                proofGui=(IDisposable)Activator.CreateInstance(type.Assembly.GetType("UnityEngine.ObjectGUIState"),true);
                proofEvent=new Event {type=EventType.Repaint,mousePosition=new Vector2(-1,-1)};
            }
            var old=RenderTexture.active;
            RenderTexture.active=proofTarget;
            GL.PushMatrix();
            GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
            openProof.Invoke(null,new object[]{proofGui});
            try
            {
                Event.current=proofEvent;
                GUI.skin=null;
                GUI.color=GUI.backgroundColor=GUI.contentColor=Color.white;
                GUI.matrix=Matrix4x4.identity;
                GUI.BeginGroup(new Rect(0,0,Screen.width,Screen.height));
                try
                {
                    if(reelSign>0) PrintReelSign(); else PaintWithPointer();
                    proofDraws++;
                }
                finally { GUI.EndGroup(); }
            }
            finally
            {
                closeProof.Invoke(null,null);
                GL.PopMatrix();
                RenderTexture.active=old;
            }
        }

        void OnDestroy()
        {
            FinishOpening();
            if(toolSector) Destroy(toolSector);
            CloseSpotify();
            ClosePhoto();
            ClearFolio();
            gamepad.Clear();
            proofGui?.Dispose();
            if(coverGlow) Destroy(coverGlow);
            if(proofTarget) { proofTarget.Release(); Destroy(proofTarget); }
        }

        void SetProofTarget(int width,int height)
        {
            if(proofTarget && proofTarget.width==width && proofTarget.height==height) return;
            if(proofTarget) { rig.Eye.targetTexture=null; proofTarget.Release(); Destroy(proofTarget); }
            proofTarget=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32) { name="Bildprüfung" };
            proofTarget.Create();
            rig.Eye.targetTexture=proofTarget;
        }

        IEnumerator RunVisualCheck(string[] args)
        {
            // Drain the iterator here so any failed frame capture also sets the process exit code.
            var sequences=new Stack<IEnumerator>();
            sequences.Push(VisualFrames(args));
            while(sequences.Count>0)
            {
                object wait=null;
                try
                {
                    var frames=sequences.Peek();
                    if(!frames.MoveNext()) { sequences.Pop(); continue; }
                    wait=frames.Current;
                    if(wait is IEnumerator nested && !(wait is CustomYieldInstruction))
                    { sequences.Push(nested); continue; }
                }
                catch(Exception e)
                {
                    Debug.LogError("WAX_VISUAL_FAIL | "+e);
                    while(sequences.Count>0) (sequences.Pop() as IDisposable)?.Dispose();
                    Application.Quit(8);
                    yield break;
                }
                yield return wait;
            }
            Application.Quit(0);
        }

        IEnumerator VisualFrames(string[] args)
        {
            if(Array.IndexOf(args,"-waxUiAudit")>=0)
            {
                measuredLabels=new HashSet<int>();
                measureLabel=new GUIContent();
            }
            if(Stage!=1 && Stage!=3 && Stage<4) throw new InvalidOperationException("Kein Bildtest für diesen Meilenstein.");
            VerifyShift(AudioListener.volume==0f,"Tonausgabe im Test aktiv.");
            int option=Array.IndexOf(args,"-waxVisualDir");
            string dir=option>=0 && option+1<args.Length ? Path.GetFullPath(args[option+1]) : Path.Combine(profile,"Bilder");
            Directory.CreateDirectory(dir);
            if(Screen.width!=1280 || Screen.height!=720 || Screen.fullScreen)
                Screen.SetResolution(1280,720,FullScreenMode.Windowed);
            leanProof=Array.IndexOf(args,"-waxLeanProof")>=0;
            if(Array.IndexOf(args,"-waxOffscreen")>=0)
            {
                SetProofTarget(1280,720);
                rig.Eye.Render();
            }
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=30;
            var endFrame=new WaitForEndOfFrame();
            float splashDeadline=Time.realtimeSinceStartup+10;
            while(!UnityEngine.Rendering.SplashScreen.isFinished && Time.realtimeSinceStartup<splashDeadline) yield return null;
            yield return new WaitForSecondsRealtime(1f);
            if(Screen.width!=1280 || Screen.height!=720 || !rig.Eye.isActiveAndEnabled)
                throw new InvalidOperationException("Kamera oder Bildformat ungültig: "+Screen.width+" × "+Screen.height);
            int titleInk=0, pink=0, varied=0;
            float titleDeadline=Time.realtimeSinceStartup+12;
            do
            {
                Color32[] titleFrame=null;
                yield return CaptureFrame(dir,"00-Titel.png",pixels=>titleFrame=pixels);
                var reference=titleFrame[680*1280+960];
                titleInk=0; varied=0; pink=0;
                for(int y=0;y<720;y++)
                for(int x=0;x<1280;x++)
                {
                    var p=titleFrame[y*1280+x];
                    if(x>62 && x<464 && y>526 && y<604 && p.r>188 && p.g>173 && p.b>135) titleInk++;
                    if(x<500) continue;
                    if(p.r>210 && p.b>205 && p.g<60) pink++;
                    if(PixelDistance(p,reference)>50) varied++;
                }
                if(titleInk>=400 && varied>=4000) break;
                yield return new WaitForSecondsRealtime(.25f);
            } while(Time.realtimeSinceStartup<titleDeadline);
            if(titleInk<400 || varied<4000 || pink>2000)
                throw new InvalidOperationException("Titel- oder Werkstattbild prüfen. Helle Titelpixel "+titleInk+", Szene "+varied+", Magenta "+pink+", GUI "+proofDraws);
            var report=new StringBuilder();
            if(proofTarget && proofDraws==0) throw new InvalidOperationException("Keine GUI im Bildtest.");
            report.AppendLine("WaxMaxing M"+Stage+" | "+Application.unityVersion+" | "+SystemInfo.graphicsDeviceName+" | 1280 × 720");
            report.AppendLine("Helle Pixel im Titelschriftzug: "+titleInk+". Werkstatt rechts, Pixel abweichend vom Referenzton: "+varied+". Magenta: "+pink+".");
            if(Stage>=4)
            {
                motionCheck=Array.IndexOf(args,"-waxMotionCheck")>=0;
                if(motionCheck) yield return MotionFrames(dir,report);
                if(Array.IndexOf(args,"-waxCareerCheck")>=0)
                    yield return CareerFrames(dir,report);
                if(Array.IndexOf(args,"-waxInterfaceCheck")>=0)
                    yield return InterfaceFrames(dir,report);
                if(Array.IndexOf(args,"-waxOpeningCheck")>=0) yield return OpeningFrames(dir,report);
                else if(Array.IndexOf(args,"-waxGoldCheck")>=0) yield return GoldFrames(dir,report);
                else if(Array.IndexOf(args,"-waxSpotifyCheck")>=0 || Array.IndexOf(args,"-waxSpotifyLiveCheck")>=0 ||
                    Array.IndexOf(args,"-waxSpotifyRemoteCheck")>=0 || Array.IndexOf(args,"-waxSpotifyFilmCheck")>=0)
                    yield return SpotifyFrames(dir,report,Array.IndexOf(args,"-waxSpotifyLiveCheck")>=0,
                        Array.IndexOf(args,"-waxSpotifyRemoteCheck")>=0,Array.IndexOf(args,"-waxSpotifyFilmCheck")>=0);
                else if(Array.IndexOf(args,"-waxPocketFilmCheck")>=0) yield return PocketFilm(dir,report);
                else if(Array.IndexOf(args,"-waxHandworkCheck")>=0) yield return HandworkCheck(dir,report);
                else if(Array.IndexOf(args,"-waxPortraitsCheck")>=0) yield return CastPortraits(dir,report);
                else if(Array.IndexOf(args,"-waxCastCheck")>=0) yield return CastCheck(dir,report);
                else if(Array.IndexOf(args,"-waxLichtFilmCheck")>=0) yield return LichtFilm(dir,report);
                else if(Array.IndexOf(args,"-waxCinemaCheck")>=0) yield return CinemaCheck(dir,report);
                else if(Array.IndexOf(args,"-waxOrbitCheck")>=0) yield return OrbitCheck(dir,report);
                else if(Array.IndexOf(args,"-waxRevierFilmCheck")>=0) yield return RevierFilm(dir,report);
                else if(Array.IndexOf(args,"-waxAtlasCheck")>=0) yield return AtlasCheck(dir,report);
                else if(Array.IndexOf(args,"-waxPocketHelpCheck")>=0) yield return PocketHelpCheck(dir,report);
                else if(Array.IndexOf(args,"-waxCleanHudCheck")>=0) yield return CompactCheck(dir,report);
                else if(Array.IndexOf(args,"-waxMotorCheck")>=0) yield return MotorFrames(dir,report);
                else if(Array.IndexOf(args,"-waxMotorFilmCheck")>=0) yield return MotorFilm(dir,report);
                else if(Array.IndexOf(args,"-waxMotorCampaignCheck")>=0) yield return FleetCampaign(dir,report);
                else if(Array.IndexOf(args,"-waxMotorAutoCheck")>=0) yield return FleetCampaign(dir,report,true);
                else if(Array.IndexOf(args,"-waxSignsCheck")>=0) yield return LetteringFrames(dir,report);
                else if(Array.IndexOf(args,"-waxAtelierCheck")>=0) yield return AtelierFrames(dir,report);
                else if(Array.IndexOf(args,"-waxExpressCheck")>=0) yield return ExpressFrames(dir,report);
                else if(Array.IndexOf(args,"-waxShoulderCheck")>=0) yield return ShoulderFrames(dir,report);
                else if(Array.IndexOf(args,"-waxRehearsalCheck")>=0) yield return RehearsalFrames(dir,report);
                else if(Array.IndexOf(args,"-waxFinaleCheck")>=0) yield return FinalePreviewFrames(dir,report);
                else if(Array.IndexOf(args,"-waxTrailCheck")>=0) yield return TrialFrames(dir,report);
                else if(Array.IndexOf(args,"-waxRideCheck")>=0) yield return RideFrames(dir,report);
                else if(Array.IndexOf(args,"-waxGamepadCheck")>=0) yield return GamepadFrames(dir,report);
                else if(Array.IndexOf(args,"-waxPressCheck")>=0) yield return PressFrames(dir,report);
                else if(Array.IndexOf(args,"-waxCupCheck")>=0) yield return CupFrames(dir,report);
                else if(Array.IndexOf(args,"-waxSurveyCheck")>=0) yield return SurveyFrames(dir,report);
                else if(Array.IndexOf(args,"-waxGuestMotionCheck")>=0) yield return GuestMotionFrames(report);
                else if(Array.IndexOf(args,"-waxJourneyCheck")>=0) yield return JourneyFrames(dir,report);
                else if(Array.IndexOf(args,"-waxInductionCheck")>=0)
                {
                    yield return StartQuarryCheck();
                    yield return CheckFirstRunTutorial(dir,report);
                }
                else if(Array.IndexOf(args,"-waxToolWheelCheck")>=0) yield return ToolWheelFrames(dir,report);
                else if(Array.IndexOf(args,"-waxJourneyFilmCheck")>=0) yield return JourneyFilm(dir,report);
                else if(Array.IndexOf(args,"-waxRollCheck")>=0) yield return RollFrames(dir,report);
                else if(Array.IndexOf(args,"-waxFirstCheck")>=0) yield return FirstPurchaseFrames(dir,report,Array.IndexOf(args,"-waxNoFan")>=0);
                else if(Array.IndexOf(args,"-waxExpertCheck")>=0) yield return ExpertFrames(dir,report);
                else if(Array.IndexOf(args,"-waxSaveSlotsCheck")>=0) yield return SaveSlotsFrames(dir,report);
                else if(Array.IndexOf(args,"-waxCompletionCheck")>=0) yield return CompletionFrames(dir,report);
                else if(Array.IndexOf(args,"-waxFeedbackCheck")>=0) yield return FeedbackFrames(dir,report);
                else if(Array.IndexOf(args,"-waxQuickSoloCheck")>=0) yield return QuickSoloFrames(dir,report);
                else if(Array.IndexOf(args,"-waxMasterCheck")>=0) yield return MasterFrames(dir,report);
                else if(Array.IndexOf(args,"-waxHonoursCheck")>=0) yield return HonoursFrames(dir,report);
                else if(Array.IndexOf(args,"-waxFractureCheck")>=0) yield return FractureFrames(dir,report);
                else if(Array.IndexOf(args,"-waxSunCheck")>=0) yield return SunFrames(dir,report);
                else if(Array.IndexOf(args,"-waxWireCheck")>=0) yield return WireFrames(dir,report);
                else if(Array.IndexOf(args,"-waxDriverCheck")>=0) yield return DriverFrames(dir,report,Array.IndexOf(args,"-waxPro")>=0);
                else if(Array.IndexOf(args,"-waxOpponentCheck")>=0) yield return OpponentFrames(dir,report);
                else if(Array.IndexOf(args,"-waxColleagueCheck")>=0) yield return ColleagueFrames(dir,report);
                else if(Array.IndexOf(args,"-waxMeltCheck")>=0) yield return MeltFrames(dir,report);
                else if(Array.IndexOf(args,"-waxSkateCheck")>=0) yield return SkateFrames(dir,report);
                else if(Array.IndexOf(args,"-waxFleetCheck")>=0) yield return FleetFrames(dir,report);
                else if(Array.IndexOf(args,"-waxRunnerCheck")>=0) yield return RunnerFrames(dir,report);
                else if(Array.IndexOf(args,"-waxStudioCheck")>=0) yield return StudioFrames(dir,report);
                else if(Array.IndexOf(args,"-waxPrimerCheck")>=0) yield return PrimerFrames(dir,report);
                else if(Array.IndexOf(args,"-waxHandbookCheck")>=0) yield return HandbookFrames(dir,report);
                else if(Array.IndexOf(args,"-waxPhotoCheck")>=0) yield return PhotoFrames(dir,report);
                else if(Array.IndexOf(args,"-waxBenchCheck")>=0) yield return BenchFrames(dir,report);
                else if(Array.IndexOf(args,"-waxFoleyCheck")>=0) yield return FoleyFrames(dir,report);
                else if(Array.IndexOf(args,"-waxSaveCheck")>=0) yield return SaveFrames(dir,report);
                else if(Array.IndexOf(args,"-waxWorkshopLessonsCheck")>=0) yield return RecordWorkshopLessons(dir,report);
                else if(Array.IndexOf(args,"-waxWickGuideCheck")>=0) yield return CheckWickGuide(dir,report);
                else if(Array.IndexOf(args,"-waxPlumbCheck")>=0)
                {
                    yield return StartQuarryCheck();
                    surface.Flush();
                    yield return TreasureFrames(dir,report);
                    EndSession();
                }
                else if(Array.IndexOf(args,"-waxFilmCheck")>=0) yield return ReelFrames(dir,report,Array.IndexOf(args,"-waxShortTake")>=0);
                else if(Array.IndexOf(args,"-waxRefinementCheck")>=0) yield return RefinementFrames(dir,report);
                else if(Array.IndexOf(args,"-waxArcadeCheck")>=0)
                {
                    yield return StartQuarryCheck();
                    yield return CasinoFrames(dir,report);
                    yield return WickFrames(dir,report);
                    yield return FindFrames(dir,report);
                }
                else if(Array.IndexOf(args,"-waxForgeCheck")>=0) yield return ForgeFrames(dir,report);
                else if(Array.IndexOf(args,"-waxQuarryCheck")>=0) yield return QuarryFrames(dir,report);
                else yield return AssetFrames(dir,report);
                VerifyShift(AudioListener.volume==0f,"Tonausgabe während der Prüfung aktiviert.");
                report.AppendLine("Testausgabe stumm · AudioListener 0 %");
                File.WriteAllText(Path.Combine(dir,"M"+Stage+"-Bildpruefung.txt"),report.ToString(),new UTF8Encoding(false));
                Debug.Log("WAX_VISUAL_PASS | "+dir+"\n"+report);
                yield break;
            }
            Vector3 workOrigin=Workshop.Spawn;
            if(Stage==3)
            {
                // Use the actual M3 acceptance route, which mines, smelts and buys through the host.
                shiftCheck=true;
                var route=ExerciseShift();
                while((!playing || CheckAccount.ToolTier<2) && route.MoveNext()) yield return route.Current;
                if(!playing || CheckAccount.ToolTier<2) throw new InvalidOperationException("Breite Schaufel nicht erwirtschaftet.");
                CheckDelivery();
                report.AppendLine("Werkzeuge im Prüfprofil regulär erworben nach "+checkCuts+" Abbauaktionen und "+checkDeposits+" Ablieferungen.");
                workOrigin=new Vector3(7,.08f,3);
                rig.ResetToDeck();
                var controller=rig.GetComponent<CharacterController>();
                controller.enabled=false; rig.transform.position=workOrigin; controller.enabled=true;
                noticeUntil=0;
                yield return new WaitForSecondsRealtime(.7f);
            }
            else StartOwner();
            if(!playing || !owner) throw new InvalidOperationException("Isolierte Soloschicht konnte nicht starten.");
            var id=net.LocalPlayerId;
            var account=economy.Get(id);
            for(int tool=1;tool<=2;tool++)
            {
                Equip(tool);
                string label=tool==1 ? "Schaber" : "Schaufel";
                float cx=workOrigin.x+(tool==1 ? -.32f : .54f);
                var center=new Vector3(cx,-.045f,workOrigin.z+1.80f);
                rig.Eye.transform.LookAt(center);
                yield return endFrame;
                Color32[] before=null;
                yield return CaptureFrame(dir,tool==1?"01-Schaber-vorher.png":"03-Schaufel-vorher.png",pixels=>before=pixels);
                if(tool==1) report.AppendLine(WaxExposure(before));
                int inventoryBefore=account.Inventory, revisionBefore=field.Revision;
                int maxChips=0, playingContacts=0;
                // Draw two parallel grooves through the normal local player command handler.
                for(int stroke=0;stroke<24;stroke++)
                {
                    float x=cx+(stroke%6-2.5f)*.095f;
                    float z=workOrigin.z+1.53f+((stroke/6)%2)*.26f;
                    rig.Eye.transform.LookAt(new Vector3(x,-.04f,z));
                    rig.Stroke();
                    Send(Act.Cut,tool);
                    if(Stage==3) CheckTimeStep();
                    yield return endFrame;
                    int chips=0;
                    foreach(var fx in surface.GetComponentsInChildren<ParticleSystem>()) chips+=fx.particleCount;
                    maxChips=Math.Max(maxChips,chips);
                    foreach(var source in surface.GetComponentsInChildren<AudioSource>())
                        if(source.isPlaying && source.clip && source.clip.name.StartsWith("Wachskontakt",StringComparison.Ordinal))
                        { playingContacts++; break; }
                    yield return new WaitForSecondsRealtime(.14f);
                }
                rig.Eye.transform.LookAt(center);
                surface.Flush();
                yield return new WaitForSecondsRealtime(.7f);
                yield return endFrame;
                Color32[] after=null;
                yield return CaptureFrame(dir,tool==1?"02-Schaber-nachher.png":"04-Schaufel-nachher.png",pixels=>after=pixels);
                int changed=0, compared=0;
                // Mid-screen wax region excludes both HUD panels, tool hand and first-work prompt.
                for(int y=310;y<510;y++)
                for(int x=425;x<855;x++)
                {
                    int index=y*1280+x;
                    if(PixelDistance(before[index],after[index])>=12) changed++;
                    compared++;
                }
                int milliWu=account.Inventory-inventoryBefore, revisions=field.Revision-revisionBefore;
                report.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0}: {1:F3} WU, {2} bestätigte Schnitte, {3} von {4} Prüfpixeln verändert (RGB-Summe >= 12).",
                    label,milliWu/1000d,revisions,changed,compared));
                report.AppendLine("Kontaktspäne gleichzeitig: "+maxChips+". Frames mit spielender Kontaktstimme: "+playingContacts+" / 24.");
                if(milliWu<=0 || revisions<12 || changed<100 || maxChips==0)
                    throw new InvalidOperationException(report.ToString());
            }
            File.WriteAllText(Path.Combine(dir,"M"+Stage+"-Bildpruefung.txt"),report.ToString(),new UTF8Encoding(false));
            Debug.Log("WAX_VISUAL_PASS | "+dir+"\n"+report);
        }

        IEnumerator AssetFrames(string dir,StringBuilder report)
        {
            // A fresh in-memory gallery drives the render components directly. Inventory, hosted
            // leases and normal progression take no part in the asset comparison.
            SetWorld(motionCheck || field.Dunes?NewField(1):field,new Economy(net.LocalPlayerId,Stage));
            playing=true; owner=false;
            SetPage(Page.Game); rig.Overview(false); rig.ResetToDeck();
            var camera=rig.Eye.transform;
            var anchor=new Vector3(7,.08f,3);
            var body=rig.GetComponent<CharacterController>(); body.enabled=false;
            rig.transform.position=anchor; Equip(1);
            var hit=new Vector3(anchor.x-.32f,-.045f,anchor.z+1.8f);
            camera.LookAt(hit);
            Color32[] waxBefore=null;
            yield return CaptureFrame(dir,"01-Schaber-vorher.png",p=>waxBefore=p);
            report.AppendLine(WaxExposure(waxBefore));
            int removed=0,rev=field.Revision,peak=0;
            for(int s=0;s<28;s++)
            {
                var target=new Vector3(hit.x+(s%7-3)*.075f,-.045f,hit.z+((s/7)%2)*.22f);
                Vector3 origin=camera.position,aim=(target-origin).normalized;
                var cut=field.Cut(origin.x,origin.y,origin.z,aim.x,aim.y,aim.z,1,180);
                removed+=cut.MilliWu; surface.Feedback(cut,1);
                foreach(var fx in surface.GetComponentsInChildren<ParticleSystem>()) peak=Mathf.Max(peak,fx.particleCount);
                yield return null;
            }
            surface.Flush();
            yield return GalleryFrame(dir,"02-Schnitt-und-Spaene.png",report);
            yield return new WaitForSecondsRealtime(.62f);
            Color32[] waxAfter=null;
            yield return CaptureFrame(dir,"03-Schnitt-gesetzt.png",p=>waxAfter=p);
            int changed=0;
            for(int y=302;y<502;y++) for(int x=425;x<855;x++)
                if(PixelDistance(waxBefore[y*1280+x],waxAfter[y*1280+x])>=12) changed++;
            report.AppendLine("Vergleichsposition M3, Handschaber. "+removed+" milliWU, "+(field.Revision-rev)+" Schnitte, "+changed+" veränderte Pixel, mindestens "+peak+" aktive Partikel.");
            if(removed==0 || changed<100 || peak==0) throw new InvalidOperationException("Wachsschnitt unbestätigt.");
            var furnace=Workshop.Furnace; var terminal=Workshop.Terminal;
            galleryCloseup=true;
            camera.position=new Vector3(3.4f,1.72f,.65f); camera.LookAt((furnace+terminal)*.5f+Vector3.up*1.04f);
            Equip(0); yield return GalleryFrame(dir,"04-Werkstattfront.png",report);
            camera.position=furnace+new Vector3(1.32f,1.03f,2.35f); camera.LookAt(furnace+Vector3.up*.36f);
            Equip(4); yield return GalleryFrame(dir,"05-Ofen-Heissklinge.png",report);
            camera.position=terminal+new Vector3(-.92f,.96f,1.62f); camera.LookAt(terminal+Vector3.up*.35f);
            Equip(3); yield return GalleryFrame(dir,"06-Terminal-Feuerzeug.png",report);

            // Excavate a real shallow cavity and reveal the production cassette with its density test.
            var find=digSite.Find(1); var fp=new Vector3(find.Position.X,find.Position.Y,find.Position.Z);
            for(int ix=-2;ix<=2;ix++) for(int iz=-2;iz<=2;iz++)
            {
                float x=fp.x+ix*.25f,z=fp.z+iz*.25f;
                for(int j=0;j<3;j++) field.Cut(x,.40f,z,0,-1,0,0,1200);
            }
            surface.Flush(); digView.Refresh(economy.Found);
            if(!digSite.FindExposed(1)) throw new InvalidOperationException("Prüfkassette weiterhin im Wachs.");
            var padPos=new Vector3(fp.x+1,0,fp.z+.03f);
            digView.SetPad(0,true,padPos,Vector3.up,1,.67f);
            yield return new WaitForEndOfFrame();
            var motor=digView.transform.Find("Thermopresse 1/Motoraufnahme");
            if(!motor) throw new InvalidOperationException("Modellierte Padmotoraufnahme fehlt.");
            var motorParts=motor.GetComponentsInChildren<MeshRenderer>();
            if(motorParts.Length==0) throw new InvalidOperationException("Padmotor ohne Geometrie.");
            var motorBounds=motorParts[0].bounds;
            foreach(var part in motorParts) motorBounds.Encapsulate(part.bounds);
            if(Mathf.Abs(motorBounds.center.x-padPos.x)>.04f || Mathf.Abs(motorBounds.center.z-padPos.z)>.04f ||
                Mathf.Abs(motorBounds.min.y-padPos.y-.145f)>.025f)
                throw new InvalidOperationException("Padmotor liegt außerhalb des Sitzes: "+motorBounds+" statt "+padPos);
            camera.position=fp+new Vector3(1.15f,1.27f,-1.53f);
            camera.LookAt((fp+padPos)*.5f); Equip(2);
            yield return GalleryFrame(dir,"07-Pad-Fundkassette-Schaufel.png",report);
            if(motionCheck) yield return WorldEffectFrames(dir,report,fp,padPos);
            var actor=new GameObject("Modellprüfung Schichtmeister").transform;
            actor.position=new Vector3(4.55f,.01f,-1.58f); actor.rotation=Quaternion.Euler(0,-24,0);
            var grip=WorkerToolModels.BuildAvatar(site,actor);
            WorkerToolModels.AttachTool(site,grip,4); WorkerRig.SetBackpack(site,actor,true,true);
            camera.position=actor.position+new Vector3(-1.75f,1.42f,2.25f); camera.LookAt(actor.position+Vector3.up*.9f);
            Equip(5); yield return GalleryFrame(dir,"08-Schichtmeister-Schmelzlanze.png",report);
            camera.position=actor.position+new Vector3(1.12f,1.5f,-1.46f); camera.LookAt(actor.position+Vector3.up*1.04f);
            Equip(1); yield return GalleryFrame(dir,"09-Druckluftrucksack.png",report);
            Destroy(actor.gameObject);
            float run=Mathf.Min(field.ZeroRow*WaxField.Cell*2.45f,field.Depth*WaxField.Cell-3);
            float rampZ=run*.75f;
            if(!Physics.Raycast(new Vector3(-1.45f,1,rampZ),Vector3.down,out var rampHit,20,1<<8) ||
               Mathf.Abs(rampHit.point.y+field.ZeroRow*WaxField.Cell*.75f)>.08f || rampHit.normal.y<.8f)
                throw new InvalidOperationException("Westliche Wartungsrampe ohne tragende Fläche.");
            camera.position=new Vector3(-1.55f,-2.7f,10.55f); camera.LookAt(new Vector3(-1.25f,-6.4f,17.5f));
            yield return GalleryFrame(dir,"10-Westliche-Wartungsrampe.png",report);
            body.enabled=false; rig.transform.position=rampHit.point+Vector3.up*.12f; body.enabled=true;
            for(int i=0;i<660 && rig.transform.position.z>1.1f;i++) body.Move(new Vector3(0,-.009f,-.075f));
            var returned=rig.transform.position;
            if(returned.z>1.3f || returned.y<-.65f) throw new InvalidOperationException("Rückweg über die Wartungsrampe blockiert: "+returned);
            report.AppendLine("Tragende Rampenfläche bei "+rampHit.point+"; kontrollierter Fußaufstieg bis "+returned+".");
            if(Stage>=5) yield return FinaleFrames(dir,report);
            report.AppendLine("Galerie mit sechs Werkzeugen, Schichtmeister, Jetpack, Pad und tatsächlich freigelegter Probenkassette. In-Memory-Ausstattung ausschließlich im Bildtest.");
            playing=false; galleryCloseup=false;
        }

        IEnumerator FinaleFrames(string dir,StringBuilder report)
        {
            var camera=rig.Eye.transform;
            var hand=camera.Find("Werkzeughand"); if(hand) hand.gameObject.SetActive(false);
            var controller=rig.GetComponent<CharacterController>(); controller.enabled=false;
            digView.Refresh(economy.Found,true);
            if(digSite.Survey(true).Revealed || digView.transform.Find("Bergungsschiff"))
                throw new InvalidOperationException("Schiff sichtbar vor einer Tiefenfreilegung.");
            camera.position=new Vector3(-1.35f,-10.35f,30.1f); camera.LookAt(new Vector3(3,-10.8f,28.3f));
            yield return GalleryFrame(dir,"11-Boden-vor-Freilegung.png",report);
            camera.position=new Vector3(7.4f,2.4f,19.5f); camera.LookAt(new Vector3(10,0,22));
            yield return GalleryFrame(dir,"12-Oberflaeche-vor-Freilegung.png",report);
            // Prepare a saved/delta-compatible worker-height gallery, then uncover the hull through
            // the same hardness-gated cutting rays as a player arriving via the western landing.
            for(int i=0;i<30;i++)
                for(int level=0;level<5;level++) field.Cut(-.125f+i*.25f,-11.5f+level*.33f,29.625f,1,0,0,5,4200,3);
            var rp=digSite.RevealTarget;
            for(int i=0;i<25;i++)
                for(int level=0;level<5;level++) field.Cut(rp.X,-11.5f+level*.33f,29.625f-i*.25f,0,0,-1,5,4200,3);
            surface.Flush(); digView.Refresh(economy.Found,true);
            var ship=digView.transform.Find("Bergungsschiff");
            if(!digSite.Survey(true).Revealed || !ship || digSite.Survey(true).Ready)
                throw new InvalidOperationException("Sichtbarer Fund und Startfreigabe nicht getrennt.");
            yield return GalleryExcavation(0,0,100,24,16,124);
            yield return GalleryExcavation(24,0,100,56,16,124);
            yield return GalleryExcavation(24,0,76,56,48,100);
            surface.Flush(); digView.Refresh(economy.Found,true);
            if(!digSite.Survey(true).Ready) throw new InvalidOperationException("Geöffneter Startbereich bleibt gesperrt.");
            camera.position=new Vector3(6.75f,-4.70f,24.75f); camera.LookAt(ship.position+Vector3.up*.72f);
            yield return GalleryFrame(dir,"13-Star-Sparrow-freigelegt.png",report);
            var group=new List<GameObject>();
            for(int slot=0;slot<4;slot++)
            {
                var actor=new GameObject("Sammelplatz "+slot);
                actor.transform.position=digView.AssemblyPoint(slot); actor.transform.rotation=Quaternion.Euler(0,176-slot*8,0);
                var look=new WorkerLook(slot%2,slot,slot+1,slot+1);
                var grip=WorkerToolModels.BuildAvatar(site,actor.transform,look);
                actor.GetComponent<WorkerStride>().CrewPose(true,.095f-.012f*slot);
                WorkerToolModels.AttachTool(site,grip,slot); WorkerRig.SetBackpack(site,actor.transform,slot>1,false);
                group.Add(actor);
            }
            digView.BeginLaunch();
            if(motionCheck) yield return LaunchEffectFrames(dir,report);
            SetGalleryCamera(.09f);
            yield return GalleryFrame(dir,"14-Versammelte-Schicht.png",report);
            SetGalleryCamera(.48f);
            yield return GalleryFrame(dir,"15-Zuendung.png",report);
            SetGalleryCamera(.90f);
            yield return GalleryFrame(dir,"16-Start.png",report);
            if(motionCheck)
            {
                SetGalleryCamera(1);
                bool before=galleryCloseup; galleryCloseup=false;
                SetPage(Page.Finished);
                yield return CaptureSequence(Path.Combine(dir,"Schichtabschluss"),24,(i,t)=>finishedAt=Time.unscaledTime-t*1.05f);
                SetPage(Page.Game); galleryCloseup=before;
            }
            digView.EndLaunch(); var home=ship.position;
            digView.BeginLaunch(); SetGalleryCamera(1); digView.EndLaunch();
            if((ship.position-home).sqrMagnitude>.0001f) throw new InvalidOperationException("Wiederholter Start verändert den Liegeplatz.");
            foreach(var actor in group) Destroy(actor);
            report.AppendLine("Sechs Finale-Bilder. Keine Schiffsinstanz vor dem Durchbruch, sichtbarer Fund bei legalem Tiefenstich, drei freigeräumte Zonen, vier Sammelpositionen, Abheben und Rückkehr nach Wiederholung.");
        }
        void SetGalleryCamera(float t)
        {
            digView.LaunchCamera(t,out var pos,out var target);
            rig.Eye.transform.position=pos; rig.Eye.transform.LookAt(target);
        }
        IEnumerator GalleryExcavation(int x0,int y0,int z0,int x1,int y1,int z1)
        {
            var ids=new List<int>(256);
            for(int z=z0;z<z1;z++)
            {
                for(int y=y0;y<y1;y++) for(int x=x0;x<x1;x++)
                {
                    if(field.GetDensity(x,y,z)==0) continue;
                    ids.Add((z*field.Height+y)*field.Width+x);
                    if(ids.Count==256) ApplyGalleryCells(ids);
                }
                if(z%4==0) yield return null;
            }
            if(ids.Count>0) ApplyGalleryCells(ids);
        }
        void ApplyGalleryCells(List<int> ids)
        {
            using(var stream=new MemoryStream()) using(var writer=new BinaryWriter(stream))
            {
                writer.Write(field.Dunes?0x32444d57:0x31444d57); writer.Write(field.Seed); writer.Write(field.Revision+1); writer.Write(ids.Count);
                foreach(int id in ids) { writer.Write(id); writer.Write((byte)0); writer.Write(0f); }
                if(!field.ApplyDelta(stream.ToArray())) throw new InvalidOperationException("Ungültiger Galerie-Zonenausschnitt.");
            }
            ids.Clear();
        }

        IEnumerator GalleryFrame(string dir,string name,StringBuilder report)
        {
            if(playing && rig.Switching) { rig.AdvanceHands(.2f); rig.AdvanceHands(.2f); }
            yield return new WaitForEndOfFrame();
            Color32[] frame=null;
            yield return CaptureFrame(dir,name,p=>frame=p);
            int magenta=0,variety=0;
            var reference=frame[420*1280+700];
            for(int y=140;y<610;y+=2) for(int x=320;x<1100;x+=2)
            {
                var p=frame[y*1280+x];
                if(p.r>210 && p.b>205 && p.g<60) magenta++;
                if(PixelDistance(p,reference)>38) variety++;
            }
            report.AppendLine(name+" · abweichende Stichproben "+variety+", Fehlerfarbe "+magenta);
            if(variety<900 || magenta>220) throw new InvalidOperationException("Fehlerhafte Szene in "+name);
        }

        static int PixelDistance(Color32 a,Color32 b)
        {
            return Math.Abs(a.r-b.r)+Math.Abs(a.g-b.g)+Math.Abs(a.b-b.b);
        }

        static string WaxExposure(Color32[] frame)
        {
            int red=0, green=0, blue=0, clipped=0, count=0;
            for(int y=390;y<470;y++)
            for(int x=600;x<800;x++)
            {
                var p=frame[y*1280+x];
                red+=p.r; green+=p.g; blue+=p.b; count++;
                if(p.r>=252 || p.g>=252 || p.b>=252) clipped++;
            }
            return string.Format(CultureInfo.InvariantCulture,
                "Oberfläche vor Abtrag: mittleres RGB {0:F0}/{1:F0}/{2:F0}, {3:F1}% Pixel mit Farbkanal >= 252.",
                (double)red/count,(double)green/count,(double)blue/count,100d*clipped/count);
        }

        IEnumerator CaptureFrame(string directory,string name,Action<Color32[]> read)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            // Screen.SetResolution can trigger a real presentation after LateUpdate
            // on Windows even for SW_HIDE. Submit the complete frame after that pass.
            if(proofTarget) DrawProof();
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            var previous=RenderTexture.active;
            try
            {
                RenderTexture.active=proofTarget;
                frame.ReadPixels(new Rect(0,0,frame.width,frame.height),0,0,false);
                File.WriteAllBytes(Path.Combine(directory,name),frame.EncodeToPNG());
                read(frame.GetPixels32());
            }
            finally
            {
                RenderTexture.active=previous; Destroy(frame);
            }
        }
    }
}
