Shader "WaxMaxing/Tallichter"
{
    Properties
    {
        _Ground("Wachs", Color)=(.94,.37,.09,1)
        _Trim("Einlage",Color)=(1,.87,.39,1)
        _Pattern("Muster",Float)=1
        _Heat("Guss",Float)=0
        _Level("Flüssiger Rand",Float)=-40
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Ground,_Trim;
                float _Pattern,_Heat,_Level;
            CBUFFER_END
            struct V { float4 p:SV_POSITION; float3 w:TEXCOORD0; half3 n:TEXCOORD1; float3 local:TEXCOORD2; half fog:TEXCOORD3; };
            V Vert(float4 p:POSITION,float3 normal:NORMAL)
            {
                V o;
                o.local=p.xyz;
                o.w=TransformObjectToWorld(p.xyz);
                o.p=TransformWorldToHClip(o.w);
                o.n=TransformObjectToWorldNormal(normal);
                o.fog=ComputeFogFactor(o.p.z);
                return o;
            }
            float hex(float2 p)
            {
                p=abs(p);
                return max(p.x,dot(p,float2(.5,.8660254)));
            }
            half4 Frag(V i):SV_Target
            {
                float y=i.local.y;
                float a=atan2(i.local.x+1e-6,i.local.z);
                float t=a*.15915494;
                float freq=max(.009,fwidth(y)*.51);
                float inkDistance=0, edge=0;
                if(_Pattern>.5 && _Pattern<1.5)
                {
                    float spiral=frac(t*3-y*.286);
                    inkDistance=abs(spiral-.5)-.174;
                    edge=abs(inkDistance)-.012;
                }
                else if(_Pattern<2.5 && _Pattern>1.5)
                {
                    float2 pos=float2(t*9,y*.72);
                    float2 grid=float2(1,1.7320508);
                    float2 r=(frac(pos/grid)-.5)*grid;
                    float2 s=(frac(pos/grid+.5)-.5)*grid;
                    float cell=min(hex(r),hex(s));
                    inkDistance=cell-.365; edge=abs(cell-.439)-.039;
                }
                else if(_Pattern<3.5 && _Pattern>2.5)
                {
                    float scallop=y*.313+.125*cos(a*7)+.031*sin(a*14);
                    float p=abs(frac(scallop)-.5);
                    inkDistance=p-.184;
                    edge=abs(p-.27)-.021;
                }
                else if(_Pattern>3.5)
                {
                    float2 p=float2(frac(t*7)-.5,frac(y*.348+.089*cos(a*7))-.5);
                    float d=length(p);
                    float flower=d-(.242+.068*cos(6*atan2(p.x+1e-6,p.y)));
                    inkDistance=flower;
                    edge=min(abs(flower)-.014,d-.063);
                }
                float band=min(abs(y-.68),abs(y-10.63));
                half fillet=1-smoothstep(.058,.096+freq,band);
                half pattern=_Pattern>.5?1-smoothstep(-freq,freq,inkDistance):0;
                half gild=_Pattern>.5?1-smoothstep(-freq,freq,edge):0;
                half melt=smoothstep(10.95,11.38,y+.79*pow(saturate(cos(a*9+1.6*sin(a*3))),6));
                half3 wax=lerp(_Ground.rgb,_Trim.rgb,pattern*(1-melt)*.9);
                half3 honey=half3(1,.49,.082);
                wax=lerp(wax,honey,max(gild*(1-melt),fillet)*.86);
                half3 v=SafeNormalize(GetCameraPositionWS()-i.w), n=normalize(i.n);
                Light l=GetMainLight(TransformWorldToShadowCoord(i.w));
                half diffuse=dot(n,l.direction);
                half rim=pow(saturate(1-dot(n,v)),2.9);
                half shine=pow(saturate(dot(n,SafeNormalize(l.direction+v))),32);
                half stria=.5+.5*sin(y*40+.7*sin(a*5)+1.4*cos(y*3.1));
                half pore=.5+.5*sin(y*16+1.75*sin(a*9)+.25*cos(a*23));
                half3 body=wax*(.41+.082*stria+.047*pore+.66*saturate(diffuse*.68+.38)*l.shadowAttenuation);
                body+=half3(.94,.77,.48)*(.027+.23*rim+.38*shine);
                body+=honey*(.10*gild+.085*fillet+.08*saturate(-diffuse));
                body=lerp(body,lerp(half3(1.05,.51,.133),half3(1.48,1.06,.53),smoothstep(11,11.88,y)),melt*.84);
                body+=half3(1.46,.75,.18)*_Heat*(.38+.66*rim);
                half wet=1-smoothstep(.03,.38,abs(_Level-y));
                body=lerp(body,.49*body+.48*_Ground.rgb+half3(.57,.35,.13),wet);
                body+=half3(.56,.42,.18)*(1-smoothstep(.015,.092,abs(_Level-y)));
                return half4(MixFog(body,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
