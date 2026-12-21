using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;
using Boundary;
using N=Spatial.Next;
using static System.Diagnostics.Stopwatch;

static class Program
{
    static void Main(string[] args)
    {
        long bytes=GC.GetTotalAllocatedBytes(true);
        long start=GetTimestamp();
        var names=Assembly.GetExecutingAssembly().GetReferencedAssemblies().Where(a=>!a.Name!.StartsWith("System")).ToArray();
        var loaded=names.Select(Assembly.Load).ToArray();
        double load=GetElapsedTime(start).TotalMilliseconds;
        start=GetTimestamp();
        ulong answer=Driver.First();
        double first=GetElapsedTime(start).TotalMilliseconds;
        long allocated=GC.GetTotalAllocatedBytes(true)-bytes;
        Console.WriteLine($"cold {load:F4} ms load, {first:F4} ms use, {allocated} B, answer {answer}");
        foreach(var lib in loaded) Console.WriteLine($"module {lib.GetName().Name} {lib.GetExportedTypes().Length} public");
        Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, {RuntimeInformation.ProcessArchitecture}, {Environment.ProcessorCount} logical, serverGC={GCSettings.IsServerGC}, latency={GCSettings.LatencyMode}");
        foreach(string prefix in new[]{"DOTNET_","COMPlus_"})
            foreach(string key in new[]{"TieredCompilation","TieredPGO","ReadyToRun","JitDisasm","TC_QuickJitForLoops"})
                Console.WriteLine($"{prefix+key}={Environment.GetEnvironmentVariable(prefix+key)??"default"}");
        Driver.Run(args);
    }
}

static class Driver
{
    static ulong sink;
    static readonly List<(string Name,int Count,Func<ulong> Work)> cases=new();
    public static ulong First()
    {
        var core=new SpatialLab.OccupancyWorld(new(5,5,5,5));
        var next=new N.OccupancyWorld();
        var p=new P3(-16000,0,0);
        core.StageCell(Hot.ConvertCore(p),true);
        next.Set(Hot.Convert(p),N.PointOccupancy.Occupied);
        return Hot.Consume(Hot.Get(next.Publish(),new(-16,0,0)))+
            Hot.Consume(Hot.Points(core.Publish(),new(-16,0,0)));
    }
    static void Add(string name,Scene s,Func<Scene,int,ulong> op,int n=4096)
    {
        cases.Add((name,n,()=>Scan(s,op,n)));
    }
    static ulong Scan(Scene s,Func<Scene,int,ulong> op,int n)
    {
        ulong sum=0;
        for(int i=0;i<n;i++)sum+=op(s,s.Tape[i]);
        return sum;
    }

