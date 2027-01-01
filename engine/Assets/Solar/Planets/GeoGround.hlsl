#ifndef SOL_GEO_GROUND
#define SOL_GEO_GROUND
// Called only by the geographic land pass. Materials and shadow receivers
// use the same signed altitude as the orbital relief and the flight pilot.
struct GeoLand {
    float3 tint;
    float water;
    float riparian;
    float shore;
    float ice;
    float glacier;
    float tree;
    float dust;
    float regional;
    float rock;
    float occluder;
    float ridge;
    float3 slopes;
};

#include "GeoMetric.hlsl"
#include "GeoBank.hlsl"
#include "../Cities/CityMap.hlsl"
#include "../Cities/CityLight.hlsl"

// Periodic value noise in planet-fixed coordinates. Integer row vectors
// project the wrapped 16,384 m material point to a 128-cell lattice. Every
// quadrant shift adds whole periods, including during a chart change.
float3 GeoMaterialPoint(float3 p);
float3 GeoRipples(float3 q,float3 rowA,float3 rowB,float2 motion){
    float2 uv=float2(dot(q,rowA),dot(q,rowB))+motion;
    uint2 i=asuint((int2)floor(uv))&127u;
    uint2 k=(i+1u)&127u;
    uint4 h=uint4(i.x,k.x,i.x,k.x)*0x9e3779b1u+uint4(i.y,i.y,k.y,k.y)*0x85ebca77u+0x6ca59a3bu;
    h=(h^(h>>16))*0x7feb352du;
    h=(h^(h>>15))*0x846ca68bu;
    float4 v=float4(h>>9)*(1.0/4194304.0)-1;
    float2 f=frac(uv);
    float2 t=f*f*(3-2*f);
    float2 r=lerp(v.xz,v.yw,t.x);
    float2 g=6*f*(1-f)*float2(lerp(v.y-v.x,v.w-v.z,t.y),r.y-r.x);
    return float3(lerp(r.x,r.y,t.y),g);
}
// Recover light and dark rock bands within the measured optical window.
// Use the original coverage on all five taps. Clouds and the edge of a
// composite must never produce an artificial dark rim on the snow.
float GeoOutcrop(float2 uv,float3 central,float pixel) {
    float2 x=float2(2.82/_GeoAxisY.w,0);
    float4 r=_GeoPhoto.SampleLevel(sol_linear_clamp_sampler,uv+x.xy,0);
    r+=_GeoPhoto.SampleLevel(sol_linear_clamp_sampler,uv-x.xy,0);
    r+=_GeoPhoto.SampleLevel(sol_linear_clamp_sampler,uv+x.yx,0);
    r+=_GeoPhoto.SampleLevel(sol_linear_clamp_sampler,uv-x.yx,0);
    float3 mean=r.rgb/max(.66,r.a);
    float3 grey=float3(.23,.62,.15);
    float contrast=log2((.072+dot(central,grey))/(.072+dot(mean,grey)));
    return clamp(contrast,-.92,.9)*smoothstep(1.7,3.85,r.a)*SolFall(42,137,pixel);
}
GeoLand GeoLandAt(float3 p,float range,float pixel){
    float3 direction=GeoAt(p.xz);
    float2 uv=GeoUV(direction);
    float3 cube=GeoCube(direction);
    float4 color=_GeoColor.SampleLevel(sol_linear_repeat_sampler,uv,0);
    float4 fields=_GeoBase.SampleLevel(sol_linear_repeat_sampler,uv,0);
    // In the Earth cache ice and canopy share a signed field. Preserve
    // plain ice in the global map and remap it before mixing resolutions.
    if(SolBody==0)fields.a=(128+127*fields.a)/255;
    GeoPage med=GeoFind(cube,true);
    GeoPage fine=GeoFind(cube,false);
    med.weight*=SolFall(130000,340000,range);
    fine.weight*=SolFall(55000,126000,range);
    if(med.weight>0){
        fields=lerp(fields,GeoField(med),med.weight);
        if(SolBody==0) {
            float3 rgb=_GeoPages.SampleLevel(sol_linear_clamp_sampler,float3(med.uv,med.layer+60),0).rgb;
            color.rgb=lerp(color.rgb,rgb*(rgb*(rgb*.305306+.682171)+.012523),med.weight);
        }
    }
    float ridge=0;
    float3 slopes=0;
    [branch] if(fine.weight>0){
        float4 center=GeoField(fine);
        fields=lerp(fields,center,fine.weight);
        if(SolTier>=1) {
            float2 grade;
            ridge=GeoRelief(fine,cube,direction,GeoHeight(center.rg),pixel,grade)*fine.weight;
            slopes=float3(grade,fine.weight);
        }
    }
    float measured=0,localCover=0,rock=0;
    [branch] if(SolBody==1 && _GeoFeatures.z>.5 && fine.weight>0){
        float red=GeoViking(fine);
        float valid=smoothstep(.012,.07,red);
        // Restrict the existing lighting in the mosaic to contrast. The
        // terrain, normal, ice and physics always come from MOLA and CTX.
        float contrast=clamp(red-121./255,-.32,.32);
        float w=fine.weight*SolFall(114,332,pixel)*valid*(1-.79*fields.a);
        float3 gain=exp2(float3(2.74,3.24,3.41)*contrast);
        color.rgb*=lerp(1,gain,w);
    }
    [branch] if(SolBody==0 && _GeoAxisZ.w>0 && range<66000){
        float2 at;
        float fade=GeoWindow(direction,at)*SolFall(38000,66000,range);
        localCover=GeoCoverage(at,fade,fields.ba);
        [branch] if(fade>0 && _GeoFeatures.y>.5){
            float4 photo=_GeoPhoto.SampleLevel(sol_linear_clamp_sampler,at,0);
            // The optical composite has a validity band. Snow and areas
            // without a reliable median keep their previous map and material.
            measured=fade*smoothstep(.54,.985,photo.a);
            float3 tint=clamp(photo.rgb/max(.21,photo.a),.008,.92);
            color.rgb=lerp(color.rgb,tint,.91*measured);
            [branch] if(SolTier>=1 && measured>0 && pixel<137)
                rock=GeoOutcrop(at,tint,pixel)*measured;
        }
    }
    float latitude=abs(direction.y);
    float snowline=5530-4330*pow(latitude,2.82);
    float jitter=GeoNoise(direction*(GeoRadius*.0018))*105+GeoNoise(direction*(GeoRadius*.019))*23;
    float snow=smoothstep(snowline-350,snowline+270,p.y+jitter);
    float water=0,tree=0,dust=0,ice=fields.a;
    GeoLand m;
    m.shore=0;
    m.riparian=0;
    m.glacier=0;
    if(SolBody==0){
        float grain=GeoNoise(direction*(GeoRadius*.022))*.027*SolFall(4,45,pixel);
        // Keep measured water and dry cells. Only jitter the unresolved
        // transition, in planet-fixed metres. Filter every octave before
        // it falls below a pixel so a fly-by cannot boil the waterline.
        float shore=1-abs(2*fields.b-1);
        [branch] if(shore>0 && localCover<1 && pixel<390) {
            float bend=GeoNoise(direction*(GeoRadius*.00351));
            float channel=GeoNoise(direction*(GeoRadius*.011));
            grain+=(1-localCover)*shore*(.111*bend+.052*channel)*SolFall(44,390,pixel);
        }
        m.shore=shore*SolFall(44,217,pixel);
        [branch] if(m.shore>0 && pixel<31){
            float3 bank=GeoMaterialPoint(float3(p.x,0,p.z))/128;
            float bar=GeoRipples(bank,float3(-6,5,1),float3(4,0,7),.64).x*WsBand(pixel,16);
            float silt=GeoRipples(bank,float3(22,-9,9),float3(3,-7,-20),.43*bar).x*WsBand(pixel,5.2);
            float gravel=GeoRipples(bank,float3(52,83,-51),float3(-43,-12,-73),.71*silt).x*WsBand(pixel,1.1);
            grain+=shore*(.202*bar+.118*silt+.078*gravel)*lerp(.59,1,localCover);
        }
        float penumbra=lerp(.249,.098,localCover*SolFall(1.6,24,pixel));
        water=smoothstep(.494-penumbra,.494+penumbra,fields.b+grain);
        ice=saturate((fields.a*255-128)/127);
        // Separate long-lived mapped ice from the altitude-based snow
        // layer. A dusting on a rock does not turn that rock into glass.
        m.glacier=max(ice,.73*smoothstep(.983,.9996,latitude));
        float bare=saturate(1-smoothstep(.165,.51,min(color.r,color.b)));
        float seasonal=snow*(1-localCover*(.58+.29*bare))*(1-water);
        ice=max(ice,max(seasonal,.98*smoothstep(.983,.9996,latitude)));
        float green=color.g-color.r*.825;
        float habitat=saturate(1-fields.a*(255./128.));
        float canopy=habitat*lerp(.78,1.06,saturate((green+.006)*22));
        float rainforest=1-smoothstep(.28,.57,latitude);
        float gravel=smoothstep(.02,.14,color.r-color.g);
        tree=canopy*SolFall(snowline-1430,snowline-210,p.y)*(1-ice)*(1-water);
        tree=saturate(tree*(1+.23*rainforest));
        dust=gravel*(1-ice);
    }
    m.rock=rock;
    m.occluder=0;
    m.water=water;m.ice=ice;m.tree=tree;m.dust=dust;m.regional=measured;m.ridge=ridge;m.slopes=slopes;
    m.tint=GeoSurfaceTint(color.rgb,direction.y,SolBody==0?0:p.y,0,0);
    return m;
}

