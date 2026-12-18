using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

static class Program
{
    static readonly Method[] Modes=Enum.GetValues<Method>();
    static string path="";
    static StreamWriter FileFor(string name,string header)
    {
        var writer=new StreamWriter(Path.Combine(path,name+".csv"));
        writer.WriteLine(header);
        return writer;
    }
    static double Ms(long ticks)=>1000.0*ticks/Frequency;

    static void Check()
    {
        using var summary=FileFor("quality","scene,mode,steps,cells,dt,iterations,tests,products,reductions,peak,editIterations,div,gap,net,ledgerJ,ledgerM,maxK,maxMass,maxRate,cellK,cellMass,velocity,gradient,arrivalB,lowerB,reversal,delay,decades,above,above4,cells4,coreMs,shiftMs,pass,hash");
        using var trace=FileFor("trace","scene,mode,tick,doors,heat,impulse,edited,iterations,tests,start,fourth,end,active,active4");
        foreach(var run in Case.All)
        {
            var audits=Modes.Select(m=>new Audit(new Model(run,m,true))).ToArray();
            var baseline=audits[0];
            var history=run.Name=="original"?new Resolved(false,run.Dt):null;
            for(int k=0;k<run.Steps;k++)
            {
                Forcing f=run.Input(k);
                bool edit=f.Doors!=(k==0?0:run.Input(k-1).Doors);
                foreach(var check in audits)
                {
                    var m=check.M;
                    try
                    {
                        m.Step(f);
                        check.Observe(baseline,k+1,f,edit);
                        if(m.Mode==Method.Previous && history!=null)
                        {
                            history.Step(f.Width(0),f.Heat,f.Smoke);
                            if(history.Fields(null,0)!=m.Hash() || history.Sweeps!=m.Iterations)
                                throw new InvalidDataException("EF.1 mismatch");
                        }
                        if(m.Mode==Method.Fast && (baseline.M.Hash()!=m.Hash() || baseline.M.Iterations!=m.Iterations))
                            throw new InvalidDataException("Fast mismatch");
                        trace.WriteLine($"{run.Name},{m.Mode},{k+1},{f.Width(0)},{f.Heat},{f.Impulse},{(edit?1:0)},{m.Iterations},{m.Tests},{m.Start:G8},{m.Fourth:G8},{m.End:G8},{m.Active},{m.Active4}");
                    }
                    catch(Exception e) { throw new InvalidDataException($"{run.Name} {m.Mode} step {k+1}",e); }
                }
            }
            foreach(var q in audits)
            {
                var m=q.M;
                summary.WriteLine($"{run.Name},{m.Mode},{run.Steps},{run.Cells},{run.Dt},{q.Iter},{q.Tests},{q.Products},{q.Reductions},{q.Peak},{q.Edited},{q.Div},{m.Gap},{q.Net},{q.LedgerJ},{q.LedgerM},{q.MaxK},{q.MaxMass},{q.MaxRate},{q.CellK},{q.CellM},{q.MaxU},{q.MaxGradient},{q.Events[2]},{q.Events[3]},{q.Events[4]},{q.Delay(baseline)},{q.Decades},{q.Above},{q.Above4},{q.Cells4},{Ms(m.CoreTicks)},{Ms(m.ShiftTicks)},{q.Pass(baseline)},{m.Hash():X16}");
                Console.WriteLine($"{run.Name} {m.Mode} {q.Iter} iterations, peak {q.Peak}, quality {q.Pass(baseline)}");
            }
        }
    }

    static void Time(int rotation)
    {
        using var proc=Process.GetCurrentProcess();
        using var cost=FileFor("cost","scene,mode,position,ms,cpuMs,pressureMs,medianUs,p95Us,maxUs,editUs,createUs,createB,stepB,iterations,tests,hash");
        for(int j=0;j<Case.All.Length;j++)
        for(int k=0;k<Modes.Length;k++)
        {
            var run=Case.All[j];
            var mode=Modes[(k+j+rotation*2)%Modes.Length];
            var inputs=Enumerable.Range(0,run.Steps).Select(run.Input).ToArray();
            long b=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
            var m=new Model(run,mode);
            double setup=Ms(GetTimestamp()-t)*1000;
            long create=GC.GetAllocatedBytesForCurrentThread()-b;
            if(create>=64*1024*1024) throw new InvalidDataException("Model budget");
            var warm=new Model(run,mode);
            for(int i=0;i<Math.Min(500,inputs.Length);i++) warm.Step(inputs[i]);
            int iterations=0,tests=0;
            double edits=0;
            double[] times=new double[run.Steps];
            var cpu=proc.TotalProcessorTime;
            b=GC.GetAllocatedBytesForCurrentThread();
            t=GetTimestamp();
            for(int i=0;i<run.Steps;i++)
            {
                long begin=GetTimestamp();
                m.Step(inputs[i]);
                times[i]=1000*Ms(GetTimestamp()-begin);
                if(inputs[i].Doors!=(i==0?0:inputs[i-1].Doors)) edits+=times[i];
                iterations+=m.Iterations;
                tests+=m.Tests;
            }
            double elapsed=Ms(GetTimestamp()-t);
            long allocated=GC.GetAllocatedBytesForCurrentThread()-b;
            cpu=proc.TotalProcessorTime-cpu;
            Array.Sort(times);
            cost.WriteLine($"{run.Name},{mode},{k},{elapsed},{cpu.TotalMilliseconds},{Ms(m.PressureTicks)},{(times[times.Length/2-1]+times[times.Length/2])*.5},{times[(int)Math.Ceiling(.95*times.Length)-1]},{times[^1]},{edits},{setup},{create},{allocated},{iterations},{tests},{m.Hash():X16}");
        }
        File.WriteAllText(Path.Combine(path,"runtime.txt"),$"runtime {Environment.Version} serverGC {GCSettings.IsServerGC} tiered {Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default"} PGO {Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default"} rotation {rotation}\n");
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        path=args[0];
        Directory.CreateDirectory(path);
        using var limit=new Timer(_=>Environment.FailFast("Five minute budget"),null,300000,Timeout.Infinite);
        if(args[1]=="check") Check();
        else Time(int.Parse(args[1]));
    }
}
