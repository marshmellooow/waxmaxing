Shader "WaxMaxing/Blown glass mould"
{
    Properties { _Level("Füllhöhe",Float)=-.4 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _Level;
            struct V { float4 p:SV_POSITION; float3 ray:TEXCOORD0; half3 n:TEXCOORD1; float3 pos:TEXCOORD2; };
            V Vert(float3 p:POSITION,float3 n:NORMAL)
            {
                V o;
                float3 w=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(w);
                o.ray=GetCameraPositionWS()-w;
                o.n=TransformObjectToWorldNormal(n);
                o.pos=p;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float y=i.pos.y;
                clip(y-_Level-.016);
                half3 eye=SafeNormalize(i.ray);
                half3 n=normalize(i.n);
                float edge=pow(1-saturate(dot(n,eye)),2.65);
                float key=dot(n,normalize(half3(.43,.11,.88)));
                float strip=smoothstep(.954,.973,key)*(1-smoothstep(.984,.994,key));
                float bounce=pow(saturate(dot(n,normalize(half3(-.72,.36,.78)))),24);
                float a=atan2(i.pos.x+.00001,i.pos.z);
                float border=max(smoothstep(11.62,11.86,y),1-smoothstep(-.16,.02,y));
                float seam=1-smoothstep(.011,.042,abs(sin(a+.37)));
                float fiducial=1-smoothstep(.015,.057,abs(frac(y/1.014+.5)-.5));
                fiducial*=1-smoothstep(.07,.18,abs(sin(a+.37)));
                float gold=max(border,max(seam*.52,fiducial));
                half3 hue=lerp(half3(.32,.68,.77),half3(.76,.994,.989),min(1.,edge+.52*strip));
                hue+=half3(.18,.21,.23)*bounce;
                hue=lerp(hue,half3(1,.79,.388),gold);
                float opacity=saturate(.127+.72*edge+.332*strip+.34*bounce+.56*gold);
                return half4(hue,opacity);
            }
            ENDHLSL
        }
    }
}
