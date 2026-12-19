using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using Movement;
namespace ThroughFlow;

static class Timing
{
    readonly record struct Job(string Name,string Method,Trial? Trial,Policy Mode=Policy.Full)
    {
        public double Execute()
        {
            if(Trial==null)
            {
                var f=new Feedback(Name,Method=="Full"?Guard.Full:Guard.Certified);
                for(int t=0;t<Feedback.Steps;t++)f.Step(t);
                return f.W.Rooms[0].T[200]+f.W.RoomSweeps;
            }
            if(Method=="Historical")
            {
                var w=new Replay().Run(Trial.Grid);
                return w.Output+w.U[0];
            }
            var e=new Engine(Trial,Mode);
            for(int t=-Case.Formation;t<Trial.Steps;t++)e.Step(t);
            return e.Channels[^1].Output+e.W.U[0]+e.Read;
        }
        public void Phases(Csv csv)
        {
            if(Trial==null||Method=="Historical")return;
            long[] times=new long[Trial.Steps];
            long start=Now();
            var e=new Engine(Trial,Mode);
            long setup=Now()-start;
            start=Now();
            for(int t=-Case.Formation;t<0;t++)e.Step(t);
            long formed=Now()-start;
            for(int t=0;t<Trial.Steps;t++)
            {
                long a=Now();
                e.Step(t,true);
                times[t]=Now()-a;
            }
            Array.Sort(times);
            csv.Write("phases","trial,policy,setupMs,formationMs,decisionMs,projectionMs,prepareMs,transferMs,observeMs,p50Us,p99Us,maxUs,builds,uses,extraBytes",
                Name,Method,Ms(setup),Ms(formed),Ms(e.DecideTime),Ms(e.ProjectionTime),Ms(e.PreparationTime),
                Ms(e.TransportTime),Ms(e.ObservationTime),Ms(times[times.Length/2])*1000,
                Ms(times[(int)Math.Ceiling(times.Length*.99)-1])*1000,Ms(times[^1])*1000,e.Builds,e.Reused,e.W.Extra);
        }
    }
    static IEnumerable<Job> Jobs()
    {
        foreach(var t in Trial.Stable.Concat(Trial.Changing))
        {
            if(t.Name.StartsWith("line",StringComparison.Ordinal))yield return new(t.Name,"Historical",t);
            foreach(var mode in Enum.GetValues<Policy>())
            {
                bool time=mode is Policy.Full or Policy.Combined ||
                    t.Name is "line8" or "line32" ||
                    (mode is Policy.Flux or Policy.Weights && t.Name is "four" or "eight" or "doors" or "churn");
                if(time)yield return new(t.Name,mode.ToString(),t,mode);
            }
        }
        foreach(string name in Feedback.Names)
        foreach(string p in new[]{"Full","Certified"})yield return new(name,p,null);
    }
    static long Now()=>Stopwatch.GetTimestamp();
    static double Ms(long ticks)=>ticks*1000d/Stopwatch.Frequency;
    public static void Run(Csv csv,int worker)
    {
        using var process=Process.GetCurrentProcess();
        string Setting(string key)=>Environment.GetEnvironmentVariable("DOTNET_"+key)??"host";
        csv.Write("host","runtime,os,arch,cpus,serverGC,latency,tiering,pgo,worker",
            RuntimeInformation.FrameworkDescription,RuntimeInformation.OSDescription,
            RuntimeInformation.ProcessArchitecture,Environment.ProcessorCount,GCSettings.IsServerGC,
            GCSettings.LatencyMode,Setting("TieredCompilation"),Setting("TieredPGO"),worker);
        var jobs=Jobs().ToArray();
        int offset=worker*jobs.Length/4;
        var order=jobs.Skip(offset).Concat(jobs.Take(offset)).ToArray();
        double Batch(Job job,int count,int sample)
        {
            double digest=0;
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            var cpu=process.TotalProcessorTime;
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            long start=Now();
            for(int j=0;j<count;j++)digest+=job.Execute();
            double elapsed=Ms(Now()-start);
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            var spent=process.TotalProcessorTime-cpu;
            if(sample>=0)
                csv.Write("runtime","trial,policy,batch,repeats,wallMs,cpuMs,bytes,gen0,gen1,gen2,digest",
                    job.Name,job.Method,sample,count,elapsed,spent.TotalMilliseconds,bytes,GC.CollectionCount(0)-g0,
                    GC.CollectionCount(1)-g1,GC.CollectionCount(2)-g2,digest/count);
            return elapsed;
        }
        Batch(order[0],1,0);
        foreach(var job in order)Batch(job,1,-1);
        foreach(var job in order)
        {
            double first=Batch(job,1,-1);
            int n=Math.Clamp((int)Math.Ceiling(22/first),1,128);
            for(int k=1;k<=3;k++)
                if(Batch(job,n,k)<15)n=Math.Min(128,n*2);
            job.Phases(csv);
        }
    }
}
