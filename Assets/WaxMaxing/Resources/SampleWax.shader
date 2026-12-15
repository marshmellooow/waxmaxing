Shader "WaxMaxing/Trial wax"
{
    Properties { _Edge("Contact",Vector)=(-2,-2,0,0) }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Edge;
            struct V { float4 p:SV_POSITION; float3 ray:TEXCOORD0; half3 n:TEXCOORD1; float3 o:TEXCOORD2; };
            V Vert(float3 p:POSITION,float3 n:NORMAL)
            {
                V o;
                float3 w=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(w);
                o.ray=GetCameraPositionWS()-w;
                o.n=TransformObjectToWorldNormal(n);
                o.o=p;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 pos=i.o.xz;
                float2 g=pos*float2(21/.85,12/.48);
                half3 n=normalize(i.n),eye=SafeNormalize(i.ray);
                float depth=saturate((.079-i.o.y)*20.833);
                half layer=smoothstep(.016,.145,depth);
                float curve=g.x+g.y+.6*sin(1.51*g.y);
                half3 top=half3(.949,.708,.322)+half3(.044,.075,.09)*sin(curve*2.08);
                half3 core=lerp(half3(.899,.425,.087),half3(.507,.171,.087),sqrt(depth));
                half3 wax=lerp(top,core,layer);
                half ridges=.5+.5*sin(.735*g.y+depth*54);
                half light=saturate(dot(n,normalize(half3(.52,.75,.49))));
                wax= wax*(.65+.46*light)+half3(.169,.117,.086)*ridges*layer;
                wax+=.33*pow(saturate(dot(n,normalize(eye+half3(-.25,.84,.35)))),24);
                float2 q=abs(pos-_Edge.xy-float2(0,.02))-float2(.155,.094);
                float r=length(max(q,0.))+min(0.,max(q.x,q.y))-.009;
                half ink=(1-smoothstep(.0007,.0025,abs(r)))*.83*(1-_Edge.z);
                wax=lerp(wax,half3(1,.957,.773),ink);
                return half4(wax,1);
            }
            ENDHLSL
        }
    }
}
