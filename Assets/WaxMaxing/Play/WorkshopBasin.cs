using UnityEngine;
using UnityEngine.Rendering;
using WaxMaxing.World;

namespace WaxMaxing.Play
{
    public sealed partial class Workshop
    {
        Mesh apronMesh;
        Material basinStone;
        Vector3[] apronPoints;
        int[] apronFaces;

        // All fixtures used in a transaction keep their identities when a guest receives another field.
        public void SetBasinDimensions(float width,float depth,float height)
        {
            if(yardRoot && Mathf.Approximately(accessWidth,width) && Mathf.Approximately(accessDepth,depth)
                        && Mathf.Approximately(accessBottom,-height)) return;
            if(yardRoot)
            {
                yardRoot.gameObject.SetActive(false);
                Destroy(yardRoot.gameObject);
                if(rampMesh) Destroy(rampMesh);
                if(apronMesh) Destroy(apronMesh);
            }
            yardRoot=new GameObject("Betriebsgelände").transform;
            yardRoot.SetParent(transform,false);
            buildingYard=yardRoot;
            try
            {
                BuildAccess(width,depth,height);
                var deck=Box("Südliches Werkstattdeck",width/2,-(height+.05f)/2,-4,width+9,height+.05f,8,new Color32(146,142,124,255),true);
                if(basin && !Application.isBatchMode)
                {
                    var floor=deck.GetComponent<Renderer>();
                    floor.sharedMaterial=YardGround();
                    var plate=new MaterialPropertyBlock();
                    plate.SetFloat("_PackedDeck",1); floor.SetPropertyBlock(plate);
                }
                var joint=new Color32(105,105,91,255);
                for(float x=-3;x<width+3;x+=4)
                {
                    Box("Betonfuge",x,.001f,-3.85f,.018f,.008f,7.55f,joint);
                    Box("Kantenstreifen",x+1.94f,.013f,-.15f,3.78f,.012f,.065f,new Color32(191,149,74,255));
                }
                for(int z=1;z<8;z+=2) Box("Dehnfuge",width*.5f,.002f,-z,width+8,.009f,.019f,joint);
                if(!basin) Yard(width,depth,height);
                else if(!Application.isBatchMode) BasinLandscape(width,depth);
            }
            finally {buildingYard=null;}
        }

        void FurnishBasin(Transform wheel)
        {
            // Keep the collision footprint identical in the graphical and headless hosts.
            Obstacle(new Vector3(7.92f,.46f,-2.10f),new Vector3(2.08f,.92f,1.02f));
            Obstacle(new Vector3(17.5f,.46f,-2.10f),new Vector3(2.08f,.92f,1.02f));
            if(Application.isBatchMode) return;
            BuildArcadeMarquee();
            for(int bay=0;bay<5;bay++) Model("NorthlightHall",new Vector3(-2+bay*4,0,-7.85f));
            Box("Rückwand des Sudhauses",6,2.18f,-12.96f,20,4.52f,.30f,new Color32(145,96,72,255));
            foreach(float x in new[]{-4.02f,16.02f})
            {
                var wall=Model("WindowBay",new Vector3(x,0,-10.37f),x<0?-90:90);
                wall.transform.localScale=new Vector3(1.31f,1,1);
            }
            // The front fascia is suspended from the canopy beam.
            foreach(float x in new[]{3.14f,6.66f})
            {
                Box("Schildhalter",x,4.17f,-4.28f,.084f,1.43f,.10f,Ink);
                Box("Ausleger am Traufträger",x,3.78f,-4.36f,.10f,.12f,.49f,Ink);
            }
            var rim=Turned("Gusseiserner Schwungradreifen",wheel,Vector3.zero,Ink,24,
                .139f,-.025f,.174f,-.025f,.185f,-.015f,.185f,.015f,.174f,.025f,.139f,.025f,.139f,-.025f);
            rim.localRotation=Quaternion.Euler(0,0,90);
            var pin=Turned("Geschmierte Radnabe",wheel,Vector3.zero,Sun,12,0,-.045f,.038f,-.045f,.044f,-.028f,.044f,.038f,.033f,.051f,0,.051f);
            pin.localRotation=rim.localRotation;
            foreach(float z in new[]{-2.55f,-1.65f})
            {
                Box("Halbversenkte Feldbahnschiene",14.92f,.021f,z,18.58f,.042f,.066f,Ink);
                Box("Blankgelaufener Schienenkopf",14.92f,.044f,z,18.58f,.011f,.044f,new Color32(150,151,133,255));
            }
            for(int i=0;i<23;i++)
                Box("Stahlschwelle der Übergabe",5.93f+i*.812f,.008f,-2.10f,.106f,.014f,1.13f,new Color32(113,102,82,255));
            Model("IngotCart",new Vector3(7.92f,.042f,-2.10f));
            Model("IngotCart",new Vector3(17.5f,.042f,-2.10f),180);
            for(int i=0;i<2;i++)
                Box("Federpuffer am Gleisende",24.10f,.17f,-2.55f+i*.9f,.19f,.32f,.19f,Coral);
            Tablet(WaxLabel.Barrenabfuhr,new Vector3(12,2.61f,-4.31f),2.271f,.514f,.12f);
            for(int s=-1;s<=1;s+=2)
                Box("Kette an der Verladung",12+s*.957f,3.28f,-4.33f,.021f,.905f,.021f,Ink);
        }

