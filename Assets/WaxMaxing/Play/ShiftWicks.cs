using UnityEngine;
using WaxMaxing.Domain;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        WickCourse[] wickBeds;
        WickSculpture[] wickModels;
        Transform wickYard;
        Material wickPaint;
        readonly float[] wickPullAt=new float[Economy.WickCount];
        readonly bool[] wickPulledLong=new bool[Economy.WickCount];
        readonly string[] wickPuller=new string[Economy.WickCount];
        AudioSource wickVoice;
        AudioClip[] wickStrikes;
        AudioClip wickTear;
        int wickTake;
        int wickPrompt=-1,wickTrack=-1,wickRing=-1,wickRoute=-1;
        float wickCueAt=-10;

        void BindWicks()
        {
            ResetWicks();
            if(Stage<6 || field==null || !field.Dunes) return;
            wickBeds=new WickCourse[Economy.WickCount]; wickModels=new WickSculpture[wickBeds.Length];
            for(int i=0;i<wickBeds.Length;i++)
            {
                wickBeds[i]=new WickCourse(field,i); wickPullAt[i]=-10f;
            }
            if(Application.isBatchMode) return;
            wickYard=new GameObject("Dochtadern im Revier").transform;
            wickYard.SetParent(transform,false);
            wickPaint=new Material(Resources.Load<Shader>("WaxChip")){name="Fasern, Glut und Bernsteinband"};
            var source=new GameObject("Dochtknistern und Wachsband").transform;
            source.SetParent(wickYard,false);
            wickVoice=source.gameObject.AddComponent<AudioSource>(); wickVoice.playOnAwake=false;
            wickVoice.spatialBlend=.82f; wickVoice.dopplerLevel=0; wickVoice.minDistance=2.2f; wickVoice.maxDistance=21;
            wickVoice.rolloffMode=AudioRolloffMode.Linear;
            for(int i=0;i<wickModels.Length;i++)
            {
                var go=new GameObject("Dochtader "+(i+1)); go.transform.SetParent(wickYard,false);
                wickModels[i]=go.AddComponent<WickSculpture>(); wickModels[i].Bind(wickPaint,wickBeds[i]);
            }
        }
        void ResetWicks()
        {
            if(wickYard) { wickYard.gameObject.SetActive(false); Destroy(wickYard.gameObject); }
            if(wickPaint) Destroy(wickPaint);
            wickBeds=null; wickModels=null; wickVoice=null; wickStrikes=null; wickTear=null;
            wickPrompt=wickTrack=wickRing=wickRoute=-1; wickCueAt=-10;
        }
        void TickWicks(int ms)
        {
            if(wickBeds!=null) economy.AdvanceWicks(ms);
        }
        bool TryWickEcho(Vector3 origin,float radius,out Vector3 point)
        {
            point=default;
            if(wickBeds==null || radius<=0) return false;
            bool found=false; float nearest=radius*radius;
            for(int i=0;i<wickBeds.Length;i++)
            {
                if(economy.Wick(i).Phase>WickPhase.Exposed) continue;
                wickBeds[i].Settle();
                float distance=(origin-wickBeds[i].Root).sqrMagnitude;
                if(distance>=nearest) continue;
                nearest=distance; point=wickBeds[i].Root; found=true;
            }
            return found;
        }
        void WickFrame()
        {
            if(wickBeds==null || !rig || Application.isBatchMode) return;
            float now=Time.unscaledTime;
            for(int i=0;i<wickBeds.Length;i++)
            {
                var path=wickBeds[i]; var model=wickModels[i];
                bool near=(rig.transform.position-path.Root).sqrMagnitude<48*48;
                if(model.gameObject.activeSelf!=near) model.gameObject.SetActive(near);
                if(!near) continue;
                path.Settle();
                float t=(now-wickPullAt[i])/1.45f;
                bool pull=t>=0 && t<1 && !StillWax;
                var hand=path.End(wickPulledLong[i])+Vector3.up*.8f;
                if(pull && wickPuller[i]==net.LocalPlayerId)
                    hand=rig.Eye.transform.TransformPoint(new Vector3(.32f,-.26f,.62f));
                else if(pull && wickPuller[i]!=null && peers.TryGetValue(wickPuller[i],out var visitor))
                    hand=visitor.Hand?visitor.Hand.position:visitor.Feet+Vector3.up*.97f;
                model.Draw(economy.Wick(i),field.Revision,now,pull?t:-1,wickPulledLong[i],hand,StillWax,!owner);
            }
        }
        // The hand and the guest packet use the same eye line, even in shoulder view.
        // At the fork E cuts a loop directly. This also works above a hard layer of wax.
        static Vector3 WickRing(WickCourse path,bool far)=>path.Gate(far)+Vector3.up*.116f;

        static bool RingInReach(Vector3 origin,Vector3 target)
        {
            Vector3 delta=target-origin;
            float distance=delta.magnitude;
            return distance<=4.2f && !Physics.Raycast(origin,delta.normalized,Mathf.Max(0,distance-.20f),
                SolidSurfaces,QueryTriggerInteraction.Ignore);
        }

        static int AimedWickRing(WickCourse path,Vector3 origin,Vector3 aim)
        {
            float best=1;
            int choice=-1;
            for(int j=0;j<2;j++)
            {
                var point=WickRing(path,j!=0);
                var ray=point-origin;
                float along=Vector3.Dot(ray,aim);
                if(along<=0) continue;
                float tolerance=.205f+.063f*along;
                float error=(ray-aim*along).sqrMagnitude/(tolerance*tolerance);
                if(error>=best || !RingInReach(origin,point)) continue;
                best=error; choice=j;
            }
            return choice;
        }

        bool WickUse(Vector3 feet,bool use)
        {
            if(wickBeds==null || trial) return false;
            Vector3 eye=feet+Vector3.up*1.52f;
            for(int i=0;i<wickBeds.Length;i++)
            {
                var path=wickBeds[i]; var state=economy.Wick(i);
                var offset=feet-path.Root;
                if(state.Phase==WickPhase.Spent || offset.x*offset.x+offset.z*offset.z>160) continue;
                path.Settle();
                if(state.Phase==WickPhase.Buried || state.Phase==WickPhase.Exposed || state.Core)
                {
                    var target=state.Core?path.End(state.Long):path.Root;
                    if(!Reachable(eye,target+Vector3.up*.13f)) continue;
                    wickPrompt=i;
                    if(state.Phase==WickPhase.Buried)
                    {
                        context="Wachs unter dem Docht abschaben";
                        if(use) Say("Ziele auf den Fuß des Dochts und schabe dort das Wachs ab.");
                    }
                    else if(state.Phase==WickPhase.Exposed)
                    {
                        context="Docht anzünden";
                        if(use) Send(Act.Wick,i);
                    }
                    else
                    {
                        context="Honigwachs nehmen";
                        if(use && economy.Free(net.LocalPlayerId)==0) Say("Deine Tasche ist voll. Das Honigwachs wartet hier.");
                        else if(use) Send(Act.Wick,i+Economy.WickCount);
                    }
                    return true;
                }
                if(state.Phase!=WickPhase.Fork) continue;
                int ring=AimedWickRing(path,eye,PlayAim*Vector3.forward);
                if(ring<0 && (feet-path.Knot).sqrMagnitude>4.8f*4.8f) continue;
                wickPrompt=wickTrack=i; wickRing=ring;
                context="Dochtgabel";
                if(use && ring>=0) Send(Act.Wick,i+(2+ring)*Economy.WickCount);
                else if(use) wickCueAt=Time.unscaledTime;
                return true;
            }
            return false;
        }
        void WickCut(string who,WaxCutResult hit)
        {
            if(wickBeds==null || !owner || hit.MilliWu<=0 || hit.Status!=WaxCutStatus.Cut) return;
            var contact=new Vector3(hit.X,hit.Y,hit.Z);
            for(int i=0;i<wickBeds.Length;i++)
            {
                var path=wickBeds[i]; var state=economy.Wick(i);
                var offset=contact-path.Root;
                if(offset.x*offset.x+offset.z*offset.z>65) continue;
                path.Settle();
                if(state.Phase==WickPhase.Buried && (path.Root-contact).sqrMagnitude<.86f*.86f && economy.RevealWick(i))
                {
                    BroadcastEvent(who,Act.Wick,PackWick(i,0),path.Root); return;
                }
                if(state.Phase!=WickPhase.Fork) continue;
                float shallow=(path.Gate(false)-contact).sqrMagnitude,deep=(path.Gate(true)-contact).sqrMagnitude;
                if(Mathf.Min(shallow,deep)>.88f*.88f || !economy.SteerWick(i,deep<shallow)) continue;
                SendState();
                BroadcastEvent(who,Act.Wick,PackWick(i,deep<shallow?3:2),path.Gate(deep<shallow)); return;
            }
        }
        void WickCommand(string who,int arg,Vector3 feet,Vector3 aim)
        {
            if(wickBeds==null || (uint)arg>=wickBeds.Length*4) return;
            int mode=arg/Economy.WickCount, i=arg%Economy.WickCount;
            var path=wickBeds[i]; var state=economy.Wick(i);
            if(mode>=2)
            {
                if(state.Phase!=WickPhase.Fork) return;
                path.Settle();
                // Recheck the requested branch against the sender's accepted position.
                // A late tap must not redirect a spark somebody else already sent.
                if(AimedWickRing(path,feet+Vector3.up*1.52f,aim)!=mode-2) return;
                bool far=mode==3;
                if(!economy.SteerWick(i,far)) return;
                saveAt=Mathf.Min(saveAt,Time.unscaledTime+1);
                SendState();
                BroadcastEvent(who,Act.Wick,PackWick(i,far?3:2),path.Gate(far));
                return;
            }
            bool take=mode==1;
            if(take?!state.Core:state.Phase!=WickPhase.Exposed) return;
            path.Settle(); Vector3 target=take?path.End(state.Long):path.Root;
            if(!Reachable(feet+Vector3.up*1.52f,target+Vector3.up*.13f)) return;
            var before=economy.Encode(); int amount=0;
            if(take)
            {
                amount=economy.TakeWick(who,i);
                if(amount==0) return;
            }
            else if(!economy.LightWick(who,i)) return;
            if(!Save()) {economy=Economy.Decode(before); return;}
            SendState();
            BroadcastEvent(who,Act.Wick,PackWick(i,take?(state.Long?5:4):1,amount),target);
        }
        static int PackWick(int siteIndex,int kind,int amount=0) => (amount<<7)|(siteIndex<<3)|kind;
        void WickEvent(string who,int packed,Vector3 at)
        {
            int i=(packed>>3)&15,kind=packed&7;
            if(wickBeds==null || (uint)i>=wickBeds.Length || kind>5) return;
            if(kind>=4)
            {
                wickPuller[i]=who; wickPulledLong[i]=kind==5; wickPullAt[i]=Time.unscaledTime;
            }
            if(who!=net.LocalPlayerId && (rig.transform.position-at).sqrMagnitude>24*24) return;
            if(kind==0) Say("Docht freigelegt. Jetzt kannst du ihn anzünden.");
            else if(kind<=3)
            {
                if(who==net.LocalPlayerId || wickPrompt==i || (rig.transform.position-wickBeds[i].Knot).sqrMagnitude<25)
                    wickTrack=i;
            }
            else Say("Wachsband geborgen · "+Wu(packed>>7)+" WU Honigwachs");
            if(!wickVoice) return;
            wickVoice.transform.position=at+Vector3.up*.17f;
            if(wickStrikes==null)
            {
                wickStrikes=new[]{WorkshopAudio.Asset("wickStrike"),WorkshopAudio.Asset("wickStrike1"),WorkshopAudio.Asset("wickStrike2")};
                wickTear=WorkshopAudio.Asset("wickTear");
            }
            var clip=kind>=4?wickTear:wickStrikes[wickTake++%wickStrikes.Length];
            wickVoice.PlayOneShot(clip,Mathf.Clamp01(ShiftPrefs.GetFloat("audio.effects",.8f))*.68f);
        }
    }
}
