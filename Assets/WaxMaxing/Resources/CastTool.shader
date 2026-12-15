Shader "WaxMaxing/Hand-finished tools"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 p:SV_POSITION; float3 ray:TEXCOORD0; half3 n:TEXCOORD1; float3 local:TEXCOORD2; half4 pigment:COLOR; half fog:TEXCOORD3; };
            V Vert(float3 p:POSITION,float3 n:NORMAL,half4 color:COLOR)
            {
                V o;
                float3 w=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(w);
                o.ray=GetCameraPositionWS()-w;
                o.n=TransformObjectToWorldNormal(n);
                o.local=p;
                o.pigment=color;
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 n=normalize(i.n),eye=SafeNormalize(i.ray);
                float3 p=i.local;
                float m=i.pigment.a;
                float3 reflected=reflect(-eye,n);
                float key=saturate(dot(n,normalize(float3(-.25,.84,.42))));
                float fresnel=pow(1-saturate(dot(eye,n)),3);
                float coordinate=reflected.x*.23+reflected.y*.66+reflected.z*.14;
                float phase=1420*p.x+8*sin(114*p.z)+81*p.z;
                float grain=sin(phase)*(1-smoothstep(1.7,3.2,fwidth(phase)));
                float bow=sin(p.x*86+p.z*31+coordinate*8);
                float sweep=pow(saturate(bow*.5+.5),9);
                float glint=pow(saturate(dot(reflected,normalize(float3(-.72,.47,.23)))),24);
                float bevel=pow(saturate(dot(reflected,normalize(float3(.45,.82,.22)))),10);
                float cut=710*p.x+4*sin(96*p.y)+5*cos(35*p.z);
                float grooves=sin(cut)*(1-smoothstep(1.7,3.2,fwidth(cut)));
                half3 paint=i.pigment.rgb;
                half3 wood=paint*(.9+.105*grooves+.07*sin(p.z*141+p.y*200)+.04*grain);
                half3 body=lerp(wood,paint,saturate(m*4))*(.51+.52*key+.09*n.y);
                body+=m*paint*(.12*bow+.03*grain+.07*sin(coordinate*15));
                body+=lerp(.058,.39,m)*glint+half3(.81,.88,.93)*(.14+.24*m)*bevel;
                body+=m*half3(.93,.85,.67)*sweep*.31;
                body+=half3(.91,.855,.72)*fresnel*(.126+.23*m);
                return half4(MixFog(body,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
