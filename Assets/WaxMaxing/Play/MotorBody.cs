using UnityEngine;
using static WaxMaxing.Play.MotorMesh;

namespace WaxMaxing.Play
{
    // All models face local +Z. Their removable front tool shares the same hitch.
    internal static class MotorBody
    {
        internal static readonly Color32 Brass=Ink(0xEBA752,186),Edge=Ink(0xFFDE91,192),Copper=Ink(0xA8582B,191),
            Coal=Ink(0x233440,82),Rubber=Ink(0x1B252F,91),Tread=Ink(0x3E4650,97),Iron=Ink(0x57727B,178),
            Bone=Ink(0xFFE7AF),Green=Ink(0x163F44),Glass=Ink(0x225B6D),Lamp=Ink(0xFFE596,9),
            LED=Ink(0x88FEF3,12),Tail=Ink(0xFF5C37,12),Stripe=Ink(0xF9BA33),Wax=Ink(0xFFCA55);
        internal static readonly Color32[] Lacquer={Ink(0xF9A52B),Ink(0x18A797),Ink(0x8264C1)};
        internal static readonly Color32[] Deep={Ink(0xC05021),Ink(0x08605C),Ink(0x4C397F)};
        internal static float Scale(int slot)=>1+slot*.20f;
        internal static float BladeOffset(int slot)=>1.54f*Scale(slot);

