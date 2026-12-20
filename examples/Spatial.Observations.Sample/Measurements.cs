using System.Diagnostics;
using System.Runtime.CompilerServices;
using static Workshop;
using static Measures;

internal static partial class Measurements
{
    private static TextWriter csv = null!;
    private static double sink;
    private static object? root;

    // One operation is a whole batch or lifecycle. Keep inputs, delegates and console IO outside.
    private static void Time(string test, string path, int n, Func<double> run, int cap = 1000000)
    {
        // Avoid timing large batches after only seven calls. Give each call site at least 64.
        for (int i = 0; i < 64; i++) sink += run();
        int loops = 1;
        for (int i = 0; i < 7; i++)
        {
            long start = Stopwatch.GetTimestamp();
            for (int j = 0; j < loops; j++) sink += run();
            double ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (ms < 8) loops = Math.Min(cap, loops * (int)Math.Clamp(10 / Math.Max(.001, ms), 2, 32));
        }
        int reps = loops * 3;
        long before = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp();
        for (int j = 0; j < reps; j++) sink += run();
        double ns = Stopwatch.GetElapsedTime(t).TotalNanoseconds / reps;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        csv.WriteLine($"{test},{path},{n},{reps},{ns:F3},{ns/n:F4},{(double)bytes/reps:F2}");
    }

    public static void Run(string file)
    {
        using var output = File.CreateText(file);
        csv = output;
        csv.WriteLine("test,path,items,repetitions,ns_per_operation,ns_per_item,bytes_per_operation");
        long before = GC.GetAllocatedBytesForCurrentThread(), t = Stopwatch.GetTimestamp();
        var w = new Workshop();
        var p = Probe;
        double first = At(w.View, w.Air, Wind, p, 0, 0).Value.X;
        double ns = Stopwatch.GetElapsedTime(t).TotalNanoseconds;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        csv.WriteLine($"cold,workshop,1,1,{ns},{ns},{allocated}");
        Require(first == 4);
        Console.WriteLine($"{Environment.Version} server={System.Runtime.GCSettings.IsServerGC} " +
            $"sizes velocity={Unsafe.SizeOf<Reading<Vector3>>()} scalar={Unsafe.SizeOf<Reading<double>>()} " +
            $"category={Unsafe.SizeOf<Reading<Material>>()} AHFF={((Breeze)w.Air.Field).Flow.RawBackingBytes}");
        // Exercise actual discovery, batch and materialization before the smallest steady-state row.
        var warm = Points(1024, "uniform");
        var scratch = new Reading<Vector3>[1024];
        var timer = Stopwatch.StartNew();
        do
        {
            w.Air.Read(warm, scratch);
            sink += Demand(w, warm, "full") + Demand(w, warm, "lazy8");
            foreach (var x in warm) sink += At(w.View, w.Air, Wind, x, 0, 0).Value.X;
        } while (timer.ElapsedMilliseconds < 2000);
        var field = (Breeze)w.Air.Field;
        foreach (int n in new[] { 1, 16, 256, 1024, 10000, 100000 })
        {
            var points = Points(n, "uniform");
            var page = new Region<Vector3>(w.Air, Slice, 250, 1024);
            var lazy = new Tiles(w.Air, 64);
            var results = new Reading<Vector3>[n];
            var a = w.Air;
            var view = w.View;
            IField<Vector3> api = field;
            Time("wind","native",n,() => { double sum=0; foreach(var x in points) sum+=field.Read(x).Value.X; return sum; });
            Time("wind","public",n,() => { double sum=0; foreach(var x in points) sum+=api.Read(x).Value.X; return sum; });
            Time("wind","bound",n,() => { double sum=0; foreach(var x in points) sum+=a.Read(x).Value.X; return sum; });
            Time("wind","known",n,() => { double sum=0; foreach(var x in points) sum+=At(view,a,Wind,x,0,0,w.Building).Value.X; return sum; });
            Time("wind","discover",n,() => { double sum=0; foreach(var x in points) sum+=At(view,a,Wind,x,0,0).Value.X; return sum; });
            Time("wind","batch",n,() =>
            {
                a.Read(points, results);
                double sum=0;
                foreach(var x in results) sum+=x.Value.X;
                return sum;
            });
            Time("wind","prepared",n,() => { double sum=0; foreach(var x in points) sum+=page.Read(x).Value.X; return sum; });
            Time("wind","lazy64",n,() => { double sum=0; foreach(var x in points) sum+=lazy.Read(x).Value.X; return sum; });
            foreach (string mode in new[]{"direct","full"})
                Time("amortize",mode,n,() => Demand(w,points,mode));
        }
        Scalar(w.Temperature, (Layers)w.Temperature.Field, "layers");
        Scalar(w.Water, (Tank)w.Water.Field, "tank");
        Phases(new Workshop());
        using var diagnostics = File.CreateText(Path.ChangeExtension(file, "work.csv"));
        diagnostics.WriteLine("test,path,reads,evaluations,pageBuilds,hits,direct,discardedCells,structuralPubs,sourcePubs");
        foreach (string kind in new[]{"fixed","near","uniform","two","move","teleport","mixed","heldout"})
        {
            var points = Points(4096,kind);
            foreach (string mode in new[]{"direct","full","lazy8","lazy2","lazy1","bypass"})
            {
                double answer = Demand(w,points,mode,diagnostics,kind);
                Require(answer == Demand(w,points,"direct"));
                Time(kind,mode,points.Length,() => Demand(w,points,mode));
            }
        }
        foreach (string kind in new[]{"numeric","observer","remote","local","shared","batched","static"})
        foreach (string mode in new[]{"direct","rebuild","validate"})
        {
            Require(Churn(kind,mode,diagnostics) == Churn(kind,"direct"));
            Time(kind,mode,16,() => Churn(kind,mode));
        }
        Scale();
        Retention();
        Require(double.IsFinite(sink));
    }

