#ifndef SOL_REAL_BODIES
#define SOL_REAL_BODIES

// Six vectors per visible body. All directions in each pass are in a
// common orthonormal frame. W carries sin(radius), ID, metres, point-source
// energy, shadow transmission and the three principal radii.
float4 _AstroBodies[192];
float4 _AstroMetadata;
Texture2D<float4> _AstroPlate;
Texture2D<float2> _AstroUltraviolet;
Texture2D<float> _AstroRingProfile;
int _AstroCount;
float4 _AstroChart[30];
Texture2D<float4> _AstroCloud;
int _AstroLayer;

float3 AstroHue(int i)
{
    float3 shade=float3(.949,.944,.936);
    if(i==0)shade= float3(.51,.72,1.);
    else if(i==1)shade= float3(1,.49,.28);
    else if(i==2)shade= float3(1,.88,.69);
    else if(i==3)shade= float3(.91,.86,.81);
    else if(i==4)shade= float3(1.,.86,.73);
    else if(i==5)shade= float3(1.,.89,.69);
    else if(i==6)shade= float3(.55,.85,.92);
    else if(i==7)shade= float3(.43,.68,.99);
    else if(i==8)shade= float3(1.,.957,.86);
    else if(i==12)shade= float3(1.,.71,.28);
    else if(i==20)shade= float3(1.,.58,.22);
    return shade;
}

Texture2D<float> _AstroEarthClouds;

// The large-scale shapes come from the GSFC cloud composite. A second,
// higher-frequency layer resolves the optically thin marine boundary and
// cloud shadows below the source grid. No per-frame texture translation.
float3 AstroCloudTop(float3 p,float3 sun,float3 surface,float cosine,float lod,float extra)
{
    float mu=max(.081,dot(p,sun));
    float3 tangent=sun-p*dot(p,sun);
    float3 shadow=normalize(p+(.00107/mu)*tangent);
    float2 uv=SolUV(p),under=SolUV(shadow);
    uv.y=clamp(uv.y,.0005,.9995);
    under.y=clamp(under.y,.0005,.9995);
    float sampleLOD=clamp(lod+.71,0,8);
    float depth=_AstroEarthClouds.SampleLevel(sol_linear_repeat_sampler,uv,sampleLOD);
    float projected=_AstroEarthClouds.SampleLevel(sol_linear_repeat_sampler,under,sampleLOD+.41);
    float3 map=p*float3(2.61,3.14,2.61);
    float4 rolling=SolWeather(map,p,.71+.52*lod);
    float4 cloud=SolWeather(map*3.98+.084*rolling.bag,p,.67+.76*lod);
    float4 cells=SolWeather(map*13.7+.061*cloud.abg,p,.83+.85*lod);
    float high=dot(cloud.gba,float3(.42,.21,.37))-.49;
    float fines=dot(cells.ab,float2(.65,.35))-.487;
    float bank=.48*rolling.a+.24*rolling.g+.28*cloud.g;
    float details=high*.36+fines*.32+.184*(bank-.48);
    float blue=lerp(.107,.27,smoothstep(.21,.62,abs(p.y)));
    float cirrus=saturate(depth*(1.32+.81*details));
    float sea=smoothstep(.561,.782,bank+.263*fines)*blue;
    float cloudiness=depth+.328*extra+sea+details*sqrt(depth+.027);
    float thick=smoothstep(.086,.746,cloudiness);
    float weight=saturate(.26*cirrus+.79*thick+.68*sea+.1*extra);
    float contrast=1-.52*smoothstep(.09,.75,projected+details*.25);
    float3 lit=surface*(.103+.897*contrast);
    float shape=saturate(.162+.977*depth+.162*bank+.87*details+.27*extra);
    float3 cloudColour=lerp(float3(.358,.427,.553),float3(1.018,1.028,1.067),shape);
    float shadowing=.884+.71*(depth-projected)+.432*high+.396*fines;
    float inSun=saturate(.23+.84*cosine);
    cloudColour*=clamp(shadowing,.513,1.129)*(.889+.149*inSun);
    return lerp(lit,cloudColour,weight);
}

