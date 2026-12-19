using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab;
using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

// Priority applies only within a channel. New registrations have new identities
// even when the external id, address and local revision are recycled.
sealed class DirectoryTest(int exponent)
{
    public sealed record Entry(int Id,int Channel,int Priority,Vector3 Start,float Width,Air Source);
    readonly DomainLattice lattice=new(exponent-3,exponent,exponent,exponent);
    readonly Dictionary<CellAddress,List<Entry>> index=new();
    CellAddress Key(Vector3 p)=>lattice.Resolve(new(p.X,p.Y,p.Z),lattice.MaxDepth);
    public int Epoch {get;private set;}
    public void Add(Entry e)
    {
        var k=Key(e.Start);
        if(!index.TryGetValue(k,out var list))index.Add(k,list=new());
        list.Add(e);Epoch++;
    }
    public void Remove(Entry e)
    {
        Bench.Check(index[Key(e.Start)].Remove(e),"missing entry");Epoch++;
    }
    public Entry? Find(Vector3 p,int channel)
    {
        if(!float.IsFinite(p.X+p.Y+p.Z))return null;
        if(!index.TryGetValue(Key(p),out var list))return null;
        Entry? best=null;
        foreach(var e in list)
        {
            var q=p-e.Start;
            if(e.Channel!=channel||q.X<0||q.Y<0||q.Z<0||q.X>=e.Width||q.Y>=e.Width||q.Z>=e.Width)continue;
            if(best==null||e.Priority>best.Priority||e.Priority==best.Priority&&e.Id<best.Id)best=e;
        }
        return best;
    }
}

static partial class Bench
{
    // A caller that already knows its concrete source can bypass the entire
    // experimental reader. Keep translation and consumption in both paths.
    static void Concrete()
    {
        using var log=Csv("concrete","family,trial,reads,bypass,wrapped,check");
        foreach(var k in Enum.GetValues<Family>())
        {
            var points=Points(Pattern.Moving,100000,k==Family.Wind);
            var model=k is Family.Feature or Family.Knots or Family.Tuned?Source.Advance(k==Family.Tuned?Kind.Tuned:Kind.Feature,500):null;
            var source=Source.Publish(k,model,k==Family.Wind?Source.Flow():null);
            var reader=new Reader(source,Route.Native);
            double Native()
            {
                double total=0;
                if(k==Family.Ambient)
                {
                    foreach(var _ in points)total+=20;
                }
                else if(k==Family.Wind)
                {
                    foreach(var w in points)
                    {
                        var p=w-Lookup.Origin;
                        total+=Sum(source.Wind!.Sample(new(p.X,p.Y,p.Z)));
                    }
                }
                else foreach(var w in points)total+=source.State!.Read(w-Lookup.Origin).Value;
                return total;
            }
            for(int i=-3;i<5;i++)
            {
                long start=GetTimestamp();
                double first=i%2==0?Native():Consume(reader,points);
                long mid=GetTimestamp();
                double second=i%2==0?Consume(reader,points):Native();
                long end=GetTimestamp();
                Check(first==second,"concrete caller");
                if(i<0)continue;
                double direct=Us(i%2==0?mid-start:end-mid);
                log.WriteLine($"{k},{i},{points.Length},{direct},{Us(end-start)-direct},{first:R}");
            }
        }
    }

