Shader "WaxMaxing/Flowing bronze"
{
    Properties
    {
        _Cells("Volume and cavity",2D)="white" {}
        _Heat("Heat",Float)=1
        _Drop("Feed position",Vector)=(0,0,0,0)
        _Motion("Time",Float)=0
    }
    SubShader
    {
        // Draw the luminous metal after ambient occlusion, with normal depth
        // testing. The ladle should never cast a dark screen-space halo on it.
        Tags { "Queue"="Transparent-90" "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Cells); SAMPLER(sampler_Cells);
            CBUFFER_START(UnityPerMaterial)
                float4 _Drop;
                float _Heat,_Motion;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; float3 local:TEXCOORD0; half3 n:TEXCOORD1; half3 view:TEXCOORD2; };
            float2 Contribution(int2 cell,float group)
            {
                float3 data=LOAD_TEXTURE2D(_Cells,clamp(cell,int2(0,0),int2(6,3))).rgb;
                return (group==0 || abs(data.b-group)<.001)?data.rg:float2(0,0);
            }
            V Vert(float3 p:POSITION,float3 n:NORMAL)
            {
                V o;
                float2 uv=p.xz/float2(.85,.48)+.5;
                // Bilinear interpolation within a pocket only. At a diagonal
                // contact a dry mould cannot borrow the adjacent metal level.
                float2 cell=uv*float2(7,4)-.5;
                int2 home=clamp(int2(floor(cell+.5)),int2(0,0),int2(6,3));
                float group=LOAD_TEXTURE2D(_Cells,home).b;
                int2 a=int2(floor(cell));
                float2 f=frac(cell);
                float2 volume=lerp(lerp(Contribution(a,group),Contribution(a+int2(1,0),group),f.x),
                    lerp(Contribution(a+int2(0,1),group),Contribution(a+int2(1,1),group),f.x),f.y);
                float fill=saturate(volume.x/max(.001,volume.y));
                float pulse=sin(length(p.xz-_Drop.xy)*138-_Motion*24);
                p.y*=fill*(1+.022*pulse*_Drop.z*_Heat);
                o.local=p;
                float3 w=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(w);
                o.view=SafeNormalize(GetCameraPositionWS()-w);
                o.n=TransformObjectToWorldNormal(n);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 xy=i.local.xz;
                float d=distance(xy,_Drop.xy);
                float ripple=sin(d*142-_Motion*22)*exp(-d*10)*_Drop.z;
                float grain=sin(xy.x*78+4*sin(36*xy.y)+_Motion*2);
                float rim=1-saturate(i.n.y);
                half3 iron=lerp(half3(.46,.625,.70),half3(.185,.282,.32),rim);
                iron+=.11*sin(23*(xy.x-.55*xy.y)+i.view.y*7)+.035*sin(311*xy.x+xy.y*48);
                iron+=half3(.35,.293,.177)*(smoothstep(.15,.55,rim)*(1-smoothstep(.55,.93,rim)));
                half streak=pow(saturate(.51+.49*sin((xy.x+xy.y*.6)*21+i.view.z*16)),7.);
                iron+=streak*half3(.27,.247,.165);
                half temp=saturate(.38+grain*.061+ripple*.4+_Drop.z*exp(-d*19)-.18*rim);
                half3 molten=lerp(half3(1,.217,.015),half3(1.34,.922,.36),temp);
                molten+=.55*exp(-d*41)*_Drop.z+half3(.33,.209,.081)*pow(saturate(.57+.43*grain),6.);
                float cold=smoothstep(.025,.82,1-_Heat+.11*xy.x+.121*xy.y+.045*grain);
                return half4(lerp(molten,iron,cold),1);
            }
            ENDHLSL
        }
    }
}
