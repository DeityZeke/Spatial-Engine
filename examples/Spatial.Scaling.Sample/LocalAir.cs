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

    static void LocalAir(string name)
    {
        long t=Stamp();
        var air=Channel(32);
        long built=Stamp();
        var flow=Adapt(air);
        long adapted=Stamp();
        long samples=air.Samples;
        var owner=air.Owner.ToArray();
        var rates=air.Rates.ToArray();
        var tape=new RoomHeat.Tape();
        RoomHeat[] ChannelTrio(double start)
        {
            var trio=Trio(m=>ChannelHeat(air,4,true,start,m),tape);
            foreach(var h in trio) h.Bind(flow,1);
            return trio;
        }
        var uniform=ChannelTrio(27);
        double drift=0;
        foreach(var h in uniform) h.Refine(new(-22,2,2),4);
        for(int i=0;i<60;i++)
        {
            Together(uniform,tape,1);
            SameView(uniform);
            foreach(var cell in uniform[0].Publish().Cells)
                drift=Math.Max(drift,Math.Abs(cell.Temperature-27));
        }
        Check(drift<=1e-6 && uniform.All(h=>h.Merges>=1),"air uniform and retreat");
        var fields=ChannelTrio(20);
        void Prepare(RoomHeat h,int i)
        {
            if(i==0) h.Heater(1,new(-22,2,2),800);
            if(i==6) h.Heater(1,new(-2,2,2),800);
            if(i==12) h.Remove(1);
            h.Bind(flow,i<8?1:i<16?2:.5);
        }
        var archived=All(All(Load(Path.GetFullPath("docs/evidence/sandbox.5c/roomReplay2")),"rows")[2],"trace");
        for(int i=0;i<24;i++)
        {
            foreach(var h in fields) Prepare(h,i);
            Together(fields,tape,1);
            SameView(fields);
            Check(fields[0].Publish().Sample(new(6,2,2))==V(archived[i],"downstream") &&
                fields[0].Boundary==V(archived[i],"Boundary"),"archived transfer");
        }
        List<object> rows=[];
        for(int round=-2;round<6;round++)
        for(int i=0;i<3;i++)
        {
            int location=(i+round+3)%3;
            var cpu=Host.TotalProcessorTime;
            long before=GC.GetAllocatedBytesForCurrentThread();
            long start=Stamp();
            var h=ChannelHeat(air,4,true,20,location);
            h.Work=new(){Prior=h.Contacts};
            h.Bind(flow,1);
            long ready=Stamp(),advance=0,pub=0,read=0;
            double checksum=0;
            for(int j=0;j<24;j++)
            {
                Prepare(h,j);
                long a=Stamp();
                h.Advance(1);
                long b=Stamp();
                var v=h.Publish();
                long c=Stamp();
                checksum+=v.Sample(new(6,2,2))+v.Joules(new(4,-16,-16),new(64,16,16));
                read+=Stamp()-c;pub+=c-b;advance+=b-a;
            }
            long total=Stamp()-start;
            if(round>=0) rows.Add(new{location,round,checksum,total,advance,pub,read,setup=ready-start,
                bytes=GC.GetAllocatedBytesForCurrentThread()-before,cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds,
                data=LocalDetail(h)});
            VerifyRoom(h);
        }
        Check(air.Samples==samples && owner.SequenceEqual(air.Owner) && rates.SequenceEqual(air.Rates)
            && air.Leaves.Count==536,"unchanged prepared rates");
        LocalBudget();
        Save(name,new{checks,rows,tape.Words,tape.Reconstructions,drift,uniform=uniform.Select(LocalDetail),
            fields=fields.Select(LocalDetail),air=PortMetrics(air),preparation=built-t,adapter=adapted-built,
            extraSamples=air.Samples-samples,Stopwatch.Frequency,Host.PeakWorkingSet64});
        Console.WriteLine($"LOCAL AIR PASS {checks}");
    }
}
