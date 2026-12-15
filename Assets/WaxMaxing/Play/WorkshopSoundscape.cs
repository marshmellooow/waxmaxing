using System.Collections.Generic;
using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class WorkshopAudio
    {
        readonly Dictionary<string,AudioClip> stock=new Dictionary<string,AudioClip>();
        // Keep footsteps, menu feedback and milestones on separate voices.
        // An occupied source is never re-pitched by the next one-shot.
        enum Bus { Action, Hint, Reward, Milestone }
        const int HintStart=7,RewardStart=11,MilestoneVoice=14;
        readonly AudioSource[] foley=new AudioSource[MilestoneVoice+1];
        readonly float[] gain=new float[MilestoneVoice+1];
        readonly double[] busyUntil=new double[MilestoneVoice+1];
        readonly Dictionary<string,double> allowed=new Dictionary<string,double>();
        readonly Dictionary<string,TakeSet> takes=new Dictionary<string,TakeSet>();
        float density=1;
        sealed class TakeSet
        {
            readonly AudioClip[] clips;
            int index;
            internal TakeSet(List<AudioClip> group) {clips=group.ToArray();}
            internal AudioClip Next()
            {
                var clip=clips[index];
                index=(index+1)%clips.Length;
                return clip;
            }
        }

        void PrepareTakes()
        {
            foreach(var pair in stock)
            {
                if(!stock.ContainsKey(pair.Key+"1")) continue;
                var group=new List<AudioClip>{pair.Value};
                for(int n=1;stock.TryGetValue(pair.Key+n,out var clip);n++) group.Add(clip);
                takes[pair.Key]=new TakeSet(group);
            }
        }
        readonly AudioSource[] pressVoices=new AudioSource[4];
        readonly AudioClip[] piston=new AudioClip[4];
        int pressVoice;
        double pressAt;
        AudioSource dunes,chimneys,thrusters,deep,wings,lift,anthem;
        float outside,below,airborne,activity,gaitDamp,nearBee;
        int shoe,buzz;
        double nextHover,nextFracture;
        int fracture;
        int liquid;
        double nextLiquid;
        AudioSource snow,roller;
        float skidSpeed,skidEdge;
        void InitSoundscape()
        {
            foreach(var clip in Resources.LoadAll<AudioClip>("Werkklang")) stock[clip.name]=clip;
            PrepareTakes();
            for(int i=0;i<foley.Length;i++) foley[i]=Source(gameObject,0,i<HintStart?125:69);
            for(int i=0;i<pressVoices.Length;i++)
            {
                var mount=new GameObject("Kolben der Thermopresse");
                mount.transform.SetParent(transform,false);
                pressVoices[i]=Source(mount,.97f,192);
                pressVoices[i].maxDistance=11;
                piston[i]=stock["piston"+i];
            }
            dunes=Atmosphere("dunes");
            chimneys=Atmosphere("factory");
            thrusters=Atmosphere("jet");
            deep=Atmosphere("cavern");
            snow=Atmosphere("glide");
            var wingSource=new GameObject("Mellis Flügelschlag");
            wingSource.transform.SetParent(transform,false);
            wings=Source(wingSource,.92f,177);
            wings.clip=stock["wing"]; wings.loop=true; wings.volume=0;
            wings.minDistance=1.1f; wings.maxDistance=5.6f;
            wings.Play();
        }
        AudioSource Atmosphere(string key)
        {
            var source=Source(gameObject,0,161);
            if(stock.TryGetValue(key,out var clip))
            {
                source.loop=true; source.clip=clip; source.volume=0;
                source.Play();
            }
            return source;
        }
        internal void Listen(Vector3 at,bool work,bool thrust,float energy,Transform bee,int pilot=0)
        {
            if(!dunes) return;
            buzz=pilot;
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0,.1f);
            float yard=Mathf.Clamp01(1-Vector3.Distance(at,Workshop.Furnace)/26f);
            outside=Mathf.MoveTowards(outside,1-yard,dt*.7f);
            below=Mathf.MoveTowards(below,Mathf.InverseLerp(-1,-9,at.y),dt*.9f);
            airborne=Mathf.MoveTowards(airborne,work && thrust?1:0,dt*(thrust?6:3));
            gaitDamp=Mathf.MoveTowards(gaitDamp,work?1:.24f,dt*1.6f);
            activity=Mathf.MoveTowards(activity,work?energy:0,dt*2);
            float flutter=0;
            if(bee)
            {
                var p=bee.position;
                float movement=Mathf.Clamp01((wings.transform.position-p).magnitude/Mathf.Max(.001f,6*dt));
                wings.transform.position=p;
                flutter=work?(.16f+.84f*movement)*Mathf.Clamp01(bee.localScale.x):0;
            }
            nearBee=Mathf.MoveTowards(nearBee,flutter,dt*2.35f);
        }
        internal void Skid(float speed,float brake)
        {
            float mix=1-Mathf.Exp(-Time.unscaledDeltaTime*13);
            skidSpeed=Mathf.Lerp(skidSpeed,Mathf.Clamp01(speed/9.6f),mix);
            skidEdge=Mathf.Lerp(skidEdge,brake,mix);
        }
        internal void Drive(Vector3? at,float fullness)
        {
            if(!dunes) return;
            if(at.HasValue)
            {
                if(!roller)
                {
                    var mount=new GameObject("Nächstes Rollwerk");
                    mount.transform.SetParent(transform,false);
                    roller=Source(mount,.98f,185);
                    roller.maxDistance=12; roller.minDistance=1.5f;
                    roller.loop=true; roller.clip=stock["runner"]; roller.volume=0;
                }
                roller.transform.position=at.Value;
                roller.pitch=1.035f-.095f*fullness;
                if(!roller.isPlaying) roller.Play();
            }
            if(!roller) return;
            float gain=at.HasValue?Machines*.44f:0;
            roller.volume=Mathf.MoveTowards(roller.volume,gain,Time.unscaledDeltaTime*2.7f);
            if(roller.volume==0 && roller.isPlaying) roller.Stop();
        }
        void MixSoundscape()
        {
            if(!dunes) return;
            float fx=Effects;
            float nature=Mathf.Clamp01(ShiftPrefs.GetFloat("audio.nature",.6f))*gaitDamp;
            float machinery=Machines*gaitDamp;
            dunes.volume=nature*(.102f+.246f*outside)*(1-.9f*below)*(1-.24f*activity);
            chimneys.volume=machinery*(.184f-.163f*outside)*(1-.8f*below)*(1-.18f*activity);
            deep.volume=nature*below*.44f;
            thrusters.volume=fx*airborne*.34f;
            thrusters.pitch=.78f+.27f*airborne;
            snow.volume=fx*skidSpeed*(.53f+.36f*skidEdge);
            snow.pitch=.684f+.64f*skidSpeed+.216f*skidEdge;
            wings.volume=nature*nearBee*.183f;
            wings.pitch=(buzz==1?1.13f:buzz==2?.59f:buzz==3?.441f:.725f)+.137f*nearBee;
            double now=AudioSettings.dspTime;
            int playing=0;
            for(int i=0;i<HintStart;i++) if(now<busyUntil[i]) playing++;
            float target=1/Mathf.Sqrt(1+.22f*Mathf.Max(0,playing-2));
            density=Mathf.MoveTowards(density,target,Time.unscaledDeltaTime*(target<density?6:1.55f));
            float feedback=Feedback;
            for(int i=0;i<foley.Length;i++)
                foley[i].volume=gain[i]*(i<HintStart?fx*density:feedback);
        }

        bool PlayStock(string key,float amplitude=1,float pitch=1,Bus bus=Bus.Action,double cooldown=0)
        {
            if(!stock.TryGetValue(key,out var clip)) return false;
            double now=AudioSettings.dspTime;
            if(allowed.TryGetValue(key,out var until) && now<until) return false;
            int first=bus==Bus.Action?0:bus==Bus.Hint?HintStart:bus==Bus.Reward?RewardStart:MilestoneVoice;
            int end=bus==Bus.Action?HintStart:bus==Bus.Hint?RewardStart:bus==Bus.Reward?MilestoneVoice:foley.Length;
            for(int i=first;i<end;i++)
            {
                if(now<busyUntil[i]) continue;
                var source=foley[i];
                if(takes.TryGetValue(key,out var group)) clip=group.Next();
                pitch=Mathf.Clamp(pitch,.72f,1.24f);
                gain[i]=Mathf.Clamp01(amplitude);
                source.volume=gain[i]*(bus==Bus.Action?Effects*density:Feedback);
                source.pitch=pitch;
                source.clip=clip;
                source.Play();
                busyUntil[i]=now+clip.length/pitch;
                if(cooldown>0) allowed[key]=now+cooldown;
                return true;
            }
            return false;
        }
        internal void Step(bool wax,float impact)
        {
            if(stock.Count==0) return;
            int index=shoe++%4;
            PlayStock((wax?"soft":"deck")+index,Mathf.Lerp(.48f,.89f,impact),1.035f-impact*.18f);
            if(impact>.44f) PlayStock("land",impact*.71f,1.08f-impact*.18f,cooldown:.18);
        }
        internal void Liquid(int material,int amount,bool sweep)
        {
            double now=AudioSettings.dspTime;
            if(now<nextLiquid) return;
            nextLiquid=now+.28;
            float weight=Mathf.Clamp01(amount/2450f);
            float pitch=(material==1?.91f:material==2?1.12f:material==3?.83f:1)*Mathf.Lerp(1.09f,.927f,weight);
            PlayStock("honey"+(liquid++%4),sweep?.71f:.29f+.19f*weight,pitch);
        }
        internal void Fracture(int mass,float distance)
        {
            double now=AudioSettings.dspTime;
            if(now<nextFracture) return;
            float weight=Mathf.Clamp01(mass/2500f);
            float gain=(.48f+.45f*weight)*Mathf.Clamp01(1-distance/13);
            PlayStock("fault"+(fracture++%4),gain,1.18f-weight*.35f);
            nextFracture=now+.102;
        }
        internal void PressPulse(Vector3 at,Vector3 ear)
        {
            double now=AudioSettings.dspTime;
            if(!dunes || (at-ear).sqrMagnitude>121 || now<pressAt) return;
            var source=pressVoices[pressVoice++&3];
            source.transform.position=at;
            source.clip=piston[(pressVoice+(pressVoice>>2))&3];
            source.pitch=.94f+.026f*(pressVoice%5);
            source.volume=Machines*.35f;
            source.Play();
            pressAt=now+.136;
        }
        internal void LiftOff(float music)
        {
            if(!stock.TryGetValue("lift",out var engine) || !stock.TryGetValue("sunrise",out var score))
            { Cue("launch"); return; }
            if(!lift) { lift=Source(gameObject,0,32); anthem=Source(gameObject,0,34); }
            lift.Stop(); anthem.Stop();
            lift.clip=engine; anthem.clip=score;
            lift.volume=.577f*Mathf.Clamp01(ShiftPrefs.GetFloat("audio.machines",.7f));
            anthem.volume=Mathf.Clamp01(music);
            double at=AudioSettings.dspTime+.044;
            lift.PlayScheduled(at); anthem.PlayScheduled(at);
        }
        internal void DrawTool(int tool)
        {
            warning=null;
            PlayStock("gear",.62f,1.08f-.03f*tool,cooldown:.14);
        }
        internal void ComboHit(int combo)
        {
            PlayStock("chain",Mathf.Lerp(.51f,.82f,combo/5f),.97f+.02f*Mathf.Min(combo,5),Bus.Hint,.16);
        }
        internal void Sounding(float depth,bool open)
        {
            if(open) PlayStock("chord",.69f,1,Bus.Hint,.36);
            else PlayStock(depth<.1f?"tick":"sample",.58f,Mathf.Lerp(1.11f,.86f,depth/8),Bus.Hint,.21);
        }
        internal void KeySound(bool click)
        {
            double now=AudioSettings.dspTime;
            if(!click && now<nextHover) return;
            nextHover=now+(click?.39:.27);
            PlayStock(click?"button":"hover",click?.68f:.21f,1,Bus.Hint,click?.065:.26);
        }
    }
}
