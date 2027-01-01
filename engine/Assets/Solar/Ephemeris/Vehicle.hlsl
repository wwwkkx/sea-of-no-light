#ifndef SOL_ASTRO_HULL
#define SOL_ASTRO_HULL

float4 _AstroView[22];
Texture2D<float> _AstroShadow;

struct VehicleVertex
{
    float3 p:POSITION;
    float3 n:NORMAL;
    float4 style:TEXCOORD0;
    float4 shaft:TEXCOORD1;
};
struct VehicleVary
{
    float4 pos:SV_POSITION;
    float4 style:TEXCOORD0;
    float3 hull:TEXCOORD1;
    float3 normal:TEXCOORD2;
    float3 now:TEXCOORD3;
    float3 old:TEXCOORD4;
};

// In every generation of the solar blankets the root is a real joint.
// The same transform drives the depth pass and both motion-vector samples.
float3 AstroBearing(float3 p,float3 sun,float4 shaft)
{
    if(shaft.w<.5)return p;
    float2 d=sun.yz;
    float m=dot(d,d);
    d=m>1.e-10?d*rsqrt(m):float2(1,0);
    float2 delta=p.yz-shaft.yz;
    p.yz=shaft.yz+float2(dot(delta,float2(d.x,-d.y)),dot(delta,d.yx));
    return p;
}
float3 AstroLightFrame(float3 p)
{
    float3 q=float3(dot(p,_AstroView[16].xyz),dot(p,_AstroView[17].xyz),-dot(p,_AstroView[7].xyz));
    return .5+q*_AstroView[16].w;
}
float4 AstroOccluder(VehicleVertex v):SV_POSITION
{
    float3 p=AstroBearing(v.p,_AstroView[7].xyz,v.shaft);
    float3 q=AstroLightFrame(p);
    return float4(q.xy*float2(2,-2)+float2(-1,1),q.z,1);
}
float AstroShadowDepth(float4 pos:SV_POSITION):SV_Target
{
    return pos.z;
}
VehicleVary AstroHull(VehicleVertex v)
{
    VehicleVary o;
    o.hull=AstroBearing(v.p,_AstroView[7].xyz,v.shaft);
    o.normal=AstroBearing(v.n,_AstroView[7].xyz,float4(0,0,0,v.shaft.w));
    o.style=v.style;
    float3 a=o.hull-_AstroView[6].xyz;
    float3 b=AstroBearing(v.p,_AstroView[15].xyz,v.shaft)-_AstroView[14].xyz;
    o.now=float3(dot(a,_AstroView[3].xyz),dot(a,_AstroView[4].xyz),dot(a,_AstroView[5].xyz));
    o.old=float3(dot(b,_AstroView[11].xyz),dot(b,_AstroView[12].xyz),dot(b,_AstroView[13].xyz));
    float2 xy=o.now.xy/float2(_AstroView[0].w,_AstroView[1].w)-2*SolJitter*SolInv*o.now.z;
    o.pos=float4(xy.x,-xy.y,.1*(400-o.now.z)/399.9,o.now.z);
    return o;
}

float AstroVisibility(float3 p,float cosine)
{
    uint w,h;
    _AstroShadow.GetDimensions(w,h);
    if(w<2u)return 1;
    float3 q=AstroLightFrame(p);
    float2 texel=q.xy*float2(w,h)-.5;
    int2 centre=(int2)floor(texel);
    float2 delta=frac(texel);
    float z=q.z-(.91+1.45*(1-cosine))/w;
    float sum=0;
    [unroll] for(int i=0;i<=1;i++){
        [unroll] for(int j=0;j<=1;j++){
            float sampleZ=_AstroShadow.Load(int3(centre+int2(i,j),0));
            float weight=(i==0?1-delta.x:delta.x)*(j==0?1-delta.y:delta.y);
            sum+=step(z,sampleZ)*weight;
        }
    }
    return sum;
}
float2 AstroSeam(float2 uv,float2 width,float size)
{
    float2 p=abs(frac(uv+.5)-.5);
    float2 w=max(.0001,width*.64);
    float2 trace=1-smoothstep(size-w,size+w,p);
    return trace*(1-smoothstep(.195,1.24,width));
}

