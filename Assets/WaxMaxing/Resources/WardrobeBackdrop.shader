Shader "WaxMaxing/Umkleide"
{
    Properties { _Pedestal ("Stage",Float) = 0 }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Opaque"}
        Pass
        {
            ZWrite On
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Pedestal;
            CBUFFER_END
            struct Vary { float4 position:SV_POSITION; float2 uv:TEXCOORD0; float3 local:TEXCOORD1; };
            Vary Vert(float4 pos:POSITION,float2 uv:TEXCOORD0)
            {
                Vary o; o.position=TransformObjectToHClip(pos.xyz); o.uv=uv; o.local=pos.xyz; return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                if(_Pedestal>.5)
                {
                    float r=length(i.local.xz)*2;
                    float contact=exp(-dot(i.local.xz,i.local.xz)*16.5);
                    float band=1-smoothstep(.935,.956,r);
                    float lip=smoothstep(.973,.986,r);
                    float shimmer=pow(saturate(1-abs(i.local.x-.24)*2.34),2);
                    half3 top=lerp(half3(.021,.009,.01),half3(.33,.171,.071),1-contact);
                    top=lerp(half3(.79,.43,.143),top,band);
                    half3 side=half3(.17,.079,.04)+half3(.193,.129,.072)*shimmer;
                    side+=half3(.49,.29,.098)*smoothstep(.72,.94,i.local.y);
                    return half4(lerp(top,side,lip),1);
                }
                float2 p=(i.uv-.5)*2;
                float glow=exp(-dot((p-float2(0,.18))*float2(1.26,1.0),(p-float2(0,.18))*float2(1.26,1.0))*2.1);
                half3 c=lerp(half3(.068,.042,.053),half3(.52,.294,.136),glow);
                // Faint rolled-brass fan behind the shoulders, as on the enamel workshop plates.
                float2 fan=p-float2(.0,.14);
                float spoke=pow(abs(sin(atan2(fan.y,fan.x)*18)),24)*smoothstep(.34,.73,length(fan));
                c+=half3(.09,.061,.031)*spoke*glow;
                float grain=frac(sin(dot(floor(i.uv*float2(443,637)),float2(93.541,31.579)))*43758.54)-.5;
                return half4(c+grain*.009,1);
            }
            ENDHLSL
        }
    }
}