        void BasinRail(Vector3 start,Vector3 direction,float length)
        {
            bool side=direction.z!=0;
            var middle=start+direction*(length*.5f)+Vector3.up*.49f;
            Obstacle(middle,new Vector3(side?.14f:length,.98f,side?length:.14f));
            if(Application.isBatchMode) return;
            int count=Mathf.Max(1,Mathf.RoundToInt(length/4)); float span=length/count;
            for(int i=0;i<count;i++)
            {
                var panel=Model("BasinRail",start+direction*((i+.5f)*span),side?-90:0);
                panel.transform.localScale=new Vector3(span*.25f,1,1);
            }
        }

        void BasinLandscape(float width,float depth)
        {
            BuildApron(width,depth);
            Model("CoolingTower",new Vector3(20.5f,-.13f,-14.7f),12,1.24f);
            Model("Stack",new Vector3(-7,-.13f,-15.2f),0,.96f);
            Model("Silo",new Vector3(-6.5f,-.13f,-5.4f),24,.94f);
            Model("Silo",new Vector3(-9.7f,-.13f,-6.1f),16,1.12f);
            // Broken walls flank four sides of the wash. Leave the intervening passes and the southern gate open.
            Rock("TwinStacks",29,depth+21,1.10f,9);
            Rock("CanyonScarp",width*.73f,depth+43,1.36f,163);
            Rock("RimMesa",width+34,depth*.48f,1.49f,-66);
            Rock("CanyonScarp",width*.52f,-51,1.01f,-17);
            Rock("CanyonScarp",-43,depth*.46f,.93f,78);
            // Scree islands and their vegetation gather in the lee of outcrops and at drainage mouths.
            Vector2[] deposits={new Vector2(-12,depth*.38f),new Vector2(-19,depth*.71f),
                new Vector2(23,depth+9),new Vector2(51,depth+13),new Vector2(width-9,depth+16),
                new Vector2(width+12,depth*.68f),new Vector2(width+9,depth*.23f),new Vector2(width*.43f,-20),
                new Vector2(width*.74f,-21)};
            for(int i=0;i<deposits.Length;i++)
            {
                var center=deposits[i];
                for(int j=0;j<5;j++)
                {
                    float a=j*2.4f+i*.92f;
                    float x=center.x+j*1.1f*Mathf.Cos(a), z=center.y+j*.94f*Mathf.Sin(a);
                    bool stone=j==0 || j==3;
                    float scale=stone?(j==0?1.6f:1.1f):.90f+.16f*j;
                    Model(stone?"CanyonTalus":"BasinSage",new Vector3(x,ApronSurface(x,z)-(stone?.11f:.035f),z),
                          a*Mathf.Rad2Deg,scale);
                }
            }
            Valley(width,depth);
            apronPoints=null; apronFaces=null;
        }

        void Rock(string model,float x,float z,float scale,float yaw)
        {
            float floor=ApronSurface(x,z);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI*.25f;
                floor=Mathf.Min(floor,ApronSurface(x+8*scale*Mathf.Cos(a),z+8*scale*Mathf.Sin(a)));
            }
            Model(model,new Vector3(x,floor-.18f*scale,z),yaw,scale);
        }

