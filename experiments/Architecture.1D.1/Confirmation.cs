using System.Diagnostics;
using System.Runtime;
using static System.Diagnostics.Stopwatch;

internal static class Confirmation
{
    static void Main(string[] args)=>Proof.Confirm(args);
}

internal static partial class Proof
{
    // Keep the ordinary 1C case, setup, checksum, calibration and time boundary.
    // Spread each sample over twelve passes so one interruption has less leverage.
    internal static void Confirm(string[] args)
    {
        if(args.Length!=2 || !int.TryParse(args[0],out int worker) || worker==0){Main(args);return;}
        var watch=StartNew();
        Console.WriteLine($"{Environment.Version} ServerGC={GCSettings.IsServerGC} latency={GCSettings.LatencyMode} clock={Frequency} heapCap={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
        var cases=Cases().Where(c=>c.Scenario is "views" or "writers" or "shop0" ||
            c.Lane=="B" && (c.Scenario is "roots8" or "east" or "west" or "remote" ||
                           c.Scenario.StartsWith("extent",StringComparison.Ordinal))).ToArray();
        if(worker==2) Array.Reverse(cases);
        if(worker>=3) cases=[..cases.Skip(cases.Length/3),..cases.Take(cases.Length/3)];
        if(worker==4)Array.Reverse(cases);
        cases=[..cases.GroupBy(c=>c.Scenario.StartsWith("extent",StringComparison.Ordinal)?"extent":c.Scenario)
                      .SelectMany(g=>g)];
        using var file=new StreamWriter(args[1]);
        using var parts=new StreamWriter(args[1]+".parts.csv");
        file.WriteLine("worker,scenario,lane,repeat,n,ticks,bytes,nsPerOp,bytesPerOp,answer,checksum,gen0,gen1,gen2,pauseTicks");
        parts.WriteLine("repeat,pass,scenario,lane,n,ticks,bytes,checksum");
        void Sample(int repeat,int passes)
        {
            var totals=cases.ToDictionary(c=>c,_=>new long[7]);
            for(int i=0;i<passes;i++)
            {
                foreach(var c in cases)
                {
                    if(watch.Elapsed.TotalSeconds>=299) throw new TimeoutException();
                    var sum=totals[c];
                    var pause=GC.GetTotalPauseDuration();
                    int a=GC.CollectionCount(0),b=GC.CollectionCount(1),d=GC.CollectionCount(2);
                    var (ticks,bytes,checksum)=c.Window(c.Loops);
                    sum[6]+=(GC.GetTotalPauseDuration()-pause).Ticks;
                    sum[3]+=GC.CollectionCount(0)-a;
                    sum[4]+=GC.CollectionCount(1)-b;
                    sum[5]+=GC.CollectionCount(2)-d;
                    sum[0]+=ticks;sum[1]+=bytes;sum[2]+=checksum;
                    if(repeat==0)c.Answer=checksum;
                    Check(checksum==c.Answer*c.Loops,c.Scenario);
                    parts.WriteLine($"{repeat},{i},{c.Scenario},{c.Lane},{c.Loops},{ticks},{bytes},{checksum}");
                }
                if(passes>1) Array.Reverse(cases);
            }
            foreach(var c in cases)
            {
                var s=totals[c];
                int count=c.Loops*passes;
                file.WriteLine($"{worker},{c.Scenario},{c.Lane},{repeat},{count},{s[0]},{s[1]},{1e9*s[0]/Frequency/count:F3},{(double)s[1]/count:F2},{c.Answer},{s[2]},{s[3]},{s[4]},{s[5]},{s[6]}");
            }
        }
        foreach(var c in cases)c.Loops=1;
        Sample(0,1);
        foreach(var g in cases.GroupBy(c=>c.Scenario)) Check(g.Select(c=>c.Answer).Distinct().Count()==1,g.Key);
        for(int i=0;i<6;i++)foreach(var c in cases)c.Calibrate(32);
        foreach(var c in cases)c.Loops=c.Calibrate(64);
        for(int i=1;i<=3;i++){Sample(i,12);Array.Reverse(cases);}
        Console.WriteLine($"cases={cases.Length} seconds={watch.Elapsed.TotalSeconds} cpu={Process.GetCurrentProcess().TotalProcessorTime.TotalSeconds} peakWorkingSet={Process.GetCurrentProcess().PeakWorkingSet64}");
    }
}
