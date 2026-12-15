using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using WaxMaxing.Domain;
using WaxMaxing.World;
using static WaxMaxing.Play.MotorMesh;

namespace WaxMaxing.Play
{
    internal sealed partial class MotorYard
    {
        sealed class Rig
        {
            public Transform root,chassis,blade,drum,bin;
            public Transform[] wheels;
            public float scale,roll,yaw,cutTime;
            public long wax;
            public int cargo;
            public bool placed;
        }
        readonly Transform lot;
        readonly Rig[] fleet=new Rig[3];
        readonly RenderTexture[] prints=new RenderTexture[3];
        readonly List<Mesh> hardware=new List<Mesh>();
        readonly Material metal,sign;
        readonly Mesh bin,courier;
        readonly Transform[] parcels=new Transform[7];
        readonly Vector3[] source=new Vector3[7];
        readonly float[] travel=new float[7];
        readonly int[] collected=new int[4];
        readonly MotorSpray spray;
        float clock;
        int previousWatch=-1;
        public Transform At(int slot)=>fleet[slot]?.root;
        public Texture Print(int slot)=>prints[slot];
        public void Visible(bool value) { if(lot) lot.gameObject.SetActive(value); }

        internal MotorYard()
        {
            lot=new GameObject("Wachsfuhrpark").transform;
            metal=new Material(Resources.Load<Shader>("MotorMetal")) {name="Email und Eisenguss"};
            sign=new Material(Resources.Load<Shader>("FoundrySign")) {name="Heckschild",mainTexture=Resources.Load<Texture2D>("WaxPrint/Wordmark")};
            sign.SetFloat("_ColorPrint",1);
            bin=Bake(MotorBody.Bin(),"Wachsladung");
            courier=Bake(Freighter(),"Werkpost");
            spray=new MotorSpray(lot,metal);
        }
        Mesh Bake(MotorMesh shape,string label)
        {
            var mesh=shape.Bake(label); hardware.Add(mesh); return mesh;
        }
        static Transform Pivot(Transform parent,string label,Vector3 position)
        {
            var t=new GameObject(label).transform;
            t.SetParent(parent,false); t.localPosition=position;
            return t;
        }
        Transform Assembly(Transform parent,Mesh mesh,Vector3 position)
        {
            var t=Pivot(parent,mesh.name,position);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=metal;
            return t;
        }
        Rig Build(WaxMotor m)
        {
            int slot=m.Slot;
            var model=new Rig {scale=MotorBody.Scale(slot)};
            model.root=Pivot(lot,m.Name,Vector3.zero);
            model.root.localScale=Vector3.one*model.scale;
            model.chassis=Assembly(model.root,Bake(MotorBody.Chassis(slot),"Fahrgestell"),Vector3.zero);
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name="WaxMaxing";
            var collider=quad.GetComponent<Collider>();
            collider.enabled=false; Object.Destroy(collider);
            quad.transform.SetParent(model.chassis,false);
            quad.transform.localPosition=P(0,1.056f,-1.382f);
            quad.transform.localRotation=Quaternion.Euler(-7,0,0);
            quad.transform.localScale=P(1.09f,.368f,1);
            var label=quad.GetComponent<MeshRenderer>();
            label.sharedMaterial=sign; label.shadowCastingMode=ShadowCastingMode.Off; label.receiveShadows=false;
            model.bin=Assembly(model.chassis,bin,P(0,1.126f,-.814f));
            var width=m.Swath*WaxField.Cell/model.scale;
            model.blade=Assembly(model.root,Bake(MotorBody.Blade(slot,width),"Schürfschild"),P(0,0,1.54f));
            if(slot!=0)
                model.drum=Assembly(model.blade,Bake(MotorBody.Cutter(slot,width),"Förderwendel"),P(0,.327f,.133f));
            int count=slot==1?5:2;
            var part=Bake(MotorBody.Wheel(slot),slot==2?"Hubturbine":slot==1?"Laufrad":"Stollenrad");
            model.wheels=new Transform[count*2];
            for(int i=0;i<model.wheels.Length;i++)
            {
                float s=i<count?1:-1,z=i%count;
                var point=slot==0?P(.91f*s,.424f,z==0?-.777f:.682f):
                    slot==1?P(1.224f*s,.412f,z*.417f-.865f):P(1.264f*s,1.006f,z==0?-.615f:.615f);
                model.wheels[i]=Assembly(model.root,part,point);
            }
            model.root.gameObject.SetActive(false);
            return fleet[slot]=model;
        }

