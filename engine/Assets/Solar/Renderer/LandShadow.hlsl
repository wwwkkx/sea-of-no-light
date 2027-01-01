#ifndef SOL_LAND_SHADOW
#define SOL_LAND_SHADOW
float PCF(float3 q,float bias,int c) {
    float size=_SolF[16].w;
    float2 uv=q.xy*float2(.5,-.5)+.5;
    float2 at=uv*size-.5;
    float2 f=frac(at);
    int2 p=int2(floor(at))+int2(c*(int)size,0);
    float4 taps=float4(_SolLightDepth.Load(int3(p,0)), _SolLightDepth.Load(int3(p+int2(1,0),0)),
         _SolLightDepth.Load(int3(p+int2(0,1),0)), _SolLightDepth.Load(int3(p+int2(1,1),0)));
    float4 offset=taps-q.z;
    float4 hit=smoothstep(bias*.35,bias,offset);
    float hard=lerp(lerp(hit.x,hit.y,f.x),lerp(hit.z,hit.w,f.x),f.y);
    [branch] if(SolTier>=2) {
        // Estimate penumbra from caster-to-receiver distance in metres.
        // Both cascades share the same angular disc. Search in shadow
        // space so a moving camera cannot rotate the filter on the floor.
        float metres=2*(c==0?_SolF[17].w:_SolF[18].w)/size;
        float stepUV=min(10.5,16.5/metres)/size;
        float2 scale=float2(.5,1);
        float2 center=(uv+float2(c,0))*scale;
        float2 s=scale*stepUV;
        float4 search=float4(
            _SolLightDepth.SampleLevel(sol_point_clamp_sampler,center+s*float2(-.72,-.61),0),
            _SolLightDepth.SampleLevel(sol_point_clamp_sampler,center+s*float2(.58,-.79),0),
            _SolLightDepth.SampleLevel(sol_point_clamp_sampler,center+s*float2(.77,.59),0),
            _SolLightDepth.SampleLevel(sol_point_clamp_sampler,center+s*float2(-.64,.72),0))-q.z;
        float4 distant=step(max(24.0/65000,bias*2.2),search);
        float4 first=step(bias,offset);
        float hits=dot(first+distant,1);
        float distance=65000*(dot(first,offset)+dot(distant,search))/max(hits,1);
        float angle=SolGeographic && SolBody>=2?_SolF[70].x:SolBody==1?.016:SolBody==2?.021:.0095;
        float radiusPx=min(c==0?11:4.5,distance*angle/metres);
        [branch] if(hits>=.5 && hits<=7.5 && radiusPx>=.69) {
            float2 dir=float2(.79335,.60876);
            int count=SolTier==2 ? 8 : 14;
            float soft=0;
            [loop]for(int i=0;i<count;i++) {
                float r=sqrt((i+.57)/count)*radiusPx;
                float2 atUV=center+scale*dir*(r/size);
                float4 kernel=_SolLightDepth.GatherRed(sol_point_clamp_sampler,atUV)-q.z;
                float allowance=bias*(1+.77*r);
                soft+=dot(smoothstep(allowance*.35,allowance,kernel),.25);
                dir=float2(-.737369*dir.x-.67549*dir.y,.67549*dir.x-.737369*dir.y);
            }
            hard=lerp(hard,(soft+hard*.48)/(count+.48),smoothstep(.69,1.85,radiusPx));
        }
    }
    return 1-hard;
}
float SolVisibility(float3 p,float3 n) {
    float3 nearQ=SunCoords(p+n*.56,0);
    float3 farQ=SunCoords(p+n*3.4,1);
    float r=max(abs(nearQ.x),abs(nearQ.y));
    float s=max(abs(farQ.x),abs(farQ.y));
    float bias=(.66+2.4*(1-saturate(dot(n,SolSun))))/65000;
    float direct=s>=.99?1:lerp(PCF(farQ,bias*7.5,1),1,smoothstep(.81,.985,s));
    if(r<.99)direct=lerp(PCF(nearQ,bias,0),direct,smoothstep(.80,.985,r));
    return direct;
}
#endif
