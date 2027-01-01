Shader "Hidden/SOL/AresW Volumes"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off ZWrite Off ZTest Always
        Blend 0 One OneMinusSrcAlpha
        Blend 1 One OneMinusSrcAlpha
        ColorMask RGB 0
        ColorMask RG 1

        HLSLINCLUDE
        #pragma target 5.0
        #include "../Renderer/Frame.hlsl"
        float4x4 _LiftLocal,_LiftPrevious,_LiftLarge;
        float4 _LiftKey,_LiftSun,_LiftAmbient,_LiftClock,_LiftBounds,_LiftRegion,_LiftFx;
        float4 _LiftDim,_LiftHeat,_LiftWork;
        float4 _LiftFlowState,_LiftThermal,_LiftChambers;
        Texture2D<float> _SolGroundDepth,_LiftBroadMap;
        Texture2D<float4> _SolScene,_ExposureTexture,_SolCloud;
        Texture2D<float2> _SolCloudMoments;
        Texture3D<float> _LiftNoise;
        #include "../Launch/Mixture.hlsl"
        Texture3D<float4> _SolMist;
        struct VaporRay
        {
            float3 origin,dir,world;
            float lo,hi;
            float2 uv;
            float jitter;
        };
        struct Radiance
        {
            float4 color:SV_Target0;
            float4 motion:SV_Target1;
        };
        SolVary LiftVolumeVert(uint id:SV_VertexID)
        {
            SolVary o=SolTriangle(id);
            o.uv=_LiftRegion.xy+o.uv*_LiftRegion.zw;
            // The final camera render target is Y-flipped relative to the
            // private scene and its paired depth buffer.
            o.pos=float4(2*o.uv-1,0,1);
            return o;
        }
        VaporRay MediumRay(SolVary i)
        {
            // A procedural triangle spans twice the requested UV interval.
            // Reject its extra half before reading scene and depth.
            clip(_LiftRegion.xy+_LiftRegion.zw-i.uv);
            VaporRay o;
            o.uv=i.uv+SolJitterUv;
            o.world=SolDir(o.uv);
            o.origin=mul(_LiftLocal,float4(0,0,0,1)).xyz;
            o.dir=normalize(mul((float3x3)_LiftLocal,o.world));
            int2 pixel=clamp(int2(i.uv*SolSize),0,int2(SolSize)-1);
            float depth=_SolGroundDepth.Load(int3(pixel,0));
            float packed=_SolScene.Load(int3(pixel,0)).a;
            float range=depth>0?SolNear*SolFar/(SolNear+depth*(SolFar-SolNear)):
                packed>0?exp2(min(packed,49.8))-1:1e14;
            range/=max(1e-9,_LiftFx.w*dot(o.world,SolF));
            float3 div=(2*step(0,o.dir)-1)/max(.0000001,abs(o.dir));
            float3 a=(float3(-_LiftBounds.x,_LiftBounds.y,-_LiftBounds.x)-o.origin)*div;
            float3 b=(float3( _LiftBounds.x,_LiftBounds.z, _LiftBounds.x)-o.origin)*div;
            float3 lo=min(a,b),hi=max(a,b);
            o.lo=max(max(max(lo.x,lo.y),lo.z),0);
            o.hi=min(min(min(hi.x,hi.y),hi.z),range);
            // Fixed ray offsets keep motionless visits and paused shots stable.
            o.jitter=.20+.60*frac(52.982*frac(dot((float2)pixel,float2(.06711056,.00583715))));
            return o;
        }
        // Motion follows the emitting object and the resolved transport
        // inside the plume. Never sample an earlier rendered smoke frame.
        float LiftDelta()
        {
            return clamp(SolTime-_SolF[10].w,0,.084)*_SolF[11].w;
        }
        float LiftPulse()
        {
            float t=_LiftClock.x;
            return 1+.117*exp(-39*SolSquare(_LiftClock.y+.95))+
                .037*sin(38.81*t)+.018*sin(81.55*t);
        }
        float3 LiftTemperature()
        {
            return lerp(float3(1,.255,.067),float3(1,.594,.283),smoothstep(-1.32,-.43,_LiftClock.y));
        }
        Radiance BlendVapor(VaporRay ray,float4 albedo,float travel,bool fixedGround,float3 displacement)
        {
            float exposure=_ExposureTexture.Load(int3(0,0,0)).x;
            if(!(exposure>0))exposure=1;
            float3 site=ray.origin+travel*ray.dir-displacement;
            float3 old=mul(_LiftPrevious,float4(site,1)).xyz;
            float2 last=.5+float2(.5,-.5)*old.xy/max(.003,old.z);
            float2 mv=(ray.uv-last)*_SolF[11].w;
            if(fixedGround){
                // Fixed launch volumes use the orthonormal pad frame, in metres.
                float3 drift=mul(displacement,(float3x3)_LiftLocal);
                mv=SolMotionAt(ray.uv,ray.world*travel-drift,1);
            }
            if(_LiftClock.w<.895){
                float2 uv=ray.uv-SolJitterUv;
                float2 moments=_SolCloudMoments.SampleLevel(sol_linear_clamp_sampler,uv,0);
                if(moments.y>1e-8 && moments.x>1e-8){
                    float cloud=4096*moments.y/moments.x;
                    float alpha=_SolCloud.SampleLevel(sol_linear_clamp_sampler,uv,0).w;
                    albedo*=1-saturate(alpha)*smoothstep(.74,1.24,travel/max(.01,cloud));
                }
            }
            // A bright but optically thin jet must contribute motion too.
            // Otherwise an upscaler drags its core with the distant ground.
            float energy=dot(albedo.rgb,float3(.298,.591,.111));
            float ownership=max(saturate(albedo.a),.774*smoothstep(.45,3.1,energy));
            Radiance o;
            o.color=float4(min(5800,exposure*max(0,albedo.rgb)),saturate(albedo.a));
            o.motion=float4(clamp(mv,-.99,.99)*float2(1,-1)*ownership,0,ownership);
            return o;
        }
        float LiftEddy(float3 p)
        {
            return _LiftNoise.SampleLevel(sol_linear_repeat_sampler,(p+.5)/64,0);
        }
        float LiftBillow(float3 p)
        {
            float a=LiftEddy(p);
            float b=LiftEddy(p.yzx*2.26+7.453);
            float c=LiftEddy(p.zxy*5.61-11.72);
            return .56*a+.29*b+.15*c;
        }
        // Use the resident weather volume for fluid cells. RG encode
        // inverted distances to coarse/fine sites, BA supply slower and
        // faster perturbations. No per-shot texture allocation or upload.
        float4 LiftFold(float3 p,float lod)
        {
            return _SolMist.SampleLevel(sol_linear_repeat_sampler,p,lod);
        }
        float3 LiftTurn(float3 p)
        {
            return p.yzx-(2./3.)*dot(p,1);
        }
        // Sub-pixel heat shimmer on hardware or terrain behind a hot layer.
        // The launch pass runs after opaque lighting. Read the private scene,
        // never the HDRP target receiving the blend. Confirm the displaced
        // sample is behind the hot air before allowing it to cross an edge.
        void LiftHeatHaze(VaporRay ray,float travel,float strength,float2 eddy,
                          inout float4 medium,inout float distanceWeight)
        {
            if(_LiftClock.z<1 || strength<.014 || medium.a>.966)return;
            float2 uv=ray.uv-SolJitterUv;
            float2 distortion=clamp(.00092*strength*eddy/SolLens(),-.0041,.0041);
            float2 displaced=uv+distortion;
            float z=_SolGroundDepth.SampleLevel(sol_point_clamp_sampler,displaced,0);
            float4 behind=_SolScene.SampleLevel(sol_linear_clamp_sampler,displaced,0);
            float scene=SolNear*SolFar/(SolNear+z*(SolFar-SolNear));
            float depth=travel*dot(ray.world,SolF);
            float allow=smoothstep(.018,.407,scene-depth)*SolFall(538,1780,scene);
            allow*=smoothstep(.08,.58,length(distortion*SolSize));
            float alpha=(1-medium.a)*min(.573,.613*strength)*allow;
            medium+=float4(max(0,behind.rgb),1)*alpha;
            distanceWeight+=travel*alpha;
        }
        #include "../Launch/LaunchExhaust.hlsl"
        #include "../Launch/LaunchSteam.hlsl"
        ENDHLSL

        Pass
        {
            Name "Combustion"
            HLSLPROGRAM
            #pragma vertex LiftVolumeVert
            #pragma fragment Exhaust
            ENDHLSL
        }
        Pass
        {
            Name "Deluge"
            HLSLPROGRAM
            #pragma vertex LiftVolumeVert
            #pragma fragment Steam
            ENDHLSL
        }
        Pass
        {
            Name "Condensation"
            HLSLPROGRAM
            #pragma vertex LiftVolumeVert
            #pragma fragment Condensate
            ENDHLSL
        }
        Pass
        {
            Name "Air"
            HLSLPROGRAM
            #pragma vertex LiftVolumeVert
            #pragma fragment LaunchAir
            ENDHLSL
        }
        Pass
        {
            Name "Water droplets"
            HLSLPROGRAM
            #pragma vertex LiftDropVertex
            #pragma fragment LiftDropFrag
            ENDHLSL
        }
    }
}
