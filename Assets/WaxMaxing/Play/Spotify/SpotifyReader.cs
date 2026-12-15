#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN || WAX_SPOTIFY_TEST
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace WaxMaxing.Play
{
    internal sealed class SpotifyReader : IDisposable
    {
        [DllImport("combase.dll")] static extern int RoInitialize(uint kind);
        [DllImport("combase.dll")] static extern void RoUninitialize();
        readonly ManualResetEvent stop=new ManualResetEvent(false);
        readonly Thread worker;
        internal volatile bool Artwork;
        internal volatile SpotifySample Latest;
        internal volatile bool HasMediaSession,HasLocalStream,TitleWithoutLocalAudio;

        internal SpotifyReader(bool artwork)
        {
            Artwork=artwork;
            worker=new Thread(Read){IsBackground=true,Name="WaxMaxing Spotify"};
            worker.SetApartmentState(ApartmentState.MTA);
            worker.Start();
        }

        public void Dispose()
        {
            stop.Set();
            // The thread owns its COM references and wait handle. Do not join
            // an unresponsive system service from the game loop.
        }

        void Read()
        {
            var clock=Stopwatch.StartNew();
            bool initialized=false;
            try
            {
                try { initialized=RoInitialize(1)>=0; }
                catch(DllNotFoundException) { }
                catch(EntryPointNotFoundException) { }
                var window=new SpotifyWindow();
                using(var media=new SpotifyMediaSession(stop))
                using(var audio=new SpotifyAudio())
                {
                    double nextAudio=0,lastActive=-1;
                    bool? local=null;
                    for(;;)
                    {
                        int delay=240;
                        try
                        {
                            double now=clock.Elapsed.TotalSeconds;
                            var caption=window.Read(now);
                            var session=initialized?media.Read(now,caption,Artwork):null;
                            HasMediaSession=session!=null;
                            bool playing=session!=null ? session.State==SpotifyState.Playing : caption!=null;
                            if(!playing)
                            {
                                audio.Dispose();local=null;nextAudio=0;
                            }
                            else if(now>=nextAudio)
                            {
                                try { local=audio.LocalStream(); }
                                catch(COMException) { local=null; }
                                // Keep checking quickly for a second after a stream
                                // disappears. A short gap on skip must not outlast
                                // the playback debounce just because we cached it.
                                if(local==true) lastActive=now;
                                nextAudio=now+(now-lastActive<1?.18:.65);
                            }
                            HasLocalStream=local==true;
                            TitleWithoutLocalAudio=caption!=null && local==false;
                            Latest=Select(session,caption,window.Found,local);
                            if(!window.Found && session==null) delay=750;
                        }
                        catch(Exception)
                        {
                            Latest=new SpotifySample(SpotifyState.Missing);
                            delay=2000;
                        }
                        if(stop.WaitOne(delay)) return;
                    }
                }
            }
            finally
            {
                if(initialized) RoUninitialize();
                stop.Dispose();
            }
        }

        internal static SpotifySample Select(SpotifySample session,SpotifyTrack caption,bool window,bool? local)
        {
            // Only admit metadata from a confirmed local stream. A remote
            // controller can report a title in the playing or paused state.
            // Playback keeps the last local song for pause and stop notices.
            if(session!=null && session.State!=SpotifyState.Playing)
                return new SpotifySample(session.State);
            if(session==null && caption==null)
                return new SpotifySample(window?SpotifyState.Paused:SpotifyState.Missing);
            if(local!=true) return new SpotifySample(SpotifyState.Paused);
            return session ?? new SpotifySample(SpotifyState.Playing,caption);
        }
    }
}
#endif
