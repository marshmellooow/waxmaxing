using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool benchmarking;
        string benchmarkDir;
        int benchmarkTier, benchmarkSeconds,benchmarkRate=-1;
        struct Sample
        {
            public double Elapsed, Frame, Main, Present, Gpu;
            public WaxMeasurements.Frame Wax;
        }
        [Serializable] sealed class BenchDevice
        {
            public int stage, width, height, ram_mib, seed, cuts, deposits, warmup_sec, target_fps, vsync;
            public string unity, cpu, gpu, api, quality, pipeline;
            public float width_m, length_m, depth_m, render_scale;
            public bool batch_mode, drained, offscreen;
            public int camera_frames, sampled_frames, queue_limit, gpu_submitted, gpu_completed;
        }
        static string BenchArg(string[] args,string key)
        {
            int i=Array.IndexOf(args,key);
            if(i<0 || i+1>=args.Length) throw new ArgumentException("Benchmarkparameter fehlt: "+key);
            return args[i+1];
        }
        void ConfigureBenchmark(string[] args,ref string profilePath)
        {
            benchmarking=Array.IndexOf(args,"-waxBenchmark")>=0;
            if(!benchmarking) return;
            benchmarkDir=Path.GetFullPath(BenchArg(args,"-waxBenchmark"));
            profilePath=Path.GetFullPath(BenchArg(args,"-waxBenchProfile"));
            benchmarkTier=int.Parse(BenchArg(args,"-waxBenchQuality"));
            benchmarkSeconds=int.Parse(BenchArg(args,"-waxBenchSeconds"));
            if(Array.IndexOf(args,"-waxBenchRate")>=0)
            {
                benchmarkRate=int.Parse(BenchArg(args,"-waxBenchRate"));
                if(benchmarkRate<30 || benchmarkRate>144) throw new ArgumentException("Ungültiges Messlimit.");
            }
        }
        IEnumerator RunBenchmark()
        {
            var run=MeasureShift();
            for(;;)
            {
                bool more;
                try { more=run.MoveNext(); }
                catch(Exception e) { Debug.LogException(e); WaxMeasurements.Enabled=false; Application.Quit(8); yield break; }
                if(!more) break;
                yield return run.Current;
            }
            Application.Quit(0);
        }

        IEnumerator MeasureShift()
        {
            if(Stage<4 || Application.isBatchMode || benchmarkTier<0 || benchmarkTier>2 ||
               benchmarkSeconds<30 || benchmarkSeconds>1800) throw new InvalidOperationException("Unpassender Benchmark-Aufruf.");
            QualitySettings.SetQualityLevel(benchmarkTier,true);
            rig.ApplyMotionPreference();
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=benchmarkRate;
            UnityEngine.Random.InitState(20261129);
            StartOwner();
            if(!playing || !owner || economy.Get(net.LocalPlayerId).Inventory!=0) throw new InvalidOperationException("Frisches Soloprofil fehlt.");
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            var account=economy.Get(net.LocalPlayerId);
            var body=rig.GetComponent<CharacterController>();
            var timings=new FrameTiming[1];
            var rows=new List<Sample>(Math.Min(120000,benchmarkSeconds*150));
            var eof=new WaitForEndOfFrame();
            // A hidden window has no swap chain present to throttle its render queue.
            // Follow one pixel behind the UI on the GPU. Permit at most two pending
            // frames, so a change of view cannot flush several seconds of old work.
            int limit=proofTarget && SystemInfo.supportsAsyncGPUReadback?2:0;
            var pending=new AsyncGPUReadbackRequest[limit];
            int submitted=0,completed=0;
            Action<AsyncGPUReadbackRequest> complete=request=>{ if(!request.hasError) completed++; };
            var clock=System.Diagnostics.Stopwatch.StartNew();
            const int warmup=10;
            double nextHit=0, measuredFrom=-1,previousEnd=0;
            int attempts=0, cuts=0, deposits=0;
            int drawn=0;
            void CountEye(ScriptableRenderContext context,Camera eye)
            {
                if(eye==rig.Eye && measuredFrom>=0) drawn++;
            }
            RenderPipelineManager.endCameraRendering+=CountEye;
            bool deliver=false;
            ulong lastTiming=0;
            for(;;)
            {
                // After Shift.Update, aim and move the actual character for this rendered frame.
                yield return null;
                double now=clock.Elapsed.TotalSeconds;
                if(measuredFrom>=0 && now-measuredFrom>=benchmarkSeconds) break;
                if(measuredFrom<0 && now>=warmup)
                {
                    measuredFrom=now; cuts=0; deposits=0; WaxMeasurements.ConsumeFrame(); WaxMeasurements.Enabled=true;
                }
                float along=3.1f+(attempts/6%42)*.19f;
                if(account.Inventory>=12000) deliver=true;
                var feet=rig.transform.position;
                Vector3 target=deliver ? new Vector3(Workshop.Furnace.x,feet.y,-3.95f) : new Vector3(along,feet.y,-.42f);
                Vector3 step=target-feet;
                if(step.sqrMagnitude>.01f)
                    body.Move(Vector3.ClampMagnitude(step,account.Speed*Time.unscaledDeltaTime));
                var material=new Vector3(along,-.015f,.30f+.19f*(attempts%3));
                rig.Eye.transform.LookAt(deliver?Workshop.Furnace:material);
                if(deliver && Near(rig.transform.position,Workshop.Furnace))
                {
                    int before=account.Inventory;
                    Send(Act.Deposit);
                    if(account.Inventory<before) { deposits++; deliver=false; }
                }
                else if(!deliver && step.sqrMagnitude<.06f && now>=nextHit)
                {
                    int revision=field.Revision;
                    rig.Stroke(); Send(Act.Cut,0);
                    if(field.Revision>revision) cuts++;
                    attempts++; nextHit=now+.125;
                }
                FrameTimingManager.CaptureFrameTimings();
                double prepared=clock.Elapsed.TotalSeconds;
                yield return eof;
                if(limit>0)
                {
                    int slot=submitted%limit;
                    if(submitted>=limit && !pending[slot].done) pending[slot].WaitForCompletion();
                    pending[slot]=AsyncGPUReadback.Request(proofTarget,0,0,1,0,1,0,1,complete);
                    submitted++;
                }
                double end=clock.Elapsed.TotalSeconds;
                if(measuredFrom>=0 && end-previousEnd>.1)
                    Debug.Log(FormattableString.Invariant($"WAX_BENCH_LONG at={now:F3} wait={now-previousEnd:F3} act={prepared-now:F3} draw={end-prepared:F3} trip={deliver} cuts={cuts} deposit={deposits}"));
                previousEnd=end;
                var wax=WaxMeasurements.ConsumeFrame();
                if(measuredFrom<0) continue;
                var sample=new Sample { Elapsed=clock.Elapsed.TotalSeconds-measuredFrom, Frame=Time.unscaledDeltaTime*1000.0, Wax=wax };
                if(FrameTimingManager.GetLatestTimings(1,timings)>0 && timings[0].frameStartTimestamp!=lastTiming)
                {
                    var t=timings[0]; lastTiming=t.frameStartTimestamp;
                    sample.Main=t.cpuMainThreadFrameTime; sample.Present=t.cpuMainThreadPresentWaitTime; sample.Gpu=t.gpuFrameTime;
                }
                rows.Add(sample);
            }
            RenderPipelineManager.endCameraRendering-=CountEye;
            for(int i=0;i<Math.Min(limit,submitted);i++)
                if(!pending[i].done) pending[i].WaitForCompletion();
            if(completed!=submitted) throw new InvalidDataException($"GPU-Antworten unvollständig ({completed} von {submitted}).");
            WaxMeasurements.Enabled=false;
            double drainLimit=clock.Elapsed.TotalSeconds+4;
            while(surface.PendingChunks>0 && clock.Elapsed.TotalSeconds<drainLimit) yield return null;
            var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if(!pipeline) throw new InvalidOperationException("URP-Pipeline fehlt.");
            var meta=new BenchDevice {
                offscreen=proofTarget!=null,camera_frames=drawn,sampled_frames=rows.Count,queue_limit=limit,
                gpu_submitted=submitted,gpu_completed=completed,
                stage=Stage, width=Screen.width, height=Screen.height, ram_mib=SystemInfo.systemMemorySize, seed=field.Seed,
                cuts=cuts, deposits=deposits, warmup_sec=warmup, target_fps=Application.targetFrameRate, vsync=QualitySettings.vSyncCount,
                unity=Application.unityVersion, cpu=SystemInfo.processorType, gpu=SystemInfo.graphicsDeviceName,
                api=SystemInfo.graphicsDeviceType.ToString(), quality=QualitySettings.names[QualitySettings.GetQualityLevel()],
                pipeline=pipeline.name, render_scale=pipeline.renderScale, batch_mode=Application.isBatchMode, drained=surface.PendingChunks==0,
                width_m=field.Width*WaxField.Cell, depth_m=field.ZeroRow*WaxField.Cell, length_m=field.Depth*WaxField.Cell
            };
            Directory.CreateDirectory(benchmarkDir);
            File.WriteAllText(Path.Combine(benchmarkDir,"device.json"),JsonUtility.ToJson(meta,true));
            using(var csv=new StreamWriter(Path.Combine(benchmarkDir,"frames.csv")))
            {
                csv.WriteLine("elapsed_s,frame_ms,main_ms,present_wait_ms,gpu_ms,density_ms,mesh_ms,collider_ms,mesh_pending,collider_pending");
                foreach(var row in rows) csv.WriteLine(FormattableString.Invariant(
                    $"{row.Elapsed:F6},{row.Frame:F5},{row.Main:F5},{row.Present:F5},{row.Gpu:F5},{row.Wax.DensityMs:F5},{row.Wax.MeshMs:F5},{row.Wax.ColliderMs:F5},{row.Wax.MeshPeak},{row.Wax.ColliderPeak}"));
            }
            Debug.Log("WAX_BENCH_COMPLETE "+meta.quality+" | "+meta.gpu+" | "+cuts+" Schnitte, "+deposits+
                (deposits==1?" Einwurf.":" Einwürfe."));
        }
    }
}
