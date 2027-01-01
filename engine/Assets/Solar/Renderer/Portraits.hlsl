#ifndef WS_PORTRAITS
#define WS_PORTRAITS

// The orbital portraits use a continuous sphere domain. Longitude is used
// only for equatorial bands or spots with zero support near either pole.
float3 SolAxis(int body) {
    if(body==5)return normalize(float3(.32,.55,.83));
    if(body==6)return normalize(float3(.86,.25,-.47));
    if(body==7)return normalize(float3(-.28,.52,.81));
    return normalize(float3(.042,.406,.914));
}
float3 SolEquator(float3 n,int body) {
    float3 north=SolAxis(body);
    float3 east=normalize(cross(float3(0,1,0),north));
    return float3(dot(n,east),dot(n,north),-dot(n,cross(north,east)));
}
float4 SolWeather(float3 p,float3 normal,float level) {
    float3 weights=normal*normal;
    weights*=weights;
    weights/=max(.001,weights.x+weights.y+weights.z);
    // The atlas has a cyclic noise field. Only the G, B and A channels are
    // valid under an unbounded local projection of the weather.
    return weights.x*_SolAtlas.SampleLevel(sol_linear_repeat_sampler,p.yz,level)
          +weights.y*_SolAtlas.SampleLevel(sol_linear_repeat_sampler,p.zx,level)
          +weights.z*_SolAtlas.SampleLevel(sol_linear_repeat_sampler,p.xy,level);
}

// A bowl with an elevated rim. Spherical sampling of a sparse 3D lattice
// avoids the cross-shaped seam of an unwrapped crater map.
void SolCrater(float3 n,float scale,float offset,float weight,
               inout float3 slope,inout float tone) {
    float3 p=n*scale+offset;
    float3 cell=floor(p);
    float3 jitter=float3(SolHash3(cell),SolHash3(cell+93.14),SolHash3(cell-24.23))-.5;
    float3 v=frac(p)-.5-jitter*.272;
    float size=.19+.105*SolHash3(cell+69.41);
    float d=length(v)/size;
    float ring=exp2(-63*SolSquare(d-.96));
    float floorV=SolFall(.63,1.01,d);
    float lip=smoothstep(.25,.92,d)*SolFall(.90,1.01,d);
    float peak=SolFall(.02,.29,d);
    float3 normal=normalize(v+float3(0.00001,0,0));
    slope+=weight*(normal-n*dot(n,normal))*(.53*lip-.28*ring-.22*peak);
    tone+=weight*(.085*ring-.096*floorV+.12*peak);
}
float3 SolRock(float3 n, float4 m, int id) {
    float3 slope=0;
    float tone=0;
    float4 bed=SolWeather(.48*n+.2,n,1.1);
    SolCrater(n,3.7,11.01,.96,slope,tone);
    SolCrater(n,8.1,41.32,.98,slope,tone);
    SolCrater(n,18.6,7.07,.87,slope,tone);
    SolCrater(n,41.1,38.15,.69,slope,tone);
    SolCrater(n,99.2,12.78,.41,slope,tone);
    float3 litN=normalize(n-slope);
    float l=dot(SolSun,n);
    float roughness=SolNoise(n*155+1);
    float mottled=smoothstep(.22,.72,bed.a*.77+bed.z*.23);
    float3 c=lerp(float3(.108,.096,.089),float3(.43,.39,.34),mottled);
    float key=pow(saturate(dot(SolSun,litN)+.17*(roughness-.5)),.8)*smoothstep(-.17,.08,l);
    return c*max(.06,.87+.54*bed.g+tone)*(.014+1.28*key);
}

