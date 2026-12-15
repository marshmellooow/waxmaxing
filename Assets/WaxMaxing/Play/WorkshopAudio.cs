using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class WorkshopAudio : MonoBehaviour
    {
        AudioSource machine,hopper,coins,liquidSource;
        float liquidTarget,liquidPitch=1,load;
        bool running;
        int mint;
        double nextCoin,nextDrop,nextWarning;
        string warning;

        // A missing audio preference inherits a previously reduced effects
        // level. Opening the menu or playing a cue never writes preferences.
        internal const string FeedbackKey="audio.feedback";
        internal static float FeedbackDefault {get;private set;}=.62f;
        internal static float Feedback=>Mathf.Clamp01(ShiftPrefs.GetFloat(FeedbackKey,FeedbackDefault));
        static float Effects=>Mathf.Clamp01(ShiftPrefs.GetFloat("audio.effects",.8f));
        static float Machines=>Mathf.Clamp01(ShiftPrefs.GetFloat("audio.machines",.7f));

        // Imported clips are shared by all emitters. Unity owns their lifetime.
        internal static AudioClip Asset(string key)
        {
            var clip=Resources.Load<AudioClip>("Werkklang/"+key);
            if(!clip) Debug.LogError("Werkklang fehlt: "+key);
            return clip;
        }

        public void Init(Workshop workshop)
        {
            if(machine || Application.isBatchMode) return;
            FeedbackDefault=Mathf.Min(.62f,Effects);
            InitSoundscape();
            var mount=new GameObject("Klang am Einzug").transform;
            mount.SetParent(transform,false);
            mount.position=workshop.transform.TransformPoint(Workshop.Furnace);
            machine=Source(mount.gameObject,1,115);
            machine.clip=stock["machine"];
            machine.loop=true;
            machine.volume=0;
            machine.Play();
            hopper=Source(mount.gameObject,.92f,90);
            hopper.clip=stock["pour"];
            coins=Source(gameObject,0,85);
            liquidSource=Source(gameObject,0,56);
            liquidSource.loop=true;
            liquidSource.volume=0;
            ApplyLevels();
        }

        static AudioSource Source(GameObject parent,float spatial,int priority)
        {
            var source=parent.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=spatial;
            source.dopplerLevel=0;
            source.minDistance=1.7f;
            source.maxDistance=17f;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.priority=priority;
            return source;
        }

        public void Pour(bool open,float amount,bool wax)
        {
            if(!liquidSource) return;
            liquidTarget=open?(wax?.56f:.49f):0;
            if(!open) return;
            var clip=stock[wax?"wachsstrom":"metallstrom"];
            liquidPitch=Mathf.Lerp(.91f,1.08f,amount);
            if(liquidSource.clip!=clip)
            {
                liquidSource.Stop();
                liquidSource.volume=0;
                liquidSource.clip=clip;
            }
            if(!liquidSource.isPlaying) liquidSource.Play();
        }

        public void EndPour() {liquidTarget=0;}
        public void SetFurnace(bool busy) {running=busy;}
        internal void CutSucceeded() {warning=null;}

        public void Cue(string code)
        {
            if(!machine) return;
            double time=AudioSettings.dspTime;
            switch(code)
            {
                case "coin":
                    if(time<nextCoin) return;
                    nextCoin=time+1.6;
                    coins.clip=stock["mint"+(mint++%3)];
                    coins.Play();
                    return;
                case "deposit":
                    CutSucceeded();
                    if(time<nextDrop) return;
                    nextDrop=time+.54;
                    hopper.PlayOneShot(hopper.clip);
                    return;
                case "hard": case "full":
                    // Repeated refused cuts extend the same warning, never
                    // retrigger it while the player holds down the work key.
                    bool repeat=code==warning && time<nextWarning;
                    nextWarning=time+2.6;
                    warning=code;
                    if(!repeat) PlayStock(code,.77f,bus:Bus.Hint);
                    return;
                case "aufstieg": case "fundsignal":
                    PlayStock(code,.83f,bus:Bus.Milestone,cooldown:2.6);
                    return;
                case "study": case "order": case "find": case "upgrade":
                case "goldrush": case "medal": case "cup": case "festival":
                    PlayStock(code,.92f,bus:Bus.Reward,cooldown:.82);
                    return;
                case "ready": case "pressfull":
                    PlayStock(code,.78f,bus:Bus.Hint,cooldown:1.35);
                    return;
                case "count": case "race":
                    PlayStock(code,.95f,bus:Bus.Hint,cooldown:.24);
                    return;
                case "melli": case "fips": case "luma": case "rosi":
                case "die": case "camera": case "sample":
                    PlayStock(code,.83f,bus:Bus.Hint,cooldown:.12);
                    return;
                case "bloom": case "chord":
                    PlayStock(code,.75f,bus:Bus.Hint,cooldown:.32);
                    return;
                case "ritzen": case "lathe":
                    PlayStock(code,.73f,cooldown:.135);
                    return;
                case "launch":
                    PlayStock("lift",.65f);
                    return;
                default:
                    PlayStock(code,.83f,cooldown:.095);
                    return;
            }
        }

        void Update()
        {
            if(!machine) return;
            load=Mathf.MoveTowards(load,running && Time.timeScale>0?1:0,Time.unscaledDeltaTime*2.5f);
            ApplyLevels();
            MixSoundscape();
        }

        void ApplyLevels()
        {
            float fx=Effects,machines=Machines;
            machine.pitch=.89f+.15f*load;
            machine.volume=(.022f+.176f*load)*machines;
            MixMotors(machines);
            hopper.volume=.71f*fx;
            coins.volume=.48f*Feedback;
            if(liquidSource.isPlaying || liquidTarget>0)
            {
                liquidSource.pitch=Mathf.Lerp(liquidSource.pitch,liquidPitch,1-Mathf.Exp(-16*Time.unscaledDeltaTime));
                liquidSource.volume=Mathf.MoveTowards(liquidSource.volume,liquidTarget*fx,Time.unscaledDeltaTime*6);
                if(liquidTarget==0 && liquidSource.volume==0) liquidSource.Stop();
            }
        }
    }
}
