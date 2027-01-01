#version 330
// Screen-space directions increase downwards. Read directly from GL.
uniform sampler2D lettering;
uniform sampler2D stars;
uniform float time, frame, seconds, closing;
uniform vec4 levels;
uniform vec4 turns;
uniform vec2 texsize;
out vec4 frag;
float hsh(vec2 p){
 vec3 p3=fract(vec3(p.xyx)*vec3(.1031,.1030,.0973));
 p3+=dot(p3,p3.yzx+33.33);
 return fract((p3.x+p3.y)*p3.z);
}
float vn(vec2 p) {
 vec2 i=floor(p),u=fract(p);u=u*u*(3.-2.*u);
 return mix(mix(hsh(i),hsh(i+vec2(1,0)),u.x),mix(hsh(i+vec2(0,1)),hsh(i+vec2(1,1)),u.x),u.y);
}
float fog(vec2 p) {
 mat2 rot=mat2(1.53,1.33,-1.33,1.53);
 float r=0.,amp=.52;
 for(int i=0;i<6;i++) { r+=amp*vn(p);p=rot*p+vec2(14.23,17.3);amp*=.51; }
 return r;
}
float sq(float x){return x*x;}
float bell(float x){return exp(-x*x);}
vec3 glow(vec2 q,float radius){
 vec2 v=q/radius;
 float r=length(v);
 float halo=exp(-r*0.77)*.3+exp(-r*.173)*.075+exp(-r*.026)*.008;
 float bloom=.54/(1.+10.*r*r);
 float ca=abs(v.y*1.03-v.x*.025);
 float spike=bell(ca*2.6)*exp(-abs(v.x)*.089);
 float white=1./(1.+r*r*36.);
 return vec3(1.,.66,.38)*(halo+bloom)+vec3(1.,.96,.86)*white*2.5+
   vec3(.32,.53,.83)*.098*spike;
}
vec3 shade(vec2 uv){
 bool end=closing>.5;
 float u=time/seconds;
 vec2 p=(uv-.5)*vec2(1.77777778,1.);
 // The tangent of a dark foreground sphere crosses the light source.
 float m=smoothstep(0.,1.,u);
 float rad=end?2.22+.24*u:1.79+.19*u;
 float top=end?.283-.042*m:-.142-.142*m;
 float cx=end?-.12-.20*u:.20-.19*u;
 vec2 c=vec2(cx,top+rad);
 vec2 dv=p-c;
 float h=length(dv)-rad;
 float theta=atan(dv.x,-dv.y);
 float angle=end?.327-.038*u:-.234+.156*u;
 float axis=angle*rad;
 float dist=(theta-angle)*rad;
 float turb=vn(vec2(theta*1200.+5.,12.))-.5;
 float layer=vn(vec2(theta*227.+10.,17.))-.5;
 float e=exp(-abs(dist)*3.3);
 float e2=bell(dist/.154);
 float d=abs(h+.00008*layer);
 float s= smoothstep(-.00067,.00046,h);
 float atmosphere=exp(-d*(h>0.?78.:285.));
 vec2 sky=(uv-.5)*(1.-u*.018)+vec2(.5+.0025*u,.5+.0048*u);
 vec3 skytex=texture(stars,sky).rgb;
 float graincloud=fog((p+vec2(5.,1.))*vec2(3.7,5.9)+.025*u);
 float cloud2=fog(p*vec2(8.,27.)+vec2(27.,5.2)-.014*u);
 vec3 nebula=vec3(.04,.095,.14)*pow(graincloud,3.)*(.22+.78*cloud2)*1.12;
 nebula+=vec3(.102,.060,.046)*sq(max(graincloud-.2,0.))*bell((p.y-.3*p.x+.32)*4.);
 vec3 space=skytex*(.86+1.1*graincloud)+nebula+vec3(.0016,.0047,.0091);
 // Several optical depths, with a thinner illuminated cloud deck on the limb.
 float light=exp(-sq(dist/.66));
 float cloud=0.52+.39*layer+.122*turb+.35*cloud2;
 vec3 blue=mix(vec3(.135,.315,.605),vec3(.53,.64,.76),light);
 vec3 amber=vec3(.93,.445,.154);
 float power=end?.54+.23*cos(3.14*u):.51+.78*bell((u-.435)/.232)+.20*m;
 vec3 color=space*s*(end?.87:1.);
 color+=blue*exp(-d*34.)*s*light*(.047+.12*e)*power;
 color+=blue*exp(-d*113.)*s*(.086+.39*light)*cloud*power;
 color+=mix(blue,amber,light)*atmosphere*(.062+.42*e)*power*cloud;
 color+=mix(blue,vec3(1.,.805,.58),e)*exp(-d*691.)*power*(.034+light*(.127+.86*e2))*(.87+.23*cloud);
 color+=vec3(.79,.25,.068)*exp(-abs(h-.0018)*1167.)*e*cloud*power;
 color+=vec3(.12,.185,.32)*exp(-d*9.4)*s*(.19+e)*power*(.34+.62*graincloud);
 color+=vec3(.16,.08,.028)*e*exp(-d*13.)*power;
 // Very faint light scattered back over the unlit side, near silhouette only.
 if(h<0.){
  float r=pow(max(0.,1.-length(dv)/rad),.43);
  float f=fog(vec2(theta*22.,r*35.)+vec2(14.,23.)+.15*u);
  color+=vec3(.074,.111,.158)*(exp(h*15.)*.58+.015)*sq(f)*(.1+.91*light);
  color+=vec3(.0029,.004,.0066)*(.40+.72*graincloud);
 }
 // Partial occlusion of a small stellar disc, bloom and prism response.
 float altitude=end?-.0045+.0040*sin(3.14159*u):.0024-.0194*smoothstep(.378,.80,u);
 vec2 q=p-(c+vec2(sin(angle),-cos(angle))*(rad+altitude));
 float solar=smoothstep(-.0054,.0043,altitude);
 float fstar=end?.2+.68*bell((u-.28)/.157):.17+1.33*bell((u-.421)/.142);
 float core=1.-smoothstep(.0036,.00432,length(q));
 color+=vec3(2.,1.82,1.63)*core*s*fstar;
 color+=glow(q,.013)*(solar*1.77+.21)*fstar;
 color+=glow(vec2(dist,h*2.2),.036)*(.26+.46*solar)*fstar;
 color+=vec3(.24,.29,.38)*bell(q.y*970.)*exp(-abs(q.x)*6.)*sqrt(solar)*fstar;
 color+=vec3(.061,.102,.183)*bell(q.y*125.)*exp(-abs(q.x)*2.3)*solar*fstar;
 vec2 ghost=(p+(.374*vec2(1.36,1.))*(p-q));
 color+=vec3(.067,.042,.055)*exp(-length(ghost)*9.)*solar*fstar*.38;
 float vin=1.-.33*dot(p,p);
 color*=vin*(1.-.11*closing);
 // Soft roll-off for positive film. Leave headroom for the letters.
 return mix(color, .605+.4*(1.-exp(-max(color-.605,0.)*2.5)),step(vec3(.605),color));
}
void main(){
 vec2 uv=gl_FragCoord.xy/vec2(3840.,2160.);
 vec3 color=shade(uv);
 // Each channel is an independent, native-resolution type pass.
 vec2 t=(gl_FragCoord.xy-vec2(1920.,1080.));
 float z=1.+turns.x;
 vec2 coord=(t/z+vec2(0.,turns.y))/texsize+.5;
 if(all(greaterThan(coord,vec2(0.)))&&all(lessThan(coord,vec2(1.)))) {
  vec4 a=texture(lettering,coord);
  float a1=min(1.,dot(a.xy,levels.xy));
  float a2=min(1.,dot(a.zw,levels.zw));
  float pr=clamp(.57+.69*(uv.x-.34)-.3*uv.y,0.,1.);
  float polished=sq(max(0.,.99-abs(uv.x-turns.z)*2.6));
  vec3 pearl=mix(vec3(.905,.842,.743),vec3(.784,.87,.946),pr)+vec3(.066,.056,.043)*polished;
  color=mix(color,pearl,a1);
  color=mix(color,mix(vec3(.80,.687,.524),vec3(.70,.747,.775),pr)*1.07,a2);
 }
 float fade=smoothstep(0.,closing>.5?1.42:.83,time)*(1.-smoothstep(seconds-(closing>.5?1.48:1.08),seconds-.13,time));
 float noise=(hsh(gl_FragCoord.xy+vec2(3.118,18.7)*frame)+hsh(gl_FragCoord.yx+frame*.23)-1.);
 color+=noise*(.00249+min(.006,.008*dot(color,vec3(.3,.6,.1))));
 frag=vec4(clamp(color*fade,0.,1.),1.);
}