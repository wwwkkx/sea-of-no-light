#ifndef SOLAR_SHADOW_INCLUDED
#define SOLAR_SHADOW_INCLUDED
Texture2D<float> _SolLightDepth;
float3 SunCoords(float3 p,int cascade) {
    float radius=cascade==0?_SolF[17].w:_SolF[18].w;
    float worldPerTexel=2*radius/_SolF[16].w;
    float3 center=float3(SolEye.x,0,SolEye.z);
    // Keep shadow texels fixed to the terrain as the viewer glides.
    float2 snap=float2(dot(center,_SolF[17].xyz),dot(center,_SolF[18].xyz));
    snap-=round(snap/worldPerTexel)*worldPerTexel;
    float2 q=float2(dot(p,_SolF[17].xyz),dot(p,_SolF[18].xyz))+snap;
    float depth=.5+dot(p,SolSun)/65000;
    return float3(q/radius,depth);
}

// Only small surface casters enter this map. They are too fine for the
// landscape cascades. Keep the texels in the moving tangent chart stable.
Texture2D<float> _SolCloseLight;
float2 SolCloseSnap(float2 origin,float radius){
    float stepSize=2*radius/_SolF[16].w;
    return origin-round(origin/stepSize)*stepSize;
}
float3 SolCloseProjection(float3 p){
    float3 e=_SolF[17].xyz,u=_SolF[18].xyz;
    float2 o=float2(dot(SolEye.xz,e.xz),dot(SolEye.xz,u.xz));
    float2 q=float2(dot(p,e),dot(p,u))+SolCloseSnap(o,54);
    return float3(q/54,.5+dot(p,SolSun)/1024);
}
float2 SolFootprint(float2 xz){
    return (xz+SolCloseSnap(SolEye.xz,58))/58;
}
float SolOcclusion(float3 p){
    float2 q=SolFootprint(p.xz);
    float2 uv=q*float2(.25,-.5)+float2(.75,.5);
    float edge=max(abs(q.x),abs(q.y));
    float weight=SolFall(.68,.98,edge)*SolFall(61,108,SolEye.y);
    return _SolCloseLight.SampleLevel(sol_linear_clamp_sampler,uv,0)*weight;
}
float SolFineShadow(float3 p,float normalBias){
    float3 q=SolCloseProjection(p);
    float edge=max(abs(q.x),abs(q.y));
    if(edge>.988)return 1;
    float2 at=(q.xy*float2(.5,-.5)+.5)*_SolF[16].w-.5;
    int2 k=(int2)floor(at);
    float2 r=frac(at);
    float4 sampleDepth=float4(_SolCloseLight.Load(int3(k,0)),_SolCloseLight.Load(int3(k+int2(1,0),0)),
        _SolCloseLight.Load(int3(k+int2(0,1),0)),_SolCloseLight.Load(int3(k+1,0)));
    float4 shade=smoothstep(.009+normalBias,.052+normalBias,(sampleDepth-q.z)*1024);
    float hits=lerp(lerp(shade.x,shade.y,r.x),lerp(shade.z,shade.w,r.x),r.y);
    return 1-hits*SolFall(.73,.988,edge)*SolFall(61,108,SolEye.y);
}

// Shadow taps also modulate shaft illumination inside the lower haze.
float SolarShaftVisibility(float3 tangent) {
    float3 p=tangent-(SolGeographic?float3(0,max(0,GeoDatum),0):float3(SolEye.x,0,SolEye.z));
    float3 q=SunCoords(p,1);
    float edge=max(abs(q.x),abs(q.y));
    if(edge>=.98)return 1;
    float2 atlas=q.xy*float2(.5,-.5)+float2(1.5,.5);
    float depth=_SolLightDepth.Load(int3(int2(atlas*_SolF[16].w),0));
    return 1-(1-smoothstep(.81,.98,edge))*smoothstep(3.0,17.0,(depth-q.z)*65000);
}
#endif
