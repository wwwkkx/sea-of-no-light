#ifndef WS_ASCENT_STEAM
#define WS_ASCENT_STEAM

float4 _LiftWaterPorts[24],_LiftWaterPaths[24];
float4 _LiftBanks[20],_LiftFronts,_LiftDrift,_LiftFlow;
float4 _LiftSpots,_LiftDrive,_LiftFixtures[18];
float4x4 _LiftStation,_LiftClose;
Texture2D<float> _LiftDetailMap;

// The two reusable blocker maps switch from sunlight to finite work
// lights at dusk. Only XY require perspective division. The shadow
// pass writes reversed *linear* depth into the single-channel textures.
float LiftFogShadow(Texture2D<float> atlas,float4 q,float pixels)
{
    bool cone=_LiftSpots.x>.5;
    float2 uv=cone?q.xy/max(.023,q.w):q.xy;
    float edge=max(abs(uv.x),abs(uv.y));
    float shadow=1;
    [branch] if(pixels>=1 && (!cone || (q.w>.023 && q.w<3.98)) && edge<.999){
        int2 address=int2((float2(.5,-.5)*uv+.5)*pixels);
        float blocker=atlas.Load(int3(address,0));
        float bias=cone?.79*q.w/pixels:.00078;
        float visible=smoothstep(-bias,bias,.5+.5*q.z-blocker);
        shadow=lerp(.232+.768*visible,1,smoothstep(.911,.999,edge));
    }
    return shadow;
}

float3 LiftShaft(float3 p,int k)
{
    float4 lamp=_LiftFixtures[k*3];
    float4 axis=_LiftFixtures[k*3+1];
    float4 energy=_LiftFixtures[k*3+2];
    float3 d=p-lamp.xyz;
    float r2=dot(d,d);
    float beam=smoothstep(axis.w,lamp.w,dot(d,axis.xyz)*rsqrt(max(.01,r2)));
    return energy.xyz*(beam/max(.1,r2+energy.w));
}

// Accumulate the local radiance once at the optical centre of the layer.
// This keeps six lights and two depth lookups outside the marching loop.
float3 LiftScatteredLight(float3 relative)
{
    float3 work=0;
    float wide=LiftFogShadow(_LiftBroadMap,mul(_LiftLarge,float4(relative,1)),_LiftDim.w);
    float sunlight=_LiftSpots.x>.5?1:wide;
    [branch] if(_LiftWork.w>.003){
        float3 p=mul(_LiftStation,float4(relative,1)).xyz;
        float nearLight=1;
        if(_LiftSpots.x>.5)
            nearLight=LiftFogShadow(_LiftDetailMap,mul(_LiftClose,float4(relative,1)),_LiftDim.x);
        work=nearLight*LiftShaft(p,0)+LiftShaft(p,1)*(_LiftSpots.x>.5?wide:1);
        work+=LiftShaft(p,2)+LiftShaft(p,3)+LiftShaft(p,4)+LiftShaft(p,5);
        work*=.103*_LiftWork.w;
    }
    return .193*sunlight*_LiftKey.rgb+work;
}
float3 LiftFogKey()
{
    // Work light direction and Sun are both expressed in camera space.
    float3 aim=lerp(_LiftSun.xyz,_LiftWork.xyz,smoothstep(.33,.71,_LiftWork.w));
    aim=mul((float3x3)_LiftLocal,aim);
    return aim*rsqrt(max(.0001,dot(aim,aim)));
}

// Thin suspended dust makes a work light visible when looking into it.
// Integrate the actual cone in the pad frame. This is a short geometric
// query, not a full-screen fog march or a screen-aligned shaft texture.
float LiftAerosol(float3 offset,float3 view,float4 axis,float inner,float4 energy,float invRange)
{
    float r2=dot(offset,offset);
    float inv=rsqrt(max(.001,r2));
    float z=dot(offset,axis.xyz);
    float angular=smoothstep(axis.w,inner,z*inv);
    float cap=smoothstep(.018,.157,z*invRange)*SolFall(.738,1.767,z*invRange);
    float forward=saturate(-dot(view,offset)*inv);
    float f=forward*forward;
    f*=f;
    float phase=.027+.183*f+.671*f*f*f*f;
    return cap*angular*phase/max(.001,r2+energy.w);
}

Radiance LaunchAir(SolVary i)
{
    VaporRay ray=MediumRay(i);
    clip(ray.hi-ray.lo-.001);
    float3 energy=0;
    float total=0;
    float weightedDistance=0;
    [loop] for(int k=0;k<6;k++){
        float4 lamp=_LiftFixtures[k*3];
        float4 axis=_LiftFixtures[k*3+1];
        float4 source=_LiftFixtures[k*3+2];
        float range=sqrt(max(1,source.w/.153));
        float3 q=ray.origin-lamp.xyz;
        float y=dot(q,axis.xyz);
        float dy=dot(ray.dir,axis.xyz);
        float inv=(2*step(0,dy)-1)/max(.000001,abs(dy));
        float2 slab=(float2(.018,1.767)*range-y)*inv;
        float lo=max(ray.lo,min(slab.x,slab.y)),hi=min(ray.hi,max(slab.x,slab.y));
        if(hi-lo<.018)continue;
        q+=lo*ray.dir;
        y=dot(q,axis.xyz);
        // With positive axial depth the accepted segment is connected.
        // Solve in metres from the slab entry. Use the product of roots
        // for the smaller one to keep tangencies stable on long lenses.
        float m=axis.w*axis.w;
        float a=dy*dy-m;
        float b=y*dy-m*dot(q,ray.dir);
        float c=y*y-m*dot(q,q);
        float last=c+(hi-lo)*(2*b+(hi-lo)*a);
        if(min(c,last)<0){
            float discriminant=b*b-a*c;
            if(discriminant<=0 || (max(c,last)<0 && a>=0))continue;
            float root=-b-(2*step(0,b)-1)*sqrt(discriminant);
            float d=root*(2*step(0,a)-1)/max(.0000001,abs(a));
            float e=c*(2*step(0,root)-1)/max(.0000001,abs(root));
            float first=a<0?min(d,e):max(d,e);
            float end=a<0?max(d,e):min(d,e);
            if(last<0)hi=min(hi,lo+end);
            if(c<0)lo+=max(0,first);
        }
        if(hi-lo<.018)continue;
        float t=.5*(lo+hi);
        float3 pos=ray.origin+t*ray.dir;
        float3 halfChord=ray.dir*(.28867513*(hi-lo));
        float left=LiftAerosol(pos-lamp.xyz-halfChord,ray.dir,axis,lamp.w,source,rcp(range));
        float right=LiftAerosol(pos-lamp.xyz+halfChord,ray.dir,axis,lamp.w,source,rcp(range));
        float contribution=.5*(hi-lo)*(left+right);
        float3 relative=t*ray.world;
        if(_LiftSpots.x>.5){
            if(k==0)contribution*=LiftFogShadow(_LiftDetailMap,mul(_LiftClose,float4(relative,1)),_LiftDim.x);
            if(k==1)contribution*=LiftFogShadow(_LiftBroadMap,mul(_LiftLarge,float4(relative,1)),_LiftDim.w);
        }
        float3 value=source.xyz*contribution;
        float weight=dot(value,float3(.264,.634,.102));
        weightedDistance+=weight*t;
        energy+=value;
        total+=weight;
    }
    clip(total-.016);
    float travel=weightedDistance/max(.001,total);
    float3 spot=ray.origin+travel*ray.dir;
    float3 dust=spot/143.7+float3(-.004,.001,.006)*_LiftClock.x;
    float haze=.861+.278*LiftFold(dust,1).b;
    haze*=SolFall(103,137,max(abs(spot.x),abs(spot.z)))*SolFall(149,191,spot.y);
    float3 light=energy*(.000263*haze*_LiftWork.w*_LiftFx.y);
    float alpha=min(.016,.086*dot(light,float3(.264,.634,.102)));
    return BlendVapor(ray,float4(light,alpha),travel,true,0);
}