        // All three small catalogue photographs share the live vehicle meshes.
        // Render once into transparent textures, then release the inspection camera.
        public void Catalogue(Economy book)
        {
            if(prints[0] || Application.isBatchMode) return;
            var lens=Pivot(lot,"Katalogkamera",Vector3.zero).gameObject.AddComponent<Camera>();
            lens.enabled=false; lens.allowHDR=false; lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=new Color(0,0,0,0);
            lens.nearClipPlane=.1f; lens.farClipPlane=21;
            lens.orthographic=true; lens.useOcclusionCulling=false;
            var urp=lens.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing=false; urp.renderShadows=false;
            urp.requiresColorOption=CameraOverrideOption.Off; urp.requiresDepthOption=CameraOverrideOption.Off;
            Vector3 stage=P(380,-220,110);
            for(int i=0;i<3;i++)
            {
                var rig=fleet[i]??Build(book.Motor(i));
                var t=rig.root;
                bool active=t.gameObject.activeSelf;
                Vector3 p=t.position;
                Quaternion q=t.rotation;
                t.gameObject.SetActive(true);
                t.SetPositionAndRotation(stage,Quaternion.identity);
                var target=stage+P(0,.922f,.21f)*rig.scale;
                lens.transform.position=target+P(-6.9f,4.5f,7.6f);
                lens.transform.LookAt(target);
                lens.orthographicSize=rig.scale*(1.555f+i*.054f);
                var tex=new RenderTexture(432,288,24,RenderTextureFormat.ARGB32)
                    {name=book.Motor(i).Name+" · Katalog",useMipMap=true,autoGenerateMips=true,filterMode=FilterMode.Trilinear};
                tex.Create(); prints[i]=tex;
                lens.targetTexture=tex;
                lens.Render();
                t.SetPositionAndRotation(p,q);
                t.gameObject.SetActive(active);
            }
            lens.targetTexture=null; Object.Destroy(lens.gameObject);
        }
        internal void Frame(WaxField field,Economy book,float dt,bool steady,int watch)
        {
            clock+=dt;
            bool chips=false;
            for(int i=0;i<3;i++)
            {
                var m=book.Motor(i);
                if(!book.MotorPool || book.Phase<m.UnlockPhase) continue;
                var r=fleet[i]??Build(m);
                if(r.placed && r.cargo>m.Stored && dt>0) LaunchParcel(i,r.root.position+Vector3.up*r.scale);
                r.cargo=m.Stored;
                if(r.placed && m.Raised>r.wax) r.cutTime=clock+.165f;
                r.wax=m.Raised;
                Position(r,m,field,dt,steady);
                if(watch==i && !steady && clock<r.cutTime && m.LiftMs<=0 && m.Blade)
                {
                    if(previousWatch!=i) spray.Reset();
                    chips=true;
                    spray.Run(r.blade,m.Swath*WaxField.Cell,dt,clock);
                }
            }
            if(!chips) spray.Hide();
            ShowGate(watch<0?null:book.Motor(watch),field,steady);
            previousWatch=watch;
            for(int i=0;i<4;i++)
            {
                var pad=book.Pads[i];
                if(pad.Placed && book.FreightOn && collected[i]>pad.Stored)
                    LaunchParcel(i+3,P(pad.Xcm,pad.Ycm,pad.Zcm)*.01f);
                collected[i]=pad.Stored;
            }
            ParcelFrame(dt,steady);
        }

