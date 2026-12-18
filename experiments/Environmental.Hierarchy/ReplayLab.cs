using System.Diagnostics;
using System.Runtime;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

static partial class Lab
{
    static readonly Pathway[] Modes=Enum.GetValues<Pathway>();
    static readonly Case[] Cases=[..Case.All,new("reversal",4,1350,.1)];
    static Forcing Input(Case run,int i)=>run.Name=="reversal"?new Replay("reversal",run.Steps).At(i):run.Input(i);
    static Model Create(Case run,Pathway mode,bool audit=false)
    {
        var m=new Model(run,mode==Pathway.Tuned?Method.Tuned:Method.Previous,audit);
        if(mode is Pathway.Warm or Pathway.Cold) { m.Grid=new(run.Scale); m.Cold=mode==Pathway.Cold; }
        if(m.Backing>128*1024*1024) throw new InvalidDataException("Memory limit");
        return m;
    }

    static void Time(int rotation)
    {
        using var proc=Process.GetCurrentProcess();
        using var cost=Csv("cost","scene,mode,position,ms,cpuMs,pressureMs,medianUs,p95Us,maxUs,editUs,createUs,createB,stepB,iterations,tests,backing,hash");
        for(int j=0;j<Cases.Length;j++)
        for(int k=0;k<Modes.Length;k++)
        {
            var run=Cases[j];
            var mode=Modes[(k+j+rotation)%Modes.Length];
            var inputs=Enumerable.Range(0,run.Steps).Select(i=>Input(run,i)).ToArray();
            long b=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
            var m=Create(run,mode);
            double setup=Us(GetTimestamp()-t);
            long create=GC.GetAllocatedBytesForCurrentThread()-b;
            var warm=Create(run,mode);
            for(int i=0;i<Math.Min(500,run.Steps);i++) warm.Advance(inputs[i]);
            int iterations=0,tests=0;
            double edits=0;
            double[] times=new double[run.Steps];
            var cpu=proc.TotalProcessorTime;
            b=GC.GetAllocatedBytesForCurrentThread();
            t=GetTimestamp();
            for(int i=0;i<run.Steps;i++)
            {
                long begin=GetTimestamp();
                m.Advance(inputs[i]);
                times[i]=Us(GetTimestamp()-begin);
                if(inputs[i].Doors!=(i==0?0:inputs[i-1].Doors)) edits+=times[i];
                iterations+=m.Iterations; tests+=m.Tests;
            }
            double elapsed=Us(GetTimestamp()-t)/1000;
            long allocated=GC.GetAllocatedBytesForCurrentThread()-b;
            cpu=proc.TotalProcessorTime-cpu;
            Array.Sort(times);
            cost.WriteLine($"{run.Name},{mode},{k},{elapsed},{cpu.TotalMilliseconds},{Us(m.PressureTicks)/1000},{(times[times.Length/2-1]+times[times.Length/2])*.5},{times[(int)Math.Ceiling(.95*times.Length)-1]},{times[^1]},{edits},{setup},{create},{allocated},{iterations},{tests},{m.Backing},{m.Hash():X16}");
            Console.WriteLine($"{run.Name} {mode} {elapsed:F2} ms");
        }
        File.WriteAllText(Path.Combine(directory,"runtime.txt"),$"runtime {Environment.Version} serverGC {GCSettings.IsServerGC} tiered {Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default"} PGO {Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default"} rotation {rotation}\n");
    }

