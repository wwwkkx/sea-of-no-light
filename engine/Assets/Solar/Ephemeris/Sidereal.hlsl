#ifndef SOL_SIDEREAL_ICRS
#define SOL_SIDEREAL_ICRS

// Hipparcos ICRS unit vectors propagated to 2027.0. See tools/dark/sky.
// Kept independent of the planet/terrain headers for deep-space cameras.
Texture2D<float4> _SolStarTable;
float4 AstroRecord(uint k)
{
    return _SolStarTable.Load(int3(k&255u,k>>8u,0));
}

float3 AstroStarlight(float3 icrs,float pixelRadians,int selected)
{
    float a=atan2(icrs.y,icrs.x+1e-25);
    float d=asin(clamp(icrs.z,-1.,1.));
    float2 cell=clamp(float2(frac(a*.159154943092)*128.,32.+d*20.37183271576),0.,float2(127.,63.));
    uint2 list=(uint2)AstroRecord((uint)cell.y*128u+(uint)cell.x).xy;
    float pixel=clamp(pixelRadians,2.e-7,.0034);
    float spread=min(.0098,pixel*8.);
    float area=spread*spread;
    float3 rgb=0;
    [loop] for(uint j=0u;j<min(list.y,20u);++j)
    {
        float4 star=AstroRecord(list.x+j);
        float3 dp=star.xyz-icrs;
        float dd=dot(dp,dp); // stable below the precision of 1 - cos(theta)
        [branch] if(dd<area)
        {
            uint bits=(uint)star.w;
            float bv=(bits&255u)*.01-.4;
            float mag=((bits>>8u)&1023u)*.01-2.;
            float3 hue=lerp(float3(.50,.69,1.),float3(1.,.976,.91),saturate((bv+.4)*1.05));
            hue=lerp(hue,float3(1.,.42,.139),saturate((bv-.55)*.805));
            float f=exp2(-.84*mag);
            float h=dd/(pixel*pixel);
            float peak=exp2((-2.25/(1.+.39*f))*h);
            float flare=exp2(-.158*h)*.054*saturate(.37+f);
            float arc=1.-smoothstep(.55,1.,dd/area);
            float light=selected==0?1.:((bits>>18u)==(uint)selected?3.65:.18);
            rgb+=hue*(arc*light*f*(peak+flare)*1.63);
        }
    }
    return rgb;
}

float3 AstroStars(float3 icrs,float pixelRadians)
{
    return AstroStarlight(icrs,pixelRadians,0);
}
#endif