float3 AstroEarth(float3 g,float3 n,float3 ray,float3 sun,float3 localSun,float lod)
{
    float2 uv=SolUV(g);uv.y=clamp(1-uv.y,.001,.999);
    float3 ground=_SolSatellites.SampleLevel(sol_linear_repeat_sampler,uv,lod).rgb;
    if(_SolMeasured==0)ground=float3(.009,.051,.157);
    float ocean=smoothstep(.005,.048,ground.b-.7*ground.r);
    float polar=smoothstep(.89,.994,abs(g.y));
    float3 water=ground*float3(.985,1.046,1.059)+float3(.004,.011,.026)+ocean*float3(.002,.013,.028);
    float3 air=lerp(water,float3(.722,.78,.884),polar*.51);
    float elevation=dot(n,sun);
    float scatter=saturate(elevation);
    float mu=saturate(-dot(n,ray));
    float shine=pow(saturate(dot(reflect(ray,n),sun)),153.)*ocean;
    float3 glint=shine*float3(1.34,1.14,.84)*(.24+.97*pow(1-mu,3));
    float3 base=AstroCloudTop(g,localSun,air+glint,elevation,lod,0);
    float3 day=base*(.007+1.71*pow(scatter,.746));
    float optical=saturate(1-exp2(-.269*max(0,rcp(.054+mu)-1.1)));
    float sunlit=smoothstep(-.092,.27,elevation);
    float3 haze=lerp(float3(.098,.294,.641),float3(.348,.627,.937),smoothstep(.02,.63,elevation));
    float3 rim=haze*(.006+1.14*sunlit)*optical;
    rim+=float3(.492,.157,.031)*optical*(1-sunlit)*smoothstep(-.092,.044,elevation);
    return day*(1-.612*optical)+rim;
}

float3 AstroAtmosphereBands(float3 p,int id,float lod)
{
    float2 uv=SolUV(p);
    // Compact OPAL plates are south-first, unlike the ground archive.
    uv.y=clamp(uv.y,.001,.999);
    float3 result=0;
    [branch] if(id==_AstroLayer){
        float3 reference=_AstroCloud.SampleLevel(sol_linear_repeat_sampler,uv,lod+.59).rgb;
        float3 smoothPlate=_AstroCloud.SampleLevel(sol_linear_repeat_sampler,uv,lod+2.1).rgb;
        result=max(.001,reference+(reference-smoothPlate)*.37)*1.35;
    }else{
        float4 map=SolWeather(p*float3(.491,2.12,.491),p,lod+.82);
        float y=p.y+.011*(map.g-.45)+.0029*(map.a-.47);
        float bands=.67*sin(y*35+.32*sin(57*y))+.25*sin(y*94)+.17*sin(178*y+6*map.g);
        float turbulence=.26*(map.g-.48)+.18*(map.a-.42);
        if(id==4){
            float3 jet=lerp(float3(.374,.212,.129),float3(.894,.789,.661),saturate(.61+.36*bands+turbulence));
            float spot=length((uv-float2(.606,.3714))*float2(45.,31.))+.24*(map.g-.48);
            jet=lerp(jet,float3(.88,.729,.589),SolFall(1.,1.81,spot));
            result=lerp(jet,float3(.786,.282,.105),SolFall(.61,1.,spot));
        }
        else if(id==5)result=float3(.877,.728,.491)*(.806+.103*bands+.44*turbulence);
        else if(id==6)result=float3(.298,.711,.766)*(.784+.029*bands+.17*turbulence+.131*abs(y));
        else result=float3(.133,.371,.673)*(.91+.094*bands+.34*turbulence);
    }
    return result;
}

