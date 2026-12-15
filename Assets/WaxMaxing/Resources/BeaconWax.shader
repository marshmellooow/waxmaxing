Shader "WaxMaxing/Leuchtfeuer"
{
    Properties { _LightTint("Farbe",Color)=(1,.66,.23,1) }
    SubShader
    {
        Tags { "Queue"="Geometry+4" "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _LightTint;
            CBUFFER_END
            float4 _ShiftLight;
            struct V {float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; half h:TEXCOORD2; half fog:TEXCOORD3;};
            V Vert(float4 p:POSITION,float3 n:NORMAL,float2 uv:TEXCOORD0)
            {
                V o;
                float3 root=TransformObjectToWorld(float3(0,0,0));
                float a=root.x*4.375+root.z*2+_ShiftLight.w*3.1;
                float h=uv.y*uv.y;
                p.x+=h*(.69+.27*sin(a)+.11*sin(1.63*a+h*3));
                p.z+=.165*h*cos(a*1.24+h*2.7);
                p.y*=1+.068*h*sin(2.31*a);
                o.w=TransformObjectToWorld(p.xyz);
                o.p=TransformWorldToHClip(o.w);
                o.h=uv.y;
                o.n=TransformObjectToWorldNormal(n);
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half3 v=SafeNormalize(GetCameraPositionWS()-i.w);
                half face=saturate(dot(normalize(i.n),v));
                half center=pow(face,1.52)*smoothstep(.88,.32,i.h);
                half3 tint=lerp(half3(1.71,.542,.047),half3(2.53,1.82,.877),center);
                tint=lerp(half3(1,.267,.067),tint,smoothstep(.04,.33,face));
                half mist=smoothstep(34,141,length(GetCameraPositionWS()-i.w));
                tint=lerp(tint,half3(1,.714,.408),mist*.88);
                return half4(MixFog(tint*_LightTint.rgb,i.fog),1);
            }
            ENDHLSL
        }
    }
}
