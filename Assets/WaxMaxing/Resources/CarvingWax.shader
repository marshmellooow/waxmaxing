Shader "WaxMaxing/Carving slab"
{
    Properties
    {
        _Guide("Guide",Vector)=(-20,0,0,0)
        _Tray("Recess",Float)=0
        _Grid("Spacing", Float)=0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Guide;
            float _Tray,_Grid;
            struct V { float4 p:SV_POSITION; float2 uv:TEXCOORD0; half3 view:TEXCOORD1; };
            V Vert(float3 p:POSITION)
            {
                V o;
                o.uv=p.xz*lerp(1./float2(.85,.48),float2(1.,1.),_Tray)+.5;
                float3 w=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(w);
                o.view=SafeNormalize(GetCameraPositionWS()-w);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float2 g=i.uv*float2(7,4);
                float2 edge=abs(frac(g)-.5);
                float aa=max(.005,.63*fwidth(g.x));
                float seam=smoothstep(.494-aa,.494+aa,max(edge.x,edge.y));
                float inset=1-smoothstep(.02,.05,length(edge));
                float peg=1-smoothstep(.043-aa,.043+aa,length(.5-edge));
                half stria=.5+.5*sin(g.x*9+g.y*15+.3*sin(24*g.x));
                half gloss=pow(saturate(.5+.5*sin(4*g.x+g.y-5*i.view.z)),6.);
                half3 beeswax=half3(.955,.626,.203)+half3(.042,.086,.055)*stria+half3(.065,.092,.121)*gloss;
                half3 shadow=half3(.277,.102,.057)+.035*stria+.045*gloss;
                half3 c=lerp(beeswax,shadow,_Tray);
                c=lerp(c,half3(.68,.341,.118),_Grid*(seam*.57+inset*.53)*(1-_Tray));
                c=lerp(c,half3(1,.953,.69),peg*_Grid*.85);
                float left=abs(g.x-(_Guide.x+.5));
                if(_Guide.z>.5) left=min(left,abs(g.x-(6.5-_Guide.x)));
                float2 q=float2(left,abs(g.y-(_Guide.y+.5)))-.359;
                float r=length(max(q,0.))+min(0.,max(q.x,q.y))-.105;
                half3 light=_Guide.w>.5?half3(.425,1,.876):half3(1.,.945,.61);
                c=lerp(c,light,(1-smoothstep(-aa,aa,r))*.29);
                c=lerp(c,light,1-smoothstep(.014-aa,.026+aa,abs(r)));
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
