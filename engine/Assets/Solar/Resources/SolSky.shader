Shader "Hidden/SOL/Atmosphere"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off
        ZTest Always
        ZWrite Off
        HLSLINCLUDE
        #pragma target 5.0
        #include "../Renderer/Frame.hlsl"
        #include "../Worlds/Occultation.hlsl"
        #include "../Renderer/Orbits.hlsl"
        #include "../Renderer/Vents.hlsl"
        #include "../Renderer/Shadow.hlsl"
        #define SOLAR_AIR_TERRAIN_SHADOW(p) SolarShaftVisibility(p)
        #define SOL_MEASURED_SKY 1
        Texture2D<float4> _SolTerrestrial;
        #include "../Worlds/Atmosphere.hlsl"
        Texture2D<float4> _SolScene, _SolCloud;
        Texture2D<float2> _SolCloudMoments;
        Texture2D<float> _SolMirrorDepth;
        Texture2D<float4> _ExposureTexture;
        #include "../Renderer/Occlusion.hlsl"
        SolarAir SolAir() {
            SolarAir a=SolarAirSetup(SolEye,SolSun,SolKey,SolAmbient,SolRadius,SolTime,SolBody,SolTier);
            if(SolGeographic)a=SolarAirSurvey(a,GeoDatum,_SolF[60].xyz,_SolF[61].xyz,_SolF[62].xyz,(int)_SolF[64].w);
            return a;
        }
        // A half-float log easily spans a few metres to Solar-System-scale
        // distances. Its quantisation still cuts many kilometres off a ray
        // at orbital height. Recover the exact intersection before integrating
        // a short, dense atmospheric column or computing surface velocity.
        float OrbitalViewZ(float3 ray,float logZ) {
            float coarse=exp2(logZ)-1;
            if(SolChart || coarse>1e12) return coarse;
            float range=SolEyeToGround(ray);
            float exact=range*dot(ray,SolF);
            // A moon or a nearer ring may be in front of the globe.
            if(range>0 && abs(exact-coarse)<.015*exact+.01)return exact;
            return coarse;
        }
        // Closest point between a pixel ray and a finite 3D luminous
        // segment. Ionisation fades by time since the moving head passed.
        // Terrain, cloud moments and atmospheric extinction follow this pass.
        float3 PerseidTrail(float3 ray) {
            float4 a=_SolF[68],b=_SolF[69];
            float3 d=b.xyz-a.xyz;
            float3 across=d-dot(d,ray)*ray;
            float t=clamp(-dot(a.xyz,across)/max(1.e-6,dot(across,across)),0,saturate(a.w/b.w));
            float3 p=a.xyz+d*t;
            float s=dot(ray,p);
            if(s<=0)return 0;
            float3 error=p-ray*s;
            float r=sqrt(dot(error,error))/s;
            float footprint=2*SolLens().y*SolInv.y;
            float blur=max(.000252,.67*footprint);
            float q=r/blur;
            if(q>11)return 0;
            float since=max(0,a.w-b.w*t);
            float power=_SolF[22].z;
            float flash=smoothstep(0,.42,t)*SolFall(.63,1,t);
            float lifetime=lerp(.069,.136,saturate(power*.56));
            float decay=exp2(-since/lifetime);
            float core=exp2(-1.8*q*q)*(.00095/blur);
            float halo=.067*exp2(-.089*q*q);
            float3 hue=lerp(float3(.324,.776,.717),float3(1,.727,.411),smoothstep(.38,.94,t));
            float tail=decay*(core*.52+halo);
            float hot=exp2(-26*since)*(.925*core+1.73*halo);
            return (hue*tail+float3(.889,.954,1)*hot)*(.41+.59*SolMotion)*power*flash*.573;
        }
        float4 ScreenOrbit(SolVary i):SV_Target {
            float3 ray=SolDir(i.uv+SolJitterUv);
            float range=1e15;
            float3 c=0;
            [branch] if(SolChart) c=SolMapPixel(ray,range);
            else {
                c=SolOrbit(ray,range);
                // Meter for the terrestrial sky near the surface. Attenuate
                // the unresolved star field before adding airglow and aurora.
                // The separate Moon disc, sun and terrain must stay intact.
                [branch] if(SolGeographic && range>1e14) {
                    float dark=SolFall(8500,95000,SolEye.y);
                    c*=lerp(1,SolBody==0?.115:.221,dark);
                    [branch] if(_SolF[22].z>0)c+=PerseidTrail(ray);
                }
            }
            return float4(c,log2(1+range*dot(ray,SolF)));
        }
        struct CloudTargets {
            float4 light : SV_Target0;
            float2 moments : SV_Target1;
        };
        // Optically thin upper-tropospheric ice filaments. Integrate one
        // geometrically clipped layer in the same rotating geographic frame
        // as the lower deck. The broad texture is stretched by shear while
        // the narrow streaks move at the wind speed of the individual layer.
        void Cirrus(SolarAir a,float3 ray,float range,inout CloudTargets cloud)
        {
            if(a.planet!=0 || a.weather==1 || a.survey<=0 || a.quality<2 ||
               a.altitude>107000 || a.sun.y<-.237)return;
            float2 cap=SaShell(a.eye,ray,a.radius,13350);
            float2 base=SaShell(a.eye,ray,a.radius,8870);
            float lo=max(0,cap.x),hi=min(cap.y,range);
            if(a.altitude<8870)lo=max(lo,base.y);
            if(base.y>base.x && base.x>0){
                float width=base.y-base.x;
                hi=lerp(hi,min(base.x,hi),smoothstep(31000,125000,width));
            }
            if(hi<lo || lo>315000)return;
            hi=min(hi,lo+124000);
            float ds=(hi-lo)/6;
            float4 ice=0;
            float inv=0;
            float3 light=float3(.201,.291,.498);
            float lit=smoothstep(-.127,.021,a.sun.y);
            float3 tint=lerp(light,float3(.907,.469,.242),lit);
            float day=smoothstep(-.017,.212,a.sun.y);
            float3 scattering=lerp(tint*(.064+.116*lit),(.206*a.light+.71*a.ambient),day);
            [loop] for(int j=0;j<6;j++){
                float d=lo+ds*(float(j)+.5);
                float3 p=a.eye+ray*d;
                float h=SaHeight(p,a.radius);
                float altitude=saturate((h-8870)/4480);
                float profile=16*SolSquare(altitude*(1-altitude));
                float3 site=SaWeatherPoint(a,p);
                float3 q=site*float3(.0000461,.0000912,.0000276);
                float front=SaNoise3(q)+.461*SaNoise3(q.zyx*2.641+16.1);
                float3 stream=site*float3(.000076,.000427,.000041);
                stream.y+=1.18*front+.000417*(h-11200);
                float gust=SaNoise3(stream);
                float strand=SaNoise3(stream*2.71+.624*gust);
                float f=front+.536*gust+.313*strand-(a.weather==2?.907:1.103);
                float mass=saturate(1.65*f)*profile;
                float shade=SolFall(38600,294000,d)*SolFall(25000,107000,a.altitude);
                float alpha=(1-ice.a)*(1-exp2(-.000054*mass*ds))*shade;
                ice+=float4(scattering*(.743+.437*gust+.37*strand),1)*alpha;
                inv+=alpha*4096/max(90,d);
            }
            float over=smoothstep(7100,8760,a.altitude);
            float aIce=1-(1-over)*cloud.light.a;
            float aCloud=1-over*ice.a;
            cloud.light=aIce*ice+aCloud*cloud.light;
            cloud.moments=aIce*float2(inv,ice.a)+aCloud*cloud.moments;
        }
        CloudTargets ScreenCloud(SolVary i) {
            float3 ray=SolDir(i.uv+SolJitterUv);
            float groundZ=_SolGroundDepth.SampleLevel(sol_point_clamp_sampler,i.uv,0);
            float z=groundZ>0 ? SolLinearDepth(groundZ) :
                OrbitalViewZ(ray,_SolScene.SampleLevel(sol_point_clamp_sampler,i.uv,0).a);
            float d=min(1e9,z/max(.02,dot(ray,SolF)));
            // Do not reuse the same interleaved gradient on every sample
            // of a long cloud ray. A short range also reduces grid imprint.
            float j=SolHash2(floor(i.pos.xy)+float2(917,261));
            CloudTargets outCloud;
            j=lerp(.5,j,(.23+.57*SolMotion)*(SolTier>1?.78:1.0));
            SolarAir air=SolAir();
            outCloud.light=SolarCloudLayer(air,ray,d,j,outCloud.moments);
            [branch] if(SolGeographic && SolBody==0 && !SolEclipse)Cirrus(air,ray,d,outCloud);
            [branch] if(SolBody==2 && SolEye.y<6850) {
                float2 ashMoments;
                float4 ash=SolAshPlumes(ray,d,j,ashMoments);
                // From below, the plume is in front of the main cloud deck.
                // From above, that ordering reverses while crossing the deck.
                float over=smoothstep(1600,3600,SolEye.y);
                float a=1-over*outCloud.light.a;
                float b=1-(1-over)*ash.a;
                outCloud.light=a*ash+b*outCloud.light;
                outCloud.moments=a*ashMoments+b*outCloud.moments;
            }
            return outCloud;
        }
        struct SolOutputBuffers {
            float4 color : SV_Target0;
            float2 velocity : SV_Target1;
            float depth : SV_Depth;
        };
        // Residual indirect light after sunset. The scattering layer and
        // the observer have different local horizons. Fade with the actual
        // line of sight to the first obstruction so the foreground gantry,
        // distant foothills and sky never receive a common screen tint.
        float TwilightColumn(SolarAir a,float3 ray,float clipDistance,float altitude)
        {
            float2 t=SaShell(a.eye,ray,a.radius,altitude);
            return max(0,min(clipDistance,t.y)-max(0,t.x));
        }
        float3 EarthTwilight(SolarAir a,float3 ray,float clipDistance)
        {
            float3 extra=0;
            float2 earth=SaShell(a.eye,ray,a.radius,0);
            if(earth.y>earth.x && earth.x>0)clipDistance=min(clipDistance,earth.x);
            float rise=a.sun.y;
            float civil=smoothstep(-.173,-.042,rise)*SolFall(-.016,.081,rise);
            civil*=SolFall(5200,38000,a.altitude);
            [branch] if(civil>.0001 && clipDistance>12){
                // A homogeneous layer ending at 21.2 km formed a hard
                // edge as the camera crossed it. Integrate a continuous
                // exponential profile, with a smooth tail into space.
                float top=min(clipDistance,SaShell(a.eye,ray,a.radius,63200).y);
                float slant=0;
                float dt=max(0,top)/8;
                [unroll] for(int j=0;j<8;j++){
                    float h=max(0,SaHeight(a.eye+ray*dt*(j+.5),a.radius));
                    slant+=dt*exp2(-.0001348*h)*SolFall(36400,63200,h);
                }
                float depth=1-exp2(-.000095*slant);
                float mu=dot(a.sun,ray);
                float forward=saturate(.5+.5*mu);
                float air=max(0,ray.y+.34*sqrt(saturate(2*a.altitude/a.radius)));
                float low=exp2(-7.1*air);
                float path=exp2(-.000066*max(0,a.altitude-1470));
                float3 blue=lerp(float3(.0104,.024,.053),float3(.033,.049,.081),low);
                float3 farSide=float3(.033,.0086,.0069)*exp2(-136*pow(abs(air-.095),2))*(1-forward);
                float3 amber=float3(.234,.075,.017)*low*(.078+pow(forward,4.6));
                amber+=float3(.23,.064,.009)*low*low*pow(forward,29.);
                float3 residual=(blue+farSide+amber)*path;
                // At the actual ground tangent, the cool lower haze
                // absorbs both the distant surface and the red limb.
                float lower=smoothstep(9000,22500,a.altitude)*smoothstep(36000,186000,slant);
                extra+=civil*depth*lerp(residual,float3(.033,.017,.015),.519*lower);
            }
            // Tangency through the atomic-oxygen layer. Approximate the
            // profile by nested shells with rounded shoulders, never a
            // painted strip. The short near-vertical column stays very dim.
            float night=SolFall(-.101,.023,rise)*smoothstep(22000,96500,a.altitude);
            [branch] if(night>.0001 && clipDistance>2400){
                float layer=TwilightColumn(a,ray,clipDistance,108800)-TwilightColumn(a,ray,clipDistance,84200);
                float middle=TwilightColumn(a,ray,clipDistance,102500)-TwilightColumn(a,ray,clipDistance,88200);
                float core=TwilightColumn(a,ray,clipDistance,98200)-TwilightColumn(a,ray,clipDistance,91700);
                float column=max(0,.32*layer+.41*middle+.27*core)*1.32e-6;
                float along=clamp(-(a.radius+a.eye.y)*ray.y,0,clipDistance);
                float3 tangent=normalize(ray*along+float3(0,a.radius+a.eye.y,0));
                float lit=SolFall(-.087,.047,dot(tangent,a.sun));
                float3 n=tangent.x*a.east+tangent.y*a.radial+tangent.z*a.north;
                float variation=.681+.481*SolNoise(26.7*n);
                extra+=night*lit*column*variation*float3(.0113,.0248,.0186);
            }
            return extra;
        }
        SolOutputBuffers Combine(SolVary i) {
            // HDRP's intermediate camera color is Y-flipped relative to
            // D3D texture space. The final blit restores scene and glints.
            i.uv.y=1-i.uv.y;
            i.pos.y=SolSize.y-i.pos.y;
            float2 uv=i.uv+SolJitterUv;
            float3 ray=SolDir(uv);
            float4 scene=_SolScene.Load(int3((int2)i.pos.xy,0));
            float groundZ=_SolGroundDepth.Load(int3((int2)i.pos.xy,0));
            bool onLand=groundZ>0 && SolBody<3 && SolEye.y<130000;
            float viewZ=onLand?SolLinearDepth(groundZ):OrbitalViewZ(ray,scene.a);
            float3 position=SolReconstruct(uv,viewZ);
            float3 normal=normalize(cross(ddx(position),ddy(position))+float3(0,0,-.0000001));
            normal*=dot(normal,position)>0?-1:1;
            bool sky=viewZ>1e12;
            float distanceToScene=sky?1e9:viewZ/max(.01,dot(ray,SolF));
            float3 radiance=scene.rgb;
            float4 clouds=0;
            float2 moments=0;
            if (SolBody<3 && !SolChart) {
                [branch] if(onLand && viewZ<4500) {
                    float angle=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
                    radiance*=SolScreenLighting(i.uv,viewZ,position,normal,angle);
                }
                SolarAir atmosphere=SolAir();
                radiance=SolarAerial(atmosphere,ray,distanceToScene,radiance,sky);
                [branch] if(SolGeographic && SolBody==0 && !SolEclipse && atmosphere.sun.y<.081)
                    radiance+=EarthTwilight(atmosphere,ray,distanceToScene);
                [branch] if(SolEclipse && !sky)
                    radiance*=EcLight(ray,distanceToScene,onLand?EcSurfaceElevation(ray,distanceToScene):min(0,GeoDatum));
                if(SolEye.y<1200000) {
                    clouds=SolUpsampleCloud(i.uv,scene.a,moments);
                    [branch] if(SolEclipse && moments.x>.0001){
                        float metres=min(distanceToScene,4096*moments.y/moments.x);
                        clouds.rgb*=EcLight(ray,metres,4500);
                    }
                    radiance=clouds.rgb+(1-clouds.a)*radiance;
                }
            }
            // A near-solid cloud owns motion and reconstruction depth. Thin
            // gas keeps the actual surface depth. The wind term moves the
            // dominant visible cloud back to its previous world position.
            float3 rel=ray*distanceToScene;
            [branch] if(SolChart && !sky)rel=SolMapPrevious(rel);
            float2 mv=SolMotionAt(uv,rel,sky?0:1);
            float viewDepth=sky?0:SolDeviceZ(viewZ);
            float mirrorWeight=SolGeographic?_SolF[64].z:SolFall(1270,2080,SolEye.y);
            if(SolGeographic)mirrorWeight*=SolFall(1410,4870,distanceToScene);
            [branch] if(onLand && SolBody==0 && SolTier>=2 && mirrorWeight>0) {
                float level=SolEye.y+rel.y+dot(rel.xz,rel.xz)*.5/SolRadius;
                if(SolGeographic)level+=GeoDatum-_SolF[64].y;
                float band=SolGeographic?(abs(_SolF[64].y)<1.4 && SolEye.y<145?.55:.11):.048;
                if(abs(level)<band) {
                    float mirrorDepth=_SolMirrorDepth.SampleLevel(sol_point_clamp_sampler,i.uv,0);
                    float distance=SolLinearDepth(mirrorDepth)/max(.01,dot(ray,SolF));
                    float2 mirrored=SolMotionAt(uv,ray*distance,mirrorDepth>0?1:0);
                    float glancing=pow(1-saturate(-ray.y),5);
                    float weight=smoothstep(.16,.90,glancing)*mirrorWeight;
                    mv=lerp(mv,mirrored,weight);
                }
            }
            [branch] if(moments.y>.005 && moments.x>1e-8) {
                float range=min(distanceToScene,4096*moments.y/moments.x);
                SolarAir air=SolAir();
                float2 delta=SaWind(air);
                air.time=_SolF[10].w;
                delta-=SaWind(air);
                float3 prevCloud=ray*range-float3(delta.x,0,delta.y);
                float2 cloudMv=SolMotionAt(uv,prevCloud,1);
                // Where terrain is sliding behind nearby vapour, the sharp
                // contour should reproject with terrain until actually covered.
                float separation=length((mv-cloudMv)*SolOutput);
                float contested=sky?0:smoothstep(.74,6.0,separation);
                float takeover=lerp(smoothstep(.08,.90,moments.y),smoothstep(.71,.96,moments.y),contested);
                mv=lerp(mv,cloudMv,takeover);
                viewDepth=lerp(viewDepth,SolDeviceZ(range*dot(ray,SolF)),smoothstep(.921,.998,moments.y));
            }
            float exposure=_ExposureTexture.Load(int3(0,0,0)).x;
            if(!(exposure>0)) exposure=1;
            SolOutputBuffers o;
            o.color=float4(clamp(radiance*exposure,0,64000),1);
            o.velocity=mv*float2(1,-1);
            o.depth=viewDepth;
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Globe"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment ScreenOrbit
            ENDHLSL
        }
        Pass
        {
            Name "Clouds"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment ScreenCloud
            ENDHLSL
        }
        Pass
        {
            Name "Aerial"
            ZWrite On
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment Combine
            ENDHLSL
        }
        // The private colour target uses reversed floating-point depth.
        // SolTriangle is at the clear value, z = 0. Only the untouched
        // samples need the underlying orbital globe or stars. Clouds and
        // aerial scattering still execute afterwards at the same resolution.
        Pass
        {
            Name "Uncovered sky"
            ZTest Equal
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment ScreenOrbit
            ENDHLSL
        }
    }
    Fallback Off
}
