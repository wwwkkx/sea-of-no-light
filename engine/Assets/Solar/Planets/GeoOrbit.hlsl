#ifndef SOL_GEO_ORBIT
#define SOL_GEO_ORBIT
#include "GeoMetric.hlsl"

float GeoMip() {
    float groundStep=SolEye.y*SolLens().y*2*SolInv.y;
    return clamp(log2(max(1,groundStep*_SolF[63].w/(SolTau*GeoRadius))),0,5);
}

float3 GeoSurfaceTint(float3 inputColor,float latitude,float elevation,float water,float ice) {
    if(SolBody==1) {
        float3 rust=inputColor*float3(1.02,.91,.89);
        float frost=saturate(ice+.18*smoothstep(14500,20400,elevation));
        return lerp(rust,float3(.68,.765,.83),frost);
    }
    float3 soil=max(inputColor,float3(.015,.022,.014));
    float forest=smoothstep(.001,.043,soil.g-soil.r*.93);
    soil=lerp(soil,soil*float3(1.13,1.15,.89)+float3(.016,.034,.006),forest);
    float sheet=max(ice,.83*smoothstep(5370,6740,elevation+210*abs(latitude)));
    float3 land=lerp(soil,float3(.76,.836,.896),sheet);
    float depth=saturate((.6-water)*2+.23+inputColor.g*2.5);
    float3 sea=lerp(float3(.003,.026,.085),float3(.016,.184,.233),depth*depth);
    float packIce=smoothstep(.986,.9998,abs(latitude));
    sea=lerp(sea,float3(.42,.55,.63),packIce*.73);
    return lerp(land,sea,water);
}

// Find the neighbour's current visibility near the edges of a resident
// tile. Leaving a cube face uses its actual neighbour, including at a
// rotated polar junction. In the interior no additional lookup is issued.
float GeoNextPage(float3 cube,float2 stepToEdge,bool parent){
    cube.xy+=stepToEdge;
    [branch] if(any(cube.xy<0) || any(cube.xy>=1)){
        float3 u,v;
        GeoFaceBasis((int)cube.z,u,v);
        float2 p=cube.xy-.5;
        float2 q=p*(1.5+abs(p));
        cube=GeoCube(cross(u,v)+u*q.x+v*q.y);
    }
    return GeoFind(cube,parent).weight;
}
float GeoPageBoundary(float3 cube,float2 uv,float weight,float count,bool parent) {
    float2 pos=(uv*488-4)/480-.5;
    float2 a=smoothstep(.382,.50,abs(pos));
    float2 offset=sign(pos)*.127/count;
    float clipWeight=weight;
    [branch] if(a.x>0){
        float x=GeoNextPage(cube,float2(offset.x,0),parent);
        clipWeight=min(clipWeight,lerp(weight,min(weight,x),a.x));
    }
    [branch] if(a.y>0){
        float y=GeoNextPage(cube,float2(0,offset.y),parent);
        clipWeight=min(clipWeight,lerp(weight,min(weight,y),a.y));
    }
    return clipWeight;
}

// At 100 km a 60 degree view spans about 115 km vertically. On Earth
// the global texture alone has only 16 cells across that view. Use the
// same resident pages as the flight deck. Weights depend on range and
// the ground footprint. A zoom only changes the sampling bandwidth.
void GeoOrbitData(float3 n,float3 d,float3 ray,inout float4 terrain,inout float3 albedo,
                  inout float relief,out float ridge,out float authority) {
    ridge=0;
    authority=0;
    float along=length(n-float3(0,1,0))*GeoRadius;
    float height=SolEye.y+max(0,GeoDatum);
    float range=sqrt(height*height+(1+height/GeoRadius)*along*along);
    float pixel=2*SolLens().y*SolInv.y*range/max(.29,-dot(n,ray));
    float useParent=SolFall(378000,743000,along)*SolFall(482000,1220000,height)
                   *SolFall(1420,3480,pixel);
    [branch] if(useParent<=0)return;
    float3 cube=GeoCube(d);
    float3 key=GeoWorld(SolSun);
    GeoPage parent=GeoFind(cube,true);
    GeoPage fine=GeoFind(cube,false);
    float useChild=SolFall(96000,175000,along)*SolFall(198000,453000,height)
                  *SolFall(SolBody==0?213:344,SolBody==0?533:797,pixel);
    float4 field=terrain;
    if(SolBody==0)field.a=(128+127*field.a)/255;
    float3 rgb=albedo;
    float grade=relief;
    [branch] if(parent.weight>0){
        float w=GeoPageBoundary(cube,parent.uv,parent.weight,_SolF[63].z,true);
        float4 t=GeoField(parent);
        field=lerp(field,t,w);
        authority=w;
        if(SolBody==0){
            float3 srgb=_GeoPages.SampleLevel(sol_linear_clamp_sampler,float3(parent.uv,parent.layer+60),0).rgb;
            float3 colour=srgb*(srgb*(srgb*.305306+.682171)+.012523);
            rgb=lerp(rgb,colour,w);
        }
        float3 taps=GeoSlopeTaps(parent,GeoHeight(t.rg),lerp(1.01,2.6,smoothstep(530,2450,pixel)));
        float3 gradient=GeoGradeWorld(cube,d,taps.xy,_SolF[63].z);
        grade=lerp(grade,dot(gradient,key),w);
        ridge=w*clamp(.0053*taps.z,-1,1);
    }
    [branch] if(fine.weight*useChild>0){
        float w=GeoPageBoundary(cube,fine.uv,fine.weight,_SolF[63].y,false)*useChild;
        float4 t=GeoField(fine);
        field=lerp(field,t,w);
        authority=max(authority,w);
        float3 taps=GeoSlopeTaps(fine,GeoHeight(t.rg),lerp(1.06,2.65,smoothstep(114,610,pixel)));
        float3 gradient=GeoGradeWorld(cube,d,taps.xy,_SolF[63].y);
        grade=lerp(grade,dot(gradient,key),w);
        ridge=lerp(ridge,clamp(taps.z*(SolBody==0?.024:.015),-1,1),w);
        [branch] if(SolBody==1 && _GeoFeatures.z>.5 && pixel<409){
            float red=GeoViking(fine);
            float contrast=clamp(red-121./255,-.32,.32);
            float gain=w*SolFall(148,409,pixel)*smoothstep(.012,.07,red)*(1-.79*field.a);
            rgb*=lerp(1,exp2(float3(2.74,3.24,3.41)*contrast),gain);
        }
    }
    if(SolBody==0)field.a=saturate((field.a*255-128)/127);
    terrain=lerp(terrain,field,useParent);
    albedo=lerp(albedo,rgb,useParent);
    relief=lerp(relief,grade,useParent);
    ridge*=useParent;
    authority*=useParent;
}

