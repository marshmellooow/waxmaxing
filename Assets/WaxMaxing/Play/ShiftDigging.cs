using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        static readonly Vector3[] PadAxes={Vector3.down,Vector3.up,Vector3.right,Vector3.left,Vector3.forward,Vector3.back};
        readonly int[] padSample=new int[4];
        int padMillis;
        readonly SortedSet<string> launchReady=new SortedSet<string>(StringComparer.Ordinal);
        bool finalePresented;
        int ReadyCount { get { return launchReady.Count; } }
        bool LocalReady { get { return launchReady.Contains(net.LocalPlayerId); } }
        bool LaunchPlaying { get { return page==Page.Launch || page==Page.Finished; } }
        void ResetReady() { launchReady.Clear(); }
        void ForgetReady(string id)
        {
            launchReady.Remove(id);
            if(owner && playing && Stage>=5 && economy!=null && !economy.Completed) TryLaunch();
        }
        void SetReady(string id,int vote)
        {
            if(Stage<5 || economy.Completed || (vote!=0 && vote!=1) || !economy.IsOnline(id)) return;
            if(vote==1 && (!economy.FinaleUnlocked || !digSite.Survey(true).Ready)) return;
            bool changed=vote==1 ? launchReady.Add(id) : launchReady.Remove(id);
            if(changed)
            {
                SendState();
                Publish(Change.Readiness,w=>WriteReadiness(w,launchReady.ToArray()));
            }
            TryLaunch();
        }
        void TryLaunch()
        {
            if(economy.Completed || launchReady.Count==0 || launchReady.Count!=economy.OnlineCount ||
               !economy.FinaleUnlocked || !digSite.Survey(true).Ready) return;
            byte[] prior=economy.Encode();
            if(!economy.CompleteFinale()) return;
            var openRun=currentRun;
            currentRun=(openRun??CompletionRun.Begin()).Finish();
            if(!Save()) { economy=Economy.Decode(prior); currentRun=openRun; return; }
            ResetReady(); SendState(); Publish(Change.Launch,currentRun.Write); BeginConfirmedLaunch(currentRun);
        }
        void BeginConfirmedLaunch(CompletionRun finish)
        {
            if(!playing || finalePresented || !economy.Completed || !owner && !joinedBeforeLaunch) return;
            finalePresented=true;
            RememberCompletion(finish);
            RevierHonours();
            ResetReady(); StartFinalePresentation();
        }
        static void WriteReadiness(BinaryWriter writer,string[] ids)
        {
            writer.Write((byte)ids.Length);
            foreach(var id in ids) writer.Write(id);
        }
        static string[] ReadReadiness(BinaryReader reader,Economy ledger)
        {
            int count=reader.ReadByte();
            if(count>Economy.MaxPlayers) throw new InvalidDataException("Ungültige Startgruppe.");
            var result=new string[count];
            for(int i=0;i<count;i++)
            {
                var id=reader.ReadString();
                if(!ledger.IsOnline(id) || i>0 && String.CompareOrdinal(result[i-1],id)>=0)
                    throw new InvalidDataException("Ungültige Startgruppe.");
                result[i]=id;
            }
            return result;
        }
        static Vector3 PadWorld(PadState pad) { return new Vector3(pad.Xcm,pad.Ycm,pad.Zcm)*.01f; }
        static Vector3 PadDirection(int face) { return PadAxes[face]; }
        // Mounts are saved 26 cm clear of the surface so the cutting ray starts outside the wax.
        static Vector3 PadFoot(PadState pad) { return PadWorld(pad)+PadDirection(pad.Face)*.26f; }

        void ConfirmedDigEffect(Act action,int value,Vector3 feet)
        {
            if(Stage<4 || !digView || Application.isBatchMode) return;
            if(action==Act.Find)
            {
                if(economy.Found(value)) digView.ShowFind(value);
                return;
            }
            if(action!=Act.PlacePad && action!=Act.CollectPad && action!=Act.PackPad) return;
            if(value<0 || value>=economy.PadLimit) return;
            var pad=economy.Pads[value];
            var mode=action==Act.PlacePad?DigSiteView.PadMotion.Dock:
                action==Act.CollectPad?DigSiteView.PadMotion.Empty:DigSiteView.PadMotion.Fold;
            if(pad.Placed!=(mode!=DigSiteView.PadMotion.Fold)) return;
            digView.SetPad(value,pad.Placed,PadFoot(pad),-PadDirection(pad.Face),economy.PadLimit,(float)pad.Stored/economy.PadCapacity,Heading(pad));
            digView.ShowPad(value,mode,feet+Vector3.up*.91f);
        }

        bool Reachable(Vector3 eye,Vector3 target)
        {
            var ray=target-eye;
            return ray.magnitude<=2.65f && !Physics.Raycast(eye,ray.normalized,Mathf.Max(0,ray.magnitude-.22f),
                SolidSurfaces,QueryTriggerInteraction.Ignore);
        }
        bool ClaimAt(string id,int findId,Vector3 feet,Vector3 eye)
        {
            // Preserve the early scenario's existing guaranteed crate and threshold.
            if(Stage==3) return Near(feet,Workshop.FindPosition) && FindVisible() && economy.Claim(id,1,FindKind.Chest);
            var find=digSite.Find(findId);
            if(find==null || !digSite.FindExposed(findId)) return false;
            var p=find.Position;
            return Reachable(eye,new Vector3(p.X,p.Y,p.Z)) && economy.Claim(id,findId,find.Kind);
        }
        bool PadCommand(string id,Act action,int slot,Vector3 feet,Vector3 eye,Vector3 aim)
        {
            if(Stage<4 || slot<0 || slot>=economy.PadLimit) return false;
            var pad=economy.Pads[slot];
            if(pad.Placed && (!Near(feet,PadWorld(pad)) || !Reachable(eye,PadWorld(pad)))) return false;
            if(action==Act.CollectPad) return economy.CollectPad(id,slot)>0;
            if(action==Act.PackPad) return GoldEnabled?economy.RecoverPad(id,slot):economy.PackPad(id,slot);
            if(pad.Placed && GoldEnabled) return false;
            if(!Physics.Raycast(eye,aim,out var surfaceHit,3.1f,SolidSurfaces,QueryTriggerInteraction.Ignore) ||
                surfaceHit.collider.gameObject.layer!=9) return false;
            int face=0;
            for(int i=1;i<PadAxes.Length;i++)
                if(Vector3.Dot(PadAxes[i],surfaceHit.normal)<Vector3.Dot(PadAxes[face],surfaceHit.normal)) face=i;
            var mount=surfaceHit.point-PadAxes[face]*.26f;
            if(GoldEnabled)
                for(int i=0;i<economy.PadLimit;i++)
                    if(economy.Pads[i].Placed && (PadFoot(economy.Pads[i])-surfaceHit.point).sqrMagnitude<.64f) return false;
            if(!economy.PlacePad(id,slot,Mathf.RoundToInt(mount.x*100),Mathf.RoundToInt(mount.y*100),
                Mathf.RoundToInt(mount.z*100),face)) return false;
            padSample[slot]=0;
            return true;
        }
        void TickPads(int ms)
        {
            if(Stage<4 || !owner || economy.PadLimit==0) return;
            // Suspend work when the application sleeps; each active pulse has a fixed resource budget.
            padMillis+=Math.Min(ms,2000);
            while(padMillis>=250)
            {
                padMillis-=250;
                for(int slot=0;slot<economy.PadLimit;slot++)
                {
                    var pad=economy.Pads[slot];
                    int space=economy.PadRoom(slot);
                    if(space==0) continue;
                    var stride=pad.Driving?MovePress(slot):Vector3.zero;
                    bool rolling=stride.sqrMagnitude>.000001f;
                    int budget=Math.Min(space,economy.PadRate/(rolling?2:4));
                    WaxCutResult hit;
                    inCut=true;
                    try
                    {
                        hit=rolling?RollPress(pad,stride,budget):
                            CutPad(field,pad,ref padSample[slot],budget,economy.PadHardness,ClearWorkDistance);
                    }
                    finally { inCut=false; }
                    if(hit.MilliWu==0) continue;
                    economy.CreditPad(slot,hit.Material,hit.MilliWu);
                    ShareContact("",hit,1);
                }
            }
        }

        Vector3 MovePress(int slot)
        {
            var pad=economy.Pads[slot];
            var next=pad.Next();
            var start=PadWorld(pad);
            float x=next.X*.01f,z=next.Z*.01f;
            Vector3 direction=new Vector3(x-start.x,0,z-start.z).normalized;
            var side=Vector3.Cross(Vector3.up,direction)*.32f;
            // Both treads can bridge a narrow slot. The median rejects one high
            // or low column without letting the machine climb a cliff.
            float a=FindGround(x-side.x,z-side.z),b=FindGround(x,z),c=FindGround(x+side.x,z+side.z);
            float ground=Mathf.Max(Mathf.Min(a,b),Mathf.Min(c,Mathf.Max(a,b)));
            bool clear=ground>-.01f-field.ZeroRow*WaxField.Cell+WaxField.Cell*.1f;
            var target=new Vector3(x,ground+.26f,z);
            for(int i=0;i<economy.PadLimit && clear;i++)
            {
                var other=economy.Pads[i];
                if(i==slot || !other.Placed) continue;
                var offset=PadWorld(other)-target;
                if(offset.sqrMagnitude<.91f && Vector3.Dot(direction,offset)>-.08f) clear=false;
            }
            if(clear) clear=!Physics.Linecast(start,target,FixedWorld,QueryTriggerInteraction.Ignore);
            return economy.DrivePad(slot,Mathf.RoundToInt(target.y*100),clear)?direction:Vector3.zero;
        }

        WaxCutResult RollPress(PadState pad,Vector3 direction,int budget)
        {
            var from=PadFoot(pad)+Vector3.up*.45f;
            var aim=(direction*.58f-Vector3.up).normalized;
            long start=WaxMeasurements.Start();
            try { return field.Cut(from.x,from.y,from.z,aim.x,aim.y,aim.z,1,budget,economy.PadHardness,
                1.16f,ClearWorkDistance,1.52f); }
            finally { WaxMeasurements.Density(start); }
        }
        public static WaxCutResult CutPad(WaxField field,PadState pad,ref int sample,int budget,int hardness,
            Func<WaxPoint,WaxPoint,float,float> clearDistance)
        {
            Vector3 axis=PadDirection(pad.Face);
            Vector3 across=Mathf.Abs(axis.y)>.5f?Vector3.right:Vector3.up;
            var origin=PadWorld(pad)-axis*.06f;
            var ray=(axis+across*((sample%5-2)*.45f)+Vector3.Cross(axis,across)*((sample/5-2)*.45f)).normalized;
            sample=(sample+7)%25;
            long start=WaxMeasurements.Start();
            try { return field.Cut(origin.x,origin.y,origin.z,ray.x,ray.y,ray.z,1,budget,hardness,2.1f,clearDistance); }
            finally { WaxMeasurements.Density(start); }
        }
    }
}
