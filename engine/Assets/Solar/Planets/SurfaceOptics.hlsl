#ifndef SOL_SURFACE_OPTICS
#define SOL_SURFACE_OPTICS

// Radiance is scene-linear. V points from the interface to the eye, N to
// the air. The index of air is taken as one. Fit a single visible index
// for each material and retain both polarisation components of Fresnel.
float SolFresnelPair(float cosine,float transmitted,float index) {
    float2 a=float2(cosine,index*cosine);
    float2 b=float2(index*transmitted,transmitted);
    float2 r=(a-b)/max(1e-5,a+b);
    return saturate(.5*dot(r,r));
}
float4 SolThrough(float3 v,float3 n,float index) {
    // A disturbed shading normal can point behind the eye at grazing
    // incidence. The visible facet then contributes only reflection.
    float ci=dot(n,v);
    float ct=sqrt(saturate(1-(1-ci*ci)/(index*index)));
    float3 path=(ci*n-v)/index-ct*n;
    return float4(path,SolFresnelPair(saturate(ci),ct,index));
}

// The residual slope variance broadens the sun when the wave train no
// longer resolves. Use a Beckmann lobe with a smooth Smith mask fitted
// to the same width. Bound the single-sample peak before temporal AA.
float SolGlint(float3 n,float3 v,float3 sun,float index,float variance) {
    float3 h=v+sun;
    h*=rsqrt(max(1e-8,dot(h,h)));
    float c=saturate(dot(v,h));
    float transmit=sqrt(saturate(1-(1-c*c)/(index*index)));
    float fresnel=SolFresnelPair(c,transmit,index);
    float nh=saturate(dot(n,h));
    float nh2=max(.002,nh*nh);
    float slope2=(1-nh2)/nh2;
    float density=exp2(-1.442695*slope2/variance)/(.000001+3.14159265*variance*nh2*nh2);
    float2 mu=saturate(float2(dot(n,v),dot(n,sun)));
    float2 shield=mu+sqrt(variance+(1-variance)*mu*mu);
    float intensity=density*fresnel*mu.y/max(.00001,shield.x*shield.y);
    return 2.9*intensity/(2.9+intensity);
}

// Four wind-wave packets between the mesh swell and the smallest normals.
// Their wave vectors have integral cycles per 128 m in the geocentric
// frame. Project gradients onto the local tangent, gently suppressing
// waves whose direction is nearly radial. The frequencies use deep-water
// dispersion at each reference wavelength. Contact with a bank and the
// phase warp are artistic approximations, not a local current solution.
float4 SolWaveTrains(float3 p,float3 east,float3 north,float2 bend,float time,float width) {
    const float3 a=float3(24,6,-18),b=float3(-7,-57,23);
    const float3 c=float3(153,34,87),d=float3(239,-403,-286);
    const float4 lengths2=float4(dot(a,a),dot(b,b),dot(c,c),dot(d,d));
    float4 inverse=rsqrt(lengths2);
    float4 x=float4(dot(a,east),dot(b,east),dot(c,east),dot(d,east))*inverse;
    float4 z=float4(dot(a,north),dot(b,north),dot(c,north),dot(d,north))*inverse;
    float4 footprint=width*sqrt(lengths2)/128;
    float4 band=1-smoothstep(.135,.557,footprint);
    float4 amp=band*smoothstep(.022,.31,x*x+z*z);
    float3 q=(frac(p/128+.5)-.5)*6.28318531;
    float4 phase=float4(dot(a,q),dot(b,q),dot(c,q),dot(d,q));
    phase+=float4(bend.x*2.1,bend.y*3.24,bend.x*4.7-bend.y,bend.y*7.6+2.3*bend.x);
    float4 sine,cosine;
    sincos(phase-float4(3.838,5.457,9.292,16.299)*time+float4(.06,1.91,2.88,4.21),sine,cosine);
    float4 gradient=amp*cosine*(1+.23*sine)*float4(.028,.021,.017,.013);
    float crest=dot(amp*sine,float4(.51,.28,.14,.07));
    float blurred=dot(1-band*band,float4(.31,.29,.24,.16));
    return float4(dot(gradient,x),dot(gradient,z),crest,blurred);
}

