using System;
using UnityEngine;
using Wspace.Flight;
using V=UnityEngine.Vector3;
using Q=UnityEngine.Quaternion;

namespace Wspace
{
    internal sealed partial class Voyage
    {
        // Galactocentric kpc. The Sun is on +Z and positive azimuth
        // points along +X. The thin disc lies in XZ, north is +Y.
        internal static readonly V SunInDisc=new V(0,.0055f,8.15f);
        void Panorama(FlightController f,int page)
        {
            if(!Active)Begin(f,Start);
            Study=Galaxy=true;
            Particles=false;
            Manual=Guide=Paused=false;
            ObjectId=(page%3+3)%3;
            objectTime=0;
            rate=3;
            ResetLook();
            Cut(f);
            Resolve();
        }

        // The five fields are a stand-alone installation. No planet
        // or chart shares the view. The original controller owns the
        // two endpoints, blend reversal and queue even in this camera.
        internal int DustSource, DustPending;
        internal float DustProgress;
        internal int DustCount;

        void ReadDust(FlightController f)
        {
            ObjectId=f.Mode;
            DustSource=f.DustOrigin;
            DustPending=f.DustChoice;
            DustProgress=(float)f.DustMix;
            DustCount=SolarFrame.Counts[f.Quality];
        }

        void LightTable(FlightController f)
        {
            if(!Active)Begin(f,Start);
            Particles=Study=true;
            Galaxy=Manual=Guide=Paused=false;
            objectTime=0;
            rate=3;
            ReadDust(f);
            ResetLook();
            Cut(f);Resolve();
        }

        void Blend(FlightController f,int which)
        {
            f.Morph((which%Celestial.Fields+Celestial.Fields)%Celestial.Fields);
            Paused=Guide=false;
            ReadDust(f);
            Resolve();
        }

        void DustLens(ref VoyageCamera p)
        {
            p.Ship=false;
            p.View=FarView.Particles;
            p.Body=-9;
            p.Fov=47;
            p.EV=-.3f;
            p.Bloom=.16f;
            p.Julian=SkyEphemeris.Clock;
            p.Clock=(float)objectTime;
            float t=p.Clock;
            float az=-9+2.93f*t;
            float angle=35+16*Mathf.Sin(.147f*t);
            float distance=(3.02f+.085f*Mathf.Cos(.19f*t))/Magnification;
            var heading=Q.Euler(-Mathf.Clamp(angle+Pitch,-88.95f,88.95f),az+Yaw,0);
            p.Observer=p.Centre=heading*new V(0,0,distance);
            p.Rotation=Q.LookRotation(heading*V.back,heading*V.up)*Q.AngleAxis(-11+5*Mathf.Sin(.097f*t),V.forward);
        }

        void GalacticLens(ref VoyageCamera p)
        {
            p.Ship=false;
            p.View=FarView.Galaxy;
            p.Body=-6-ObjectId;
            p.Clock=(float)(objectTime%4320);
            p.EV=-.817f;
            p.Bloom=.215f;
            p.Julian=SkyEphemeris.Clock;
            float t=p.Clock;
            float r,az,angle,roll;
            var centre=V.zero;
            if(ObjectId==0){
                az=-52+2.75f*t;
                angle=29+17*Mathf.Sin(.093f*t);
                r=32.25f+3.93f*Mathf.Cos(.172f*t);
                p.Fov=46;
                roll=12+6*Mathf.Sin(t*.13f);
            }else if(ObjectId==1){
                az=92-3.8f*t;
                angle=5.61f-6.497f*Mathf.Sin(.123f*t);
                r=24.3f+2.9f*Mathf.Cos(.169f*t);
                p.Fov=29.5f;
                roll=-17+6*Mathf.Sin(t*.091f);
            }else{
                float u=Mathf.Clamp01(t/18);
                float ease=Mix(u,S(u),.37f);
                az=-26-49*ease;
                angle=48-36*ease;
                r=23.5f*Mathf.Exp(-4.29f*ease-5.66f*S(Mathf.InverseLerp(.416f,.996f,u)));
                centre=V.Lerp(V.zero,SunInDisc,S(Mathf.InverseLerp(-.30f,.56f,u)));
                p.Fov=50+11*Mathf.Sin(Mathf.PI*u);
                roll=18-42*ease;
            }
            float dist=r/Magnification;
            var heading=Q.Euler(-Mathf.Clamp(angle+Pitch,-88.95f,88.95f),az+Yaw,0);
            // Keep the stellar catalogue in a second origin, independent
            // of the precision available at a distance of 8 kpc.
            p.Centre=(centre-SunInDisc)+heading*new V(0,0,dist);
            p.Observer=SunInDisc+p.Centre;
            p.Rotation=Q.LookRotation(heading*V.back,heading*V.up)*Q.AngleAxis(roll,V.forward);
        }
    }
}