// A few relief cues at orbital distances. These are drawn in the same
// sphere coordinates as the dust colours and do not use longitude wraps.
float3 SolMars(float3 n,float3 key,float4 map) {
    float4 rock=SolWeather(.478*n+float3(.12,.25,.39),n,.94);
    float4 wind=SolWeather(float3(.38*n.x,1.32*n.y,.46*n.z)+.12*rock.gba,n,.83);
    float low=.24*map.w+.43*rock.w+.17*map.z+.16*SolNoise(n*11.7);
    float albedo=low+.162*(wind.a-.49)+.074*(wind.g-.45);
    float3 soil=lerp(float3(.138,.049,.028),float3(.77,.256,.077),smoothstep(.26,.69,albedo));
    float dune=smoothstep(.47,.83,albedo+.16*wind.b);
    soil=lerp(soil,float3(.888,.451,.235),dune*.64);
    float3 slope=0;
    float tone=0;
    SolCrater(n,6.7,59.32,.54,slope,tone);
    SolCrater(n,22.3,14.91,.61,slope,tone);
    SolCrater(n,67.6,5.17,.45,slope,tone);
    float channel=n.y+.157+.021*sin(n.x*13)+.032*(rock.g-.5)+.041*(rock.a-.5);
    float basin=SolFall(.22,.53,abs(n.x+.062))*SolFall(-.49,.07,n.z);
    float canyon=SolFall(.001,.035,abs(channel))*basin;
    float branch=abs(channel-.055*sin(5*n.x)-.013);
    canyon=max(canyon,SolFall(.0009,.012,branch)*basin*.69);
    soil*=1-.773*canyon;
    slope+=float3(0,.275,0)*sign(channel)*canyon;
    // Broad dark shield, nested terraced caldera and aprons of pale ejecta.
    float3 center=normalize(float3(-.567,.32,-.749));
    float3 v=n-center;
    float dist=length(v)*8.64+.068*(wind.g-.4);
    float ring=exp2(-748*SolSquare(dist-.151));
    float apron=SolFall(.14,1,dist);
    float pit=SolFall(.099,.143,dist);
    soil*=1-.39*apron+.38*exp2(-14*SolSquare(dist-.89))-.42*pit;
    slope-=normalize(v+float3(.000001,0,0))*((apron-pit)*.281-ring*.623);
    float cap=smoothstep(.951,.992,abs(n.y)+.037*(rock.z-.51)+.016*(wind.a-.5));
    float3 dust=lerp(soil,float3(.94,.78,.63),cap);
    float d=dot(n,key);
    float direct=smoothstep(-.095,.081,d)*saturate(dot(normalize(n-slope),key));
    return dust*(1+tone)*(.018+1.38*direct);
}

float3 SolVenus(float3 n,float l) {
    float3 a=n;
    a.xz=SolTurn(a.xz,.018*SolTime+1.84*a.y*a.y-.142*sin(a.y*4.8));
    float4 macro=SolWeather(.236*a+float3(.38,.51,.22),a,.54);
    float bend=.081*(macro.z-.5)+.039*(macro.w-.5)+.035*sin(8*a.x+4*a.z);
    float3 band=float3(a.x*.6,a.y*1.21+bend,a.z*.58);
    float4 flow=SolWeather(band*.9+.54,a,.76);
    float waves=.5+.5*sin(28*band.y+4*a.z+3*macro.w);
    float vapor=.76*macro.w+.24*flow.b;
    float thickness=saturate(.17+.32*macro.g+.34*vapor+.25*flow.g+.05*waves);
    float3 cloud=lerp(float3(.26,.094,.022),float3(1.06,.755,.316),smoothstep(.3,.74,thickness));
    cloud=lerp(cloud,float3(1.32,1.11,.77),smoothstep(.53,.93,thickness)*.81);
    float haze=saturate(.43*flow.w+.56*macro.g);
    return cloud*(.91+.19*haze)*(.018+1.14*pow(saturate(l),.63));
}

