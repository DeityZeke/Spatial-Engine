extern alias history;
using System.Diagnostics;
using System.Runtime;
static partial class Program
{
    static void Timing(int worker,string dir)
    {
        Directory.CreateDirectory(dir);
        var process=Process.GetCurrentProcess();
        using var output=new StreamWriter($"{dir}/worker{worker}.csv");
        output.WriteLine("worker,id,model,rep,cells,initUs,setupUs,initAlloc,hours,ms,cpuMs,msHour,acceleration,steps,retries,solves,meanUs,nsCell,p50us,p95us,p99us,maxUs,logical,factor,history,allocated,heap,peakWS,g0,g1,g2,pauseMs,pubUs,readUs,probeSum,state,mode,managedSamplePeak,passiveUs,encodeUs,retainedBytes,method,extraB");
        Console.WriteLine($"worker {worker} {Environment.Version} server={GCSettings.IsServerGC} {GCSettings.LatencyMode} limit={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes} frequency={Frequency}");
        Case p=new("Pulse",Mode:3);
        var cases=new List<(Case,bool)>();
        foreach(var s in new Case[]{p with{Id="Historical"},p with{Id="Donor"},p with{Id="NoMix",Mode=0},
            p with{Id="Anomaly",Mode=1},p with{Id="Reference",Method=1},p with{Id="K100",Coefficient=100}})
            cases.Add((s,true));
        foreach(var s in new Case[]{p with{Id="Limited"},p with{Id="Extent",Extent=48000},
            p with{Id="East",Origin=1L<<32},p with{Id="West",Origin=-(1L<<32)},
            p with{Id="History"},p with{Id="Passive"},p with{Id="Record"},p with{Id="X",Dx=187.5},
            p with{Id="Z",Dz=75},p with{Id="High",Lid=3600},p with{Id="Outer",Width=48000,Extent=48000}})
            cases.Add((s with{Method=2},true));
        if(worker>=3)cases=[..cases.Skip(7),..cases.Take(7)];
        if(worker%2==0)cases.Reverse();
        Dictionary<(string,bool),Frame> expected=[];
        var times=new long[40000];
        static double Us(long t)=>t*1e6/Frequency;
        void Run(Case s,bool c,int rep)
        {
            process.Refresh();
            int keep=s.Id=="History"?4:s.Id=="Readers"?1:0;
            Frame[] held=new Frame[keep];
            long before=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
            bool historical=s.Id=="Historical";
            var oldSlice=historical?new history::Slice(new("Pulse",Mode:3),c):null;
            var a=historical?null:new Slice(s,c,s.Id=="Passive");
            double init=Us(GetTimestamp()-start);
            long alloc=GC.GetAllocatedBytesForCurrentThread()-before;
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long pub=0,read=0,passive=0,encode=0,peak=0,retained=0;
            List<string> recordings=[];
            double sum=0;
            var cpu=process.TotalProcessorTime;
            var pause=GC.GetTotalPauseDuration();
            before=GC.GetAllocatedBytesForCurrentThread();start=GetTimestamp();
            for(int j=1;j<=24;j++)
            {
                while((a?.Time??oldSlice!.Time)<300*j)
                {
                    long t=GetTimestamp();
                    if(a!=null)a.Step(300*j-a.Time);
                    else oldSlice!.Step(300*j-oldSlice.Time);
                    times[(a?.Steps??oldSlice!.Steps)-1]=GetTimestamp()-t;
                }
                peak=Max(peak,GC.GetTotalMemory(false));
                if(s.Id=="Passive")
                {
                    long tick=GetTimestamp();
                    for(int h=300;h<=1200;h+=300)sum+=Widths.At(a!,h/150-1).Q;
                    passive+=GetTimestamp()-tick;
                }
                if(s.Id=="Record")
                {
                    long tick=GetTimestamp();
                    string str=Encode(a!);recordings.Add(str);retained+=2L*str.Length;
                    encode+=GetTimestamp()-tick;
                }
                if(keep==0)continue;
                long stamp=GetTimestamp();
                var f=held[j%keep]=a!.Publish();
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
            int steps=a?.Steps??oldSlice!.Steps,retries=a?.Retries??oldSlice!.Retries;
            if(a==null)
            {
                a=new Slice(p,c);
                a.Load(new(oldSlice!.Time,oldSlice.U,oldSlice.W,oldSlice.T,oldSlice.P,oldSlice.Ground));
            }
            Array.Sort(times,0,steps);
            double Percent(double q)=>Us(times[(int)Ceiling(q*steps)-1]);
            string key=s.Id switch{
                "Historical"=>"Donor","Extent" or "East" or "West" or "History" or "Passive" or "Record"=>"Limited",_=>s.Id};
            if(expected.TryGetValue((key,c),out var old)) Require(Gap(old,a.Publish())==0,"timing parity "+s.Id);
            else expected[(key,c)]=a.Publish();
            long payload=keep*(a.N*4L+a.X)*8;
            output.WriteLine($"{worker},{s.Id},{(c?"C":"B")},{rep},{a.Active},{init},{Us(oldSlice?.Setup??a.Setup)},{alloc},2,{elapsed},{processor},{elapsed/2},{7200000/elapsed},{steps},{retries},{steps+retries},{Us(ticks)/steps},{1000*Us(ticks)/steps/a.Active},{Percent(.5)},{Percent(.95)},{Percent(.99)},{Percent(1)},{a.Logical},{a.FactorBytes},{payload},{bytes},{GC.GetTotalMemory(false)},{process.PeakWorkingSet64},{g0},{g1},{g2},{pause.TotalMilliseconds},{Us(pub)},{Us(read)},{sum},{a.KE},{s.Mode},{peak},{Us(passive)},{Us(encode)},{retained},{s.Method},{a.ExtraBytes}");
            GC.KeepAlive(recordings);
            GC.KeepAlive(held);
        }
        foreach(var pair in cases)Run(pair.Item1,pair.Item2,0);
        foreach(var pair in cases)Run(pair.Item1,pair.Item2,-1);
        for(int i=1;i<=3;i++)
        {
            foreach(var pair in cases)Run(pair.Item1,pair.Item2,i);
            cases.Reverse();
        }
    }
}
