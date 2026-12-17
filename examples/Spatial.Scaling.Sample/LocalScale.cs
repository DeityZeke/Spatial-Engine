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
    // Forced collections are restricted to memory accounting, outside elapsed samples.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static object LocalLive(int width,bool port,int location)
    {
        long baseline=GC.GetTotalMemory(true);
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        var air=port?Channel(width):null;
        var flow=air==null?null:Adapt(air);
        long prepared=GC.GetTotalMemory(true);
        var h=port?ChannelHeat(air!,trace:false,locality:location):width==8?LocalRoom(location):
            new RoomHeat(4,new(-2*width,0,0),new(2*width,32,32),Empty,implicitAir:true,locality:location);
        if(flow!=null) h.Bind(flow,1);
        long construction=GC.GetAllocatedBytesForCurrentThread()-bytes;
        long built=GC.GetTotalMemory(true);
        h.Heater(1,port?new(-2,2,2):First,800);
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<(width==8?240:10);i++)
        {
            if(width==8 && i%10==0) Stimulus(h,1,i/10);
            h.Advance(.1);
        }
        long growth=GC.GetAllocatedBytesForCurrentThread()-before;
        long active=GC.GetTotalMemory(true);
        var history=h.Publish();
        long retained=GC.GetTotalMemory(true);
        long loh=RoomLoh();
        VerifyRoom(h);
        var row=new{width,location,h.ArcCapacity,port,construction,growth,upstream=prepared-baseline,initial=built-prepared,
            thermal=active-prepared,history=retained-active,complete=retained-baseline,loh,detail=Detail(h)};
        GC.KeepAlive(history);GC.KeepAlive(h);GC.KeepAlive(air);
        return row;
    }

    static object LocalExtent(int width,bool port,int n,int location)
    {
        var cpu=Host.TotalProcessorTime;
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        long prepare=0,build=0,step=0,publish=0,sample=0,registration=0;
        double checksum=0;
        long start=Stamp();
        RoomHeat h=null!;
        PortAir? air=null;
        for(int k=0;k<n;k++)
        {
            long t=Stamp();
            air=port?Channel(width):null;
            var flow=air==null?null:Adapt(air);
            long a=Stamp();
            h=port?ChannelHeat(air!,trace:false,locality:location):
                new RoomHeat(4,new(-2*width,0,0),new(2*width,32,32),Empty,implicitAir:true,locality:location);
            if(flow!=null) h.Bind(flow,1);
            long b=Stamp();
            h.Heater(1,port?new(-2,2,2):First,800);
            long c=Stamp();
            for(int i=0;i<10;i++) h.Advance(.1);
            long d=Stamp();
            var v=h.Publish();
            long e=Stamp();
            checksum+=v.Sample(First)+v.Joules(default,new(8,8,8));
            sample+=Stamp()-e;
            prepare+=a-t;build+=b-a;registration+=c-b;step+=d-c;publish+=e-d;
        }
        long total=Stamp()-start;
        long allocation=GC.GetAllocatedBytesForCurrentThread()-bytes;
        double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
        VerifyRoom(h);LocalBudget();
        return new{width,location,port,n,total,prepare,build,registration,step,publish,sample,allocation,cpuMs,checksum,
            detail=Detail(h),air=air==null?null:PortMetrics(air)};
    }


    static RoomHeat Topology(int target,int location,bool trace)
    {
        var h=new RoomHeat(4,new(-16,0,0),new(176,16,16),Empty,trace:trace,locality:location);
        h.Refine(default,4,true);
        h.Refine(new(-16,0,0),4,true);
        int more=(target-12+31)/63-2;
        for(int x=16;more>0;x+=16)
        {
            h.Refine(new(x,0,0),4,true);more--;
            for(int j=0;j<64 && more>0;j++,more--)
                h.Refine(new(x+4*(j%4),4*(j/4%4),4*(j/16)),1,true);
        }
        h.Refine(default,4);
        return h;
    }

    static object Neighborhood(int target,int location)
    {
        RoomPoint p=new(4,4,4);
        void Cycle(RoomHeat h)
        {
            h.Refine(p,1);h.CollapseUniform(p);
        }
        long baseline=GC.GetTotalMemory(true);
        var h=Topology(target,location,false);
        for(int i=0;i<3;i++) Cycle(h);
        long live=GC.GetTotalMemory(true)-baseline;
        int before=h.ArcCapacity;
        long[] split=new long[32],merge=new long[32],advance=new long[32],allocated=new long[32];
        var cpu=Host.TotalProcessorTime;
        long start=Stamp();
        for(int i=0;i<32;i++)
        {
            long b=GC.GetAllocatedBytesForCurrentThread(),t=Stamp();
            h.Refine(p,1);
            long c=Stamp();
            h.CollapseUniform(p);
            long d=Stamp();
            allocated[i]=GC.GetAllocatedBytesForCurrentThread()-b;
            h.Advance(.01);
            advance[i]=Stamp()-d;
            split[i]=c-t;merge[i]=d-c;
        }
        long elapsed=Stamp()-start;
        double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
        int after=h.ArcCapacity;
        Check(before==after,"retained capacity");
        var probe=Topology(target,location,true);
        probe.Work=new(){Prior=probe.Contacts};
        var original=probe.Identities().ToHashSet();
        probe.Refine(p,1);
        probe.VerifyConnections();
        var expanded=probe.Identities().ToHashSet();
        int removed=original.Except(expanded).Count(),added=expanded.Except(original).Count();
        Check(removed==6 && added==240,"fixed interior");
        var repair=probe.Work;
        if(location>0) Check(repair.Created==added && repair.Removed==removed,"surgical replace");
        probe.Work=new(){Prior=probe.Contacts};
        probe.CollapseUniform(p);probe.VerifyConnections();
        Check(original.SetEquals(probe.Identities()),"reversal");
        var inverse=probe.Work;
        if(location>0) Check(inverse.Created==removed && inverse.Removed==added,"surgical inverse");
        probe.Work=new();
        probe.Advance(.01);probe.Advance(.01);
        LocalBudget();
        return new{target,location,h.Count,h.Contacts,live,before,after,h.EdgeBytes,h.ListBytes,h.ScratchBytes,
            split,merge,advance,allocated,elapsed,cpuMs,removed,added,repair,inverse,eligibility=probe.Work};
    }
    static void LocalScale(string name)
    {
        List<object> rows=[],live=[],topology=[];
        foreach(int target in new[]{134,512,2048,8192,32768})
        foreach(int location in name[^1]=='1'?new[]{0,1,2}:new[]{2,1,0})
            topology.Add(Neighborhood(target,location));
        foreach(bool port in new[]{false,true})
        foreach(int location in name[^1]=='1'?new[]{0,1}:new[]{1,0})
        {
            int[] widths=port?[32,64,128]:[128,256,512];
            foreach(int width in widths)
            {
                LocalExtent(width,port,port?2:32,location);
                LocalLive(width,port,location);
            }
            for(int round=0;round<9;round++)
            for(int i=0;i<3;i++)
                rows.Add(LocalExtent(widths[(round+i)%3],port,port?1:64,location));
            foreach(int width in widths) live.Add(LocalLive(width,port,location));
        }
        foreach(int location in new[]{-1,-2,0,1,2,3})
        {
            LocalLive(8,false,location);
            live.Add(LocalLive(8,false,location));
        }
        LocalBudget();
        Save(name,new{topology,rows,live,checks,Stopwatch.Frequency,Host.PeakWorkingSet64});
        Console.WriteLine($"LOCAL SCALE PASS {checks}");
    }
}
