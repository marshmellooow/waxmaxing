using System;
using WaxMaxing.Play;

internal static class SpotifyChecks
{
    static int checks;
    static void Check(bool success,string note)
    {
        if(!success) throw new Exception(note);
        checks++;
    }

    static void Main(string[] args)
    {
        Check(SpotifyMediaSession.IsSpotify("SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify"),"Store app");
        Check(SpotifyMediaSession.IsSpotify("SPOTIFY.EXE") && SpotifyMediaSession.IsSpotify(@"C:\Music\Spotify.exe"),"Desktop");
        Check(!SpotifyMediaSession.IsSpotify("chrome.exe") && !SpotifyMediaSession.IsSpotify("OtherSpotify.exe") &&
            !SpotifyMediaSession.IsSpotify(null),"Ignore unrelated sessions");
        Check(SpotifyTrack.FromCaption("Spotify Premium")==null && SpotifyTrack.FromCaption(" - Test")==null,"Idle window");
        var first=SpotifyTrack.FromCaption("Leni  &  Bruno - Über den Dünen - Live");
        Check(first.Title=="Über den Dünen - Live" && first.Artist=="Leni & Bruno","Artist and title");
        var second=new SpotifyTrack("Abendrot\n\t im Tal","Werkstrio");
        Check(second.Title=="Abendrot im Tal","One line");
        Check(new SpotifyTrack(new string('x',1000),"").Title.Length==256,"Bound title size");
        Check(new SpotifyTrack("A\uD83C\uDFB5B\uDC00","").Title=="A\uD83C\uDFB5B","Surrogates");

        var start=new SpotifySample(SpotifyState.Playing,first);
        var skip=new SpotifySample(SpotifyState.Playing,second);
        var pause=new SpotifySample(SpotifyState.Paused);
        var stop=new SpotifySample(SpotifyState.Stopped);
        var gone=new SpotifySample(SpotifyState.Missing);
        Check(SpotifyReader.Select(start,second,true,true).Track==first,"Windows metadata wins");
        Check(SpotifyReader.Select(pause,second,true,true).State==SpotifyState.Paused,"Explicit pause beats a stale caption");
        Check(SpotifyReader.Select(stop,second,true,true).State==SpotifyState.Stopped,"Explicit stop beats a stale caption");
        Check(SpotifyReader.Select(null,first,true,true).Track==first,"Caption fallback");
        Check(SpotifyReader.Select(null,null,true,null).State==SpotifyState.Paused,"Paused caption");
        Check(SpotifyReader.Select(null,null,false,null).State==SpotifyState.Missing,"Closed app");
        Check(SpotifyReader.Select(start,first,true,false).State!=SpotifyState.Playing,"Remote Connect session");
        Check(SpotifyReader.Select(null,first,true,null).State!=SpotifyState.Playing &&
            SpotifyReader.Select(start,first,true,null).Track==null,"Unavailable output cannot confirm local playback");
        var remotePause=SpotifyReader.Select(new SpotifySample(SpotifyState.Paused,second),second,true,false);
        Check(remotePause.State==SpotifyState.Paused && remotePause.Track==null,"Do not import remote paused titles");
        var transfer=new SpotifyPlayback();
        transfer.Observe(start,0);transfer.Observe(start,.2);
        transfer.Observe(remotePause,1);
        Check(transfer.Observe(remotePause,1.4)==SpotifyNotice.Paused && transfer.Track==first && !transfer.Playing,
            "Hand-off releases the radio and keeps the last local song");
        var remotePlaying=SpotifyReader.Select(skip,second,true,false);
        transfer.Observe(remotePlaying,2);
        Check(transfer.Observe(remotePlaying,2.4)==SpotifyNotice.None && transfer.Track==first,
            "Remote skip does not replace the previous local title");

        var playback=new SpotifyPlayback();
        Check(playback.Observe(gone,0)==SpotifyNotice.None && !playback.Playing,"No media");
        Check(playback.Observe(start,1)==SpotifyNotice.None && !playback.Playing,"Debounce start");
        Check(playback.Observe(start,1.12)==SpotifyNotice.NowPlaying && playback.Playing,"New playback");
        Check(playback.Observe(start,4)==SpotifyNotice.None,"No duplicate");
        var cover=new SpotifyTrack(first.Title,first.Artist,new byte[]{1,2});
        Check(playback.Observe(new SpotifySample(SpotifyState.Playing,cover),5)==SpotifyNotice.None && playback.Track==cover,"Late artwork");
        Check(playback.Observe(start,5.1)==SpotifyNotice.None && playback.Track==cover,"Retain artwork");
        Check(playback.Observe(pause,6)==SpotifyNotice.None && playback.Observe(start,6.2)==SpotifyNotice.None && playback.Playing,"Skip transient pause");
        Check(playback.Observe(gone,6.4)==SpotifyNotice.None && playback.Observe(skip,6.7)==SpotifyNotice.None && playback.Playing,"Brief disconnect");
        Check(playback.Observe(skip,6.82)==SpotifyNotice.NowPlaying && playback.Track==second && playback.Track.Cover==null,"Clear stale artwork");
        Check(playback.Observe(pause,7)==SpotifyNotice.None && playback.Observe(pause,7.36)==SpotifyNotice.Paused && !playback.Playing && playback.Track==second,"Pause");
        playback.Observe(skip,8);
        Check(playback.Observe(skip,8.2)==SpotifyNotice.Resumed,"Resume");
        playback.Observe(stop,9);
        Check(playback.Observe(stop,9.4)==SpotifyNotice.Stopped && !playback.Playing,"Stop");
        Check(playback.Observe(gone,11)==SpotifyNotice.None,"No duplicate stop");
        playback.Observe(skip,12);
        Check(playback.Observe(skip,12.2)==SpotifyNotice.NowPlaying,"Restart");
        playback.Observe(gone,13);
        Check(playback.Observe(gone,13.8)==SpotifyNotice.None && playback.Playing,"Wait through session hand-off");
        Check(playback.Observe(gone,14.1)==SpotifyNotice.Stopped && !playback.Playing,"Gone");
        var idle=new SpotifyPlayback();
        var wasPaused=new SpotifySample(SpotifyState.Paused,first);
        idle.Observe(wasPaused,0);
        Check(idle.Observe(wasPaused,1)==SpotifyNotice.None && !idle.Playing,"No notification on paused startup");
        idle.Observe(skip,2);
        Check(idle.Observe(skip,2.2)==SpotifyNotice.NowPlaying,"Different track after pause");
        byte[] truncated={255,216,255,194,0};
        Check(!SpotifyMediaSession.SupportedCover(null) && !SpotifyMediaSession.SupportedCover(truncated) &&
            !SpotifyMediaSession.SupportedCover(new byte[2097153]),"Invalid artwork");
        var bad=new byte[80];bad[0]=255;bad[1]=216;bad[2]=255;bad[3]=192;bad[4]=255;bad[5]=255;
        Check(!SpotifyMediaSession.SupportedCover(bad),"Invalid JPEG segment");
        SpotifyCoverCheck.Run(args[0]);
        Console.WriteLine("WAX_SPOTIFY_PASS "+checks);
    }
}
