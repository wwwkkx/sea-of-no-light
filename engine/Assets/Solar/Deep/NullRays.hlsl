#ifndef SOL_DEEP_NULL_RAYS
#define SOL_DEEP_NULL_RAYS

// Ellis--Bronnikov, zero mass. dl/ds points from the solar mouth to the
// far mouth. In units of a, b^2=(l^2+1)(1-k^2). Integrate dphi/dl to the
// appropriate infinity, retaining secondary images and arbitrary winding.
float RF3(float x,float y,float z)
{
    [unroll]for(int i=0;i<5;i++){
        float3 r=sqrt(max(0,float3(x,y,z)));
        float lambda=r.x*r.y+r.z*(r.x+r.y);
        x=(x+lambda)*.25;y=(y+lambda)*.25;z=(z+lambda)*.25;
    }
    float m=(x+y+z)/3;
    float a=(m-x)/m,b=(m-y)/m,c=-a-b;
    float e2=a*b-c*c,e3=a*b*c;
    return (1+e2*(-.1+e2/24-3*e3/44)+e3/14)*rsqrt(m);
}
float WayBend(float l,float k,out float side)
{
    float l2=l*l,r2=1+l2;
    // Subtract before adding one to keep the impact sign at the throat.
    float d=l2-k*k*r2;
    side=d<0?(k<0?-1:1):(l<0?-1:1);
    float result=0;
    [branch] if(d<0){
        float q=max(0,r2*(1-k*k));
        float a=l*rsqrt(r2);
        float small=RF3(1/r2,max(1.e-13,-d+q/r2),1);
        result=sqrt(q)*(RF3(0,max(1.e-13,-d),1)-side*a*small);
    }else if(d<1.e-7 && k*l>0 && l2>1.e-5){
        float r=sqrt(r2);
        result=log((r+1)/abs(l));
    }else{
        float t2=min(1,d/max(1.e-17,l2));
        float y=max(1.e-13,d/(1+d));
        float s=sqrt(max(0.,1-t2));
        result=RF3(0,y,1)-sign(k*l)*s*RF3(t2,max(1.e-13,y+t2/(1+d)),1);
    }
    return result;
}
float3 MouthRay(float3 view,float l,float angle,out float side)
{
    float sweep=WayBend(l,view.z,side);
    float sa,ca; sincos(angle,sa,ca);
    float3 n=float3(sa,0,ca);
    float3 t=float3(view.x*ca,view.y,-view.x*sa)*rsqrt(max(1.e-16,dot(view.xy,view.xy)));
    float c,s;sincos(sweep,s,c);
    float3 d=c*n+s*t;
    return normalize(float3(d.xy,d.z*side));
}

// Kerr null characteristics in Mino time. The observer is locally
// non-rotating at a finite Boyer--Lindquist radius. Backwards tracing
// reverses the photon's spatial direction in that orthonormal tetrad.
static const float KerrA=.93;
static const float KerrA2=.8649;
static const float KerrISCO=2.104047125;
static const float KerrHorizon=1.367559519;
struct KRay {
    float lambda, c, k, eta, energy;
    float4 pos, vel; // unit vector on the 2-sphere, reciprocal radius u=M/r
    float drag, stepSize;
};
KRay KerrLaunch(float3 look,float r,float si,float co,float quality)
{
    float sigma=r*r+KerrA2*co*co;
    float delta=r*r-2*r+KerrA2;
    float a=(r*r+KerrA2)*(r*r+KerrA2)-KerrA2*delta*si*si;
    float l=-look.x*si*sqrt(a/sigma);
    float energy=sqrt(delta*sigma/a)+2*KerrA*r*l/a;
    KRay p;
    p.energy=energy;
    p.lambda=l/energy;
    float beta=look.y*sqrt(sigma)/energy;
    float ax=p.lambda/si;
    p.eta=beta*beta+co*co*(ax*ax-KerrA2);
    float b=p.lambda*p.lambda+p.eta;
    p.c=KerrA2-b;
    p.k=b-2*KerrA*p.lambda+KerrA2;
    p.pos=float4(si,0,co,1/r);
    float u=p.pos.w;
    float radial=1+u*u*(p.c+u*(2*p.k-u*KerrA2*p.eta));
    p.vel=float4(-beta*co,-ax,beta*si,sign(look.z)*sqrt(max(0,radial)));
    p.stepSize=quality*rsqrt(max(7.5,b));
    p.drag=0;
    return p;
}
// In a basis de-rotated by the radial frame-drag term, both equations are
// second-order polynomials. A direction vector removes the pole singularity
// that occurs in the usual lambda/sin(theta)^2 azimuth equation.
float4 KerrForce(float4 q,float c,float k,float eta)
{
    float u=q.w;
    float3 angular=q.xyz*(c-KerrA2-2*KerrA2*q.z*q.z);
    angular.z+=KerrA2*q.z;
    return float4(angular,u*(c+u*(3*k-2*KerrA2*eta*u)));
}
float DragAt(float u,float l)
{
    return KerrA*u*(2-KerrA*l*u)/max(1.e-5,1+u*(KerrA2*u-2));
}
void KerrStep(inout KRay p)
{
    // Fourth-order Runge--Kutta--Nystrom. A turning point needs no
    // square root, potential clamp or explicit sign switch.
    float h=p.stepSize;
    float4 old=p.pos, adv=h*p.vel;
    float4 k1=KerrForce(old,p.c,p.k,p.eta);
    float4 mid=old+.5*adv+.125*h*h*k1;
    float4 k2=KerrForce(mid,p.c,p.k,p.eta);
    float4 end=old+adv+.5*h*h*k2;
    float4 k3=KerrForce(end,p.c,p.k,p.eta);
    p.pos=old+adv+(h*h/6)*(k1+2*k2);
    p.vel+=(h/6)*(k1+4*k2+k3);
    p.drag-=(h/6)*(DragAt(old.w,p.lambda)+4*DragAt(mid.w,p.lambda)+DragAt(end.w,p.lambda));
}
float4 NullMix(float4 a,float4 b,float4 va,float4 vb,float h,float f)
{
    return lerp(a,b,f*f*(3-2*f))+h*f*(1-f)*((1-f)*va-f*vb);
}
float Redshift(float u,float lambda,float energy)
{
    // g = nu_obs / nu_em for matter on a circular prograde geodesic.
    float w=u*sqrt(u);
    return sqrt(max(0,1-3*u+2*KerrA*w))/(energy*max(.0125,1+(KerrA-lambda)*w));
}
float2 RayTurn(float2 p,float phi){
    float s,c;sincos(phi,s,c);return float2(c*p.x-s*p.y,s*p.x+c*p.y);
}
#endif