// The Cassini division, narrower gaps and a translucent inner ring are
// shared by the ring intersection shader and its shadow on Saturn.
float SolRingDensity(float r,int body) {
    float domain=smoothstep(1.18,1.25,r)*SolFall(2.276,2.31,r);
    float region=lerp(.235,.94,smoothstep(1.49,1.54,r))*lerp(1,.76,smoothstep(1.96,1.99,r));
    float dust=.86+.064*cos(124*r)+.056*sin(288*r)+.03*cos(542*r)+.049*sin(51*r);
    float gaps=smoothstep(.023,.037,abs(r-1.951))*smoothstep(.003,.014,abs(r-2.213));
    if(body==6)return domain*pow(saturate(.5+.5*sin(r*56+.34*sin(39*r))),6)*.33;
    return saturate(domain*region*dust*gaps);
}
float SolRingShadow(float3 n,int body) {
    float3 pole=SolAxis(body);
    float d=dot(SolSun,pole);
    float t=-dot(n,pole)/(abs(d)<.0001?.0001:d);
    if(t<=0)return 1;
    float r=length(n+SolSun*t);
    float shade=SolRingDensity(r,body);
    return 1-.78*shade*smoothstep(.008,.05,t);
}
float3 SolGiant(float3 normal,float l,int body) {
    float3 n=SolEquator(normal,body);
    float lat=n.y, wobble=1.0-lat*lat;
    float2 uv=SolUV(n);
    float phase=SolTime*.00156;
    float2 p=float2((frac(uv.x-.007+phase)-.5)*20.5,(lat+.291)*8.6);
    float storm=length(p);
    float3 wind=n;
    float drag=body==4?.50:.22;
    wind.xz=SolTurn(n.xz,phase*SolTau+drag*sin(lat*14)+.043*sin(31*lat));
    float4 vortex=SolWeather(wind*float3(.238,.47,.238)+.68,wind,1.06);
    float swirl=SolFall(.62,1.85,storm)*wobble;
    float2 spiral=SolTurn(p,swirl*4.15);
    float shear=.016*(vortex.b-.5)+.021*(vortex.g-.5)+.013*sin(lat*29+n.z*5);
    float belt=lat+wobble*shear;
    if(body==4)belt+=swirl*(spiral.y-p.y)*.072;
    float4 fine=SolWeather(float3(wind.x*.47,belt*1.68,wind.z*.42)+.48,wind,.83);
    float jet1=.5+.5*sin(belt*22.9+.86*sin(12*belt)+1.4);
    float jet2=.5+.5*sin(belt*75.2+2.51*vortex.a);
    float jet3=.5+.5*sin(belt*181.5+2*fine.g+.98*vortex.b);
    float winds=.24*jet1+.17*jet2+.08*jet3+.26*vortex.a+.16*fine.g+.09*fine.a;
    float3 c;
    if(body==4) {
        float zones=smoothstep(.07,.153,abs(belt))*SolFall(.236,.329,abs(belt));
        float cap=smoothstep(.65,.935,abs(lat));
        float brightness=saturate(.85*winds+.206-.285*zones-.32*cap);
        c=lerp(float3(.216,.051,.024),float3(1.04,.91,.765),smoothstep(.09,.73,brightness));
        c+=float3(.16,.032,.002)*(1-cap)*zones;
        float rings=.5+.5*sin(26*storm+atan2(p.y,p.x)*2+6.8*fine.g+4*vortex.a);
        float3 spot=lerp(float3(.37,.049,.014),float3(1.14,.442,.15),.15+.32*rings+.38*vortex.a);
        c=lerp(c,spot,SolFall(.6,1.05,storm+.08*(fine.g-.5)));
        c+=float3(.36,.295,.21)*exp2(-78*SolSquare(storm-1.06));
    } else if(body==5) {
        float k=.73*winds+.23*(1-smoothstep(.27,.8,abs(lat)))+.08*cos(lat*9);
        c=lerp(float3(.235,.163,.091),float3(1.06,.878,.572),saturate(k));
        c=lerp(c,float3(.18,.19,.152),smoothstep(.87,.996,abs(lat)));
    } else if(body==6) {
        float k=.18+.36*smoothstep(-.73,.34,lat)+.18*winds+.09*jet1;
        c=lerp(float3(.081,.386,.514),float3(.48,1.01,1.16),k);
        c+=.11*smoothstep(.78,.99,abs(lat));
    } else {
        float k=.19+.31*winds+.24*jet1+.28*fine.a;
        c=lerp(float3(.008,.027,.171),float3(.085,.298,.962),k);
        float dark=SolFall(.4,1.13,length(p*float2(.99,.93)+float2(.35,.39))+.1*vortex.a);
        c*=1-.64*dark;
        float fleece=smoothstep(.87,1.02,fine.g*.52+vortex.g*.42+jet3*.14)*SolFall(.15,.72,abs(lat));
        c+=fleece*float3(.71,.83,1.26);
    }
    float lit=pow(saturate(l+.028),.59)*smoothstep(-.078,.22,l);
    if(body==5 || body==6) lit*=SolRingShadow(normal,body);
    return c*(.024+1.31*lit)*(.90+.17*fine.a);
}