// Geological fits for the small moons only. Motions and sizes are independent
// of the material models. Earth and Moon have their own observed optical atlas.
float3 AstroSatellite(float3 p,float3 localSun,int id,float lod)
{
    float4 m=SolWeather(p*.518+id*.141,p,lod+.79);
    float4 ridge=SolWeather(p*2.4+.129*m.gba,p,lod+.63);
    float tone=.48*m.a+.27*m.g+.25*ridge.g;
    float3 slope=0;
    float crater=0;
    if(id!=13 && id!=20){
        SolCrater(p,5.817,id*8.141,.79,slope,crater);
        SolCrater(p,13.613,id*3.55,.53,slope,crater);
        SolCrater(p,49.141,53,.62,slope,crater);
    }
    float3 dust=float3(.48,.446,.389)*(.284+tone);
    float crack=abs(2*m.g-1+.276*(ridge.a-.5));
    float streak=SolFall(.0,.039,crack);
    if(id==10 || id==11 || id==3){
        dust=lerp(float3(.114,.121,.137),float3(.526,.461,.421),saturate(1.49*tone-.311));
    }else if(id==12){
        dust=lerp(float3(.72,.333,.057),float3(.998,.839,.39),smoothstep(.387,.599,tone));
        dust*=.53+.47*SolFall(.615,.749,m.g);
        dust=lerp(dust,float3(.069,.039,.025),smoothstep(.82,.959,ridge.g));
    }else if(id==13){
        float network=max(streak,.74*SolFall(.0,.042,abs(m.a-.45)));
        dust=lerp(float3(.679,.682,.655),float3(.31,.176,.114),network);
        dust*=.87+.38*ridge.g;
    }else if(id==14 || id==15){
        float3 ice=float3(.682,.713,.759);
        dust=lerp(float3(.185,.177,.19),ice,smoothstep(.452,.58,tone));
        if(id==15)dust*=float3(.48,.426,.367);
    }else if(id==20){
        dust=lerp(float3(.667,.276,.044),float3(.963,.596,.176),.53+.23*p.y+.12*m.g);
    }else if(id==21){
        dust=lerp(float3(.068,.049,.044),float3(.678,.641,.563),smoothstep(-.1,.13,p.x+.528*(m.a-.5)));
        dust*=1-.26*exp2(-225*abs(p.y));
    }else{
        dust=lerp(float3(.382,.393,.426),float3(.858,.879,.885),saturate(.69*tone*1.37));
        if(id==17)dust*=1.16-.26*streak*smoothstep(.55,.931,-p.y);
        if(id>=22 && id<=26)dust*=id==23?.375:.621;
        if(id==27)dust*=float3(1.06,.879,.83);
        if(id==16 && (int)_AstroMetadata.x!=id){
            float pit=length(p-normalize(float3(.4,-.13,-.859)));
            dust*=1-.62*SolFall(.28,.37,pit)+.34*exp2(-68*abs(pit-.34));
        }
    }
    return max(.01,dust*(.83+.36*ridge.a+crater)*saturate(1+.58*dot(localSun,slope)));
}

// The unmapped areas in these Viking and Voyager mosaics are white
// on Mimas and Deimos and black on the Uranian moons. Infer a gradual
// confidence fade from the local plate, preserving small dark craters.
float3 AstroVoyager(float2 uv,float level,float lod,int id,float3 model)
{
    float neighbourhood=_AstroPlate.SampleLevel(sol_linear_repeat_sampler,uv,lod+2.83).r;
    float wide=_AstroPlate.SampleLevel(sol_linear_repeat_sampler,uv,lod+4.44).r;
    float mean=.51;
    float3 pigment=float3(.465,.481,.515);
    if(id==11){mean=.512;pigment=float3(.251,.224,.207);}
    if(id==16){mean=.663;pigment=float3(.732,.749,.793);}
    if(id==23){mean=.585;pigment=float3(.262,.261,.28);}
    if(id==24){mean=.634;pigment=float3(.411,.382,.371);}
    if(id==25){mean=.474;pigment=float3(.368,.339,.321);}
    if(id==26){mean=.492;pigment=float3(.497,.491,.474);}
    float coverage=smoothstep(.52*mean,.871*mean,wide)*smoothstep(.284*mean,.667*mean,neighbourhood);
    if(id==11)coverage=SolFall(.572,.749,wide);
    if(id==16)coverage=SolFall(.718,.899,wide);
    float detail=clamp((level-neighbourhood)*1.39+(neighbourhood-mean)*.957,-.612,.856);
    float3 plate=pigment*(1+detail);
    // Match the missing footprint to this moon's own reflectance.
    float fill=dot(model,float3(.321,.502,.177));
    float3 missing=pigment*clamp(.624+.675*fill,.54,1.34);
    return lerp(missing,plate,coverage);
}