    static void Check()
    {
        using var summary=Csv("quality","scene,mode,steps,cells,dt,iterations,tests,peak,editIterations,div,meanDiv,gap,net,ledgerJ,ledgerM,maxK,maxMass,maxRate,cellK,cellMass,velocity,gradient,arrivalB,lowerB,reversal,delay,decades,ab,ba,energy,mass,peakUpper,minUpper,pass,hash");
        using var work=Csv("levels","scene,mode,scale,cells,payload,pressureB,rhsB,operatorB,maskB,sweeps,shifts,shiftCells,residualChecks,restrictions,prolongations,builds,buildUs,visits");
        using var stages=Csv("stages","scene,mode,initialGeometryUs,changes,geometryUs,initialHierarchyUs,rebuildUs,reuses,guardUs,mgInitUs,predictUs,pressureUs,editPressureUs,transportUs,coreUs,shiftUs");
        using var fields=Csv("fields","scene,tick,scale,x,y,p,u,v,temp,smoke,residual,delta,open");
        using var replay=Csv("history","scene,mode,tick,width,iterations,start,end,forward,back,upper,energy,mass");
        foreach(var run in Cases)
        {
            var rows=Modes.Select(m=>new Audit(Create(run,m,true))).ToArray();
            var div=new double[4];var high=new double[4];var low=new double[4];
            for(int i=0;i<run.Steps;i++)
            {
                var f=Input(run,i);
                for(int k=0;k<rows.Length;k++)
                {
                    var q=rows[k];var m=q.M;
                    try
                    {
                        m.Advance(f);
                        q.Observe(rows[0],i+1,f,f.Doors!=(i==0?0:Input(run,i-1).Doors));
                        div[k]+=m.Divergence;
                        high[k]=Math.Max(high[k],m.Flux.High/run.Dt);
                        low[k]=Math.Min(low[k],m.Flux.High/run.Dt);
                        if(k==2 && (run.Name=="original" && i is 349 or 350 or 499 or 550 or 700 or 1000 or 1799 ||
                            run.Name=="grid8" && i is 60 or 130 or 160 or 239 || run.Name=="reversal" && i is 300 or 700 or 820))
                            Slice(fields,m,rows[0].M,i+1);
                        if(run.Name is "original" or "reversal")
                            replay.WriteLine($"{run.Name},{Modes[k]},{i+1},{f.Width(0)},{m.Iterations},{m.Start:G8},{m.End:G8},{m.Flux.Forward/run.Dt:G8},{m.Flux.Back/run.Dt:G8},{m.Flux.High/run.Dt:G8},{q.Total.Energy:G10},{q.Total.Mass:G10}");
                    }
                    catch(Exception ex){throw new InvalidDataException($"{run.Name} {Modes[k]} {i}",ex);}
                }
            }
            for(int k=0;k<rows.Length;k++)
            {
                var q=rows[k];var m=q.M;var mode=Modes[k];
                summary.WriteLine($"{run.Name},{mode},{run.Steps},{run.Cells},{run.Dt},{q.Iter},{q.Tests},{q.Peak},{q.Edited},{q.Div},{div[k]/run.Steps},{m.Gap},{q.Net},{q.LedgerJ},{q.LedgerM},{q.MaxK},{q.MaxMass},{q.MaxRate},{q.CellK},{q.CellM},{q.MaxU},{q.MaxGradient},{q.Events[2]},{q.Events[3]},{q.Events[4]},{q.Delay(rows[0])},{q.Decades},{q.Total.Forward},{q.Total.Back},{q.Total.Energy},{q.Total.Mass},{high[k]},{low[k]},{q.Pass(rows[0])},{m.Hash():X16}");
                stages.WriteLine($"{run.Name},{mode},{Us(m.InitialGeometry)},{m.Changes},{Us(m.Geometry)},{Us(m.Build)},{Us(m.Rebuild)},{m.Reuses},{Us(m.Reuse)},{Us(m.Init)},{Us(m.PredictTime)},{Us(m.PressureTicks)},{Us(m.EditedPressure)},{Us(m.Transport)},{Us(m.CoreTicks)},{Us(m.ShiftTicks)}");
                for(var l=m.Grid;l!=null;l=l.Coarse)
                    work.WriteLine($"{run.Name},{mode},{l.S},{l.Cells},{l.Bytes},{8*l.P.Length},{8*l.B.Length},{40*l.Cells},{8*(l.Area.Length+l.Rooms)},{l.Sweeps},{l.Shifts},{l.ShiftCells},{l.Residuals},{l.Restrictions},{l.Prolongations},{l.Builds},{Us(l.BuildTicks)},{l.Visits}");
                Console.WriteLine($"{run.Name} {mode} {q.Iter}, quality {q.Pass(rows[0])}");
            }
        }
    }

    static void Slice(StreamWriter output,Model m,Model reference,int tick)
    {
        for(var l=m.Grid;l!=null;l=l.Coarse)
        {
            int z=l.S-1;
            for(int y=0;y<l.Y;y++)
            for(int x=0;x<l.X;x++)
            {
                int i=l.At(x,y,z);
                bool fine=l==m.Grid;
                var a=m.a;
                double u=fine?(a.U[i]+a.U[i-1])*.5:0,v=fine?(a.V[i]+a.V[i-a.Row])*.5:0;
                double d=fine?a.U[i]-reference.a.U[i]:0;
                double p=(l.P[i]-l.P[l.At(x/l.N*l.N,0,0)])*(fine?1.2/l.S/m.Run.Dt:1);
                output.WriteLine($"{m.Run.Name},{tick},{l.S},{x},{y},{p:G6},{u:G6},{v:G6},{(fine?a.T[i]:0):G6},{(fine?a.M[i]:0):G6},{l.Signed(x,y,z):G6},{d:G6},{l.Aperture(0,y,z)}");
            }
        }
    }
}
