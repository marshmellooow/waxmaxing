#if UNITY_EDITOR || (!WAX_M0 && !WAX_M1)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.Profiling;
using WaxMaxing.Domain;
using WaxMaxing.World;
using Debug = UnityEngine.Debug;

namespace WaxMaxing.Network
{
    // Opt-in standalone fixture. The real UDP transport, world, balances and mesh colliders run in each player.
    public sealed partial class PlayerNetworkCheck : MonoBehaviour
    {
        CoopSession net;
        Economy economy;
        WaxField field;
        WaxSurface surface;
        Transform checkCamera;
        string folder;
        int role, seconds, snapshots, firstRevision, replays, presences, frameCount, maxQueue;
        long deposited, sequence, interrupted, maxMemory;
        double nextAction, nextSample, startTime, longestFrame, totalFrameTime, tickCarry;
        double previousMainCpu, densityMs, meshMs, colliderMs, mainFrameMs, longestMainFrame;
        int measuredMainFrames, meshQueue, colliderQueue;
        ulong previousTiming;
        readonly FrameTiming[] frameTiming=new FrameTiming[1];
        bool measuring, finished, repairRequested, replayed, left, stopping;
        StreamWriter samples;
        readonly Stopwatch sessionClock = new Stopwatch();
        readonly Dictionary<string,int> successfulCuts = new Dictionary<string,int>();
        bool Host { get { return role == 0; } }
        bool fullWorld;
        int LateRevision { get { return fullWorld ? 500 : 40; } }

        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
        [DllImport("kernel32.dll",SetLastError=true)] static extern bool GetThreadTimes(IntPtr thread,
            out long created,out long exited,out long kernel,out long user);
        static double MainThreadCpuMs()
        {
            if(!GetThreadTimes(GetCurrentThread(),out _,out _,out long kernel,out long user))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            return (kernel+user)/10000d;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-waxNetCheck") >= 0)
                new GameObject("Koop-Abnahme").AddComponent<PlayerNetworkCheck>();
        }

