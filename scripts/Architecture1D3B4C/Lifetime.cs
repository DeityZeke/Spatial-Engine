using Spatial.Next;
using System.Runtime.CompilerServices;
using static Scene;
using static Study;
using static Spatial.Next.PointOccupancy;
using static System.Diagnostics.Stopwatch;

static partial class Audit
{
    static long DictionaryBytes(int capacity)=>80+(capacity==0?0:48+Align(4L*capacity)+40L*capacity);
    static long Private(OccupancyWorld w){
#if PRIVATE
        return 8+(w.counts==null?0:DictionaryBytes(w.counts.Capacity));
#else
        return 0;
#endif
    }
    static void AddSummary(OccupancyView v,Dictionary<object,long> objects){
        if(v.Summary==null)return;
#if SET
        int c=v.Summary.Capacity;
        objects.TryAdd(v.Summary,64+48+Align(4L*c)+32L*c);
#elif ALT
        v.Summary.Account(objects);
#else
        objects.TryAdd(v.Summary,DictionaryBytes(v.Summary.Capacity));
#endif
    }
    static long Summary(OccupancyView v){
        var objects=new Dictionary<object,long>(ReferenceEqualityComparer.Instance);
        AddSummary(v,objects);return objects.Values.Sum();
    }
    static long Heap()=>GC.GetTotalMemory(true);
    [MethodImpl(MethodImplOptions.NoInlining)]
    static GridPoint[] Input(string name,int n)=>Keys(name,n).Select(Cell).ToArray();
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Account(OccupancyWorld w,OccupancyView[] ring,out long primary,out long summary,out long union,out long total,out long duplicates,out long extraSummary,out long payload,out long coverage){
        var l=new Ledger();
        var objects=new Dictionary<object,long>(ReferenceEqualityComparer.Instance);
        var current=w.Acquire();
        l.Include(current);primary=l.bytes;payload=l.payload;coverage=l.gaps;
        AddSummary(current,objects);summary=objects.Values.Sum();
        long visits=summary;
        foreach(var v in ring){
            l.Include(v);AddSummary(v,objects);visits+=Summary(v);
        }
        union=l.bytes;total=objects.Values.Sum();duplicates=l.shared;extraSummary=visits-total;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Populate(OccupancyWorld w,GridPoint[] points,OccupancyView[] ring,string shape){
        w.SetCells(points,Occupied);
        if(shape=="shared")w.Set(points[^1],Nonresident);
        w.Publish();
        for(int j=0;j<64;j++){
            if(ring.Length>0)ring[j%ring.Length]=w.Acquire();
            w.Set(points[2000],j%2==0?Empty:Occupied);w.Publish();
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference Drop(OccupancyView[] ring,GridPoint first){
        if(ring.Length>0)Require(ring[0].Has(Floor(first.Root,6)),"held after retirement");
        var weak=new WeakReference(ring.Length==0?null:ring[0]);Array.Clear(ring);return weak;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Retire(OccupancyWorld w,GridPoint[] points){
        w.SetCells(points,Empty);w.Publish();
    }
    static void Lifetime(string dir,string id){
        using var file=new StreamWriter(dir+"/life.csv");
        file.WriteLine("shape,n,held,primary,payload,coverage,summary,private,slotCapacity,primaryUnion,summaryUnion,duplicatePrimary,duplicateSummary,liveDelta,retiredDelta,releasedDelta,retiredSummary,retiredPrivate,weakAlive");
        foreach(string shape in new[]{"shared","isolated","neighbors"})
        foreach(int n in new[]{4096,65536})foreach(int h in new[]{0,1,8,32}){
            var points=Input(shape,n);
            var ring=new OccupancyView[h];
            var w=World("Coarse");
            long initial=Heap();
            Populate(w,points,ring,shape);
            long live=Heap()-initial;
            Account(w,ring,out var primary,out var summary,out var union,out var total,out var duplicates,out var dupe,out var payload,out var coverage);
            long priv=Private(w);int capacity=Slots(w);
            Retire(w,points);
            long dead=Heap()-initial;
            var weak=Drop(ring,points[0]);long release=Heap()-initial;
            Require(!weak.IsAlive&&w.Acquire().Envelope==null,"release");
            file.WriteLine($"{shape},{n},{h},{primary},{payload},{coverage},{summary},{priv},{capacity},{union},{total},{duplicates},{dupe},{live},{dead},{release},{Summary(w.Acquire())},{Private(w)},{weak.IsAlive}");
            GC.KeepAlive(w);GC.KeepAlive(points);GC.KeepAlive(ring);
        }
        using var scale=new StreamWriter(dir+"/scale.csv");
        scale.WriteLine("shape,N,G,M,slots,private,summary,primary,heapDelta,heapSample,buildNs,buildB,sweepNs,removeNs,removeB,shared,scan,retireNs,emptySummary,peakProcessB");
        foreach(int n in new[]{0,1,16,64,256,1024,4096,16384,65536,262144,1048576,2097152}){
            if(n>65536&&id is not ("S64Six" or "Key" or "Mask"))break;
            Scale(scale,"packed",n);
            if(n<=262144)Scale(scale,"isolated",n);
        }
        foreach(string name in new[]{"neighbors","collision","diagonal","layers","column","sheet","offset","remote","sparse","shared","distant"})
            Scale(scale,name,4096);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Scale(StreamWriter file,string shape,int n){
        var points=Input(shape,n);
        var w=World("Coarse");
        long h=Heap(),a=A(),t=GetTimestamp();w.SetCells(points,Occupied);
        var v=w.Publish();double build=Delta(GetTimestamp(),t);long bytes=A()-a;
        long sample=GC.GetTotalMemory(false)-h,live=Heap()-h;
        long priv=Private(w);int slots=Slots(w);
        int groups=points.Select(p=>Floor(p,10)).Distinct().Count(),parents=points.Select(p=>Floor(p,12)).Distinct().Count();
        var l=new Ledger();l.Include(v);
        t=GetTimestamp();long sum=0;
        foreach(var p in points)sum+=(int)v.GetCell(p);
        double sweep=Delta(GetTimestamp(),t);Require(sum==n,"sweep");
        a=A();t=GetTimestamp();if(n>0)w.Set(points[n/2],Empty);var next=w.Publish();
        double edit=Delta(GetTimestamp(),t);long editB=A()-a;
        int scan=w.Last.Rescanned;
        t=GetTimestamp();Retire(w,points);double retirement=Delta(GetTimestamp(),t);
        file.WriteLine($"{shape},{n},{groups},{parents},{slots},{priv},{Summary(v)},{l.bytes},{live},{sample},{build},{bytes},{sweep},{edit},{editB},{ReferenceEquals(v.Summary,next.Summary)},{scan},{retirement},{Summary(w.Acquire())},{System.Diagnostics.Process.GetCurrentProcess().PeakWorkingSet64}");
        file.Flush();
    }
}