// The first few metres of deluge are much thinner than a volume step.
// Resolve closest approach to each ballistic trajectory. The tip,
// tangent, speed and reach come from the actual outlets under the table.
float4 LiftWaterJets(VaporRay ray,float time,float nearest,float3 lightDir,out float w)
{
    w=0;
    float4 value=0;
    float blast=saturate(_LiftFlowState.w);
    float pressure=smoothstep(-3.46,-3.05,time)*SolFall(2.24,5.28,time);
    pressure*=1-.843*saturate(_LiftFlowState.y);
    float3 halfDir=lightDir-ray.dir;
    halfDir*=rsqrt(max(.001,dot(halfDir,halfDir)));
    float3 key=LiftScatteredLight(ray.world*nearest);
    float3 incandescence=LiftTemperature()*(_LiftHeat.w*LiftPulse());
    [loop] for(int j=0;j<24;j++){
        float4 tip=_LiftWaterPorts[j],path=_LiftWaterPaths[j];
        float age=time+3.46-.153*frac(.581617*j);
        if(age<=0)continue;
        // The advancing gas turns drops down and away from the core.
        // Both attachment point and initial tangent stay fixed.
        float terminal=tip.w*(1-.296*blast);
        float reach=min(terminal,path.w*age);
        float3 bend=.02167*blast*tip.xyz;
        bend.y=-4.9033/(path.w*path.w)-.082*blast;
        float3 start=tip.xyz-ray.origin;
        float3 p=start-dot(start,ray.dir)*ray.dir;
        float3 v=path.xyz-dot(path.xyz,ray.dir)*ray.dir;
        float3 a=bend-dot(bend,ray.dir)*ray.dir;
        float u=clamp(-dot(p,v)/max(.001,dot(v,v)),0,reach);
        float3 tangent=v+2*u*a;
        float3 residual=p+u*(v+u*a);
        u=clamp(u-dot(tangent,residual)/max(.001,dot(tangent,tangent)),0,reach);
        float3 spot=start+u*(path.xyz+u*bend);
        float t=dot(spot,ray.dir);
        if(t<ray.lo || t>ray.hi)continue;
        float3 side=ray.dir*t-spot;
        float d=dot(side,side);
        float width=.087+u*(.027+.015*u+.052*blast);
        if(d>width*width*4.84)continue;
        // Use a frame carried by the jet. Sampling in world XY made the
        // jet acquire a regular train of dark bands even at its outlet.
        float3 across=cross(path.xyz+2*u*bend,ray.dir);
        across*=rsqrt(max(.00001,dot(across,across)));
        float radial=dot(side,across)/width;
        float radius=sqrt(d)/width;
        float flow=u-age*path.w;
        float3 q=float3(radial*1.391,1.173*j+.517,flow*.468);
        float ripple=LiftEddy(q);
        float drop=LiftEddy(q*float3(3.417,1.924,2.613)+.397*ripple);
        float breakup=smoothstep(.567,3.452,u);
        float waviness=(ripple-.5)*.584+(drop-.5)*.353;
        radial+=waviness*breakup;
        radius=abs(radius-.498*waviness*breakup);
        float fanMist=smoothstep(.327,.711,drop+.193*waviness);
        float body=SolFall(.614,.936+.194*ripple,radius);
        float fan=SolFall(.337,1.138+.659*ripple,radius);
        float fringe=SolFall(.66,2.19,radius)*smoothstep(.463,.863,drop);
        float fall=SolFall(.493,1.105,u/terminal);
        // A continuous specular line follows the coherent water core.
        // Atomised drops flare only near the ragged edges of the sheet.
        float lit=clamp(dot(across,halfDir),-.862,.862);
        float slope=radial-.643*lit+.103*(ripple-.5);
        float glint=exp2(-86*slope*slope);
        float fresnel=smoothstep(.38,.89,radius);
        float3 cold=float3(.697,.854,.973);
        float3 water=cold*(_LiftAmbient.rgb+key*(.317+.23*ripple+.274*fresnel));
        water+=key*glint*(1.67+.63*drop);
        // At the coherent lip use a small refracted sample of the opaque
        // scene. Never displace foreground trusses over the water.
        [branch] if(breakup<.94 && radius<.92 && t<71 && _LiftClock.z>1){
            float3 normal=mul(across,(float3x3)_LiftLocal);
            float2 axis=float2(dot(normal,SolR),-dot(normal,SolU));
            float2 refracted=ray.uv-SolJitterUv-.726*radial*width*axis/(SolLens()*max(.31,t));
            float sceneZ=_SolGroundDepth.SampleLevel(sol_point_clamp_sampler,refracted,0);
            float depth=SolNear*SolFar/(SolNear+sceneZ*(SolFar-SolNear));
            float valid=smoothstep(.08,.47,depth-t*dot(ray.world,SolF));
            float3 through=_SolScene.SampleLevel(sol_linear_clamp_sampler,refracted,0).rgb;
            water=lerp(water,cold*min(2,through),valid*.334*(1-.781*glint)*(1-fresnel));
        }
        float3 spray=cold*(1.42*_LiftAmbient.rgb+key*(.684+.483*drop+.796*fringe));
        water=lerp(water,spray,breakup);
        water+=incandescence*(.893+1.227*ripple+3.182*glint*(1-breakup));
        float alpha=lerp(body*(.734+.114*ripple),fan*(.19+.189*ripple+.217*fanMist)+.339*fringe,breakup);
        alpha*=(1-value.a)*pressure*fall*smoothstep(0,.093,age);
        value+=float4(water,1)*alpha;
        w+=alpha*t;
    }
    return value;
}


