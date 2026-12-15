using System.Diagnostics;
using SpatialLab.Refinement;

internal static partial class Program
{
    private record struct Window(double Seconds,int Iterations,double Ns,double CpuNs,long Bytes,int G0,int G1,int G2,double PauseMs);
    static readonly Process Host=Process.GetCurrentProcess();
    static double Median(IEnumerable<double> source)
    {
        var a=source.Order().ToArray();
        return (a[(a.Length-1)/2]+a[a.Length/2])/2;
    }

    static void Bench(int round)
    {
        var cases=new List<(string Name,int Bits,int F,bool Repeat)>();
        foreach(var (key,bits) in new[]{("single",6),("cluster",6),("scatter",6),("single",14),("broad",4)})
            foreach(int f in bits==6?new[]{2,4,1,-2}:new[]{2,4,-2}) cases.Add((key,bits,Math.Abs(f),f<0));
        var rows=new List<object>();
        var distances=new List<object>();
        for(int index=0;index<cases.Count;index++)
        {
            var (key,bits,f,repeat)=cases[(index*5+round*7)%cases.Count];
            var s=Scenario.Make(key,bits);
            var snapshot=s.World.Acquire();
            var run=new Traversal();
            long start=Stopwatch.GetTimestamp();
            var counts=run.Run(snapshot,s.Space,f);
            double cold=Stopwatch.GetElapsedTime(start).TotalNanoseconds;
            Verify(run,counts,s,f);
            int batch=1;
            Window Measure(double target)
            {
                var cpu=Host.TotalProcessorTime;
                int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
                var gc=GC.GetTotalPauseDuration();
                int iterations=0;
                long alloc=GC.GetAllocatedBytesForCurrentThread(),begin=Stopwatch.GetTimestamp();
                Counts last;
                double seconds;
                do
                {
                    for(int j=1;j<batch;j++) run.Run(snapshot,s.Space,f);
                    last=run.Run(snapshot,s.Space,f);
                    iterations+=batch;
                    seconds=Stopwatch.GetElapsedTime(begin).TotalSeconds;
                } while(seconds<target);
                alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
                var used=Host.TotalProcessorTime-cpu;
                Check(last.Blocked==counts.Blocked && last.Queries==counts.Queries,"timed drift");
                return new(seconds,iterations,seconds*1e9/iterations,used.TotalNanoseconds/iterations,
                    alloc,GC.CollectionCount(0)-g0,GC.CollectionCount(1)-g1,GC.CollectionCount(2)-g2,
                    (GC.GetTotalPauseDuration()-gc).TotalMilliseconds);
            }
            var pilot=Measure(.03);
            batch=Math.Clamp((int)(5e6/pilot.Ns),1,65536);
            List<Window> warm=[],sustained=[];
            bool stable=false;
            while(warm.Sum(x=>x.Seconds)<8)
            {
                warm.Add(Measure(.25));
                if(warm.Sum(x=>x.Seconds)<1.5 || warm.Count<3) continue;
                var recent=warm.TakeLast(3).Select(x=>x.Ns).ToArray();
                double center=Median(recent);
                if(recent.All(x=>Math.Abs(x/center-1)<=.05) && Math.Abs(recent[^1]/recent[0]-1)<=.03)
                {stable=true; break;}
            }
            for(int w=0;w<8;w++) sustained.Add(Measure(.25));
            var ns=Median(sustained.Select(w=>w.Ns));
            var drift=Median(sustained.TakeLast(3).Select(w=>w.Ns))/Median(sustained.Take(3).Select(w=>w.Ns))-1;
            rows.Add(new{key,bits,f,repeat,counts,run.CapacityBytes,cold,pilot,batch,warm,stable,sustained,ns,drift});
            Console.WriteLine($"{round} {key} {bits} {f} {repeat} {ns:F0} ns stable={stable} drift={drift:P1}");
        }
        foreach(int blocks in new[]{1,4,16,64,256}) foreach(int f in new[]{2,4})
        {
            var s=Scenario.Make("empty",4,blocks);
            var snapshot=s.World.Acquire();
            var run=new Traversal();
            var counts=run.Run(snapshot,s.Space,f);
            int iterations=200000/blocks;
            var cpu=Host.TotalProcessorTime;
            long t=Stopwatch.GetTimestamp();
            for(int i=0;i<iterations;i++) run.Run(snapshot,s.Space,f);
            double ns=Stopwatch.GetElapsedTime(t).TotalNanoseconds/iterations;
            double cpuNs=(Host.TotalProcessorTime-cpu).TotalNanoseconds/iterations;
            distances.Add(new{blocks,f,iterations,counts,ns,cpuNs});
        }
        Save("round"+round,new{round,pid=Environment.ProcessId,Environment.Version,Stopwatch.Frequency,
            server=System.Runtime.GCSettings.IsServerGC,rows,distances});
    }
}
