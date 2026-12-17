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

    static void RoomReplay(string name)
    {
        List<object> rows=[];
        long t=Stamp();
        var air=Channel(32);
        long prepared=Stamp();
        var flow=Adapt(air);
        long mapped=Stamp();
        long samples=air.Samples;
        var owners=air.Owner.ToArray();
        var rates=air.Rates.ToArray();
        Check(air.Leaves.Count==536,"air unknowns");
        var uniform=ChannelHeat(air,start:27);
        uniform.Bind(flow,1);
        double drift=0;
        for(int i=0;i<60;i++)
        {
            uniform.Advance(1);
            VerifyRoom(uniform);
            foreach(var cell in uniform.Publish().Cells)
                drift=Math.Max(drift,Math.Abs(cell.Temperature-27));
        }
        Check(drift<=1e-6,"60 second uniform");
        foreach(int m in new[]{2,3,4})
        {
            var cpu=Host.TotalProcessorTime;
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            long begin=Stamp();
            var h=ChannelHeat(air,m);
            long built=Stamp();
            h.Bind(flow,1);
            long bound=Stamp();
            List<object> trace=[];
            long publish=0,observe=0,advance=0,worst=0;
            for(int i=0;i<24;i++)
            {
                if(i==0) h.Heater(1,new(-22,2,2),800);
                if(i==6) h.Heater(1,new(-2,2,2),800);
                if(i==12) h.Remove(1);
                double strength=i<8?1:i<16?2:.5;
                h.Bind(flow,strength);
                long a=Stamp();
                h.Advance(1);
                long b=Stamp();
                var v=h.Publish();
                long c=Stamp();
                double downstream=v.Sample(new(6,2,2)),joules=v.Joules(new(4,-16,-16),new(64,16,16));
                observe+=Stamp()-c;
                publish+=c-b;advance+=b-a;worst=Math.Max(worst,b-a);
                trace.Add(new{sec=i+1,strength,h.Count,h.Steps,h.Input,h.Boundary,h.Residual,h.Bindings,
                    h.SourceSplits,h.TransferSplits,h.Merges,downstream,joules,unknowns=air.Leaves.Count});
                VerifyRoom(h);
            }
            long total=Stamp()-begin;
            rows.Add(new{m,trace,total,advance,worst,build=built-begin,bind=bound-built,publish,observe,
                allocation=GC.GetAllocatedBytesForCurrentThread()-bytes,cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds,
                h.Ticks,detail=Detail(h)});
            Check(Math.Abs(h.Input-9600)<=h.Tolerance && (m==2 || h.SourceSplits+h.TransferSplits>0),$"heat changed C{m} {h.Input:R} J, {h.SourceSplits+h.TransferSplits} splits");
            RoomBudget();
        }
        Check(owners.SequenceEqual(air.Owner) && rates.SequenceEqual(air.Rates) && air.Samples==samples &&
            air.Leaves.Count==536,"unchanged air");
        Save(name,new{checks,rows,drift,uniform=Detail(uniform),air=PortMetrics(air),
            preparation=prepared-t,adapter=mapped-prepared,extraSamples=air.Samples-samples,
            Stopwatch.Frequency,Host.PeakWorkingSet64});
        Console.WriteLine($"ROOM REPLAY PASS {checks}");
    }

    // Forced collections are restricted to memory accounting, outside elapsed samples.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static object RoomLive(int width,bool port,int mode=4)
    {
        long baseline=GC.GetTotalMemory(true);
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        var air=port?Channel(width):null;
        var flow=air==null?null:Adapt(air);
        long prepared=GC.GetTotalMemory(true);
        var h=port?ChannelHeat(air!,mode,false):width==8?Create(mode):
            new RoomHeat(4,new(-2*width,0,0),new(2*width,32,32),Empty,implicitAir:true);
        if(flow!=null) h.Bind(flow,1);
        long construction=GC.GetAllocatedBytesForCurrentThread()-bytes;
        long built=GC.GetTotalMemory(true);
        h.Heater(1,port?new(-2,2,2):First,800);
        long before=GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<(width==8?60:10);i++) h.Advance(.1);
        long growth=GC.GetAllocatedBytesForCurrentThread()-before;
        long active=GC.GetTotalMemory(true);
        var history=h.Publish();
        long retained=GC.GetTotalMemory(true);
        long loh=RoomLoh();
        VerifyRoom(h);
        var row=new{width,mode,port,construction,growth,upstream=prepared-baseline,initial=built-prepared,
            thermal=active-prepared,history=retained-active,complete=retained-baseline,loh,detail=Detail(h)};
        GC.KeepAlive(history);GC.KeepAlive(h);GC.KeepAlive(air);
        return row;
    }

    static object ExtentWindow(int width,bool port,int n)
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
            h=port?ChannelHeat(air!,trace:false):
                new RoomHeat(4,new(-2*width,0,0),new(2*width,32,32),Empty,implicitAir:true);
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
        VerifyRoom(h);RoomBudget();
        return new{width,port,n,total,prepare,build,registration,step,publish,sample,allocation,cpuMs,checksum,
            detail=Detail(h),air=air==null?null:PortMetrics(air)};
    }

    static void RoomMemory(string name)
    {
        List<object> rows=[],live=[];
        foreach(bool port in new[]{false,true})
        {
            int[] lengths=port?[32,64,128]:[128,256,512];
            foreach(int width in lengths)
            {
                ExtentWindow(width,port,port?2:32);
                RoomLive(width,port);
            }
            for(int round=0;round<9;round++)
            for(int i=0;i<3;i++)
            {
                int index=(round+i+(name[^1]=='1'?0:1))%3;
                rows.Add(ExtentWindow(lengths[index],port,port?1:64));
            }
            foreach(int width in lengths) live.Add(RoomLive(width,port));
        }
        for(int i=0;i<5;i++)
        {
            RoomLive(8,false,i);
            live.Add(RoomLive(8,false,i));
        }
        RoomBudget();
        Save(name,new{rows,live,Stopwatch.Frequency,Host.PeakWorkingSet64});
        Console.WriteLine($"ROOM MEMORY PASS {checks}");
    }
}
