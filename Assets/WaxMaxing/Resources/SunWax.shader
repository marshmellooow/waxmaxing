Shader "WaxMaxing/Sonnenbruch"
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Collector;
            CBUFFER_END
            struct V { float3 pos:POSITION; float3 n:NORMAL; float4 start:TEXCOORD0; float4 launch:TEXCOORD1; half4 paint:COLOR; };
            struct P { float4 clip:SV_POSITION; float3 pos:TEXCOORD0; half3 n:TEXCOORD1; half4 paint:COLOR; half fog:TEXCOORD2; };

            float3 tumble(float3 p,float3 axis,float c,float s)
            {
                return p*c+cross(axis,p)*s+axis*dot(axis,p)*(1-c);
            }
            P Vert(V v)
            {
                float seed=v.launch.w;
                float age=max(0,_Collector.w-v.start.w);
                float t=saturate(age/(.608+.161*seed));
                float spin=t*(4.8+seed*6.28);
                float3 axis=normalize(float3(v.launch.z,.42+seed*.5,-v.launch.x));
                float s,c; sincos(spin,s,c);
                float3 p=v.start.xyz+v.launch.xyz*age-float3(0,4.905*age*age,0);
                float arc=smoothstep(.35,1,t);
                p=lerp(p,_Collector.xyz,arc)+float3(0,.29*4*arc*(1-arc),0);
                float size=smoothstep(0,.065,t)*(1-smoothstep(.72,.99,t));
                P o;
                o.pos=p+tumble(v.pos,axis,c,s)*size;
                o.n=tumble(v.n,axis,c,s);
                o.clip=TransformWorldToHClip(o.pos);
                o.paint=v.paint;
                o.fog=ComputeFogFactor(o.clip.z);
                return o;
            }
            half4 Frag(P i):SV_Target
            {
                half3 toward=SafeNormalize(GetCameraPositionWS()-i.pos),n=normalize(i.n);
                n*=dot(toward,n)<0?-1:1;
                Light l=GetMainLight();
                half gloss=pow(saturate(dot(n,SafeNormalize(toward+l.direction))),31);
                half rim=pow(saturate(1-dot(n,toward)),2);
                half3 rgb=i.paint.rgb*(.82+.24*dot(n,l.direction))+half3(1,.74,.34)*i.paint.a*.24;
                rgb+=half3(1,.95,.8)*(gloss+.47*rim);
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    rgb=SRGBToLinear(rgb);
                #endif
                return half4(MixFog(rgb,i.fog),1);
            }
            ENDHLSL
        }
    }
}
