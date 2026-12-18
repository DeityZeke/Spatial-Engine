using System.Diagnostics;
using System.Numerics;
using SpatialLab;
using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

enum Access { Tuned, Floor, Layers, Feature, Virtual, Baked, Cached, Hybrid }
sealed class Association
{
    public readonly DomainLattice Index;
    public readonly Dictionary<CellAddress,int> Regions=new();
    public static readonly Vector3 Origin=new(8.1875f,8.3125f,9.09375f);
    public View? Current;
    public Association(int exponent=6,int idle=0)
    {
        Index=new(exponent-3,exponent,exponent,exponent);
        Regions.Add(Index.Resolve(new(9,9,10),Index.MaxDepth),0);
        for(int i=0;i<idle;i++) Regions.Add(Index.Resolve(new(17+8*i,9,10),Index.MaxDepth),i+1);
    }
    public View Find(Vector3 p)
    {
        var q=p+Origin;
        if(!Regions.TryGetValue(Index.Resolve(new(q.X,q.Y,q.Z),Index.MaxDepth),out int k)||k!=0||
            p.X<0||p.X>=6||p.Y<0||p.Y>=2.5||p.Z<0||p.Z>=2) throw new InvalidOperationException("Bounds");
        return Current!;
    }
}

static partial class Study
{
    static double sink;
    static readonly int[] Demand=[0,1,100,1000,10000,100000];
    static Kind Owner(Access a)=>a switch {Access.Tuned=>Kind.Tuned,Access.Floor=>Kind.Floor,
        Access.Layers=>Kind.Layers,Access.Hybrid=>Kind.Hybrid,_=>Kind.Feature};
    static View Publish(Trial m,Access mode)
    {
        var view=new View(m,mode is Access.Virtual or Access.Cached);
        return mode==Access.Baked?new View(view,1):view;
    }
    static Vector3[] Points()
    {
        Vector3[] points=new Vector3[2048];
        for(int i=0;i<points.Length;i++)
            points[i]=new(.05f+5.9f*((i*239)%2048)/2048,.05f+2.4f*((i*139)%2048)/2048,.05f+1.9f*((i*29)%2048)/2048);
        return points;
    }

    static double Consume(View view,Vector3[] points,int count,int start,Reading[] cache)
    {
        double sum=0;
        for(int i=0;i<count;i++)
        {
            Reading r;
            if(cache.Length!=0 && i>=cache.Length) r=cache[i%cache.Length];
            else
            {
                r=view.Read(points[(i+start)%points.Length]);
                if(cache.Length!=0) cache[i]=r;
            }
            sum+=r.Value;
        }
        return sum;
    }

    static void Operational(StreamWriter log,Access mode,int demand,Vector3[] points)
    {
        var scene=new Scene("original");
        long b=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
        var m=new Trial(Owner(mode),scene);
        var site=new Association();
        Reading[] cache=mode==Access.Cached?new Reading[Min(demand,points.Length)]:[];
        double create=Us(GetTimestamp()-t);
        long bytes=GC.GetAllocatedBytesForCurrentThread()-b;
        for(int i=0;i<400;i++) m.Advance(scene.At(i));
        long sim=0,pub=0,find=0,evaluate=0;
        int updates=0;
        Span<long> tails=stackalloc long[100];
        double check=0;
        b=GC.GetAllocatedBytesForCurrentThread();
        t=GetTimestamp();
        for(int step=0;step<100;step++)
        {
            long before=GetTimestamp();
            m.Advance(scene.At(400+step));
            long now=GetTimestamp();sim+=now-before;
            if(demand>0 && step%10==9)
            {
                var v=Publish(m,mode);site.Current=v;
                long ready=GetTimestamp();pub+=ready-now;
                var prepared=site.Find(points[updates]);
                long acquired=GetTimestamp();find+=acquired-ready;
                check+=Consume(prepared,points,demand,updates,cache);
                evaluate+=GetTimestamp()-acquired;
                updates++;
            }
            tails[step]=GetTimestamp()-before;
        }
        double elapsed=Us(GetTimestamp()-t);
        long allocated=GC.GetAllocatedBytesForCurrentThread()-b;
        tails.Sort();
        if(!double.IsFinite(check)) throw new InvalidDataException("Consumer checksum");
        long reads=(long)updates*demand;
        long calls=updates*(long)(cache.Length==0?demand:cache.Length);
        long evaluations=mode switch { Access.Virtual or Access.Cached=>8*calls,Access.Baked=>updates*1920L,Access.Feature=>calls,_=>0 };
        if(mode==Access.Hybrid)
            for(int u=0;u<updates;u++)
            for(int i=0;i<demand;i++)
                if(points[(i+u)%points.Length].X<3) evaluations++;
        log.WriteLine($"{mode},{demand},{elapsed},{Us(sim)},{Us(pub)},{Us(find)},{Us(evaluate)},{Us(tails[94])},{Us(tails[99])},{updates},{reads},{evaluations},{create},{bytes},{allocated},{m.Payload},{site.Current?.Bytes??0},{cache.Length*20},{m.Iterations},{check:R},{m.Region(0).Mass:R}");
    }