        internal static MotorMesh Chassis(int slot)
        {
            var b=new MotorMesh();
            var paint=Lacquer[slot]; var trim=Deep[slot];
            b.Block(P(0,.39f,-.04f),P(1.48f,.28f,2.38f),Coal,.115f);
            b.Block(P(0,.54f,-.05f),P(1.63f,.19f,2.41f),Copper,.082f);
            b.Block(P(0,.68f,-.08f),P(1.67f,.33f,2.43f),paint,.127f);
            b.Block(P(0,.77f,-.045f),P(1.71f,.083f,2.36f),Bone,.041f);
            b.Block(P(0,.88f,.16f),P(1.38f,.34f,1.66f),trim,.14f);
            // Sloped bonnet, brass radiator, work lights and the hydraulic hitch.
            b.Block(P(0,.90f,.92f),P(1.29f,.42f,.64f),paint,.13f,12);
            b.Block(P(0,.80f,1.208f),P(.76f,.315f,.10f),Brass,.048f,12);
            b.Block(P(0,.80f,1.243f),P(.68f,.25f,.095f),Coal,.046f,12);
            for(int i=-3;i<=3;i++)
                b.Block(P(.084f*i,.798f,1.296f),P(.031f,.19f,.032f),Iron,.009f,12);
            for(int j=-1;j<=1;j+=2)
            {
                float s=j;
                b.Block(P(.815f*s,.805f,.045f),P(.51f,.20f,2.17f),trim,.088f);
                b.Block(P(.882f*s,.888f,.06f),P(.48f,.117f,2.12f),paint,.055f);
                b.Block(P(1.107f*s,.89f,.05f),P(.052f,.05f,1.91f),Brass,.02f);
                for(int l=0;l<3;l++)
                    b.Block(P(.92f*s,.96f,.54f+l*.135f),P(.285f,.037f,.068f),Coal,.012f,0,-12*s);
                b.Drum(P(.565f*s,.88f,1.066f),P(.565f*s,.88f,1.254f),.148f,Green,16,.144f);
                b.Drum(P(.565f*s,.88f,1.235f),P(.565f*s,.88f,1.289f),.134f,Brass);
                b.Drum(P(.565f*s,.88f,1.289f),P(.565f*s,.88f,1.31f),.105f,Lamp,16,.077f);
                b.Drum(P(.60f*s,.42f,.80f),P(.73f*s,.31f,1.52f),.082f,Iron,10);
                b.Drum(P(.67f*s,.36f,.81f),P(.73f*s,.335f,1.28f),.122f,Brass,10);
                b.Drum(P(.684f*s,.84f,.72f),P(.79f*s,.42f,1.51f),.045f,Coal,10);
                b.Drum(P(.684f*s,.84f,.72f),P(.74f*s,.65f,1.10f),.071f,Copper,10);
                // Rear bumper, brake light, running board and hand rail.
                b.Block(P(.65f*s,.55f,-1.246f),P(.32f,.27f,.20f),Coal,.067f);
                b.Block(P(.65f*s,.56f,-1.351f),P(.209f,.122f,.048f),Tail,.022f);
                b.Block(P(.968f*s,.95f,-.60f),P(.236f,.048f,.63f),Iron,.02f);
                b.Drum(P(.98f*s,.96f,-.85f),P(.98f*s,1.114f,-.85f),.029f,Brass,8);
                b.Drum(P(.98f*s,.96f,-.35f),P(.98f*s,1.114f,-.35f),.029f,Brass,8);
                b.Drum(P(.98f*s,1.114f,-.89f),P(.98f*s,1.114f,-.31f),.029f,Edge,8);
            }
            // A wrapped windscreen with twin illuminated eyes under a sun visor.
            b.Block(P(0,1.185f,.238f),P(1.204f,.70f,1.00f),Brass,.18f);
            b.Block(P(0,1.32f,.244f),P(1.177f,.655f,.98f),Green,.182f);
            b.Block(P(0,1.34f,.275f),P(1.134f,.50f,.963f),Glass,.191f);
            b.Block(P(0,1.335f,.661f),P(1.01f,.436f,.234f),Coal,.114f,9);
            b.Block(P(0,1.315f,-.23f),P(.94f,.345f,.117f),Glass,.054f,-5);
            b.Block(P(0,1.586f,.252f),P(1.32f,.147f,1.19f),Bone,.071f);
            b.Block(P(0,1.688f,.245f),P(1.257f,.20f,1.088f),paint,.095f);
            b.Block(P(0,1.776f,.257f),P(1.04f,.072f,.87f),paint,.034f);
            b.Block(P(0,1.814f,.248f),P(.248f,.021f,.845f),Bone,.008f);
            b.Block(P(0,1.816f,.254f),P(.077f,.026f,.84f),trim,.011f);
            for(int s=-1;s<=1;s+=2)
            {
                b.Block(P(.188f*s,1.339f,.787f),P(.106f,slot==1?.105f:.173f,.035f),LED,.016f,9,0,-s*slot*4);
                b.Block(P(.188f*s,1.414f,.80f),P(.085f,.029f,.019f),Lamp,.007f,9);
                b.Block(P(.575f*s,1.346f,.163f),P(.051f,.378f,.069f),Brass,.019f);
                b.Block(P(.585f*s,1.36f,.371f),P(.019f,.035f,.199f),Iron,.007f,14);
                b.Block(P(.569f*s,1.346f,-.079f),P(.053f,.344f,.068f),trim,.015f);
                b.Drum(P(.60f*s,1.40f,.48f),P(.745f*s,1.426f,.453f),.028f,Brass,8);
                b.Block(P(.765f*s,1.401f,.446f),P(.127f,.228f,.104f),trim,.04f,0,20*s);
                b.Block(P(.765f*s,1.401f,.404f),P(.099f,.185f,.034f),Iron,.015f,0,20*s);
            }
            // Open receiving box: its fill is a separate moving mesh.
            b.Block(P(0,.837f,-.811f),P(1.38f,.107f,.956f),Coal,.05f);
            b.Block(P(0,1.069f,-1.26f),P(1.45f,.491f,.134f),trim,.052f,-7);
            b.Block(P(0,1.059f,-1.337f),P(1.205f,.412f,.056f),Green,.027f,-7);
            b.Block(P(0,1.056f,-1.365f),P(1.148f,.383f,.023f),Bone,.009f,-7);
            b.Block(P(0,1.075f,-.366f),P(1.47f,.46f,.114f),paint,.05f);
            b.Block(P(0,1.309f,-1.288f),P(1.62f,.074f,.13f),Brass,.035f);
            b.Block(P(0,1.310f,-.355f),P(1.59f,.074f,.123f),Brass,.035f);
            b.Block(P(0,.392f,-1.287f),P(1.17f,.142f,.19f),Iron,.06f);
            for(int k=-3;k<=3;k++)
                b.Block(P(.139f*k,.604f,-1.294f),P(.067f,.179f,.03f),k%2==0?Coal:Stripe,.007f,0,0,-21);
            for(int s=-1;s<=1;s+=2)
            {
                b.Block(P(.681f*s,1.072f,-.814f),P(.159f,.486f,.963f),paint,.062f,0,0,-s*9);
                b.Block(P(.739f*s,1.312f,-.817f),P(.128f,.082f,1.01f),Edge,.034f);
                for(int j=0;j<3;j++)
                    b.Block(P(.762f*s,1.122f,-.547f-j*.262f),P(.062f,.279f,.077f),trim,.025f,0,0,-s*9);
                b.Drum(P(.638f*s,1.196f,-1.333f),P(.638f*s,1.196f,-1.356f),.034f,Edge,8);
                b.Drum(P(.638f*s,.947f,-1.307f),P(.638f*s,.947f,-1.337f),.034f,Edge,8);
            }
            b.Drum(P(-.429f,1.72f,.002f),P(-.429f,1.847f,.002f),.126f,Coal);
            b.Drum(P(-.429f,1.84f,.002f),P(-.429f,1.988f,.002f),.101f,Ink(0xFF9129,18),14,.078f,.027f);
            b.Drum(P(.421f,1.711f,-.017f),P(.486f,2.192f,-.066f),.024f,Iron,8,.014f);
            b.Drum(P(.486f,2.176f,-.065f),P(.492f,2.225f,-.069f),.046f,Tail,10,.033f);
            if(slot==0) RollCage(b);
            if(slot==1) Tracks(b);
            if(slot==2) Pontoons(b);
            return b;
        }
        static void RollCage(MotorMesh b)
        {
            for(int s=-1;s<=1;s+=2)
            {
                b.Drum(P(.73f*s,.91f,-.19f),P(.70f*s,1.58f,-.201f),.054f,Green,10);
                b.Drum(P(.73f*s,1.52f,-.19f),P(.45f*s,1.627f,-.237f),.054f,Green,10);
                b.Drum(P(.71f*s,1.01f,-.196f),P(.71f*s,1.157f,-.198f),.078f,Copper,10);
                b.Block(P(.516f*s,1.787f,.564f),P(.153f,.24f,.137f),Deep[0],.06f,12,0,-s*18);
                b.Block(P(.516f*s,1.79f,.623f),P(.093f,.158f,.064f),Bone,.028f,12,0,-s*18);
            }
        }
        static void Tracks(MotorMesh b)
        {
            for(int s=-1;s<=1;s+=2)
            {
                float x=.941f*s;
                b.Block(P(x,.399f,-.034f),P(.49f,.671f,1.647f),Rubber,.124f);
                for(int end=-1;end<=1;end+=2)
                {
                    float z=end*.785f-.034f;
                    b.Drum(P(x-.239f,.408f,z),P(x+.239f,.408f,z),.34f,Rubber,20);
                    for(int i=0;i<8;i++)
                    {
                        float a=(i+.5f)*Mathf.PI/8;
                        b.Block(P(x,.408f+.35f*Mathf.Cos(a),z+.35f*end*Mathf.Sin(a)),P(.532f,.088f,.118f),Tread,.014f,end*a*Mathf.Rad2Deg);
                    }
                }
                for(int i=-5;i<=5;i++)
                {
                    float z=i*.144f-.034f;
                    b.Block(P(x,.768f,z),P(.532f,.098f,.117f),Tread,.012f);
                    b.Block(P(x,.052f,z),P(.532f,.098f,.117f),Tread,.012f);
                }
                b.Block(P(1.172f*s,.438f,-.042f),P(.097f,.213f,1.721f),Iron,.045f);
                b.Block(P(1.179f*s,.871f,0),P(.125f,.224f,2.172f),Green,.057f);
                for(int i=0;i<5;i++)
                    b.Block(P(1.243f*s,.86f,-.814f+i*.198f),P(.023f,.156f,.088f),Stripe,.009f,24);
                b.Drum(P(.738f*s,.95f,-.122f),P(.738f*s,1.635f,-.122f),.094f,Copper);
                b.Drum(P(.738f*s,1.30f,-.122f),P(.738f*s,1.472f,-.122f),.124f,Brass);
                b.Drum(P(.738f*s,1.612f,-.122f),P(.738f*s,1.736f,-.213f),.123f,Iron);
                b.Drum(P(.738f*s,1.732f,-.209f),P(.738f*s,1.766f,-.23f),.091f,Coal);
            }
            b.Block(P(0,1.815f,.536f),P(.831f,.163f,.168f),Green,.069f);
            for(int i=-2;i<=2;i++)
                b.Block(P(i*.144f,1.817f,.619f),P(.122f,.097f,.058f),Lamp,.026f,7);
        }