void GeoBankCover(inout GeoLand m,float3 p,float3 n,float pixel) {
    [branch] if(SolBody==0 && m.water>.05 && n.y<.924 && _GeoFeatures.x>.5 && pixel<35) {
        m.riparian=GeoBankCanopy(GeoAt(p.xz),n,p.y,m.water,m.ice)*SolFall(9,35,pixel);
    }
}

// Phase is evaluated in metres, with integral harmonics of the 16 km
// material period. The visual sea surface is separate from the static
// reference elevation. The four displacements are bounded below 0.42 m.
// Use the deep-water dispersion of the reference wavelengths. Keep the
// angular speeds fixed, even if the viewer has been moving for hours.
float3 SeaSwell(float3 p,float pixel) {
    const float unit=SolTau/16384;
    const float3 a=float3(369,127,-259),b=float3(-227,704,104);
    const float3 c=float3(910,-239,571),d=float3(-953,1245,-631);
    float3 r=_SolF[61].xyz;
    float4 ka=float4(dot(r,a),dot(r,b),dot(r,c),dot(r,d));
    float4 k=sqrt(max(0,float4(dot(a,a),dot(b,b),dot(c,c),dot(d,d))-ka*ka))*unit;
    float3 worldPoint=GeoMaterialPoint(float3(p.x,0,p.z));
    float3 q=worldPoint*unit;
    float2 bend;
    float time=SolTime*lerp(.29,1,SolMotion);
    bend.x=GeoRipples(worldPoint/128,float3(1,1,-1),float3(-1,0,-1),time*.020).x;
    bend.y=GeoRipples(worldPoint/128,float3(1,-2,2),float3(2,2,1),-.039*time).x;
    float4 phase=float4(dot(a,q),dot(b,q),dot(c,q),dot(d,q));
    phase+=float4(bend.x*1.78,bend.y*1.07,-bend.x*2.45+1.18*bend.y,bend.y*1.55);
    float4 amp=float4(.173,.111,.057,.035)*smoothstep(.023,.091,k);
    amp*=float4(WsBand(pixel,35),WsBand(pixel,22),WsBand(pixel,15),WsBand(pixel,9.8));
    float4 s,t;
    sincos(phase-float4(1.331,1.676,2.034,2.524)*time+float4(0,1.82,3.86,.3),s,t);
    float4 steep=amp*t*(1+.21*s)*unit;
    float3 g=steep.x*a+steep.y*b+steep.z*c+steep.w*d;
    return float3(dot(amp,s+.105*(s*s-.5)),dot(g,_SolF[60].xyz),dot(g,_SolF[62].xyz));
}

float SeaVertex(float3 relative){
    float range=length(relative.xz);
    float altitude=relative.y+GeoDatum;
    if(SolBody!=0 || SolEye.y>=145 || range>=224 || abs(altitude)>=.74)return 0;
    float2 xz=SolEye.xz+relative.xz;
    float3 d=GeoAt(xz);
    GeoPage pg=GeoFind(GeoCube(d),false);
    if(pg.weight<=0)return 0;
    float2 mask=GeoField(pg).ba;
    float2 uv;
    float w=GeoWindow(d,uv);
    GeoCoverage(uv,w,mask);
    float weight=smoothstep(.58,.94,mask.x)*pg.weight*SolFall(.98,.993,abs(d.y));
    weight*=SolFall(.08,.74,abs(altitude))*SolFall(75,145,SolEye.y)*SolFall(104,224,range);
    if(weight<=0)return 0;
    float3 wave=SeaSwell(float3(xz.x,0,xz.y),0);
    return wave.x*weight;
}

// Project each rippled band into the east-north surface basis. Several
// independent wave trains keep the capillary relief two-dimensional even
// where one of the planet-fixed planes is tangent to the camera ray.
float3 SeaChop(float3 q,float3 a,float3 b,float2 wind) {
    float3 rip=GeoRipples(q,a,b,wind);
    float3 g=normalize(a)*rip.y+normalize(b)*rip.z;
    return float3(rip.x,dot(g,_SolF[60].xyz),dot(g,_SolF[62].xyz));
}

// Filter the signed metre values in floating point, including all five
// lighting taps. Fixed-point hardware interpolation can otherwise turn a
// gentle coastal gradient into a staircase in the water mask.
float GeoSurveyMeters(float2 uv) {
    float2 pt=uv*_GeoAxisY.w-.5;
    float2 t=frac(pt);
    float4 h=_GeoSurvey.GatherRed(sol_linear_clamp_sampler,(floor(pt)+1)/_GeoAxisY.w)*65535-16384;
    return lerp(lerp(h.w,h.z,t.x),lerp(h.x,h.y,t.x),t.y);
}

// The two close light maps cover 900 and 6,200 metres. Estimate soft
// distant occlusion on the independent, fixed survey grid. Work in the
// survey's own tangent frame so a change of camera chart cannot move it.
// Short baselines avoid crossing the feathered edge of the real measurements.
float GeoHorizon(float2 uv,float height,float width) {
    float3 light=GeoWorld(SolSun);
    float z=dot(light,_GeoAxisZ.xyz);
    float2 direct=float2(dot(light,_GeoAxisX.xyz),-dot(light,_GeoAxisY.xyz));
    float h=rcp(max(.05,length(direct)));
    float2 shift=direct*h/(_GeoAxisY.w*_GeoAxisX.w);
    float rise=z*h;
    float4 reach=float4(147,414,1160,3220);
    float4 ridge=float4(GeoSurveyMeters(uv+shift*reach.x),GeoSurveyMeters(uv+shift*reach.y),
                       GeoSurveyMeters(uv+shift*reach.z),GeoSurveyMeters(uv+shift*reach.w));
    float4 diff=(ridge-height-3.1)/reach-rise-(.5/GeoRadius)*reach;
    float4 occult=smoothstep(-.026,.093,diff);
    occult.xy*=float2(SolFall(52,172,width),SolFall(140,495,width));
    return max(max(occult.x,occult.y),max(occult.z,occult.w))*
           smoothstep(-.02,.095,z)*SolFall(.89,.995,z);
}

