Shader "Hidden/SOL/MinorBodies"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Pass
        {
            Name "Catalogue"
            ZTest Always ZWrite Off Cull Off
            ColorMask RGB
            Blend One One
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex MinorVertex
            #pragma fragment MinorFragment
            #include "../Renderer/Frame.hlsl"
            StructuredBuffer<float4> _SmallStates;
            float _SmallDay;
            struct MinorVary
            {
                float4 pos:SV_POSITION;
                float2 uv:TEXCOORD0;
                float3 flux:TEXCOORD1;
            };
            // Orbit elements are ecliptic X,Z,Y. Compress radius only on
            // the interactive chart. Never draw a trajectory or a guide arc.
            float4 _MinorDistances[10];
            float ProjectAu(float r)
            {
                if(r>=_MinorDistances[9].x)return 30.3+8.5*log2(1+(r-30.1)*.05);
                int k=0;
                [unroll]for(int i=1;i<=8;i++)k+=(r>=_MinorDistances[i].x)?1:0;
                float3 a=_MinorDistances[k].xyz,b=_MinorDistances[k+1].xyz;
                float h=b.x-a.x,t=saturate((r-a.x)/h);
                return lerp(a.y,b.y,t*t*(3-2*t))+h*t*(1-t)*((1-t)*a.z-t*b.z);
            }
            MinorVary MinorVertex(uint v:SV_VertexID,uint id:SV_InstanceID)
            {
                float4 p=_SmallStates[3*id], q=_SmallStates[3*id+1], data=_SmallStates[3*id+2];
                float M=SolTau*(frac(.5+(data.x+_SmallDay*data.y)/SolTau)-.5);
                float E=M+.85*p.w*sign(M);
                [unroll]for(int j=0;j<6;j++)E-=(E-p.w*sin(E)-M)/(1-p.w*cos(E));
                float3 body=p.xyz*(cos(E)-p.w)+q.xyz*sin(E);
                float au=length(body);
                body*=ProjectAu(au)/max(au,.001);
                float3 rel=body-SolEye;
                float3 camera=SolCamera(rel);
                float d=length(rel);
                float3 ray=rel/max(.001,d);
                float visible=smoothstep(.4,1.5,camera.z);
                [unroll]for(int i=0;i<10;i++){
                    float4 b=_SolF[i==9?68:23+i];
                    float3 v0=b.xyz-SolEye;
                    float t=dot(ray,v0);
                    float3 delta=v0-t*ray;
                    if(t>0 && t<d && dot(delta,delta)<b.w*b.w)visible=0;
                }
                // Magnitudes set a restrained visual ranking, not a naked-eye
                // prediction. Most of these objects need a telescope.
                float3 hue=q.w>30?float3(.47,.7,1.):q.w>4.6?float3(.73,.5,.34):float3(.89,.78,.68);
                float rank=saturate(.82-.069*(data.z-(q.w>30?3:8)));
                float intensity=(.018+.091*rank*rank)*visible;
                float2 uv=float2(v==1 || v==2 || v==4, v==2 || v>=4)*2-1;
                float r=(1.38+rank*1.03)*clamp(SolSize.y/950,.76,1.7);
                MinorVary o;
                o.pos=SolProject(rel);
                o.pos.xy+=uv*(2*r*SolInv)*o.pos.w;
                o.uv=uv;
                o.flux=hue*intensity;
                return o;
            }
            float4 MinorFragment(MinorVary i):SV_Target
            {
                return float4(i.flux*exp2(-7.3*dot(i.uv,i.uv)),0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