// The byte streams are unchanged USGS mosaic samples. Their code
// values are used as contrast measurements. Shapes, illumination, and colour response
// are separate from the georeferenced source. Mask unobserved dark borders.
float3 AstroSurvey(float3 p,int id,float lod,float3 model)
{
    float3 colour=model;
    [branch] if(id==(int)_AstroMetadata.x){
        float2 uv=SolUV(p);
        uv.x+=_AstroMetadata.y;uv.y=clamp(uv.y,.001,.999);
        float3 scan=_AstroPlate.SampleLevel(sol_linear_repeat_sampler,uv,lod+_AstroMetadata.w).rgb;
        if(_AstroMetadata.z>.5)colour=AstroVoyager(uv,scan.r,lod+_AstroMetadata.w,id,model);
        else{
            float level=dot(scan,float3(.2126,.7152,.0722));
            float3 response=float3(.661,.689,.719);
            float gain=.482;
            if(id==1){response=float3(.643,.264,.127);gain=.576;}
            if(id==3){response=float3(.227,.212,.198);gain=.28;}
            if(id==10){response=float3(.174,.148,.133);gain=.549;}
            if(id==12){response=.647;gain=.519;}
            if(id==13){response=float3(.698,.655,.546);gain=.589;}
            if(id==14){response=.463;gain=.457;}
            if(id==15){response=float3(.224,.207,.189);gain=.249;}
            if(id==17){response=float3(.784,.813,.868);gain=.417;}
            if(id==18){response=float3(.677,.664,.656);gain=.494;}
            if(id==19){response=float3(.651,.653,.656);gain=.468;}
            if(id==21){response=float3(.558,.538,.51);gain=.52;}
            if(id==27){response=float3(1.035,.91,1.074)*.661;gain=.618;}
            float3 observed=clamp(scan/gain,.112,1.918)*response;
            float coverage=smoothstep(.026,id==15?.084:.165,level);
            if(id==21)coverage=smoothstep(.009,.047,level);
            if(id==1){
                float cap=smoothstep(.948,.989,abs(p.y))*smoothstep(.487,.849,level);
                observed=lerp(observed,float3(.931,.828,.746),cap);
                coverage=1;
            }
            if(id==3)coverage=smoothstep(.009,.056,level);
            if(id==27){
                float wide=_AstroPlate.SampleLevel(sol_linear_repeat_sampler,uv,lod+3.42).g;
                coverage*=smoothstep(.152,.478,wide);
            }
            colour=lerp(model,observed,coverage);
        }
    }
    return colour;
}

float3 AstroGlobe(float3 n,float3 local,float3 ray,float3 sun,float3 localSun,int id,float lod)
{
    float mu=saturate(-dot(n,ray));
    float cosine=dot(n,sun);
    float lit=saturate(cosine);
    float rim=pow(1-mu,2.73);
    float3 result=0;
    [branch] if(id==0){
        result=AstroEarth(local,n,ray,sun,localSun,lod);
    }else if(id==8){
        float3 plasma=SolPlasma(local,-local);
        result=max(.001,plasma)*(.712+.288*mu);
    }else if(id==1){
        [branch] if((int)_AstroMetadata.x==1){
            float3 soil=AstroSurvey(local,id,lod,float3(.643,.264,.127));
            result=soil*(.014+1.413*pow(lit,.748));
            result+=float3(.471,.255,.109)*rim*smoothstep(-.12,.24,cosine)*.226;
        }else result=SolMars(local,localSun,Atlas(SolUV(local),lod));
    }else if(id==2){
        // Only the contrast field and validity mask are measured at
        // 365 nm. A low-amplitude proxy preserves the pale visible disc.
        float2 uv=SolUV(local);uv.y=clamp(1-uv.y,.001,.999);
        float2 uv365=_AstroUltraviolet.SampleLevel(sol_linear_repeat_sampler,uv,lod+.9);
        float contrast=_SolMeasured!=0?(uv365.r*255-128)*uv365.g/256:0;
        float3 bands=SolVenus(local,cosine);
        float3 continuum=float3(1.07,.975,.771)*(.011+1.228*pow(lit,.673));
        result=lerp(continuum,bands,.207)*(1+.481*contrast);
        result+=float3(1.,.759,.481)*rim*smoothstep(-.21,.211,cosine)*.138;
    }else if(id>=4 && id<=7){
        float3 cloud=AstroAtmosphereBands(local,id,lod);
        result=cloud*(.013+1.32*pow(lit,.766))+AstroHue(id)*rim*smoothstep(-.21,.124,cosine)*.148;
    }else{
        float reflectance=lerp(lit,1.31*lit/(.218+mu+lit),.64);
        [branch] if(id==9){
            float2 uv=SolUV(local);uv.y=clamp(1-uv.y,.001,.999);
            float grey=_SolSatellites.SampleLevel(sol_linear_repeat_sampler,uv,lod).a;
            if(_SolMeasured==0)grey=.61;
            float3 alb=float3(.989,.971,.94)*(.931*grey*grey+.034);
            result=alb*(.017+3.16*reflectance);
        }else{
            float3 rough=AstroSatellite(local,localSun,id,lod);
            rough=AstroSurvey(local,id,lod,rough);
            if(id==20)result=rough*(.031+1.22*pow(lit,.62))+rim*float3(.25,.167,.091)*saturate(cosine+.32);
            else result=rough*(.015+1.67*reflectance);
        }
    }
    return result;
}