// The high-resolution DEM remains visible in lighting beyond the last
// geometric cell that can afford one vertex per survey sample. Differences
// use the true regional metres per sample and a footprint-limited baseline.
float3 GeoSurveyNormal(float3 n,float2 horizontal,float distance,float pixel,inout GeoLand land) {
    [branch] if(_GeoAxisZ.w>0 && distance<48000){
        float3 d=GeoAt(horizontal);
        float up=dot(_GeoAxisZ.xyz,d);
        [branch] if(up>.99970) {
            float2 xy=float2(dot(d,_GeoAxisX.xyz),-dot(d,_GeoAxisY.xyz))*(GeoRadius/(up*_GeoAxisX.w));
            float edge=2*max(abs(xy.x),abs(xy.y))/_GeoAxisY.w;
            [branch] if(edge<.94){
                float2 uv=.5+xy/_GeoAxisY.w;
                float halfWidth=clamp(.56+pixel/_GeoAxisX.w,.6,4.5);
                float2 s=float2(halfWidth/_GeoAxisY.w,0);
                float left=GeoSurveyMeters(uv-s.xy);
                float right=GeoSurveyMeters(uv+s.xy);
                float top=GeoSurveyMeters(uv-s.yx);
                float bottom=GeoSurveyMeters(uv+s.yx);
                float east=right-left;
                float south=bottom-top;
                float3 delta=(east*_GeoAxisX.xyz-south*_GeoAxisY.xyz)*(1/(2*halfWidth*_GeoAxisX.w));
                float3 measured=normalize(float3(-dot(delta,_SolF[60].xyz),1,-dot(delta,_SolF[62].xyz)));
                float w=_GeoAxisZ.w*SolFall(.68,.94,edge)*SolFall(29500,48000,distance);
                float centre=GeoSurveyMeters(uv);
                float convex=centre-.25*(left+right+top+bottom);
                float horizon=SolTier<2?0:w*smoothstep(3320,6590,distance)*
                              SolFall(.64,.86,edge)*smoothstep(.01,.16,SolSun.y);
                [branch] if(horizon>0)
                    land.occluder=horizon*GeoHorizon(uv,centre,pixel);
                land.ridge=lerp(land.ridge,.51*land.ridge+.49*clamp(.117*convex/halfWidth,-1,1),w);
                // In a glacier foreland part of a steep, debris-covered
                // slope can be classified as water. Treat it as damp ground
                // instead of reflecting the sky across a sloping wall.
                float steep=smoothstep(.032,.123,length(delta));
                // A centred difference includes the cliff beside a flat
                // river. Trust the actual mesh where it has resolved the bed.
                float face=max(SolFall(.973,.9998,n.y),smoothstep(280,1850,distance));
                float dry=w*.90*steep*smoothstep(1,13,abs(centre))*face;
                land.shore=max(land.shore,land.water*dry*SolFall(.17,.43,length(delta)));
                land.water*=1-dry;
                n=normalize(lerp(n,measured,w*lerp(.16,.94,smoothstep(140,3010,distance))));
            }
        }
    }
    return n;
}

#include "GeoStrata.hlsl"

