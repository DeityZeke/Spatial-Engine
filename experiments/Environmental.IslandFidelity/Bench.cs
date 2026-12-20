using System.Diagnostics;
using System.Runtime;
using static System.Diagnostics.Stopwatch;
namespace IslandLab;
static partial class Checks
{
    public static void DragLedger(string dir,string name,int hours)
    {
        var a=new Atmosphere(Run.Case("Drag"));
        var expected=new Atmosphere(a.S);
        using var file=new StreamWriter($"{dir}/{name}.csv"){AutoFlush=true};
        file.WriteLine("hour,impulsePaS,lossJm2,matchedSHA256");
        for(int h=0;h<=hours;h++)
        {
            a.Advance(h*3600);
            Run.Load(expected,h);
            string hash=Fingerprint(a);
            Need(hash==Fingerprint(expected),"drag trajectory "+h);
            file.WriteLine($"{h},{a.DragImpulse/a.S.Area},{a.DragEnergy/a.S.Area},{hash}");
        }
    }

    public static void Verify()
    {
        var a=new Atmosphere(Run.Case("A"));
        Run.Load(a,60);
        var initial=new Frame(a);
        var held=initial.Sample(-9900,375,2,a.Time);
        Need(held is {LayerCentre:150} && initial.Sample(-9900,375,1800,a.Time)==null,"support");
        foreach(int every in new[]{0,1,10,100})
        {
            var test=new Atmosphere(a.S);
            Run.Load(test,59);
            var history=new Frame?[4];int count=0;
            while(test.Time<a.Time)
            {
                test.Step(a.Time-test.Time);
                if(every!=0 && test.Steps%every==0)history[count++%4]=new(test);
            }
            Equal(test,a);
            Need(Fingerprint(test)==Fingerprint(a) && held==initial.Sample(-9900,375,2,a.Time) &&
                history.All(x=>x==null || x.Sample(0,0,1700,x.Time)!=null),"wet history");
            Console.WriteLine($"Wet 59-60h every={every} frames={count} exact {Fingerprint(test)}");
        }
        foreach(string id in new[]{"A","B","C","D","E"})
        {
            Scene s=Run.Case(id);
            var test=new Atmosphere(s);
            var east=new Atmosphere(s with { East=1L<<32,North=-(1L<<32) });
            if(id!="A")
            {
                var low=new Atmosphere(s with {Ceiling=1800,Layers=(int)(1800/s.Dz)});
                Need(test.Bottom.SequenceEqual(low.Bottom) && test.Ground.SequenceEqual(low.Ground) &&
                    test.Theta.Take(low.S.Count).SequenceEqual(low.Theta) &&
                    test.Vapour.Take(low.S.Count).SequenceEqual(low.Vapour),"initial lower mesh");
            }
            int hour=id=="E"?12:60;
            Run.Load(test,hour-1);Run.Load(east,hour-1);
            east.Advance(hour*3600);
            Run.Load(test,hour);
            Equal(test,east);
            var frame=new Frame(test);var moved=new Frame(east);
            foreach(var site in Terrain.Sites)
            {
                int j=s.Index(site.X,site.Y);
                double z=test.Bottom[j]*s.Dz;
                Need(frame.Sample(site.X,site.Y,z+2,test.Time)==moved.Sample(site.X+east.S.East,site.Y+east.S.North,z+2,east.Time) &&
                    frame.Sample(site.X,site.Y,z-.1,test.Time)==null && frame.Sample(site.X,site.Y,s.Ceiling,test.Time)==null &&
                    frame.Sample(site.X,site.Y,s.Ceiling-.1,test.Time)?.LayerCentre==s.Ceiling-.5*s.Dz,"terrain, ceiling or frame");
            }
            Console.WriteLine($"{id} wet restart and translated samples pass. Frame {frame.Bytes} B");
            if(id=="E")
            {
                try{test.Advance(13*3600);throw new InvalidDataException("Expected E validity stop");}
                catch(ArithmeticException error)
                {
                    Console.WriteLine($"E stopped at step {test.Steps} after {test.Solves} solves. {error.Message}");
                    Need(test.MaxSpeed>50 && test.Blocked()==0,"unexpected stop");
                }
            }
        }
        var b=new Atmosphere(Run.Case("B"));
        Need(a.Bottom.Select(x=>2*x).SequenceEqual(b.Bottom),"fixed geometry");
        Console.WriteLine("B native terrain changed columns "+b.Bottom.Zip(new Atmosphere(Run.Case("Terrain")).Bottom).Count(x=>x.First!=x.Second));
    }
}

