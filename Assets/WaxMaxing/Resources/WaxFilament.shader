Shader "WaxMaxing/Schmelzfäden"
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
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _RootAge[18];
                float4 _TipSize[18];
                float4 _Arc[18];
                float4 _Pigment[18];
            CBUFFER_END
            struct Vary
            {
                float4 clip:SV_POSITION;
                float3 world:TEXCOORD0;
                half3 normal:TEXCOORD1;
                half3 tint:TEXCOORD2;
                half heat:TEXCOORD3;
            };
            Vary Vert(float3 spoke:POSITION,float2 uv:TEXCOORD0)
            {
                Vary o=(Vary)0;
                int id=(int)round(uv.y);
                if(_TipSize[id].w<=0) { o.clip=float4(0,0,-1,1); return o; }
                float3 origin=_RootAge[id].xyz;
                float3 destination=_TipSize[id].xyz;
                float t=_RootAge[id].w;
                float u=uv.x;
                float tip=smoothstep(.005,.926,t);
                float tail=smoothstep(.28,1,t);
                float k=lerp(tail,tip,u);
                float3 arc=_Arc[id].xyz;
                float3 ray=destination-origin;
                float3 across=SafeNormalize(cross(float3(0,1,0),ray)+float3(.0001,0,.0001));
                float spin=7.6*k-5*t+_Arc[id].w;
                float3 wobble=sin(spin)*across*.042;
                float3 delta=arc+wobble;
                // Lift a continuous tongue from the surface. Both ends are
                // constrained, even while the operator turns or walks.
                float3 p=origin+ray*k+delta*(4*k*(1-k));
                float3 tangent=SafeNormalize(ray+4*delta*(1-2*k)+1.2768*k*(1-k)*cos(spin)*across);
                float3 vertical=SafeNormalize(cross(across,tangent));
                float3 lateral=cross(tangent,vertical);
                float3 n=lateral*spoke.x+vertical*spoke.y;
                float cap=sqrt(saturate(1-pow(abs(2*u-1),6)));
                float neck=smoothstep(.25,.68,t)*(1-smoothstep(.3,.77,u));
                float crown=exp2(-104*(u-.862)*(u-.862));
                float root=exp2(-75*(u-.12)*(u-.12));
                float ripple=sin(u*18-12*t+_Arc[id].w);
                float thickness=(.46+.76*crown+.52*root+.115*ripple)*cap;
                thickness*=1-.69*neck;
                float radius=_TipSize[id].w*thickness*(1-.46*k);
                radius*=smoothstep(0,.14,t)*(1-smoothstep(.78,1,t));
                o.world=p+n*radius;
                o.clip=TransformWorldToHClip(o.world);
                float tilt=pow(abs(2*u-1),8)*sign(u-.5)*3+.29*ripple;
                o.normal=normalize(n+tangent*tilt);
                o.tint=lerp(_Pigment[id].rgb,half3(1,.875,.36),.12h);
                o.heat=1-t;
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                half3 normal=normalize(i.normal);
                half3 view=SafeNormalize(GetCameraPositionWS()-i.world);
                half3 light=SafeNormalize(GetMainLight().direction+half3(.24,.38,.07));
                half3 reflectDir=reflect(-view,normal);
                half coat=saturate(dot(normal,view));
                half rim=pow(1-coat,2.1h);
                half lobe=pow(saturate(dot(normal,SafeNormalize(view+light))),44);
                half wax=saturate(dot(normal,light)*.53h+.61h);
                half oblong=smoothstep(.68,.995,reflectDir.y);
                half white=smoothstep(.64,.74,reflectDir.x)*(1-smoothstep(.76,.87,reflectDir.x));
                half3 lightWax=i.tint*(.36h+wax*.65h+.44h*i.heat);
                lightWax+=i.tint*i.tint*.48h*coat+half3(1,.43,.09)*rim*(.17h+.27h*i.heat);
                half3 sheen=half3(1,.91,.65)*(lobe*1.14h+white*.35h+oblong*.28h);
                return half4(lightWax+sheen,1);
            }
            ENDHLSL
        }
    }
}