        void Position(Rig r,WaxMotor m,WaxField field,float dt,bool steady)
        {
            bool fresh=!r.placed;
            if(fresh) { r.root.gameObject.SetActive(true); r.placed=true; }
            var root=r.root;
            float size=r.scale,aim=m.Heading;
            if(m.TurningMs>0) aim+=(m.Stripe/m.Length%2==0?-1:1)*180*(1-m.TurningMs/700f);
            float alpha=1-Mathf.Exp(-dt*17);
            float oldYaw=r.yaw;
            r.yaw=fresh || m.LiftMs>0?aim:Mathf.LerpAngle(r.yaw,aim,alpha);
            var heading=Quaternion.Euler(0,r.yaw,0);
            Vector3 f=heading*Vector3.forward,u=heading*Vector3.right;
            Vector3 ground=P(m.X,0,m.Z)-f*MotorBody.BladeOffset(m.Slot);
            // Suspension samples the bed at the four runners. Limit banking at
            // vertical cut faces, and let the articulated blade follow its own tip.
            float h0=Bed(field,ground+(.74f*f+.79f*u)*size);
            float h1=Bed(field,ground+(.74f*f-.79f*u)*size);
            float h2=Bed(field,ground+(-.74f*f+.79f*u)*size);
            float h3=Bed(field,ground+(-.74f*f-.79f*u)*size);
            float center=Bed(field,ground);
            float deck=(h0+h1+h2+h3)*.25f;
            float highest=Mathf.Max(Mathf.Max(h0,h1),Mathf.Max(h2,h3));
            float floor=Mathf.Max(Mathf.Clamp(center,deck-.3f,deck+.32f),highest-.58f);
            float pitch=Mathf.Clamp((h2+h3-h0-h1)*18/size,-24,24);
            float bank=Mathf.Clamp((h0+h2-h1-h3)*16/size,-20,20);
            float fly=Mathf.SmoothStep(0,1,m.LiftMs/(float)WaxMotor.LiftTime);
            ground.y=floor+fly*6.7f+(m.Slot==2?.09f+(steady?0:.04f*Mathf.Sin(clock*3.1f)):.035f);
            var facing=heading*Quaternion.Euler(pitch,0,bank);
            var old=root.position;
            bool jump=fresh || (ground-old).sqrMagnitude>100;
            root.position=jump?ground:Vector3.Lerp(old,ground,alpha);
            root.rotation=jump?facing:Quaternion.Slerp(root.rotation,facing,alpha);
            float step=jump?0:Vector3.Dot(root.position-old,f)/size;
            r.roll=Mathf.Repeat(r.roll+step*(m.Slot==1?268:135),360);
            float steer=Mathf.Clamp(Mathf.DeltaAngle(oldYaw,r.yaw)*7,-19,19);
            for(int j=0;j<r.wheels.Length;j++)
            {
                var wheel=r.wheels[j];
                if(m.Slot==2)
                    wheel.localRotation=Quaternion.Euler(0,(j<2?1:-1)*clock*(steady?90:425),0);
                else wheel.localRotation=Quaternion.Euler(0,m.Slot==0 && j%2==1?steer:0,0)*Quaternion.Euler(r.roll,0,0);
            }
            float fill=m.Stored/(float)m.Capacity;
            r.bin.gameObject.SetActive(fill>.005f);
            r.bin.localPosition=P(0,.76f+.427f*fill,-.813f);
            float cutHeight=field.MotorGround(m.X,m.Z);
            var tip=root.TransformPoint(P(0,0,1.54f));
            float lift=m.Blade?Mathf.Clamp((cutHeight+fly*6.7f-tip.y)/size,-.33f,.49f):.496f;
            r.blade.localPosition=Vector3.Lerp(r.blade.localPosition,P(0,lift,1.54f),jump?1:alpha);
            r.blade.localRotation=Quaternion.Lerp(r.blade.localRotation,Quaternion.Euler(m.Blade?0:-17,0,0),jump?1:alpha);
            if(r.drum && m.Busy && m.Blade && !m.Full && m.LiftMs<=0)
                r.drum.Rotate(Vector3.right,(steady?104:368)*dt,Space.Self);
            r.chassis.localRotation=Quaternion.Euler(steady?0:Mathf.Sin(clock*22)*Mathf.Min(.58f,Mathf.Abs(m.Speed)*.12f),0,steady?0:-steer*.11f);
        }
        static float Bed(WaxField field,Vector3 p)=>field.MotorGround(p.x,p.z);

