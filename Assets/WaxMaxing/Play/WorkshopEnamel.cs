using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        readonly Material[] transfers=new Material[4];
        readonly List<Mesh> pennants=new List<Mesh>();
        readonly Transform[] laurels=new Transform[4];
        Material bunting,lamps;
        int honors=-1;
        internal static Rect PrintArea(int index)
        {
            return new Rect((index%2)*.5f+.004f,index<2?.504f:.004f,.492f,.492f);
        }

        GameObject Fitting(string name,float x,float y,float z,float yaw,Vector3 bounds,float scale=1)
        {
            var obj=Model(name,new Vector3(x,y,z),yaw,scale);
            obj.layer=8;
            var shell=obj.AddComponent<BoxCollider>();
            shell.size=bounds; shell.center=Vector3.up*(bounds.y*.5f);
            return obj;
        }

        internal Transform BenchLights {get;private set;}
        void SetBenchLights()
        {
            if(!beacon) return;
            BenchLights=Model("BenchLights",new Vector3(Terminal.x+.347f,1.001f,Terminal.z+.329f)).transform;
            // Each wick uses the same wind as the large, player-turned lights.
            void Light(float x,float y,float z,float scale)
            {
                var flame=TestFlame(BenchLights);
                flame.localPosition=new Vector3(x+.005f,y+.006f,z+.002f);
                flame.localScale=Vector3.one*scale;
            }
            Light(0,.215f,-.017f,.0143f);
            Light(-.089f,.128f,.018f,.0117f);
            Light(.087f,.159f,.027f,.0128f);
        }

        void MillFurniture()
        {
            Fitting("Locker",-1.71f,0,-6.53f,7,new Vector3(.94f,1.94f,.765f));
            Fitting("Breaker",-.468f,0,-6.74f,-6,new Vector3(.786f,1.68f,.738f));
            Fitting("OilRack",8.3f,0,-6.27f,-6,new Vector3(1.59f,2.1f,.703f));
            Fitting("OakChest",8.016f,.93f,-6.164f,-8,new Vector3(.797f,.679f,.77f),.65f);
            Fitting("OakChest",8.54f,.187f,-6.22f,-4,new Vector3(.797f,.679f,.77f),.818f);
            StoreProp("pallet",9.72f,0,-4.79f,.15f,-11);
            Fitting("KilnDrum",9.55f,.15f,-4.86f,11,new Vector3(.683f,.866f,.68f));
            Fitting("WireCoil",10.35f,0,-5.37f,15,new Vector3(.746f,.753f,.561f),.84f);
            Fitting("Packer",12,0,-5.77f,0,new Vector3(2.49f,.95f,1.11f));
            Fitting("Settler",14.75f,0,-5.95f,-12,new Vector3(1.27f,1.45f,1.049f));
            expansionTank=BuildBufferVessel();
            heatExchanger=Fitting("WireCoil",3.56f,0,-6.72f,12,new Vector3(.746f,.754f,.561f));
            expansionTank.SetActive(false); heatExchanger.SetActive(false);
            if(Application.isBatchMode) return;
            Model("Handbook",new Vector3(Terminal.x-.590f,1.006f,Terminal.z+.292f),-6,.84f);
            SetBenchLights();
            // Lit signs over the two primary stations remain visible above visitors' heads.
            for(int i=0;i<2;i++)
            {
                float station=i==0?Terminal.x:Furnace.x;
                var w=i==0?1.965f:2.182f;
                Tablet(i==0?WaxLabel.Werkbank:WaxLabel.Schmelzofen,new Vector3(station,2.71f,-4.145f),w,.555f,.14f);
                for(int s=-1;s<=1;s+=2)
                    Box("Schildkette",station+s*(w*.43f),3.29f,-4.19f,.021f,.79f,.021f,Ink);
            }
            // The four enameled panels light up one by one with shared contract progress.
            float[] positions={4.05f,11.98f,7.99f,-.062f};
            for(int i=0;i<4;i++)
            {
                var p=new Vector3(positions[i]-.611f,2.38f,-7.464f);
                PressArt(i,p,i==0?.999f:1.071f);
            }
            lamps=new Material(Resources.Load<Shader>("MillLights")){name="Opalglas · Gusswerk"};
            bunting=new Material(Resources.Load<Shader>("FoundryPennant")){name="Leinen der Talpost"};
            for(int i=0;i<5;i++)
            {
                var p=new Vector3(-2+i*4,3.349f,-6.35f);
                Lamp(p,.253f);
            }
            for(int i=0;i<4;i++) Festoon(-4+i*5,1+i*5,3.75f,-4.402f,i);
            var effects=new GameObject("Luft im Revier").AddComponent<FoundryAir>();
            effects.transform.SetParent(transform,false);
            effects.Create();
        }

        void PressArt(int index,Vector3 p,float w)
        {
            var uv=PrintArea(index);
            var texture=Resources.Load<Texture2D>("Foundry/Gussmarken");
            var color=transfers[index]=new Material(Resources.Load<Shader>("FoundrySign")){mainTexture=texture};
            color.SetFloat("_ColorPrint",1);
            color.SetVector("_EmblemArea",new Vector4(uv.x,uv.y,uv.width,uv.height));
            Box("Montageblech",p.x,p.y,p.z,w+.093f,w+.093f,.083f,new Color32(80,46,27,255));
            Box("Messingfalz",p.x,p.y,p.z+.05f,w+.047f,w+.047f,.025f,new Color32(211,148,63,255));
            var panel=Part("Gussmarke "+(index+1),PrimitiveType.Quad,p+Vector3.forward*.071f,new Vector3(w,w,1),Cream);
            panel.transform.localRotation=Quaternion.Euler(0,180,0);
            var renderer=panel.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=color;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            var laurel=Model("WorkshopStamp",new Vector3(p.x+.36f,p.y-.41f,p.z+.13f),0,.22f);
            laurels[index]=laurel.transform;
            laurel.SetActive(false);
        }

        public void HangSeals(int count)
        {
            if(honors==count) return;
            honors=count;
            for(int i=0;i<laurels.Length;i++)
                if(laurels[i]) laurels[i].gameObject.SetActive(count>=(i==0?1:i==1?3:i==2?5:10));
        }

        void Lamp(Vector3 p,float size)
        {
            var globe=Turned("Opalglas",transform,p,Cream,10,0,-.415f,.384f,-.36f,.51f,-.10f,.45f,.13f,.29f,.31f,0,.35f);
            globe.localScale=new Vector3(size,size*.93f,size);
            var light=globe.GetComponent<MeshRenderer>();
            light.sharedMaterial=lamps; light.shadowCastingMode=ShadowCastingMode.Off;
        }

        void Festoon(float x0,float x1,float y,float z,int seed)
        {
            var pos=new List<Vector3>(); var ink=new List<Color32>(); var uv=new List<Vector2>(); var tris=new List<int>();
            Color32[] fabric={new Color32(220,69,34,255),new Color32(255,215,128,255),
                              new Color32(26,146,141,255),new Color32(253,155,44,255)};
            Vector3 At(float t)=>new Vector3(Mathf.Lerp(x0,x1,t),y-1.48f*t*(1-t),z+.006f*Mathf.Sin(t*19));
            for(int j=0;j<20;j++)
            {
                var a=At(j/20f); var b=At((j+1)/20f);
                var cord=Part("Leitung",PrimitiveType.Cube,(a+b)*.5f,new Vector3(.023f,.021f,(b-a).magnitude+.004f),Ink);
                cord.transform.localRotation=Quaternion.LookRotation(b-a);
                if(j%2==0) continue;
                if((j+seed*2)%6==1)
                {
                    Lamp(a+Vector3.down*.131f,.169f);
                    Part("Fassung",PrimitiveType.Cylinder,a+Vector3.down*.048f,new Vector3(.084f,.064f,.084f),Ink);
                    continue;
                }
                int k=pos.Count;
                var c=fabric[(j/2+seed+1)%4];
                for(int r=0;r<4;r++)
                {
                    float d=r/3f;
                    float half=.036f*(1-.98f*d);
                    for(int s=0;s<2;s++)
                    {
                        pos.Add(At(j/20f+(s==0?-half:half))+new Vector3(.083f,-.396f,.075f)*d);
                        ink.Add(c); uv.Add(new Vector2(s,d));
                    }
                    if(r>0)
                    {
                        int n=k+2*r;
                        tris.Add(n-2); tris.Add(n); tris.Add(n+1); tris.Add(n-2); tris.Add(n+1); tris.Add(n-1);
                    }
                }
            }
            var cloth=new Mesh {name="Schichtwimpel"};
            cloth.SetVertices(pos); cloth.SetColors(ink); cloth.SetUVs(0,uv); cloth.SetTriangles(tris,0);
            cloth.RecalculateBounds(); pennants.Add(cloth);
            var go=new GameObject(cloth.name);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=cloth;
            var rflags=go.AddComponent<MeshRenderer>();
            rflags.sharedMaterial=bunting; rflags.shadowCastingMode=ShadowCastingMode.Off;
        }
        void ClearEnamel()
        {
            foreach(var mat in transfers) if(mat) Destroy(mat);
            foreach(var sheet in pennants) if(sheet) Destroy(sheet);
            if(lamps) Destroy(lamps);
            if(bunting) Destroy(bunting);
        }
    }
}