        float ApronSurface(float x,float z)
        {
            // Only at construction time. Sample the rendered triangle so plants sit on the sharp dune crests.
            for(int i=0;i<apronFaces.Length;i+=3)
            {
                Vector3 a=apronPoints[apronFaces[i]], ab=apronPoints[apronFaces[i+1]]-a, ac=apronPoints[apronFaces[i+2]]-a;
                float dx=x-a.x,dz=z-a.z,area=ab.x*ac.z-ab.z*ac.x;
                float u=(dx*ac.z-dz*ac.x)/area, v=(ab.x*dz-ab.z*dx)/area;
                if(u>=-.00001f && v>=-.00001f && u+v<=1.00001f) return a.y+u*ab.y+v*ac.y;
            }
            return -.13f;
        }

        // The dune skirt starts under the outer walkways. The excavation itself stays open to its bedrock.
        static float ApronHeight(float x,float z,float width,float depth)
        {
            float outside=Mathf.Max(Mathf.Max(-3.25f-x,x-width-3.25f),Mathf.Max(-8-z,z-depth-2));
            float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.7f,14.5f,outside));
            float gradedYard=Mathf.SmoothStep(0,1,Mathf.Max(Mathf.Max((x-24)/8,(-x-12)/7),Mathf.Max((z-1)/11,(-z-22)/8)));
            float wind=x*.71f+z*.54f+4*Mathf.Sin(z*.068f);
            float low=1-Mathf.Abs(Mathf.Sin(wind*.099f));
            float roll=Mathf.PerlinNoise(x*.034f+71.9f,z*.031f+47.4f);
            return -.13f+gradedYard*edge*(.28f+3.25f*low*low+4.25f*roll);
        }

        void BuildApron(float width,float depth)
        {
            const int span=24,side=span*4,rows=34;
            var p=new Vector3[side*rows];
            var tri=new int[(rows-1)*side*6];
            int cursor=0;
            for(int row=0;row<rows;row++)
            {
                float w=row*3.2f;
                var sw=new Vector2(-3.28f-w,-7.99f-w); var ne=new Vector2(width+3.27f+w,depth+1.98f+w);
                for(int j=0;j<side;j++)
                {
                    // The four sides meet in shared corner vertices, including their outermost row.
                    float t=(j%span)/(float)span;
                    float x=j<span?Mathf.Lerp(sw.x,ne.x,t):j<2*span?ne.x:j<3*span?Mathf.Lerp(ne.x,sw.x,t):sw.x;
                    float z=j<span?sw.y:j<2*span?Mathf.Lerp(sw.y,ne.y,t):j<3*span?ne.y:Mathf.Lerp(ne.y,sw.y,t);
                    int at=row*side+j;
                    p[at]=new Vector3(x,ApronHeight(x,z,width,depth),z);
                    if(row==rows-1) continue;
                    int next=row*side+(j+1)%side;
                    tri[cursor++]=at; tri[cursor++]=next; tri[cursor++]=at+side;
                    tri[cursor++]=next; tri[cursor++]=next+side; tri[cursor++]=at+side;
                }
            }
            apronPoints=p; apronFaces=tri;
            apronMesh=new Mesh{name="Windschliff im trockenen Becken",vertices=p,triangles=tri};
            apronMesh.RecalculateNormals(); apronMesh.RecalculateBounds();
            var ground=new GameObject("Trockener Schwemmkegel"); ground.transform.SetParent(SceneryParent,false);
            ground.AddComponent<MeshFilter>().sharedMesh=apronMesh;
            var face=ground.AddComponent<MeshRenderer>(); face.sharedMaterial=YardGround();
            face.shadowCastingMode=ShadowCastingMode.Off;
        }

        Material YardGround()
        {
            if(basinStone) return basinStone;
            basinStone=new Material(Resources.Load<Shader>("WaxBlock")){name="Gemalter Gießhofgrund"};
            basinStone.SetTexture("_BasinPrint",Resources.Load<Texture2D>(WaxSurface.BasinPrint));
            basinStone.SetVector("_FlowOffset",new Vector4(2,7,5,1));
            basinStone.SetVector("_Wind",new Vector4(.65f,.76f,0,0));
            basinStone.SetFloat("_ExteriorGround",1);
            return basinStone;
        }
    }
}
