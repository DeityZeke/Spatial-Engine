extern alias previous;
using System.Diagnostics;
using System.Runtime;
using static System.Math;
using static System.Diagnostics.Stopwatch;

class Measure
{
    static readonly Process Self=Process.GetCurrentProcess();
    static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
    static double Ms(long ticks)=>ticks*1000d/Frequency;
    record Job(string Name,int N,int Count,bool Replace=false,int Activity=0,int Reads=0,bool Trace=false);
    static IEnumerable<Job> Jobs()
    {
        foreach(bool replace in new[]{false,true})
        foreach(int k in new[]{1,2,4,8})
            yield return new((replace?"swap":"fixed")+k,32,k,replace);
        yield return new("dense",32,1,Activity:2);
        yield return new("observe",32,1,Reads:1024);
        yield return new("profile",32,1,Activity:2,Reads:1024,Trace:true);
        yield return new("coarse",64,1);
        yield return new("large",96,1);
        yield return new("signed",32,1);
    }
    sealed record Input(double[][] Values,double[] U,double[] W,Episode[] Events);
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
        List<Episode> list=[];
        for(int j=0;j<(job.Activity==2?n*n:1);j++)
        {
            list.Add(new(2*j,ExchangeKind.Emit,j,0,1e5,.1));
            list.Add(new(2*j+1,ExchangeKind.Collect,j,0,1e5,.05,0,1e6));
        }
        return new(initial,u,w,list.ToArray());
    }
    const int Steps=160;
    static (double sum,double store) Run(Job job,string lane,Input input,string prefix,StreamWriter log)
    {
        bool old=lane=="Previous",owned=lane is "Inventory" or "Events",events=lane=="Events";
        int n=job.N,k=job.Count;
        double h=n==64?1:37.5;
        var scheme=n==64?Scheme.T0:Scheme.T2;
        long state=0,scratch=0,retained=0,checks=0;
        InventoryProfile? profile=job.Trace&&(events||job.Name=="audit")?new():null;
        double sum=0,storage=0;
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        double pause=GC.GetTotalPauseDuration().TotalMilliseconds,cpu=Self.TotalProcessorTime.TotalMilliseconds;
        long alloc=Bytes(),start=GetTimestamp();
        var prior=old?previous::SectionGrid.Flat(n,n,h,h):null;
        var grid=old?null:SectionGrid.Flat(n,n,h,h);
        var legacy=old?new previous::Scalar[k]:null;
        var bare=!old&&!owned?new Scalar[k]:null;
        var active=owned?new Inventory[k]:null;
        for(int i=0;i<k;i++)
        {
            if(old)
            {
                var s=legacy![i]=new(prior!,input.Values[i],(previous::Scheme)scheme);
                state+=s.StateBytes;scratch+=s.ScratchBytes;
            }
            else if(owned)
            {
                var q=active![i]=new(new("q"+i,grid!,scheme,events?input.Events:[]),input.Values[i]);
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
        previous::Movement? before=null;
        Movement? motion=null;
        Inventory.Snapshot? frame=null;
        for(int t=0;t<Steps;t++)
        {
            if(t==0||job.Replace)
            {
                long b=Bytes(),stamp=GetTimestamp();
                if(t>0)for(int j=0;j<n*n;j++){input.U[j]=-input.U[j];input.W[j]=-input.W[j];}
                if(old)before=new(prior!,input.U,input.W,h);
                else motion=new(grid!,input.U,input.W,h);
                moveB+=Bytes()-b;movement+=GetTimestamp()-stamp;
            }
            long b0=Bytes(),t0=GetTimestamp();
            for(int i=0;i<k;i++)
                if(old)legacy![i].Advance(before!);
                else if(owned)active![i].Advance(t*h,(t+1)*h,motion!,profile);
                else bare![i].Advance(motion!);
            hot+=GetTimestamp()-t0;hotB+=Bytes()-b0;
            if(job.Reads>0&&owned&&t%8==7)
            {
                b0=Bytes();t0=GetTimestamp();
                frame=active![0].Publish();pubB+=Bytes()-b0;
                retained=frame.Bytes;publish+=GetTimestamp()-t0;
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
            var v=old?legacy![i].Values:owned?active![i].Values:bare![i].Values;
            for(int j=0;j<v.Length;j++)sum+=v[j]*(j+1);
            if(owned)foreach(double x in active![i].Stores)storage+=x;
        }
        if(job.Replace)for(int j=0;j<n*n;j++){input.U[j]=-input.U[j];input.W[j]=-input.W[j];}
        long eventCount=events?k*input.Events.Length:0;
        log.WriteLine($"{prefix},{job.Name},{lane},{n},{k},{Steps},{(job.Replace?Steps:1)},{eventCount*Steps},{checks},{Ms(elapsed)},{cpu},{Ms(setup)},{Ms(movement)},{Ms(hot)},{Ms(profile?.Integration??0)},{Ms(profile?.Release??0)},{Ms(profile?.Removal??0)},{Ms(profile?.Transport??0)},{Ms(profile?.Audit??0)},{Ms(publish)},{Ms(read)},{Ms(load)},{allocated},{setupB},{moveB},{hotB},{pubB},{state},{scratch},{16*n*n},{retained},{eventCount*48},{g0},{g1},{g2},{pause},{sum},{storage}");
        return(sum,storage);
    }

    // Zero-decay, constant-rate specialization of Spatial.Smoke.SmokeField's
    // issue/deposit loop versus direct mass addition. Same chronological arithmetic.
    static void Deposit(bool split,double[] rates,double[] cells,double decay)
    {
        for(int step=0;step<256;step++)
        {
            double dt=.25;
            if(split)
            {
                double keep=Exp(-decay*dt);
                if(decay>0)for(int i=0;i<rates.Length;i++)cells[i]*=keep;
                double deposit=decay*dt<1e-6?dt*(1-decay*dt/2+decay*dt*decay*dt/6):(1-keep)/decay;
                for(int i=0;i<rates.Length;i++)cells[i]+=rates[i]*deposit;
            }
            else for(int i=0;i<rates.Length;i++)cells[i]+=rates[i]*dt;
        }
    }
    static void Main(string[] args)
    {
        int w=int.Parse(args[0]);
        string path=args[1];
        using var log=File.CreateText(path);
        using var micro=File.CreateText(path+".deposit");
        Console.WriteLine($"{Environment.OSVersion} {Environment.Version} server={GCSettings.IsServerGC} latency={GCSettings.LatencyMode} limit={GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
        log.WriteLine("worker,rep,order,job,lane,n,fields,steps,motions,events,reads,totalMs,cpuMs,setupMs,motionMs,hotMs,integrationMs,releaseMs,collectionMs,transportMs,auditMs,publishMs,readMs,loadMs,allocB,setupB,motionB,hotB,publishB,stateB,scratchB,movementB,heldB,planEventB,g0,g1,g2,pauseMs,checksum,stored");
        micro.WriteLine("worker,rep,adapted,ms,checksum");
        var jobs=args.Length>2&&args[2]=="audit"?new[]{new Job("audit",64,1,Trace:true)}:Jobs().ToArray();
        for(int rep=-1;rep<=3;rep++)
        {
            for(int index=0;index<jobs.Length;index++)
            {
                var job=jobs[(index+w+rep)%jobs.Length];var input=Inputs(job);
                string[] lanes=job.Name=="audit"?["Bare","Inventory"]:job.Name=="signed"?["Previous","Bare"]:job.Reads>0||job.Activity>0?
                    ["Inventory","Events"]:["Previous","Bare","Inventory","Events"];
                double? answer=null;
                for(int i=0;i<lanes.Length;i++)
                {
                    string lane=lanes[(i+w+rep+index)%lanes.Length];
                    var (sum,stored)=Run(job,lane,input,$"{w},{rep},{i}",log);
                    if(!double.IsFinite(sum)||lane=="Events"&&!(stored>0))throw new Exception(job.Name);
                    if(lane=="Events")continue;
                    answer??=sum;
                    if(sum!=answer)throw new Exception("different field "+job.Name);
                }
            }
            var rates=Enumerable.Range(1,4096).Select(i=>.25*i).ToArray();
            double[] first=new double[4096],second=new double[4096];
            for(int j=0;j<2;j++)
            {
                bool adapted=(rep+w+j)%2==0;
                var output=adapted?first:second;
                long start=GetTimestamp();Deposit(adapted,rates,output,0);
                micro.WriteLine($"{w},{rep},{adapted},{Ms(GetTimestamp()-start)},{output.Sum()}");
            }
            if(!first.SequenceEqual(second))throw new Exception("deposit");
        }
        Console.WriteLine($"peakWorkingSet={Self.PeakWorkingSet64} totalAlloc={GC.GetTotalAllocatedBytes()}");
    }
}
