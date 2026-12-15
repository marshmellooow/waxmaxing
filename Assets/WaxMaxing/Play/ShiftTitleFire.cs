using UnityEngine;

namespace WaxMaxing.Play
{
    public sealed partial class Shift
    {
        Texture2D coverGlow;

        // Positions are given in the 1280 × 720 composition of the title art.
        // Match ScaleAndCrop at any aspect ratio. The painting itself remains still.
        void TitleFire()
        {
            if(Event.current.type!=EventType.Repaint) return;
            if(!coverGlow)
            {
                const int side=48;
                coverGlow=new Texture2D(side,side,TextureFormat.RGBA32,false)
                    {name="Ofenschein",wrapMode=TextureWrapMode.Clamp};
                var data=new Color32[side*side];
                for(int y=0;y<side;y++) for(int x=0;x<side;x++)
                {
                    float d=new Vector2((x+.5f)*2/side-1,(y+.5f)*2/side-1).sqrMagnitude;
                    float a=Mathf.Clamp01(1-d);
                    data[y*side+x]=new Color(1,1,1,a*a*a);
                }
                coverGlow.SetPixels32(data); coverGlow.Apply(false,true);
            }
            var prev=GUI.color;
            float t=Time.unscaledTime;
            float scale=Mathf.Max(canvasW/1280f,canvasH/720f);
            float left=(canvasW-1280*scale)*.5f,top=(canvasH-720*scale)*.5f;
            void Glow(float x,float y,float a,float b,float alpha,bool yellow=false)
            {
                GUI.color=yellow?new Color(1,.94f,.65f,alpha):new Color(1,.53f,.09f,alpha);
                GUI.DrawTexture(new Rect(left+(x-a)*scale,top+(y-b)*scale,2*a*scale,2*b*scale),coverGlow);
            }
            float heat=.48f+.28f*Mathf.Sin(3.43f*t)+.18f*Mathf.Sin(5.65f*t)+.06f*Mathf.Cos(9.27f*t);
            Glow(808,250,216,85,.11f+.18f*heat);
            Glow(798,265,154,31,.13f+.21f*heat,true);
            Glow(752,508,100,103,.025f+.15f*heat);
            Glow(923,624,417,34,.04f+.13f*heat,true);
            Glow(967,23,113,106,.058f+.048f*Mathf.Sin(t*1.35f));
            // Embers ride rising warm air. Heavier droplets fall back under gravity.
            int count=QualitySettings.GetQualityLevel()==0?9:25;
            for(int i=0;i<count;i++)
            {
                float seed=1.617f*i;
                float age=Mathf.Repeat(seed+t*(.38f+.093f*(i%4)),1);
                float fade=4*age*(1-age);
                bool falling=i%4==0;
                float x=808+92*Mathf.Sin(seed*2.7f)+age*(14*Mathf.Sin(seed+age*7)+33*Mathf.Cos(seed*2));
                float y=falling?263-(29+i*2.2f)*fade:254-age*(111+4*i);
                float size=(falling?3.2f:1.75f)*(.7f+.18f*(i%5))*(1-age*.48f);
                if(i%2==0) Glow(x,y,size*6,size*6,.21f*fade);
                Glow(x,y,size,size*(falling?1.21f:1.86f),.95f*fade,true);
            }
            GUI.color=prev;
        }
    }
}
