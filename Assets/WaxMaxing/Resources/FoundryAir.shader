Shader "WaxMaxing/Updraft"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _ShiftLight;
            struct V {float4 p:SV_POSITION;float2 uv:TEXCOORD0; half4 color:COLOR;half steam:TEXCOORD1;};
            V Vert(float4 p:POSITION,float2 uv:TEXCOORD0,float4 seed:TEXCOORD1)
            {
                V o;
                float seconds=_ShiftLight.w;
                float3 w=TransformObjectToWorld(p.xyz);
                float r=0,fade;
                float a=seed.x*6.28;
                o.uv=uv; o.steam=step(1.5,seed.w);
                if(seed.w>1.5)
                {
                    float age=frac(seconds*.071+seed.x);
                    w+=float3(age*age*10+age*2,age*8,age*age*2.7)+float3(cos(38*a),.21,sin(37*a))*(.16+1.31*age);
                    r=.401+1.97*age+seed.z*age;
                    o.color=half4(lerp(half3(1,.907,.749),half3(.938,.51,.385),_ShiftLight.y),.36*(1-age)*(1-age));
                }
                else if(seed.w>.5)
                {
                    float age=frac(seconds*(.439+seed.y*.25)+seed.x);
                    w+=float3(.39*age+.13*sin(age*6+39*a),1.868*age,.29*age+.15*cos(33*a));
                    r=.009+seed.z*.017;
                    o.color=half4(2.4,1.37,.378,.99*sin(age*3.14159));
                }
                else
                {
                    float age=frac(seconds*(.032+seed.z*.085)+seed.x);
                    w+=float3((age-.5)*5.31,.51*sin(19*age+seed.y*42),1.53*age+sin(7*age+a)*.61);
                    float dist=length(GetCameraPositionWS()-w);
                    fade=smoothstep(.71,2.1,dist)*(1-smoothstep(8,21,dist));
                    r=.013+seed.z*.021;
                    o.color=half4(1.91,1.404,.548,sin(age*3.14159)*fade*(.51+.29*_ShiftLight.y));
                }
                float3 eye=TransformWorldToView(w);
                eye.xy+=uv*r;
                o.p=mul(UNITY_MATRIX_P,float4(eye,1));
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half d=dot(i.uv,i.uv);
                half shape=saturate(1-d);
                i.color.a*=lerp(shape*shape,shape*shape*shape,i.steam);
                return i.color;
            }
            ENDHLSL
        }
    }
}