float3 GeoWater(float3 p,float3 v,float pixel,float visibility,float sea,GeoLand land,float range) {
    float3 fixedPoint=GeoMaterialPoint(float3(p.x,p.y*(1-sea),p.z));
    // Avoid firing a chain of subpixel mirror highlights along a nearly
    // horizontal ray. Filter by the geometric mean of the projected axes.
    float transverse=range*SolLens().y*SolInv.y*2;
    float width=sqrt(max(.000001,transverse*clamp(pixel,transverse,transverse*72)));
    float3 q=fixedPoint/128;
    float waterTime=SolTime*lerp(.29,1,SolMotion);
    float2 wind=float2(.167,.192)*waterTime;
    float3 a=SeaChop(q,float3(3,-1,3),float3(6,6,-4),wind*.58);
    float3 b=SeaChop(q,float3(-6,23,12),float3(-53,3,-32),a.x*.44-wind);
    float3 swell=0;
    [branch] if(range<354)swell=SeaSwell(p,width)*SolFall(110,354,range);
    // Transport three independently filtered bands of microfacets across
    // the tangent plane. All periods divide the sector wrap. No latitude
    // or camera heading can project every band into parallel lines.
    float3 weights=_SolF[61].xyz;
    weights*=weights;
    weights=weights*weights+.003;
    weights*=rcp(dot(weights,1));
    float3 drift=float3(.81,-.24,.55)*waterTime;
    GeoBand longChop=GeoLayer((fixedPoint+drift*1.4)/2048,weights,width/2048);
    GeoBand middle=GeoLayer((fixedPoint.zxy-.71*drift+longChop.value*1.7)/128,weights.zxy,width/128);
    float3 g=.27*longChop.gradient+.33*middle.gradient.yzx;
    float lace=0;
    [branch] if(width<.58){
        GeoBand tiny=GeoLayer((fixedPoint.yzx+drift*.23+middle.value*.14)/8,weights.yzx,width/8);
        float k=SolFall(.16,.58,width);
        g+=.305*tiny.gradient.zxy*k;
        lace=k*tiny.value;
    }
    float2 slope=float2(dot(g,_SolF[60].xyz),dot(g,_SolF[62].xyz));
    slope+=.014*a.yz*WsBand(width,22)+.018*b.yz*WsBand(width,4.2);
    float4 waves=SolWaveTrains(fixedPoint,_SolF[60].xyz,_SolF[62].xyz,
                                  float2(a.x,b.x),waterTime,width);
    float weather=_SolF[64].w==2?1.31:(_SolF[64].w==1?.78:1);
    float bank=max(SolFall(.65,1,land.water),land.shore);
    // A slowly varying flow breaks the river into alternating smooth
    // and rippled areas. The cross-flow dies away at a sheltered bank.
    float river=(1-sea)*WsBand(width,5.7);
    float eddy=smoothstep(-.39,.53,.75*a.x+.61*b.x+1.38*longChop.value);
    float agitation=river*(.18+.82*eddy)*(1-.63*bank);
    float riffle=0;
    [branch] if(SolTier>0 && width<.53) {
        // Short packets shear across the longer gravity waves. Modulate
        // their strength with the eddy field, not a camera-facing pattern.
        // The metre-sized period resolves close to a bank and in open sea.
        float2 advect=wind*float2(3.1,-3.7)+
                      float2(.27*b.x+.123*a.x,.31*a.x+.146*b.x);
        float3 crossing=SeaChop(q,float3(118,-123,61),float3(-69,42,129),advect);
        float strength=SolFall(.125,.53,width)*(.44+.72*eddy+.41*agitation);
        slope+=crossing.yz*(.0231*strength);
        riffle=crossing.x*strength;
    }
    slope+=float2(b.z,-b.y)*(.023*agitation);
    slope=(slope+waves.xy*(1.12+.49*agitation))*(.654+.36*sea)*weather*(1-.29*bank*(1-sea));
    slope+=swell.yz*(.106+.902*sea);
    slope*=lerp(.087,1,smoothstep(.006,.096,abs(v.y)));
    float3 n=normalize(float3(-slope.x,1,-slope.y));
    float3 reflected=reflect(-v,n);
    reflected.y=abs(reflected.y);
    float3 mirror=SolWaterDome(v,reflected,range);
    float shelter=0;
    float reflectivity=_SolF[64].z*SolFall(1.65,9.5,abs(_SolF[64].y-p.y));
    reflectivity*=SolFall(1410,4870,range);
    [branch] if(reflectivity>.001 && SolTier>=2) {
        float4 measured=SolBankMirror(v,reflected,range,width,mirror);
        mirror=lerp(mirror,measured.rgb,reflectivity);
        shelter=reflectivity*measured.a;
    }
    float index=lerp(1.333,1.339,sea);
    float4 path=SolThrough(v,n,index);
    float suspended=saturate(.307+.51*longChop.value+.19*middle.value+.32*bank+.083*agitation);
    float3 inland=lerp(float3(.014,.053,.057),float3(.052,.083,.058),suspended);
    float3 pigment=lerp(inland,float3(.002,.037,.078),sea);
    // Coastal hue follows the measured green contribution in the map.
    // This is a colour cue only. We have no bathymetric floor.
    float turquoise=smoothstep(.041,.165,land.tint.g-.37*land.tint.r);
    float shoal=saturate(.76*turquoise+.36*bank)*sea;
    pigment=lerp(pigment,float3(.014,.248,.217),shoal);
    float riparian=bank*(1-sea)*saturate(.83+.62*middle.value+.29*lace);
    pigment=lerp(pigment,float3(.101,.129,.071),riparian);
    float crest=smoothstep(.092,.31,swell.x-.038*a.x+.12*middle.value+.058*waves.z);
    pigment*=1+sea*(.24*crest+.14*longChop.value+.09*middle.value);
    float back=pow(saturate(dot(SolSun,-v)),5);
    // A close, high bank blocks a portion of diffuse illumination.
    // Its side in the mirror comes from the actual reflected wall.
    float tilt=dot(n,SolSun)-SolSun.y;
    float3 scatter=pigment*(SolAmbient*(1-.48*shelter)+.3*SolKey*visibility*(1-.28*shelter));
    // Under diffuse illumination, short facets alternate between sky and
    // shaded bank. Filter the extra contrast alongside the short slopes.
    float micro=.31*riffle+.21*waves.z+.45*lace;
    float toward=saturate(.5-.5*dot(v.xz,slope)*9);
    float rippleLight=(.35+.65*eddy)*(.96*micro+.41*(toward-.5));
    scatter*=clamp(1+river*(rippleLight+.71*tilt)+sea*.39*micro,.59,1.55);
    scatter+=float3(.015,.111,.136)*sea*(.12+.88*back)*crest*SolKey*visibility;
    // Derive an optical depth near the measured shore. The archive has
    // no underwater DEM. Only these shallow regions get a reconstructed
    // bottom. Far from shore, water-leaving light dominates transmission.
    float shallow=max(bank,shoal*.86)*SolFall(1.57,12,width);
    [branch] if(shallow>.002 && SolTier>0) {
        float depth=lerp(7.3,.35,smoothstep(.04,.96,shallow));
        float travel=depth/max(.26,-path.y);
        float3 bedPoint=fixedPoint+GeoWorld(path.xyz)*travel;
        float lod=clamp(log2(max(.25,width*96/32)),0,5);
        float4 floorRock=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,bedPoint/32+.411,lod);
        float3 bed=lerp(float3(.126,.113,.073),float3(.39,.37,.29),floorRock.b);
        float3 attenuation=lerp(float3(.86,.61,.69),float3(.51,.172,.128),sea);
        float3 transmission=exp(-attenuation*travel);
        float pool=1+.28*(floorRock.g-.52)+.19*waves.z*SolFall(1.24,5,depth);
        float3 returnLight=bed*pool*(SolAmbient*.61+.252*SolKey*visibility*saturate(SolSun.y));
        scatter=lerp(scatter,returnLight,transmission*shallow);
    }
    float variance=lerp(.00167,.00291,sea)+.0039*waves.w+.013*smoothstep(.37,6.1,width);
    float glitter=SolGlint(n,v,SolSun,index,variance*weather);
    float white=smoothstep(.72,1.14,.92*lace+.84*middle.value+crest*.48+.14*waves.z+.189*riffle);
    float wash=smoothstep(.43,.91,bank)*smoothstep(.04,.72,waves.z+.432*b.x+.28*a.x);
    float foam=sea*saturate(.49*white+.62*wash)*WsBand(width,1.9)*SolFall(135,334,range);
    float3 foamTint=float3(.61,.74,.76)*(SolAmbient+.24*SolKey*visibility);
    float3 lit=lerp(scatter,mirror,path.w)+SolKey*(glitter*visibility);
    return lerp(lit,foamTint,foam);
}

