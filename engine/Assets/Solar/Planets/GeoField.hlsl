#ifndef SOL_GEO_FIELD
#define SOL_GEO_FIELD
#include "../Renderer/Frame.hlsl"

Texture2D<float4> _GeoBase;
Texture2D<float4> _GeoColor;
Texture2D<float4> _GeoLookup;
Texture2DArray<float4> _GeoPages;
Texture2D<float> _GeoSurvey;
Texture2D<float4> _GeoCover;
Texture2D<float4> _GeoPhoto;
float4 _GeoAxisX,_GeoAxisY,_GeoAxisZ,_GeoFeatures;

float GeoWindow(float3 d,out float2 uv) {
    uv=0;
    float result=0;
    float z=dot(d,_GeoAxisZ.xyz);
    [branch] if(_GeoAxisZ.w>0 && z>.99970) {
        float2 xy=float2(dot(d,_GeoAxisX.xyz),-dot(d,_GeoAxisY.xyz))*(GeoRadius/(z*_GeoAxisX.w*_GeoAxisY.w));
        uv=.5+xy;
        result=_GeoAxisZ.w*SolFall(.68,.94,2*max(abs(xy.x),abs(xy.y)));
    }
    return result;
}
float GeoCoverage(float2 uv,float fade,inout float2 field) {
    float w=0;
    [branch] if(fade>0 && _GeoFeatures.x>.5) {
        float4 c=_GeoCover.SampleLevel(sol_linear_clamp_sampler,uv,0);
        w=fade*c.a;
        field=lerp(field,float2(c.r,(128+127*c.b-128*c.g)/255),w);
    }
    return w;
}

float GeoSurvey(float3 p,float spacing,float baseHeight,inout float water){
    float h=baseHeight;
    float d=dot(p,_GeoAxisZ.xyz);
    [branch] if(_GeoAxisZ.w>0 && d>.99970 && spacing<228){
        float2 xy=float2(dot(p,_GeoAxisX.xyz),-dot(p,_GeoAxisY.xyz))*(GeoRadius/(d*_GeoAxisX.w));
        float edge=max(abs(xy.x),abs(xy.y))*2/_GeoAxisY.w;
        [branch] if(edge<.94){
            float w=_GeoAxisZ.w*SolFall(.68,.94,edge)*SolFall(42,228,spacing);
            float2 coord=xy+(_GeoAxisY.w-1)*.5;
            int2 k=(int2)floor(coord);
            float2 t=frac(coord);
            float a=lerp(_GeoSurvey.Load(int3(k,0)),_GeoSurvey.Load(int3(k+int2(1,0),0)),t.x);
            float b=lerp(_GeoSurvey.Load(int3(k+int2(0,1),0)),_GeoSurvey.Load(int3(k+1,0)),t.x);
            h=lerp(h,lerp(a,b,t.y)*65535-16384,w);
            [branch] if(_GeoFeatures.x>.5 && spacing<78) {
                float4 c=_GeoCover.SampleLevel(sol_linear_clamp_sampler,.5+xy/_GeoAxisY.w,0);
                water=lerp(water,c.r,w*c.a);
            }
        }
    }
    return h;
}

