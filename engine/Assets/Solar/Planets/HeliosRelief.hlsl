#ifndef SOL_HELIOS_RELIEF
#define SOL_HELIOS_RELIEF
// Shared by the elevation build and the surface renderer. Bilinear R16 loads
// match PlanetSurface.BaseSample, including the -180 seam and both end rows.
// Split the patch-centre pixel into its integral and fractional parts on
// the CPU. Compute only the small angular difference from that fixed anchor.
// Subtracting two independently rounded atan2 values can move a cliff face
// tens of metres. At a pole there is no preferred longitude.
float HlAtan(float y,float x) {
    float2 q=abs(float2(x,y));
    float t=min(q.x,q.y)/max(1e-26,max(q.x,q.y));
    bool split=t>.41421356;
    t=split?(t-1)/(t+1):t;
    float t2=t*t;
    float series=-.0666666667;
    series=.07692307692+t2*series;
    series=-.0909090909+t2*series;
    series=.111111111+t2*series;
    series=-.142857143+t2*series;
    series=.200000000+t2*series;
    series=-.333333333+t2*series;
    float a=t*(1+t2*series)+(split?.785398163397:0);
    if(q.y>q.x)a=1.570796326795-a;
    if(x<0)a=SolPi-a;
    return y<0?-a:a;
}
float2 HlUV(float3 p) {
    float horizontal=length(p.xz);
    float lon=HlAtan(p.x,horizontal>1e-10?-p.z:1);
    float v=.5-HlAtan(p.y,horizontal)/SolPi;
    float edge=rcp(_SolF[63].w);
    return float2(.5+lon/SolTau,clamp(v,edge,1-edge));
}
float HlHeight(float2 xz) {
    int w=(int)_SolF[63].w;
    int halfWidth=w>>1;
    float3 origin=_SolF[58].xyz;
    float3 offset=(_SolF[57].xyz*xz.x+_SolF[59].xyz*xz.y)/GeoRadius;
    float3 p=origin+offset;
    float h0=length(origin.xz),h=length(p.xz);
    float change=dot(2*origin.xz+offset.xz,offset.xz)/max(1e-14,h+h0);
    float lat=HlAtan(h0*offset.y-origin.y*change,h*h0+p.y*origin.y);
    float lon=HlAtan(origin.x*offset.z-origin.z*offset.x,dot(origin.xz,p.xz));
    float2 v=_SolF[71].zw+float2(lon,-lat)*(w/SolTau);
    int2 basePixel=(int2)_SolF[71].xy;
    if(h0<1e-6) {
        v=HlUV(p)*float2(w,halfWidth)-.5;
        basePixel=0;
    }
    v.y=clamp(v.y,-basePixel.y,halfWidth-1-basePixel.y);
    int2 ij=basePixel+(int2)floor(v);
    float2 t=frac(v);
    int x=ij.x&(w-1),x1=(ij.x+1)&(w-1);
    int y=ij.y,y1=min(halfWidth-1,ij.y+1);
    float a=lerp(_GeoBase.Load(int3(x,y,0)).r,_GeoBase.Load(int3(x1,y,0)).r,t.x);
    float b=lerp(_GeoBase.Load(int3(x,y1,0)).r,_GeoBase.Load(int3(x1,y1,0)).r,t.x);
    return lerp(a,b,t.y)*65535-16384;
}
float HlImpact(float2 p,int salt) {
    int2 k=(int2)floor(p);
    float a=GeoHash(int3(k,salt)),b=GeoHash(int3(k,salt+1)),c=GeoHash(int3(k,salt+2));
    float size=.074+.128*c*c;
    float2 uv=frac(p)-.5-.199*float2(a,b);
    float r=length(uv)/size;
    float bowl=SolFall(.41,1.01,r);
    float rim=SolFall(0,.235,abs(r-1));
    float apron=SolFall(1,1.46,r);
    return size*(.039*rim+.016*apron-.241*bowl)*smoothstep(-.91,.32,b);
}
float HlCraters(float3 d,int salt,float cell) {
    float3 p=d*(GeoRadius/cell);
    float3 w=d*d;
    w=w*w*w;
    float3 features=float3(HlImpact(p.zy,salt),HlImpact(p.xz,salt+4),HlImpact(p.xy,salt+8));
    return cell*dot(w,features)/max(1e-5,w.x+w.y+w.z);
}
float HeliosElevation(float2 xz,float stepSize) {
    float3 d=GeoAt(xz);
    float h=HlHeight(xz);
    float scale=SolBody==2?.64:SolBody==3?.83:.92;
    float m=SolBody==2?49:SolBody==3?27:17;
    float fitted=0;
    [branch] if(stepSize<486){
        float3 p=d*(GeoRadius/864);
        float ridges=(.48-abs(GeoNoise(p+float3(117,42,196))))*1.38;
        float variation=GeoNoise(2.36*p+float3(27,18,8));
        fitted=m*(ridges+.42*variation)*SolFall(93,486,stepSize);
        if(stepSize<78)fitted+=GeoRocks(d,h,0,stepSize);
        [branch] if(SolBody!=2 && stepSize<173){
            fitted+=HlCraters(d,421,1672)*SolFall(43,173,stepSize);
            [branch] if(stepSize<42)fitted+=HlCraters(d,113,306)*SolFall(6,42,stepSize);
            [branch] if(stepSize<7)fitted+=HlCraters(d,863,47)*SolFall(1.7,7,stepSize);
        }
    }
    return h+scale*fitted;
}
#endif
