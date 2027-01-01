using System;
using Wspace.Flight;
using static Wspace.LaunchMath;

namespace Wspace
{
    internal sealed partial class LaunchMesh
    {
        internal static LaunchShape Build(LaunchPart part)
        {
            var m=new LaunchMesh{
                detailed=part==LaunchPart.Upper || part==LaunchPart.Drive || part==LaunchPart.Ferry ||
                    part==LaunchPart.Cowling || part==LaunchPart.Hook || part==LaunchPart.PayloadHook
            };
            switch(part){
                case LaunchPart.Apron:m.Foundation();break;
                case LaunchPart.Roads:m.SiteRoads();break;
                case LaunchPart.Entrance:m.Gates();break;
                case LaunchPart.Control:m.MissionControl();m.Campus();break;
                case LaunchPart.Hangar:m.HighBay();break;
                case LaunchPart.Power:m.Utilities();break;
                case LaunchPart.Tanks:m.Dewars();break;
                case LaunchPart.Range:m.TrackingRange();break;
                case LaunchPart.Staff:m.SupportSites();break;
                case LaunchPart.Street:m.Streetscape();m.RampSafety();break;
                case LaunchPart.Mount:m.LaunchMount();break;
                case LaunchPart.MountLines:m.MountPlumbing();break;
                case LaunchPart.Tower:m.TowerFrame();break;
                case LaunchPart.TowerLines:m.TowerDetail();break;
                case LaunchPart.Walkway:m.AccessBridge();break;
                case LaunchPart.Feed:m.SupplyArm();break;
                case LaunchPart.Grip:m.RecoveryArm();break;
                case LaunchPart.Clamp:m.Retainer();break;
                case LaunchPart.Core:m.CoreStage();break;
                case LaunchPart.Service:m.BoosterDetails();break;
                case LaunchPart.EngineBay:m.EngineBay();break;
                case LaunchPart.GridFin:m.GridFin();m.FinActuation();break;
                case LaunchPart.Upper:m.UpperStage();m.UmbilicalFairings();break;
                case LaunchPart.Vacuum:m.UpperEngines();break;
                case LaunchPart.Cowling:m.ShellPanel();m.ShroudLiners();break;
                case LaunchPart.Escape:m.AbortTower();break;
                case LaunchPart.Ferry:m.Craft();m.ServiceCollarDetail();break;
                case LaunchPart.Panels:m.CellPanel();m.CellStrings();break;
                case LaunchPart.Arm:m.PanelRoot();break;
                case LaunchPart.Aerial:m.Antenna();break;
                case LaunchPart.Cooling:m.Radiator();break;
                case LaunchPart.Drive:m.TransferModule();m.ApproachDetail();break;
                case LaunchPart.Hook:m.DockHook();m.CaptureLink();break;
                case LaunchPart.Collar:m.DockCollar();m.ReceiverDetail();break;
                case LaunchPart.Approaches:m.AccessRoutes();break;
                case LaunchPart.Storage:m.StorageYards();break;
                case LaunchPart.Dispatch:m.DispatchPlant();break;
                case LaunchPart.Patrol:m.SitePerimeter();break;
                case LaunchPart.Freight:m.FreightYard();break;
                case LaunchPart.CoreBell:m.Bell(-2.762*Ey,.612,2.762,.164,18,false);break;
                case LaunchPart.UpperBell:m.Bell(-3.04*Ey,1.055,3.04,.277,32,true);break;
                case LaunchPart.PayloadHook:m.PayloadRetainer();break;
                case LaunchPart.WingHub:m.WingSwivel();break;
                case LaunchPart.GripRail:m.CatchCarriage();break;
                default:throw new ArgumentOutOfRangeException(nameof(part));
            }
            return m.Pack();
        }
    }

    internal readonly struct LaunchItem
    {
        internal readonly int Slot;
        internal readonly LaunchPart Part;
        internal readonly LaunchBasis Pose;
        internal readonly float Power;
        internal LaunchItem(int slot,LaunchPart part,LaunchBasis basis,double power=0)
        { Slot=slot; Part=part; Pose=basis; Power=(float)power; }
    }

