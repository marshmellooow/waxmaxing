Shader "WaxMaxing/Cast Shaving"
{
    Properties
    {
        [HideInInspector] _BladeBits("Ausstich",Integer)=0
        [HideInInspector] _Pigment("Wachsfarbe",Color)=(1,.8,.4,1)
        [HideInInspector] _BladeShape("Maße",Vector)=(3,0,4,1)
        [HideInInspector] _RibbonTiming("Ablauf",Vector)=(0,1,0,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                int _BladeBits;
                float4 _Pigment, _BladeShape, _RibbonTiming;
            CBUFFER_END
            struct Input { float4 positionOS : POSITION; float2 cell : TEXCOORD0; };
            struct Vary { float4 positionCS : SV_POSITION; half3 color : COLOR; };
            Vary Vert(Input i)
            {
                Vary o;
                uint bit=(uint)i.cell.y*7u+(uint)i.cell.x;
                if((((uint)_BladeBits>>bit)&1u)==0u)
                {
                    o.positionCS=float4(2,2,2,1);o.color=0;return o;
                }
                float age=saturate((_Time.y-_RibbonTiming.x)*_RibbonTiming.y);
                float along=(i.positionOS.z-_BladeShape.y)/_BladeShape.z;
                float angle=lerp(.48,6.7,smoothstep(.03,.82,age))*_BladeShape.w;
                float growth=lerp(.18,1,smoothstep(0,.34,age));
                float lengthM=(.32+.055*_BladeShape.z)*growth;
                float radius=lengthM/angle;
                float sn,cs;sincos(along*angle,sn,cs);
                float fade=1-smoothstep(.64,1,age);
                float3 p=float3((i.positionOS.x-_BladeShape.x)*.067,(1-cs)*radius,-sn*radius)*fade;
                p.y+=(.035+.17*sin(age*3.14159))*_BladeShape.w;
                p.z-=.21*age*_BladeShape.w;
                float3 normal=TransformObjectToWorldNormal(float3(0,cs,sn));
                half light=abs(dot(normal,half3(.36,.85,-.39)));
                o.positionCS=TransformObjectToHClip(p);
                o.color=_Pigment.rgb*(.64h+.35h*light)+half3(.10h,.06h,.02h)*pow(light,6);
                return o;
            }
            half4 Frag(Vary i) : SV_Target { return half4(i.color,1); }
            ENDHLSL
        }
    }
}
