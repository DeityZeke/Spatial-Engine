using SpatialLab.Flow;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
internal static partial class Program
{
    // Same source observation, coordinates, destination array and checksum for every path.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void SamplePath(string path,WeatherView v,Vector3[] points,AirSample[] output)
    {
        var dense=v.Response.Dense!;
        switch(path)
        {
            case "access" or "repeat":
                for(int i=0;i<points.Length;i++) output[i]=dense.Sample(points[i]);
                break;
            case "product":
                for(int i=0;i<points.Length;i++)
                {
                    var a=dense.Sample(points[i]);
                    output[i]=new(a.Velocity*v.Strength,a.State);
                }
                break;
            case "status":
                for(int i=0;i<points.Length;i++)
                {
                    var a=dense.Sample(points[i]);
                    output[i]=a.State<=AirState.Solid?a:v.Strength==0?new(default,AirState.Still):new(a.Velocity*v.Strength,a.State);
                }
                break;
            case "bound":
                for(int i=0;i<points.Length;i++) output[i]=v.Scale(dense.Sample(points[i]));
                break;
            case "wrapper":
                for(int i=0;i<points.Length;i++) output[i]=v.Sample(points[i]);
                break;
            case "smooth":
                for(int i=0;i<points.Length;i++)
                {
                    var a=v.Sample(points[i]);
                    output[i]=new(v.Smooth(points[i],a.Velocity,out _),a.State);
                }
                break;
            default:v.Batch(points,output);break;
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeatherResponse Isolated(int m,int d)
    {
        var s=WebCase.Original();
        return WithoutWriter(s,d,m);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static long ReaderBytes(int m,int d)
    {
        var baseline=CollectLive();
        var r=Isolated(m,d);
        long live=CollectLive()-baseline;
        GC.KeepAlive(r);
        return live;
    }

    static void AuthorityCost(int round)
    {
        var tape=WeatherRun.Tape();
        var sample=WeatherRun.Points(100000);
        AirSample[] result=new AirSample[sample.Length];
        List<object> rows=[],trials=[],builds=[],costs=[];
        foreach(int d in new[]{16,3})
        {
            string[] paths=["access","product","status","bound","wrapper","batch","repeat"];
            var view=WithoutWriter(tape[0],d,1).Acquire(5);
            double Batch(string path,WeatherView v,int count)
            {
                float sum=0;
                for(int r=0;r<count;r++)
                {
                    SamplePath(path,v,sample,result);
                    sum+=result[r*177%result.Length].Velocity.X;
                }
                return sum;
            }
            for(int window=-2;window<6;window++)
            for(int j=0;j<paths.Length;j++)
            {
                string path=paths[(j+window+2+round*3)%paths.Length];
                var cpu=Host.TotalProcessorTime;
                long bytes=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
                var sum=Batch(path,view,24);
                double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
                if(window>=0) rows.Add(new{round,d,path,window,sum,bytes,ms,ns=ms/2.4,cpu=(Host.TotalProcessorTime-cpu).TotalMilliseconds});
                if(window==0 && path is "bound" or "wrapper" or "batch")
                    for(int i=0;i<sample.Length;i++) Check(WebField.Equal(result[i],view.Sample(sample[i])),"wrapper parity");
            }
            int[] modes=[0,4,5,1,6];
            foreach(int m in modes)
            {
                var cache=new WeatherCache(m);
                var response=cache.Bind(tape[0],d,5,out _);
                var before=response.Sample(sample[7]);
                for(int w=-1;w<3;w++)
                {
                    foreach(string path in new[]{"initial","scalar","edit","batch","smooth"})
                    {
                        int n=path switch{"scalar"=>m==0?12:200000,"initial" or "edit"=>12,_=>4};
                        double sum=0;
                        cache.Bind(tape[0],d,5,out _);
                        long a=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
                        if(path=="scalar")
                            for(int i=0;i<n;i++)
                            {
                                var r=cache.Bind(tape[0],d,i%2+4,out var work);
                                if(m!=0 && work!=null) throw new InvalidOperationException("scalar build");
                                sum+=r.Strength;
                            }
                        else if(path=="initial")
                            for(int i=0;i<n;i++) sum+=WithoutWriter(tape[0],d,m).Payload;
                        else if(path=="edit")
                            for(int i=0;i<n;i++) sum+=cache.Bind(tape[(1-i%2)*540],d,5,out _).Response.Payload;
                        else {sum=Batch(path,response,n);n*=sample.Length;}
                        double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                        a=GC.GetAllocatedBytesForCurrentThread()-a;
                        if(w>=0) costs.Add(new{round,d,m,path,w,n,sum,ms,ns=ms*1e6/n,a,each=(double)a/n});
                    }
                }
                Check(WebField.Equal(before,response.Sample(sample[7])),"historical sample");
                _=ReaderBytes(m,d);
                long live=ReaderBytes(m,d);
                builds.Add(new{round,d,m,live,response.Response.Payload});
                if(m is 1 or 6) continue;
                foreach(int n in new[]{2048,8192,512,-512})
                {
                    long start=Stopwatch.GetTimestamp();
                    var stats=WeatherRun.Run(tape,m,d,2,Math.Abs(n)==512?60:10,Math.Abs(n),4,n<0);
                    trials.Add(new{d,m,n,stats,ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds});
                }
            }
            Save("access"+round,new{rows,trials,builds,costs});
        }
        Console.WriteLine($"PASS sampling {checks}");
    }
}
