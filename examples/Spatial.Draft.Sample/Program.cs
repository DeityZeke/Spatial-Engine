using SpatialLab.Smoke;
using SpatialLab.Draft;
using static SpatialLab.Draft.Atmosphere;
using System.Diagnostics;
using System.Text.Json;
using Cache=SpatialLab.Scaling.DirectionCache;

internal static partial class Program
{
    static readonly Process host=Process.GetCurrentProcess();
    static readonly Stopwatch run=Stopwatch.StartNew();
    static long Stamp()=>Stopwatch.GetTimestamp();
    static double Ms(long t)=>Stopwatch.GetElapsedTime(t).TotalMilliseconds;
    static int checks;
    static string task="";
    static void Expect(bool ok,string reason){if(!ok)throw new InvalidOperationException(reason);checks++;}
    static void Guard()
    {
        host.Refresh();
        Expect(host.PeakWorkingSet64<(3900L<<20)&&GC.GetTotalAllocatedBytes()<(250L<<30)&&run.Elapsed.TotalMinutes<29,"budget");
    }
    static SmokeField Start(int lane,bool trace=false)=>
        SmokeField.LoadStart(File.OpenRead($"docs/evidence/sandbox.6b/C{lane}-1024.br"),trace);
    static SmokeField Empty(int lane,bool outdoor=false)=>new(lane==0?SmokeMode.Fine:SmokeMode.Adaptive,outdoor,
        policy:lane==3?Condensation.Profile:Condensation.Cubic);
    static void Off(SmokeField f){for(int i=0;i<4;i++)f.Remove(i);}
    static void Emit(SmokeField f,int x=0)
    {
        for(int i=0;i<4;i++)f.Set(i,new(x-1+i%2,1,-1+i/2),.5);
    }
    static void Advance(SmokeField f,int ticks,double dt=.025)
    {
        for(int i=0;i<ticks;i++)f.Advance(dt);
    }
    static void Main(string[] args)
    {
        System.Globalization.CultureInfo.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
        task=args[1];
        if(task=="fireReport"){FireReport(args[0]);return;}
        if(task=="report"){Report(args[0]);return;}
        string path=Path.Combine(Directory.CreateDirectory(args[0]).FullName,task+".json");
        if(File.Exists(path))throw new IOException("Use a fresh output directory");
        object data=task switch{
            "controls"=>Controls(),"room"=>Room(),"outdoor"=>Outdoor(),

            "sensitivity"=>Sensitivity(),"capture"=>Capture(),
            "temperatures"=>Temperatures(),"fireplace" or "fireplace2"=>Fireplace(),"shear"=>Shear(),
            "price1" or "price2" or "price3"=>FireCosts(),"room1" or "room2" or "room3"=>FireHost(),
            "memory1" or "memory2"=>FireMemory(),
            "riseProbe"=>RiseProbe(),
            "roles"=>Roles(),"meter"=>Meter(),"cost1" or "cost2" or "cost3"=>Costs(),
            "host1" or "host2" or "host3"=>Integrated(),"live1" or "live2"=>Live(),
            _=>throw new ArgumentException(task)};
        Guard();
        File.WriteAllText(path,JsonSerializer.Serialize(new{task,checks,host.PeakWorkingSet64,
            allocated=GC.GetTotalAllocatedBytes(),elapsed=run.Elapsed.TotalSeconds,Stopwatch.Frequency,
            runtime=Environment.Version.ToString(),System.Runtime.GCSettings.IsServerGC,data},new JsonSerializerOptions{IncludeFields=true}));
        Console.WriteLine($"PASS {task} {checks} {run.Elapsed.TotalSeconds:F2}s");
    }

