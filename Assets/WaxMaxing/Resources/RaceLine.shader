Shader "WaxMaxing/Leuchtspur"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Vary { float4 clip:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Vary Vert(float3 position:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                Vary o;
                o.clip=TransformObjectToHClip(position);
                o.uv=uv; o.color=color;
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                half side=abs(i.uv.x*2-1);
                float along=i.uv.y;
                float sparkle=along<0?abs(frac(along*12.0)-.5):abs(frac(along*1.25)-.5);
                half glint=1-smoothstep(.04,.16,sparkle);
                half3 ink=i.color.rgb*(1.12h+.54h*glint);
                ink=lerp(ink,half3(1.38,1.08,.94),.73h*(1-smoothstep(.056,.4,side)));
                ink=lerp(ink,half3(.021,.116,.122),smoothstep(.59,.83,side));
                return half4(ink,(1-smoothstep(.79,1,side))*i.color.a);
            }
            ENDHLSL
        }
    }
}
