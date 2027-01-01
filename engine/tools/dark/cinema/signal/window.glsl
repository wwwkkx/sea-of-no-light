// ray lengths in km, integral of density along the actual chord through
// concentric shells. The printed plate uses exposure for twilight.
uniform vec3 vessel,daylight;
uniform mat3 inertial;
uniform sampler2D mapEarth,mapClouds,mapDust,mapSeed;
const float ER=6371.;
const vec3 betaRay=vec3(.005807,.013532,.03310);
const vec3 betaMie=vec3(.00478,.00445,.00419);
float sqrtn(float x){return sqrt(max(0.,x));}
vec2 lonlat(vec3 p){return vec2(.5+atan(p.x,-p.z)/6.2831853,.5-asin(clamp(p.y,-1.,1.))*.31830989);}
float hitNear(vec3 o,vec3 d,float R){
    float b=dot(o,d);
    float t=b*b+R*R-dot(o,o);
    return t>.0 && b<.0?-b-sqrt(t):1e6;
}
float noise3(vec3 p){
    vec3 f=fract(p);p=floor(p);
    f=f*f*(3.-2.*f);
    vec2 uv=(p.xy+vec2(37.,97.)*p.z)+.5+f.xy;
    vec2 rg=textureLod(mapSeed,uv/512.,.0).rg;
    return mix(rg.x,rg.y,f.z);
}
float stratocumulus(vec3 p){
    vec2 uv=lonlat(normalize(p));
    float den=textureLod(mapClouds,uv,0.).r;
    float sea=textureLod(mapClouds,uv*3.51+vec2(.19,.08),0.).r;
    vec3 q=p*.038;
    vec3 weather=vec3(noise3(p*.0078),noise3(p*.0078-127.),noise3(p*.0078+245.));
    q+=weather*2.8+vec3(.21*noise3(q*1.74));
    float grit=noise3(q)*.357+noise3(q*3.51)*.283+noise3(q*12.32)*.168+noise3(q*38.281)*.072+.12*weather.r;
    float band=textureLod(mapClouds,uv*15.7+.096,0.).r;
    return smoothstep(.188,.766,.99*den+.341*sea+1.893*(grit-.452)+.224*band-.074);
}
vec3 surface(vec3 pos,vec3 ray){
    vec3 n=normalize(pos);
    vec2 uv=lonlat(n);
    vec4 map=textureLod(mapEarth,uv,.22);
    float height=sat(dot(n,daylight)*2.83+.134);
    float water=1.-smoothstep(.33,.651,map.g/(map.b+.017));
    vec3 diffuse=pow(map.rgb,vec3(2.2));
    vec3 blue=vec3(.0044,.0131,.0312);
    vec3 light=blue*(.128+diffuse*1.9)+.27*height*diffuse;
    light+=water*vec3(.0011,.0027,.0038);
    float t=hitNear(vessel,ray,ER+6.34);
    vec3 c=vessel+t*ray;
    float frac=stratocumulus(c);
    float occlusion=1.-.689*stratocumulus(c+10.8*daylight);
    float limb=pow(1.-sat(dot(-ray,n)),4.);
    vec3 clouds=(vec3(.091,.163,.276)*(.142+.869*occlusion))*(.472+limb)+height*vec3(.39,.395,.416);
    return mix(light,clouds,frac);
}
vec3 throughAir(vec3 ray,float dist,float surfaceHit,vec3 ground){
    float along=dot(vessel,ray);
    float disc=along*along+sq(ER+109.)-dot(vessel,vessel);
    if(disc<0. || along>=0.)return ground;
    float s=max(.0,-along-sqrt(disc)),end=min(surfaceHit,-along+sqrt(disc));
    if(end<s)return ground;
    float mu=dot(ray,daylight);
    float phase=.0596831*(1.+mu*mu);
    float g=.72;
    float aerosol=.07958*(1.-g*g)/pow(max(.001,1.+g*g-2.*g*mu),1.5);
    vec3 trans=vec3(1.);
    vec3 L=vec3(.0);
    float dt=(end-s)/24.;
    for(int j=0;j<24;j++){
        vec3 p=vessel+ray*(s+(float(j)+.5)*dt);
        float h=max(.0,length(p)-ER);
        float v=dot(p,daylight);
        float tangent=length(p-daylight*min(v,0.))-ER;
        float lit=smoothstep(-4.8,5.3,tangent);
        // Incoming optical depth: asymptotic Chapman column on the day side,
        // near-tangent Gaussian column on the far side of the terminator.
        float chord=570.*exp(-max(0.,tangent)/7.93)*(.5-.5*tanh(v*.0057));
        float nearCol=7.93/(max(0.,v/ER)+.032)*exp(-h/7.93);
        float column=mix(chord,nearCol,smoothstep(-160.,160.,v));
        vec3 beam=exp(-betaRay*column)*lit;
        vec3 R=betaRay*exp(-h/7.93);
        vec3 M=betaMie*exp(-h/1.34);
        vec3 optical=(R+M)*dt;
        vec3 march=exp(-optical);
        vec3 albedo=((R*phase+M*aerosol)*beam*5.47+(R+M)*vec3(.0012,.0052,.0182))*
                    ((1.-march)/max(vec3(.0000001),R+M));
        L+=albedo*trans;
        trans*=march;
    }
    return ground*trans+L;
}
vec3 windowGlass(vec3 v,vec3 p,vec2 u){
    vec3 dir=normalize(vec3(-v.xy,v.z));
    vec3 ray=normalize(inertial*dir);
    float surfaceHit=hitNear(vessel,ray,ER);
    vec3 air=throughAir(ray,length(vessel),surfaceHit,surfaceHit<1.e5?surface(vessel+surfaceHit*ray,ray):vec3(.000023,.000045,.000091));
    vec3 sunL=daylight*inertial;
    vec2 solar=eye.xy+(eye.z-p.z)*sunL.xy/sunL.z;
    float visible=1.-smoothstep(.163,.169,length(solar));
    vec2 closeSun=eye.xy+(eye.z-.031)*sunL.xy/sunL.z;
    visible*=1.-smoothstep(.175,.181,length(closeSun));
    float d=length(ray-daylight);
    float column=569.*exp(-max(0.,length(cross(daylight,vessel))-ER)/7.93);
    vec3 solarRgb=exp(-column*betaRay)*vec3(1.,.943,.854);
    float disk=1.-smoothstep(.00436,.00495,d);
    float halo=.493*pow(.016/max(.0048,d),2.16)+.139*exp(-d*17.);
    // Two nearly parallel pressure panes, a replaceable scratch pane and
    // a small displaced internal reflection. Dirt stays in glass coordinates.
    vec2 uv=p.xy/.349+.5;
    vec2 inside=eye.xy+(eye.z-.009)*dir.xy/dir.z;
    vec2 uv2=inside/.356+.5;
    vec3 grime=textureLod(mapDust,uv,.3).rgb;
    vec3 fine=textureLod(mapDust,uv2,.49).rgb;
    vec4 stains=textureLod(patina,uv*1.53,.38);
    float rim=smoothstep(.139,.17,length(p.xy));
    float coat=clamp(.614*grime.z+.399*fine.z+.194*stains.b+.31*grime.y+.31*fine.y,.0,.9);
    float nick=grime.x*.38+fine.x*.61+smoothstep(.53,.81,stains.a)*.381;
    float frost=max(0.,coat-.091)+rim*(.11+.28*stains.r);
    float scatter=visible*(.0076+.129*exp(-d*5.2)+1.05*exp(-d*21.));
    vec3 rain=solarRgb*(.00312+scatter)*(frost*1.82+nick*1.02);
    vec3 mark=solarRgb*(disk*29.1+halo)*smoothstep(.0,.4,visible);
    vec3 reflectedSun=solarRgb*vec3(.68,.911,.771)*(.062*gauss(length(dir.xy-sunL.xy*dir.z/sunL.z-vec2(.0094,.0046))/.0068))*visible;
    float diagonal=strip(uv2+dir.xy*.101,vec2(.64,.874),vec2(.213,.017),.019);
    float stepLight=strip(uv2-dir.xy*.16,vec2(.922,.316),vec2(.014,.219),.018);
    vec3 cabin=.009*vec3(.878,.451,.138)*diagonal+.009*stepLight*cold;
    float broadband=1.-.41*coat-.178*nick-.21*rim;
    vec3 opt=(air+mark)*broadband+rain+reflectedSun+cabin;
    opt+=visible*vec3(.074,.116,.151)*(.38+coat)*exp(-7.*d);
    opt+=honey*(.012*rim+.027*coat)*exp(-5.*d);
    float normDelta=abs(dir.y-sunL.y*dir.z/sunL.z);
    float normAngle=atan(dir.y-sunL.y*dir.z/sunL.z,dir.x-sunL.x*dir.z/sunL.z);
    float diffract=(.033+.179*pow(abs(cos(normAngle*6.)),58.))*exp(-d*17.5);
    opt+=solarRgb*visible*(diffract+.188*exp(-d*3.89-normDelta*191.)+.34*exp(-d*9.22-normDelta*56.));
    return max(vec3(.0),opt)*vec3(.895,.962,.998);
}
