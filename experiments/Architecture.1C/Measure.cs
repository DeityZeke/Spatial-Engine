using System.Diagnostics;
using System.Runtime;
using static System.Diagnostics.Stopwatch;

internal sealed class Case(string scenario,string lane,Func<long> run,Action? setup=null)
{
    internal readonly string Scenario=scenario, Lane=lane;
    internal long Answer;
    internal int Loops;
    internal (long Ticks,long Bytes,long Checksum) Window(int count)
    {
        long t=0,bytes=0,sum=0;
        if(setup==null)
        {
            bytes=GC.GetAllocatedBytesForCurrentThread();
            t=GetTimestamp();
            for(int i=0;i<count;i++) sum+=run();
            t=GetTimestamp()-t;
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
        }
        else
        {
            for(int i=0;i<count;i++)
            {
                setup();
                long a=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
                sum+=run();
                t+=GetTimestamp()-start;
                bytes+=GC.GetAllocatedBytesForCurrentThread()-a;
            }
        }
        return (t,bytes,sum);
    }
    internal int Calibrate(int ms)
    {
        long elapsed=0,target=Frequency*ms/1000;
        int n=1,total=0;
        while(elapsed<target)
        {
            var result=Window(n);
            Check(result.Checksum==Answer*n,Scenario);
            elapsed+=result.Ticks; total+=n;
            n=Math.Clamp((int)((target-elapsed)*total/Math.Max(1,elapsed)),1,n*8);
        }
        return Math.Max(1,(int)Math.Round(.032*Frequency*total/elapsed));
    }
}

internal static partial class Proof
{
    static void Measure(int worker,string output,bool separate=false)
    {
        var watch=StartNew();
        Console.WriteLine($"{Environment.Version} ServerGC={GCSettings.IsServerGC} latency={GCSettings.LatencyMode} clock={Frequency} heapCap={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
        using var file=new StreamWriter(output);
        file.WriteLine("worker,scenario,lane,repeat,n,ticks,bytes,nsPerOp,bytesPerOp,answer,checksum,gen0,gen1,gen2,pauseTicks");
        void Record(Case c,int repeat,int count)
        {
            var pause=GC.GetTotalPauseDuration();
            int a=GC.CollectionCount(0),b=GC.CollectionCount(1),d=GC.CollectionCount(2);
            var (ticks,bytes,sum)=c.Window(count);
            pause=GC.GetTotalPauseDuration()-pause;
            if(repeat==0)c.Answer=sum;
            Check(sum==c.Answer*count,c.Scenario);
            file.WriteLine($"{worker},{c.Scenario},{c.Lane},{repeat},{count},{ticks},{bytes},{1e9*ticks/Frequency/count:F3},{(double)bytes/count:F2},{c.Answer},{sum},{GC.CollectionCount(0)-a},{GC.CollectionCount(1)-b},{GC.CollectionCount(2)-d},{pause.Ticks}");
        }
        var cases=separate?Separate():Cases();
        if(worker==2) cases.Reverse();
        if(worker>=3) cases=[..cases.Skip(cases.Count/3),..cases.Take(cases.Count/3)];
        if(worker==4)cases.Reverse();
        foreach(var c in cases) Record(c,0,1);
        foreach(var g in cases.GroupBy(c=>c.Scenario)) Check(g.Select(c=>c.Answer).Distinct().Count()==1,g.Key);
        file.Flush();
        if(worker==0)return;
        for(int i=0;i<4;i++) foreach(var c in cases) c.Calibrate(12);
        foreach(var c in cases)c.Loops=c.Calibrate(25);
        for(int i=1;i<=3;i++)
        {
            foreach(var c in cases)
            {
                if(watch.Elapsed.TotalSeconds>=299)throw new TimeoutException();
                Record(c,i,c.Loops);
            }
            file.Flush();
            cases.Reverse();
        }
        Console.WriteLine($"cases={cases.Count} seconds={watch.Elapsed.TotalSeconds} cpu={Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds} peakWorkingSet={Process.GetCurrentProcess().PeakWorkingSet64}");
    }
}
