extern alias previous;
// Adapted from ED1B3C/Measure.cs. Input generation and CSV columns preserved.
using System.Diagnostics;
using System.Runtime;
using static System.Math;
using static System.Diagnostics.Stopwatch;

class Measure
{
    static readonly Process Self=Process.GetCurrentProcess();
    public record Job(string Name,int N,int Count,bool Replace=false,int Activity=0,int Reads=0,bool Trace=false);
    static IEnumerable<Job> Jobs()
    {
        foreach(int k in new[]{1,2,4,8})
        {
            yield return new("fixed"+k,32,k);
            yield return new("sparse"+k,32,k,Activity:1);
        }
        yield return new("swap1",32,1,true,1);
        yield return new("dense",32,1,Activity:2);
        yield return new("observe",32,1,Activity:1,Reads:1024);
        yield return new("profile",32,1,Activity:2,Reads:1024,Trace:true);
        yield return new("coarse",64,1);
        yield return new("audit",64,1,Trace:true);
    }
    public sealed record Input(double[][] Values,double[] U,double[] W,
        (int id,int kind,int cell,double rate,double capacity)[] Events);
    static Input Inputs(Job job)
    {
        int n=job.N;
        double Psi(int x,int z)=>x==0||z==0||x==n||z==n?0:.12*n/PI*Sin(PI*x/n)*Sin(PI*z/n);
        double[] u=new double[n*n],w=new double[n*n];
        var initial=Enumerable.Range(0,job.Count).Select(_=>new double[n*n]).ToArray();
        for(int i=0;i<n*n;i++)
        {
            int x=i/n,z=i%n;
            u[i]=Psi(x+1,z+1)-Psi(x+1,z);
            w[i]=Psi(x,z+1)-Psi(x+1,z+1);
            for(int k=0;k<job.Count;k++)initial[k][i]=1.5+Sin((x+z+k)*2*PI/n);
            if(job.Name=="signed")initial[0][i]=Sin((x+z)*2*PI/n);
        }
        List<(int,int,int,double,double)> list=[];
        for(int j=0;j<(job.Activity==2?n*n:1);j++)
        {
            list.Add((2*j,0,j,.1,0));
            list.Add((2*j+1,1,j,.05,1e6));
        }
        return new(initial,u,w,list.ToArray());
    }
    // Compare just the original start/duration test and the corrected
    // representability check. Include the same indexed time generation in both.
    static void Clocks(int w,int rep,StreamWriter log)
    {
        const int count=1000000;
        for(int j=0;j<2;j++)
        {
            bool old=((w+j+rep)&1)==0;
            long bytes=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
            double time=0;
            for(int i=0;i<count;i++)
            {
                var step=StepInterval.Fixed(i,37.5);
                if(time!=step.Start)throw new Exception();
                if(old)
                {
                    if(!(step.End>time&&double.IsFinite(step.End))||step.Seconds!=37.5)throw new Exception();
                }
                else step.Check(37.5);
                time=step.End;
            }
            double ns=GetElapsedTime(start).TotalNanoseconds/count;
            long allocated=GC.GetAllocatedBytesForCurrentThread()-bytes;
            log.WriteLine($"{w},{rep},{old},{ns},{allocated},{time}");
        }
    }
    // Use a stable job number here. The rotated loop index cancels the
    // worker offset for two-lane jobs and fixes their order across trials.
    static int LaneIndex(int i,int worker,int rep,int jobNumber,int count)=>
        (i+worker+rep+jobNumber)%count;
    static void Main(string[] args)
    {
        if(args is ["--check-order"])
        {
            var cases=Jobs().ToArray();
            for(int j=0;j<cases.Length;j++)
            {
                int count=cases[j].Activity==0&&!cases[j].Trace?4:2;
                var positions=new int[count];
                for(int worker=1;worker<=4;worker++)
                for(int rep=1;rep<=3;rep++)
                    positions[LaneIndex(0,worker,rep,j,count)]++;
                if(positions.Any(n=>n!=12/count))throw new Exception(cases[j].Name);
                Console.WriteLine($"{cases[j].Name} first position counts {string.Join(',',positions)}");
            }
            return;
        }
        int w=int.Parse(args[0]);
        string path=args[1];
        using var log=File.CreateText(path);
        using var micro=File.CreateText(path+".clock");
        Console.WriteLine($"{Environment.OSVersion} {Environment.Version} server={GCSettings.IsServerGC} latency={GCSettings.LatencyMode} limit={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
        log.WriteLine("worker,rep,order,job,lane,n,fields,steps,motions,events,reads,totalMs,cpuMs,setupMs,motionMs,hotMs,integrationMs,releaseMs,collectionMs,transportMs,auditMs,publishMs,readMs,loadMs,allocB,setupB,motionB,hotB,publishB,stateB,scratchB,movementB,heldB,planEventB,g0,g1,g2,pauseMs,checksum,stored");
        micro.WriteLine("worker,rep,old,ns,allocB,end");
        var jobs=Jobs().ToArray();
        for(int rep=-1;rep<=3;rep++)
        {
            for(int index=0;index<jobs.Length;index++)
            {
                int jobNumber=(index+w+rep)%jobs.Length;
                var job=jobs[jobNumber];var input=Inputs(job);
                string[] lanes=job.Activity==0&&!job.Trace?["BareOld","Bare","Old","New"]:["Old","New"];
                (double sum,double store)? answer=null;
                for(int i=0;i<lanes.Length;i++)
                {
                    string lane=lanes[LaneIndex(i,w,rep,jobNumber,lanes.Length)];
                    string prefix=$"{w},{rep},{i}";
                    var pair=lane.EndsWith("Old")?Control.Lane.Run(job,lane,input,prefix,log):
                        Candidate.Lane.Run(job,lane,input,prefix,log);
                    if(!double.IsFinite(pair.sum)||job.Activity>0&&!(pair.store>0))throw new Exception(job.Name);
                    answer??=pair;
                    if(pair!=answer.Value)throw new Exception("field or store mismatch "+job.Name);
                }
            }
            Clocks(w,rep,micro);
        }
        Console.WriteLine($"peakWorkingSet={Self.PeakWorkingSet64} totalAlloc={GC.GetTotalAllocatedBytes()}");
    }
}
