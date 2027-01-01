#ifndef WS_ASCENT_SURFACE
#define WS_ASCENT_SURFACE
// The last camera receives photons after the local material response.
// VoyageCamera packs the frequency transfer into direct and ambient
// illumination. Recover local light at the emitter, then move the transfer to
// the outgoing radiance, including inspection lamps and their reflections.
// The disk, background and depth are already at the observer. Leave them alone.
float3 SolTransmission()
{
    return SolLastReceiver()?saturate(_LiftKey.xyz/float3(8.54,4.94,2.49)):float3(1,1,1);
}
float4 SolLocalKey()
{
    return SolLastReceiver()?float4(2.17,1.47,.823,0):_LiftKey;
}
float4 SolLocalAmbient()
{
    return SolLastReceiver()?float4(.182,.121,.082,0):_LiftAmbient;
}
float4 SolLocalDuty()
{
    float4 localDuty=_LiftDuty;
    // Redshift does not put the vehicle in a local eclipse.
    if(SolLastReceiver())localDuty.y=0;
    return localDuty;
}
#define _LiftKey (SolLocalKey())
#define _LiftAmbient (SolLocalAmbient())
#define _LiftDuty (SolLocalDuty())

#include "LaunchSkin.hlsl"
#include "LaunchContacts.hlsl"
#include "LaunchOptics.hlsl"
#include "LaunchLights.hlsl"

// A second radiance field in current camera coordinates. Store reciprocal
// linear depth at full precision and single-scatter outgoing radiance. There
// is intentionally no history between exposures or across a cut.
float4 ContactFrag(Payload i):SV_Target
{
    if(i.material==24u)discard;
    float3 n=normalize(i.normal);
    float side=dot(n,-i.rel)>0?1:-1;
    float access=side>0?i.transfer.x:i.transfer.y;
    n*=side;
    float cosL=saturate(dot(n,_LiftSun.xyz));
    float sun=0;
    [branch] if(cosL>.001 && SolMax(_LiftKey.rgb)>.0001)
        sun=cosL*LiftVisibility(i.rel,n,cosL)*FieldVisibility(i.rel);
    float3 tint=i.tint;
    uint m=i.material;
    if(m==4u)tint=lerp(tint,float3(.93,.518,.162),.66);
    float3 energy=_LiftKey.xyz*sun/SolPi+_LiftAmbient.xyz*(.18+.82*access);
    if(_LiftSpots.w>.5){
        float3 dir=normalize(_LiftWork.xyz+float3(.002,.003,.003));
        energy+=float3(.188,.172,.143)*saturate(dot(dir,n))*access;
    }
    float3 radiance=tint*energy;
    if(m==11u || m==20u)radiance+=tint*6.33;
    if(m==12u)radiance+=tint*1.67;
    if(m==13u)radiance+=float3(38.2,22.6,9.8)*saturate(_LiftSurface.x);
    return float4(rcp(max(.00001,dot(i.rel,SolF))),radiance);
}

