using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using static System.Diagnostics.Stopwatch;
namespace IslandLab;

static class Run
{
    public static Scene Case(string id)
    {
        Scene a=new(id,Moist:true,Rain:true);
        return id switch
        {
            "A"=>a,"B"=>a with {Layers=12},"C"=>a with {Ceiling=3600,Layers=12},
            "D"=>a with {Ceiling=3600,Layers=24},"E"=>a with {Ceiling=6000,Layers=20},
            "Drag"=>a with {Ceiling=3600,Layers=12,Sponge=true},
            "Terrain"=>a with {Layers=12,Resample=true},"Exchange"=>a with {Layers=12,Spread=true},
            "Sky"=>a with {Offset=Scalar.Balanced},
            "Dry"=>a with {Moist=false,Rain=false},"DryFlat"=>new(id,"flat"),
            "Flat"=>a with {Land="flat"},"FlatB"=>a with {Land="flat",Layers=12},
            "Coast"=>new(id,"coast"),"CoastB"=>new(id,"coast",Layers:12),
            "Warm"=>new(id,"coast",Sun:false,Contrast:2),"Cool"=>new(id,"coast",Sun:false,Contrast:-2),
            "Positive"=>new(id,"coast",Sun:false,Contrast:2),"Negative"=>new(id,"coast",Sun:false,Contrast:-2),
            "NoLift"=>a with {Lift=false},"NoRain"=>a with {Rain=false},
            "RH60"=>a with {RH=.6},"RH90"=>a with {RH=.9},
            "Short"=>a with {Dt=6},"Fine"=>a with {N=48},
            _=>throw new ArgumentException(id)
        };
    }
    static string PathOf(string id,int h)=>$"artifacts/ed1a/{id}/{h}.bin";
    static void Save(Atmosphere a,int h)
    {
        using var file=File.Create(PathOf(a.S.Name,h));
        using var w=new BinaryWriter(file);
        w.Write(a.Steps);w.Write(a.Solves);
        double[] info=[a.Time,a.Solar,a.Reflected,a.Loss,a.Sensible,a.Evaporated,a.Condensed,a.Recycled,
            a.Deposited,a.MaxSpeed,a.WorstResidual,a.MaxCfl,a.MaxEnergyError,a.MaxWaterError,a.Shortest,
            a.DragImpulse,a.DragEnergy];
        foreach(double x in info)w.Write(x);
        foreach(var x in Checks.Fields(a))file.Write(MemoryMarshal.AsBytes(x.AsSpan()));
        file.Write(MemoryMarshal.AsBytes(a.Trace!.Surface.AsSpan()));
        file.Write(MemoryMarshal.AsBytes(a.Trace.Air.AsSpan()));
    }
    public static void Load(Atmosphere a,int h)
    {
        using var file=File.OpenRead(PathOf(a.S.Name,h));
        using var r=new BinaryReader(file);
        a.Steps=r.ReadInt64();a.Solves=r.ReadInt64();
        double D()=>r.ReadDouble();
        a.Time=D();a.Solar=D();a.Reflected=D();a.Loss=D();a.Sensible=D();a.Evaporated=D();a.Condensed=D();
        a.Recycled=D();a.Deposited=D();a.MaxSpeed=D();a.WorstResidual=D();a.MaxCfl=D();a.MaxEnergyError=D();
        a.MaxWaterError=D();a.Shortest=D();a.DragImpulse=D();a.DragEnergy=D();
        foreach(var x in Checks.Fields(a))file.ReadExactly(MemoryMarshal.AsBytes(x.AsSpan()));
        if(a.Trace is {} t)
        {
            file.ReadExactly(MemoryMarshal.AsBytes(t.Surface.AsSpan()));
            file.ReadExactly(MemoryMarshal.AsBytes(t.Air.AsSpan()));
        }
        Checks.Need(a.Time==h*3600,"checkpoint time");
    }
    public static void Series(string id,int hours,string dir)
    {
        long begin=GetTimestamp();
        var s=Case(id);
        Directory.CreateDirectory($"artifacts/ed1a/{id}");
        var a=new Atmosphere(s);
        Checks.Need(a.FactorBytes==8L*(s.Area-1)*(s.N+1),"factor");
        double init=GetElapsedTime(begin).TotalSeconds;
        File.WriteAllText($"{dir}/{id}.json",JsonSerializer.Serialize(new{s,a.Active,a.Bottom,a.Type,a.StateBytes,
            a.ScratchBytes,a.MeshBytes,a.FactorBytes,a.FactorTicks,init,frequency=Frequency}));
        using var log=new StreamWriter($"{dir}/{id}.csv"){AutoFlush=true};
        var history=File.ReadAllLines("docs/evidence/ed.1a/baseline.csv");
        log.WriteLine("hour,steps,solves,minDt,wallMs,thermal,momentum,pressure,substitution,continuity,transport,water,evaporation,audit,adjustCalls,bisections,cloudy,saturated,condensing,recycling,falling,cfl,continuityMax,energyRatio,waterRatio,peakSpeed,blocked,dragImpulse,dragEnergy,alloc,recordMs");
        for(int h=0;h<=hours;h++)
        {
            var t=a.Trace=new Stats(s);
            long prior=a.Steps;
            a.ThermalTicks=a.MomentumTicks=a.PressureTicks=a.SubTicks=a.BoundaryTicks=a.TransportTicks=
                a.MoistureTicks=a.EvapTicks=a.AuditTicks=0;
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            long start=GetTimestamp();
            a.Advance(h*3600d);
            double wall=GetElapsedTime(start).TotalMilliseconds;
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            if(id=="A" && h<=72) Checks.Need(Checks.Fingerprint(a)==history[h+1].Split(',')[1],"baseline "+h);
            Checks.Need(a.Blocked()==0 && (s.Lift || a.MaxSpeed<1e-7),"solid or lift");
            start=GetTimestamp();
            Save(a,h);
            double ms=GetElapsedTime(start).TotalMilliseconds;
            log.WriteLine($"{h},{a.Steps},{a.Solves},{a.Shortest},{wall},{a.ThermalTicks},{a.MomentumTicks},{a.PressureTicks},{a.SubTicks},{a.BoundaryTicks},{a.TransportTicks},{a.MoistureTicks},{a.EvapTicks},{a.AuditTicks},{(s.Moist?(a.Steps-prior)*a.Active:0)},{t.Bisections},{t.Cloudy},{t.Saturated},{t.Positive},{t.Negative},{t.Falling},{a.MaxCfl},{a.WorstResidual},{a.MaxEnergyError},{a.MaxWaterError},{a.MaxSpeed},{a.MaxLeak},{a.DragImpulse},{a.DragEnergy},{bytes},{ms}");
            if(h%24==0 || h==hours)Console.WriteLine($"{id} {h}h {GetElapsedTime(begin).TotalSeconds:F2}s speed {a.MaxSpeed:F4} rain {a.Deposited:F4} energy {a.Balance().DeltaJ:F1}");
            Checks.Need(GetElapsedTime(begin).TotalSeconds<899 && GC.GetTotalMemory(false)<2L<<30,"resource ceiling");
        }
    }
}
