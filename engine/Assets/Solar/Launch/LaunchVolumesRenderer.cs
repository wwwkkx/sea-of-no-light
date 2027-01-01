using UnityEngine;
using UnityEngine.Rendering;
using Wspace.Flight;

namespace Wspace
{
    internal sealed partial class SolarRenderer
    {
        // The spray shader sees the same launch-site axes as the static
        // hardware. The arrays are initialized once and total 768 bytes.
        static class Deluge
        {
            internal static readonly int Ports=Shader.PropertyToID("_LiftWaterPorts"),
                Paths=Shader.PropertyToID("_LiftWaterPaths"),
                Banks=Shader.PropertyToID("_LiftBanks"), Fronts=Shader.PropertyToID("_LiftFronts"),
                Drift=Shader.PropertyToID("_LiftDrift"), Flow=Shader.PropertyToID("_LiftFlow");
            internal static readonly Vector4[] Tips=new Vector4[LaunchMesh.DelugePorts];
            internal static readonly Vector4[] Arcs=new Vector4[LaunchMesh.DelugePorts];
            static Deluge()
            {
                var trench=LaunchBasis.Identity.Spin(LaunchSite.Trench);
                for(int k=0;k<Tips.Length;k++){
                    LaunchMesh.WaterPort(k,out _,out var tip,out var line,out var speed,out var reach);
                    var p=AscentV(trench.ToLocal(tip));
                    var v=AscentV(trench.ToLocal(line));
                    Tips[k]=new Vector4(p.x,p.y,p.z,(float)reach);
                    Arcs[k]=new Vector4(v.x,v.y,v.z,(float)speed);
                }
            }
        }
        // Compact emitter description for the two trench exits. These are
        // moving envelopes, not camera-facing sprites. Shape erosion, light
        // paths, and the local velocity field are evaluated in the volume.
        // Sample from mission time so a seek recreates the very same plume.
        readonly Vector4[] launchBanks=new Vector4[20];
        Vector4 launchFronts,launchDrift,launchFlow;
        float launchLastVapour;
        int launchVapourFrame=-2;

