using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        Material beacon;
        SkyFreight cargoLine;
        internal float? SampleDay;
        internal Transform Airship => cargoLine ? cargoLine.Vessel : null;
        internal Transform DeliverySkip => cargoLine ? cargoLine.Car : null;
        internal Transform FrontSkip => cargoLine ? cargoLine.NearCar() : null;
        internal Vector3 VesselAt(float seconds)=>cargoLine.VesselAt(seconds);
        internal void Valley(float width,float depth)
        {
            if(width<90 || depth<50) return;
            towerIndex=0;
            if(!beacon)
            {
                beacon=new Material(Resources.Load<Shader>("BeaconWax")){name="Talfeuer"};
                beacon.SetColor("_LightTint",Color.white);
            }
            // Each beacon has a distinct silhouette and a clear sight line from a different
            // end of the quarry. The silhouettes are navigational landmarks underground too.
            Taper(-14,28,1.09f,22);
            Taper(-17,34,.68f,154);
            Taper(-11,48,1.34f,116);
            Taper(9,depth+13,.94f,-9);
            Taper(16,depth+16,1.48f,47);
            Taper(39,depth+24,.92f,-24);
            Taper(64,depth+9,1.32f,141);
            Taper(72,depth+17,.70f,74);
            Taper(width+11,depth-7,1.64f,-161);
            Taper(width+18,18,.93f,-130);
            Taper(width+21,11,.59f,88);
            Taper(width-19,-29,1.37f,169);
            Taper(48,-23,.84f,163);
            Taper(-24,-29,1.22f,130);
            var woods=new System.Random(18431);
            for(int i=0;i<78;i++)
            {
                // Islands of blue-green firs leave gaps onto the far cliffs.
                int side=i%4;
                float a=(float)woods.NextDouble(),b=(float)woods.NextDouble();
                float x=side<2?(side==0?-1:1)*(7.87f+b*16)+(side==0?0:width):a*(width+26)-13;
                float z=side<2?a*(depth+10)+1:side==2?depth+6+b*14:-16-b*14;
                if(z<0 && x<25 || Mathf.Sin(x*.24f+z*.13f)>.66f) continue;
                float scale=.43f+1.23f*(float)woods.NextDouble();
                Model("HoneyPine",new Vector3(x,ApronSurface(x,z)-.23f*scale,z),a*423,scale);
            }
            for(int n=0;n<75;n++)
            {
                float f=(float)woods.NextDouble();
                float x=n%3==0?f*width:n%3==1?-5f-.72f*f:width+4.87f+f*1.2f;
                float z=n%3==0?depth+5.6f:f*depth;
                Model("ApronFlowers",new Vector3(x,ApronSurface(x,z)-.062f,z),f*721,.66f+(float)woods.NextDouble()*1.23f);
            }
            var go=new GameObject("Die Talpost");
            go.transform.SetParent(SceneryParent,false);
            cargoLine=go.AddComponent<SkyFreight>();
            var towers=new Vector3[5];
            for(int n=0;n<towers.Length;n++)
            {
                float x=-7.65f,z=-1.05f+20.5f*n;
                towers[n]=new Vector3(x,ApronSurface(x,z)-.25f,z);
            }
            cargoLine.Open(towers,Paint(new Color32(54,41,38,255)));
            MillTown(cargoLine);
        }

        Transform HillModel(string model,float x,float z,float yaw,float size)
        {
            float baseY=ApronSurface(x,z);
            float inset=model=="SpruceGrove"?.48f:.28f;
            var part=Model(model,new Vector3(x,baseY-inset*size,z),yaw,size);
            if(model=="SpruceGrove") part.GetComponentInChildren<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
            return part.transform;
        }

        void MillTown(SkyFreight freight)
        {
            // The western settlement frames the open gate. Keep the southern
            // works, the candle beacons and all walkable ground clear.
            void Mill(float x,float z,float yaw,float size)
            {
                var country=HillModel("Windmill",x,z,yaw,size);
                var rotor=WorkerToolModels.Scenery("Sails",country).transform;
                rotor.localPosition=new Vector3(0,8.517f,4.145f);
                freight.AddWheel(rotor);
            }
            void House(float x,float z,float yaw,float size,bool tall=false)
            { HillModel(tall?"GableHouse":"Milkman",x,z,yaw,size); }
            Mill(-31,-9,59,1.22f);
            Mill(33,-37,24,1.03f);
            Mill(96,85,-151,1.31f);
            House(-18,-3,66,.94f,true); House(-24,2,85,.78f);
            House(-34,4,99,1.13f,true); House(-22,-13,70,1.13f);
            House(-41,-7,69,1.18f); House(-13,-23,34,.76f,true);
            House(27,-24,23,.88f); House(34,-24,11,1.08f,true);
            House(43,-31,-12,.9f); House(51,-35,-6,.76f,true);
            House(96,72,-142,.96f); House(103,78,-129,.79f,true);
            House(90,78,-168,1.02f,true); House(80,87,176,.96f);
            var copses=new Vector2[]{new Vector2(-14,-.4f),new Vector2(-24,10),new Vector2(-32,13),
                new Vector2(-19,-18),new Vector2(-38,-16),new Vector2(-28,-28),new Vector2(-12,-33),
                new Vector2(6,-35),new Vector2(16,-26),new Vector2(28,-34),new Vector2(38,-19),
                new Vector2(50,-28),new Vector2(64,-24),new Vector2(94,-18),new Vector2(118,-9),
                new Vector2(119,28),new Vector2(114,46),new Vector2(104,68),new Vector2(90,70),
                new Vector2(81,76),new Vector2(49,83),new Vector2(32,75),new Vector2(4,73),
                new Vector2(-10,68),new Vector2(-27,55),new Vector2(-25,22)};
            for(int i=0;i<copses.Length;i++)
            {
                var p=copses[i];
                HillModel("SpruceGrove",p.x,p.y,(i*57+13)%173,.52f+(i%6)*.122f);
            }
        }

        void Taper(float x,float z,float scale,float yaw)
        {
            float h=ApronSurface(x,z);
            var tower=Model("TallowPinnacle",new Vector3(x,h-.41f*scale,z),yaw,scale).transform;
            int slot=System.Array.IndexOf(Assigned,towerIndex++);
            if(slot>=0)
            {
                lights[slot]=tower;
                originalWax[slot]=tower.GetComponentInChildren<MeshRenderer>();
                commissioned[slot]=null;
            }
            TestFlame(tower);
            var dir=new Vector3(50-x,0,30-z).normalized;
            var at=tower.position+dir*scale*2.54f;
            at.y=ApronSurface(at.x,at.z)-scale*.36f;
            Model("WaxBluff",at,Quaternion.LookRotation(dir).eulerAngles.y,scale*.83f);
        }
    }

    // No colliders or state changes. The twin lines sag on the same parabolas used
    // by the carriers. The loop goes round the two terminal drums without popping.
    internal sealed class SkyFreight : MonoBehaviour
    {
        internal Transform Vessel { get; private set; }
        internal Transform Car => cars[0];
        readonly Transform[] props=new Transform[2],cars=new Transform[8];
        readonly List<Transform> wheels=new List<Transform>();
        internal void AddWheel(Transform mill) { wheels.Add(mill); }
        Vector3[] masts;
        const float Wheel=1.419f;
        Mesh wire;
        float length,arc,total;

        Transform Item(string name,Vector3 position)
        {
            var t=WorkerToolModels.Scenery(name,transform).transform;
            t.localPosition=position;
            return t;
        }

        internal void Open(Vector3[] pillars,Material cable)
        {
            masts=pillars;
            foreach(var at in masts) Item("CableSaddle",at);
            length=masts[masts.Length-1].z-masts[0].z;
            arc=Mathf.PI*Wheel;
            total=2*(length+arc);
            var vertices=new List<Vector3>(); var indices=new List<int>();
            const int rings=208,sides=5;
            for(int j=0;j<rings;j++)
            {
                float d=total*j/rings;
                Vector3 c=Point(d),forward=Point(d+.022f)-Point(Mathf.Repeat(d-.022f,total));
                Vector3 lateral=Vector3.Cross(Vector3.up,forward).normalized;
                Vector3 up=Vector3.Cross(forward,lateral).normalized;
                for(int s=0;s<sides;s++)
                {
                    float a=2*Mathf.PI*s/sides;
                    vertices.Add(c+(up*Mathf.Cos(a)+lateral*Mathf.Sin(a))*.042f);
                    int x=j*sides+s,y=j*sides+(s+1)%sides,z=(x+sides)%(rings*sides),w=(y+sides)%(rings*sides);
                    indices.Add(x);indices.Add(z);indices.Add(y);
                    indices.Add(z);indices.Add(w);indices.Add(y);
                }
            }
            wire=new Mesh {name="Geflochtenes Tragseil"};
            wire.SetVertices(vertices);wire.SetTriangles(indices,0);wire.RecalculateNormals();
            gameObject.AddComponent<MeshFilter>().sharedMesh=wire;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial=cable;
            for(int i=0;i<cars.Length;i++) cars[i]=Item("CableSkip",Point(i*total/cars.Length));
            Vessel=Item("ParcelShip",Vector3.zero);
            for(int i=0;i<2;i++)
            {
                var t=props[i]=Item("ParcelRotor",Vector3.zero);
                t.SetParent(Vessel,false);
                t.localPosition=new Vector3(-2.075f,-4.57f,i==0?-2.35f:2.35f);
            }
            Tick(0,false);
        }

        Vector3 Point(float d)
        {
            int side=d<length+arc?1:-1;
            float t=side==1?d:d-length-arc;
            if(t>=length)
            {
                float a=(t-length)/Wheel;
                return masts[side==1?masts.Length-1:0]+new Vector3(side*Wheel*Mathf.Cos(a),11.815f,side*Wheel*Mathf.Sin(a));
            }
            float sample=(side==1?t:length-t)/length*(masts.Length-1);
            int k=Mathf.Clamp((int)sample,0,masts.Length-2);
            float f=sample-k;
            return Vector3.Lerp(masts[k],masts[k+1],f)+new Vector3(side*Wheel,11.815f-4.24f*f*(1-f),0);
        }

        // Pick a car moving along the near wire. It will be in front of
        // the supports for the full tracking shot, well away from either drum.
        internal Transform NearCar()
        {
            Transform pick=null;
            float best=float.PositiveInfinity;
            foreach(var car in cars)
            {
                if(!car || !car.gameObject.activeInHierarchy) continue;
                var p=car.localPosition;
                if(p.x<masts[0].x+Wheel*.84f) continue;
                float gap=Mathf.Abs(p.z-21);
                if(gap<best) { best=gap;pick=car; }
            }
            return pick;
        }

        static Vector3 Trajectory(float a,float bob)=>new Vector3(48+43*Mathf.Sin(a),
            18+2.6f*Mathf.Sin(a*1.84f)+.29f*bob,29+26.5f*Mathf.Cos(a));

        internal Vector3 VesselAt(float seconds)=>transform.TransformPoint(Trajectory(seconds*.0354f-.642f,0));

        internal void Tick(float seconds,bool steady)
        {
            float a=seconds*.0354f-.642f;
            float bob=steady?0:Mathf.Sin(seconds*.61f);
            Vessel.localPosition=Trajectory(a,bob);
            float yaw=Mathf.Atan2(26.5f*Mathf.Sin(a),43*Mathf.Cos(a))*Mathf.Rad2Deg;
            Vessel.localRotation=Quaternion.Euler(3+1.8f*bob,yaw,bob*.9f);
            for(int i=0;i<props.Length;i++) props[i].localRotation=Quaternion.Euler(seconds*(i==0?636:-636),0,0);
            for(int i=0;i<wheels.Count;i++)
            {
                float bend=steady?0:Mathf.Sin(seconds*.267f+i*2.7f)*9;
                wheels[i].localRotation=Quaternion.Euler(0,0,17+i*31+seconds*(14+2.7f*i)+bend);
            }
            for(int i=0;i<cars.Length;i++)
            {
                float d=Mathf.Repeat(i*total/cars.Length+seconds*2.75f+5.3f,total);
                Vector3 pos=Point(d);
                var dir=Point(Mathf.Repeat(d+.23f,total))-pos;
                dir.y=0;
                cars[i].localPosition=pos;
                cars[i].localRotation=Quaternion.LookRotation(dir)*Quaternion.Euler(0,0,steady?0:Mathf.Sin(seconds*2.05f+i*2.4f)*3.1f);
            }
        }
        void OnDestroy() { if(wire) Destroy(wire); }
    }
}
