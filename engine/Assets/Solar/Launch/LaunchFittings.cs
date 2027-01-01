using System;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;
using static Wspace.LaunchMath;
using static Wspace.LaunchFinish;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        // Each accordion leaf can face either way after deployment. Eight
        // strings per side share a frame. Preserve metre coordinates across
        // the gaps so cell fingers do not reset at the chamfered corners.
        void LeafShoe(int sign)
        {
            // Chamfered rail shoe carries the stowed lateral bumper. The
            // through pin is accessible both from the ground and from the
            // exposed face of the deployed wing. All heights remain below
            // the +/-75 mm fold mid-plane and inboard of the hinge.
            var foot=V(.063,sign*1.158,0);
            var up=sign*Ey;
            for(int k=-1;k<=1;k+=2){
                var n=k*Ez;
                Cover(foot,.043*Ex,.046*k*Ey,.013,.044,0x027F725Du,0x0257554Du);
                var plate=foot+.044*n;
                Cover(plate,.036*Ex,.04*k*Ey,.012,.005,Titanium,Iron);
                Pipe(plate+.004*n,plate+.012*n,.028,DarkMetal,22);
                Tube(plate+.012*n,plate+.016*n,.028,.024,0x02444442u,22,true);
                Flange(plate+.0164*n,n,.018,.011,Nickel,22);
                CapScrew(plate+.0164*n,n,.0085,Iron,k==sign);
                var ear=foot+.062*Ex+.032*up+.043*n;
                Cover(ear,.056*Ex,.014*k*Ey,.007,.005,Steel,Iron);
                CapScrew(ear+.005*n+.032*Ex,n,.007,Nickel);
            }
            var face=foot+.0464*up;
            Pipe(face-.003*up,face+.003*up,.029,Iron,18,true);
            CapScrew(face+.003*up,up,.015,Steel,true);
            var latch=foot-.044*Ex;
            Pipe(latch+.003*Ex,latch-.005*Ex,.029,Steel,18,true);
            Flange(latch-.0055*Ex,-1*Ex,.027,.015,0x02977A52u,18);
            Disc(latch-.0057*Ex,-1*Ex,.014,Charcoal,14);
            Disc(latch-.006*Ex,-1*Ex,.009,Nickel,6);
        }

        void LeafCoil(D3 pin,D3 axis,D3 across,int segments)
        {
            // Seven-turn return spring between the *ends* of the two
            // barrels. Build a continuous swept section, with pitched
            // normals, rather than a set of rings crossing the other leaf.
            D3 side=Cross(axis,across);
            const double pitch=.01015,r=.031,wire=.00382;
            int n=7*segments;
            for(int k=0;k<=n;k++){
                double a=Tau*k/segments;
                D3 radial=Math.Cos(a)*across+Math.Sin(a)*side;
                D3 tangent=Unit(r*Cross(axis,radial)+(pitch/Tau)*axis);
                D3 front=Cross(tangent,radial);
                D3 center=pin+(.7667+pitch*k/segments)*axis+r*radial;
                for(int j=0;j<=6;j++){
                    D3 normal=Math.Cos(Tau*j/6)*radial+Math.Sin(Tau*j/6)*front;
                    int v=Add(center+wire*normal,normal,0x02647378u,Tau*r*k/segments,Tau*wire*j/6);
                    if(k>0 && j>0)Quad(v-8,v-7,v,v-1);
                }
            }
            Pipe(pin+.754*axis+r*across,pin+.767*axis+r*across,wire,Steel,7);
            Pipe(pin+.837*axis+r*across,pin+.851*axis+r*across,wire,Steel,7);
        }

        void CellStrings()
        {
            const double dx=.1145,dy=2.274/18;
            double w=dx*.5-.00186,h=dy*.5-.00218;
            var xs=new[]{w,w,w-.0092,-w+.0092,-w,-w,-w+.0092,w-.0092};
            var ys=new[]{-h+.0092,h-.0092,h,h,h-.0092,-h+.0092,-h,-h};
            for(int side=-1;side<=1;side+=2){
                D3 axis=side*Ez,up=side*Ey;
                var bank=.066*Ex-1.137*up;
                for(int i=0;i<32;i++)for(int j=0;j<18;j++){
                    double u=(i+.5)*dx,v=(j+.5)*dy;
                    double lean=.00274*Math.Sin(1.147*i+.891*j),tip=.00285*Math.Sin(4.691*j-3.01*i);
                    var normal=Unit(axis-lean*Ex-tip*up);
                    D3 point=bank+u*Ex+v*up;
                    D3 edge(int k)=>point+xs[k]*Ex+ys[k]*up;
                    D3 cover(int k)=>edge(k)+(.03771+lean*xs[k]+tip*ys[k])*axis;
                    int first=Add(point+.03771*axis,normal,Panel,u,v);
                    for(int k=0;k<8;k++){
                        Add(cover(k),normal,Panel,u+xs[k],v+ys[k]);
                        Triangle(first,first+k+1,first+1+(k+1)%8);
                    }
                    // Bevels taper into the common carbon substrate.
                    for(int k=0;k<8;k++){
                        int m=(k+1)%8;
                        var a=edge(k);var b=edge(m);
                        Sheet(a+.03582*axis,b+.03582*axis,cover(m),cover(k),0x0235393F);
                    }
                }
                // Two folded interconnects across each cell gap. Four
                // exposed bends accept thermal strain. A string ends at
                // its own busbar instead of continuing across a hinge.
                for(int col=0;col<32;col++)for(int row=1;row<18;row++){
                    var center=bank+((col+.5)*dx)*Ex+(row*dy)*up;
                    for(int rail=-1;rail<=1;rail+=2){
                        var c=center+rail*.25*dx*Ex;
                        var reach=.00238*Ex;
                        double y0=-.0079,z0=.03849;
                        for(int cut=0;cut<4;cut++){
                            double y1=cut==0?-.00251:cut==1?.00008:cut==2?.00284:.00767;
                            double z1=cut==1?.04009:.03852;
                            var a=c+y0*up+z0*axis;
                            var b=c+y1*up+z1*axis;
                            Sheet(a-reach,a+reach,b+reach,b-reach,0x028F8B82u);
                            y0=y1;z0=z1;
                        }
                    }
                }
                for(int i=0;i<32;i++){
                    var end=bank+((i+.5)*dx)*Ex;
                    for(int j=0;j<2;j++){
                        var p=end+j*2.274*up+.038*axis;
                        Rect(p,.019*Ex,.009*up,.001*axis,0x02C4AB7D);
                    }
                }
                // A pair of braided electrical jumpers is clamped along
                // each root edge. No span crosses a rotating hinge.
                for(int k=0;k<2;k++){
                    var start=V(.058,.071+.022*k,.049*side);
                    var end=V(.058,.789-.024*k,.049*side);
                    Pipe(start,end,.007,0x0226282C,10,true);
                    for(int j=0;j<3;j++){
                        var place=start+j*.304*Ey;
                        var bracket=place-.009*axis;
                        Rect(bracket,.018*Ex,.024*Ey,.018*axis,Steel);
                        Disc(bracket+.019*axis,axis,.007,Iron,6);
                    }
                }
                for(int k=0;k<4;k++){
                    double y=(k<2?.341:.936)*(k%2==0?-1:1);
                    var q=V(.106,y,.047*side);
                    Rect(q,.046*Ex,.062*Ey,.007*axis,0x02354046);
                    for(int j=-1;j<=1;j+=2){
                        var a=q+.036*j*Ey+.007*axis;
                        Pipe(a,a+.006*axis,.014,Titanium,10,true);
                        Disc(a+.0064*axis,axis,.007,Iron,6);
                    }
                }
            }
            // Visible bronze end bushes, circlips on the hinge pin and
            // spring return sleeve. Their seats lie on the pivot axis.
            for(int sign=-1;sign<=1;sign+=2){
                var p=V(CellSpan,1.067*sign,CellOffset);
                Pipe(p-.034*sign*Ey,p+.015*sign*Ey,.032,0x029A7750,20,true);
                CapScrew(p+.016*sign*Ey,sign*Ey,.019,DarkMetal);
                foreach(double pos in new[]{.183,.499,.543,1.043}){
                    var h1=V(CellSpan,pos*sign,CellOffset);
                    Ring(h1,Ey,.024,.0046,Nickel,16,5);
                }
                LeafCoil(V(CellSpan,0,CellOffset),sign*Ey,-1*Ex,12);
                // Two insulated copper tap rings serve the inner harness.
                var tap=V(CellSpan,.522*sign,CellOffset);
                Pipe(tap-.012*Ey,tap+.012*Ey,.032,DarkMetal,22,true);
                for(int k=-1;k<=1;k+=2){
                    var band=tap+k*.0057*Ey;
                    Pipe(band-.0037*Ey,band+.0037*Ey,.0325,0x02B48D50u,24);
                }
                for(int k=0;k<=3;k++){
                    var o=V(.506+.915*k,1.194*sign,0);
                    Rect(o,.047*Ex,.009*Ey,.032*Ez,0x02566269);
                    Disc(o+.0094*sign*Ey,sign*Ey,.016,Nickel,10);
                    Disc(o+.0098*sign*Ey,sign*Ey,.009,Charcoal,6);
                }
            }
        }

        // A rounded leading land and a tapered trailing edge form the
        // aerodynamic web. Give the forged fillet its own specular response.
        void Web(D3 c,D3 span,double half,double top,uint paint)
        {
            var side=Unit(Cross(Ey,span));
            D3 W(double d,double h)=>c+d*side+h*Ey;
            var path=new[]{
                W(-.43*half,-top),W(.43*half,-top),W(half,-top+.072),
                W(half,top-.043),W(.72*half,top-.01),W(.29*half,top),W(-.29*half,top),
                W(-.72*half,top-.01),W(-half,top-.043),W(-half,-top+.072)};
            for(int i=0;i<path.Length;i++){
                var a=path[i];var b=path[(i+1)%path.Length];
                Sheet(a-span,b-span,b+span,a+span,i==5?0x1A766962u:paint);
            }
            for(int i=-1;i<=1;i+=2){
                var n=i*Unit(span);
                int j=Add(c+i*span,n,paint);
                for(int k=0;k<path.Length;k++){
                    int p=i>0?k:path.Length-k-1;
                    Add(path[p]+i*span,n,paint,Dot(path[p]-c,side),Dot(path[p]-c,Ey));
                    Triangle(j,j+1+k,j+1+(k+1)%path.Length);
                }
            }
        }
        void FinActuation()
        {
            for(int k=-1;k<=1;k+=2){
                var n=k*Ez;
                var hinge=.31*Ex+k*.491*Ez;
                // Dust wiper, retaining strap, safety wire on each trunnion.
                var cap=hinge+.143*n;
                Pipe(cap-.082*n,cap,.196,0x1A63615C,24,true);
                Ring(cap,n,.163,.018,0x02696F74,28,7);
                for(int i=0;i<6;i++){
                    var dir=Math.Cos(Tau*i/6)*Ex+Math.Sin(Tau*i/6)*Ey;
                    CapScrew(cap+.112*dir,n,.024,Steel);
                }
                var p=.611*Ex+k*.816*Ez+.356*Ey;
                Ring(p,Ey,.137,.012,0x1A8C806F,24,7);
                Ring(p-.718*Ey,Ey,.137,.012,0x1A7D7061,24,7);
                CapScrew(p-.716*Ey,-1*Ey,.072,Steel);
                for(int j=0;j<=10;j++){
                    var edge=(.6+.422*j)*Ex+k*1.29*Ez;
                    // Welded root blocks where the transverse webs meet the rim.
                    for(int s=-1;s<=1;s+=2){
                        var a=edge+.062*s*Ex-.06*n;
                        Beam(a+.022*s*Ex,a-.038*s*Ex-.096*n,.038,.47,Ey,0x1A716C66);
                    }
                    var seatEdge=edge+.079*n;
                    Pipe(seatEdge-.007*n,seatEdge+.006*n,.037,DarkMetal,14,true);
                    Stud(seatEdge+.006*n,n,.024,Steel);
                }
            }
        }
        // Four longitudinal service trunks. Both lines turn into sealed
        // bulkhead fittings at the stage ends. A paired temperature and
        // pressure pickup is installed on the accessible port trunk.
        void TrunkElbow(D3 p,D3 start,D3 radial,double r)
        {
            // True quarter bend. A fillet on the centre line can tear the
            // inner radius if the thin return disappears into the ferrule.
            const double turn=.143;
            const int segments=11,sides=24;
            var side=Unit(Cross(radial,start));
            for(int i=0;i<=segments;i++){
                double a=.25*Tau*i/segments;
                var v=Math.Cos(a)*radial+Math.Sin(a)*start;
                var u=p+turn*(v-radial);
                for(int j=0;j<=sides;j++){
                    double angle=Tau*j/sides;
                    var normal=Math.Cos(angle)*side+Math.Sin(angle)*v;
                    int b=Add(u+r*normal,normal,0x027D8588,angle*r,a*turn);
                    if(i>0 && j>0)Quad(b-sides-2,b-sides-1,b,b-1);
                }
            }
        }
        void Raceways()
        {
            foreach(double degrees in new[]{69.0,159.0,249.0,339.0}){
                var n=RadiusAt(degrees*Rad);var x=Tangent(degrees*Rad);
                var p=4.7*n;
                for(int side=0;side<=1;side++){
                    double r=side==0?.097:.066;
                    for(int dir=-1;dir<=1;dir+=2){
                        var u=p+.194*side*x+(dir<0?1.1:28.44)*Ey;
                        var v=u+dir*.214*Ey-.143*n;
                        Pipe(v-.038*n,v+.018*n,r*1.42,Iron,22,true);
                        Pipe(v+.017*n,v+.053*n,r*1.211,Titanium,24,true);
                        Pipe(u-.005*dir*Ey,u+.071*dir*Ey,r*.976,0x027D8588,24);
                        TrunkElbow(u+.071*dir*Ey,dir*Ey,n,r*.976);
                        Pipe(u-.028*Ey,u+.028*Ey,r*1.048,Nickel,24);
                    }
                }
                if(degrees!=159)continue;
                // Recessed seam with two split bands, independent static
                // bonding jumper and a detachable access pad.
                var c=p+5.334*Ey;
                Pipe(c-.231*Ey,c+.23*Ey,.1015,0x02484948,36);
                Pipe(c-.18*Ey,c+.173*Ey,.1045,0x028A8780,38);
                for(int sign=-1;sign<=1;sign+=2){
                    var y=sign*Ey;
                    var b=c+.196*y;
                    Pipe(b-.019*y,b+.019*y,.113,0x029F9F98,34,true);
                    Ring(b+.017*y,Ey,.111,.004,DarkMetal,34,5);
                    var point=b+.114*n-.041*x;
                    Rect(point,.025*x,.021*y,.015*n,0x02514D46);
                    Pipe(point-.031*x,point+.037*x,.009,Steel,12,true);
                    CapScrew(point-.025*x,-1*x,.012,Titanium,true);
                    var lug=b+.099*n+.051*x;
                    Pipe(lug-.011*n,lug+.012*n,.014,Annealed,12,true);
                    CapScrew(lug+.012*n,n,.009,Steel);
                }
                var bonding=c+.109*n+.051*x;
                Loom(bonding-.196*Ey,bonding+.196*Ey,.042*n+.052*x,.0068,0x1A756555,17);
                // Thermocouple in the smaller jacket. Its strain relief
                // transfers load to the rail rather than to the sensor tip.
                var probe=p+.194*x+6.404*Ey;
                Pipe(probe-.104*Ey,probe+.104*Ey,.069,0x027A7670,34);
                for(int i=-1;i<=1;i+=2){
                    var m=probe+.077*i*Ey;
                    Pipe(m-.014*Ey,m+.014*Ey,.076,0x023E4549,30,true);
                    Ring(m,Ey,.076,.0034,Nickel,27,5);
                }
                var tee=probe+.069*n;
                Ferrule(tee,n,.022,0x1A877865);
                Pipe(tee+.033*n,tee+.082*n,.018,Charcoal,18);
                var leg=4.584*n+.347*x+6.766*Ey;
                Cover(leg,.064*x,.089*Ey,.015,.058,0x02787F81,Iron);
                for(int s=-1;s<=1;s+=2)CapScrew(leg+.059*n+.067*s*Ey,n,.011,Nickel);
                Ferrule(leg+.058*n,n,.021,Steel);
                Duct(.009,0x02242626,12,tee+.069*n,tee+.133*n,
                    tee+.159*n+.056*x+.081*Ey,leg+.313*n-.031*Ey,leg+.088*n);
                var tap=p+.096*n+6.645*Ey;
                Ferrule(tap,n,.021,0x02898170);
                Pipe(tap+.029*n,tap+.061*n,.022,0x02484C4C,14,true);
                CapScrew(tap+.061*n,n,.016,Titanium,true);
            }
        }
        void UmbilicalFairings()
        {
            InstrumentLoom();
            Raceways();
            foreach(double angle in new[]{98.1,149.6,245.4}){
                var d=RadiusAt(angle*Rad);
                var e=Tangent(angle*Rad);
                var y=4.73*d;
                for(int j=0;j<=12;j++){
                    var clamp=y+(3.479+j*1.891)*Ey;
                    for(int s=-1;s<=1;s+=2){
                        var line=clamp+s*.081*e;
                        double r=s>0?.072:.044;
                        Pipe(line-.089*Ey,line+.089*Ey,r+.012,Charcoal,20);
                        Pipe(line-.076*Ey,line+.076*Ey,r+.016,0x02757B7E,20);
                        for(int k=-1;k<=1;k+=2)
                            Ring(line+.077*k*Ey,Ey,r+.012,.0045,Silver,18,5);
                        var socket=clamp+.095*d+s*.131*e;
                        CapScrew(socket,d,.016,0x0253595B,j%4==0);
                    }
                    // Each expansion spool receives two couplings and a
                    // short corrugated section between the fixed pipe runs.
                    if((j&1)!=0)continue;
                    var centre=clamp+.313*Ey+.081*e;
                    Pipe(centre-.147*Ey,centre+.147*Ey,.079,Iron,20,true);
                    for(int k=-1;k<=1;k+=2){
                        var p=centre+.144*k*Ey;
                        Tube(p,p+.043*k*Ey,.089,.074,Nickel,20);
                        Pipe(p-.041*k*Ey,p,.092,Titanium,18,true);
                    }
                    for(int k=-5;k<=5;k++)
                        Ring(centre+.017*k*Ey,Ey,.081,.0069,0x02939899,24,5);
                }
                var offset=4.679*d+.252*e;
                for(int j=0;j<7;j++){
                    var p=offset+(3.791+j*3.651)*Ey;
                    Pipe(p-.173*Ey,p+.138*Ey,.027,0x022E383E,14,true);
                    Rect(p-.036*d,.049*d,.067*Ey,.034*e,0x02697778);
                    CapScrew(p+.029*d,d,.015,Silver);
                    if(j<6)Pipe(p+.132*Ey,p+3.49*Ey,.018,0x02282C2E,12);
                    if(j==0||j==6)Loom(p,4.574*d+.338*e+(j==0?3.268:26.441)*Ey,.118*d,.021,Black,10);
                }
            }
        }
        void InstrumentLoom()
        {
            // Over-board optical station. Three sealed junctions pick up
            // the longitudinal harness on the port service trunk. The
            // connector collars are accessible from the outboard face.
            var d=RadiusAt(149.6*Rad);
            var e=Tangent(149.6*Rad);
            foreach(double y in new[]{11.96,19.432,24.993}){
                var bed=4.516*d-.446*e+y*Ey;
                Cover(bed,.182*e,.239*Ey,.054,.079,0x02B5B7B0,0x02434547);
                Cover(bed+.079*d,.161*e,.209*Ey,.047,.011,Iron,DarkMetal);
                Cover(bed+.09*d,.153*e,.2*Ey,.041,.054,0x02717576,Titanium);
                var lid=bed+.144*d;
                for(int s=-1;s<=1;s+=2){
                    var stub=lid+s*.082*Ey+.044*e;
                    Ferrule(stub,d,.029,s==1?0x028E744Fu:Nickel);
                    var b=4.73*d-.081*e+(y+s*.277)*Ey;
                    Pipe(b-.051*Ey,b+.051*Ey,.051,Steel,24,true);
                    Pipe(b-.01*d,b+.073*d,.032,0x02434849,20,true);
                    CapScrew(b+.072*d,d,.024,DarkMetal);
                    // Small service loop, two P-clips and strain-relief boot.
                    var f=stub+.044*d;
                    var end=b+.045*d;
                    D3 mid=.5*(f+end)+.079*d+.031*s*Ey;
                    Pipe(stub+.044*d,stub+.074*d,.026,Charcoal,14,true);
                    Loom(stub+.071*d,mid,.035*d-.049*e,.015,0x0229343A,12);
                    Loom(mid,end,.033*d+.018*s*Ey,.015,0x0231393A,12);
                    Ring(f+.018*d,d,.026,.0022,Steel,18);
                    for(int j=-1;j<=1;j+=2)
                        CapScrew(lid+.162*s*Ey+.109*j*e,d,.012,Steel,j==s);
                    var h=lid-.086*e+.053*s*Ey;
                    Cover(h,.035*e,.043*Ey,.009,.004,DarkMetal,Steel);
                    Disc(h+.0042*d,d,.022,Glazed,18);
                    Ring(h+.0049*d,d,.024,.003,Iron,16);
                }
                // The lapped shim continues under the feet on the shell.
                var baseRail=4.556*d-.202*e+(y+.447)*Ey;
                Cover(baseRail,.151*e,.069*Ey,.025,.05,0x02A0A3A1,Iron);
                for(int j=-1;j<=1;j+=2)
                    CapScrew(baseRail+.051*d+.092*j*e,d,.018,Nickel,true);
            }
            // Offset-wrap protective metal tape on the last straight
            // section before the yoke. No printed or screen-aligned marks.
            for(int j=0;j<5;j++){
                var pipe=4.73*d+.081*e+(8.965+3.782*j)*Ey;
                Pipe(pipe-.078*Ey,pipe+.078*Ey,.0735,0x029CA4A6,30);
                for(int i=-1;i<=1;i+=2){
                    var collar=pipe+.069*i*Ey;
                    Pipe(collar-.009*Ey,collar+.009*Ey,.075,0x023E4646,26);
                    Ring(collar,Ey,.075,.0029,0x02A38A68,26,4);
                }
            }
        }
        // Segmented acoustic liners, pressure vent surrounds and the stiff
        // flanges carrying the two linear-separation assemblies.
        void ShroudLiners()
        {
            for(int i=1;i<12;i++){
                double a=-.5*Math.PI+i*Math.PI/12;
                var d=RadiusAt(a);var e=Tangent(a);
                for(int k=0;k<4;k++){
                    double y=32.815+2.813*k;
                    var p=4.369*d+y*Ey;
                    // The panel is curved by the hoop spacing. Its centre
                    // stands off from the shell to clear the cable returns.
                    double h=1.346;
                    for(int s=-1;s<=1;s+=2){
                        var x=RadiusAt(a+s*.052);
                        var m=4.378*x+y*Ey;
                        Quilt(m,-.208*Tangent(a+s*.052),h*Ey,.026,
                            k==1||k==2?0x10AEAFA9u:0x10C6C0AFu,0x025B6062);
                    }
                    var b=p-.023*d;
                    Rect(b,.017*d,.022*e,1.39*Ey,0x026C7374);
                    for(int j=-1;j<=1;j+=2){
                        var t=b+j*1.264*Ey;
                        Pipe(t,t-.031*d,.031,Steel,10,true);
                        Disc(t-.032*d,-1*d,.016,Charcoal,6);
                    }
                }
            }
            for(int j=-1;j<=1;j+=2){
                var d=j*Ez;
                var seat=.155*Ex+4.361*d;
                var start=seat+32.631*Ey;
                var end=seat+42.533*Ey;
                Pipe(start,end,.024,0x022D3436,14,true);
                for(int i=0;i<12;i++){
                    var p=start+(.151+.86*i)*Ey;
                    Rect(p,.062*Ex,.028*Ey,.042*d,Iron);
                    CapScrew(p-.042*d,-1*d,.019,Steel);
                }
                foreach(double h in new[]{33.612,36.371,39.128,41.891}){
                    var p=.18*Ex+4.559*d+h*Ey;
                    Rect(p,.083*Ex,.137*Ey,.076*d,0x02959DA1);
                    for(int m=-1;m<=1;m+=2)
                        CapScrew(p+.076*d+.076*m*Ey,d,.024,0x02505456,true);
                }
            }
        }
    }
}
