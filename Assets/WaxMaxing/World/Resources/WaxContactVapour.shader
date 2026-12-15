Shader "WaxMaxing/Warm Wax Vapour"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input {float4 p:POSITION; float2 uv:TEXCOORD0; half4 c:COLOR;};
            struct Vary {float4 clip:SV_POSITION; float2 uv:TEXCOORD0; half4 c:COLOR;};
            Vary Vert(Input v)
            {
                Vary o; o.clip=TransformObjectToHClip(v.p.xyz); o.uv=v.uv; o.c=v.c; return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                float y=i.uv.y;
                float taper=smoothstep(0,.22,y)*(1-smoothstep(.65,1,y));
                float x=i.uv.x-.5-.18*sin(5.9*y-.7);
                float w=.032+.12*y;
                float ribbon=1-smoothstep(w,w+.12,abs(x));
                return half4(i.c.rgb,i.c.a*taper*ribbon);
            }
            ENDHLSL
        }
    }
}
