#ifndef WS_CHART
#define WS_CHART

// Positions are in compressed orrery units. The centres and radii
// also drive the flight deck's click projection and the small-body pass.
float3 SolMapPixel(float3 ray,out float range) {
    float3 eye=SolEye;
    float3 sky=SolBackground(ray)*.236+float3(.0012,.0036,.0083);
    float3 halo=0;
    float3 centre=0;
    int closest=-1;
    range=1e15;

    [loop] for(int i=0;i<10;i++) {
        float4 planet=_SolF[i==9 ? 68 : 23+i];
        float3 diff=eye-planet.xyz;
        float b=dot(diff,ray);
        float3 impact=diff-b*ray;
        float d2=dot(impact,impact);
        float r=planet.w;
        float discriminant=r*r-d2;
        if(discriminant>0 && b<0) {
            float d=-b-sqrt(discriminant);
            if(d<range){
                range=d; closest=i; centre=planet.xyz;
            }
        }
        if((i==8 || d2<r*r*169) && b<0){
            float x=max(0,sqrt(max(0,d2))/r-1);
            if(i==8) {
                float3 cor=normalize(impact+float3(1e-5,0,0));
                float lanes=.7+.62*SolNoise(cor*25+SolTime*.012);
                halo+=float3(1,.316,.043)*((.58*lanes*exp2(-4.1*x))+.131*exp2(-.79*x));
                halo+=float3(.285,.091,.008)*exp2(-.518*x);
            } else halo+=SolHue(i)*(.095*exp2(-7.8*x)+.012*exp2(-.89*x));
        }
    }
    float3 colour=sky+halo;
    [branch] if(closest>=0) {
        float3 surface=normalize((eye-centre)+ray*range);
        int k=3*closest;
        float3 key=closest==8?surface:normalize(-centre);
        float3 g=float3(dot(surface,_AstroChart[k].xyz),dot(surface,_AstroChart[k+1].xyz),dot(surface,_AstroChart[k+2].xyz));
        float3 light=float3(dot(key,_AstroChart[k].xyz),dot(key,_AstroChart[k+1].xyz),dot(key,_AstroChart[k+2].xyz));
        float3 orbital=AstroGlobe(surface,g,ray,key,light,closest,1.67);
        if(closest!=8){
            float3 bounce=SolHue(closest)*(.046+.025*saturate(surface.y));
            orbital+=bounce;
        }
        colour=orbital;
    }
    // Saturn's main ring and the faint, inclined Uranian annuli share
    // radius profiles with the corresponding full-size flybys.
    [unroll] for(int j=5;j<=6;j++){
        float4 body=_SolF[23+j];
        float3 axis=_AstroChart[3*j+1].xyz;
        float d=dot(ray,axis);
        float hit=-dot(eye-body.xyz,axis)/(abs(d)<.0001?.0001:d);
        float3 p=(eye+ray*hit-body.xyz)/body.w;
        float r=length(p);
        if(hit>0 && hit<range && r>1.11 && r<2.50) {
            float span=(j==5?58232:25362)*AstroPixel()*hit/(body.w*max(.16,abs(d)));
            float amount=AstroOpacity(r,j,d,span);
            float lit=SolBall(p,normalize(-body.xyz),1)>0?.14:.9;
            colour=lerp(colour,lerp(SolHue(j),1,.39)*lit,amount);
            if(amount>.33)range=hit;
        }
    }
    return colour;
}

float3 SolMapPrevious(float3 rel) {
    float3 world=rel+SolEye;
    float3 delta=0;
    [unroll]for(int i=0;i<8;i++) {
        float4 body=_SolF[23+i];
        float3 diff=world-body.xyz;
        if(dot(diff,diff)<body.w*body.w*1.14)delta=_SolF[32+i].xyz-body.xyz;
    }
    if(dot(world-_SolF[68].xyz,world-_SolF[68].xyz)<_SolF[68].w*_SolF[68].w*1.14)
        delta=_SolF[69].xyz-_SolF[68].xyz;
    return rel+delta;
}
#endif
