#ifndef SOL_EVENT_SKY
#define SOL_EVENT_SKY 1
#define SolEclipse (_SolF[22].y>.5)
// See Flight/Core/SolarEclipse.cs and docs/helios/ECLIPSE.md.
// Shadows are evaluated in a WGS84 fundamental plane, never in screen
// space. World axes are those of PlanetGrid. Coordinates in Earth radii.
float EcArea(float d, float a, float b) {
    float ratio=0;
    [branch] if(min(a,b)>0 && d<a+b) {
        [branch] if(d<=abs(b-a))ratio=saturate((b*b)/(a*a));
        else {
            float x=(d*d+a*a-b*b)*.5/d;
            float h=sqrt(max(0,a*a-x*x));
            float y=d-x;
            ratio=saturate((a*a*atan2(h,x)+b*b*atan2(h,y)-d*h)/(SolPi*a*a));
        }
    }
    return ratio;
}
float EcCoverage(float3 n,float height) {
    const float e2=.00669437999;
    float3 p=n*float3(1,1-e2,1)*rsqrt(1-e2*n.y*n.y)+n*(height/6378137);
    float2 uv=float2(dot(p,_SolF[25].xyz)-_SolF[25].w,dot(p,_SolF[26].xyz)-_SolF[26].w);
    float z=dot(p,_SolF[24].xyz);
    float fraction=0;
    [branch] if(z>=-.08) {
        float2 cones=_SolF[27].xy-z*float2(.0046683,.0046450);
        fraction=EcArea(length(uv),.5*(cones.x+cones.y),.5*(cones.x-cones.y));
    }
    return fraction;
}
// Approximate residual illumination from the solar limb and the ring of
// sunlit air beyond the umbra. Resolved direct and scattered terms share
// a footprint even when crossing between local CDLOD and the orbital map.
float3 EcDay(float coverage) {
    float u=1-coverage;
    float direct=u*(.58+.42*sqrt(max(u,0)));
    float3 diffuse=float3(.008,.015,.033);
    return lerp(diffuse,1,direct);
}
float3 EcPosition(float3 local) {
    return local.x*_SolF[60].xyz+local.y*_SolF[61].xyz+local.z*_SolF[62].xyz;
}
// Recover the altitude of the visible point instead of using the
// pilot's ground sample for every ray. During a descent, projection
// gradually introduces terrain relief. The shadow must follow it.
// Use r^2 / (sqrt(r^2 + z^2) + z) to retain sub-metre precision.
float EcSurfaceElevation(float3 ray,float distanceToSurface) {
    float3 v=ray*distanceToSurface;
    float h=SolEye.y+GeoDatum+v.y;
    float z=max(1,GeoRadius+h);
    float planar=dot(v.xz,v.xz);
    return clamp(h+planar/(sqrt(planar+z*z)+z),-12000,9500);
}
float3 EcLight(float3 ray,float dist,float height) {
    float3 v=float3(0,1+(SolEye.y+GeoDatum)/GeoRadius,0)+ray*(dist/GeoRadius);
    float dim=EcCoverage(EcPosition(normalize(v)),height);
    // Exposure recovery when a short terrestrial view is completely
    // inside the umbra. Do not brighten the whole sunlit globe or lens.
    float dark=smoothstep(.93,.9999,_SolF[24].w);
    float nearField=1-smoothstep(143000,1780000,SolEye.y);
    float fill=dark*nearField*smoothstep(.75,.9999,dim);
    // Raise midtones as an observer adapts during ascent. Limit this
    // second term to the range where the umbra fills most of the frame.
    float adapt=smoothstep(4700,65400,SolEye.y)*(1-smoothstep(138000,480000,SolEye.y));
    return EcDay(dim)+(float3(.092,.116,.139)+adapt*float3(.126,.116,.089))*fill;
}
Texture2D<float2> _SolEclipseLimb;
SamplerState sampler_SolEclipseLimb;
int _SolEclipseData;
// GONG and SUVI guide the chromosphere and corona. We fit the unresolved
// lunar limb. No photograph or billboard is used. All distances are
// angular and the AA footprint follows the true internal resolution.
float EcNoise(float phi){
    return sin(phi*7.0-.16)*.28+sin(15*phi+1.4)*.19+sin(31*phi-2.1)*.13+
        sin(68*phi+.48)*.099+sin(113*phi-1.2)*.087;
}
float3 EcDisc(float3 ray,inout float3 stars) {
    float3 sun=SolSun;
    float3 moon=_SolF[23].xyz;
    float ds=length(ray-sun);
    float dm=length(ray-moon);
    float rs=_SolF[27].z;
    float rm=_SolF[23].w;
    float clear=1-_SolF[24].w;
    float px=max(.000001,SolInv.y*2*SolLens().y);
    float detail=1-smoothstep(.07,.205,SolLens().y);
    float3 glare=float3(1,.899,.748)*(1.32*exp2(-ds*ds*4980)+.355*exp2(-ds*ds*475))*clear;
    [branch] if(dm<rm+px)stars*=smoothstep(rm-.59*px,rm+.59*px,dm);
    float3 radiance=glare;
    [branch] if(rs>0 && ds<=rs*9.0+px) {
        float3 offset=ray-sun;
        // Project on the same celestial east/north axes that move the shadow.
        // P=333.7602 degrees, geocentric JPL Horizons, 2024-04-08 18:17 UT.
        // The GONG ordinate is counterclockwise from solar west. It does not
        // follow the local vertical, the telescope roll, or screen-space axes.
        float3 fixedOffset=EcPosition(offset);
        float east=dot(fixedOffset,_SolF[25].xyz);
        float north=dot(fixedOffset,_SolF[26].xyz);
        float sx=-.896951465*east-.442129019*north;
        float sy= .896951465*north-.442129019*east;
        float phi=atan2(sy,sx+1e-10);
        float r=ds/rs;
        float t=max(0,r-1);
        float pitch=px/max(ds,rs);
        float mip=clamp(log2(max(1,pitch*1024/SolTau))-.48,0,4);
        float arc=phi/SolTau+.5/1024;
        float ion=0,prom=0,foot=0;
        // Red samples two independent GONG H-alpha profiles, green samples the
        // directional contrast of joint SUVI bands. Heights differ by channel.
        [branch] if(_SolEclipseData!=0 && clear<.09) {
            float row=(.5+min(.475,t)*200)/96;
            float warp=smoothstep(.38,2.29,t);
            float skew=(.176*sin(3*phi+1.8)+.083*sin(6*phi-1.67))*warp;
            skew+=.027*sin(16*phi+4.18*warp)*warp;
            float sampleAt=arc+skew/SolTau;
            ion=(_SolEclipseLimb.SampleLevel(sampler_SolEclipseLimb,float2(sampleAt,row),mip).g-.5)*3.34;
            foot=(_SolEclipseLimb.SampleLevel(sampler_SolEclipseLimb,float2(sampleAt,.153),mip).g-.5)*2;
            [branch] if(t<.114) {
                prom=_SolEclipseLimb.SampleLevel(sampler_SolEclipseLimb,
                    float2(arc,(.5+t/.0012)/96),max(0,mip-.22)).r;
            }
        }
        // Radial falloff and unresolved filaments are fitted visible-light
        // structure. EUV contrast influences which streamers reach furthest.
        float bend=saturate(t/(.57+t));
        float broad=phi+bend*(.153*sin(4*phi-.43)+.101*sin(6*phi+.52));
        float phi2=broad+.028*sin(13*broad+t*1.61)*bend;
        float sweep=phi2+.057*sin(3*phi2-2.9*t)*bend;
        float k=EcNoise(lerp(phi,phi2,.88));
        float strands=.63+.113*sin(23*sweep+.41)+.38*k;
        float loops=sin(73*broad-11.3*sqrt(t+.05)+2.3*cos(13*phi));
        strands+=.116*loops*exp2(-3*t)*detail*SolFall(.018,.032,pitch);
        float wisp=.126*sin(217*phi2+.71)+.173*sin(81*sweep-.74)+.11*sin(335*broad-1.8);
        strands+=detail*wisp*SolFall(.005,.023,pitch)*smoothstep(.008,.18,t)*exp2(-t*.8);
        float fan=pow(saturate(.57+.375*k+.38*ion+.23*foot),2);
        float fanWidth=.11*cos(2*phi-.76)+.092*sin(6*phi+.43);
        float tail=.536+1.45*fan+fanWidth;
        float crest=max(.12,strands)*exp2(-2.98*t/max(.26,tail));
        float inner=exp2(-t*5.9)*max(.14,.542+.318*ion+.126*foot);
        float haze=.026*exp2(-1.09*t)+.907*crest+inner+.496*exp2(-t*19);
        float3 corona=float3(.749,.867,1.02)*haze*(1-smoothstep(5.2,8.9,r))*
            (1-smoothstep(.00013,.034,clear));
        float notch=rs*(.0037*EcNoise(4*phi)+.0018*sin(91*phi)+.0014*sin(137*phi+1.7));
        float edge=dm-rm+notch*detail;
        float mask=smoothstep(-.6*px,.6*px,edge);
        float photo=1-smoothstep(rs-.6*px,rs+.6*px,ds);
        // Near contact a pixel can straddle both rims. Integrate the
        // photosphere between the two edges instead of multiplying masks.
        float thin=min(photo,mask);
        if(ds>rs-px && edge<px && dot(ray-moon,offset)>0)thin=max(0,photo+mask-1);
        float limb=.365+.635*sqrt(saturate(1-r*r));
        float3 direct=float3(1,.926,.795)*thin*limb*lerp(52,26,detail);
        float red=.72*exp2(-abs(r-1)*155)+3.95*prom;
        corona*=1-.86*saturate(2.1*prom);
        float3 chroma=float3(1.28,.033,.133)*red*(1-smoothstep(.009,.09,clear));
        // A small contact flare on the actual exposed side. Its brightness
        // goes to zero as the two limbs separate or totality begins.
        float3 alignAxis=sun-moon;
        float len=max(1e-8,length(alignAxis));
        float gap=(len+rs-rm)/rs;
        float d=length(offset-rs*alignAxis/len)/rs;
        float bead=smoothstep(-.002,.008,gap)*(1-smoothstep(.033,.21,gap));
        float3 flash=float3(1,.82,.64)*bead*(17*exp2(-d*16)+.78*exp2(-d*3.6));
        radiance=glare+direct+mask*(corona+chroma)+flash;
    }
    return radiance;
}
#endif
