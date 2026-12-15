using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using WaxMaxing.Play;

// Recreate the Windows thumbnail interface using local game artwork, without a media player.
internal static class SpotifyCoverCheck
{
    [DllImport("combase.dll")] static extern int RoInitialize(uint kind);
    [DllImport("combase.dll")] static extern void RoUninitialize();
    [DllImport("combase.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int WindowsCreateString(string text,int count,out IntPtr value);
    [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr value);
    [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr name,ref Guid cls,out IntPtr value);
    [DllImport("shlwapi.dll")] static extern IntPtr SHCreateMemStream(byte[] data,int size);
    [DllImport("shcore.dll")] static extern int CreateRandomAccessStreamOverStream(IntPtr stream,uint options,ref Guid iid,out IntPtr result);
    delegate int CreateFromStream(IntPtr self,IntPtr ras,out IntPtr reference);

    internal static void Run(string file)
    {
        int hr=RoInitialize(1);
        WindowsMediaObject.Check(hr);
        try {
            var bytes=File.ReadAllBytes(file);
            string name="Windows.Storage.Streams.RandomAccessStreamReference";
            IntPtr key,ptr;
            var iid=new Guid("857309dc-3fbf-4e7d-986f-ef3b1a07a964");
            WindowsMediaObject.Check(WindowsCreateString(name,name.Length,out key));
            try { WindowsMediaObject.Check(RoGetActivationFactory(key,ref iid,out ptr)); }
            finally { WindowsDeleteString(key); }
            using(var factory=new WindowsMediaObject(ptr))
            using(var stream=new WindowsMediaObject(SHCreateMemStream(bytes,bytes.Length)))
            {
                iid=new Guid("905a0fe1-bc53-11df-8c49-001e4fc686da");
                WindowsMediaObject.Check(CreateRandomAccessStreamOverStream(stream.Pointer,0,ref iid,out ptr));
                using(var ras=new WindowsMediaObject(ptr))
                {
                    WindowsMediaObject.Check(factory.Method<CreateFromStream>(8)(factory.Pointer,ras.Pointer,out ptr));
                    using(var reference=new WindowsMediaObject(ptr))
                    using(var stop=new ManualResetEvent(false))
                    using(var reader=new SpotifyMediaSession(stop))
                    {
                        byte[] result=reader.ReadCover(reference);
                        if(result==null) throw new Exception("No cover");
                        if(!System.Linq.Enumerable.SequenceEqual(bytes,result)) throw new Exception("Byte mismatch");
                        Console.WriteLine("WAX_SPOTIFY_COVER bytes="+result.Length+" matched=True");
                    }
                }
            }
        }
        finally { RoUninitialize(); }
    }
}
