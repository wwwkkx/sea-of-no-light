#ifndef SOL_OBSERVER_BOOST
#define SOL_OBSERVER_BOOST
// Static local tetrad from the comoving tetrad. A look direction
// opposes the spatial part of the future-directed photon four-vector.
// beta is v/c in the static frame. g is nu_camera / nu_static.
float3 LocalLightRay(float3 look,float3 beta,out float g)
{
    float gamma=rsqrt(1-dot(beta,beta));
    float projected=dot(beta,look);
    g=rcp(gamma*(1-projected));
    float factor=gamma*(gamma*projected/(gamma+1)-1);
    return (look+factor*beta)*g;
}
#endif
