Shader "WaxMaxing/Wax Shavings"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Input { float4 p : POSITION; half3 n : NORMAL; half4 color : COLOR; };
            struct Vary { float4 clip : SV_POSITION; half3 color : COLOR; };
            Vary Vert(Input i)
            {
                Vary o;
                o.clip=TransformObjectToHClip(i.p.xyz);
                half light=abs(dot(normalize(TransformObjectToWorldNormal(i.n)),half3(0.36h,0.85h,-0.39h)));
                o.color=i.color.rgb*(0.56h+light*0.42h)+half3(0.034h,0.021h,0.008h)*light;
                return o;
            }
            half4 Frag(Vary i) : SV_Target { return half4(i.color,1); }
            ENDHLSL
        }
    }
}
