// The last camera receives photons after the local material response.
// Real-time VoyageCamera packs the frequency transfer into direct and ambient
// illumination. Recover local light at the emitter, then move the transfer to
// the outgoing radiance, including inspection lamps and their reflections.
// The disk, background and depth are already at the observer. Leave them alone.
bool SolLastReceiver()
{
    return _LiftClock.w>.5 && _LiftClock.y==0 &&
           _LiftClock.x>=196.04 && _LiftClock.x<210.626 &&
           abs(_SolF[2].w-tan(10.15*SolPi/360))<.00001;
}
float3 SolTransmission()
{
    return SolLastReceiver()?saturate(_LiftKey.xyz/float3(8.54,4.94,2.49)):float3(1,1,1);
}
float4 SolLocalKey()
{
    return SolLastReceiver()?float4(8.54,4.94,2.49,0):_LiftKey;
}
float4 SolLocalAmbient()
{
    return SolLastReceiver()?float4(.156,.087,.045,0):_LiftAmbient;
}
float4 SolLocalDuty()
{
    float4 localDuty=_LiftDuty;
    // Redshift does not put the vehicle in a local eclipse.
    if(SolLastReceiver())localDuty.y=0;
    return localDuty;
}
#define _LiftKey (SolLocalKey())
#define _LiftAmbient (SolLocalAmbient())
#define _LiftDuty (SolLocalDuty())
