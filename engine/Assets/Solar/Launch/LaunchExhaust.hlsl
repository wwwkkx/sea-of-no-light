#ifndef WS_ASCENT_EXHAUST
#define WS_ASCENT_EXHAUST
// Squared distance to the nearest of n equally spaced nozzle centres.
// The radius and phase match each bell in the solid engine cluster.
float NozzleRing(float2 polar,float ring,float count,float phase)
{
    float delta=(frac(polar.y*count-phase+.5)-.5)*(SolTau/count);
    return SolSquare(polar.x-ring)+4*polar.x*ring*SolSquare(sin(.5*delta));
}
float JetDistance(float2 plane,int kind,float depth,out float burn)
{
    burn=_LiftFx.y;
    float result=0;
    if(kind==3)result=length(float2(abs(plane.x)-2.061,plane.y))/1.783;
    else if(kind==4)result=length(plane)/1.14;
    else{
        float2 p=float2(length(plane),atan2(-plane.y,plane.x+.00001)/SolTau);
        if(kind==1){
            float a=min(dot(plane,plane),NozzleRing(p,1.827,8,.125))/.37454;
            float b=NozzleRing(p,3.43,18,.25)/.31472;
            result=sqrt(min(a,b));
            // Match the staggered power of the three groups. The sector
            // numbers repeat every 18, including on the atan2 seam.
            if(_LiftClock.y<0){
                float j=round(18*p.y-.25);
                burn=a<b?_LiftChambers.x:frac(.5*j)>.25?_LiftChambers.z:_LiftChambers.y;
            }
        }
        else if(kind==2)
            result=sqrt(min(dot(plane,plane)/1.113,NozzleRing(p,2.65,5,.08)/1.785));
        else result=sqrt(NozzleRing(p,1.58+(1.04/1.19)*depth,4,.23))/.437;
    }
    return result;
}
// The radial projection may collapse to a point when a camera follows
// the thrust axis. Clip in the plane through the closest approach. This
// avoids the subtraction of two squared camera distances on long lenses.
void TrimJet(inout VaporRay ray,float baseRadius,float rate)
{
    float extent=-ray.origin.y-min(ray.dir.y*ray.lo,ray.dir.y*ray.hi);
    float width=baseRadius+max(.01,extent)*rate;
    float2 p=ray.origin.xz,d=ray.dir.xz;
    float a=dot(d,d);
    float closest=-dot(p,d)/max(.00000001,a);
    float2 nearest=p+clamp(closest,ray.lo,ray.hi)*d;
    if(dot(nearest,nearest)>=width*width){ray.hi=ray.lo;return;}
    [branch] if(a>.00000001){
        float2 chord=p+closest*d;
        float q=sqrt(max(0,width*width-dot(chord,chord))/a);
        ray.lo=max(ray.lo,closest-q);
        ray.hi=min(ray.hi,closest+q);
    }
}

// Volumetric scatter in the hot air just outside the visible mixing layer.
// Use the distance from this sight line to the exposed luminous column.
// It disappears into vacuum and cannot shine through foreground hardware.
void LiftJetVeil(VaporRay ray,float lengthVisible,float natural,float opening,float power,
                 inout float4 medium,inout float distanceWeight)
{
    float2 d=ray.dir.xz;
    float t=clamp(-dot(ray.origin.xz,d)/max(.0001,dot(d,d)),ray.lo,ray.hi);
    float end=min(lengthVisible,.671*natural);
    float depth=clamp(-ray.origin.y-t*ray.dir.y,.08,end);
    float3 toLight=float3(0,-depth,0)-ray.origin;
    float centre=dot(toLight,ray.dir);
    float travel=clamp(centre,ray.lo,ray.hi);
    float3 p=ray.origin+travel*ray.dir;
    float3 rel=p+float3(0,depth,0);
    float radius=4.08+opening*depth;
    float radius2=dot(rel,rel)/(radius*radius);
    float halo=SolFall(1.02,5.21,radius2)*SolFall(.36,2.98,p.y);
    halo*=SolFall(.21,1,depth/natural)*SolFall(.81,5.67,centre-ray.hi);
    float tide=power*halo*(1-medium.a);
    [branch] if(tide>.002){
        float3 q=float3(p.xz*.72,depth*.21-6.51*_LiftClock.x);
        float2 eddy=float2(LiftEddy(q),LiftEddy(q.zxy*1.475+6.81))-.5;
        float flicker=.93+.263*eddy.x-.131*eddy.y;
        float3 glow=LiftTemperature()*flicker*(.348*exp2(-radius2)+.036);
        float a=.038*tide;
        medium+=float4(glow*tide,a);
        distanceWeight+=travel*a;
        LiftHeatHaze(ray,travel,tide*smoothstep(.214,.832,radius2),2.96*eddy,medium,distanceWeight);
    }
}

