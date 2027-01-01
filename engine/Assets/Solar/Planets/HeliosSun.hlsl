#ifndef SOL_HELIOS_SUN
#define SOL_HELIOS_SUN
// Continuum and magnetic views of an unresolved photosphere. The region
// weights in R, unsigned field in G, diffuse activity in B and signed
// asinh-compressed field in A all use the same synoptic longitude.
Texture3D<float4> _SolCells;
float4 _SolFluxPoles[48];

float4 HsGranules(float3 d,float km,float sampleKm) {
    float3 p=d*(695700./(km*7));
    float lod=clamp(log2(max(.71,sampleKm*96./(7*km))),0,6);
    float4 eddy=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,p*2.32,lod+.81);
    p+=.059*(eddy.zwx-.48);
    p+=float3(.00042,-.00011,.00033)*SolTime;
    return _SolCells.SampleLevel(sol_trilinear_repeat_sampler,p,lod);
}

// Recover a tangent to the fitted spot profile from angular taps, then
// integrate a short line through the same material volume on both sides.
// The direction follows the region instead of the camera. These fine
// penumbral filaments lie far below the resolution of the magnetogram.
float HsFibrils(float3 d,float km,float mip,float spot,float penumbra,float umbra) {
    float weight=penumbra*(1-umbra)*SolFall(117,661,km);
    if(weight<.003 || SolTier<1)return 0;
    float3 east=float3(-d.z,0,d.x);
    east*=rsqrt(max(1e-6,dot(east,east)));
    float3 north=cross(d,east);
    float x=HlTracer(normalize(d+.004*east),mip).r-spot;
    float y=HlTracer(normalize(d+.004*north),mip).r-spot;
    float3 axis=east*x+north*y;
    axis*=rsqrt(.000022+dot(axis,axis));
    // The granules are replaced by longer, fine structures entering the
    // umbra. Integrate red and green cellular fields over ~2,000 km along
    // the measured gradient. Taps overlap rather than duplicating flecks.
    float3 p=d*142.7+SolTime*float3(.000086,.000094,.000137);
    float lod=clamp(log2(max(1,km*(142.7*96/695700.))),0,5);
    float3 delta=.066*axis;
    float4 f=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,p,lod);
    float4 fibres=f;
    fibres+=.86*_SolMist.SampleLevel(sol_trilinear_repeat_sampler,p+delta,lod);
    fibres+=.86*_SolMist.SampleLevel(sol_trilinear_repeat_sampler,p-delta,lod);
    float energy=2.72;
    [branch] if(SolTier>1) {
        fibres+=.68*_SolMist.SampleLevel(sol_trilinear_repeat_sampler,p+2*delta,lod);
        fibres+=.68*_SolMist.SampleLevel(sol_trilinear_repeat_sampler,p-2*delta,lod);
        fibres+=.49*_SolMist.SampleLevel(sol_trilinear_repeat_sampler,p+3*delta,lod);
        fibres+=.49*_SolMist.SampleLevel(sol_trilinear_repeat_sampler,p-3*delta,lod);
        energy+=2.34;
    }
    float contrast=dot(fibres,float4(.31,.59,0,.10))/energy-.49;
    float head=smoothstep(.59,.91,f.g)*smoothstep(.26,.63,spot);
    return weight*clamp(contrast*5.8+.34*head,-.74,.89);
}

