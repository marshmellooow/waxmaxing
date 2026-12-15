Shader "WaxMaxing/Leuchtring"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+15" }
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
                float4 _Flow;
                float4 _Hue;
                float4 _Guide;
            CBUFFER_END
            struct Vary { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; };
            Vary Vert(float3 position:POSITION, float2 uv:TEXCOORD0)
            {
                Vary o;
                o.clip=TransformObjectToHClip(position);
                o.uv=uv;
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                float v=i.uv.y;
                float a=i.uv.x;
                half3 jade=_Hue.rgb;
                half3 dark=half3(.019,.12,.128);
                half ahead=_Guide.y*(1-smoothstep(.039,.073,abs(frac(a-_Guide.x+.5)-.5)));
                jade=lerp(jade,half3(1.6,1.66,1.58),ahead);
                float ripple=frac(a*12-_Flow.x*.96);
                float flare=smoothstep(.72,.93,ripple)*(1-smoothstep(.93,1,ripple));
                if(v>1.1)
                {
                    float h=v-2;
                    float throat=abs(frac(a*8-.5*_Flow.x)-.5);
                    float chevron=abs(throat-(h-.24)*.88);
                    float ink=(1-smoothstep(.063,.08,chevron))*smoothstep(.19,.28,h)*(1-smoothstep(.63,.77,h));
                    float post=ahead*(1-smoothstep(.5,.82,h));
                    return half4(jade*(.91+ink*.67),_Flow.y*saturate(.24*pow(saturate(1-h),3)+ink*.92+post*.78));
                }
                float outside=abs(v-.5);
                float bright=1-smoothstep(.165,.23,outside);
                half3 color=lerp(dark,jade*(1.12+.53*flare),bright);
                color+=half3(.57,.48,.35)*(1-smoothstep(.03,.095,outside));
                return half4(color,(1-smoothstep(.30,.48,outside))*_Flow.y);
            }
            ENDHLSL
        }
    }
}
