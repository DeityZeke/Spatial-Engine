using System.Numerics;
using SpatialLab;
using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

static partial class Transit
{
    static void Timings(int worker)
    {
        File.WriteAllText(Path.Combine(root,"host.txt"),$"{Environment.Version} {Environment.OSVersion} {Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")} cores={Environment.ProcessorCount} serverGC={System.Runtime.GCSettings.IsServerGC} tiering={Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default"} pgo={Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default"} frequency={Frequency}");
        using var w=Csv("runtime","model,repeat,constructUs,constructAlloc,advanceMs,advanceAlloc,completeMs,completeAlloc,p50Us,p95Us,p99Us,editMeanUs,edits,publishMs,sampleMs,viewBytes,payload,checksum");
        var models=Enum.GetValues<Treatment>();
        Scene scene=new("original");
        var points=Enumerable.Range(0,512).Select(i=>new Vector3((i%16+.5f)*6/16,((i/16)%8+.5f)*2.5f/8,(i/128+.5f)*.5f)).ToArray();
        double Advance(Experiment x,bool sample)
        {
            double sum=0;
            for(int i=0;i<scene.Steps;i++)
            {
                x.Step(Input(scene,i));
                if(!sample||i%10!=9)continue;
                View v=new(x.Driver);
                foreach(var p in points)sum+=v.Read(p).Value;
            }
            return sum;
        }
        for(int rep=-1;rep<3;rep++)
        for(int k=0;k<models.Length;k++)
        {
            var method=models[(k+worker+rep+1)%models.Length];
            long b=Bytes(),a=GetTimestamp();
            Experiment x=new(scene,method);
            long init=GetTimestamp()-a,construction=Bytes()-b;
            b=Bytes();a=GetTimestamp();
            Advance(x,false);
            long advance=GetTimestamp()-a,alloc=Bytes()-b;
            b=Bytes();a=GetTimestamp();
            Experiment y=new(scene,method);
            double sum=Advance(y,true);
            long complete=GetTimestamp()-a,full=Bytes()-b;
            if(rep<0)continue;
            long[] ticks=new long[scene.Steps];
            Experiment z=new(scene,method);
            long pub=0,read=0,edits=0,viewBytes=0;
            double check=0;
            int changes=0;
            for(int i=0;i<scene.Steps;i++)
            {
                int old=z.Driver.Width;
                a=GetTimestamp();z.Step(Input(scene,i));ticks[i]=GetTimestamp()-a;
                if(old!=z.Driver.Width){changes++;edits+=ticks[i];}
                if(i%10!=9)continue;
                a=GetTimestamp();View v=new(z.Driver);pub+=GetTimestamp()-a;
                viewBytes=v.Bytes;a=GetTimestamp();
                foreach(var p in points)check+=v.Read(p).Value;
                read+=GetTimestamp()-a;
            }
            Close(check,sum,"publication");
            View final=new(x.Driver),other=new(y.Driver);
            foreach(var p in points)Require(final.Read(p)==other.Read(p),"demand changed state");
            Array.Sort(ticks);
            double Tail(int percent)=>Us(ticks[ticks.Length*percent/100-1]);
            w.WriteLine($"{method},{rep},{Us(init)},{construction},{Us(advance)/1000},{alloc},{Us(complete)/1000},{full},{Tail(50)},{Tail(95)},{Tail(99)},{Us(edits)/changes},{changes},{Us(pub)/1000},{Us(read)/1000},{viewBytes},{x.Payload},{sum}");
        }
        Pipes();World();
    }

    static void Pipes()
    {
        using var w=Csv("pipes","model,channels,signal,repeat,ns,alloc,bytes,merges,received");
        foreach(int n in new[]{0,1,4,8})
        foreach(string signal in new[]{"uniform","pulse","alternating"})
        foreach(int channels in new[]{1,2})
        for(int rep=-1;rep<3;rep++)
        {
            Column[] pipes=[new(64),new(64)];
            Tanks[] tanks=[new(Max(1,n),64),new(Max(1,n),64)];
            double received=0,entered=0;
            const int steps=65536;
            long b=Bytes(),a=GetTimestamp();
            for(int i=0;i<steps;i++)
            {
                double f=signal=="uniform"?0:signal=="pulse"?(i%128<8?1:0):i%2;
                for(int j=0;j<channels;j++)
                {
                    double c=j==0?f:1-f;
                    received+=n==0?pipes[j].Move(1,c):tanks[j].Move(1,c);
                    entered+=c;
                }
            }
            long ticks=GetTimestamp()-a,allocated=Bytes()-b;
            long bytes=0,merges=0;
            double stored=0;
            for(int j=0;j<channels;j++)
            {
                bytes+=n==0?pipes[j].Bytes:n*8;
                stored+=n==0?pipes[j].Marker:tanks[j].Mass.Sum();
                merges+=pipes[j].Merges;
            }
            Close(entered,received+stored,"constituents");
            if(rep>=0)w.WriteLine($"{Label(n)},{channels},{signal},{rep},{Us(ticks)*1000/steps},{allocated},{bytes},{merges},{received}");
        }
    }

    // Matched samples in a straight 64 L column at 64 one-litre bin centres.
    // Direct access has a single-reader lease. Prepared access is immutable.
    readonly struct Samples(Column? live,double[]? snapshot)
    {
        public double Read(int bin)=>snapshot==null?live!.At(bin+.5):snapshot[bin];
        public Samples Freeze()
        {
            double[] data=new double[64];
            for(int i=0;i<data.Length;i++)data[i]=Read(i);
            return new(null,data);
        }
    }
    static void World()
    {
        using var w=Csv("world","extent,count,active,demand,rich,repeat,registerUs,registerAlloc,runs,bytes,wakeUs,rebindUs,tickUs,visits,advanceAlloc,publishUs,viewBytes,reads,directUs,preparedUs,checksum");
        foreach(int exponent in new[]{6,7,20})
        foreach(var (count,active,demand,rich) in new[]{
            (1,1,1,false),(1000,1,1,false),(10000,1,1,false),(10000,0,0,false),
            (10000,0,1,false),(10000,16,1,false),(10000,16,8,false),(10000,16,8,true)})
        for(int rep=-1;rep<3;rep++)
        {
            DomainLattice lattice=new(exponent-3,exponent,exponent,exponent);
            CellAddress address=lattice.Resolve(new(9,9,10),lattice.MaxDepth);
            long b=Bytes(),a=GetTimestamp();
            var index=new Dictionary<(CellAddress,int),Column>(count);
            for(int i=0;i<count;i++)
            {
                Column p=new(64);
                if(rich){for(int j=0;j<32;j++)p.Move(1,j%2);}
                else p.Move(32,1);
                index.Add((address,i),p);
            }
            double registration=Us(GetTimestamp()-a);
            long registered=Bytes()-b;
            Column[] current=new Column[active];
            const int cycles=128,steps=64;
            long wake=0,run=0,rebind=0,visits=0;
            double escaped=0;
            b=Bytes();
            for(int cycle=0;cycle<cycles;cycle++)
            {
                a=GetTimestamp();
                var id=(address,cycle%count);
                var old=index[id];
                index.Remove(id);index.Add(id,old);
                rebind+=GetTimestamp()-a;
                a=GetTimestamp();
                for(int i=0;i<active;i++)current[i]=index[(address,(cycle*active+i)%count)];
                wake+=GetTimestamp()-a;
                a=GetTimestamp();
                for(int t=0;t<steps;t++)
                    foreach(var p in current){escaped+=p.Move(t%2==0?1:-1,0);visits++;}
                run+=GetTimestamp()-a;
            }
            long allocated=Bytes()-b;
            Close(escaped,0,"unmarked endpoints");
            Require(visits==cycles*steps*active,"idle work");
            long runs=0,bytes=0;
            foreach(var p in index.Values)
            {
                p.Audit();Close(p.Marker,rich?16:32,"cold retention");
                runs+=p.Count;bytes+=p.Bytes;
            }
            long pub=0,direct=0,prepared=0;
            double c1=0,c2=0;
            const int samples=4096;
            for(int i=0;i<demand;i++)
            {
                var key=lattice.Resolve(new(9,9,10),lattice.MaxDepth);
                Column p=index[(key,i)];
                Samples view=new(p,null);
                a=GetTimestamp();Samples frozen=view.Freeze();pub+=GetTimestamp()-a;
                a=GetTimestamp();
                for(int j=0;j<samples;j++)c1+=view.Read(j%64);
                direct+=GetTimestamp()-a;
                a=GetTimestamp();
                for(int j=0;j<samples;j++)c2+=frozen.Read(j%64);
                prepared+=GetTimestamp()-a;
                for(int j=0;j<64;j++)Close(frozen.Read(j),view.Read(j),"matched read");
                p.Move(1,0);
                Require(view.Read(0)!=frozen.Read(0),"stale view");
                frozen=default;
                p.Move(-1,0);Close(p.Marker,rich?16:32,"retirement");
            }
            Close(c1,c2,"observations");
            if(rep>=0)w.WriteLine($"{1<<exponent},{count},{active},{demand},{rich},{rep},{registration},{registered},{runs},{bytes},{Us(wake)/cycles},{Us(rebind)/cycles},{Us(run)/(cycles*steps)},{visits},{allocated},{Us(pub)},{512*demand},{samples*demand},{Us(direct)},{Us(prepared)},{c1}");
        }
    }
}
