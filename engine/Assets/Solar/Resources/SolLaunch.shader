Shader "Hidden/SOL/AresW"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off
        HLSLINCLUDE
        #pragma target 5.0
        #include "../Renderer/Frame.hlsl"
        float4x4 _LiftPose,_LiftPrevious,_LiftShadow,_LiftLarge,_LiftClose,_LiftStation,_LiftWing;
        float4 _LiftSun,_LiftKey,_LiftAmbient,_LiftClock,_LiftHeat,_LiftSurface,_LiftDim;
        float4 _LiftPrimary,_LiftAlbedo,_LiftWork,_LiftSpots,_LiftDrive,_LiftPixel;
        float4 _LiftFixtures[18],_LiftTasks[27],_LiftDuty;
        float4 _LiftFlowState,_LiftThermal,_LiftChambers;
        Texture3D<float> _LiftNoise;
        Texture2D<float4> _LiftPatina;
        SamplerState sampler_LiftPatina;
        Texture2D<float4> _LiftFleetColor,_LiftFleetNormal;
        SamplerState sampler_LiftFleetColor;
        float _LiftFleetActive;
        #include "../Launch/Mixture.hlsl"
        Texture2D<float4> _LiftContact;
        Texture2D<float4> _RangeSurface;
        float _RangeLighting;
        float4 _Beam[6];
        float4 _SpillEye,_RockLight[4];
        Texture2D<float> _RockDepth;
        Texture2D<float4> _DiscAtHull;
        SamplerState sampler_DiscAtHull;
        bool SolLastReceiver()
        {
            return _LiftClock.w>.5 && abs(_LiftClock.y)<.0001 &&
                   _LiftClock.x>=196.0415 && _LiftClock.x<244.876;
        }
        bool CrossingLight()
        {
            return _LiftClock.w>.5 && abs(_LiftClock.y)<.0001 &&
                _LiftClock.x>=152.375 && _LiftClock.x<182.16665;
        }
        float3 ApparentHull(float3 p)
        {
            if(!SolLastReceiver())return p;
            return p+float3(dot(_Beam[3].xyz,p),dot(_Beam[4].xyz,p),dot(_Beam[5].xyz,p));
        }
        Texture2D<float> _LiftBroadMap,_LiftDetailMap,_SolGroundDepth,_LiftInsertMap;
        float4x4 _LiftInsert;
        float4 _LiftMicroDim;

        struct FlightVertex
        {
            float3 p:POSITION;
            float3 n:NORMAL;
            float4 paint:COLOR;
            float2 uv:TEXCOORD0;
            float4 transfer:TEXCOORD1;
        };
        struct Payload
        {
            float4 pos:SV_POSITION;
            float3 rel:TEXCOORD0;
            float3 normal:TEXCOORD1;
            float3 tint:TEXCOORD2;
            float2 uv:TEXCOORD3;
            float3 model:TEXCOORD4;
            nointerpolation uint material:TEXCOORD5;
            float3 corner:TEXCOORD6;
            float4 transfer:TEXCOORD7;
        };
        Payload FlightVert(FlightVertex v)
        {
            Payload o;
            o.rel=mul(_LiftPose,float4(v.p,1)).xyz;
            o.pos=SolProject(ApparentHull(o.rel));
            o.normal=normalize(mul((float3x3)_LiftPose,v.n));
            float3 c=v.paint.rgb;
            o.tint=c*(.01252287+c*(.68217111+.30530601*c));
            uint code=(uint)round(255*v.paint.a);
            o.material=code&31u;
            o.corner=float3((code>>6)&1u,(code>>7)&1u,(code>>5)&1u);
            o.uv=v.uv;
            o.model=v.p;
            o.transfer=v.transfer;
            return o;
        }
        float CoverageFrag(Payload i):SV_Target
        {
            // A chain-link fence is the only non-opaque finish. Leave its
            // coverage to the filtered wire mask in the material pass.
            if(i.material==24u)discard;
            return 0;
        }
        struct Blocker
        {
            float4 pos:SV_POSITION;
            float depth:TEXCOORD0;
        };
        Blocker ShadowVert(FlightVertex v)
        {
            Blocker o;
            float3 world=mul(_LiftPose,float4(v.p,1)).xyz;
            float4 l=mul(_LiftShadow,float4(world,1));
            // In a work-light projection w grows with distance from the
            // fixture. Clip the housing itself before it can occlude its own
            // emitters. Orthographic sunlight always uses w = 1.
            float z=_LiftSpots.x>.5?l.w-.023:.5;
            o.pos=float4(l.xy,z,l.w);
            // The thin wire mesh has less coverage than a shadow texel.
            // Its posts, concrete sill and rail still cast solid shadows.
            bool openMesh=((uint)round(255*v.paint.a)&31u)==24;
            o.depth=openMesh?0:.5+l.z*.5;
            return o;
        }
        float ShadowFrag(Blocker i):SV_Target
        {
            return saturate(i.depth);
        }
        // The visible receiver pass uses the full vertex transform below.
        struct Shift
        {
            float4 pos:SV_POSITION;
            float3 previous:TEXCOORD0;
        };
        Shift VelocityVert(FlightVertex v)
        {
            Shift o;
            float3 rel=mul(_LiftPose,float4(v.p,1)).xyz;
            o.pos=SolProject(ApparentHull(rel));
            o.pos.y=-o.pos.y;
            o.previous=mul(_LiftPrevious,float4(v.p,1)).xyz;
            return o;
        }
        struct Movement
        {
            float4 untouched:SV_Target0;
            float2 motion:SV_Target1;
        };
        Movement VelocityFrag(Shift i)
        {
            int2 pixel=int2(i.pos.x,SolSize.y-i.pos.y);
            float current=_SolGroundDepth.Load(int3(pixel,0));
            clip(max(current*.000061,1.e-9)-abs(i.pos.z-current));
            float2 now=(i.pos.xy+SolJitter)*SolInv;
            float2 before=.5+.5*i.previous.xy/max(.001,i.previous.z);
            Movement o;
            o.untouched=0;
            o.motion=clamp(now-before,-.99,.99)*_SolF[11].w;
            return o;
        }
        #include "../Launch/LaunchSurface.hlsl"
        Texture2D<float4> _GateInput;
        float4 _GateParams;
        float4 GateVertex(uint i:SV_VertexID):SV_POSITION
        {
            return float4(float2((i<<1)&2,i&2)*float2(2,-2)+float2(-1,1),0,1);
        }
        float GateCircle(float depth)
        {
            float range=max(.001,exp2(depth)-1.);
            float circle=_GateParams.y*(1.-_GateParams.x/range);
            return clamp(circle,-_GateParams.z,_GateParams.z);
        }
        float4 GateFragment(float4 position:SV_POSITION):SV_Target
        {
            int2 id=(int2)position.xy;
            float4 source=_GateInput.Load(int3(id,0));
            float signedC=GateCircle(source.a);
            float radius=abs(signedC);
            if(radius<.47)return source;
            float3 sum=source.rgb;
            float weight=1;
            float2 axis=float2(.91587,.40148);
            float2 uv=position.xy*SolInv;
            // A blocked ray cannot carry the in-focus edge to the far bank.
            // Depth-class rejection also keeps out-of-focus wire harnesses
            // from substituting the sky for black paint at a silhouette.
            [loop] for(int j=0;j<21;j++){
                float lengthPx=radius*sqrt((j+.5)/21.);
                float2 at=uv+axis*lengthPx*SolInv;
                float4 tap=_GateInput.SampleLevel(sol_linear_clamp_sampler,at,0);
                float b=GateCircle(tap.a);
                float support=smoothstep(-.74,.54,abs(b)-lengthPx);
                float cover=1.-smoothstep(.51,1.96,abs(b-signedC)/(.79+.57*radius));
                float valid=lerp(.113,1.,cover)*support;
                valid*=1.-smoothstep(.03,.39,-signedC*b);
                sum+=tap.rgb*valid;
                weight+=valid;
                axis=float2(-.73736888*axis.x-.675490294*axis.y,.675490294*axis.x-.73736888*axis.y);
            }
            return float4(lerp(source.rgb,sum/max(weight,.0001),smoothstep(.47,1.32,radius)),source.a);
        }
        ENDHLSL

        Pass
        {
            Name "Vehicle and grounds"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex FlightVert
            #pragma fragment FlightFrag
            ENDHLSL
        }
        Pass
        {
            Name "Direct light"
            ZTest Always ZWrite Off
            Blend One One
            BlendOp Max
            ColorMask R
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            ENDHLSL
        }
        Pass
        {
            Name "Rigid-body motion"
            ZTest Always ZWrite Off
            ColorMask 0 0
            ColorMask RG 1
            HLSLPROGRAM
            #pragma vertex VelocityVert
            #pragma fragment VelocityFrag
            ENDHLSL
        }
        Pass
        {
            Name "Receiver depth and single bounce"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex FlightVert
            #pragma fragment ContactFrag
            ENDHLSL
        }
        Pass
        {
            Name "Opaque hardware prepass"
            ZTest LEqual ZWrite On
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex FlightVert
            #pragma fragment CoverageFrag
            ENDHLSL
        }
        Pass
        {
            Name "Finite aperture"
            ZTest Always ZWrite Off
            HLSLPROGRAM
            #pragma vertex GateVertex
            #pragma fragment GateFragment
            ENDHLSL
        }
    }
}
