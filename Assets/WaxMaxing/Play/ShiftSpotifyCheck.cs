using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static SpotifyTrack ExampleWithCover()
        {
            // Exercise the same encoded-thumbnail path as Windows without saving a
            // real person's song or album artwork in screenshots or test logs.
            var source=Resources.Load<Texture2D>("WaxPrint/Wachssenke");
            var crop=RenderTexture.GetTemporary(192,192,0,RenderTextureFormat.ARGB32);
            var prior=RenderTexture.active;
            var image=new Texture2D(192,192,TextureFormat.RGB24,false);
            try
            {
                float width=source.height/(float)source.width;
                Graphics.Blit(source,crop,new Vector2(width,1),new Vector2((1-width)*.5f,0));
                RenderTexture.active=crop;
                image.ReadPixels(new Rect(0,0,192,192),0,0);
                var bytes=image.EncodeToPNG();
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                VerifyShift(SpotifyMediaSession.SupportedCover(bytes) && SpotifyMediaSession.SupportedCover(image.EncodeToJPG()),
                    "Gültige PNG- und JPEG-Cover akzeptieren");
#endif
                return new SpotifyTrack("Abendrot","Leni & das Werkstrio",bytes);
            }
            finally
            {
                RenderTexture.active=prior;RenderTexture.ReleaseTemporary(crop);Destroy(image);
            }
        }

        IEnumerator SpotifyTransition(SpotifySample sample,SpotifyNotice expected)
        {
            float old=spotifyCard.Changed;
            float deadline=Time.unscaledTime+2;
            do
            {
                ObserveSpotify(sample,Time.unscaledTimeAsDouble);
                yield return null;
            } while(spotifyCard.Changed==old && Time.unscaledTime<deadline);
            VerifyShift(spotifyCard.Changed>old && spotifyCard.Notice==expected,"Spotify-Wechsel "+expected);
        }

        IEnumerator CheckSpotifyLevel(bool lower)
        {
            float start=Time.unscaledTime,previous=radio.Voice.volume;
            float target=lower?0:radio.Volume;
            int steps=0;
            while(Time.unscaledTime-start<2.1f && !Mathf.Approximately(previous,target))
            {
                yield return null;
                var level=radio.Voice.volume;
                VerifyShift(lower?level<=previous+.0001f:level>=previous-.0001f,"Gleichmäßiger Radiopegel");
                if(Mathf.Abs(level-previous)>.0001f) steps++;
                previous=level;
            }
            VerifyShift(steps>=3 && Mathf.Approximately(previous,target) && radio.Voice.isPlaying && radio.Silent==lower,"Stufenlose Radioüberblendung "+steps);
            VerifyShift(!ShiftPrefs.HasKey("audio.music") && AudioListener.volume==0,"Testprofil und Listener unverändert");
        }

        IEnumerator SpotifyFrames(string dir,StringBuilder report,bool live,bool remote,bool film)
        {
            VerifyShift(proofTarget && TemporaryRadio && AudioListener.volume==0,"Spotify nur in stummer Bildprüfung");
            yield return StartQuarryCheck();
            teachPlayer=false;tutorialStep=TutorialStep.Skipped;
            noticeUntil=0;showFps=false;context="";sampledSteadyUi=false;
            surface.Flush();
            yield return new WaitForSecondsRealtime(.55f);
            VerifyShift(radio.Voice && radio.Voice.isPlaying && Mathf.Approximately(radio.Voice.volume,radio.Volume),"Radio beim Start");
            if(live || remote)
            {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                measuredLabels=null; // Never include private metadata in an overflow report.
                spotifyReader=new SpotifyReader(true);
                float until=Time.unscaledTime+14;
                if(remote)
                {
                    while(!spotifyReader.TitleWithoutLocalAudio && Time.unscaledTime<until) yield return null;
                    VerifyShift(spotifyReader.TitleWithoutLocalAudio,"Spotify-Fenster mit Titel ohne lokale Tonausgabe erwartet");
                    yield return new WaitForSecondsRealtime(1.6f);
                    VerifyShift(spotifyReader.TitleWithoutLocalAudio && !spotify.Playing && !spotifyCard.Active(Time.unscaledTime)
                        && !radio.FadeOutForSpotify && Mathf.Approximately(radio.Voice.volume,radio.Volume),"Fremdes Gerät bleibt ohne Einfluss");
                    ApplySpotifyOptions(false,false);
                    report.AppendLine("Spotify-Fenster mit Songtitel, lokal kein aktiver Stream. Keine Anzeige, voller Werksradiopegel.");
                    yield break;
                }
                while((!spotify.Playing || spotify.Track==null || !spotifyReader.HasLocalStream) && Time.unscaledTime<until) yield return null;
                VerifyShift(spotifyReader.HasLocalStream && spotify.Playing && spotify.Track!=null,"Keine lokale Spotify-Wiedergabe");
                yield return new WaitForSecondsRealtime(.93f);
                VerifyShift(!string.IsNullOrEmpty(spotifyCard.Title) && spotifyCard.Cover && radio.FadeOutForSpotify &&
                    radio.Silent && radio.Voice.isPlaying,"Titel, Cover oder Werksradio");
                report.AppendLine("Spotify lokal erkannt. Titel angezeigt, Audiostream aktiv, Radio bei 0 %. Windows-Mediensitzung "+
                    spotifyReader.HasMediaSession+", eingebettetes Cover "+(spotify.Track.Cover!=null)+". Keine Titeldaten gespeichert.");
                ApplySpotifyOptions(false,false);
                yield return CheckSpotifyLevel(false);
                VerifyShift(spotifyReader==null && spotifyCard.Track==null,"Leser anhalten und Anzeige freigeben");
#endif
                yield break;
            }
            var song=ExampleWithCover();
            var play=new SpotifySample(SpotifyState.Playing,song);
            var pause=new SpotifySample(SpotifyState.Paused);
            var next=new SpotifySample(SpotifyState.Playing,exampleSong);
            var stop=new SpotifySample(SpotifyState.Stopped);
            if(film)
            {
                yield return SpotifyFilm(dir,play,pause,next,stop);
                report.AppendLine("Spotify-Vorschau mit Beispieltiteln und stummer Werksradioüberblendung.");
                yield break;
            }
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            var otherDevice=SpotifyReader.Select(play,song,true,false);
            ObserveSpotify(otherDevice,Time.unscaledTimeAsDouble);
            yield return new WaitForSecondsRealtime(.42f);
            ObserveSpotify(otherDevice,Time.unscaledTimeAsDouble);
            VerifyShift(!spotify.Playing && spotifyCard.Track==null && !radio.FadeOutForSpotify,"Titel ohne lokalen Audiostream ignorieren");
#endif
            radio.SetVolume(.5f);
            yield return null;yield return null;
            float position=radio.Voice.time;
            yield return SpotifyTransition(play,SpotifyNotice.NowPlaying);
            yield return CheckSpotifyLevel(true);
            VerifyShift(spotifyCard.Cover.width==192 && radio.Volume==.5f && radio.Voice.time>position,"Cover, Regler und laufender Sender");
            yield return GalleryFrame(dir,"01-Now-Playing.png",report);
            float began=spotifyCard.Changed;
            ObserveSpotify(play,Time.unscaledTimeAsDouble);
            VerifyShift(spotifyCard.Changed==began,"Gleiches Lied doppelt angekündigt");
            yield return new WaitForSecondsRealtime(3.9f);
            VerifyShift(!spotifyCard.Active(Time.unscaledTime) && radio.Silent && radio.Voice.isPlaying,"Musik bleibt nach Ausblenden der Karte stumm");
            TuneRadio(1);
            yield return new WaitForSecondsRealtime(.45f);
            VerifyShift(radio.Silent && radio.Voice.isPlaying && radio.Station==1,"Auch der nächste Sender bleibt stumm");
            yield return SpotifyTransition(pause,SpotifyNotice.Paused);
            yield return CheckSpotifyLevel(false);
            VerifyShift(spotifyCard.Track==song,"Titel in Pause erhalten");
            yield return GalleryFrame(dir,"02-Paused.png",report);
            yield return SpotifyTransition(play,SpotifyNotice.Resumed);
            yield return CheckSpotifyLevel(true);
            yield return GalleryFrame(dir,"03-Resumed.png",report);
            yield return SpotifyTransition(next,SpotifyNotice.NowPlaying);
            yield return new WaitForSecondsRealtime(.4f);
            VerifyShift(spotifyCard.Cover.width==128 && spotifyCard.Track==exampleSong,"Schallplatte ohne Cover");
            yield return GalleryFrame(dir,"04-Neuer-Titel.png",report);
            VerifyShift(!spotifyCard.LastCover && radio.Silent,"Altes Cover freigegeben, kein Tonsprung beim Wechsel");
            radio.SetVolume(.28f);yield return null;
            VerifyShift(radio.Silent && radio.Volume==.28f,"Regler beim stummen Radio ändern");
            yield return SpotifyTransition(stop,SpotifyNotice.Stopped);
            yield return CheckSpotifyLevel(false);
            VerifyShift(Mathf.Approximately(radio.Voice.volume,.28f),"Zum neu gewählten Pegel zurückkehren");
            yield return GalleryFrame(dir,"05-Stopped.png",report);
            yield return new WaitForSecondsRealtime(2.95f);
            VerifyShift(!spotifyCard.Active(Time.unscaledTime),"Karte bleibt zu lange stehen");
            yield return GalleryFrame(dir,"06-Ausgeblendet.png",report);
            radio.SetVolume(.5f);yield return null;
            foreach(var size in new[]{new Vector2Int(1024,768),new Vector2Int(1920,1080),new Vector2Int(1280,720)})
            {
                Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                float timeout=Time.unscaledTime+4;
                while((Screen.width!=size.x || Screen.height!=size.y) && Time.unscaledTime<timeout) yield return null;
                VerifyShift(Screen.width==size.x && Screen.height==size.y,"Fenstergröße "+size);
                if(size.x==1280) break;
                spotifyCard.Clear();
                spotifyCard.Show(song,SpotifyNotice.NowPlaying,Time.unscaledTime);
                yield return new WaitForSecondsRealtime(.42f);
                yield return CaptureFrame(dir,"Format-"+size.x+".png",_=>{});
                VerifyShift(164+LineSize("NOW PLAYING",spotifyStatus)+38<SpotifyWidth && spotifyCard.Active(Time.unscaledTime),
                    "Platz für Status und Klanganzeige bei "+size);
            }
            spotifyCard.Clear();
            report.AppendLine("1024 × 768 und 1920 × 1080 geprüft. Ferne Wiedergabe ohne Anzeige oder Pegeländerung simuliert.");

            var longSong=new SpotifyTrack("Unter den goldnen Bäumen – Werkstattfassung mit großem Orchester",
                "Das Ensemble aus dem Kerzental und die Werkskapelle");
            sampledSteadyUi=true;
            yield return SpotifyTransition(new SpotifySample(SpotifyState.Playing,longSong),SpotifyNotice.NowPlaying);
            yield return CheckSpotifyLevel(true);
            Say("Wir haben die nächste Schicht im Revier freigelegt. Die Werkstatt ist wieder offen.");
            yield return GalleryFrame(dir,"07-Langer-Titel.png",report);
            VerifyShift(spotifyCard.Title.EndsWith("…") && spotifyCard.Artist.EndsWith("…") && spotifyCard.Top>55,"Lange Zeilen und Meldungsabstand");
            sampledSteadyUi=false;noticeUntil=0;
            SetPage(Page.Settings);settingsTab=1;settingsScroll=Vector2.zero;
            yield return ClickAt(new Vector2(921,539));
            VerifyShift(!lowerRadio && showSpotify && !radio.FadeOutForSpotify,"Automatik getrennt ausschalten");
            yield return CheckSpotifyLevel(false);
            yield return ClickAt(new Vector2(921,539));
            yield return ClickAt(new Vector2(921,489));
            VerifyShift(lowerRadio && !showSpotify && radio.FadeOutForSpotify && spotifyCard.Track==null,"Nur die Einblendung ausschalten");
            yield return ClickAt(new Vector2(921,539));
            VerifyShift(!showSpotify && !lowerRadio && !radio.FadeOutForSpotify,"Beide Optionen aus");
            yield return ClickAt(new Vector2(921,489));
            yield return ClickAt(new Vector2(921,539));
            VerifyShift(showSpotify && lowerRadio && ShiftPrefs.GetInt(SpotifyOverlayKey)==1 &&
                ShiftPrefs.GetInt(SpotifyRadioKey)==1,"Optionen im Testprofil");
            yield return ClickAt(new Vector2(670,489));
            gamepad.Clear();
            yield return new WaitForSecondsRealtime(.45f);
            VerifyShift(spotifyExample.Active(Time.unscaledTime) && !radio.FadeOutForSpotify,"Stumme Vorschau ohne Einfluss auf das Radio");
            yield return GalleryFrame(dir,"08-Ton.png",report);
            SetPage(Page.Game);OpenDeveloper();StartDeveloperTest();
            yield return new WaitUntil(()=>page!=Page.Loading);
            VerifyShift(developerTest && economy.IssueTestFleet(),"Testfahrzeug");
            OpenGarage();MotorFrame(false);PickMachine(0);
            MotorSend(MotorAction.Deploy,0,MotorCommand.Point(299,47));
            for(int i=0;i<20;i++) { TickWorkshop(100);MotorFrame(true); }
            RequestWheel();MotorSend(MotorAction.GoldLine,0,1);TickWorkshop(100);MotorFrame(true);
            noticeUntil=0;motorCameraHeight=float.NaN;
            VerifyShift(page==Page.Driving && economy.Motor(0).GateMs>0,"Goldspur aktivieren");
            yield return SpotifyTransition(play,SpotifyNotice.NowPlaying);
            yield return new WaitForSecondsRealtime(.48f);
            yield return GalleryFrame(dir,"09-Goldspur.png",report);
            VerifyShift(spotifyCard.Top>=141,"Goldspur nicht verdecken");
            queuedAward=new MilestoneNotice {Kind=Milestone.Pilot,Stage=2};
            yield return new WaitForSecondsRealtime(.8f);
            yield return GalleryFrame(dir,"10-Siegel-und-Musik.png",report);
            VerifyShift(activeAward.Kind==Milestone.Pilot && spotifyCard.Active(Time.unscaledTime) &&
                badgeClearance>=spotifyCard.Top+90,"Titel, Goldspur und Autopilot getrennt lesbar");
            ClearMilestones();
            VerifyShift(AudioListener.volume==0 && !ShiftPrefs.HasKey("audio.music"),"Einstellungen unverändert");
            report.AppendLine("Start, Pause, Fortsetzung, Wechsel, Stopp, Ausblenden, PNG/JPEG, Schallplatte, lange Titel, Tonmenü, Goldspur geprüft.");
            report.AppendLine("Werksradio 50 % → 0 % → 50 %. Senderwechsel bleibt stumm. Neuer Reglerstand bei Stopp 28 %. Gespeicherter Pegel unverändert.");
        }

        IEnumerator SpotifyFilm(string dir,SpotifySample play,SpotifySample pause,SpotifySample next,SpotifySample stop)
        {
            int rate=Time.captureFramerate;
            var frame=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                Time.captureFramerate=30;
                var end=new WaitForEndOfFrame();
                float start=Time.unscaledTime;
                using(var movie=new FileStream(Path.Combine(dir,"Spotify.mjpg"),FileMode.Create,FileAccess.Write,FileShare.None,131072))
                for(int n=0;n<378;n++)
                {
                    var sample=n<12?noSpotify:n<88?play:n<138?pause:n<188?play:n<235?next:stop;
                    ObserveSpotify(sample,Time.unscaledTimeAsDouble);
                    yield return end;
                    var prior=RenderTexture.active;
                    try
                    {
                        RenderTexture.active=proofTarget;
                        frame.ReadPixels(new Rect(0,0,1280,720),0,0,false);
                    }
                    finally { RenderTexture.active=prior; }
                    var bytes=frame.EncodeToJPG(98);
                    movie.Write(bytes,0,bytes.Length);
                    yield return null;
                }
                VerifyShift(Mathf.Abs(Time.unscaledTime-start-12.6f)<.15f && !spotifyCard.Active(Time.unscaledTime),
                    "Zeitverlauf und Ausblende im stummen Film");
            }
            finally { Destroy(frame);Time.captureFramerate=rate; }
        }
    }
}