    public static void Run(string[] args)
    {
        string variant=args[0];
        bool extended=variant=="A";
        var scenes=new List<Scene>();
        Scene Data(string name,long shift=0,long extent=128,int extra=0,int pitch=1000,bool shuffle=false)
        {
            long alloc=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
            var s=new Scene(shift,extent,extra,pitch,shuffle);
            double setup=GetElapsedTime(start).TotalMilliseconds;
            long bytes=GC.GetAllocatedBytesForCurrentThread()-alloc;
            s.Verify();
            var m=s.View.Measure();
            Console.WriteLine($"fixture {name} setupMs={setup:F3} buildB={bytes} regions={m.Regions} directory={m.DirectoryBytes} payload={m.Payload} gaps={m.Coverage} groups={s.Expected.Length}");
            scenes.Add(s);
            return s;
        }
        var main=Data("near");
        var random=Data("shuffle",shuffle:true);
        Scene.Check(Hot.Identity(main,100000)==Hot.Copy(main,100000) && Hot.Copy(main,100000)==Hot.Shared(main,100000));
        Scene.Check(Hot.StaticCalls(main,256)==(ulong)main.Millimetres.Sum(q=>(q.X>>4)*31+(q.Y>>4)*7+(q.Z>>4)));
        var owner=new N.OccupancyWorld();
        N.GridPoint startPoint=new(-17,-1,15);
        owner.Set(startPoint,N.PointOccupancy.Nonresident);
        var missing=owner.Publish();
        var unknown=Hot.Get(missing,startPoint);
        Scene.Check(unknown==Hot.Points(missing,startPoint) && unknown.Gaps==1);
        bool rejected=false;
        try{Hot.Consume(unknown);}catch(InvalidDataException){rejected=true;}
        Scene.Check(rejected);
        owner.Set(startPoint,N.PointOccupancy.Occupied);
        var known=owner.Publish();
        Scene.Check(known!=missing && Hot.Get(missing,startPoint)==unknown && Hot.Get(known,startPoint).Bits==1);

        foreach(var (name,op) in new (string,Func<Scene,int,ulong>)[]{
            ("Key",Hot.StaticCalls),("NativeValue",Hot.Identity),("Copy",Hot.Copy),("Shared",Hot.Shared)})
            cases.Add((name,100000,()=>op(main,100000)));
        Add("Native",main,Hot.Native);
        Add("Shuffle",random,Hot.Native);
        Add("Rebuild",main,Hot.Rebuild);
        Add("Checked",main,Hot.Checked);
        Add("Core",main,Hot.CorePoints,256);
        Add("CoreChecked",main,Hot.CoreChecked,256);
        Add("Offset",main,Hot.Offset);
        Add("Reorder",main,Hot.Roundtrip);
        Add("Prepared",main,Hot.Cached);
        if(extended)
        {
            Add("NextPoints",main,Hot.NextPoints,256);
            Add("Native256",main,Hot.Native,256);
            Add("Converted",main,Hot.Decode);
            Add("PreScale",main,Hot.ViaScale);
            Add("PerPoint",main,Hot.PerPoint);
            Add("HalfPitch",Data("half",pitch:500),Hot.ViaScale);
            Add("Extent1",main,Hot.Bounded);
            Add("Extent1024",Data("wide",extent:128*1024),Hot.Bounded);
            Add("Resident",Data("more",extra:4096),Hot.Bounded);
            Add("RemotePlus",Data("plus",1L<<40,1L<<42),Hot.Bounded);
            Add("RemoteMinus",Data("minus",-(1L<<40),1L<<42),Hot.Bounded);
            Add("Limit",Data("limit",N.GridPoint.Limit-32,N.GridPoint.Limit),Hot.Bounded);
            Add("LimitMinus",Data("limitMinus",-N.GridPoint.Limit+32,N.GridPoint.Limit),Hot.Bounded);
            Add("OffsetFar",Data("edge",1L<<40,1L<<42),Hot.Offset);
            Add("Ref",main,(s,j)=>Order.Reference(s.Encoded[j].Bits));
            Add("Lookup",main,(s,j)=>Order.Lookup(s.Encoded[j].Bits));
            Add("Swap",main,(s,j)=>Order.Linear(s.Encoded[j].Bits));
            Add("MM256",main,(s,j)=>(ulong)Ops.Millimetres(s.Millimetres[j].X));
            var ratio=new Scale(1000,256000);
            Add("Wide256",main,(s,j)=>(ulong)ratio.Exact(s.Millimetres[j].X));
            cases.Add(("Prepare",256,()=>{main.Refresh();return main.Prepared[0].Bits;}));
            cases.Add(("PreparedAll",4096,()=>{
                main.Refresh();
                return Scan(main,Hot.Cached,4096);
            }));
            var edit=Data("edit");
            var first=edit.Native[0];
            bool occupied=edit.View.GetCell(first)==N.PointOccupancy.Occupied;
            var next=edit.Writer;
            var cache=(Word[])edit.Prepared.Clone();
            ulong Toggle(bool enabled)
            {
                next.Set(first,enabled?N.PointOccupancy.Occupied:N.PointOccupancy.Empty);
                var published=next.Publish();
                cache[0]=Hot.Get(published,first);
                ulong sum=0;
                foreach(var j in edit.Tape)sum+=Hot.Consume(cache[j]);
                return sum;
            }
            cases.Add(("TwoEdits",8192,()=>Toggle(!occupied)+Toggle(occupied)));
        }
        ulong Result(string name)=>cases.Single(x=>x.Name==name).Work();
        foreach(var name in new[]{"Shuffle","Rebuild","Checked","Reorder","Prepared"})
            Scene.Check(Result(name)==Result("Native"));
        Scene.Check(Result("Core")==Result("CoreChecked") && 16*Result("Core")==Result("Native"));
        if(extended)
        {
            foreach(var name in new[]{"Converted","PreScale","PerPoint","HalfPitch","Extent1","Extent1024","Resident","RemotePlus","RemoteMinus","Limit","LimitMinus","PreparedAll","Ref","Lookup","Swap"})
                Scene.Check(Result(name)==Result("Native"));
            Scene.Check(Result("MM256")==Result("Wide256") && Result("NextPoints")==Result("Core") &&
                Result("Offset")==Result("OffsetFar") && Result("Native256")==Result("Core"));
            ulong baseline=Result("Native");
            Scene.Check(Result("TwoEdits")==baseline*2+((main.Expected[0].Bits&1)==0?16UL:unchecked(0UL-16)));
        }
        foreach(var row in cases)Console.WriteLine($"verified {row.Name} {row.Work()}");
        if(args.Length<2)return;
        if(args[1]=="jit")
        {
            for(int i=0;i<250;i++)
                foreach(var row in cases.Take(10))sink+=row.Work();
            Console.WriteLine(sink);
            return;
        }
        TimeRows(args[1],int.Parse(args[2]));
        GC.KeepAlive(scenes);
    }

