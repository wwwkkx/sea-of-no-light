using System;
using System.Threading.Tasks;
using Wspace.Flight;
using static Wspace.Flight.PlanetGrid;

namespace Wspace.Planets
{
    // The render thread sees immutable resident pages. One worker reads a
    // bounded number of nearby replacement pages into a separate pool.
    internal sealed class PlanetSurface : IDisposable
    {
        internal const int Parents=24, Children=36, Slots=Parents+Children;
        const int Batch=3, ParentGoal=16, ChildGoal=23;
        public readonly PlanetArchive File;
        public int Body => File.Body;
        public int Revision { get; private set; }
        public int Loaded { get; private set; }
        public int Requested { get { return goals; } }
        public bool Streaming => loading!=null;
        public bool FullDetail { get; private set; }
        public sealed class Page
        {
            public int Id=-1;
            public byte[] Relief,Color;
            public int Tick,Generation;
            public double Fade;
        }
        public readonly Page[] Bank=new Page[Slots];
        readonly Page[] exchange=new Page[Batch];
        readonly int[] pending=new int[Batch];
        readonly int[] directory;
        readonly int[] touched;
        readonly int[] wanted=new int[ParentGoal+ChildGoal];
        readonly int[] candidate=new int[6*13*13];
        readonly double[] distance=new double[6*13*13];
        int goals,tick,revision,writing,waiting,received;
        Task loading;
        bool disposed;
        D3 planned;
        bool plannedDetail;
        int parentId,childId;

        public PlanetSurface(PlanetArchive archive)
        {
            File=archive;
            directory=new int[Count(Body)];
            touched=new int[directory.Length];
            for(int i=0;i<Slots;i++)Bank[i]=new Page();
            for(int i=0;i<Batch;i++)exchange[i]=new Page();
        }

        public int SlotFor(int id) => directory[id]-1;

        // Test all visible cube faces near seams. The nearest centre wins
        // within each layer; the exact page under the pilot always goes first.
        void CandidateList(D3 p,bool parent,int centre)
        {
            int n=parent ? ParentTiles(Body):Tiles(Body);
            int total=0;
            for(int face=0;face<6;face++){
                if(Dot(p,Normal[face])<.24)continue;
                Project(p,face,out double u,out double v);
                int x0=(int)Math.Floor(u*n),y0=(int)Math.Floor(v*n);
                int x1=Math.Min(n-1,x0+6),y1=Math.Min(n-1,y0+6);
                for(int y=Math.Max(0,y0-6);y<=y1;y++)for(int x=Math.Max(0,x0-6);x<=x1;x++){
                    int id=Id(Body,parent,face,x,y);
                    if(!File.Has(id))continue;
                    var centrePoint=Direction(face,(x+.5)/n,(y+.5)/n);
                    double dist=id==centre?-1:(1-Dot(centrePoint,p))*2*n*n;
                    if(dist>16)continue;
                    int i=total++;
                    while(i>0 && distance[i-1]>dist){
                        distance[i]=distance[i-1];
                        candidate[i]=candidate[i-1];
                        --i;
                    }
                    candidate[i]=id; distance[i]=dist;
                }
            }
            int keep=Math.Min(parent?ParentGoal:ChildGoal,total);
            for(int k=0;k<keep;k++){
                int id=candidate[k];
                touched[id]=tick;
                wanted[goals++]=id;
                int slot=SlotFor(id);
                if(slot>=0)Bank[slot].Tick=tick;
            }
        }

        void Plan(D3 p,bool detail)
        {
            int mid=Address(Body,true,p,out _,out _),fine=Address(Body,false,p,out _,out _);
            double spread=Tiles(Body);
            if(tick>0 && detail==plannedDetail && mid==parentId && fine==childId &&
                (1-Dot(planned,p))*spread*spread<.018)return;
            planned=p; plannedDetail=detail; childId=fine; parentId=mid;
            tick++; goals=0;
            CandidateList(p,true,mid);
            if(detail){
                int baseCount=goals;
                CandidateList(p,false,fine);
                // Load both centre pages before more distant neighbours.
                for(int i=0;i<Math.Min(8,goals-baseCount);i++){
                    int at=baseCount+i, to=Math.Min(1+2*i,at), next=wanted[at];
                    for(int j=at;j>to;j--)wanted[j]=wanted[j-1];
                    wanted[to]=next;
                }
            }
        }

