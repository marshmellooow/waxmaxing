Shader "WaxMaxing/Carving Wax"
{
    Properties
    {
        _BaseColor("Tint",Color)=(1,1,1,1)
        _FlowOffset("Gusscharge",Vector)=(0,0,0,0) _Wind("Dünenrichtung",Vector)=(0,0,0,0)
        _BasinPrint("Gemalte Wachssenke",2D)="white" {}
        _ExteriorGround("Gestampfter Werkgrund",Float)=0
        _PackedDeck("Werkstattplatten",Float)=0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "Wax"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            // The yard uses the same seamless coordinates as the dunes. Keep
            // its rivets, planks and gallery panels out of the hot carving pass.
            #pragma multi_compile_local_fragment _ _CARVED_DUNES
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _FlowOffset;
                float4 _Wind;
                float _ExteriorGround;
                float _PackedDeck;
                float _ContactCount;
                float4 _ContactCenters[8];
                float4 _ContactTimes[8];
            CBUFFER_END
            TEXTURE2D(_BasinPrint);
            SAMPLER(sampler_BasinPrint);
            TEXTURE3D(_FoundryGrain);
            SAMPLER(sampler_FoundryGrain);
            float4 _ShiftLight;
            float _OpenShaft;
            float4 _LandingOrigin;
            struct Input { float4 p : POSITION; float3 n : NORMAL; half4 color : COLOR; float3 strata : TEXCOORD1; };
            struct Vary { float4 clip : SV_POSITION; float3 pos : TEXCOORD0; half3 n : TEXCOORD1; half heat : TEXCOORD2; half fog : TEXCOORD3; float3 strata : TEXCOORD4; half cut:TEXCOORD5; half3 polish:TEXCOORD6; };
            Vary Vert(Input i)
            {
                Vary o;
                o.pos = TransformObjectToWorld(i.p.xyz);
                o.clip = TransformWorldToHClip(o.pos);
                o.n = TransformObjectToWorldNormal(i.n);
                o.heat = i.color.r*(1-_ExteriorGround);
                o.cut=i.color.g*(1-_ExteriorGround);
                o.polish=0;
                // The latest strokes are evaluated per vertex. A cold tool raises
                // a pale satin edge, a hot pass leaves a slowly cooling glaze.
                [loop]
                for(int s=0;s<(int)_ContactCount;s++)
                {
                    float4 center=_ContactCenters[s],stroke=_ContactTimes[s];
                    float3 offset=o.pos-center.xyz;
                    half age=saturate((_Time.y-stroke.x)*stroke.y);
                    half mask=saturate(1-dot(offset,offset)*center.w);
                    if(stroke.w>1.5 && mask>0)
                    {
                        half x=offset.x*rsqrt(dot(offset.xz,offset.xz)+.001);
                        half star=abs(x*(4*x*x-3));
                        mask=saturate(1-(1-mask)*(2.06-1.11*star));
                    }
                    half fill=mask*(1-age)*(1-age);
                    half ridge=saturate(1-abs(mask-(.74-.6*age))*3.6)*(1-age);
                    o.polish=max(o.polish,half3(fill*(1-stroke.z),fill*stroke.z,ridge*(.48+.52*stroke.w)));
                }
                o.strata = lerp(float3(-2.5,-5,-8),i.strata,_FlowOffset.w);
                o.fog = ComputeFogFactor(o.clip.z);
                return o;
            }
            float Hash31(float3 p)
            {
                p=frac(p*float3(.1031,.1030,.0973));
                p+=dot(p,p.yzx+33.33);
                return frac((p.x+p.y)*p.z);
            }
            float WaxNoise(float3 p)
            {
                float3 cell=floor(p),t=frac(p);
                t=t*t*(3-2*t);
                // One filtered lookup instead of hashing eight corners at each octave.
                return SAMPLE_TEXTURE3D_LOD(_FoundryGrain,sampler_FoundryGrain,
                    (cell+t+.5)*(1.0/128.0),0).r;
            }
            // The steel deck is stamped from two-metre plates. Grooves fade to the correct
            // average width in the distance. Keep the paint and rivets tied to world metres.
            float Joint(float d,float w,float aa)
            {
                return 1-smoothstep(w-aa,w+aa,d);
            }
            half3 Courtyard(float3 p,half3 n,half3 eye,Light sun)
            {
                float2 loc=p.xz-float2(1,-1);
                float2 square=frac(loc*.5)*2-1;
                float2 d=1-abs(square);
                float pitch=Hash31(float3(floor(loc*.5),0));
                float a=WaxNoise(p*float3(5,1,1.8));
                float fine=WaxNoise(p*float3(39,1,23));
                float aa=min(.09,max(.002,max(fwidth(p.x),fwidth(p.z))));
                float edge=min(d.x,d.y);
                half3 col=lerp(half3(.24,.325,.351),half3(.39,.474,.497),.25+.54*pitch+.17*(a-.5));
                half3 oxide=half3(.58,.373,.225);
                float chip=smoothstep(.57,.84,a*.56+fine*.44)*saturate(1-edge*2.7);
                col=lerp(col,oxide,.62*chip);
                float tread=abs(frac(dot(loc,float2(8,13)))-.5);
                float toes=Joint(tread,.133,.05)*saturate(1-aa*40)*saturate(1-abs(p.z+1.30)*5);
                col+=.048*toes+(fine-.5)*.084*saturate(1-aa*22);
                col+=.113*Joint(edge,.042,aa);
                col*=1-.76*Joint(edge,.019,aa);
                float2 b=d-.11;
                float bolt=length(b);
                col=lerp(col,half3(.049,.082,.108),Joint(bolt,.046,aa)*saturate(1-aa*9));
                col=lerp(col,half3(.51,.505,.415)+.159*saturate(dot(b,float2(16,-26))),
                    Joint(bolt,.032,aa)*saturate(1-aa*9));
                float safety=smoothstep(.45,.5,frac((p.x+p.z)*1.3))*Joint(abs(p.z+.385),.092,aa);
                col=lerp(col,half3(1,.677,.236),safety*saturate(.91-.44*chip-.27*aa));
                half3 waxBounce=half3(.94,.56,.27)*exp2(-abs(p.z)*3.8)*.21;
                half shade=sun.shadowAttenuation*saturate(.16+.97*dot(sun.direction,n));
                half3 shadeCol=lerp(half3(.51,.627,.73),half3(1.11,1.044,.933),shade);
                half sheen=pow(saturate(dot(n,SafeNormalize(sun.direction+eye))),36);
                col=col*shadeCol+half3(.32,.23,.17)*sheen*shade+waxBounce;
                // The hanging roof and machine plinths occlude diffuse skylight too.
                float roof=smoothstep(3.55,7,-p.z)*(1-smoothstep(9.8,11,abs(p.x-6)));
                float2 oven=p.xz-float2(4.8,-5.30);
                float2 loft=p.xz-float2(1.5,-5.10);
                float ao=exp2(-dot(oven,oven)*.64)+exp2(-dot(loft,loft)*.76);
                col*=1-.27*roof-.38*ao;
                oven.y-=1;
                col+=half3(.53,.247,.067)*exp2(-dot(oven,oven)*.65)*_ShiftLight.z;
                return col;
            }

            half3 GalleryWall(float3 p,half3 n,Light sun)
            {
                float depth=saturate(-p.y/15);
                float2 uv=float2(abs(n.x)>.5?p.z:p.x,-p.y);
                float2 panel=frac(uv*.5)*2-1;
                float2 d=1-abs(panel);
                float aa=clamp(max(fwidth(uv.x),fwidth(uv.y)),.001,.094);
                float noise=WaxNoise(p*float3(5,2,5));
                half3 iron=lerp(half3(.15,.23,.27),half3(.303,.452,.458),
                    Hash31(float3(floor(uv*.5),0))*.52+.39*noise);
                float rib=abs(frac(uv.x*3)-.5);
                iron*=.934+.078*Joint(rib,.216,.038)*saturate(1-aa*8);
                iron+=.122*Joint(min(d.x,d.y),.04,aa);
                iron*=1-.69*Joint(min(d.x,d.y),.023,aa);
                float structural=abs(frac(uv.x*.25)*4-2);
                float rivet=length(float2(structural,abs(frac(uv.y*1.5)-.5)*.65));
                iron=lerp(iron,half3(.13,.236,.241),Joint(structural,.089,aa));
                iron=lerp(iron,half3(.727,.47,.219),Joint(rivet,.037,aa)*saturate(1-aa*12));
                float level=abs(frac((uv.y-.236)/4+.5)*4-2);
                half3 band=lerp(half3(.192,.263,.269),half3(.925,.643,.237),smoothstep(.41,.44,frac((uv.x+uv.y)*2.1)));
                iron=lerp(iron,band,Joint(level,.093,aa)*.916);
                float glow=Joint(abs(structural-1),.406,aa)*Joint(abs(level-.259),.032,aa);
                half3 lamp=lerp(half3(1,.768,.397),half3(.55,1,.883),depth);
                half diffuse=saturate(dot(n,sun.direction))*.55*sun.shadowAttenuation;
                return iron*(half3(.629,.722,.779)+diffuse)+lamp*(glow*.923+exp2(-level*4)*.078);
            }
            half4 Basin(Vary i,half3 n)
            {
                float3 p=i.pos;
                half3 v=SafeNormalize(GetCameraPositionWS()-p);
                Light sun=GetMainLight(TransformWorldToShadowCoord(p));
                float2 along=float2(dot(p.xz,_Wind.xy),dot(p.xz,float2(-_Wind.y,_Wind.x)));
                float3 position=float3(along.x,p.y,along.y);
                float3 seed=_FlowOffset.xyz;
                float drift=WaxNoise(position*float3(.118,.13,.084)+seed);
                float cast=WaxNoise(position*float3(.37,.84,.224)+2.76*drift+seed.zxy);
                float tide=WaxNoise(position*float3(.82,2.7,.69)+float3(1,1.8,.56)*cast+1.33*drift);
                // Top surfaces share one lighting path. The vertical iron walls
                // have their own UVs and are independent of the deck's lip.
                half3 color=0;
                #if !defined(_CARVED_DUNES)
                if(_PackedDeck>.5 && n.y<.55) color=GalleryWall(p,n,sun);
                else if(_PackedDeck>.5)
                {
                    color=Courtyard(p,n,v,sun);
                    if(_PackedDeck>1.5)
                    {
                        float2 border=min(abs(p.xz),abs(p.xz-float2(100,60)));
                        float lip=Joint(abs(min(border.x,border.y)-.23),.048,.019);
                        color=lerp(color*lerp(1,.74,saturate(-p.y/15)),half3(.94,.578,.146),lip*.88);
                    }
                }
                else if(_ExteriorGround>.5)
                {
                    // Rust-red badlands make the edge of the harvestable area legible.
                    half light=saturate(dot(n,sun.direction)*.89+.31)*(.41+.59*sun.shadowAttenuation);
                    float sand=sin(along.x*5.2+cast*8+tide*2);
                    half3 red=lerp(half3(.52,.246,.235),half3(.92,.56,.328),light);
                    half3 peach=lerp(half3(.68,.365,.276),half3(1,.753,.483),light);
                    color=lerp(red,peach,smoothstep(.16,.87,drift*.68+cast*.32));
                    color*=.93+.119*tide+.034*sand*saturate(1-fwidth(along.x)*4);
                    // Soft sage and oat patches around the villages. Keep the hot edge of the yard bare.
                    float cover=WaxNoise(p*.057+float3(2,.2,9))*.54+drift*.25+cast*.148+tide*.062;
                    half3 thyme=lerp(half3(.183,.335,.318),half3(.71,.692,.347),light*.74+cast*.16);
                    color=lerp(color,thyme,smoothstep(.391,.573,cover)*smoothstep(.2,2.1,p.y+drift)*.835);
                }
                #else
                {
                    // Parallel bands and tiny inclusions are part of the cast, so a moving
                    // brush exposes a continuous cross section without stretching a texture.
                    float3 edge=i.strata-p.y+(drift-.5)*.041;
                    half3 layers=smoothstep(-.072,.072,edge);
                    float wall=saturate(1-n.y*n.y);
                    float open=saturate(max(i.cut,wall*.86));
                    float sheenTide=tide*.47+cast*.37+drift*.16;
                    float ribbon=along.x*.55+along.y*.112+drift*4.29+cast*1.35+tide*.37;
                    float rim=sin(6.283*ribbon);
                    float milk=smoothstep(.13,.96,rim)*smoothstep(.26,.64,sheenTide);
                    float vein=Joint(abs(frac(ribbon+.072)-.5),.035,min(.14,.013+fwidth(ribbon)))*saturate(1-fwidth(ribbon)*3);
                    float bounds=p.y-i.strata.x;
                    float bed=bounds*1.65+drift*.81+cast*.33+tide*.16;
                    float band=Joint(abs(frac(bed)-.5),.068,min(.12,.03+fwidth(bed)));
                    float striation=sin(bed*37.7)*saturate(1-fwidth(bed)*11);
                    float ridges=sin(along.x*25+drift*28+cast*9+tide*3.1);
                    float nearMask=saturate(1-fwidth(along.x)*7.5);
                    float furrow=pow(saturate(.5+.5*ridges),5)*nearMask*(1-open);
                    float fine=WaxNoise(position*float3(22.5,35,19.5)+cast*2);
                    float grit=smoothstep(.803,.965,fine)*saturate(1-fwidth(p.y)*27)*nearMask;
                    float fleck=smoothstep(.64,.82,tide)*smoothstep(.36,.79,fine);
                    float3 dx=ddx(p),dy=ddy(p);
                    float3 relief=ddy(tide)*cross(n,dx)+ddx(tide)*cross(dy,n);
                    float det=dot(dx,cross(dy,n));
                    half3 pearl=normalize(n+clamp(relief*sign(det)/max(abs(det),.0000005),-2,2)*.048);
                    half ndl=dot(pearl,sun.direction);
                    half ndv=saturate(dot(pearl,v));
                    half facing=smoothstep(-.56,.90,ndl);
                    half lum=facing*(.25+.75*sun.shadowAttenuation);
                    half3 low=lerp(half3(.661,.337,.215),half3(.722,.283,.091),open);
                    half3 high=lerp(half3(1,.84,.552),half3(1,.645,.215),open);
                    half3 shade=lerp(half3(.455,.196,.165),half3(.719,.354,.229),saturate(n.y*.52+.48));
                    half density=saturate(.26+sheenTide*.91+(milk-.5)*.16+furrow*.07);
                    half3 slab=lerp(low,high,density);
                    slab=lerp(slab,lerp(half3(.756,.203,.07),half3(1,.513,.148),density),layers.x);
                    shade=lerp(shade,half3(.484,.124,.103),layers.x);
                    slab=lerp(slab,lerp(half3(.029,.36,.33),half3(.37,.774,.629),density),layers.y);
                    shade=lerp(shade,half3(.069,.215,.247),layers.y);
                    slab=lerp(slab,lerp(half3(.216,.135,.351),half3(.653,.396,.61),density),layers.z);
                    shade=lerp(shade,half3(.179,.092,.225),layers.z);
                    half3 heart=lerp(half3(1,.633,.209),half3(.358,.982,.844),layers.y);
                    heart=lerp(heart,half3(.928,.471,.891),layers.z);
                    color=lerp(shade,slab,lum);
                    color+=slab*(.038*milk+.044*vein+.024*furrow+.038*fleck)*(1-open);
                    color+=heart*open*(.042+.106*band+.026*striation+.062*cast);
                    color+=half3(.13,.092,.057)*grit+(.029*fine-.014)*nearMask;
                    // Soft cream on the crests, a hot line on the exposed bedding plane.
                    color=lerp(color,half3(1,.905,.658),.46*smoothstep(.67,.97,lum)*(.34+.66*cast)*(1-layers.x)*(1-open));
                    float nearest=min(abs(edge.x),min(abs(edge.y),abs(edge.z)));
                    color+=heart*(.26*(1-smoothstep(.013,.083,nearest)));
                    half trans=pow(saturate(dot(v,-sun.direction)),4);
                    half fresnel=pow(1-ndv,3);
                    half reflectance=saturate(dot(pearl,SafeNormalize(sun.direction+v)));
                    half spec=pow(reflectance,lerp(44+52*cast,168,i.heat));
                    half satin=pow(reflectance,10.5);
                    color+=half3(.98,.811,.519)*sun.shadowAttenuation*(spec*.185+satin*.077);
                    color+=half3(.61,.811,.925)*fresnel*(.14+.11*smoothstep(.18,.65,n.y));
                    color+=heart*trans*(.07+.21*fresnel);
                    color=lerp(color,half3(1.33,.532,.084)+.173*milk,i.heat*.78);
                    half fresh=i.polish.x;
                    half glaze=i.polish.y;
                    color=lerp(color,lerp(heart,half3(1,.984,.917),.66),fresh*(.29+.34*open));
                    color+=half3(.24,.194,.132)*fresh*saturate(striation*.5+.65);
                    color=lerp(color,half3(1.51,.64,.105)+half3(.25,.33,.15)*tide,glaze*.81);
                    color+=half3(.26,.205,.135)*(i.polish.z+.56*glaze*(.8+grit));
                }
                #endif
                color*=lerp(half3(1,1,1),half3(.70,.666,.866),_ShiftLight.y);
                float dist=length(p-GetCameraPositionWS());
                half3 air=lerp(half3(.982,.744,.59),half3(.753,.383,.498),_ShiftLight.y);
                color=lerp(color,air,(.555+.24*_ExteriorGround)*smoothstep(18,122,dist));
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    color=SRGBToLinear(color);
                #endif
                return half4(MixFog(max(0,color)*_BaseColor.rgb,i.fog),1);
            }
            half4 Frag(Vary i) : SV_Target
            {
                // Retracted launch doors temporarily clear residual overhangs.
                // The simulation still contains the original, payable mass.
                if(_OpenShaft>.5 && _PackedDeck<.5 && _ExteriorGround<.5 && i.pos.y> -11.97)
                {
                    float2 bay=i.pos.xz-_LandingOrigin.xz;
                    float2 shaft=abs(bay-float2(10,3))-float2(4.133,3.193);
                    float2 service=abs(bay-float2(7,9))-float2(7.01,3.01);
                    clip(min(max(shaft.x,shaft.y),max(service.x,service.y)));
                }
                half3 n = normalize(i.n);
                #if defined(_CARVED_DUNES)
                return Basin(i,n);
                #else
                if(_FlowOffset.w>.5) return Basin(i,n);
                float3 p = i.pos;
                // A folded cast with sparse cloudy inclusions. The cut faces show the depth bands.
                float3 batch=p+_FlowOffset.xyz;
                float drift=WaxNoise(batch*.62);
                float cloud=WaxNoise(batch*float3(2.1,3.7,1.52)+float3(2.8*drift,1.2*drift,drift));
                float folds=WaxNoise(p*float3(6,8.2,3.4)+cloud*2.9);
                float fine=WaxNoise(p*43.7);
                float depth=-p.y+.055*(drift-.5)+.025*(cloud-.5);
                half3 body=half3(.765,.574,.298);
                float3 bands=smoothstep(-.07,.07,i.strata+depth);
                body=lerp(body,half3(.665,.21,.109),bands.x);
                body=lerp(body,half3(.15,.45,.359),bands.y);
                body=lerp(body,half3(.28,.219,.383),bands.z);
                float veins=1-smoothstep(.018,.11+fwidth(cloud),abs(cloud-.54));
                float detail=saturate(1-fwidth(fine)*1.9);
                float bloom=smoothstep(.32,.82,cloud)*.16+veins*folds*.065+smoothstep(.58,.88,fine)*.027*detail;
                half3 wax=lerp(body,half3(.97,.84,.61),bloom);
                float stratum=abs(frac(depth*3.8+drift*1.55+cloud*.32)-.5);
                wax*=.95+.07*folds+.024*fine*detail-.070*(1-abs(n.y))*(1-smoothstep(.012,.070+fwidth(depth),stratum));
                wax=lerp(wax,half3(.91,.415,.091),i.heat*.62);
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half3 v = SafeNormalize(GetCameraPositionWS() - p);
                float3 dx=ddx(p),dy=ddy(p);
                float3 tangentGradient=ddy(cloud)*cross(n,dx)+ddx(cloud)*cross(dy,n);
                float det=dot(dx,cross(dy,n));
                half3 smoothNormal=normalize(n+clamp(tangentGradient*sign(det)/max(abs(det),.000001),-2,2)*.027);
                half wrap = saturate((dot(smoothNormal,sun.direction)+0.44)/1.44);
                half spec = pow(saturate(dot(smoothNormal,SafeNormalize(sun.direction+v))),lerp(28.0+folds*30,100.0,i.heat));
                half fresnel = pow(1.0-saturate(dot(n,v)),3.0);
                half3 direct = sun.color * (0.30h + 0.70h * sun.shadowAttenuation);
                half3 indirect = 0.19h + saturate(SampleSH(n))*0.30h;
                half3 rgb = wax * _BaseColor.rgb * (indirect + direct*wrap*0.64h);
                half backscatter=pow(saturate(dot(v,-sun.direction)*.66+.34),3)*(.28+.72*fresnel);
                rgb+=direct*spec*(.105h+.24h*i.heat)+half3(.22,.089,.025)*(fresnel*.42+backscatter*.65)+wax*fresnel*.08;
                return half4(MixFog(rgb,i.fog),1);
                #endif
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
