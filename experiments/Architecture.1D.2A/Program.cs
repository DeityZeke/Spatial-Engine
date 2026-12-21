using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.Loader;
using System.Security.Cryptography;
using static System.Diagnostics.Stopwatch;

sealed class Program
{
    sealed record Job(string Id,string Lane,Func<long> Run)
    {
        internal int Loops=1;
        internal long Answer;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static long Retain(Func<bool,Dictionary<string,Func<long>>> build)
    {
        long before=GC.GetTotalMemory(true);
        var hold=Enumerable.Range(0,8).Select(_=>build(false)).ToArray();
        long delta=GC.GetTotalMemory(true)-before;
        GC.KeepAlive(hold);
        return delta/hold.Length;
    }

    static void Main(string[] args)
    {
        int worker=int.Parse(args[0]);
        bool audit=worker==0;
        var clock=StartNew();
        using var process=Process.GetCurrentProcess();
        Console.WriteLine($"Worker {worker} {Environment.Version} clock {Frequency} server {GCSettings.IsServerGC} {GCSettings.LatencyMode} heap {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
        var jobs=new List<Job>();
        foreach(string lane in worker%2==0?new[]{"A","B"}:new[]{"B","A"})
        {
            var folder=Path.GetFullPath(args[1]+"/"+lane);
            long start=GetTimestamp(),init=GC.GetAllocatedBytesForCurrentThread();
            var context=new AssemblyLoadContext(lane);
            foreach(string lib in new[]{"Core","Core.Next","Thermal","Smoke"})
                context.LoadFromAssemblyPath(Path.Combine(folder,"Spatial."+lib+".dll"));
            var host=context.LoadFromAssemblyPath(Path.Combine(folder,"Spatial.Benchmarks.dll"));
            var build=host.GetType("Work")!.GetMethod("Build")!.CreateDelegate<Func<bool,Dictionary<string,Func<long>>>>();
            long ready=GetTimestamp();
            var cases=build(audit);
            long end=GetTimestamp(),allocated=GC.GetAllocatedBytesForCurrentThread()-init;
            Console.WriteLine($"{lane} load {ready-start} setup {end-ready} ticks alloc {allocated}");
            foreach(var a in context.Assemblies)
            {
                string outputFile=a.Location;
                if(Path.GetDirectoryName(outputFile)!=folder)throw new Exception(outputFile);
                Console.WriteLine($"{lane} {a.GetName().Name} {new FileInfo(outputFile).Length} {Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(outputFile)))}");
            }
            if(audit)
            {
                foreach(var item in cases)Console.WriteLine($"{item.Key} {item.Value()}");
                // Retain a separate root set. Collections occur in diagnostic processes only.
                Console.WriteLine($"Held fixture bytes per set {Retain(build)}");
            }
            foreach(var item in cases)jobs.Add(new(item.Key,lane,item.Value));
        }
        if(audit)return;
        // Supplemental diagnostic after large between-process shifts in the
        // ordinary matrix. Preserve fixtures but narrow the timed call mix.
        if(args.Length==4 && args[3]=="focus")
        {
            jobs.RemoveAll(j=>j.Id is not ("Next.late" or "Next.empty" or "Next.axis" or "Next.gap"
                or "Core.late" or "Core.axis" or "Core.gap" or "Step.axis" or "Quarter.64"));
            if(jobs.Count!=18)throw new InvalidOperationException("focus");
            Console.WriteLine("Focused nine-case diagnostic");
        }
        var groups=jobs.GroupBy(j=>j.Id).ToArray();
        if(worker>=3)groups=[..groups.Skip(groups.Length/3),..groups.Take(groups.Length/3)];
        if(worker%2==0)Array.Reverse(groups);
        var tape=groups.SelectMany(g=>g).ToArray();
        using var output=new StreamWriter(args[2]);
        output.WriteLine("worker,id,lane,rep,part,n,ticks,bytes,answer,checksum,g0,g1,g2,pause");
        void Window(Job job,int rep,int pass,long target)
        {
            if(clock.Elapsed.TotalSeconds>=298)throw new TimeoutException();
            var gc=GC.GetTotalPauseDuration();
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long sum=0,bytes=GC.GetAllocatedBytesForCurrentThread();
            int n=0;
            var run=job.Run;
            long t=GetTimestamp();
            do
            {
                for(int i=0;i<job.Loops;i++)sum+=run();
                n+=job.Loops;
            }while(target>0 && GetTimestamp()-t<target);
            long ticks=GetTimestamp()-t;
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            if(rep==0)job.Answer=sum;
            if(sum!=job.Answer*n)throw new InvalidOperationException(job.Id);
            long pause=(GC.GetTotalPauseDuration()-gc).Ticks;
            output.WriteLine($"{worker},{job.Id},{job.Lane},{rep},{pass},{n},{ticks},{bytes},{job.Answer},{sum},{GC.CollectionCount(0)-g0},{GC.CollectionCount(1)-g1},{GC.CollectionCount(2)-g2},{pause}");
            if(rep<0)job.Loops=Math.Max(1,(int)(n*(.016*Frequency)/ticks));
        }
        foreach(var j in tape)Window(j,0,0,0);
        foreach(var pair in groups)
            if(pair.Count()!=2 || (!pair.Key.StartsWith("Defect.") && pair.First().Answer!=pair.Last().Answer))throw new Exception(pair.Key);
        void Pass(int rep,int i,long target=0)
        {
            foreach(var j in tape)Window(j,rep,i,target);
            output.Flush();
            Array.Reverse(tape);
        }
        for(int i=0;i<4;i++)Pass(-1,i,Frequency*16/1000);
        Pass(-2,0,Frequency*50/1000);
        for(int rep=1;rep<=3;rep++)for(int i=0;i<8;i++)Pass(rep,i);
        process.Refresh();
        Console.WriteLine($"seconds {clock.Elapsed.TotalSeconds} cpu {process.TotalProcessorTime.TotalSeconds} peak {process.PeakWorkingSet64} heap {GC.GetTotalMemory(false)}");
    }
}
