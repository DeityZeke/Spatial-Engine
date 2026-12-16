using SpatialLab.Scaling;
using SpatialLab.Flow;
using System.Diagnostics;
using System.Numerics;
internal static partial class Program
{
    static void WeatherTiming(int round,bool authority=false)
    {
        var tape=WeatherRun.Tape();
        long start=Stopwatch.GetTimestamp();
        List<object> rows=[];
        foreach(int d in new[]{16,3})
        {
            int count=authority?4:6;
            for(int m=0;m<count-1;m++) WeatherRun.Run(tape,authority?Eligibility.Reader(m):m,d,2,seconds:4);
            if(authority) WeatherRun.Run(tape,5,d,5,seconds:13);
            WeatherRun.Run(tape,4,d,5,seconds:13);
            foreach(int kind in new[]{0,2,5})
            for(int window=0;window<2;window++)
            for(int i=0;i<count;i++)
            {
                if(Stopwatch.GetElapsedTime(start).TotalMinutes>10) throw new Limit("timing cap");
                int id=((window==0?i:count-1-i)+(authority?round:2*round)+kind)%count;
                int mode=authority?Eligibility.Reader(id%3):id%5;
                var cpu=Host.TotalProcessorTime;
                var pause=GC.GetTotalPauseDuration();
                int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
                long alloc=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
                var stats=WeatherRun.Run(tape,mode,d,kind);
                double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
                if(stats.Invalidations!=(kind==5?60:0) || stats.Rebuilds!=(mode==0 && kind!=0?450+(kind==5?40:0):kind==5?61:1))
                    throw new InvalidDataException($"schedule W{kind} mode {mode}: {stats.Rebuilds} builds, {stats.Invalidations} edits");
                rows.Add(new{round,window,i,id,d,kind,ms,cpu=(Host.TotalProcessorTime-cpu).TotalMilliseconds,
                    alloc,pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,g0=GC.CollectionCount(0)-g0,
                    g1=GC.CollectionCount(1)-g1,g2=GC.CollectionCount(2)-g2,stats});
                Console.WriteLine($"E{d} W{kind} N{id} {ms:F2} ms");
            }
            Save((authority?"authority":"weather")+round,rows);
        }
    }
    static void WeatherDiagnostics()
    {
        var tape=WeatherRun.Tape();
        List<object> rows=[],micro=[],schedule=[];
        foreach(int kind in Enumerable.Range(0,6))
            schedule.Add(new{kind,values=Enumerable.Range(0,450).Select(i=>WeatherRun.Strength(kind,i/10d)).ToArray()});
        Save("schedules",schedule);
        foreach(int d in new[]{16,3})
        for(int mode=0;mode<5;mode++)
        {
            var scene=tape[0];
            WeatherRun.Run(tape,mode,d,2,seconds:1);
            foreach(int kind in new[]{0,2,5}) Trial(kind,10,512,45,false);
            if(d==16 && mode is 0 or 4)
            {
                foreach(int k in new[]{1,3,4}) Trial(k,10,512,6,false);
                foreach(int hz in new[]{1,5,10,30,60}) Trial(2,hz,512,4,false);
                Trial(2,60,512,4,true);
                foreach(int count in new[]{2048,8192}) Trial(2,10,count,4,false);
            }
            void Trial(int kind,int hz,int count,int seconds,bool mandatory)
            {
                var cpu=Host.TotalProcessorTime;
                long t=Stopwatch.GetTimestamp();
                var stats=WeatherRun.Run(tape,mode,d,kind,hz,count,seconds,mandatory,true);
                double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                rows.Add(new{mode,d,kind,hz,count,seconds,mandatory,ms,cpu=(Host.TotalProcessorTime-cpu).TotalMilliseconds,stats});
            }

            var cache=new WeatherCache(mode);
            var view=cache.Bind(scene,d,5,out _);
            var web=view.Response.Field as WindWeb;
            var pts=WeatherRun.Points(100000);
            var air=new AirSample[pts.Length];
            var handles=new int[pts.Length];
            if(web!=null)
                for(int i=0;i<pts.Length;i++) web.Coherent(pts[i],ref handles[i]);
            foreach(string path in new[]{"build","edit","acquire","scalar","raw","batch","smooth","integrate","direct","coherent"})
            {
                if(web==null && path is "direct" or "coherent") continue;
                int n=path is "build" or "edit"?8:path=="scalar" && mode==0?12:pts.Length;
                for(int window=-1;window<3;window++)
                {
                    float checksum=0;
                    int handle=-1;
                    long a=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
                    if(path=="batch") view.Batch(pts,air);
                    else for(int i=0;i<n;i++)
                    {
                        var p=pts[i];
                        switch(path)
                        {
                            case "build": checksum+=new WeatherResponse(scene,d,mode,5,out _,out _,out _).Payload;break;
                            case "edit": checksum+=cache.Bind(tape[(1-i%2)*540],d,5,out _).Response.Payload;break;
                            case "acquire": checksum+=view.Response.Acquire(5).Strength;break;
                            case "scalar": checksum+=cache.Bind(scene,d,i%2+4,out _).Strength;break;
                            case "batch": break;
                            case "raw": checksum+=view.Sample(p).Velocity.X;break;
                            case "smooth": checksum+=view.Smooth(p,air[i].Velocity,out _).X;break;
                            case "integrate": checksum+=(p+air[i].Velocity/30).X;break;
                            case "direct":
                                web!.Locate(p,out int x,out int y,out int k);
                                checksum+=view.Scale(web.Direct(handles[i],x,y,k)).Velocity.X;
                                break;
                            case "coherent":
                                p=pts[i/8]; p.X+=(i%8)*.01f;
                                checksum+=view.Scale(web!.Coherent(p,ref handle)).Velocity.X;break;
                        }
                    }
                    double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                    long allocation=GC.GetAllocatedBytesForCurrentThread()-a;
                    if(window>=0) micro.Add(new{mode,d,path,n,window,ms,allocation,checksum});
                }
            }
            Save("weatherdiag",new{rows,micro});
        }
    }
}