        int Schedule()
        {
            int n=0;
            for(int i=0;i<goals && n<Batch;i++){
                int id=wanted[i];
                if(directory[id]==0)pending[n++]=id;
            }
            writing=n;
            return n;
        }

        void ReadNext()
        {
            for(int i=0;i<writing;i++){
                if(disposed)return;
                int id=pending[i];
                var page=exchange[i];
                if(page.Relief==null)page.Relief=new byte[Stride];
                if(File.ColorPage(id) && page.Color==null)page.Color=new byte[Stride];
                File.Read(id,page.Relief,page.Color);
                page.Id=id;
            }
        }

        void Accept(int i,bool instant)
        {
            Page p=exchange[i];
            int id=p.Id;
            if(touched[id]!=tick || directory[id]!=0)return;
            bool parent=id<Start(Body,false);
            int begin=parent?0:Parents,end=parent?Parents:Slots,slot=-1;
            for(int j=begin;j<end;j++){
                if(Bank[j].Id<0){slot=j;break;}
                if(Bank[j].Tick<tick && (slot<0 || Bank[j].Tick<Bank[slot].Tick))slot=j;
            }
            if(slot<0)throw new InvalidOperationException("No free terrain page in cache");
            var old=Bank[slot];
            if(old.Id>=0)directory[old.Id]=0;
            else Loaded++;
            p.Fade=instant?1:0; p.Tick=tick; p.Generation=++revision;
            directory[id]=slot+1;
            Bank[slot]=p;
            exchange[i]=old;
            Revision++;
        }

        // Initialisation is called on the loader, before publication to the game.
        public void Prime(D3 direction,bool detailed,int minimum=6)
        {
            if(tick!=0)throw new InvalidOperationException("Terrain cache already primed");
            if(File.Compact){tick=1;FullDetail=true;return;}
            Plan(direction,detailed);
            File.Survey.Prime(direction);
            while(Loaded<minimum && Schedule()>0){
                ReadNext();
                for(int i=0;i<writing;i++)Accept(i,true);
            }
            FullDetail=directory[childId]>0;
        }

        // Used only for deterministic multi-site stills. Applying pages is
        // synchronous here and never runs on an interactive flight or a timer.
        public void CaptureAt(D3 direction)
        {
            if(disposed || loading!=null || waiting>0)throw new InvalidOperationException("Terrain stream in progress.");
            if(File.Compact){FullDetail=true;return;}
            Plan(direction,true);
            File.Survey.Prime(direction);
            while(Schedule()>0){
                ReadNext();
                for(int i=0;i<writing;i++)Accept(i,true);
            }
            Revision++;
            FullDetail=directory[childId]>0;
        }

        public void Update(D3 direction,double above,double dt)
        {
            if(disposed)return;
            if(File.Compact)return;
            Plan(direction,above<450000 || plannedDetail && above<700000);
            if(File.Survey.Advance(direction,above,dt))Revision++;
            if(loading!=null && loading.IsCompleted){
                var complete=loading; loading=null;
                complete.GetAwaiter().GetResult();
                waiting=writing;received=0;
            }
            if(waiting>0){
                Accept(received++,above>155000);
                waiting--;
            }
            bool changed=false;
            for(int i=0;i<Slots;i++){
                Page p=Bank[i];
                if(p.Id<0 || p.Fade>=1)continue;
                p.Fade=Math.Min(1,p.Fade+Math.Max(0,Math.Min(.1,dt))/.55);
                changed=true;
            }
            if(changed)Revision++;
            if(waiting==0 && loading==null && Schedule()!=0)loading=Task.Run((Action)ReadNext);
            int slot=SlotFor(childId);
            FullDetail=slot>=0 && Bank[slot].Fade>=1;
        }

