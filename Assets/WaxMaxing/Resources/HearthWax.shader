Shader "WaxMaxing/Ofenglut"
{
    Properties
    {
        _Cinder ("Glutfunke", Float) = 0
        _Heat ("Schmelzbetrieb", Float) = 0
        _ImpactAge ("Zeit seit Einwurf", Float) = 3
        _MotionTime ("Bewegung", Float) = 0
        _Calm ("Ruhiges Licht", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Cinder, _Heat, _ImpactAge, _MotionTime, _Calm;
            CBUFFER_END
            struct Input { float4 position:POSITION; float2 uv:TEXCOORD0; float2 face:TEXCOORD1; };
            struct Vary { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; float2 face:TEXCOORD1; };
            Vary Vert(Input i)
            {
                float3 pos=i.position.xyz;
                if(i.face.x>2.5 && _Cinder<.5)
                {
                    float t=saturate(_ImpactAge/.46);
                    float a=i.uv.x*6.2831853, edge=i.uv.y;
                    float rise=4*t*(1-t), tipHeight=.5+.5*cos(8*a+.55*sin(3*a));
                    float spread=.095+.17*t+edge*.035*rise;
                    pos.xz+=float2(cos(a),sin(a))*spread;
                    pos.y+=edge*(.065+.12*tipHeight*tipHeight)*rise;
                }
                Vary o; o.clip=TransformObjectToHClip(pos); o.uv=i.uv; o.face=i.face; return o;
            }

            float Tongue(float2 p,float center,float width,float height,float t)
            {
                float h=p.y/height;
                float lean=(.04*sin(t+2.4*h)+.13*sin(2.1*h-t*.7))*h;
                float taper=width*(1-h*h)*(.83+.14*sin(h*6-t));
                return (taper-abs(p.x-center-lean))*4;
            }

            half4 Frag(Vary i):SV_Target
            {
                float2 p=2*i.uv-1;
                if(_Cinder>.5)
                {
                    float d=abs(p.x)*1.25+abs(p.y)*.82;
                    clip(1-d);
                    return half4(lerp(half3(1,.19,.021),half3(1,.86,.39),saturate(1.3-d)),1-smoothstep(.58,1,d));
                }
                float t=_MotionTime, age=_ImpactAge;
                if(i.face.x>2.5)
                {
                    float splash=sin(saturate(age/.46)*3.14159265);
                    clip(splash*(1-_Calm)-.045);
                    half3 amber=lerp(half3(.94,.41,.09),half3(1,.84,.48),smoothstep(.67,1,i.uv.y));
                    return half4(amber,splash*.85);
                }
                float pulse=saturate(age*15)*exp(-4*age)*lerp(1,.52,_Calm);
                float r=length(p);
                if(i.face.x<.5)
                {
                    clip(1-r);
                    float bed=saturate(1-(p.y*.5+.5));
                    float height=.37+.18*_Heat+.31*pulse;
                    float2 fire=float2(p.x,(p.y+1)*.55);
                    float flame=max(Tongue(fire,-.36,.27,height*(.84+.09*sin(t*2.2)),t*2),
                                    max(Tongue(fire,.035,.39,height*1.52,t*2.1+1),Tongue(fire,.4,.23,height*1.05,t*1.8+3)));
                    half3 fuel=lerp(half3(.08,.013,.007),half3(.62,.084,.014),bed*bed);
                    half3 color=lerp(fuel,half3(1,.26,.022),smoothstep(-.2,.15,flame));
                    color=lerp(color,half3(1,.69,.17),smoothstep(.20,.64,flame)*(.67+.24*_Heat));
                    return half4(color*(1-.28*smoothstep(.80,1,r)),1);
                }
                if(i.face.x<1.5)
                {
                    clip(1-r);
                    float wave=sin(8*p.y+2.1*sin(4*p.x+t*.65)+t*.66);
                    float swirl=sin(9*r+3*p.y+1.6*sin(3*p.x-t*.32)+t*.43);
                    float moltenStreak=smoothstep(.79,.98,swirl)*(.25+.75*smoothstep(-.3,.95,wave));
                    float ring=abs(length(p-float2(-.135,.197))-age*2.38);
                    float secondRing=abs(length(p-float2(-.135,.197))-max(0,age-.105)*2.08);
                    float ripple=((1-smoothstep(.019,.11,ring))+
                       .42*smoothstep(.10,.15,age)*(1-smoothstep(.025,.10,secondRing)))*exp(-2.65*age)*(1-_Calm);
                    half3 color=lerp(half3(.41,.13,.022),half3(.98,.52,.105),.5+.5*wave);
                    color=lerp(color,half3(1,.77,.34),moltenStreak*.68+ripple*.72);
                    color*=1-.23*smoothstep(.82,.99,r);
                    return half4(color,1);
                }
                // The kettle carries most of its heat beneath the melt. An arriving load
                // briefly draws flames across the rim; their tips grow from the liquid.
                float height=.04+_Heat*.12+pulse*.92;
                float2 flamePos=float2(p.x,i.uv.y);
                float phase=t*2.2+i.face.y;
                float d=max(Tongue(flamePos,-.34,.22,height*.76,phase),
                            max(Tongue(flamePos,0,.32,height,phase+1.5),Tongue(flamePos,.35,.21,height*.71,phase-2)));
                float alpha=smoothstep(-.045,.11,d)*smoothstep(0,.035,i.uv.y)*saturate(pulse*4+_Heat*.26);
                clip(alpha-.018);
                half3 color=lerp(half3(1,.19,.022),half3(1,.80,.26),smoothstep(.11,.73,d));
                return half4(color,alpha*.93);
            }
            ENDHLSL
        }
    }
}
