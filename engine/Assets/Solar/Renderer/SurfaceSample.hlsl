#ifndef SOL_SURFACE_SAMPLE
#define SOL_SURFACE_SAMPLE
StructuredBuffer<float4> _SolGrid;
float3 SurfaceAt(float2 rel) {
    // The actual rendered triangle, including geomorphing. In the overlap
    // the child has already assumed the parent's exact plane.
    uint size=(uint)_SolF[16].x;
    uint last=(uint)_SolF[16].y-1;
    uint level=0;
    [loop] for(;level<last;level++){
        float4 next=_SolF[44+level];
        float2 r=abs(rel+(SolEye.xz-next.xy*next.z));
        if(max(r.x,r.y)<(.25*size-1.5)*next.z)break;
    }
    uint n=size+5;
    float4 lattice=_SolF[43+level];
    float2 ij=(rel+(SolEye.xz-lattice.xy*lattice.z))/lattice.z+(float)(n/2);
    uint2 p=(uint2)clamp(floor(ij),0,(float)(n-2));
    uint j=(n*level+p.y)*n+p.x;
    float2 f=saturate(ij-(float2)p);
    float h00=_SolGrid[j].y,h10=_SolGrid[j+1].y,h01=_SolGrid[j+n].y,h11=_SolGrid[j+n+1].y;
    float2 slope;
    float h=h00;
    if(((p.x+p.y)&1u)==0u){
        slope=f.x>=f.y?float2(h10-h00,h11-h10):float2(h11-h01,h01-h00);
    } else if(f.x+f.y>1){
        slope=float2(h11-h01,h11-h10);
        f-=1; h=h11;
    } else slope=float2(h10-h00,h01-h00);
    return float3(h+dot(slope,f),slope/lattice.z);
}


#endif
