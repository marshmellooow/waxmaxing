Shader "WaxMaxing/Reviermodell"
{
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Viewer;
            struct V
            {
                float4 p : SV_POSITION;
                float3 local : TEXCOORD0;
                half3 normal : TEXCOORD1;
                half4 paint : COLOR;
            };
            V Vert(float3 p:POSITION,float3 n:NORMAL,half4 paint:COLOR)
            {
                V o;
                o.p=TransformObjectToHClip(p);
                o.local=p; o.normal=n; o.paint=paint;
                return o;
            }
            float rule(float x,float pixels)
            {
                float aa=max(fwidth(x),.0001);
                // Suppress lines finer than a pixel. Flat areas must not turn
                // dark just because their height is exactly a contour value.
                return (1-smoothstep(0,aa*pixels,abs(frac(x+.5)-.5)))*
                    smoothstep(.0001,.004,aa)*(1-smoothstep(.22,.55,aa));
            }
            half4 Frag(V i):SV_Target
            {
                float3 p=i.local;
                float y=p.y;
                float3 n=normalize(i.normal);
                half3 c=i.paint.rgb;
                half3 lightDir=normalize(float3(-.66,.72,.44));
                if(i.paint.a<.1)
                {
                    // Warm shelves, honey-coloured valleys, sage and deep wax.
                    float h=clamp(y,-16,4);
                    float ridges=dot(n,lightDir);
                    c=lerp(half3(.94,.49,.21),half3(1,.795,.43),smoothstep(-2.8,.65,h));
                    c=lerp(c,half3(1,.923,.684),smoothstep(.35,3.8,h));
                    c=lerp(c,half3(.37,.70,.59),1-smoothstep(-8,-4.75,h));
                    c=lerp(c,half3(.42,.34,.54),1-smoothstep(-13,-9.6,h));
                    c*=clamp(.65+.48*ridges+.092*n.y,.46,1.14);
                    c+=half3(.085,.06,.037)*smoothstep(.79,.99,ridges);
                    c=lerp(c,half3(.47,.22,.141),.23*rule(y+.15,1.16));
                    float grid=max(rule(p.x*.1,.87),rule(p.z*.1,.87));
                    c*=1-grid*.101;
                    float rim=min(min(p.x,100-p.x),min(p.z,60-p.z));
                    c*=.81+.19*smoothstep(0,.64,rim);
                }
                else if(i.paint.a<.3)
                {
                    // Cut-away edge of the model, with the four wax seams visible.
                    float b=y+.38*sin(p.x*.31+p.z*.22)+.285*sin(p.z*.48-p.x*.16);
                    c=lerp(half3(.76,.313,.152),half3(.94,.551,.212),smoothstep(-2.25,-2.16,b));
                    c=lerp(c,half3(.185,.493,.463),1-smoothstep(-6.19,-6.12,b));
                    c=lerp(c,half3(.318,.212,.367),1-smoothstep(-10.9,-10.78,b));
                    c*=.79+.16*abs(n.z)+.065*sin(b*4.4);
                    c+=rule(y/4,1.6)*half3(.12,.084,.056);
                    c*=.78+.22*saturate((y+16)*.46);
                }
                else if(i.paint.a<.96)
                {
                    c*=.75+.27*n.y+.19*dot(n,lightDir);
                    if(i.paint.a<.55)
                    {
                        float joints=max(rule(p.x/4-.25,1),rule(p.z/2-.5,1));
                        c*=1-joints*.21;
                    }
                }
                // The operator's viewing direction follows the relief in both projections.
                // Only draw on upper faces so it cannot bleed onto the cut-away sides.
                if(dot(_Viewer.zw,_Viewer.zw)>.5 && (i.paint.a<.1 || (i.paint.a>.3 && i.paint.a<.55)) && n.y>.08)
                {
                    float2 at=p.xz-_Viewer.xy;
                    float front=dot(at,_Viewer.zw);
                    float across=abs(dot(at,float2(-_Viewer.w,_Viewer.z)));
                    float dist=length(at);
                    float edge=front*.54-across;
                    float aa=max(.02,fwidth(edge));
                    float cone=smoothstep(-aa,aa,edge)*(1-smoothstep(7.5,14,dist));
                    float outline=(1-smoothstep(.04,aa+.135,abs(edge)))*smoothstep(0,.35,front);
                    outline*=1-smoothstep(8.5,13,dist);
                    c=lerp(c,half3(.035,.425,.423),.59*cone+.26*outline);
                    c+=half3(.094,.28,.19)*(outline+.3*cone);
                }
                #if !defined(UNITY_COLORSPACE_GAMMA)
                c=SRGBToLinear(c);
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
