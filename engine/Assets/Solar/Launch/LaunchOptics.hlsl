#ifndef WS_LAUNCH_OPTICS
#define WS_LAUNCH_OPTICS
// Tangent-space anisotropic Trowbridge-Reitz reflection. The transformed
// directions describe one metal or painted layer. A narrow dielectric
// layer accounts for the varnish or the cover glass above it.
struct LiftLobe
{
    float3 N,T,B,V,R;
    float3 F0,diffuse;
    float2 axes;
    float NoV;
    float rough;
    float coat;
};
LiftLobe LiftBuildLobe(LiftMaterial finish,float3 n,float3 tangent,float3 bitangent,float3 view)
{
    LiftLobe f;
    f.V=view;
    float3 shaded=normalize(n+finish.slope.x*tangent+finish.slope.y*bitangent);
    f.N=normalize(shaded+view*max(0,.008-dot(shaded,view)));
    f.T=normalize(tangent-f.N*dot(tangent,f.N));
    f.B=cross(f.N,f.T);
    f.R=reflect(-view,f.N);
    f.NoV=max(.001,saturate(dot(f.N,view)));
    float3 x=ddx(f.N),y=ddy(f.N);
    float unresolved=min(.163,.141*(dot(x,x)+dot(y,y)));
    f.rough=sqrt(min(.982,SolSquare(finish.rough)+unresolved));
    float aspect=sqrt(max(.174,1-.83*abs(finish.anisotropy)));
    float2 alpha=float2(aspect,rcp(aspect));
    f.axes=clamp(f.rough*f.rough*(finish.anisotropy<0?alpha:alpha.yx),.018,.985);
    f.F0=lerp(finish.dielectric.xxx,finish.base,finish.metal);
    f.diffuse=finish.base*((1-finish.metal)*(1-.552*finish.glaze));
    f.coat=finish.coat;
    // Reflection from a single AR film on cover glass. Sum the two
    // amplitudes at three representative visible wavelengths. The local
    // cell's small manufacturing tilt supplies the incidence angle.
    if(finish.cells>.01){
        const float nFilm=1.38,nBacking=1.523;
        float ci=f.NoV;
        float ct=sqrt(1.-(1.-ci*ci)/(nFilm*nFilm));
        float cb=sqrt(1.-(1.-ci*ci)/(nBacking*nBacking));
        float2 ab=float2(ci-nFilm*ct,nFilm*ci-ct)/float2(ci+nFilm*ct,nFilm*ci+ct);
        float2 bc=float2(nFilm*ct-nBacking*cb,nBacking*ct-nFilm*cb)/float2(nFilm*ct+nBacking*cb,nBacking*ct+nFilm*cb);
        float3 phase=(2.*SolTau*nFilm*(101.+finish.glaze*8.)*ct)/float3(638,539,456);
        float2 product=ab*bc;
        float3 magS=2.*product.x*cos(phase);
        float3 magP=2.*product.y*cos(phase);
        float2 power=ab*ab+bc*bc;
        float3 response=.5*((power.x+magS)/(1.+product.x*product.x+magS)+(power.y+magP)/(1.+product.y*product.y+magP));
        f.F0=lerp(f.F0,float3(.006,.011,.019)+response,.62*smoothstep(.08,.59,ci));
        f.coat*=.59+.28*finish.glaze;
    }
    return f;
}
float3 LiftBRDF(LiftLobe f,float3 L,float angle)
{
    float cosine=saturate(dot(f.N,L));
    float3 h=normalize(f.V+L+float3(.0000011,.0000021,.0000017));
    float NoH=saturate(dot(f.N,h));
    float VoH=saturate(dot(f.V,h));
    float2 halfT=float2(dot(h,f.T),dot(h,f.B));
    float2 lightT=float2(dot(L,f.T),dot(L,f.B));
    float2 eyeT=float2(dot(f.V,f.T),dot(f.V,f.B));
    // Broaden the reflected emitter by its angular extent. The change
    // in the distribution's normalisation keeps a large area light soft.
    float2 a=sqrt(f.axes*f.axes+angle*angle);
    float2 slope=halfT/a;
    float jacobian=dot(slope,slope)+NoH*NoH;
    float distribution=rcp(max(1.e-7,SolPi*a.x*a.y*jacobian*jacobian));
    float2 v=a*eyeT,l=a*lightT;
    float gv=cosine*sqrt(f.NoV*f.NoV+dot(v,v));
    float gl=f.NoV*sqrt(cosine*cosine+dot(l,l));
    float visibility=.5/max(.00012,gv+gl);
    float grazing=Lift5(1-VoH);
    float3 fresnel=f.F0+(1-f.F0)*grazing;
    float3 specular=fresnel*min(40.,distribution*visibility);
    float coatAlpha=.041+.23*f.rough*f.rough;
    float a2=coatAlpha*coatAlpha+angle*angle;
    float top=a2/(SolPi*max(.000001,SolSquare(1+(a2-1)*NoH*NoH)));
    float sheen=(.042+.958*grazing)*f.coat;
    float3 substrate=specular+f.diffuse*(1-fresnel)/SolPi;
    return cosine*(substrate*(1-sheen)+sheen*min(21.,top*visibility));
}

