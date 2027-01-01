#ifndef SOL_HELIOS_WEATHER
#define SOL_HELIOS_WEATHER
float4 _SolAir;             // P/P0, scale height, solar weight, density
Texture2D<float4> _SolSkyTable;
Texture2D<float4> _SolSkyPath;
// Height and optical integration are planet-centred, never chart-centred.
// Work in tangent metres at the eye so the planetary term cancels analytically.
float HlAltitude(float t,float y) {
    float h=HlDatumEye();
    float k=h*(2*GeoRadius+h)+t*(t+2*(GeoRadius+h)*y);
    return k/(GeoRadius+sqrt(max(0,GeoRadius*GeoRadius+k)));
}
float2 HlIntersection(float y,float altitude) {
    float h=HlDatumEye();
    float b=(GeoRadius+h)*y;
    float d=(h-altitude)*(2*GeoRadius+h+altitude);
    float discriminant=b*b-d;
    if(discriminant<0)return float2(-1,-1);
    float root=sqrt(discriminant);
    float farHit=-b+root;
    float nearHit=b<0 && farHit>.0001?d/farHit:-b-root;
    if(b>0 && nearHit<-.0001)farHit=d/nearHit;
    return float2(nearHit,farHit);
}
float HlFlow() {
    if(SolBody==2)return -76;
    if(SolBody==4)return 103;
    if(SolBody==5)return 152;
    if(SolBody==6)return -115;
    return -184;
}
float3 HlDrift() {
    float3 radial=_SolF[61].xyz;
    return HlLocal(float3(-radial.z,0,radial.x))*(HlFlow()*SolMotion);
}
float3 HlTint(float3 dye) {
    float light=max(.054,dot(dye,float3(.2126,.7152,.0722)));
    float3 colour=lerp(HlColour(),clamp(dye/light,.19,1.77),.55);
    if(SolBody==4)colour*=float3(1.04,.927,.842);
    if(SolBody==5)colour*=float3(1.032,.97,.813);
    if(SolBody==6)colour*=float3(.879,1.028,1.02);
    if(SolBody==7)colour*=float3(.793,1,1.11);
    return colour/max(.74,SolMax(colour));
}
float4 HlVolume(float3 uv,float mip) {
    return _SolMist.SampleLevel(sol_trilinear_repeat_sampler,uv,mip);
}
// Reflect the cloud coordinates across a diagonal plane to keep fine
// billows out of alignment with the macro texture. An orthogonal change
// of basis preserves the mip footprint and the motion vector.
float3 HlFold(float3 p) {return p.yzx-(2./3.)*dot(p,1);}
float3 HlCumulus(float3 p,float4 parent) {
    return HlFold(p)*3.173+(parent.brg-.5)*.291+float3(.67,.21,.19);
}
// The local maxima can loft a small crystal-rich cloud above its bank.
// Limit the vertical offset and use the same field for light and view.
float HlBroad(float4 x,float strength) {
    float high=smoothstep(.575,.833,x.g+.534*(x.b-.5)+.17*(x.r-.5));
    return dot(x.rgb,float3(.425,.121,1.014))-.762+strength*high;
}
float HlBillow(float4 x) {
    return dot(x.rgb,float3(.211,.083,.206))-.248;
}
float HlDeck(float z,float field,float high,float textureBias) {
    float regime=_SolF[64].w==1?-.129:_SolF[64].w==2?.136:0;
    float signal=field+regime+textureBias+.36*(high-.43);
    if(SolBody==2) {
        float bottom=SolFall(-.18,.242,z);
        float top=smoothstep(.45,1.09,z);
        float optical=.286+.68*signal-.53*top-.386*bottom;
        return smoothstep(-.078,.147,optical)*smoothstep(-.21,.035,z)*SolFall(.94,1.16,z);
    }
    float above=z+HlBase/(HlTop-HlBase);
    float bank=.53*signal-.134-.753*above;
    float seabed=smoothstep(-.103,.127,bank)*SolFall(-.143,.05,above);
    float heel=SolFall(.072,.505,above);
    float cap=smoothstep(.36,1.175,above);
    float anvil=signal+.019-.327*cap-.342*heel;
    float cloud=smoothstep(-.101,.123,anvil)*SolFall(.87,1.146,z)*smoothstep(-.137,.191,above);
    return max(seabed,cloud);
}
float3 HlCloudLight(float3 tint,float elevation,float z,float mu,float transmission,float detail,float day) {
    float fromBottom=SolBody==2?z:z+HlBase/(HlTop-HlBase);
    float lower=SolBody==2?0:SolFall(-.034,.086,fromBottom);
    float upward=lerp(saturate(.91*fromBottom+.15),clamp(.972+.92*fromBottom,.23,.952),lower);
    float g=.644+detail*.076;
    float phase=.132*(1-g*g)*pow(max(.063,1+g*g-2*g*mu),-1.5);
    float3 cool=lerp(tint*float3(.17,.264,.479),float3(.093,.139,.264),.51);
    if(SolBody==2)cool=tint*float3(.58,.464,.29);
    float3 warm=lerp(float3(1.41,.321,.093),float3(1.13,.923,.708),smoothstep(-.034,.421,elevation));
    if(SolBody>=6)warm=lerp(warm,float3(.829,.924,1.06),.57);
    float3 skylight=lerp(cool,tint*.518,saturate(transmission*.362));
    float3 ambient=skylight*(.42+.83*upward);
    float ice=smoothstep(.34,.909,z)*smoothstep(.26,.74,detail);
    ice*=SolBody==2?0:SolBody>=6?.67:.39;
    float3 silver=lerp(tint,1,.173+.43*transmission+ice*(.771-.34*transmission));
    // A short, weakly directional second pass through the cloud lends
    // colour to deep shadow. Bound it at the bright face and at night.
    float scattered=sqrt(transmission)*(1-transmission);
    ambient+=.19*scattered*tint*silver*(.44+.56*upward);
    float3 direct=warm*silver*(.041+1.588*transmission+phase*(.12+.95*transmission));
    float3 lit=ambient+direct*(.3+.76*upward)*smoothstep(-.133,.192,elevation);
    // Thin crystal caps return less of the pigment of the lower deck.
    float peak=ice*smoothstep(.23,.83,transmission);
    float brightness=dot(lit,float3(.2126,.7152,.0722));
    lit=lerp(lit,brightness*float3(1.12,1.14,1.16),.64*peak);
    lit*=1-.303*lower;
    if(SolBody==4)lit*=float3(1.26,1.16,1.076);
    if(SolBody==5)lit*=float3(1.33,1.28,1.114);
    return lit*day+tint*(.007+.022*upward)*(1-day);
}
float4 HlMarch(float3 ray,float sceneRange,float jitter,out float2 moments) {
    moments=0;
    if(HlVacuum)return 0;
    float deck=HlTop-HlBase;
    float h0=HlDatumEye();
    float bottom=SolBody==2?HlBase-.21*deck:-.91*deck;
    float top=HlBase+1.15*deck;
    float2 outer=HlIntersection(ray.y,top);
    if(outer.y<=0)return 0;
    float start=max(0,outer.x),end=outer.y;
    float2 inner=HlIntersection(ray.y,bottom);
    if(h0<bottom)start=max(start,inner.y);
    else if(inner.x>0)end=min(end,inner.x);
    if(!HlGas)end=min(end,sceneRange);
    if(end<=start)return 0;
    float above=smoothstep(140000,420000,h0);
    if(above>=1)return 0;
    // The ray interval, filtering footprint and aerosol depth are coupled.
    // Integrating the whole tangential chord with a fixed step count creates
    // concentric shelves hundreds of km wide. Optical depth compresses the tail.
    float extent=min(end-start,deck*8.24);
    int count=SolTier==0?18:SolTier==1?27:SolTier==2?38:50;
    count=min(count,12+(int)(extent/(deck*.038)));
    float bend=SolFall(.14,2.54,start/deck)*.819;
    float3 eye=float3(0,GeoRadius+h0,0);
    float3 centre=normalize(eye+ray*(start+min(.407*extent,deck*1.92)));
    float3 d=normalize(GeoWorld(centre));
    float4 tracer;
    if(HlGas)tracer=HlTracer(d,.35);
    else tracer=float4(HlBlanket(d),.43);
    float3 tint=HlTint(tracer.rgb);
    float albedo=saturate(.23+.84*dot(tracer.rgb,float3(.29,.57,.14)));
    float shadowPlane=HlRingShade(centre);
    float elevation=dot(centre,SolSun);
    float daylight=smoothstep(-.205,.127,elevation)*(.498+.502*shadowPlane);
    float mu=dot(ray,SolSun);
    float3 worldRay=GeoWorld(ray);
    float3 worldSun=GeoWorld(SolSun);
    float3 origin=GeoWorld(eye)-GeoWorld(HlDrift())*SolTime;
    float period=(SolBody==2?7.25:SolBody==4?8.73:SolBody==5?9.55:7.91)*deck;
    float3 direction=worldRay/period;
    float3 base=origin/period;
    // Fixed tilt across the deck and a gentler cap on Uranus. This
    // projection vanishes at the poles and stays continuous at longitude
    // wrap. Advected parcels retain HlDrift for temporal reprojection.
    float3 radial=_SolF[61].xyz;
    float3 shear=float3(-radial.z,0,radial.x)*(SolBody==2?-.018:SolBody==4?.036:
                                               SolBody==5?.064:SolBody==6?-.025:-.039);
    float loft=SolBody==4?.132:SolBody==5?.067:SolBody==7?.082:SolBody==6?.043:0;
    float3 sunlight=worldSun*(.136*deck/period)+shear*(.136*elevation);
    float fade=1;
    float3 sum=0;
    float thin=0;
    float opacity=SolBody==2?15.44:9.23;
    float3 remote=lerp(HlColour(),float3(.48,.613,.818),SolBody==2?.10:.406)*(.011+.359*daylight);
    float viewDepth=SolBody==2?.41:.283;
    float scalar=lerp(1.27,.78,saturate(.5+.5*ray.y));
    [loop] for(int i=0;i<count;i++){
        if(fade<.008)break;
        // Rotating the stratum offset prevents the same camera-space
        // dither phase from cutting a column through every cloud layer.
        float offset=frac(jitter+.38196601125*i);
        float u=(i+.089+.822*offset)/count;
        float t=start+extent*lerp(u,u*u,bend);
        float stepLength=(extent/count)*(1-bend+2*bend*(i+.5)/count);
        float dz=stepLength/deck;
        float z=(HlAltitude(t,ray.y)-HlBase)/deck;
        float3 p=base+direction*t+shear*z;
        // Bound the frequency present in a long integration interval. The
        // second and third footprints scale with their own texture frequency.
        float lod=clamp(log2(max(.126,stepLength*39/period)),0,3.91);
        float4 a=HlVolume(p,lod);
        float4 b=HlVolume(HlCumulus(p,a),min(4.28,lod+.471));
        float signal=HlBroad(a,loft)+HlBillow(b);
        float density=HlDeck(z,signal,tracer.a,.004);
        if(density<.0004)continue;
        float fine=0;
        [branch] if(SolTier>0 && t-start<5.71*deck){
            float4 erosion=HlVolume(p.zxy*9.67+.275*b.brg+.11,min(4.42,lod+.847));
            float breakup=HlBillow(erosion)+.067*(erosion.g-.5);
            float edge=SolFall(.98,4.93,(t-start)/deck)*saturate(density*6);
            fine=(.418*(erosion.g-.5)+1.26*breakup)*edge;
            density=lerp(density,HlDeck(z,signal,tracer.a,breakup*.827-.036),edge*.931);
            // Only the illuminated, near side of a resolved bank needs
            // the final pulse of turbulence. Avoid extra samples after
            // extinction, near the limb, and on the low quality tiers.
            [branch] if(SolTier>=2 && HlGas && edge>.025 && fade>.145 && density>.021) {
                float3 q=HlFold(p.zxy)*23.8+.154*erosion.brg+.11*b.rgb;
                float4 curls=HlVolume(q,min(4.68,lod+1.15));
                float crisp=edge*smoothstep(.145,.61,fade)*SolFall(.68,2.06,lod);
                float tuft=dot(curls-.482,float4(.52,.35,.73,.27))*crisp;
                density=saturate(density+1.17*tuft*density*(1-density));
                fine+=.72*tuft;
            }
        }
        density*=.67+.33*a.g;
        float transmittance=exp(-density*dz*opacity);
        float contribution=(1-transmittance)*fade;
        float4 key=HlVolume(p+sunlight,.05+lod);
        float4 front=HlVolume(HlCumulus(p+sunlight,key),.82+lod);
        float nearShadow=HlDeck(z+.136*elevation,HlBroad(key,loft)+HlBillow(front),tracer.a,.0);
        float longShadow=nearShadow;
        [branch] if(SolTier>=1){
            float4 farKey=HlVolume(p+sunlight*3.72,.95+lod);
            longShadow=HlDeck(z+.506*elevation,HlBroad(farKey,loft),tracer.a,.011);
        }
        // Near-facing edges catch direct sun above the larger shadow.
        // The first two probes follow the same folded field as the view.
        float rim=saturate(2.43*(density-nearShadow));
        float lightPath=exp2(-1.79*nearShadow-2.471*longShadow);
        lightPath=lerp(lightPath,1,(.142+.089*rim)*saturate(1.04-density));
        float detail=saturate(.432+.519*(a.g-.45)+.844*(b.r-.46)+.236*(b.a-.46)+1.11*fine+.17*rim);
        float3 light=HlCloudLight(tint,elevation,z,mu,lightPath,detail,daylight);
        if(SolBody==4)light*=lerp(1,_SolAir.z,.63);
        light*=lerp(.545,1.429,detail)*(.62+.64*albedo)*(.957+.113*rim);
        float aerial=1-exp2(-((t-start)*viewDepth*scalar+min(start*.116,1.04*deck))/deck);
        float3 horizon=lerp(remote,HlColour()*(.031+.583*daylight),.364);
        light=lerp(light,horizon,aerial*.916);
        // Soft cloud-to-cloud illumination. Disable rapid luminance changes in
        // the reduced-motion mode and give clear-weather flight a quiet deck.
        if(HlGas && SolMotion>.7 && _SolF[64].w==2){
            float strike=frac(.167*SolTime+.213*SolBody);
            float pulse=exp2(-19*strike)*(1+.58*sin(75*strike));
            light+=float3(.39,.55,1)*pulse*pow(saturate(1.8*(a.b-.19)),8)*.66;
        }
        sum+=contribution*light;
        thin+=contribution*4096/max(1,t);
        fade*=transmittance;
    }
    // Molecular extinction between the eye and the near face of Venus'
    // clouds must also apply to the composite alpha. It becomes overwhelming
    // on a shallow chord, far before the ray leaves the planet silhouette.
    float below=1;
    if(SolBody==2) {
        float path=lerp(21000,43500,smoothstep(0,49300,h0));
        below=exp(-start/path*SolFall(bottom-300,bottom+35,h0));
    }
    above=1-(1-above)*below;
    float alpha=1-fade;
    moments=float2(thin,alpha)*(1-above);
    return float4(sum,alpha)*(1-above);
}