struct GeoWeathering {float3 normal; float shade; float ledge; float vein; float flake; float grain; float cavity;};
GeoWeathering GeoWeather(float3 p,float3 n,float footprint,float range,float water) {
    float3 absP=GeoMaterialPoint(p);
    float3 weights=GeoWorld(n);
    weights=weights*weights;
    weights=weights*weights+.00036;
    weights*=rcp(dot(weights,1));
    float span=max(.001,min(footprint,2.4*range*SolLens().y*SolInv.y));
    // Displace the periodic strata with an independent long wavelength
    // field on the sphere. This breaks up the grid on smooth polar ice.
    // Keep the warp fixed to geography through all movement and LOD changes.
    float3 where=GeoAt(p.xz)*GeoRadius;
    float2 drift=float2(GeoNoise(where/3150),GeoNoise(where.zxy/1860));
    float3 distortion=drift.x*float3(1142,744,-851)+drift.y*float3(487,-731,640);
    float3 q=absP+distortion;
    GeoBand a=GeoLayer(q/4096,weights,span/4096);
    // Affine rotations keep the gradient in a common, globe-fixed frame.
    q=absP+.179*distortion+a.value*26;
    GeoBand b=GeoLayer(q.zxy/512+.29,weights.zxy,span/512);
    float3 slope=a.gradient*.46+b.gradient.yzx*.71;
    float chips=0, grit=0, occlusion=a.occlusion*.29+b.occlusion*.35;
    [branch] if(span<12) {
        GeoBand c=GeoLayer((absP.yzx+b.value*2.4)/64+.57,weights.yzx,span/64);
        float k=SolFall(3.4,12,span);
        slope+=c.gradient.zxy*(.82*k);
        chips+=c.value*k;
        occlusion+=c.occlusion*k*.48;
    }
    [branch] if(SolTier>=1 && span<1.33) {
        GeoBand d=GeoLayer((absP+chips*.23)/8+.72,weights,span/8);
        float k=SolFall(.245,1.33,span);
        slope+=d.gradient*.67*k;
        grit+=d.value*k;
        occlusion+=d.occlusion*k*.42;
    }
    [branch] if(SolTier>=2 && span<.19) {
        GeoBand e=GeoLayer(absP.zxy+grit*.042,weights.zxy,span);
        float k=SolFall(.035,.19,span);
        slope+=e.gradient.yzx*.62*k;
        grit+=e.value*k;
        occlusion+=e.occlusion*k*.36;
    }
    float3 gradient=float3(dot(slope,_SolF[60].xyz),dot(slope,_SolF[61].xyz),dot(slope,_SolF[62].xyz));
    float scale=SolFall(43000,107000,range)*(1-water);
    float high=smoothstep(580,3140,p.y);
    float cliff=SolFall(.58,.98,n.y);
    float strength=SolBody==1?.51+.36*cliff:.33+.47*max(high,cliff);
    float ridge=.74*a.value+.40*b.value+.115*drift.x-.060*drift.y;
    // Minor bedding follows displaced local seams. It does not set the
    // overall albedo of a cliff or impose elevation contours on snow.
    float layer=p.y*.105+ridge*5.61+2.23*b.value+a.occlusion*1.7;
    float fadeBed=cliff*(1-.79*high);
    // Layered deposits erode into interrupted terraces on canyon walls.
    // The long drift is periodic in geocentric metres. Distort the smaller
    // lenses by the coarser strata and remove the subpixel harmonics.
    if(SolBody==1) {
        float tilt=dot(absP,float3(11,-7,3))*(SolTau/16384);
        float beds=p.y*.0419+tilt+4.65*ridge+2.6*b.value;
        float shelf=(.75*sin(beds)+.37*sin(1.9*p.y*.0419+2*tilt+8*ridge+1.75))*
                    WsBand(span,76);
        float ledges=SolFall(.71,.994,n.y);
        float breaks=saturate(.60-1.92*a.value+1.38*b.value);
        float edge=shelf*ledges*breaks;
        ridge+=.22*edge;
        gradient.y-=.17*edge;
        layer=p.y*.185+3*tilt+ridge*8.5+a.occlusion*4.8+2.63*sin(tilt+1.32*p.y*.0419+4*b.value);
        fadeBed=ledges*(.12+.87*breaks);
    }
    float bed=fadeBed*(sin(layer)*WsBand(span,24)+.43*sin(layer*4+a.value)*WsBand(span,7));
    if(SolBody==1) {
        ridge+=.184*bed;
        gradient.y-=.19*bed;
    }
    // Platy bed faces and cross-cutting joints. The planes are fixed
    // in the rock. Give individual seams a finite width and suppress
    // their relief when the footprint grows wider than the exposed lip.
    float split=0;
    [branch] if(cliff>.005 && span<2.8 && SolTier>0) {
        const float3 dip=float3(6,-3,8);
        float3 u=frac(absP/128+.5)-.5;
        float joint=dot(u,dip)+.16*b.value+.38*a.value+.087*chips;
        float contact=layer*.27+.087*chips+.43*b.value+.17*ridge;
        float2 seam=frac(float2(joint,contact)+.5)-.5;
        float2 width=float2(.027,.022)+min(span,2.6)*float2(.057,.066);
        float2 fade=float2(SolFall(.19,1.26,span),SolFall(.32,2.8,span))*cliff;
        float2 edge=fade*(1-smoothstep(0,1,abs(seam)/width));
        float2 remain=saturate(.57+float2(1.71,-1.81)*ridge+float2(1.44,.91)*chips+.87*b.value);
        float2 groove=edge*remain;
        split=max(groove.x,groove.y);
        float2 facet=groove*clamp(seam*3/width,-1,1);
        float3 axis=normalize(dip);
        float3 cut=float3(dot(axis,_SolF[60].xyz),dot(axis,_SolF[61].xyz),dot(axis,_SolF[62].xyz));
        gradient+=.53*facet.x*cut+float3(0,.81*facet.y,0);
        occlusion-=.46*split;
    }
    if(SolBody==0) {
        float lip=bed*(.32+.68*saturate(.66+.85*a.value-1.15*b.value));
        gradient.y-=.185*lip;
        ridge+=.119*lip;
    }
    GeoWeathering w;
    w.normal=WsPerturb(n,gradient*strength*scale);
    w.cavity=saturate(.926+occlusion*.47);
    w.shade=1+scale*(.55*ridge+.19*chips+.16*grit+.054*bed-.23*split);
    w.flake=b.value+.56*chips;
    w.grain=grit;
    w.vein=.117*bed+.91*ridge+.22*chips;
    w.ledge=smoothstep(.42,.855,.44*n.y+.56*w.normal.y+.22*ridge+.16*b.value+.19*chips+.13*grit);
    return w;
}

// Wind works the sand on the slopes of the measured dunes. Add small
// asymmetric crests only in the material. Their normal, saturation and
// contrast disappear together once the footprint can no longer resolve them.
float2 GeoEolian(float3 q,float pixel,float vein) {
    float b=GeoRipples(q,float3(2,-1,1),float3(2,1,0),0).x;
    float r=GeoRipples(q,float3(5,-3,1),float3(0,-2,7),.34*b).x;
    float frequency=SolTau*dot(q,float3(218,-83,-61))/128;
    float k=frequency+5.65*b+1.32*r+.77*vein;
    float c=sin(k)+.32*sin(2*k+.35)*WsBand(pixel,25);
    float crest=cos(k)+.65*cos(2*k+.35)*WsBand(pixel,25);
    float brush=smoothstep(-.74,.57,b+.58*r);
    float shelter=SolFall(.05,.98,abs(r));
    return float2(c,crest)*(.36+.64*brush)*shelter*WsBand(pixel,52);
}

// The regional canopy channel is a projected area fraction. A steep
// slope may still carry patches of woodland on its ledges. Resolve groups
// first, then individual crowns and their sunward side. The same function
// colours the mirrored bank, without a second forest buffer or geometry.
float4 GeoBankWoods(GeoLand land,float3 anchor,float grade,float ledge,float width) {
    float habitat=max(land.tree*(1-land.water),land.riparian)*(1-land.ice)*SolFall(19,53,width);
    float4 woods=0;
    [branch] if(habitat>.003 && grade>.072) {
        float lod=log2(max(.002,width*96));
        float4 stand=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
            anchor/256+.371,clamp(lod-8,0,5));
        float slope=grade+.12*ledge+.17*(stand.r-.43)+.156*(stand.a-.53);
        float rooting=smoothstep(.171,.526,slope);
        float cover=.671+.92*(stand.g-.47)+.89*(stand.b-.43)+.398*(stand.a-.53);
        float clumps=.53,grain=0,shade=0;
        [branch] if(width<7.5 && rooting>.003) {
            float k=SolFall(1.73,7.5,width);
            float3 pos=anchor/64+.078*(stand.gbr-.5);
            float4 crown=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,pos,clamp(lod-6,0,5));
            // R and G in the volume are distances from coarse and small
            // crown centres. Expose the limestone between the clusters.
            float radius=.694*crown.r+.401*crown.g+.113*(crown.a-.48);
            float layer=smoothstep(.257,.834,radius)-.5;
            shade=.316*k*SolFall(.246,.57,radius);
            cover+=k*layer*.91;
            clumps+=k*layer;
            [branch] if(SolTier>0 && width<2.57) {
                float3 raised=pos+GeoWorld(SolSun)*.0332;
                float4 neighbour=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,raised,clamp(lod-6,0,5));
                float light=dot(crown.rg-neighbour.rg,float2(1.14,.764));
                float noon=smoothstep(-.09,.22,SolSun.y)*SolFall(.77,2.57,width);
                clumps+=.98*light*noon;
                shade+=.43*smoothstep(.059,.453,-light)*noon;
            }
            [branch] if(SolTier>1 && width<.69) {
                float4 bough=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
                    anchor/8+.081*crown.gbr,clamp(lod-3,0,5));
                grain=dot(bough-.47,float4(.51,.29,.11,.42))*SolFall(.129,.69,width);
                cover+=grain*.643;
            }
        }
        float warmth=saturate(.344+1.24*(stand.g-.44)+.63*grain-.49*shade);
        float3 green=lerp(float3(.024,.061,.029),float3(.109,.168,.039),warmth);
        // Only trust optical colour to tint the stand where its cover and
        // the elevation agree. Wet cliff imagery often contains dark water.
        green=lerp(green,clamp(land.tint,.014,.21),.119*(1-land.riparian));
        green*=clamp(.459+1.33*clumps+.91*grain,.321,1.78);
        green*=1-shade*float3(.96,.91,.58);
        float leaf=smoothstep(.143,.642,cover+.39*(slope-.51));
        woods=float4(green,saturate(habitat*rooting*leaf));
    }
    return woods;
}

