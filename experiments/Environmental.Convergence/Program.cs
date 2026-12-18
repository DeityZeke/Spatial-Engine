using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using static System.Diagnostics.Stopwatch;

namespace Rooms;

static class Program
{
    static readonly Mode[] Modes=Enum.GetValues<Mode>();
    static string path="";
    static StreamWriter FileFor(string name,string header)
    {
        var writer=new StreamWriter(Path.Combine(path,name+".csv"));
        writer.WriteLine(header);
        return writer;
    }

    static void Diagnose()
    {
        using var totals=FileFor("results","scene,mode,steps,sweeps,cells,tests,events,copyB,shifts,shiftCells,scans,samples,edits,structural,recovery,triggers,exactSweeps,peakSweeps,peakDiv,meanPeakDiv,peakTrigger,hashMiss,heatJ,smoke,ledgerJ,ledgerM,netRate,maxGrossError,maxK,maxMass,maxVelocity,maxGrad,maxCellK,maxCellMass,arrivalTicks,reversalTicks,backingB,numerical,hash");
        using var trace=FileFor("trace","scene,mode,tick,doors,watts,impulse,edited,structural,recovery,triggerAt,sweeps,exactSweeps,tests,events,copyB,scans,peakResidual,div,speed,upperRate,forwardRate,backRate,netJ,netMass,receiverMass,lowerMass,velocityError,roomKError,roomMassError,rateError");
        using var regions=FileFor("inventory","scene,mode,room,meanK,contrast,smoke,lowerSmoke,arrivalTick,lowerTick,peakKError,peakMassError");
        using var edges=FileFor("exchange","scene,mode,door,firstReversalTick,reversals,AB,BA,high,low,heatAB,heatBA,diffusion,massAB,massBA");
        foreach(var run in Replay.All)
        {
            var historical=run.Name=="original"?new Resolved(true,.1):null;
            var models=Modes.Select(mode=>new Audit(new Solve(run.Count,mode))).ToArray();
            var control=models[0];
            var sum=new Sum[Modes.Length];
            for(int i=0;i<run.Steps;i++)
            {
                var input=run.At(i);
                ulong expected=0;
                foreach(var mode in Modes)
                {
                    int m=(int)mode;
                    var audit=models[m];
                    var model=audit.Model;
                    model.Step(input);
                    audit.Observe(control,i+1,input);
                    ulong hash=audit.Hash();
                    if(mode==Mode.Exact)
                    {
                        expected=hash;
                        if(historical!=null)
                        {
                            historical.Step(input.Width(0),input.Heat,input.Smoke);
                            if(historical.Fields(null,0)!=hash || historical.Sweeps!=model.W.Sweeps)
                                throw new InvalidDataException("Historical mismatch");
                        }
                    }
                    if(hash!=expected) audit.HashMiss++;
                    var w=model.W;
                    int active=model.Edges.Count(d=>d.Count>0);
                    int groups=w.ExactSweeps*2+(active>0?(w.Sweeps-w.ExactSweeps)/2:0);
                    if(w.Events!=active*(1+groups) || w.Pairs!=model.Edges.Sum(d=>d.Count)*(1+groups))
                        throw new InvalidDataException("Refresh accounting");
                    sum[m].Add(w);
                    var x=model.Edges[0].Flux;
                    var branch=audit.Branches[0].Ledger;
                    var b=audit.Regions[1];
                    trace.WriteLine($"{run.Name},{mode},{i+1},{input.Doors},{input.Heat},{input.Impulse},{w.Edited},{w.Structural},{w.Recovery},{w.TriggerAt},{w.Sweeps},{w.ExactSweeps},{w.Tests},{w.Events},{w.CopyBytes},{w.Scans},{w.PeakResidual:G8},{w.Divergence:G8},{audit.Speed:G8},{x.High*10:G8},{x.Forward*10:G8},{x.Back*10:G8},{branch.Energy:G10},{branch.Mass:G10},{b.Mass:G10},{b.Low:G10},{audit.StepVelocity:G8},{audit.StepK:G8},{audit.StepM:G8},{audit.StepRate:G8}");
                }
            }
            foreach(var mode in Modes)
            {
                var a=models[(int)mode];
                a.CompareTimes(control);
                var s=sum[(int)mode];
                bool pass=a.MaxRoomK<=1e-4 && a.MaxRoomM<=1e-4 && a.MaxRate<=1e-5 && a.ArrivalError<=1 && a.ReversalError<=1;
                totals.WriteLine($"{run.Name},{mode},{run.Steps},{s.Sweeps},{s.Sweeps*960L*run.Count},{s.Tests},{s.Events},{s.Bytes},{s.Shifts},{s.ShiftCells},{s.Scans},{s.Samples},{s.Edits},{s.Structural},{s.Recovery},{s.Trigger},{s.Exact},{s.Peak},{s.Div},{s.SumDiv/run.Steps},{s.Residual},{a.HashMiss},{a.Heat},{a.Smoke},{a.ErrorJ},{a.ErrorM},{a.Net},{a.MaxRate},{a.MaxRoomK},{a.MaxRoomM},{a.MaxVelocity},{a.MaxGradient},{a.MaxT},{a.MaxCellM},{a.ArrivalError},{a.ReversalError},{a.Model.Backing},{pass},{a.Hash():X16}");
                for(int j=0;j<a.Regions.Length;j++)
                {
                    var r=a.Regions[j];
                    regions.WriteLine($"{run.Name},{mode},{j},{r.Temp},{r.Contrast},{r.Mass},{r.Low},{r.Arrival},{r.Lower},{r.MaxK},{r.MaxM}");
                }
                for(int j=0;j<a.Branches.Length;j++)
                {
                    var b=a.Branches[j]; var e=b.Ledger;
                    edges.WriteLine($"{run.Name},{mode},{j},{b.Reversal},{b.Switches},{e.Forward},{e.Back},{e.High},{e.Low},{e.HeatAB},{e.HeatBA},{e.Conduct},{e.SmokeAB},{e.SmokeBA}");
                }
            }
            Console.WriteLine($"Checked {run.Name}");
            totals.Flush();
        }
    }

