using SpatialLab.Scaling;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using System.Numerics;
using System.Diagnostics;

internal static partial class Program
{
    private static object? publishedWeb;
    static void WebBench(int round)
    {
        List<object> rows=[];
        void Measure(string name,int d,string path,string method,int count,Func<double> action)
        {
            int repeat=1;
            Window Run(double seconds)
            {
                var cpu=Host.TotalProcessorTime;
                var pause=GC.GetTotalPauseDuration();
                int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
                long bytes=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
                int n=0;
                double result=0,elapsed;
                do
                {
                    for(int i=0;i<repeat;i++) result=action();
                    n+=repeat;
                    elapsed=Stopwatch.GetElapsedTime(t).TotalSeconds;
                }while(elapsed<seconds);
                return new(elapsed,n,elapsed*1000/n,0,0,0,(Host.TotalProcessorTime-cpu).TotalMilliseconds/n,
                    (GC.GetAllocatedBytesForCurrentThread()-bytes)/(double)n,GC.GetTotalMemory(false),
                    GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes,GC.CollectionCount(0)-g0,GC.CollectionCount(1)-g1,
                    GC.CollectionCount(2)-g2,(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,result);
            }
            var cold=Run(0);
            var pilot=Run(.025);
            repeat=Math.Clamp((int)(2/pilot.Full),1,4096);
            List<Window> warm=[],windows=[];
            bool stable=false;
            while(warm.Sum(w=>w.Seconds)<3)
            {
                warm.Add(Run(.1));
                if(warm.Count<3 || warm.Sum(w=>w.Seconds)<.4) continue;
                var a=warm.TakeLast(3).Select(w=>w.Full).ToArray();
                if(a.All(x=>Math.Abs(x/Median(a)-1)<=.05) && Math.Abs(a[2]/a[0]-1)<=.03){stable=true;break;}
            }
            for(int j=0;j<6;j++) windows.Add(Run(.1));
            double ms=Median(windows.Select(w=>w.Full));
            double drift=Median(windows.Skip(3).Select(w=>w.Full))/Median(windows.Take(3).Select(w=>w.Full))-1;
            rows.Add(new{name,d,path,method,count,repeat,cold,pilot,warm,windows,ms,stable,drift});
            Console.WriteLine($"{name} {d} {path} {method} {ms:F5} {stable} {drift:P1}");
        }
        IEnumerable<string> Rotate(params string[] order)=>Enumerable.Range(0,order.Length).Select(i=>order[(i+round*2)%order.Length]);
        foreach(var (name,d) in new[]{("ordinary",16),("ordinary",3),("sparse",16),("dense",16),("empty64",16)})
        {
            var scene=WebFixtures.Make(name);
            var b=scene.Box;
            var source=scene.Solve(d);
            var s1=new BlockField(source);
            var s2=new WindWeb(source,false);
            var s3=new WindWeb(source);
            foreach(string method in Rotate("solve","S1","S2","repeat","trace","S3"))
            {
                double Prepare()
                {
                    object result=method switch{
                        "solve" or "repeat"=>scene.Solve(d,false),"trace"=>scene.Solve(d),
                        "S1"=>new BlockField(source),"S2"=>new WindWeb(source,false),_=>new WindWeb(source)};
                    Volatile.Write(ref publishedWeb,result);
                    return result is WebField f?f.Payload:((WebBuild)result).Data.Length;
                }
                Measure(name,d,"build",method,1,Prepare);
                publishedWeb=null;
            }
            string[] paths=(name,d) switch{
                ("ordinary",16)=>["random","stationary","moving","branch","random2048","random8192","consumer"],
                ("ordinary",3)=>["random","consumer"],_=>["random"]};
            foreach(string path in paths)
            {
                int count=path switch{"random2048"=>2048,"random8192"=>8192,_=>512};
                var rng=new Random(1729);
                Vector3[] points=new Vector3[count];
                int[] handles=new int[count];
                var branch=source.Log!.Records.Where(x=>x.Role==Mark.Split).ToArray();
                for(int i=0;i<count;i++)
                {
                    Vector3 p=new(rng.NextSingle()*b.Width,rng.NextSingle()*b.Height,rng.NextSingle()*b.Length);
                    if(path=="stationary") p=new(30.5f,10.5f,18.5f);
                    if(path=="moving") p=new(30.5f,10.5f,(i%256)*.25f);
                    if(path=="branch")
                    {
                        var e=branch[i%branch.Length]; p=new(e.I%b.Width+.5f,e.I/b.Width+.5f,e.K+.5f);
                    }
                    points[i]=b.World(p+new Vector3(b.X,b.Y,b.Inlet));
                    s3.Locate(points[i],out int x,out int y,out int k);
                    handles[i]=s3.Find(x,y,k);
                }
                double? checksum=null;
                foreach(string method in path=="consumer"?Rotate("S0","S1","repeat","S3"):Rotate("S0","S1","S2","repeat","S3","handle","reuse"))
                {
                    WebField field=method=="S1"?s1:method=="S2"?s2:s3;
                    bool dense=method is "S0" or "repeat";
                    double Batch()
                    {
                        double sum=0;
                        int last=-1;
                        for(int i=0;i<count;i++)
                        {
                            var p=points[i];
                            AirSample a;
                            if(dense) a=source.Dense.Sample(p);
                            else if(method=="handle")
                            {
                                s3.Locate(p,out int x,out int y,out int k);
                                a=s3.Direct(handles[i],x,y,k);
                            }
                            else if(method=="reuse") a=s3.Coherent(p,ref last);
                            else a=field.Sample(p);
                            var v=a.Velocity;
                            if(path=="consumer")
                            {
                                v=dense?WindTracks.Smooth(source.Dense,p,v,out _):field.Smooth(p,v,out _);
                                v=p+v/30;
                            }
                            sum+=v.X+2*v.Y+3*v.Z+(int)a.State;
                        }
                        return sum;
                    }
                    checksum??=Batch();
                    Check(Batch()==checksum,"batch");
                    Measure(name,d,path,method,count,Batch);
                }
            }
        }
        Save("webtime"+round,new{round,Host.Id,Environment.Version,rows});
    }
}
