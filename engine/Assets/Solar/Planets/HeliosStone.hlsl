#ifndef SOL_HELIOS_ROCK
#define SOL_HELIOS_ROCK
#include "../Renderer/Shadow.hlsl"
#include "../Renderer/LandShadow.hlsl"
#include "../Renderer/GroundProjection.hlsl"

StructuredBuffer<float4> _SolGrid;
int _SolFirstRing;
struct HlLandVary {
    float4 pos:SV_POSITION;
    float3 p:TEXCOORD0;
    float3 normal:TEXCOORD1;
    float3 rel:TEXCOORD2;
};
HlLandVary HlLandVert(uint i:SV_VertexID,uint ring:SV_InstanceID) {
    uint n=(uint)_SolF[16].x+5;
    float4 vertex=_SolGrid[i+n*n*(ring+(uint)_SolFirstRing)];
    uint slopes=asuint(vertex.w);
    HlLandVary o;
    o.normal=float3(-f16tof32(slopes&0xffffu),1,-f16tof32(slopes>>16));
    o.p=vertex.xyz;
    o.rel=SolGroundProjection(o.p);
    o.pos=SolProject(o.rel);
    return o;
}
// For long shadows from a measured rim, step along the actual viewing
// system's sun vector on a curved mean sphere. Small rocks and local relief
// use independent depth cascades, which do not extend to this distance.
float HlHorizon(float3 d,float height) {
    float3 sun=GeoWorld(SolSun);
    float facing=dot(d,sun);
    if(facing>.464 || facing<-.081 || SolTier==0 || !HlVacuum)return 1;
    float visibility=1;
    float stride=GeoRadius*(SolTau/_SolF[63].w);
    float t=stride*1.65;
    [loop] for(int k=0;k<7;k++){
        float3 target=d+sun*(t/GeoRadius);
        float ground=_GeoBase.SampleLevel(sol_linear_repeat_sampler,HlUV(target),0).r*65535-16384;
        float possible=height+t*(facing+t*.5/GeoRadius);
        float width=3.5+t*(HlSunAngle+.004);
        visibility=min(visibility,smoothstep(-width,width,possible-ground+19));
        if(visibility<.003 || possible>13300)break;
        t*=1.727;
    }
    return lerp(visibility,1,smoothstep(.328,.464,facing));
}
// Texture derivatives here are measured in metres in the planet-fixed
// frame. The long axis can be much larger than the short axis at grazing
// incidence. SampleGrad keeps the surface sharp across the short axis.
GeoBand HlMarks(float3 q,float3 weights,float3 dx,float3 dy) {
    float4 ea=(_SolWeathered.SampleGrad(sampler_SolWeathered,q.zy+float2(.411,.555),dx.zy,dy.zy)-.5)*weights.x;
    float4 up=(_SolWeathered.SampleGrad(sampler_SolWeathered,q.xz+float2(.062,.317),dx.xz,dy.xz)-.5)*weights.y;
    float4 no=(_SolWeathered.SampleGrad(sampler_SolWeathered,q.xy+float2(.825,.26),dx.xy,dy.xy)-.5)*weights.z;
    GeoBand s;
    s.gradient=float3(up.x+no.x,ea.y+no.y,ea.x+up.y);
    s.value=ea.z+up.z+no.z;
    s.occlusion=ea.w+up.w+no.w;
    return s;
}
// Airless bodies brighten opposite the Sun. Blend a wider shadow-hiding
// term with a narrow backscatter cone for the finest material. The
// amplitudes and widths below are visual fits, not retrieved phase curves.
float HlDustPhase(float phaseCos,float fines) {
    float c=clamp(phaseCos,-1,1);
    float halfAngle2=(1-c)/max(.0001,1+c);
    float angular=sqrt(halfAngle2);
    float hiding=(.16+.064*fines)/(1+angular/(.057+.069*fines));
    float narrow=(.044+.072*fines)/(1+halfAngle2*(SolBody==9?3610:1970));
    return 1+hiding+narrow;
}
float3 HlMinerals(float3 p,float3 n,float3 ray,float range,float pixel,float3 ddxWorld,float3 ddyWorld) {
    float3 d=GeoAt(p.xz+SolEye.xz);
    float h=p.y+GeoDatum;
    float colourMip=clamp(log2(max(.125,pixel*_SolF[63].w/(GeoRadius*SolTau))),0,5);
    float value=_GeoColor.SampleLevel(sol_trilinear_repeat_sampler,HlUV(d),colourMip).r;
    float3 stone=HlStoneColour(d,value,h);
    float slope=1-saturate(n.y);
    float3 fixedPoint=GeoMaterialPoint(p+float3(SolEye.x,GeoDatum,SolEye.z));
    float3 nw=GeoWorld(n);
    float3 weights=nw*nw;
    weights*=weights;weights/=max(.001,dot(weights,1));
    float3 gradient=0;
    float grain=0,occlusion=.11;
    float contact=0;
    float finesPatch=0,clast=0;
    // Warp the short layers by a weaker, longer geological field. All the
    // periods divide the 16 km integer sector, including at negative origins.
    [branch] if(pixel<1100) {
        float bias=clamp(log2(max(.0625,pixel*(96./16384.))),0,5);
        float4 massif=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,fixedPoint/16384+.361,bias);
        float4 shelf=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
            fixedPoint/2048+.084*massif.brg,clamp(log2(max(.0625,pixel*(96./2048.))),0,5));
        float3 macro=fixedPoint/16384+.029*(massif.brg-.5);
        GeoBand blocks=GeoLayer(macro,weights,pixel/16384);
        float longRidge=.73*(massif.b-.5)+.49*(shelf.b-.5)+.19*(massif.g-.49);
        float coarse=SolFall(431,1100,pixel);
        gradient+=coarse*(blocks.gradient*.383+(shelf.brg-.487)*.148);
        grain+=coarse*(blocks.value*.572+.667*longRidge);
        occlusion=blocks.occlusion;
        [branch] if(pixel<400){
            float3 region=fixedPoint/2048+.17*(massif.bgr-.5)+.033*(shelf.bgr-.5);
            GeoBand a=GeoLayer(region,weights,pixel/2048);
            float fac=SolFall(120,400,pixel);
            gradient+=a.gradient*(.386*fac);
            grain+=a.value*(.786*fac);
            occlusion=lerp(occlusion,a.occlusion,.72*fac);
        }
        [branch] if(pixel<63){
            float3 region=fixedPoint/128+.49*(shelf.brg-.5);
            GeoBand b=GeoLayer(region,weights,pixel/128);
            float fac=SolFall(14,63,pixel);
            gradient+=b.gradient*(.341*fac);
            grain+=b.value*(.912*fac);
            occlusion=lerp(occlusion,b.occlusion,.55*fac);
        }
        [branch] if(pixel<4){
            float4 seam=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
                fixedPoint/256+.32*shelf.rgb,clamp(log2(max(.0625,pixel*(96./256.))),0,4));
            GeoBand c=GeoLayer(fixedPoint/16+.57*(seam.brg-.5),weights,pixel/16);
            float fac=SolFall(.74,4,pixel);
            gradient+=c.gradient*(.502*fac);
            grain+=c.value*(.862*fac);
            occlusion=lerp(occlusion,c.occlusion,.59*fac);
        }
        // These relief details approach zero with their projected area.
        // The larger bowls and ridges that affect parallax use the shared
        // geometric height grid sampled by the navigator and shadow pass.
        [branch] if(SolTier>0 && pixel<42) {
            float3 axes=d*d;
            axes=axes*axes*axes;
            axes=axes*axes;
            axes/=max(.0001,dot(axes,1));
            float period=SolBody==2?256:512;
            // Venera's broken slabs are often elongated or partly buried.
            // At 256 m these factors give 84, 56, and 44 whole cycles per
            // sector. Stretch both texture derivatives and the returned
            // gradient so an oblique view cannot turn joints into a grid.
            float3 axesScale=SolBody==2?float3(1.3125,.875,.6875):float3(1,1,1);
            float3 q=fixedPoint*axesScale/period+.047*(massif.gbr-.5)+.0023*(shelf.brg-.5);
            GeoBand relief=HlMarks(q,axes,ddxWorld*axesScale/period,ddyWorld*axesScale/period);
            float amp=SolFall(6,42,pixel);
            // Drapes of fine material soften some impact rims and cover
            // the joints of broken plates in places. Use the same survey
            // and broad rock field at every view distance.
            finesPatch=amp*smoothstep(.14,.724,.62*shelf.a+.38*massif.b-.23*grain);
            if(SolBody==2) {
                float exposed=.69*shelf.a+.31*massif.b+.28*grain;
                amp*=.31+.69*smoothstep(.29,.713,exposed);
            }
            float3 fx=relief.gradient*axesScale;
            float stain=relief.value;
            float muted=relief.occlusion;
            [branch] if(SolTier>1 && pixel<3.4) {
                float fine=SolFall(.32,3.4,pixel)*(1-.38*finesPatch);
                float period2=SolBody==2?16:32;
                float3 closeQ=fixedPoint/period2+.142*shelf.bgr+float3(.637,.137,.472);
                GeoBand small=HlMarks(closeQ,axes,ddxWorld/period2,ddyWorld/period2);
                fx+=.72*fine*small.gradient;
                stain+=.65*fine*small.value;
                muted=lerp(muted,small.occlusion,fine*.53);
                // Use shorter-wavelength rock on the bevelled faces. The
                // UV derivatives track the globe, even across sector wrap.
                [branch] if(pixel<.43) {
                    float detail=SolFall(.065,.43,pixel)*(1-.31*finesPatch);
                    float3 marks=fixedPoint/4+.21*shelf.gra;
                    float4 lag=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
                        marks,clamp(log2(max(.25,pixel*24)),0,5));
                    clast=detail*smoothstep(.562,.826,lag.g+.192*(lag.a-.5));
                    grain+=detail*(.25*(lag.b-.48)+.184*(lag.a-.5));
                    float scale=SolBody==2?2:4;
                    float3 smallQ=fixedPoint.zxy/scale+.13*(shelf.gbr-.5)+.017*small.value;
                    GeoBand dust=HlMarks(smallQ,axes.zxy,ddxWorld.zxy/scale,ddyWorld.zxy/scale);
                    fx+=.47*detail*dust.gradient.yzx;
                    stain+=.54*detail*dust.value;
                    muted+=detail*.54*(dust.occlusion-.155);
                    // A nearby, sun-facing lip can shadow the hollow next
                    // to it. Test one short offset in the secondary stratum.
                    // On Venus diffuse skylight dominates instead.
                    [branch] if(SolBody!=2 && SolSun.y<.78) {
                        float3 tangent=GeoWorld(SolSun)-nw*dot(n,SolSun);
                        GeoBand lip=HlMarks(closeQ+.0054*tangent,axes,ddxWorld/period2,ddyWorld/period2);
                        float ridge=lip.value-small.value-.128*saturate(dot(n,SolSun));
                        float pocket=smoothstep(.028,.23,ridge+.089*(.16-small.occlusion));
                        contact=detail*.58*pocket*SolFall(.34,.78,SolSun.y);
                    }
                }
            }
            // Ejecta at the rim of a young impact catch oblique light.
            // Keep the darker floor and the measured background in place.
            float rim=smoothstep(.029,.19,stain)*smoothstep(.075,.283,muted);
            float crust=SolBody==2?.65:1.07;
            if(SolBody!=2)stone*=1+.18*rim*amp*(1-.51*saturate(value));
            gradient+=amp*(crust*fx-.22*gradient);
            grain+=amp*stain*(SolBody==2?.82:1.49);
            float cracks=saturate(.26-muted);
            occlusion=lerp(occlusion,muted-.49*cracks,amp*.74);
            stone*=1+amp*(.44*stain-.24*cracks);
        }
    }
    float rocky=smoothstep(.006,.162,slope+.024*grain);
    float material=SolBody==2?.893:SolBody==3?.754:.662;
    float amplitude=(material*1.19+rocky*.477)*SolFall(441,1100,pixel);
    gradient-=dot(nw,gradient)*nw;
    float3 bump=normalize(n-HlLocal(gradient)*amplitude);
    float3 detail=bump;
    float ao=clamp(.911+.47*occlusion+.074*grain,.51,1.14);
    float patina=saturate(grain*.60+.52);
    stone*=max(.26,1+(.33+.32*material+.11*rocky)*grain-.093*rocky);
    if(SolBody==2) {
        // Radar-bright fractured rock plates under diffuse amber skylight.
        // Fine material mutes the warm ferric patina in recesses. A slab
        // turned toward the bright part of the sky has a diffuse sheen.
        float fractures=SolFall(.025,.114,abs(grain+.21*value-.29));
        float dust=saturate(.49-1.72*occlusion-.53*grain);
        stone*=lerp(float3(1,.89,.78),float3(.975,1,1.035),patina)*(1-.17*fractures);
        stone=lerp(stone,stone*float3(.78,.83,.88),dust);
        float sediment=dust*finesPatch;
        float3 fines=stone*float3(1.089,1.103,1.083)+float3(.016,.014,.012);
        stone=lerp(stone,fines,.72*sediment)*(1-.156*clast);
        detail=normalize(lerp(bump,n,.37*sediment));
    } else if(SolBody==3) {
        // Use measured low-reflectance areas to bias darker ejecta.
        // Keep the tint subtle, in contrast to enhanced mineral maps.
        float matte=SolFall(.111,.46,value);
        float scar=saturate(.51+.78*grain+.63*occlusion);
        stone*=lerp(float3(1,1,1),float3(.91,.945,.98),matte*(1-scar));
        float dark=matte*(1-scar)*(.48+.52*finesPatch);
        stone*=.993+.09*scar-.314*dark-.176*clast;
        detail=normalize(lerp(bump,n,.19*finesPatch));
    } else {
        // Fine particles have a softer normal than exposed blocks.
        float dust=saturate(.65-1.22*rocky-.77*occlusion+.28*patina);
        detail=normalize(lerp(bump,n,.229*dust+.18*finesPatch));
        stone*=.978+.12*patina+.046*finesPatch-.179*clast;
    }
    float mu=saturate(-dot(detail,ray));
    float l=saturate(dot(detail,SolSun));
    float shadow=1;
    [branch] if(SolEye.y<18000 && range<13000){
        shadow=SolVisibility(p,detail);
        [branch] if(SolEye.y<108 && range<97){
            shadow*=lerp(1,SolFineShadow(p+detail*.06,.043),SolFall(67,97,range)*SolFall(72,108,SolEye.y));
            ao*=1-.80*SolOcclusion(p)*SolFall(68,97,range)*SolFall(72,108,SolEye.y);
        }
    }
    float hemi=saturate(.48+.52*detail.y);
    float3 diffuse=SolAmbient*(.43+.62*hemi)*ao;
    diffuse*=1-.15*clast;
    if(SolBody==2) {
        float glow=saturate(.52+.35*dot(detail,SolSun)+.13*patina);
        float3 direct=SolKey*(.43*shadow*l+.23*glow);
        float3 reflection=reflect(ray,detail);
        float satin=pow(saturate(.52+.37*reflection.y+.11*dot(reflection,SolSun)),5);
        float3 veil=SolAmbient*satin*(.003+.011*patina)*smoothstep(.02,.26,occlusion);
        return (stone*(diffuse+direct)*(.734+.413*glow)+veil)*lerp(.36+.64*ao,ao,.58);
    }
    // A Lommel-Seeliger component prevents an overly smooth Lambertian
    // appearance at grazing angles. Only the day side receives the key.
    float fines=saturate(.82-.56*rocky-.95*occlusion+.24*patina);
    float opposition=HlDustPhase(dot(ray,-SolSun),fines);
    float scattering=lerp(l,1.28*l/(.245+l+mu),.54)*opposition;
    shadow=min(shadow,HlHorizon(d,h))*(1-contact);
    float3 direct=SolKey*(.318*shadow*scattering);
    return stone*(diffuse+direct)*ao;
}
float4 HlLandFrag(HlLandVary i):SV_Target {
    float3 n=normalize(i.normal);
    float3 ray=normalize(i.rel);
    float3 dx=ddx(i.p),dy=ddy(i.p);
    float u=length(dx),v=length(dy);
    float major=max(u,v);
    float pixel=max(major*.31,min(major,1.23*sqrt(u*v)));
    float extent=.5*_SolF[16].x*_SolF[16].z*exp2(_SolF[16].y-1);
    float border=max(abs(i.p.x),abs(i.p.z))/max(1,extent);
    float blend=max(smoothstep(24000,117000,SolEye.y),smoothstep(.73,.94,border));
    float3 colour=0;
    [branch] if(blend<1)colour=HlMinerals(i.p,n,ray,length(i.rel),pixel,GeoWorld(dx),GeoWorld(dy));
    [branch] if(blend>0) {
        float3 direction=normalize(SolSphereEye()+i.rel/SolShellRadius());
        float3 faraway=SolBody==2?HlCloudGlobe(direction,ray):HlBareGlobe(direction,ray);
        colour=lerp(colour,faraway,blend);
    }
    return float4(clamp(colour,0,16000),log2(1+max(0,dot(i.rel,SolF))));
}
#endif