    struct Sum
    {
        public long Sweeps,Tests,Events,Bytes,Shifts,ShiftCells,Scans,Samples,Edits,Structural,Recovery,Trigger,Exact;
        public int Peak;
        public double Div,SumDiv,Residual;
        public void Add(Work w)
        {
            Sweeps+=w.Sweeps; Tests+=w.Tests; Events+=w.Events; Bytes+=w.CopyBytes;
            Shifts+=w.Shifts; ShiftCells+=w.ShiftCells; Scans+=w.Scans; Samples+=w.Samples;
            Edits+=w.Edited; Structural+=w.Structural; Recovery+=w.Recovery;
            Trigger+=w.Triggered; Exact+=w.ExactSweeps;
            Peak=Math.Max(Peak,w.Sweeps); Div=Math.Max(Div,w.Divergence);
            SumDiv+=w.Divergence; Residual=Math.Max(Residual,w.PeakResidual);
        }
    }

    static void Time(int rotation)
    {
        using var proc=Process.GetCurrentProcess();
        using var costs=FileFor("cost","scene,mode,position,ms,cpuMs,medianUs,p95Us,maxUs,editUs,createUs,createB,stepB,sweeps,events,tests,hash");
        for(int j=0;j<Replay.All.Length;j++)
        for(int k=0;k<Modes.Length;k++)
        {
            var run=Replay.All[j];
            var mode=Modes[(j+k+rotation*2)%Modes.Length];
            var inputs=Enumerable.Range(0,run.Steps).Select(run.At).ToArray();
            long b=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
            var model=new Solve(run.Count,mode);
            double createUs=GetElapsedTime(t).TotalMicroseconds;
            long createB=GC.GetAllocatedBytesForCurrentThread()-b;
            var warm=new Solve(run.Count,mode);
            for(int i=0;i<500;i++) warm.Step(inputs[i]);
            double[] times=new double[run.Steps];
            double edits=0;
            long sweeps=0,events=0,tests=0;
            var cpu=proc.TotalProcessorTime;
            b=GC.GetAllocatedBytesForCurrentThread();
            t=GetTimestamp();
            for(int i=0;i<run.Steps;i++)
            {
                long begin=GetTimestamp();
                model.Step(inputs[i]);
                times[i]=GetElapsedTime(begin).TotalMicroseconds;
                if(model.W.Edited==1) edits+=times[i];
                sweeps+=model.W.Sweeps; events+=model.W.Events; tests+=model.W.Tests;
            }
            double ms=GetElapsedTime(t).TotalMilliseconds;
            long alloc=GC.GetAllocatedBytesForCurrentThread()-b;
            cpu=proc.TotalProcessorTime-cpu;
            Array.Sort(times);
            int mid=times.Length/2;
            costs.WriteLine($"{run.Name},{mode},{k},{ms},{cpu.TotalMilliseconds},{(times[mid-1]+times[mid])*.5},{times[(int)Math.Ceiling(.95*times.Length)-1]},{times[^1]},{edits},{createUs},{createB},{alloc},{sweeps},{events},{tests},{new Audit(model).Hash():X16}");
        }
        File.WriteAllText(Path.Combine(path,"runtime.txt"),$"runtime {Environment.Version} serverGC {GCSettings.IsServerGC} tiered {Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default"} PGO {Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default"} rotation {rotation}\n");
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        path=args[0];
        Directory.CreateDirectory(path);
        if(args[1]=="check") Diagnose();
        else Time(int.Parse(args[1]));
    }
}
