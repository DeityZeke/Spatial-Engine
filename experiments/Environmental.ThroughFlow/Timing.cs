using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
namespace ThroughFlow;

static class Timing
{
    static double Ms(long ticks)=>ticks*1000d/Stopwatch.Frequency;
    static long Now()=>Stopwatch.GetTimestamp();

    public static void Run(Csv csv,int worker)
    {
        using var process=Process.GetCurrentProcess();
        var all=Case.All;
        var order=all.Skip(worker*7).Concat(all.Take(worker*7)).ToArray();
        string Setting(string key)=>Environment.GetEnvironmentVariable("DOTNET_"+key)??"host";
        csv.Write("host","runtime,os,arch,cpus,serverGC,latency,tiering,pgo,worker",
            RuntimeInformation.FrameworkDescription,RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture,Environment.ProcessorCount,GCSettings.IsServerGC,
            GCSettings.LatencyMode,Setting("TieredCompilation"),Setting("TieredPGO"),worker);
        double Batch(Case c,int count,int sample)
        {
            double digest=0;
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            var cpu=process.TotalProcessorTime;
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            long t=Now();
            for(int j=0;j<count;j++)
            {
                Replay r=new();
                var w=r.Run(c);
                digest+=r.Read+w.Output+w.P[0]+w.Rooms[^1].Stock;
            }
            double duration=Ms(Now()-t);
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            var spent=process.TotalProcessorTime-cpu;
            if(sample>=0)
                csv.Write("runtime","case,batch,repeats,wallMs,processMs,allocatedBytes,gen0,gen1,gen2,digest",
                    c.Name,sample,count,duration,spent.TotalMilliseconds,bytes,GC.CollectionCount(0)-g0,
                    GC.CollectionCount(1)-g1,GC.CollectionCount(2)-g2,digest/count);
            return duration;
        }
        Batch(order[0],1,0);
        foreach(var c in order)Batch(c,1,-1);
        foreach(var c in order)
        {
            double trial=Batch(c,1,-1);
            int repeats=Math.Clamp((int)Math.Ceiling(22/trial),1,128);
            for(int k=1;k<=3;k++)
            {
                double elapsed=Batch(c,repeats,k);
                if(elapsed<15)repeats=Math.Min(128,repeats*2);
            }
            Replay r=new();
            var w=r.Run(c,true);
            Array.Sort(r.Samples);
            csv.Write("phases","case,setupMs,formationMs,editMs,projectMs,includedSolveMs,tracerMs,observationMs,p50Ms,p99Ms,maxMs,views,heldBytes",
                c.Name,Ms(r.Setup),Ms(r.Formation),Ms(r.Edit),Ms(r.Projection),Ms(w.SolveTime),
                Ms(r.Transfer),Ms(r.Observe),Ms(r.Samples[c.Duration/2]),
                Ms(r.Samples[(int)Math.Ceiling(.99*c.Duration)-1]),Ms(r.Samples[^1]),r.Views,r.Held);
        }
    }
}
