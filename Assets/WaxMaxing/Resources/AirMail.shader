Shader "WaxMaxing/Luftpost"
{
    Properties
    {
        _MainTex("Negativ", 2D) = "white" {}
        _Ink("Schriftzug",2D) = "white" {}
        _Border("Papier",Float)=1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _Ink;
            float _Border;

            float3 Pigment(float3 color)
            {
                #if defined(UNITY_COLORSPACE_GAMMA)
                return color;
                #else
                return GammaToLinearSpace(color);
                #endif
            }
            float4 frag(v2f_img i):SV_Target
            {
                float2 uv=i.uv;
                float2 p=uv*float2(1920,1080);
                float3 scene=tex2D(_MainTex,uv).rgb;
                if(_Border<.5) return float4(scene,1);
                float2 fold=min(uv,1-uv)*float2(1920,1080);
                float edge=min(fold.x,fold.y);
                // Printed double rule and small diagonal airmail strokes.
                float stroke=step(.51,frac((p.x+.66*p.y)/49));
                float slit=smoothstep(.22,.24,abs(frac((p.x+.66*p.y)/24.5)-.5));
                float3 paper=Pigment(float3(1,.928,.745));
                float3 stripe=lerp(Pigment(float3(.076,.30,.36)),Pigment(float3(.83,.287,.15)),stroke);
                float grain=frac(52.982*frac(dot(floor(p),float2(.06711056,.00583715))));
                float3 border=lerp(paper,stripe,(1-slit)*step(6,edge)*step(edge,15));
                if(edge>18 && edge<21) border=Pigment(float3(.72,.42,.12));
                border*=.956+grain*.068;
                float2 logo=(p-float2(45,919))/float2(352,117);
                float4 ink=tex2D(_Ink,saturate(logo));
                float inside=step(0,min(min(logo.x,logo.y),min(1-logo.x,1-logo.y)));
                scene=lerp(scene,ink.rgb,ink.a*inside);
                return float4(lerp(border,scene,smoothstep(23.4,24.6,edge)),1);
            }
            ENDHLSL
        }
    }
}
