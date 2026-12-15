Shader "WaxMaxing/Workshop Finish"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _SurfaceGrain ("Wood, hide, steel and twill", 2D) = "gray" {}
        _MetalWear ("Scuffs, chips, polish and pits", 2D) = "black" {}
        _Cull ("Cull",Float) = 2
        _CoatDye ("Workwear dye",Vector) = (.055,.22,.22,1)
        _SkinDye ("Complexion",Vector) = (.61,.31,.18,1)
        _HairDye ("Hair colour",Vector) = (.16,.07,.03,1)
        [HideInInspector] _HandLight ("Near grip fill",Float) = 0
        [HideInInspector] _StudioPortrait ("Fitting room light",Float) = 0
        [HideInInspector] _Tension ("Stored momentum",Range(0,1)) = 0
        [HideInInspector] _Rush ("Goldrausch",Float) = 0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
        Pass
        {
            Name "Enamel"
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _CoatDye, _SkinDye, _HairDye;
                float _Cull, _StudioPortrait, _Tension, _Rush, _HandLight;
            CBUFFER_END
            TEXTURE2D(_SurfaceGrain);
            SAMPLER(sampler_SurfaceGrain);
            TEXTURE2D(_MetalWear);
            SAMPLER(sampler_MetalWear);
            float4 _ShiftLight;
            float4 _PortraitLamp;
            struct Input { float4 p:POSITION; float3 n:NORMAL; half4 paint:COLOR; half2 finish:TEXCOORD0;
                float2 surfaceUV:TEXCOORD1; half2 surface:TEXCOORD2; };
            struct Vary { float4 clip:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1;
                half3 tint:TEXCOORD2; half2 finish:TEXCOORD3; half fog:TEXCOORD4; float4 surface:TEXCOORD5; half4 window:TEXCOORD6; };
            Vary Vert(Input i)
            {
                Vary o; o.world=TransformObjectToWorld(i.p.xyz); o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.n); o.tint=i.paint.rgb*_BaseColor.rgb;
                // Fixed finishes use alpha 1. The three dye masks are constant per face.
                if(i.paint.a<.3h) o.tint*=_CoatDye.rgb;
                else if(i.paint.a<.5h) o.tint*=_SkinDye.rgb;
                else if(i.paint.a<.7h) o.tint*=_HairDye.rgb;
                o.finish=i.finish; o.surface=float4(i.surfaceUV,i.surface);
                o.window.w=abs(i.paint.a-.4h)<.055h;
                // Glazed hall arches and amber lanterns on rolling stock use distinct
                // alloy and polish pairs in the authoring palette.
                o.window.xy=half2(all(abs(i.finish-half2(.22,.72))<.003h)?1:0,all(abs(i.finish-half2(.015,.82))<.003h)?1:0);
                o.window.z=abs(i.finish.y-.922h)<.002h ? clamp(round((i.finish.x-.071h)/.055h)+1,1,5):0;
                o.fog=ComputeFogFactor(o.clip.z); return o;
            }
            half4 Frag(Vary i):SV_Target
            {
                half3 n=normalize(i.normal), v=SafeNormalize(GetCameraPositionWS()-i.world);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half metal=saturate(i.finish.x), gloss=saturate(i.finish.y), ndv=saturate(dot(n,v));
                if(i.surface.w>.001h)
                {
                    half4 grain=SAMPLE_TEXTURE2D(_SurfaceGrain,sampler_SurfaceGrain,i.surface.xy);
                    bool worn=i.surface.z>3.5h;
                    half channelIndex=worn ? 2.0h : i.surface.z;
                    half4 channel=saturate(1.0h-abs(channelIndex-half4(0,1,2,3)));
                    half relief=(dot(grain,channel)-.51h)*i.surface.w;
                    i.tint*=1.0h+relief*2.35h;
                    gloss=saturate(gloss+relief*.65h);
                    if(worn)
                    {
                        half4 marks=SAMPLE_TEXTURE2D(_MetalWear,sampler_MetalWear,i.surface.xy);
                        bool enamel=i.surface.z>4.5h;
                        half3 substrate=enamel ? half3(.49h,.245h,.068h) : half3(.41h,.40h,.335h);
                        half exposed=saturate(marks.r*.70h+marks.g*(enamel?.93h:.42h));
                        i.tint=lerp(i.tint*(.73h+.43h*marks.b)*(1.0h-.26h*marks.a),substrate,exposed);
                        gloss=lerp(gloss*(.74h+.25h*marks.b),.76h,exposed);
                    }
                }
                half facing=smoothstep(-.40h,.90h,dot(n,sun.direction));
                half3 ambient=lerp(half3(.29h,.142h,.088h),half3(.27h,.414h,.575h),.5h+.5h*n.y);
                ambient*=1.02h-_ShiftLight.y*half3(.19h,.29h,.11h);
                half3 lit=i.tint*(ambient+sun.color*(.077h+.78h*sun.shadowAttenuation)*facing);
                half3 reflectDir=reflect(-v,n);
                half strip=smoothstep(.15h,.665h,reflectDir.y)*.25h+
                           pow(saturate(dot(reflectDir,normalize(half3(-.70h,.30h,.60h)))),8.0h)*.47h;
                half spec=pow(saturate(dot(n,SafeNormalize(v+sun.direction))),exp2(2.8h+gloss*5.5h));
                half rim=pow(1.0h-ndv,3.0h);
                half3 f0=lerp(half3(.045h,.049h,.048h),i.tint*.70h+.12h,metal);
                half3 reflectColor=lerp(half3(.91,.34,.098),half3(.389,.72,.968),saturate(reflectDir.y*2+.38));
                half horizon=1-smoothstep(.02h,.25h,abs(reflectDir.y+.062h));
                lit+=f0*(reflectColor*(strip+horizon*.245h)*gloss+spec*sun.color*sun.shadowAttenuation*(.84h+gloss));
                half sideRim=saturate(.34+.68*dot(n,sun.direction));
                lit+=lerp(half3(.49,.74,.98),half3(1,.683,.34),sideRim)*rim*(.029+.158*gloss+.07*sideRim);
                // Pool of light on the kiln, tools and workwear, independent of the
                // additional-light budget of the current render pipeline.
                float3 toFire=float3(4.8,1.13,-4.40)-i.world;
                half glow=exp2(-.61*dot(toFire,toFire))*_ShiftLight.z;
                half front=saturate(.2+.8*dot(n,SafeNormalize(toFire)));
                lit+=(i.tint+.146)*half3(1.8,.51,.077)*glow*(.25+.75*front);
                // The three wax samples share one tiny pool of light. Clip it
                // to the workbench to keep the overlying brass warm as well.
                float3 toWick=float3(1.852,1.222,-4.764)-i.world;
                float candleFalloff=saturate(1.0-dot(toWick,toWick)*10.4);
                lit+=(i.tint+.12)*half3(1.01,.362,.084)*candleFalloff*candleFalloff*
                    (.46+.54*saturate(n.y))*_ShiftLight.z;
                half ground=smoothstep(-.2,.36,i.world.y);
                lit*=lerp(.72h+.28h*ground,1.0h,saturate(i.world.z+1));
                if(i.window.x>.98h)
                {
                    float2 pane=floor(i.world.xy*float2(2.56,1.73));
                    half amber=frac(dot(pane,half2(.031,.731))+.513);
                    half pale=.77h+.23h*saturate(sin(i.world.x*2.15h+i.world.y*.6h));
                    half k=smoothstep(.15,.83,amber+_ShiftLight.y*.42);
                    half3 kilnLight=lerp(half3(.154,.229,.226),half3(1.34,.523,.104),pale*k);
                    lit=lerp(lit,kilnLight,.28h+.69h*_ShiftLight.y);
                    lit+=half3(.145,.195,.213)*smoothstep(.1,.45,reflectDir.y);
                }
                if(i.world.y < -6)
                {
                    // Softboxes on the observation gantry, cool reflected fill from the wax wall.
                    half backstage=1-smoothstep(1.48,4.2,length(i.world-float3(-1.51,-10.65,30.52)));
                    half key=saturate(dot(n,half3(-.413,.536,-.735))+.24);
                    half edge=saturate(dot(n,half3(.705,.417,.57)))*pow(1-ndv,2);
                    lit+=backstage*(i.tint*(half3(.21,.247,.245)+half3(.93,.682,.462)*key)+
                        half3(.3,.57,.72)*edge+f0*.367*pow(saturate(dot(n,SafeNormalize(v+half3(-.413,.536,-.735)))),22));
                }
                if(_HandLight>.5h)
                {
                    half wrap=saturate(dot(n,v)*.62h+.25h);
                    half shade=1-saturate(dot(lit,half3(.34h,.51h,.15h))*1.68h);
                    lit+=shade*wrap*(i.tint*half3(.255h,.216h,.193h)+.009h);
                }
                if(_PortraitLamp.w>.5h)
                {
                    half nearLens=1-smoothstep(5.3h,9.0h,length(GetCameraPositionWS()-i.world));
                    half soft=smoothstep(-.31h,.91h,dot(n,_PortraitLamp.xyz));
                    half bounce=1-saturate(dot(lit,half3(.33,.51,.16))*1.81h);
                    lit+=nearLens*bounce*(i.tint*(half3(.074h,.102h,.117h)+soft*half3(.66h,.504h,.339h))
                        +f0*pow(saturate(dot(n,SafeNormalize(v+_PortraitLamp.xyz))),19)*.286h);
                }
                if(_StudioPortrait>.5h)
                {
                    // Softbox above camera-left, broad cool fill on the other cheek and a
                    // back light that picks out dark hair and clothing against the bronze wall.
                    const half3 keyDir=half3(.62h,.63h,.47h), fillDir=half3(-.81h,.23h,.54h);
                    const half3 backDir=half3(-.57h,.48h,-.66h);
                    half key=smoothstep(-.12h,.9h,dot(n,keyDir));
                    half fill=smoothstep(-.24h,.92h,dot(n,fillDir));
                    half edge=smoothstep(-.08h,.82h,dot(n,backDir))*pow(1.0h-ndv,2.0h);
                    half3 ambientStudio=lerp(half3(.125h,.096h,.093h),half3(.235h,.243h,.276h),n.y*.5h+.5h);
                    lit=i.tint*(ambientStudio+half3(1.04h,.89h,.76h)*key+half3(.21h,.27h,.36h)*fill);
                    half softSpec=pow(saturate(dot(n,SafeNormalize(v+keyDir))),exp2(3.2h+3.8h*gloss));
                    lit+=f0*(strip*gloss+softSpec*(.42h+.76h*gloss))*half3(1.0h,.90h,.79h);
                    lit+=edge*half3(.59h,.79h,1.0h)*(.046h+.095h*gloss+i.tint*.16h);
                }
                // A soft transmitted amber edge on the wax cast, brightest at the ears
                // and chin. Do not warm the glass or the dyed cloth.
                half transmission=(.046h+.215h*rim)*(.62h+.38h*saturate(n.y+.38h));
                lit+=i.window.w*transmission*(i.tint+.12h)*half3(1,.486h,.225h);
                // Flame tips and the moving helmet lamp also emit light in the dressing room.
                lit+=half3(1.49,.602,.115)*i.window.y*(.54+.47*_ShiftLight.y)*_ShiftLight.z;
                if(_Rush>.5)
                {
                    half rim=pow(1-ndv,2.4);
                    half gleam=pow(saturate(strip*gloss),2);
                    lit=lerp(lit,max(lit,half3(.94,.435,.048)),gloss*.43);
                    lit+=half3(1.19,.535,.075)*(.39*rim+.44*gleam)*(.27+.73*gloss);
                }
                if(i.window.z>.5h)
                {
                    half powered=step(i.window.z,_Tension*5.0+.0001h);
                    half3 glow=lerp(half3(1.38,.55,.09),half3(.24,1.28,.826),step(.999h,_Tension));
                    lit=lerp(half3(.023,.043,.039),glow,powered);
                }
                #if defined(UNITY_COLORSPACE_GAMMA)
                    lit=LinearToSRGB(max(lit,0.0h));
                #endif
                if(_StudioPortrait<.5h)
                {
                    float distanceToEye=length(i.world-GetCameraPositionWS());
                    half aerial=.72*smoothstep(9,113,distanceToEye);
                    half3 air=lerp(half3(.982,.744,.59),half3(.753,.383,.498),_ShiftLight.y);
                    lit=lerp(lit,air,aerial);
                }
                return half4(MixFog(lit,i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