float3 GeoWorld(float3 v) {
    return _SolF[60].xyz*v.x+_SolF[61].xyz*v.y+_SolF[62].xyz*v.z;
}
float3 GeoAt(float2 xz) {
    return normalize(_SolF[58].xyz+(_SolF[57].xyz*xz.x+_SolF[59].xyz*xz.y)/GeoRadius);
}
float2 GeoUV(float3 d) {
    float horizontal=length(d.xz);
    float east=atan2(d.x,horizontal>1e-10?-d.z:1);
    return float2(.5+east/SolTau,clamp(.5-atan2(d.y,max(1e-10,horizontal))/SolPi,.00019,.99981));
}
float GeoHeight(float2 rg) {return dot(rg,float2(65280,255))-16384;}
float4 GeoBaseField(float3 d) {
    return _GeoBase.SampleLevel(sol_linear_repeat_sampler,GeoUV(d),0);
}
float3 GeoCube(float3 p) {
    float3 a=abs(p);
    float2 q;int f;
    if(a.z>=a.x && a.z>=a.y){
        f=p.z<0?0:2;
        q=float2(f==0?p.x:-p.x,-p.y)/a.z;
    } else if(a.x>=a.y){
        f=p.x>0?1:3;
        q=float2(f==1?p.z:-p.z,-p.y)/a.x;
    } else{
        f=p.y>0?4:5;
        q=float2(p.x,f==4?-p.z:p.z)/a.y;
    }
    return float3(saturate(.5+q/(.75+sqrt(.5625+abs(q)))),f);
}
struct GeoPage {
    float2 uv;
    int layer;
    float weight;
};
GeoPage GeoFind(float3 cube,bool parent) {
    uint n=(uint)(parent?_SolF[63].z:_SolF[63].y);
    uint start=parent?0u:6u*(uint)_SolF[63].z*(uint)_SolF[63].z;
    float2 uv=cube.xy*n;
    uint2 b=min((uint2)uv,n-1);
    uint id=start+((uint)cube.z*n+b.y)*n+b.x;
    float2 index=_GeoLookup.Load(int3(id&255u,id>>8,0)).rg;
    GeoPage o;
    o.uv=((uv-(float2)b)*480+4)/488;
    o.layer=max(0,(int)round(index.r*255)-1);
    o.weight=index.g;
    return o;
}
float4 GeoField(GeoPage page) {
    return _GeoPages.SampleLevel(sol_linear_clamp_sampler,float3(page.uv,page.layer),0);
}
// Interpolating the 16-bit height as one number avoids texture-unit
// fractional quantisation in steep terrain close to the observer.
float3 GeoTap(int2 p,int layer) {
    float4 t=_GeoPages.Load(int4(p,layer,0));
    return float3(GeoHeight(t.rg),t.ba);
}
float3 GeoAccurate(GeoPage pg) {
    float2 pos=pg.uv*488-.5;
    int2 ij=(int2)floor(pos);
    float2 t=frac(pos);
    float3 a=lerp(GeoTap(ij,pg.layer),GeoTap(ij+int2(1,0),pg.layer),t.x);
    float3 b=lerp(GeoTap(ij+int2(0,1),pg.layer),GeoTap(ij+1,pg.layer),t.x);
    return lerp(a,b,t.y);
}

float GeoHash(int3 cell) {
    uint3 u=asuint(cell);
    return SolRandom(u.x*0x9e3779b1u+u.y*0x85ebca77u+u.z*0x632be59bu)*2-1;
}
float GeoNoise(float3 p) {
    int3 i=(int3)floor(p);
    float3 t=frac(p); t=t*t*(3-2*t);
    int3 x=int3(1,0,0),y=x.zxy,z=x.yzx;
    float a=lerp(lerp(GeoHash(i),GeoHash(i+x),t.x),lerp(GeoHash(i+y),GeoHash(i+x+y),t.x),t.y);
    i+=z;
    float b=lerp(lerp(GeoHash(i),GeoHash(i+x),t.x),lerp(GeoHash(i+y),GeoHash(i+x+y),t.x),t.y);
    return lerp(a,b,t.z);
}
float GeoRocks(float3 d,float height,float water,float spacing){
    float land=SolFall(.01,.76,water);
    float scale=SolBody==0?.16+.84*smoothstep(120,2700,height):.65;
    float3 p=d*(GeoRadius/128);
    float rough=8*GeoNoise(p)*SolFall(22,78,spacing);
    [branch] if(spacing<24)rough+=3.1*GeoNoise(p*3)*SolFall(8,24,spacing);
    [branch] if(spacing<8)rough+=.94*GeoNoise(p*9)*SolFall(3,8,spacing);
    [branch] if(spacing<3)rough+=.28*GeoNoise(p*27)*SolFall(1.3,3,spacing);
    return rough*(land*scale);
}
float GeoElevation(float2 xz,float spacing) {
    float3 p=GeoAt(xz);
    float3 uv=GeoCube(p);
    float h=0;
    float a=0;
    [branch] if(spacing<940){
        GeoPage fine=GeoFind(uv,false);
        a=fine.weight*SolFall(165,940,spacing);
        [branch] if(a>0) {
            float3 t=GeoAccurate(fine);
            h=GeoSurvey(p,spacing,t.x,t.y);
            [branch] if(spacing<78 && t.y<.76)h+=GeoRocks(p,h,t.y,spacing);
            a=saturate(a);
        }
    }
    [branch] if(a<1) {
        GeoPage mid=GeoFind(uv,true);
        float w=mid.weight*SolFall(1200,6200,spacing);
        float lower=0;
        [branch] if(w<1)lower=GeoHeight(GeoBaseField(p).rg);
        [branch] if(w>0)lower=lerp(lower,GeoAccurate(mid).x,w);
        h=lerp(lower,h,a);
    }
    return h;
}
#endif