// The aluminised membranes have almost no diffuse component. Model the
// stressed sheet by angular changes of its surface normal, not by stamping
// grey noise into the film colour. A broad reflected strip and a narrower
// grazing lobe travel with the camera. The lowest two hot faces are doped.
float3 AstroFilm(float3 p,float3 n,float3 look,float2 uv,float2 footprint,float layer)
{
    float u=uv.x,v=uv.y;
    float angle=atan2(p.x,p.z+1.51);
    float3 radial=normalize(float3(p.x,0,p.z+1.51));
    float3 across=cross(radial,float3(0,1,0));
    float seam=min(u,1-u);
    float strain=exp2(-17.*seam)+.37*exp2(-14.*(1-v));
    float2 load=float2(u+.021*sin(9.*v+angle),v+.069*sin(5.*u));
    float2 outline=AstroSeam(load*float2(9,4),footprint*float2(9,4),.0047);
    float ripstop=outline.x+.36*outline.y;
    float wide=sin(19.41*u+1.33*v+.72*angle)+.451*sin(39.12*u-2.03*v);
    float fold=sin(113.62*load.x+6.284*v)*saturate(1-19*footprint.x);
    float hem=SolFall(.001,.009+footprint.x,seam)+smoothstep(.989,1,v);
    float rumple=.0162*wide+.0083*fold+.011*(ripstop-.12);
    n=normalize(n+across*(rumple*(1+2.1*strain))+
        radial*(.016*sin(12.74*v+3.11*angle)+.022*strain-.008*fold));
    float3 view=reflect(-look,n);
    float edge=pow(1-saturate(dot(n,look)),3.2);
    float h=abs(view.y);
    float lobe=exp2(-8.14*abs(h-.281-.131*view.x-.044*view.z));
    float flash=exp2(-91.2*abs(h-.208+.123*view.z+.038*view.x));
    float band=exp2(-27.1*abs(h-.398-.201*view.x));
    float reflection=.32+.68*saturate(.5-.47*view.x+.27*view.z);
    float silver=.069+.368*lobe*reflection+.931*flash+.223*band+.178*edge;
    float surface=saturate(layer);
    float shadow=lerp(.364,1.,smoothstep(.57,.984,surface));
    float3 cold=silver*float3(.738,.854,1.07)*shadow;
    float3 hot=silver*float3(1.023,.509,.667)+float3(.251,.106,.143);
    // A reflection intersects the primary only in front of its face.
    float z=-2.071-p.z;
    float t=z/(abs(view.z)>.0001?view.z:.0001);
    float2 aperture=p.xy+t*view.xy-float2(0,3.724);
    float primary=t>0 && z<0?SolFall(2.651,3.37,length(aperture)):0;
    cold=lerp(cold,float3(.497,.262,.053)*(.52+lobe),primary*.61);
    float3 film=n.y>0?cold:lerp(hot,cold,smoothstep(.15,.65,surface));
    float darken=.612+.388*smoothstep(.11,.41,v);
    float activeLayer=n.y>0?surface:1-surface;
    float rib=1-.294*hem-.143*ripstop;
    return film*darken*rib+(.119*hem+.086*strain*flash)*(.33+activeLayer);
}