float3 HsSurface(float3 d,float mu,float t){
    float sampleKm=max(.16,.002*t*SolLens().y*SolInv.y)*rsqrt(max(.076,mu));
    float mip=clamp(log2(max(1,sampleKm*.000328)),0,5);
    float4 field=HlTracer(d,mip);
    float4 superCell=HsGranules(d,34810,sampleKm);
    float4 cell=HsGranules(d,1320,sampleKm);
    float4 knots=HsGranules(d.yzx,471,sampleKm);
    float textureGain=SolFall(25,196,sampleKm);
    float4 vents=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
        d.zxy*484.6+knots.zyw*.093-SolTime*float3(.003,.002,-.0007),
        clamp(log2(max(1,sampleKm*.058)),0,4));
    float4 fines=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
        d*1861.7+vents.brg*.12+SolTime*float3(-.002,.004,.0005),
        clamp(log2(max(1,sampleKm*.234)),0,5));
    float grain=(.38*vents.b+.242*vents.a+.25*fines.b+.128*fines.r-.477)*textureGain;
    float3 flow=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,d*23.46+.73,mip+.3).bra;
    float3 smear=float3(superCell.a,superCell.b,flow.r)-.5;
    float4 warp=HlTracer(normalize(d+smear*.008),mip+.41);
    float spot=saturate(.62*field.r+.38*warp.r);
    float power=.58*field.g+.42*warp.g;
    float web=1-smoothstep(.027,.57,superCell.r);
    // R is proportional to the distance *from* a convection boundary.
    // Bright broad upflows are separated by narrow dark sinking lanes.
    float resolved=SolFall(59,428,sampleKm);
    float edge=smoothstep(.078,.452,cell.r+.069*(knots.b-.44));
    float trough=1-smoothstep(.036,.206,cell.r+.031*grain);
    float heat=.795+.224*cell.g+.21*cell.b+.143*(knots.a-.47);
    heat*=1+resolved*(.159*(edge-.7)-.21*trough);
    float limb=.388+.612*mu;
    float diffuse=.881+.19*superCell.z+.13*(flow.r-.41)+.143*(superCell.a-.46);
    float heatMap=diffuse*heat*(1+.57*grain);
    float umbra=smoothstep(.523,.873,spot+.13*(knots.g-.55));
    float penumbra=smoothstep(.096,.426,spot+.056*(knots.g-.47));
    float lane=saturate((1-edge)*resolved+grain*.86);
    float facula=power*(.17+.6*web+.53*lane);
    float mode=_SolF[64].w;
    float filaments=0;
    [branch] if(mode!=2 && penumbra>.002 && sampleKm<661)
        filaments=HsFibrils(d,sampleKm,mip,field.r,penumbra,umbra);
    // Suppress the normal convective network in the magnetised area.
    // A few unresolved hot dots remain in the dark core of the spot.
    float brightDots=smoothstep(.699,.916,knots.b+.38*grain)*resolved;
    float magnetised=.935+.17*(flow.g-.46)+.235*(knots.a-.48)+.31*grain;
    heatMap=lerp(heatMap,magnetised,.86*penumbra);
    heatMap*=max(.43,1+.65*filaments+umbra*.77*brightDots);
    if(mode==1) {
        // Broad-band white light with limb darkening. Fit unresolved umbra
        // and penumbra to the spot weight. This is exposure-normalised.
        float3 continuum=float3(1.12,1.03,.854)*limb*heatMap*1.79;
        continuum+=float3(1.1,.93,.6)*(.042+.14*facula)*pow(1-mu,.65);
        continuum*=1-.47*penumbra+.16*filaments;
        return lerp(continuum,continuum*float3(.176,.132,.096),umbra);
    }
    if(mode==2) {
        float strength=saturate(2.04*abs(field.a-.5));
        float3 polarity=field.a>=.5?float3(1.72,.695,.088):float3(.062,.856,1.82);
        return lerp(float3(.012,.025,.046),polarity,pow(strength,1.48))*
               (.47+.98*heatMap)*(.59+.41*mu);
    }
    // Warm plasma composite. Allow compact brightenings at magnetic
    // concentrations. A complete bright outline on every cell would
    // reverse the observed photospheric granulation in the disk centre.
    float colourMix=saturate(.46+.58*(heatMap-.91)+.11*web+.086*facula+.151*(flow.g-.5));
    float3 fire=lerp(float3(.978,.101,.011),float3(1.87,.489,.068),colourMix);
    float temp=1.147*heatMap+(.182*(knots.g-.52)+.081*(cell.r-.44))*(1-penumbra);
    float textureBreak=smoothstep(.37,.826,.46*knots.g+.54*cell.b+grain*1.53);
    float plage=power*power*(.23+.67*web+.43*lane)*(.31+.89*flow.r)*textureBreak;
    fire*=lerp(.58,1.09,limb)*max(.187,temp);
    fire*=1-.34*penumbra+.213*filaments;
    fire=lerp(fire,fire*float3(.202,.164,.129),umbra);
    fire+=float3(1.56,.888,.273)*plage*(1-.97*penumbra);
    return fire+float3(.669,.271,.043)*pow(1-mu,6);
}

