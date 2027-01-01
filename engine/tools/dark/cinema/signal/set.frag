#version 430
layout(location=0) out vec4 colorDOF;
in vec3 P,N,C;
in vec2 U;
in vec4 M;
in vec3 L,D;
in float B;
uniform sampler2D screen;
uniform sampler2D paint;
uniform sampler2D shop;
uniform sampler2D patina;
uniform sampler2D room;
uniform vec3 eye;
uniform vec3 forwardAxis;
uniform float elapsed;
uniform int scene;
uniform float instant;
uniform vec2 size;
const vec3 cold=vec3(.44,.79,1.0),honey=vec3(1.0,.60,.265);
const float PI=3.14159265;
float sq(float x){return x*x;}
float gauss(float x){return exp(-x*x);}
float sat(float x){return clamp(x,0.,1.);}
float hash(vec2 p){
    vec3 p3=fract(vec3(p.xyx)*.1031);
    p3+=dot(p3,p3.yzx+33.33);
    return fract((p3.x+p3.y)*p3.z);
}
vec3 softbox(vec3 n,vec3 v,vec3 l,vec3 diffuse,vec3 spec,float r,float rad){
    float nv=clamp(dot(n,v),.001,1.),nl=sat(dot(n,l));
    vec3 h=normalize(v+l);
    float nm=sat(dot(n,h)),vh=sat(dot(v,h));
    float a=max(.003,sq(sq(r))+sq(rad));
    vec3 F=spec+(1.-spec)*pow(1.-vh,5.);
    float Dd=a/max(.000001,PI*sq(1.+(a-1.)*nm*nm));
    float V=.5/max(.002,nl*sqrt(sq(nv)*(1.-a)+a)+nv*sqrt(sq(nl)*(1.-a)+a));
    return nl*(diffuse+F*Dd*V);
}
float strip(vec2 p,vec2 centre,vec2 extent,float edge){
    vec2 d=abs(p-centre)-extent;
    return 1.-smoothstep(-edge,edge,max(d.x,d.y));
}
vec3 reflected(vec3 ray,vec3 p,float sm,float scale){
    vec3 d=p/scale+ray*(1.24-p.z/scale)/max(.1,ray.z);
    vec2 q=d.xy;
    float closed=strip(q,vec2(.381,.23),vec2(.017,.381),.067+sm);
    float window=strip(q,vec2(-.52,.182),vec2(.24,.77),.065+sm);
    float z=strip(q,vec2(-.58,.18),vec2(.008,.74),.026+sm);
    float f=strip(q,vec2(-.38,.356),vec2(.061,.115),.06+sm);
    vec3 s=cold*(closed*.31+.077*window+.098*z+.035*f);
    float bloom=strip(q,vec2(-.53,.489),vec2(.44,.014),.049+sm);
    float g=0.;
    for(int i=0;i<3;i++){
        float k=float(i);
        float x=.109+k*.45;
        g+=strip(q,vec2(x,.3+.05*k),vec2(.175,.009),.017+sm);
    }
    s+=cold*(bloom*.98+g*.381);
    float u=strip(q,vec2(.47,-.238),vec2(.11,.008),.021+sm);
    return s+honey*(.112*u+gauss(length((q-vec2(.57,-.13))*vec2(7.,4.)))*.089);
}
vec3 plate(vec2 uv,vec3 n,vec3 view,int kind,float dirt,float streak){
    vec2 panel=vec2(textureSize(screen,0));
    vec3 phosphor=texture(screen,uv,-.28).rgb;
    vec2 pixel=uv*panel;
    float moire=1.-smoothstep(.17,.62,max(fwidth(pixel.x),fwidth(pixel.y)));
    float cell=.88+.12*smoothstep(.1,.37,abs(fract(pixel.y)-.5));
    vec3 mask=vec3(.96)+.04*sin(6.283*pixel.x+vec3(0.,2.1,4.2));
    vec2 a=min(uv,1.-uv)*vec2(panel.x/panel.y,1.);
    float edge=1.-smoothstep(-.0008,.041,min(a.x,a.y));
    float border=1.-smoothstep(-.0007,.0037,min(a.x,a.y));
    vec3 em=pow(phosphor,vec3(2.17))*mix(vec3(1.),cell*mask,moire);
    float f=sat(dot(n,view));
    float m=pow(1.-f,4.);
    vec3 glass=vec3(.0016,.0028,.0027)*(1.+edge*.86);
    float scale=kind==4?14.4:1.;
    vec3 ray=reflect(-view,n);
    vec3 glare=reflected(ray,P,.002+.012*dirt,scale);
    vec3 veiling=glare*(.024+.5*m)*(1.+1.6*dirt);
    float response=.985-.057*edge-.025*dirt-.021*streak;
    if(kind==4){
        vec2 seam=abs(fract(uv*vec2(10.,5.))-.5);
        vec2 pitch=fwidth(uv*vec2(10.,5.));
        float gap=max(smoothstep(.499-pitch.x,.501+pitch.x,seam.x),smoothstep(.499-pitch.y,.501+pitch.y,seam.y));
        response*=.996-.123*gap;
    }
    vec3 result=(em*response+glass)*(1.-.67*border)+veiling;
    vec3 ghost=texture(screen,uv+vec2(.0007,-.0004)).rgb;
    return result+.029*ghost*ghost;
}
vec3 material(vec3 n,vec3 v,vec3 rgb,float rough,float metal,float dirt,float relief){
    vec3 result=vec3(0.);
    vec3 b=mix(.042*vec3(1.),rgb,metal);
    float r=clamp(rough+.25*(dirt-.25),.13,.97);
    vec3 a=rgb*(1.-metal);
    vec3 p=scene==1?P/14.4:P;
    vec3 L0=vec3(-.48,.48,.36)-p,L1=vec3(.62,.091,.18)-p;
    vec3 h=vec3(.011,.025,.031);
    if(scene==1){
        h+=cold*(.031+.14*max(0.,n.y))*(1.-smoothstep(.078,.241,p.z));
        result+=softbox(n,v,normalize(vec3(-.33,.91,.33)),a,b,r,.085)*vec3(.14,.223,.25);
        result+=softbox(n,v,normalize(vec3(.5,.45,-.74)),a,b,r,.075)*vec3(.202,.39,.41);
        float roof=smoothstep(-.21,.23,p.y)*(.31+.3*cos(61.*p.x));
        result+=softbox(n,v,normalize(vec3(0,.254,.04)-p),a,b,r,.116)*cold*roof*.41;
        result+=softbox(n,v,normalize(vec3(.49,.041,.072)-p),a,b,r,.077)*honey*.49;
    }else{
        result+=softbox(n,v,normalize(L0),a,b,r,.15)*cold*(.114/(.2+dot(L0,L0)));
        result+=softbox(n,v,normalize(L1),a,b,r,.046)*honey*(.068/(.48+dot(L1,L1)));
        result+=softbox(n,v,normalize(vec3(-.65,.41,-.91)),a,b,r,.097)*cold*.41;
        result+=softbox(n,v,normalize(vec3(-.1,.81,-.13)),a,b,r,.089)*vec3(.151,.238,.265);
        float spill=exp(-7.*max(0.,abs(p.x)-.35)-9.*max(0.,abs(p.y)-.19)-5.*abs(p.z-.08));
        float lam=.088+.37*sat(dot(n,normalize(-p+.098*vec3(0.,0.,1.))));
        h+=vec3(.259,.791,.765)*spill*lam;
        float lamp=exp(-12.*length(p-vec3(.49,.286,.026)));
        h+=lamp*honey*(.21+.07*cos(elapsed*2.));
    }
    float f=pow(1.-sat(dot(n,v)),4.);
    vec3 refl=reflected(reflect(-v,n),p,.22*rough,1.);
    return (result+rgb*h+refl*(.35*f+b*(1.-rough)*.53))*(.844+.314*relief);
}
#ifdef WINDOW
#include "window.glsl"
#endif
void main(){
    vec3 view=normalize(eye-P);
    vec3 n=normalize(N);
    if(dot(n,view)<-.0001)n=-n;
    vec2 uv=U;
    int kind=int(M.x+.25);
    vec3 rel=P*(scene==1?.104:1.);
    vec2 co=vec2(dot(rel,vec3(1.12,.05,.451)),dot(rel,vec3(.12,-1.81,.831)));
    vec4 detail=texture(patina,co*1.831);
    vec3 dirt=texture(shop,co*.935).rgb;
    float streak=texture(room,co*1.391).r;
    float dust=clamp((dirt.g-.26)*1.15+detail.r*.58+.128*detail.b,.0,1.);
    vec3 value=pow(C,vec3(2.2));
    vec3 light=vec3(0.);
    if(kind==1||kind==4){
        light=plate(uv,n,view,kind,dust,streak);
    }else if(kind==2){
        float pulse=1.;
        if(M.w>.3&&M.w<1.55&&P.z<.1&&scene==0){
            pulse=1.-.63*step(.82,fract(elapsed*.925+P.x*.311));
        }
        light=value*M.w*pulse+.064*value+.076*value*sat(n.y);
    }else if(kind==5){
        vec2 p=uv;
        float page=floor((P.x-.391)*.694+11.)+floor(P.z+.5)*9.;
        float u=hash(vec2(page,.218));
        vec3 s=texture(screen,p*vec2(.37,.67)+vec2(.47,.27)*u,1.).rgb;
        float sweep=fract(p.x*.978+.115*elapsed+u);
        float trace=gauss((p.y-.366-.054*sin(48.*p.x+u*11.)-.14*gauss((sweep-.572)*93.))*81.);
        float rows=step(.84,fract(p.y*23.))*step(.16,hash(vec2(floor(p.y*23.),page)));
        float text=step(.36,hash(vec2(floor(p.y*23.)+page,floor(p.x*68.))));
        vec3 bar=vec3(.067,.293,.251)*rows*text;
        vec3 energy=vec3(.06,.71,.653)*trace;
        if(u<.32)s=.314*s+bar+vec3(.16,.26,.31);
        else if(u<.72)s=.17*s+.076+energy+bar*.41;
        light=s*s*C*M.w+vec3(.001,.0034,.005);
    }
#ifdef WINDOW
    else if(kind==8){
        light=windowGlass(view,P,U);
    }
#endif
    else{
        if(kind==3||kind==7){
            vec4 pigment=texture(paint,uv);
            if(pigment.a<.1)discard;
            value=mix(vec3(.06),pigment.rgb*pigment.rgb,pigment.a);
        }
        vec3 faceD=(1.-abs(L))*D;
        if(B>0.){
            vec3 weight=1.-smoothstep(vec3(.0),vec3(B),faceD);
            n=normalize(mix(n,normalize(sign(L)*weight),.91));
        }
        float sw=scene==1?.61:1.;
        vec2 d=vec2(.00098,.0);
        float dx=texture(shop,co*.935+d.xy).g-dirt.g;
        float dy=texture(shop,co*.935+d.yx).g-dirt.g;
        n=normalize(n+vec3(dx,-dy,-dx)*sw*.25);
        float stain=1.06-.276*dust-.103*streak+.14*(detail.b-.44);
        float chips=smoothstep(.56,.83,detail.g+.23*dirt.r)*smoothstep(.12,.79,dirt.r);
        value=value*stain+chips*vec3(.028,.020,.015);
        light=material(n,view,value,M.y,M.z,dust,dirt.g);
        if(kind==6){
            float glaze=smoothstep(.34,.84,detail.r);
            light+=vec3(.043,.038,.032)*glaze*.15;
        }
        if(kind==9)light+=vec3(.0005,.001,.001);
    }
    if(scene==1) {
        light+=cold*.00045*sat(1.-P.z*.13);
        if(kind!=4&&kind!=2){
            vec3 hit=vec3(0.);
            for (int i=0;i<4;i++){
                vec2 h=vec2(.94+float(i)*1.525,2.722);
                float d=length(vec3(max(.0,abs(abs(P.x)-h.x)-.53),P.y-h.y,P.z-.49));
                float gap=length(vec3(abs(P.x)-5.88,abs(P.y+.16)-1.73,P.z-.605));
                hit+=cold*(.115+.18*float(i==2))*.09/(.027+d*d);
                hit+=honey*.023/(.048+gap*gap);
            }
            light+=hit*value*sat(.14+abs(n.z));
            float occlusion=smoothstep(5.53,6.06,abs(P.x))*(1.-smoothstep(.53,.87,P.z));
            light*=.72+.28*occlusion;
        }
        light+=cold*(.0045*gauss((P.y-2.5)*2.41)*sat(1.-P.z*.37));
    } else if(scene==0){
        float key=gauss(dot(vec2(.58,1.),P.xy)-.33);
        if(kind!=1&&kind!=2){
            light*=1.26;
            if(P.y<-.319)light*=.4+.6*smoothstep(.01,.232,P.z);
            light+=value*cold*(.14+.252*sat(n.y))*key*max(0.,P.y*3.+.24);
            light+=value*honey*.34*exp(-11.*distance(P,vec3(.389,.24,.036)));
        }
        light+=vec3(.0026,.0078,.011)*exp(-2.94*distance(P,vec3(-.412,.261,.016)));
        light+=honey*.014*exp(-6.71*distance(P,vec3(.409,.313,.034)));
    }
#ifdef WINDOW
    if(kind!=8){
        vec3 local=daylight*inertial;
        float s=sat(dot(n,normalize(vec3(local.xy,-local.z))));
        float dist=length(P.xy);
        vec2 q=P.xy/(dist+.0001);
        float band=exp(-abs(dist-.186)*104.)*max(.0,dot(q,normalize(-local.xy)));
        light*=.359*vec3(.79,.935,1.06);
        light+=vec3(1.,.546,.212)*value*(band*3.9+.071*s);
        if(kind==7)light*=.66;
    }
#endif
    colorDOF=vec4(max(light,vec3(0.)),dot(P-eye,forwardAxis));
}
