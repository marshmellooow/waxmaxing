using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        void CheckBars(bool letterbox)
        {
            var old=RenderTexture.active;
            int width=proofTarget.width,height=proofTarget.height;
            var edge=new Texture2D(1,height,TextureFormat.RGB24,false);
            try
            {
                RenderTexture.active=proofTarget;
                edge.ReadPixels(new Rect(width/2+1,0,1,height),0,0,false);
                var strip=edge.GetPixels32();
                int dark=0;
                for(int y=0;y<height/4;y++)
                {
                    var top=strip[height-y-1];
                    var bottom=strip[y];
                    if(top.r+top.g+top.b>=9 || bottom.r+bottom.g+bottom.b>=9) break;
                    dark++;
                }
                float target=letterbox?height*BarFraction((float)width/height)*Mathf.SmoothStep(0,1,curtain/CurtainTime):0;
                VerifyShift(Mathf.Abs(dark-target)<4,"Kinobalken "+width+" × "+height+" / "+dark+" erwartet "+target+
                    " oben "+strip[height-1]+" unten "+strip[0]+" Kamera "+watching);
            }
            finally {RenderTexture.active=old;Destroy(edge);}
        }

        IEnumerator CinemaFormats(string dir,StringBuilder report)
        {
            VerifyShift(visualCheck && proofTarget && !Screen.fullScreen,"Nur das versteckte Testfenster skalieren");
            int width=Screen.width,height=Screen.height;
            var lights=new[]{new Vector3(0,.255f,-.017f),new Vector3(-.089f,.16f,.018f),new Vector3(.087f,.195f,.027f)};
            try
            {
                RestoreSkyView();
                site.SampleDay=100;
                foreach(var size in new[]{new Vector2Int(1024,768),new Vector2Int(1680,720),new Vector2Int(1280,720)})
                {
                    Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                    yield return WaitForSkillFrameSize(size.x,size.y);
                    subject=IdleShot.Samples;shotAge=4;shotDuration=8;
                    // Resizing can trigger a real presentation after LateUpdate
                    // in the hidden player. Capture the full render and UI pass.
                    yield return null;
                    yield return CaptureFrame(dir,"Format-"+size.x+".png",_=>CheckBars(true));
                    float aspect=(float)size.x/size.y,margin=BarFraction(aspect);
                    VerifyShift(Mathf.Abs(rig.Eye.aspect-aspect)<.005f,"Projektionsformat "+size);
                    foreach(var tip in lights)
                    {
                        var light=rig.Eye.WorldToViewportPoint(site.BenchLights.position+tip);
                        VerifyShift(light.y>margin && light.y<1-margin && light.x>.04f && light.x<.96f && light.z>0,
                            "Flamme hinter dem Kinobalken "+light+" / "+size);
                    }

                }
                report.AppendLine("Kinobalken im Bild gemessen. 1024 × 768, 1680 × 720 und 1280 × 720. Alle drei Werkbankflammen im Ausschnitt.");
            }
            finally
            {
                if(Screen.width!=width || Screen.height!=height) Screen.SetResolution(width,height,FullScreenMode.Windowed);
            }
            yield return WaitForSkillFrameSize(width,height);
        }

        IEnumerator CheckCandleLenses(string dir,StringBuilder report)
        {
            var end=new WaitForEndOfFrame();
            var card=new WaxMaxing.Domain.BeaconDesign(0x467cffff8543UL).Dye(4,1,3,1);
            site.Stamp(2,card);
            try
            {
                for(int i=0;i<WaxMaxing.Domain.BeaconDesign.Count;i++)
                {
                    var column=site.Tower(i);
                    for(int j=0;j<2;j++)
                    {
                        RestoreSkyView();
                        towerShot=i;
                        subject=j==0?IdleShot.Beacon:IdleShot.Wick;
                        sweep=i%2==0?1:-1;shotDuration=9;
                        CheckSkyView();
                        for(int k=0;k<3;k++)
                        {
                            shotAge=.55f+3.95f*k;
                            yield return null;
                            yield return end;
                            var flame=rig.Eye.WorldToViewportPoint(column.TransformPoint(new Vector3(.26f,16.35f,.096f)));
                            VerifyShift(flame.x>.3f && flame.x<.7f && flame.y<1-BarFraction(rig.Eye.aspect) &&
                                flame.y>.5f && flame.z>0,"Flammenspitze "+i+" / "+subject+" / "+k+" · "+flame);
                            if(k==1) SavePortrait(proofTarget,Path.Combine(dir,"Tal-"+i+"-"+j+".png"));
                        }
                    }
                }
                report.AppendLine("Alle sechs Tallichter aus der Nähe und in ganzer Höhe. 36 Bildausschnitte mit freier Flammenspitze. Eigener Guss an Position 3.");
            }
            finally
            {
                RestoreSkyView();
                site.Stamp(2,economy.Lantern(2));
            }
        }

        IEnumerator CinemaCheck(string dir,StringBuilder report)
        {
            yield return StartQuarryCheck();
            VerifyShift(visualCheck && proofTarget && AudioListener.volume==0,"Stummes Kinoprofil");
            var oldStep=Time.captureDeltaTime;
            var original=localLook;
            var end=new WaitForEndOfFrame();
            try
            {
                Time.captureDeltaTime=1f/30;
                SetCameraMark(12,4,7);
                for(int i=0;i<20;i++) { yield return null; WalkSample(default,default); }
                yield return end;
                var origin=rig.transform.position;
                var playerAim=PlayAim;
                var eye=rig.Eye;
                var hand=eye.transform.Find("Werkzeughand");
                float fov=eye.fieldOfView;
                VerifyShift(CanFilm && idleDelay==60,"Kamera am Start");
                int revision=field.Revision;
                int funds=economy.Get(net.LocalPlayerId).Inventory;
                SetPage(Page.Settings);settingsTab=3;settingsScroll=Vector2.zero;back=Page.Pause;
                yield return GalleryFrame(dir,"00-Spielansicht.png",report);
                VerifyShift(shoulderView && ShiftPrefs.GetInt("view.shoulder")==1,"Schulterkamera im Menü");
                yield return PadClick(908,240);
                VerifyShift(!shoulderView && ShiftPrefs.GetInt("view.shoulder")==0,"Kamerataste im Menü aus");
                yield return PadClick(908,240);
                VerifyShift(shoulderView && ShiftPrefs.GetInt("view.shoulder")==1,"Kamerataste im Menü ein");
                yield return PadClick(634,544);
                VerifyShift(idleDelay==0 && ShiftPrefs.GetInt(IdleKey,-1)==0,"AFK aus");
                yield return GalleryFrame(dir,"00-Vorschauhilfe.png",report);
                yield return PadClick(906,544);
                VerifyShift(idleDelay==120,"AFK lang");
                yield return PadClick(726,544);
                VerifyShift(idleDelay==30,"AFK kurz");
                yield return PadClick(819,544);
                VerifyShift(idleDelay==60,"AFK Standard");
                director=new System.Random(140124);
                yield return PadClick(514,544);
                VerifyShift(page==Page.Game && watching,"Kinovorschau");
                StepCinema(.46f,false,false);
                yield return GalleryFrame(dir,"01-Vorhang.png",report);
                CheckBars(true);
                VerifyShift(StepCinema(.01f,true,false) && !watching,"Abbruch während der Blende");
                gamepad.Clear();
                idleDelay=0;
                StepCinema(360,false,false);
                VerifyShift(!watching,"Deaktiviert");
                ReadCinemaChoice();
                StepCinema(59.95f,false,false);
                VerifyShift(!watching,"Zeitgrenze");
                StepCinema(.1f,true,false);
                VerifyShift(!watching && cinemaWait==0,"Eingabe unterbricht Leerlauf");
                StepCinema(60,false,false);
                StepCinema(1,false,false);
                VerifyShift(Filming,"Automatischer Start");
                showFps=true;
                var seen=new System.Collections.Generic.HashSet<IdleShot>();
                bool earlyLight=false;
                for(int n=0;n<AllShots.Length;n++)
                {
                    if(n!=0) StepCinema(shotDuration-shotAge+.004f,false,false);
                    VerifyShift(seen.Add(subject),"Doppeltes Motiv "+subject+" nach "+n);
                    if(n<2 && subject==IdleShot.Samples) earlyLight=true;
                    site.SampleDay=n%2==0?100:568;
                    if(subject==IdleShot.Gondola)
                        VerifyShift(trackedSkip && trackedSkip.position.x>-7 && trackedSkip.position.z>6 &&
                            trackedSkip.position.z<36,"Gondel vor den Pfeilern");
                    Vector3 initial=default;
                    for(int j=0;j<3;j++)
                    {
                        shotAge=(.104f+.397f*j)*shotDuration;
                        yield return null;
                        yield return end;
                        CheckBars(true);
                        if(j==0) initial=eye.transform.position;
                        else if(j==2) VerifyShift(Vector3.Distance(initial,eye.transform.position)>.12f,
                            "Statische Kamerafahrt "+subject);
                        VerifyShift(Filming && eyeOffset && !hand.gameObject.activeInHierarchy &&
                            Quaternion.Angle(PlayAim,playerAim)<.04f,"Echte Blickrichtung "+subject);
                        using(var stream=new MemoryStream(PoseBytes()))
                        using(var reader=new BinaryReader(stream))
                            VerifyShift(Vector3.Angle(ReadPose(reader).Aim,playerAim*Vector3.forward)<.05f,"Netzpose "+subject);
                        SavePortrait(proofTarget,Path.Combine(dir,subject+"-"+j+".png"));
                    }
                }
                VerifyShift(earlyLight,"Kerzen am Anfang");
                var previous=subject;
                StepCinema(shotDuration,false,false);
                VerifyShift(subject!=previous,"Wiederholung am Schnitt");
                yield return CheckCandleLenses(dir,report);
                yield return CinemaFormats(dir,report);
                VerifyShift(StepCinema(.01f,true,true) && waitForWorkRelease,"Arbeitstaste weckt auf");
                ReadWorkKeys(true);
                VerifyShift(!rig.Working && !watching && !eyeOffset && Mathf.Abs(fov-eye.fieldOfView)<.001f &&
                    Quaternion.Angle(playerAim,eye.transform.rotation)<.04f,"Rückgabe der Kamera");
                StepCinema(.016f,true,true);
                VerifyShift(waitForWorkRelease,"Wiederholsperre");
                StepCinema(.016f,false,false);
                VerifyShift(!waitForWorkRelease,"Taste freigegeben");
                yield return CaptureFrame(dir,"02-Rueckkehr.png",_=>CheckBars(false));
                VerifyShift(nearVessel.Count==0 && !trackedSkip && site.Airship.gameObject.activeInHierarchy,
                    "Freie Sicht nach Luftaufnahme");
                VerifyShift(shoulderView && shoulderShown && !hand.gameObject.activeInHierarchy,"Zurück auf die Schulter");
                ToggleShoulder();
                StepCinema(62,false,false); StepCinema(1,false,false);
                shotAge=1.5f;
                yield return null;yield return end;
                VerifyShift(Filming && !hand.gameObject.activeInHierarchy,"Film aus der Ich-Sicht");
                StepCinema(.01f,true,false);
                VerifyShift(!shoulderShown && !shoulderView && hand.gameObject.activeInHierarchy &&
                    !eyeOffset && !watching && Vector3.Distance(origin,rig.transform.position)<.01f,"Ich-Sicht wiederhergestellt");
                StepCinema(62,false,false); StepCinema(1,false,false);
                yield return null;yield return end;
                SetPage(Page.Pause);
                StepCinema(130,false,false);
                VerifyShift(!watching && !eyeOffset && page==Page.Pause,"Keine AFK-Fahrt in der Pause");
                VerifyShift(field.Revision==revision && economy.Get(net.LocalPlayerId).Inventory==funds &&
                    AudioListener.volume==0,"Film löst keine Arbeit aus");
                report.AppendLine(seen.Count+" bewegte Motive mit Kinobalken. Keine zweite Spieleransicht. AFK nach 60 s, Abbruch, Eingabesperre, Netzpose, Rückkehr in beide Ansichten und alle Wartezeiten geprüft.");
            }
            finally
            {
                StopCinema();Time.captureDeltaTime=oldStep;site.SampleDay=null;
                gamepad.Clear();showFps=false;localLook=original;rig.SetLook(localLook);EndSession();
            }
        }
    }
}
