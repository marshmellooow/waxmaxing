Shader "WaxMaxing/Gleitspur"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-5" }
        Pass
        {
            Offset -1, -1
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Vary { float4 clip:SV_POSITION; float3 stroke:TEXCOORD0; };
            Vary Vert(float3 p:POSITION,float3 uv:TEXCOORD0)
            {
                Vary o;
                o.clip=TransformWorldToHClip(p);
                o.stroke=float3(uv.xy,max(0,_Time.y-uv.z));
                return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                float x=i.stroke.x;
                float age=i.stroke.z;
                float w=abs(x);
                float fleck=.5+.5*sin(i.stroke.y*106.8+x*12)*cos(i.stroke.y*33+x*5);
                half3 ridge=half3(1.33,.977,.59);
                half3 trench=half3(.205,.086,.061);
                half3 wax=lerp(trench,ridge,smoothstep(.12,.22,x));
                wax=lerp(wax,half3(.53,1.35,1.01),.91*(1-smoothstep(0,.68,age))*(1-smoothstep(.28,.65,w)));
                half edge=(1-smoothstep(.61,.96,w))*(.55+.41*fleck);
                return half4(wax,edge*(1-smoothstep(.14,2.7,age))*.89);
            }
            ENDHLSL
        }
    }
}
