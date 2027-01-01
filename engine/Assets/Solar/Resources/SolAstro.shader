Shader "Hidden/SOL/Observatory"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off
        HLSLINCLUDE
        #pragma target 5.0
        #include "../Renderer/Orbits.hlsl"
        #include "../Ephemeris/Vehicle.hlsl"
        Texture2D<float4> _ExposureTexture;

        float4 AstroExposure(float3 c)
        {
            float scale=_ExposureTexture.Load(int3(0,0,0)).x;
            if(!(scale>0))scale=1;
            return float4(clamp(c*scale,0,64000),1);
        }

        float2 AstroVelocity(float3 q,float3 old)
        {
            float2 a=q.xy/(max(1.e-6,q.z)*float2(_AstroView[0].w,_AstroView[1].w));
            float2 b=old.xy/(max(1.e-6,old.z)*float2(_AstroView[8].w,_AstroView[9].w));
            return clamp((a-b)*float2(.5,-.5),-.99,.99)*_AstroView[5].w;
        }

        struct SensorPixel
        {
            float4 col:SV_Target0;
            float2 flow:SV_Target1;
            float farZ:SV_Depth;
        };
        SensorPixel AstroSensor(SolVary i)
        {
            i.uv.y=1-i.uv.y;
            float2 uv=i.uv+SolJitterUv;
            float2 q=(uv*float2(2,-2)+float2(-1,1))*float2(_AstroView[0].w,_AstroView[1].w);
            float3 ray=normalize(float3(q,1));
            float3 icrs=_AstroView[0].xyz*ray.x+_AstroView[1].xyz*ray.y+_AstroView[2].xyz*ray.z;
            int group=(int)_AstroView[2].w;
            float pixel=2*SolInv.y*_AstroView[1].w;
            // The naked-eye camera uses a narrower point response than
            // the high-sensitivity finder. Both sample the same directions.
            float footprint=pixel;
            if(group>0)footprint*=clamp(.82+.00081*SolOutput.y,1.36,2.51);
            float gain=group>0?1.83:_AstroView[3].w==0 && _AstroView[4].w==3?1.28:.53;
            float3 c=float3(.00021,.00034,.00062)+AstroStarlight(icrs,footprint,group)*gain;
            // The star catalogue deliberately omits transient foreground
            // objects. Planetary and spacecraft cameras include them.
            float range=1e15;
            [branch] if(group==0)AstroObjects(ray,pixel,.81,c,range);
            float3 old=_AstroView[19].xyz*ray.x+_AstroView[20].xyz*ray.y+_AstroView[21].xyz*ray.z;
            SensorPixel o;
            o.col=AstroExposure(c);
            o.flow=AstroVelocity(ray,old);
            o.farZ=0;
            return o;
        }

        struct VehiclePixel
        {
            float4 col:SV_Target0;
            float2 flow:SV_Target1;
        };
        VehiclePixel AstroVehicle(VehicleVary i)
        {
            VehiclePixel o;
            o.col=AstroExposure(AstroFinish(i));
            o.flow=AstroVelocity(i.now,i.old);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Observatory"
            ZWrite On
            ZTest Always
            HLSLPROGRAM
            #pragma vertex SolTriangle
            #pragma fragment AstroSensor
            ENDHLSL
        }
        Pass
        {
            Name "Spacecraft"
            ZWrite On
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex AstroHull
            #pragma fragment AstroVehicle
            ENDHLSL
        }
        Pass
        {
            Name "SolarShadow"
            ColorMask R
            ZWrite Off
            ZTest Always
            Blend One One
            BlendOp Min
            HLSLPROGRAM
            #pragma vertex AstroOccluder
            #pragma fragment AstroShadowDepth
            ENDHLSL
        }
    }
}
