#ifndef WS_LAUNCH_CONTACTS
#define WS_LAUNCH_CONTACTS

// The blocker maps store the maximum reversed, linear light depth in
// each cell. Two gathers per axis implement a smooth 3 x 3 tent without
// relying on comparison samplers, a particular depth format or screen noise.
float LiftTent(Texture2D<float> atlas,float2 uv,float size,float test,float softness)
{
    float2 address=uv*size-.5;
    float2 base=floor(address+.5);
    float2 f=address-base;
    float2 lo=.5-f,hi=.5+f;
    float2 a=(base+.031)/size,b=(base+1.031)/size;
    float4 nw=atlas.GatherRed(sol_point_clamp_sampler,a);
    float4 ne=atlas.GatherRed(sol_point_clamp_sampler,float2(b.x,a.y));
    float4 sw=atlas.GatherRed(sol_point_clamp_sampler,float2(a.x,b.y));
    float4 se=atlas.GatherRed(sol_point_clamp_sampler,b);
    // Gather order is lower-left, lower-right, upper-right, upper-left.
    float3 top=smoothstep(-softness,softness,test-float3(nw.wz,ne.z));
    float3 mid=smoothstep(-softness,softness,test-float3(nw.xy,ne.y));
    float3 low=smoothstep(-softness,softness,test-float3(sw.xy,se.y));
    return .25*dot(lo.y*top+mid+hi.y*low,float3(lo.x,1,hi.x));
}
float LiftShadowAt(Texture2D<float> atlas,float3 q,float size,float stepZ)
{
    float2 uv=q.xy*float2(.5,-.5)+.5;
    return LiftTent(atlas,uv,size,q.z*.5+.5+.17*stepZ,.49*stepZ);
}
float LiftVisibility(float3 p,float3 n,float cosine)
{
    if(_LiftSpots.x>.5)return 1;
    float visibility=1,blend=0,broad=1;
    float3 offset=n*(.31+1.09*(1-cosine))+.163*_LiftSun.xyz;
    [branch] if(_LiftDim.x>0){
        float footprint=2*_LiftDim.y/_LiftDim.x;
        float3 q=mul(_LiftClose,float4(p+footprint*offset,1)).xyz;
        blend=1-smoothstep(.852,.991,max(abs(q.z),max(abs(q.x),abs(q.y))));
        if(blend>.001)
            visibility=LiftShadowAt(_LiftDetailMap,q,_LiftDim.x,footprint/(2*_LiftDim.z));
    }
    [branch] if(blend<.999 && _LiftDim.w>0){
        float footprint=1406/_LiftDim.w;
        float3 w=mul(_LiftLarge,float4(p+footprint*offset,1)).xyz;
        if(max(abs(w.x),abs(w.y))<.994)
            broad=LiftShadowAt(_LiftBroadMap,w,_LiftDim.w,footprint/1860);
    }
    // A 132 m staging frustum misses narrow stringers at 32 mm per
    // texel. The local map has the same caster depth and 3.23 mm texels.
    // Widen the tent symmetrically without stochastic frame-to-frame taps.
    [branch] if(_LiftMicroDim.x>0){
        float pitch=2*_LiftMicroDim.y/_LiftMicroDim.x;
        float3 q=mul(_LiftInsert,float4(p+pitch*offset,1)).xyz;
        float use=1-smoothstep(.783,.965,max(abs(q.z),max(abs(q.x),abs(q.y))));
        [branch] if(use>.001){
            float2 uv=q.xy*float2(.5,-.5)+.5;
            float cell=pitch/(2*_LiftMicroDim.z);
            float threshold=q.z*.5+.5+cell*.365;
            float2 off=float2(.686,.337)/_LiftMicroDim.x;
            float2 rot=float2(-off.y,off.x);
            float a=LiftTent(_LiftInsertMap,uv+off,_LiftMicroDim.x,threshold,.67*cell);
            float b=LiftTent(_LiftInsertMap,uv-off,_LiftMicroDim.x,threshold,.67*cell);
            float c=LiftTent(_LiftInsertMap,uv+rot,_LiftMicroDim.x,threshold,.67*cell);
            float d=LiftTent(_LiftInsertMap,uv-rot,_LiftMicroDim.x,threshold,.67*cell);
            visibility=lerp(visibility,.25*(a+b+c+d),use);
            blend=lerp(blend,1,use);
        }
    }
    float confidence=1-smoothstep(.337,.571,_LiftWork.w);
    return lerp(1,lerp(broad,visibility,blend),confidence);
}

