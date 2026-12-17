using System.Diagnostics;
using SpatialLab.Smoke;
using System.Runtime.CompilerServices;

internal static partial class Program
{
    static (int lane,Discharge law) CostKey(char key)=>key switch
    {
        'R' or '0'=>(0,Discharge.Passive),'1'=>(1,Discharge.Passive),
        '2'=>(3,Discharge.Local),'S'=>(3,Discharge.Sealed),_=>(3,Discharge.Passive)
    };
    static void PortCosts()
    {
        int worker=task[^1]-'1';
        const string keys="0132SR";
        var central=Fixture("deep");var offset=Fixture("offset");var pair=Fixture("pair");
        var starts=Models.ToDictionary(i=>i,i=>File.ReadAllBytes(StartPath(i,1024)));
        List<object> windows=[],warm=[],phases=[];
        double Trial(char key,int w,int slot,bool trace=false)
        {
            var (lane,law)=CostKey(key);
            long a=Stamp();
            var f=SmokeField.LoadStart(new MemoryStream(starts[lane]),trace);
            long restore=Stamp()-a;
            var times=new long[48];var steps=new long[48];var bind=new long[48];
            double sum=0;
            long publish=0,point=0,region=0,remove=0;
            var cpu=Host.TotalProcessorTime;
            var pauses=GC.GetTotalPauseDuration();
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long alloc=Bytes(),begin=Stamp();
            for(int k=0;k<48;k++)
            {
                long t=Stamp();
                if(law!=Discharge.Sealed && k is 0 or 12 or 16 or 28 or 32 or 40)
                {
                    f.Bind(law,k switch{0=>central,16=>offset,32=>pair,40=>pair.AsSpan(0,1),_=>[]});
                    bind[k]=Stamp()-t;
                }
                if(k==8){Off(f);remove=Stamp()-t;}
                long s=Stamp();f.Advance(.25);long p=Stamp();
                var v=f.Publish();long q=Stamp();
                v.Read(new(1,31,1),out var c);sum+=c.Concentration;
                if(v.Ventilation is {} exterior)sum+=exterior.Concentration(new(0,35,0));
                long b=Stamp();sum+=v.Quantity(new(-8,24,-8),new(8,32,8));
                long end=Stamp();
                times[k]=end-t;steps[k]=p-s;publish+=q-p;point+=b-q;region+=end-b;
            }
            long elapsed=Stamp()-begin,allocated=Bytes()-alloc;
            double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
            if(w>=0)windows.Add(new{w,slot,key,lane,law,restore,elapsed,cpuMs,allocated,times,steps,bind,remove,
                publish,point,region,sum,g0=GC.CollectionCount(0)-g0,g1=GC.CollectionCount(1)-g1,
                g2=GC.CollectionCount(2)-g2,pause=(GC.GetTotalPauseDuration()-pauses).TotalMilliseconds,loh=Loh()});
            if(trace)phases.Add(new{key,f.Ticks,f.ExteriorTicks,f.ExteriorContacts,f.Splits,f.Merges,
                f.Links,f.PeakEdges,f.EdgeCapacityBytes,f.Steps,error=BalanceCheck(f.Publish()),sum});
            return elapsed*1000d/Stopwatch.Frequency;
        }
        char Key(int i,int w)=>keys[((w%2==0?i:5-i)+worker*2+w)%6];
        for(int i=0;i<6;i++)
        {
            var key=Key(i,0);
            var trials=new List<double>();long t=Stamp();bool stable=false;
            while(trials.Count<20 && Stopwatch.GetElapsedTime(t).TotalSeconds<10)
            {
                trials.Add(Trial(key,-1,i));
                if(trials.Count>=4&&trials.TakeLast(3).Max()<=1.15*trials.TakeLast(3).Min()){stable=true;break;}
            }
            warm.Add(new{key,trials,stable});Budget();
        }
        for(int w=0;w<5;w++)for(int i=0;i<6;i++)
        {
            double span=0;
            do span+=Trial(Key(i,w),w,i);while(span<100);
            Budget();
        }
        foreach(char key in keys)Trial(key,-1,0,true);
        Archive(new{warm,windows,phases,System.Runtime.GCSettings.IsServerGC,Environment.Version});
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static object PortMemory(int lane,int height,bool longRun)
    {
        var samples=new List<object>(8);
        var hatch=Fixture("deep");
        long empty=GC.GetTotalMemory(true),allocation=Bytes(),start=Stamp();
        var f=Load(lane);
        long load=Stamp()-start;
        void Measure(string stage,long ticks)
        {
            long live=GC.GetTotalMemory(true)-empty;
            var v=f.Publish();
            long history=GC.GetTotalMemory(true)-empty-live;
            samples.Add(new{stage,ticks,live,history,traffic=Bytes()-allocation,v.RoomQuantity,
                exterior=v.Ventilation?.Inventory??0,error=BalanceCheck(v),f.Records,f.Links,f.EdgeCapacityBytes,
                f.ExteriorCells,f.EstimatedBytes,f.PeakEdges,f.PeakRecords,v.Ledger,loh=Loh()});
            GC.KeepAlive(v);Budget();
        }
        Measure("loaded",load);
        start=Stamp();f.Bind(Discharge.Passive,hatch,height);
        Measure("bind",Stamp()-start);
        void Period(string name,int ticks)
        {
            long t=Stamp();
            for(int k=0;k<ticks;k++)f.Advance(.025);
            Measure(name,Stamp()-t);
        }
        Period("early",10);
        if(longRun)
        {
            Off(f);Period("vent",800);
            f.Bind(Discharge.Sealed,[],height);Period("settle",160);
            // Capacity-only stress, separate from natural clearance.
            f.Decay=1;Period("explicit loss",1200);Period("idle",160);
        }
        GC.KeepAlive(f);return new{lane,height,samples};
    }
    static void PortOwners()
    {
        var rows=new List<object>();
        foreach(int lane in task.EndsWith('1')?Models:Models.Reverse())
        {
            PortMemory(lane,16,false);
            foreach(int h in task.EndsWith('1')?new[]{16,32}:new[]{32,16})
                rows.Add(PortMemory(lane,h,h==16));
        }
        Archive(rows);
    }
}