float AstroStrip(float km,float centre,float width,float tau,float span)
{
    float sigma=max(.57*width,.85*span);
    float x=(km-centre)/max(.1,sigma);
    return tau*min(1.,width/(1.42*sigma))*exp2(-2.17*x*x);
}
float AstroOpacity(float r,int id,float angle,float span)
{
    // Radius in mean planetary units. This uses the same Cassini UVIS
    // optical-depth samples as the full-resolution Saturn pass.
    float tau=0;
    if(id==5){
        float km=r*58232;
        float lod=clamp(log2(max(.5,span*(8192./79000.))),0,5.4);
        float u=(km-66000)/79000;
        float observed=9*_AstroRingProfile.SampleLevel(sol_linear_clamp_sampler,float2(u,.5),lod);
        tau=max(0,observed-.0018)*smoothstep(66000,66600,km)*SolFall(144100,145000,km);
        if(_SolMeasured==0)tau=-log(max(.0001,1-SolRingDensity(r,5)));
    }else if(id==6){
        float km=r*25362;
        tau+=AstroStrip(km,41837,1.5,.30,span);
        tau+=AstroStrip(km,42234,2,.50,span);
        tau+=AstroStrip(km,42571,2,.30,span);
        tau+=AstroStrip(km,44718,7,.40,span);
        tau+=AstroStrip(km,45661,8,.30,span);
        tau+=AstroStrip(km,47176,1.6,.40,span);
        tau+=AstroStrip(km,47627,3,.30,span);
        tau+=AstroStrip(km,48300,5,.50,span);
        tau+=AstroStrip(km,50024,2,.10,span);
        tau+=AstroStrip(km,51149,58.1,1.46,span);
    }
    return 1-exp(-tau/max(.028,abs(angle)));
}

void AstroAnnuli(float3 ray,float3 off,float fwd,float3 pole,float3 light,
                 int id,float width,float distance,float pixel,inout float3 rgb,inout float range)
{
    float den=dot(ray,pole);
    if(abs(den)<.00002)return;
    float parameter=-dot(off,pole)/den;
    float d=(fwd+parameter*width)*distance;
    if(d>=range || d<=0)return;
    float3 p=off+parameter*ray;
    float r=length(p);
    if(r<1.11 || r>2.50)return;
    float size=id==5?58232:25362;
    float alpha=AstroOpacity(r,id,den,size*pixel/(width*max(.106,abs(den))));
    float s=dot(p,light);
    float coverage=s>0?1:smoothstep(.988,1.013,length(p-s*light));
    float face=dot(pole,light)*den<0?1:.39;
    float3 ring=id==5?float3(.896,.816,.704):float3(.317,.336,.382);
    float lit=(.35+.69*sqrt(abs(dot(pole,light))))*face;
    rgb=lerp(rgb,ring*(.068+.91*coverage)*lit,alpha);
    if(alpha>.37)range=d;
}