    static double[] Expand(SmokeView v)
    {
        double total=0;
        var cells=new double[32768];
        var set=new bool[32768];
        foreach(var c in v.Cells)
        {
            if(!(c.Mass>=0))throw new ArithmeticException("negative");
            for(int z=c.P.Z;z<c.P.Z+c.H;z++)for(int y=c.P.Y;y<c.P.Y+c.Height;y++)
            for(int x=c.P.X;x<c.P.X+c.H;x++)
            {
                int i=x+16+y*32+(z+16)*1024;
                if(set[i])throw new InvalidOperationException("double coverage");
                set[i]=true;cells[i]=c.Concentration;total+=cells[i]/64;
            }
        }
        if(v.Ventilation is {} air)
        {
            foreach(double m in air.ExteriorMass){if(!(m>=0))throw new ArithmeticException("outside");total+=m;}
            Expect(Math.Abs(air.Inventory+air.OuterExit-air.RoofNet)<1e-6,"exterior ledger");
        }
        var l=v.Ledger;
        double limit=1e-9*Math.Max(1,l.Initial+l.Emitted+l.Imported);
        Expect(Math.Abs(l.Residual)<=limit&&Math.Abs(total-l.Current)<=limit,"quantity");
        return cells;
    }
    record Result(double room,double outside,double x,double y,double z,double width,double top,double depth,
        double upper,double stream,double nearWindow,double lowX,double highX,double peak,double exteriorX,double exteriorWidth);
    static Result Read(SmokeView v,double[] cells,int ceiling)
    {
        double x=0,y=0,z=0,r=0,total=0,upper=0,stream=0,near=0,lowX=0,highX=0,low=0,high=0;
        int[] cover=new int[32];
        for(int i=0;i<cells.Length;i++)
        {
            double c=cells[i];if(c==0)continue;
            int j=i/32%32;
            double a=(i%32-15.5)/4,b=(i/1024-15.5)/4;
            x+=a*c;y+=(j+.5)*.25*c;z+=b*c;total+=c;r+=(a*a+b*b)*c;
            if(j>=22)upper+=c;
            if(c>=.1)cover[j]++;
            if(j>=ceiling-4&&j<ceiling&&Math.Abs(b)<1)stream+=c;
            if(j>=ceiling-4&&j<ceiling&&Math.Abs(b)<1&&a>=3)near+=c;
            if(j<8){lowX+=a*c;low+=c;}
            if(j>=16){highX+=a*c;high+=c;}
        }
        total=Math.Max(1e-25,total);x/=total;z/=total;
        double outX=0,outR=0,sky=v.Ventilation?.Inventory??0;
        if(v.Ventilation is {} air&&sky>0)
        {
            int i=0;
            foreach(double m in air.ExteriorMass){double a=(i++%32-15.5)/4;outX+=m*a;outR+=m*a*a;}
            outX/=sky;
        }
        return new(v.RoomQuantity,sky,x,y/total,z,Math.Sqrt(Math.Max(0,r/total-x*x-z*z)),cover[31]/1024d,
            .25*cover.Reverse().TakeWhile(t=>t>=512).Count(),upper/64,stream/64,near/128,
            lowX/Math.Max(low,1e-25),highX/Math.Max(high,1e-25),cells.Max(),outX,Math.Sqrt(Math.Max(0,outR/Math.Max(sky,1e-25)-outX*outX)));
    }
    static object Error(Result r,double[] grid,Result reference,double[] dense,double crossing,double expected)
    {
        double local=grid.Zip(dense,(x,y)=>Math.Abs(x-y)).Max();
        double center=Math.Sqrt(Math.Pow(r.x-reference.x,2)+Math.Pow(r.y-reference.y,2)+Math.Pow(r.z-reference.z,2));
        double depth=Math.Abs(r.depth-reference.depth),net=Math.Abs(crossing-expected);
        return new{local,center,depth,net,fail=new{peak=local>.2+.25*reference.peak,center=center>.5,depth=depth>.5,net=net>.05+.15*Math.Abs(expected)}};
    }
    static object Carrier(SmokeDrift d,Aperture[] ports)
    {
        double max=0,west=0,east=0,mid=0,min=double.MaxValue,peak=double.MinValue;
        double[] cuts=new double[33];
        double U(Site p,int axis)
        {
            if(axis==0&&(p.X==-16||p.X==16))
            {
                foreach(var a in ports)
                    if((p.X==-16)==(a.Face==Surface.West)&&p.Y>=a.U&&p.Y<a.U+a.Size&&p.Z>=a.V&&p.Z<a.V+a.Size)
                        return d.Normal(p,axis,1,1);
                return 0;
            }
            if(axis==1&&p.Y is 0 or 32||axis==2&&p.Z is -16 or 16)return 0;
            return d.Normal(p,axis,1,1);
        }
        for(int z=-16;z<16;z++)for(int y=0;y<32;y++)for(int x=-16;x<16;x++)
        {
            Site p=new(x,y,z);double div=0;
            for(int k=0;k<3;k++)div+=4*(U(p.Shift(k,1),k)-U(p,k));
            max=Math.Max(max,Math.Abs(div));min=Math.Min(min,div);peak=Math.Max(peak,div);
            cuts[x+16]+=U(p,0)/16;
            if(x==15)cuts[32]+=U(p.Shift(0,1),0)/16;
        }
        west=cuts[0];east=cuts[32];mid=cuts[16];
        return new{west,mid,east,min,peak,max,cuts};
    }
    static object Controls()
    {
        List<object> rows=[];
        var ports=Ports("low");
        var balanced=new Grid(ports,true);
        foreach(string name in new[]{"uniform","balanced","converge","diverge","A1","D2","D4"})
        {
            var support=name=="uniform"?Ports("high"):ports;
            var f=Empty(0);f.Seed(_=>1);f.Rise=f.Spread=0;
            f.Bind(Discharge.Passive,support);
            bool raw=name is "A1" or "D2" or "D4";
            var grid=raw?new Grid(ports,false,new Cache().Bind(Shell(ports),16,name=="D4"?4:2,name=="A1"?0:30,1,false)):balanced;
            SmokeDrift d=name=="uniform"?new Local(f.Support,"high",1,inlet:1):
                name=="balanced"||raw?new Lift(f.Support,grid,1,1):new Local(f.Support,name,1,inlet:1);
            f.Acquire(d);var flux=Carrier(d,support);
            Advance(f,40);var v=f.Publish();var cells=Expand(v);
            double max=cells.Max(x=>Math.Abs(1-x));
            if(name is "uniform" or "balanced")Expect(max<1e-7,"uniform "+max);
            rows.Add(new{name,flux,max,min=cells.Min(),peak=cells.Max(),v.Ledger,f.Steps,grid.Solve});
        }
        foreach(int lane in new[]{0,3})
        {
            var a=Start(lane);var b=Start(lane);
            Aperture[] hatch=[new(0,Surface.Ceiling,-4,-4,8)];
            a.Bind(Discharge.Passive,hatch);b.Bind(Discharge.Passive,hatch);
            var zero=new Local(a.Support,"constant",0);
            a.Acquire(zero);Advance(a,40);Advance(b,40);
            Expect(a.Publish().Cells.SequenceEqual(b.Publish().Cells)&&a.RoofNet==b.RoofNet&&a.Samples==0,"W0");
            var held=a.Publish();var sky=held.Ventilation!.ExteriorMass.ToArray();
            a.Bind(Discharge.Passive,ports);
            var d=new Local(a.Support,"low",2);a.Acquire(d);
            Advance(a,4);Off(a);a.Bind(Discharge.Sealed,[]);
            Expect(a.AwaitingDrift&&!a.Acquire(d)&&!a.Acquire(null)&&a.Drift==null,"invalid");
            double before=a.WallExit;Advance(a,10);
            Expect(a.WallExit==before&&held.Ventilation.ExteriorMass.SequenceEqual(sky),"stale");
            a.Acquire(null,false);Expect(!a.AwaitingDrift,"disabled");
            var q=Empty(lane,true);q.Seed(p=>p.X is -1 or 0&&p.Y==12&&p.Z==0?1:0);
            q.Spread=q.Rise=0;q.Acquire(new Local(q.Support,"constant",1));Advance(q,20);
            var v=q.Publish();var r=Read(v,Expand(v),8);
            Expect(Math.Abs(r.x-.5)<.02,"translation");
            rows.Add(new{lane,r});
        }
        foreach(int hz in new[]{1,5,10})
        {
            var f=Empty(3,true);int wind=0,reads=0;
            var initial=new Local(f.Support,"constant",1);f.Acquire(initial);
            Advance(f,8);Expect(f.Publish().Ledger.Current==0,"idle");
            int splits=f.Splits;
            for(int k=0;k<240;k++)
            {
                if(k%(120/hz)==0){wind++;f.Acquire(k<120?initial:new Local(f.Support,"constant",-1));}
                if(k%60==0)Emit(f);
                if(k%60==30)Off(f);
                if(k%3==0)f.Advance(.025);
                if(k%2==0){f.Publish();reads++;}
            }
            var v=f.Publish();Expand(v);
            Expect(Math.Abs(v.Ledger.Emitted-2)<1e-8&&f.Splits>splits,"cadence");
            rows.Add(new{hz,wind,reads,v.Ledger,f.Splits,f.Samples});
        }
        return rows;
    }
    static object Room()
    {
        List<object> rows=[],branches=[],carriers=[];
        var ports=Ports("low");var balanced=new Grid(ports,true);
        foreach(string name in new[]{"closed","passive","windClosed","door","window","low","reverse","emitting",
            "passiveHigh","high","passiveNear","near","passiveGap","gap","arch","balanced","sequence","partition"})
        {
            string kind=name.StartsWith("passive")?name[7..].ToLowerInvariant():name;
            string shape=kind is "high" or "near" or "gap" or "arch"?kind:"low";
            int top=shape switch{"high"=>32,"near"=>22,"gap"=>21,_=>8};
            int mask=name switch{"closed" or "windClosed"=>0,"door"=>1,"window"=>2,_=>3};
            bool passive=name=="closed"||name.StartsWith("passive");
            int seconds=name=="sequence"?28:12;
            List<(Result r,double[] cells,double net)> reference=[];
            foreach(int lane in new[]{0,3})
            foreach(int hz in name is "high" or "balanced"?new[]{40,80}:new[]{40})
            {
                var f=Start(lane,true);f.AuditEnabled=true;
                if(name!="emitting")Off(f);
                if(name=="partition")f.Replace(Obstacle("barrier"));
                f.ProbeY=top;
                int current=-1;double prev=0;
                long begin=Stamp();
                for(int i=0;i<seconds;i++)
                {
                    int state=name=="sequence"?i switch{<4 or >=26=>0,<6=>1,<8=>2,<24=>3,_=>1}:mask;
                    double speed=passive||name=="sequence"&&i<2?0:name=="reverse"||name=="sequence"&&i>=20?-2:2;
                    var active=Ports(shape,state);
                    bool edit=state!=current;
                    if(edit){f.Bind(Discharge.Passive,active);current=state;}
                    if(edit||prev!=speed)
                    {
                        SmokeDrift d=name=="balanced"?new Lift(f.Support,balanced,speed):new Local(f.Support,shape,speed,mask:state);
                        f.Acquire(d);prev=speed;
                        if(lane==0&&hz==40)carriers.Add(new{name,i,state,speed,flux=Carrier(d,active)});
                    }
                    Advance(f,hz,1d/hz);
                    var v=f.Publish();var c=Expand(v);var r=Read(v,c,top);
                    double net=f.WallExit;
                    if(state==0)Expect(f.CurrentRate==0,"seal");
                    if(name!="emitting")Expect(Math.Abs(v.Ledger.Emitted-2048)<1e-6,"emission");
                    if(reference.Count==i)reference.Add((r,c,net));
                    var baseline=reference[i];
                    rows.Add(new{name,lane,hz,t=i+1,state,speed,r,v.Ledger,net,f.CurrentRate,
                        f.UpAtLayer,f.UpAtStream,f.Across,ports=v.Ventilation?.Outlets.ToArray(),f.Records,f.Links,
                        error=Error(r,c,baseline.r,baseline.cells,net,baseline.net)});
                }
                branches.Add(new{name,lane,hz,ms=Ms(begin),steps=f.Steps-40960,f.Samples,f.Driven,
                    f.Splits,f.Merges,f.Rebuilt,f.Ticks,f.ExteriorTicks});
                Guard();
            }
            Console.WriteLine(name);
        }
        return new{rows,branches,carriers,balanced.Solve};
    }
    static object Outdoor()
    {
        List<object> rows=[],ends=[];
        foreach(string name in new[]{"still","slow","constant","brisk","fast","strong","bands","smooth","shear",
            "reverse","pulses","shaftStill","shaft","shaftBands","shelter","exposed","upstream","hatchStill","hatch"})
        {
            Console.WriteLine(name);
            bool shaft=name.StartsWith("shaft"),hatch=name.StartsWith("hatch");
            double strength=name switch{"still" or "shaftStill" or "hatchStill"=>0,"slow"=>.25,"brisk" or "hatch"=>2,"fast"=>4,"strong"=>8,_=>1};
            string kind=name switch{"bands" or "shaftBands"=>"bands","smooth" or "shear"=>name,"shelter"=>"lee","hatch"=>"roof",_=>"constant"};
            int duration=shaft?16:hatch?8:6;
            List<(Result r,double[] cells,double net)> reference=[];
            foreach(int lane in new[]{0,3})
            {
                var f=hatch?Start(lane):Empty(lane,true);
                if(shaft)f.Replace(Obstacle("shaft"));
                if(name is "shelter" or "upstream")f.Replace(Obstacle("wall"));
                if(hatch){f.ObserveHatch=0;f.Bind(Discharge.Passive,[new(0,Surface.Ceiling,-4,-4,8)]);}
                else Emit(f,name=="upstream"?-11:0);
                f.ProbeY=20;
                f.Acquire(new Local(f.Support,kind,strength,shelter:shaft?20:0));
                double first=-1,last=-1,peak=0,lag=-1,lastX=0,before=0;
                for(int k=0;k<duration*40;k++)
                {
                    if(shaft&&k==80||name=="pulses"&&k%80==40)Off(f);
                    if(name=="pulses"&&k>0&&k%80==0)Emit(f);
                    if(name=="reverse"&&k==120)
                    {
                        var held=f.Publish();f.Acquire(new Local(f.Support,"constant",-strength));
                        Expect(held.Cells.SequenceEqual(f.Publish().Cells),"reversal");
                    }
                    f.Advance(.025);
                    double q=(f.UpAtStream-before)*40;before=f.UpAtStream;
                    if(q>.001){if(first<0)first=(k+1)*.025;last=(k+1)*.025;}
                    peak=Math.Max(q,peak);
                    if((k+1)%10!=0)continue;
                    var v=f.Publish();var c=Expand(v);var r=Read(v,c,20);
                    if(name=="reverse"&&k>=120&&lag<0&&r.x<lastX)lag=(k+1)*.025-3;
                    lastX=r.x;
                    int i=k/10;
                    if(lane==0)reference.Add((r,c,v.Ledger.Escaped));
                    var b=reference[i];
                    rows.Add(new{name,lane,t=(k+1)*.025,r,v.Ledger,f.Records,f.Steps,f.CurrentRate,f.RoofNet,
                        f.Supply,q,error=Error(r,c,b.r,b.cells,v.Ledger.Escaped,b.net)});
                }
                ends.Add(new{name,lane,first,last,peak,lag,f.Samples,f.Steps,f.Splits,f.Merges});
                Guard();
            }
        }
        return new{rows,ends};
    }
}
