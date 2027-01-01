using System;

namespace Wspace
{
    // Edit boundaries are integer film frames. In each take the simulated
    // interval is no longer than the exposure interval on the 24 Hz print.
    internal static class TransitTiming
    {
        internal const double Start=LaunchProgram.Duration, Last=5877/24.0;
        internal static readonly double[] Cuts={Start,2076/24.0,2171/24.0,2754/24.0,2899/24.0,3050/24.0,
            3246/24.0,3657/24.0,3841/24.0,4225/24.0,4372/24.0,4705/24.0,Last};
        internal static float Offset(int shot,float u)
        {
            float dt=(float)(Cuts[shot+1]-Cuts[shot])*u;
            if(shot==0)return 3.52f*u;
            if(shot==1)return -11490+dt;
            if(shot==2)return -1780+dt;
            if(shot==3)return -5650+dt;
            if(shot==4)return 1140+dt;
            if(shot==5)return -1.48f+.86f*u;
            if(shot==6)return 1.78f*u;
            throw new ArgumentOutOfRangeException(nameof(shot));
        }
        internal static double Arc(int shot,float u)
        {
            // Proper time along an off-axis geodesic. Use only the nearby
            // portion of each exterior arc. The wing camera is overcranked.
            double d=(Cuts[shot+1]-Cuts[shot])*TidalResponse.ProperRate;
            if(shot==7)return Ellis.ToWing-d*(1-u);
            if(shot==8)return Ellis.ToWing+(Ellis.ToReturn-Ellis.ToWing)*u;
            return Ellis.ToReturn+d*u;
        }

        internal static readonly int[] Plates={4705,4969,5157,5391,5664,5877};
        // Reception time as a fraction of the 6.716 h transfer solution at
        // r=88 M. A cut, never a speed ramp, joins these observations.
        internal static readonly double[] Epoch={.015,.329,.600,.825,.9994};
        internal static int Plate(double t,out float phase,out float arrival)
        {
            int i=0;
            while(i+2<Plates.Length && 24*t>=Plates[i+1])i++;
            double dt=Math.Max(0,t-Plates[i]/24.0);
            phase=(float)(24*dt/(Plates[i+1]-Plates[i]));
            arrival=(float)(Epoch[i]+dt/(3600*Plunge.ReceptionHours));
            return i;
        }
        internal static float Range(float u)=>129;
        internal static float Tilt(float u)=>78;
    }
}