// The wind-sculpted sand at Bagnold has nested ripples. Two fixed
// geocentric harmonics give a 3.18 m large ripple and a 14 cm ripple
// before local projection. The fine train obliquely crosses the larger
// one. Differentiate the asymmetric profiles for the shading normal.
float3 SolSandRipples(float3 anchor,float3 east,float3 north,float2 bend,float width) {
    const float3 a=float3(28,19,22),b=float3(44,-13,32);
    float large=dot(frac(anchor/128+.5)-.5,a)*6.28318531+5.93*bend.x+2.51*bend.y;
    float2 sine,cosine;
    sincos(float2(large,2*large+.86),sine,cosine);
    float2 mask=1-smoothstep(float2(.39,.183),float2(1.61,.79),width);
    float height=dot(mask*sine,float2(1,.23));
    float slope=dot(mask*cosine,float2(1,.46));
    float3 g=normalize(a)*(.201*slope);
    [branch] if(width<.073) {
        float fine=dot(frac(anchor/8+.5)-.5,b)*6.28318531+8.74*bend.y+1.55*sine.x;
        sincos(float2(fine,2*fine-.27),sine,cosine);
        mask=1-smoothstep(float2(.018,.009),float2(.073,.036),width);
        g+=normalize(b)*(.087*dot(mask*cosine,float2(1,.36)));
        height+=dot(mask*sine,float2(.35,.063));
    }
    return float3(dot(g,east),dot(g,north),height);
}

// A point on the shared water plane casts no reflection offset at its
// own depth. Interpolate the projected directions in inverse depth to
// account for the finite distance to the wall behind the interface.
float SolMirrorPath(float interfaceZ,float inverseWallZ) {
    return saturate(1-interfaceZ*inverseWallZ);
}
float2 SolMirrorShift(float3 view,float3 reflected,float path) {
    float2 from=view.xy/max(.0001,view.z);
    float2 to=reflected.xy/max(.0001,reflected.z);
    return lerp(from,to,path*smoothstep(.05,.16,reflected.z));
}

// Visible-band effective coefficients for a metre-scale ice sample.
// The substrate approaches a blue limiting colour with increasing
// distance. Bubbles redirect some incident light at shallow depths
// and return a less saturated, brighter colour to the observer.
float3 SolIceTransmission(float path,float suspended,float inclusion) {
    float depth=path*(.82+.79*suspended+.412*inclusion);
    return exp(-depth*float3(.68,.184,.085));
}
float3 SolIceColour(float path,float suspended,float inclusion,float fineDust) {
    float3 transmission=SolIceTransmission(path,suspended,inclusion);
    float3 substrate=lerp(float3(.24,.38,.47),float3(.82,.89,.92),suspended);
    float3 haze=float3(.014,.144,.247)*(.53+.61*fineDust);
    float3 tint=lerp(haze,substrate,transmission);
    float backscatter=.424*smoothstep(.245,.92,suspended);
    return lerp(tint,float3(.698,.794,.853),backscatter);
}

// Project one bisector into metres and assign an orientation that
// survives a swap in the nearest and second-nearest site.
float3 SolIceBoundary(float4 a,float4 b,out float3 axis) {
    float2 d=a.xy-b.xy;
    float3 gradient=float3(7,-1,6)*d.x+float3(-3,-1,2)*d.y;
    float inverse=rsqrt(max(.0001,dot(gradient,gradient)));
    float side=a.z<b.z?1:-1;
    axis=gradient*(side*inverse);
    float offset=(b.w-a.w)*(64*side*inverse);
    float tension=abs(d.x)*rsqrt(max(.0001,dot(d,d)));
    float strength=frac((a.z+b.z)*2.19);
    float opening=(.082+.918*smoothstep(.267,.68,tension))*(.38+1.39*strength);
    return float3(offset,opening,tension);
}