// Cone-shaped specular lobe on actual, articulated hardware. Find the
// first front-to-back crossing of a receiver, then filter its reflected
// radiance by the footprint. Continue into the distant sky on misses.
float3 LiftReceiver(float3 env,float3 pos,float3 normal,float3 reflected,float rough)
{
    float3 origin=SolCamera(ApparentHull(pos));
    float3 ray=SolCamera(ApparentHull(reflected));
    float unit=max(1.e-7,_LiftSurface.w);
    float cell=2*SolLens().y*_LiftPixel.w*origin.z;
    float strength=SolFall(.33,.557,rough)*SolFall(.023,.145,cell/unit);
    if(strength<.008)return env;
    float2 scale=float2(.5,-.5)/SolLens();
    float2 offset=.5-SolJitterUv;
    float stride=max(.00063*unit,cell);
    float3 from=origin+SolCamera(normal)*(stride*1.47);
    float t=2.67*stride,prev=0;
    float reach=min(9.5*unit,.81*origin.z);
    [loop] for(int j=0;j<18;j++){
        float3 samplePos=from+ray*t;
        float2 uv=samplePos.xy*scale/max(samplePos.z,1.e-7)+offset;
        float fade=min(min(uv.x,uv.y),min(1-uv.x,1-uv.y));
        if(fade<=0 || t>reach || samplePos.z<SolNear)break;
        float4 hit=_LiftContact.Load(int3((int2)(uv*_LiftPixel.xy),0));
        float thickness=samplePos.z-rcp(max(1.e-12,hit.x));
        float span=max(2.9*cell,min(.185*unit,(t-prev)*1.32+cell));
        [branch] if(thickness>0 && thickness<span && t>stride*3.2){
            float weight=smoothstep(0,.058,fade)*SolFall(.19,1.,thickness/span);
            weight*=smoothstep(2.8,6.7,t/stride)*SolFall(.39,1.,t/reach);
            float lod=log2(1+1.83*rough*rough*t/stride);
            float4 cone=_LiftContact.SampleLevel(sol_linear_clamp_sampler,uv,clamp(lod,0,5.6));
            float3 incident=lerp(hit.yzw,cone.yzw,saturate(.72+lod*.31));
            return lerp(env,min(incident,float3(5,5,5)),.84*strength*weight);
        }
        prev=t;
        t=1.394*t+.873*stride;
    }
    return env;
}
float4 FlightFrag(Payload i):SV_Target
{
    float3 N=normalize(i.normal);
    float3 V=normalize(-i.rel);
    N*=dot(N,V)<0?-1:1;
    float3 dx=ddx(i.model),dy=ddy(i.model);
    float2 u=ddx(i.uv),v=ddy(i.uv);
    float2 footprint=max(abs(u)+abs(v),.000012);
    float pixel=max(.000012,sqrt(max(dot(dx,dx),dot(dy,dy))));
    // Differentiate in the part's own metre coordinates before rotating
    // into the camera frame. Folded wing panels and the inside of the
    // fairing may have opposite parameterisations on neighbouring faces.
    float orientation=u.x*v.y-u.y*v.x<0?-1:1;
    float3 tangent=mul((float3x3)_LiftPose,(dx*v.y-dy*u.y)*orientation);
    float3 across=mul((float3x3)_LiftPose,(dy*u.x-dx*v.x)*orientation);
    tangent-=N*dot(N,tangent);
    float3 fallback=cross(abs(N.y)>.923?float3(1,0,0):float3(0,1,0),N);
    tangent=normalize(dot(tangent,tangent)<1.e-29?fallback:tangent);
    float3 bitangent=cross(N,tangent);
    bitangent*=dot(bitangent,across)<0?-1:1;
    uint part=(uint)_LiftSurface.y;
    bool vehicle=(part>=18 && part<=33) || (part>=39 && part<=42);
    LiftMaterial skin=LiftSkin(i,footprint,pixel,vehicle);
    LiftLobe l=LiftBuildLobe(skin,N,tangent,bitangent,V);
    float contact=LiftContactShade(i.pos.xy,i.rel,N,vehicle);
    float ao=skin.cavity*lerp(1,contact,_LiftDuty.z);
    float visibility=dot(i.normal,V)>0?i.transfer.x:i.transfer.y;
    // Local geometric visibility follows the hardware through every joint.
    float openSky=lerp(.183,1,pow(saturate(visibility),1.18));
    [branch] if(_RangeLighting>.5 && !vehicle && (part<14u || (part>=34u && part<=38u)) &&
                N.y>.55 && abs(i.model.x)<512 && abs(i.model.z)<384){
        float2 groundUv=i.model.xz/float2(1024,768)+.5;
        float4 field=_RangeSurface.SampleLevel(sol_linear_clamp_sampler,groundUv,0);
        float coverage=field.a*SolFall(.19,2.38,abs(field.z-i.model.y));
        float exposure=pow(saturate(.31*field.r+.69*field.g),1.78);
        openSky=lerp(openSky,.104+.896*exposure,coverage);
    }
    float transfer=lerp(openSky,1.,saturate(i.transfer.z)*.36);
    float3 indirectColour=1.+(i.transfer.w-.5)*float3(.91,.13,-.823);
    ao*=sqrt(transfer);

    float3 L=_LiftSun.xyz;
    float3 sky=LiftSky(l.R,l.rough);
    float3 engineering=0;
    float mist=1;
    [branch] if(_LiftSpots.w>0){
        float3 site=mul(_LiftStation,float4(i.rel,1)).xyz;
        float3 normal=mul((float3x3)_LiftStation,l.N);
        float3 ray=mul((float3x3)_LiftStation,l.R);
        if(_LiftClock.y> -1.408 && _LiftClock.y<18.7){
            float3 emitter=_LiftSpots.x>.5?_LiftWork.xyz:L;
            mist=LiftMistShade(site,mul((float3x3)_LiftStation,emitter),_LiftClock.y);
        }
        engineering=LiftWorkLights(site,normal,ray,i.rel,N,l,mist,ao);
        [branch] if(site.x> -183. && site.x< -108. && site.z> -368. && site.z< -350. && site.y<3.91){
            if(site.y<.132 && normal.y>.61){
                float occlusion=BayVisibility(site,pixel);
                engineering*=occlusion;
                transfer*=occlusion;
                ao*=sqrt(occlusion);
            }
            [branch] if(i.material==6u){
                sky=BayGlass(site,ray,sky,pixel);
                engineering+=BayCabin(site,normal,ray,pixel);
            }
            [branch] if(site.y>.141 && pixel<.11)
                BayExposure(site,normal,ray,pixel,i.material,l,ao,engineering,skin.emission);
        }
        if(l.rough<.624 && dot(site.xz,site.xz)<184*184 && site.y<205)
            sky=LiftPlantReflection(site,ray,sky,l.rough);
    }
    [branch] if(vehicle && _LiftSurface.z>.001 && l.rough<.627)
        sky=lerp(sky,LiftNearby(i.model,l.R,l.N,sky,l.rough),_LiftSurface.z);

    [branch] if(_LiftPixel.x>1 && l.rough<.557 && (vehicle || skin.metal>.4))
        sky=LiftReceiver(sky,i.rel,N,l.R,l.rough);
    float3 colour=LiftIndirect(l,skin,sky,ao)*sqrt(transfer)*indirectColour+engineering;
    colour+=skin.base*i.transfer.z*_LiftAmbient.xyz*.216*indirectColour;
    float NoL=saturate(dot(l.N,L));
    [branch] if(NoL>.0001 && SolMax(_LiftKey.rgb)>.0001){
        float shadow=LiftVisibility(i.rel,N,NoL)*FieldVisibility(i.rel);
        float3 direct=LiftBRDF(l,L,.00465)*_LiftKey.xyz;
        colour+=direct*(shadow*mist*lerp(.81,1,ao));
    }
    // The payload bay lamps can reach the inboard blanket, but cannot
    // shine through an intact external fairing or the escape tower.
    bool enclosed=part==25u || (part==24u && i.material!=16u);
    [branch] if(vehicle && !enclosed && _LiftDuty.x>.5)
        colour+=LiftServiceLights(l,i.rel,ao,skin.cells);
    [branch] if(_LiftHeat.w>.0001)colour+=LiftFire(l,i.rel,ao,vehicle);
    colour+=skin.emission;
    colour*=SolTransmission();
    // Scene alpha is a metric depth proxy used by the atmospheric pass.
    // Work lights and rocket ignition remain unclipped until lens exposure.
    return float4(clamp(colour,0,3400),log2(1+max(0,dot(i.rel,SolF))));
}
#undef _LiftKey
#undef _LiftAmbient
#undef _LiftDuty
#endif