        static void Pontoons(MotorMesh b)
        {
            for(int s=-1;s<=1;s+=2)
            {
                b.Block(P(.87f*s,.37f,0),P(.546f,.50f,2.14f),Deep[2],.22f);
                b.Block(P(.89f*s,.241f,0),P(.54f,.146f,1.981f),LED,.07f);
                b.Block(P(.89f*s,.173f,0),P(.57f,.155f,2.008f),Iron,.071f);
                b.Block(P(1.176f*s,.679f,-.178f),P(.271f,.35f,1.831f),Deep[2],.129f,7);
                b.Block(P(1.18f*s,1.009f,-.845f),P(.157f,.744f,.344f),Lacquer[2],.075f,-28,0,-s*6);
                b.Block(P(1.215f*s,1.197f,-.933f),P(.165f,.103f,.367f),Edge,.034f,-28,0,-s*6);
                for(int j=-1;j<=1;j+=2)
                {
                    float x=1.264f*s,z=.615f*j;
                    b.Drum(P(x,.49f,z),P(x,.606f,z),.423f,Green,24,.476f);
                    b.Drum(P(x,.600f,z),P(x,.668f,z),.448f,LED,24);
                    b.Drum(P(x,.659f,z),P(x,.898f,z),.511f,Deep[2],24,.502f,.05f);
                    b.Drum(P(x,.883f,z),P(x,.962f,z),.487f,Bone,24,.50f,.025f);
                    b.Drum(P(x,.951f,z),P(x,.989f,z),.447f,Coal,24);
                    b.Drum(P(x,.991f,z),P(x,1.007f,z),.377f,Glass,24);
                    b.Drum(P(x,.999f,z),P(x,1.094f,z),.134f,Brass,18,.095f);
                }
                b.Drum(P(.637f*s,.808f,-.151f),P(.841f*s,1.607f,-.213f),.051f,Deep[2],10);
                b.Drum(P(.841f*s,1.585f,-.218f),P(.855f*s,1.698f,-.223f),.112f,Brass,12,.092f);
                b.Drum(P(.855f*s,1.687f,-.221f),P(.865f*s,1.787f,-.228f),.084f,LED,12,.053f);
            }
        }
        internal static MotorMesh Wheel(int slot)
        {
            var b=new MotorMesh();
            if(slot==2)
            {
                for(int k=0;k<8;k++)
                {
                    float a=k*45;
                    Quaternion r=Quaternion.Euler(0,a,0);
                    b.Block(r*P(.247f,.026f,.021f),P(.261f,.023f,.081f),k%2==0?Brass:Iron,.008f,Quaternion.Euler(9,a-14,0));
                }
                return b;
            }
            if(slot==0)
            {
                b.Drum(P(-.207f,0,0),P(.207f,0,0),.391f,Rubber,26,.391f,.064f);
                for(int i=0;i<16;i++)
                {
                    float a=i*22.5f;
                    var r=Quaternion.Euler(a,0,0);
                    for(int s=-1;s<=1;s+=2)
                        b.Block(r*P(.107f*s,.391f,.012f),P(.226f,.068f,.097f),Tread,.014f,r*Quaternion.Euler(0,19*s,0));
                }
            }
            else b.Drum(P(-.034f,0,0),P(.034f,0,0),.211f,Tread,16);
            float side=slot==0?.209f:.035f,radius=slot==0?.266f:.174f;
            for(int s=-1;s<=1;s+=2)
            {
                float d=side*s;
                b.Drum(P(d,0,0),P(d+.046f*s,0,0),radius,Brass,18);
                b.Drum(P(d+.045f*s,0,0),P(d+.08f*s,0,0),radius*.835f,Deep[slot],16);
                b.Drum(P(d+.079f*s,0,0),P(d+.124f*s,0,0),radius*.433f,Bone,8,radius*.327f);
                for(int k=0;k<6;k++)
                {
                    float a=k*Mathf.PI/3, y=radius*.626f*Mathf.Cos(a),z=radius*.626f*Mathf.Sin(a);
                    b.Drum(P(d+.076f*s,y,z),P(d+.097f*s,y,z),.022f,Edge,6);
                }
            }
            return b;
        }

