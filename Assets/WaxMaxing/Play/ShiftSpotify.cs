using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const string SpotifyOverlayKey="spotify.overlay",SpotifyRadioKey="spotify.duckRadio";
        const float SpotifyDuration=4.15f;
        readonly SpotifyCard spotifyCard=new SpotifyCard(),spotifyExample=new SpotifyCard();
        readonly SpotifyTrack exampleSong=new SpotifyTrack("Über den Dünen","Werkstrio");
        readonly SpotifySample noSpotify=new SpotifySample(SpotifyState.Missing);
        SpotifyPlayback spotify=new SpotifyPlayback();
        bool showSpotify,lowerRadio;
        bool spotifyWasInGame;
        SpotifyNotice pendingSong;
        double pendingSongAt;
        float spotifyTop;
        float SpotifyWidth=>Mathf.Min(332,canvasW-708);
        bool SpotifyInGame=>playing && (page==Page.Game || page==Page.Driving || page==Page.Pause || page==Page.TrailPause) &&
            photo==null && (Application.isFocused || visualCheck);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        SpotifyReader spotifyReader;
        SpotifySample lastSpotify;
        double lastSpotifyAt;
#endif

        void InitSpotify()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            ApplySpotifyOptions(ShiftPrefs.GetInt(SpotifyOverlayKey,1)!=0,ShiftPrefs.GetInt(SpotifyRadioKey,1)!=0);
#endif
        }

        void ApplySpotifyOptions(bool show,bool lower)
        {
            if(showSpotify && !show) { spotifyCard.Clear();spotifyExample.Clear();pendingSong=SpotifyNotice.None; }
            if(!showSpotify && show) spotifyWasInGame=false;
            showSpotify=show;lowerRadio=lower;
            if(radio) radio.FadeOutForSpotify=lower && spotify.Playing;
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(!show && !lower)
            {
                CloseSpotifyReader();
                spotify=new SpotifyPlayback();
            }
            else if(!TemporaryRadio && !Application.isBatchMode)
            {
                if(spotifyReader==null) spotifyReader=new SpotifyReader(show);
                else spotifyReader.Artwork=show;
            }
#endif
        }

        void CloseSpotifyReader()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            spotifyReader?.Dispose();
            spotifyReader=null;
            lastSpotify=null;
#endif
        }

        void CloseSpotify()
        {
            CloseSpotifyReader();
            spotifyCard.Clear();
            spotifyExample.Clear();
        }

        void SpotifyTick()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            if(spotifyReader==null) return;
            var sample=spotifyReader.Latest;
            double now=Time.unscaledTimeAsDouble;
            if(sample!=lastSpotify) { lastSpotify=sample; lastSpotifyAt=now; }
            // A stalled media broker must never leave the radio attenuated.
            ObserveSpotify(now-lastSpotifyAt>4?noSpotify:sample,now);
#endif
        }

        void ObserveSpotify(SpotifySample sample,double now)
        {
            var change=spotify.Observe(sample,now);
            if(radio) radio.FadeOutForSpotify=lowerRadio && spotify.Playing;
            bool inGame=SpotifyInGame;
            if(!playing)
            {
                spotifyWasInGame=false;pendingSong=SpotifyNotice.None;
                return;
            }
            if(!showSpotify || spotify.Track==null) return;
            if(!inGame)
            {
                // Keep only the most recent change while tabbed out or in menus.
                if(change!=SpotifyNotice.None) { pendingSong=change;pendingSongAt=now; }
                return;
            }
            if(change==SpotifyNotice.None && now-pendingSongAt<12) change=pendingSong;
            pendingSong=SpotifyNotice.None;
            if(!spotifyWasInGame && spotify.Playing) change=SpotifyNotice.NowPlaying;
            spotifyWasInGame=true;
            if(change!=SpotifyNotice.None) spotifyCard.Show(spotify.Track,change,(float)now);
            else if(spotifyCard.Track!=spotify.Track && spotifyCard.Active((float)now))
                spotifyCard.SetSong(spotify.Track,(float)now,true);
        }

        void SpotifyOptions()
        {
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            bool show=Toggle(258,"Spotify-Titel anzeigen",SpotifyOverlayKey,true);
            if(Button(301,258,157,42,"Vorschau"))
            {
                var song=show && spotify.Track!=null && spotify.State!=SpotifyState.Stopped?spotify.Track:exampleSong;
                bool paused=song!=exampleSong && spotify.State==SpotifyState.Paused;
                spotifyExample.Show(song,paused?SpotifyNotice.Paused:SpotifyNotice.NowPlaying,Time.unscaledTime);
            }
            bool lower=Toggle(301,"Werksradio bei Spotify ausblenden",SpotifyRadioKey,true);
            if(show!=showSpotify || lower!=lowerRadio) ApplySpotifyOptions(show,lower);
#endif
        }

        // The middle is usually clear. Respect wider goals, messages and the
        // vehicle's Goldspur directions, including at a 4:3 aspect ratio.
        void ReserveSongSpace(Rect r)
        {
            if(!showSpotify || r.y>=112 || r.xMax+10<(canvasW-SpotifyWidth)*.5f || r.x-10>(canvasW+SpotifyWidth)*.5f) return;
            spotifyTop=Mathf.Max(spotifyTop,r.yMax+10);
        }

        void DrawSpotify()
        {
            if(Event.current.type!=EventType.Repaint) return;
            float now=Time.unscaledTime;
            if(page==Page.Settings && settingsTab==1 && spotifyExample.Active(now))
                DrawSpotifyCard(spotifyExample,(canvasW+780)*.5f-367,(canvasH-632)*.5f+10,332,now);
            if(!showSpotify || !SpotifyInGame || !spotifyCard.Active(now)) return;
            spotifyCard.Top=Mathf.Max(spotifyCard.Top,spotifyTop);
            float width=SpotifyWidth;
            DrawSpotifyCard(spotifyCard,(canvasW-width)*.5f,spotifyCard.Top,width,now);
        }
    }
}
