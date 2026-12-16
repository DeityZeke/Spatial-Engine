using System.Diagnostics;
using SpatialLab.Scaling;
internal static partial class Program
{
    static double Median(IEnumerable<double> a)
    {
        var v=a.Order().ToArray();
        return (v[(v.Length-1)/2]+v[v.Length/2])/2;
    }
    record Window(double Seconds,int N,double Full,double Prepare,double Publish,double Sample,double Cpu,
        double Bytes,long Live,long Loh,int G0,int G1,int G2,double Pause,double Value);
    static void Timing(int round,long available,bool scalar=false,bool f2=false)
    {
        List<object> rows=[];
        var variants=f2?WindowVariants():scalar?Variants(ShortDistance):new[]{"A","U1","U2","duplicate"}.Select(l=>
            new Variant(l,l=="duplicate"?"A":l,16,SpatialLab.Flow.ScalarFilter.F0)).ToArray();
        double Period()=>f2?.2:.25;
        var order=(from c in scalar?PrincipalF:Case.Principal from v in variants select (c,v)).ToArray();
        for(int i=0;i<order.Length;i++)
        {
            var (c,v)=order[scalar?(7*i+round*11)%order.Length:(5*i+round*7)%order.Length];
            string layout=v.Label;
            var s=new World(c);
            List<double> latency=[];
            bool recording=false;
            int batch=1;
            Window Run(double target)
            {
                var cpu=Host.TotalProcessorTime;
                var paused=GC.GetTotalPauseDuration();
                int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
                double sum=0,prep=0,pub=0,sample=0,dt;
                int n=0;
                long alloc=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
                do
                {
                    for(int j=0;j<batch;j++)
                    {
                        var x=new Solve(s,"E",v.Layout,capture:false,spread:scalar?v.Distance:null,filter:v.Filter,windows:v.Mode);
                        if(recording) latency.Add(x.Ms+x.PublishMs);
                        prep+=x.Ms;pub+=x.PublishMs;
                        long t=Stopwatch.GetTimestamp();
                        sum+=x.Consume();
                        sample+=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                    }
                    n+=batch;
                    dt=Stopwatch.GetElapsedTime(start).TotalSeconds;
                }while(dt<target);
                alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
                return new(dt,n,dt*1000/n,prep/n,pub/n,sample/n,(Host.TotalProcessorTime-cpu).TotalMilliseconds/n,
                    (double)alloc/n,GC.GetTotalMemory(false),GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes,
                    GC.CollectionCount(0)-g0,GC.CollectionCount(1)-g1,GC.CollectionCount(2)-g2,
                    (GC.GetTotalPauseDuration()-paused).TotalMilliseconds,sum/n);
            }
            var cold=Run(0);
            var pilot=Run(.04);
            batch=Math.Clamp((int)(5/pilot.Full),1,512);
            List<Window> warm=[],windows=[];
            bool stable=false;
            while(warm.Sum(w=>w.Seconds)<(f2?6:8))
            {
                warm.Add(Run(Period()));
                if(warm.Sum(w=>w.Seconds)<(f2?1.2:1.5)||warm.Count<3) continue;
                var last=warm.TakeLast(3).Select(w=>f2?w.Prepare:w.Full).ToArray();
                if(last.All(v=>Math.Abs(v/Median(last)-1)<=.05)&&Math.Abs(last[2]/last[0]-1)<=.03)
                {stable=true;break;}
            }
            recording=scalar;
            if(scalar) latency.Capacity=4096;
            for(int k=0;k<(f2?6:8);k++) windows.Add(Run(Period()));
            var drift=Median(windows.TakeLast(3).Select(w=>f2?w.Prepare:w.Full))/Median(windows.Take(3).Select(w=>f2?w.Prepare:w.Full))-1;
            var full=Median(windows.Select(w=>w.Full));
            double prepare=Median(windows.Select(w=>w.Prepare));
            rows.Add(new{c.Name,layout,prepare,batch,cold,pilot,warm,stable,windows,full,drift,latency});
            Console.WriteLine($"{round} {c.Name} {layout} {full:F4} stable={stable} drift={drift:P1}");
        }
        Save((f2?"bench":scalar?"scalar":"round")+round,new{round,Host.Id,Environment.Version,available,World.Budget,rows});
    }
}