        static double ReadHeight(byte[] a,int j)=>((int)a[j]<<8)+a[j+1]-16384;
        static void Bilinear(byte[] a,int i,int j,int stride,double fx,double fy,out double height,out double water)
        {
            int k=i+stride,l=j+stride;
            double ia=(1-fx)*(1-fy),ib=fx*(1-fy),ic=(1-fx)*fy,id=fx*fy;
            height=ReadHeight(a,i)*ia+ReadHeight(a,j)*ib+ReadHeight(a,k)*ic+ReadHeight(a,l)*id;
            water=(a[i+2]*ia+a[j+2]*ib+a[k+2]*ic+a[l+2]*id)/255;
        }

        public void BaseSample(double lat,double lon,out double h,out double water)
        {
            if(!Celestial.Solid(Body)){h=water=0;return;}
            int w=File.Width;
            double x=(lon/360+.5)*w-.5;
            double y=FlightMath.Clamp((.5-lat/180)*File.Height-.5,0,File.Height-1);
            int ix=(int)Math.Floor(x),iy=Math.Min((int)y,File.Height-2);
            int i=(ix%w+w)%w;
            if(File.Compact) {
                int a=2*(iy*w+i),b=2*(iy*w+(i+1)%w);
                double z=Mix(Height16(a),Height16(b),x-ix);
                double next=Mix(Height16(a+2*w),Height16(b+2*w),x-ix);
                h=Mix(z,next,y-iy);water=0;return;
            }
            Bilinear(File.Base,4*(iy*w+i),4*(iy*w+(i+1)%w),4*w,x-ix,y-iy,out h,out water);
        }
        double Height16(int i)=>File.Base[i]+256*File.Base[i+1]-16384;

        static void PageSample(Page page,double x,double y,out double h,out double w)
        {
            int i=(int)x,j=(int)y,k=4*(i+j*Edge);
            Bilinear(page.Relief,k,k+4,4*Edge,x-i,y-j,out h,out w);
        }

