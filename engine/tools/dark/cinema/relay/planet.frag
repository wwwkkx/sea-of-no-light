#version 430
// Irradiance field for outboard rays. The albedo atlas, the cloud shell
// and the air have different radii. All distance units below are km.
in vec2 plane;
out vec4 radiance;
uniform sampler2D earth,cloud,noiseRG;
uniform vec3 sun,vessel;
uniform mat3 basis;
uniform float unitPlane;
const float R=6371.;
const vec3 betaR=vec3(.005802,.013558,.0331);
const vec3 betaM=vec3(.003996,.003856,.003637);
const vec3 betaO=vec3(.000650,.001881,.000085);
const float pi=3.14159265358979;
float sat(float a){return clamp(a,0.,1.);}
vec2 lonlat(vec3 n){return vec2(.5+atan(n.y,n.x)/(2.*pi),.5-asin(clamp(n.z,-1.,1.))/pi);}
float noise(vec3 p){
    vec3 m=floor(p),f=fract(p);
    f=f*f*(3.-2.*f);
    vec2 uv=m.xy-vec2(97.,37.)*m.z+f.xy;
    vec2 pair=textureLod(noiseRG,(uv+.5)/1024.,0.).rg;
    return mix(pair.x,pair.y,f.z);
}
float weather(vec3 p){
    vec2 u=lonlat(normalize(p));
    float density=textureLod(cloud,u,.0).r;
    // Equatorial cumulonimbus are discontinuous islands, not a polar deck.
    float convective=1.-smoothstep(.09,.403,abs(p.z/R));
    density*=mix(1.,.391+.598*noise(p*.0034),convective);
    vec3 w=vec3(noise(.016*p),noise(.0089*p+11.1),noise(.013*p-16.45));
    vec3 q=p*.021+(w-.5)*1.6;
    float micro=noise(q*2.166)*.349+noise(q*4.515)*.274+noise(q*8.191)*.14+
                noise(q*14.13)*.05+noise(q)*.187;
    return max(.0,density+(micro-.498)*.82*(.061+smoothstep(.003,.366,density)));
}
vec3 ground(vec3 hit,vec3 ray){
    vec3 n=normalize(hit);
    float cs=dot(n,sun),mu=max(cs,.0),view=max(.004,-dot(ray,n));
    vec2 loc=lonlat(n);
    vec4 raw=textureLod(earth,loc,.045);
    float water=1.-smoothstep(.56,.96,(raw.g+.007)/(raw.b+.007));
    vec3 ground=pow(max(raw.rgb,vec3(.0001)),vec3(2.12));
    vec3 sea=vec3(.0016,.0108,.0357)+ground.rgb*.301;
    vec3 land=ground*vec3(.745,.837,.815)+vec3(.0035,.0026,.0012);
    vec3 albedo=mix(land,sea,water);
    vec3 halfV=normalize(sun-ray);
    float nh=max(.001,dot(n,halfV));
    float ph=clamp(dot(-ray,halfV),0.,1.);
    float wave=pow(mix(.094,.171,noise(hit*.00152)),2.);
    float beck=exp((nh*nh-1.)/(wave*nh*nh))/(pi*wave*nh*nh*nh*nh);
    float fresnel=.021+.979*pow(1.-ph,5.);
    float glint=pi*beck*fresnel*.25/max(.02,view);
    float weight=smoothstep(-.012,.045,cs);
    float night=1.-smoothstep(-.18,.078,cs);
    // A low static airglow in the night hemisphere. No visible city-light pattern
    // is inferred from daytime land colour.
    float ck=weather(hit+sun*8.3/max(.19,mu));
    vec3 cloudshade=vec3(1.)-vec3(.83,.779,.66)*smoothstep(.024,.69,ck);
    vec3 blue=(.0086*albedo+.00013*vec3(.183,.377,.948))*night;
    vec3 reflected=(albedo*(mu+.063)+glint*water*vec3(.961,.91,.781))*weight*cloudshade;
    return blue+reflected;
}
float impact(float R0,vec3 d,float b){
    // Avoid subtracting two large values at the limb.
    vec3 nearest=vessel+b*d;
    return R0*R0-dot(nearest,nearest);
}
vec3 lookup(vec3 ray){
    float b=-dot(vessel,ray);
    vec3 nearest=vessel+b*ray;
    float centre=dot(nearest,nearest);
    float top=(R+102.)*(R+102.)-centre;
    if(top<=0.||b<0.)return vec3(.0);
    float land=R*R-centre;
    float foot=land>=.0?b-sqrt(max(.0,land)):b+sqrt(top);
    vec3 hit=vessel+foot*ray;
    vec3 underlying=land>=0.?ground(hit,ray):vec3(.0);
    float bot=b-sqrt(top);
    float mu=dot(ray,sun);
    float phase=.0596831*(1.+mu*mu);
    float gg=.763;
    float hg=.07958*(1.-gg*gg)/pow(max(.001,1.+gg*gg-2.*gg*mu),1.5);
    vec3 through=vec3(1.),col=vec3(0.);
    // High and low clouds. Integrate a vertically varying water column on
    // each ray instead of assigning cloud colour to sea/land texels.
    float dc=(R+15.)*(R+15.)-centre;
    if(dc>.0){
        float enter=b-sqrt(dc),leave=min(foot,b+sqrt(dc));
        float thickness=(leave-enter)*.1;
        vec3 flow=vec3(.0),tr=vec3(1.);
        for(int pass=0;pass<10;pass++){
            vec3 w=vessel+ray*(enter+thickness*(.5+float(pass)));
            float h=length(w)-R;
            float cover=weather(w);
            float d=smoothstep(.069,.718,cover);
            float height=2.41+min(.95,cover)*10.48;
            float shell=exp(-pow(abs(h-height)*.356,2.));
            float layer=d*shell*max(smoothstep(.016,.306,dot(normalize(w),-ray)),.021)*(.265+.343*cover);
            float atten=exp(-layer*thickness);
            float s=dot(sun,normalize(w));
            float m=max(.135,s);
            float q=weather(w+sun*(4./m));
            float op=clamp(((q-cover)*2.9+.15)*(1.-smoothstep(7.,13.,h)),0.,1.);
            float shadow=exp(-.934*op);
            float blueSky=.038+.072*pow(1.-sat(s),4.);
            vec3 lighting=mix(vec3(.923,.962,1.04),vec3(1.121,.784,.578),1.-smoothstep(-.005,.275,s));
            lighting*=max(0.,s)*(.651+.36*shadow);
            lighting+=blueSky*vec3(.496,.672,.988);
            lighting*=smoothstep(-.062,.043,s);
            flow+=tr*(1.-atten)*lighting*vec3(.759,.811,.868);
            tr*=atten;
        }
        underlying=underlying*tr+flow;
    }
    // Chapman approximation for the solar column. Integrate view-space
    // attenuation and the source on 40 intervals through the spherical air.
    float ds=(foot-bot)/40.;
    for(int i=0;i<40;i++){
        vec3 p=vessel+ray*(bot+(float(i)+.5)*ds);
        float h=max(0.,length(p)-R);
        float v=dot(p,sun);
        float tang=length(p-sun*min(v,.0))-R;
        float lit=smoothstep(-3.1,4.36,tang);
        float r=exp(-h/7.934),m=exp(-h/1.243);
        float o=max(0.,1.-abs(h-25.)/15.);
        float horizon=562.*exp(-max(0.,tang)/7.934)*(.5-.5*tanh(v*.00531));
        float c=7.934*r/(max(0.,v/R)+.02842);
        float colR=mix(horizon,c,smoothstep(-210.,246.,v));
        vec3 source=exp(-betaR*colR-betaO*o*16./max(.2,v/R))*lit;
        vec3 sigma=betaR*r+betaM*m+betaO*o;
        vec3 seg=exp(-sigma*ds);
        vec3 scat=(betaR*r*phase+betaM*m*hg)*source*vec3(2.372,2.824,3.461);
        scat+=sigma*vec3(.000079,.00024,.00061)*exp(-abs(h-44.)/28.);
        col+=through*scat*(1.-seg)/max(vec3(1.e-8),sigma);
        through*=seg;
    }
    return through*underlying+col;
}
void main(){
    vec3 d=normalize(basis*vec3(plane.x*unitPlane,1.,plane.y*unitPlane));
    vec3 linear=lookup(d);
    // Store in a known transfer function. In Cycles the RGB source is decoded
    // by the sRGB transform and multiplied by the calibrated radiance scale.
    vec3 x=clamp(linear*vec3(1.031,1.013,1.),0.,1.);
    radiance=vec4(mix(12.92*x,1.055*pow(x,vec3(1./2.4))-.055,step(vec3(.0031308),x)),1.);
}