static class Bench
{
    public static void RunWorker(string dir,string name,int worker)
    {
        using var file=new StreamWriter($"{dir}/{name}.csv"){AutoFlush=true};
        using var proc=Process.GetCurrentProcess();
        var s=Run.Case("A");
        Console.WriteLine($"worker {worker}, .NET {Environment.Version}, server {GCSettings.IsServerGC}, latency {GCSettings.LatencyMode}, heap {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}, frequency {Frequency}");
        file.WriteLine("window,id,start,steps,solves,dtMin,cfl,initMs,factorMs,elapsedMs,cpuMs,p50us,p95us,p99us,maxUs,heatMs,momentumMs,pressureMs,solveMs,continuityMs,transportMs,waterMs,evapMs,auditMs,adjustMs,condMs,reverseMs,fallMs,bisections,condCells,reverseCells,fallCells,publishMs,sampleMs,frameB,heldB,stateB,scratchB,meshB,factorB,allocInit,alloc,heap,workingSet,g0,g1,g2,pauseMs,check");
        var cases=new(string label,string id,int h)[]{
            ("early","A",0),("coast","A",5),("onset","A",11),("wet","A",59),
            ("late","A",719),("depth","C",59),("fine","B",59),("both","D",59),
            ("history","A",59),("detailEarly","A",5),("detailWet","A",59)};
        foreach(var item in cases)VerifyWindow(item.id,item.h);
        Console.WriteLine("All restart windows matched before measurement");
        Measure("warm","A",59,10);
        Measure("warm","A",5,10);
        if(worker==2)Array.Reverse(cases);
        if(worker==3)cases=[..cases.Skip(4),..cases.Take(4)];
        foreach(var (label,id,h) in cases)Measure(label,id,h,label=="history"?10:0);
        void VerifyWindow(string id,int h)
        {
            var start=new Atmosphere(Run.Case(id));var end=new Atmosphere(start.S);
            Run.Load(start,h);Run.Load(end,h+1);
            start.Advance(end.Time);
            Checks.Need(Checks.Fingerprint(start)==Checks.Fingerprint(end),"restart mismatch");
        }
        void Measure(string label,string id,int h,int every)
        {
            static double Ms(long ticks)=>ticks*1000d/Frequency;
            var scene=Run.Case(id);
            var samples=new double[14400];
            var ring=new Frame?[4];
            long bytes=GC.GetAllocatedBytesForCurrentThread(),t=GetTimestamp();
            var a=new Atmosphere(scene);
            double init=Ms(GetTimestamp()-t);
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Run.Load(a,h);
            long solves=a.Solves;
            var stats=new Stats(scene,true);
            if(label.StartsWith("detail"))a.Trace=stats;
            int n=0,count=0,g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long pub=0,read=0;
            double sum=0;
            var cpu=proc.TotalProcessorTime;var pause=GC.GetTotalPauseDuration();
            long alloc=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
            while(a.Time<(h+1)*3600)
            {
                long stamp=GetTimestamp();
                a.Step((h+1)*3600-a.Time);
                samples[n++]=1000*Ms(GetTimestamp()-stamp);
                if(every==0 || n%every!=0)continue;
                stamp=GetTimestamp();
                var frame=ring[count++%4]=new Frame(a);
                pub+=GetTimestamp()-stamp;
                stamp=GetTimestamp();
                for(int j=0;j<128;j++)sum+=frame.Sample((j%16-8)*900,(j/16-4)*1100,1500,a.Time)!.Value.AirC;
                read+=GetTimestamp()-stamp;
            }
            double wall=Ms(GetTimestamp()-start);
            alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
            double pauses=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds;
            double processor=(proc.TotalProcessorTime-cpu).TotalMilliseconds;
            g0=GC.CollectionCount(0)-g0;g1=GC.CollectionCount(1)-g1;g2=GC.CollectionCount(2)-g2;
            long heap=GC.GetTotalMemory(false);
            proc.Refresh();
            long ws=proc.WorkingSet64;
            Array.Sort(samples,0,n);
            var refState=new Atmosphere(scene);
            Run.Load(refState,h+1);
            Checks.Need(Checks.Fingerprint(a)==Checks.Fingerprint(refState),"worker state");
            file.WriteLine(string.Join(",",new object[]{label,id,h,n,a.Solves-solves,a.Shortest,a.MaxCfl,init,Ms(a.FactorTicks),wall,processor,
                samples[(n-1)/2],samples[(int)Math.Ceiling(.95*n)-1],samples[(int)Math.Ceiling(.99*n)-1],samples[n-1],
                Ms(a.ThermalTicks),Ms(a.MomentumTicks),Ms(a.PressureTicks),Ms(a.SubTicks),Ms(a.BoundaryTicks),Ms(a.TransportTicks),
                Ms(a.MoistureTicks),Ms(a.EvapTicks),Ms(a.AuditTicks),Ms(stats.AdjustTicks),Ms(stats.PositiveTicks),Ms(stats.NegativeTicks),
                Ms(stats.FallTicks),stats.Bisections,stats.Positive,stats.Negative,stats.Falling,Ms(pub),Ms(read),ring[0]?.Bytes??0,
                ring.Sum(f=>f?.Bytes??0),a.StateBytes,a.ScratchBytes,a.MeshBytes,a.FactorBytes,bytes,alloc,heap,ws,g0,g1,g2,pauses,sum}));
            GC.KeepAlive(ring);
        }
    }
}
