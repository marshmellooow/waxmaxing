using System;
using System.IO;
using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        const float CurlLife=4.2f,CurlReach=.436f;
        struct GoldCurl
        {
            public string Maker;
            public Vector3 At,Out;
            public float Remaining;
        }
        // A span lives only for the current cut sequence. A join snapshot carries
        // the residual time, while a saved world never resurrects expired spans.
        struct CurlUpdate
        {
            public GoldCurl Span;
            public bool Caught;
        }
        readonly GoldCurl[] curls=new GoldCurl[Economy.MaxPlayers];
        float caughtAt=-10;
        bool sharedCatch;

        int MarkFor(string maker)
        {
            for(int i=0;i<curls.Length;i++) if(curls[i].Maker==maker) return i;
            return -1;
        }
        void ClearMark(int slot,bool caught=false)
        {
            if(slot<0) return;
            if(garden) garden.HideCurl(slot,caught,StillWax);
            curls[slot]=default;
        }
        int NearCurl(Vector3 p)
        {
            float best=CurlReach*CurlReach;
            int slot=-1;
            for(int i=0;i<curls.Length;i++)
            {
                if(curls[i].Maker==null) continue;
                float d=(curls[i].At-p).sqrMagnitude;
                if(d<best) { best=d;slot=i; }
            }
            return slot;
        }

        CurlUpdate CurlForCut(string id,WaxCutResult hit,bool fan,Vector3 eye,Vector3 aim,int tool)
        {
            if(!GoldEnabled || hit.MilliWu<=0 || tool==3) return default;
            var at=new Vector3(hit.X,hit.Y,hit.Z);
            if(!fan)
            {
                int slot=NearCurl(at);
                if(slot<0 || !economy.CatchCurl(curls[slot].Maker,id,!trial)) return default;
                return new CurlUpdate { Span=curls[slot],Caught=true };
            }
            // Find a genuinely workable surface beyond the carved swath. Reuse
            // the authoritative ray test, including the tool's reach and occlusion.
            var side=Vector3.Cross(Vector3.up,aim);
            side=side.sqrMagnitude<.001f?Vector3.right:side.normalized;
            var a=economy.Get(id);
            if(a.Inventory>=a.Capacity) return default;
            var start=new WaxPoint(eye.x,eye.y,eye.z);
            // A late-game pass can span a deep trench or shave the last ledge in
            // one row. On either edge try a ring in the view plane, so clifftops,
            // the lip under the player and the wall beyond the hole also qualify.
            Vector3 vertical=Vector3.Cross(aim,side).normalized;
            for(int i=0;i<42;i++)
            {
                Vector3 guess;
                if(i<10)
                {
                    float dx=((economy.Sweeps+i)%2==0?1:-1)*(.826f+.111f*(i/2));
                    guess=at+side*dx+Vector3.up*(i<4?.1f:i<8?-.21f:.36f);
                }
                else
                {
                    float theta=(i-10)*2.39996323f;
                    float radius=.47f+.027f*(i-10);
                    guess=at+(side*Mathf.Sin(theta)+vertical*Mathf.Cos(theta))*radius;
                }
                var dir=(guess-eye).normalized;
                if(Mathf.Abs(dir.y)>.9986f) continue;
                if(!field.Probe(start,new WaxPoint(dir.x,dir.y,dir.z),tool,a.Hardness(tool),a.ReachBonus,
                    ClearWorkDistance,out var sample,out _,out bool legal,out _) || !legal) continue;
                var pos=new Vector3(sample.X,sample.Y,sample.Z);
                float distance=(pos-at).sqrMagnitude;
                if(distance<(i<10?.344f:.195f) || distance>(i<10?2.87f:4) || NearCurl(pos)>=0) continue;
                return new CurlUpdate { Span=new GoldCurl { Maker=id,At=pos,Out=(-dir+Vector3.up*.29f).normalized,Remaining=CurlLife } };
            }
            return default;
        }

        void ReceiveCurl(CurlUpdate change,string worker)
        {
            if(change.Span.Maker==null) return;
            var span=change.Span;
            int slot=MarkFor(span.Maker);
            if(change.Caught)
            {
                ClearMark(slot,true);
                if(!Application.isBatchMode && (worker==net.LocalPlayerId || span.Maker==net.LocalPlayerId))
                {
                    sharedCatch=span.Maker!=worker;
                    caughtAt=Time.unscaledTime;
                    sound.Cue(sharedCatch?"chord":"bloom");
                    Record(sharedCatch?"Doppelzug":"Goldspan");
                }
            }
            else
            {
                if(slot<0) slot=MarkFor(null);
                if(slot<0) return;
                curls[slot]=span;
            }
        }

        void CurlFrame(float dt)
        {
            for(int i=0;i<curls.Length;i++)
            {
                if(curls[i].Maker==null) continue;
                curls[i].Remaining-=dt;
                var span=curls[i];
                if(span.Remaining<=0 || !economy.IsOnline(span.Maker)) { ClearMark(i); continue; }
                if(garden) garden.Curl(i,span.At,span.Out,CurlLife-span.Remaining,span.Remaining,StillWax);
            }
        }

        static void WriteCurl(BinaryWriter w,GoldCurl curl)
        {
            w.Write(curl.Maker); WritePoint(w,curl.At); WritePoint(w,curl.Out);
            w.Write((ushort)Mathf.Clamp(Mathf.CeilToInt(curl.Remaining*1000),1,4200));
        }
        static GoldCurl ReadCurl(BinaryReader r,Economy book)
        {
            var c=new GoldCurl { Maker=r.ReadString(),At=ReadPoint(r),Out=ReadPoint(r),Remaining=r.ReadUInt16()*.001f };
            if(!book.IsOnline(c.Maker) || c.Remaining<=0 || c.Remaining>CurlLife+.001f ||
                c.At.x<-.1f || c.At.x>100.1f || c.At.z<-.1f || c.At.z>60.1f || c.At.y< -16.1f || c.At.y>4.1f ||
                Mathf.Abs(c.Out.sqrMagnitude-1)>.04f) throw new InvalidDataException("Ungültiger Goldspan.");
            c.Out=c.Out.normalized;
            return c;
        }
        static void WriteCurlChange(BinaryWriter w,CurlUpdate change)
        {
            if(change.Span.Maker==null) { w.Write((byte)0); return; }
            w.Write((byte)(change.Caught?2:1));
            WriteCurl(w,change.Span);
        }
        static CurlUpdate ReadCurlChange(BinaryReader r,Economy book)
        {
            byte mode=r.ReadByte();
            if(mode==0) return default;
            if(mode>2) throw new InvalidDataException("Unbekannter Goldspan.");
            return new CurlUpdate { Caught=mode==2,Span=ReadCurl(r,book) };
        }
        static GoldCurl[] ReadCurls(BinaryReader r,Economy ledger)
        {
            int n=r.ReadByte();
            if(n>Economy.MaxPlayers) throw new InvalidDataException("Zu viele Goldspäne.");
            var list=new GoldCurl[n];
            for(int i=0;i<n;i++)
            {
                list[i]=ReadCurl(r,ledger);
                for(int j=0;j<i;j++)
                    if(list[i].Maker==list[j].Maker) throw new InvalidDataException("Doppelter Goldspan.");
            }
            return list;
        }
    }
}
