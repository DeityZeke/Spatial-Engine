using System.Diagnostics;
using System.Runtime;
using static System.Diagnostics.Stopwatch;

namespace Rooms;

static partial class Study
{
    static void Measure(int order)
    {
        using var costs=Csv("cost","policy,elapsedMs,cpuMs,medianUs,p95Us,maxUs,stepB,createUs,createB,sweeps,signature");
        using var phases=Csv("timing","policy,phase,elapsedUs,medianUs,p95Us");
        using var times=Csv("profile","policy,elapsedMs,geometryMs,predictMs,rhsMs,interiorMs,copyMs,shiftMs,correctMs,scalarMs,applyMs,sumMs");
        using var proc=Process.GetCurrentProcess();
        var budgets=new int[1800];
        // Offline work control only. Never include the oracle in a candidate's timer.
        var oracle=new Resolved(true,.1);
        for(int i=0;i<1800;i++)
        {
            var x=At("main",i);
            oracle.Step(x.Width,x.Power,x.Smoke);
            budgets[i]=oracle.Sweeps;
        }
        Policy[] cases=[new("continuous"),new("P0"),..Policy.Trials];
        void One(Policy p,bool trace)
        {
            Pair? old=null;
            Network? model=null;
            long b=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
            if(p.Name is "continuous" or "P0")old=new Resolved(p.Name=="P0",.1);
            else model=new Network(2,p,trace:trace);
            double init=GetElapsedTime(start).TotalMicroseconds;
            long created=GC.GetAllocatedBytesForCurrentThread()-b;
            int Step(int i)
            {
                var x=At("main",i);
                if(old!=null)
                {
                    old.Step(x.Width,x.Power,x.Smoke);
                    return old.Sweeps;
                }
                model!.Step(i,x,budgets[i]);
                return model.Sweeps;
            }
            for(int i=0;i<600;i++) Step(i);
            if(old!=null)old=new Resolved(p.Name=="P0",.1);
            else model=new Network(2,p,trace:trace);
            double[] us=new double[1800];
            int work=0;
            var cpu=proc.TotalProcessorTime;
            b=GC.GetAllocatedBytesForCurrentThread();
            start=GetTimestamp();
            for(int i=0;i<1800;i++)
            {
                long t=GetTimestamp();
                work+=Step(i);
                us[i]=GetElapsedTime(t).TotalMicroseconds;
            }
            double ms=GetElapsedTime(start).TotalMilliseconds;
            long alloc=GC.GetAllocatedBytesForCurrentThread()-b;
            cpu=proc.TotalProcessorTime-cpu;
            if(trace)
            {
                var parts=model!.Ticks.Select(t=>t*1000.0/Frequency).ToArray();
                times.WriteLine($"{p.Name},{ms},{string.Join(',',parts)},{parts.Sum()}");
                return;
            }
            ulong hash;
            if(old!=null)hash=((Resolved)old).Fields(null,0);
            else
            {
                var view=new Audit(model!);
                // Hash the trajectory endpoint without a second inventory replay.
                hash=view.Digest();
            }
            if(p.Name is "continuous" or "P0" or "P1" or "Thin")
                Check(hash==oracle.Fields(null,0),"endpoint");
            foreach(var g in Enumerable.Range(0,1800).GroupBy(Phase))
            {
                var part=g.Select(i=>us[i]).Order().ToArray();
                phases.WriteLine($"{p.Name},{g.Key},{part.Sum()},{part[part.Length/2]},{part[(int)Math.Ceiling(.95*part.Length)-1]}");
            }
            Array.Sort(us);
            costs.WriteLine($"{p.Name},{ms},{cpu.TotalMilliseconds},{(us[899]+us[900])*.5},{us[1709]},{us[^1]},{alloc},{init},{created},{work},{hash:X16}");
        }

        for(int j=0;j<cases.Length;j++) One(cases[(j+5*order)%cases.Length],false);
        foreach(var p in Policy.Trials) One(p,true);
        using var probe=Csv("copies","faces,color,nsMedian,nsP95");
        foreach(int width in new[]{1,2})
        foreach(int color in new[]{-1,0})
        {
            var model=new Network(2,P1);
            model.Step(0,new(width,0,0,0));
            var d=model.Doors[0];
            Array.Fill(model.Grid(0).P,1);
            Array.Fill(model.Grid(1).P,2);
            var samples=new double[31];
            for(int j=-3;j<samples.Length;j++)
            {
                long start=GetTimestamp();
                for(int k=0;k<8192;k++) d.Copy(color);
                if(j>=0) samples[j]=GetElapsedTime(start).TotalNanoseconds/8192;
            }
            Array.Sort(samples);
            Check(model.Grid(0).P[d.Faces[0].I+1]==2,"copy sample");
            probe.WriteLine($"{d.Count},{color},{samples[15]},{samples[29]}");
        }
        File.WriteAllText(Path.Combine(path,"runtime.txt"),$"runtime {Environment.Version} serverGC {GCSettings.IsServerGC} tiered {Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default"} PGO {Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default"} rotation {order}\n");
    }
}
