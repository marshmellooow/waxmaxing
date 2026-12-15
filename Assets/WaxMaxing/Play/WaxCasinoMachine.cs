using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    internal sealed class WaxCasinoMachine : MonoBehaviour
    {
        internal const float Duration=2.85f;
        internal static readonly string[] Names={"Honigwalze","Dochtrad"};
        internal static Vector3 Place(int index)=>new Vector3(index==0?21:23.6f,0,-5.76f);
        readonly Transform[] rotors=new Transform[3], drops=new Transform[5];
        readonly float[] starts=new float[3],targets=new float[3];
        Transform handle;
        AudioSource voice;
        AudioClip ratchet,register;
        int machine,result,lastTooth;
        float began;
        bool quiet,paid;
        internal float? TestTime;

        internal void Build(Workshop site,int index)
        {
            machine=index;transform.localPosition=Place(index);
            var box=gameObject.AddComponent<BoxCollider>();
            box.center=new Vector3(0,1.16f,0);box.size=new Vector3(1.66f,2.32f,.85f);
            gameObject.layer=8;
            if(!Application.isBatchMode)
            {
                WorkerToolModels.Scenery(index==0?"Honigwalze":"DochtradGehause",transform);
                if(index==0)
                {
                    for(int i=0;i<3;i++)
                    {
                        rotors[i]=WorkerToolModels.Scenery("HonigwalzeTrommel",transform).transform;
                        // Viewed from the north, the first digit sits at positive world X.
                        rotors[i].localPosition=new Vector3((1-i)*.408f,1.648f,.31f);
                    }
                    handle=WorkerToolModels.Scenery("HonigwalzeHebel",transform).transform;
                    handle.localPosition=new Vector3(-.854f,1.421f,.175f);
                }
                else
                {
                    rotors[0]=WorkerToolModels.Scenery("DochtradScheibe",transform).transform;
                    rotors[0].localPosition=new Vector3(0,1.71f,.382f);
                }
                for(int i=0;i<drops.Length;i++)
                {
                    drops[i]=site.Turned("Ausgeworfene Wachspastille",transform,Vector3.zero,
                        i%2==0?new Color32(244,184,83,255):Workshop.Cream,9,
                        0,-.009f,.037f,-.009f,.042f,0,.035f,.012f,0,.012f);
                    drops[i].gameObject.SetActive(false);
                }
                voice=gameObject.AddComponent<AudioSource>();
                voice.playOnAwake=false;voice.spatialBlend=.93f;voice.dopplerLevel=0;
                voice.minDistance=2.3f;voice.maxDistance=14;voice.rolloffMode=AudioRolloffMode.Linear;
                ratchet=WorkshopAudio.Asset("ratchet"+index);
                register=WorkshopAudio.Asset("register"+index);
            }
            enabled=false;
        }
        internal void Settle(int roll)
        {
            result=roll;enabled=false;
            for(int i=0;i<rotors.Length;i++)
                if(rotors[i]) {targets[i]=StopAngle(i);Angle(i,targets[i]);}
            if(handle) handle.localRotation=Quaternion.identity;
            foreach(var drop in drops) if(drop) drop.gameObject.SetActive(false);
        }
        float StopAngle(int i)=>machine==0?90*((result>>(2*i))&3):45*result;
        void Angle(int i,float degrees)
        {
            rotors[i].localRotation=machine==0?Quaternion.Euler(degrees,0,0):Quaternion.Euler(0,0,degrees);
        }
        internal void StartSpin(int roll,bool calm)
        {
            if(!rotors[0]) return;
            Settle(result);result=roll;quiet=calm;lastTooth=0;paid=false;
            for(int i=0;i<rotors.Length;i++)
            {
                if(!rotors[i]) continue;
                starts[i]=targets[i];
                targets[i]=starts[i]+Mathf.Repeat(StopAngle(i)-starts[i],360)+360*(machine==0?2+i:4);
            }
            began=Time.unscaledTime;enabled=true;Pose(0);
        }
        void Update()
        {
            float age=TestTime??(Time.unscaledTime-began);
            Pose(age);
            if(age>=Duration && !TestTime.HasValue) Settle(result);
        }
        internal void Pose(float age)
        {
            if(!rotors[0]) return;
            float turn=0;
            for(int i=0;i<rotors.Length;i++)
            {
                if(!rotors[i]) continue;
                float length=machine==0?1.17f+i*.365f:1.98f;
                float t=Mathf.Clamp01((age-.09f)/length);
                float eased=1-Mathf.Pow(1-t,2.30f);
                float angle=Mathf.Lerp(starts[i],targets[i],eased);
                if(quiet) angle=t>=1?targets[i]:starts[i];
                Angle(i,angle);
                if(i==0) turn=Mathf.Abs(angle-starts[i]);
            }
            if(handle) handle.localRotation=Quaternion.Euler(quiet?0:57*Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.50f)),0,0);
            float level=Mathf.Clamp01(ShiftPrefs.GetFloat("audio.effects",.8f));
            int tooth=Mathf.FloorToInt(turn/(machine==0?43:32));
            if(!quiet && tooth>lastTooth) {voice.PlayOneShot(ratchet,level*.43f);lastTooth=tooth;}
            bool win=Economy.CasinoMultiplier(machine,result)>0;
            if(age>=2.04f && win && !paid) {voice.PlayOneShot(register,level*.80f);paid=true;}
            for(int i=0;i<drops.Length;i++)
            {
                float t=(age-2.04f-i*.052f)/.52f;
                bool show=win && !quiet && t>=0 && t<=1;
                if(drops[i].gameObject.activeSelf!=show) drops[i].gameObject.SetActive(show);
                if(!show) continue;
                drops[i].localPosition=new Vector3((i-2)*(.024f+.033f*t),.765f+.16f*t-.50f*t*t,.442f+.28f*t);
                drops[i].localRotation=Quaternion.Euler(10+280*t,i*61,24*t);
            }
        }
    }
}
