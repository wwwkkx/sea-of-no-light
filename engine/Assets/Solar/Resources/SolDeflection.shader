Shader "Hidden/SOL/Geodesics"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off ZTest Always ZWrite Off
        HLSLINCLUDE
        #pragma target 5.0
        #include "../Deep/Radiance.hlsl"
        #include "../Deep/NullRays.hlsl"
        #include "../Deep/Aberration.hlsl"

        Texture2D<float4> _WayCloud;
        SamplerState sampler_WayCloud;
        Texture2D<float4> _NearField;
        float _FarHasFlux;
        float SkyMip(float width,float latitude)
        {
            // Square-pixel angular footprint, with a finite pole cap.
            float factor=rsqrt(max(.035,1-latitude*latitude));
            return clamp(log2(max(1.,width*652.*sqrt(factor))),0.,11.);
        }
        float3 SunwardFlux(float3 world,float width)
        {
            float3 n=FarInertial(world);
            float2 uv=float2(.5-atan2(n.y,n.x+1.e-12)/SolTau,.5+asin(clamp(n.z,-1,1))/SolPi);
            float3 code=_NearField.SampleLevel(sampler_WayCloud,uv,SkyMip(width,n.z)).rgb;
            return 12.*code*code*code;
        }
        // An isometry identifies the angular coordinates of the two
        // charts. Keep the remote mass and the sky fixed while the
        // observer's local tetrad turns along the non-radial geodesic.
        float3 DistantFrame(float3 world)
        {
            // An off-axis identification of the two asymptotic frames.
            // The accretor is well below the traveller's line of motion.
            float3 forward=normalize(float3(.856057159,-1.838,-.516881167));
            float3 right=float3(-.516881167,0,-.856057159);
            float3 up=cross(forward,right);
            float3 d=float3(dot(right,world),dot(up,world),dot(forward,world));
            d.xy=RayTurn(d.xy,.18);
            return d;
        }
        float3 RemotePoints(float3 eye,float width,float cells,float flux)
        {
            float3 p=eye*cells;
            float3 cube=floor(p);
            float3 r=frac(p)-.5;
            uint3 h=asuint((int3)cube);
            uint seed=SolHash(h.x*29710931u+h.y*15978347u+h.z*39281761u+67u);
            float rank=SolRandom(seed+17);
            float3 centre=float3(SolRandom(seed),SolRandom(seed+3),SolRandom(seed+9))-.5;
            float3 d=r-.71*centre;
            float dist=dot(d,d);
            float rad=max(.0076,min(.148,width*cells*1.035));
            float light=exp2(-2.06*dist/(rad*rad))*SolFall(.011,.021,dist);
            float3 colour=lerp(float3(.38,.63,1),float3(1,.699,.36),SolRandom(seed+41));
            return colour*(flux*light*(.057+2.89*pow(rank,14)));
        }
        float3 RemoteSky(float3 r,float pixel)
        {
            // A second, fictional stellar population. The cells are fixed in
            // direction on the celestial sphere, never in screen coordinates.
            float3 d=r*.93+float3(.118,-.425,.762);
            float3 rgb=RemotePoints(d,pixel,53.,2.71)+RemotePoints(d,pixel,207.,1.72);
            rgb+=RemotePoints(d,pixel,701.,.765)*SolFall(.00036,.0011,pixel);
            float2 uv=float2(.5+atan2(r.x,r.z+1.e-12)/SolTau,.5+asin(clamp(r.y,-1,1))/SolPi);
            float4 env=_WayCloud.SampleLevel(sampler_WayCloud,uv,SkyMip(pixel,r.y));
            float3 energy=lerp(env.rgb,env.rgb*env.rgb*env.rgb*12.,_FarHasFlux);
            float3 light=lerp(energy,max(0.,energy-.00245),_FarHasFlux);
            float gain=FarKind==3?lerp(1.1,2.48,_FarHasFlux):.285;
            // Unresolved stellar cores give way to integrated light in
            // the high-magnification and multiple-image zones.
            return light*gain+rgb*SolFall(.0007,.0049,pixel)*(.651+.385*env.a);
        }

        float3 Thermal(float t)
        {
            // Display-adapted colour ramp, not a spectrometer. The hotter
            // approaching arc desaturates in the camera shoulder.
            float3 ember=float3(1,.078,.009);
            float3 gold=float3(1,.402,.112);
            float3 lamp=float3(1,.763,.491);
            float3 c=lerp(ember,gold,smoothstep(.13,.58,t));
            c=lerp(c,lamp,smoothstep(.48,1.07,t));
            return lerp(c,float3(.677,.841,1),smoothstep(.99,1.63,t));
        }
        // Coordinate travel time with the radial tortoise term removed.
        // On an incoming past-directed segment, direct subtraction of
        // (r^2+a^2) dr / Delta would lose most precision. Rationalize the
        // radial potential instead. At the disc subtract r*(hit) exactly.
        float ExcessRate(KRay p)
        {
            float u=p.pos.w;
            float a=1+KerrA2*u*u;
            float den=a-KerrA*p.lambda*u*u+p.vel.w;
            return p.k*a/max(1.e-6,den)+KerrA*p.lambda-KerrA2*(1-p.pos.z*p.pos.z);
        }
        float TortoiseAt(float r)
        {
            const float inner=2-KerrHorizon;
            return r+(KerrHorizon*log(r-KerrHorizon)-inner*log(r-inner))/(KerrHorizon-1);
        }
        float4 _Beam[6];
        float4 RadiantDisc(float4 hit,float phi,float energy,float lambda,float eta,int image,
                           float excess,float angularArea,float timeline)
        {
            float u=hit.w;
            if(u<=1./44. || u>=1./KerrISCO)return 0;
            float r=1/u;
            float g=min(2.3,Redshift(u,lambda,energy));
            float omega=1/(r*sqrt(r)+KerrA);
            float time=timeline+TortoiseAt(r)-excess;
            float lr=log(r);
            float2 dir=normalize(RayTurn(hit.xy,phi));
            // Two advected eddy populations in a Keplerian shear. Work in
            // polar unit vectors to avoid an azimuthal seam at +/- pi.
            float2 d=RayTurn(dir,-omega*(time-11.5)+lr*1.43);
            float2 e=RayTurn(dir,-omega*(time+15.1)+lr*.913);
            float warp=SolNoise(float3(2.93*d,3.58*lr));
            float bend=SolNoise(float3(e*5.31+1.63*warp,6.71*lr+.862*warp));
            float perturb=SolNoise(float3(d*9.13+1.24*bend,8.149*lr+1.91*warp));
            float drift=.091*(warp-.5)+.039*(bend-.5)+.014*(perturb-.5);
            float spine=lr+drift;
            float2 adv=RayTurn(d,.128*(perturb-.5)+.223*(bend-.5));
            float pattern=SolNoise(float3(4.73*adv,13.51*spine+.38*warp));
            float stream=SolNoise(float3(8.52*adv,35.7*spine+1.24*pattern));
            float fine=SolNoise(float3(18.7*e+2.5*bend,94.3*spine+1.24*stream+.282*perturb));
            float dust=SolNoise(float3(31.2*adv+2.1*perturb,197.*spine+.67*fine));
            float small=SolNoise(float3(67.6*adv+1.43*pattern,342.4*spine+1.66*dust));
            float billow=SolNoise(float3(38.4*d+6.3*perturb,89.3*spine+1.48*bend+2.37*fine));
            // Attenuate spatial octaves above the ray footprint. A wound
            // secondary image has much greater radial demagnification.
            float cone=angularArea*u*(1+min(8.,image*3.27));
            float fold=SolFall(.0016,.011,cone);
            fine=lerp(.5,fine,SolFall(.0045,.024,cone));
            dust=lerp(.5,dust,fold);
            small=lerp(.5,small,SolFall(.00036,.0046,cone));
            billow=lerp(.5,billow,SolFall(.0034,.018,cone));
            float streak=pow(saturate(.43*pattern+.273*stream+.185*bend+.112*perturb),2.6);
            float pocket=pow(saturate(1-2*abs(dust-.51)),4);
            float patternGain=(.142+.679*stream+.704*fine+.305*dust)*
                (.426+.796*billow+.454*small+.113*fold*pocket);
            float emissivity=(.244+4.84*streak)*patternGain;
            float support=smoothstep(KerrISCO,KerrISCO+.21,r)*SolFall(31.,44.,r);
            float stress=max(0.,1-sqrt(KerrISCO*u));
            float law=stress*(u*u*u)*231;
            float g2=g*g;
            float flux=law*g2*g2;
            float temp=pow(max(.0004,flux),.25);
            float pitch=saturate(g*u*sqrt(max(0.,eta)));
            float core=.632+pitch*.697;
            float3 colour=Thermal(temp*(.913+.104*(billow-.5))+.045*patternGain);
            // Light beyond the bright inner flow represents a faint, warm
            // scattering component in this illustrative thin-disk profile.
            float3 emission=colour*core*flux*emissivity*3.68;
            emission+=float3(1,.589,.341)*(.056*temp*max(.07,g)*emissivity);
            float tau=(.174+1.64*streak)*SolFall(8,42,r)+.054;
            float alpha=1-exp2(-tau*support/(.151+pitch));
            return float4(emission*alpha,alpha);
        }
        float3 FarField(float3 look,float pixel)
        {
            float2 l=look.xy;
            float sinA=max(1.e-7,length(l));
            float deflect=2*(1+look.z)/(HoleRange*sinA);
            float3 turn=float3(-l*(look.z/sinA),sinA);
            float3 dir=look*cos(deflect)+turn*sin(deflect);
            return RemoteSky(dir,pixel);
        }
        float3 TraceMass(float3 look,float pixel,float range,float inclination,
            float timeAtEye,float meridian,bool carried)
        {
            float impact=length(look.xy)*range;
            float3 light=0;
            [branch] if(!carried && (look.z<=0 || impact>50.))light=FarField(look,pixel);
            else {
                float si,co;
                sincos(inclination,si,co);
                float accuracy=SolTier>=3?.087:SolTier>=2?.117:SolTier==1?.167:.211;
                KRay p=KerrLaunch(look,range,si,co,carried?.121:accuracy);
                float trans=1;
                float excess=0;
                float rate=ExcessRate(p);
                int layer=0;
                [loop] for(int i=0;i<173;i++){
                    float4 a=p.pos;
                    float4 v=p.vel;
                    float drag=p.drag;
                    KerrStep(p);
                    float next=ExcessRate(p);
                    [branch] if(a.z*p.pos.z<0){
                        float t=saturate(a.z/(a.z-p.pos.z));
                        float4 hit=NullMix(a,p.pos,v,p.vel,p.stepSize,t);
                        t=saturate(t+hit.z/(a.z-p.pos.z));
                        hit=NullMix(a,p.pos,v,p.vel,p.stepSize,t);
                        float angle=lerp(drag,p.drag,t);
                        float flight=excess+p.stepSize*t*lerp(rate,next,t*.5);
                        float4 disk=RadiantDisc(hit,angle+meridian,p.energy,p.lambda,p.eta,layer,
                                                flight,pixel*range,timeAtEye);
                        light+=disk.rgb*trans;
                        trans*=1-disk.a;layer++;
                    }
                    excess+=p.stepSize*(rate+next)*.5;
                    rate=next;
                    if(p.pos.w>=(1/KerrHorizon) || trans<.004)break;
                    if(p.pos.w<=0.){
                        float t=saturate(a.w/max(1.e-10,a.w-p.pos.w));
                        float3 n=normalize(NullMix(a,p.pos,v,p.vel,p.stepSize,t).xyz);
                        n.xy=RayTurn(n.xy,lerp(drag,p.drag,t));
                        float3 sky=float3(n.y,si*n.z-co*n.x,-si*n.x-co*n.z);
                        if(!carried)light+=trans*RemoteSky(sky,pixel);
                        break;
                    }
                }
                // Rays that linger at the photon orbit have already accumulated
                // their resolved disk crossings. No painted shadow or extra ring.
            }
            return light;
        }
        float3 Lens(float3 look,float pixel)
        {
            return TraceMass(look,pixel,HoleRange,HoleInclination,_SolWay[10].x,0.,false);
        }

        // Sky incident ON the falling object. Its local horizon, aberration,
        // frame dragging, disk crossings and orbital shift all differ from
        // the view at the remote camera. Cast in ZAMO coordinates then
        // transport bolometric radiance into the free-falling tetrad.
        float4 AtEmitter(SolVary i):SV_Target
        {
            float az=(i.uv.x-.5)*SolTau;
            float el=(i.uv.y-.5)*SolPi;
            float3 ray=float3(sin(az)*cos(el),sin(el),cos(az)*cos(el));
            float ratio;
            float3 zamo=normalize(LocalLightRay(ray,float3(0,0,_Beam[1].w),ratio));
            float3 incoming=TraceMass(zamo,.0061359*ratio,_Beam[0].w,71.8*SolPi/180.,
                _Beam[2].w,_Beam[3].w,true);
            float r2=ratio*ratio;
            return float4(min(3000.,max(0.,incoming*(r2*r2))),1);
        }
        float3 PortalLight(float3 ray,float pixel)
        {
            float side;
            float3 gain=1;
            float3 beta=_SolWay[10].yzw;
            [branch] if(dot(beta,beta)>0){
                float g;
                ray=normalize(LocalLightRay(ray,beta,g));
                // White continuum approximation to the colour displacement,
                // normalized separately from the invariant g^4 intensity.
                float3 change=lerp(float3(1.,1.,1.),exp2(float3(-.77,-.04,1.14)*log2(g)),.79);
                gain=g*g*g*g*change/dot(change,float3(.2126,.7152,.0722));
            }
            float3 world=MouthRay(ray,ProperL,OrbitAngle,side);
            float3 dx=ddx(world),dy=ddy(world);
            // The texture stores solid-angle averages for successive cones.
            // Near a caustic a single pixel can contain many sky images.
            // Sample its true cone instead of clamping to a few screen pixels.
            float2 gradients=float2(length(dx),length(dy));
            float area=max(1.e-10,gradients.x*gradients.y);
            float spread=clamp(max(sqrt(area),.258*max(gradients.x,gradients.y)),pixel*.74,.12);
            float3 light=0;
            [branch] if(side<0){
                float3 stars=LocalStars(world,spread,6.47*SolFall(.0016,.0062,spread));
                float3 dir=-float3(0,0,1);
                float3 flux=SunwardFlux(world,spread);
                float2 s=gradients;
                [branch] if(max(s.x,s.y)>2.14*max(pixel,min(s.x,s.y))){
                    // Integrate a stretched ray bundle across its major axis.
                    // Avoid flicker on thin annuli without blurring the full sky.
                    float3 major=s.x>s.y?dx:dy;
                    float cone=max(.83*pixel,.57*spread);
                    flux=.125*(3*SunwardFlux(normalize(world-.117*major),cone)+
                        3*SunwardFlux(normalize(world+.117*major),cone)+
                        SunwardFlux(normalize(world-.39*major),cone)+
                        SunwardFlux(normalize(world+.39*major),cone));
                }
                float source=SolFall(.002,.024,spread);
                // Preserve the wide-angle dust lanes in the returning
                // image. Roll off the brightest resolved stars separately.
                float3 local=flux*float3(4.58,4.76,5.29)/(1+3.64*flux);
                light=local+stars+source*StarImage(world,dir,FarSolRadius,spread);
            }
            else light=Lens(DistantFrame(world),spread);
            return gain*light;
        }
        float4 Portal(SolVary i):SV_Target
        {
            return float4(PortalLight(SolDir(i.uv+SolJitterUv),FarPixel()),0);
        }
        float4 PortalAtHull(SolVary i):SV_Target
        {
            float az=(i.uv.x-.5)*SolTau,el=(i.uv.y-.5)*SolPi;
            float3 ray=float3(sin(az)*cos(el),sin(el),cos(az)*cos(el));
            return float4(min(36.,PortalLight(ray,SolTau/768.)),1);
        }
        // Chart distances and throat radius are exaggerated for navigation.
        // Trace the amplified patch of remote sky with the same two metrics.
        float4 _SolPortal;
        float4 ChartPortal(SolVary i):SV_Target{
            float3 ray=SolDir(i.uv+SolJitterUv);
            float3 v=_SolPortal.xyz-SolEye;
            float t=dot(ray,v);
            float3 normal=v-ray*t;
            float a=_SolPortal.w;
            [branch]if(t<=0 || dot(normal,normal)>a*a)return 0;
            float visible=1;
            [unroll]for(int j=0;j<10;j++){
                float4 p=_SolF[j==9?68:23+j];
                float3 rel=p.xyz-SolEye;
                float along=dot(rel,ray);
                float3 impact=rel-ray*along;
                if(along>0 && along<t && dot(impact,impact)<p.w*p.w)visible=0;
            }
            float3 axis=normalize(v);
            float3 u=normalize(cross(float3(0,1,0),axis));
            float3 q=float3(dot(u,ray),dot(cross(axis,u),ray),dot(ray,axis));
            float side;
            float l=-sqrt(max(0,dot(v,v)/(a*a)-1));
            float3 world=MouthRay(q,l,0,side);
            [branch]if(side<0)return 0;
            return float4(1.85*Lens(DistantFrame(world),min(.17,-FarPixel()*l)),visible);
        }

        float4 BlackHole(SolVary i):SV_Target{
            float3 ray=SolDir(i.uv+SolJitterUv);
            return float4(Lens(ray,FarPixel()),0);
        }
        ENDHLSL
        Pass
        {
            Name "Two skies"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment Portal
            ENDHLSL
        }
        Pass
        {
            Name "Kerr"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment BlackHole
            ENDHLSL
        }
        Pass
        {
            Name "Chart view"
            ColorMask RGB
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment ChartPortal
            ENDHLSL
        }
        Pass
        {
            Name "Infaller irradiance"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment AtEmitter
            ENDHLSL
        }
        Pass
        {
            Name "Bridge incident sky"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment PortalAtHull
            ENDHLSL
        }
    }
    Fallback Off
}