// The large ISS wing contains two 41-string blankets. A string carries
// 400 cells. Retain bus bars and string boundaries after individual cell
// lines have dropped below the sensor footprint.
float3 AstroCells(int m,float2 uv,float2 width,float sections,float3 h,float3 n,
                  float face,float incidence,float3 refl,out float rough)
{
    bool amber=m==9;
    bool rolled=m==11;
    float rows=amber?41.:rolled?23.:max(2,sections)*3.;
    float across=amber?50.:rolled?48.:sections>=8?24.:18.;
    float2 array=float2(across,rows*8.);
    float2 element=AstroSeam(uv*array,width*array,.0175);
    float contact=max(element.x,element.y);
    float2 panels=float2(amber?2.:rolled?3.:2.,rows);
    float2 ribs=AstroSeam(uv*panels,width*panels,.012);
    float2 panels2=float2(amber?5.:rolled?6.:4.,max(1.,round(sections)));
    float2 straps=AstroSeam(uv*panels2,width*panels2,.009);
    float2 cell=abs(frac(uv*array)-.5);
    float chamfer=smoothstep(.877,.968,cell.x+cell.y)*(1-smoothstep(.071,.69,max(width.x*array.x,width.y*array.y)));
    float seam=max(max(straps.x*.91,straps.y*.78),max(ribs.y,ribs.x*.68));
    float column=floor(uv.x*panels2.x);
    float row=floor(uv.y*panels.y);
    float strut=sin(column*9.491+row*13.116);
    strut*=1-smoothstep(.21,.98,panels.y*width.y);
    float tilt=.524+.316*strut+.127*sin(uv.y*27.83+column);
    float shift=saturate(.42+.371*sin(10.46*face+2.719*tilt)+.21*tilt);
    float3 cyan=float3(.006,.027,.078);
    float3 violet=float3(.018,.019,.059);
    float3 cells=lerp(violet,cyan,shift);
    float3 copper=float3(.699,.299,.078);
    float3 tin=float3(.536,.614,.742);
    float3 metal=amber?lerp(tin,copper,.694):lerp(tin,copper,.114);
    if(amber){
        float3 cover=lerp(float3(.054,.021,.012),float3(.193,.061,.014),tilt);
        cells=lerp(cells,cover,.41+.24*shift+.194*(1-incidence));
    }else if(rolled)cells*=float3(.61,.61,.732);
    else cells*=float3(.944,1.48,1.916);
    float2 fine=AstroSeam(uv*float2(across*3,rows*8.),width*float2(across*3,rows*8.),.013);
    cells*=.872+.199*tilt;
    cells=lerp(cells,metal,saturate(.38*contact+.178*fine.x+.372*chamfer));
    cells=lerp(cells,metal,.83*seam);
    float3 panelNormal=normalize(n+float3(.013*strut,.003,.014*(tilt-.5)));
    float sheen=pow(saturate(dot(panelNormal,h)),92.);
    float grazing=pow(1-face,3.12);
    float skylight=smoothstep(.018,.439,dot(refl,_AstroView[18].xyz));
    cells+=float3(.069,.154,.269)*(grazing*skylight+.12*sheen)*(.913+.108*strut);
    rough=lerp(.138+.079*tilt,.347,seam);
    return cells;
}

