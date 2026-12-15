Shader "WaxMaxing/Lighter flame"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct In { float3 position:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; };
            struct Out { float4 clip:SV_POSITION; float3 normal:TEXCOORD0; float3 world:TEXCOORD1; half h:TEXCOORD2; };
            Out Vert(In i)
            {
                Out o; o.h=i.uv.y;
                i.position.x+=.006*i.uv.y*i.uv.y;
                o.world=TransformObjectToWorld(i.position); o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.normal); return o;
            }
            half4 Frag(Out i):SV_Target
            {
                half facing=saturate(dot(normalize(i.normal),SafeNormalize(GetCameraPositionWS()-i.world)));
                half core=smoothstep(.22h,.91h,facing)*(1-smoothstep(.48h,.91h,i.h));
                half3 fire=lerp(half3(1,.24h,.012h),half3(1,.92h,.49h),core);
                fire=lerp(half3(.24h,.53h,.92h),fire,smoothstep(.03h,.29h,i.h));
                return half4(fire,lerp(.54h,.99h,facing)*(1-.24h*smoothstep(.84h,1,i.h)));
            }
            ENDHLSL
        }
    }
}
