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
        yield return new("retain",32,1,Activity:1,Reads:1024);
        foreach(var name in new[]{"empty","near","cycles","collect","mixed"})
            yield return new(name,name is "empty" or "near"?64:32,1,Activity:3);
        yield return new("profile",32,1,Activity:2,Reads:1024,Trace:true);
        yield return new("coarse",64,1);
        yield return new("audit",64,1,Trace:true);
    }
    public sealed record Endpoint(int id,int kind,int cell,double rate,double capacity=0,double start=0,double end=1e5,double initial=0);
    public sealed record Input(double[][] Values,double[] U,double[] W,Endpoint[] Events);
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
        List<Endpoint> list=[];
        if(job.Activity==3)
        {
            Array.Clear(u);Array.Clear(w);
            for(int j=0;j<n*n;j++)
            {
                initial[0][j]=job.Name switch{"near"=>10.125+1d/65536,"cycles" or "mixed"=>0,_=>10.125};
                switch(job.Name)
                {
                    case "empty":case "near":list.Add(new(j,3,j,10.125/16));break;
                    case "collect":list.Add(new(j,2,j,10.125/16,10.125));break;
                    case "cycles":
                        for(int i=0;i<16;i++)list.Add(new(i*n*n+j,i%2==0?0:3,j,10.125,0,i,i+1));
                        break;
                    case "mixed":
                        list.Add(new(4*j,0,j,.25));
                        list.Add(new(4*j+1,1,j,.125,initial:2));
                        list.Add(new(4*j+2,2,j,.125,2));
                        list.Add(new(4*j+3,3,j,.25));
                        break;
                }
            }
            return new(initial,u,w,list.ToArray());
        }
        for(int j=0;j<(job.Activity==2?n*n:1);j++)
        {
            list.Add(new(2*j,0,j,.1,0));
            list.Add(new(2*j+1,2,j,.05,1e6));
        }
        return new(initial,u,w,list.ToArray());
    }

    // Each cyclic shift is immediately paired (within its job) with its
    // reversal. The worker offset is independent of job traversal order.
    static IEnumerable<(int rep,Job job,string[] lanes)> Schedule(int w)
    {
        foreach(bool trace in new[]{false,true})
        {
            var jobs=Jobs().Where(j=>j.Trace==trace).ToArray();
            for(int rep=-1;rep<=8;rep++)
            for(int index=0;index<jobs.Length;index++)
            {
                int j=(index+w+rep)%jobs.Length;
                var job=jobs[j];
                string[] lanes=job.Activity==0&&!trace?["Bare","C","C1","C2"]:["C","C1","C2"];
                int n=lanes.Length;
                if(rep>2*n)continue;
                int offset=(w+j+(rep>0?(rep-1)/2:rep+1))%n;
                var order=Enumerable.Range(0,n).Select(i=>lanes[(i+offset)%n]).ToArray();
                if(rep%2==0)Array.Reverse(order);
                yield return(rep,job,order);
            }
        }
    }

    static void Main(string[] args)
    {
        if(args[0]=="schedule")
        {
            Console.WriteLine("worker,rep,order,job,lane");
            for(int worker=1;worker<=4;worker++)
            foreach(var (repeat,item,order) in Schedule(worker))
                for(int i=0;i<order.Length;i++)Console.WriteLine($"{worker},{repeat},{i},{item.Name},{order[i]}");
            return;
        }
        int w=int.Parse(args[0]);
        bool check=w==0;
        using var log=check?StreamWriter.Null:File.CreateText(args[1]);
        Console.WriteLine($"{Environment.OSVersion} {Environment.Version} server={GCSettings.IsServerGC} latency={GCSettings.LatencyMode} limit={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
        log.WriteLine("worker,rep,order,job,lane,n,fields,steps,motions,events,reads,totalMs,cpuMs,setupMs,motionMs,hotMs,integrationMs,releaseMs,collectionMs,transportMs,auditMs,publishMs,readMs,loadMs,allocB,setupB,motionB,hotB,publishB,stateB,scratchB,movementB,heldB,planEventB,g0,g1,g2,pauseMs,checksum,stored,activeEvents");
        foreach(var (rep,job,lanes) in Schedule(check?1:w))
        {
            if(check&&rep!=-1)continue;
            var input=Inputs(job);
            (double sum,double store)? answer=null;
            for(int i=0;i<lanes.Length;i++)
            {
                string lane=lanes[i],prefix=$"{w},{rep},{i}";
                var pair=lane switch
                {
                    "C"=>Legacy.Lane.Run(job,lane,input,prefix,log),
                    "C1"=>Previous.Lane.Run(job,lane,input,prefix,log),
                    _=>Candidate.Lane.Run(job,lane,input,prefix,log)
                };
                if(!double.IsFinite(pair.sum)||!double.IsFinite(pair.store))throw new Exception(job.Name);
                answer??=pair;
                if(pair!=answer.Value)throw new Exception("field or store mismatch "+job.Name);
            }
            if(check)Console.WriteLine($"PASS {job.Name} checksum={answer!.Value.sum:R} stored={answer.Value.store:R}");
        }
        Attribution.Run(w,check?"":args[1]+".probe",check);
        Console.WriteLine($"peakWorkingSet={Self.PeakWorkingSet64} totalAlloc={GC.GetTotalAllocatedBytes()}");
    }
}
