using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        bool crewCheck, crewFinale, lookPair;
        int crewRole;
        int crewWorkSeconds;
        ushort lanPort=7777;
        string crewDirectory;
        readonly Dictionary<string,Quaternion> firstThighPose=new Dictionary<string,Quaternion>();
        readonly Dictionary<string,float> strideRange=new Dictionary<string,float>();
        void ConfigureCrew(string[] args,ref string profilePath)
        {
            crewCheck=Array.IndexOf(args,"-waxCrewCheck")>=0;
            if(!crewCheck) return;
            lookPair=Array.IndexOf(args,"-waxLookPair")>=0;
            crewDirectory=Path.GetFullPath(BenchArg(args,"-waxCrewCheck"));
            profilePath=Path.GetFullPath(BenchArg(args,"-waxCrewProfile"));
            crewRole=int.Parse(BenchArg(args,"-waxCrewRole")); lanPort=ushort.Parse(BenchArg(args,"-waxCrewPort"));
            crewFinale=Array.IndexOf(args,"-waxCrewFinale")>=0;
            if(Array.IndexOf(args,"-waxCrewWork")>=0)
                crewWorkSeconds=int.Parse(BenchArg(args,"-waxCrewWork"));
        }
        IEnumerator RunCrewCheck()
        {
            // Unity does not propagate nested coroutine exceptions back to a parent iterator.
            var stack=new Stack<IEnumerator>(); stack.Push(lookPair?LookPairScene():CrewScene());
            while(stack.Count>0)
            {
                object item=null;
                try
                {
                    var active=stack.Peek();
                    if(!active.MoveNext()) { stack.Pop(); continue; }
                    item=active.Current;
                }
                catch(Exception e) { Debug.LogException(e); Application.Quit(9); yield break; }
                if(item is IEnumerator nested) stack.Push(nested);
                else yield return item;
            }
        }
        bool CrewMark(string name) { return File.Exists(Path.Combine(crewDirectory,name)); }
        void CrewWrite(string name,string value) { File.WriteAllText(Path.Combine(crewDirectory,name),value); }
        IEnumerator CrewWait(Func<bool> ready,string label,float seconds=55)
        {
            float limit=Time.realtimeSinceStartup+seconds;
            while(!ready())
            {
                if(Time.realtimeSinceStartup>limit) throw new TimeoutException("LAN-Gruppe: "+label);
                yield return null;
            }
        }
        IEnumerator CrewWalk(Vector3 target)
        {
            var body=rig.GetComponent<CharacterController>();
            float limit=Time.realtimeSinceStartup+15+Vector3.Distance(rig.transform.position,target)/2.65f;
            for(;;)
            {
                var step=target-rig.transform.position; step.y=0;
                if(step.sqrMagnitude<.008f) yield break;
                if(Time.realtimeSinceStartup>limit) throw new TimeoutException("Weg zur Gruppenposition blockiert: "+target);
                rig.transform.rotation=Quaternion.LookRotation(step);
                body.Move(Vector3.ClampMagnitude(step,2.65f*Time.unscaledDeltaTime));
                yield return null;
            }
        }
        IEnumerator WatchCrewStride()
        {
            var bones=new Dictionary<string,Transform>();
            while(crewCheck)
            {
                foreach(var pair in peers)
                {
                    if(!pair.Value.Model) continue;
                    if(!bones.TryGetValue(pair.Key,out var bone))
                    {
                        var skin=pair.Value.Model.GetComponentInChildren<SkinnedMeshRenderer>();
                        if(!skin) continue;
                        bone=Array.Find(skin.bones,b=>b.name=="ThighLeft");
                        if(!bone) continue;
                        bones[pair.Key]=bone; firstThighPose[pair.Key]=bone.localRotation; strideRange[pair.Key]=0;
                    }
                    strideRange[pair.Key]=Mathf.Max(strideRange[pair.Key],Quaternion.Angle(firstThighPose[pair.Key],bone.localRotation));
                }
                yield return null;
            }
        }
        IEnumerator CrewScene()
        {
            if(Stage<5 || crewRole<0 || crewRole>3) throw new ArgumentException("Gruppenprüfung erfordert M5 oder höher und eine der vier Rollen.");
            if(!CommitLook(new WorkerLook(crewRole%2,crewRole+1,4-crewRole,crewRole,crewRole)))
                throw new InvalidOperationException("Die Testkleidung wurde nicht gespeichert.");
            address="127.0.0.1"; Connect(crewRole==0,false);
            yield return CrewWait(()=>playing && net.IsConnected && economy!=null,"Schichtbeginn");
            if(crewRole==0) { CrewWrite("host-ready","1"); StartCoroutine(WatchCrewStride()); }
            yield return CrewWait(()=>net.PlayerIds.Count==4,"vier Teilnehmer");
            var local=net.LocalPlayerId;
            if(economy.Free(local)<1500)
            {
                yield return CrewWalk(new Vector3(Workshop.Furnace.x,0,-3.93f));
                Send(Act.Deposit); yield return CrewWait(()=>economy.Free(local)>=1500,"freie Tasche");
            }
            float lane=3.1f+crewRole*1.22f;
            yield return CrewWalk(new Vector3(lane,0,-.46f));
            int baseline=economy.Get(local).Inventory;
            int tool=crewRole==0 && economy.Get(local).ToolTier>=4?4:0; Equip(tool);
            for(int i=0;i<28 && economy.Get(local).Inventory<=baseline;i++)
            {
                var target=new Vector3(lane+(i%3-1)*.16f,-.12f,.46f+(i%4)*.11f);
                rig.Eye.transform.LookAt(target); rig.Stroke(); Send(Act.Cut,tool);
                yield return new WaitForSecondsRealtime(.16f);
            }
            int earned=economy.Get(local).Inventory-baseline;
            if(earned<=0) throw new InvalidOperationException("Werkzeugkontakt ohne bestätigte Gutschrift in Rolle "+crewRole);
            CrewWrite("work-"+crewRole,earned.ToString());
            Vector3 hostFeet=new Vector3(5.53f,0,-3.78f);
            if(crewRole==0) yield return CrewWalk(hostFeet);
            else
            {
                var toward=hostFeet-rig.transform.position; toward.y=0;
                rig.transform.rotation=Quaternion.LookRotation(toward);
            }
            CrewWrite("posed-"+crewRole,local);
            yield return CrewWait(()=>Enumerable.Range(0,4).All(i=>CrewMark("posed-"+i)),"Gruppenpositionen");
            if(crewRole==0)
            {
                yield return CrewWait(()=>peers.Count==3 && peers.Values.All(v=>v.Model && v.Tool) && strideRange.Count==3 &&
                    strideRange.Values.All(angle=>angle>3),"drei bewegte Skins");
                var sight=new Vector3(5.53f,1.02f,-.46f);
                rig.Eye.transform.LookAt(sight);
                foreach(var v in peers.Values)
                {
                    var skin=v.Model.GetComponentInChildren<SkinnedMeshRenderer>();
                    var at=rig.Eye.WorldToViewportPoint(skin.bounds.center);
                    if(at.z<=0 || at.x<.04f || at.x>.96f || at.y<.08f || at.y>.92f || skin.bones.Length<5)
                        throw new InvalidOperationException("Operator außerhalb der Aufnahme oder ohne Rig: "+at);
                }
                // Keep the camera pointed at the group through the rendered frame.
                crewCameraTarget=sight;
                yield return CaptureFrame(crewDirectory,"Vier-Spieler-LAN.png",pixels=>{
                    if(pixels.Length!=Screen.width*Screen.height) throw new InvalidOperationException("LAN-Bildauflösung unerwartet.");
                });
                crewCameraTarget=null;
                CrewWrite("gallery",string.Join(",",strideRange.Values.Select(angle=>angle.ToString("F1",System.Globalization.CultureInfo.InvariantCulture))));
            }
            yield return CrewWait(()=>CrewMark("gallery"),"Framebuffer des Hosts");
            if(crewWorkSeconds>0) yield return RunCrewWork();
            if(crewFinale) yield return FinishCrewSession();
            CrewWrite("complete-"+crewRole,net.LocalPlayerId);
            yield return CrewWait(()=>CrewMark("exit"),"Ende aller vier Prozesse");
            crewCheck=false; Application.Quit(0);
        }
        Vector3? crewCameraTarget;
    }
}
