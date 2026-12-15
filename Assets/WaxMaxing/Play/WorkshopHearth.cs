using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        struct Chip
        {
            public Transform piece, carrier;
            public Vector3 offset, origin, target;
            public float releaseAt, duration;
            public bool first, flying, landed;
        }

        readonly Chip[] feed=new Chip[24];
        int nextChip, activeChips;
        bool smelting, boosted;
        float lastImpact=-10, draft;
        Mesh hearthMesh;
        Material hearthFinish, cinderFinish;
        ParticleSystem cinders;
        public event System.Action WaxLanded;

        static readonly int HearthMotion=Shader.PropertyToID("_MotionTime");
        static readonly int HearthHeat=Shader.PropertyToID("_Heat");
        static readonly int HearthImpact=Shader.PropertyToID("_ImpactAge");
        static readonly int HearthCalm=Shader.PropertyToID("_Calm");

        void BuildHearth()
        {
            // The glass sits between the model's inspection window and its cast-iron grate.
            // The liquid and crossed flare cards share its mesh and material.
            const int splashSides=24;
            var points=new Vector3[16+2*(splashSides+1)]; var uv=new Vector2[points.Length];
            var faces=new Vector2[points.Length]; var indices=new int[24+6*splashSides];
            void Card(int card,Vector3 mid,Vector3 right,Vector3 up,int mode)
            {
                int v=card*4, t=card*6;
                points[v]=mid-right-up; points[v+1]=mid+right-up; points[v+2]=mid+right+up; points[v+3]=mid-right+up;
                uv[v]=Vector2.zero; uv[v+1]=Vector2.right; uv[v+2]=Vector2.one; uv[v+3]=Vector2.up;
                for(int i=0;i<4;i++) faces[v+i]=new Vector2(mode,card);
                indices[t]=v; indices[t+1]=v+1; indices[t+2]=v+2; indices[t+3]=v; indices[t+4]=v+2; indices[t+5]=v+3;
            }
            Card(0,new Vector3(0,.50f,.884f),Vector3.right*.237f,Vector3.up*.237f,0);
            Card(1,new Vector3(0,1.524f,0),Vector3.right*.659f,Vector3.forward*.659f,1);
            Card(2,new Vector3(0,1.765f,.11f),new Vector3(.39f,0,.07f),Vector3.up*.255f,2);
            Card(3,new Vector3(0,1.735f,.11f),new Vector3(-.045f,0,.29f),Vector3.up*.225f,2);
            // The impact lifts a short scalloped sheet from the actual point where the first chip lands.
            for(int i=0;i<=splashSides;i++)
            {
                float u=i/(float)splashSides,angle=u*2*Mathf.PI;
                int v=16+i*2;
                for(int edge=0;edge<2;edge++)
                {
                    points[v+edge]=new Vector3(-.09f+Mathf.Cos(angle)*.012f,1.527f+edge*.012f,.13f+Mathf.Sin(angle)*.012f);
                    uv[v+edge]=new Vector2(u,edge); faces[v+edge]=new Vector2(3,0);
                }
                if(i==splashSides) continue;
                int f=24+6*i;
                indices[f]=v; indices[f+1]=v+1; indices[f+2]=v+2;
                indices[f+3]=v+2; indices[f+4]=v+1; indices[f+5]=v+3;
            }

            hearthMesh=new Mesh { name="Feuersicht, Schmelzbad und Gießflamme",vertices=points,uv=uv,uv2=faces,triangles=indices };
            hearthMesh.RecalculateBounds();
            var furnace=new GameObject("Feuerraum und Schmelzbad");
            furnace.transform.SetParent(transform,false); furnace.transform.position=new Vector3(Furnace.x,0,Furnace.z);
            furnace.AddComponent<MeshFilter>().sharedMesh=hearthMesh;
            var shader=Resources.Load<Shader>("HearthWax");
            hearthFinish=new Material(shader) { name="Glut und Bernsteinwachs" };
            var renderer=furnace.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=hearthFinish; renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;

            var emitter=new GameObject("Aufsteigende Glutfunken");
            emitter.transform.SetParent(furnace.transform,false);
            emitter.transform.localPosition=new Vector3(0,1.54f,.11f);
            cinders=emitter.AddComponent<ParticleSystem>();
            var main=cinders.main; main.playOnAwake=false; main.maxParticles=48; main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.gravityModifier=.095f; main.startColor=Color.white;
            var emission=cinders.emission; emission.enabled=false;
            var shape=cinders.shape; shape.enabled=false;
            var fade=cinders.sizeOverLifetime; fade.enabled=true; fade.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
            var sparks=emitter.GetComponent<ParticleSystemRenderer>();
            sparks.renderMode=ParticleSystemRenderMode.Billboard; sparks.shadowCastingMode=ShadowCastingMode.Off; sparks.receiveShadows=false;
            cinderFinish=new Material(shader) {name="Glutfunken"}; cinderFinish.SetFloat("_Cinder",1);
            sparks.sharedMaterial=cinderFinish;
            cinders.Play();
        }

        public void TipWax(Vector3 feet,int amount,Transform carrier,bool local)
        {
            if(amount<=0 || !hearthFinish) return;
            int count=Mathf.Clamp(2+amount/12000,2,4);
            for(int i=0;i<count;i++)
            {
                int n=nextChip; nextChip=(n+1)%feed.Length;
                ref var chip=ref feed[n];
                if(!chip.piece)
                {
                    chip.piece=WorkerToolModels.Scenery(n%3==0?"CreamLump":"HoneyLump",transform).transform;
                    chip.piece.GetComponentInChildren<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
                    chip.piece.gameObject.SetActive(false);
                }
                if(!chip.piece.gameObject.activeSelf) activeChips++;
                float side=i==0?-.03f:i==1?.032f:i==2?.004f:-.022f;
                chip.offset=new Vector3(side,.017f+.011f*i,(i%2-.5f)*.057f);
                chip.carrier=carrier;
                chip.origin=carrier ? carrier.TransformPoint(chip.offset) : feet+Vector3.up*1.06f;
                chip.target=new Vector3(Furnace.x+.09f*(i-1),1.519f,Furnace.z+.13f-.055f*(i%2));
                chip.releaseAt=Time.time+(local?.265f:.19f)+.051f*i;
                chip.duration=.40f+.035f*i;
                chip.first=i==0; chip.flying=false; chip.landed=false;
                chip.piece.localScale=new Vector3(1.06f-i*.065f,.91f,1.28f);
                chip.piece.SetPositionAndRotation(chip.origin,Quaternion.Euler(6+i*17,n*49,9-i*8));
                chip.piece.gameObject.SetActive(true);
            }
        }

        void LateUpdate()
        {
            if(!hearthFinish) return;
            float now=Time.time;
            bool calm=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            MoveWorkMarks(now,calm);
            if(activeChips>0)
            {
                for(int n=0;n<feed.Length;n++)
                {
                    ref var chip=ref feed[n];
                    if(!chip.piece || !chip.piece.gameObject.activeSelf) continue;
                    if(chip.landed)
                    {
                        float melt=Mathf.Clamp01((now-chip.releaseAt-chip.duration)/.46f);
                        chip.piece.localScale=new Vector3(1.12f,1-melt,1.28f)*(1-Mathf.SmoothStep(0,1,melt));
                        chip.piece.position=chip.target+new Vector3(.065f*melt,.013f-.028f*melt,.032f*melt);
                        if(melt>=1) { chip.piece.gameObject.SetActive(false); activeChips--; }
                        continue;
                    }
                    float t=Mathf.Clamp01((now-chip.releaseAt)/chip.duration);
                    if(!chip.flying && chip.carrier) chip.origin=chip.carrier.TransformPoint(chip.offset);
                    if(t>0) chip.flying=true;
                    chip.piece.position=Vector3.Lerp(chip.origin,chip.target,t)+Vector3.up*(1.42f*t*(1-t));
                    if(chip.flying) chip.piece.Rotate(135*Time.deltaTime,93*Time.deltaTime,71*Time.deltaTime);
                    if(t<1) continue;
                    chip.landed=true; chip.carrier=null;
                    if(!chip.first) continue;
                    lastImpact=now; WaxLanded?.Invoke();
                    int count=calm?2:QualitySettings.GetQualityLevel()==0?5:11;
                    for(int k=0;k<count;k++)
                    {
                        float angle=k*2.39996f+n, rise=.35f+.078f*(k%7);
                        var ember=new ParticleSystem.EmitParams {
                            position=chip.target+new Vector3(Mathf.Cos(angle)*.09f,.018f,Mathf.Sin(angle)*.09f),
                            velocity=new Vector3(.26f*Mathf.Cos(angle),rise,.22f*Mathf.Sin(angle)),
                            startLifetime=.34f+.055f*(k%5), startSize=.016f+.0055f*(k%4),rotation=k*43f };
                        cinders.Emit(ember,1);
                    }
                }
            }
            float age=Mathf.Min(3,now-lastImpact);
            float flare=Mathf.Clamp01(age*15)*Mathf.Exp(-4*age);
            float clock=calm ? 0 : now;
            float targetDraft=boosted && smelting?1:0;
            draft=calm?targetDraft:Mathf.MoveTowards(draft,targetDraft,Time.deltaTime*2.3f);
            hearthFinish.SetFloat(HearthHeat,(smelting?1:0)+draft*.8f);
            hearthFinish.SetFloat(HearthMotion,clock);
            hearthFinish.SetFloat(HearthImpact,age);
            hearthFinish.SetFloat(HearthCalm,calm?1:0);
            fire.intensity=calm ? (smelting?.66f:.24f) : (smelting?.72f:.24f)+flare*.85f+.045f*Mathf.Sin(clock*4.3f);
        }

        void ReleaseHearth()
        {
            if(hearthMesh) Destroy(hearthMesh);
            if(hearthFinish) Destroy(hearthFinish);
            if(cinderFinish) Destroy(cinderFinish);
            if(markInk) Destroy(markInk);
        }

        public void StopFurnace()
        {
            smelting=false; boosted=false; draft=0; lastImpact=-10; activeChips=0; HideWorkMarks();
            for(int i=0;i<feed.Length;i++)
            {
                if(feed[i].piece) feed[i].piece.gameObject.SetActive(false);
                feed[i].carrier=null;
            }
            if(cinders) cinders.Clear();
        }
    }
}