    static void TimeRows(string file,int worker)
    {
        var campaign=Stopwatch.StartNew();
        using var csv=new StreamWriter(file){AutoFlush=true};
        using var process=Process.GetCurrentProcess();
        csv.WriteLine("op,count,rep,batches,ms,nsPerOp,threadB,totalB,cpuMs,workingB,peakB,check");
        if(worker==2)cases.Reverse(0,13);
        if(worker==3){cases.AddRange(cases.Take(5).ToArray());cases.RemoveRange(0,5);}
        // Interleave paths to exercise tiering before row calibration, including late rows.
        for(int round=0;round<4;round++)
            foreach(var row in cases)
            {
                long begin=GetTimestamp();
                do { sink^=row.Work(); } while(GetElapsedTime(begin).TotalMilliseconds<12);
            }
        foreach(var row in cases)
        {
            var work=row.Work;
            ulong expected=work();
            double Batch(int times,int rep)
            {
                ulong sum=0;
                var cpu=process.TotalProcessorTime;
                var total=GC.GetTotalAllocatedBytes(true);
                long before=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
                for(int i=0;i<times;i++)sum+=work();
                double elapsed=GetElapsedTime(t).TotalMilliseconds;
                long alloc=GC.GetAllocatedBytesForCurrentThread()-before;
                total=GC.GetTotalAllocatedBytes(true)-total;
                double cpuMs=(process.TotalProcessorTime-cpu).TotalMilliseconds;
                sink^=sum;
                Scene.Check(sum==expected*(ulong)times);
                process.Refresh();
                Scene.Check(campaign.Elapsed.TotalSeconds<180 && process.PeakWorkingSet64<2L<<30);
                if(rep>0)csv.WriteLine($"{row.Name},{row.Count},{rep},{times},{elapsed},{elapsed*1e6/times/row.Count},{alloc},{total},{cpuMs},{process.WorkingSet64},{process.PeakWorkingSet64},{expected}");
                return elapsed;
            }
            int n=1;
            while(Batch(n,0)<8 && n<65536)n*=2;
            Batch(n*2,0);
            double ms=Batch(n,0);
            int loops=Math.Clamp((int)Math.Ceiling(n*32/Math.Max(.01,ms)),1,262144);
            for(int sample=1;sample<=3;sample++)Batch(loops,sample);
        }
        Console.WriteLine($"wall {campaign.Elapsed.TotalSeconds:F3}, sink {sink}");
    }
}