// Both finite-throw lamps use the same projection as ShadowVert. The
// normal offset follows the *projected* texel footprint. It therefore shrinks
// on the nearby lattice instead of detaching shadows from narrow posts.
float LiftFloodMap(Texture2D<float> atlas,float4x4 transform,float dim,
    float halfWidth,float3 p,float3 n,float cosine)
{
    if(dim<1)return 1;
    float w=mul(transform,float4(p,1)).w;
    if(w<=.023 || w>=3.98)return 1;
    float cell=2*halfWidth*w/dim;
    float3 samplePoint=p+n*(cell*(.445+1.17*(1-cosine)));
    float4 q=mul(transform,float4(samplePoint,1));
    float2 u=q.xy/max(.001,q.w);
    float fall=1-smoothstep(.924,.994,max(abs(u.x),abs(u.y)));
    float stepZ=.509*w/dim;
    float shadow=LiftShadowAt(atlas,float3(u,q.z),dim,stepZ);
    return lerp(1,shadow,fall*smoothstep(.571,.847,_LiftWork.w));
}
float3 LiftTrench(float3 p)
{
    return float3(.96592583*p.x-.25881905*p.z,p.y,.25881905*p.x+.96592583*p.z);
}
float LiftSteamBlock(float3 p,float3 d,float head,float rise,float side)
{
    float3 center=float3(.594*head*side,2.643+.389*rise,.034*head*side);
    float3 size=float3(2.48+.411*head,1.875+.441*rise,2.29+.249*head);
    float3 offset=(p-center)/size;
    float3 along=d/size;
    float dist=max(0,-dot(offset,along)/max(.000001,dot(along,along)));
    float3 closest=offset+dist*along;
    return 1-smoothstep(.076,1.399,dot(closest,closest));
}
// Project the moving banks of spray onto the pad. The time functions
// follow the bounds of the volume pass, avoiding additional density maps.
float LiftMistShade(float3 station,float3 light,float time)
{
    if(time<=-1.408 || time>=18.7 || station.y>176)return 1;
    [branch] if(_WaterArea.w>.5){
        float3 x=LiftTrench(station);
        float3 dir=LiftTrench(light);
        if(any(abs(x)>_WaterArea.xyz+56.))return 1;
        float tau=0;
        // Attenuation between a surface point and a floodlight.
        [unroll] for(int k=0;k<6;k++){
            float length=1.6+1.28*k*k;
            float3 probe=x+dir*length;
            if(all(abs(probe)<_WaterArea.xyz))
                tau+=LiftMixture(probe).r*max(2.1,2.56*k);
        }
        return .106+.894*exp2(-1.194*tau);
    }
    float age=max(0,time+1.408);
    float head=10+135*(1-exp(-.312*age))+66*(1-exp(-.058*age));
    float rise=4+47*(1-exp(-.207*age))+89*(1-exp(-.069*age));
    float late=max(0,time-4.812);
    float opacity=smoothstep(.162,1.211,age)*(1-smoothstep(5.1,18.7,time));
    float3 p=LiftTrench(station)-float3(.684*age+1.761*late,1.783*late,-.935*age-.811*late);
    float3 d=LiftTrench(light);
    float block=LiftSteamBlock(p,d,head,rise,1)+LiftSteamBlock(p,d,head,rise,-1);
    return exp2(-1.747*block*opacity);
}

float LiftOccluder(float2 p,float2 shift,float depth,float3 ray,float3 n,
    float2 metric,float invDistance)
{
    int2 texel=(int2)floor(p+shift);
    float z=_LiftContact.Load(int3(texel,0)).x;
    if(z<=0)return 0;
    float h=rcp(max(1e-12,z));
    float2 screenOffset=(texel+.5-p)*metric;
    float3 delta=ray*(h-depth)+(screenOffset.x*SolR-screenOffset.y*SolU)*h;
    float dist=dot(delta,delta);
    float range=saturate(1-dist*invDistance);
    float cosine=dot(n,delta)*rsqrt(max(1.e-12,dist));
    return saturate((cosine-.093)*1.101)*range*range;
}
float LiftContactShade(float2 pixel,float3 p,float3 n,bool vehicle)
{
    if(_LiftPixel.x<1)return 1;
    float depth=max(.0001,dot(p,SolF));
    float2 metric=2*SolLens()*_LiftPixel.zw;
    float scale=max(1.e-7,_LiftSurface.w);
    float cell=depth*metric.y;
    float metres=cell/scale;
    float fade=1-smoothstep(vehicle?.176:.41,vehicle?.51:1.481,metres);
    if(fade<.002)return 1;
    float2 address=pixel*SolInv*_LiftPixel.xy;
    float center=_LiftContact.Load(int3(int2(address),0)).x;
    float agreement=abs(center*depth-1)*depth/max(cell,1.e-7);
    fade*=1-smoothstep(1.23,4.36,agreement);
    if(fade<.002)return 1;
    float3 along=p/depth;
    float reach=scale*clamp(9.73*metres,vehicle?.104:.284,vehicle?1.54:5.73);
    float invDistance=rcp(max(1.e-14,reach*reach));
    float outer=clamp(.412*reach/max(1.e-7,cell),2.25,6.13);
    // Two fixed annuli interleave sampling directions. This pass contains
    // no stochastic term or screen-space colour history to trail the vehicle.
    float sum=0;
    sum+=LiftOccluder(address,float2(1.51,.29),depth,along,n,metric,invDistance);
    sum+=LiftOccluder(address,float2(-.29,1.51),depth,along,n,metric,invDistance);
    sum+=LiftOccluder(address,float2(-1.51,-.29),depth,along,n,metric,invDistance);
    sum+=LiftOccluder(address,float2(.29,-1.51),depth,along,n,metric,invDistance);
    sum+=LiftOccluder(address,float2(.59,.81)*outer,depth,along,n,metric,invDistance);
    sum+=LiftOccluder(address,float2(-.81,.59)*outer,depth,along,n,metric,invDistance);
    sum+=LiftOccluder(address,float2(-.59,-.81)*outer,depth,along,n,metric,invDistance);
    sum+=LiftOccluder(address,float2(.81,-.59)*outer,depth,along,n,metric,invDistance);
    return lerp(1,exp2(-.681*sum),fade);
}
#endif
