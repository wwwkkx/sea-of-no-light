#ifndef SOL_LAVA_VENTS
#define SOL_LAVA_VENTS
#include "Frame.hlsl"

// Tangent x/y/z in metres and a characteristic fountain head. The same
// sources light the hot floor, describe the ash volume and emit the spray.
float4 SolVent(int id) {
    // Height sampled at the last throat is 1,313 m. Let the plume intersect
    // the rock even on the coarser clipmap rings seen from the valley.
    float4 site=float4(72,1255,4730,356);
    if(id==0)site=float4(-126,0,-1195,98);
    if(id==1)site=float4(144,0,-243,149);
    if(id==2)site=float4(-137,0,706,188);
    if(id==3)site=float4(116,8,1658,118);
    if(id==4)site=float4(-75,1,3020,217);
    return site;
}
float SolOutburst(int id,float t) {
    float phase=t*(.711+.067*id)+3.21*id;
    float activity=saturate(.54+.34*sin(phase)+.21*sin(phase*2.19-.4)+.15*cos(phase*.43));
    return lerp(.57,activity,SolMotion);
}
float3 SolVentGlow(float3 p,float3 normal) {
    // Nearest sources alone matter at this falloff. Soft illumination is
    // evaluated before tone mapping, independently of the viewing angle.
    float glow=0;
    [unroll]for(int i=0;i<6;i++){
        float4 site=SolVent(i);
        float3 d=site.xyz-p;
        d.y+=.128*site.w;
        float r=dot(d,d)/(site.w*site.w);
        float shape=exp2(-21*r)+.068*exp2(-2.5*r);
        float light=saturate(dot(normal,d)*rsqrt(dot(d,d)+1));
        glow+=shape*(.63+.94*SolOutburst(i,SolTime))*(.26+.74*light);
    }
    return float3(4.47,.653,.064)*glow*SolFall(1600,5150,SolEye.y);
}

// A vertical jet is sheared by the wind. Intersect the complete sheared
// envelope before marching, so a distant cliff still masks a partial plume.
float4 SolAshPlumes(float3 ray,float sceneDistance,float jitter,out float2 moments) {
    float4 total=0;
    moments=0;
    float altitude=SolFall(1800,6850,SolEye.y);
    float2 wind=float2(.289,-.12);
    int steps=SolTier==3?15:SolTier==2?11:SolTier==1?8:6;
    [loop]for(int n=0;n<6;n++){
        int index=ray.z>=0?n:5-n;
        float4 source=SolVent(index);
        float tall=source.w*(index==5 ? 3.55:2.05);
        float3 v=SolEye-source.xyz;
        float3 d=ray;
        v.xz-=wind*v.y;
        d.xz-=wind*d.y;
        v.y-=tall*.5;
        float3 inv=float3(3.6,2,3.6)/tall;
        float3 l=v*inv, u=d*inv;
        float a=dot(u,u), b=dot(l,u), disc=b*b-a*(dot(l,l)-1);
        [branch]if(disc>0) {
            float entry=max(0,(-b-sqrt(disc))/a);
            float exit=min(sceneDistance,(-b+sqrt(disc))/a);
            if(exit<=entry)continue;
            float ds=(exit-entry)/steps;
            float seed=SolTime*.13;
            float rim=pow(saturate(dot(ray,SolSun)),4);
            [loop]for(int j=0;j<steps;j++) {
                float t=entry+ds*(j+lerp(.36,.64,jitter));
                float3 p=(v+t*d)/tall;
                float h=saturate(p.y+.5);
                float emission=SolOutburst(index,SolTime-9.19*h);
                float3 q=p*float3(8,4.8,8)+float3(index*2.34,-2.84*seed,6.91);
                float boil=SolNoise(q);
                float shape=SolNoise(q.yzx*2.41+float3(seed,2.29,.46));
                float curl=SolNoise(q*4.31+float3(.69,.36,seed));
                float radius=(index==5?.048:.036)+h*.177;
                float2 centre=float2(.4*sin(q.y+index),.61*(boil-.5))*(.038+.07*h);
                float spread=length(p.xz-centre)/radius;
                float profile=.59*boil+.28*shape+.13*curl+.19*emission;
                float density=smoothstep(.029,.491,profile-.625*spread);
                // Keep the root optically connected even during a lull.
                // Break up the cooler upper reaches with the advected noise.
                float core=SolFall(.09,.79,spread)*SolFall(.085,.49,h);
                density=max(density,.77*core)*smoothstep(0,.029,h)*SolFall(.63,.97,h);
                float alpha=1-exp2(-(index==5?13.7:7.8)*density*ds/tall);
                float fire=exp2(-9.7*h-1.5*spread)*(.56+.82*emission);
                float3 c=lerp(float3(.116,.058,.037),float3(.046,.025,.021),boil);
                c+=float3(.188,.092,.034)*(shape+.21+rim)*(.23+spread)*_SolF[21].y;
                c+=float3(6.4,1.19,.135)*fire;
                float farMist=1-exp2(-t*.000162);
                c=lerp(c,SolAmbient*.8,farMist);
                float absorb=(1-total.a)*alpha;
                total+=float4(c,1)*absorb;
                moments+=absorb*float2(4096/max(92,t),1);
            }
        }
    }
    total*=altitude; moments*=altitude;
    return total;
}
#endif
