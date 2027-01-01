#ifndef SOL_GEO_METRIC
#define SOL_GEO_METRIC
// Shared by the close terrain and orbital passes. All samples refer to
// the same 4-pixel apron. No resource allocation or second height data.
#include "GeoField.hlsl"
// The reader groups four original Viking cells into one texture texel.
// Recover the exact red value before interpolating at double resolution.
float GeoVikingCell(int2 index,int slice) {
    float4 quad=_GeoPages.Load(int4(index>>1,slice,0));
    return quad[(index.x&1)+2*(index.y&1)];
}
float GeoViking(GeoPage page) {
    float2 coord=page.uv*976-.5;
    int2 i=(int2)floor(coord);
    float2 t=frac(coord);
    int slice=page.layer+36;
    float a=lerp(GeoVikingCell(i,slice),GeoVikingCell(i+int2(1,0),slice),t.x);
    float b=lerp(GeoVikingCell(i+int2(0,1),slice),GeoVikingCell(i+1,slice),t.x);
    return lerp(a,b,t.y);
}

// Transform the two derivatives of a cube-page height to metric slopes
// in the current east / north frame. For a centred texture coordinate x,
// the pre-warp cube ratio is x*(1.5+abs(x)). Its derivative and the
// projection denominator both vary across the face, including at a pole.
void GeoFaceBasis(int face,out float3 u,out float3 v) {
    u=face==1?float3(0,0,1):face==3?float3(0,0,-1):float3(face==2?-1:1,0,0);
    v=face<4?float3(0,-1,0):float3(0,0,face==4?-1:1);
}
float3 GeoGradeWorld(float3 cube,float3 direction,float2 rate,float tiles) {
    float3 u,v;
    GeoFaceBasis((int)cube.z,u,v);
    float3 axis=cross(u,v);
    float2 x=cube.xy-.5;
    float2 q=x*(1.5+abs(x));
    float2 slope=rate*((480*tiles/GeoRadius)/dot(direction,axis))/(1.5+2*abs(x));
    float3 gradient=slope.x*u+slope.y*v-dot(slope,q)*axis;
    return gradient;
}

// Use the page apron for a centred derivative and a distinct convexity
// signal. Their support grows with the pixel footprint at grazing angles.
// The light follows the DEM even if the geometry rings have grown coarser.
float3 GeoSlopeTaps(GeoPage page,float centre,float radius) {
    float2 offset=float2(radius/488,0);
    float x0=GeoHeight(_GeoPages.SampleLevel(sol_linear_clamp_sampler,float3(page.uv-offset.xy,page.layer),0).rg);
    float x1=GeoHeight(_GeoPages.SampleLevel(sol_linear_clamp_sampler,float3(page.uv+offset.xy,page.layer),0).rg);
    float y0=GeoHeight(_GeoPages.SampleLevel(sol_linear_clamp_sampler,float3(page.uv-offset.yx,page.layer),0).rg);
    float y1=GeoHeight(_GeoPages.SampleLevel(sol_linear_clamp_sampler,float3(page.uv+offset.yx,page.layer),0).rg);
    return float3(float2(x1-x0,y1-y0)*.5,centre-.25*(x0+x1+y0+y1))/radius;
}
float GeoRelief(GeoPage page,float3 cube,float3 d,float centre,float pixel,out float2 slope) {
    float radius=lerp(1.06,2.65,smoothstep(114,610,pixel));
    float3 taps=GeoSlopeTaps(page,centre,radius);
    float3 grade=GeoGradeWorld(cube,d,taps.xy,_SolF[63].y);
    slope=float2(dot(grade,_SolF[60].xyz),dot(grade,_SolF[62].xyz));
    return clamp(taps.z*(SolBody==0?.024:.015),-1,1);
}

#endif
