using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using static System.Diagnostics.Stopwatch;

namespace Rooms;

static class Program
{
    static readonly string[] Modes=["whole","split","mixed","layers","floor"];
    const double HeatCapacity=15*1206;
    static int checks;
    static string path="";
    static void Require(bool ok,string what)
    {
        if(!ok) throw new InvalidDataException(what);
        checks++;
    }

    static StreamWriter Table(string name,string columns)
    {
        var file=new StreamWriter(Path.Combine(path,name+".csv"));
        file.WriteLine(columns);
        return file;
    }

    static Pair Create(string mode,double dt,bool mirror=false)=>mode switch
    {
        "whole" or "split"=>new Resolved(mode=="split",dt,mirror),
        _=>new Simple(mode,dt,mirror)
    };

    static int Width(int sec)=>sec switch { <35=>0,<55=>2,<70=>1,<100=>0,_=>2 };
    static Exchange Advance(Pair pair,int sec)=>pair.Step(Width(sec),sec is >=5 and <85?1200:0,sec is >=20 and <30?1:0);
    readonly record struct Record(State S,Exchange E,ulong Fields);
    static Record[] Replay(string mode,bool mirror,int hz,StreamWriter trace,StreamWriter stats,StreamWriter? section=null)
    {
        double dt=1.0/hz;
        Pair pair=Create(mode,dt,mirror);
        Record[] result=new Record[180*hz];
        Exchange cumulative=default,interval=default;
        int arrival=0,lower=0,iterations=0,worst=0;
        long bytes=0;
        double divergence=0,maxNet=0,heatError=0,massError=0;
        for(int i=0;i<result.Length;i++)
        {
            int sec=i/hz;
            Exchange e=Advance(pair,sec);
            State s=pair.Read();
            bool capture=(i+1)%hz==0 && (sec+1) is 35 or 45 or 55 or 65 or 70 or 85 or 100 or 110 or 140 or 180;
            ulong signature=pair is Resolved r?r.Fields(capture?section:null,sec+1):0;
            result[i]=new(s,e,signature);
            double time=(i+1)*dt;
            double supply=1200*Math.Clamp(time-5,0,80),smoke=Math.Clamp(time-20,0,10);
            if(sec<5) Require(s.Speed==0 && s.A==0 && s.B==0,"initial equilibrium");
            if(Width(sec)==0) Require(e.Equals(default(Exchange)),"closed");
            cumulative.Accumulate(e);
            interval.Accumulate(e);
            double errH=Math.Max(Math.Abs((s.A+s.B)*HeatCapacity-supply),
                Math.Abs(s.B*HeatCapacity-(mirror?supply:0)-cumulative.Energy));
            double errM=Math.Max(Math.Abs(s.MassA+s.MassB-smoke),Math.Abs(s.MassB-(mirror?smoke:0)-cumulative.Mass));
            heatError=Math.Max(heatError,errH);
            massError=Math.Max(massError,errM);
            Require(errH<=1e-8*Math.Max(1,supply),"heat ledger");
            Require(errM<=1e-8*Math.Max(1,smoke),"tracer ledger");
            maxNet=Math.Max(maxNet,Math.Abs(e.Forward-e.Back)*hz);
            Require(maxNet<=1e-6,"volume");
            if(arrival==0 && (mirror?s.MassA:s.MassB)>=.1) arrival=i+1;
            if(!mirror && lower==0 && s.LowB>=.1) lower=i+1;
            iterations+=pair.Sweeps;
            worst=Math.Max(worst,pair.Sweeps);
            bytes+=pair.Bytes;
            divergence=Math.Max(divergence,pair.Divergence);
            if((i+1)%hz==0)
            {
                trace.WriteLine($"{mode},{mirror},{hz},{sec+1},{Width(sec)*.5},{s.A},{s.B},{s.ContrastA},{s.ContrastB},{s.MassA},{s.MassB},{s.LowB},{s.Speed},{s.PressureSpan},{interval.Forward},{interval.Back},{interval.High},{interval.Low},{interval.HeatAB},{interval.HeatBA},{interval.Conduct},{interval.SmokeAB},{interval.SmokeBA},{cumulative.Forward},{cumulative.Energy},{iterations},{bytes}");
                interval=default;
                iterations=0;
                bytes=0;
            }
        }
        stats.WriteLine($"{mode},{mirror},{hz},{arrival*dt},{(mirror?double.NaN:lower*dt)},{maxNet},{divergence},{worst},{heatError},{massError},{pair.Payload}");
        return result;
    }

    static void Compare(Record[] control,Record[] test,bool mirror,StreamWriter file)
    {
        double q=0,k=0,m=0;
        for(int i=0;i<control.Length;i++)
        {
            var (a,x,signature)=control[i];
            var (b,y,other)=test[i];
            Require(signature==other,"different cell signature");
            q=Math.Max(q,10*Math.Max(Math.Abs(x.Forward-y.Forward),Math.Abs(x.Back-y.Back)));
            k=Math.Max(k,Math.Max(Math.Max(Math.Abs(a.A-b.A),Math.Abs(a.B-b.B)),
                Math.Max(Math.Abs(a.ContrastA-b.ContrastA),Math.Abs(a.ContrastB-b.ContrastB))));
            m=Math.Max(m,Math.Max(Math.Abs(a.MassB-b.MassB),Math.Abs(a.LowB-b.LowB)));
        }
        file.WriteLine($"{mirror},{q},{k},{m}");
        Require(q<=1e-5 && k<=1e-4 && m<=1e-4,"partition");
        foreach(bool low in new[]{false,true})
        {
            if(mirror && low) continue;
            int Arrival(Record[] data)=>Array.FindIndex(data,r=>(low?r.S.LowB:mirror?r.S.MassA:r.S.MassB)>=.1);
            Require(Math.Abs(Arrival(control)-Arrival(test))<=1,"arrival");
        }
    }

