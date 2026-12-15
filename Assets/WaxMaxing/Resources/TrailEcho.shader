Shader "WaxMaxing/Rekordspur"
{
    Properties
    {
        _Visibility("Sichtbarkeit",Float)=1
        _Opponent("Renngeist",Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Visibility, _Opponent;
            CBUFFER_END
            struct V { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct P { float4 pos : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; };
            P vert(V v)
            {
                P o;
                o.world=TransformObjectToWorld(v.vertex.xyz);
                o.pos=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(P p) : SV_Target
            {
                half3 n=normalize(p.normal);
                half rim=1-saturate(dot(n,normalize(_WorldSpaceCameraPos-p.world)));
                half ink=smoothstep(.90,1,sin(p.world.y*38.0))*.16;
                half glow=rim*rim;
                half3 baseTone=_Opponent<.5?half3(.019,.22,.38):_Opponent<1.5?half3(.66,.17,.025):half3(.32,.041,.72);
                half3 edgeTone=_Opponent<.5?half3(.44,1.43,1.28):_Opponent<1.5?half3(1.58,1.23,.33):half3(1.29,.75,1.56);
                half3 blue=lerp(baseTone,edgeTone,saturate(glow+.14*n.y+ink));
                half fade=smoothstep(.65,1.5,distance(p.world,_WorldSpaceCameraPos));
                return half4(blue,fade*_Visibility*(.21+.53*glow+ink));
            }
            ENDHLSL
        }
    }
}