        Vector4 LaunchSpread(float time)
        {
            float age=Mathf.Max(0,time+1.408f);
            float head=10+135*(1-Mathf.Exp(-.312f*age))+66*(1-Mathf.Exp(-.058f*age));
            float rise=4+47*(1-Mathf.Exp(-.207f*age))+89*(1-Mathf.Exp(-.069f*age));
            float run=Mathf.Max(0,time+.781f);
            float sheet=5+121*(1-Mathf.Exp(-.271f*run))+74*(1-Mathf.Exp(-.087f*run));
            var state=flight.Launch.WeatherAt(time);
            float carry=Mathf.Min(219,(float)state.SteamFront);
            // A fraction of the cloud follows the momentum-driven front.
            // Heavy gas carries farther near the floor than buoyant steam.
            float response=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-1.34f,1.12f,time));
            sheet=Mathf.Lerp(sheet,5+carry,.329f*response);
            head=Mathf.Lerp(head,10+carry,.177f*response);
            rise*=1+.126f*Mathf.Sqrt(Mathf.Clamp01((float)state.Condensate/2700));
            return new Vector4(head,rise,sheet,age);
        }
        void AscentBanks(float time,LaunchBasis site,LaunchBasis reference,float alpha,float vacuum)
        {
            launchFronts=LaunchSpread(time);
            float head=launchFronts.x,rise=launchFronts.y,front=launchFronts.z,age=launchFronts.w;
            float late=Mathf.Max(0,time-4.812f);
            launchDrift=new Vector4(.684f*age+1.761f*late,1.783f*late,-.935f*age-.811f*late,
                1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(5.1f,18.7f,time)));
            // A reset or a cut invalidates optical flow for a single frame.
            // The density, opacity and radiance have no frame-history term.
            float dt=time-launchLastVapour;
            if(Time.frameCount!=launchVapourFrame+1 || frame.Data[11].w<.5f || dt<0 || dt>.384f)dt=0;
            var old=LaunchSpread(time-dt);
            launchFlow=new Vector4(dt,1-old.x/head,1-old.y/rise,1-old.z/front);
            launchLastVapour=time;
            launchVapourFrame=Time.frameCount;

            if(waterArea.w>.5f){
                AscentVolumeAt(site.Spin(LaunchSite.Trench),reference,0,alpha,vacuum,1,
                    Mathf.Max(waterArea.x,waterArea.z),.048f,waterArea.y,-1);
                return;
            }
            float radial=Mathf.Max(18,1.32f*front+9);
            float top=Mathf.Max(16,14+.225f*front);
            // Normalised storm cells. Displaced caps and independent shoulders
            // keep the two outlets recognisable without perfect symmetry.
            void Bank(int index,float side,float x,float y,float z,float rx,float ry,float rz,float lift)
            {
                float a=x*side*head,b=2.643f+y*rise,c=z*head;
                float sx=2.48f+rx*head,sy=1.875f+ry*rise,sz=2.29f+rz*head;
                float grow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(lift,lift+.521f,age));
                // W is the threshold of the squared ellipsoid distance. The
                // coarse ray cut and the eroded surface use the same phase.
                launchBanks[2*index]=new Vector4(a,b,c,1-1.96f*(1-grow));
                launchBanks[2*index+1]=new Vector4(1/sx,1/sy,1/sz,sy);
                radial=Mathf.Max(radial,Mathf.Max(Mathf.Abs(a)+1.41f*sx,Mathf.Abs(c)+1.41f*sz));
                top=Mathf.Max(top,b+1.41f*sy);
            }
            float fold=1-Mathf.Exp(-.236f*age);
            Bank(0,-1,.351f,.177f,-.032f,.259f,.229f,.163f,.03f);
            Bank(1,-1,.593f,.368f, .028f,.321f,.352f,.238f,.09f);
            Bank(2,-1,.664f,.638f,-.143f,.207f,.329f,.171f,.31f);
            Bank(3,-1,.826f,.424f, .134f,.184f,.376f,.177f,.26f);
            Bank(4,-1,.579f+.061f*fold,.712f+.126f*fold,.029f,.136f,.274f,.117f,.62f);
            Bank(5, 1,.389f,.218f, .044f,.283f,.239f,.181f,.03f);
            Bank(6, 1,.557f,.463f,-.049f,.271f,.391f,.207f,.12f);
            Bank(7, 1,.518f,.452f, .207f,.187f,.293f,.159f,.31f);
            Bank(8, 1,.788f,.317f,-.168f,.196f,.311f,.211f,.16f);
            Bank(9, 1,.789f+.084f*fold,.646f+.203f*fold,-.127f,.152f,.343f,.174f,.74f);
            radial+=Mathf.Max(Mathf.Abs(launchDrift.x),Mathf.Abs(launchDrift.z));
            top+=launchDrift.y;
            AscentVolumeAt(site.Spin(LaunchSite.Trench),reference,0,alpha,vacuum,1,radial,.048f,top,-1);
        }

        struct AscentVolume
        {
            internal Matrix4x4 Local,Previous;
            internal Vector4 Bounds,Fx,Region;
            internal int Pass;
        }
        readonly AscentVolume[] ascentVolumes=new AscentVolume[12];
        int ascentVolumeCount;
        void AscentVolumeAt(LaunchBasis root,LaunchBasis reference,int kind,float force,float vacuum,
            float scale,float radius,float lo,float hi,int slot,float offset=0,Matrix4x4? articulated=null,
            float extent=0)
        {
            if(force<=.002f || ascentVolumeCount>=ascentVolumes.Length)return;
            var xform=AscentTransform(root,reference,scale);
            var center=xform.MultiplyPoint3x4(Vector3.up*(.5f*(lo+hi)));
            float half=scale*Mathf.Sqrt(2*radius*radius+.25f*(hi-lo)*(hi-lo));
            if(!AscentVisible(center,half))return;
            var clip=ascentProjection*xform;
            float x0=2,x1=-1,y0=2,y1=-1;
            for(int i=0;i<8;i++){
                var v=clip.MultiplyPoint3x4(new Vector3((i&1)==0?-radius:radius,
                    (i&2)==0?lo:hi,(i&4)==0?-radius:radius));
                if(v.z<.003f){
                    x0=y0=0;x1=y1=1;
                    break;
                }
                float x=.5f+.5f*v.x/v.z,y=.5f-.5f*v.y/v.z;
                x0=Mathf.Min(x0,x);x1=Mathf.Max(x1,x);
                y0=Mathf.Min(y0,y);y1=Mathf.Max(y1,y);
            }
            x0=Mathf.Clamp01(x0-.002f);x1=Mathf.Clamp01(x1+.002f);
            y0=Mathf.Clamp01(y0-.002f);y1=Mathf.Clamp01(y1+.002f);
            if((x1-x0)*frame.Width<.45f || (y1-y0)*frame.Height<.45f)return;
            var prev=clip;
            if(slot>=0){
                for(int j=0;j<ascentCount;j++){
                    ref var actor=ref ascentActors[j];
                    if(actor.Slot!=slot)continue;
                    prev=actor.Previous*(articulated??Matrix4x4.Translate(Vector3.up*offset));
                    break;
                }
            }
            ascentVolumes[ascentVolumeCount++]=new AscentVolume {
                Local=xform.inverse,Previous=prev,
                Region=new Vector4(x0,y0,x1-x0,y1-y0),
                Bounds=new Vector4(radius,lo,hi,extent),Fx=new Vector4(kind,force,vacuum,scale),
                Pass=kind==0?1:kind==9?3:kind==5 || kind==6 || kind==8?2:0
            };
        }
        void AscentJet(LaunchBasis p,double y,LaunchBasis reference,int kind,float force,float vacuum,
            float scale,int slot,float maxLength=1e7f)
        {
            if(force<.003f)return;
            // Keep the physical length for the radiance profile, even when
            // the visible column ends early at the deflector or lower stage.
            float full=(kind==1?Mathf.Lerp(128,208,vacuum):
                kind==2?127:kind==3?103:kind==4?29:17)*Mathf.Sqrt(force);
            float plume=Mathf.Min(maxLength,full);
            if(plume<.045f)return;
            float radius=kind==1?9.4f:kind==2?5.58f:kind==3?5.17f:kind==4?1.76f:2.53f;
            radius+=(kind==7?1.139f:Mathf.Lerp(.204f,.621f,vacuum))*plume;
            AscentVolumeAt(p.Offset(0,y*scale,0),reference,kind,force,vacuum,scale,
                radius,-plume,kind==1?3.09f:1.232f,slot,(float)y,extent:full);
        }
        void AscentFlightVolumes(LaunchState s,LaunchBasis reference,bool field)
        {
            float time=(float)s.Time;
            var pad=LaunchTrajectory.Pad;
            // Static air-density ratio from the flight model, normalised
            // at this launch site. Pressure in LaunchState is dynamic q.
            float heightAbovePad=Mathf.Max(0,(float)(s.Altitude-LaunchProgram.Datum));
            float densityRatio=Mathf.Exp(-heightAbovePad/7870);
            float ambient=1-Mathf.Sqrt(densityRatio);
            // The pad's existing work lights pick out a trace of aerosol
            // before ignition. Skip the draw in daylight or outside the site.
            if(field && time<8.42f){
                float height=ascentStation.MultiplyVector((Vector3)frame.Data[12]).y;
                float range=(float)LaunchMath.Magnitude(pad.P-reference.P);
                float haze=(float)((1-LaunchMath.Smooth(-.043,.014,height))*
                    (1-LaunchMath.Smooth(1030,1590,range))*(1-.72*LaunchMath.Smooth(-1.13,.48,time))*
                    (1-LaunchMath.Smooth(3.07,8.42,time)));
                AscentVolumeAt(pad,reference,9,haze,0,1,138,.048f,192,-1);
            }
            if(field && time<3.54f){
                float vent=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2.54f,2.7f,time));
                if(LaunchMath.Magnitude(pad.P-reference.P)<2400){
                    AscentVolumeAt(pad.Offset(4.78,115.23,-1.862).Spin(.37),
                        reference,5,vent*.73f,.32f,1,20,-17,4,-1);
                    AscentVolumeAt(pad.Offset(4.71,76.29,-.13).Spin(-.377),
                        reference,5,vent*.77f,.13f,1,20,-17,4,-1);
                    AscentVolumeAt(pad.Offset(4.69,LaunchSite.FeedLevels[0],.09).Spin(.165),
                        reference,5,vent*.456f,.71f,1,16,-15,4,-1);
                }
            }
            if(s.Throttle>.002){
                float height=(float)(s.Altitude-LaunchProgram.Datum-64);
                AscentJet(s.Booster,-64,reference,1,(float)s.Throttle,ambient,1,28,height-6.53f);
            }
            float gap=float.MaxValue;
            if(time<LaunchTrajectory.Staging+7)
                gap=3.38f+(float)LaunchMath.Magnitude(s.Stack.P-s.Booster.P);
            AscentJet(s.Stack,-3.25,reference,2,(float)s.Throttle2,1,1,34,gap);
            if(s.Time>=LaunchTrajectory.Staging+.75 && s.Time<=LaunchTrajectory.Staging+19.8){
                float u=(float)((s.Time-LaunchTrajectory.Staging-.75)/19.05);
                // The angular acceleration of the steering law changes sign
                // half way through the turn, so the braking pair takes over.
                float pulse=10.3923f*u*(1-u)*(1-2*u);
                for(int k=0;k<2;k++){
                    float sign=(k==0?1:-1)*(pulse>0?1:-1);
                    float h=k==0?-7.17f:-55.91f;
                    var nozzle=s.Booster.Offset(5.181*sign,h,0).Bank(sign*System.Math.PI*.5);
                    var model=Matrix4x4.TRS(new Vector3(5.181f*sign,h,0),
                        Quaternion.AngleAxis(sign*90,Vector3.forward),Vector3.one);
                    AscentVolumeAt(nozzle,reference,8,Mathf.Abs(pulse),1,1,2.72f,-6.37f,.12f,26,0,model);
                }
            }
            if(s.Time>=LaunchTrajectory.Rendezvous)
                AscentJet(s.Transfer,-30.631,reference,3,(float)s.Throttle3,1,1,74);
            float retreat=(float)LaunchTrajectory.SeparationPulse(s.Time-LaunchTrajectory.Undock);
            if(retreat>.002f){
                for(int k=0;k<4;k++){
                    var mount=LaunchMesh.RetreatPort(LaunchBasis.Identity,k);
                    var nozzle=LaunchMesh.RetreatPort(s.Transfer,k);
                    var rotation=Quaternion.LookRotation(AscentV(mount.Z),AscentV(mount.Y));
                    var model=Matrix4x4.TRS(AscentV(mount.P),rotation,Vector3.one);
                    AscentVolumeAt(nozzle,reference,8,.71f*retreat,1,1,2.72f,-6.37f,.12f,74,0,model);
                }
            }
            if(s.Time>LaunchTrajectory.EscapeStart && s.Time<LaunchTrajectory.EscapeStart+2.08){
                float escape=(float)LaunchTrajectory.EscapePower(s.Time-LaunchTrajectory.EscapeStart);
                AscentJet(s.Abort,51.27,reference,7,escape,.618f,1,37);
            }
            if(field && time>=-3.46f && time<46){
                float alpha=(float)(LaunchMath.Smooth(-3.46,-2.88,time)*(1-LaunchMath.Smooth(12,46,time)));
                AscentBanks(time,pad,reference,alpha,ambient);
            }
            if(s.Time>7 && s.Altitude<25000 && s.Pressure>9200){
                // The humidity window is an art direction choice. The ring's
                // position and thickness respond to local Mach and pressure.
                double mach=s.LowAtmosphereMach;
                double cloud=LaunchMath.Smooth(.783,.942,mach)*(1-LaunchMath.Smooth(1.12,1.528,mach));
                cloud*=LaunchMath.Smooth(9200,19200,s.Pressure);
                AscentVolumeAt(s.Stack,reference,6,(float)cloud,(float)mach,1,24,-40,46,33);
            }
        }
        void AscentRenderVolumes(CommandBuffer cmd)
        {
            if(ascentVolumeCount==0)return;
            EnsureLaunchNoise();
            cmd.SetGlobalTexture(LiftID.Noise,ascentNoise);
            for(int j=0;j<ascentVolumeCount;j++){
                ref var v=ref ascentVolumes[j];
                if(v.Pass==1){
                    cmd.SetGlobalVectorArray(Deluge.Ports,Deluge.Tips);
                    cmd.SetGlobalVectorArray(Deluge.Paths,Deluge.Arcs);
                    cmd.SetGlobalVectorArray(Deluge.Banks,launchBanks);
                    cmd.SetGlobalVector(Deluge.Fronts,launchFronts);
                    cmd.SetGlobalVector(Deluge.Drift,launchDrift);
                    cmd.SetGlobalVector(Deluge.Flow,launchFlow);
                }
                cmd.SetGlobalMatrix(LiftID.Local,v.Local);
                cmd.SetGlobalMatrix(LiftID.Previous,v.Previous);
                cmd.SetGlobalVector(LiftID.Bounds,v.Bounds);
                cmd.SetGlobalVector(LiftID.Fx,v.Fx);
                cmd.SetGlobalVector(LiftID.Region,v.Region);
                Quad(cmd,ascentFx,v.Pass);
                if(v.Pass==1 && frame.Quality>=1 && flight.Launch.FlightSeconds<1.67 &&
                    v.Local.MultiplyPoint3x4(Vector3.zero).sqrMagnitude<132*132){
                    int drops=frame.Quality>1?384:128;
                    cmd.DrawProcedural(Matrix4x4.identity,ascentFx,4,MeshTopology.Triangles,6,
                        LaunchMesh.DelugePorts*drops);
                }
            }
        }
    }
}