        internal static MotorMesh Blade(int slot,float width)
        {
            var b=new MotorMesh();
            float limit=width*.5f;
            var trim=Deep[slot];
            b.Block(P(0,.485f,-.176f),P(width-.17f,.27f,.15f),Iron,.065f);
            b.Block(P(0,.544f,-.13f),P(width,.161f,.23f),trim,.07f);
            if(slot==0)
            {
                // Quarter cylinder rolled forward at the lip, with replaceable teeth.
                for(int i=0;i<12;i++)
                {
                    float a=(i-5.5f)*9;
                    Quaternion turn=Quaternion.Euler(a,0,0);
                    var p=P(0,.38f,.381f)+turn*P(0,0,-.489f);
                    b.Block(p,P(width,.087f,.059f),i==0?Edge:Lacquer[slot],0,turn);
                }
                b.Block(P(0,.765f,.099f),P(width+.015f,.088f,.148f),Bone,.04f);
                b.Block(P(0,.041f,.111f),P(width,.105f,.231f),Iron,.037f,-10);
                for(int i=-5;i<=5;i++)
                {
                    float x=i*width/11;
                    b.Block(P(x,.021f,.211f),P(width/11-.023f,.083f,.165f),Brass,.016f,7);
                    b.Drum(P(x,.116f,-.022f),P(x,.116f,.075f),.026f,Iron,7);
                }
            }
            else
            {
                b.Block(P(0,.707f,-.028f),P(width,.22f,.528f),Lacquer[slot],.108f,-10);
                b.Block(P(0,.734f,.215f),P(width-.181f,.055f,.085f),Bone,.027f);
                b.Block(P(0,.746f,.238f),P(.58f,.103f,.085f),Green,.035f);
                for(int i=-2;i<=2;i++)
                    b.Block(P(.091f*i,.743f,.284f),P(.062f,.054f,.02f),LED,.008f,0,0,22);
                for(int i=0;i<11;i++)
                    b.Block(P((i-5)*width/13,.816f,-.09f),P(.077f,.036f,.27f),i%2==0?trim:Brass,.011f,-10,17);
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=(limit-.05f)*s;
                b.Block(P(x,.39f,.104f),P(.098f,.737f,.57f),trim,.047f,-12);
                b.Block(P(x,.701f,.25f),P(.117f,.234f,.117f),Brass,.041f,4);
                b.Drum(P(x,.8f,.25f),P(x,.996f,.25f),.024f,Iron,8);
                b.Drum(P(x,.947f,.25f),P(x,1.04f,.25f),.051f,slot==2?LED:Lamp,8,.042f);
                b.Drum(P(x,.322f,.132f),P(x+.111f*s,.322f,.132f),.169f,Brass,14,.126f);
                b.Drum(P(x+.082f*s,.322f,.132f),P(x+.144f*s,.322f,.132f),.084f,Iron,8);
            }
            return b;
        }