// Integrate emission on concentric, optically thin shells. A single sample
// at the tangent point degenerates into a horizontal smear below the corona.
// Each sample uses its own heliographic direction and local field strength.
float3 HsVeil(float3 eye,float3 ray,float b) {
    float along=max(0,-b);
    float upper=1.46*1.46-dot(eye,eye)+b*b;
    float end=-b+sqrt(max(.000001,upper));
    float start=max(0,-b-sqrt(max(.000001,upper)));
    float total=max(.00001,end-start);
    float3 acc=0;
    float forward=clamp((along-start)/total,0,1);
    // Concentrate small intervals where a grazing ray meets dense plasma.
    // A quadratic warp integrates the front interval separately, avoiding
    // a change in sample count as the observer crosses the outer shell.
    const int samples=14;
    float pivot=lerp(.07,.5,forward*2);
    float pos=start;
    [loop] for(int j=1;j<=samples;j++){
        float fraction=(float)j/samples;
        float u=(fraction-pivot)/(fraction>pivot?1-pivot:pivot);
        float next=along+(u>0?(end-along):-(along-start))*u*u;
        float t=(pos+next)*.5;
        float3 p=eye+t*ray;
        float inv=rsqrt(max(.00001,dot(p,p)));
        float h=max(0,1/inv-1);
        float3 d=GeoWorld(p*inv);
        float4 field=HlTracer(d,1.0);
        float3 q=d;
        q.xz=SolTurn(q.xz,.095*h*(1.34-abs(d.y)));
        float3 w=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,q*4.45+h*.27,.55).brg;
        float3 structure=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
            q*29.4+.151*w+h*.67-float3(.0,.0013,.0)*SolTime,1.2).gba;
        float activity=.09+pow(saturate(.43*field.b+.57*field.g),2);
        float shape=pow(saturate(.74*structure.y+.61*w.x+.1*structure.x),3);
        float mid=exp2(-24*h)*(.16+2*activity)*(.22+shape);
        float inner=exp2(-184*h)*(.42+shape+activity)*(.48+.74*structure.x);
        float high=exp2(-12*h)*(.038+.23*activity)*(.18+w.x);
        float3 c=float3(.77,.153,.021)*mid+float3(1.84,.43,.044)*inner+
                 float3(.394,.102,.042)*high;
        acc+=c*(next-pos);
        pos=next;
    }
    return acc;
}

float3 HsSky(float3 eye,float3 ray) {
    float b=dot(eye,ray);
    float nearest=max(0,-b);
    float3 d=eye+nearest*ray;
    float altitude=max(0,length(d)-1);
    float3 rgb=SolBackground(GeoWorld(ray))*lerp(.001,.44,SolSpace);
    float farRange=1e15;
    AstroObjects(AstroICRS(GeoWorld(ray)),AstroPixel(),.64,rgb,farRange);
    float3 light=0;
    [branch] if(altitude<.9){
        float dist=SolEye.y/GeoRadius;
        float distant=smoothstep(.20,.76,dist);
        // The unresolved distant glow still follows magnetic activity.
        float3 radial=normalize(GeoWorld(d));
        float4 flux=HlTracer(radial,1.2);
        float3 f=radial;
        f.xz=SolTurn(f.xz,.063*altitude*(1.3-abs(f.y)));
        float3 lo=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,3.14*f,.17).brg;
        float3 hi=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,21.04*f+lo*.092,.36).bra;
        float curl=.18*hi.z+.29*lo.z+.4*lo.x+.13*hi.x;
        float streamer=smoothstep(.301,.837,curl+.21*flux.b);
        float limb=exp2(-276*altitude);
        float halo=exp2(-22*altitude);
        float haze=exp2(-6*altitude);
        float spikes=smoothstep(.29,.76,.64*hi.g+.36*lo.x);
        light=float3(1.7,.351,.049)*(limb*(.32+spikes*1.6));
        light+=float3(1.02,.208,.042)*(halo*(.083+streamer*.88+.104*flux.g));
        light+=float3(.23,.061,.022)*(haze*(.057+streamer*streamer));
        light*=saturate(.057/(.054+max(0,b)))*SolFall(.52,.89,altitude)*distant;
        [branch] if(distant<1 && altitude<.457){
            float3 glow=HsVeil(eye,ray,b);
            light+=glow*(1-distant)*SolFall(.28,.457,altitude)*2.07;
        }
        if(_SolF[64].w==1)light=light.rrr*float3(1,.935,.867)*.161;
        if(_SolF[64].w==2)light=light.rrr*float3(.131,.355,.481)*.29;
    }
    return rgb+light;
}

