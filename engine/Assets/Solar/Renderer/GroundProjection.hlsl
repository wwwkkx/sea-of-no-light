#ifndef SOL_GROUND_PROJECTION
#define SOL_GROUND_PROJECTION
// Geometry and depth have to agree with the analytic globe before the
// renderer is allowed to stop drawing terrain (130 km). Merely fading
// albedo still teleports high mountain ranges sideways along oblique rays.
// Keep the full measured shape, surface collision space and reflections
// unchanged below 24 km. The eye is relative to the local height datum.
float3 SolGroundProjection(float3 p) {
    float bend=dot(p.xz,p.xz)*.5/SolRadius;
    float3 relative=float3(p.x,p.y-SolEye.y-bend,p.z);
    [branch] if(SolEye.y>24000) {
        float radius=SolShellRadius();
        float3 eye=SolShellEye();
        float2 horizontal=p.xz+eye.xz;
        float r2=dot(horizontal,horizontal);
        float span=sqrt(radius*radius+r2);
        float scale=radius/span;
        // Inverse gnomonic projection, in camera-relative metres. The
        // rational form avoids subtracting two nearly equal radii.
        float2 offset=horizontal*scale-eye.xz;
        float sag=r2*scale/(span+radius);
        float3 orbital=float3(offset.x,-eye.y-sag,offset.y);
        relative=lerp(relative,orbital,smoothstep(24000,117000,SolEye.y));
    }
    return relative;
}
#endif