// Photospheric convection, dark magnetic knots and thin facular ridges.
// Sampling is spherical even at the pole. The noise drifts tangentially.
float3 SolPlasma(float3 n,float3 ray) {
    float t=SolTime*.011;
    float3 p=n;
    p.yz=SolTurn(p.yz,.36);
    p.xz=SolTurn(p.xz,t+.065*p.y*p.y);
    float4 conv=SolWeather(p*.215+.4,p,.73);
    float3 warp=(conv.bga-.50)*.053;
    float4 detail=SolWeather((p+warp)*.71+.31,p,.51);
    float grain=SolNoise(p*219+warp*56+SolTime*.16);
    float loops=SolNoise(p*23+warp*56+SolTime*.032);
    float edge=pow(saturate(1-abs(.71*loops+.29*detail.b-.51)*3.3),3);
    float cells=.25*grain+.37*conv.a+.22*detail.g+.16*detail.a;
    float knots=smoothstep(.65,.91,.64*conv.b+.36*conv.a);
    float fleck=.23+.77*smoothstep(.40,.86,cells);
    float faculae=edge*fleck;
    float spot=smoothstep(.42,.77,.64*knots+.36*detail.g)*SolFall(.05,.45,conv.g);
    float limb=pow(saturate(dot(n,-ray)),.46);
    float3 core=lerp(float3(.79,.038,.0008),float3(3.55,.95,.061),smoothstep(.19,.72,cells));
    float3 radiant=core+float3(4.06,1.92,.26)*faculae+float3(.78,.38,.12)*knots;
    radiant=lerp(radiant,float3(.33,.021,.01),.965*spot);
    return radiant*(.43+.75*limb);
}
// A bundle of arches above a pair of magnetic footpoints. Intersect the
// world-space loop plane, then shade only the rising half of the ellipse.
float SolArc(float3 eye,float3 ray,float3 anchor,float width,float tall,float seed) {
    float3 along=normalize(cross(anchor,float3(.10,1,.16)));
    float3 plane=cross(anchor,along);
    float den=dot(plane,ray);
    float t=-dot(plane,eye)/(abs(den)<.001?.001:den);
    if(t<=0 || abs(den)<.1)return 0;
    float3 p=eye+ray*t;
    float2 q=float2(dot(p,along)/width,(dot(p,anchor)-.97)/tall);
    if(abs(q.x)>1.56 || q.y<0 || q.y>1.67)return 0;
    q.x+=q.y*(.17*sin(.12*SolTime+seed)+.18);
    float d=length(q);
    float a=atan2(q.y,q.x);
    float r=d-1+.033*sin(6*a-1.75*d+.54*SolTime+seed)+.025*sin(29*a+SolTime+seed);
    float broad=exp2(-26*r*r), fine=exp2(-780*r*r);
    float thread=sin(56*r+3.17*cos(a*4+SolTime*.23+seed));
    return (broad*(.18+.084*thread)+fine*.58)*SolFall(.95,1.45,q.y);
}
float3 SolCorona(float3 eye,float3 ray,float3 cor,float edge) {
    float3 s=cor;
    s.xy=SolTurn(cor.xy,SolTime*.003);
    float t=SolTime*.024;
    float streamer=SolNoise(9*s+t);
    float4 detail=SolWeather(s*.65+.34,s,.76);
    float striae=SolNoise(s*86+float3(t,.44,.2)*2.1+edge*.94);
    float column=saturate(.67*detail.g+.52*striae+.45*streamer-.17);
    float halo=(.075+.62*column*column)*exp2(-edge*(5.8-2.9*streamer));
    float flash=(.39+1.89*column)*exp2(-43*edge)+.9*exp2(-270*edge);
    float arc=0;
    [branch] if(edge<.39) {
        arc=SolArc(eye,ray,normalize(float3(-.95,.21,-.16)),.113,.225,6.4)
           +SolArc(eye,ray,normalize(float3(.8,.35,.61)),.16,.288,.31)
           +SolArc(eye,ray,normalize(float3(.18,-.28,-.93)),.125,.152,2.94);
    }
    return float3(1,.156,.009)*halo+float3(1,.398,.053)*flash
        +float3(2.5,.46,.035)*arc*(.43+.98*striae);
}
#endif
