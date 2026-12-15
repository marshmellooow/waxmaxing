Shader "WaxMaxing/Launch Vapour"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 p:POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            struct Vary { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half4 tint:COLOR; };
            Vary Vert(Input i)
            {
                Vary o; o.p=TransformObjectToHClip(i.p.xyz); o.uv=i.uv; o.tint=i.tint; return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                float edge=saturate(1-abs(2*i.uv.y-1));
                i.tint.a*=edge*edge*smoothstep(0,.09,i.uv.x)*(.71+.29*sin(i.uv.x*41));
                return i.tint;
            }
            ENDHLSL
        }
    }
}
