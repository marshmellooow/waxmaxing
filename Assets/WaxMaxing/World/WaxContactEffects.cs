using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;

namespace WaxMaxing.World
{
    public sealed class WaxContactEffects : MonoBehaviour
    {
        static readonly Color[] Pigments={
            new Color(1f,.76f,.33f),new Color(1f,.56f,.40f),new Color(.57f,.87f,.77f),new Color(.69f,.62f,.84f)
        };
        readonly ParticleSystem[] particles=new ParticleSystem[4];
        readonly AudioSource[] voices=new AudioSource[10];
        readonly int[] lastTake={-1,-1,-1,-1,-1,-1};
        public const int Takes=6;
        readonly AudioClip[,] contacts=new AudioClip[6,Takes];
        readonly float[] playedAt={-2,-2,-2,-2,-2,-2};
        Material particleMaterial,vapourMaterial;
        Mesh curls,drops,flakes;
        CastShavings castShavings;
        // A busy group can send more than thirty cuts per second. Keep four
        // voices free for this player's hand, even in a crowded excavation.
        const int PersonalVoices=4;
        readonly double[] release=new double[10];
        readonly System.Random takes=new System.Random(4813);
        double nextDistant;

        void Awake()
        {
            particleMaterial=new Material(Resources.Load<Shader>("WaxChip")) { name="Wachsspaene" };
            curls=MakeCurl();
            drops=PressedChip("Gezogener Wachstropfen",8,.68f,.84f);
            flakes=PressedChip("Abgelöste Wachsscholle",5,.93f,.28f);
            vapourMaterial=new Material(Resources.Load<Shader>("WaxContactVapour")) {name="Warmer Wachsdunst"};
            CreateEmitter(0,"Wachsscheiben",curls,120);
            CreateEmitter(1,"Wachstropfen",drops,90);
            CreateEmitter(2,"Warmluft",null,36);
            CreateEmitter(3,"Wachsschollen",flakes,56);
            for(int i=0;i<voices.Length;i++)
            {
                var go=new GameObject("Werkzeugkontakt");
                go.transform.SetParent(transform,false);
                var source=go.AddComponent<AudioSource>();
                source.playOnAwake=false; source.spatialBlend=.88f; source.minDistance=1; source.maxDistance=16;
                source.dopplerLevel=0;
                source.rolloffMode=AudioRolloffMode.Linear; source.priority=i<PersonalVoices?84:170;
                voices[i]=source;
            }
            for(int family=0;family<contacts.GetLength(0);family++)
            for(int take=0;take<Takes;take++) contacts[family,take]=LoadContact(family,take);
        }
        void CreateEmitter(int index,string label,Mesh mesh,int limit)
        {
            bool vapour=mesh==null;
            var go=new GameObject(label);
            go.transform.SetParent(transform,false);
            var fx=go.AddComponent<ParticleSystem>();
            fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=fx.main;
            main.loop=true; main.playOnAwake=false; main.startLifetime=.45f; main.startSpeed=0;
            main.startSize3D=true; main.startRotation3D=true;
            main.maxParticles=limit; main.gravityModifier=vapour?-.045f:.58f;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            var shape=fx.shape; shape.enabled=false;
            var emission=fx.emission; emission.enabled=false;
            var shrink=fx.sizeOverLifetime; shrink.enabled=true;
            shrink.size=new ParticleSystem.MinMaxCurve(1,vapour?AnimationCurve.Linear(0,.34f,1,1.23f):new AnimationCurve(
                new Keyframe(0,.78f),new Keyframe(.12f,1),new Keyframe(.63f,.92f),new Keyframe(1,0)));
            if(vapour)
            {
                var opacity=fx.colorOverLifetime; opacity.enabled=true;
                var fade=new Gradient();
                fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(.72f,.19f),new GradientAlphaKey(0,1)});
                opacity.color=new ParticleSystem.MinMaxGradient(fade);
            }
            var spin=fx.rotationOverLifetime; spin.enabled=true;
            float roll=vapour?.20f:4.5f;
            spin.z=new ParticleSystem.MinMaxCurve(-roll,roll);
            var renderer=go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=vapour?ParticleSystemRenderMode.Billboard:ParticleSystemRenderMode.Mesh;
            if(mesh) renderer.mesh=mesh;
            renderer.sharedMaterial=vapour?vapourMaterial:particleMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
            fx.Play();
            particles[index]=fx;
        }
        static Mesh PressedChip(string name,int sides,float shoulder,float tip)
        {
            var points=new Vector3[sides*2+2];
            var indices=new int[sides*12];
            points[sides*2]=Vector3.down*.42f;
            points[sides*2+1]=new Vector3(.09f,tip,.08f);
            for(int i=0;i<sides;i++)
            {
                float angle=2*Mathf.PI*i/sides;
                var edge=new Vector3(Mathf.Cos(angle)*.48f,0,Mathf.Sin(angle)*.48f);
                points[i]=edge+Vector3.down*.18f;
                points[i+sides]=edge*shoulder+Vector3.up*.14f;
                int next=(i+1)%sides,k=i*12;
                indices[k]=i; indices[k+1]=sides*2; indices[k+2]=next;
                indices[k+3]=i; indices[k+4]=i+sides; indices[k+5]=next;
                indices[k+6]=next; indices[k+7]=i+sides; indices[k+8]=next+sides;
                indices[k+9]=i+sides; indices[k+10]=sides*2+1; indices[k+11]=next+sides;
            }
            var mesh=new Mesh {name=name,vertices=points,triangles=indices};
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }
        static Mesh MakeCurl()
        {
            const int segments=12;
            var points=new Vector3[(segments+1)*3]; var indices=new int[segments*12];
            for(int i=0;i<=segments;i++)
            {
                float t=i/(float)segments,a=(t-.5f)*3.7f;
                float radius=.24f+.06f*t,w=.26f*(.15f+.85f*Mathf.Sin(Mathf.PI*t));
                var center=new Vector3(Mathf.Sin(a)*radius+(.47f*t)-.23f,Mathf.Cos(a)*radius,t*.12f);
                points[3*i]=center+new Vector3(0,.015f,-w);
                points[3*i+1]=center+Vector3.up*.042f;
                points[3*i+2]=center+new Vector3(.012f,-.018f,w);
                if(i==segments) continue;
                for(int k=0;k<2;k++)
                {
                    int p=3*i+k,h=12*i+k*6;
                    indices[h]=p; indices[h+1]=p+1; indices[h+2]=p+3;
                    indices[h+3]=p+1; indices[h+4]=p+4; indices[h+5]=p+3;
                }
            }
            var mesh=new Mesh {name="Geschälte Wachsspirale",vertices=points, triangles=indices};
            mesh.RecalculateNormals(); mesh.RecalculateBounds(); return mesh;
        }

        public void PlayContact(Vector3 at,int material,int toolId,bool sound,Vector3? worker=null,BladeProfile blade=default(BladeProfile),bool local=true)
        {
            if ((uint)toolId>5) return;
            var cam=Camera.main;
            float distance=cam!=null?Vector3.Distance(cam.transform.position,at):0;
            if (distance>24) return;
            bool molten=toolId==4 || toolId==5, heat=toolId==3;
            int amount=heat?3:toolId==2?7:toolId==5?9:toolId==0?3:5;
            Color pigment=Pigments[Mathf.Clamp(material,0,3)];
            bool steady=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            if (distance>8 || steady || QualitySettings.GetQualityLevel()==0) amount=Mathf.Max(1,amount/2);
            Vector3 origin=worker??(cam?cam.transform.position:at+Vector3.back);
            Vector3 pull=Vector3.ProjectOnPlane(origin-at,Vector3.up).normalized;
            Vector3 side=Vector3.Cross(pull,Vector3.up);
            if(!blade.IsEmpty && toolId<=1 && distance<=14 && !Application.isBatchMode)
            {
                if(!castShavings) castShavings=gameObject.AddComponent<CastShavings>();
                var outward=pull.sqrMagnitude>.01f?-pull:Vector3.ProjectOnPlane(cam?cam.transform.forward:Vector3.forward,Vector3.up);
                castShavings.Peel(at,outward,worker.HasValue?origin+Vector3.up*1.5f:origin,blade,pigment,steady);
                amount=steady?0:1;
            }
            for(int i=0;i<amount;i++)
            {
                bool mist=heat || molten && i==amount-1 && amount>1;
                bool slab=toolId==2 && i%2==0;
                int index=mist?2:slab?3:molten?1:0;
                float scale=Random.Range(.7f,1.25f);
                var particle=new ParticleSystem.EmitParams();
                float width=toolId==5?.19f:toolId==2?.09f:.035f;
                particle.position=at+Vector3.up*.045f+side*Random.Range(-width,width)+Random.insideUnitSphere*.018f;
                particle.velocity=mist ? Vector3.up*Random.Range(.28f,.63f)+side*Random.Range(-.12f,.12f) :
                    pull*Random.Range(.32f,.86f)+side*Random.Range(-.66f,.66f)+Vector3.up*Random.Range(.65f,slab?1.65f:1.22f);
                particle.startColor=mist?new Color(1,.89f,.70f,steady?.39f:.66f):
                    Color.Lerp(pigment,molten?new Color(1,.59f,.21f):Color.white,Random.Range(.12f,.30f));
                particle.startLifetime=mist?Random.Range(.38f,.64f):Random.Range(.31f,.55f);
                particle.rotation3D=mist?Vector3.forward*Random.Range(-18f,18f):new Vector3(Random.value*130,Random.value*180,Random.value*90);
                if(mist) particle.startSize3D=new Vector3(.26f,.34f,.26f)*scale;
                else if(slab) particle.startSize3D=new Vector3(.20f,.085f,.16f)*scale;
                else if(molten) particle.startSize3D=new Vector3(.077f,.113f,.081f)*scale;
                else particle.startSize3D=new Vector3(.22f,.125f,.095f)*(toolId==0?.74f:1)*scale;
                particles[index].Emit(particle,1);
            }
            if(!sound || distance>16 || Application.isBatchMode) return;
            double now=AudioSettings.dspTime;
            if(!local && now<nextDistant) return;
            int voice=local?0:PersonalVoices,end=local?PersonalVoices:voices.Length;
            while(voice<end && now<release[voice]) voice++;
            if(voice==end) return;
            var source=voices[voice];
            source.transform.position=at;
            source.pitch=(.962f+.076f*(float)takes.NextDouble())*(material==1?.93f:material==2?1.073f:material==3?.874f:1);
            float space=Time.unscaledTime-playedAt[toolId];
            float gain=local?Mathf.Lerp(.42f,.59f,Mathf.InverseLerp(.08f,.36f,space)):.243f;
            source.volume=Mathf.Clamp01(ShiftPrefs.GetFloat("audio.effects",.8f))*gain*(.93f+.1f*(float)takes.NextDouble());
            if(local) playedAt[toolId]=Time.unscaledTime;
            else nextDistant=now+.068;
            int take=lastTake[toolId]<0?takes.Next(Takes):(lastTake[toolId]+takes.Next(1,Takes))%Takes;
            source.clip=contacts[toolId,take]; lastTake[toolId]=take;
            release[voice]=now+source.clip.length/source.pitch;
            source.Play();
        }
        static AudioClip LoadContact(int family,int take)
        {
            string key="Abbau/Wachskontakt "+family+"-"+take;
            var clip=Resources.Load<AudioClip>(key);
            if(!clip) throw new System.InvalidOperationException("Werkzeugklang fehlt. "+key);
            return clip;
        }
        void OnDestroy()
        {
            if (particleMaterial!=null) Destroy(particleMaterial);
            if(vapourMaterial) Destroy(vapourMaterial);
            if(drops) Destroy(drops);
            if(flakes) Destroy(flakes);
            if(curls) Destroy(curls);
        }
    }
}
