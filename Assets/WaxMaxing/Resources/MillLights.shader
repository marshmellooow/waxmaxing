Shader "WaxMaxing/Opal Lights"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _ShiftLight;
            struct V {float4 p:SV_POSITION;float glow:TEXCOORD0;};
            V Vert(float4 p:POSITION,float2 uv:TEXCOORD0)
            {
                V o;o.p=TransformObjectToHClip(p.xyz);
                o.glow=saturate(1.34-uv.y);return o;
            }
            half4 Frag(V i):SV_Target
            {
                return half4(lerp(half3(1,.391,.046),half3(2.22,1.69,.783),i.glow)*(1+.3*_ShiftLight.y),1);
            }
            ENDHLSL
        }
    }
}