        static MotorMesh Freighter()
        {
            var b=new MotorMesh();
            b.Block(Vector3.zero,P(.59f,.337f,.497f),MotorBody.Green,.097f);
            b.Block(P(0,.167f,0),P(.631f,.126f,.52f),MotorBody.Stripe,.057f);
            b.Block(P(0,0,-.243f),P(.123f,.294f,.046f),MotorBody.Brass,.02f);
            b.Block(P(0,.087f,.261f),P(.269f,.067f,.038f),MotorBody.LED,.014f);
            b.Drum(P(0,.186f,0),P(0,.33f,0),.113f,MotorBody.Brass);
            for(int s=-1;s<=1;s+=2)
            {
                b.Block(P(.398f*s,.234f,0),P(.339f,.048f,.237f),MotorBody.Bone,.021f,0,0,32*s);
                b.Block(P(.529f*s,.327f,0),P(.083f,.054f,.239f),MotorBody.Copper,.022f,0,0,32*s);
            }
            return b;
        }
        void LaunchParcel(int index,Vector3 p)
        {
            source[index]=p+Vector3.up*.39f;
            if(!parcels[index]) parcels[index]=Assembly(lot,courier,p);
            travel[index]=.01f;
        }
        void ParcelFrame(float dt,bool steady)
        {
            for(int i=0;i<parcels.Length;i++)
            {
                var box=parcels[i];
                if(!box || travel[i]<=0) continue;
                float t=travel[i]+=dt*.6f;
                if(t>=1 || steady) { box.gameObject.SetActive(false); travel[i]=0; continue; }
                box.gameObject.SetActive(true);
                Vector3 goal=Workshop.Furnace+Vector3.up*1.4f,from=source[i];
                float arch=Mathf.Sin(t*Mathf.PI);
                Vector3 position=Vector3.Lerp(from,goal,Mathf.SmoothStep(0,1,t));
                position.y+=arch*(6.4f+Mathf.Max(0,-from.y)+i*.45f);
                box.position=position;
                var heading=Vector3.ProjectOnPlane(goal-from,Vector3.up);
                box.rotation=Quaternion.LookRotation(heading.sqrMagnitude>.0001f?heading:Vector3.forward)*Quaternion.Euler(-28+56*t,0,Mathf.Sin(16*t)*9);
            }
        }

        // Run after the final camera pose. A parcel heading to the furnace can
        // otherwise fly straight through the chase lens every two seconds.
        internal void ClearSight(Transform eye,int watch)
        {
            var origin=eye.position;
            for(int i=0;i<parcels.Length;i++)
            {
                var box=parcels[i];
                if(!box || travel[i]<=0) continue;
                float d=(box.position-origin).sqrMagnitude;
                float amount=Mathf.Clamp01(Mathf.Sin(travel[i]*Mathf.PI)*4);
                box.localScale=Vector3.one*(amount*(d>=16?1:Mathf.SmoothStep(0,1,(Mathf.Sqrt(d)-.8f)/3.2f)));
            }
            // Parked vehicles and other drivers can cross the camera boom.
            // Only hide the obstructing model locally, never its job or cargo.
            var focus=watch>=0?At(watch):null;
            var ray=focus?focus.position+Vector3.up-origin:Vector3.zero;
            float length=Mathf.Max(.01f,ray.sqrMagnitude);
            foreach(var r in fleet)
            {
                if(r==null || !r.placed) continue;
                Vector3 center=r.root.position+r.root.up*(.84f*r.scale)-origin;
                float t=focus?Mathf.Clamp(Vector3.Dot(center,ray)/length,0,.81f):0;
                float width=(focus?1.26f:1.04f)*r.scale+(r.root.gameObject.activeSelf?0:.19f);
                bool visible=focus==r.root || (center-ray*t).sqrMagnitude>=width*width;
                if(r.root.gameObject.activeSelf!=visible) r.root.gameObject.SetActive(visible);
            }
        }
        internal void Dispose()
        {
            lot.gameObject.SetActive(false);
            Object.Destroy(lot.gameObject);
            foreach(var mesh in hardware) Object.Destroy(mesh);
            foreach(var tex in prints) if(tex) { tex.Release(); Object.Destroy(tex); }
            spray.Dispose(); Object.Destroy(metal); Object.Destroy(sign);
        }
    }
}
