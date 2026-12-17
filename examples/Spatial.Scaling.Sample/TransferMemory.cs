using static SpatialLab.Scaling.HeaterRoom;
using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static PortAir Island(int d)
    {
        var world=new WindScene(new(-4,0,4,4,8,1){Inlet=0},1,4);
        world.Publish();
        return new(WebCase.Scene("island",world,true),new(default,8,4,4),1,false,
            stop:true,transfer:d,circuit:1);
    }

    // A prescribed closed four-face circulation. Outside the patch air is known,
    // motionless and at ambient. This does not extend the global projection.
    static RoomFlow LocalLoop(PortConsumer reader)
    {
        var observation=reader.Room();
        return new(observation.Geometry,4,observation.Routes.ToArray())
            {ClosedIsland=true,Supply=observation.Supply};
    }

    static RoomHeat Enclosure(int width,PortAir a)=>new(4,new(-2*width,0,0),new(2*width,32,32),
        a.Geometry,4,implicitAir:true);

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static object MovementLive(int width,int d,bool island)
    {
        long baseline=GC.GetTotalMemory(true);
        long start=GC.GetAllocatedBytesForCurrentThread();
        var scene=island?null:ChannelScene(width);
        long world=GC.GetTotalMemory(true);
        var air=island?Island(d):new PortAir(scene!,new(new(-width/2,-4,-4),width,8,8),1,true,transfer:Math.Min(d,2));
        long produced=GC.GetTotalMemory(true);
        long construction=GC.GetAllocatedBytesForCurrentThread()-start;
        var reader=new PortConsumer(air);
        var flow=island?LocalLoop(reader):reader.Room(d==3);
        long prepared=GC.GetTotalMemory(true);
        long preparation=GC.GetAllocatedBytesForCurrentThread()-start;
        var h=island?Enclosure(width,air):ChannelHeat(air,trace:false);
        long before=GC.GetTotalMemory(true);
        h.Bind(flow,1);
        long bound=GC.GetTotalMemory(true);
        long init=GC.GetAllocatedBytesForCurrentThread()-start;
        h.Heater(1,island?new(14,2,2):new(-2,2,2),800);
        for(int i=0;i<10;i++) h.Advance(.1);
        long growth=GC.GetAllocatedBytesForCurrentThread()-start-init;
        long active=GC.GetTotalMemory(true);
        var history=h.Publish();
        long retained=GC.GetTotalMemory(true);
        long loh=RoomLoh();
        VerifyRoom(h);
        var reference=d==0?air:island?Island(0):Channel(width);
        var row=new{width,d,island,construction,preparation,init,growth,occupancy=world-baseline,
            producer=produced-world,adapter=prepared-produced,upstream=prepared-world,initial=before-prepared,
            binding=bound-before,thermal=active-prepared,history=retained-active,complete=retained-baseline,loh,
            leafCapacity=air.Leaves.Capacity,routeCount=flow.Routes.Length,h.StreamPayload,h.Remembered,
            h.EndpointHits,h.EndpointMisses,detail=Detail(h),demand=Demand(h,reference,reader)};
        GC.KeepAlive(history);GC.KeepAlive(h);GC.KeepAlive(air);GC.KeepAlive(scene);
        return row;
    }

    static object MovementExtent(int width,int d,bool island,int n,int window)
    {
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        var cpu=Host.TotalProcessorTime;
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        long prepare=0,build=0,step=0,publish=0,sample=0,bind=0,projection=0,transfer=0,wind=0,partition=0;
        double checksum=0;
        long start=Stamp();
        RoomHeat h=null!;
        for(int k=0;k<n;k++)
        {
            long t=Stamp();
            var air=island?Island(d):Channel(width,Math.Min(d,2));
            var reader=new PortConsumer(air);
            var flow=island?LocalLoop(reader):reader.Room(d==3);
            long a=Stamp();
            h=island?Enclosure(width,air):ChannelHeat(air,trace:false);
            long b=Stamp();
            h.Bind(flow,1);
            h.Heater(1,island?new(14,2,2):new(-2,2,2),800);
            long c=Stamp();
            for(int i=0;i<10;i++) h.Advance(.1);
            long p=Stamp();
            var v=h.Publish();
            long r=Stamp();
            checksum+=v.Sample(First)+v.Joules(default,new(8,8,8));
            sample+=Stamp()-r;
            prepare+=a-t;build+=b-a;bind+=c-b;step+=p-c;publish+=r-p;
            projection+=air.ProjectionTicks;transfer+=air.LiftTicks;wind+=air.WindTicks;
            partition+=air.PartitionTicks+air.BoundaryTicks;
        }
        long total=Stamp()-start;
        long allocation=GC.GetAllocatedBytesForCurrentThread()-bytes;
        double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
        VerifyRoom(h);TransferBudget();
        return new{width,d,island,n,window,total,prepare,build,bind,step,publish,sample,allocation,cpuMs,checksum,
            projection,transfer,wind,partition,h.Count,h.Streams,h.Residual,h.Boundary,h.Steps,
            g0=GC.CollectionCount(0)-g0,g1=GC.CollectionCount(1)-g1,g2=GC.CollectionCount(2)-g2};
    }

    static void TransferMemory(string name)
    {
        List<object> live=[],rows=[];
        bool first=name.EndsWith('1');
        foreach(bool island in new[]{true,false})
        {
            var lanes=(from width in island?new[]{128,256,512}:new[]{32,64,128}
                from d in Enumerable.Range(0,island?3:width==32?4:3) select (width,d)).ToList();
            if(!first) lanes.Reverse();
            long t=Stamp();
            do foreach(var (width,d) in lanes) MovementExtent(width,d,island,island?32:2,-1);
            while(Stopwatch.GetElapsedTime(t).TotalSeconds<2);
            for(int w=0;w<9;w++)
            for(int i=0;i<lanes.Count;i++)
            {
                var (width,d)=lanes[(w+(w%2==0?i:lanes.Count-1-i))%lanes.Count];
                rows.Add(MovementExtent(width,d,island,island?96:4,w));
            }
            foreach(var (width,d) in lanes) live.Add(MovementLive(width,d,island));
            Save(name,new{rows,live,checks,Host.PeakWorkingSet64,Stopwatch.Frequency});
        }
        Console.WriteLine($"TRANSFER MEMORY PASS {name}");
    }
}
