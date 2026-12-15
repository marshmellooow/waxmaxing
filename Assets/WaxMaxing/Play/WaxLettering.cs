using UnityEngine;
using UnityEngine.Rendering;

namespace WaxMaxing.Play
{
    internal enum WaxLabel
    {
        Schmelzofen,Werkbank,Ofen01,Wachsschmelzerei,
        Spielhalle,Barrenabfuhr,West04,Giesserei,
        Kuehlrahmen,Klingenguss,Kerzenstube,Tallicht,
        Duenenfunk,Gleispost,Nachtschicht,Kanal108,
        LoFi,Jazz,Einstieg,Wachstanks,Startschacht,Startklar
    }

    // The title is a painted mark. Keep the same lettering on its enamel plates,
    // menu headers and live radio dial. Coordinates refer to the unscaled PNGs.
    internal static class WaxLettering
    {
        static readonly string[] Sheets={"Hofschrift","Wegschrift","Gussschrift","Senderschrift","Abendschrift","Startschrift"};
        static readonly Texture2D[] ink=new Texture2D[Sheets.Length];
        static Rect Cut(float x,float y,float end,float bottom)
        {
            const float size=1254, bleed=3;
            return new Rect((x-bleed)/size,1-(bottom+bleed)/size,(end-x+2*bleed)/size,(bottom-y+2*bleed)/size);
        }
        static readonly Rect[] area={
            Cut(64,51,1189,360),Cut(147,370,1106,660),Cut(247,673,991,951),Cut(22,965,1234,1218),
            Cut(139,33,1114,332),Cut(27,353,1234,643),Cut(206,668,1040,933),Cut(196,967,1057,1237),
            Cut(94,67,1178,329),Cut(92,368,1172,663),Cut(72,687,1188,948),Cut(230,983,1023,1239),
            Cut(145,53,1114,321),Cut(217,357,1035,624),Cut(85,668,1171,931),Cut(158,967,1094,1223),
            Cut(199,167,1033,542),Cut(223,750,1015,1147),
            Cut(174,42,1062,403),Cut(69,376,1187,663),Cut(49,670,1203,956),Cut(107,963,1154,1245)
        };
        internal static float Aspect(WaxLabel mark)
        {
            var uv=area[(int)mark];
            return uv.width/uv.height;
        }

        internal static Texture2D Texture(WaxLabel mark)
        {
            int n=mark>=WaxLabel.Einstieg?5:(int)mark/4;
            if(!ink[n]) ink[n]=Resources.Load<Texture2D>("WaxPrint/"+Sheets[n]);
            return ink[n];
        }

        // The last drop on the g fits between letters of the next word. Separate
        // that strip in UV space for both the physical plates and the HUD.
        internal static int Slices(WaxLabel mark)=>mark==WaxLabel.Einstieg || mark==WaxLabel.Wachstanks?3:1;
        internal static Rect Slice(WaxLabel mark,int index,out Rect bounds)
        {
            var full=area[(int)mark];
            var uv=full;
            if(Slices(mark)>1)
            {
                if(index>0) uv.xMin=(index==1?900:985)/1254f;
                if(index<2) uv.xMax=(index==1?985:900)/1254f;
                if(mark==WaxLabel.Einstieg && index!=1) uv.yMin=1-371/1254f;
                if(mark==WaxLabel.Wachstanks && index==1) uv.yMax=1-414/1254f;
            }
            bounds=new Rect((uv.x-full.x)/full.width,(uv.y-full.y)/full.height,uv.width/full.width,uv.height/full.height);
            return uv;
        }

        internal static void Apply(Renderer renderer,WaxLabel mark,int slice=0)
        {
            var uv=Slice(mark,slice,out _);
            var props=new MaterialPropertyBlock();
            props.SetTexture("_MainTex",Texture(mark));
            props.SetVector("_EmblemArea",new Vector4(uv.x,uv.y,uv.width,uv.height));
            renderer.SetPropertyBlock(props);
        }
        internal static void Draw(WaxLabel mark,Rect r,bool center=true)
        {
            if(Event.current.type!=EventType.Repaint) return;
            Rect uv=area[(int)mark];
            float height=Mathf.Min(r.height,r.width*uv.height/uv.width);
            float width=height*uv.width/uv.height;
            if(center) r.x+=(r.width-width)*.5f;
            r.y+=(r.height-height)*.5f;
            r.size=new Vector2(width,height);
            for(int i=0;i<Slices(mark);i++)
            {
                var part=Slice(mark,i,out var b);
                GUI.DrawTextureWithTexCoords(new Rect(r.x+width*b.x,r.y+height*(1-b.yMax),width*b.width,height*b.height),Texture(mark),part);
            }
        }
    }

    public sealed partial class Workshop
    {
        Material platePaint;
        // Front is on the outside of the frame. All lettering shares a material.
        internal Renderer Script(WaxLabel mark,Vector3 position,float w,float h,bool north=true,Transform parent=null)
        {
            if(Application.isBatchMode) return null;
            if(!lettering)
            {
                lettering=new Material(Resources.Load<Shader>("FoundrySign")){name="Wachsschrift"};
                lettering.SetFloat("_ColorPrint",1);
            }
            Renderer first=null;
            for(int i=0;i<WaxLettering.Slices(mark);i++)
            {
                WaxLettering.Slice(mark,i,out var b);
                var p=position+new Vector3((north?-1:1)*w*(b.center.x-.5f),h*(b.center.y-.5f),0);
                var face=Part(mark.ToString(),PrimitiveType.Quad,p,new Vector3(w*b.width,h*b.height,1),Cream,parent);
                face.transform.localRotation=Quaternion.Euler(0,north?180:0,0);
                var renderer=face.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=lettering;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                WaxLettering.Apply(renderer,mark,i);
                if(!first) first=renderer;
            }
            return first;
        }

        internal void Tablet(WaxLabel mark,Vector3 position,float w,float h,float depth,bool north=true,Transform parent=null)
        {
            if(Application.isBatchMode) return;
            if(!platePaint) platePaint=new Material(Resources.Load<Shader>("EnamelPlate")){name="Email und Messing"};
            var plate=Part("Emaille · "+mark,PrimitiveType.Cube,position,new Vector3(w,h,depth),Ink,parent);
            if(!north) plate.transform.localRotation=Quaternion.Euler(0,180,0);
            var renderer=plate.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=platePaint;
            bool arrow=mark==WaxLabel.Spielhalle;
            var props=new MaterialPropertyBlock();
            props.SetVector("_Plate",new Vector4(w/h,arrow?1:0,0,0));
            renderer.SetPropertyBlock(props);
            float offset=arrow?-.235f*h:0;
            var at=position+new Vector3(offset,h*.009f,(north?1:-1)*(.5f*depth+.004f));
            Script(mark,at,w-h*(arrow?1.12f:.65f),h*.808f,north,parent);
        }
    }
}
