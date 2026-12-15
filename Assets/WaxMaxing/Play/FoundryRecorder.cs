using System;
using System.IO;
using System.Text;
using Unity.Collections;
using UnityEngine;

namespace WaxMaxing.Play
{
    // Only the explicit film test creates a recorder. A single MJPEG spool
    // avoids a second process and thousands of image files in a synced project.
    internal sealed class FoundryRecorder : IDisposable
    {
        public const int Fps=30;
        readonly string dir;
        readonly FileStream movie,output;
        readonly Texture2D cameraFrame;
        readonly int frequency,channels;
        readonly float previous;
        readonly bool recording;
        byte[] raw;
        float[] pcm;
        long samples;
        double power;
        float peak;
        public int Frames {get; private set;}

        public FoundryRecorder(string directory)
        {
            dir=directory;
            frequency=AudioSettings.outputSampleRate;
            switch(AudioSettings.speakerMode)
            {
                case AudioSpeakerMode.Mono: channels=1; break;
                case AudioSpeakerMode.Quad: channels=4; break;
                case AudioSpeakerMode.Surround: channels=5; break;
                case AudioSpeakerMode.Mode5point1: channels=6; break;
                case AudioSpeakerMode.Mode7point1: channels=8; break;
                default: channels=2; break;
            }
            previous=Time.captureDeltaTime;
            Time.captureFramerate=Fps;
            movie=File.Create(Path.Combine(dir,"Kerzental.mjpg"),131072);
            output=File.Create(Path.Combine(dir,"Mischpult.f32"),65536);
            cameraFrame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            recording=AudioRenderer.Start();
            if(!recording) Debug.LogWarning("Kein interner Abgriff am Mischpult verfügbar.");
        }

        public void Frame(RenderTexture image)
        {
            if(!image || image.width!=cameraFrame.width || image.height!=cameraFrame.height)
                throw new InvalidDataException("Bildformat während der Aufnahme geändert.");
            var old=RenderTexture.active;
            try
            {
                RenderTexture.active=image;
                cameraFrame.ReadPixels(new Rect(0,0,image.width,image.height),0,0,false);
                var frame=cameraFrame.EncodeToJPG(94);
                movie.Write(frame,0,frame.Length);
            }
            finally { RenderTexture.active=old; }
            Frames++;
            if(!recording) return;
            int n=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
            if(n<=0) return;
            if(raw==null || n!=pcm.Length) { raw=new byte[n*sizeof(float)]; pcm=new float[n]; }
            using(var values=new NativeArray<float>(n,Allocator.Temp,NativeArrayOptions.UninitializedMemory))
            {
                if(!AudioRenderer.Render(values)) throw new InvalidDataException("Tonausgabe unterbrochen.");
                values.CopyTo(pcm);
            }
            samples+=n;
            for(int i=0;i<n;i++)
            {
                float v=pcm[i];
                peak=Math.Max(peak,Math.Abs(v));
                power+=v*v;
            }
            Buffer.BlockCopy(pcm,0,raw,0,raw.Length);
            output.Write(raw,0,raw.Length);
        }

        public void Report(StringBuilder report)
        {
            string entry=Frames+" Bilder mit "+cameraFrame.width+" × "+cameraFrame.height+", "+Fps+
                " FPS. Spielton "+frequency+" Hz, "+channels+" Kanäle, "+(samples/channels)+" Frames, Peak "+
                peak.ToString("F4")+", RMS "+Math.Sqrt(power/Math.Max(1L,samples)).ToString("F4")+".";
            report.AppendLine(entry);
            Debug.Log("WAX_REEL "+entry);
            File.WriteAllText(Path.Combine(dir,"Mischpult.txt"),frequency+" "+channels+" "+Frames+" "+Fps+" "+(samples/channels));
        }

        public void Dispose()
        {
            if(recording) AudioRenderer.Stop();
            Time.captureDeltaTime=previous;
            UnityEngine.Object.Destroy(cameraFrame);
            output.Dispose();
            movie.Dispose();
        }
    }
}
