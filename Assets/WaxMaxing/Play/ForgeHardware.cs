using System.Collections.Generic;
using UnityEngine;

namespace WaxMaxing.Play
{
    // One shared handle mesh and one replaceable edge per tool. Vertex colour
    // stores the finish, with its alpha channel controlling metal reflections.
    internal sealed class ForgeHardware
    {
        static readonly Color32 Wood=new Color32(156,73,37,0),Inset=new Color32(93,39,26,0),
            Brass=new Color32(208,134,55,216),Gold=new Color32(250,193,90,234),
            Blue=new Color32(22,107,117,75),Blued=new Color32(50,81,90,144),
            Steel=new Color32(136,181,203,251),Bevel=new Color32(214,231,236,255),
            Edge=new Color32(63,103,127,187);
        readonly List<Vector3> v=new List<Vector3>(1700);
        readonly List<Color32> tint=new List<Color32>(1700);
        readonly List<int> tris=new List<int>(6700);

        static float Flatten(float t,float exponent)=>Mathf.Sign(t)*Mathf.Pow(Mathf.Abs(t),exponent);
        void Turn(Vector3 origin,Vector3 axis,Vector3 side,Color32 color,int segments,float flatter,params float[] path)
        {
            var other=Vector3.Cross(axis,side);
            for(int j=0;j<path.Length;j+=2)
            {
                var centre=origin+axis*path[j];
                var radius=path[j+1];
                int start=v.Count;
                for(int i=0;i<segments;i++)
                {
                    float t=(i+.5f)*Mathf.PI*2/segments;
                    v.Add(centre+(side*Flatten(Mathf.Cos(t),flatter)+other*Flatten(Mathf.Sin(t),flatter))*radius);
                    tint.Add(color);
                    if(j==0) continue;
                    int a=start+i,b=start+(i+1)%segments;
                    tris.Add(a-segments);tris.Add(b-segments);tris.Add(a);
                    tris.Add(b-segments);tris.Add(b);tris.Add(a);
                }
            }
        }
        Mesh Finish(Mesh dest)
        {
            dest.subMeshCount=1;
            dest.SetVertices(v);dest.SetColors(tint);dest.SetTriangles(tris,0);
            dest.RecalculateNormals();dest.RecalculateBounds();
            return dest;
        }

        internal static Mesh MakeHandle()
        {
            var die=new ForgeHardware();
            void Ring(Color32 color,params float[] shape)
                =>die.Turn(Vector3.zero,Vector3.forward,Vector3.right,color,20,1,shape);
            Ring(Wood,-.032f,0,-.031f,.022f,-.025f,.027f,-.012f,.029f,.006f,.0295f,
                .046f,.028f,.073f,.024f,.087f,.0245f,.094f,.027f,.103f,.026f,.112f,.021f);
            for(int i=0;i<3;i++)
            {
                float at=.058f+.008f*i,r=.0276f-.00086f*i;
                Ring(Inset,at-.002f,r-.002f,at,r,at+.0014f,r,at+.002f,r-.002f);
            }
            Ring(Brass,-.036f,0,-.035f,.023f,-.031f,.028f,-.022f,.028f,-.019f,.027f);
            Ring(Gold,.091f,.024f,.092f,.0276f,.096f,.0276f,.097f,.026f);
            Ring(Blue,.096f,.026f,.1f,.028f,.119f,.026f,.122f,.023f);
            Ring(Brass,.116f,.025f,.118f,.027f,.125f,.026f,.136f,.018f,.139f,.016f,.139f,0);
            Ring(Gold,.102f,.0276f,.103f,.0286f,.105f,.0286f,.106f,.0273f);
            die.Turn(Vector3.zero,Vector3.forward,Vector3.right,Blued,12,.54f,
                .13f,.012f,.14f,.014f,.147f,.012f,.174f,.011f,.19f,.015f,.205f,.016f);
            Ring(Gold,.143f,.015f,.145f,.0176f,.15f,.0176f,.152f,.014f);

            var joint=Vector3.forward*.204f;
            var tilt=Quaternion.Euler(-29,0,0);
            Vector3 up=tilt*Vector3.up;
            void Bar(Color32 color,params float[] profile)
                =>die.Turn(joint,Vector3.right,up,color,12,.43f,profile);
            Bar(Brass,-.143f,0,-.143f,.009f,-.14f,.014f,-.134f,.017f,-.131f,.017f,
                -.128f,.014f,.128f,.014f,.131f,.017f,.134f,.017f,.14f,.014f,.143f,.009f,.143f,0);
            Bar(Blue,-.128f,.014f,-.124f,.0154f,.124f,.0154f,.128f,.014f);
            Bar(Gold,-.029f,.015f,-.027f,.017f,.027f,.017f,.029f,.015f);
            void Cap(float x,Color32 color,int sides,params float[] profile)
                =>die.Turn(joint+Vector3.right*x,up,Vector3.right,color,sides,.94f,profile);
            foreach(float x in new[]{-.112f,.112f})
            {
                Cap(x,Gold,12,.014f,.009f,.016f,.01f,.018f,.009f,.018f,0);
                Cap(x,Blued,6,.018f,.006f,.02f,.0063f,.021f,.005f,.021f,0);
            }
            Cap(0,Brass,8,.014f,.021f,.017f,.024f,.021f,.023f,.022f,0);
            Cap(0,Blue,8,.021f,.018f,.023f,.018f,.024f,0);
            Cap(0,Gold,6,.024f,.011f,.026f,.011f,.027f,.008f,.027f,0);
            return die.Finish(new Mesh{name="Nussbaumgriff mit Bienenwabe"});
        }

        internal static Mesh MountEdge(Mesh edge,Domain.BladeProfile profile,float width,float length)
        {
            var die=new ForgeHardware();
            edge.GetVertices(die.v);
            for(int i=0;i<die.v.Count;i++) die.tint.Add(Steel);
            for(int part=0;part<3;part++)
            {
                var triangles=edge.GetTriangles(part);
                var color=part==0?Steel:part==1?Bevel:Edge;
                foreach(int i in triangles) die.tint[i]=color;
                die.tris.AddRange(triangles);
            }
            for(int x=0;x<Domain.BladeProfile.Columns;x++)
            {
                int last=-1;
                for(int row=0;row<Domain.BladeProfile.Rows;row++) if(profile.Has(x,row)) last=row;
                if(last<0) continue;
                float col=((x+.5f)/Domain.BladeProfile.Columns-.5f)*width;
                var origin=new Vector3(col,-.0027f,-length*.5f);
                float end=(last+.53f)*length/Domain.BladeProfile.Rows;
                die.Turn(origin,Vector3.forward,Vector3.right,Blued,8,.68f,-.009f,.0059f,.014f,.0059f,end,.0047f,end,0);
                die.Turn(origin,Vector3.forward,Vector3.right,Brass,8,.76f,.008f,.0061f,.01f,.0067f,.015f,.0067f,.016f,.0059f);
            }
            return die.Finish(edge);
        }
    }

    public sealed partial class Workshop
    {
        Material castToolFinish;
        Mesh castHandle;
        internal Mesh Handle
        {
            get
            {
                if(!castHandle) castHandle=ForgeHardware.MakeHandle();
                return castHandle;
            }
        }
        internal Material ToolFinish
        {
            get
            {
                if(!castToolFinish) castToolFinish=new Material(Resources.Load<Shader>("CastTool")){name="Gussstahl, Emaille und Nussbaum"};
                return castToolFinish;
            }
        }
    }
}
