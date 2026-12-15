#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN || WAX_SPOTIFY_TEST
using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace WaxMaxing.Play
{
    // Windows.Media.Control, available since Windows 10 1809. A pending
    // RequestAsync must never block either the local fallback or the Unity thread.
    internal sealed class SpotifyMediaSession : IDisposable
    {
        const string ManagerClass="Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager";
        static readonly Guid ManagerStatics=new Guid("2050c4ee-11a0-57de-aed7-c97c70338245");
        static readonly Guid AsyncInfo=new Guid("00000036-0000-0000-c000-000000000046");
        static readonly Guid StreamId=new Guid("0000000c-0000-0000-c000-000000000046");
        [DllImport("combase.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern int WindowsCreateString(string text,int count,out IntPtr value);
        [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr value);
        [DllImport("combase.dll")] static extern IntPtr WindowsGetStringRawBuffer(IntPtr value,out int length);
        [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr name,ref Guid cls,out IntPtr value);
        [DllImport("shcore.dll")] static extern int CreateStreamOverRandomAccessStream(IntPtr source,ref Guid iid,out IntPtr stream);
        delegate int Seek(IntPtr self,long offset,int origin,out long position);
        delegate int ReadBytes(IntPtr self,[Out] byte[] bytes,int count,out int read);

        readonly WaitHandle stop;
        WindowsMediaObject request,manager;
        SpotifyTrack cached,lastCaption;
        double retryAt,metadataAt,coverAt;
        SpotifyState previous;

        internal SpotifyMediaSession(WaitHandle stop) { this.stop=stop; }
        public void Dispose()
        {
            if(request!=null) request.Dispose();
            if(manager!=null) manager.Dispose();
            request=manager=null;
            cached=lastCaption=null;
        }

        static string Text(WindowsMediaObject obj,int slot)
        {
            IntPtr str=obj.ReadPointer(slot);
            if(str==IntPtr.Zero) return "";
            try
            {
                int length;
                IntPtr buffer=WindowsGetStringRawBuffer(str,out length);
                return Marshal.PtrToStringUni(buffer,Math.Min(1024,length)) ?? "";
            }
            finally { WindowsDeleteString(str); }
        }

        // IAsyncInfo.Status and IAsyncOperation<T>.GetResults. Short, bounded
        // waits on the worker for metadata only. Never synchronously wait for Windows startup.
        WindowsMediaObject Result(WindowsMediaObject operation,int attempts)
        {
            using(var info=operation.Query(AsyncInfo))
            {
                while(info.Number(7)==0)
                {
                    if(attempts--==0 || stop.WaitOne(10)) return null;
                }
                return operation.Get(8);
            }
        }

        bool Ready()
        {
            if(manager!=null) return true;
            if(request==null)
            {
                IntPtr key,factory;
                var iid=ManagerStatics;
                WindowsMediaObject.Check(WindowsCreateString(ManagerClass,ManagerClass.Length,out key));
                try { WindowsMediaObject.Check(RoGetActivationFactory(key,ref iid,out factory)); }
                finally { WindowsDeleteString(key); }
                using(var api=new WindowsMediaObject(factory)) request=api.Get(6); // RequestAsync
            }
            manager=Result(request,0);
            if(manager==null) return false;
            request.Dispose();request=null;
            return true;
        }

        internal static bool IsSpotify(string source)
        {
            if(string.IsNullOrEmpty(source)) return false;
            return source.Equals("Spotify",StringComparison.OrdinalIgnoreCase) ||
                source.Equals("Spotify.exe",StringComparison.OrdinalIgnoreCase) ||
                source.EndsWith(@"\Spotify.exe",StringComparison.OrdinalIgnoreCase) ||
                source.StartsWith("SpotifyAB.SpotifyMusic_",StringComparison.OrdinalIgnoreCase);
        }

        internal SpotifySample Read(double now,SpotifyTrack caption,bool artwork)
        {
            if(now<retryAt) return null;
            try
            {
                if(!Ready()) return null;
                // GetSessions, not GetCurrentSession: a video in a browser must
                // neither replace Spotify nor cause another player's title to leak.
                using(var list=manager.Get(7))
                {
                    int count=list.Number(7);
                    for(int i=0;i<count;i++)
                    using(var session=list.Item(6,i))
                    {
                        if(!IsSpotify(Text(session,6))) continue;
                        int status;
                        using(var playback=session.Get(9)) status=playback.Number(7);
                        // GlobalSystemMediaTransportControlsSessionPlaybackStatus
                        if(status==0 || status==3) return new SpotifySample(SpotifyState.Stopped);
                        if(status!=4 && status!=5) continue;
                        var state=status==4?SpotifyState.Playing:SpotifyState.Paused;
                        if(artwork && (now>=metadataAt || lastCaption!=caption || state!=previous))
                        {
                            metadataAt=now+1;
                            lastCaption=caption;
                            UpdateMetadata(session,now);
                        }
                        if(!artwork) { cached=null;metadataAt=0; }
                        previous=state;
                        return new SpotifySample(state,cached ?? caption);
                    }
                }
                cached=null;metadataAt=0;previous=SpotifyState.Missing;
            }
            catch(Exception)
            {
                // Older Windows installations and unavailable media brokers
                // are optional. Reconnect later without filling the player log.
                Dispose();retryAt=now+15;
            }
            return null;
        }

        void UpdateMetadata(WindowsMediaObject session,double now)
        {
            using(var op=session.Get(7)) // TryGetMediaPropertiesAsync
            using(var props=Result(op,18))
            {
                if(props==null) return;
                string artist=Text(props,9);
                if(artist.Length==0) artist=Text(props,8);
                var song=new SpotifyTrack(Text(props,6),artist);
                if(song.Title.Length==0) return;
                if(song.SameSong(cached) && (cached.Cover!=null || now<coverAt)) return;
                cached=song;
                coverAt=now+5;
                try
                {
                    var bytes=Thumbnail(props);
                    if(bytes!=null) cached=new SpotifyTrack(song.Title,song.Artist,bytes);
                }
                catch(Exception) { } // Text remains useful without a readable thumbnail.
            }
        }

        byte[] Thumbnail(WindowsMediaObject properties)
        {
            var ptr=properties.ReadPointer(15);
            if(ptr==IntPtr.Zero) return null;
            using(var reference=new WindowsMediaObject(ptr))
                return ReadCover(reference);
        }

        internal byte[] ReadCover(WindowsMediaObject reference)
        {
            using(var op=reference.Get(6)) // IRandomAccessStreamReference.OpenReadAsync
            using(var source=Result(op,24))
            {
                if(source==null) return null;
                var iid=StreamId;
                IntPtr ptr;
                WindowsMediaObject.Check(CreateStreamOverRandomAccessStream(source.Pointer,ref iid,out ptr));
                using(var stream=new WindowsMediaObject(ptr))
                {
                    var seek=stream.Method<Seek>(5);
                    long length,start;
                    WindowsMediaObject.Check(seek(ptr,0,2,out length));
                    if(length<24 || length>2097152) return null;
                    WindowsMediaObject.Check(seek(ptr,0,0,out start));
                    int count;
                    var bytes=new byte[(int)length];
                    WindowsMediaObject.Check(stream.Method<ReadBytes>(3)(ptr,bytes,bytes.Length,out count));
                    return count==length && SupportedCover(bytes)?bytes:null;
                }
            }
        }

        // Check the encoded dimensions before asking Unity to allocate a texture.
        internal static bool SupportedCover(byte[] bytes)
        {
            if(bytes==null || bytes.Length<24 || bytes.Length>2097152) return false;
            int w=0,h=0;
            if(bytes[0]==137 && bytes[1]==80 && bytes[2]==78 && bytes[3]==71 &&
               bytes[16]==0 && bytes[17]==0 && bytes[20]==0 && bytes[21]==0)
            {
                w=bytes[18]*256+bytes[19];h=bytes[22]*256+bytes[23];
            }
            else if(bytes[0]==255 && bytes[1]==216)
            {
                int i=2;
                while(i+9<bytes.Length && bytes[i]==255)
                {
                    int marker=bytes[i+1];
                    if(marker==255) {i++;continue;}
                    int n=bytes[i+2]*256+bytes[i+3];
                    if(n<2 || i+2+n>bytes.Length) return false;
                    if(marker==192 || marker==193 || marker==194)
                    {
                        h=bytes[i+5]*256+bytes[i+6];w=bytes[i+7]*256+bytes[i+8];break;
                    }
                    i+=n+2;
                }
            }
            return w>0 && h>0 && w<=2048 && h<=2048;
        }
    }
}
#endif
