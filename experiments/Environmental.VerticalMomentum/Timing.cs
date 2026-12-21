using System.Diagnostics;
using System.Runtime;
static partial class Program
{
    static void Timing(int worker,string dir)
    {
        Directory.CreateDirectory(dir);
        var process=Process.GetCurrentProcess();
        using var output=new StreamWriter($"{dir}/worker{worker}.csv");
        output.WriteLine("worker,id,model,rep,cells,initUs,setupUs,initAlloc,hours,ms,cpuMs,msHour,acceleration,steps,retries,solves,meanUs,nsCell,p50us,p95us,p99us,maxUs,logical,factor,history,allocated,heap,peakWS,g0,g1,g2,pauseMs,pubUs,readUs,probeSum,state");
        Console.WriteLine($"worker {worker} {Environment.Version} server={GCSettings.IsServerGC} {GCSettings.LatencyMode} limit={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes} frequency={Frequency}");
        var data=Cases();
        var p=data.Single(s=>s.Id=="Pulse");
        Case[] scenarios=[p,p with{Id="Extent",Extent=48000},p with{Id="East",Origin=1L<<32},
            p with{Id="West",Origin=-(1L<<32)},p with{Id="Readers"},p with{Id="History"},
            ..data.Where(s=>s.Id is "Both" or "Outer" or "Ridge" or "Coast" or "Unstable" or "Solar")];
        var cases=scenarios.SelectMany(s=>new[]{(s,false),(s,true)}).ToArray();
        if(worker>=3)cases=[..cases.Skip(7),..cases.Take(7)];
        if(worker%2==0)Array.Reverse(cases);
        Dictionary<(string,bool),Frame> expected=[];
        var times=new long[40000];
        static double Us(long t)=>t*1e6/Frequency;
        void Run(Case s,bool c,int rep)
        {
            process.Refresh();
            int keep=s.Id=="History"?4:s.Id=="Readers"?1:0;
            Frame[] held=new Frame[keep];
            long before=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
            Slice a=new(s,c);
            double init=Us(GetTimestamp()-start);
            long alloc=GC.GetAllocatedBytesForCurrentThread()-before;
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long pub=0,read=0;
            double sum=0;
            var cpu=process.TotalProcessorTime;
            var pause=GC.GetTotalPauseDuration();
            before=GC.GetAllocatedBytesForCurrentThread();start=GetTimestamp();
            for(int j=1;j<=24;j++)
            {
                while(a.Time<300*j)
                {
                    long t=GetTimestamp();
                    a.Step(300*j-a.Time);
                    times[a.Steps-1]=GetTimestamp()-t;
                }
                if(keep==0)continue;
                long stamp=GetTimestamp();
                var f=held[j%keep]=a.Publish();
                long mid=GetTimestamp();
                for(int i=0;i<128;i++)
                    sum+=f.Read(s,s.Origin-11000+i*170,150+(i%8)*150);
                pub+=mid-stamp;read+=GetTimestamp()-mid;
            }
            long ticks=GetTimestamp()-start;
            long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            pause=GC.GetTotalPauseDuration()-pause;
            g0=GC.CollectionCount(0)-g0;g1=GC.CollectionCount(1)-g1;g2=GC.CollectionCount(2)-g2;
            double elapsed=Us(ticks)/1000,processor=(process.TotalProcessorTime-cpu).TotalMilliseconds;
            int steps=a.Steps;
            Array.Sort(times,0,steps);
            double Percent(double q)=>Us(times[(int)Ceiling(q*steps)-1]);
            string key=s.Id is "Extent" or "East" or "West" or "Readers" or "History"?"Pulse":s.Id;
            if(expected.TryGetValue((key,c),out var old)) Require(Gap(old,a.Publish())==0,"timing parity "+s.Id);
            else expected[(key,c)]=a.Publish();
            long payload=keep*(a.N*4L+a.X)*8;
            output.WriteLine($"{worker},{s.Id},{(c?"C":"B")},{rep},{a.Active},{init},{Us(a.Setup)},{alloc},2,{elapsed},{processor},{elapsed/2},{7200000/elapsed},{steps},{a.Retries},{steps+a.Retries},{Us(ticks)/steps},{1000*Us(ticks)/steps/a.Active},{Percent(.5)},{Percent(.95)},{Percent(.99)},{Percent(1)},{a.Logical},{a.FactorBytes},{payload},{bytes},{GC.GetTotalMemory(false)},{process.PeakWorkingSet64},{g0},{g1},{g2},{pause.TotalMilliseconds},{Us(pub)},{Us(read)},{sum},{a.KE}");
            GC.KeepAlive(held);
        }
        foreach(var pair in cases)Run(pair.Item1,pair.Item2,0);
        foreach(var pair in cases)Run(pair.Item1,pair.Item2,-1);
        for(int i=1;i<=3;i++)
        {
            foreach(var pair in cases)Run(pair.Item1,pair.Item2,i);
            Array.Reverse(cases);
        }
    }
}