    static void Costs(int rotation,bool hybrid)
    {
        using var log=Csv(hybrid?"localDemand":"demand","mode,demand,totalUs,simulationUs,publishUs,findUs,evaluateUs,p95Us,maxUs,updates,reads,features,createUs,createB,allocatedB,modelB,publishedB,cacheB,iterations,check,inventoryA");
        using var baseCost=Csv(hybrid?"localCost":"cost","mode,us,createB,stepB,payload,iterations,editsUs,createUs,p95Us,active,links,inventoryA");
        var points=Points();
        var modes=Enum.GetValues<Access>().Where(v=>hybrid?v==Access.Hybrid:v!=Access.Hybrid).ToArray();
        var kinds=Enum.GetValues<Kind>().Where(v=>hybrid?v==Kind.Hybrid:v!=Kind.Hybrid).ToArray();
        var scene=new Scene("original");
        for(int j=0;j<kinds.Length;j++)
        {
            var kind=kinds[(j+rotation)%kinds.Length];
            var warm=new Trial(kind,scene);
            for(int i=0;i<500;i++) warm.Advance(scene.At(i));
            double[] samples=new double[1800];
            long b=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
            var trial=new Trial(kind,scene);
            double setup=Us(GetTimestamp()-t);
            long bytes=GC.GetAllocatedBytesForCurrentThread()-b;
            double edits=0;
            int active=0;
            b=GC.GetAllocatedBytesForCurrentThread(); t=GetTimestamp();
            for(int i=0;i<1800;i++)
            {
                long start=GetTimestamp();
                var f=scene.At(i);
                bool edit=f.Width(0)!=trial.Width;
                trial.Advance(f);
                samples[i]=Us(GetTimestamp()-start);
                if(edit) edits+=samples[i];
                if(i>=50) active++;
            }
            double elapsed=Us(GetTimestamp()-t);
            long allocated=GC.GetAllocatedBytesForCurrentThread()-b;
            Array.Sort(samples);
            baseCost.WriteLine($"{kind},{elapsed},{bytes},{allocated},{trial.Payload},{trial.Iterations},{edits},{setup},{samples[1709]},{active},{trial.Small?.Links??0},{trial.Region(0).Mass:R}");
            foreach(var mode in modes.Where(v=>Owner(v)==kind))
            {
                var view=Publish(warm,mode);
                sink=Consume(view,points,4096,0,[]);
            }
        }
        for(int i=0;i<Demand.Length;i++)
        for(int j=0;j<modes.Length;j++)
            Operational(log,modes[(i+j+rotation*2)%modes.Length],Demand[i],points);
        File.WriteAllText(Path.Combine(path,hybrid?"localRuntime.txt":"runtime.txt"),$"{Environment.Version} serverGC={System.Runtime.GCSettings.IsServerGC} tiered={Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default"} PGO={Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default"} rotation={rotation}\n");
    }

    static void ScalarCosts()
    {
        using var w=Csv("channels","mode,passives,trial,steps,us,payload,links,inventory");
        var inputs=Enumerable.Range(0,1800).Select(new Scene("original").At).ToArray();
        foreach(int channels in new[]{-1,0,1,4,8})
        for(int run=-2;run<5;run++)
        {
            var s=new Sections(new Scene("original"),false,Max(0,channels));
            if(channels<0) s.Temp[0]=3;
            long t=GetTimestamp();
            foreach(var f in inputs)
                if(channels<0)s.Drive(f.Width(0));else s.Step(f);
            double us=Us(GetTimestamp()-t);
            if(Abs(s.Mass.Sum()-Max(0,channels)*10)>1e-8) throw new InvalidDataException("Multi-channel");
            if(run>=0)w.WriteLine($"{(channels<0?"drive":"coupled")},{Max(0,channels)},{run},1800,{us},{s.Bytes},{s.Links},{s.Mass.Sum()}");
        }
    }

    static void QueryTests(bool hybrid)
    {
        using var w=Csv(hybrid?"localPoints":"queries","mode,path,reads,us,bytes,check");
        var scene=new Scene("original");
        var points=Points();
        var ordered=points.OrderBy(p=>p.X).ToArray();
        foreach(var mode in Enum.GetValues<Access>().Where(v=>hybrid?v==Access.Hybrid:v!=Access.Hybrid))
        {
            var m=new Trial(Owner(mode),scene);
            for(int i=0;i<500;i++) m.Advance(scene.At(i));
            var site=new Association{Current=Publish(m,mode)};
            var view=site.Current;
            var cache=new Reading[points.Length];
            foreach(string type in new[]{"native","stationary","coherent","shuffled","discovery","batch","aggregate"})
            {
                int n=type=="aggregate"?512:65536;
                long b=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
                double sum=0;
                for(int i=0;i<n;i++)
                {
                    int j=i%points.Length;
                    var p=type=="coherent"?ordered[j]:points[j];
                    switch(type)
                    {
                        case "native":sum+=view.Direct(i%view.Records).Value;break;
                        case "stationary":sum+=view.Read(points[0]).Value;break;
                        case "discovery":sum+=site.Find(p).Read(p).Value;break;
                        case "aggregate":sum+=m.Region(i%2).Mean;break;
                        case "batch":
                            if(j==0)for(int k=0;k<points.Length;k++)cache[k]=view.Read(points[k]);
                            sum+=cache[j].Value;break;
                        default:sum+=view.Read(p).Value;break;
                    }
                }
                double us=Us(GetTimestamp()-t);
                long bytes=GC.GetAllocatedBytesForCurrentThread()-b;
                w.WriteLine($"{mode},{type},{n},{us},{bytes},{sum:R}");
            }
        }
    }
}
