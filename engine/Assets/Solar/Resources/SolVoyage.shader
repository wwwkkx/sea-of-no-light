Shader "Hidden/SOL/Voyage"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off ZTest Always ZWrite Off
        HLSLINCLUDE
        #pragma target 5.0
        #include "../Deep/Radiance.hlsl"
        Texture2D<float4> _SolGiant, _SolScene;
        Texture2D<float> _SolGroundDepth;
        Texture2D<float4> _ExposureTexture;
        float4 _WayMoons[5];
        SamplerState sol_trilinear_repeat_sampler;
        float2 DeckUV(float3 p)
        {
            return float2(.5+atan2(p.x,p.z+1.e-17)/SolTau,
                clamp(.5-asin(clamp(p.y,-1,1))/SolPi,.001,.999));
        }
        float3 GasSkin(float3 n,float3 ray,float cosine,float pixel)
        {
            bool j=FarBody==4;
            float3 p=FarAxis(n,FlyPrime,FlyEast,FlyPole);
            float lat=asin(clamp(p.y,-1,1));
            float2 uv=DeckUV(p);
            float mip=max(0.,log2(max(.25,pixel*(j?574.:115.)/max(.07,cosine)))-.13);
            float4 raw=_SolGiant.SampleLevel(sol_trilinear_repeat_sampler,uv,mip);
            float4 region=_SolGiant.SampleLevel(sol_trilinear_repeat_sampler,uv,mip+2.29);
            float4 broad=_SolGiant.SampleLevel(sol_trilinear_repeat_sampler,uv,mip+4.44);
            float3 tint=raw.rgb+clamp((raw.rgb-region.rgb)*.57+(raw.rgb-broad.rgb)*.28,
                                                -raw.rgb*.27,raw.rgb*.36);
            // Trace a second slanted sample through a bounded upper deck.
            // Alpha is the OPAL high cloud proxy. Layer spacing and opacity
            // are a lighting fit, not observed cloud altitudes.
            float3 toEye=FarAxis(-ray,FlyPrime,FlyEast,FlyPole);
            float3 sun=FarAxis(SolSun,FlyPrime,FlyEast,FlyPole);
            float mu=dot(sun,p);
            float strata=(j?38.:32.)/FlyRadius;
            float3 top=normalize(p+strata*toEye/max(.119,cosine));
            float3 keyPos=normalize(p+strata*sun/max(.115,mu));
            float4 upper=_SolGiant.SampleLevel(sol_trilinear_repeat_sampler,DeckUV(top),mip+.48);
            float4 keyLayer=_SolGiant.SampleLevel(sol_trilinear_repeat_sampler,DeckUV(keyPos),mip+.55);
            float clouds=upper.a-broad.a;
            float wind=sin(lat*38.+region.b*4.);
            if(_SolWay[2].w<.5) tint=j?float3(.39,.268,.172)*(.91+.19*wind):float3(.19,.49,.564);
            float2 shear=SolTurn(p.xz,.053*wind+clouds*.087+_SolWay[10].x*1.47e-6*wind);
            float3 q=float3(shear.x,lat*3.27,shear.y);
            float high=SolNoise(q*15.);
            float flank=SolNoise(q*float3(36,81,36)+1.73*high+6.4*region.rgb);
            float3 currents=q*float3(151,173,151)+1.87*high+3.44*flank+region.rgb*9.;
            float billow=SolNoise(currents);
            float breaks=SolNoise(q*float3(417,594,417)+3.03*billow+3.76*flank);
            float fine=SolFall(.00039,.0027,pixel);
            float contrast=.079*(flank-.5)+.184*(billow-.5)+.146*(breaks-.5)*fine;
            float highCloud=saturate((upper.a-.369)*3.6+.51*contrast+.241);
            float gap=max(0,keyLayer.a-raw.a);
            float contrastEdge=(gap+max(0.,dot(keyLayer.rgb-raw.rgb,float3(.19,.63,.18)))*.62);
            float cloudShade=exp2(-min(.53,1.66*contrastEdge/max(mu+.32,.33)));
            float highAlbedo=(1.12*clouds+.39*(upper.a-.446))*SolFall(.0024,.022,pixel);
            if(j){
                float3 caps=lerp(tint,float3(.92,.85,.73),
                    .114*highCloud*saturate(.44+3.51*contrast));
                float cream=smoothstep(.017,.231,tint.r-tint.b);
                tint=caps*lerp(float3(1.18,1.20,1.23),float3(1.28,1.18,1.09),cream);
                tint*=1.+contrast*SolFall(.0017,.008,pixel);
                tint*=lerp(1.,cloudShade,.85-.49*highCloud);
                tint*=1.+.326*highAlbedo;
            }else{
                // Low contrast polar aerosols, cloud streaks and methane
                // absorption in visible light. Keep the actual pole direction.
                float cap=smoothstep(.613,.945,abs(p.y));
                float capEdge=exp2(-1397.*(abs(p.y)-.694)*(abs(p.y)-.694));
                float band=.023*sin(lat*20.+1.73)+.015*sin(lat*37.6-1.12);
                float3 haze=float3(.689,.789,.793);
                float3 blue=raw.rgb*float3(.92,1.041,1.022);
                tint=lerp(blue,tint, .54);
                tint=lerp(tint,haze,saturate(.37*cap+.078*capEdge+
                    .069*highAlbedo+.036*wind+.025*highCloud));
                tint*=float3(1.1,1.127,1.079)*(1.+band+.138*contrast+.089*highAlbedo);
            }
            return max(.0001,tint);
        }
        float IceBand(float x,float at,float width,float optical,float widthPx)
        {
            // Conserve the equivalent width of unresolved edges.
            float s=max(width*.55,widthPx*.58);
            float d=(x-at)/s;
            return optical*min(1,width/(1.98*s))*exp2(-1.31*d*d);
        }
        float IceRings(float x,float footprint)
        {
            float a=IceBand(x,41837,3.5,.28,footprint)+IceBand(x,42234,3,.19,footprint)
                   +IceBand(x,42571,2.5,.32,footprint)+IceBand(x,44718,8,.4,footprint)
                   +IceBand(x,45661,9,.36,footprint)+IceBand(x,47176,3,.24,footprint)
                   +IceBand(x,47627,3,.45,footprint)+IceBand(x,48300,4,.4,footprint)
                   +IceBand(x,50023,2,.13,footprint)+IceBand(x,51149,58,1.24,footprint);
            return a+.00011*IceBand(x,67300,3800,.051,footprint)+.00017*IceBand(x,97700,17000,.05,footprint);
        }
        float ShellDistance(float3 q,float3 v)
        {
            q=AxisWarp(q,FlyPole,1/FlyFlatten);v=AxisWarp(v,FlyPole,1/FlyFlatten);
            float b=-dot(v,q);
            float d=b*b-dot(v,v)*(dot(q,q)-1);
            if(d<=0 || b<=0)return -1;
            return (b-sqrt(d))/dot(v,v);
        }
        float4 GiantLight(float3 ray,float3 stars,float footprint)
        {
            const float big=1e8;
            float3 v=AxisWarp(ray,FlyPole,1/FlyFlatten);
            float3 o=AxisWarp(-FlyCentre,FlyPole,1/FlyFlatten);
            float mid=-dot(o,v)/dot(v,v);
            float3 chord=o+v*max(mid,0);
            float rad=length(chord);
            float px=max(1.e-6,mid*footprint);
            float t=mid-sqrt(max(0,(1-rad*rad)/dot(v,v)));
            bool j=FarBody==4;
            float3 rgb=stars;
            float range=big;
            float z=0;
            float3 haze=j?float3(.444,.532,.67):float3(.24,.683,.914);
            float edgeLight=dot(normalize(chord+1.e-14),SolSun);
            [branch] if(rad<1+.75*px && mid>0){
                float3 pos=ray*t-FlyCentre;
                float3 n=normalize(AxisWarp(pos,FlyPole,1/(FlyFlatten*FlyFlatten)));
                float facing=saturate(-dot(n,ray));
                float light=dot(n,SolSun);
                float shadow=1;
                [unroll]for(int k=0;k<5;k++){
                    float4 moon=_WayMoons[k];
                    float3 diff=moon.xyz-pos;
                    float s=dot(diff,SolSun);
                    float aperture=max(1.e-6,s*FarSolRadius);
                    float d=length(diff-s*SolSun);
                    if(s>0 && moon.w>0)
                        shadow*=lerp(.052,1,smoothstep(moon.w-aperture,moon.w+aperture,d));
                }
                float3 map=GasSkin(normalize(pos),ray,facing,px);
                if(!j && abs(dot(FlyPole,SolSun))>.004){
                    float sinEl=dot(FlyPole,SolSun);
                    float ringDistance=-dot(pos,FlyPole)/sinEl;
                    if(ringDistance>0.){
                        float r=FlyRadius*length(pos+ringDistance*SolSun);
                        float pen=(FarSolRadius*ringDistance+px)*FlyRadius/max(.086,abs(sinEl));
                        shadow*=exp(-IceRings(r,max(.5,pen))/max(.059,abs(sinEl)));
                    }
                }
                float d=saturate((light+.013)*.988);
                float day=pow(d,j?.717:.776);
                float dawn=smoothstep(-.072,.13,light);
                float3 colour=map*(.00066+1.288*day*shadow)*lerp(.734,1,sqrt(facing));
                // Spherical slant path saturation at the tangent. A broad
                // haze layer extinguishes the coloured deck progressively.
                float scale=(j?27.1:27.7)/FlyRadius;
                float slant=rsqrt(facing*facing+2.29*scale);
                float3 tau=j?float3(.0095,.0157,.0272):float3(.0277,.0378,.0463);
                float3 trans=exp(-tau*max(0.,slant-.86));
                float cosine=dot(ray,SolSun);
                float phase=.747*(1.+cosine*cosine);
                float3 scatter=haze*(.093+.313*sqrt(d))*phase*shadow;
                colour=colour*trans+scatter*(1.-trans)*dawn;
                colour+=float3(.021,.010,.007)*pow(1-saturate(abs(light)*7),3)*dawn;
                rgb=lerp(colour,rgb,smoothstep(1-.71*px,1+.71*px,rad));
                range=t;z=range;
            }
            float depth=(j?27.1:27.7)/FlyRadius;
            float leak=smoothstep(-.086,.32,edgeLight);
            float width=max(.61*px,1.14*depth);
            float veil=(1.-exp(-1.7*exp(-abs(rad-1)/width)))*leak;
            rgb+=haze*veil*(.112+.312*saturate(edgeLight))*min(1.,2.5*depth/width);
            if(!j && abs(dot(FlyPole,ray))>1.e-5){
                float k=dot(FlyPole,ray);
                float at=dot(FlyPole,FlyCentre)/k;
                if(at>0 && at<range){
                    float3 g=ray*at-FlyCentre;
                    float x=length(g)*FlyRadius;
                    float width=max(1.,footprint*at*FlyRadius/max(.03,abs(k)));
                    float tau=IceRings(x,width);
                    float opacity=1-exp(-tau/max(.029,abs(k)));
                    float shade=ShellDistance(g,SolSun)>0?.018:1;
                    // Narrow carbon-dark, low albedo rings. No orbit guides.
                    float3 dusty=float3(.31,.266,.222)*shade*(.38+abs(dot(FlyPole,SolSun)));
                    rgb=lerp(rgb,dusty,opacity);
                }
            }
            [loop] for(int index=0;index<5;index++){
                float4 moon=_WayMoons[index];
                if(moon.w<=0)continue;
                float3 centre=FlyCentre+moon.xyz;
                float b=dot(ray,centre);
                if(b<=0 || b>range)continue;
                float3 impact=ray*b-centre;
                float side=length(impact);
                float softness=b*footprint;
                [branch] if(side<moon.w+softness){
                    float dz=sqrt(max(0.,moon.w*moon.w-side*side));
                    float3 normal=normalize(impact-ray*dz+1.e-15);
                    float3 ice=j && index==0?float3(.86,.56,.206):
                               j && index==1?float3(.693,.617,.48):float3(.318,.312,.28);
                    float3 e=normal.zxy+index*3.21;
                    float drift=SolNoise(e*5.714);
                    float relief=SolNoise(21.*e+2.57*drift);
                    float cuts=SolNoise(83.*e+1.61*relief);
                    float phase=max(.0,dot(normal,SolSun));
                    float eye=max(.0,-dot(normal,ray));
                    float illumination=lerp(phase,1.17*phase/max(.012,phase+eye),.53);
                    illumination*=ShellDistance(moon.xyz,SolSun)>0?.002:1;
                    float3 body=ice*(.002+illumination*(.462+.55*drift+.29*relief+.16*cuts));
                    float weight=SolFall(moon.w-.51*softness,moon.w+.51*softness,side);
                    rgb=lerp(rgb,body,weight);range=b-dz;z=0;
                }
            }
            return float4(rgb,z);
        }
        float4 Beyond(SolVary i):SV_Target
        {
            float3 ray=SolDir(i.uv+SolJitterUv);
            float3 stars=LocalStars(ray,FarPixel(),FarKind==1?.53:1.19);
            if(FarKind==6){
                // A quiet background preserves the contrast of the output-
                // resolution kernels without sweeping the Sun through the art.
                float centre=pow(saturate(dot(ray,SolF)),18);
                return float4(.12*stars+float3(.0021,.004,.0107)*(.11+centre),0);
            }
            stars+=StarImage(ray,SolSun,FarSolRadius,FarPixel());
            [branch] if(FarKind==1)return GiantLight(ray,stars,FarPixel());
            return float4(stars,0);
        }

        // Same oblateness, storms, ring occultation and limb law for what
        // the vehicle sees as for the camera. The direct sun has its own BRDF.
        float4 GiantAtHull(SolVary i):SV_Target
        {
            float a=(i.uv.x-.5)*SolTau,b=(i.uv.y-.5)*SolPi;
            float3 r=float3(sin(a)*cos(b),sin(b),cos(a)*cos(b));
            return float4(max(0,GiantLight(r,0,SolTau/768.).rgb),1);
        }
        struct Targets {
            float4 colour:SV_Target0;
            float2 velocity:SV_Target1;
            float depth:SV_Depth;
        };
        Targets ResolveImage(SolVary i){
            i.uv.y=1-i.uv.y;
            int2 xy=int2(i.pos.x,SolSize.y-i.pos.y);
            float4 c=_SolScene.Load(int3(xy,0));
            float z=_SolGroundDepth.Load(int3(xy,0));
            float2 uv=i.uv+SolJitterUv;
            float3 ray=SolDir(uv);
            float3 r=ray;
            float weight=0;
            if(z>0){
                float dist=SolNear*SolFar/(SolNear+z*(SolFar-SolNear));
                r=ray*(dist/max(.001,dot(SolF,ray)));
                weight=1;
            }else if(FarKind==5 && c.a>.0001){
                // The radiance-weighted depth of the unresolved disc is
                // in kpc. Apply the same translation units as the camera.
                r=ray*c.a;weight=1;
                z=SolDeviceZ(10000*c.a*dot(ray,SolF));
            }else if(FarKind==1 && c.a>.01){
                float3 surface=FarAxis(c.a*ray-FlyCentre,FlyPrime,FlyEast,FlyPole);
                r=_SolWay[11].xyz+surface.x*_SolWay[13].xyz+surface.y*_SolWay[14].xyz+surface.z*_SolWay[12].xyz;
                z=SolDeviceZ(c.a*FlyRadius*1000*dot(SolF,ray));
            }
            float gain=_ExposureTexture.Load(int3(0,0,0)).r;
            if(!(gain>0))gain=1;
            Targets t;
            t.colour=float4(clamp(c.rgb*gain,0,62000),1);
            t.velocity=SolMotionAt(uv,r,weight)*float2(1,-1);
            t.depth=z;
            return t;
        }
        ENDHLSL
        Pass
        {
            Name "Deep space"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment Beyond
            ENDHLSL
        }
        Pass
        {
            Name "Deep composite"
            ZWrite On
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment ResolveImage
            ENDHLSL
        }
        Pass
        {
            Name "Reflected cloud deck"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment GiantAtHull
            ENDHLSL
        }
    }
    Fallback Off
}
