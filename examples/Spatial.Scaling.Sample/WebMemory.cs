using System.Diagnostics;
using System.Runtime.CompilerServices;
using SpatialLab.Scaling;
using SpatialLab.Flow;
internal static partial class Program
{
    static long CollectLive()
    {
        GC.Collect(2,GCCollectionMode.Forced,true,true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2,GCCollectionMode.Forced,true,true);
        return GC.GetTotalMemory(false);
    }
    private sealed class Resident
    {
        public long Empty,Inputs,WriterAndReader,Reader,Two,Released,End,Traffic,PeakProcess,Loh,Heap,Fragmentation,Payload,TraceCapacity;
    }
    static object MakeReader(WebBuild build,int mode)=>mode switch{
        0=>build.Dense,1=>new BlockField(build),2=>new WindWeb(build,false),3=>new WindWeb(build),_=>throw new ArgumentException()};
    [MethodImpl(MethodImplOptions.NoInlining)]
    static object Publish(WebCase scene,int d,int mode,Resident r)
    {
        long start=GC.GetAllocatedBytesForCurrentThread();
        var b=scene.Solve(d,mode>=2);
        object reader=MakeReader(b,mode);
        r.Traffic=GC.GetAllocatedBytesForCurrentThread()-start;
        r.WriterAndReader=CollectLive();
        r.Payload=reader is WebField f?f.Payload:b.Dense.PayloadBytes;
        r.TraceCapacity=(long)(b.Log?.Records.Capacity??0)*Unsafe.SizeOf<WindMark>();
        GC.KeepAlive(b);
        return reader;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static object Current(string name,int d,int mode,Resident r)
    {
        var s=WebFixtures.Make(name);
        r.Inputs=CollectLive();
        var reader=Publish(s,d,mode,r);
        GC.KeepAlive(s);
        return reader;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static long History(object old,int d,int mode)
    {
        var s=old is WebField f?new WebCase("prior",f.Box,f.Geometry,f.Flow):
            old is DownstreamView v?new WebCase("prior",v.Box,v.Geometry,v.Flow):throw new InvalidOperationException();
        var next=Publish(s,d==3?16:3,mode,new Resident());
        long live=CollectLive();
        GC.KeepAlive(next);GC.KeepAlive(old);
        return live;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Hold(string name,int d,int mode,Resident r)
    {
        object reader=Current(name,d,mode,r);
        r.Reader=CollectLive();
        var info=GC.GetGCMemoryInfo();
        r.Heap=info.HeapSizeBytes;r.Fragmentation=info.FragmentedBytes;r.Loh=info.GenerationInfo[3].SizeAfterBytes;
        r.Two=History(reader,d,mode);
        r.Released=CollectLive();
        var p=new System.Numerics.Vector3(.5f,.5f,.5f);
        var sample=reader is WebField f?f.Sample(p):((DownstreamView)reader).Sample(p);
        if(sample.State==AirState.Unresolved) throw new InvalidDataException("released reader");
        GC.KeepAlive(reader);
    }
    static void WebMemory(int round)
    {
        List<object> rows=[];
        for(int j=0;j<4;j++) Hold("empty16",16,j,new());
        foreach(string name in new[]{"ordinary","empty64","wall","posts","checker","sparse","dense","tall"})
        foreach(int d in new[]{16,3})
        for(int j=0;j<4;j++)
        {
            int mode=(j+round)%4;
            Resident r=new();
            r.Empty=CollectLive();
            Hold(name,d,mode,r);
            r.End=CollectLive();
            Host.Refresh(); r.PeakProcess=Host.PeakWorkingSet64;
            rows.Add(new{name,d,mode,r,reader=r.Reader-r.Empty,increment=r.Reader-r.Inputs,owner=r.WriterAndReader-r.Empty,
                historical=r.Two-r.Reader,after=r.Released-r.Reader,residual=r.End-r.Empty});
        }
        Save("resident"+round,new{round,Host.Id,rows});
        Console.WriteLine($"PASS memory {round} rows={rows.Count} markBytes={Unsafe.SizeOf<WindMark>()}");
    }
}
