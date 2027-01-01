#version 430
uniform sampler2D film;
uniform float focus,pupil,exposure,t;
uniform int scene;
uniform vec3 sunlight;
out vec4 color;
vec2 extent;
float sat(float x){return clamp(x,0.,1.);}
float g(float x){return exp(-x*x);}
vec3 blur(vec2 p,vec4 centre){
    // Thin lens circle of confusion. Use a small aperture at wide angles.
    float c=abs(1./focus-1./max(.15,centre.w))*pupil;
    c=min(c*extent.y/2160.,.046*extent.y);
    float lod=max(0.,log2(max(c,.12))-.88);
    vec3 sharp=textureLod(film,p,lod).rgb;
    if(c<.89)return mix(centre.rgb,sharp,smoothstep(.55,.89,c));
    vec3 accum=vec3(.0);float weights=0.;
    vec2 v=vec2(.987688,.156434);
    float n=16.;
    for(int i=0;i<16;i++){
        float mult=sqrt((float(i)+.5)/n);
        vec2 uv=p+v*(c*mult)/extent;
        vec4 b=textureLod(film,uv,max(0.,lod-1.1));
        float strength=.66+.34*sat(.46+2.*abs(centre.w-b.w));
        accum+=b.rgb*strength;
        weights+=strength;
        v=mat2(-.737368,.67549,-.67549,-.737368)*v;
    }
    return mix(sharp,accum/weights,.82*smoothstep(.84,2.,c));
}
vec3 compression(vec3 L){
    vec3 v=clamp(L,vec3(.0),vec3(18.));
    vec3 lifted=(v*(1.73*v+.633))/(v*(1.682*v+.949)+.463);
    return pow(max(vec3(.0),lifted),vec3(.478));
}
void main(){
    extent=textureSize(film,0);
    vec2 u=gl_FragCoord.xy/extent;
    vec2 gate=(u-.5)*vec2(1.7777778,1.);
    float l=dot(gate,gate);
    vec2 uv=.5+(u-.5)*(.994+.0052*l);
    vec4 sample0=textureLod(film,uv,0.);
    vec3 value=blur(uv,sample0);
    vec3 diffuse=textureLod(film,uv,3.581).rgb;
    vec3 low=textureLod(film,uv,5.434).rgb;
    vec3 veil=textureLod(film,uv,7.01).rgb;
    // Flare fed by incident energy before highlight rolloff.
    vec3 rays=vec3(.0);
    for(int i=-3;i<=3;i++){
        vec2 s=uv+vec2(float(i)*.016,0.);
        vec3 bar=textureLod(film,s,4.63).rgb;
        rays+=max(vec3(0.),bar-.091)*g(.38*float(i))*.0044*vec3(.66,.793,1.12);
    }
    value+=.031*diffuse+.024*low+.029*veil+rays;
    if(scene==2){
        vec2 sun=(sunlight.xy-.5)*vec2(1.77777778,1.);
        vec2 line=gate-sun;
        float r=length(line);
        vec2 a=gate+.584*sun;
        vec2 b=gate+1.356*sun;
        float fringe=length(a+.007*normalize(sun+vec2(0.001)));
        float wide=g((fringe-.097)/.016);
        value+=sunlight.z*(
            vec3(.087,.053,.034)*exp(-6.7*r)+
            vec3(.023,.029,.037)*g(line.y/.0057)*exp(-3.2*abs(line.x))+
            vec3(.004,.011,.008)*g(fringe/.081)+
            vec3(.006,.002,.001)*wide+
            vec3(.024,.013,.0045)*g(length(b)/.037)+
            vec3(.008,.012,.041)*g(length(b+sun*.13)/.016)+
            vec3(.0055,.0081,.0046)*g(length(gate-sun*.372)/.18));
    }
    float w=pow(clamp(1.-.352*l,.4,1.),1.43);
    value*=w*exposure;
    value=mix(value,vec3(dot(value,vec3(.223,.706,.071))),.039);
    color=vec4(compression(value),1.);
}
