#ifndef SOL_SPECTRA
#define SOL_SPECTRA
// Sunlight.solx. RGB and alpha are independent Earth and Moon images.
// R16 is normal optical depth (0..9) from the 2008 UVIS occultation.
// RG is the Akatsuki contrast and coverage of a single 365 nm image.
Texture2D<float> _SolRings;
Texture2D<float2> _SolUvi;

float HlUvi(float3 d,out float confidence) {
    float2 uv=HlUV(d);
    float2 layers=_SolUvi.SampleLevel(sol_linear_repeat_sampler,uv,0);
    confidence=_SolMeasured!=0?layers.g:0;
    return (layers.r*255-128)/256;
}
// A narrow ring contributes its covered fraction to a finite pixel even
// when it is thinner than the angular resolution of the camera.
float HlFilament(float km,float centre,float width,float tau,float span) {
    float blur=max(width*.57,span*.85);
    float x=(km-centre)/max(.1,blur);
    return tau*min(1,width/(1.42*blur))*exp2(-2.17*x*x);
}
float HlRingTau(float radius,int id,float span) {
    float km=radius*GeoRadius*.001;
    float depth=0;
    if(id==5) {
        float u=(km-66000)/79000;
        float lod=clamp(log2(max(.5,span*(8192./79000.))),0,5.4);
        float tau=9*_SolRings.SampleLevel(sol_linear_clamp_sampler,float2(u,.5),lod);
        float edge=smoothstep(66000,66600,km)*SolFall(144100,145000,km);
        float source=max(0,tau-.0018)*edge;
        if(_SolMeasured==0) {
            float fallback=SolRingDensity(radius,5);
            source=-log(max(.0001,1-fallback));
        }
        depth=source;
    } else if(id==6){
        float s=0;
        s+=HlFilament(km,41837,1.5,.30,span);
        s+=HlFilament(km,42234,2,.50,span);
        s+=HlFilament(km,42571,2,.30,span);
        s+=HlFilament(km,44718,7,.40,span);
        s+=HlFilament(km,45661,8,.30,span);
        s+=HlFilament(km,47176,1.6,.40,span);
        s+=HlFilament(km,47627,3,.30,span);
        s+=HlFilament(km,48300,5,.50,span);
        s+=HlFilament(km,50024,2,.10,span);
        s+=HlFilament(km,51149,58.1,1.46,span);
        depth=s;
    } else if(id==7){
        float s=HlFilament(km,42000,2000,.0001,span);
        s+=HlFilament(km,53200,90,.01,span);
        s+=HlFilament(km,55200,4000,.0001,span);
        s+=HlFilament(km,62933,15,.034,span);
        depth=s;
    } else if(id==4){
        depth=.000007*smoothstep(122200,122700,km)*SolFall(128950,129250,km)+
               .000001*smoothstep(99900,108000,km)*SolFall(122400,123000,km);
    }
    return depth;
}
#endif
