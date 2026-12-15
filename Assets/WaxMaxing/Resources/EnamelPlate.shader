Shader "WaxMaxing/Brass and fired enamel"
{
    Properties { _Plate ("Aspect and pointer", Vector)=(4,0,0,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Plate;
            struct Varyings { float4 pos:SV_POSITION; float3 local:TEXCOORD0; half3 normal:TEXCOORD1; };
            Varyings Vert(float3 p:POSITION,float3 n:NORMAL)
            {
                Varyings o;
                o.pos=TransformObjectToHClip(p);
                o.local=p; o.normal=n;
                return o;
            }
            half4 Frag(Varyings i):SV_Target
            {
                half3 bronze=half3(.39,.20,.108);
                if(i.normal.z<.99) return half4(bronze*(.6h+.43h*i.normal.y),1);
                float2 p=float2(-i.local.x*_Plate.x,i.local.y);
                float2 size=.5*float2(_Plate.x,1.);
                float2 d=abs(p)-(size-.105);
                float dist=.105-(length(max(d,0.))+min(0.,max(d.x,d.y)));
                float aa=max(.0014,fwidth(p.y)+.4*fwidth(p.x));
                half sun=pow(saturate(.51+.45*sin(4.5*p.x+2.1*p.y)),3.);
                half3 brass=lerp(half3(.73,.421,.164),half3(1.,.83,.47),sun);
                half3 glaze=lerp(half3(.032,.132,.157),half3(.108,.309,.307),p.y+.5);
                glaze+=half3(.014,.029,.026)*smoothstep(.15,.43,p.y);
                half3 c=lerp(bronze*.58,brass,smoothstep(.011-aa,.011+aa,dist));
                c=lerp(c,bronze,smoothstep(.039-aa,.039+aa,dist));
                c=lerp(c,glaze,smoothstep(.055-aa,.055+aa,dist));
                c=lerp(c,brass*.68h,1-smoothstep(.004-aa*.4,.005+aa,abs(dist-.084)));
                float2 stud=float2(abs(p.x)-size.x+.177,p.y);
                float radius=length(stud);
                c=lerp(c,half3(.008,.01,.009),1-smoothstep(.060-aa,.065+aa,radius));
                c=lerp(c,brass*(.79+7*stud.y),1-smoothstep(.043-aa,.05+aa,radius));
                c=lerp(c,half3(1,.89,.53),1-smoothstep(.014-aa,.016+aa,length(stud-float2(-.011,.019))));
                if(_Plate.y>.5)
                {
                    float2 a=float2(p.x+size.x-.345,abs(p.y));
                    float bar=max(abs(a.y)-.044,abs(a.x-.203)-.215);
                    float wing=max(abs(a.x-a.y)-.067,a.x+a.y-.418);
                    c=lerp(c,brass*1.14,1-smoothstep(-aa,aa,min(bar,wing)));
                }
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
