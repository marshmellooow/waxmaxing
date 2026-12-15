Shader "WaxMaxing/Fuhrpark"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct V
            {
                float4 p:SV_POSITION;
                float3 w:TEXCOORD0;
                half3 n:TEXCOORD1;
                float3 local:TEXCOORD2;
                half4 paint:TEXCOORD3;
                half fog:TEXCOORD4;
            };
            V Vert(float3 p:POSITION,float3 n:NORMAL,half4 paint:COLOR)
            {
                V o;
                o.local=p; o.w=TransformObjectToWorld(p); o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(n);
                o.paint=paint;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                o.paint.rgb=SRGBToLinear(paint.rgb);
                #endif
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 n=normalize(i.n);
                half3 v=SafeNormalize(GetCameraPositionWS()-i.w);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
                half3 l=sun.direction;
                half3 r=reflect(-v,n);
                half3 c=i.paint.rgb;
                half lacquer=step(.87,i.paint.a);
                half alloy=step(.53,i.paint.a)-lacquer;
                half lamp=1-step(.18,i.paint.a);
                half occ=saturate(.54+.46*n.y);
                half light=saturate(.15+.85*dot(n,l))*sun.shadowAttenuation;
                half edge=pow(1-saturate(dot(n,v)),3);
                half3 ambient=lerp(half3(.32,.213,.16),half3(.60,.655,.705),occ);
                half3 lit=c*(ambient+min(sun.color,half3(1.34,1.3,1.26))*.73*light);
                half gleam=pow(saturate(dot(n,SafeNormalize(v+l))),48)*sun.shadowAttenuation;
                half glint=smoothstep(.86,.95,dot(r,normalize(half3(-.72,.65,.24))));
                half stripe=smoothstep(.26,.36,r.y)*(1-smoothstep(.38,.47,r.y));
                half3 sky=lerp(half3(.41,.23,.13),half3(.48,.73,.85),saturate(.5+r.y*2));
                half grain=sin((i.local.y+.09*i.local.x)*634+i.local.z*55);
                lit+=sky*(.16*edge+.065*stripe+.095*glint)*lacquer;
                lit+=alloy*(.09+.13*stripe+.023*grain+.2*edge+.2*glint)*sky;
                lit+=half3(1,.92,.72)*gleam*(.05+.47*lacquer+.64*alloy);
                lit+=c*edge*.22;
                lit=lerp(lit,c*1.52+half3(.13,.065,.016),lamp);
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
