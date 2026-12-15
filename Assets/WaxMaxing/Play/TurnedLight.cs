using UnityEngine;
using WaxMaxing.Domain;

namespace WaxMaxing.Play
{
    internal sealed class TurnedLight : MonoBehaviour
    {
        internal static readonly Color32[] Pigment={
            new Color32(246,132,39,255),new Color32(255,221,142,255),new Color32(43,167,158,255),
            new Color32(55,97,145,255),new Color32(217,70,65,255),new Color32(149,87,174,255),
            new Color32(138,173,63,255),new Color32(254,153,163,255)};
        internal const int Facets=60, Levels=55, Rows=Levels+8;
        readonly Vector3[] points=new Vector3[Facets*Rows];
        Material wax;
        Mesh lathe;
        float warmth;
        internal ulong Pattern { get; private set; }
        internal Mesh Profile=>lathe;
        internal Material Finish=>wax;
        internal Vector3 Point(int row,int facet)=>points[row*Facets+facet];

        internal static TurnedLight Begin(Transform mount)
        {
            var go=new GameObject("Handgeformtes Tallicht");
            go.transform.SetParent(mount,false);
            var piece=go.AddComponent<TurnedLight>();
            piece.lathe=new Mesh{name="Drechselprofil"};
            piece.lathe.MarkDynamic();
            piece.wax=new Material(Resources.Load<Shader>("TurnedWax")){name="Glasierte Einlage"};
            go.AddComponent<MeshFilter>().sharedMesh=piece.lathe;
            go.AddComponent<MeshRenderer>().sharedMaterial=piece.wax;
            WorkerToolModels.Scenery("LightWick",go.transform);
            int[] faces=new int[(Rows-1)*Facets*6];
            int i=0;
            for(int j=0;j<Rows-1;j++)
                for(int col=0;col<Facets;col++)
                {
                    int a=j*Facets+col,b=j*Facets+(col+1)%Facets;
                    faces[i++]=a; faces[i++]=b; faces[i++]=a+Facets;
                    faces[i++]=a+Facets; faces[i++]=b; faces[i++]=b+Facets;
                }
            piece.lathe.vertices=piece.points;
            piece.lathe.triangles=faces;
            return piece;
        }

        internal static float Radius(int width)=>1.15f+width*.145f;

        internal void Form(BeaconDesign next)
        {
            if(next.Bits==Pattern) return;
            Pattern=next.Bits;
            wax.SetColor("_Ground",Pigment[next.Ground]);
            wax.SetColor("_Trim",Pigment[next.Trim]);
            wax.SetFloat("_Pattern",next.Pattern);
            // Cubic interpolation with flat tangents at each local extremum.
            // A narrow neck cannot fold through the axis, even at alternating limits.
            for(int row=0;row<Rows;row++)
            {
                float q=Mathf.Clamp((row-1)/5f,0,BeaconDesign.Steps-1);
                int k=Mathf.Min(BeaconDesign.Steps-2,(int)q);
                float t=q-k;
                float r0=Radius(next.Width(k)),r1=Radius(next.Width(k+1));
                float a=r0-Radius(next.Width(Mathf.Max(0,k-1))),d=r1-r0;
                float c=Radius(next.Width(Mathf.Min(BeaconDesign.Steps-1,k+2)))-r1;
                float left=a*d>0?2*a*d/(a+d):0,right=d*c>0?2*d*c/(d+c):0;
                float radius=r0+d*t*t*(3-2*t)+t*(1-t)*(left*(1-t)-right*t);
                float y=q*1.014f;
                if(row==0) { y=-.37f; radius*=.91f; }
                int tip=row-Levels-1;
                switch(tip)
                {
                    case 1:y=11.45f; radius*=1.028f;break;
                    case 2:y=11.78f; radius*=1.013f;break;
                    case 3:y=11.97f; radius*=.925f;break;
                    case 4:y=11.94f; radius*=.795f;break;
                    case 5:y=11.73f; radius*=.566f;break;
                    case 6:y=11.72f; radius=.018f;break;
                }
                for(int col=0;col<Facets;col++)
                {
                    float angle=col*(Mathf.PI*2/Facets);
                    float wave=0;
                    if(next.Twist==1) wave=.102f*Mathf.Cos(6*angle-1.42f*y);
                    if(next.Twist==2) wave=.127f*Mathf.Cos(5*angle+.38f*Mathf.Sin(y));
                    if(next.Twist==3) wave=.086f*Mathf.Cos(9*angle+1.013f*y)+.037f*Mathf.Cos(3*angle-.5f*y);
                    float r=radius*(1+wave);
                    float yy=y+Mathf.SmoothStep(0,.086f,Mathf.InverseLerp(10.7f,11.86f,y))*
                        (Mathf.Sin(3*angle)+.43f*Mathf.Cos(7*angle));
                    points[row*Facets+col]=new Vector3(Mathf.Sin(angle)*r,yy,Mathf.Cos(angle)*r);
                }
            }
            lathe.vertices=points;
            lathe.RecalculateBounds(); lathe.RecalculateNormals();
        }

        internal void Ignite()
        {
            warmth=1;
            wax.SetFloat("_Heat",1);
        }

        void Update()
        {
            if(warmth<=0) return;
            warmth=Mathf.Max(0,warmth-Time.unscaledDeltaTime*.72f);
            wax.SetFloat("_Heat",warmth*warmth);
        }

        void OnDestroy()
        {
            if(wax) Destroy(wax);
            if(lathe) Destroy(lathe);
        }
    }

    public sealed partial class Workshop
    {
        // Six existing cast landmarks keep their position and silhouette anchors.
        static readonly int[] Assigned={0,4,6,8,11,2};
        readonly Transform[] lights=new Transform[BeaconDesign.Count];
        readonly MeshRenderer[] originalWax=new MeshRenderer[BeaconDesign.Count];
        readonly TurnedLight[] commissioned=new TurnedLight[BeaconDesign.Count];
        int towerIndex;

        internal Transform Tower(int index)=>lights[index];
        internal bool HasTowers=>lights[0] && lights[0].gameObject.activeInHierarchy;
        internal void Stamp(int index,BeaconDesign design,bool warm=false)
        {
            var foot=lights[index];
            if(!foot) return;
            var made=commissioned[index];
            if(!design.Made)
            {
                if(made) made.gameObject.SetActive(false);
                if(originalWax[index]) originalWax[index].enabled=true;
                return;
            }
            if(!made) made=commissioned[index]=TurnedLight.Begin(foot);
            if(originalWax[index]) originalWax[index].enabled=false;
            if(!made.gameObject.activeSelf) made.gameObject.SetActive(true);
            made.Form(design);
            if(warm) made.Ignite();
        }

        internal Transform TestFlame(Transform pivot)
        {
            var flame=Turned("Lichtprobe",pivot,new Vector3(.26f,12.76f,.096f),Cream,20,
                0,0,.53f,.147f,.783f,.59f,.859f,1,.764f,1.49f,.543f,2.1f,.28f,2.55f,.126f,2.91f,0,3.54f);
            var r=flame.GetComponent<MeshRenderer>(); r.sharedMaterial=beacon;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return flame;
        }
    }
}
