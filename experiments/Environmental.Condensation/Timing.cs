using static System.Math;
using static System.Diagnostics.Stopwatch;
namespace Rooms;

static partial class Transit
{
    // Variable-volume native representation, independent of the 1 L checkpoint grid.
    static Column.Run[] Pack(Column p)
    {
        var runs=new Column.Run[p.Count];
        for(int i=0;i<runs.Length;i++)runs[i]=p[i];
        return runs;
    }
    static Column Unpack(Column.Run[] runs)
    {
        var p=new Column(1000);
        p.Remove(1000);
        foreach(var r in runs)p.Add(r.Litres,r.Fraction,false);
        return p;
    }
    static double Travel(Column p)
    {
        double a=p.Move(10,0),b=p.Move(-10,0);
        return a+b+p.Marker;
    }

    readonly record struct Job(string Label,Func<double> Work,Action<int>? Setup=null);
    static void Timings(int worker)
    {
        string Setting(string name)=>Environment.GetEnvironmentVariable("DOTNET_"+name)??Environment.GetEnvironmentVariable("COMPlus_"+name)??"default";
        File.WriteAllText(Path.Combine(root,"host.txt"),$"{Environment.Version} {Environment.OSVersion} {Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")} cores={Environment.ProcessorCount} serverGC={System.Runtime.GCSettings.IsServerGC} tiering={Setting("TieredCompilation")} pgo={Setting("TieredPGO")} disasm={Setting("JitDisasm")} frequency={Frequency}");
        using var w=Csv("runtime","caseName,repeat,batch,ms,ns,allocatedB,gen0,gen1,gen2,checksum");
        var jobs=new List<Job>();
        var column=Native(Fill("Middle"));
        var packed=Pack(column);
        var verify=Unpack(packed);
        for(int i=0;i<1000;i++)Require(verify.At(i)==column.At(i),"native restart");
        jobs.Add(new("Path.ZeroCall",()=>column.Move(0,0)));
        jobs.Add(new("Path.Keep",()=>Travel(column)));
        jobs.Add(new("Path.Pack",()=>Pack(column).Length));
        jobs.Add(new("Path.Unpack",()=>Unpack(packed).Marker));
        jobs.Add(new("Path.Cycle",()=>Travel(Unpack(Pack(column)))));
        jobs.Add(new("Path.MixCycle",()=>Travel(new Column(1000,column.Marker/column.Capacity))));
        foreach(string name in new[]{"Middle","Stripe"})
        {
            var x=Fill(name);
            foreach(Form form in new[]{Form.Raw,Form.Best,Form.Mean})
            {
                var saved=new Image(x,form);
                var buf=new double[1000];
                jobs.Add(new($"{name}.{form}.Save",()=>new Image(x,form).Payload));
                jobs.Add(new($"{name}.{form}.Decode",()=>{saved.Restore(buf);return buf[400];}));
            }
        }
        foreach(string fixture in new[]{"Near","Original"})
        {
            var source=Start(fixture);
            int tick=fixture=="Near"?0:700;
            var raw=new RoomImage(source,tick,Form.Raw);
            Forcing Input(int i)=>tick==0?new(200,0,0):source.Run.Input(tick+i);
            jobs.Add(new($"{fixture}.Bind",()=>{
                var m=new Model(Case.All[0],Method.Tuned);m.Bind(source.Door);return m.a.FaceCount;
            }));
            foreach(Form form in new[]{Form.Raw,Form.Best,Form.Mean,Form.Peaks})
            {
                var saved=new RoomImage(source,tick,form);
                string prefix=$"{fixture}.{form}.";
                jobs.Add(new(prefix+"Save",()=>new RoomImage(source,tick,form).Tick));
                jobs.Add(new(prefix+"Restore",()=>saved.Restore(tick).a.T[1000]));
                jobs.Add(new(prefix+"CycleStep",()=>{
                    var m=new RoomImage(source,tick,form).Restore(tick);
                    m.Step(Input(0));
                    return m.Divergence;
                }));
            }
            // Start with independent live worlds. Creating the common input pool
            // is outside the interval. Include any requested restart inside it.
            foreach(string approach in new[]{"Keep","Raw","Best","Mean"})
            {
                Form codec=approach=="Keep"?Form.Raw:Enum.Parse<Form>(approach);
                Model[] pool=[];
                int cursor=0;
                void Setup(int n)
                {
                    Require(n<=128,"live inputs");
                    pool=new Model[n];cursor=0;
                    for(int j=0;j<n;j++)pool[j]=raw.Restore(tick);
                }
                double Window()
                {
                    var m=pool[cursor++];
                    if(approach!="Keep")m=new RoomImage(m,tick,codec).Restore(tick);
                    for(int j=0;j<100;j++)m.Step(Input(j));
                    return m.Flux.Energy+m.Divergence;
                }
                jobs.Add(new($"{fixture}.{approach}.Window",Window,Setup));
            }
        }

        double Batch(Job job,int n,int repeat)
        {
            job.Setup?.Invoke(n);
            var action=job.Work;
            double checksum=0;
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long bytes=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
            for(int i=0;i<n;i++)checksum+=action();
            double ms=Us(GetTimestamp()-start)/1000;
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Require(double.IsFinite(checksum),"invalid result");
            // Preserve short attempts in the log. Only sufficiently long batches
            // receive a measured repeat number, regardless of operation cost.
            if(repeat>=0&&ms<15)repeat=-2;
            if(repeat>=-2)
                w.WriteLine($"{job.Label},{repeat},{n},{ms},{ms*1e6/n},{(double)bytes/n},{GC.CollectionCount(0)-g0},{GC.CollectionCount(1)-g1},{GC.CollectionCount(2)-g2},{checksum/n}");
            return ms;
        }
        int[] counts=new int[jobs.Count];
        for(int rep=-2;rep<3;rep++)
        for(int j=0;j<jobs.Count;j++)
        {
            int index=(j+worker*13+(rep+2)*19)%jobs.Count;
            var job=jobs[index];
            if(rep==-2)
            {
                Batch(job,1,-1);
                int n=1;
                while(Batch(job,n,-3)<20)n=checked(n*2);
                counts[index]=n;
            }
            else
            {
                double duration;
                do
                {
                    duration=Batch(job,counts[index],rep<0?-2:rep);
                    if(duration<27)
                        counts[index]=checked((int)Ceiling(counts[index]*Min(8,40/Max(.01,duration))));
                }while(duration<15);
            }
        }
        Close(column.Marker,100,"native keep");
        Require(column.Count==3&&column.At(350)==1,"reversible timing input");
    }
}