// Tensile fractures start between neighbouring parcels rather than along
// fixed world axes. Find the nearest three irregular sites in a stretched
// material plane. Preserve the signed side as their rank changes. Cell
// identities wrap after 128 periods, including at negative coordinates.
float4 SolIceCut(float3 p,float2 strain,out float3 axis) {
    const float3 a=float3(7,-1,6),b=float3(-3,-1,2);
    float3 tile=floor(p/128),local=frac(p/128);
    float2 q=float2(dot(local,a),dot(local,b))+strain;
    int2 cell=(int2)(float2(dot(tile,a),dot(tile,b))+floor(q));
    float2 uv=frac(q);
    float4 first=float4(0,0,0,9),second=first;
    float4 third=first;
    [unroll] for(int j=-1;j<=1;j++) [unroll] for(int i=-1;i<=1;i++) {
        int2 offset=int2(i,j);
        uint2 index=asuint(cell+offset)&127u;
        uint h=index.x*0x9e3779b1u+index.y*0x85ebca77u+0x1ba31b19u;
        h=(h^(h>>16))*0x7feb352du;
        h=(h^(h>>15))*0x846ca68bu;
        h^=h>>16;
        float2 shift=float2(uint2(h,h>>10)&1023u)*(.946/1023)+.027;
        float2 d=(float2)offset+shift-uv;
        float4 parcel=float4(d,(h>>20)*(1./4095.),dot(d,d));
        bool closer=parcel.w<first.w;
        float4 next=closer?first:parcel;
        first=closer?parcel:first;
        float4 after=next.w<second.w?second:next;
        third=after.w<third.w?after:third;
        second=next.w<second.w?next:second;
    }
    float3 boundary=SolIceBoundary(first,second,axis);
    float separation=third.w-second.w;
    float junction=1-smoothstep(.009,.23,separation);
    [branch] if(separation<.33) {
        // The nearest pair alone can cut a wide fracture off square at
        // a branch. Join the second arm by the distance to its exposed
        // lip. Taper it away before it leaves the triple junction.
        float3 alternate;
        float3 arm=SolIceBoundary(first,third,alternate);
        arm.y*=1-smoothstep(0,.33,separation);
        float edgeA=abs(boundary.x)-boundary.y;
        float edgeB=abs(arm.x)-arm.y;
        if(edgeB<edgeA) {
            boundary=arm;
            axis=alternate;
        }
        boundary.y+=.107*junction*(1-smoothstep(0,.41,abs(edgeA-edgeB)));
    }
    return float4(boundary,junction);
}

// Refract once more at a slanted air inclusion inside the blue ice.
// In the optically dense medium the critical angle is finite. The
// escaping and internally reflected components vary with the eye ray.
float SolIceInterior(float cosine) {
    const float index=1.31;
    float escape=1-index*index*(1-cosine*cosine);
    float transmitted=sqrt(max(0,escape));
    return escape<=0?1:SolFresnelPair(cosine,transmitted,1/index);
}


// An eye ray entering a tapered fracture meets its left or right face.
// Solve both plane intersections in the cross-section. Clamp the depth
// at the floor. A shadow-side wall can still receive diffuse skylight.
float3 SolIceWall(float x,float radius,float transverse,float down,float taper) {
    float forward=max(.012,down);
    float left=max(0,radius+x)/max(.0001,taper*forward-transverse);
    float right=max(0,radius-x)/max(.0001,taper*forward+transverse);
    float travel=min(min(left,right),radius/(forward*taper));
    float depth=travel*forward;
    return float3(travel,depth,left<right?-1:1);
}

#if defined(SOL_SURFACE_HOST)

// Use the actual air model and its advected cloud field for the reflected
// sky. A single filtered slab approximates the lower cloud volume. Remove
// the sharp solar disc, which is integrated separately over the slope PDF.
float3 SolWaterDome(float3 v,float3 reflected,float range) {
    SolarAir a=LandAir();
    float sunAngle=saturate(dot(reflected,a.sun));
    float3 clear=SolarReflectSky(a,reflected)-a.light*(1.4*exp2((sunAngle-1)*4120));
    [branch] if(a.quality>0 && a.weather!=1 && reflected.y>.034 && range<8600) {
        float3 origin=a.eye-range*v;
        float h=SaHeight(origin,a.radius);
        float t=max(0,SaShell(origin,reflected,a.radius,3580).y);
        float3 at=origin+t*reflected;
        float climate=SaWeather(a,at.xz);
        float cloud=SaCloudBase(a,at,climate);
        float view=smoothstep(.034,.19,reflected.y)*SolFall(2000,3580,h)*SolFall(3100,8600,range);
        float cover=smoothstep(-.156,.23,cloud);
        float3 colour=a.ambient*(.54+.31*climate)+a.light*(.125-.077*cover+.114*pow(sunAngle,7));
        clear=lerp(clear,colour,.77*cover*view);
    }
    return max(0,clear);
}

