using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    internal sealed class WorkshopReceiver : MonoBehaviour
    {
        internal static readonly Vector3 Place=new Vector3(-2.38f,0,-4.88f);
        internal static readonly string[] Names=Werksprogramm.Names;
        internal static readonly int[] Dial={127,360,593,638,243,477};

        internal static readonly string[] NewFrequencies={"92,3","100,4"};
        internal static readonly Color DialInk=new Color32(64,54,43,255);

        // Saved station numbers are stable. 108 MHz is a single locked
        // frequency, not an upper bound on the number of free stations.
        internal static int SavedChannel(int id,bool hasTape,bool allowOff)
        {
            if(allowOff && id==-1) return -1;
            return id>=0 && id<Names.Length && (hasTape || id!=Werksprogramm.Tape) ? id : 0;
        }

        internal static (int station,int side) Following(int station,int side,bool mix,bool tape)
        {
            if(!mix) return (station,(side+1)%Werksprogramm.Records[station].Length);
            var order=Werksprogramm.Circuit;
            for(int i=0;i<order.Length;i++)
            {
                if(order[i].station!=station || order[i].side!=side) continue;
                do { i=(i+1)%order.Length; }
                while(!tape && order[i].station==Werksprogramm.Tape);
                return order[i];
            }
            throw new System.InvalidOperationException("Titel fehlt in der Senderfolge.");
        }
        // The printed records end with an unmetered release, never a beat
        // belonging to the next song. Only mix it under the next pickup.
        const float ReleaseSeconds=1.91f,BlendSeconds=1.44f;
        readonly int[] programme=new int[Names.Length];
        float blendTime,blendLength;
        bool automatic;
        double finishAt,heldAt;
        bool held;
        internal bool AllStations { get; set; }
        internal bool Pirate { get; set; }
        internal string CurrentTitle=>Station<0?"Werksradio aus":Werksprogramm.Records[Station][Side].title;
        internal int Side=>programme[LastStation];
        internal int Tracks=>Werksprogramm.Records[LastStation].Length;
        readonly AudioSource[] music=new AudioSource[2];
        readonly float[] fade=new float[2];
        readonly float[] fadeFrom=new float[2];
        int active=-1;
        bool isolated;
        float localVolume;
        Material fasciaMaterial;
        TextMesh standby,recordLabel;
        Renderer display;
        Transform needle;
        AudioSource selector;
        internal AudioSource ExpressMusic { get; private set; }
        bool onCourse,pausedMusic;
        float backing,duck,spotifyFade;
        internal bool FadeOutForSpotify { get; set; }
        internal bool InFinale { get; set; }
        AudioClip click,beacon;
        internal Texture2D Scale { get; private set; }
        internal int Station { get; private set; }=-1;
        internal int LastStation { get; private set; }
        internal float Volume=>isolated?localVolume:Mathf.Clamp01(ShiftPrefs.GetFloat("audio.music",.35f));
        internal AudioSource Voice=>active>=0?music[active]:null;
        internal bool Silent=>music[0].volume==0 && music[1].volume==0 && (!ExpressMusic || ExpressMusic.volume==0);
        internal bool Stopped=>!music[0].isPlaying && !music[1].isPlaying && (!ExpressMusic || !ExpressMusic.isPlaying);

        internal void Build(Workshop site,bool temporary,int station,int last)
        {
            isolated=temporary; localVolume=.35f;
            LastStation=SavedChannel(last,Pirate,false);
            transform.position=Place;
            var fixture=gameObject.AddComponent<BoxCollider>();
            fixture.center=new Vector3(0,.72f,0); fixture.size=new Vector3(1.30f,1.44f,.60f);
            gameObject.layer=8;
            if(Application.isBatchMode) return;
            WorkerToolModels.Scenery("Werksradio",transform);
            Scale=Resources.Load<Texture2D>("Werksradio/Skala");
            var face=GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name="Gläserne Senderskala";
            var hit=face.GetComponent<Collider>(); hit.enabled=false; Destroy(hit);
            face.transform.SetParent(transform,false);
            face.transform.SetLocalPositionAndRotation(new Vector3(0,1.225f,.226f),Quaternion.Euler(0,180,0));
            face.transform.localScale=new Vector3(1.172f,.515f,1);
            fasciaMaterial=new Material(Resources.Load<Shader>("FoundrySign")){mainTexture=Scale};
            fasciaMaterial.SetFloat("_ColorPrint",1);
            // The cabinet print must draw before all lettering, including
            // the more distant end of the dial when seen from an angle.
            fasciaMaterial.renderQueue=(int)RenderQueue.Transparent-1;
            var panel=face.GetComponent<MeshRenderer>(); panel.sharedMaterial=fasciaMaterial;
            panel.shadowCastingMode=ShadowCastingMode.Off; panel.receiveShadows=false;
            display=site.Script(WaxLabel.Duenenfunk,new Vector3(-.158f,1.177f,.232f),.49f,.123f,true,transform);
            standby=new GameObject("Empfang aus").AddComponent<TextMesh>();
            standby.transform.SetParent(transform,false);
            standby.transform.SetLocalPositionAndRotation(display.transform.localPosition,display.transform.localRotation);
            standby.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            standby.GetComponent<MeshRenderer>().sharedMaterial=standby.font.material;
            standby.fontSize=72; standby.characterSize=.009f; standby.anchor=TextAnchor.MiddleCenter;
            standby.alignment=TextAlignment.Center; standby.color=Workshop.Cream; standby.text="AUS";
            recordLabel=new GameObject("Laufender Titel").AddComponent<TextMesh>();
            recordLabel.transform.SetParent(transform,false);
            recordLabel.transform.SetLocalPositionAndRotation(new Vector3(-.14f,1.065f,.234f),display.transform.localRotation);
            recordLabel.font=standby.font;
            recordLabel.GetComponent<MeshRenderer>().sharedMaterial=standby.font.material;
            recordLabel.fontSize=64; recordLabel.characterSize=.00585f;
            recordLabel.anchor=TextAnchor.MiddleCenter; recordLabel.alignment=TextAlignment.Center;
            recordLabel.color=Workshop.Cream;
            // The cabinet and the menu share the same two intermediate ticks.
            for(int i=0;i<NewFrequencies.Length;i++)
            {
                var number=new GameObject("Frequenz "+NewFrequencies[i]).AddComponent<TextMesh>();
                number.transform.SetParent(transform,false);
                number.transform.SetLocalPositionAndRotation(
                    new Vector3((.5f-Dial[Werksprogramm.LoFi+i]/720f)*1.172f,1.357f,.229f),
                    display.transform.localRotation);
                number.font=standby.font;
                number.GetComponent<MeshRenderer>().sharedMaterial=standby.font.material;
                number.fontSize=56; number.characterSize=.0054f;
                number.anchor=TextAnchor.MiddleCenter; number.alignment=TextAlignment.Center;
                number.color=DialInk; number.text=NewFrequencies[i];
            }
            needle=site.Part("Roter Skalenzeiger",PrimitiveType.Cube,Vector3.zero,new Vector3(.007f,.046f,.004f),Workshop.Coral,transform).transform;
            for(int i=0;i<music.Length;i++)
            {
                var source=gameObject.AddComponent<AudioSource>();
                music[i]=source;
                source.playOnAwake=false; source.loop=false; source.volume=0;
                // Remains audible out in the quarry, with a small directional contribution by the cabinet.
                source.spatialBlend=.17f; source.minDistance=2; source.maxDistance=17;
                source.rolloffMode=AudioRolloffMode.Linear; source.dopplerLevel=0; source.priority=56;
            }
            selector=gameObject.AddComponent<AudioSource>(); selector.playOnAwake=false;
            selector.spatialBlend=0; selector.priority=98;
            click=WorkshopAudio.Asset("selector");
            beacon=WorkshopAudio.Asset("beacon");
            Tune(SavedChannel(station,Pirate,true),false);
        }

        internal void Tune(int station,bool feedback=true)
        {
            if(!selector || station==Werksprogramm.Tape && !Pirate || station< -1 || station>=Names.Length) return;
            if(station==Station && feedback) return;
            Cue(station,feedback,false);
        }

        internal void RestartSong()
        {
            if(selector && Station>=0) Cue(Station,true,false);
        }

        internal void PlaySong(int station,int side)
        {
            if(!selector || station<0 || station>=Names.Length ||
               station==Werksprogramm.Tape && !Pirate ||
               side<0 || side>=Werksprogramm.Records[station].Length) return;
            programme[station]=side;
            Cue(station,true,false);
        }

        internal void NextSong(bool auto=false)
        {
            if(!selector || Station<0) return;
            var next=Following(Station,Side,AllStations,Pirate);
            programme[next.station]=next.side;
            Cue(next.station,!auto,auto);
        }

        void Cue(int station,bool feedback,bool smooth)
        {
            blendTime=0;
            automatic=smooth;
            blendLength=smooth?BlendSeconds:active<0?.12f:.26f;
            int next=-1;
            if(station>=0)
            {
                string name=Werksprogramm.Records[station][programme[station]].file;
                var clip=Resources.Load<AudioClip>("Werksradio/"+name);
                if(!clip) throw new System.InvalidOperationException("Radiostück fehlt: "+name);
                next=fade[0]<fade[1]?0:fade[1]<fade[0]?1:active==0?1:0;
                var source=music[next];
                source.Stop(); source.volume=0; fade[next]=0;
                source.clip=clip;
                source.timeSamples=0;
                source.Play();
                finishAt=AudioSettings.dspTime+clip.length;
                if(held) { source.Pause(); heldAt=AudioSettings.dspTime; }
                LastStation=station;
            }
            for(int i=0;i<music.Length;i++) fadeFrom[i]=fade[i];
            active=next; Station=station;
            if(feedback) selector.PlayOneShot(click,WorkshopAudio.Feedback*.47f);
            standby.gameObject.SetActive(station<0);
            display.enabled=station>=0;
            recordLabel.text=station<0?string.Empty:CurrentTitle;
            if(station>=0)
            {
                WaxLettering.Apply(display,WaxLabel.Duenenfunk+station);
                float width=WaxLettering.Aspect(WaxLabel.Duenenfunk+station)*.122f;
                display.transform.localScale=new Vector3(width,.122f,1);
            }
            needle.localPosition=new Vector3((.5f-Dial[LastStation]/720f)*1.172f,1.309f,.232f);
        }

        internal void SetVolume(float value)
        {
            value=Mathf.Clamp01(value);
            if(isolated) localVolume=value;
            else ShiftPrefs.SetFloat("audio.music",value);
        }

        internal void ScannerBeat(float strength)
        {
            if(selector && beacon) selector.PlayOneShot(beacon,Volume*Mathf.Lerp(.26f,.76f,Mathf.Clamp01(strength)));
        }

        internal void Course(bool play,bool advancing,float elapsed)
        {
            if(!selector) return;
            if(play && !onCourse)
            {
                if(!ExpressMusic)
                {
                    ExpressMusic=gameObject.AddComponent<AudioSource>();
                    ExpressMusic.playOnAwake=false; ExpressMusic.spatialBlend=0;
                    ExpressMusic.priority=54;
                    ExpressMusic.clip=Resources.Load<AudioClip>("Werksradio/Eilschicht");
                }
                ExpressMusic.Stop(); ExpressMusic.volume=0;
                ExpressMusic.time=Mathf.Clamp(elapsed,0,89.9f);
                ExpressMusic.Play(); pausedMusic=false;
            }
            onCourse=play;
            if(!play || pausedMusic==!advancing) return;
            pausedMusic=!advancing;
            if(pausedMusic) ExpressMusic.Pause();
            else ExpressMusic.UnPause();
        }

        // Hold the record under the two scored sequences. Pausing a sprint
        // should not uncover an unrelated song. Spotify only changes gain.
        void HoldRecord(bool hold)
        {
            if(hold==held) return;
            held=hold;
            double now=AudioSettings.dspTime;
            if(hold) heldAt=now;
            else finishAt+=now-heldAt;
            foreach(var source in music)
            {
                if(!source.clip) continue;
                if(hold) source.Pause();
                else source.UnPause();
            }
        }

        void Update()
        {
            if(!selector) return;
            // Compressed streams report packet positions. Use the independent DSP clock as
            // a fallback on a long frame or when a platform momentarily returns zero.
            if(!held && active>=0 && (AudioSettings.dspTime>=finishAt-ReleaseSeconds ||
                (Voice.isPlaying && Voice.time>=Voice.clip.length-ReleaseSeconds)))
                NextSong(true);
            duck=Mathf.MoveTowards(duck,InFinale?1:0,Time.unscaledDeltaTime*(InFinale?3f:1.15f));
            // Temporary mix only. Preserve the radio slider, playback position,
            // equal-power crossfade and the separate finale fade.
            spotifyFade=Mathf.MoveTowards(spotifyFade,FadeOutForSpotify?1:0,Time.unscaledDeltaTime/(FadeOutForSpotify?.42f:1.35f));
            float level=Volume*(1-duck)*Mathf.SmoothStep(1f,0f,spotifyFade);
            if(ExpressMusic)
            {
                backing=Mathf.MoveTowards(backing,onCourse?1:0,Time.unscaledDeltaTime*2.7f);
                ExpressMusic.volume=Station<0?0:level*backing;
                if(!onCourse && backing==0 && (pausedMusic || ExpressMusic.isPlaying))
                { ExpressMusic.Stop(); pausedMusic=false; }
            }
            HoldRecord(backing>=1 || duck>=1);
            // Ease the incoming melody forward early enough to hear the first
            // note. Both voices use the same angle, keeping total power even.
            blendTime=Mathf.Min(blendTime+Time.unscaledDeltaTime,blendLength);
            float t=blendTime/blendLength;
            if(automatic) t=1-(1-t)*(1-t)*(1-t);
            for(int i=0;i<music.Length;i++)
            {
                fade[i]=Mathf.Lerp(fadeFrom[i],i==active?1:0,t);
                music[i].volume=level*(1-backing)*Mathf.Sin(fade[i]*Mathf.PI*.5f);
                if(i!=active && fade[i]==0 && music[i].clip)
                {music[i].Stop(); music[i].clip=null;}
            }
        }

        void OnDestroy()
        {
            if(fasciaMaterial) Destroy(fasciaMaterial);
        }
    }
}