    // Stable slots keep per-part motion vectors valid through staging,
    // off-screen culling and the independent vessel and launch-site passes.
    internal sealed class LaunchAssembly
    {
        internal const int Capacity=112,CraftSlot=48;
        internal readonly LaunchItem[] Items=new LaunchItem[Capacity];
        internal int Count {get;private set;}
        internal void Clear(){Count=0;}
        void Put(int slot,LaunchPart part,LaunchBasis frame,double power=0)
        {
            Items[Count++]=new LaunchItem(slot,part,frame,power);
        }
        internal void Ground(double t)
        {
            var pad=LaunchTrajectory.Pad;
            for(int k=0;k<=(int)LaunchPart.TowerLines;k++)Put(k,(LaunchPart)k,pad);
            Put(84,LaunchPart.Approaches,pad);
            Put(85,LaunchPart.Storage,pad);
            Put(86,LaunchPart.Dispatch,pad);
            Put(87,LaunchPart.Patrol,pad);
            Put(88,LaunchPart.Freight,pad);
            // Retract the flexible seal first. Only then can the corners
            // of the bridge and disconnect flanges swing clear of the ports.
            double boarding=Lift(-5.81,-2.74,t);
            Put(14,LaunchPart.Walkway,pad.Offset(13.144+.206*Lift(-6.24,-5.81,t),122.441,0)
                .Spin(-1.399*boarding));
            for(int j=0;j<3;j++){
                double start=-2.43+j*.29;
                double swing=Lift(start+.32,.23+j*.17,t);
                double height=LaunchSite.FeedLevels[j];
                var root=pad.Offset(13.674+.36*Lift(start,start+.32,t),height,.18);
                Put(15+j,LaunchPart.Feed,root.Spin(-1.214*swing));
            }
            double open=Lift(-11.82,-6.11,t);
            for(int j=0;j<2;j++){
                int sign=2*j-1;
                var q=pad.Offset(14.96,70.78-11*Lift(-4.81,5.64,t),7.186*sign);
                Put(38+j,LaunchPart.GripRail,q);
                Put(18+j,LaunchPart.Grip,q.Offset(-2.41,0,0).Spin(sign*(.032+.611*open)));
            }
            for(int j=0;j<6;j++){
                var root=pad.Spin(LaunchSite.Trench+Tau*(j+.5)/6).Offset(5.74,17.52,0);
                Put(20+j,LaunchPart.Clamp,root.Bank(-1.694*Lift(0,.42,t)));
            }
        }
        internal void Vehicle(LaunchState s)
        {
            double t=s.Time;
            if(t<LaunchTrajectory.Staging+38){
                Put(26,LaunchPart.Core,s.Booster,s.Throttle);
                Put(27,LaunchPart.Service,s.Booster);
                Put(28,LaunchPart.EngineBay,s.Booster,s.Throttle);
                // The centre and inner ring pivot around their individual
                // powerheads. Steering follows the pitch-rate envelope, with
                // smaller load-balancing corrections during peak dynamic pressure.
                double steer=t<LaunchTrajectory.Staging?s.Gimbal:0;
                double inner=LaunchTrajectory.ChamberBanks(t,s.Throttle).X;
                for(int j=0;j<9;j++){
                    var r=j==0?default:1.827*LaunchMesh.RadiusAt(Tau*(j-1+.125)/8);
                    double correction=.0043*s.Throttle*Clamp(s.Pressure/22500,0,1);
                    double yaw=correction*Math.Cos(1.331*t+j*Tau/9);
                    var powerHead=s.Booster.Offset(r.X,-61.238,r.Z)
                        .Bank(steer+correction*Math.Sin(t*.82+j*Tau/9)).Pitch(yaw);
                    Put(89+j,LaunchPart.CoreBell,powerHead,inner);
                }
                for(int i=0;i<4;i++){
                    var pivot=s.Booster.Spin(Tau*(i+.5)/4).Offset(5.51,-9.73,0);
                    double trim=Math.Sin(.76*t+i*1.49)*Lift(162,174,t)*.111;
                    Put(29+i,LaunchPart.GridFin,pivot.Bank(-1.485+.144*Smooth(70,101,t)
                        +1.258*Lift(145,174,t)).Pitch(trim));
                }
            }
            if(t<=552.1){
                Put(33,LaunchPart.Upper,s.Stack);
                Put(34,LaunchPart.Vacuum,s.Stack,s.Throttle2);
                double trim=t>=LaunchTrajectory.Staging?s.Gimbal:0;
                Put(98,LaunchPart.UpperBell,s.Stack.Offset(0,-.048,0).Bank(trim),s.Throttle2);
                if(t>=LaunchTrajectory.ShellRelease-.25){
                    double opening=Lift(LaunchTrajectory.Release-.67,LaunchTrajectory.Release+.08,t);
                    for(int k=0;k<8;k++){
                        var arm=s.Stack.Spin(k*Tau/8).Offset(2.569,31.706,0).Bank(-1.471*opening);
                        Put(99+k,LaunchPart.PayloadHook,arm);
                    }
                }
            }
            if(t<LaunchTrajectory.ShellRelease+24){
                // Two matched pneumatic pairs establish a short translation
                // lead. The unequal end strokes generate the opening torque.
                double dt=t-LaunchTrajectory.ShellRelease;
                double drop=LaunchTrajectory.Stroke(dt,.114);
                double twist=LaunchTrajectory.Stroke(dt,.203);
                for(int j=0;j<2;j++){
                    var shell=s.Fairing.Spin(j*Math.PI).Offset(6.08*drop,38.018,0)
                        .Bank(-.164*twist).Offset(0,-38.018,0);
                    Put(35+j,LaunchPart.Cowling,shell);
                }
                Put(37,LaunchPart.Escape,s.Abort,LaunchTrajectory.EscapePower(t-LaunchTrajectory.EscapeStart));
            }
            if(t>=LaunchTrajectory.ShellRelease-.244){
                Ship(s.Craft,s.Deploy,0,s.Arrays);
            }
            if(t>=LaunchTrajectory.Rendezvous){
                var root=s.Transfer;
                Put(74,LaunchPart.Drive,root,s.Throttle3);
                Put(75,LaunchPart.Collar,root.Offset(0,LaunchTrajectory.ReceiverTravel(t),0));
                for(int j=0;j<8;j++){
                    var pivot=root.Spin(j*Tau/8).Offset(2.476,-.321,0);
                    Put(76+j,LaunchPart.Hook,pivot.Bank(-1.158*(1-s.Latch)));
                }
            }
        }
        internal void Ship(LaunchBasis vessel,double deploy,double burn=0,ArrayLoad arrays=default)
        {
            Put(CraftSlot,LaunchPart.Ferry,vessel,burn);
            double spread=LaunchTrajectory.ArrayStroke(deploy);
            double rotation=Lift(.31,.998,deploy);
            for(int i=0;i<4;i++){
                int port=i<2?1:-1;
                int row=(i&1)==0?1:-1;
                var p=vessel.Spin(port==1?0:Math.PI).Offset(2.32,row*2.74,0);
                var axle=p.Bank(row*.119*spread+arrays.Skew+row*arrays.Scissor);
                int slot=CraftSlot+1+5*i;
                Put(slot,LaunchPart.Arm,axle);
                var joint=axle.Offset(LaunchMesh.CellRoot,0,0).Pitch(-port*.5*Math.PI*rotation);
                Put(107+i,LaunchPart.WingHub,joint);
                for(int j=0;j<4;j++){
                    // The hinge barrels sit on opposite faces. Keep the
                    // knuckles coincident, giving each folded leaf its own
                    // layer instead of rotating two sheets through each other.
                    int fold=(j%2==0?1:-1)*row;
                    double a=fold*89.975*Rad*(1-spread)+arrays.Angle(port,j);
                    var panel=joint.Bank(a).Pitch(fold*.5*Math.PI).Offset(0,0,LaunchMesh.CellOffset);
                    Put(slot+j+1,LaunchPart.Panels,panel);
                    joint=joint.Move(LaunchMesh.CellSpan*panel.X+2*LaunchMesh.CellOffset*panel.Z);
                }
            }
            var dish=vessel.Offset(0,-1.476,2.428);
            Put(69,LaunchPart.Aerial,dish.Pitch(.497-.721*Lift(.321,.95,deploy)).Spin(.215*deploy));
            for(int i=0;i<2;i++){
                var support=vessel.Spin(i*Math.PI).Offset(0,.426,2.48);
                Put(70+i,LaunchPart.Cooling,support.Pitch(-1.275+.976*Lift(.084,.683,deploy)));
            }
        }
    }
}
