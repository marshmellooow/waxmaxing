using UnityEngine;

namespace WaxMaxing.Play
{
    internal sealed class FindChime:MonoBehaviour
    {
        readonly AudioSource[] voice=new AudioSource[2];
        readonly AudioClip[] note=new AudioClip[2];
        void Awake()
        {
            for(int i=0;i<2;i++)
            {
                var t=new GameObject(i==0?"Schallgeber":"Antwortender Fund").transform;
                t.SetParent(transform,false);
                voice[i]=t.gameObject.AddComponent<AudioSource>();
                voice[i].playOnAwake=false;voice[i].spatialBlend=.93f;voice[i].minDistance=6;voice[i].maxDistance=32;
                voice[i].dopplerLevel=0;voice[i].rolloffMode=AudioRolloffMode.Linear;
                note[i]=WorkshopAudio.Asset(i==0?"transmit":"reply");
            }
        }
        internal void Strike(Vector3 at,bool reply)
        {
            int i=reply?1:0;
            voice[i].transform.position=at;
            voice[i].PlayOneShot(note[i],WorkshopAudio.Feedback);
        }
    }
}
