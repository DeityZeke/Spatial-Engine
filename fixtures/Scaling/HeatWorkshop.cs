using System.Diagnostics;
using SpatialLab.Downstream;
using SpatialLab.Thermal;

namespace SpatialLab.Scaling;

internal sealed class HeatWorkshop
{
    readonly WindScene world=new(new(-32,-8,64,32,64,1){Inlet=-32},1,4);
    internal readonly HeatExperiment E;
    internal int Door {get;private set;}
    internal static readonly DomainPoint Heater=new(-12.5,2.5,-1.5);
    internal HeatWorkshop(int material=1,double inside=30,double outside=20)
    {
        for(int z=-32;z<32;z++) for(int x=-32;x<32;x++) for(int y=-8;y<24;y++)
            if(SandboxSeed.Seed(new(x,y,z))) world.World.StageCell(new(x,y,z),true);
        world.Publish();
        E=new(WebCase.Scene("shop",world),p=>HeatExperiment.Inside(p)?inside:outside,material:material);
    }
    internal void SetDoor(int door)
    {
        if(door==Door) return;
        for(int y=1;y<=3;y++) for(int z=-2;z<=-1;z++)
            world.World.StageCell(new(-14,y,z),door==0 || door==2 && z==-1);
        world.Publish();
        E.Edit(WebCase.Scene("shop",world));
        Door=door;
    }
    internal static readonly string[] Stages=["calm","closed","open","reverse","removed","shut","partial","strong","vary"];
    internal static double Speed(int stage,int frame)=>stage switch{
        0=>0,1=>1,7=>10,8=>1+4*(1+Math.Sin(frame*Math.PI/10)),_=>5};
    internal static int Axis(int stage)=>stage<3?1:-1;
    internal void Begin(int stage)
    {
        switch(stage)
        {
            case 0:E.Field.RegisterSource(1,Heater,5000);break;
            case 2:SetDoor(1);break;
            case 3:E.Field.MoveSource(1,new(-10.5,2.5,-1.5));break;
            case 4:E.Field.RemoveSource(1);break;
            case 5:SetDoor(0);break;
            case 6:SetDoor(2);break;
        }
    }

    // Synchronous deterministic replay called by the Godot host. Cold map construction
    // is recorded separately. Each stage includes its edit and the first required solve.
    internal static object Replay(int round)
    {
        var timer=Stopwatch.StartNew();
        using var process=Process.GetCurrentProcess();
        List<object> rows=[];
        long total=0;
        for(int j=0;j<4;j++)
        {
            int model=(j+round-1)%4;
            long cold=Stopwatch.GetTimestamp();
            var shop=new HeatWorkshop();
            var e=shop.E;
            var field=e.Field;
            long create=Stopwatch.GetTimestamp()-cold;
            for(int stage=0;stage<Stages.Length;stage++)
            {
                long[] latency=new long[20];
                var gc=Enumerable.Range(0,3).Select(GC.CollectionCount).ToArray();
                long pause=GC.GetTotalPauseDuration().Ticks;
                long cpu=process.TotalProcessorTime.Ticks;
                long alloc=GC.GetAllocatedBytesForCurrentThread();
                long start=Stopwatch.GetTimestamp();
                long wind=e.WeatherTicks,faces=e.FaceTicks,queries=e.Samples,builds=e.Builds;
                long pub=0,sample=0,advance=0;
                double sum=0;
                long before=field.Substeps;
                shop.Begin(stage);
                long edit=Stopwatch.GetTimestamp()-start;
                for(int i=0;i<20;i++)
                {
                    long t=Stopwatch.GetTimestamp();
                    double speed=Speed(stage,i);
                    var flux=e.Prepare(model,Axis(stage));
                    long u=Stopwatch.GetTimestamp();
                    field.Transport(flux,speed,.1,20);
                    long p=Stopwatch.GetTimestamp();
                    var v=field.Publish();
                    long s=Stopwatch.GetTimestamp();
                    for(int k=0;k<512;k++) sum+=v.Sample(e.Center((k*257+i)%e.Grid.Count));
                    long end=Stopwatch.GetTimestamp();
                    advance+=p-u;pub+=s-p;sample+=end-s;latency[i]=end-t;
                }
                long elapsed=Stopwatch.GetTimestamp()-start;
                alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
                cpu=process.TotalProcessorTime.Ticks-cpu;
                pause=GC.GetTotalPauseDuration().Ticks-pause;
                for(int generation=0;generation<3;generation++) gc[generation]=GC.CollectionCount(generation)-gc[generation];
                long steps=field.Substeps-before;
                total+=steps;
                var m=field.Acquire().Measure();
                rows.Add(new{model,stage,name=Stages[stage],create,edit,elapsed,latency,alloc,cpu,pause,gc,advance,pub,sample,
                    steps,sum,m,wind=e.WeatherTicks-wind,faces=e.FaceTicks-faces,queries=e.Samples-queries,builds=e.Builds-builds});
                process.Refresh();
                if(timer.Elapsed.TotalMinutes>=15 || total>200000 || process.WorkingSet64>3L<<30 ||
                    Math.Abs(field.SimulationSeconds-(stage+1)*2)>1e-8 || m.AbsoluteErrorJ>Math.Max(1e-7,m.InitialJ*1e-9))
                    throw new InvalidOperationException("Replay gate");
            }
        }
        return new{round,rows,total,Stopwatch.Frequency};
    }
}