// Keep only the intervals containing water or a live part of the
// expanding cloud. Work from the entry into the coarse box, so a long
// telephoto view does not subtract two squared kilometre distances.
void LiftDelugeRange(inout VaporRay ray,float age,float sheet)
{
    float3 start=ray.origin+ray.lo*ray.dir;
    float reach=ray.hi-ray.lo;
    float entry=reach,exit=0;
    float3 inv=(2*step(0,ray.dir)-1)/max(.0000001,abs(ray.dir));
    if(_WaterArea.w>.5){
        float3 a=(float3(-_WaterArea.x,.048,-_WaterArea.z)-start)*inv;
        float3 b=(_WaterArea.xyz-start)*inv;
        float3 lower=min(a,b),upper=max(a,b);
        ray.hi=ray.lo+min(reach,min(upper.x,min(upper.y,upper.z)));
        ray.lo+=max(0,max(lower.x,max(lower.y,lower.z)));
        return;
    }
    float apron=sheet>0?1.32*_LiftFronts.z+6:0;
    float3 wind=_LiftDrift.xyz*float3(.43,0,.43);
    float3 width=float3(max(17.3,apron),max(15.9,14+.225*_LiftFronts.z),max(9.34,apron));
    float3 low=float3(-width.x,.048,-width.z)+min(0,wind);
    float3 high=width+max(0,wind);
    float3 a=(low-start)*inv,b=(high-start)*inv;
    float3 nearWall=min(a,b),farWall=max(a,b);
    if(_LiftClock.y<5.19 || sheet>.0001){
        float first=max(0,max(nearWall.x,max(nearWall.y,nearWall.z)));
        float last=min(reach,min(farWall.x,min(farWall.y,farWall.z)));
        if(last>first){entry=first;exit=last;}
    }
    [branch] if(age>.02){
        [loop] for(int j=0;j<10;j++){
            float4 center=_LiftBanks[2*j];
            float3 radii=_LiftBanks[2*j+1].xyz;
            float3 p=(start-_LiftDrift.xyz-center.xyz)*radii;
            float3 dir=ray.dir*radii;
            float reciprocal=rcp(dot(dir,dir));
            float mid=-dot(p,dir)*reciprocal;
            float3 approach=p+mid*dir;
            float span2=(center.w+.927-dot(approach,approach))*reciprocal;
            if(span2<=0)continue;
            float radius=sqrt(span2);
            float first=max(0,mid-radius),last=min(reach,mid+radius);
            if(last>first){entry=min(entry,first);exit=max(exit,last);}
        }
    }
    ray.hi=ray.lo+exit;
    ray.lo+=entry;
}

// For each outlet, keep the strongest of the advected lobes as well as
// the local gradient. The latter is used for light penetration in metres.
struct LiftBank
{
    float field;
    float3 slope;
    float radius;
};
LiftBank LiftBankAt(float3 p,float age)
{
    LiftBank m;
    m.field=-3;
    m.slope=0;
    m.radius=4;
    [branch] if(age>.02){
        int start=p.x>0?10:0;
        [unroll] for(int j=0;j<5;j++){
            float4 center=_LiftBanks[start+2*j];
            float4 radii=_LiftBanks[start+2*j+1];
            float3 q=(p-center.xyz)*radii.xyz;
            float shape=center.w-dot(q,q);
            // Smooth the joins where a new cap breaks through a shoulder.
            float w=saturate(.5+3.27*(shape-m.field));
            m.field=lerp(m.field,shape,w)+.153*w*(1-w);
            m.slope=lerp(m.slope,q*radii.xyz,w);
            m.radius=lerp(m.radius,radii.w,w);
        }
    }
    return m;
}

struct LiftSpray
{
    float water,deflected;
    float wall,dust;
};
LiftSpray LiftApronAt(float3 p,float time,float sheet,float reach,float deluge)
{
    LiftSpray s;
    s.water=0;s.deflected=0;
    s.wall=-3;s.dust=0;
    float h=p.y;
    float x=abs(p.x);
    // A continuous channel connects the ports under the mount, the
    // deflector and the first rolling cells just outside the curb.
    [branch] if(deluge>.0001 && x<17.3 && h<15.9 && abs(p.z)<9.34){
        float r=length(p.xz);
        float blast=saturate(_LiftFlowState.w);
        float2 gap=float2((r-1.79-2.94*blast)*.892,h-8.749+.227*x);
        float splash=SolFall(.17,3.638,length(gap))*smoothstep(-3.28,-2.716,time)*
            SolFall(-.948,.654,time);
        float curtain=SolFall(.167,1.625,abs(abs(p.z)-3.858))*
            smoothstep(.627,2.327,h)*SolFall(4.266,6.63,h)*SolFall(12.731,15.882,x);
        float2 yz=float2(.798*p.z,h-max(3.174,6.941-.274*x));
        float channel=SolFall(.611,3.65+.052*x,length(yz))*
            SolFall(13.11,17.28,x)*smoothstep(0,2.836,reach-1.71*x);
        s.deflected=channel*blast*SolFall(1.02,4.46,time);
        s.water=deluge*(.167*curtain+.126*splash+.138*channel*blast);
    }
    // Spill lags both trench outlets. A dense rolling wall overtakes the
    // apron while a much thinner, faster ochre layer hugs the concrete.
    float radius=_LiftFronts.z;
    [branch] if(sheet>.0001 && h<14+.225*radius){
        float2 pointXZ=p.xz-.43*_LiftDrift.xz;
        float r=length(pointXZ);
        float2 az=pointXZ/max(.7,r);
        float bend=.084*az.x-.043*az.y+.162*az.x*az.y;
        float edge=(.879+bend)*radius;
        float width=3.716+.193*radius;
        float crown=1.671+min(11.6,radius*.134)*(.634+.489*abs(az.x));
        float2 outer=float2((r-edge)/width,(h-crown)/(1.72+.914*crown));
        float2 inner=float2((r-(.416-.357*bend)*radius)/(4.22+.221*radius),
            (h-3.037-.078*radius)/(3.214+.109*radius));
        s.wall=1-min(dot(outer,outer),dot(inner,inner));
        s.wall-=1.9*smoothstep(9+.187*radius,14+.224*radius,h);
        float tail=abs(r-edge-.142*radius);
        s.dust=SolFall(.976,4.716,h)*SolFall(.724,2.891+.091*radius,tail);
    }
    return s;
}

