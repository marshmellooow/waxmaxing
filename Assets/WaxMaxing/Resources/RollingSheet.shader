Shader "WaxMaxing/Rolling sheet"
{
    Properties
    {
        _Fill("Roll, heat, gilt, clock", Vector)=(1,0,0,0)
        _Tone("Wax", Color)=(1,.55,.18,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Sheet
            #pragma fragment Wax
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Fill;
                half4 _Tone;
            CBUFFER_END

            struct Ribbon { float4 v:POSITION; };
            struct Paper
            {
                float4 pos:SV_POSITION;
                float3 n:TEXCOORD0;
                float3 toEye:TEXCOORD1;
                float3 uv:TEXCOORD2;
                float fog:TEXCOORD3;
            };

            Paper Sheet(Ribbon a)
            {
                Paper o;
                float u=a.v.x,z=a.v.y,side=a.v.z;
                float s=max(0,u);
                // The leading lip stays on the cut. Pitch the strip into a
                // tightening spiral without changing the amount of visible wax.
                float finish=smoothstep(.35,1,s);
                float turns=lerp(3.2,11.86,_Fill.x);
                float angle=s*turns+.086*z*z*s+.047*z*s;
                float sa,ca;
                sincos(angle,sa,ca);
                float radius=1-.674*s*_Fill.x+.033*side;
                float edge=z*1.12*(1-.094*finish);
                float ripple=sin(9*z+_Fill.w*9+s*5)*.032*(.28+_Fill.y);
                float3 local=float3(sa*radius+min(u,0)*9,1-ca*radius+ripple,edge);
                local.y+=abs(z*z*z)*.079+.074*z*s;
                o.pos=TransformObjectToHClip(local);
                o.toEye=GetCameraPositionWS()-TransformObjectToWorld(local);
                o.n=TransformObjectToWorldNormal(normalize(float3(sa,-ca,-.12*z)*side));
                o.uv=float3(u,z,ca);
                o.fog=ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 Wax(Paper i):SV_Target
            {
                half3 v=SafeNormalize(i.toEye);
                half3 n=normalize(i.n);
                n*=dot(v,n)<0?-1:1;
                Light sun=GetMainLight();
                half edge=smoothstep(.84,.9,abs(i.uv.y));
                half mark=1-smoothstep(.028,.045,abs(abs(i.uv.y)-.697));
                half3 glaze=lerp(_Tone.rgb,half3(1,.51,.071),_Fill.z*.65);
                half3 tint=lerp(glaze,half3(1,.835,.42),saturate(edge*.82+mark*.61*_Fill.z));
                half sheen=pow(saturate(1-dot(n,v)),2.35);
                half spec=pow(saturate(dot(n,SafeNormalize(float3(.21,.85,.39)+v))),26);
                half3 col=tint*(.48+.38*saturate(n.y*.5+.5)+sun.color*(.46*saturate(dot(n,sun.direction))));
                col+=half3(1,.69,.32)*(spec*.46+sheen*.29+.12*edge+.09*_Fill.y);
                col+=tint*(.072+.053*i.uv.z+.026*cos(i.uv.y*46));
                return half4(MixFog(col,i.fog),1);
            }
            ENDHLSL
        }
    }
}
