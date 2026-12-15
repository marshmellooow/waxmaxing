#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN || WAX_SPOTIFY_TEST
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace WaxMaxing.Play
{
    // Mono does not project .winmd types. These small vtable calls use only the
    // read-only Windows SDK methods below. All owning references stay on one MTA.
    internal sealed class WindowsMediaObject : IDisposable
    {
        internal readonly IntPtr Pointer;
        internal WindowsMediaObject(IntPtr pointer)
        {
            if(pointer==IntPtr.Zero) throw new COMException("No media object");
            Pointer=pointer;
        }
        public void Dispose() { Marshal.Release(Pointer); }

        internal static void Check(int hr)
        {
            if(hr<0) throw new COMException("Windows media unavailable",hr);
        }

        internal T Method<T>(int slot) where T:class
        {
            var address=Marshal.ReadIntPtr(Marshal.ReadIntPtr(Pointer),slot*IntPtr.Size);
            return (T)(object)Marshal.GetDelegateForFunctionPointer(address,typeof(T));
        }

        internal WindowsMediaObject Query(Guid iid)
        {
            IntPtr obj;
            Check(Marshal.QueryInterface(Pointer,ref iid,out obj));
            return new WindowsMediaObject(obj);
        }

        delegate int GetObject(IntPtr self,out IntPtr value);
        delegate int GetNumber(IntPtr self,out int value);
        delegate int GetAt(IntPtr self,int index,out IntPtr value);

        internal IntPtr ReadPointer(int slot)
        {
            IntPtr value;
            Check(Method<GetObject>(slot)(Pointer,out value));
            return value;
        }
        internal WindowsMediaObject Get(int slot) { return new WindowsMediaObject(ReadPointer(slot)); }
        internal int Number(int slot)
        {
            int value;
            Check(Method<GetNumber>(slot)(Pointer,out value));
            return value;
        }
        internal WindowsMediaObject Item(int slot,int index)
        {
            IntPtr obj;
            Check(Method<GetAt>(slot)(Pointer,index,out obj));
            return new WindowsMediaObject(obj);
        }
    }

    // Only check whether a Spotify process has a running render stream. No
    // recording, peak sampling, audio routing, mixer writes or transport commands.
    internal sealed class SpotifyAudio : IDisposable
    {
        static readonly Guid DeviceClass=new Guid("bcde0395-e52f-467c-8e3d-c4579291692e");
        static readonly Guid DeviceEnumerator=new Guid("a95664d2-9614-4f35-a746-de8db63617e6");
        static readonly Guid SessionManager=new Guid("77aa99a0-1bd6-484f-8bc7-2c654c9a9b6f");
        static readonly Guid SessionControl=new Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d");
        [DllImport("ole32.dll")] static extern int CoCreateInstance(ref Guid cls,IntPtr outer,uint context,ref Guid iid,out IntPtr value);
        delegate int EnumDevices(IntPtr self,int flow,uint mask,out IntPtr collection);
        delegate int Activate(IntPtr self,ref Guid iid,uint context,IntPtr parameters,out IntPtr value);
        WindowsMediaObject active;

        public void Dispose()
        {
            if(active!=null) active.Dispose();
            active=null;
        }

        internal bool? LocalStream()
        {
            if(active!=null)
            {
                try
                {
                    if(active.Number(3)==1) return true;
                }
                catch(COMException) { }
                Dispose();
            }
            var cls=DeviceClass;
            var iid=DeviceEnumerator;
            IntPtr ptr;
            WindowsMediaObject.Check(CoCreateInstance(ref cls,IntPtr.Zero,1,ref iid,out ptr));
            using(var devices=new WindowsMediaObject(ptr))
            {
                // IMMDeviceEnumerator.EnumAudioEndpoints(eRender, DEVICE_STATE_ACTIVE)
                WindowsMediaObject.Check(devices.Method<EnumDevices>(3)(devices.Pointer,0,1,out ptr));
                using(var outputs=new WindowsMediaObject(ptr))
                {
                    bool scanned=false;
                    int count=outputs.Number(3);
                    for(int i=0;i<count;i++)
                    {
                        try
                        {
                            using(var device=outputs.Item(4,i))
                            {
                                iid=SessionManager;
                                WindowsMediaObject.Check(device.Method<Activate>(3)(device.Pointer,ref iid,23,IntPtr.Zero,out ptr));
                                using(var manager=new WindowsMediaObject(ptr))
                                using(var sessions=manager.Get(5)) // IAudioSessionManager2.GetSessionEnumerator
                                {
                                    int n=sessions.Number(3);
                                    for(int j=0;j<n;j++)
                                    using(var session=sessions.Item(4,j))
                                    {
                                        if(session.Number(3)!=1) continue; // AudioSessionStateActive
                                        using(var control=session.Query(SessionControl))
                                        {
                                            if(!SpotifyWindow.IsSpotify(control.Number(14))) continue; // GetProcessId
                                            active=session.Query(SessionControl);
                                            return true;
                                        }
                                    }
                                    scanned=true;
                                }
                            }
                        }
                        catch(COMException) { } // Device changed while enumerating.
                    }
                    return scanned ? (bool?)false : null;
                }
            }
        }
    }

    internal sealed class SpotifyWindow
    {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,StringBuilder text,int length);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string caption);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint rights,bool inherit,int pid);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process,uint flags,StringBuilder name,ref int length);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);

        internal static bool IsSpotify(int pid)
        {
            if(pid<=0) return false;
            var process=OpenProcess(0x1000,false,pid); // PROCESS_QUERY_LIMITED_INFORMATION
            if(process==IntPtr.Zero) return false;
            try
            {
                int length=1024;
                var file=new StringBuilder(length);
                return QueryFullProcessImageName(process,0,file,ref length) &&
                    file.ToString().EndsWith(@"\Spotify.exe",StringComparison.OrdinalIgnoreCase);
            }
            finally { CloseHandle(process); }
        }
        static readonly string[] Classes={"Chrome_WidgetWin_1","Chrome_WidgetWin_0","SpotifyMainWindow"};
        int owner;
        readonly StringBuilder text=new StringBuilder(1024);
        IntPtr window;
        string previous;
        SpotifyTrack cached;
        double refreshAt;

        internal SpotifyTrack Read(double now)
        {
            int pid;
            if(window!=IntPtr.Zero && (GetWindowThreadProcessId(window,out pid)==0 || pid!=owner))
                window=IntPtr.Zero;
            if(window==IntPtr.Zero && now>=refreshAt)
            {
                refreshAt=now+1.25;
                // MainWindowHandle may be zero when Spotify is sent to the tray.
                foreach(var cls in Classes)
                {
                    IntPtr candidate=IntPtr.Zero;
                    while((candidate=FindWindowEx(IntPtr.Zero,candidate,cls,null))!=IntPtr.Zero)
                    {
                        GetWindowThreadProcessId(candidate,out pid);
                        if(!IsSpotify(pid) || GetWindowText(candidate,text,text.Capacity)==0) continue;
                        string caption=text.ToString();
                        if(!caption.StartsWith("Spotify",StringComparison.OrdinalIgnoreCase) && !caption.Contains(" - ")) continue;
                        window=candidate;
                        owner=pid;
                        if(caption.Contains(" - ")) break;
                    }
                    if(window!=IntPtr.Zero) break;
                }
            }
            if(window==IntPtr.Zero || GetWindowText(window,text,text.Capacity)==0) return null;
            string value=text.ToString();
            if(value!=previous) { cached=SpotifyTrack.FromCaption(value);previous=value; }
            return cached;
        }

        internal bool Found { get { return window!=IntPtr.Zero; } }
    }
}
#endif