float LiftLumps(float4 cells)
{
    return dot(cells.rgb-float3(.481,.479,.504),float3(.982,.324,.684));
}


// Nested estimates of optical depth toward the moving fire. The close
// probe resolves the bright rim of a curl. A longer path through the
// lobe removes hot light from the unlit faces. The soft indirect term
// stands in for repeated scattering in the suspended water.
float3 LiftIncandescence(float3 p,float3 rayDir,float3 fire,float3 power,
    LiftBank bank,float3 q,float3 frequency,float extinction,float mass,float roughness)
{
    float3 toLamp=fire-p;
    float d2=max(.1,dot(toLamp,toLamp));
    float inv=rsqrt(d2);
    float3 dir=toLamp*inv;
    float stepLength=min(.242*d2*inv,clamp(.181*bank.radius,1.14,6.17));
    float3 stepUV=dir*frequency*stepLength;
    float nearWave=LiftLumps(LiftFold(q+stepUV,0));
    float fall=dot(bank.slope,dir)*stepLength;
    float f=stepLength/max(1.8,bank.radius);
    float closeField=bank.field-2*fall-f*f;
    float farField=bank.field-6.1*fall-9.3025*f*f;
    float farWave=nearWave;
    [branch] if(_LiftClock.z>1)
        farWave=LiftLumps(LiftFold(q+3.05*stepUV,1));
    float nearOcc=smoothstep(-.121,.487,closeField+nearWave);
    float farOcc=smoothstep(-.174,.617,farField+farWave);
    float scatter=stepLength*(.533*extinction+.187*nearOcc+.386*farOcc);
    // The pressure wave and spray below the deflector have a much
    // shorter optical path than the buoyant cloud.
    float low=extinction*min(8.1,.378*d2*inv)*clamp(1.15+1.97*(nearWave-roughness),.28,2.1);
    float depth=lerp(low,scatter,mass);
    float3 transmission=exp2(-depth*float3(1.287,1.478,1.814));
    float soften=.192/(1+.734*depth);
    float cosine=saturate(dot(rayDir,dir));
    float phase=.304+.397*cosine*cosine+.862*pow(cosine,10);
    float attenuation=5250/(1696+d2);
    // The source covers a large solid angle near the table. A point
    // phase function there overestimates the forward-scattering peak.
    phase*=lerp(.756,1.18,smoothstep(135,1350,d2));
    return power*attenuation*(phase*transmission+soften*float3(1,.798,.572));
}


// The optical pass is drawn after combustion. Integrating both the near
// and far walls of the cloud in front of a white-hot core would hide the
// bell exits for several seconds. Approximate the intervening jet's
// opacity at closest approach, and admit only transmitted *rear* fog.
float2 LiftInterposedJet(VaporRay ray,float3 lamp)
{
    float2 result=0;
    [branch] if(_LiftHeat.w>=.038 && _LiftClock.y<=12.5){
        float3 down=mul((float3x3)_LiftLocal,_LiftDrive.xyz);
        float3 q=ray.origin-lamp;
        float3 perp=q-dot(q,down)*down;
        float3 dir=ray.dir-dot(ray.dir,down)*down;
        float t=clamp(-dot(perp,dir)/max(.00001,dot(dir,dir)),ray.lo,ray.hi);
        float3 p=q+t*ray.dir;
        float h=3+dot(p,down);
        float inside=smoothstep(.19,3.28,h)*SolFall(58.1,109.8,h);
        inside*=smoothstep(6.51,7.67,p.y+lamp.y)*smoothstep(.109,.712,_LiftHeat.w);
        float width=4.01+.079*max(0,h);
        float optical=SolFall(.287,.937,length(perp+t*dir)/width)*inside;
        result=float2(t,optical);
    }
    return result;
}

