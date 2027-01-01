#ifndef WS_ORBITS
#define WS_ORBITS
#include "Frame.hlsl"
Texture2D<float4> _SolAtlas;
Texture2D<float4> _SolSatellites;
int _SolMeasured;
float2 SolUV(float3 n){
    return float2(.5 + atan2(n.x,-n.z)/SolTau,.5+asin(clamp(n.y,-1,1))/SolPi);
}
float4 Atlas(float2 uv, float mip) {
    return _SolAtlas.SampleLevel(sol_linear_repeat_sampler,float2(uv.x,clamp(uv.y,.002,.998)),mip);
}
float3 ToGeodetic(float3 n) {
    float3 projected=n.x*_SolF[60].xyz+n.y*_SolF[61].xyz+n.z*_SolF[62].xyz;
    n.yz=SolTurn(n.yz,-.456);
    n.xz=SolTurn(n.xz,.27);
    return SolGeographic?projected:n;
}
float3 SolHue(int id) {
    float3 hue=float3(1,.46,.06);
    if (id==0) hue=float3(.145,.54,1);
    else if (id==1) hue=float3(1,.34,.12);
    else if (id==2) hue=float3(1,.63,.15);
    else if (id==3) hue=float3(.84,.77,.64);
    else if (id==4) hue=float3(1,.67,.4);
    else if (id==5) hue=float3(1,.8,.47);
    else if (id==6) hue=float3(.25,.87,.92);
    else if (id==7) hue=float3(.13,.4,1);
    else if (id==9) hue=float3(.76,.81,.9);
    return hue;
}
#include "../Ephemeris/Sidereal.hlsl"
float4 _AstroBasis[3];
float3 AstroICRS(float3 map) {
    return normalize(map.x*_AstroBasis[0].xyz+map.y*_AstroBasis[1].xyz+map.z*_AstroBasis[2].xyz);
}
float AstroPixel() { return max(1.e-8,2*SolInv.y*SolLens().y); }
float3 SolBackground(float3 map) {
    return float3(.00027,.00042,.00078)+AstroStars(AstroICRS(map),AstroPixel());
}
float SolBall(float3 eye,float3 ray,float r) {
    float b=dot(ray,eye);
    float3 off=eye-ray*b;
    float d=r*r-dot(off,off);
    if (d<=0 || b>=0) return -1;
    return -b-sqrt(d);
}
// The background shell must not rise by twenty kilometres when the
// pilot crosses a volcano. Keep the sky, analytic limb and air consistent.
float SolShellRadius(){return SolGeographic?SolRadius-max(0,GeoDatum):SolRadius;}
float3 SolShellEye(){return SolGeographic?float3(0,SolEye.y+max(0,GeoDatum),0):SolEye;}
float3 SolSphereEye() {
    return SolShellEye()/SolShellRadius()+float3(0,1,0);
}
float SolEyeToGround(float3 ray) {
    // Rationalized near intersection avoids cancellation at surface altitude.
    float3 eye=SolShellEye();
    float radius=SolShellRadius();
    float b=dot(eye,ray)+radius*ray.y;
    float d=dot(eye,eye)+2.0*radius*eye.y;
    float q=b*b-d;
    return q>0 && b<0 ? d/(-b+sqrt(q)) : -1;
}
#include "Portraits.hlsl"
#include "Fields.hlsl"
#include "../Ephemeris/Bodies.hlsl"
float3 SolEarth(float3 n,float3 normal,float2 uv,float4 m,float3 ray,float l) {
    float coast=smoothstep(.469,.518,m.r);
    float polar=smoothstep(.716,.958,abs(n.y));
    float2 poleUV=float2(.477,.598)+.482*n.xz;
    float4 pole=Atlas(poleUV,.36);
    float4 terrain=lerp(m,pole,polar);
    // Preserve the coast distance field away from the sea ice. Latitude
    // and terrain height control the snow line. The southern belt is wider.
    float ice=smoothstep(.924,.996,abs(n.y)+(terrain.a-.52)*.091+.018*terrain.b);
    float equator=1-smoothstep(.07,.63,abs(n.y));
    float subtropic=exp2(-29*SolSquare(abs(n.y)-.42));
    float desert=saturate(.22+.60*subtropic-.34*equator+.58*(terrain.b-.5));
    float humid=saturate(.24+.37*equator+.43*terrain.a);
    float summit=smoothstep(.766,.922,m.r);
    float shelf=smoothstep(.27,.49,m.r);
    float3 ocean=lerp(float3(.003,.027,.099),float3(.025,.208,.264),shelf);
    float3 wet=lerp(float3(.052,.083,.041),float3(.044,.154,.058),humid);
    float3 sand=lerp(float3(.371,.193,.083),float3(.731,.526,.273),.23+.72*terrain.a);
    float3 land=lerp(wet,sand,smoothstep(.245,.839,desert));
    land=lerp(land,float3(.281,.226,.154),summit*.57)*(.65+.69*terrain.a);
    float3 ground=lerp(ocean,land,coast);
    float sheet=saturate(ice+.76*smoothstep(.838,1,m.r)*(.26+.74*abs(n.y)));
    ground=lerp(ground,float3(.85,.917,1)*(.64+.41*terrain.a),sheet);
    // Facet streaks break the ocean glint into small elongated patches.
    float4 facets=SolWeather(n*6.7+float3(.211,.19,.07),n,1.18);
    float3 ripple=normalize(normal+.037*(facets.abg-.5)+.024*(terrain.gba-.5));
    float shiny=pow(saturate(dot(reflect(ray,ripple),SolSun)),211);
    shiny*=.28+.66*facets.a+.21*terrain.b;
    float ridge=1-abs(terrain.w-.5)*2;
    ground*=1+.68*coast*(.63*(facets.w-.5)+.37*(ridge-.5));

    // A low rolling marine layer under broken, faster cirrus. The cyclic
    // atlas and the two oblique coordinates disrupt long radial streaks
    // without introducing latitude seams.
    float3 air=n;
    air.xz=SolTurn(air.xz,.00212*SolTime+.028*sin(air.y*17));
    float4 streak=SolWeather(air*float3(.55,.75,.48)+.316,air,.47);
    float4 broken=SolWeather(air*1.474+.043*streak.bga,air,.61);
    float2 wind=float2(SolTime*.00036+.014*n.y,.0014);
    float2 weather=uv+wind+.0082*(streak.ba-.5)+.0017*(broken.ba-.50);
    float band=lerp(Atlas(weather,.29).g,Atlas(poleUV+wind,.51).g,polar);
    float4 towers=SolWeather(air*4.9+.045*broken.gba+.081*streak.gba,air,1.04);
    float front=.51*band+.169*streak.g+.17*broken.a+.15*streak.a;
    float detail=(towers.g-.42)*.139+(towers.a-.5)*.095+.054*(facets.a-.5);
    front+=detail;
    float coverage=smoothstep(.38,.733,front)*.967;
    coverage*=.96-.21*desert*coast;
    float cirrus=smoothstep(.54,.84,.49*streak.g+.34*broken.g+.17*m.g);
    float cumulus=coverage+cirrus*.45*(1-coverage);
    float shadow=smoothstep(.45,.848,lerp(Atlas(weather+float2(-.0018,.0026),.55).g,
                                        Atlas(poleUV+wind+float2(-.002,.003),.79).g,polar));
    float3 lit=ground*(1.0-.385*shadow);
    lit+=shiny*(1-coast)*(1-ice)*float3(.76,.703,.576);
    float3 clouds=lerp(float3(.471,.532,.648),float3(1.25,1.219,1.231),saturate(.72*front+.33*broken.g));
    clouds*=.99+.247*(towers.b-.50)+1.56*detail;
    lit=lerp(lit,clouds,cumulus);
    // Amber points follow eroded coasts on the dark hemisphere.
    float settlements=SolNoise(n*268)+.35*SolNoise(n*71+.2);
    float towns=smoothstep(.941,1.212,settlements)*saturate(1-abs(m.r-.56)*6.2);
    float3 night=towns*coast*(1-sheet)*(1-cumulus)*float3(4.31,1.48,.268);
    return lit*(.011+1.48*pow(saturate(l),.81))+night*SolFall(-.35,.012,l);
}

