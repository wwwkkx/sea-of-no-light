Shader "Hidden/SOL/SmallBody"
{
    SubShader
    {
        Tags { "RenderPipeline"="HDRenderPipeline" }
        Cull Off
        HLSLINCLUDE
        #pragma target 5.0
        #include "../Deep/Radiance.hlsl"
        StructuredBuffer<float3> _RockVB;
        StructuredBuffer<float4> _RockInstances;
        float4 _RockLight[4];
        float4 _SpillOrigin;
        Texture2D<float> _RockDepth;
        Texture2D<float4> _RockImage;
        SamplerState sampler_RockImage;
        float3 RockTurn(float4 q,float3 p){return p+2*cross(q.xyz,cross(q.xyz,p)+q.w*p);}
        float3 LightPoint(float3 world)
        {
            float3 t=(world-_RockLight[0].xyz)/_RockLight[0].w;
            return float3(dot(_RockLight[1].xyz,t),dot(_RockLight[2].xyz,t),dot(_RockLight[3].xyz,t));
        }
        struct RockV
        {
            float4 pos:SV_POSITION;
            float3 at:TEXCOORD0;
            float3 n:TEXCOORD1;
            float3 p:TEXCOORD2;
            float3 light:TEXCOORD3;
            nointerpolation float3 details:TEXCOORD4;
            float3 deposits:TEXCOORD5;
            float3 metric:TEXCOORD6;
            float bounce:TEXCOORD7;
            float plane:SV_ClipDistance0;
        };
        RockV Boulder(uint v:SV_VertexID,uint id:SV_InstanceID)
        {
            float4 sphere=_RockInstances[4*id];
            float4 q=_RockInstances[4*id+1];
            float4 axes=_RockInstances[4*id+2];
            float4 traits=_RockInstances[4*id+3];
            float3 p=_RockVB[v*3];
            float3 ng=_RockVB[v*3+1];
            // Unique, bounded changes to each large shard in the fragment
            // corridor. The shadow and picture passes call the same function.
            if(FarBody==-4 && sphere.w>44.0){
                float3 key=frac(traits.y*float3(.13317,.42587,.8281))*2-1;
                float3 axis=normalize(key+.0005);
                float h=dot(axis,p);
                float wave=dot(p.zxy,axis*5.319)+key.x*12;
                float dh=.051*sin(wave)+.034*sin(13.7*h+wave*.4);
                float cleave=max(0,h-.431-.16*key.y);
                p=p*(1+dh)-axis*cleave*.43;
                float3 g=.27*cos(wave)*axis.yzx+.46*cos(13.7*h+wave*.4)*axis;
                ng=normalize(ng-(g-dot(g,ng)*ng)*.52+axis*step(.0001,cleave)*.25);
            }
            float a=traits.x*FarTime;
            float3 nw=RockTurn(q,ng/axes.xyz);
            nw.yz=SolTurn(nw.yz,a);
            float3 orient=RockTurn(q,p*axes.xyz);
            orient.yz=SolTurn(orient.yz,a);
            float3 world=sphere.xyz+sphere.w*orient;
            RockV o;
            o.pos=SolProject(world-FarObserver);
            o.at=world-FarObserver;
            o.p=p;
            o.n=nw;
            o.light=LightPoint(world);
            o.details=float3(axes.w,traits.yz);
            o.deposits=_RockVB[v*3+2];
            o.bounce=-1;
            // Binary32 exact integers, unpacked here before interpolation.
            if(FarBody==-3 && o.deposits.z>=2){
                float word=o.deposits.z-2;
                float sky=floor(word/4096.);
                o.deposits.z=sky/2047.;
                float flux=(word-4096*sky)/4095.;
                o.bounce=flux*flux;
            }
            o.metric=orient;
            o.plane=1;
            return o;
        }
        // Two adjacent paraboloids record the actual surface, including
        // limbs and shadows, as seen at the centre of the moving spacecraft.
        RockV MineralProbe(uint v:SV_VertexID,uint id:SV_InstanceID)
        {
            RockV o=Boulder(v,id>>1);
            o.at-=_SpillOrigin.xyz;
            float signZ=(id&1u)?1:-1;
            float dist=max(1.,length(o.at));
            float side=o.at.z*signZ;
            float2 st=o.at.xy/(dist+max(0,side));
            o.plane=side;
            o.pos=float4(.5*(signZ+st.x),st.y,1./(1.+.001*dist),1.);
            return o;
        }
        struct SolDepth {float4 pos:SV_POSITION;float depth:TEXCOORD0;};
        SolDepth ShadowBoulder(uint v:SV_VertexID,uint id:SV_InstanceID)
        {
            RockV s=Boulder(v,id);
            SolDepth o;
            o.pos=float4(s.light.xy*.74,.5,1);
            o.depth=s.light.z*.37+.5;
            return o;
        }
        float RockDepth(SolDepth i):SV_Target{return i.depth;}
        float ShadeRock(float3 coord,float slope)
        {
            if(_RockLight[1].w<=0)return 1;
            float2 uv=coord.xy*float2(.37,-.37)+.5;
            if(max(abs(uv.x-.5),abs(uv.y-.5))>.498)return 1;
            float texel=_RockLight[1].w;
            float3 dx=ddx(coord),dy=ddy(coord);
            float det=dx.x*dy.y-dx.y*dy.x;
            float2 gradient=float2(dx.z*dy.y-dy.z*dx.y,dx.z*dy.x-dy.z*dx.x);
            gradient=clamp(gradient*sign(det)/max(1.e-16,abs(det)),-2.63,2.63);
            float eye=coord.z*.37+.5+texel*(.47+.78*(1-slope));
            float shadow=0;
            [unroll]for(int j=0;j<6;j++){
                float a=(.43+j)*1.04719755;
                float2 d=float2(cos(a),sin(a))*texel*(.38+.132*j);
                float z=_RockDepth.SampleLevel(sol_linear_clamp_sampler,uv+d,0);
                shadow+=smoothstep(-.44*texel,.38*texel,eye+dot(gradient,d)-z);
            }
            return shadow*(1./6.);
        }
        // Independent sub-metre relief. Optical colour is sampled only where
        // the mission mosaic contains data. Unsurveyed southern latitudes
        // continue as an explicit visual fit, never copied mirror terrain.
        float3 ColdMap(float3 pos,float grains,bool pluto)
        {
            float3 n=normalize(pos);
            float2 uv=float2(frac(.5+atan2(n.x,n.z+1.e-12)/SolTau),.5+asin(clamp(n.y,-1,1))/SolPi);
            float3 base=pluto?float3(.328,.214,.162):float3(.283,.278,.262);
            float lod=clamp(log2(max(1.,length(fwidth(n))*351)),0,6);
            float3 painted=_RockImage.SampleLevel(sampler_RockImage,uv,lod).rgb;
            float3 fitted=base*(.735+.409*grains+.065*SolNoise(pos*19.3));
            // Fade coverage in the *geographic* frame so the compositing
            // boundary cannot rotate or flash with the observer. Missing
            // black pixels in the original New Horizons mosaics and their
            // dim edge halos must not become fictitious dark coastlines.
            float3 broad=_RockImage.SampleLevel(sampler_RockImage,uv,max(lod,5.6)).rgb;
            float latConfidence=pluto?smoothstep(.151,.377,uv.y):smoothstep(.322,.445,uv.y);
            float trust=latConfidence*smoothstep(.023,.165,SolMax(broad));
            trust*=smoothstep(.005,.046,SolMax(painted));
            if(!pluto)trust=max(trust,smoothstep(.682,.811,uv.y));
            float rift=.5+.5*SolNoise(17.8*n+.83*grains);
            fitted*=.89+.22*rift;
            if(pluto)painted=lerp(dot(painted,float3(.25,.58,.17)),painted,.674);
            return lerp(fitted,painted,trust);
        }
        float3 DetailNormal(float3 p,float3 n,float height,float seed)
        {
            float3 x=ddx(p),y=ddy(p);
            float3 tx=cross(y,n),ty=cross(n,x);
            float determinant=dot(x,tx);
            float3 hf=sign(determinant)*(ddx(height)*tx+ddy(height)*ty);
            float3 g=hf/max(1.e-12,abs(determinant));
            return normalize(n-g*rsqrt(1+dot(g,g)*1.24));
        }
        // Small unsurveyed pits only. Every candidate and its feathered
        // lip fit inside one cell, so picking a new cell cannot make a
        // partial crater jump. x=height, y=occlusion, z=exposed rim.
        float3 RockPit(float3 q,float footprint,float select)
        {
            float3 cell=floor(q+.5);
            float seed=dot(cell,float3(.3137,1.2793,5.9713));
            float4 j=frac(seed*float4(13.7393,7.331,4.5837,9.5631));
            j=frac((j.wxyz+j.zzwy)*(11.97+j.yxzy));
            float radius=.257-.113*j.w;
            float3 off=q-cell-.214*(j.xyz-.5);
            float t=dot(off,off)/(radius*radius);
            float near=SolFall(.037,.182,footprint);
            float density=smoothstep(select,select+.126,j.z)*near*SolFall(1.31,1.98,t);
            float cut=max(0,1.04-t);
            float rim=exp2(-20*(t-1)*(t-1));
            return density*float3(radius*(.041*rim-.157*cut),cut,.44*rim);
        }
        float4 StoneLight(RockV i):SV_Target
        {
            int type=(int)i.details.x;
            float seed=i.details.y;
            bool frost=type==4,metal=type==7;
            float3 p=i.p;
            float3 n=normalize(i.n);
            float3 view=normalize(-i.at);
            float3 geometric=normalize(cross(ddy(i.at),ddx(i.at))+1.e-18);
            geometric*=sign(dot(geometric,n));
            float3 local=p*float3(1.31,1,1.63);
            float filterWidth=max(length(ddx(local)),length(ddy(local)));
            float3 q=local*4.15+seed*.69;
            float a=SolNoise(q);
            float3 fold=float3(a,SolNoise(q+5.77),SolNoise(q-4.13));
            float3 vein=local*9.8+fold*1.86+seed;
            float ridge=SolNoise(vein);
            float detail=SolNoise(vein*3.7+fold*3.14);
            float small=SolNoise(local*117+detail*1.83);
            float grit=SolNoise(local*389);
            float fMedium=SolFall(.006,.028,filterWidth);
            float fSmall=SolFall(.002,.009,filterWidth);
            float fGrain=SolFall(.00037,.003,filterWidth);
            float scar=1-smoothstep(.006,.043+filterWidth*1.73,abs(ridge-.394));
            float ledge=1-abs(2*detail-1);
            float rugged=fMedium*(.0032*ledge+.002*detail)+fSmall*.0014*small+fGrain*.00048*grit;
            float high=.0067*ridge+.011*a+.76*rugged;
            float3 pits=0;
            float split=0,facet=0,glaze=0;
            if(frost){
                // Intersect two systems of near-planar fissures, then
                // feather their edges under the pixel footprint. Separate
                // intact dark glaze and powder without high-frequency noise.
                float3 v=local+seed*.73;
                float plane=dot(v,float3(2.23,-1.07,.62))+.23*a+.029*detail;
                float plane2=dot(v,float3(-.719,2.53,1.77))+.133*ridge;
                float seam=min(abs(frac(plane)-.5),abs(frac(plane2)-.5));
                float far=SolFall(.006,.058,filterWidth);
                // Interrupted joints die into the surrounding powder.
                float joint=far*smoothstep(.269,.63,.61*small+.39*a);
                split=SolFall(.003,.017+filterWidth*1.3,seam)*joint;
                facet=SolFall(.017,.049+filterWidth*1.8,seam)*joint;
                glaze=smoothstep(.42,.82,.68*a+.32*ridge);
                high=.48*high-.0029*split+.00095*facet+.0007*ridge*fSmall;
            }else if(type<5 && FarBody>=0){
                float3 x=p.zxy+.46*seed;
                float3 large=RockPit(x*6.46+.049*fold,filterWidth*6.46,type==3?.738:.52);
                float3 little=RockPit(p*16.34+seed+.036*fold,filterWidth*16.34,.438);
                float3 dust=RockPit(x*39.17+7.1,filterWidth*39.17,.29);
                pits=large+little+dust;
                high+=large.x/6.46+little.x/16.34+dust.x/39.17;
            }
            if(metal)high+=.032*smoothstep(.393,.716,ridge);
            if(type==5 || type==6)high*=.14;
            float talus=0,gravel=.5;
            if(FarBody==-3){
                // Ice-cemented ridges and finer unconsolidated debris. Fade
                // the small slopes under a pixel or near the smooth saddle.
                float3 steppe=p*float3(50.3,64.2,73.1)+fold*1.12;
                float mound=SolNoise(steppe+detail*.43);
                float3 dust=p*196.7+1.47*float3(ridge,mound,detail);
                gravel=lerp(.5,SolNoise(dust),SolFall(.0019,.0067,filterWidth));
                talus=smoothstep(.21,.74,.68*detail+.32*ridge);
                high=(.112*high+fMedium*(.00076*ridge+.00117*mound)+
                    fSmall*(.000724*small+.00067*gravel)+.000221*fGrain*grit)*
                    (.54+.63*talus)*(1-.63*i.deposits.y);
            }
            if(FarBody==-2)high=.41*high+fSmall*.00059*small;
            // Derivatives must be in the same rotated metric as the normal.
            // Using object-space slopes with a world normal swims as it turns.
            float3 shade=DetailNormal(i.metric,n,high,seed);
            float3 gn=normalize(lerp(n,geometric,(frost?.46:FarBody==-3?.13:.29)*fMedium));
            n=normalize(gn+shade-n);
            float lambert=dot(n,SolSun);
            float nl=saturate(lambert),nv=saturate(dot(n,view));
            float shadow=ShadeRock(i.light,saturate(dot(gn,SolSun)));
            float ao=(.78+.22*saturate(.65+detail-ridge))*(1-.27*saturate(pits.y));
            float material=clamp(.28+.65*a+.24*detail+.13*ridge+.15*small*fSmall,.12,1.39);
            float3 dye=type==0?float3(.164,.159,.154):
                       type==1?float3(.267,.239,.212):
                       type==2?float3(.096,.094,.093):
                       type==3?float3(.247,.112,.065):
                       type==4?float3(.491,.59,.643):
                       type==7?float3(.198,.175,.153):.31;
            float3 albedo=dye*material*(.83+.38*fGrain*grit)*i.details.z;
            albedo*=1-.193*pits.y+.463*pits.z;
            if(type==5 || type==6)albedo=ColdMap(p,material,type==5);
            float powder=0;
            if(type==3 && FarBody!=-4){
                float3 km=p*19.48636;
                float2 radial=km.yz+float2(.21,.07);
                float offset=dot(radial*rsqrt(dot(radial,radial)+.001),float2(.19,-.26));
                float distance=abs(km.x+4.76-offset+.326*(ridge-.5));
                powder=SolFall(.398,1.21,distance)*SolFall(3.64,4.79,length(radial));
                albedo*=1+1.04*powder;
            }
            if(type==3 && FarBody==-4)albedo*=float3(.517,.739,1.01);
            if(FarBody==-3){
                powder=i.deposits.y;
                float3 mantle=lerp(float3(.182,.086,.063),float3(.271,.145,.099),
                    saturate(.29+.38*a+.34*detail));
                float3 deposits=lerp(mantle,float3(.271,.198,.159),powder*.81);
                albedo=deposits*i.deposits.x*(.768+.18*small+.115*lerp(.5,grit,fGrain)+.174*gravel);
                albedo*=.88+.14*talus+.128*ao;
                ao=.186+.814*i.deposits.z;
            }else if(FarBody==-2){
                albedo=lerp(float3(.124,.116,.106),float3(.248,.242,.228),saturate(material*.86));
                albedo*=i.deposits.x*(1.-.23*i.deposits.y)*(.77+.31*grit+.105*small);
                ao*=.19+.81*i.deposits.z;
            }else if(FarBody==-4 && !frost){
                albedo=lerp(float3(.044,.036,.034),float3(.163,.119,.094),saturate(material*.85));
                albedo*=i.details.z*i.deposits.x*(1.-.24*i.deposits.y)*(.81+.39*grit);
                ao*=.24+.76*i.deposits.z;
            }
            if(frost){
                float snow=smoothstep(.22,.84,.52*ridge+.34*a+.14*detail);
                float frozen=saturate(.47+.48*frac(seed*2.31)+.22*(a-.6));
                float3 brine=float3(.084,.111,.132);
                float3 minerals=float3(.079,.07,.065);
                albedo=lerp(minerals,brine,frac(seed*1.461));
                albedo=lerp(albedo,float3(.474,.532,.567),(.054+.79*snow)*frozen);
                albedo*=i.details.z*material*(1-.16*scar*fMedium-.41*split+.224*facet);
                albedo*=i.deposits.x*(1.-.27*i.deposits.y)*(.86+.27*grit);
                albedo=lerp(albedo,albedo*float3(.481,.765,.89),.54*glaze);
                ao*=.21+.79*i.deposits.z;
            }
            float slope=nl/max(.061,nl+nv);
            float opposition=.088*exp2(-34*(1-saturate(dot(view,SolSun))));
            float diffuse=lerp(nl,slope*1.13,.57)+opposition*nl;
            float3 halfway=normalize(SolSun+view+1.e-10);
            float nh=saturate(dot(n,halfway));
            float3 spec=metal?float3(.461,.439,.402):frost?float3(.047,.064,.081):float3(.035,.03,.026);
            float rough=metal?.415+.27*small:frost?.167+.234*(1-glaze)+.146*detail:.66;
            float r2=rough*rough; r2*=r2;
            float denom=1-nh*nh*(1-r2);
            float ggx=r2/max(.00002,SolPi*denom*denom);
            float3 f=lerp(spec,1,pow(1-saturate(dot(view,halfway)),5));
            float3 lit=SolKey*shadow*(albedo*diffuse*.313+f*ggx*nl/(4*max(.122,nv+nl-nv*nl)));
            if(frost){
                // Forward scatter is bluer along short paths through the
                // thinnest irregular edges. Prefer the geometric normal so
                // small regolith facets cannot light the whole dark face.
                float wrap=pow(saturate((lambert+.55)/1.55),2);
                float edge=pow(1-saturate(dot(gn,view)),2.21);
                float transport=pow(saturate(-dot(SolSun,view)),3.1);
                float thin=lerp(.164,.89,smoothstep(.12,.85,ridge*.69+small*.31));
                float dist=(1.04-.94*edge)*(2.6-1.72*thin);
                float3 attenuation=exp2(-dist*float3(5.91,2.23,1.43));
                float rim=(.12+.88*shadow)*wrap+.037;
                // Approximate multi-path transmission at a concave
                // silhouette. Direct and scattered light share sun colour.
                float3 source=SolKey*(float3(.045,.091,.118)*rim*.31+
                    transport*(.152+.848*edge)*attenuation*.179*(.67+.33*thin));
                source+=SolKey*float3(.017,.065,.093)*saturate(facet-.78*split)*transport*edge;
                lit+=source*(.42+.58*i.details.z)+.00034;
            }
            float3 reflected=SolAmbient*albedo*(.314+.58*powder);
            if(FarBody==-3){
                // Incident diffuse flux from a three-bounce transport solve.
                // A rock with no irradiated neighbours cannot light up its
                // own night side. For a stock DSK without a solve, use sky.
                if(i.bounce>=0){
                    float3 bounced=SolKey*float3(1,.562,.422)*i.bounce/SolPi;
                    reflected=albedo*(.061*SolAmbient+bounced);
                    // The form factors have already accounted for cavity
                    // visibility. Do not apply the sky fraction to them again.
                    return float4(lit*(.57+.43*ao)+reflected,log2(1+abs(dot(i.at,SolF))));
                }
                reflected*=.21;
            }
            if(FarBody==-4)reflected+=SolAmbient*(.009+.007*material)*ao;
            return float4((lit+reflected)*ao,log2(1+abs(dot(i.at,SolF))));
        }
        ENDHLSL
        Pass
        {
            Name "Regolith"
            ZTest LEqual ZWrite On
            HLSLPROGRAM
            #pragma vertex Boulder
            #pragma fragment StoneLight
            ENDHLSL
        }
        Pass
        {
            Name "Rock shadow"
            ZTest Always ZWrite Off
            Blend One One
            BlendOp Max
            HLSLPROGRAM
            #pragma vertex ShadowBoulder
            #pragma fragment RockDepth
            ENDHLSL
        }
        Pass
        {
            Name "Mineral reflection"
            ZWrite On ZTest LEqual
            HLSLPROGRAM
            #pragma vertex MineralProbe
            #pragma fragment StoneLight
            ENDHLSL
        }
    }
    Fallback Off
}
