Shader "WaxMaxing/Enamel Lettering"
{
    Properties { _MainTex ("Print",2D)="white" {} _ColorPrint ("Full colour",Float)=0 _EmblemArea ("Area",Vector)=(0,0,1,1) }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off ZWrite Off ZTest LEqual
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            half _ColorPrint;
            float4 _EmblemArea;
            struct Label { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            Label Vert(float4 pos:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                Label o; o.pos=TransformObjectToHClip(pos.xyz); o.uv=uv*_EmblemArea.zw+_EmblemArea.xy; o.color=color; return o;
            }
            half4 Frag(Label i):SV_Target
            {
                half4 ink=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv);
                return lerp(half4(i.color.rgb,i.color.a*ink.a),ink,_ColorPrint);
            }
            ENDHLSL
        }
    }
}
