Shader "WaxMaxing/Exhaust"
{
    Properties
    {
        [HideInInspector] _FlowClock ("Flow time", Float) = 0
        [HideInInspector] _FixedFlow ("Use local clock", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _FlowClock, _FixedFlow;
            CBUFFER_END
            struct Input { float4 pos:POSITION; float2 uv:TEXCOORD0; float3 n:NORMAL; };
            struct Vary { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; half3 n:TEXCOORD2; };
            Vary Vert(Input i)
            {
                Vary o; o.world=TransformObjectToWorld(i.pos.xyz); o.clip=TransformWorldToHClip(o.world);
                o.uv=i.uv; o.n=TransformObjectToWorldNormal(i.n); return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                float h=saturate(i.uv.y);
                float facing=saturate(dot(normalize(i.n),SafeNormalize(GetCameraPositionWS()-i.world)));
                float clock=lerp(_Time.y,_FlowClock,_FixedFlow);
                float ripple=.87+.13*sin(h*24+clock*13+sin(i.uv.x*12.566+clock*4));
                half3 color=lerp(half3(.27,.73,.81),half3(.95,.74,.41),smoothstep(.3,.86,h));
                half alpha=smoothstep(.03,.65,h)*(.22+.53*facing)*ripple;
                return half4(color,alpha);
            }
            ENDHLSL
        }
    }
}