Radiance Exhaust(SolVary i)
{
    VaporRay view=MediumRay(i);
    clip(view.hi-view.lo-.0003);
    int kind=(int)_LiftFx.x;
    bool primary=kind==1;
    bool drive=kind==3 || kind==4;
    float force=_LiftFx.y,vacuum=_LiftFx.z;
    float axialLimit=max(.045,-_LiftBounds.y);
    float natural=max(axialLimit,_LiftBounds.w);
    float mouth=primary?4.007:kind==2?3.978:kind==3?3.844:kind==4?1.14:2.03;
    // As ambient air thins the previously confined core opens into a wide,
    // optically thin fan. Pressure is inferred from the ascent atmosphere.
    float rare=vacuum*vacuum*(.65+.35*vacuum);
    float opening=kind==7?1.008:lerp(.079,.474,rare);
    float air=1-vacuum;
    float body=primary?1-smoothstep(.41,.987,vacuum):air;
    float phase=_LiftClock.x;
    float strength=sqrt(max(.001,force));
    float pulse=LiftPulse();
    float3 hotGas=LiftTemperature();
    // The halo and the hot core have different supports. A narrow core
    // must retain its sampling density even when the halo is quite wide.
    VaporRay ray=view;
    TrimJet(ray,mouth*1.261,opening*1.275);
    // Re-evaluate the width using the tighter axial interval. The first
    // cut may have removed the widest part of this cone from the ray.
    TrimJet(ray,mouth*1.261,opening*1.275);
    if(!primary || air<.061)clip(ray.hi-ray.lo-.0003);
    float4 output=0;
    float accumulated=0;
    float size=drive?1.81:kind==2?1.15:.612;
    float3 rareHot=drive?float3(2.77,3.74,4.95):float3(5.611,5.183,4.837);
    float3 rareEdge=drive?float3(.143,.341,.697):float3(.351,.464,.687);
    int samples=_LiftClock.z>1?(primary?48:39):21;
    if(drive)samples+=_LiftClock.z>1?9:5;
    float path=max(0,ray.hi-ray.lo);
    float ds=path/samples;
    float closeDepth=max(0,-ray.origin.y-max(ray.dir.y*ray.lo,ray.dir.y*ray.hi));
    float denser=.817*ray.dir.y*smoothstep(5,32,path)*SolFall(3,24,closeDepth);
    float delta=0;
    [loop] for(int k=0;k<samples && path>.0003;k++){
        // Concentrate intervals at the throat in an oblique tracking shot.
        float a=(float)k/samples,b=(float)(k+1)/samples;
        float start=a+denser*a*(1-a);
        float stepLength=ds*(1+denser*(1-a-b));
        float travel=ray.lo+start*path+stepLength*ray.jitter;
        float3 p=ray.origin+travel*ray.dir;
        float d=-p.y;
        if(d<-.087 || d>axialLimit)continue;
        float h=max(0,d);
        float u=saturate(h/natural);
        float r=length(p.xz);
        float radius=mouth+opening*h;
        if(r>radius*1.261)continue;
        // Convect a pair of large shear modes in the annulus. They
        // perturb the mixing layer and leave the rigid outlets alone.
        float skirtRoll=0;
        [branch] if(primary && air>.027 && h>3.35){
            float3 v=float3(p.xz/max(1.4,.74*radius),log2(1+.043*h)*5.26-phase*5.95);
            float3 bend=float3(LiftEddy(v),LiftEddy(v.zxy+4.86),LiftEddy(v.yzx-3.711))-.5;
            skirtRoll=(bend.x*.65+.83*bend.y+1.37*bend.z)*smoothstep(3.35,22.83,h)*air;
        }

        // Map distance through a widening stream BEFORE transporting the
        // noise. Scaling the accumulated time by radius creates artificial
        // transverse stripes whose frequency increases throughout ascent.
        float width=1+.044*h;
        float along=log2(width)*6.53;
        float3 q=float3(p.xz*(1.18/width),along-9.972*phase);
        float rough=LiftEddy(q);
        float curl=LiftEddy(float3(q.yx*2.207,along*2.11-14.57*phase)+3.49*rough);
        float n=.641*rough+.359*curl;
        float blend=kind==7?0:smoothstep(1.07*size,12.53*size,h);
        float localPower=force;
        float throat=primary?air*SolFall(3.31,14.21,h):0;
        if(primary)blend*=1-.748*throat;
        float nearJet=0;
        [branch] if(blend<1){
            float distance=JetDistance(p.xz,kind,h,localPower);
            localPower=lerp(localPower,force,blend);
            float expanded=1+(kind==7?.229:lerp(.119,.371,rare))*h/size;
            if(primary)expanded=lerp(expanded,1.007+.105*h,throat);
            nearJet=distance/expanded;
        }
        float radial=lerp(nearJet,r/radius,blend);
        float shock=cos(1.957*h/(size*(1+.038*h))+2.309*radial+1.983*n)*
            air*air*exp2(-.156*h);
        // Shock cells contract toward the axis. Fine mixing-layer rolls
        // move with the local gas and decay where the jets coalesce.
        float plumeShear=0;
        [branch] if(throat>.001){
            float adjust=rsqrt(.68+.51*localPower);
            float cell=h*adjust/(1+.042*h);
            float cusp=abs(frac(.381*cell+.061)-.5);
            float diamond=exp2(-25*abs(radial-(.18+1.236*cusp)));
            float3 gases=float3(q.xy*4.21+.463*rough,along*2.831-phase*20.54);
            plumeShear=LiftEddy(gases+.325*curl)-.5;
            shock+=throat*((.152+.817*diamond)*cos(2.395*cell)+.491*plumeShear);
        }
        float outer=body*smoothstep(.041,.58,u);
        float fibre=.5;
        float fold=0;
        [branch] if(outer>.008){
            float3 lanes=float3(q.xy*1.913,along*.53-6.57*phase);
            fibre=LiftEddy(lanes+.419*rough);
            float4 cells=LiftFold(q*.042+.027*curl,0);
            fold=dot(cells-.5,float4(.37,.69,.24,.184));
        }
        float field=radial-(.087+.35*outer)*(n-.5)-.053*shock;
        field-=outer*(.378*(fibre-.5)+.364*fold);
        field+=throat*(.071-.231*plumeShear+.307*(.53-n))-.221*skirtRoll;
        field+=primary?body*smoothstep(.05,.23,u)*.116*(.47-rough):0;
        float breakup=u+outer*(.281*(.49-fibre)+.17*(.48-n)-.217*fold-.291*skirtRoll);
        float endFade=SolFall(.477,1,breakup);
        // A deflector or the departing lower stage clips an otherwise
        // longer jet. Avoid squeezing the entire flame into the last metre.
        float cut=SolFall(max(0,axialLimit-.87),axialLimit,h);
        float cap=smoothstep(-.086,.038,d)*min(cut,endFade);
        float profile=cap*SolFall(.362,1.157,field);
        float mixLayer=primary?smoothstep(.029,.42,u)*air:0;
        float strand=abs(.7*(fibre-.5)-.59*fold+.43*(n-.5));
        float hotWidth=.86+.057*shock-mixLayer*(.154+.408*strand);
        float core=SolFall(.172,hotWidth,field)*SolFall(.078,.647,u);
        float blue=exp2(-24*abs(field-.819))*SolFall(.016,.121,u);
        float dense=profile*(.298+.323*core+.041*shock)*(.721+.581*n);
        dense*=lerp(1.171,.105,smoothstep(.081,.93,u));
        dense+=cap*.064*blue;
        // Individual streams light up at slightly different rates, then
        // merge below the skirt into a white-hot central sheet.
        float startUp=primary?smoothstep(.007+.018*rough,.079+.029*rough,localPower):1;
        float white=core*(.93+.14*n);
        float3 coreLight=lerp(float3(36.4,32.1,29.9),float3(27.92,19.2,10.72),
            smoothstep(2.73,18.17,h));
        float3 envelope=hotGas*lerp(14.98,2.55,smoothstep(.042,.85,u));
        envelope*=lerp(float3(1,.837,.598),float3(1,.473,.221),saturate(field));
        float3 fire=lerp(envelope,coreLight,saturate(white));
        fire+=float3(.376,1.073,4.82)*blue;
        fire*=(1-.644*u)*(.947+.084*n);
        fire*=1-mixLayer*saturate((.35+.85*strand+.13*fold)*(1-.68*core));
        dense*=1-mixLayer*saturate(.34+.23*strand-.17*core);
        float fray=outer*(1-core);
        fire*=max(.36,1+fray*(.617*(fibre-.5)+.397*fold));
        dense*=max(.31,1+fray*(.527*(fibre-.5)+.53*fold));
        [branch] if(primary && air>.035){
            // Thin, almost transparent hot gas just outside a bell.
            // A bright reaction front and cooler entrained droplets
            // leave room for distinct cores through the water sheets.
            float edge=exp2(-39*SolSquare(field-.643+.105*n));
            float stream=clamp(.782+.64*n+.55*plumeShear+.094*shock,.42,1.65);
            float3 burnTint=lerp(float3(1,.351,.122),float3(.785,.883,1),smoothstep(.134,.962,localPower));
            float3 envelopeTint=lerp(float3(1,.297,.089),float3(.204,.374,1),smoothstep(.112,.473,localPower));
            float3 luminous=burnTint*(7.724+15.93*core)*core+envelopeTint*(1.68+6.175*edge);
            // Leaner pockets burn blue. Richer filaments at the interface
            // brighten as the streams entrain air, then lose luminosity.
            float seam=smoothstep(.21,.81,field)*smoothstep(1.94,7.55,h);
            float orange=seam*smoothstep(.24,.876,n+.763*plumeShear+.377*skirtRoll);
            luminous+=orange*float3(7.743,2.247,.417);
            luminous*=stream*max(.324,.831+.227*shock+.417*plumeShear);
            fire=lerp(fire,luminous,throat);
            dense*=lerp(1,(.39+.124*core)*stream,throat);
            float streak=saturate(.527+.084*shock+1.213*(fibre-.44)-.818*strand+.766*skirtRoll);
            fire*=lerp(1,.305+.878*streak,body*(1-throat));
            dense*=lerp(1,.484+.699*streak,body*(1-throat));
        }
        float dilution=saturate(mouth/radius);
        float bloom=exp2(-2.5*field*field);
        float skirt=SolFall(.603,1.17,field);
        float expansion=cap*skirt*pow(dilution,2.34)*(.284*bloom+.059*blue);
        expansion*=.836+.355*n;
        // The upper-stage efflux is hot but optically very thin. Aft
        // views integrate a much longer gas column than broadside ones.
        // Resolve the individual jets before the vacuum fan merges.
        if(kind==2){
            float hollow=smoothstep(1.67,11.62,h);
            float streak=exp2(-36*abs(field-.42-.14*(n-.5)));
            expansion*=lerp(.213,.061+.078*streak,hollow);
        }
        // The transfer pair is a pair of independent gas sources. March
        // through both skewed columns, including the shared region. At
        // constant mass flux the density falls with inverse area. Approximate
        // the rapid loss of visible excitation as each stream expands.
        // A weak annulus at the exit comes from the film-cooling layer.
        if(kind==3){
            float exitRadius=1.783;
            float jet=exitRadius+.392*h;
            float area=SolSquare(exitRadius/jet);
            float2 dist=float2(length(p.xz-float2(2.061,0)),length(p.xz+float2(2.061,0)))/jet;
            float2 gaussian=exp2(-3.19*dist*dist);
            float2 rim=dist-.797-.066*(n-.5);
            float2 sleeve=exp2(-137*rim*rim);
            float hot=pow(area,.773);
            float scatter=.0046*(1-hot);
            float2 lobes=gaussian*(.0527*hot+scatter)+sleeve*(.0096*hot);
            float2 shear=float2(1,1)+(.277*n-.14)+.093*(curl-rough);
            expansion=cap*area*dot(lobes,shear);
            bloom=saturate(gaussian.x+gaussian.y);
            dilution=sqrt(area);
        }
        float bright=exp2(-h*.122/size);
        float3 thin=lerp(rareEdge,rareHot,saturate(bright*(.29+.81*bloom)));
        thin*=.487+.513*dilution;
        if(kind==3)thin*=lerp(float3(.874,.909,.962),float3(1.14,1.006,.914),bloom);
        float density=lerp(expansion,dense,body)*localPower*startUp;
        float3 shade=lerp(thin,fire,body)*pulse*sqrt(max(.001,localPower));
        float contribution=(1-output.a)*(1-exp2(-1.4427*max(0,density)*stepLength));
        output+=float4(shade,1)*contribution;
        accumulated+=travel*contribution;
        delta+=contribution*outer;
        if(output.a>.998)break;
    }
    [branch] if(primary && air>.06){
        float power=body*strength*smoothstep(.019,.381,force)*pulse;
        LiftJetVeil(view,axialLimit,natural,opening,power,output,accumulated);
    }
    clip(output.a+dot(output.rgb,1)-.00003);
    float inverse=rcp(max(.000004,output.a));
    // Only the slower outer folds move relative to the nozzle anchor.
    float3 shift=float3(0,-LiftDelta()*delta*inverse*8.3,0);
    return BlendVapor(view,output,accumulated*inverse,false,shift);
}
#endif