Radiance Steam(SolVary i)
{
    VaporRay ray=MediumRay(i);
    clip(ray.hi-ray.lo-.001);
    float time=_LiftClock.y;
    float head=_LiftFronts.x,rise=_LiftFronts.y,age=_LiftFronts.w;
    float sheet=smoothstep(-.129,1.314,time)*_LiftDrift.w;
    LiftDelugeRange(ray,age,sheet);
    clip(ray.hi-ray.lo-.001);
    float3 workDir=LiftFogKey();
    float3 lamp=mul(_LiftLocal,float4(_LiftHeat.xyz,1)).xyz;
    float2 column=LiftInterposedJet(ray,lamp);
    float exposed=smoothstep(0,24,lamp.y-12.1);
    // The hot column is an extended emitter. Its optical centre descends
    // below the engine bells until the full core has cleared the table.
    lamp.y-=min(54,.53*max(0,lamp.y-12.08));
    float3 power=LiftTemperature()*(_LiftHeat.w*LiftPulse());
    float3 radiance=power*float3(1,.847,.589)*(1+1.41*exposed);
    float confined=SolFall(.42,2.71,time);
    // Dense atomised water persists briefly after the initial front.
    // It gives way to the expanding, cooling condensate downstream.
    float flash=saturate(_LiftFlowState.y);
    float mist=saturate(_LiftFlowState.z);
    float life=smoothstep(.027,.581,age)*(.252+.597*sqrt(flash)+.787*sqrt(mist));
    life/=1+.069*max(0,time-6.5);
    float deluge=saturate(_LiftFlowState.x);
    float3 freq=rcp(float3(.756*head,.824*rise,.717*head)+float3(9.31,10.84,8.61));
    float phase=age/(1+.061*age);
    float3 advection=float3(-.0173*phase,-.0417*phase+.213*min(0,time+1.408),.0139*phase);
    float range=ray.hi-ray.lo;
    int limit=_LiftClock.z>1?(SolSize.y>1380?72:52):_LiftClock.z>.5?37:28;
    int count=(int)clamp(ceil(range/(.215+.0074*head)),min(19,limit),limit);
    if(_WaterArea.w>.5)count=(int)clamp(ceil(range/(.285+.0072*head)),28,SolSize.y>1380?149:92);
    float ds=range/count;
    float4 output=0;
    float weightedDistance=0;
    float3 fill=0;
    float remaining=1;
    float2 transport=0;
    [loop] for(int k=0;k<count;k++){
        float t=ray.lo+(k+ray.jitter)*ds;
        float3 p=ray.origin+t*ray.dir;
        float3 local=p-_LiftDrift.xyz;
        [branch] if(_WaterArea.w>.5){
            // The finite-volume mixture carries the moving water mass and
            // its light paths. Below one voxel, a pair of correlated scales
            // follows outlet advection, rising and rolling over at the lip.
            float4 waterField=LiftMixture(p);
            bool atPad=abs(p.x)<17.3 && p.y<15.9 && abs(p.z)<9.34 && deluge>.0001;
            if(!atPad && waterField.x<.000033)continue;
            LiftSpray spray=LiftApronAt(p,time,0,head,deluge);
            float3 plume=p-time*float3(2.73,0,-1.81);
            float height=smoothstep(1.82,8.6,p.y);
            float runout=SolFall(6.52,13.4,age);
            float displaced=(1.-exp2(-.48*age))*27.21+min(19.,2.361*age);
            plume.x-=sign(p.x)*displaced*smoothstep(1.,10.,abs(p.x));
            plume.y-=min(age*2.496,34);
            float4 stir=LiftFold(.01521*plume+float3(.13,.297,.483),0);
            float3 smallScale=LiftTurn(plume)*.0516+stir.zxy*.122;
            float4 foam=LiftFold(smallScale,0);
            float large=LiftLumps(stir),small=LiftLumps(foam);
            float salt=LiftEddy(1.41*plume+stir.zyx)-.5;
            float detail=clamp(1.+1.233*large+.832*small+.41*salt,.093,2.46);
            [branch] if(waterField.x>.00016 && waterField.x<.49 && height>.01){
                float3 offset=(stir.gba-.5)*1.04+(foam.brg-.5)*.463;
                float4 edge=LiftMixture(p+offset*height*_WaterRange.w);
                waterField=lerp(waterField,edge,.617);
            }
            float suspension=waterField.x*detail;
            float liquid=spray.water*(.78+foam.z*.58);
            float density=(suspension+liquid)*smoothstep(.04,.431,p.y)*_LiftFx.y;
            if(density<.000047)continue;
            // Fine extinction on the incoming path, in addition to the
            // pre-integrated five sky directions and three jet directions.
            float occlusion=rsqrt(.453+.547*detail);
            float diffuse=saturate(waterField.g*occlusion*(.93+.32*small)+.066*stir.z);
            float heat=saturate(waterField.b*occlusion*(.939+.21*large+.28*small));
            float rim=smoothstep(.07,1.02,diffuse);
            float dusty=SolFall(1.57,8.,p.y)*smoothstep(30.,89.,length(p.xz))*(1.-.83*deluge);
            float3 tint=lerp(float3(.951,.977,1),float3(.701,.501,.309),dusty);
            float3 lit=_LiftAmbient.rgb*(.261+1.49*rim)*(1.-.29*SolFall(.23,7.1,p.y));
            float3 toJet=lamp-p;
            float d2=max(.1,dot(toJet,toJet));
            float mu=dot(ray.dir,toJet)*rsqrt(d2);
            float phaseMie=.21+.102*(1+mu*mu)+.094/pow(max(.086,1.4624-1.36*mu),1.5);
            float reach=5900/(1784+d2);
            float3 incoming=heat*float3(1.,.86+.14*heat,.64+.36*heat);
            float wrapped=.034+.129*sqrt(max(0.,heat))+.089*diffuse*runout;
            lit+=radiance*(phaseMie*incoming+wrapped*float3(1,.724,.41))*reach;
            lit+=power*spray.deflected*float3(10.51,6.7,3.27)*smoothstep(.17,.84,foam.a+.113*detail);
            lit+=power*waterField.a*float3(.378,.146,.043)*heat;
            float a=remaining*(1-exp2(-1.442695*density*ds));
            remaining-=a;
            a*=1-column.y*smoothstep(-.74,1.92,t-column.x);
            output+=float4(tint*lit,1)*a;
            weightedDistance+=a*t;
            fill+=a*tint*(.192+.88*rim);
            float fraction=suspension/max(.00001,suspension+liquid);
            transport+=a*float2(fraction,1-fraction);
            if(remaining<.0038)break;
            continue;
        }
        LiftBank bank=LiftBankAt(local,age);
        LiftSpray apron=LiftApronAt(p,time,sheet,head,deluge);
        if(max(bank.field,apron.wall)<-.834 && apron.water+apron.dust<.0001)continue;
        // Large convection cells travel with the accelerating front.
        // Curl the finer field around those cells, avoiding a moving
        // stack of unrelated noise layers at their silhouettes.
        float3 uv=local*freq+float3(.617,.276,.421)+advection*
            float3(clamp(.198*local.x,-1,1),1,1);
        float4 large=LiftFold(uv,0);
        float3 turn=uv+.091*(large.gbr-large.brg);
        float3 flow=LiftTurn(turn)*2.751+float3(.018,-.041,.027)*phase;
        float4 small=LiftFold(flow,0);
        float rough=LiftLumps(large);
        float folds=dot(small-.491,float4(.442,.219,.146,.184));
        [branch] if(_LiftClock.z>1)
            folds+=.231*(LiftEddy(29.34*flow+large.a)-.5);
        float c=clamp(rough+folds,-.721,.694);
        float front=bank.field+c;
        float onset=smoothstep(1.76,10.36,abs(local.x));
        // The walls direct water and steam along the trench before
        // they can spill sideways. Keep the sheltered pockets of air
        // between the legs, away from the two open outlets.
        float shield=confined*smoothstep(5.27,12.41,abs(p.z))*
            SolFall(377,1624,dot(p.xz,p.xz))*SolFall(8.7,25.24,p.y);
        float steam=.176*life*onset*smoothstep(-.121,.524,front)*(1-.581*shield);
        float edge=apron.wall+clamp(1.483*c+.617*folds,-.896,.694);
        float wall=.061*sheet*smoothstep(-.121,.661,edge)*(1-.621*shield)*(.67+.52*sqrt(mist));
        float sand=apron.dust*sheet*(.041+.054*small.a)*(1-.382*shield)*(1-.41*deluge);
        float water=apron.water*(.641+.625*small.r+.587*folds);
        float density=steam+wall+sand+water;
        if(density<.00019)continue;
        float inv=rcp(density);
        float suspended=steam*inv;
        float disturbed=(wall+sand)*inv;
        float nearGround=SolFall(.886,6.15,p.y);
        float dust=saturate(sand*inv+.291*nearGround+.073*disturbed);
        float3 tint=lerp(float3(.939,.966,1),float3(.614,.407,.227),dust);
        float spread=lerp(1.23,clamp(.142*bank.radius,.61,5.3),suspended);
        float3 key=lerp(float3(0,1,0),workDir,.673);
        float shelter=LiftLumps(LiftFold(uv+freq*key*spread,0));
        float tilt=dot(bank.slope,key)*bank.radius*suspended;
        float dip=spread/max(2,bank.radius);
        float cover=smoothstep(-.13,.504,bank.field-2*tilt*dip-dip*dip+shelter);
        float rim=saturate(.527+.386*tilt+2.18*(rough-shelter)+.996*folds-.213*cover);
        float ambient=(.215+1.141*rim)*(1-.389*nearGround);
        float3 sky=lerp(_LiftAmbient.rgb,dot(_LiftAmbient.rgb,float3(.222,.707,.071)),.212);
        float3 light=sky*ambient;
        [branch] if(_LiftHeat.w>.001){
            light+=(1-.567*shield)*LiftIncandescence(p,ray.dir,lamp,radiance,bank,uv,freq,density,suspended,rough);
            // Short flashes mark the hot gas changing direction under
            // the platform. They remain inside the deflector channel.
            light+=power*apron.deflected*float3(9.72,6.04,3.13)*
                smoothstep(.092,.811,small.a+.381*c);
        }
        density*=_LiftFx.y*smoothstep(.048,.352,p.y)*max(.33,1+.752*folds+.196*c);
        float a=remaining*(1-exp2(-1.4427*density*ds));
        remaining-=a;
        a*=1-column.y*smoothstep(-.74,1.92,t-column.x);
        output+=float4(tint*light,1)*a;
        weightedDistance+=a*t;
        fill+=a*tint*(.126+.969*rim)*(1-.482*shield);
        transport+=a*float2(suspended,disturbed);
        if(remaining<.005)break;
    }

    float mean=weightedDistance/max(.00001,output.a);
    [branch] if(output.a>.0001){
        float3 lamps=LiftScatteredLight(ray.world*mean);
        // The work lights are well inside the rising cloud after lift.
        // Extinction on the incoming path softens their bright cone tips.
        float embedded=smoothstep(.34,3.18,time)*output.a;
        float intensity=dot(lamps,float3(.223,.707,.07));
        output.rgb+=fill*lamps/(1+(.413+2.21*embedded)*intensity);
    }
    float3 origin=ray.origin-float3(0,10.73,0);
    float nearest=clamp(-dot(origin,ray.dir),ray.lo,ray.hi);
    float3 delta=origin+nearest*ray.dir;
    [branch] if(time<5.28 && nearest<374 && dot(delta,delta)<54){
        float waterWeight;
        float4 water=LiftWaterJets(ray,time,nearest,workDir,waterWeight);
        if(waterWeight<mean*water.a){
            weightedDistance=waterWeight+(1-water.a)*weightedDistance;
            transport*=1-water.a;
            output=water+(1-water.a)*output;
        }else{
            weightedDistance+=waterWeight*(1-output.a);
            output+=water*(1-output.a);
        }
    }
    clip(output.a-.00003);
    float invOpacity=rcp(max(.00001,output.a));
    transport*=invOpacity;
    float3 spot=ray.origin+ray.dir*mean;
    float3 cloud=spot-_LiftDrift.xyz;
    cloud.y-=2.643;
    float3 wind=float3(.684,0,-.935)+step(4.812,time)*float3(1.761,1.783,-.811);
    float3 shift=cloud*_LiftFlow.yzy+wind*_LiftFlow.x;
    float3 apronShift=float3(spot.x,max(0,spot.y-1.71),spot.z)*_LiftFlow.w;
    shift=transport.x*shift+transport.y*apronShift;
    return BlendVapor(ray,output,weightedDistance*invOpacity,true,shift);
}