        internal static MotorMesh Cutter(int slot,float width)
        {
            var b=new MotorMesh();
            float r=width*.5f-.102f;
            b.Drum(P(-r,0,0),P(r,0,0),.18f,Green,24);
            for(int s=-1;s<=1;s+=2)
            {
                b.Drum(P(r*s,0,0),P((r-.091f)*s,0,0),.288f,Brass,16);
                float pitch=slot==1?.49f:.69f;
                b.Helix((r-.114f)*s,0,.319f,pitch,slot==1?Iron:Deep[2],slot==1?Edge:LED);
                if(slot==2)
                {
                    for(int i=0;i<18;i++)
                    {
                        float x=(r-.139f)*s*i/18;
                        var q=Quaternion.Euler(x*360/pitch,0,0);
                        b.Block(q*P(x,.296f,.009f),P(.147f,.105f,.105f),Brass,.022f,q);
                    }
                }
            }
            return b;
        }

        internal static MotorMesh Bin()
        {
            var b=new MotorMesh();
            b.Block(P(0,0,0),P(1.206f,.247f,.741f),Wax,.091f);
            for(int j=0;j<3;j++)
            for(int i=0;i<6;i++)
            {
                float h=.115f+.066f*Mathf.Cos((i+j)*4.78f);
                b.Block(P((i-2.5f)*.195f,h,(j-1)*.197f),P(.204f,.151f,.218f),
                    (i+j)%3==0?Bone:Wax,.052f,j*8,i*41,j*15-i*7);
            }
            return b;
        }
    }
}
