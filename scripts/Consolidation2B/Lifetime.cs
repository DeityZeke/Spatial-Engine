using System.Runtime.CompilerServices;
namespace Baseline;

static partial class Program
{
    static long Live(){ GC.Collect(); GC.WaitForPendingFinalizers(); return GC.GetTotalMemory(true); }

    static void Memory()
    {
        _=Exposure.Scene("wall"); _=Duct.Air(1);
        var warm=new Room(true);
        for(int i=0;i<8;i++)warm.Tick(Input.Observed,Input.Observed);
        foreach(bool skip in new[]{worker==1,worker!=1})
        foreach(bool coupled in new[]{false,true}) Hold(skip,coupled);
        var geom=Exposure.Scene("opening").Acquire();
        var list=new Exposure[512];
        long start=Live();
        for(int i=0;i<list.Length;i++)list[i]=new Exposure(geom);
        long lanes=Live()-start;
        Log(new{kind="frontiers",count=list.Length,lanes});
        GC.KeepAlive(list);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Hold(bool skip,bool coupled)
    {
        long init=Live(), alloc=Bytes();
        var room=new Room(skip);
        long created=Live()-init;
        var held=new SmokeView[8];
        Input mode=coupled?Input.Observed:Input.None;
        for(int i=0;i<8;i++)
        {
            held[i]=room.Plume;
            room.Tick(mode,mode);
        }
        long traffic=Bytes()-alloc;
        long with=Live()-init;
        Array.Clear(held);
        long now=Live()-init;
        Log(new{kind="retention",skip,coupled,created,traffic,withHistory=with,current=now,released=with-now,
            room.Smoke.EdgeCapacityBytes,room.Smoke.ScratchBytes,room.Smoke.ExteriorCells});
        GC.KeepAlive(room);GC.KeepAlive(held);
    }

    static void Replay()
    {
        foreach(bool paced in new[]{false,true})
        foreach(bool skip in new[]{worker%2==1,worker%2==0})
        {
            long before=Bytes(),start=Now();
            var room=new Room(skip){CarrierEnabled=true};
            long load=Now()-start,loadBytes=Bytes()-before;
            const int count=120;
            var steps=new long[count];
            var cpu=Host.TotalProcessorTime;
            var pause=GC.GetTotalPauseDuration();
            int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
            long initial=Bytes(),t0=Now();
            for(int i=0;i<count;i++)
            {
                if(paced)
                {
                    double wait=(t0+i*Stopwatch.Frequency/40-Now())*1000d/Stopwatch.Frequency;
                    if(wait>0) Thread.Sleep(TimeSpan.FromMilliseconds(wait));
                }
                long t=Now();
                if(i==40)room.Door(false);
                if(i==80){room.Door(true);room.SetSource(false);}
                room.Tick(i<100?Input.Observed:Input.None,Input.Observed);
                steps[i]=Now()-t;
            }
            long elapsed=Now()-t0, traffic=Bytes()-initial;
            double ms=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
            var ledger=room.Plume.Ledger;
            Check(Math.Abs(ledger.Residual)<=1e-8 && room.Heat.Acquire().Measure().AbsoluteErrorJ<=1e-8,"joint ledger");
            Log(new{kind="joint",skip,paced,elapsed,traffic,load,loadBytes,ms,steps,ledger,room.Queries,
                room.Smoke.TemperatureReads,room.Smoke.Samples,room.Smoke.ExteriorContacts,room.Smoke.ExteriorCellsChecked,
                room.Smoke.Records,room.Publications,room.DuctRight,room.DuctLeft,room.DuctNet,
                g0=GC.CollectionCount(0)-a,g1=GC.CollectionCount(1)-b,g2=GC.CollectionCount(2)-c,
                pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds});
        }
    }
}
