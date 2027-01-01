#ifndef WS_FRAME
#define WS_FRAME
// Matched by SolarFrame.Fill. Clip Y is positive up, texture Y is positive down.
float4 _SolF[72];
#define SolChart (_SolF[22].x>.5)
#define SolGeographic (_SolF[63].x>.5)
#define GeoDatum _SolF[57].w
#define GeoRadius _SolF[58].w
#define SolSize _SolF[0].xy
#define SolInv _SolF[0].zw
#define SolR _SolF[1].xyz
#define SolU _SolF[2].xyz
#define SolF _SolF[3].xyz
#define SolTime _SolF[3].w
#define SolEye _SolF[4].xyz
#define SolRadius _SolF[4].w
#define SolBody ((int)_SolF[5].x)
#define SolTier ((int)_SolF[5].y)
#define SolSpace _SolF[5].z
#define SolSurface _SolF[5].w
#define SolJitter _SolF[6].xy
#define SolNear _SolF[6].z
#define SolFar _SolF[6].w
#define SolSun _SolF[12].xyz
#define SolKey _SolF[13].xyz
#define SolAmbient _SolF[14].xyz
#define SolOutput _SolF[15].zw
#define SolMotion _SolF[7].w
#define SolPi 3.14159265359
#define SolTau 6.28318530718
#define SolJitterUv (SolJitter * float2(1,-1) * SolInv)
SamplerState sol_linear_clamp_sampler;
SamplerState sol_linear_repeat_sampler;
SamplerState sol_point_clamp_sampler;
float2 SolLens() {return float2(_SolF[1].w,_SolF[2].w);}
float3 SolCamera(float3 p) {return float3(dot(SolR,p),dot(SolU,p),dot(SolF,p));}
float3 SolDir(float2 uv) {
    float2 q=(uv*float2(2,-2)+float2(-1,1))*SolLens();
    return normalize(SolF + q.x*SolR + q.y*SolU);
}
float SolDeviceZ(float z) {
    return saturate(SolNear*(SolFar-z) / (max(1e-5,z)*(SolFar-SolNear)));
}
float4 SolProject(float3 rel) {
    float3 pos=SolCamera(rel);
    return float4(pos.xy/SolLens()-2.0*SolJitter*SolInv*pos.z,
        SolNear*(SolFar-pos.z)/(SolFar-SolNear),pos.z);
}
float2 SolMotionAt(float2 uv, float3 rel, float weight) {
    float3 p=rel+_SolF[11].xyz*weight;
    float prevZ=max(1e-6,dot(_SolF[10].xyz,p));
    float2 ndc=float2(dot(_SolF[8].xyz,p),dot(_SolF[9].xyz,p))/
        (prevZ*float2(_SolF[8].w,_SolF[9].w));
    float2 prevUv=ndc*float2(.5,-.5)+.5;
    return clamp(uv-prevUv,-.99,.99)*_SolF[11].w;
}
float2 SolTurn(float2 p, float a) {float s,c;sincos(a,s,c);return float2(p.x*c-p.y*s,p.x*s+p.y*c);}
uint SolHash(uint s) {
    s=(s^(s>>16))*0x7feb352du;
    s=(s^(s>>15))*0x846ca68bu;
    return s^(s>>16);
}
float SolRandom(uint s) {return (SolHash(s)>>8)*(1.0/16777216.0);}
float SolHash2(float2 p) {
    uint2 u=asuint((int2)floor(p));
    return SolRandom(u.x*0x9e3779b1u+u.y*0x85ebca77u+17u);
}
float SolHash3(float3 p) {
    p=frac(p*.1031);p+=dot(p,p.yzx+33.33);
    return frac((p.x+p.y)*p.z);
}
float SolNoise(float3 p) {
    float3 i=floor(p), f=frac(p); f=f*f*(3-2*f);
    float4 a=float4(SolHash3(i),SolHash3(i+float3(0,1,0)),SolHash3(i+float3(0,0,1)),SolHash3(i+float3(0,1,1)));
    i.x+=1;
    float4 b=float4(SolHash3(i),SolHash3(i+float3(0,1,0)),SolHash3(i+float3(0,0,1)),SolHash3(i+float3(0,1,1)));
    float4 m=lerp(a,b,f.x);
    float2 n=lerp(m.xz,m.yw,f.y);
    return lerp(n.x,n.y,f.z);
}
float SolFbm(float3 p) {
    float h=0,a=.53;
    [unroll]for(int i=0;i<4;i++){h+=a*SolNoise(p);p=p.yzx*2.07+17.84;a*=.49;}
    return h;
}
float SolMax(float3 a) {return max(a.x,max(a.y,a.z));}
float SolSquare(float x) {return x*x;}
float SolFall(float x,float y,float z){return 1.0-smoothstep(x,y,z);}
struct SolVary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;};
SolVary SolTriangle(uint i:SV_VertexID) {
    SolVary o;
    o.uv=float2((i<<1)&2,i&2);
    o.pos=float4(o.uv*float2(2,-2)+float2(-1,1),0,1);
    return o;
}
#endif
