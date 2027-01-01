using System;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;
using static Wspace.LaunchFinish;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        // Custom AresW stencil. It is lit, shadowed vehicle and building
        // geometry. Positive curvature wraps the baseline round a horizontal
        // barrel and negative curvature puts the baseline parallel to its axis.
        void AresW(D3 center,D3 right,D3 up,double height,uint ink,uint accent,double radius=0)
        {
            D3 n=Cross(up,right);
            D3 Map(double x,double y)
            {
                x=height*(.833*(x-2.50)+.127*(y-.5));
                y=height*(y-.5);
                if(radius==0)return center+x*right+y*up;
                double r=Math.Abs(radius);
                double phi=(radius>0?x:y)/r;
                D3 basePoint=center+r*(Math.Cos(phi)-1)*n;
                return radius>0 ? basePoint+r*Math.Sin(phi)*right+y*up
                                : basePoint+x*right+r*Math.Sin(phi)*up;
            }
            // A single continuous UV field across the painted strokes.
            // The industrial bevel pass recognizes rectangular sheets whose
            // UV starts at the origin. These strokes are flush ink instead,
            // so two adjacent strips must not acquire a bright chamfer.
            int Printed(D3 t,uint colour)
            {
                var point=Map(t.X,t.Y);
                var normal=n;
                if(radius!=0){
                    var axis=radius>0?up:right;
                    var radial=point-center+Math.Abs(radius)*n;
                    normal=Unit(radial-Dot(radial,axis)*axis);
                }
                // The accent passes over the black stem of the A. Offset the
                // second screen pass to prevent coplanar motion flicker.
                if(colour==accent)point+=Math.Min(.006,.004*height)*normal;
                return Add(point,normal,colour,1+t.X*height,1+t.Y*height);
            }
            void Path(uint colour,double thickness,params double[] points)
            {
                int count=points.Length/2;
                D3 At(int j)=>V(points[2*j],points[2*j+1],0);
                D3 Side(int a)=>Unit(Cross(Ez,At(a+1)-At(a)));
                var p=At(0);var side=Side(0);
                void Strip(D3 a,D3 b,D3 s,D3 t)
                {
                    var x=a+thickness*.5*s;var y=b+thickness*.5*t;
                    var z=b-thickness*.5*t;var w=a-thickness*.5*s;
                    Quad(Printed(x,colour),Printed(y,colour),Printed(z,colour),Printed(w,colour));
                }
                for(int j=1;j<count;j++){
                    var a=Side(j-1);var b=j==count-1?a:Side(j);
                    var current=(1/Math.Max(.31,1+Dot(a,b)))*(a+b);
                    var end=At(j);
                    int slices=radius==0?1:Math.Max(1,(int)Math.Ceiling(Magnitude(end-p)*height/.22));
                    for(int k=0;k<slices;k++){
                        double u=k/(double)slices,v=(k+1)/(double)slices;
                        Strip(Lerp(p,end,u),Lerp(p,end,v),Lerp(side,current,u),Lerp(side,current,v));
                    }
                    p=end;side=current;
                }
            }
            // Tapered ribbons, specified as pairs of edges. Tessellate on
            // curved fairings, including the long diagonal flight stroke.
            void Ribbon(uint colour,double ax,double ay,double bx,double by,
                double cx,double cy,double dx,double dy)
            {
                var a=V(ax,ay,0);var b=V(bx,by,0);
                var c=V(cx,cy,0);var d=V(dx,dy,0);
                if(Cross(b-a,d-a).Z>0){var swap=a;a=d;d=swap;swap=b;b=c;c=swap;}
                int count=radius==0?1:Math.Max(1,(int)Math.Ceiling(
                    Math.Max(Magnitude(b-a),Magnitude(c-d))*height/.145));
                for(int j=0;j<count;j++){
                    double u=(double)j/count,v=(double)(j+1)/count;
                    Quad(Printed(Lerp(a,b,u),colour),Printed(Lerp(a,b,v),colour),
                        Printed(Lerp(d,c,v),colour),Printed(Lerp(d,c,u),colour));
                }
            }
            // A slit of negative space under the rising crossbar. The
            // short warm stroke and the long terminal share a flight line.
            Ribbon(ink,.003,0,.485,.984,.605,.984,.243,0);
            Ribbon(ink,.605,.984,.736,.984,1.082,0,.839,0);
            Ribbon(ink,.493,.856,.694,.856,.662,.984,.528,.984);
            Ribbon(accent,-.034,.119,.647,.424,.694,.302,.044,.112);
            // Three compact, squared lower-case forms. Keep openings large
            // enough to survive a raking angle and a 180-degree shutter.
            Path(ink,.183,1.227,0,1.227,.688);
            Path(ink,.176,1.237,.402,1.35,.562,1.412,.596,1.772,.596);
            // Only the checkpoint has lost its enamel "e". The
            // adhesive shadow and two vacant anchor sockets survive.
            bool gate=radius==0 && center.Z< -336 && center.Z> -339 && center.Y<9;
            if(gate){
                foreach(var pt in new[]{V(1.932,.352,0),V(2.446,.492,0)}){
                    D3 anchor=Map(pt.X,pt.Y);
                    Pipe(anchor-.009*n,anchor+.016*n,.046,Iron,12,true);
                    Disc(anchor+.017*n,n,.027,Charcoal,12);
                }
            }
            Path(gate?0x1D3C4B51u:ink,.155,2.531,.078,2.036,.078,1.962,.096,1.887,.169,
                1.867,.238,1.867,.456,1.894,.525,1.961,.586,2.03,.604,
                2.365,.604,2.426,.584,2.476,.534,2.497,.48,2.497,.347,1.899,.347);
            Path(ink,.16,3.403,.602,2.874,.602,2.804,.584,2.751,.537,
                2.743,.478,2.76,.424,2.815,.385,2.887,.37,3.249,.318,
                3.32,.295,3.364,.252,3.373,.193,3.355,.137,3.302,.094,
                3.234,.08,2.685,.08);
            // W. A long swept last stroke clears the shoulder of the mark.
            Ribbon(accent,3.475,.976,3.681,.976,3.858,.004,3.661,.004);
            Ribbon(accent,3.81,.004,4.09,.759,4.279,.759,3.972,.004);
            Ribbon(accent,4.183,.759,4.37,.759,4.504,.004,4.306,.004);
            Ribbon(accent,4.429,.004,4.862,.96,5.142,1.128,4.59,.004);
        }
        void HallMark(D3 p,D3 right,double height)
        {
            var forward=Cross(Ey,right);
            Rect(p,2.455*height*right,.759*height*Ey,.137*forward,Marine);
            AresW(p+.149*forward,right,Ey,height,Letter,Cinnabar);
            for(int i=-1;i<=1;i+=2){
                var edge=p+.171*forward+i*.768*height*Ey;
                Beam(edge-2.48*height*right,edge+2.48*height*right,.042,.062,Steel);
            }
        }
    }
}
