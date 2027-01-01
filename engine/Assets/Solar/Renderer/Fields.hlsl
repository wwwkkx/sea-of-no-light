#ifndef WS_FIELDS
#define WS_FIELDS

// The point generator and the optically thin medium share one coordinate
// frame. The dim continuous envelope describes unresolved interstitial dust.
// Stars and moving filaments are independent 3D samples in SolDust.compute.
float3 SolFieldBasis(float3 p) {
    p.xz=SolTurn(p.xz,SolTime*.008);
    p.yz=SolTurn(p.yz,-.93);
    p.xy=SolTurn(p.xy,-.31);
    return p;
}
float3 SolInverseField(float3 p) {
    p.xy=SolTurn(p.xy,.31);
    p.yz=SolTurn(p.yz,.93);
    p.xz=SolTurn(p.xz,-SolTime*.008);
    return p;
}
float SolSpiral(float r) {
    return 2.96*log(r+.26)+.026*SolTime*(.65+rcp(1+r));
}
float SolRibbon(float x) {
    return .41*x+.84*sin(1.31*x+SolTime*.042)+.29*sin(2.94*x-.041*SolTime);
}
float3 SolNebulaHue(float t) {
    return lerp(lerp(float3(.051,.26,.96),float3(.55,.048,.53),smoothstep(.17,.66,t)),
                float3(1,.273,.088),smoothstep(.64,.995,t));
}
float3 SolSpiralHue(float r) {
    return lerp(float3(1,.386,.091),float3(.061,.36,1),smoothstep(.79,2.78,r));
}
float3 SolInk(int mode,float3 eye,float3 ray) {
    float side=dot(eye,ray);
    float impact=length(eye-side*ray);
    float3 haze=0;
    if(mode==2) {
        float along=smoothstep(-.44,.44,-side);
        float pulse=exp2(-11.3*abs(impact-1.52));
        float strand=exp2(-81*abs(impact-1.54));
        return float3(.046,.61,.79)*along*(.108*pulse+.063*strand);
    }
    if(mode==4) {
        float3 p=ray*5.8+float3(.021*SolTime,0,.5);
        float4 medium=SolWeather(p*.078,ray,1.6);
        float haze4=smoothstep(.43,.89,medium.a*.64+.36*medium.g);
        return lerp(float3(.108,.17,.42),float3(.346,.167,.067),medium.b)*(.013+.121*haze4*haze4);
    }
    // Integrate a thin, uneven disk along the ray. The radial profile bounds
    // the time spent in the medium when seen almost exactly edge-on.
    float t=-eye.y/(abs(ray.y)<.001?.001:ray.y);
    if(t<=0 || abs(ray.y)<.008)return 0;
    float2 p=eye.xz+ray.xz*t;
    float r=length(p);
    if(r>8.25)return 0;
    float coverage=smoothstep(.03,.19,abs(ray.y))*smoothstep(.0,.22,t);
    if(mode==0) {
        float arm=atan2(p.y,p.x)-SolSpiral(r);
        float2 uv=SolTurn(p,.034*r)*.087+.491;
        float4 m=_SolAtlas.SampleLevel(sol_linear_repeat_sampler,uv,1);
        float4 fine=_SolAtlas.SampleLevel(sol_linear_repeat_sampler,uv*3.67+.05*m.bg,.51);
        float angle=4*arm+(m.b-.5)*1.04+(fine.a-.5)*.51;
        float vein=.5+.5*cos(angle);
        float band=pow(vein,3.4);
        float dust=saturate(.1+.34*m.g+.42*m.a+.26*fine.g+.18*fine.a);
        float screen=1-.89*pow(saturate(.5+.5*cos(angle+.6)),15)*smoothstep(.26,.84,m.b);
        float inner=exp2(-2.4*abs(r-1.18));
        float3 hue=SolSpiralHue(r+.41*(m.b-.5));
        float falloff=SolFall(2.4,6.68,r)*SolFall(5,7.0,r)*smoothstep(.74,1.02,r);
        float flux=(.011+.28*band)*dust*dust+.041*inner;
        haze=hue*flux*screen*falloff;
        haze+=falloff*float3(.124,.151,.226)*pow(vein,8)*(.12+.57*fine.b)*smoothstep(.31,.89,m.g);
    } else if(mode==1) {
        float4 m=_SolAtlas.SampleLevel(sol_linear_repeat_sampler,p*.118+.63,1.52);
        float4 fine=_SolAtlas.SampleLevel(sol_linear_repeat_sampler,p*.277+.094*m.gb,.78);
        float z=p.y-SolRibbon(p.x)+.94*(m.a-.5)+.43*(fine.a-.5);
        float drifts=.42+1.87*m.w;
        float smoke=exp2(-1.27*abs(z))*(.21+.64*drifts);
        float heart=exp2(-1.8*abs(z-1.45*(m.b-.5)-.56*sin(p.x*2.6)));
        float hot=.44+.51*sin(p.x*1.41+.77+p.y*.94);
        float3 dye=SolNebulaHue(saturate(.28*m.b+.64*hot+.27*fine.a));
        float vein=exp2(-10.5*abs(z+.82*(m.g-.43)-.59*(fine.g-.42)));
        float smoke2=(.32+.78*fine.g)*(.14+.89*m.g);
        float edge=SolFall(3.18,5.99,r);
        float absorption=.81*smoothstep(.56,.88,.67*fine.a+.33*m.g);
        haze=dye*smoke2*(.39*smoke+.24*heart+.29*vein)*(1-absorption)*edge;
        haze+=float3(.251,.091,.226)*vein*edge*pow(saturate(.5*m.a+.51*fine.g),2.9);
    } else {
        float a=(r-1.39)/.32;
        float cell=round(a);
        float arc=exp2(-16*abs(a-cell));
        float waist=exp2(-3.95*abs(a-cell));
        float3 dye=lerp(float3(.372,.16,.99),float3(.998,.45,.132),.5+.5*cos(1.57*cell));
        haze=lerp(float3(.3,.22,.5),dye,smoothstep(.1,.87,waist))*(.081*waist+.092*arc)*smoothstep(1.18,1.41,r)*SolFall(3.25,3.58,r);
    }
    return haze*coverage;
}
float3 SolInterstellar(float3 eye,float3 ray) {
    float4 m=_SolF[7];
    float3 a=SolInverseField(eye), b=SolInverseField(ray);
    float3 result=SolInk((int)m.y,a,b);
    [branch] if(m.z<.99995)result=lerp(SolInk((int)m.x,a,b),result,m.z);
    float intensity=SolGeographic?lerp(.114,1,smoothstep(2.06,6.42,SolEye.y/GeoRadius)):1;
    return result*SolSpace*SolSpace*intensity;
}
#endif