        // The render path uses the same cubic interpolation, octave periods,
        // integer hash and material attenuation. This adds limited local
        // relief between surveyed samples. Water gets no micro-displacement.
        static double Hash(int x,int y,int z)
        {
            unchecked{
                uint n=(uint)x*0x9e3779b1u+(uint)y*0x85ebca77u+(uint)z*0x632be59bu;
                n=(n^(n>>16))*0x7feb352du;
                n=(n^(n>>15))*0x846ca68bu;
                return ((n^(n>>16))>>8)*(2.0/16777216)-1;
            }
        }
        static double Mix(double a,double b,double f)=>a+(b-a)*f;
        static double Noise(D3 p)
        {
            int i=(int)Math.Floor(p.X),j=(int)Math.Floor(p.Y),k=(int)Math.Floor(p.Z);
            double x=FlightMath.Ease(p.X-i),y=FlightMath.Ease(p.Y-j),z=FlightMath.Ease(p.Z-k);
            double a=Mix(Mix(Hash(i,j,k),Hash(i+1,j,k),x),Mix(Hash(i,j+1,k),Hash(i+1,j+1,k),x),y);
            double b=Mix(Mix(Hash(i,j,k+1),Hash(i+1,j,k+1),x),Mix(Hash(i,j+1,k+1),Hash(i+1,j+1,k+1),x),y);
            return Mix(a,b,z);
        }
        public static double Detail(int body,D3 direction,double elevation,double water)
        {
            double land=1-FlightMath.Smooth(.01,.76,water);
            if(land<=0)return 0;
            double scale=body==0 ? .16+.84*FlightMath.Smooth(120,2700,elevation) : .65;
            D3 p=(Celestial.Radius(body)/128)*direction;
            return land*scale*(8*Noise(p)+3.1*Noise(3*p)+.94*Noise(9*p)+.28*Noise(27*p));
        }
        // Additional short wavelengths on orbital altimetry. The planetary radius
        // never enters a float until after the high precision reference sample.
        static double Impact(double x,double y,int salt)
        {
            // A crater bowl, a raised lip and a low apron. Each support
            // terminates strictly inside its own cell, including the offset.
            int i=(int)Math.Floor(x),j=(int)Math.Floor(y);
            double a=Hash(i,j,salt),b=Hash(i,j,salt+1),c=Hash(i,j,salt+2);
            double size=.074+.128*c*c;
            double dx=x-i-.5-.199*a,dy=y-j-.5-.199*b;
            double r2=(dx*dx+dy*dy)/(size*size);
            if(r2>=2.16)return 0;
            double r=Math.Sqrt(r2);
            double floor=1-FlightMath.Smooth(.41,1.01,r);
            double rim=1-FlightMath.Smooth(0,.235,Math.Abs(r-1));
            double apron=1-FlightMath.Smooth(1.0,1.46,r);
            return size*(.039*rim+.016*apron-.241*floor)*FlightMath.Smooth(-.91,.32,b);
        }
        static double CraterBand(D3 d,double radius,int salt,double cell)
        {
            D3 p=(radius/cell)*d;
            double x=Math.Pow(d.X,6), y=Math.Pow(d.Y,6), z=Math.Pow(d.Z,6);
            return cell*(x*Impact(p.Z,p.Y,salt)+y*Impact(p.X,p.Z,salt+4)+
                         z*Impact(p.X,p.Y,salt+8))/(x+y+z);
        }
        static double LocalRelief(int body,D3 d,double surveyed)
        {
            double r=Celestial.Radius(body);
            double scale=body==2?.64:body==3?.83:.92;
            double mid=body==2?49:body==3?27:17;
            D3 p=(r/864)*d;
            double ridges=(.48-Math.Abs(Noise(p+new D3(117,42,196))))*1.38;
            double var=Noise(2.36*p+new D3(27,18,8));
            double additional=body==2?0:CraterBand(d,r,421,1672)+
                CraterBand(d,r,113,306)+CraterBand(d,r,863,47);
            return scale*(mid*(ridges+.42*var)+Detail(body,d,surveyed,0)+additional);
        }
        // This query only visits resident data. A missing neighbourhood
        // may reduce reflection strength, but never starts I/O from a draw.
        bool WaterAt(D3 p,out double h)
        {
            h=0;
            int slot=SlotFor(Address(Body,false,p,out double x,out double y));
            if(slot<0 || Bank[slot].Fade<.93)return false;
            PageSample(Bank[slot],x,y,out h,out double w);
            h=File.Survey.Refine(p,h,ref w);
            return w>.78;
        }
        // A plane on top of the open ocean should only reflect the sky.
        // The DEM can contain a decimetre of quantisation around sea level.
        // Reflecting it as a mountain range leaves a dark stripe near the
        // horizon. Cull the whole extra draw when loaded neighbours are wet.
        // Unknown pages never stand in for a bank. The runtime eases new
        // reflections in as actual elevation pages arrive.
        static readonly double[] CoastDistance={219,760,1910,3810};
        static D3 ProbeShore(int sector,double distance,D3 up,D3 east,D3 north)
        {
            var axis=sector<4?((sector&1)==0?east:north):
                .7071067811865476*(east+((sector&1)==0?1:-1)*north);
            if((sector&2)!=0)axis=-1*axis;
            return Unit(up+(distance/Celestial.Radius(0))*axis);
        }
        double CoastWeight(PlanetPilot eye,D3 up)
        {
            var east=eye.East;
            var north=eye.North;
            for(int j=0;j<CoastDistance.Length;j++){
                for(int k=0;k<8;k++){
                    double range=CoastDistance[j];
                    D3 p=ProbeShore(k,range,up,east,north);
                    int slot=SlotFor(Address(0,false,p,out double x,out double y));
                    if(slot<0 || Bank[slot].Fade<.6)continue;
                    PageSample(Bank[slot],x,y,out double height,out double mask);
                    height=File.Survey.Refine(p,height,ref mask);
                    if(height>.61 && mask<.68)
                        return 1-FlightMath.Smooth(1610,5120,range);
                }
            }
            return 0;
        }
        static readonly double[] ShoreDistance={45,119,253,477,821,1240,1720,2240};
        public bool WaterLevel(PlanetPilot eye,out double level,out double weight)
        {
            level=weight=0;
            if(Body!=0 || disposed || eye.Clearance>2410)return false;
            var up=eye.Radial;
            double distance=0;
            if(!WaterAt(up,out level)){
                bool found=false;
                var east=eye.East;
                var north=eye.North;
                for(int j=0;!found && j<ShoreDistance.Length;j++){
                    distance=ShoreDistance[j];
                    for(int k=0;k<8;k++){
                        D3 p=ProbeShore(k,distance,up,east,north);
                        if(WaterAt(p,out level) && level+.34<eye.Altitude){found=true;break;}
                    }
                }
                if(!found)return false;
            }
            double height=eye.Altitude-level;
            weight=FlightMath.Smooth(.15,1.4,height)*(1-FlightMath.Smooth(1490,2310,height))*
                (1-FlightMath.Smooth(850,2300,distance))*(1-FlightMath.Smooth(2100,2410,eye.Clearance));
            if(weight>0 && distance==0 && Math.Abs(level)<.85)
                weight*=CoastWeight(eye,up);
            return weight>0;
        }
        // Evaluate the resident page and survey overlay only. No disk reads,
        // allocation, new textures or GPU readbacks on the flight thread.
        double TreesAt(D3 p)
        {
            int slot=SlotFor(Address(0,false,p,out double x,out double y));
            if(slot<0)return 0;
            var page=Bank[slot];
            if(page.Relief==null || page.Fade<=0)return 0;
            int i=(int)x,j=(int)y,k=4*(i+j*Edge)+3,l=k+4*Edge;
            byte[] data=page.Relief;
            double cover=1-Mix(Mix(data[k],data[k+4],x-i),Mix(data[l],data[l+4],x-i),y-j)/128;
            double local=File.Survey.Habitat(p,cover);
            return FlightMath.Smooth(.05,.31,local)*FlightMath.Ease(page.Fade);
        }
        public double Woodland(PlanetPilot pilot)
        {
            if(disposed || Body!=0 || pilot.Body!=0 || File.Compact)return 0;
            var up=pilot.Radial;
            double snow=5530-4330*Math.Pow(Math.Abs(up.Y),2.82);
            double climate=1-FlightMath.Smooth(snow-1290,snow-280,pilot.Ground);
            if(climate<=0)return 0;
            double near=TreesAt(up);
            // A small neighbourhood avoids diving through a crown at a forest
            // edge. The average keeps a single outlying tree from moving the
            // camera by the full clearance allowance.
            if(near<.999){
                double sum=0;
                for(int k=0;k<8;k++)sum+=TreesAt(ProbeShore(k,22,up,pilot.East,pilot.North));
                near=Math.Max(near,FlightMath.Smooth(.04,.43,sum/8));
            }
            return climate*near;
        }

