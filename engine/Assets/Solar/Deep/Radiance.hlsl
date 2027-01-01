#ifndef SOL_DEEP_RADIANCE
#define SOL_DEEP_RADIANCE
#include "../Renderer/Frame.hlsl"
#include "../Ephemeris/Sidereal.hlsl"
float4 _SolWay[15];
#define FarKind ((int)_SolWay[0].x)
#define FarBody ((int)_SolWay[0].y)
#define FarTime _SolWay[0].z
#define FarClock _SolWay[0].w
#define FlyCentre _SolWay[1].xyz
#define FlyFlatten _SolWay[1].w
#define FlyPrime _SolWay[2].xyz
#define FlyEast _SolWay[3].xyz
#define FlyPole _SolWay[4].xyz
#define FlyRadius _SolWay[3].w
#define ProperL _SolWay[5].x
#define OrbitAngle _SolWay[5].y
#define HoleRange _SolWay[5].z
#define HoleInclination _SolWay[5].w
#define FarObserver _SolWay[6].xyz
#define FarStudy (_SolWay[6].w>.5)
#define FarSolRadius _SolWay[7].w
float FarPixel(){return 2*SolInv.y*SolLens().y;}
float3 FarInertial(float3 ray){
    return (ray.x*_SolWay[7].xyz+ray.y*_SolWay[8].xyz+ray.z*_SolWay[9].xyz).xzy;
}
float3 StarImage(float3 ray,float3 sun,float radius,float pixel){
    float d=length(ray-sun);
    float r=max(radius,pixel*.74);
    float pupil=SolFall(max(0,r-.58*pixel),r+.58*pixel,d);
    float ratio=d/r;
    float angle=saturate(1-d*.84);
    float3 core=float3(1,.887,.735)*min(76.,(4.4+62.*radius/r)*pupil);
    float3 flare=float3(1,.862,.726)*
        (7.1*exp2(-ratio*.39)+.275*exp2(-ratio*.031))*(.23+.77*radius/r);
    float3 veil=float3(.091,.12,.167)*(.0018/(.0023+d*d));
    return core+angle*(flare+veil);
}
float3 LocalStars(float3 ray,float spread,float gain){
    // The distant sky stays fixed in ICRS. Deliberately no painted galactic
    // stripe, photospheric trace or orbit overlay.
    return float3(.00019,.00031,.00056)+gain*AstroStars(FarInertial(ray),spread);
}
float3 AxisWarp(float3 v,float3 axis,float scale){
    return v+axis*(dot(v,axis)*(scale-1));
}
float3 FarAxis(float3 d,float3 p,float3 e,float3 n){
    return float3(dot(d,e),dot(d,n),dot(d,p));
}
#endif