        static string Arg(string option)
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, option);
            if (index < 0 || index + 1 >= args.Length) throw new ArgumentException(option);
            return args[index+1];
        }
        string FileAt(string name) { return Path.Combine(folder, name); }
        void Mark(string name) { if (!File.Exists(FileAt(name))) File.WriteAllText(FileAt(name), "1"); }
        void Fail(Exception error)
        {
            stopping=true;
            Debug.LogException(error);
            Application.Quit(2);
        }
        void Start()
        {
            try
            {
                folder=Path.GetFullPath(Arg("-waxCheckDir"));
                role=int.Parse(Arg("-waxCheckRole"));
                seconds=int.Parse(Arg("-waxCheckSeconds"));
                fullWorld=Array.IndexOf(Environment.GetCommandLineArgs(),"-waxCheckFullWorld")>=0;
                if(fullWorld && Play.Shift.Stage<4) throw new ArgumentException("Volle Welt erfordert M4.");
                ushort port=ushort.Parse(Arg("-waxCheckPort"));
                if(role<0 || role>3 || seconds<8 || seconds>7200) throw new ArgumentException("Ungültige Testparameter.");
                Application.runInBackground=true;
                Application.targetFrameRate=60;
                sessionClock.Start();
                var camera=new GameObject("Messkamera").AddComponent<Camera>();
                camera.tag="MainCamera";
                checkCamera=camera.transform;
                camera.gameObject.AddComponent<AudioListener>();
                camera.transform.position=new Vector3(6,6,-4);
                camera.transform.LookAt(new Vector3(6,0,4));
                var light=new GameObject("Tageslicht").AddComponent<Light>();
                light.type=LightType.Directional; light.transform.rotation=Quaternion.Euler(45,-25,0);
                surface=gameObject.AddComponent<WaxSurface>();
                net=gameObject.AddComponent<CoopSession>();
                net.Configure(Path.Combine(Arg("-waxCheckProfiles"),role.ToString()),()=>State(field.Capture(),false),b=>Load(b,true),b=>Load(b,false),Command);
                net.StatusChanged+=Debug.Log;
                net.PresenceReceived+=(id,data)=>presences++;
                if(Host)
                {
                    field=fullWorld ? new WaxField(400,48,200,796) : new WaxField(48,16,32,796); surface.Bind(field);
                    economy=new Economy(net.LocalPlayerId);
                    ConfigurePressure();
                    net.PlayerJoined+=id=>economy.Join(id);
                    net.PlayerLeft+=id=>{ economy.Leave(id); if (!finished) Mark("member-left"); };
                    if(!net.HostDirect(port,true)) throw new IOException("Testport konnte nicht geöffnet werden.");
                    Mark("host-ready");
                }
                else if(!net.JoinDirect("127.0.0.1",port)) throw new IOException("Test-Client konnte nicht starten.");
                samples=new StreamWriter(FileAt("frames-"+role+"-"+Guid.NewGuid().ToString("N")+".csv"));
                samples.WriteLine("elapsed_s;mean_frame_ms;max_frame_ms;peak_working_set_bytes;unity_allocated_bytes;max_queued_chunks;application_bytes_sent;application_bytes_received;main_thread_cpu_ms_per_frame;timed_main_frames;main_frame_mean_ms;main_frame_max_ms;density_total_ms;mesh_total_ms;collider_total_ms;mesh_queue_peak;collider_queue_peak;timed_gpu_frames;gpu_mean_ms;gpu_max_ms");
            }
            catch(Exception e) { Fail(e); }
        }
        byte[] State(byte[] world,bool final,WaxCutResult contact=null,int tool=2)
        {
            using(var bytes=new MemoryStream())
            using(var writer=new BinaryWriter(bytes))
            {
                writer.Write(final);
                writer.Write(contact!=null);
                if(contact!=null) { writer.Write(contact.X); writer.Write(contact.Y); writer.Write(contact.Z); writer.Write(contact.Material); writer.Write((byte)tool); }
                writer.Write(deposited);
                writer.Write(world.Length); writer.Write(world);
                writer.Write(economy.Encode());
                return bytes.ToArray();
            }
        }
        void Load(byte[] data,bool full)
        {
            using(var reader=new BinaryReader(new MemoryStream(data,false)))
            {
                bool final=reader.ReadBoolean();
                if(reader.ReadBoolean())
                {
                    float x=reader.ReadSingle(), y=reader.ReadSingle(), z=reader.ReadSingle();
                    if(fullWorld) surface.SetFocus(checkCamera.position,new Vector3(x,y,z));
                    surface.FeedbackAt(x,y,z,reader.ReadInt32(),reader.ReadByte());
                }
                deposited=reader.ReadInt64();
                int length=reader.ReadInt32();
                if(length<0 || length>reader.BaseStream.Length-reader.BaseStream.Position) throw new InvalidDataException("Ungültige Testdaten.");
                var world=reader.ReadBytes(length);
                if(full)
                {
                    field=WaxField.Restore(world); surface.Bind(field);
                    if(snapshots++==0) firstRevision=field.Revision;
                }
                else if(length!=0 && !field.ApplyDelta(world))
                { net.RequestSnapshot(); return; }
                economy=Economy.Decode(reader.ReadBytes((int)(reader.BaseStream.Length-reader.BaseStream.Position)));
                if(final) Finish();
            }
        }
        void Command(string id,byte[] data)
        {
            if(finished || data.Length!=9) return;
            long seq=BitConverter.ToInt64(data,1);
            if(!economy.BeginAction(id,seq)) { replays++; return; }
            byte[] delta=Array.Empty<byte>();
            WaxCutResult contact=null;
            if(data[0]==1)
            {
                if(pressure) economy.CollectPad(id,PressureSlot(id));
                deposited+=economy.Deposit(id);
            }
            else if(pressure && seq%3==0 && seq%12!=0) { WarmSurface(id); return; }
            else
            {
                // The four workers deliberately target the same sequence of surface cells.
                long column=seq*997%(field.Width*field.Depth);
                float x=((int)column%field.Width+.5f)*WaxField.Cell, z=((int)column/field.Width+.5f)*WaxField.Cell;
                long cutStart=WaxMeasurements.Start();
                var cut=field.Cut(x,.4f,z,0,-1,0,2,Math.Min(55,economy.Free(id)));
                WaxMeasurements.Density(cutStart);
                if(cut.MilliWu>0)
                {
                    economy.CreditWax(id,cut.Material,cut.MilliWu);
                    delta=cut.Delta;
                    if(fullWorld) surface.SetFocus(checkCamera.position,new Vector3(cut.X,cut.Y,cut.Z));
                    contact=cut; surface.Feedback(cut,2);
                    if(measuring)
                    {
                        successfulCuts.TryGetValue(id,out var count);
                        successfulCuts[id]=count+1;
                    }
                }
            }
            net.PublishDelta(State(delta,false,contact));
        }
        void Submit(long seq,bool deposit)
        {
            var body=new byte[9]; body[0]=(byte)(deposit?1:0);
            BitConverter.GetBytes(seq).CopyTo(body,1);
            net.SendCommand(body);
        }
        void Update()
        {
            if(stopping) return;
            try { RunFrame(); }
            catch(Exception e) { Fail(e); }
        }
        void RunFrame()
        {
            double now=sessionClock.Elapsed.TotalSeconds;
            if(now>seconds+180) throw new TimeoutException("Koop-Abnahme unvollständig.");
            if(left) { if(now>nextAction) Application.Quit(0); return; }
            if(finished) { if(File.Exists(FileAt("exit"))) Application.Quit(0); return; }
            if(!net.IsConnected || economy==null) return;
            maxQueue=Math.Max(maxQueue,surface.PendingChunks);
            if(Host)
            {
                tickCarry+=Time.unscaledDeltaTime*1000; int ms=(int)tickCarry; tickCarry-=ms;
                economy.Tick(ms);
                if(pressure) TickPressure(now,ms);
                if(field.Revision>=LateRevision && net.PlayerIds.Count>=3) Mark("late-ready");
                if(net.PlayerIds.Count==4 && net.PlayerIds.All(id=>economy.Get(id).LastAction>0)) Mark("four-ready");
            }
            if(role==2 && net.PlayerIds.Count==4 && !repairRequested)
            { repairRequested=true; net.RequestSnapshot(); }
            if(role==2 && repairRequested && snapshots>=2) Mark("repaired");
            if(role==3 && firstRevision<LateRevision) throw new InvalidDataException("Später Beitritt ohne vorherigen Abbau.");
            if(interrupted!=0)
            {
                if(economy.Get(net.LocalPlayerId).LastAction>=interrupted)
                {
                    File.WriteAllLines(FileAt("rejoin"),new[]{net.LocalPlayerId,interrupted.ToString()});
                    net.Close(); left=true; nextAction=now+1;
                }
                return;
            }
            if(role==1 && File.Exists(FileAt("rejoin")) && !replayed)
            {
                var ticket=File.ReadAllLines(FileAt("rejoin"));
                long previous=long.Parse(ticket[1]);
                if(ticket[0]!=net.LocalPlayerId || economy.Get(net.LocalPlayerId).LastAction<previous)
                    throw new InvalidDataException("Spielerkonto nach Wiederbeitritt verloren.");
                Submit(previous,true); replayed=true;
            }
            if(now>=nextAction && net.PlayerIds.Count>=3)
            {
                nextAction=now+.20;
                sequence=Math.Max(sequence,economy.Get(net.LocalPlayerId).LastAction)+1;
                if(role==1 && !replayed && File.Exists(FileAt("disconnect"))) interrupted=sequence;
                Submit(sequence,sequence%12==0 || interrupted!=0);
                net.SendPresence(BitConverter.GetBytes(sequence));
            }
            if(Host && !measuring && replays>0 && net.PlayerIds.Count==4 && File.Exists(FileAt("repaired")))
            { Mark("measurement"); }
            if(!measuring && File.Exists(FileAt("measurement")))
            {
                measuring=true; startTime=now; nextSample=now+1;
                previousMainCpu=MainThreadCpuMs(); WaxMeasurements.ConsumeFrame(); WaxMeasurements.Enabled=true;
            }
            if(!measuring) return;
            var costs=WaxMeasurements.ConsumeFrame();
            double activeWax=costs.DensityMs+costs.MeshMs+costs.ColliderMs;
            if(activeWax>0) waxFrames.Add(activeWax);
            densityMs+=costs.DensityMs; meshMs+=costs.MeshMs; colliderMs+=costs.ColliderMs;
            meshQueue=Math.Max(meshQueue,costs.MeshPeak); colliderQueue=Math.Max(colliderQueue,costs.ColliderPeak);
            FrameTimingManager.CaptureFrameTimings();
            if(FrameTimingManager.GetLatestTimings(1,frameTiming)>0 && frameTiming[0].frameStartTimestamp!=previousTiming)
            {
                var timing=frameTiming[0]; previousTiming=timing.frameStartTimestamp;
                if(timing.gpuFrameTime>0) { gpuFrames++; gpuTotal+=timing.gpuFrameTime; gpuMax=Math.Max(gpuMax,timing.gpuFrameTime); }
                if(timing.cpuMainThreadFrameTime>0)
                {
                    measuredMainFrames++; mainFrameMs+=timing.cpuMainThreadFrameTime;
                    longestMainFrame=Math.Max(longestMainFrame,timing.cpuMainThreadFrameTime);
                }
            }
            float frame=Time.unscaledDeltaTime*1000;
            frameCount++; totalFrameTime+=frame; longestFrame=Math.Max(longestFrame,frame);
            if(now>=nextSample)
            {
                using(var proc=Process.GetCurrentProcess()) maxMemory=Math.Max(maxMemory,proc.WorkingSet64);
                double currentCpu=MainThreadCpuMs();
                double mainCpu=(currentCpu-previousMainCpu)/frameCount;
                previousMainCpu=currentCpu;
                string frames=FormattableString.Invariant($"{now-startTime:F3};{totalFrameTime/frameCount:F3};{longestFrame:F3};{maxMemory};{Profiler.GetTotalAllocatedMemoryLong()};{maxQueue};{net.BytesSent};{net.BytesReceived}");
                string work=FormattableString.Invariant($"{mainCpu:F4};{measuredMainFrames};{mainFrameMs/Math.Max(1,measuredMainFrames):F4};{longestMainFrame:F4};{densityMs:F4};{meshMs:F4};{colliderMs:F4};{meshQueue};{colliderQueue}");
                samples.WriteLine(frames+";"+work+";"+FormattableString.Invariant($"{gpuFrames};{gpuTotal/Math.Max(1,gpuFrames):F4};{gpuMax:F4}"));
                gpuFrames=0; gpuMax=gpuTotal=0;
                mainFrameMs=longestMainFrame=densityMs=meshMs=colliderMs=0; measuredMainFrames=meshQueue=colliderQueue=0;
                samples.Flush(); frameCount=0; longestFrame=totalFrameTime=0; maxQueue=0; nextSample=now+1;
            }
            if(Host && now-startTime>=seconds)
            {
                if(pressure) AdvancePressureHeat(19);
                net.PublishDelta(State(Array.Empty<byte>(),true)); Finish();
            }
        }
        void Finish()
        {
            if(finished) return;
            if(net.PlayerIds.Count!=4 || presences==0 || (Host && replays==0))
                throw new InvalidDataException("Koop-Arbeit oder Wiederbeitritt fehlt.");
            if(Host && net.PlayerIds.Any(id=>!successfulCuts.ContainsKey(id) || successfulCuts[id]<seconds))
                throw new InvalidDataException("Weniger als ein bestätigter Schnitt pro Spieler und Messsekunde.");
            long missing=0;
            for(int z=0;z<field.Depth;z++) for(int y=0;y<field.Height;y++) for(int x=0;x<field.Width;x++)
                missing+=255-field.GetDensity(x,y,z);
            if(missing!=deposited+net.PlayerIds.Sum(id=>economy.Get(id).Inventory)+economy.Pads.Sum(p=>p.Stored) || missing<=0)
                throw new InvalidDataException("Ressourcenbilanz stimmt nicht.");
            if(Host && pressure && (heatByPlayer.Count!=4 || heatByPlayer.Values.Any(n=>n<seconds/3) || padCuts.Any(n=>n<seconds/3)))
                throw new InvalidDataException("Vier tätige Heizquellen/Padplätze nicht bestätigt.");
            surface.Flush();
            if(surface.PendingChunks!=0) throw new InvalidDataException("Wachsmeshes unvollständig.");
            string hash;
            using(var sha=SHA256.Create()) hash=BitConverter.ToString(sha.ComputeHash(State(field.Capture(),true))).Replace("-","");
            string proof=FileAt("result-"+role+".txt");
            waxFrames.Sort();
            double waxP95=waxFrames.Count>0?waxFrames[(int)Math.Ceiling(.95*waxFrames.Count)-1]:0;
            File.WriteAllLines(proof+".tmp",new[]{hash,"revision="+field.Revision,"removed_milliWU="+missing,
                "cells="+field.Width+"x"+field.Height+"x"+field.Depth,
                "first_revision="+firstRevision,"snapshots="+snapshots,"presence="+presences,"bytes_sent="+net.BytesSent,
                "bytes_received="+net.BytesReceived,"max_process_bytes="+maxMemory,
                "accepted_cuts_per_member="+string.Join(",",successfulCuts.Values),
                "accepted_heat_per_member="+string.Join(",",heatByPlayer.Values),"accepted_cuts_per_pad="+string.Join(",",padCuts),
                "active_wax_frames="+waxFrames.Count,FormattableString.Invariant($"active_wax_p95_ms={waxP95:F5}"),
                "graphics_device="+SystemInfo.graphicsDeviceName,"graphics_api="+SystemInfo.graphicsDeviceType,
                "quality="+QualitySettings.names[QualitySettings.GetQualityLevel()],"resolution="+Screen.width+"x"+Screen.height});
            File.Move(proof+".tmp",proof);
            finished=true;
        }
        void OnDestroy() { WaxMeasurements.Enabled=false; samples?.Dispose(); }
    }
}
#endif