float3 GeoRockMaterial(GeoLand m,float3 p,float3 n,float3 v,float pixel,float direct,GeoWeathering w) {
    float steep=1-smoothstep(.635,.942,n.y);
    float3 lit=direct*SolKey;
    float grit=w.grain;
    float3 snow=float3(.731,.794,.875)*(.97+.126*w.flake+.11*grit);
    float3 base=0;
    float rough=.82;
    float ice=0;
    [branch] if(SolBody==1) {
        // A mix of wind-polished basalt, dust mantles and exposed ledges.
        float bright=saturate(1.97*m.tint.r-.278+.16*w.vein+.14*w.flake+.060*m.ridge);
        float3 basalt=lerp(float3(.043,.041,.046),float3(.392,.203,.122),bright);
        float3 drift=lerp(float3(.271,.128,.084),float3(.729,.424,.223),bright);
        drift=lerp(drift,m.tint,.38);
        float layering=.89+.417*w.vein+.33*w.flake+.18*grit;
        // Long, inclined beds break into short shelves where wind cuts
        // a sand-covered slope. Keep the metre-scale seams directional
        // across individual rocks rather than outlining the noise cells.
        [branch] if(SolTier>0 && pixel<6 && n.y<.991) {
            float3 axis=float3(9,-7,8);
            float3 material=GeoMaterialPoint(p);
            float crossBed=dot(frac(material/128),axis);
            float wave=(crossBed+.724*p.y+.879*w.flake+.221*grit)*SolTau;
            float2 crests=sin(float2(wave,.331*p.y+crossBed*SolTau+5.1*w.vein));
            float incline=SolFall(.882,.991,n.y);
            float broad=crests.y*SolFall(1.27,6,pixel);
            float fine=crests.x*SolFall(.173,.557,pixel);
            float bands=incline*(.62*broad+.38*fine);
            layering*=1+.236*bands;
            n=WsPerturb(n,float3(-.031,.181,.029)*bands);
        }
        float ash=smoothstep(.048,.317,w.vein+.22*w.flake-.064*m.ridge);
        basalt=lerp(basalt,basalt*float3(1.21,1.29,1.31)+float3(.009,.008,.006),ash);
        drift*=1+.165*w.vein+.12*w.flake;
        float scree=SolFall(.891,.997,n.y);
        float stony=saturate(steep*1.14+.15+.34*scree+.39*w.flake-.34*w.vein-.15*grit+.07*m.ridge);
        float ripple=0;
        [branch] if(pixel<1.61 && stony<.999) {
            float3 bed=GeoMaterialPoint(p);
            float3 q=bed/128;
            float bend=GeoRipples(q,float3(3,-2,1),float3(-2,4,3),.81).x;
            float fine=GeoRipples(q,float3(7,8,-5),float3(-6,4,11),.62*bend).x;
            float field=smoothstep(-.57,.44,bend-.53*fine+1.21*w.flake);
            float exposure=(.34+.66*field)*(1-stony)*(1-m.ice);
            float2 warp=float2(bend+.68*w.vein+.21*w.flake,fine+.45*grit);
            float3 wind=SolSandRipples(bed,_SolF[60].xyz,_SolF[62].xyz,warp,pixel);
            ripple=wind.z*exposure;
            n=WsPerturb(n,float3(wind.x,0,wind.y)*(1.31*exposure));
            // Dark mobile sand collects between the dust-mantled rocks.
            float pocket=exposure*SolFall(.26,.94,bright+.265*w.vein-.142*fine)*WsBand(pixel,2.2);
            drift=lerp(drift,basalt*float3(.71,.857,.963),.617*pocket);
            float lag=exposure*SolFall(.37,1.61,pixel)*smoothstep(.033,.68,.72*bend-.58*fine-.25*wind.z);
            drift=lerp(drift,float3(.087,.061,.051),.59*lag);
            drift*=1+.129*fine*lag;
            [branch] if(SolTier>0 && pixel<.58) {
                // Fragments left above the shifting sand cast short marks.
                float4 pebbles=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
                    bed/8+.116*grit+.093*w.flake,clamp(log2(max(.5,pixel*12)),0,5));
                float crust=smoothstep(.548,.839,pebbles.g+.19*(pebbles.a-.5)+.16*grit);
                crust*=SolFall(.077,.58,pixel)*(1-.58*exposure);
                float grains=SolFall(.061,.286,pixel)*smoothstep(.603,.88,pebbles.a+.143*grit);
                drift*=1-.391*crust-.23*grains;
                w.cavity*=1-.227*crust-.127*grains;
            }
        }
        base=lerp(drift*(1+.26*ripple+.19*grit),basalt*layering,stony);
        rough=lerp(.89,.665,stony);
        float mantle=smoothstep(-.325,.164,w.vein+.51*w.flake+.19*m.ridge);
        ice=m.ice*(.31+.69*w.ledge)*(.82+.18*mantle);
        snow*=lerp(float3(.74,.81,.91),float3(1.06,1.041,1.08),mantle);
    } else {
        float band=saturate(.55+.31*w.vein+.27*w.flake+.18*grit);
        float3 bedrock=lerp(float3(.048,.054,.064),float3(.247,.215,.191),band);
        float3 cliffs=lerp(bedrock,m.tint*(.83+.21*w.vein),.55*m.dust);
        cliffs=lerp(cliffs,clamp(m.tint*.96,.041,.42),.34*m.regional);
        float3 q=GeoMaterialPoint(p)/128;
        // The old two-plane lookup stretched along a diagonal wherever a
        // projection became nearly tangent to the planet. Sample an existing
        // isotropic, periodic 96^3 volume instead. Integer periods per 16 km
        // sector keep the pattern fixed when the floating origin changes.
        float3 sector=q/128;
        float lod=clamp(log2(max(.5,pixel*(96.*13./16384.))),0,6);
        float3 warp=float3(.041,-.065,.079)*w.vein+.028*w.flake;
        float4 a=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,13*sector+warp,lod)-.5;
        float grove=dot(a,float4(.87,.79,1.64,.72))*WsBand(pixel,245);
        float thicket=0;
        [branch] if(pixel<19 && m.tree>.001){
            float3 local=53*sector.zxy+.22*a.bgr+.083*a.a;
            float k=clamp(log2(max(.5,pixel*(96.*53./16384.))),0,6);
            float4 b=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,local,k)-.5;
            thicket=dot(b,float4(.57,1.17,.34,.72))*WsBand(pixel,26.5);
        }
        float leaves=saturate(.51+.31*grove+.38*thicket+.65*w.flake);
        float3 leaf=lerp(float3(.035,.069,.018),float3(.183,.252,.071),leaves);
        float3 meadow=lerp(m.tint*1.31+float3(.023,.029,.009),leaf,(.74-.22*m.regional)*m.tree);
        meadow*=1+.135*w.vein+.083*grove+.35*thicket*m.tree+.22*w.flake+.31*grit;
        // Sub-pixel tree cover keeps the light floor continuous where
        // individual distant crowns no longer fill the landscape.
        float ambient=lerp(.97,.56+.12*thicket+.07*grove,smoothstep(320,1790,
            length(p-float3(SolEye.x,SolEye.y+GeoDatum,SolEye.z))));
        meadow*=lerp(1,ambient,m.tree);
        float sand=GeoRipples(q,float3(7,5,3),float3(0,1,-2),.21*w.flake).x*WsBand(pixel,13);
        float3 desert=m.tint*float3(1.23,1.052,.872)*(1+.29*w.flake+.21*grit+.12*sand);
        float dry=m.dust*(1-m.tree)*(1-m.water)*smoothstep(.736,.982,n.y);
        [branch] if(dry>.001 && SolTier>=1 && pixel<78){
            float2 ridges=GeoEolian(q,pixel,w.vein);
            float3 wind=normalize(float3(218,-83,-61));
            float2 along=float2(dot(wind,_SolF[60].xyz),dot(wind,_SolF[62].xyz));
            n=normalize(n-float3(along.x,0,along.y)*(.192*ridges.y*dry));
            desert*=exp2(dry*(.247*ridges.x+.175*w.vein));
        }
        meadow=lerp(meadow,desert,m.dust);
        base=lerp(meadow,cliffs,saturate(steep+.24*abs(w.flake)+.86*m.ice));
        float4 canopy=GeoBankWoods(m,q*128,n.y,w.vein+.47*w.flake,pixel);
        float highCover=canopy.a*lerp(.53,1,steep);
        base=lerp(base,canopy.rgb,highCover);
        n=normalize(lerp(n,float3(0,1,0),.397*highCover));
        w.cavity=lerp(w.cavity,.889,highCover);
        w.shade=lerp(w.shade,1,.84*highCover);
        // Exposed limestone ribs cut through tree cover, with darker
        // seams in the lee of the ledges on the surrounding bare rock.
        float stripe=steep*SolFall(.42,5.3,pixel)*(1-highCover);
        float cut=clamp(.43*w.vein+.37*w.flake-.43*(1-w.cavity),-.32,.36);
        float mineral=saturate(.51+1.71*w.vein+.714*w.flake-.286*grit);
        float3 ledge=lerp(float3(.078,.078,.071),float3(.269,.254,.213),mineral);
        float stain=saturate(.47+1.43*w.flake+1.2*w.grain+.46*w.vein);
        // Recover the pale, eroded band on steep banks whose overlaid
        // image depicts water. Water itself never enters this slope mask.
        float worn=steep*m.water*SolFall(7,31,pixel)*(1-m.ice);
        base=lerp(base,ledge*(.82+.27*stain),worn*(1-highCover)*.83);
        base*=1+stripe*cut;
        // Wind-scoured shoulders and rock seams interrupt the snow cover.
        // Only vary the material, never the survey, collision or silhouette.
        float alpine=m.ice*SolFall(.50,.97,n.y);
        float cracks=smoothstep(.03,.26,-.74*w.flake-.45*w.vein-.19*grit-.063*m.ridge);
        float change=alpine*(.43*m.rock-.42*cracks+.24*w.vein);
        ice=saturate(m.ice*(.13+.87*w.ledge)+change);
        float debris=alpine*cracks;
        snow*=lerp(float3(1,1,1),float3(.58,.72,.81),debris);
        snow*=exp2(.45*m.rock+.105*m.ridge+.22*w.vein);
        base*=exp2(.35*m.rock-.23*debris);
        rough=lerp(lerp(.85,.657,steep),.94,highCover);
        // Narrow gravel and exposed silt within the observed wet/dry fringe.
        // Break up the specular response with the same fixed strata as the
        // neighbouring land. This never changes elevation or the pilot.
        float foreshore=saturate(1.58*m.shore+.71*m.water)*(1-m.ice)*smoothstep(.75,.98,n.y);
        float pebble=saturate(.37+.71*thicket+.22*grit+.39*w.flake+.16*sand);
        float3 sediment=lerp(float3(.088,.071,.053),float3(.255,.222,.176),pebble);
        float wet=saturate(.23+.77*m.water+.35*w.vein+.21*grit);
        base=lerp(base,sediment*(1-.55*wet),foreshore);
        rough=lerp(rough,.64-.26*wet,foreshore);
    }
    base=lerp(base,snow,ice);
    float3 normal=normalize(lerp(n,float3(0,1,0),.054*ice));
    float grazing=pow(saturate(1-dot(normal,v)),4);
    float scatter=ice*(.06+.19*grazing);
    float3 indirect=SolAmbient+scatter*float3(.28,.44,.57);
    float3 result=WsBRDF(normal,v,SolSun,max(.002,base),.032,lerp(rough,.57,ice),lit,indirect,w.cavity);
    result=max(0,result)*clamp(w.shade,.43,1.5);
    [branch] if(SolBody==0 && m.glacier>.002 && pixel<14.5) {
        float crust=saturate(.094+.83*ice+.44*w.flake+.17*w.grain);
        float3 polar=normalize(lerp(normal,float3(0,1,0),.082*crust));
        result=SolIceSlab(result,GeoMaterialPoint(p),polar,v,SolSun,lit,SolAmbient,pixel,
                          m.glacier,crust,w.grain+.31*w.flake,1);
    }
    return result;
}

