#ifndef SOLAR_OCCLUSION_INCLUDED
#define SOLAR_OCCLUSION_INCLUDED
// The globe stores a logarithmic depth in alpha. For terrain, use its D32
// raster depth directly. Quantising the latter to an FP16 log produced visible
// bands in the short-range horizon estimate.
Texture2D<float> _SolGroundDepth;
float SolLinearDepth(float hardwareZ) {
    return (SolNear*SolFar)/(SolNear+hardwareZ*(SolFar-SolNear));
}
float SolDepthTap(float2 uv) {
    return SolLinearDepth(_SolGroundDepth.SampleLevel(sol_point_clamp_sampler,uv,0));
}
float3 SolReconstruct(float2 uv,float z) {
    return float3((uv*float2(2,-2)+float2(-1,1))*SolLens()*z,z);
}
float2 SolProjectUV(float3 p) {
    return p.xy/(SolLens()*max(.001,p.z))*float2(.5,-.5)+.5;
}
float SolScreenLighting(float2 uv,float z,float3 position,float3 n,float jitter) {
    float fade=1-smoothstep(780,4500,z);
    if(fade<=0) return 1;
    float pixelWorld=2*z*SolLens().y*SolInv.y;
    float radius=clamp(13*pixelWorld,.84,27.0);
    int taps=SolTier==0?4:SolTier==1?6:SolTier==2?9:12;
    float baseAngle=SolTau*jitter;
    float2 dir;
    sincos(baseAngle,dir.y,dir.x);
    float occ=0;
    [loop] for(int k=0;k<taps;k++){
        float s=(k+.65)/taps;
        float2 target=uv+dir*(s*radius/pixelWorld)*SolInv;
        target=(floor(target*SolSize)+.5)*SolInv;
        float d=SolDepthTap(target);
        float3 q=SolReconstruct(target+SolJitterUv,d);
        float3 delta=q-position;
        float r2=max(.00001,dot(delta,delta));
        float horizon=saturate(dot(n,delta)*rsqrt(r2)-.075);
        occ+=horizon*saturate(1-r2/(radius*radius*2.56));
        dir=float2(-.7373689*dir.x-.6754903*dir.y,.6754903*dir.x-.7373689*dir.y);
    }
    float ambient=1-min(.54,occ*(1.55/taps));
    // March towards the sun, testing a narrow front-to-back depth interval.
    float3 sun=SolCamera(SolSun);
    float key=saturate(dot(sun,n)*5)*_SolF[21].y;
    float hit=0;
    [branch] if(key>.01) {
        float distanceLimit=clamp(pixelWorld*26,.92,18.0);
        int steps=SolTier<2?5:SolTier==2?7:10;
        [loop] for(int j=0;j<steps;j++) {
            float s=(j+.52+.45*jitter)/steps;
            float along=distanceLimit*s;
            float3 p=position+sun*along+n*pixelWorld*.66;
            float2 at=SolProjectUV(p)-SolJitterUv;
            if(any(abs(at-.5)>.499))break;
            float delta=p.z-SolDepthTap(at);
            float thickness=max(.16,along*.24+2.7*pixelWorld);
            if(delta>pixelWorld*.72 && delta<thickness) {
                hit=1-s*s;break;
            }
        }
    }
    return lerp(1,ambient*(1-.34*key*hit),fade);
}

// Four-tap bilateral reconstruction prevents a distant cloud from bleeding
// across the edge of a ridge when composited at full resolution.
float4 SolUpsampleCloud(float2 uv,float logDepth,out float2 moments) {
    moments=_SolCloudMoments.SampleLevel(sol_linear_clamp_sampler,uv,0);
    float4 result=_SolCloud.SampleLevel(sol_linear_clamp_sampler,uv,0);
    [branch] if(SolEye.y<=36000) {
    float divisor=SolTier==0?3:2;
    float2 size=ceil(SolSize/divisor);
    float2 p=uv*size-.5;
    float2 f=frac(p);
    float4 sum=0;
    float2 weighted=0;
    float total=0;
    [unroll] for(int i=0;i<4;i++) {
        float2 corner=float2(i&1,i>>1);
        float2 tap=(floor(p)+corner+.5)/size;
        float2 k=1-abs(f-corner);
        float distance=abs(_SolScene.SampleLevel(sol_point_clamp_sampler,tap,0).w-logDepth);
        float weight=k.x*k.y*(.000025+exp2(-12*distance));
        sum+=_SolCloud.SampleLevel(sol_point_clamp_sampler,tap,0)*weight;
        weighted+=_SolCloudMoments.SampleLevel(sol_point_clamp_sampler,tap,0)*weight;
        total+=weight;
    }
    result=sum/max(1e-6,total);
    moments=weighted/max(1e-6,total);
    }
    return result;
}
#endif