float3 HsSun(float3 ray,out float range) {
    float3 eye=SolSphereEye();
    float t=SolEyeToGround(ray);
    range=t>0?t:1e15;
    float3 rgb=0;
    [branch] if(t<=0)rgb=HsSky(eye,ray);
    else {
        float3 surface=normalize(eye+ray*(t/GeoRadius));
        float mu=saturate(-dot(surface,ray));
        rgb=HsSurface(normalize(GeoWorld(surface)),mu,t);
    }
    return rgb;
}

// Emissive loops with measured footpoints and fitted shapes. The shared
// tangent at each ribbon joint avoids cracks at large image magnification.
struct HsVary {
    float4 pos:SV_POSITION;
    float3 world:TEXCOORD0;
    float4 detail:TEXCOORD1;
    nointerpolation float3 seed:TEXCOORD2;
};
float HsRandom(uint n){return (SolHash(n)>>8)*(1./16777216);}
HsVary HsArc(uint id:SV_VertexID,uint instance:SV_InstanceID) {
    uint pair=instance%24u;
    uint tier=instance/24u;
    uint seed=SolHash(instance+7288u);
    float4 a=_SolFluxPoles[2*pair];
    float4 b=_SolFluxPoles[2*pair+1];
    float y=HsRandom(seed+57),z=HsRandom(seed+421);
    float w=HsRandom(seed+1),r=HsRandom(seed+731);
    float3 axis=b.xyz-a.xyz;
    float span=length(axis);
    float3 radial=normalize(a.xyz+b.xyz);
    float3 crosswise=normalize(cross(radial,axis));
    uint corner=id%6u;
    uint pointIndex=id/6u+((corner==1u||corner==2u||corner==4u)?1u:0u);
    float edge=(corner==2u||corner==4u||corner==5u)?1:-1;
    float u=pointIndex*(1./48);
    float angle=u*SolPi;
    float s,c;
    sincos(angle,s,c);
    float cycle=SolTime*(.073+.11*r)+w*SolTau;
    float lean=(HsRandom(pair+993)-.5)*.73;
    float3 outward=normalize(radial+crosswise*(lean+.124*(w-.5)+.032*sin(cycle)));
    float height=span*((.23+.591*z)*(1+.027*sin(cycle*.37)));
    float drift=.018*cos(cycle+6*angle)+.004*cos(9*angle+cycle*2.6+w*4.8);
    float3 start=(a.xyz+b.xyz)*.5;
    float3 moving=start-axis*(c*.50)+outward*(s*height-.00064);
    moving+=crosswise*(span*((y-.5)*(.176+.154*s)+s*drift));
    moving+=axis*((w-.5)*.115+s*.012*sin(cycle+7*angle));
    float3 tangent=HlLocal(axis*s*.5+outward*c*height);
    float3 rel=(HlLocal(moving)-SolSphereEye())*GeoRadius;
    float scale=max(1,length(rel));
    float metrePerPx=scale*SolInv.y*SolLens().y*2;
    float3 lateral=cross(tangent,rel);
    lateral*=rsqrt(max(1e-8,dot(lateral,lateral)));
    float width=GeoRadius*span*(.009+.027*r)*(.602+.21*s+.13*cos(6*u+cycle));
    float size=max(metrePerPx*2.12,width);
    HsVary o;
    o.world=rel+edge*lateral*size;
    o.pos=SolProject(o.world);
    o.pos.z=o.pos.w*.5;
    float energy=saturate(sqrt(abs(a.w*b.w))*.0013);
    o.detail=float4(u,edge,saturate(width/size),saturate(energy+.059));
    o.seed=float3(w,r,saturate((float)tier/18.));
    return o;
}
float4 HsGlow(HsVary i):SV_Target {
    float d=length(i.world);
    float3 aim=i.world/max(1,d);
    float scope=SolEyeToGround(aim);
    clip(scope>0?scope-d:1);
    // Optically thin emission competes with a much brighter disk. Keep
    // the arcade above the limb and in the explicit field display. Fade
    // by the local surface cosine, including grazing rays from low orbit.
    float mu=scope>0?saturate(-dot(SolSphereEye(),aim)-scope/GeoRadius):0;
    float mode=_SolF[64].w;
    float prominence=mode==2?1:SolFall(.013,.43,mu);
    if(mode==1)prominence*=.149;
    clip(prominence-.0001);
    float x=i.detail.x;
    float v=i.detail.y;
    float phase=SolTau*i.seed.x+.39*SolTime;
    float thread=.51+.29*cos(27*x-phase)+.2*cos(14*x+2*phase);
    float3 sheet=GeoWorld(SolSphereEye()+i.world/GeoRadius);
    float texels=max(.000001,(96*d/GeoRadius)*SolInv.y*SolLens().y*2);
    float lod=log2(texels);
    float3 broken=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
        sheet*24.1+float3(0,-.0011,.0017)*SolTime+i.seed.x,clamp(lod+4.59,.28,5)).bra;
    float3 fine=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
        sheet*94.7+.126*broken+float3(.0013,0,.0027)*SolTime,clamp(lod+6.565,.54,5)).bra;
    float shear=v+.21*(broken.z-.47)+.096*(fine.x-.5);
    float lateral=saturate(.43*broken.x+.28*broken.z+.27*fine.y+.11*thread);
    float clump=saturate(.5+.455*cos(8*x+phase)+.14*fine.x);
    float radial=shear*shear;
    float width=saturate(i.detail.z);
    // Convolve the transverse Gaussian with the projected pixel footprint.
    // The integral stays bounded as an arc recedes below one display pixel.
    float span=max(.002,abs(ddx(v))+abs(ddy(v)));
    float beta=lerp(6.4,61,width);
    float filter=rcp(1+.11552*beta*span*span);
    float core=exp2(-radial*beta*filter)*sqrt(filter);
    float corona=exp2(-7.51*radial);
    float heating=.14+.67*thread+.61*pow(abs(x*2-1),3);
    float visible=smoothstep(.204,.702,lateral);
    float intensity=(.64*core+.24*corona)*i.detail.w*heating*sqrt(width);
    intensity*=(.038+.96*visible)*(.34+.742*clump+.29*fine.x);
    intensity+=.147*width*exp2(-radial*4)*visible*(.15+.85*i.detail.w);
    intensity*=smoothstep(42000,310000,d)*(.96-.56*i.seed.z);
    // A coronal loop is progressively obscured by the denser lower
    // atmosphere. Fade at physical height as well as along the strand
    // so its rendered footpoint never ends in a flat, luminous cut.
    float altitude=length(sheet)-1;
    float foot=smoothstep(.000047,.00169,altitude);
    float endFade=smoothstep(.001,.039,min(x,1-x));
    intensity*=foot*endFade*prominence*(.47+.51*visible);
    float3 radiance=lerp(float3(1.95,.119,.005),float3(2.65,1.24,.236),saturate(.56*thread+.41*lateral));
    if(_SolF[64].w==2)radiance=lerp(float3(1.74,.752,.193),float3(.162,1.09,1.78),x);
    return float4(radiance*intensity,0);
}
#endif
