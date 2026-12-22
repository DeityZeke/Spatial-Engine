using Spatial.Next;
using static Scene;
using static Spatial.Next.PointOccupancy;
using System.Runtime.CompilerServices;

// Supplementary lifetime isolation. Only the writer, source points and ring cross collection boundaries.
static class Pressure
{
    static long Heap()=>GC.GetTotalMemory(true);
    static int Slots(OccupancyWorld w){
#if TABLE
        return w.maps?.Capacity??0;
#else
        return 0;
#endif
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Populate(OccupancyWorld w,GridPoint[] p,OccupancyView[] ring){
        w.SetCells(p,Occupied);w.Publish();
        for(int j=0;j<96;j++){
            if(ring.Length!=0)ring[j%ring.Length]=w.Acquire();
            w.Set(p[j],Empty);w.Publish();
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Retire(OccupancyWorld w,GridPoint[] p,int remaining){
        if(remaining==0)w.Set(p[^1],Empty);
        else w.SetCells(p.AsSpan(96,p.Length-97),Empty);
        w.Publish();
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeakReference Release(OccupancyView[] ring){
        var weak=new WeakReference(ring.Length>0?ring[0]:null);
        Array.Clear(ring);
        return weak;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static GridPoint[] Points(string layout,int n)=>Layout(layout,n).Select(Cell).ToArray();
    static void Main(string[] args){
        using var file=new StreamWriter(args[0]+"/pressure.csv");
        file.WriteLine("shape,n,history,slots,smallSlots,emptySlots,deltaLive,deltaSmall,deltaEmpty,deltaReleased,alloc,buildPeakSample,weakAlive");
        foreach(var shape in new[]{"sheet","diagonal"})
        foreach(int n in new[]{4096,65536})
        foreach(int h in new[]{0,1,8,32})Measure(shape,n,h);
        void Measure(string shape,int n,int h){
            var p=Points(shape,n);
            var ring=new OccupancyView[h];
            var w=new OccupancyWorld(Travel.Clip);
            long baseline=Heap(),a=GC.GetAllocatedBytesForCurrentThread();
            Populate(w,p,ring);
            long alloc=GC.GetAllocatedBytesForCurrentThread()-a;
            int slots=Slots(w);
            long sample=GC.GetTotalMemory(false)-baseline;
            long live=Heap()-baseline;
            Retire(w,p,1);
            int small=Slots(w);
            long one=Heap()-baseline;
            Retire(w,p,0);
            long none=Heap()-baseline;
            var weak=Release(ring);
            long release=Heap()-baseline;
            Require(!weak.IsAlive&&Slots(w)==0&&w.Acquire().Envelope==null,"release");
            file.WriteLine($"{shape},{n},{h},{slots},{small},{Slots(w)},{live},{one},{none},{release},{alloc},{sample},{weak.IsAlive}");
            GC.KeepAlive(p);GC.KeepAlive(ring);GC.KeepAlive(w);
        }
    }
}