// The range terrace is tangent to the same double-precision pad datum as
// the engineering model. Film runoff channels are integrated offline. Read
// the atlas in linear light and reduce detail by the projected footprint.
Texture2D<float4> _RangeFan;
float _UseRangeFan;
float3 GeoRangeGround(float3 col,float3 local,float pixel)
{
    // Keep a defined passthrough for views without a baked range layer.
    float3 result=col;
    float3 delta=4096*(_SolF[65].xyz-float3(1187.,971.,258.))+
        (_SolF[66].xyz-float3(36.7610808816,1603.9251228040,1389.9705171413));
    [branch] if(_UseRangeFan>=.5 && dot(delta,delta)<=3600.*3600.){
        delta+=GeoWorld(local);
        float2 p=float2(dot(delta,float3(-.2126606693,0,.9771261125)),
            dot(delta,float3(-.6102352607,.7810084381,-.1328109415)));
        float weight=SolFall(870.,1150.,max(abs(p.x),abs(p.y)))*SolFall(2.7,9.4,pixel);
        [branch] if(weight>=.001){
            float mip=max(0.,log2(max(.01,pixel)*1.163));
            float4 alluvium=_RangeFan.SampleLevel(sol_linear_clamp_sampler,.5+p/2304.,mip);
            float3 mineral=lerp(float3(.779,.852,1.021),float3(1.214,1.061,.801),alluvium.g);
            float micro=GeoNoise(float3(p*1.647,47.29))*SolFall(.39,1.47,pixel);
            float3 silt=float3(.021,.023,.030)*(.416+1.35*alluvium.r);
            float3 base=max(col*.964,silt*.552);
            float factor=clamp(.248+1.57*alluvium.r+.273*micro-.154*alluvium.b,.271,1.92);
            float3 rock=base*factor*mineral;
            rock=lerp(rock,silt*float3(1.12,1.03,1.02),alluvium.a*.433);
            result=lerp(col,rock,weight);
        }
    }
    return result;
}
float3 GeoLandColor(float3 relative,float3 n,float3 ray,float distance,float pixel,float visibility) {
    float3 p=relative+float3(SolEye.x,GeoDatum,SolEye.z);
    GeoLand m=GeoLandAt(p,distance,pixel);
    GeoBankCover(m,p,n,pixel);
    float urban=0,landMix=0;
    float3 surveyTint=0;
    [branch] if(SolBody==0 && _CityEast.w>0){
        float2 uv=CityRasterUv(relative.xz);
        float2 outside=abs(uv-.5);
        float dist=max(outside.x,outside.y);
        // Break the tile edge with a fixed, low-frequency transition and
        // feather over kilometres. Keep local strata and grass at eye height.
        [branch] if(dist<.5){
            // Retain sign changes at the road / field edges removed by
            // bilinear sampling. The wider mip is a reference, never a new
            // source of surveyed objects. Limit contrast at the shoreline.
            float lod=max(0,log2(max(.1,pixel*_CityTileZ.w))-.29);
            float4 scene=_CityField.SampleLevel(sol_linear_clamp_sampler,uv,lod);
            float4 neigh=_CityField.SampleLevel(sol_linear_clamp_sampler,uv,lod+1.72);
            float detail=.646*SolFall(.13,.471,abs(neigh.a-scene.a));
            scene.rgb=clamp(scene.rgb+detail*clamp(scene.rgb-neigh.rgb,-.124,.151),.019,.948);
            float a=1-smoothstep(.281,.49,dist+.034*GeoNoise(float3(uv*16.1,7.24)));
            a*=1-smoothstep(27500,72400,SolEye.y);
            float3 c=scene.rgb;
            surveyTint=c*(.01252287+c*(.68217111+.30530601*c));
            urban=smoothstep(.71,.93,scene.a)*a;
            float wet=1-smoothstep(.097,.243,scene.a);
            // No water sheets over dry roofs, cliffs or distant uplands.
            wet*=1-smoothstep(28,81,abs(p.y));
            float strength=lerp(.394,.996,smoothstep(17,242,distance));
            strength*=lerp(.95,1,urban);
            // Surface variation stays attached to survey east/north axes
            // across clip-map shifts and distant origin changes.
            float2 place=CityXY(relative.xz);
            float finish=GeoNoise(float3(place*.0761,1.426));
            float trace=GeoNoise(float3(place*.259+1.14*finish,2.686));
            float noise=(finish-.5)*.271+(trace-.5)*.162;
            surveyTint*=1+noise*SolFall(1.84,9.1,pixel);
            landMix=a*strength;
            m.water=lerp(m.water,wet,a);
            m.tree=lerp(m.tree,smoothstep(.453,.62,scene.a)*(1-urban),a);
            m.dust*=1-urban;
            m.tint=lerp(m.tint,surveyTint,landMix);
        }
        [branch] if(_CityParams.x>0){
            float3 eyeRel=relative-float3(0,SolEye.y+.5*dot(relative.xz,relative.xz)/SolRadius,0);
            visibility*=CityVisibility(eyeRel,n);
        }
    }
    // Retain nearby geometric normals. Smoothly regain the real slope of
    // the full-resolution page on slopes beyond the local geometry grid.
    float mountain=m.slopes.z*smoothstep(2600,15300,distance)*(1-m.water);
    float3 metric=normalize(float3(-m.slopes.x,1,-m.slopes.y));
    n=normalize(lerp(n,metric,mountain*.82));
    n=GeoSurveyNormal(n,p.xz,distance,pixel,m);
    // Subpixel coast coverage cannot climb a steep hillside.
    float coverage=m.water*(1-m.ice)*smoothstep(.921,.998,n.y);
    // Fully submerged pixels use the liquid shading below, including a
    // refracted bank. Avoid computing the full triplanar rock stack twice.
    GeoWeathering weather=(GeoWeathering)0;
    weather.normal=n;
    weather.shade=1;
    [branch] if(coverage<.999 || distance>9800)weather=GeoWeather(p,n,pixel,distance,coverage);
    n=weather.normal;
    float low=SolFall(9800,28100,distance);
    float directSun=visibility*(1-.68*m.occluder);
    float3 key=directSun*SolKey;
    float3 tint=m.tint;
    float3 bare=SolBody==1?float3(.209,.096,.061):float3(.131,.132,.142);
    tint=lerp(tint,bare,max(m.ice,.78*SolFall(.59,.902,n.y)));
    tint=lerp(tint,float3(.73,.81,.923),m.ice*weather.ledge);
    float sea=SolFall(2,38,abs(p.y));
    float3 water=lerp(float3(.012,.127,.111),float3(.004,.038,.091),sea);
    [branch] if(SolBody==0 && coverage>0 && low<1) {
        float edge=SolFall(.62,.994,m.water);
        float green=saturate((m.tint.g-.47*m.tint.r)*5);
        float bank=saturate(.32*edge+.56*green);
        // A steep viewing angle reveals more bed colour. The glancing
        // reflection grows towards the horizon, even on a distant river.
        float sediment=saturate(.27*weather.vein+.28+edge*.5);
        float sheet=WsPow5(1-saturate(-ray.y));
        water=lerp(water,float3(.024,.169,.161),bank);
        water=lerp(water,float3(.094,.131,.067),sediment*(1-.38*sea));
        water+=float3(.064,.119,.19)*sheet;
        water*=1+.26*weather.vein+.13*m.rock;
    }
    tint=lerp(tint*weather.shade,water,coverage);
    float3 result=tint*(.77*SolAmbient+.49*key*saturate(dot(n,SolSun)));
    [branch] if(low>0) {
        float shade=SolVisibility(relative,n);
        float direct=directSun*lerp(shade,1,smoothstep(15300,17950,SolEye.y));
        float contact=0;
        [branch] if(SolEye.y<108 && max(abs(relative.x),abs(relative.z))<96){
            direct*=SolFineShadow(relative,.002);
            contact=SolOcclusion(relative)*(1-coverage);
        }
        float3 c=0;
        [branch] if(coverage<.999)c=GeoRockMaterial(m,p,n,-ray,pixel,direct,weather);
        [branch] if(coverage>.001){
            float3 w=GeoWater(p,-ray,pixel,direct,SolFall(1.3,9,abs(p.y)),m,distance);
            c=lerp(c,w,coverage);
        }
        result=lerp(result,c*(1-contact),low);
    }
    [branch] if(landMix>.01 && coverage<.97){
        float weathering=clamp(.98+.082*weather.vein+.139*weather.flake,.74,1.27);
        float3 colours=surveyTint*weathering*(.76*SolAmbient+
            .425*key*saturate(dot(SolSun,n)))*float3(.871,.917,.957);
        // Land cover is not an emissive surface. Reserve the bright
        // contribution for actual road ribbons and facade windows. Keep
        // dim, broken pools of scattered light beyond the street geometry.
        float dark=1-smoothstep(-.162,.01,SolSun.y);
        [branch] if(urban*dark>.0001){
            float2 city=CityXY(relative.xz);
            float mains=GeoNoise(float3(city*.00379,78.25));
            float pool=GeoNoise(float3(city*.0526,18.12));
            float spot=smoothstep(.532,.784,pool)*smoothstep(.286,.694,mains);
            spot=lerp(spot,.071,smoothstep(6.,27.,pixel));
            float3 tint=lerp(float3(1,.484,.172),float3(.829,.724,.512),mains);
            colours+=tint*urban*dark*(.003+.036*spot)*(.27+.66*saturate(surveyTint.g*5.));
        }
        result=lerp(result,colours,landMix*(1-coverage)*(.831+.136*urban));
    }
    // Fill light from the sky and neighbouring sunlit slopes. The orbital
    // albedo already carries its own distant illumination.
    float reliefGain=SolBody==0?.45:.74;
    float sideLight=clamp(dot(metric,SolSun)-SolSun.y,-.68,.68);
    float incidence=mountain*sideLight*(SolBody==1?1.08:.64)*smoothstep(.03,.28,SolSun.y);
    result*=exp2((reliefGain*m.ridge+incidence)*(1-coverage));
    float ground=SolFall(27000,118000,SolEye.y);
    result*=1+ground*(SolBody==0?.22:.09);
    float daylight=_SolF[21].y;
    float horizon=SolFall(8800,28000,SolEye.y);
    float depth=1-exp2(-distance*(SolBody==0?.000058:.000024));
    float3 haze=SolBody==0?float3(.245,.407,.628):float3(.523,.281,.165);
    [branch] if(SolBody==0 && pixel<10.7)
        result=GeoRangeGround(result,relative,pixel);
    result=lerp(result,haze*daylight,(SolBody==0?.32:.17)*depth*horizon);
    return result;
}
#endif
