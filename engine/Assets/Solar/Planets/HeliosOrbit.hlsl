#ifndef SOL_HELIOS_ORBIT
#define SOL_HELIOS_ORBIT
#include "../Renderer/Orbits.hlsl"
#include "HeliosRelief.hlsl"

#define HlGas (SolBody>=4 && SolBody<=7)
#define HlVacuum (SolBody==3 || SolBody==9)
#define HlSunAngle _SolF[70].x
#define HlBase _SolF[70].y
#define HlTop _SolF[70].z
#define HlScale _SolF[70].w
Texture3D<float4> _SolMist;
#include "GeoStrata.hlsl"

float3 HlLocal(float3 d) {
    return float3(dot(_SolF[60].xyz,d),dot(_SolF[61].xyz,d),dot(_SolF[62].xyz,d));
}
float3 HlNorth() {
    return float3(_SolF[60].y,_SolF[61].y,_SolF[62].y);
}
float3 HlColour() {
    if(SolBody==2)return float3(1,.768,.443);
    if(SolBody==4)return float3(1,.756,.575);
    if(SolBody==5)return float3(1,.857,.624);
    if(SolBody==6)return float3(.404,.838,.882);
    return float3(.266,.537,.89);
}
float HlDatumEye() { return SolEye.y+GeoDatum; }
float3 HlSolarDisc(float3 ray) {
    // Chord length is well conditioned even at the angular radius of the
    // Sun seen from Neptune. Conserve disc coverage when below pixel size.
    float dist=length(ray-SolSun);
    float pixel=max(1e-6,2*SolInv.y*SolLens().y);
    float width=max(.62*pixel,HlSunAngle);
    float d=dist/width;
    float centre=SolFall(width-pixel*.64,width+pixel*.64,dist);
    float intensity=pow(saturate(HlSunAngle/width),1.43);
    float light=centre*(27+48*sqrt(saturate(1-d*d)))+3.3*exp2(-1.67*d);
    return float3(1,.939,.844)*intensity*(light+.142*exp2(-.183*d));
}
#include "HeliosSpectra.hlsl"
float HlRingShade(float3 normal) {
    if(SolBody!=5 && SolBody!=6)return 1;
    float3 pole=HlNorth();
    float denom=dot(SolSun,pole);
    float t=-dot(normal,pole)/(abs(denom)<.0001?.0001:denom);
    float r=length(normal+t*SolSun);
    if(t<0 || r<1.1 || r>2.51)return 1;
    float tau=HlRingTau(r,SolBody,67);
    return lerp(1,.16+.84*exp(-tau/max(.075,abs(denom))),smoothstep(.006,.05,t));
}
// All ring distances are in the equatorial plane of the displayed world.
// The observer can pass from one side of that plane to the other.
void HlRings(float3 eye,float3 ray,inout float3 rgb,inout float range) {
    if(!HlGas)return;
    float3 pole=HlNorth();
    float denom=dot(ray,pole);
    float t=-dot(eye,pole)/(abs(denom)<1e-6?1e-6:denom);
    float3 p=eye+ray*t;
    float r=length(p);
    if(t<=0 || t*GeoRadius>=range || r<1.1 || r>2.67)return;
    float opening=max(.001,abs(denom));
    float span=GeoRadius*.001*t*(2*SolInv.y*SolLens().y)/max(.106,opening);
    float normalDepth=HlRingTau(r,SolBody,span);
    float alpha=(1-exp(-normalDepth/max(.028,opening)))*smoothstep(.0004,.006,opening);
    float phase=dot(p,SolSun);
    float shadow=phase>0?1:smoothstep(.992,1.013,length(p-phase*SolSun));
    float incidence=dot(pole,SolSun);
    float side=step(0,-incidence*denom);
    float illumination=.136+(.49+.76*sqrt(abs(incidence)))*lerp(.27+.48*exp(-2*normalDepth),1,side);
    float3 albedo=lerp(float3(.584,.475,.363),float3(.976,.927,.814),saturate(.24+.62*normalDepth));
    if(SolBody==6)albedo=float3(.255,.282,.323);
    else if(SolBody==7)albedo=float3(.211,.227,.258);
    // Sunlit ring faces scatter more light than the bare basaltic moons.
    // Distinct optical depths within the B ring remain visible at low angles.
    float contrast=.86+.249*saturate(normalDepth*.49);
    float3 light=albedo*illumination*(.078+.922*shadow)*contrast;
    if(SolBody==5)light*=float3(1.83,1.77,1.586);
    float forward=pow(saturate(dot(ray,SolSun)),45);
    light+=albedo*shadow*forward*1.4;
    rgb=lerp(rgb,light,alpha);
    if(alpha>.4)range=t*GeoRadius;
}
// Display fit for optical mosaics and radar, with controlled polar contrast.
// Radar changes roughness and shading, not the wavelength of the illumination.
float3 HlStoneColour(float3 p,float reflectance,float altitude) {
    float value=reflectance;
    if(SolBody==9) {
        float level=clamp(.178*pow(max(.06,value)*1.338,2.45),.033,.365);
        float3 tint=lerp(float3(.947,.977,1.036),float3(1.045,1.012,.962),
                         smoothstep(.477,.91,value));
        return tint*level;
    }
    if(SolBody==3) {
        value=lerp(value,.46,.52*smoothstep(.76,.998,abs(p.y)));
        float3 tint=lerp(float3(.934,.923,.929),float3(1.16,.992,.823),smoothstep(.18,.69,value));
        return tint*clamp(.104+.282*(value-.32),.039,.398);
    }
    return float3(.222,.197,.170)*(.74+.39*value+.15*smoothstep(1200,8000,altitude));
}
float3 HlBareGlobe(float3 n,float3 ray) {
    float3 d=normalize(GeoWorld(n));
    float2 uv=HlUV(d);
    float m=GeoMip();
    float value=_GeoColor.SampleLevel(sol_linear_repeat_sampler,uv,m).r;
    float stepAngle=exp2(min(m*.75,4))/_SolF[63].w;
    float maxV=1-rcp(_SolF[63].w);
    float2 dx=float2(stepAngle,0);
    float2 dy=float2(0,2*stepAngle);
    float h=_GeoBase.SampleLevel(sol_linear_repeat_sampler,uv,0).r*65535-16384;
    float ex=_GeoBase.SampleLevel(sol_linear_repeat_sampler,uv+dx,0).r-
             _GeoBase.SampleLevel(sol_linear_repeat_sampler,uv-dx,0).r;
    float sy=_GeoBase.SampleLevel(sol_linear_repeat_sampler,min(uv+dy,float2(1,maxV)),0).r-
             _GeoBase.SampleLevel(sol_linear_repeat_sampler,max(uv-dy,float2(0,1-maxV)),0).r;
    float3 east=normalize(float3(-d.z,0,d.x)+float3(1e-7,0,0));
    float3 key=GeoWorld(SolSun);
    float3 grade=east*(ex/max(.26,length(d.xz)))-cross(east,d)*sy;
    float3 shape=normalize(d-grade*(65535/(2*SolTau*GeoRadius*stepAngle))*1.58);
    float facing=dot(n,SolSun);
    float slope=saturate(dot(shape,key));
    float mu=saturate(-dot(n,ray));
    float scatter=lerp(slope,1.28*slope/(.245+slope+mu),.54);
    float3 col=HlStoneColour(d,value,h);
    float3 light=.019+2.27*scatter*smoothstep(-.076,.04,facing);
    return col*light;
}
float3 HlBlanket(float3 d) {
    // Near-UV contrast is stronger than in visible light. Long, curled
    // streaks only suggest superrotation, without implying live telemetry.
    float3 q=d;
    q.xz=SolTurn(q.xz,1.88*q.y*q.y+.011*SolTime+.047*sin(9*q.y));
    float4 low=SolWeather(q*.63+.43,q,.96);
    float4 high=SolWeather(float3(.95*q.x,q.y*1.7,.95*q.z)+.158*low.gba+.28,q,1.04);
    float weave=.43*low.g+.35*high.g+.22*high.w;
    float band=.5+.5*sin(q.y*23+.38*q.z+4.13*weave);
    float amount=smoothstep(.255,.807,weave+.092*(band-.5));
    float support;
    float proxy=HlUvi(d,support);
    float pattern=(amount-.5)*lerp(.19,.049,support)+proxy*(1.06*support);
    return float3(1.00,.856,.645)+float3(.47,.81,1.12)*pattern;
}
float4 HlTracer(float3 d,float mip) {
    float2 uv=HlUV(d);
    uv.y=clamp(uv.y,.00071,.99929);
    return _GeoColor.SampleLevel(sol_trilinear_repeat_sampler,uv,mip);
}
// Restore the intermediate scales between the optical OPAL maps and the
// resolved volume deck. Keep the measured coordinates and colours in place.
// Only the fractional field below follows fitted shear, advection and the
// anticyclone, independent of camera heading and date-line crossings.
Texture2D<float4> _SolWeathered;
SamplerState sampler_SolWeathered;
float3 HlJets(float3 d,float4 observed,float level,float3 ray,float3 n) {
    float4 surround=HlTracer(d,level+2.19);
    float3 diffuse=max(.004,observed.rgb);
    float3 edge=clamp(observed.rgb-surround.rgb,-diffuse*.25,diffuse*.33);
    float4 parent=HlTracer(d,level+3.81);
    float3 local=clamp(observed.rgb-parent.rgb,-diffuse*.19,diffuse*.22);
    float3 cloud=max(.004,diffuse+.86*edge+.53*local);
    float2 map=HlUV(d);
    float pressure=clamp(observed.a-parent.a,-.26,.26);
    float weather=clamp(dot(edge,float3(.61,1.13,.26))+.32*pressure,-.17,.17);
    float time=SolMotion;
    float frequency=SolBody==4?47:SolBody==5?39:27;
    float wind=sin(d.y*frequency+1.26*sin(d.y*7));
    float2 p=map*float2(13,18);
    float gain=SolBody==4?.81:SolBody==5?.61:SolBody==6?.26:.48;
    float pole=smoothstep(.765,.934,abs(d.y));
    // The zonal and polar charts are periodic. Do not interpolate the
    // coordinates across a chart transition. The huge wrapped derivative
    // would otherwise turn thin features into evenly spaced streaks.
    p.x+=.135*wind+time*.000112*(1.3+wind);
    p.y+=.018*sin(12.4*d.y+6.3*d.x)+.116*weather;
    float2 polar=d.xz;
    float radius=length(polar);
    float twist=.45*sin(radius*9.4)-1.92*exp2(-145*radius*radius);
    polar=SolTurn(polar,twist+.000118*time)*3.94+.38;
    polar*=1+weather*.036;
    float footprint=max(.013,2*SolEye.y*SolLens().y*SolInv.y/GeoRadius*5760);
    float mip=clamp(log2(footprint/max(.38,-dot(ray,n)))-.58,0,8);
    float4 jet=0;
    [branch] if(pole<1)jet=_SolWeathered.SampleLevel(sol_trilinear_repeat_sampler,p,mip);
    [branch] if(pole>0)jet=lerp(jet,_SolWeathered.SampleLevel(sol_trilinear_repeat_sampler,polar,mip),pole);
    float filament=0;
    [branch] if(SolBody==4){
        float2 axis=float2(.0196,.0283);
        float2 spot=(map-float2(.5+38.15/360,.5+23.15/180))/axis;
        float r=length(spot);
        float strength=SolFall(1.15,1.97,r);
        [branch] if(strength>.0){
            // Add a second, counter-sheared field for the finely broken
            // fronts. Only its contrast changes the OPAL base colour.
            float2 inner=SolTurn(spot,2.64/(.72+1.26*r*r)+.00072*time);
            float2 outer=SolTurn(spot,1.18*exp2(-r*r*2.4)+.00021*time);
            float2 field=inner*.338+float2(.21,.73);
            float4 curl=_SolWeathered.SampleLevel(sol_trilinear_repeat_sampler,field,mip);
            float2 weave=outer*float2(.919,1.147)+.012*(curl.ra-.5)+.032*weather;
            float4 fine=_SolWeathered.SampleLevel(sol_trilinear_repeat_sampler,weave,mip+.65);
            jet=lerp(jet,curl,.69*strength);
            float ridge=.262*(fine.r-.5)+.077*(fine.g-.11)+.17*(fine.b-.25);
            float shear=.053*sin(39*r+6.2*curl.a+fine.r*1.6)-.039*cos(23*r+3*curl.r);
            filament=strength*(shear+ridge)*SolFall(2.9,5.3,mip);
        }
    }
    float pattern=.589*(jet.r-.5)+.216*(jet.g-.113)+.24*(jet.b-.255)+.18*(jet.a-.5);
    // The finer layer follows the prevailing belts, including the thin
    // methane-bright tracers on the two ice giants. Latitude-only flow
    // fades at the poles. No extra texture or writable history is needed.
    [branch] if(SolTier>1 && pole<1 && mip<4.5){
        float2 silk=p*float2(2,3.7)+.046*(jet.ra-.5);
        float4 detail=_SolWeathered.SampleLevel(sol_trilinear_repeat_sampler,silk,mip+1.32);
        float fibre=.16*(detail.r-.5)+.097*(detail.g-.112)+.149*(detail.b-.25);
        float gain2=SolBody>=6?1.42:.94;
        pattern+=(1-pole)*gain2*fibre*SolFall(2.3,4.5,mip);
    }
    pattern+=filament;
    float silver=saturate(pattern*1.87+.14);
    float ice=SolBody>=6?.91:1;
    float3 foam=lerp(HlColour(),1,.74);
    float3 outCol=cloud*max(.46,1+gain*pattern+.19*pressure);
    if(SolBody>=6){
        float tracer=smoothstep(.044,.16,pressure+.032*pattern+.064*weather);
        outCol+=float3(.061,.076,.079)*tracer*tracer;
    }
    return outCol+foam*(.068*ice*gain*silver*silver);
}
float3 HlCloudGlobe(float3 n,float3 ray) {
    float3 d=normalize(GeoWorld(n));
    float l=dot(n,SolSun);
    float3 rgb;
    if(SolBody==2){
        rgb=HlBlanket(d);
    }else{
        float mip=GeoMip();
        float4 obs=HlTracer(d,mip);
        float3 q=d;
        q.xz=SolTurn(q.xz,.027*sin(42*d.y)+.001*SolTime);
        float4 corrugation=SolWeather(q*float3(1.32,3.64,1.32)+.47,q,mip+.57);
        float turbulence=.071*(corrugation.b-.5)+.032*(corrugation.g-.5);
        float3 measured=obs.rgb;
        [branch] if(SolTier>0)measured=HlJets(d,obs,mip,ray,n);
        float exposure=SolBody==4?1.41:SolBody==5?1.32:SolBody==6?1.09:1.23;
        rgb=measured*exposure*max(.5,1+turbulence+.15*(obs.a-.45));
        // The OPAL pixel size is tens to hundreds of kilometres. Advect a
        // continuous fitted cloud texture below that footprint. The measured
        // tracer stays at its original longitude and owns the broad albedo.
        float range=SolEye.y/GeoRadius;
        float subpixel=SolFall(.013,.22,range);
        if(subpixel>.001){
            float3 a=d;
            float drive=(.29+.39*obs.a)*sin(49*d.y+2.6*obs.r);
            float shear=.023*drive-.000012*SolTime;
            a.xz=SolTurn(a.xz,shear);
            float3 uvw=a*(GeoRadius/2380000);
            float4 big=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,uvw,.41);
            float3 medium=uvw*3.41+.32*big.bgr;
            float4 small=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,medium,.63);
            float4 foam=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,medium*3.86+.338*small.bgr,.85);
            float convective=.498*big.b+.19*big.r+.217*small.b+.095*foam.b;
            float top=smoothstep(.438,.641,convective+.088*(foam.r-.46));
            float3 pigment=lerp(rgb*float3(.645,.608,.601),lerp(rgb,1,.54),top);
            pigment*=.82+.27*small.g+.151*foam.r;
            rgb=lerp(rgb,pigment,subpixel*(SolBody==4?.86:.67));
        }
    }
    float cosView=saturate(-dot(n,ray));
    float fresnel=pow(1-cosView,3.71);
    float twilight=smoothstep(-.22,.17,l);
    float day=pow(saturate((l+.076)*.93),.673);
    float ring=HlRingShade(n);
    rgb*=.013+ring*(1.30*day+.022*twilight);
    rgb=lerp(rgb,HlColour()*(.021+.69*twilight*ring),.59*fresnel);
    return rgb;
}
float3 HlOrbit(float3 ray,out float range) {
    float3 eye=SolSphereEye();
    float t=SolEyeToGround(ray);
    range=1e15;
    float3 rgb=0;
    [branch] if(t>0){
        float3 n=normalize(eye+ray*(t/SolShellRadius()));
        range=t;
        [branch] if(HlVacuum)rgb=HlBareGlobe(n,ray);
        else rgb=HlCloudGlobe(n,ray);
    }else{
        float daylight=smoothstep(-.085,.275,SolSun.y);
        float skyGain=lerp(lerp(.49,.009,daylight),.73,SolSpace);
        // F7 in a vacuum switches stellar exposure. Never add a haze shell.
        if(HlVacuum) {
            // The camera meters for illuminated regolith. Even faint
            // stellar points recover in shadow and on leaving the ground.
            float glare=smoothstep(-.133,.078,SolSun.y);
            float orbit=smoothstep(.025,.52,SolEye.y/GeoRadius);
            skyGain=lerp(lerp(.44,.00038,glare),skyGain,orbit);
            if(_SolF[64].w==1)skyGain=lerp(.016,.000028,glare);
            if(_SolF[64].w==2)skyGain=lerp(1.82,.69,daylight);
        }
        rgb=SolBackground(GeoWorld(ray))*skyGain;
        rgb+=HlSolarDisc(ray);
        // Forward rim, fading into a diffuse outer limb. Airless worlds
        // retain a hard silhouette with no painted atmosphere.
        [branch] if(!HlVacuum){
            float3 nearest=eye-ray*dot(eye,ray);
            float edge=(length(nearest)-1)*GeoRadius;
            if(dot(eye,ray)<0 && edge>0){
                float sun=saturate((dot(normalize(nearest),SolSun)+.26)*1.1);
                float thickness=exp2(-edge/(HlScale*1.17+HlTop*.32));
                float tangent=smoothstep(0,.106,-dot(normalize(eye),ray));
                rgb+=HlColour()*thickness*(.023+.71*sun)*smoothstep(94000,472000,SolEye.y)*tangent;
            }
        }
    }
    AstroObjects(AstroICRS(GeoWorld(ray)),AstroPixel(),1,rgb,range);
    HlRings(eye,ray,rgb,range);
    return max(0,rgb);
}
#endif
