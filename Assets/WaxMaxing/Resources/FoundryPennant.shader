Shader "WaxMaxing/Foundry Pennant"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _ShiftLight;
            struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0; half3 color:COLOR;};
            V Vert(float4 p:POSITION,float2 uv:TEXCOORD0,half4 c:COLOR)
            {
                V o;
                float d=uv.y*uv.y;
                float a=p.x*3.4-_ShiftLight.w*3.6+uv.y*3;
                p.xyz+=float3(.118+.114*sin(a),.041+.046*cos(a),.117*cos(a+uv.x))*d;
                o.p=TransformObjectToHClip(p.xyz);o.color=c.rgb*(.914+.092*sin(a));o.uv=uv;return o;
            }
            half4 Frag(V i):SV_Target
            {
                half stitch=smoothstep(.02,.043,i.uv.y)*(1-smoothstep(.076,.097,i.uv.y));
                return half4(lerp(i.color,half3(.98,.793,.442),stitch),1);
            }
            ENDHLSL
        }
    }
}
