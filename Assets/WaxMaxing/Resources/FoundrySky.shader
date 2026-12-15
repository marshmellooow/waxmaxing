Shader "WaxMaxing/Foundry Sky"
{
    Properties { _Basin ("Dünenhimmel",Float)=0 _BasinSky ("Himmelsgemälde",2D)="white" {} }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct SkyVertex { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            float _Basin;
            float4 _ShiftLight, _FoundrySun;
            TEXTURE2D(_BasinSky); SAMPLER(sampler_BasinSky);
            SkyVertex Vert(float4 vertex : POSITION)
            {
                SkyVertex o;
                o.pos=TransformObjectToHClip(vertex.xyz);
                o.dir=vertex.xyz;
                return o;
            }
            half4 Frag(SkyVertex i) : SV_Target
            {
                float3 v=normalize(i.dir);
                float h=saturate(v.y);
                half3 col=lerp(half3(.70,.68,.56),half3(.23,.43,.55),pow(h,.56));
                if(_Basin>.5)
                {
                    float a=atan2(v.x,v.z)/PI+.352+_ShiftLight.x;
                    float t=frac(a);
                    float height=asin(clamp(v.y,-.99,.99));
                    float y=clamp(height*1.227+.053+.019*cos(2*PI*a+1),.01,.986);
                    // Soft wrap under a feathered overlap. Both half-panoramas join
                    // before the polar fade. Avoid discontinuous derivatives at the wrap.
                    float2 uv=float2(t*.946+.027,y);
                    col=SAMPLE_TEXTURE2D_LOD(_BasinSky,sampler_BasinSky,uv,0).rgb;
                    float lobe=t>.5?t-1:t;
                    if(abs(lobe)<.027)
                    {
                        half3 left=SAMPLE_TEXTURE2D_LOD(_BasinSky,sampler_BasinSky,float2(.973+lobe*.946,y),0).rgb;
                        half3 right=SAMPLE_TEXTURE2D_LOD(_BasinSky,sampler_BasinSky,float2(.027+lobe*.946,y),0).rgb;
                        col=lerp(left,right,smoothstep(-.027,.027,lobe));
                    }
                    col=lerp(col,half3(.057,.296,.497),smoothstep(.544,.735,height));
                    float alignment=saturate(dot(v,_FoundrySun.xyz));
                    float glow=pow(alignment,13);
                    float haze=exp2(-max(0,height)*6);
                    float warm=_ShiftLight.y;
                    half3 evening=col*half3(.60,.358,.495)+half3(.032,.077,.196);
                    evening+=half3(.39,.073,.02)*haze;
                    col=lerp(col,evening,warm);
                    col=lerp(col,unity_FogColor.rgb,.78*pow(haze,2));
                    col+=half3(.63,.266,.056)*glow*(.51+.27*warm)+half3(.48,.135,.026)*pow(alignment,62);
                    col=lerp(col,half3(2.23,1.61,1.076),smoothstep(.99932,.99942,alignment));
                    return half4(col,1);
                }
                float3 sun=normalize(float3(-.42,.42,.81));
                float alignment=saturate(dot(v,sun));
                col+=half3(.22,.12,.035)*pow(alignment,12);
                col=lerp(col,half3(1,.91,.63),smoothstep(.9991,.9997,alignment));
                return half4(col,1);
            }
            ENDHLSL
        }
    }
}