#include "../Planets/GeoOrbit.hlsl"
float3 SolPortrait(float3 n,float3 ray,int body) {
    float3 geo=ToGeodetic(n);
    float3 key=SolSun;
    if(SolChart && body<8)key=normalize(-_SolF[23+body].xyz+float3(0,2.7,0)-1.25*ray);
    float l=dot(n,key);
    float2 uv=SolUV(geo);
    float4 m=Atlas(uv,.15);
    float3 albedo=0;
    [branch] if(body==0) albedo=SolEarth(geo,n,uv,m,ray,l);
    else if(body==1) {
        albedo=SolMars(geo,ToGeodetic(key),m);
    } else if(body==2) {
        albedo=SolVenus(SolEquator(n,4),l);
    } else if(body==3 || body==9) albedo=SolRock(n,m,3)*(body==9?float3(.71,.80,.91):float3(1,1,1));
    else if(body==8) albedo=SolPlasma(n,ray);
    else albedo=SolGiant(n,l,body);
    float rim=pow(1-saturate(-dot(n,ray)),3.8);
    float3 hz=SolHue(body);
    float distanceMix=SolSpace*(body<3 ? .36: .10);
    albedo*=1-distanceMix;
    if(body!=3 && body!=8 && body!=9) albedo+=hz*rim*(.23+.83*saturate(l+.15));
    return albedo;
}
float3 SolGlobe(float3 n,float3 ray,int body) {
    float3 c=0;
    [branch] if(SolGeographic)c=GeoGlobe(n,ray);
    else c=SolPortrait(n,ray,body);
    return c;
}
#include "Chart.hlsl"

