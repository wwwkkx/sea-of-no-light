Shader "Hidden/SOL/Helios"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off
        ZTest Always
        ZWrite Off
        HLSLINCLUDE
        #pragma target 5.0
        #include "../Planets/HeliosOrbit.hlsl"
        #include "../Planets/HeliosWeather.hlsl"
        #include "../Planets/HeliosStone.hlsl"
        #include "../Planets/HeliosSun.hlsl"
        Texture2D<float4> _SolScene, _SolCloud;
        Texture2D<float2> _SolCloudMoments;
        Texture2D<float4> _ExposureTexture;
        #include "../Renderer/Occlusion.hlsl"

        float4 HlScene(SolVary i):SV_Target {
            float3 ray=SolDir(i.uv+SolJitterUv);
            float range;
            float3 rgb;
            [branch] if(SolBody==8)rgb=HsSun(ray,range);
            else rgb=HlOrbit(ray,range);
            return float4(rgb,log2(1+range*dot(ray,SolF)));
        }
        float HlViewZ(float3 ray,float logZ) {
            float z=exp2(logZ)-1;
            float t=SolEyeToGround(ray);
            float exact=t*dot(ray,SolF);
            if(t>0 && abs(exact-z)<.015*exact+.01)return exact;
            return z;
        }
        struct HlCloudTargets {
            float4 rgb:SV_Target0;
            float2 moments:SV_Target1;
        };
        HlCloudTargets HlClouds(SolVary i) {
            float3 ray=SolDir(i.uv+SolJitterUv);
            float ground=_SolGroundDepth.SampleLevel(sol_point_clamp_sampler,i.uv,0);
            float z=ground>0?SolLinearDepth(ground):HlViewZ(ray,_SolScene.SampleLevel(sol_point_clamp_sampler,i.uv,0).a);
            float dist=min(1e9,z/max(.01,dot(ray,SolF)));
            // Interleaved samples spread the integration phase over a 3x3
            // neighbourhood. The camera jitter adds a temporal subsequence.
            float phase=52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715)));
            float jitter=.011+.978*frac(phase+dot(SolJitter,float2(.553,.376)));
            HlCloudTargets o;
            o.rgb=HlMarch(ray,dist,jitter,o.moments);
            return o;
        }
        struct HlOut {
            float4 rgb:SV_Target0;
            float2 motion:SV_Target1;
            float depth:SV_Depth;
        };
        HlOut HlResolve(SolVary i) {
            i.uv.y=1-i.uv.y;
            i.pos.y=SolSize.y-i.pos.y;
            float2 uv=i.uv+SolJitterUv;
            float3 ray=SolDir(uv);
            float4 scene=_SolScene.Load(int3((int2)i.pos.xy,0));
            float ground=_SolGroundDepth.Load(int3((int2)i.pos.xy,0));
            bool terrain=ground>0 && !HlGas && SolEye.y<130000;
            float z=terrain?SolLinearDepth(ground):HlViewZ(ray,scene.a);
            bool sky=z>1e12;
            float dist=sky?1e9:z/max(.01,dot(ray,SolF));
            float3 rgb=scene.rgb;
            float3 p=SolReconstruct(uv,z);
            float3 normal=normalize(cross(ddx(p),ddy(p))+float3(0,0,-.0000001));
            normal*=dot(normal,p)>0?-1:1;
            [branch] if(terrain && z<4500){
                float angle=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
                rgb*=SolScreenLighting(i.uv,z,p,normal,angle);
            }
            [branch] if(SolBody!=8)rgb=HlAtmosphere(ray,dist,rgb,sky);
            float2 velocity=SolMotionAt(uv,ray*dist,sky?0:1);
            float depth=sky?0:SolDeviceZ(z);
            [branch] if(!HlVacuum && SolBody!=8 && SolEye.y<420000) {
                float2 moments;
                float4 layer=SolUpsampleCloud(i.uv,scene.a,moments);
                rgb=layer.rgb+(1-layer.a)*rgb;
                [branch] if(moments.y>.002 && moments.x>1e-8){
                    float range=4096*moments.y/moments.x;
                    if(!HlGas)range=min(range,dist);
                    float3 previous=ray*range-HlDrift()*(SolTime-_SolF[10].w);
                    float2 flow=SolMotionAt(uv,previous,1);
                    float weight=smoothstep(.13,.91,moments.y);
                    velocity=lerp(velocity,flow,weight);
                    depth=lerp(depth,SolDeviceZ(range*dot(ray,SolF)),smoothstep(.77,.995,moments.y));
                }
            }
            float exposure=_ExposureTexture.Load(int3(0,0,0)).x;
            if(!(exposure>0))exposure=1;
            HlOut o;
            o.rgb=float4(clamp(rgb*exposure,0,64000),1);
            o.motion=velocity*float2(1,-1);
            o.depth=depth;
            return o;
        }
        ENDHLSL
        Pass
        {
            Name "Planet"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment HlScene
            ENDHLSL
        }
        Pass
        {
            Name "Cloud deck"
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment HlClouds
            ENDHLSL
        }
        Pass
        {
            Name "Radiance"
            ZWrite On
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment HlResolve
            ENDHLSL
        }
        Pass
        {
            Name "Distant sky"
            ZTest Equal
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment HlScene
            ENDHLSL
        }
        Pass
        {
            Name "Regolith"
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex HlLandVert
            #pragma fragment HlLandFrag
            ENDHLSL
        }
        Pass
        {
            Name "Coronal loops"
            ColorMask RGB
            Blend One One
            HLSLPROGRAM
            #pragma vertex HsArc
            #pragma fragment HsGlow
            ENDHLSL
        }
    }
    Fallback Off
}
