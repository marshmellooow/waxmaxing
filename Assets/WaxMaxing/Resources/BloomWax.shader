Shader "WaxMaxing/Pressed amber"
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Mesh { float4 p:POSITION; float3 n:NORMAL; half4 paint:COLOR; };
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half4 paint:COLOR; half fog:TEXCOORD2; };
            V Vert(Mesh i)
            {
                V o; o.w=TransformObjectToWorld(i.p.xyz); o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(i.n); o.paint=i.paint; o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 v=SafeNormalize(GetCameraPositionWS()-i.w),n=normalize(i.n);
                n*=dot(v,n)<0?-1:1;
                Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
                half sun=dot(n,l.direction);
                half gloss=pow(saturate(dot(n,SafeNormalize(l.direction+v))),36);
                half rim=pow(saturate(1-dot(n,v)),2.8);
                half bright=i.paint.a;
                half3 body=i.paint.rgb*(.62+(.46*l.shadowAttenuation)*saturate(.6*sun+.4));
                body+=half3(.98,.56,.18)*bright*(.2+.22*saturate(-sun));
                body+=half3(1,.92,.72)*(gloss*(.29+bright*.78)+rim*(.12+bright*.43));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    body=SRGBToLinear(body);
                #endif
                return half4(MixFog(body,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