float3 LiftDisk(float3 r,float rough)
{
    float3 center=_LiftPrimary.xyz;
    float radius=saturate(_LiftPrimary.w);
    float3 dark=_LiftAmbient.rgb*(.119+.276*rough);
    if(radius<.00001)return dark;
    float mu=dot(center,r);
    float offset=length(cross(center,r));
    float boundary=radius*mu-sqrt(max(0,1-radius*radius))*offset;
    float blur=.0034+.414*rough*rough;
    float weight=smoothstep(-blur,blur,boundary)*smoothstep(-blur,blur,mu);
    weight*=radius*radius/(radius*radius+blur*blur);
    if(weight<.0003)return dark;
    float root=sqrt(max(0,radius*radius-offset*offset));
    float3 hit=(mu-root)*r-center;
    float3 normal=hit*rsqrt(max(1.e-12,dot(hit,hit)));
    float lit=dot(normal,_LiftSun.xyz);
    float day=smoothstep(-.114,.116,lit);
    float facing=saturate(root/radius);
    float3 albedo=saturate(_LiftAlbedo.xyz);
    bool earth=_LiftAlbedo.w>.5;
    if(earth){
        // Deliberately broad reflected features. The atmosphere is visible
        // even on a curved window too small to resolve a single cloud.
        float cover=LiftValue(normal*8.72+11.56);
        cover+=.283*LiftValue(normal*24.41+3.142);
        float clouds=smoothstep(.573,.933,cover)*(1-smoothstep(.199,.713,rough));
        albedo=lerp(albedo*float3(.63,.752,.912),float3(.852,.867,.899),clouds*.826);
        albedo=lerp(float3(.426,.667,1.024),albedo,smoothstep(0,.398,facing));
    }
    float3 sunlit=albedo*max(0,_LiftKey.rgb)*saturate(lit)/SolPi;
    float3 reflected=albedo*(.042+_LiftAmbient.rgb*(.416+.557*day))+sunlit;
    reflected*=.083+.917*day;
    if(earth){
        float limb=exp2(-5.303*abs(boundary)/max(.039,blur*2.81));
        float earthrise=smoothstep(-.17,.32,lit);
        reflected+=limb*lerp(float3(.016,.063,.173),float3(.156,.474,1.083),earthrise);
        reflected+=float3(.013,.046,.097)*day*(1-facing);
    }
    return lerp(dark,reflected,weight);
}
bool IceProbe()
{
    return _SpillEye.w>1.5 && _LiftClock.w>.5 && abs(_LiftClock.y)<.0001;
}
bool GiantProbe()
{
    return _SpillEye.w>.5 && _SpillEye.w<1.5 && _LiftClock.w>.5 && abs(_LiftClock.y)<.0001;
}
float FieldVisibility(float3 x)
{
    float transmission=1;
    [branch] if(_SpillEye.w>2.5 && _LiftClock.w>.5 && abs(_LiftClock.y)<.0001){
        // Project the receiver into the same stabilized light frustum as the
        // ice plume. A passing boulder can eclipse one solar blanket first.
        float3 d=(x+_SpillEye.xyz-_RockLight[0].xyz)/_RockLight[0].w;
        float2 uv=float2(.37,-.37)*float2(dot(d,_RockLight[1].xyz),dot(d,_RockLight[2].xyz))+.5;
        float refZ=.5+.37*dot(d,_RockLight[3].xyz);
        float offset=_RockLight[1].w;
        float light=0;
        float2 st=uv/offset-.5;
        float2 f=frac(st);
        [unroll]for(int j=0;j<4;j++){
            int2 xy=int2(j&1,j>>1);
            float2 w=lerp(1-f,f,xy);
            float cast=_RockDepth.Load(int3(int2(floor(st))+xy,0));
            light+=w.x*w.y*smoothstep(-offset,offset,refZ-cast);
        }
        transmission=any(abs(uv-.5)>.498)?1:saturate(light);
    }
    return transmission;
}
float3 FallingLight(float3 ray,float level)
{
    float2 coord=0;
    [branch] if(IceProbe()){
        float2 s=ray.xy/max(.001,1+abs(ray.z));
        float side=ray.z>0?1.:-1.;
        float2 uv=float2(.5+.25*(s.x+side),.5-.5*s.y);
        // Stop each lobe short of the neighbouring atlas half.
        float pad=.53*exp2(level)/768;
        uv.x=clamp(uv.x,.25+.25*side+pad,.75+.25*side-pad);
        coord=uv;
    }else{
        float3 world=normalize(float3(dot(_Beam[0].xyz,ray),dot(_Beam[1].xyz,ray),dot(_Beam[2].xyz,ray)));
        coord=float2(.5+atan2(world.x,world.z+1.e-10)/SolTau,.5+asin(clamp(world.y,-1,1))/SolPi);
    }
    return _DiscAtHull.SampleLevel(sampler_DiscAtHull,coord,level).rgb;
}
float3 DiscIrradiance(float3 n)
{
    float3 tx=normalize(cross(n,abs(n.y)<.79?float3(0,1,0):float3(1,0,0)));
    float3 ty=cross(n,tx);
    float3 light=.18*FallingLight(n,6.23);
    [loop]for(int k=0;k<6;k++){
        float a=1.04719755*k;
        float3 sampleRay=.694*n+.720*(tx*cos(a)+ty*sin(a));
        light+=.13667*FallingLight(sampleRay,6.32);
    }
    return light;
}
float3 LiftSky(float3 r,float rough)
{
    float space=_LiftSurface.z;
    float3 environment=0;
    [branch] if(space<.999){
        float h=r.y;
        float dusk=_LiftWork.w;
        float stripe=exp2(-abs(h)*lerp(27,6,rough));
        float face=pow(saturate(.499+.501*dot(r,_LiftSun.xyz)),9);
        float3 earth=float3(.316,.229,.166)*(.043+.141*_LiftKey.x);
        float3 sky=_LiftAmbient.rgb*(.729+.811*saturate(h+.31));
        float3 arc=lerp(float3(.276,.398,.591),float3(.486,.271,.137),face);
        float3 colour=lerp(earth,sky,smoothstep(-.047-.28*rough,.065+.28*rough,h));
        float atmospheric=.055+.183*face+.138*dusk;
        environment=colour+stripe*arc*atmospheric;
    }
    [branch] if(space>.001)environment=lerp(environment,LiftDisk(r,rough),space);
    [branch] if(IceProbe() || GiantProbe()){
        float lod=clamp(.52+6.352*rough,.7,6.03);
        float3 probe=FallingLight(r,lod);
        environment=(GiantProbe()?.14:.53)*environment+probe;
    }
    else if(SolLastReceiver() || CrossingLight())
        environment+=FallingLight(r,clamp(1.02+6.73*rough,.7,6.77))*(CrossingLight()?1.71:1.);
    return environment;
}
float LiftBoxDistance(float3 p,float3 direction,float3 centre,float3 halfSize)
{
    float3 inv=rcp(direction+float3(.00000117,.00000171,.00000217));
    float3 middle=(centre-p)*inv;
    float3 delta=halfSize*abs(inv);
    float3 lower=middle-delta,upper=middle+delta;
    float front=max(max(lower.x,lower.y),lower.z);
    float back=min(min(upper.x,upper.y),upper.z);
    return front>.014 && back>=front?front:-1;
}
float3 LiftPlantReflection(float3 p,float3 r,float3 env,float rough)
{
    // Spatially fixed reflection proxies supply the long strokes seen on
    // glossy cylinders. Their position follows parallax as the camera rises.
    float distance=LiftBoxDistance(p,r,float3(22.3,70,3.4),float3(6.931,70,7.261));
    float weight=1-smoothstep(.212,.631,rough);
    float night=_LiftWork.w;
    float shine=.128+.513*night;
    if(distance>0){
        float3 hit=p+r*distance;
        float w=(abs(hit.x-22.3)>6.81?hit.z-3.4:hit.x-22.3)/14.36;
        float h=(hit.y-4.21)/10.73;
        float diagonal=abs(abs(frac(h)-.5)-abs(w));
        float soften=.07+.49*rough*rough;
        float brace=1-smoothstep(.025,.072+soften,diagonal);
        float landing=1-smoothstep(.013,.052+soften,abs(frac(h+.5)-.5));
        float work=exp2(-12.56*abs(frac(h+.34)-.5)/(1+3*rough));
        float3 truss=lerp(float3(.027,.034,.046),float3(.431,.452,.471),max(landing,brace));
        truss+=shine*work*float3(.878,.578,.312);
        env=lerp(env,truss,weight*.79);
    }
    float hall=LiftBoxDistance(p,r,float3(-244,68,-24),float3(52,68,50));
    if(hall>0 && (hall<distance || distance<0)){
        float3 wall=p+r*hall;
        float pane=1-smoothstep(.097,.211,abs(frac(wall.y/42.3+.41)-.5));
        float3 siding=lerp(float3(.037,.058,.076),float3(.21,.226,.237),1-night);
        float3 glow=pane*float3(.382,.226,.113)*night;
        env=lerp(env,siding+glow,.691*weight);
    }
    float radial=-dot(p.xz,r.xz)/max(.001,dot(r.xz,r.xz));
    if(radial>0 && dot(p.xz,p.xz)>24.29){
        float3 hit=p+r*radial;
        float blur=rough*rough*radial;
        float thickness=SolFall(4.14-.25*blur,4.76+blur,length(hit.xz));
        float band=smoothstep(14,18,hit.y)*SolFall(127,135,hit.y);
        float launch=1-smoothstep(0,5.71,_LiftClock.y);
        float3 cone=lerp(float3(.472,.418,.357),float3(.951,.816,.583),night);
        env=lerp(env,cone,thickness*band*weight*launch);
    }
    return env;
}
float3 LiftNearby(float3 p,float3 ray,float3 n,float3 sky,float rough)
{
    // A convex hull receives reflections from service equipment and the
    // nearby pale bulkheads, while a protruding strut sees the curved skin.
    // Evaluation is fully in the current part's frame, including after staging.
    float part=_LiftSurface.y;
    float invScale=rcp(max(.0000001,_LiftSurface.w));
    float3 r=mul(ray,(float3x3)_LiftPose)*invScale;
    float3 normal=mul(n,(float3x3)_LiftPose)*invScale;
    float3 sun=mul(_LiftSun.xyz,(float3x3)_LiftPose)*invScale;
    float power=saturate(dot(_LiftKey.rgb,float3(.051,.093,.043)));
    float practical=_LiftDuty.x>.5?.195*_LiftDuty.y:0;
    float blur=rough*rough;
    float radial=-dot(p.xz,r.xz)/max(.001,dot(r.xz,r.xz));
    float radius=part==26?1.749:part==31?2.716:4.48;
    float3 hit=p+r*radial;
    float distance=length(hit.xz);
    float width=.084+blur*(.83+abs(radial));
    float sleeve=1-smoothstep(radius-.53*width,radius+width,distance);
    sleeve*=smoothstep(.063,.39,radial);
    if(part==26 || part==31 || part==22 || part==18 || part==19 || part==20){
        float near=part==26?-8.173:part==31?-28.61:part==22?1.23:-59.82;
        float far=part==26?7.948:part==31?-.78:part==22?28.95:-1.116;
        float v=smoothstep(near-.512,near+.512,hit.y)*SolFall(far-.512,far+.512,hit.y);
        float bright=saturate(-dot(sun.xz,r.xz)*1.25+.147);
        float3 neighbour=float3(.748,.734,.673)*(.062+1.113*power*bright+practical*.47);
        sky=lerp(sky,neighbour,.879*sleeve*v);
    }
    float enclosed=part==26?smoothstep(4.27,8.39,-p.y):part==31?SolFall(-3.467,-.767,-p.y):0;
    float strip=exp2(-abs(r.y+.111)*lerp(14.1,3.14,rough));
    float span=saturate(.37+.624*normal.y+.291*r.z);
    float3 steel=lerp(float3(.137,.169,.213),float3(.501,.457,.34),span);
    float3 bounce=steel*(power+practical)*(.097+.279*enclosed)*(.39+.61*strip);
    return sky+bounce;
}