    private static void Scalar<T>(Observation<double> a, T concrete, string name) where T : class, IField<double>
    {
        var points = Points(1000000,"near");
        IField<double> api = concrete;
        if (concrete is Layers layers)
            Time(name,"native",points.Length,() => { double sum=0; foreach(var x in points) sum+=layers.Read(x).Value; return sum; });
        if (concrete is Tank tank)
            Time(name,"native",points.Length,() => { double sum=0; foreach(var x in points) sum+=tank.Read(x).Value; return sum; });
        Time(name,"public",points.Length,() => { double sum=0; foreach(var x in points) sum+=api.Read(x).Value; return sum; });
        Time(name,"bound",points.Length,() => { double sum=0; foreach(var x in points) sum+=a.Read(x).Value; return sum; });
    }

    private static void Phases(Workshop w)
    {
        var v = w.View;
        var air = w.Air;
        var graph = new Openings();
        var hold = new Permissions(graph.Registry.Acquire(),graph.Left,Openings.Air);
        graph.Registry.Register(17, Slice);
        var remote = graph.Registry.Publish();
        var scratch = new Route[4];
        Time("phase","adjacency",1,() => hold.Valid(remote,scratch) ? 1 : 0);
        Time("phase","register8",1,() => new Workshop().View.Revision);
        Time("phase","query",1,() => v.Query(Probe.Bounds,stackalloc VolumeId[1],Wind.Channel));
        Time("phase","resolve",1,() => v.TryGet(w.Building,out var volume) && volume.TryGetChannel(Wind.Channel,out var key) ? key : 0);
        Time("phase","bind",1,() => (root=w.PublishWind((Breeze)air.Field,1,0)) == null ? 0 : 1);
        Time("phase","validate",1,() => (byte)air.Check(v,w.Air,Wind,0,0));
        Time("phase","prepare",1024,() => ((Region<Vector3>)(root=new Region<Vector3>(air,Slice,250,1024))).Count);
        var page = new Region<Vector3>(air,Slice,250,1024);
        Time("phase","publishAndRelease",1,() =>
        {
            Volatile.Write(ref root,page);
            var held=Volatile.Read(ref root);
            Volatile.Write(ref root,null);
            return held==page ? 1 : 0;
        });
        w.Edit(2);
        var changed=w.Registry.Publish();
        Time("phase","reject",1,() => (byte)air.Check(changed,w.Air,Wind,0,0));
    }
}
