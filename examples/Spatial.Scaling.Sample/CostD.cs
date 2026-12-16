using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static object RetainD(string name,int d,int count,bool dense)
    {
        long baseline=CollectLive();
        var scene=DirectionalScenes.Get(name);
        long shared=CollectLive()-baseline;
        var owner=new DirectionCache(dense);
        long begin=Stopwatch.GetTimestamp();
        var view=owner.Bind(scene,d,count==4?2:4,count==2?22.5:0,1,count>=4);
        double ms=Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
        long live=CollectLive()-baseline;
        var history=new DirectionView[512];
        for(int i=0;i<history.Length;i++) history[i]=owner.Bind(scene,d,count==4?2:4,count==2?22.5:0,i%40,count>=4);
        long held=CollectLive()-baseline-live;
        GC.KeepAlive(history);GC.KeepAlive(view);GC.KeepAlive(scene);GC.KeepAlive(owner);
        return new{name,d,count,dense,ms,shared,live,held,owner.Payload,owner.Misses};
    }
    static void RetainedD(string tag)
    {
        List<object> rows=[],costs=[],overlap=[];
        _=RetainD("ordinary",16,8,false);
        foreach(int d in RecoveryD)
        foreach(string name in new[]{"ordinary","sparse","dense","tall"})
        {
            foreach(bool dense in new[]{false,true})
            foreach(int count in new[]{1,2,4,8}) rows.Add(RetainD(name,d,count,dense));
            var scene=DirectionalScenes.Get(name);
            var b=scene.Box;
            var fields=new HeadingField[8];
            for(int i=0;i<8;i++)
            {
                long prior=CollectLive();
                long start=Stopwatch.GetTimestamp();
                long alloc=GC.GetAllocatedBytesForCurrentThread();
                var f=fields[i]=Heading.Prepare(scene,d,i*45);
                long bytes=GC.GetAllocatedBytesForCurrentThread()-alloc;
                double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                long retained=CollectLive()-prior;
                costs.Add(new{name,d,i,ms,bytes,retained,f.Payload,f.Scratch,f.Queries,blocks=f.Blocks!.Blocks,f.Blocks.Mixed,
                    peakArrayEstimate=f.Payload+f.Scratch});
            }
            int common=0,uniform=0,mixed=0,adjacent=0,free=0,total=0;
            for(int z=b.Inlet;z<b.Inlet+b.Length;z+=4)
            for(int x=b.X;x<b.X+b.Width;x+=4)
            for(int y=b.Y;y<b.Y+b.Height;y+=4)
            {
                bool same=true,one=true,analytic=true;
                int flags=255;
                var origin=fields[0].Read(new(x+.5f,y+.5f,z+.5f));
                for(int j=0;j<64 && (flags!=0 || analytic);j++)
                {
                    var p=new Vector3(x+(j%4)+.5f,y+(j/4%4)+.5f,z+j/16+.5f);
                    var first=fields[0].Read(p);
                    one&=WebField.Equal(origin,first);
                    var previous=first;
                    for(int i=1;i<=8;i++)
                    {
                        var a=i==8?first:fields[i].Read(p);
                        if(!WebField.Equal(a,previous)) flags&=~(1<<(i-1));
                        same&=WebField.Equal(first,a);
                        analytic&=a.State==AirState.Exposed && a.Velocity==Heading.Unit(i*45);
                        previous=a;
                    }
                }
                if(same){common++;if(one)uniform++;else mixed++;}
                adjacent+=BitOperations.PopCount((uint)flags);
                if(analytic) free++;
                total++;
            }
            overlap.Add(new{name,d,total,common,uniform,mixed,free,adjacent});
            Save(tag,new{rows,costs,overlap});
            Console.WriteLine($"PASS ownership {name} {d}");
        }
    }
    static void TimingD(int round)
    {
        List<object> rows=[],micro=[];
        var scene=DirectionalScenes.Get("ordinary");
        var points=WeatherRun.Points(100000);
        long begin=Stopwatch.GetTimestamp();
        foreach(int d in RecoveryD)
        {
            var cache=new DirectionCache();
            cache.Bind(scene,d,4,0,1);
            foreach(int id in new[]{1,2,3,4})
            foreach(string path in new[]{"select","direction","combined","raw","smooth","product","bound","moving512","moving2048","moving8192"})
            {
                int size=path.StartsWith("moving")?int.Parse(path[6..]):0;
                var moving=WeatherRun.Points(size);
                int n=size>0?size*60:path is "smooth"?points.Length:points.Length*4;
                for(int w=-1;w<2;w++)
                {
                    Vector3 checksum=default;
                    var view=cache.Bind(scene,d,id,28,5);
                    var a=view.First.Acquire();var b=view.Second.Acquire();
                    long alloc=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
                    if(size>0)
                    {
                        for(int frame=0;frame<60;frame++)
                        {
                            if(frame%3==0) view=cache.Bind(scene,d,id,frame*.8+28,5);
                            for(int k=0;k<size;k++)
                            {
                                var p=moving[k];
                                var v=view.Smooth(p,view.Sample(p).Velocity);
                                moving[k]=p+v/30;
                                checksum+=v;
                            }
                        }
                    }
                    else if(path=="select")
                        for(int j=0;j<n;j++) checksum.X+=Heading.Select(id,j*.37).First;
                    else if(path is "direction" or "combined")
                        for(int j=0;j<n;j++)
                        {
                            var result=cache.Bind(scene,d,id,j*.37,path=="direction"?5:j%20+1);
                            checksum.X+=result.Speed*result.Weights.First;
                        }
                    else for(int j=0;j<n;j++)
                    {
                        var p=points[j%points.Length];
                        if(path is "product" or "bound")
                        {
                            var v=(a.Sample(p).Velocity*view.Weights.First+b.Sample(p).Velocity*view.Weights.Second)*5;
                            checksum+=path=="bound"?Heading.Bound(v,5):v;
                        }
                        else
                        {
                            var v=view.Sample(p);
                            checksum+=path=="smooth"?view.Smooth(p,v.Velocity):v.Velocity;
                        }
                    }
                    double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-alloc;
                    if(w>=0) micro.Add(new{round,d,id,path,w,n,ms,ns=ms*1e6/n,bytes,checksum});
                }
            }
            Check(cache.Misses==8,"warm cache");
            for(int window=-1;window<2;window++)
            for(int i=0;i<5;i++)
            {
                int slot=((window==1?4-i:i)+round)%5;
                int id=slot==4?2:slot+1;
                var pos=WeatherRun.Points(512);
                var reader=new DirectionCache();
                var cpu=Host.TotalProcessorTime;
                var pause=GC.GetTotalPauseDuration();
                int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
                long alloc=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
                Vector3 checksum=default;
                DirectionView view=default;
                for(int frame=0;frame<(window<0?120:1350);frame++)
                {
                    if(frame%3==0)
                    {
                        var weather=DirectionCache.Weather(3,frame/30d);
                        view=reader.Bind(scene,d,id,weather.Angle,weather.Speed);
                    }
                    for(int j=0;j<pos.Length;j++)
                    {
                        float x=pos[j].X+1f/30;
                        pos[j].X=x>=32?x-64:x;
                        checksum+=pos[j]+view.Smooth(pos[j],view.Sample(pos[j]).Velocity)/30;
                    }
                }
                double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-alloc;
                if(window>=0) rows.Add(new{round,window,i,slot,id,d,ms,bytes,cpu=(Host.TotalProcessorTime-cpu).TotalMilliseconds,
                    pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,g0=GC.CollectionCount(0)-g0,
                    g1=GC.CollectionCount(1)-g1,g2=GC.CollectionCount(2)-g2,reader.Misses,reader.Queries,checksum});
                if(Stopwatch.GetElapsedTime(begin).TotalMinutes>10) throw new Limit("timing");
            }
            Save("directed"+round,new{rows,micro});
            Console.WriteLine($"PASS directional timing E{d}");
        }
    }
}
