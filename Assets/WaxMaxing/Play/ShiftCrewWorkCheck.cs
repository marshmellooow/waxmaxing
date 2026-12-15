using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using WaxMaxing.World;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool crewWorking;
        int crewCuts,crewHeat,crewDrops;

        // Distinct work fronts. A fully excavated campaign can have holes right
        // behind the rail, so move on when the actual tool can no longer reach wax.
        static float CrewLane(int role,int station) =>
            9.4f+role*5.15f+station%5*.92f+(station/5%4)*20.6f;

        bool CrewAim(PlayerAccount account,Vector3 feet,int work,int tool,out Vector3 target)
        {
            var origin=feet+Vector3.up*1.52f;
            var at=new WaxPoint(origin.x,origin.y,origin.z);
            for(int j=0;j<42;j++)
            {
                int slot=(j*17+work)%42;
                var test=new Vector3(feet.x+((slot%7)-3)*.214f,-.08f,.18f+.3f*(slot/7));
                var dir=test-origin;
                if(field.Probe(at,new WaxPoint(dir.x,dir.y,dir.z),tool,account.Hardness(tool),account.ReachBonus,
                    ClearWorkDistance,out _,out _,out bool possible,out _) && (tool==3 || possible))
                { target=test; return true; }
            }
            target=Vector3.zero; return false;
        }

        // Drive normal Shift commands in each rendered process. Walking, shop equipment,
        // tool limits, furnace, saves, poses, effects and UI stay on their gameplay paths.
        IEnumerator RunCrewWork()
        {
            if(Application.isBatchMode || crewWorkSeconds<30 || crewWorkSeconds>3600)
                throw new InvalidOperationException("Die Werkstattschicht braucht gerenderte Player und 30–3600 Sekunden.");
            var local=net.LocalPlayerId;
            if(economy.Get(local).ToolTier<4) throw new InvalidOperationException("Für die Werkzeugfolge fehlt die Heißklinge.");
            crewWorking=true;
            WaxMeasurements.ConsumeFrame(); WaxMeasurements.Enabled=true;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var timing=new FrameTiming[1];
            var workTimes=new List<double>();
            int work=0,station=0,sampleCount=0,mainCount=0,gpuCount=0,meshPeak=0,colliderPeak=0;
            double frameSum=0,mainSum=0,gpuSum=0,meshSum=0,colliderSum=0,nextSample=1,nextAction=0;
            ulong stamp=0;
            bool deliver=false;
            var body=rig.GetComponent<CharacterController>();
            using(var output=new StreamWriter(Path.Combine(crewDirectory,"schicht-"+crewRole+".csv")))
            {
                output.WriteLine("sekunden;frames;frame_ms;hauptthread_ms;gpu_ms;mesh_ms;collider_ms;mesh_queue;collider_queue;gesendet;empfangen;schnitte;waerme;abgaben");
                while(watch.Elapsed.TotalSeconds<crewWorkSeconds)
                {
                    yield return null;
                    double now=watch.Elapsed.TotalSeconds;
                    var account=economy.Get(local);
                    if(account.Inventory>=Math.Min(account.Capacity-1000,18000)) deliver=true;
                    var feet=rig.transform.position;
                    float lane=CrewLane(crewRole,station);
                    var destination=new Vector3(lane,feet.y,-.46f);
                    if(deliver)
                        destination=Mathf.Abs(feet.x-Workshop.Furnace.x)>.16f ? new Vector3(Workshop.Furnace.x,feet.y,-.55f) : new Vector3(Workshop.Furnace.x,feet.y,-3.94f);
                    else if(feet.z< -1.2f) destination=new Vector3(feet.x,feet.y,-.54f);
                    var step=destination-feet;
                    if(step.sqrMagnitude>.015f)
                    {
                        rig.transform.rotation=Quaternion.LookRotation(step);
                        body.Move(Vector3.ClampMagnitude(step,account.Speed*Time.unscaledDeltaTime));
                    }
                    if(now>=nextAction && deliver && Near(rig.transform.position,Workshop.Furnace))
                    {
                        Send(Act.Deposit); nextAction=now+.35;
                        if(crewRole==0 && economy.BoostCharges>0 && economy.BoostRemainingMs==0) Send(Act.Boost);
                    }
                    if(deliver && account.Inventory<1000) { deliver=false; station++; }
                    if(!deliver && step.sqrMagnitude<=.015f && now>=nextAction)
                    {
                        int tool=work%5==0 ? 3 : 4;
                        if(!CrewAim(account,feet,work,tool,out var target))
                        { station++; continue; }
                        rig.transform.rotation=Quaternion.identity;
                        rig.Eye.transform.LookAt(target);
                        if(!economy.Pads[crewRole].Placed && work%24==0) Send(Act.PlacePad,crewRole);
                        Equip(tool); rig.Stroke(); Send(Act.Cut,tool);
                        work++; if(work%30==0) station++;
                        nextAction=now+.145;
                    }
                    FrameTimingManager.CaptureFrameTimings();
                    if(FrameTimingManager.GetLatestTimings(1,timing)>0 && timing[0].frameStartTimestamp!=stamp)
                    {
                        var f=timing[0]; stamp=f.frameStartTimestamp;
                        if(f.cpuMainThreadFrameTime>0) { mainSum+=f.cpuMainThreadFrameTime; mainCount++; }
                        if(f.gpuFrameTime>0) { gpuSum+=f.gpuFrameTime; gpuCount++; }
                    }
                    var wax=WaxMeasurements.ConsumeFrame();
                    double active=wax.DensityMs+wax.MeshMs+wax.ColliderMs;
                    if(active>0) workTimes.Add(active);
                    meshSum+=wax.MeshMs; colliderSum+=wax.ColliderMs;
                    meshPeak=Math.Max(meshPeak,wax.MeshPeak); colliderPeak=Math.Max(colliderPeak,wax.ColliderPeak);
                    frameSum+=Time.unscaledDeltaTime*1000; sampleCount++;
                    if(now<nextSample) continue;
                    output.WriteLine(FormattableString.Invariant($"{now:F2};{sampleCount};{frameSum/sampleCount:F4};{mainSum/Math.Max(1,mainCount):F4};{gpuSum/Math.Max(1,gpuCount):F4};{meshSum:F4};{colliderSum:F4};{meshPeak};{colliderPeak};{net.BytesSent};{net.BytesReceived};{crewCuts};{crewHeat};{crewDrops}"));
                    output.Flush(); frameSum=mainSum=gpuSum=meshSum=colliderSum=0;
                    meshPeak=colliderPeak=sampleCount=mainCount=gpuCount=0; nextSample=now+1;
                }
            }
            crewWorking=false; WaxMeasurements.Enabled=false; workTimes.Sort();
            if(crewCuts<8 || crewHeat<2 || crewDrops<1 || workTimes.Count<8)
                throw new InvalidOperationException("Unvollständige Werkstattschicht "+crewRole+" · "+crewCuts+"/"+crewHeat+"/"+crewDrops);
            double p95=workTimes[(int)Math.Ceiling(workTimes.Count*.95)-1];
            CrewWrite("arbeit-"+crewRole,string.Format(CultureInfo.InvariantCulture,"{0},{1},{2},{3:F4}",crewCuts,crewHeat,crewDrops,p95));
            yield return CrewWait(()=>CrewMark("arbeit-0") && CrewMark("arbeit-1") && CrewMark("arbeit-2") && CrewMark("arbeit-3"),"Arbeitsrunden");
        }
    }
}
