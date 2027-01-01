#ifndef SOL_WATER_VOLUME
#define SOL_WATER_VOLUME
float4 _WaterArea,_WaterRange;
Texture3D<float4> _WaterA,_WaterB;
float4 LiftMixture(float3 p)
{
    float3 uv=p*_WaterRange.xyz+float3(.5,0,.5);
    float4 a=_WaterA.SampleLevel(sol_linear_clamp_sampler,uv,0);
    float4 b=_WaterB.SampleLevel(sol_linear_clamp_sampler,uv,0);
    // Linear interpolation is conservative in extinction, not in its
    // square-root packed representation. Decode before mixing frames.
    float2 d=float2(a.r*a.r,b.r*b.r);
    d=.16*d/max(.015,1-d);
    a.r=d.x;b.r=d.y;
    return lerp(a,b,saturate(_WaterArea.w-1));
}
#endif