float3 SolOrbit(float3 ray,out float range) {
    range=1e15;
    float3 eye=SolSphereEye();
    float t=SolEyeToGround(ray);
    float3 color=0;
    int id=SolBody;
    float3 hue=SolHue(id);
    [branch] if(t>0){
        float3 n=normalize(eye+ray*(t/SolShellRadius()));
        color=SolGlobe(n,ray,id);
        range=t;
    } else {
        color=SolBackground(SolGeographic?ToGeodetic(ray):ray);
        // Manual particle studies survive at the far end of the classic
        // tour. The geographic sky contains only the measured stellar field.
        [branch] if(!SolGeographic && SolEye.y>4.2*SolRadius)
            color+=SolInterstellar(eye,ray)*smoothstep(4.2,7.,SolEye.y/SolRadius);
        range=1e15;
        float3 hit=eye-ray*dot(eye,ray);
        float edge=length(hit)-1;
        if(dot(eye,ray)<0 && edge>0){
            float phase=saturate(.48+dot(normalize(hit),SolSun));
            // A grazing ray can become exactly horizontal during a
            // descent. An abrupt tangent-plane cutoff would draw a straight
            // line in the stars. Blend into the resolved scattering shell.
            float approaching=smoothstep(0,.29,-dot(normalize(eye),ray));
            float rim=SolGeographic?smoothstep(155000,795000,SolEye.y):1;
            color+=hue*SolSpace*(.15+.85*phase)*(.36*exp2(-edge*67)+.043*exp2(-edge*8))*approaching*rim;
            if(id==8){
                color+=SolCorona(eye,ray,normalize(hit),edge);
            }
        }
    }
    // Ring-plane intersection in radius units. Both near and far arcs are occluded by the globe.
    if(id==5 || id==6){
        float3 pole=SolAxis(id);
        float d=dot(ray,pole);
        float a=-dot(eye,pole)/((abs(d)>.0001)?d:.0001);
        float3 p=eye+a*ray;
        float r=length(p);
        if (a>0 && a*SolRadius<range && r>1.18 && r<2.31){
            float density=SolRingDensity(r,id);
            float obs=dot(p,SolSun);
            float shadow=lerp(.073,1,obs>0?1:smoothstep(.982,1.04,length(p-obs*SolSun)));
            float facing=abs(dot(p/r,SolSun));
            float crossing=saturate(1-abs(d));
            float grains=Atlas(float2(frac(.12*atan2(p.x,p.z)+.002*SolTime),.046+frac(r*.64)*.91),1.1).w;
            density*=.85+.15*grains;
            float3 ring=lerp(hue,1.0,.44)*(.17+.29*smoothstep(1.22,1.86,r)+.13*grains);
            ring*=.42+.41*facing+.20*crossing+.098*sin(49*r);
            color=lerp(color,ring*shadow,density);
            if(density>.34)range=a*SolRadius;
        }
    }
    float3 inertial=AstroICRS(SolGeographic?ToGeodetic(ray):ray);
    AstroObjects(inertial,AstroPixel(),1,color,range);
    return color;
}
#endif