float3 GeoGlobe(float3 n,float3 ray) {
    float3 d=normalize(GeoWorld(n));
    float2 uv=GeoUV(d);
    float mip=GeoMip();
    float4 reflectance=_GeoColor.SampleLevel(sol_linear_repeat_sampler,uv,mip);
    float4 terrain=_GeoBase.SampleLevel(sol_linear_repeat_sampler,uv,0);
    float l=dot(n,SolSun);
    float3 hue=SolHue(SolBody);
    // Derive long-range hill shading from physical metre differences.
    float px=rcp(_SolF[63].w);
    float2 east=float2(px,0),south=float2(0,2*px);
    float dx=GeoHeight(_GeoBase.SampleLevel(sol_linear_repeat_sampler,uv+east,0).rg)-
             GeoHeight(_GeoBase.SampleLevel(sol_linear_repeat_sampler,uv-east,0).rg);
    float dz=GeoHeight(_GeoBase.SampleLevel(sol_linear_repeat_sampler,uv+south,0).rg)-
             GeoHeight(_GeoBase.SampleLevel(sol_linear_repeat_sampler,uv-south,0).rg);
    float3 key=GeoWorld(SolSun);
    float3 e=normalize(float3(-d.z,0,d.x)+float3(1e-6,0,0));
    float relief=(dx*dot(e,key)-dz*dot(cross(e,d),key))/(GeoRadius*SolTau*2*px);
    float ridge=0,authority=0;
    float3 albedo=reflectance.rgb;
    [branch] if(SolBody<=1 && SolTier>0 && SolEye.y<1220000 && _SolF[63].y>0)
        GeoOrbitData(n,d,ray,terrain,albedo,relief,ridge,authority);
    float elevation=GeoHeight(terrain.rg);
    float water=SolBody==0?smoothstep(.17,.90,terrain.b):0;
    float3 ground=GeoSurfaceTint(albedo,d.y,elevation,water,terrain.a);
    float slope=saturate(l-.92*relief*(1-water));
    float daylight=smoothstep(-.01,.24,l);
    // Keep the DEM's fine convexity in low relief, even with overhead
    // sunlight. Use the true gradient for directional lighting.
    float form=ridge*(SolBody==0?.51:.68)-clamp(relief,-.65,.65)*.66*authority;
    ground*=exp2(form*daylight*(1-water));
    float rim=pow(1-saturate(-dot(n,ray)),3.4);
    float3 c=ground;
    [branch] if(SolBody==0){
        float4 facets=SolWeather(d*6.7+float3(.211,.19,.07),d,1.18);
        float3 ripple=normalize(n+.04*(facets.abg-.5));
        float glint=pow(saturate(dot(reflect(ray,ripple),SolSun)),157);
        c+=float3(.75,.695,.58)*water*glint*(.35+.52*facets.a);
        [branch] if(SolEye.y>38000 && _SolF[64].w!=1) {
            float orbital=smoothstep(38000,209000,SolEye.y);
            float overcast=_SolF[64].w==2?1:0;
            float resolution=max(1,SolEye.y*SolLens().y*2*SolInv.y);
            float incidence=max(.097,-dot(ray,n));
            float level=max(0,log2(resolution*1024/(incidence*SolTau*GeoRadius)));
            float3 clouds=AstroCloudTop(d,key,c,l,level,overcast);
            c=lerp(c,clouds,orbital);
        }
    } else {
        float gust=SolWeather(d*.72+.005*SolTime,d,.78).r;
        c=lerp(c,float3(.64,.315,.145),(_SolF[64].w==1?.014:_SolF[64].w==2?.255:.075)*gust);
    }
    c*=.028+1.39*pow(slope,.8);
    c*=1-.31*SolSpace;
    c+=hue*rim*(.12+.69*saturate(l+.13));
    return max(0,c);
}
#endif