// Project a displaced reflection between the surface and the first visible
// wall behind it. At the shoreline the reflected point is on the water
// itself, so perturbing a ray must not pull a whole cliff across the bank.
Texture2D<float4> _SolMirror;
Texture2D<float> _SolMirrorDepth;
float4 SolBankMirror(float3 v,float3 direction,float range,float width,float3 sky) {
    float3 view=SolCamera(-v);
    float2 scale=float2(.5,-.5)/SolLens();
    float2 baseUV=view.xy*scale/max(.0001,view.z)+.5-SolJitterUv;
    float4 depth=_SolMirrorDepth.GatherRed(sol_point_clamp_sampler,baseUV);
    float inverseZ=lerp(1/SolFar,1/SolNear,dot(depth,.25));
    float path=SolMirrorPath(range*view.z,inverseZ);
    float3 target=SolCamera(float3(direction.x,-direction.y,direction.z));
    float2 uv=SolMirrorShift(view,target,path)*scale+.5-SolJitterUv;
    float edge=max(abs(uv.x-.5),abs(uv.y-.5));
    // Near a screen edge the unshifted camera ray still sees the bank.
    // Returning the sky there makes a false vertical seam across the river.
    float capture=SolFall(.468,.499,edge)*smoothstep(.08,.21,lerp(view.z,target.z,path));
    uv=lerp(baseUV,uv,capture);
    float4 hit=_SolMirror.SampleLevel(sol_linear_clamp_sampler,uv,0);
    // The mirror has half the render resolution and premultiplied edges.
    // Integrate along its longer footprint without blurring the whole lake.
    [branch] if(hit.a>.003 && SolTier>1) {
        float2 dv=float2(.74,1.87)*SolInv*path*(.74+1.65*smoothstep(.09,1.14,width));
        float4 pair=_SolMirror.SampleLevel(sol_linear_clamp_sampler,uv+dv,0);
        pair+=_SolMirror.SampleLevel(sol_linear_clamp_sampler,uv-dv,0);
        hit=.5*hit+.25*pair;
    }
    float shelter=hit.a*SolFall(.48,.963,path);
    return float4(hit.rgb+(1-hit.a)*sky,shelter);
}
float3 SolWaterMirror(float3 v,float3 direction,float range,float width,float3 sky) {
    return SolBankMirror(v,direction,range,width,sky).rgb;
}

