Shader "WaxMaxing/Resonanz"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Limits;
            struct V
            {
                float4 p : SV_POSITION;
                float2 xz : TEXCOORD0;
                float band : TEXCOORD1;
                half4 color : COLOR;
            };
            V Vert(float3 p:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                V o;
                float3 w=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(w);
                o.xz=w.xz;
                o.band=uv.y*2-1;
                o.color=color;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 edge=min(i.xz,_Limits.xy-i.xz);
                clip(min(edge.x,edge.y));
                // Two dark rims stay visible against a bright dune even with audio off.
                float x=abs(i.band),blur=clamp(fwidth(i.band)*.5,.025,.32);
                half echo=step(i.color.r,i.color.b);
                half3 rim=lerp(half3(.57,.125,.095),half3(.032,.16,.29),echo);
                half3 body=lerp(half3(1,.79,.19),half3(.06,1,.91),echo);
                half3 centre=lerp(half3(1,1,.91),half3(.75,1,1),echo);
                half3 c=lerp(centre,body,smoothstep(.22-blur,.22+blur,x));
                c=lerp(c,rim,smoothstep(.62-blur,.62+blur,x));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c=SRGBToLinear(c);
                #endif
                return half4(c,(1-smoothstep(1-blur,1,x))*i.color.a);
            }
            ENDHLSL
        }
    }
}
