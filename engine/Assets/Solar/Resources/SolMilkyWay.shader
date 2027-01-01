Shader "Hidden/SOL/MilkyWay"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off ZTest Always ZWrite Off
        HLSLINCLUDE
        #pragma target 5.0
        #include "../Deep/Radiance.hlsl"

        // Galaxy-only render path. Spatial unit = kpc. This field is never
        // visible in the sky of a planet or in the heliocentric directory.
        Texture2D<float4> _SolArms,_SolLocalStars;
        float _SolStarWeight;

        // Reid et al. 2019, Table 2. Trace the measured longitude spans with
        // R = Rb exp[-(beta-b) tan(pitch)]. The unmeasured extensions below
        // are smooth illustrative continuations, tapered before they repeat.
        float2 Arm(float b,float r,float4 knot,float4 limit,float jitter)
        {
            float k=clamp(b,limit.x,limit.y);
            float l=(k-knot.x)*tan(radians(k<knot.x?knot.z:knot.w));
            float q=(b-k)*tan(radians(limit.z));
            float centre=knot.y*exp(-radians(l+q));
            float w=max(.14,limit.w+.036*(centre-knot.y));
            float d=(r-centre)/w+jitter;
            float falloff=SolFall(15,94,abs(b-k));
            return falloff*float2(exp2(-.62*d*d),exp2(-1.87*SolSquare(d+.789)));
        }
        float4 MapDisc(SolVary i):SV_Target
        {
            float2 pos=(i.uv-.5)*38;
            float r=length(pos);
            float b=degrees(atan2(pos.x+1.e-16,pos.y));
            float3 p=float3(pos,13.76);
            float2 delta=float2(SolFbm(p*.721),SolFbm(p*.856+21))-.46;
            float2 warped=pos+.398*delta;
            float noise=SolFbm(float3(warped*1.13,31.47));
            float clouds=SolFbm(float3((pos+delta*.126)*4.461,5.963));
            float clump=SolFbm(float3(pos*18.977,43.19));
            // Patchy young associations follow the arm ridge. Turbulence is
            // stronger in the dust lane than in the stellar component.
            float ridges=1-abs(SolFbm(float3(warped*3.83,34.19))*2-1);
            float jitter=delta.x*1.68+(noise-.46)*2.63+(clouds-.465)*1.128;
            float patches=SolFbm(float3(warped*.591,17.31));
            float2 lanes=0;
            [unroll] for(int n=-1;n<=1;n++){
                float t=b+360*n;
                lanes+=Arm(t,r,float4(18,4.46,-1,19.5), float4(5,54,12.2,.14),jitter);
                lanes+=Arm(t,r,float4(23,4.91,14.1,12.1),float4(0,104,14.1,.23),jitter);
                lanes+=.93*Arm(t,r,float4(24,6.04,17.1,1),float4(2,97,14,.27),jitter);
                lanes+=Arm(t,r,float4(40,8.87,10.3,8.7),float4(-23,115,12.8,.35),jitter);
                lanes+=.51*Arm(t,r,float4(18,12.24,3,9.4),float4(-16,71,13,.65),jitter);
            }
            lanes+=.79*Arm(b,r,float4(9,8.26,11.4,11.4),float4(-8,34,11.4,.31),jitter)*
                smoothstep(-34,-5,b)*SolFall(29,55,b);
            // On the far side the maser sample is sparse. Use a broader
            // continuation with a smaller coefficient in that hemisphere.
            float far=smoothstep(75,160,abs(b));
            float az=atan2(pos.x+1.e-16,pos.y)+4.46*log(max(1,r)*.1227);
            float spur=sin(4*az+1.53+jitter);
            lanes+=far*float2(.674*exp2(4.55*(spur-1)),.48*exp2(5.77*(sin(4*az+2.13+jitter)-1)));
            float mask=smoothstep(2.5,4.27,r)*SolFall(11.96,16.879,r+2.67*delta.x);
            float star=lanes.x*mask*lerp(.169,1.234,smoothstep(.245,.692,patches));
            float gas=mask*(lanes.y+.37*star);
            float textured=clamp(.36+.72*noise+.61*clouds+.38*(clump-.5),.36,1.4);
            float young=star*(.29+.71*star)*(.297+.674*clouds+.727*clump)*textured;
            young+=.118*star;
            float extinction=(gas+.29*mask+.18*SolFall(1.4,4.9,r))*(.075+2.93*clouds)*
                (.12+1.53*clump)*(.71+delta.y)*(.23+1.48*ridges);
            // 2.7 kpc exponential length for the smooth underlying population.
            float light=exp(-r/2.7)*textured*(1.174+.64*star)*SolFall(12.8,17.5,r);
            float emission=smoothstep(.24,.65,star*clouds)*smoothstep(.37,.693,clump)*smoothstep(.34,.73,delta.y+.46);
            return saturate(float4(.686*young,.72*extinction,light,emission));
        }

        float Midplane(float2 q)
        {
            float r=length(q);
            float s=max(0,r-8.1);
            return .0067*s*s*clamp((q.x+.38*q.y)/max(.1,r),-1,1);
        }
        float4 Density(float2 xz){return _SolArms.SampleLevel(sol_linear_clamp_sampler,.5+xz/38,0);}
        float3 BarFrame(float3 q)
        {
            float2 xz=SolTurn(q.xz,.523598776);
            return float3(xz.x,q.y,xz.y);
        }

        // Integrate the local emission and extinction in order along the
        // ray. Store its light-weighted scene distance for motion reprojection.
        float4 Starlight(SolVary i):SV_Target
        {
            float3 eye=FarObserver;
            float3 v=SolDir(i.uv+SolJitterUv);
            float3 stretch=float3(1./18,1./1.52,1./18);
            float3 o=eye*stretch,d=v*stretch;
            float a=dot(d,d);
            float b=dot(o,d);
            float det=b*b-a*(dot(o,o)-1);
            float3 night=float3(.00015,.00022,.00041);
            if(det<=0)return float4(night,0);
            float lo=max(0,(-b-sqrt(det))/a);
            float hi=(-b+sqrt(det))/a;
            if(hi<=lo)return float4(night,0);
            int count=SolTier==3?48:(SolTier==2?32:(SolTier==1?21:13));
            float ds=(hi-lo)/count;
            float3 sky=0;
            float3 transmittance=1;
            float depth=0,total=0;
            float shift=(SolHash2(floor(i.pos.xy))-.5)*.273;
            float3 u0=BarFrame(eye),stepBar=BarFrame(v);
            [loop]for(int j=0;j<count;j++){
                float t=lo+(j+.5+shift)*ds;
                float3 p=eye+t*v;
                float3 q=u0+t*stepBar;
                float4 map=Density(p.xz);
                float height=abs(p.y-Midplane(p.xz));
                float r=length(p.xz);
                float warm=map.b*exp(-height/.30);
                float thin=exp2(-height/max(.062,.063+.016*(r-7)));
                float bar=exp2(-.821*dot(q*q,float3(2.19,4.59,.111)));
                float bulge=exp2(-2.29*length(q*float3(1.2,1.51,.836)));
                float nucleus=exp2(-9.11*length(q));
                float3 source=float3(.791,.619,.483)*warm+
                    float3(1.438,.858,.463)*(.619*bar+.959*bulge+4.07*nucleus);
                float n=map.r*thin;
                source+=float3(.332,.617,1.241)*n*(2.17+.88*map.r);
                source+=float3(3.762,.335,.833)*thin*map.a;
                float depthCloud=map.g*exp2(-height*10.77);
                float tau=(.071*warm+12.47*depthCloud)*ds;
                float3 halfStep=exp2(-float3(.542,.819,1.383)*tau);
                transmittance*=halfStep;
                float3 energy=source*transmittance*ds;
                sky+=energy;
                float intensity=dot(energy,float3(.262,.624,.114));
                depth+=intensity*t;
                total+=intensity;
                transmittance*=halfStep;
            }
            // A nearby artificial observer sees the local Sun as one
            // unresolved source. The cinematic camera never centres a reticle.
            float3 toSun=-FlyCentre;
            float solarFade=SolFall(.021,.062,length(toSun));
            float here=SolFall(.025,.991,length(toSun));
            sky*=lerp(1,.372,here);
            if(solarFade>.0001){
                float limit=max(FarPixel(),.00031);
                float offset=length(v-normalize(toSun))/limit;
                float mag=4.83+5*log10(max(.00001,100*length(toSun)));
                float power=min(90.,2.71*exp2(-.843*mag));
                sky+=solarFade*float3(1,.861,.668)*power*(3.8*exp2(-offset)+.102*exp2(-offset*.117));
            }
            return float4(night+sky*.886,total>1e-6?depth/total:0);
        }
        struct Pin { float4 pos:SV_POSITION;float2 q:TEXCOORD0;float3 power:TEXCOORD1; };
        Pin Stellar(uint v:SV_VertexID,uint k:SV_InstanceID)
        {
            // Fixed seeds and nested populations. Adjusting detail never
            // regenerates the surviving emitters or rotates their arms.
            uint s=SolHash(k+0x9b93ce1u);
            float r=17.28*pow(max(1.e-6,SolRandom(s+1)),.689);
            float co,si;sincos(SolTau*SolRandom(s+2),si,co);
            float2 xz=r*float2(co,si);
            float h=sqrt(-2*log(max(.00001,SolRandom(s+3))))*sin(SolTau*SolRandom(s+4));
            float hue=SolRandom(s+5);
            float seed=SolRandom(s+6);
            float4 map=Density(xz);
            float young=saturate(1.39*map.r);
            float height=h*lerp(.314,.038+.018*max(r-7,0),young);
            if(hue>.979)height*=5.2;
            float3 world=float3(xz.x,height+Midplane(xz),xz.y);
            float3 rel=world-FarObserver;
            float model=smoothstep(.071,.883,length(rel));
            float3 local=SolCamera(rel);
            float lum=pow(seed,15);
            float scale=SolSize.y/1080.;
            float radius=clamp(.79+1.41*sqrt(lum)+.47*seed,.68,3.67)*scale;
            radius=max(.91,radius);
            float2 offset=v==0?float2(-1,-1):v==1?float2(3,-1):float2(-1,3);
            Pin o;
            float2 centre=local.xy/SolLens()/max(.001,local.z);
            o.pos=float4(centre+2*SolInv*(offset*radius-SolJitter),0,1);
            if(local.z<.076)o.pos.xy=-8;
            o.q=offset;
            float density=.019*SolFall(11,16.34,r)+map.b*1.174+map.r*1.271;
            float3 colour=lerp(float3(1,.642,.384),float3(.379,.627,1.423),
                               smoothstep(.17,.81,hue+.43*young-.14));
            float atten=exp2(-map.g*6.57*saturate(.55-sign(FarObserver.y)*height*2.23));
            float power=(.139+.914*lum+5.67*pow(lum,13))*density*atten;
            power*=min(4.27,342/(.11+dot(rel,rel)))*_SolStarWeight;
            o.power=colour*power*min(1,scale*scale*1.79)*model;
            return o;
        }
        struct Hip {float4 pos:SV_POSITION;float2 q:TEXCOORD0;float3 power:TEXCOORD1;float kpc:TEXCOORD2;};
        Hip Nearby(uint v:SV_VertexID,uint k:SV_InstanceID)
        {
            // Catalogue vectors point away from the Sun and are in parsecs.
            // Magnitudes are apparent at the Sun. Apply the difference in
            // distance modulus, ignoring line-of-sight extinction changes.
            float4 record=_SolLocalStars.Load(int3(int(k&255u),int(k>>8),0));
            float3 rel=record.xyz-1000*FlyCentre;
            float distancePc=length(rel);
            float3 local=SolCamera(rel);
            uint word=(uint)record.w;
            float bv=(word&255u)*.01-.4;
            float magnitude=((word>>8)&1023u)*.01-2+5*log10(max(.001,distancePc)/max(1.e-6,length(record.xyz)));
            float3 colour=lerp(float3(.497,.692,1),float3(1,.977,.905),saturate((bv+.4)*1.05));
            colour=lerp(colour,float3(1,.444,.135),saturate((bv-.55)*.805));
            float2 offset=v==0?float2(-1,-1):v==1?float2(3,-1):float2(-1,3);
            float flux=min(34.,2.16*exp2(-.81*magnitude));
            float spread=max(1.93,(2.83+1.77*sqrt(flux))*SolSize.y/1080);
            Hip o;
            o.q=offset;
            float2 centre=local.xy/SolLens()/max(1.e-6,local.z);
            o.pos=float4(centre+2*SolInv*(offset*spread-SolJitter),0,1);
            if(local.z<.0001)o.pos.xy=-8;
            o.power=colour*(flux*SolFall(.176,1.563,length(FlyCentre)));
            o.kpc=.001*distancePc;
            return o;
        }
        float4 StarPSF(Hip i):SV_Target
        {
            float q=dot(i.q,i.q);
            float3 colour=i.power*(exp2(-13.4*q)+.045*exp2(-4.16*q))*SolFall(.47,1,q);
            clip(SolMax(colour)-.0018);
            return float4(colour,i.kpc);
        }
        float4 Shine(Pin i):SV_Target
        {
            float r2=dot(i.q,i.q);
            return float4(i.power*saturate(exp2(-6.72*r2)+.106*exp2(-2.743*r2)-.023),0);
        }
        ENDHLSL
        Pass
        {
            Name "Spiral arm density"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment MapDisc
            ENDHLSL
        }
        Pass
        {
            Name "Transfer through the disc"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment Starlight
            ENDHLSL
        }
        Pass
        {
            Name "Resolved clusters"
            ColorMask RGB
            Blend One One
            HLSLPROGRAM
            #pragma vertex Stellar
            #pragma fragment Shine
            ENDHLSL
        }
        Pass
        {
            Name "Hipparcos neighbourhood"
            Blend One One, One Zero
            HLSLPROGRAM
            #pragma vertex Nearby
            #pragma fragment StarPSF
            ENDHLSL
        }
    }
    Fallback Off
}