float3 AstroHardware(VehicleVary i,float2 width,float footprint)
{
    float3 n=normalize(i.normal);
    float3 solar=_AstroView[7].xyz;
    float3 look=normalize(_AstroView[6].xyz-i.hull);
    n*=dot(n,look)<0?-1:1;
    float3 refl=reflect(-look,n);
    float3 h=normalize(look+solar+float3(1.e-6,0,0));
    float face=saturate(dot(n,look));
    float incidence=saturate(dot(n,solar));
    float3 p=i.hull;
    float2 uv=i.style.xy;
    int m=(int)(i.style.z+.5);
    bool cells=m>=9 && m<=11;
    float noise=SolNoise(14.39*p+.13);
    float fold=SolNoise(7.31*p+.031)+.19*SolNoise(34.2*p);
    float foil=saturate((.162-footprint)*6.7);
    float3 colour=float3(.847,.828,.79);
    float metal=.12;
    float rough=.461;
    float3 emission=0;

    if(m==0 || m==8 || m==12 || m==16){
        float2 grid=m==12?float2(4,8):m==16?float2(12,3):m==8?float2(8,2):float2(12,4);
        float2 fine=uv*grid;
        float2 seam=AstroSeam(fine,width*grid,.017);
        float2 seat=AstroSeam(fine,.9*width*grid,.041);
        float joint=max(seam.x,seam.y);
        float bevel=max(seat.x,seat.y);
        float variation=frac(sin(dot(floor(fine),float2(2.17,12.93)))*18.13)-.5;
        float focus=1-smoothstep(.12,.831,max(width.x*grid.x,width.y*grid.y));
        float2 local=abs(frac(fine+.5)-.5);
        float hardware=(1-smoothstep(.022,.061+width.x,length(local)))*focus;
        float offset=.067*variation*focus+.044*bevel-.451*joint-.21*hardware;
        float wool=foil*(.12*(fold-.495)+.06*(noise-.5));
        colour=float3(.813,.814,.802)*(1+offset+wool);
        metal=.143+.46*joint;
        rough=.464-.143*bevel+.031*variation;
        if(m==8)colour*=1.064;
        if(m==16){
            colour*=.89+.94*wool;
            metal=.237;
            rough=.408+.105*(noise-.51);
        }
        if(m==12){
            float slit=AstroSeam(float2(uv.x*83.,0),float2(width.x*83.,1.),.071).x;
            colour*=float3(.829,.903,.981)*(.882-.171*slit);
            metal=.312;rough=.337;
        }
    }else if(m==1 || m==2 || m==3){
        colour=m==2?float3(.126,.144,.161):float3(.732,.769,.806);
        rough=m==3?.329:m==2?.381:.263;
        metal=m==2?.64:.782;
        if(m==3){
            float2 quilt=AstroSeam(uv*float2(12,4),width*float2(12,4),.021);
            float corrugation=sin(63.77*uv.x+2.83*fold+1.55*sin(uv.y*7.4));
            float wrinkle=.463*(fold-.571)+.092*(noise-.5)+.112*corrugation;
            float stripe=1-.394*max(quilt.x,quilt.y);
            colour*=stripe*(.973+wrinkle*foil);
            rough=clamp(.241+.129*wrinkle,.138,.354);
            float3 bend=float3(corrugation*.047,wrinkle*.128,(noise-.486)*.18);
            n=normalize(n+foil*bend);
            incidence=saturate(dot(n,solar));
            refl=reflect(-look,n);
        }
    }else if(m==4 || m==5 || m==15 || m==20){
        colour=m==4?float3(.81,.29,.081):m==20?float3(.512,.123,.024):float3(.948,.554,.089);
        if(m==5 || m==20)colour*=.848+foil*(.922*fold-.382);
        rough=m==15?.259:.358;
        metal=.664;
    }else if(m==6 || m==7 || m==21){
        colour=m==6?float3(.162,.187,.142):m==7?float3(.093,.098,.108):float3(.008,.011,.015);
        metal=m==7?.452:.148;
    }else if(cells){
        colour=AstroCells(m,uv,width,i.style.w,h,n,face,incidence,refl,rough);
        metal=.526;
    }else if(m==13){
        colour=float3(.013,.045,.068);
        metal=.693;rough=.113;
    }else if(m==14){
        colour=float3(1.,.566,.095);
        // Reflected exposure of the cold side. Include the curvature
        // inside each segment so highlights travel across the gold as
        // the camera orbits, rather than lighting each hexagon flat.
        float3 curved=n;
        float3 reflected=reflect(-look,curved);
        float2 image=reflected.xy/max(.18,abs(reflected.z));
        float lip=image.y-.078*image.x+.035*image.x*image.x;
        float shield=smoothstep(-.072,.071,-.14-lip);
        float crest=exp2(-8.1*abs(lip+.412+.24*image.x));
        float foldLine=exp2(-56.*abs(lip+.411-.24*image.x));
        float bevel=max(abs(uv.x-.5),dot(abs(uv-.5),float2(.5,.866)));
        float edge=1-.45*smoothstep(.427,.436,bevel);
        float2 centre=p.xy-(uv-.5)*1.499;
        float segment=.91+.094*sin(dot(centre,float2(7.15,3.41)));
        float level=(.114+.43*shield+1.321*crest+.322*foldLine)*segment;
        emission=colour*edge*level*float3(1.,.794+.29*crest,.672+.919*crest);
        metal=.966;rough=.127;
    }else if(m==17)colour=float3(.042,.137,.406);
    else if(m==18)colour=float3(.579,.049,.019);
    else if(m==19)emission=float3(1.21,.531,.223);

    float joint=AstroVisibility(p,incidence);
    float direct=joint*_AstroView[7].w;
    float3 white=float3(1.,.953,.883);
    float3 environment=float3(.371,.614,1.);
    float3 down=_AstroView[18].xyz;
    float earth=_AstroView[18].w;
    float limb=dot(down,refl);
    float skySpec=smoothstep(.286,.429,limb)*earth;
    float atmospheric=exp2(-29.81*abs(limb-.348))*earth;
    float bounce=(.071+.76*saturate(.22+.78*dot(n,down)))*earth;
    float glancing=pow(1-face,5);
    float3 f0=lerp(.041,colour,metal);
    float3 fresnel=f0+(1-f0)*glancing;
    float a=max(.016,rough*rough);
    float nh=saturate(dot(n,h));
    float lobe=a/max(.00016,nh*nh*(a*a-1)+1);
    float normalizer=rcp(.55+2.97*max(face,incidence));
    float3 spec=fresnel*(min(26.1,lobe*lobe)*normalizer);
    float3 ambient=.012+environment*(.353*bounce);
    // Rough surfaces also catch off-axis light from the adjacent white
    // structure. Full eclipse suppresses both this and direct sunlight.
    ambient+=float3(.039,.041,.049)*_AstroView[7].w*(.63+.43*incidence);
    float3 diffuse=colour*(1-.608*metal);
    float3 rgb=ambient*colour+direct*incidence*white*(1.73*diffuse+1.47*spec);
    float3 ocean=float3(.187,.327,.576);
    float3 clouds=float3(.73,.839,.964);
    float atmosphere=.33+.17*sin(8*refl.z+15*refl.x);
    float3 terrestrial=lerp(ocean,clouds,atmosphere);
    rgb+=fresnel*(.013+.579*terrestrial*skySpec+
        float3(.107,.41,.74)*atmospheric*(.954-rough));
    if(_AstroView[4].w==3 && m!=14){
        // Compression of the deep shadows on the instrument side of
        // Webb. Keep the solar vector below the actual five-layer shade.
        float edge=pow(1-face,2.67);
        float3 reflectedFill=float3(.162,.203,.264);
        float3 glint=float3(.781,.816,.902);
        float beam=pow(saturate(dot(refl,normalize(float3(.216,.72,.423)))),8);
        float fill=.51+.78*saturate(.56*n.y+.76*n.z+.289);
        rgb+=colour*(fill*reflectedFill)+fresnel*glint*(.218*edge+.44*beam);
    }
    rgb+=emission;
    return max(0,rgb)*(cells?1:i.style.w);
}

float3 AstroFinish(VehicleVary i)
{
    int material=(int)(i.style.z+.5);
    float2 width=fwidth(i.style.xy);
    float footprint=max(.0001,length(fwidth(i.hull)));
    float3 result=0;
    [branch] if(material==22){
        float3 n=normalize(i.normal);
        float3 look=normalize(_AstroView[6].xyz-i.hull);
        n*=dot(n,look)<0?-1:1;
        result=AstroFilm(i.hull,n,look,i.style.xy,width,2*i.style.w-1);
    }else result=AstroHardware(i,width,footprint);
    return result;
}

#endif
