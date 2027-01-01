#ifndef SOL_GEOSTRATA
#define SOL_GEOSTRATA
Texture2D<float4> _SolStrata;
SamplerState sol_trilinear_repeat_sampler;

// Only the low bits of the geocentric sector matter to a periodic texture.
// Subtract the camera footprint before converting the local displacement
// into planet-fixed coordinates. No discontinuity at a 4 km sector boundary.
float3 GeoMaterialPoint(float3 p) {
    float3 sector=_SolF[65].xyz;
    float3 tile=4096*(sector-4*floor(sector*.25));
    float3 u=p-float3(SolEye.x,0,SolEye.z);
    u.y-=dot(u.xz,u.xz)*(.5/GeoRadius);
    return tile+(_SolF[66].xyz+GeoWorld(u));
}

struct GeoBand {float3 gradient; float value; float occlusion;};
GeoBand GeoLayer(float3 p,float3 weights,float pixelWidth) {
    float lod=clamp(log2(max(.05,pixelWidth*1024))-.18,0,9.98);
    float4 ea=(_SolStrata.SampleLevel(sol_trilinear_repeat_sampler,p.zy+float2(.44,.13),lod)-.5)*weights.x;
    float4 up=(_SolStrata.SampleLevel(sol_trilinear_repeat_sampler,p.xz+float2(.19,.76),lod)-.5)*weights.y;
    float4 no=(_SolStrata.SampleLevel(sol_trilinear_repeat_sampler,p.xy+float2(.81,.32),lod)-.5)*weights.z;
    GeoBand s;
    s.gradient=float3(up.x+no.x,ea.y+no.y,ea.x+up.y);
    s.value=ea.z+up.z+no.z;
    s.occlusion=ea.w+up.w+no.w;
    return s;
}

#endif
