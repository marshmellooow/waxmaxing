using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    // One transparent shell and one rising solid follow the turned profile on
    // the same spindle. The preview, wick and flame return when the glass lifts.
    internal sealed class CandleMould : MonoBehaviour
    {
        const int Facets=TurnedLight.Facets, Rows=TurnedLight.Rows, Rim=TurnedLight.Levels+4;
        readonly Vector3[] vertices=new Vector3[Rows*Facets];
        readonly float[] rowY=new float[Rim+1],volume=new float[Rim+1];
        readonly Vector3[] section=new Vector3[Rim];
        TurnedLight model;
        Transform jug,cover,flame;
        Material glass;
        Mesh solid;
        PourStream jet;
        float last=-1;
        internal bool Flowing=>jet && jet.Flowing;
        internal float Duration=>Mathf.Clamp(2.07f+volume[Rim]*.007f,2.38f,4.96f);
        internal float Height {get;private set;}
        internal float Volume=>volume[Rim];

        static MeshRenderer Skin(Transform parent,string label,Mesh mesh,Material mat)
        {
            var obj=new GameObject(label);
            obj.transform.SetParent(parent,false);
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.AddComponent<MeshRenderer>();
            r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;
            return r;
        }

        internal static CandleMould Create(Workshop site,Transform table,TurnedLight model,Transform flame)
        {
            var state=new GameObject("Guss der Tallichter").AddComponent<CandleMould>();
            state.transform.SetParent(table,false);
            state.model=model;state.flame=flame;
            state.cover=new GameObject("Zweiteilige Glasform").transform;
            state.cover.SetParent(model.transform.parent,false);
            state.glass=new Material(Resources.Load<Shader>("CandleGlass")){name="Hauchglas mit Messstrichen"};
            Skin(state.cover,"Glasmantel",model.Profile,state.glass);
            state.solid=new Mesh{name="Wachsspiegel im Tallicht"};
            state.solid.MarkDynamic();
            state.solid.vertices=state.vertices;
            state.solid.triangles=model.Profile.triangles;
            Skin(state.cover,"Aufsteigendes Kerzenwachs",state.solid,model.Finish);
            state.jet=PourStream.Create(site,state.transform);
            state.MakeJug(site);
            state.Close();
            return state;
        }

        void MakeJug(Workshop site)
        {
            Color32 copper=new Color32(201,98,43,255),amber=new Color32(249,183,83,255),
                green=new Color32(29,98,104,255),wood=new Color32(123,53,34,255);
            jug=new GameObject("Brunos Kupferkanne").transform;
            jug.SetParent(transform,false);
            site.Turned("Bauch der Gießkanne",jug,Vector3.zero,copper,40,
                0,-1.37f,1.02f,-1.37f,1.25f,-1.21f,1.39f,-.89f,1.4f,-.35f,
                1.28f,.42f,1.12f,.8f,1.17f,.96f,1.17f,1.03f,1.066f,1.03f,1.05f,.28f,0,.2f);
            site.Turned("Grüne Bauchbinde",jug,Vector3.zero,green,40,
                1.4f,-.81f,1.46f,-.72f,1.46f,-.54f,1.32f,.27f,1.288f,.3f);
            site.Turned("Zierband oben",jug,Vector3.zero,amber,40,1.32f,.2f,1.36f,.25f,1.33f,.34f,1.29f,.37f);
            site.Turned("Zierband unten",jug,Vector3.zero,amber,40,1.38f,-.95f,1.46f,-.92f,1.47f,-.81f,1.42f,-.75f);
            site.Turned("Kannenrand",jug,Vector3.zero,amber,40,1.12f,.84f,1.21f,.91f,1.21f,1.03f,1.16f,1.09f,1.04f,1.09f,1.04f,1);
            var lid=site.Turned("Kannendeckel",jug,Vector3.zero,green,40,
                0,1,1.08f,1,1.065f,1.14f,.67f,1.24f,.27f,1.29f,0,1.29f);
            site.Turned("Deckelknopf",lid,Vector3.zero,amber,20,0,1.26f,.13f,1.26f,.21f,1.42f,.17f,1.52f,0,1.57f);
            var spout=site.Turned("Schnabel der Wachskanne",jug,new Vector3(-1.04f,-.48f,0),copper,24,
                .46f,0,.49f,.31f,.365f,1.13f,.241f,1.65f,.253f,1.81f,.179f,1.81f,.178f,1.33f,0,1.33f);
            spout.localRotation=Quaternion.Euler(0,0,48);
            site.Turned("Tüllenzwinge",spout,Vector3.zero,amber,24,.25f,1.54f,.28f,1.56f,.29f,1.8f,
                .255f,1.86f,.18f,1.86f,.18f,1.8f);
            for(int i=-1;i<=1;i+=2)
            {
                var joint=site.Turned("Henkelknauf",jug,new Vector3(1.09f,.64f*i-.03f,0),amber,12,
                    .16f,0,.18f,.18f,.131f,.29f,.127f,.91f,.08f,1,0,1);
                joint.localRotation=Quaternion.Euler(0,0,-90+i*11);
            }
            site.Turned("Holzgriff der Gießkanne",jug,new Vector3(1.98f,0,0),wood,20,
                0,-.96f,.133f,-.92f,.166f,-.71f,.152f,-.52f,.18f,.45f,.147f,.79f,.111f,.91f,0,.95f);
            var seal=site.Turned("Brunos Kupfersiegel",jug,new Vector3(0,-.21f,1.395f),amber,8,
                .28f,0,.329f,.035f,.312f,.082f,0,.082f);
            seal.localRotation=Quaternion.Euler(90,0,0);
        }

        float CrossSection(int row,float t)
        {
            // Shoelace area at a given cut through a sixty-sided section.
            float area=0;
            Vector3 a=Vector3.Lerp(model.Point(row,Facets-1),model.Point(row+1,Facets-1),t);
            for(int i=0;i<Facets;i++)
            {
                var b=Vector3.Lerp(model.Point(row,i),model.Point(row+1,i),t);
                area+=a.z*b.x-b.z*a.x;
                a=b;
            }
            return Mathf.Abs(area)*.5f;
        }
        float VolumeTo(int row,float t)
        {
            var k=section[row];
            return volume[row]+(rowY[row+1]-rowY[row])*t*(k.x+t*(k.y+k.z*t));
        }
        internal float HeightAt(float ratio)
        {
            if(ratio<=0) return rowY[0];
            if(ratio>=1) return rowY[Rim];
            float target=ratio*Volume;
            int row=0;
            while(row<Rim-1 && volume[row+1]<target) row++;
            float lo=0,hi=1;
            for(int i=0;i<10;i++)
            {
                float t=.5f*(lo+hi);
                if(VolumeTo(row,t)<target) lo=t;else hi=t;
            }
            return Mathf.Lerp(rowY[row],rowY[row+1],(lo+hi)*.5f);
        }
        void Measure()
        {
            for(int i=0;i<=Rim;i++)
            {
                float sum=0;
                for(int c=0;c<Facets;c++) sum+=model.Point(i,c).y;
                rowY[i]=sum/Facets;
            }
            volume[0]=0;
            // Each radius is linear between rings, hence area is quadratic.
            // Integrate it before solving the inverse for the liquid level.
            for(int i=0;i<Rim;i++)
            {
                float a=CrossSection(i,0),m=CrossSection(i,.5f),b=CrossSection(i,1);
                float c=2*(a+b-2*m);
                section[i]=new Vector3(a,(b-a-c)*.5f,c/3);
                volume[i+1]=VolumeTo(i,1);
            }
        }
        void RaiseLiquid(float level)
        {
            if(level==last) return;
            last=level;
            Height=HeightAt(level);
            // Intersect each edge of the actual twisted surface with the pool,
            // including the uneven rim. Fold the unused rings into the cap.
            for(int c=0;c<Facets;c++)
            {
                Vector3 edge=model.Point(0,c);
                int r=0;
                for(;r<=Rim;r++)
                {
                    var p=model.Point(r,c);
                    if(p.y>Height)
                    {
                        edge=Vector3.Lerp(edge,p,Mathf.InverseLerp(edge.y,p.y,Height));
                        break;
                    }
                    vertices[r*Facets+c]=edge=p;
                }
                edge.y=Height;
                for(;r<Rows-1;r++) vertices[r*Facets+c]=edge;
                vertices[(Rows-1)*Facets+c]=Vector3.up*(Height+.013f);
            }
            solid.vertices=vertices;
            solid.RecalculateNormals();
            solid.RecalculateBounds();
            model.Finish.SetFloat("_Level",Height);
            glass.SetFloat("_Level",Height);
        }

        internal void Open()
        {
            last=-1;Measure();
            gameObject.SetActive(true);
            cover.gameObject.SetActive(true);
            model.gameObject.SetActive(false);
            flame.gameObject.SetActive(false);
            Pose(0,0,0,0,0,Color.white);
        }
        internal void Close()
        {
            jet.Stop();
            cover.gameObject.SetActive(false);
            gameObject.SetActive(false);
            model.Finish.SetFloat("_Level",-40);
            model.gameObject.SetActive(true);
            flame.gameObject.SetActive(true);
        }
        internal void Pose(float amount,float tilt,float travel,float clock,float aim,Color dye)
        {
            var t=Mathf.SmoothStep(0,1,tilt);
            jug.localPosition=new Vector3(3.43f-1.29f*t+aim,15.07f+.36f*t,.16f);
            jug.localRotation=Quaternion.Euler(0,0,6+56*t);
            RaiseLiquid(amount);
            if(travel<=0) {jet.Stop();return;}
            Vector3 from=jug.localPosition+jug.localRotation*new Vector3(-2.422f,.764f,0);
            var impact=new Vector3(aim+.086f,Height+.03f,.133f);
            jet.Feed(from,impact,.193f,t,travel,clock,Color.Lerp(dye,new Color(1,.79f,.43f),.21f));
        }

        void OnDestroy()
        {
            if(solid) Destroy(solid);
            if(glass) Destroy(glass);
        }
    }
}