float3 LiftIrradiance(float3 n)
{
    float space=_LiftSurface.z;
    float3 ambient=_LiftAmbient.xyz;
    float facing=saturate(.5+.5*n.y);
    float3 earth=ambient*(.158+.871*facing);
    float edge=pow(saturate(.537+.463*dot(n,_LiftSun.xyz)),4);
    earth+=float3(.098,.051,.026)*_LiftWork.w*edge;
    earth+=float3(.059,.042,.029)*(.18+.136*_LiftKey.x)*(1-facing);
    if(space<.001)return earth;
    float3 primary=_LiftPrimary.xyz;
    float radius=saturate(_LiftPrimary.w);
    float3 albedo=saturate(_LiftAlbedo.rgb);
    float mu=dot(n,primary);
    float day=-dot(primary,_LiftSun.xyz);
    float phase=smoothstep(-.42,.653,day);
    float solidAngle=radius*radius;
    // Projected footprint of the planetary cap on the receiver's hemisphere.
    float projection=saturate((mu+.68*radius)/(1+.68*radius));
    float3 disk=albedo*(.193+1.136*phase)*solidAngle*projection;
    if(_LiftAlbedo.w>.5){
        float terminator=exp2(-12.481*abs(day));
        disk+=float3(.074,.128,.208)*solidAngle*projection*terminator;
    }
    float3 free=ambient*(.396+.437*projection+.167*edge);
    [branch] if(IceProbe() || GiantProbe() || SolLastReceiver() || CrossingLight()){
        float3 probe=DiscIrradiance(n);
        if(GiantProbe())disk=.844*probe+.162*disk;
        else if(IceProbe())free=.715*free+.962*probe;
        else free+=probe*(CrossingLight()?.286:.717);
    }
    return lerp(earth,free+disk,space);
}
float3 LiftIndirect(LiftLobe l,LiftMaterial s,float3 sky,float ao)
{
    float grazing=Lift5(1-l.NoV);
    float3 fresnel=l.F0+(1-l.F0)*grazing*(1-.633*l.rough);
    float3 diffuse=LiftIrradiance(l.N)*l.diffuse*(1-.647*fresnel);
    float3 specular=sky*fresnel*(1-.487*l.rough);
    specular+=sky*(.041+.571*grazing)*l.coat;
    if(s.glaze>.001){
        float coat=.491+.509*cos(SolTau*(1.289*l.NoV+.251*s.glaze));
        float3 violet=lerp(float3(.139,.376,.816),float3(.601,.299,.714),coat*s.cells);
        specular+=s.glaze*violet*(.047+.351*grazing)*(sky+.193*_LiftAmbient.rgb);
    }
    float reflectionAo=lerp(ao,sqrt(ao),.804-.431*l.rough);
    return diffuse*ao+specular*reflectionAo;
}
#endif