// The narrow feed vent sits in the corner of a much larger wind box.
// Cut empty space before sampling it, especially when a camera looks
// past a pipe along the vehicle skin.
void TrimVent(inout VaporRay ray)
{
    float3 inv=(2*step(0,ray.dir)-1)/max(.0000001,abs(ray.dir));
    float3 a=(float3(-.89,-17.01,-8.16)-ray.origin)*inv;
    float3 b=(float3(15.91,2.41,8.16)-ray.origin)*inv;
    float3 nearWall=min(a,b),farWall=max(a,b);
    ray.lo=max(ray.lo,max(nearWall.x,max(nearWall.y,nearWall.z)));
    ray.hi=min(ray.hi,min(farWall.x,min(farWall.y,farWall.z)));
}

Radiance Condensate(SolVary i)
{
    VaporRay ray=MediumRay(i);
    bool trapped=_LiftFx.x>5.5;
    bool thruster=_LiftFx.x>7.5;
    if(!trapped)TrimVent(ray);
    clip(ray.hi-ray.lo-.0003);
    float phase=_LiftClock.x;
    float seed=_LiftFx.z;
    int count=_LiftClock.z>1?31:19;
    if(!trapped)count=(int)clamp(ceil((ray.hi-ray.lo)/.119),13,_LiftClock.z>1?43:26);
    float ds=(ray.hi-ray.lo)/count;
    float4 output=0;
    float weightedDistance=0;
    float3 sunDir=LiftFogKey();
    float sonic=saturate(1-abs(seed-1.017)*3.17);
    float slip=smoothstep(.89,1.368,seed);
    float3 eddyDrift=float3(.326,6.22,-.182)*phase;
    float ahead=saturate(dot(ray.dir,sunDir));
    float forward=ahead*ahead*ahead;
    float transmission=0;
    float pulse=1+.186*sin(4.13*phase+65.47*seed)+.067*sin(10.72*phase+24.43*seed);
    [loop] for(int k=0;k<count;k++){
        float t=ray.lo+(k+ray.jitter)*ds;
        float3 p=ray.origin+t*ray.dir;
        float field;
        float3 q;
        float light=1;
        float skirt=0;
        float4 frost=0;
        if(thruster){
            float axial=max(0,-p.y);
            float size=.168+.341*axial;
            field=exp2(-2.61*dot(p.xz,p.xz)/(size*size))*
                (.38+.62*exp2(-1.391*axial))*SolFall(.28,6.21,axial);
            q=float3(p.x*3.696,p.y*1.231+phase*5.66,p.z*3.497);
        }
        else if(trapped){
            float radial=length(p.xz);
            // A steep pressure sheet opens into a turbulent wake. The
            // shorter sheet follows the shoulder of the fairing.
            float trail=max(0,22.17+5.92*sonic-11.07*slip-p.y);
            float width=4.44+(.362+.127*sonic-.128*slip)*trail;
            float offset=radial-width;
            float shell=SolFall(.079,1.363,abs(offset)/(.478+.143*trail));
            shell*=smoothstep(0,4.76,trail)*SolFall(12.327,30.927,trail);
            float seat=length(float2(radial-6.237,(p.y+6.73+1.856*slip)*.619));
            float shoulder=length(float2(radial-6.83,(p.y-39.319+3.424*slip)*.847));
            float shoulderSheet=SolFall(.187,3.411,shoulder)*sonic;
            float film=SolFall(.623,2.847,abs(radial-5.941))*
                smoothstep(-36.77,-17.191,p.y)*SolFall(-9.59,-3.682,p.y);
            field=.617*shell+.587*SolFall(.238,4.348,seat)+.156*film+.284*shoulderSheet;
            q=p*float3(.513,.254,.498)+eddyDrift;
            light=.837+.293*dot(p.xz,sunDir.xz)/max(1,radial);
            light+=.188*shell*saturate(.68+offset)+.319*forward;
            skirt=_LiftHeat.w*exp2(-.052*(p.y+40));
        }else{
            // Cold vapour drops in two streams. A thin layer slides down
            // the frosted shell while the main jet rolls into the wind.
            float x=max(0,p.x);
            float run=log2(1+.217*x)*4.558;
            float wake=smoothstep(.064,3.461,x);
            float curl=.779*run-1.318*phase+13.91*seed;
            float y=-.211*x-.046*x*x+.376*wake*sin(curl);
            float z=(.717-seed)*x*.19+.586*wake*sin(.774*curl+.139*x);
            float spread=.178+.247*x;
            float2 crossSection=float2((p.y-y)*.788,p.z-z);
            float radial=length(crossSection)/spread;
            float stream=SolFall(.057,1.427,radial)*smoothstep(-.578,.06,p.x)*
                SolFall(1.731,15.58,x)*pulse;
            float drop=max(0,-p.y);
            float2 rime=float2(p.x-.213-.073*drop,p.z+.116*drop);
            float sheath=SolFall(.137,1.25,length(rime*float2(1.318,.846))/(.371+.118*drop));
            sheath*=smoothstep(-.272,.65,drop)*SolFall(2.45,12.281,drop);
            sheath*=smoothstep(-.88,-.46,p.x);
            field=stream+.328*sheath;
            field*=smoothstep(_LiftBounds.y+.086,_LiftBounds.y+3.41,p.y);
            if(field<.0015)continue;
            float3 mainQ=float3(run-2.718*phase,crossSection/(.369+.101*x));
            float3 driftQ=float3(2.47*rime.x,p.y+1.533*phase,2.04*rime.y);
            // Blend the two *densities* below. Interpolating coordinates
            // with different accumulated times stretches the texture into
            // increasingly fine stripes at the interface.
            q=mainQ+13.1*seed;
            frost=float4(driftQ+13.1*seed,saturate(.328*sheath/field));
            light=.687+.329*forward+.209*saturate(radial-.373);
            light+=.237*saturate(dot(sunDir.yz,crossSection)/max(.13,spread));
        }
        if(field<.0015)continue;
        float n;
        if(thruster)n=LiftBillow(q);
        else{
            float4 cell=LiftFold(q*.138,0);
            float fine=LiftEddy(3.17*LiftTurn(q)+cell.gbr);
            [branch] if(frost.w>.012){
                float4 filmCell=LiftFold(frost.xyz*.138,0);
                cell=lerp(cell,filmCell,frost.w);
                fine=lerp(fine,filmCell.a,frost.w);
            }
            n=.497+.687*LiftLumps(cell)+.318*(fine-.5)+.161*(cell.a-.5);
            light*=max(.414,1+.573*(cell.r-cell.g)+.367*(fine-.5));
        }
        float density=_LiftFx.y*field*smoothstep(.159,.721,n)*(trapped?.358:1.792);
        if(thruster)density*=2.74;
        float a=(1-output.a)*(1-exp2(-1.4427*density*ds));
        float3 scattered=_LiftAmbient.xyz*(trapped?1.16:1.31);
        if(trapped)scattered+=_LiftKey.xyz*.219;
        if(thruster)scattered+=float3(.046,.084,.139);
        scattered+=float3(.121,.049,.018)*skirt;
        float amount=a*light*max(.31,.653+.696*n);
        output.rgb+=amount*scattered;
        transmission+=amount;
        output.a+=a;
        weightedDistance+=t*a;
        if(output.a>.994)break;
    }
    clip(output.a-.00003);
    float travel=weightedDistance/max(.00001,output.a);
    float3 velocity=float3(0,thruster?-4.61:-15.1,0);
    [branch] if(!trapped){
        float3 location=ray.origin+ray.dir*travel;
        float x=max(0,location.x);
        float3 direct=LiftScatteredLight(ray.world*travel);
        output.rgb+=float3(.824,.951,1.097)*direct*transmission;
        float speed=1.91*(1+.171*x);
        velocity=float3(speed,-(.211+.092*x)*speed,.073);
    }
    return BlendVapor(ray,output,travel,!trapped,LiftDelta()*velocity);
}

