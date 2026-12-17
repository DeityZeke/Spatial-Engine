using System.Diagnostics;
using SpatialLab;
using SpatialLab.Smoke;
using VentLaw=SpatialLab.Smoke.Discharge;

internal static partial class Program
{
    static Aperture Roof(int size=4,int x=0,int z=0,int id=0)=>new(id,Surface.Ceiling,x-size/2,z-size/2,size);
    static Aperture Wall(bool high,int id=0)=>new(id,Surface.East,high?27:2,-2,4);
    static Aperture[] Fixture(string name)=>name switch
    {
        "quarter"=>[Roof(1)],"half"=>[Roof(2)],"meter"=>[Roof()],"deep"=>[Roof(8)],
        "offset"=>[Roof(4,10)],"mirror"=>[Roof(4,-10)],
        "pair"=>[Roof(4,-8),Roof(4,8,id:1)],"unequal"=>[Roof(2,-8),Roof(4,8,id:1)],
        "high"=>[Wall(true)],"low"=>[Wall(false)],"both"=>[Wall(true),Wall(false,1)],
        "closed"=>[],_=>throw new ArgumentException(name)
    };
    static double BalanceCheck(SmokeView v)
    {
        var l=v.Ledger;
        double room=0,upper=0;
        foreach(var c in v.Cells){if(!(c.Mass>=0))throw new ArithmeticException();room+=c.Concentration*c.Volume;}
        if(v.Ventilation is {} a)
        {
            foreach(double m in a.ExteriorMass){if(!(m>=0))throw new ArithmeticException();upper+=m;}
            if(l.Dissipated+l.Retired==0)Check(Math.Abs(upper+a.OuterExit-a.RoofNet)<1e-9*Math.Max(1,l.Emitted+l.Initial),"internal crossing");
            Check(Math.Abs(l.Escaped-a.OuterExit-a.WallExit)<1e-9*Math.Max(1,l.Emitted+l.Initial),"outer");
        }
        double supply=l.Initial+l.Emitted+l.Imported;
        double error=Math.Abs(room+upper-(supply-l.Escaped-l.Dissipated-l.Displaced-l.Retired));
        Check(Math.Max(error,Math.Abs(room+upper-l.Current))<=1e-9*Math.Max(1,supply),"independent balance");
        return error;
    }
    sealed record Measures(double[] Room,double[] Sky,double Top,double Depth,double X,double Z,double Center,
        double Height,double Width,double Above,double Near,double Outlet,double Rate,double Net,double Outside);
    static Measures Observe(SmokeView v,Aperture[] ports,out int[] sizes)
    {
        var a=Expand(v,out sizes);
        var sky=v.Ventilation?.ExteriorMass.ToArray()??new double[16384];
        double x=0,z=0,sum=0,h=0,m=0,sx=0,sz=0,r=0,above=0,near=0,mean=0,rate=0;
        int top=ports.Where(p=>p.Face==Surface.East).Select(p=>p.U+p.Size).DefaultIfEmpty(32).Max();
        for(int i=0;i<a.Length;i++)
        {
            double c=a[i];sum+=c;x+=c*(i%32-15.5)/4;z+=c*(i/1024-15.5)/4;
            if(i/32%32>=top)above+=c/64;
        }
        for(int i=0;i<sky.Length;i++)
        {
            double c=sky[i]*=64,px=(i%32-15.5)/4,pz=(i/32%32-15.5)/4;
            m+=c;h+=c*(i/1024+.5)/4;sx+=px*c;sz+=pz*c;r+=c*(px*px+pz*pz);
        }
        if(v.Ventilation is {} data)
        foreach(var o in data.Outlets)
        {
            var p=o.Opening;mean+=o.Mean*p.Area;rate+=o.Rate;
            for(int j=0;j<p.Size;j++)for(int k=0;k<p.Size;k++)
                near=Math.Max(near,Value(v,p.Tile(j,k)));
        }
        var cover=CoverageOf(a);
        return new(a,sky,cover[31],Layer(cover),sum==0?0:x/sum,sum==0?0:z/sum,Center(Profile(a)),
            m==0?0:h/m,m==0?0:Math.Sqrt(Math.Max(0,r/m-(sx*sx+sz*sz)/(m*m))),above,near,
            mean/Math.Max(.0001,ports.Sum(p=>p.Area)),rate,v.Ventilation==null?0:v.Ventilation.RoofNet+v.Ventilation.WallExit,m/64);
    }
    static object VentErrors(Measures a,Measures b,int[] sizes,Aperture[] openings)
    {
        double ex=0,near=0,peak=0;
        for(int i=0;i<a.Sky.Length;i++)ex=Math.Max(ex,Math.Abs(a.Sky[i]-b.Sky[i]));
        foreach(var port in openings)
        for(int u=0;u<port.Size;u++)for(int w=0;w<port.Size;w++)for(int n=0;n<4;n++)
        {
            var p=port.Tile(u,w).Shift(port.Face==Surface.Ceiling?1:0,-n);
            int i=p.X+16+p.Y*32+(p.Z+16)*1024;
            near=Math.Max(near,Math.Abs(a.Room[i]-b.Room[i]));peak=Math.Max(peak,b.Room[i]);
        }
        double horizontal=Math.Sqrt(Math.Pow(a.X-b.X,2)+Math.Pow(a.Z-b.Z,2)),outlet=Math.Abs(a.Outlet-b.Outlet),
            net=Math.Abs(a.Net-b.Net),rate=Math.Abs(a.Rate-b.Rate),height=Math.Abs(a.Height-b.Height),
            width=Math.Abs(a.Width-b.Width),above=Math.Abs(a.Above-b.Above);
        return new{horizontal,outlet,net,rate,height,width,above,ex,near,
            room=Difference(a.Room,sizes,b.Room),fail=new{horizontal=horizontal>.5,outlet=outlet>.2+.25*b.Near,
            net=net>.05+.15*Math.Abs(b.Net),rate=rate>.05+.15*Math.Abs(b.Rate),height=b.Outside>=.01&&height>.5,
            width=b.Outside>=.01&&width>.5,above=above>.05+.15*b.Above,ex=ex>.2+.25*b.Sky.Max(),near=near>.2+.25*peak}};
    }
    static void VentReplays(bool full)
    {
        List<object> rows=[],events=[],phases=[];
        void Run(string name,VentLaw law,int duration,double input=2,int seed=1024)
        {
            var fixtures=Fixture(name);
            var lanes=full?Models:new[]{0,3};
            var fields=lanes.Select(i=>seed==0?Lane(i,true):Load(i,seed,true)).ToArray();
            var held=fields.Select(f=>f.Publish()).ToArray();
            var timings=new long[fields.Length];
            var max=new long[fields.Length];
            var first=new double[fields.Length];
            var last=new double[fields.Length];
            foreach(var f in fields){f.AuditEnabled=true;Source(f,rate:input);}
            var ports=fixtures;
            for(int k=0;k<=duration*40;k++)
            {
                bool close=full&&k==64*40;
                bool toggle=k==0||close||full&&k==80*40||name is "pair" or "unequal"&&k==6*40;
                if(toggle)ports=close?[]:k==6*40?[fixtures[0]]:fixtures;
                Measures? dense=null;
                for(int j=0;j<fields.Length;j++)
                {
                    var f=fields[j];int lane=lanes[j];
                    if(full&&k==16*40)Off(f);
                    if(toggle)
                    {
                        long rebuilt=f.Rebuilt;int previous=f.Records,split=f.Splits;
                        long t=Stamp();f.Bind(law,ports);long ticks=Stamp()-t;
                        events.Add(new{name,law,lane,input,k,ticks,previous,f.Records,f.RequestedTiles,
                            splits=f.Splits-split,rebuilt=f.Rebuilt-rebuilt});
                    }
                    if(k<duration*40)
                    {
                        long t=Stamp();f.Advance(.025);long span=Stamp()-t;
                        timings[j]+=span;max[j]=Math.Max(max[j],span);
                        if(ports.Length==0)Check(f.CurrentRate==0&&f.RoofNet+f.WallExit==last[j],"closed");
                        last[j]=f.RoofNet+f.WallExit;
                        if(first[j]==0&&f.WallExit+f.OuterExit>=.001)first[j]=(k+1)*.025;
                    }
                    if(k>=duration*40 || !toggle && (k+1)%40!=0)continue;
                    var v=f.Publish();double error=BalanceCheck(v);
                    Check(Math.Abs(v.Ledger.Emitted-(2*seed+input*Math.Min(full?16:duration,(k+1)*.025)))<1e-6,"emission");
                    var a=Observe(v,ports,out var sizes);
                    Check(!sizes.Contains(0),"missing support");
                    dense??=a;
                    var outlets=v.Ventilation?.Outlets.ToArray()??[];
                    rows.Add(new{name,law,lane,input,seed,t=(k+1)*.025,v.Ledger,room=v.RoomQuantity,error,
                        a.Outside,a.Net,a.Rate,a.Outlet,a.Near,a.X,a.Z,a.Center,a.Depth,a.Top,a.Above,a.Height,a.Width,
                        first=first[j],outlets,f.RoofNet,f.OuterExit,f.WallExit,f.Records,f.Links,
                        f.Splits,f.Merges,f.Reopened,f.EdgeCapacityBytes,advance=timings[j],worst=max[j],
                        errors=j==0?null:VentErrors(a,dense,sizes,ports)});
                    timings[j]=max[j]=0;
                }
                if(k%400==0)Budget();
            }
            for(int i=0;i<fields.Length;i++)
            {
                var f=fields[i];
                Check(held[i].Ventilation==null&&Math.Abs(held[i].Ledger.Current-2*seed)<1e-6,"held");
                phases.Add(new{name,law,lane=lanes[i],input,f.Ticks,f.ExteriorTicks,f.ExteriorContacts,
                    f.Rebuilt,f.PeakEdges,f.PeakRecords,f.Steps,f.Evaluations});
            }
            Console.WriteLine($"{name} {law} {input:g5}");
        }
        foreach(var law in new[]{VentLaw.Passive,VentLaw.Local})
        {
            if(full){Run("deep",law,160);continue;}
            foreach(var name in new[]{"quarter","half","meter","offset","mirror","high","low","both","pair","unequal","closed"})
                Run(name,law,12);
            var calibration=Load(0);Off(calibration);calibration.Bind(law,Fixture("meter"));
            for(int i=0;i<480;i++)calibration.Advance(.025);
            double rate=calibration.RoofNet/12;
            foreach(double factor in new[]{.25,1,2})Run("meter",law,12,rate*factor);
            Run("meter",law,24,.5,0);
        }
        Archive(new{rows,events,phases});
    }
}