// Ice in a snowpack is not a transparent window. Refract into a shallow
// bubble layer and a deeper, folded series of fissures. The two samples
// develop different parallax when the observer moves. Their colours
// approximate wavelength-dependent attenuation and diffuse backscatter.
float3 SolIceSlab(float3 surface,float3 anchor,float3 normal,float3 v,
                  float3 sun,float3 light,float3 sky,float width,float cover,
                  float snow,float abrasion,float fixedGlobe) {
    float visible=cover*SolFall(1.83,14.5,width);
    const float index=1.31;
    float bias=log2(max(.0001,width*96));
    float4 pack=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,anchor/512+.31,clamp(bias-9,0,5));
    float3 warp=.071*(pack.gbr-.5);
    float aperture=0,depth=0,lip=0,wallCos=0,opening=1,skylight=1;
    float facet=0,exposed=0,faded=0;
    float3 shifted=anchor;
    float3 outward=normal,crystalAxis=normal;
    [branch] if(width<2.9) {
        // Material strain is attached to the ice, never to a view ray.
        // Slow bending displaces a group of fractures together. A smaller
        // disturbance splinters the lips without moving their centreline.
        float4 sheet=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,anchor/128+.17,clamp(bias-7,0,5))-.5;
        float4 grit=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,anchor/32+.069*warp,clamp(bias-5,0,5))-.5;
        float2 strain=float2(.57*sheet.b+.37*sheet.a+.117*grit.b+.115*grit.r+.039*grit.a,
                             .42*sheet.r+.18*sheet.a+.149*grit.b+.052*grit.g)*.58;
        float3 axis;
        float4 cut=SolIceCut(anchor,strain,axis);
        float stress=.53+.74*sheet.g+.42*(pack.a-.5)+.34*grit.b+.16*grit.a;
        float gap=smoothstep(.12,.699,stress)*max(.31,.94+.74*grit.g+.62*sheet.b+.34*grit.a);
        cut.y*=gap*(1-.27*cut.w);
        if(fixedGlobe>.5)axis=float3(dot(axis,_SolF[60].xyz),dot(axis,_SolF[61].xyz),dot(axis,_SolF[62].xyz));
        float3 up=fixedGlobe>.5?normalize(lerp(normal,float3(0,1,0),.84)):normal;
        axis-=dot(axis,up)*up;
        float gradient=sqrt(max(.0001,dot(axis,axis)));
        axis/=gradient;
        float3 tangent=cross(axis,up);
        float halfPixel=.032+.639*width;
        float edge=abs(cut.x)-cut.y;
        // Integrate the visible aperture, not a constant-width blue
        // stroke. The two edges of a thin gap can occupy the same pixel.
        float present=SolFall(.31,2.9,width)*smoothstep(.23,.67,gradient)*smoothstep(.006,.18,cut.y);
        float left=smoothstep(-halfPixel,halfPixel,cut.x+cut.y);
        float right=smoothstep(-halfPixel,halfPixel,cut.x-cut.y);
        aperture=present*saturate(left-right);
        faded=smoothstep(.15,.91,width);
        float shoulder=.23+.61*cut.y+.34*grit.r;
        lip=present*SolFall(.008,max(.11,shoulder+halfPixel),abs(edge));
        float taper=.155+.101*pack.a+.061*sheet.r;
        float transverse=-dot(v,axis)*gradient;
        float3 hit=SolIceWall(cut.x,cut.y,transverse,dot(v,up),taper);
        // Rays almost parallel to the slot encounter a bend instead
        // of sampling a new part of the texture hundreds of metres away.
        float run=11+9*cut.y;
        float bend=run*rsqrt(run*run+hit.x*hit.x);
        hit.xy*=bend;
        depth=hit.y;
        float side=hit.z;
        float3 section=-v*(hit.x*aperture*(1-.81*faded));
        shifted+=fixedGlobe>.5?GeoWorld(section):section;

        // A wall receives direct light only through the opening. Project
        // the hit back to the surface along the solar direction and soften
        // the penumbra by the pixel footprint. Deep ice sees less sky.
        float sunUp=dot(up,sun);
        float rim=cut.x+transverse*hit.x+depth*dot(axis,sun)*gradient/max(.026,sunUp);
        float solarEdge=.081+.48*halfPixel+.017*depth;
        opening=SolFall(-solarEdge,solarEdge,abs(rim)-cut.y)*smoothstep(-.04,.17,sunUp);
        skylight=cut.y*rsqrt(max(.0001,cut.y*cut.y+depth*depth));
        float4 blocks=grit;
        float2 fractureSlope=0;
        [branch] if(SolTier>0 && aperture+lip>.004 && width<1.34) {
            // Resolve each side independently at its parallax-correct
            // position. Ice fronts break into small, planar facets.
            float3 local=shifted/8+warp+float3(0,depth*.131,0);
            float4 chips=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,local,clamp(bias-3,0,5))-.5;
            blocks=lerp(grit,chips,SolFall(.23,1.34,width));
            [branch] if(SolTier>1 && width<.49) {
                // Resolve the two slopes of the ice front in its own
                // tangent plane. Crossing a cellular ridge changes the
                // facet normal. The relief fades before it aliases.
                float3 along=fixedGlobe>.5?GeoWorld(tangent):tangent;
                float3 vertical=fixedGlobe>.5?GeoWorld(up):up;
                float lod=clamp(bias-3,0,5);
                float2 dx=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,local+along/96,lod).rg;
                float2 dy=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,local+vertical/96,lod).rg;
                float2 cell=chips.rg+.5;
                float2 scale=float2(3.87,1.18);
                fractureSlope=float2(dot(cell-dx,scale),dot(cell-dy,scale))*SolFall(.11,.49,width);
            }
        }
        float bevel=.411+.165*sheet.g+.224*blocks.b;
        float3 ridge=-side*axis;
        float3 wall=normalize(ridge+(taper/gradient+.18+.65*blocks.r+fractureSlope.y)*up+
                              tangent*(.44*sheet.a+.91*blocks.g+fractureSlope.x)+.11*normal);
        float3 tilted=normalize(normal+lip*(-bevel*clamp(cut.x/halfPixel,-1,1)*axis+.31*blocks.r*tangent));
        outward=normalize(lerp(tilted,wall,.94*aperture));
        wallCos=saturate(dot(wall,sun));
        exposed=saturate(aperture+.63*lip)*SolFall(.29,1.73,width);
        facet=smoothstep(-.07,.32,blocks.g+.46*blocks.b+.24*grit.a);
        crystalAxis=normalize(outward+tangent*(1.22*blocks.a+.66*side-.42*fractureSlope.x)+
                              (.34+.63*facet-.48*fractureSlope.y)*up+.53*blocks.r*axis);
    }
    float4 optical=SolThrough(v,outward,index);
    float3 inner=optical.xyz;
    [branch] if(fixedGlobe>.5)inner=GeoWorld(inner);
    float path=(1.29+2.47*pack.r+.58*pack.b)/max(.54,-dot(outward,optical.xyz));
    path*=lerp(1,.57+.131*min(depth,5)+.30*facet,exposed);
    float3 farLayer=shifted+inner*path;
    float3 nearLayer=shifted+inner*(path*.158);
    float3 bedding=float3(farLayer.x,farLayer.y*3+farLayer.z,farLayer.z);
    float4 fold=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,bedding/64+warp,clamp(bias-5,0,5));
    float4 bubbles=_SolMist.SampleLevel(sol_trilinear_repeat_sampler,
        nearLayer/8+.21*warp+.27,clamp(bias-3,0,5));
    // Anisotropic embedded strata, never a contour of the noise field.
    float fleck=smoothstep(.55,.91,bubbles.g+.21*(bubbles.a-.52))*SolFall(.077,.52,width);
    float suspended=saturate(.347+.69*(fold.r-.52)+.57*(bubbles.r-.47)+.34*abrasion);
    float inclusion=saturate(.51*fold.g+.32*fleck+.17*pack.b);
    float direct=saturate(dot(outward,sun));
    float forward=pow(saturate(-dot(v,sun)),4);
    float beam=lerp(1,.071+.929*opening,aperture);
    float3 lit=sky*(.44+.36*saturate(outward.y))+
               light*beam*(.035+.20*direct+(.071+.133*forward)*(1-direct));
    float3 body=SolIceColour(path,suspended,inclusion,pack.g)*lit;
    body*=1+.15*abrasion+.36*(fold.g-.5);
    body+=float3(.26,.49,.59)*lit*(.11*inclusion+.21*fleck);
    float bounce=SolIceInterior(saturate(-dot(crystalAxis,optical.xyz)));
    float back=exposed*(.16+.84*facet);
    float3 vein=lerp(float3(.058,.216,.317),float3(.57,.81,.90),saturate(.38+.79*fold.g));
    body=lerp(body,vein*lit,back*(.11+.43*bounce));
    float3 reflected=reflect(-v,outward);
    float horizon=exp2(-6*abs(reflected.y));
    float3 dome=lerp(float3(.104,.37,.735),float3(1.14,1.1,1.02),horizon)*sky;
    dome+=.14*light*beam*SaPhase(saturate(dot(reflected,sun)),.61);
    dome*=lerp(.27,1,smoothstep(-.36,.1,reflected.y));
    dome=lerp(dome,body,aperture*(1-skylight*smoothstep(-.23,.49,reflected.y)));
    float polished=saturate(.38+.67*(pack.r-.39)+.69*(fold.r-.42)-.44*abrasion+.26*back);
    float rough=lerp(.048,.009,polished)+.017*min(1,width);
    float glint=SolGlint(outward,v,sun,index,rough);
    float3 glaze=lerp(body,dome,optical.w)+light*glint*beam;
    float drift=saturate(.16+.63*pack.b+.95*(fold.r-.51)+.36*(bubbles.b-.5));
    float expose=saturate(1-snow*(.57+.42*drift)+lip*(.27-.19*facet));
    float3 firn=lerp(surface,glaze,expose);
    float rimLight=(.147*facet+.097)*(1-faded);
    float edgeLight=clamp(1+.703*(direct-saturate(dot(normal,sun)))+rimLight*lip,.61,1.37);
    firn*=edgeLight;

    // Returning light is spectrally filtered. A fractured lip may glint
    // in sunlight while the far side is lit through the surrounding ice.
    float3 access=exp2(-depth*float3(.84,.43,.32));
    float3 transmitted=body*float3(.18,.47,.60)+float3(.012,.082,.14)*sky;
    float3 cleft=lerp(transmitted,glaze,access);
    cleft*=(.31+.69*skylight)*(.82+.23*opening*wallCos);
    cleft+=back*bounce*float3(.039,.102,.13)*sky*(.35+.65*skylight);
    // Average the blue return of the wall and the sunlit rim as the
    // aperture becomes unresolved. Keep low-frequency albedo and allow
    // the parent snow material to take over on the last footprint.
    float3 mixedIce=surface*float3(.24,.48,.62)+sky*float3(.009,.029,.061);
    cleft=lerp(cleft,mixedIce,faded);
    return lerp(surface,lerp(firn,cleft,aperture),visible);
}
#endif
#endif