// Water slugs are advected phase samples of a steady stream. Compute
// position in metres in the same trench frame as the nozzles, including
// rebound from the actual sloping faces of the deflector. Shadowed spindrift
// stays below the exposure of the jets. No rising "spark" particles.
struct LiftDrop
{
    float4 pos:SV_POSITION;
    float2 uv:TEXCOORD0;
    float2 kernel:TEXCOORD1;
    nointerpolation float4 radiance:TEXCOORD2;
    nointerpolation float3 previous:TEXCOORD3;
    nointerpolation float3 info:TEXCOORD4;
};
float2 LiftApex(float x)
{
    float a=abs(x);
    float slope=a<2.14?.84112:a<5.75?.76454:a<8.711?.45255:.08287;
    float rise=a<2.14?7.04:a<5.75?5.24:a<8.711?2.48:1.14;
    float dx=a<2.14?a:a<5.75?a-2.14:a<8.711?a-5.75:a-8.711;
    return float2(max(.74,rise+.17-dx*slope),sign(x)*slope);
}
LiftDrop LiftDropVertex(uint vertex:SV_VertexID,uint id:SV_InstanceID)
{
    LiftDrop o=(LiftDrop)0;
    uint port=id%24;
    float4 nozzle=_LiftWaterPorts[port];
    float4 arm=_LiftWaterPaths[port];
    float cycle=1.419;
    float clock=(_LiftClock.y+3.46-.153*frac(.581617*port))/cycle;
    float epoch=clock+SolRandom(id*13+421);
    float age=cycle*frac(epoch);
    uint h=id+asuint((int)floor(epoch))*977;
    float u=SolRandom(h*143+443),v=SolRandom(h*907+37),w=SolRandom(h+10987);
    float start=_LiftClock.y-age;
    float visible=smoothstep(-3.46,-3.07,start)*(1-smoothstep(2.24,5.28,start));
    float beta=SolRandom(h*71+93)*SolTau;
    float ss,cc;sincos(beta,ss,cc);
    float3 axis=normalize(arm.xyz);
    float3 right=normalize(cross(axis,float3(0,1,0)));
    float3 inside=ss*right+cc*cross(axis,right);
    float3 p=nozzle.xyz+.064*inside;
    float3 vel=arm.xyz*arm.w*(.683+.382*v)+inside*(.35+1.576*u*u);
    float blast=smoothstep(-1.55,-.07,start);
    float3 r=normalize(nozzle.xyz*float3(1,0,1));
    float3 gravity=float3(0,-4.9033,0);
    float3 accel=gravity+blast*(r*10.4-float3(0,7.83,0));
    float3 at=p+(vel+accel*age)*age;
    float3 speed=vel+2*accel*age;
    float2 d=LiftApex(at.x);
    float contrast=1;
    if(at.y<d.x){
        // Find first contact in the flight interval. The normal changes
        // across four faces. Bracket it before solving the tangent plane.
        float lo=0,hi=age;
        [unroll] for(int k=0;k<7;k++){
            float t=.5*(lo+hi);
            float3 q=p+(vel+accel*t)*t;
            if(q.y<=LiftApex(q.x).x)hi=t;else lo=t;
        }
        float3 hit=p+(vel+accel*hi)*hi;
        d=LiftApex(hit.x);
        float3 n=normalize(float3(d.y,1,0));
        float3 impact=vel+2*accel*hi;
        float den=min(-.224,dot(impact,n));
        hi=clamp(hi+(d.x-hit.y)*n.y/den,lo,hi);
        hit=p+(vel+accel*hi)*hi;
        float after=age-hi;
        float3 back=(.405+.193*u)*(impact-den*n)-(.24+.19*w)*den*n+
            inside*(.86+u*2.27);
        back.x+=(2.3+9.7*blast)*sign(hit.x);
        float3 a=gravity+float3(3.2*blast*sign(hit.x),0,0);
        at=hit+after*(back+a*after);
        speed=back+2*after*a;
        visible*=SolFall(3.79,4.29,abs(hit.z))*smoothstep(-.018,.018,at.y-LiftApex(at.x).x);
        contrast=.71;
    }
    visible*=smoothstep(.02,.126,age)*SolFall(.81,1.4,age)*SolFall(3.9,4.33,abs(at.z));
    visible*=1-.951*saturate(_LiftFlowState.y)*smoothstep(.11,.53,age);
    visible*=SolFall(.29,1.67,_LiftClock.y);
    if(visible<.003){o.pos=float4(-3,-3,0,1);return o;}
    float3 eye=mul(_LiftLocal,float4(0,0,0,1)).xyz;
    float3 rel=mul(at-eye,(float3x3)_LiftLocal);
    float3 motion=mul(speed,(float3x3)_LiftLocal);
    float3 camera=SolCamera(rel);
    float3 rate=SolCamera(motion);
    float depth=max(.1,camera.z);
    float2 centre=camera.xy/depth;
    float2 vel2=(rate.xy-centre*rate.z)/depth;
    float2 direction=normalize(vel2+1.e-8);
    float2 side=float2(direction.y,-direction.x);
    float2 uv=float2(vertex==1 || vertex==2 || vertex==4,vertex==2 || vertex>=4)*2-1;
    float pixel=2*SolLens().y*SolInv.y;
    float radius=(.003+.0081*w*w)/depth;
    float width=max(1.03*pixel,radius);
    float sweep=min(.0032,.0021*length(vel2));
    float amount=saturate(radius/width)*saturate(2.6*radius/(sweep+width));
    float2 angular=centre+side*uv.x*width+direction*uv.y*(width+sweep);
    o.uv=.5+angular*float2(.5,-.5)/SolLens()-SolJitterUv;
    o.pos=float4((o.uv*2-1)*depth,.51*depth,depth);
    o.previous=rel-motion*LiftDelta();
    o.kernel=uv;
    float glint=SolRandom(h*17+437u);
    float3 white=float3(.704,.865,.953)*(.317+.45*w+3.049*pow(glint,13));
    float3 fire=LiftTemperature()*_LiftHeat.w*(1.497+2.139*v);
    float opacity=amount*visible*contrast;
    o.radiance=float4((white+fire)*opacity,opacity);
    o.info=float3(depth,sweep/width,camera.z);
    return o;
}
Radiance LiftDropFrag(LiftDrop i)
{
    clip(i.info.z-.4);
    float2 k=i.kernel;
    k.y=max(0,abs(k.y)*(1+i.info.y)-i.info.y);
    float coverage=saturate(1-dot(k,k));
    clip(coverage-.003);
    float z=_SolGroundDepth.SampleLevel(sol_point_clamp_sampler,i.uv,0);
    float limit=SolNear*SolFar/(SolNear+z*(SolFar-SolNear));
    clip(limit-i.info.x);
    float exposure=_ExposureTexture.Load(int3(0,0,0)).x;
    float2 mv=SolMotionAt(i.uv+SolJitterUv,i.previous,1);
    Radiance o;
    o.color=i.radiance*coverage;
    o.color.rgb*=exposure>0?exposure:1;
    o.motion=float4(mv*float2(1,-1)*o.color.a,0,o.color.a);
    return o;
}
#endif