// A resolved disc is never enlarged. Below one pixel the optical point
// spread is weighted by phase, albedo, distance and occultation instead.
void AstroObjects(float3 ray,float pixel,float gain,inout float3 rgb,inout float range)
{
    [loop] for(int i=0;i<_AstroCount;++i){
        int k=6*i;
        float4 centre=_AstroBodies[k];
        float width=centre.w;
        float fwd=dot(ray,centre.xyz);
        if(fwd<=.0)continue;
        float3 flat=fwd*ray-centre.xyz;
        float q=dot(flat,flat);
        float reach=2.54*width+6*pixel;
        [branch] if(q>reach*reach)continue;
        float4 sun=_AstroBodies[k+1];
        float4 east=_AstroBodies[k+2];
        float4 pole=_AstroBodies[k+3];
        float4 zero=_AstroBodies[k+4];
        int id=(int)sun.w;
        float distance=east.w;
        float painted=width/pixel;
        float d=sqrt(max(0,q));
        float resolved=smoothstep(.33,1.65,painted);
        float3 glint=0;
        [branch] if(resolved<1 && distance<range && d<6*pixel){
            float r2=q/(pixel*pixel);
            float flux=pole.w*zero.w*gain;
            glint=AstroHue(id)*flux*(exp2(-1.41*r2)+.062*exp2(-.174*r2))*SolFall(20.,36.,r2);
            rgb+=glint*(1-resolved);
        }
        if(resolved<=0)continue;
        // Intersect the triaxial ellipsoid in units of the body's mean
        // radius. Tangent closest-approach coordinates avoid catastrophic
        // cancellation even at sub-arcsecond telescope apertures.
        float3 off=flat/max(width,1e-14);
        float3 extent=_AstroBodies[k+5].xyz;
        float3 start=float3(dot(off,east.xyz),dot(off,pole.xyz),dot(off,zero.xyz));
        float3 path=float3(dot(ray,east.xyz),dot(ray,pole.xyz),dot(ray,zero.xyz));
        float3 stretched=path*extent;
        float norm=max(1.e-8,dot(stretched,stretched));
        float along=-dot(start*extent,stretched)/norm;
        float3 closest=(start+along*path)*extent;
        float metric=dot(closest,closest);
        float delta=(sqrt(metric)-1)*width;
        [branch] if(delta<=.72*pixel){
            float z=along-sqrt(max(0,1-metric)/norm);
            float hit=(fwd+z*width)*distance;
            [branch] if(hit>0 && hit<range){
                float3 local=normalize(start+z*path);
                float3 surface=normalize(local*extent*extent);
                float3 n=surface.x*east.xyz+surface.y*pole.xyz+surface.z*zero.xyz;
                float3 light=float3(dot(sun.xyz,east.xyz),dot(sun.xyz,pole.xyz),dot(sun.xyz,zero.xyz));
                float lod=clamp(log2(1024/(SolTau*max(.1,painted))),0,8);
                float3 albedo=AstroGlobe(n,local,ray,sun.xyz,light,id,lod);
                albedo*=.013+.987*zero.w;
                if(id==5 && abs(light.y)>.002){
                    float t=-local.y/light.y;
                    if(t>0)albedo*=1-.86*AstroOpacity(length(local+t*light),id,light.y,66);
                }
                float cover=resolved*smoothstep(-.67,.67,-delta/pixel);
                rgb=lerp(rgb,albedo,cover);
                if(cover>.46)range=hit;
            }
        }
        if(id==5 || id==6)AstroAnnuli(ray,off,fwd,pole.xyz,sun.xyz,id,width,distance,pixel,rgb,range);
        if(id==0 && delta>0 && distance*fwd<range){
            float3 tangent=normalize(flat);
            float sunlit=smoothstep(-.14,.19,dot(tangent,sun.xyz));
            float scale=delta/max(.00034*pixel,.00239*width);
            float s=sunlit*SolFall(4,6,scale)*exp2(-scale);
            rgb+=float3(.089,.361,1.)*(s*1.7*resolved);
        }
    }
}
#endif