        public double Elevation(int body,double latitude,double longitude)
        {
            if(disposed || body!=Body)return 0;
            if(!Celestial.Solid(body))return 0;
            var p=PlanetPilot.Direction(latitude,longitude);
            if(File.Compact){
                BaseSample(latitude,longitude,out double surveyed,out _);
                return surveyed+LocalRelief(body,p,surveyed);
            }
            int key=Address(body,false,p,out double x,out double y);
            int slot=SlotFor(key);
            double fine=0,alpha=0;
            if(slot>=0){
                PageSample(Bank[slot],x,y,out double h,out double w);
                h=File.Survey.Refine(p,h,ref w);
                fine=h+Detail(body,p,h,w);
                alpha=FlightMath.Ease(Bank[slot].Fade);
                if(alpha==1)return fine;
            }
            int parent=Address(body,true,p,out double u,out double v);
            int ms=SlotFor(parent);
            BaseSample(latitude,longitude,out double basis,out _);
            if(ms>=0){
                PageSample(Bank[ms],u,v,out double mid,out _);
                basis=Mix(basis,mid,FlightMath.Ease(Bank[ms].Fade));
            }
            return Mix(basis,fine,alpha);
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            var task=loading;
            if(task==null)File.Dispose();
            else task.ContinueWith(t=>{if(t.IsFaulted){var ignored=t.Exception;}File.Dispose();},TaskScheduler.Default);
        }
    }
}