float3 HlGasSky(float3 ray,float viewLight,float day) {
    float3 pigment=HlColour();
    float grazing=exp2(-abs(ray.y)*7.38);
    float mist=SolFall(.071,.396,SolSun.y);
    float toward=saturate(viewLight);
    float3 overhead=SolBody==4?float3(.051,.108,.242):
                    SolBody==5?float3(.048,.113,.257):
                    SolBody==6?float3(.056,.227,.279):float3(.031,.111,.227);
    float3 rim=lerp(pigment*.832,float3(.853,.889,1.06),.293);
    float sunGlow=pow(toward,7);
    float3 sky=lerp(overhead,rim,grazing);
    sky=lerp(sky,overhead*.306,SolFall(-.24,.02,ray.y));
    sky=lerp(sky,sky*float3(1.91,.711,.304),mist*(.22+.67*sunGlow));
    sky+=lerp(float3(1,.51,.25),float3(1,.959,.901),1-mist)*
        (.364*sunGlow+1.24*pow(toward,61));
    return max(0,sky*(.013+.88*day));
}

float3 HlAtmosphere(float3 ray,float range,float3 rgb,bool sky) {
    if(HlVacuum)return rgb;
    float h=HlDatumEye();
    float day=smoothstep(-.17,.138,SolSun.y);
    float mu=dot(ray,SolSun);
    if(SolBody==2) {
        float low=SolFall(31200,65100,h);
        float dusk=SolFall(.016,.42,SolSun.y);
        float3 horizon=float3(1.242,.58,.183);
        float3 ceiling=float3(1.16,.786,.494);
        float3 light=lerp(horizon,ceiling,smoothstep(.024,.68,ray.y));
        float glow=pow(saturate(mu),3.9);
        // Under the thick deck the sky is a broad diffuse emitter. Near
        // the cloud base the incident direction becomes more apparent.
        light*=.748+.168*exp2(-abs(ray.y)*7)+(.167+.229*(1-low))*glow;
        light=lerp(light,light*float3(1.13,.679,.492),.76*dusk);
        light*=lerp(float3(.016,.014,.014),float3(1,1,1),day);
        // Blend the near-surface fit into the Magellan-derived density
        // profile. The weak floor accounts for a diffuse haze below the deck.
        float relative=saturate(_SolAir.w/65.24);
        float k=.000040+.000087*pow(relative,.56);
        // A shorter wavelength loses terrain contrast over less distance.
        // These are effective RGB coefficients, including multiple
        // scattering, not a reconstruction of a Venera sensor spectrum.
        float3 extinction=1-exp(-min(2e6,range)*k*lerp(1,float3(.891,1.18,1.724),low));
        float sunlight=1-smoothstep(60500,91800,h);
        float3 upper=lerp(float3(.925,.663,.366),float3(.27,.256,.204),smoothstep(.024,.82,ray.y));
        float3 layer=lerp(upper*(.016+.7*day),light,low);
        float shaft=pow(saturate(mu),36);
        layer+=float3(.36,.236,.142)*shaft*day*(1-low);
        return lerp(rgb,layer,extinction*sunlight);
    }
    // Approximate optical column along the curved tangent. A horizon ray
    // skims much denser air than a ray toward the zenith. With rings, the
    // same column veils both sides of the alpha threshold used for depth.
    if(h>HlTop+9*HlScale)return rgb;
    float height=max(0,h-.66*HlTop)/HlScale;
    float overhead=exp(-height);
    float3 field=HlGasSky(ray,mu,day);
    float2 coord=float2(.5*length(ray-SolSun),.5+.5*sign(ray.y)*sqrt(abs(ray.y)));
    float3 radiance=_SolSkyTable.SampleLevel(sol_linear_clamp_sampler,coord,0).rgb;
    float4 through=_SolSkyPath.SampleLevel(sol_linear_clamp_sampler,coord,0);
    float closeSky=.93*SolFall(1.15,5.05,height);
    bool ringSystem=SolBody==5 || SolBody==6 || SolBody==7;
    bool skyPath=sky || (ringSystem && SolEyeToGround(ray)<0);
    float radius=GeoRadius+h;
    float downward=min(0,ray.y);
    float delta=radius*downward*downward/(sqrt(max(.00001,1-downward*downward))+1);
    float column=exp(-max(0,height-delta/HlScale));
    float thinning=1-smoothstep(5.4,8.8,height);
    float secant=rsqrt(max(1e-5,HlScale/radius+pow(max(.0,ray.y),2)));
    float optical=.573*column*secant;
    if(skyPath) {
        float3 ext=SolBody>=6?float3(1.19,1.01,.88):float3(1.24,1.05,.878);
        float3 trans=exp(-optical*ext);
        float3 skyColour=lerp(field,field*float3(1.12,.872,.55),saturate(column*.53));
        // Solar aureole can shine through an optically thin veil. The ring
        // shadow attenuates the core before this atmospheric composite.
        float shade=ringSystem?HlRingShade(float3(0,1,0)):1;
        float3 disc=HlSolarDisc(ray)*shade;
        float3 result=rgb*trans+skyColour*(1-trans);
        result+=disc*.17*day*(1-trans);
        float3 complete=rgb*through.rgb+radiance*(.41+.59*shade);
        complete+=field*through.rgb*(1-through.a);
        return lerp(rgb,lerp(result,complete,closeSky),thinning);
    }
    // Hide the reference level under haze as the sight line approaches
    // the limb. The nearby volume bank supplies the view at depth.
    float low=SolFall(.42*HlTop,1.11*HlTop,h);
    float tangent=SolFall(.075,.271,abs(ray.y));
    float haze=saturate(low+.238*overhead+.87*tangent*(1-exp(-.297*optical)));
    float3 backdrop=radiance+field*through.rgb;
    float edge=SolFall(.013,.11,abs(ray.y));
    float blend=closeSky*lerp(.56,.93,edge);
    return lerp(rgb,lerp(field,backdrop,blend),haze*thinning);
}
#endif