    static void Registry()
    {
        using var csv=Csv("world","repeat,extent,resident,active,reads,register,registryAlloc,discover,prepared,cache,build,heldPages,update,remove,teleport,check");
        for(int repeat=0;repeat<=5;repeat++)
        foreach(var (exp,count) in new[]{(6,1),(7,1),(20,1),(20,100),(20,1000),(20,10000)})
        {
            var air=new Air(Source.Flow());
            var origin=Lookup.Origin;
            var baseEntry=new DirectoryTest.Entry(1,1,1,origin,4,air);
            var pts=Points(Pattern.Random,8192,true);
            long before=Bytes(),t=GetTimestamp();
            var dir=new DirectoryTest(exp);
            dir.Add(baseEntry);
            for(int i=1;i<count;i++)dir.Add(new(i+1,1,1,origin+new Vector3(i*8,0,0),4,air));
            double reg=Us(GetTimestamp()-t);long allocation=Bytes()-before;
            var held=dir.Find(origin,1)!;
            Check(held==baseEntry&&dir.Find(origin,2)==null&&dir.Find(origin+new Vector3(4,0,0),1)==null
                &&dir.Find(origin-new Vector3(.001f,0,0),1)==null&&dir.Find(new(float.NaN),1)==null,"bounds");
            var entries=new DirectoryTest.Entry[pts.Length];
            t=GetTimestamp();
            for(int i=0;i<pts.Length;i++)entries[i]=dir.Find(pts[i],1)!;
            double find=Us(GetTimestamp()-t);
            Check(entries.All(e=>ReferenceEquals(e,held)),"identity");
            double check=0,cache=0;
            t=GetTimestamp();
            foreach(var p in pts)check+=Sum(held.Source.Read(p-origin));
            double prepared=Us(GetTimestamp()-t);
            t=GetTimestamp();
            var view=new Snapshot(held.Source,dir.Epoch,null,ulong.MaxValue,Refresh.Dirty,0);
            double build=Us(GetTimestamp()-t);
            t=GetTimestamp();
            foreach(var p in pts)cache+=Sum(view.Read(p-origin));
            double cached=Us(GetTimestamp()-t);
            Check(cache==check,"extent");
            var other=new DirectoryTest.Entry(-2,2,9,origin,3,air);
            var top=new DirectoryTest.Entry(-1,1,8,origin,2,new(Source.Flow(2)));
            dir.Add(other);
            t=GetTimestamp();dir.Add(top);
            var acquired=dir.Find(origin,1);
            double update=Us(GetTimestamp()-t);
            Check(acquired==top&&dir.Find(origin,2)==other&&dir.Find(origin+new Vector3(2),1)==held,"priority");
            int epoch=dir.Epoch;
            t=GetTimestamp();dir.Remove(top);
            var fallback=dir.Find(origin,1);
            double remove=Us(GetTimestamp()-t);
            Check(fallback==held&&epoch!=dir.Epoch,"fallback");
            var replacement=top with {Source=new(Source.Flow(4))};
            dir.Add(replacement);
            Check(ReferenceEquals(dir.Find(origin,1),replacement)&&acquired!.Source.Read(default)!=replacement.Source.Read(default),"recycled id");
            dir.Remove(replacement);dir.Remove(other);dir.Remove(held);
            Check(dir.Find(origin,1)==null&&view.Read(default)==air.Read(default),"removed historical");
            double teleport=0;
            if(count>1)
            {
                t=GetTimestamp();
                var remote=dir.Find(origin+new Vector3((count-1)*8,0,0),1)!;
                var nearby=new Snapshot(remote.Source,dir.Epoch,null,ulong.MaxValue,Refresh.Lazy,1);
                teleport=Us(GetTimestamp()-t);
                Check(remote.Id==count&&nearby.Built==1&&nearby.Read(default)==view.Read(default),"teleport");
            }
            csv.WriteLine($"{repeat},{1<<exp},{count},1,{pts.Length},{reg},{allocation},{find},{prepared},{cached},{build},{view.Built},{update},{remove},{teleport},{check:R}");
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference Retired(out Snapshot survivor)
    {
        var a=new Air(Source.Flow());
        var old=new Snapshot(a,1,null,ulong.MaxValue,Refresh.Dirty,0);
        var updated=a.Change("local",out ulong dirty);
        survivor=new(updated,2,old,dirty,Refresh.Dirty,0);
        var weak=new WeakReference(old.Pages[0]);
        Check(weak.IsAlive&&ReferenceEquals(old.Pages[1],survivor.Pages[1]),"retained");
        old.Validate();return weak;
    }

    static void Readers()
    {
        using var csv=Csv("readers","mode,readers,epochs,observations,elapsed,changedPageReleased");
        var weak=Retired(out var survivor);
        GC.Collect(); // isolated eligibility check only
        Check(!weak.IsAlive,"retired page held");
        survivor.Validate();
        foreach(bool shared in new[]{false,true})
        {
            var air=new Air(Source.Flow());
            var current=new Snapshot(air,0,null,ulong.MaxValue,Refresh.Dirty,0);
            const int workers=3,epochs=64;
            using var gate=new Barrier(workers+1);
            void Meet()=>Check(gate.SignalAndWait(TimeSpan.FromSeconds(10)),"reader timeout");
            long counter=0;
            var tasks=Enumerable.Range(0,workers).Select(id=>Task.Factory.StartNew(()=>
            {
                long local=0;
                for(int e=0;e<epochs;e++)
                {
                    var old=Volatile.Read(ref current);
                    Meet();
                    for(int i=0;i<1024;i++)
                    {
                        var now=Volatile.Read(ref current);
                        var p=Air.Position((i+id)%64,i/64);
                        Check(now.Epoch>=e&&now.Epoch<=e+1&&now.Read(p)==now.Owner.Read(p)
                            &&old.Epoch==e&&old.Read(p)==old.Owner.Read(p),"partial publication");
                        if(shared)Interlocked.Increment(ref counter);else local++;
                    }
                    Meet();
                }
                if(!shared)Interlocked.Add(ref counter,local);
            },TaskCreationOptions.LongRunning)).ToArray();
            long t=GetTimestamp();
            for(int e=0;e<epochs;e++)
            {
                Meet();
                air=air.Change(edits[e%edits.Length],out ulong dirty);
                Volatile.Write(ref current,new Snapshot(air,e+1,current,dirty,Refresh.Dirty,0));
                Meet();
            }
            Task.WaitAll(tasks);
            Check(counter==workers*epochs*1024,"accounting");
            csv.WriteLine($"{(shared?"shared":"local")},{workers},{epochs},{counter},{Us(GetTimestamp()-t)},{!weak.IsAlive}");
        }
    }

    sealed class Error
    {
        public int N,Angles,Wrong,Edge;
        public double Temp,MaxT,C,MaxC,V,MaxV,Angle,Boundary,Dose;
        public void Add(Reading a,Reading b,bool edge,bool dose)
        {
            double e=Abs(a.T-b.T),c=Abs(a.C-b.C),v=Vector3.Distance(a.V,b.V);
            N++;Temp+=e;MaxT=Max(MaxT,e);C+=c;MaxC=Max(MaxC,c);V+=v;MaxV=Max(MaxV,v);
            if(edge){Edge++;Boundary+=e;}
            if(dose)Dose+=a.T-b.T;
            if((a.C>=.1)!=(b.C>=.1)||(a.T>=2)!=(b.T>=2))Wrong++;
            if(b.V.Length()>.01)
            {
                Angles++;
                if(a.V!=b.V) Angle+=a.V.Length()==0?180:Acos(Clamp(Vector3.Dot(a.V,b.V)/(a.V.Length()*b.V.Length()),-1,1))*180/PI;
            }
        }
    }
    static void Accuracy()
    {
        // Random probes can entirely miss an absolute calm override. Keep
        // this small support test separate from the common room positions.
        using var support=Csv("support","revision,resolution,x,y,z,referenceSpeed,observedSpeed,error");
        var baseFlow=new Air(Source.Flow());
        foreach(var source in new[]{baseFlow,baseFlow.Change("boundary",out _)})
        foreach(var p in new[]{new Vector3(3.125f,1.125f,1.125f),new Vector3(3.625f,1.125f,1.125f),
            new Vector3(.875f,.375f,.375f),new Vector3(1.125f,.375f,.375f)})
        foreach(int scale in new[]{1,2,4})
        {
            var direct=source.Read(p);var snapped=source.Read(Reader.Snap(p,scale));
            if(scale==4)Check(direct==snapped,"fine support");
            support.WriteLine($"{source.Version},{1d/scale},{p.X},{p.Y},{p.Z},{direct.Length()},{snapped.Length()},{Vector3.Distance(direct,snapped)}");
        }
        using var csv=Csv("accuracy","source,resolution,comparison,n,meanT,maxT,meanC,maxC,meanV,maxV,angle,boundaryT,doseDelta,wrong,eligible");
        var feature=Source.Advance(Kind.Feature,0);var grid=Source.Advance(Kind.Tuned,0);
        var pairs=new Dictionary<(string,double,string),Error>();
        var points=Points(Pattern.Random,256,false).Select(p=>p-Lookup.Origin)
            .Concat([new Vector3(2.16f,2.12f,1),new Vector3(4.65f,.6f,1)])
            .Concat(Points(Pattern.Boundary,64,false).Select(p=>p-Lookup.Origin)).ToArray();
        var wind=new Source(Family.Wind,wind:Source.Flow());
        for(int i=0;i<1800;i++)
        {
            var forcing=feature.S.At(i);
            feature.Advance(forcing);grid.Advance(forcing);
            if(i%10!=9)continue;
            var reference=new View(grid);var direct=new View(feature);var interp=new View(direct,1);
            foreach(var p in points)
            {
                var g=reference.Read(p);var f=direct.Read(p);
                void Record(string provider,double step,string comparison,Reading a,Reading b)
                {
                    var key=(provider,step,comparison);
                    if(!pairs.TryGetValue(key,out var error))pairs.Add(key,error=new());
                    error.Add(a,b,Abs(p.X-3)<.01,p.X==2.16f);
                }
                Record("Feature",0,"simulation",f,g);
                Record("Knots",.25,"added",interp.Read(p),f);
                Record("Knots",.25,"combined",interp.Read(p),g);
                foreach(int k in new[]{1,2,4})
                {
                    var centre=Reader.Snap(p,k);
                    // The final 1 m cell is clipped to the 2.5 m ceiling.
                    if(k==1&&centre.Y==2.5f)centre.Y=2.25f;
                    var quant=direct.Read(centre);
                    Record("Feature",1d/k,"added",quant,f);
                    Record("Feature",1d/k,"combined",quant,g);
                    Record("Tuned",1d/k,"added",reference.Read(centre),g);
                    if(i==9)Record("Wind",1d/k,"added",wind.Read(centre),wind.Read(p));
                }
            }
        }
        foreach(var ((name,res,comp),e) in pairs)
        {
            int n=e.N;double angle=e.Angle/Max(1,e.Angles);
            bool pass=e.Temp/n<=.1&&e.MaxT<=.5&&e.V/n<=.03&&angle<=10&&e.Wrong<=n*.01;
            csv.WriteLine($"{name},{res},{comp},{n},{e.Temp/n},{e.MaxT},{e.C/n},{e.MaxC},{e.V/n},{e.MaxV},{angle},{e.Boundary/e.Edge},{e.Dose},{e.Wrong},{pass}");
        }
        Check(grid.Grid!.Hash()==0x03E41BE7C5C4E807UL,"authority changed");
    }
}