    static void Diagnose()
    {
        using var trace=Table("history","mode,mirror,hz,second,width,A,B,contrastA,contrastB,massA,massB,lowB,peakOrBranchSpeed,pressureSpanPa,AB,BA,high,low,heatAB,heatBA,conduct,massAB,massBA,totalAB,totalNetHeat,sweeps,boundaryBytes");
        using var stats=Table("checks","mode,mirror,hz,firstReceiver,firstLowB,netRate,divergence,worstSweeps,heatErrorJ,massError,arrayPayloadB");
        using var comparison=Table("partition","mirror,maxRateError,maxKError,maxMassError");
        using var map=Table("section","second,x,y,K,mass,u,v");
        Record[]? forward=null;
        foreach(bool mirror in new[]{false,true})
        {
            var primary=Replay("whole",mirror,10,trace,stats,mirror?null:map);
            if(!mirror) forward=primary;
            else for(int i=0;i<primary.Length;i++)
            {
                var other=forward![i];
                Require(Math.Abs(other.S.MassB-primary[i].S.MassA)<1e-4 &&
                    Math.Abs(other.S.B-primary[i].S.A)<1e-4 &&
                    Math.Abs(other.E.High+primary[i].E.High)<1e-6,"mirror");
            }
            var partition=Replay("split",mirror,10,trace,stats);
            Compare(primary,partition,mirror,comparison);
            foreach(string mode in Modes.Skip(2)) Replay(mode,mirror,10,trace,stats);
        }
        Replay("whole",false,20,trace,stats);

        using var aperture=Table("aperture","pitch,time,forward,back,energy,divergence,sweeps");
        foreach(int scale in new[]{4,8})
        {
            var test=new Resolved(false,.025,false,scale,4);
            Exchange total=default;
            for(int i=0;i<80;i++)
            {
                total.Accumulate(test.Step(2,0,0));
                State state=test.Read();
                Require(Math.Abs(total.Forward-total.Back)<1e-6 && Math.Abs(state.B*HeatCapacity-total.Energy)<1e-4,"aperture ledger");
                aperture.WriteLine($"{1.0/scale},{(i+1)*.025},{total.Forward},{total.Back},{total.Energy},{test.Divergence},{test.Sweeps}");
            }
        }
        foreach(bool split in new[]{false,true})
        {
            var cold=new Resolved(split,.1);
            foreach(int width in new[]{0,2,1,0,2})
            {
                var e=cold.Step(width,0,0);
                Require(e.Equals(default(Exchange)) && cold.Read().Speed==0,"equal opening");
            }
        }
        Console.WriteLine($"Diagnostic assertions {checks}");
    }

    static void Measure(int order)
    {
        using var summary=Table("cost","mode,createUs,createB,elapsedMs,cpuMs,stepB,medianUs,p95Us,maxUs,firstUs,editsUs,sweeps,interfaceB,endMassB");
        using var times=Table("updates","mode,step,us,sweeps,bytes");
        using var proc=Process.GetCurrentProcess();
        for(int j=0;j<Modes.Length;j++)
        {
            string mode=Modes[(j+order)%Modes.Length];
            long b=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
            Pair pair=Create(mode,.1);
            double init=GetElapsedTime(t).TotalMicroseconds;
            long alloc=GC.GetAllocatedBytesForCurrentThread()-b;
            var warm=Create(mode,.1);
            for(int i=0;i<500;i++) Advance(warm,i/10);
            double[] us=new double[1800];
            int[] sweeps=new int[1800];
            long[] bytes=new long[1800];
            TimeSpan cpu=proc.TotalProcessorTime;
            b=GC.GetAllocatedBytesForCurrentThread();
            t=GetTimestamp();
            for(int i=0;i<us.Length;i++)
            {
                long start=GetTimestamp();
                Advance(pair,i/10);
                us[i]=GetElapsedTime(start).TotalMicroseconds;
                sweeps[i]=pair.Sweeps;
                bytes[i]=pair.Bytes;
            }
            double elapsed=GetElapsedTime(t).TotalMilliseconds;
            long step=GC.GetAllocatedBytesForCurrentThread()-b;
            cpu=proc.TotalProcessorTime-cpu;
            for(int i=0;i<us.Length;i++) times.WriteLine($"{mode},{i},{us[i]},{sweeps[i]},{bytes[i]}");
            double edits=us[350]+us[550]+us[700]+us[1000],first=us[0];
            Array.Sort(us);
            summary.WriteLine($"{mode},{init},{alloc},{elapsed},{cpu.TotalMilliseconds},{step},{(us[899]+us[900])*.5},{us[1709]},{us[^1]},{first},{edits},{sweeps.Sum()},{bytes.Sum()},{pair.Read().MassB}");
        }
        File.WriteAllText(Path.Combine(path,"runtime.txt"),$"runtime {Environment.Version} serverGC {GCSettings.IsServerGC} tiered {Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default"} PGO {Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default"} rotation {order}\n");
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        if(args.Length!=2) throw new ArgumentException("Rooms <directory> <check|0|1|2>");
        path=args[0];
        Directory.CreateDirectory(path);
        if(args[1]=="check") Diagnose();
        else Measure(int.Parse(args[1]));
    }
}
