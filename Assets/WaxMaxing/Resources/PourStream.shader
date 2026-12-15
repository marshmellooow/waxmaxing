Shader "WaxMaxing/Casting jet"
{
    Properties { _Tint("Melt",Color)=(1,.55,.09,1) _Clock("Clock",Float)=0 }
    SubShader
    {
        Tags { "Queue"="Transparent-80" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _Tint;
            float _Clock;
            struct V { float4 p:SV_POSITION; float3 ray:TEXCOORD0; half3 n:TEXCOORD1; float2 uv:TEXCOORD2; };
            V Vert(float3 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0)
            {
                V o;
                float3 w=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(w);
                o.ray=GetCameraPositionWS()-w;
                o.n=TransformObjectToWorldNormal(n);
                o.uv=uv;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 eye=SafeNormalize(i.ray);
                half3 n=normalize(i.n);
                half ripples=.5+.5*sin(i.uv.y*29-_Clock*28);
                half gleam=pow(saturate(dot(n,normalize(eye+half3(.52,.3,.2)))),16);
                half rim=1-saturate(abs(dot(eye,n)));
                half3 c=_Tint.rgb*(.86+.16*ripples)+(.16+.48*gleam+.14*rim)*half3(1,.89,.54);
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
