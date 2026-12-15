using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.Domain;
using WaxMaxing.World;
using static WaxMaxing.Play.MotorMesh;

namespace WaxMaxing.Play
{
    internal sealed partial class MotorYard
    {
        Transform arch,medal;
        readonly Transform[] bulbs=new Transform[3];
        int gateSeen=-1,gateSlot=-1;
        float gateSince;

        // A single set of reused parts for the current camera. The projected
        // gates do not add colliders, shadows or replicated scene objects.
        Transform GatePiece(Transform parent,Mesh mesh,Vector3 position)
        {
            var t=Assembly(parent,mesh,position);
            var paint=t.GetComponent<MeshRenderer>();
            paint.shadowCastingMode=ShadowCastingMode.Off; paint.receiveShadows=false;
            return t;
        }
        void BuildGate()
        {
            var b=new MotorMesh();
            var amber=Ink(0xFFB520,10);
            var shade=Ink(0x8B3E29);
            var dark=Ink(0x07404B);
            for(int signum=-1;signum<=1;signum+=2)
            {
                float s=signum;
                b.Drum(P(s*1.04f,-1.15f,0),P(s*1.04f,.78f,0),.089f,dark,10,.068f);
                b.Drum(P(s*1.04f,-.89f,-.058f),P(s*1.04f,.75f,-.058f),.034f,amber,9);
                for(int i=0;i<3;i++)
                {
                    float y=.15f+i*.21f;
                    b.Drum(P(s*1.04f,y,0),P(s*1.04f,y+.066f,0),.099f,MotorBody.Brass,10);
                    b.Drum(P(s*1.04f,y+.019f,0),P(s*1.04f,y+.04f,0),.103f,MotorBody.LED,10);
                }
                var e=P(s*1.04f,.752f,0);
                var f=P(s*.676f,1.30f,0);
                b.Bar(e,f,.15f,.145f,shade,.03f);
                b.Bar(e+P(0,0,-.071f),f+P(0,0,-.071f),.079f,.066f,MotorBody.Lamp);
                b.Drum(e+P(0,0,-.095f),e+P(0,0,.1f),.116f,MotorBody.Brass,6);
                b.Drum(e+P(0,0,-.117f),e+P(0,0,-.085f),.078f,MotorBody.LED,6);
                b.Drum(f+P(0,0,-.102f),f+P(0,0,.1f),.112f,MotorBody.Brass,6);
                for(int j=0;j<2;j++)
                {
                    float start=s*(.87f-.134f*j);
                    for(int t=-1;t<=1;t+=2)
                        b.Bar(P(start,.716f+t*.128f,-.012f),P(start-s*.107f,.716f,-.012f),
                            .053f,.048f,j==0?amber:MotorBody.LED);
                }
            }
            b.Block(P(0,1.3f,0),P(1.38f,.154f,.163f),dark,.048f);
            b.Block(P(0,1.361f,-.067f),P(1.24f,.033f,.056f),MotorBody.Lamp,.015f);
            for(int i=0;i<3;i++)
                b.Drum(P((i-1)*.25f,1.3f,-.097f),P((i-1)*.25f,1.3f,-.074f),.09f,MotorBody.Coal,6);
            arch=GatePiece(lot,Bake(b,"Goldspur · Messbogen"),Vector3.zero);
            var dot=new MotorMesh();
            dot.Drum(P(0,0,-.02f),P(0,0,.018f),.075f,amber,6);
            var lightMesh=Bake(dot,"Goldspur · Treffer");
            for(int i=0;i<3;i++) bulbs[i]=GatePiece(arch,lightMesh,P((i-1)*.25f,1.3f,-.11f));
            var token=new MotorMesh();
            token.Drum(P(0,0,-.043f),P(0,0,.043f),.226f,MotorBody.Brass,6);
            token.Drum(P(0,0,-.055f),P(0,0,.055f),.189f,dark,6);
            for(int i=-1;i<=1;i+=2)
            {
                token.Block(P(0,.01f,.062f*i),P(.137f,.137f,.024f),amber,.009f,0,0,45);
                token.Block(P(0,-.081f,.062f*i),P(.072f,.071f,.024f),MotorBody.Lamp,.009f,0,0,45);
            }
            medal=GatePiece(arch,Bake(token,"Goldspur · Medaille"),P(0,1.655f,0));
        }

        void ShowGate(WaxMotor m,WaxField field,bool steady)
        {
            if(m==null || !m.GoldLine || m.GateMs<=0 || m.LiftMs>0)
            {
                if(arch) arch.gameObject.SetActive(false);
                gateSeen=gateSlot=-1; return;
            }
            if(!arch) BuildGate();
            if(gateSeen!=m.Gates || gateSlot!=m.Slot)
            { gateSeen=m.Gates; gateSlot=m.Slot; gateSince=clock; }
            arch.gameObject.SetActive(true);
            float ground=field.MotorGround(m.GateX,m.GateZ);
            arch.SetPositionAndRotation(P(m.GateX,ground,m.GateZ),Quaternion.Euler(0,m.GateYaw,0));
            float pop=steady?1:Mathf.SmoothStep(.84f,1,(clock-gateSince)*6f);
            arch.localScale=Vector3.one*(m.GateRadius*pop);
            for(int i=0;i<3;i++) bulbs[i].gameObject.SetActive(i<m.Streak%3 || (m.Streak>0 && m.Streak%3==0));
            medal.localPosition=P(0,1.655f+(steady?0:Mathf.Sin(clock*4.2f)*.037f),0);
            medal.localRotation=Quaternion.Euler(0,steady?0:Mathf.Sin(clock*2.7f)*28,0);
        }
    }
}
