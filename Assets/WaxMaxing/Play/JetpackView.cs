using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed class JetpackView : MonoBehaviour
    {
        Transform shell,exhaust,carrier,cache,level,mount,rack;
        Workshop workshop;
        float target,amount=-1;
        readonly MeshRenderer[] streams=new MeshRenderer[2];
        readonly Transform[] needles=new Transform[2];
        readonly Transform[] fins=new Transform[2];
        MaterialPropertyBlock flow;
        float pressure,clock;
        bool running;
        public void Initialize(Workshop shop)
        {
            workshop=shop;
            mount=GetComponent<WorkerStride>().PackMount;
            level=shop.Turned("Füllstand",mount,Vector3.zero,new Color32(255,185,39,255),12,
                0,0,.013f,0,.014f,.004f,.014f,.19f,.011f,.195f,0,.195f);
        }

        void Jet(Workshop shop)
        {
            shell=new GameObject("Druckluftrucksack").transform; shell.SetParent(mount,false);
            WorkerToolModels.Scenery("SkyTank",shell);
            exhaust=new GameObject("Druckstrahlen").transform; exhaust.SetParent(shell,false);
            exhaust.localPosition=new Vector3(0,-.20f,-.09f);
            flow=new MaterialPropertyBlock();
            for(int side=-1;side<=1;side+=2)
            {
                var pos=new Vector3(.135f*side,0,-.09f);
                // Only the two live exhausts and gauge needles move independently.
                var stream=shop.Turned("Strahlkern",exhaust,new Vector3(pos.x,0,0),Workshop.Cream,16,
                    0,-.36f,.013f,-.27f,.031f,-.18f,.041f,-.10f,.035f,-.06f,.045f,-.01f,.041f,0,0,0);
                shop.SetExhaust(stream);
                int index=side>0?1:0;
                streams[index]=stream.GetComponent<MeshRenderer>();
                // The enamel dial reads from behind the wearer.
                needles[index]=new GameObject("Druckzeiger").transform;
                needles[index].SetParent(shell,false);
                needles[index].localPosition=new Vector3(pos.x,.075f,-.219f);
                needles[index].localRotation=Quaternion.Euler(0,0,72);
                shop.Part("Messingnadel",PrimitiveType.Cube,Vector3.up*.016f,
                    new Vector3(.004f,.034f,.003f),Workshop.Ink,needles[index]);
            }
            exhaust.gameObject.SetActive(false);
        }
        public void Show(bool equipped,bool thrust,float fill=0,bool winged=false,bool frame=false)
        {
            if(!equipped && !carrier)
            {
                carrier=WorkerToolModels.Scenery("WaxChurn",mount).transform;
                cache=WorkerToolModels.Scenery("WaxCache",carrier).transform;
            }
            if(equipped && !shell) Jet(workshop);
            if(shell && shell.gameObject.activeSelf!=equipped) shell.gameObject.SetActive(equipped);
            if(carrier && carrier.gameObject.activeSelf==equipped) carrier.gameObject.SetActive(!equipped);
            if(winged && equipped && !fins[0])
            {
                for(int i=0;i<2;i++)
                {
                    float side=i==0?-1:1;
                    var fin=WorkerToolModels.Scenery("SkyWing",shell).transform;
                    fin.localPosition=new Vector3(side*.237f,.136f,-.11f);
                    fin.localScale=new Vector3(side,1,1);
                    fin.localRotation=Quaternion.Euler(0,0,-side*50);
                    fins[i]=fin;
                }
            }
            if(fins[0] && fins[0].gameObject.activeSelf!=winged)
                foreach(var fin in fins) fin.gameObject.SetActive(winged);
            if(frame && !rack) rack=WorkerToolModels.Scenery("HoneyRack",mount).transform;
            if(rack)
            {
                if(rack.gameObject.activeSelf!=frame) rack.gameObject.SetActive(frame);
                rack.localPosition=equipped?new Vector3(0,.27f,-.174f):new Vector3(0,.051f,-.232f);
            }
            level.localPosition=equipped?new Vector3(0,-.013f,-.165f):new Vector3(-.157f,-.022f,-.179f);
            target=Mathf.Clamp01(fill);
            if(amount<0) UpdateLevel(target);
            running=equipped && thrust;
            if(!equipped && shell) { pressure=0; exhaust.gameObject.SetActive(false); }
        }

        void UpdateLevel(float value)
        {
            amount=value;
            level.gameObject.SetActive(value>0);
            level.localScale=new Vector3(1,Mathf.Max(.014f,value),1);
            if(!cache) return;
            float rise=Mathf.InverseLerp(.36f,1,value);
            cache.localPosition=Vector3.up*(.165f+.092f*rise);
            cache.gameObject.SetActive(rise>0);
        }

        void LateUpdate() { Advance(Time.deltaTime); }

        internal void Advance(float dt)
        {
            if(amount!=target) UpdateLevel(Mathf.MoveTowards(amount,target,dt*2.7f));
            if(!shell || !shell.gameObject.activeSelf) return;
            if(!running && pressure<=0 && !exhaust.gameObject.activeSelf) return;
            pressure=Mathf.MoveTowards(pressure,running?1:0,dt*(running?5:3.4f));
            clock=Mathf.Repeat(clock+dt,32);
            bool active=pressure>.001f;
            if(exhaust.gameObject.activeSelf!=active) exhaust.gameObject.SetActive(active);
            bool calm=ShiftPrefs.GetInt("look.steadyLight",0)!=0;
            float air=Mathf.SmoothStep(0,1,pressure);
            exhaust.localScale=new Vector3(1,air*(calm?1:1+.057f*Mathf.Sin(clock*16f)),1);
            flow.SetFloat("_FlowClock",calm?0:clock);
            flow.SetFloat("_FixedFlow",1);
            for(int i=0;i<streams.Length;i++)
            {
                streams[i].SetPropertyBlock(flow);
                needles[i].localRotation=Quaternion.Euler(0,0,Mathf.Lerp(72,-82,air)+(calm?0:air*4*Mathf.Sin(31*clock+i)));
                if(fins[i]) fins[i].localRotation=Quaternion.Euler(0,0,(i==0?-1:1)*
                    (Mathf.Lerp(-50,12,air)+(calm?0:air*3.1f*Mathf.Sin(16*clock))));
            }
        }
    }
}
