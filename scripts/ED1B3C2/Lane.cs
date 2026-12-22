// Compiled under three isolated aliases. Matched 3C Run loop, no reflective hot calls.
using System.Diagnostics;
using static System.Diagnostics.Stopwatch;
using static Measure;

static class Lane
{
    static readonly Process Self=Process.GetCurrentProcess();
    static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
    static double Ms(long ticks)=>ticks*1000d/Frequency;

    public static (double sum,double store) Run(Job job,string lane,Input input,string prefix,StreamWriter log)
    {
        bool events=job.Activity>0,owned=!lane.StartsWith("Bare",StringComparison.Ordinal);
        int n=job.N,k=job.Count,Steps=job.Activity==3?16:160;
        double h=n==64||job.Activity==3?1:37.5;
        var scheme=n==64?Scheme.T0:Scheme.T2;
        long state=0,scratch=0,retained=0,checks=0;
        InventoryProfile? profile=job.Trace&&(events||job.Name=="audit")?new():null;
        double sum=0,storage=0;
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        double pause=GC.GetTotalPauseDuration().TotalMilliseconds,cpu=Self.TotalProcessorTime.TotalMilliseconds;
        var schedule=events?input.Events.Select(e=>new Episode(e.id,(ExchangeKind)e.kind,e.cell,e.start,e.end,e.rate,e.initial,e.capacity)).ToArray():[];
        long alloc=Bytes(),start=GetTimestamp();
        var grid=SectionGrid.Flat(n,n,h,h);
        var bare=!owned?new Scalar[k]:null;
        var active=owned?new Inventory[k]:null;
        for(int i=0;i<k;i++)
        {
            if(owned)
            {
                var q=active![i]=new(new("q"+i,grid!,scheme,schedule),input.Values[i]);
                state+=q.StateBytes+q.DiagnosticBytes;scratch+=q.ScratchBytes;
            }
            else
            {
                var s=bare![i]=new(grid!,input.Values[i],scheme);
                state+=s.StateBytes;scratch+=s.ScratchBytes;
            }
        }
        long setup=GetTimestamp()-start,setupB=Bytes()-alloc;
        long movement=0,moveB=0,hot=0,hotB=0,publish=0,read=0,load=0,pubB=0;
        Movement? motion=null;
        Inventory.Snapshot? frame=null;
        var history=job.Name=="retain"?new Inventory.Snapshot[Steps/8]:null;
        for(int t=0;t<Steps;t++)
        {
            if(t==0||job.Replace)
            {
                long b=Bytes(),stamp=GetTimestamp();
                if(t>0)for(int j=0;j<n*n;j++){input.U[j]=-input.U[j];input.W[j]=-input.W[j];}
                motion=new(grid!,input.U,input.W,h);
                moveB+=Bytes()-b;movement+=GetTimestamp()-stamp;
            }
            long b0=Bytes(),t0=GetTimestamp();
            for(int i=0;i<k;i++)
                if(owned)active![i].Advance(t*h,(t+1)*h,motion!,profile);
                else bare![i].Advance(motion!);
            hot+=GetTimestamp()-t0;hotB+=Bytes()-b0;
            if(job.Reads>0&&owned&&t%8==7)
            {
                b0=Bytes();t0=GetTimestamp();
                frame=active![0].Publish();pubB+=Bytes()-b0;
                if(history!=null)history[t/8]=frame;
                retained=frame.Bytes*(history?.Length??1);publish+=GetTimestamp()-t0;
                t0=GetTimestamp();
                for(int j=0;j<job.Reads;j++)sum+=frame.Read(j/n,j%n);
                read+=GetTimestamp()-t0;checks+=job.Reads;
            }
        }
        if(frame!=null){long t=GetTimestamp();for(int i=0;i<128;i++)active![0].Load(frame);load=GetTimestamp()-t;}
        long elapsed=GetTimestamp()-start,allocated=Bytes()-alloc;
        cpu=Self.TotalProcessorTime.TotalMilliseconds-cpu;pause=GC.GetTotalPauseDuration().TotalMilliseconds-pause;
        g0=GC.CollectionCount(0)-g0;g1=GC.CollectionCount(1)-g1;g2=GC.CollectionCount(2)-g2;
        for(int i=0;i<k;i++)
        {
            var v=owned?active![i].Values:bare![i].Values;
            for(int j=0;j<v.Length;j++)sum+=v[j]*(j+1);
            if(owned)foreach(double x in active![i].Stores)storage+=x;
        }
        if(history!=null)foreach(var held in history)sum+=held.Read(0,0);
        if(job.Activity==3)
        {
            double expected=job.Name=="near"?1d/65536:0;
            if(active![0].Values.IndexOfAnyExcept(expected)>=0||
                storage!=(job.Name switch{"mixed"=>2,"collect"=>10.125,_=>0})*n*n)
                throw new Exception("physical result "+job.Name);
        }
        if(job.Replace)for(int j=0;j<n*n;j++){input.U[j]=-input.U[j];input.W[j]=-input.W[j];}
        long eventCount=events?k*input.Events.Length:0;
        long activeEvents=job.Name=="cycles"?eventCount:eventCount*Steps;
        log.WriteLine($"{prefix},{job.Name},{lane},{n},{k},{Steps},{(job.Replace?Steps:1)},{eventCount*Steps},{checks},{Ms(elapsed)},{cpu},{Ms(setup)},{Ms(movement)},{Ms(hot)},{Ms(profile?.Integration??0)},{Ms(profile?.Release??0)},{Ms(profile?.Removal??0)},{Ms(profile?.Transport??0)},{Ms(profile?.Audit??0)},{Ms(publish)},{Ms(read)},{Ms(load)},{allocated},{setupB},{moveB},{hotB},{pubB},{state},{scratch},{16*n*n},{retained},{eventCount*48},{g0},{g1},{g2},{pause},{sum:R},{storage:R},{activeEvents}");
        return(sum,storage);
    }

}
