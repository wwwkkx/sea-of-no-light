using System;
using Wspace.Flight;
using static Wspace.LaunchMath;
using static Wspace.LaunchSite;
using static Wspace.LaunchFinish;
using static Wspace.Flight.PlanetGrid;

namespace Wspace
{
    internal static partial class LaunchSite
    {
        // Elevations fitted to the local SOL Earth surface. The three approach
        // roads and the freight spur are original fictional alignments.
        internal static readonly D3[][] Routes={
            new[]{
                V(-145,.138,-349),V(-144.2,-1.17,-380.38),V(-143.39,-2.25,-411.76),V(-145,-3.09,-443),
                V(-150.65,-3.65,-474.69),V(-163,-3.98,-504),V(-181.11,-4.09,-529.69),V(-202.32,-4.02,-552.98),
                V(-227,-3.82,-572),V(-261.32,-3.51,-592.37),V(-296.53,-3.41,-611.49),V(-332.68,-3.19,-628.62),
                V(-369.82,-2.86,-643.04),V(-408,-2.43,-654),V(-451.35,-1.99,-663.11),V(-495,-1.76,-670.62),
                V(-538.88,-1.43,-676.88),V(-582.92,-1,-682.25),V(-627.05,-1.07,-687.1),V(-671.23,-1.03,-691.78),
                V(-715.38,-1,-696.65),V(-759.43,-0.72,-702.08),V(-803.33,-0.23,-708.4),V(-847,0.42,-716),
                V(-890.78,1.18,-724.15),V(-934.74,1.2,-732.03),V(-978.75,0.9,-739.96),V(-1022.71,0.93,-748.21),
                V(-1066.5,1.29,-757.08),V(-1110,1.93,-766.87),V(-1153.12,2.76,-777.86),V(-1195.74,3.69,-790.35),
                V(-1237.73,4.48,-804.63),V(-1279,4.92,-821),V(-1319.46,5.47,-842.09),V(-1357.24,5.99,-868.12),
                V(-1393.29,6.62,-897.33),V(-1428.52,6.77,-927.99),V(-1463.88,5.64,-958.33),V(-1500.29,4.8,-986.61),
                V(-1538.68,4.26,-1011.09),V(-1580,4,-1030),V(-1621.77,3.99,-1044.58),V(-1663.79,4.14,-1058.33),
                V(-1706.04,4.4,-1071.31),V(-1748.51,4.22,-1083.59),V(-1791.16,4.13,-1095.23),V(-1833.99,4.07,-1106.31),
                V(-1876.96,4.1,-1116.89),V(-1920.07,4.25,-1127.03),V(-1963.28,4.49,-1136.82),V(-2006.59,4.84,-1146.31),
                V(-2049.96,5.33,-1155.58),V(-2093.38,5.95,-1164.69),V(-2136.83,6.7,-1173.71),V(-2180.28,7.56,-1182.7),
                V(-2223.72,7.55,-1191.74),V(-2267.13,7.1,-1200.9),V(-2310.48,6.76,-1210.23),V(-2353.75,6.23,-1219.81),
                V(-2396.94,5.23,-1229.71),V(-2440,-0.63,-1240),
            },
            new[]{
                V(-472,.132,104),V(-511.39,-0.95,102.58),V(-550.87,-1.72,100.2),V(-590.17,-2.2,99.73),
                V(-629,-2.39,104),V(-672.22,-2.36,117.17),V(-714.17,-2.16,135.97),V(-755.81,-1.86,155.49),
                V(-798.1,-1.75,170.8),V(-842,-1.53,177),V(-886.72,-1.2,170.97),V(-929.88,-0.74,155.99),
                V(-972.39,-0.15,136.73),V(-1015.13,0.55,117.84),V(-1059,1.36,104),V(-1103.19,1.06,94.64),
                V(-1147.49,0.96,85.77),V(-1191.86,1.05,77.33),V(-1236.31,1.31,69.25),V(-1280.82,1.72,61.46),
                V(-1325.37,2.24,53.88),V(-1369.95,2.92,46.46),V(-1414.54,3.76,39.11),V(-1459.14,4.72,31.77),
                V(-1503.72,5.8,24.37),V(-1548.28,6.57,16.84),V(-1592.81,6.52,9.11),V(-1637.27,5.63,1.1),
                V(-1681.68,4.93,-7.24),V(-1726,4.42,-16),V(-1770.64,4.08,-25.13),V(-1815.25,3.87,-34.41),
                V(-1859.84,3.77,-43.8),V(-1904.4,3.62,-53.31),V(-1948.94,3.63,-62.93),V(-1993.46,3.81,-72.63),
                V(-2037.96,4.12,-82.42),V(-2082.45,4.54,-92.28),V(-2126.92,4.8,-102.19),V(-2171.39,5.29,-112.16),
                V(-2215.85,5.98,-122.16),V(-2260.3,6.85,-132.19),V(-2304.75,7.87,-142.23),V(-2349.2,9.02,-152.27),
                V(-2393.65,10.28,-162.31),V(-2438.1,10.67,-172.33),V(-2482.56,10.55,-182.32),V(-2527.03,10.54,-192.27),
                V(-2571.51,10.63,-202.16),V(-2616,4.13,-212),
            },
            new[]{
                V(472,.132,224),V(515.57,-1.27,225.07),V(559.19,-2.68,226.84),V(602.71,-4.47,227.2),
                V(646,-6.09,224),V(690.77,-7.48,216.87),V(735.21,-8.61,207.81),V(779.42,-9.5,197.5),
                V(823.55,-10.15,186.63),V(867.7,-10.59,175.9),V(912,-10.83,166),V(956.44,-10.92,155.54),
                V(1000.78,-10.87,143.32),V(1045.09,-10.71,130.26),V(1089.4,-11.14,117.25),V(1133.78,-11.45,105.21),
                V(1178.28,-11.66,95.06),V(1222.95,-12.09,87.7),V(1267.84,-12.29,84.04),V(1313,-12.27,85),
                V(1355.77,-12.05,92.24),V(1396.88,-11.69,105.9),V(1436.82,-11.21,124.19),V(1476.07,-11.07,145.34),
                V(1515.12,-10.82,167.58),V(1554.47,-10.76,189.11),V(1594.6,-10.59,208.18),V(1636,-10.31,223),
                V(1679.78,-9.92,235.11),V(1723.75,-9.84,246.44),V(1767.89,-10.49,257.1),V(1812.17,-11.04,267.17),
                V(1856.58,-12.02,276.75),V(1901.09,-12.79,285.92),V(1945.68,-13.35,294.79),V(1990.32,-13.72,303.44),
                V(2034.99,-13.95,311.97),V(2079.67,-14.06,320.47),V(2124.33,-14.05,329.03),V(2168.96,-14.6,337.74),
                V(2213.52,-15.03,346.7),V(2258,-20.63,356),
            },
            new[]{
                V(-2539.04,8.5,780.87),V(-2499.04,8.72,769.92),V(-2459.04,8.94,759.51),V(-2419.04,9.15,749.65),
                V(-2379.04,9.37,740.33),V(-2339.04,9.58,731.55),V(-2299.04,9.8,723.32),V(-2259.04,10.02,715.63),
                V(-2219.04,10.23,708.49),V(-2179.04,10.45,701.89),V(-2139.04,10.66,695.83),V(-2099.04,10.88,690.32),
                V(-2053.58,10.17,684.3),V(-2008.12,9.57,678.23),V(-1962.67,9.09,672.16),V(-1917.21,8.71,666.14),
                V(-1871.73,8.4,660.22),V(-1826.24,8.02,654.46),V(-1780.73,7.75,648.91),V(-1735.19,7.59,643.61),
                V(-1689.62,6.67,638.62),V(-1644,5.76,634),V(-1599.71,4.87,629.68),V(-1555.43,4.14,625.34),
                V(-1511.14,3.87,620.98),V(-1466.84,3.7,616.63),V(-1422.54,3.11,612.31),V(-1378.24,2.69,608.03),
                V(-1333.93,2.43,603.82),V(-1289.61,2.31,599.68),V(-1245.28,2.3,595.64),V(-1200.95,2.15,591.72),
                V(-1156.61,2.13,587.94),V(-1112.25,2.22,584.31),V(-1067.89,2.41,580.85),V(-1023.52,2.4,577.58),
                V(-979.13,1.51,574.53),V(-934.73,0.62,571.69),V(-890.32,-0.25,569.11),V(-845.9,-0.2,566.78),
                V(-801.46,0.21,564.74),V(-757,0.85,563),V(-715.28,1.59,562.48),V(-673.59,1.66,563.66),
                V(-631.92,1.32,566.17),V(-590.27,1.08,569.66),V(-548.63,0.71,573.76),V(-506.99,0.48,578.1),
                V(-465.35,0.39,582.33),V(-423.69,0.42,586.09),V(-382,0.57,589),V(-337.89,0.83,591.4),
                V(-293.77,0.6,593.6),V(-249.63,0.49,595.63),V(-205.49,0.3,597.54),V(-161.35,-0.38,599.36),
                V(-117.2,-0.86,601.12),V(-73.05,-1.12,602.86),V(-28.9,-1.17,604.61),V(15.25,-1.04,606.42),
                V(59.39,-0.77,608.31),V(103.52,-0.39,610.33),V(147.64,-1.01,612.5),V(191.75,-1.4,614.87),
                V(235.84,-1.55,617.47),V(279.91,-1.51,620.33),V(323.97,-1.31,623.5),V(368,-1.01,627),
                V(412.28,-1.38,630.95),V(456.51,-2.27,635.37),V(500.7,-3.16,640.21),V(544.85,-4.04,645.44),
                V(588.97,-4.93,651),V(633.05,-5.34,656.86),V(677.1,-5.18,662.98),V(721.13,-4.85,669.32),
                V(765.13,-4.41,675.83),V(809.1,-4.56,682.48),V(853.06,-4.6,689.21),V(897,-5.44,696),
                V(940.59,-6.17,702.87),V(984.15,-6.97,709.96),V(1027.68,-7.51,717.24),V(1071.18,-7.76,724.69),
                V(1114.66,-7.73,732.27),V(1158.12,-7.47,739.96),V(1201.57,-7.04,747.72),V(1245.01,-6.5,755.53),
                V(1288.44,-6.33,763.37),V(1331.88,-6.03,771.19),V(1375.33,-5.63,778.98),V(1418.78,-5.11,786.7),
                V(1462.25,-5.48,794.32),V(1505.74,-5.74,801.82),V(1549.26,-6.12,809.17),V(1592.8,-6.49,816.33),
                V(1636.38,-6.74,823.29),V(1680,-6.87,830),V(1724.13,-6.9,836.36),V(1768.34,-7.06,842.19),
                V(1812.6,-6.88,847.58),V(1856.9,-6.41,852.64),V(1901.24,-5.75,857.44),V(1945.6,-4.97,862.09),
                V(1985.6,-5.23,866.59),V(2025.6,-5.56,871.75),V(2065.6,-6.02,877.59),V(2105.6,-6.63,884.11),
                V(2145.6,-7.35,891.29),V(2185.6,-8.07,899.15),V(2225.6,-8.58,907.67),V(2265.6,-9.1,916.87),
                V(2305.6,-9.61,926.75),V(2345.6,-10.13,937.29),V(2385.6,-10.65,948.51),
            },
        };
        internal static double RouteHalf(int route)=>route<2?8:route==3?5.5:5;
        internal static D3 RouteSide(int route,int i)
        {
            var path=Routes[route];
            if(i==0 && route!=3)return route==0?-1*Ex:route==1?Ez:-1*Ez;
            return Unit(Cross(Ey,path[Math.Min(path.Length-1,i+1)]-path[Math.Max(0,i-1)]));
        }
        internal readonly struct Access
        {
            internal readonly D3 From,To;
            internal readonly double Half;
            internal Access(D3 a,D3 b,double half){From=a;To=b;Half=half;}
        }
        // The survey, camera height checks and actual road builder share
        // one set of tie-in elevations, including the north freight pier.
        internal static readonly Access[] Links={
            new Access(V(-202,-.695,-432),V(-151,-2.691,-433),4.68),
            new Access(V(590,-3.702,125),V(590,-3.772,221),5),
            new Access(V(521,-3.729,55),V(536,-5.149,-18),5),
            new Access(V(-613,-1.462,-99),V(-582,-2.051,94),4.891),
            new Access(V(-337,.09,349),V(-320,-2.123,415),4.93),
            new Access(V(-248,-2.075,469),V(-239,1.213,563),4.59),
            new Access(V(430,-3.181,-392),V(487,-3.517,-383),4.07),
            new Access(V(487,-3.517,-383),V(512,-3.891,-347),4.07),
            new Access(V(512,-3.891,-347),V(512,-3.619,-255),4.07),
            new Access(V(512,-3.619,-255),V(506,-4.277,-135),4.289),
            new Access(V(506,-4.277,-135),V(537,-5.121,-96),4.174),
            new Access(V(-620,-.492,-316),V(-612,-1.46,-172),4.12),
            new Access(V(-583,-.493,-411),V(-527,-.55,-411),4.14),
            new Access(V(-527,-.55,-411),V(-429,-.815,-434),4.14),
            new Access(V(-429,-.815,-434),V(-281,-.663,-434),4.14)
        };
        static readonly Block[] remotes={
            new Block(-241,-414,82,10.8,59),
            new Block(555,91,83,21,76),
            new Block(575,-61,89,16,97),
            new Block(-574,-134,87,13,79),
            new Block(-286,441,84,14,62),
            new Block(395,-419,83,11,63),
            new Block(-291,572,113,5.1,26),
            new Block(-646,-368,128,12,106)
        };
        static double RoadFloor(double x,double z)
        {
            double height=-1e6;
            for(int route=0;route<Routes.Length;route++){
                var path=Routes[route];
                double half=route<2?8.8:6;
                for(int i=1;i<path.Length;i++){
                    var a=path[i-1];var b=path[i];
                    if(Math.Abs(x-a.X)>76 || Math.Abs(z-a.Z)>76)continue;
                    double dx=b.X-a.X,dz=b.Z-a.Z;
                    double fraction=Clamp((dx*(x-a.X)+dz*(z-a.Z))/(dx*dx+dz*dz),0,1);
                    double ex=x-a.X-fraction*dx,ez=z-a.Z-fraction*dz;
                    double d2=ex*ex+ez*ez;
                    if(d2>400)continue;
                    double h=Mix(a.Y,b.Y,fraction)+.38-.61*Math.Max(0,Math.Sqrt(d2)-half);
                    if(route==3 && (i<=3||i>=path.Length-3)){
                        double edge=i<=3?i-1+fraction:path.Length-i-fraction;
                        if(Math.Abs(ex)<14 && Math.Abs(ez)<14 && edge<2.21){
                            double fade=(1-Smooth(8.23,13.7,Math.Sqrt(d2)))*(1-Smooth(2.04,2.21,edge));
                            h=Math.Max(h,Mix(a.Y,b.Y,fraction)+9.11*fade);
                        }
                    }
                    height=Math.Max(height,h);
                }
            }
            foreach(var road in Links){
                var a=road.From;var b=road.To;
                double dx=b.X-a.X,dz=b.Z-a.Z;
                double u=Clamp(((x-a.X)*dx+(z-a.Z)*dz)/(dx*dx+dz*dz),0,1);
                double ex=x-a.X-u*dx,ez=z-a.Z-u*dz;
                double d2=ex*ex+ez*ez;
                if(d2>225)continue;
                double level=Mix(a.Y,b.Y,u)+.38;
                height=Math.Max(height,level-1.37*Math.Max(0,Math.Sqrt(d2)-road.Half));
            }
            foreach(var b in remotes){
                var h=b.Top(x,z);
                if(h>0)height=Math.Max(height,h);
            }
            return height;
        }
    }
    internal sealed partial class LaunchMesh
    {
        void AccessRoutes()
        {
            for(int route=0;route<Routes.Length;route++){
                var path=Routes[route];
                bool railway=route==3;
                double half=RouteHalf(route);
                for(int i=1;i<path.Length;i++){
                    var a=path[i-1];var b=path[i];
                    var e=RouteSide(route,i-1);var f=RouteSide(route,i);
                    // Graduated shoulders sink below the actual map edge.
                    void Stripe(double center,double width,double above,uint paint)
                    {
                        var p=a+above*Ey;
                        var q=b+above*Ey;
                        Sheet(p+(center-width)*e,q+(center-width)*f,
                            q+(center+width)*f,p+(center+width)*e,paint);
                    }
                    Stripe(0,half,0,railway?Clinker:Tarmac);
                    if(route<2){
                        Stripe(.17,.063,.008,Ochre);Stripe(-.17,.063,.008,Ochre);
                    }else if(!railway)Stripe(0,.117,.011,Line);
                    for(int m=-1;m<=1;m+=2){
                        var p=a+m*half*e;var q=b+m*half*f;
                        var lowa=p+.877*m*e;var lowb=q+.877*m*f;
                        Sheet(p,q,lowb,lowa,Clinker);
                        Sheet(lowa,lowb,lowb+12.06*m*f-8.89*Ey,lowa+12.06*m*e-8.89*Ey,Stone);
                        if(!railway){
                            Stripe((half-.57)*m,.113,.008,Chalk);
                            Stripe((half-.096)*m,.18,.008,Cement);
                        }
                        if(route<2){
                            for(int k=0;k<4;k++){
                                double u=(k+.382)*.25,v=(k+.839)*.25;
                                var start=a+3.936*m*e;var end=b+3.936*m*f;
                                var v0=Lerp(start,end,u)+.008*Ey;
                                var v1=Lerp(start,end,v)+.008*Ey;
                                Sheet(v0-.084*e,v1-.084*f,v1+.084*f,v0+.084*e,Chalk);
                            }
                        }
                        if(railway){
                            for(int j=-1;j<=1;j+=2){
                                double lane=2.261*m+.733*j;
                                var s=a+lane*e+.176*Ey;var t=b+lane*f+.176*Ey;
                                Beam(s,t,.135,.192,Steel);
                            }
                            Stripe(2.26*m,1.39,.031,Grating);
                        }
                        if(i<9 && route!=3){
                            var s=p+.802*Ey;var t=q+.802*Ey;
                            Beam(s,t,.098,.226,Steel);
                            for(int k=0;k<7;k++){
                                var post=Lerp(s,t,k/7.0);
                                Box(post-.312*Ey,.171,1.069,.171,Steel);
                                if(k==0)Box(post+.196*Ey,.231,.217,.209,Ochre);
                            }
                        }
                    }
                    if(i<6 && !railway)LightPole(a+(half+1.311)*e-.39*Ey,-1*e,9.762);
                }
            }
            // Catenary, suspension wires and an empty six-car supply train.
            var line=Routes[3];
            for(int i=3;i+3<line.Length;i+=2){
                var dir=Unit(line[i+1]-line[i-1]);
                var toward=Unit(Cross(Ey,dir));
                var a=line[i]+5.091*toward;
                Pipe(a,a+7.746*Ey,.144,Steel,6);
                Pipe(a+6.986*Ey,a+6.986*Ey-7.927*toward,.104,Iron,6);
                Pipe(a+5.291*Ey,a+6.985*Ey-3.758*toward,.085,Steel,5);
                for(int side=-1;side<=1;side+=2){
                    var b=line[i]+6.914*Ey+2.261*side*toward;
                    Pipe(b,b-.539*Ey,.096,Chalk,6);
                    if(i<5)continue;
                    var previous=line[i-2]+6.375*Ey+2.261*side*Unit(Cross(Ey,line[i-1]-line[i-3]));
                    D3 At(double u)=>Lerp(previous,b-.539*Ey,u)-1.673*u*(1-u)*Ey;
                    for(int k=0;k<4;k++)
                        Pipe(At(k*.25),At((k+1)*.25),.025,Iron,4);
                }
            }
            D3 Track(double s){
                int i=0;
                while(i+1<line.Length && line[i].X<71)i++;
                while(i+2<line.Length){
                    double length=Magnitude(line[i+1]-line[i]);
                    if(s<=length)break;
                    s-=length;i++;
                }
                var dir=Unit(line[i+1]-line[i]);
                return line[i]+s*dir+2.261*Unit(Cross(Ey,dir));
            }
            for(int j=0;j<6;j++){
                double d=10.031+j*20.143;
                var tail=Track(d-7.23);var front=Track(d+7.23);
                var dir=Unit(front-tail);var side=Unit(Cross(Ey,dir));
                var p=.5*(tail+front);var up=Cross(dir,side);
                Rect(p+1.386*up,9.726*dir,.281*up,1.563*side,Iron);
                if(j==0){
                    Rect(p+2.631*up,9.672*dir,1.117*up,1.589*side,Red);
                    Rect(p+3.848*up,9.511*dir,.391*up,1.611*side,ControlGlass);
                    Rect(p+4.421*up,9.539*dir,.197*up,1.616*side,Steel);
                    for(int k=-1;k<=1;k+=2){
                        Rect(p+1.898*up+1.597*k*side,9.571*dir,.124*up,.026*side,Chalk);
                        Rect(p+3.276*up+1.593*k*side,5.832*dir,.641*up,.084*side,Louver);
                        Rect(p+2.233*up-9.683*dir+1.124*k*side,.044*dir,.163*up,.251*side,Lamp);
                    }
                }else{
                    Pipe(p-8.819*dir+3.128*up,p+8.819*dir+3.128*up,1.463,Blanket,16,true);
                    for(int k=0;k<4;k++){
                        var q=p+(k-1.5)*4.841*dir+3.128*up;
                        Ring(q,dir,1.468,.071,Steel,16,4);
                    }
                    Pipe(p+4.521*up,p+4.871*up,.422,Iron,12,true);
                    Rect(p+4.536*up+1.128*side,6.236*dir,.101*up,.347*side,Grating);
                    Pipe(p-6.119*dir+5.067*up+1.431*side,p+6.119*dir+5.067*up+1.431*side,.041,Ochre,6);
                    for(int k=-2;k<=2;k++){
                        var hand=p+3.06*k*dir+1.431*side;
                        Pipe(hand+4.566*up,hand+5.067*up,.036,Steel,5);
                    }
                }
                for(int m=-1;m<=1;m+=2){
                    var truck=p+7.232*m*dir;
                    Rect(truck+1.066*up,1.76*dir,.261*up,1.274*side,Iron);
                    Rect(p+10.003*m*dir+1.232*up,.199*dir,.113*up,.144*side,DarkMetal);
                    for(int axle=-1;axle<=1;axle+=2){
                        var shaft=truck+1.181*axle*dir+.714*up;
                        Pipe(shaft-1.036*side,shaft+1.036*side,.096,Iron,7);
                        for(int k=-1;k<=1;k+=2)
                            Pipe(shaft+.642*k*side,shaft+.831*k*side,.442,Charcoal,10,true);
                    }
                }
            }
        }
        // End sections disappear into enclosed inspection halls where the
        // natural ground starts rising. Keep the inner doors in shadow.
        void RailHall(D3 a,D3 b)
        {
            D3 along=Unit(b-a),side=Unit(Cross(Ey,along)),up=Cross(along,side);
            double span=Magnitude(b-a);
            D3 P(double x,double y,double z)=>a+x*side+y*up+z*along;
            void R(double x,double y,double z,double width,double h,double d,uint paint)
                =>Rect(P(x,y,z),width*.5*side,h*.5*up,d*.5*along,paint);
            R(0,7.079,span*.5,14.164,.682,span+3,SteelBlue);
            R(0,7.494,span*.5,15.572,.258,span+4.49,Steel);
            R(0,1.149,span+.148,14.246,12.082,1.337,Iron);
            for(int m=-1;m<=1;m+=2){
                R(6.913*m,.217,span*.5,.844,13.728,span+.086,Siding);
                R(6.977*m,5.572,span*.5,.962,1.086,span+.122,ControlGlass);
                R(7.313*m,2.487,span*.5,.117,.438,span+.139,Orange);
                R(9.234*m,-.217,span*.5,4.581,.716,span+.113,Clinker);
                for(int k=0;k<12;k++){
                    double z=k*span/11;
                    R(7.176*m,2.721,z,.658,8.47,.528,Steel);
                    if(k%2==0)R(7.536*m,6.155,z,.257,.277,.927,Flood);
                }
                for(int k=0;k<4;k++)
                    R(5.765*m,1.001+1.513*k,-.219,1.406,1.507,.657,Steel);
            }
            R(0,6.471,-.471,13.764,.698,1.274,Iron);
            R(0,5.891,-.437,11.891,.387,1.344,Louver);
            R(0,6.549,-1.136,12.648,.176,.118,Ochre);
            for(int i=0;i<3;i++){
                double z=10.12+i*span*.397;
                R(0,7.93,z,5.712,.992,6.067,Fog);
                R(0,8.249,z,5.844,.531,6.218,Louver);
                R(0,8.622,z,6.279,.211,6.586,Iron);
            }
        }
    }
}
