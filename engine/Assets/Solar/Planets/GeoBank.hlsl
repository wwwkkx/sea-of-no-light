#ifndef SOL_GEO_BANK
#define SOL_GEO_BANK

// Survey elevation and land cover can come from different reservoir
// levels. An apparently wet *cliff* can be tens of metres above its local
// water plane. Only extend observed wooded slopes across this discrepancy.
// No inference on flat water, bare upper banks, or unmeasured terrain.
// The same rule is used for the ground, reflected wall and tree roots.
float GeoUphillCover(float2 uv) {
    float4 field=_GeoCover.SampleLevel(sol_linear_clamp_sampler,uv,0);
    return field.a*field.g*saturate(1-field.r-field.b);
}
float GeoBankCanopy(float3 d,float3 normal,float height,float wet,float ice) {
    float tilt=SolFall(.706,.923,normal.y)*smoothstep(.208,.403,normal.y);
    float fit=tilt*smoothstep(.05,.59,wet)*(1-ice);
    if(fit<.001 || _GeoFeatures.x<.5)return 0;
    float2 uv;
    fit*=GeoWindow(d,uv);
    if(fit<.001)return 0;
    float3 ascent=GeoWorld(float3(-normal.x,0,-normal.z));
    ascent*=rsqrt(max(.0001,dot(ascent,ascent)));
    float2 climb=float2(dot(ascent,_GeoAxisX.xyz),-dot(ascent,_GeoAxisY.xyz))/
                   max(1,_GeoAxisX.w*_GeoAxisY.w);
    // Require relief on a metre scale resolved in the survey itself. A
    // changing optical normal, detail mesh or water ripple cannot qualify.
    float downhill=_GeoSurvey.SampleLevel(sol_linear_clamp_sampler,uv-43*climb,0);
    float clearance=height+16384-65535*downhill;
    fit*=smoothstep(4.7,24,clearance);
    if(fit<.001)return 0;
    float nearTrees=GeoUphillCover(uv+42*climb);
    float midTrees=GeoUphillCover(uv+107*climb);
    float highTrees=GeoUphillCover(uv+184*climb);
    float canopy=max(nearTrees,max(.845*midTrees,.635*highTrees));
    return fit*smoothstep(.068,.83,canopy);
}

#endif
