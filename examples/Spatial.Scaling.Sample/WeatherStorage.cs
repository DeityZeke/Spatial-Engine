using SpatialLab.Scaling;
using SpatialLab.Flow;
using System.Diagnostics;
using System.Runtime.CompilerServices;

internal static partial class Program
{
    static object Distribution(BlockField f)
    {
        int solid=0,still=0,prevailing=0,other=0;
        var b=f.Box;
        for(int k=0;k<b.Length;k+=4) for(int y=0;y<b.Height;y+=4) for(int x=0;x<b.Width;x+=4)
        {
            var a=f.At(x,y,k);
            bool same=true;
            for(int j=0;j<64 && same;j++)
            {
                int xx=x+j%4,yy=y+j/4%4,kk=k+j/16;
                if(xx<b.Width && yy<b.Height && kk<b.Length) same=WebField.Equal(a,f.At(xx,yy,kk));
            }
            if(!same) continue;
            if(a.State==AirState.Solid) solid++;
            else if(a.State==AirState.Still) still++;
            else if(a.State==AirState.Exposed) prevailing++;
            else other++;
        }
        Check(solid+still+prevailing+other==f.Blocks-f.Mixed,"block histogram");
        return new{f.Blocks,f.Mixed,uniform=f.Blocks-f.Mixed,solid,still,prevailing,other,
            descriptors=f.Blocks*4,mixedBytes=f.Mixed*1024,uniformBytes=(f.Blocks-f.Mixed)*16};
    }

    static object Runs(WindWeb g,WebBuild writer)
    {
        int mixed=0,isolated=0,total=0,runs=0,exceptions=0;
        Dictionary<AirSample,int> counts=new(new AirComparer());
        for(int i=0;i<g.Spans;i++)
        {
            var edge=g.Edge(i);
            var a=g.Point(edge.A);
            int end=g.Point(edge.B).K;
            if((end-a.K)*a.Side*a.Side<=1) continue;
            counts.Clear();
            int transitions=0,n=0;
            AirSample last=default;
            for(int k=a.K;k<end;k++) for(int y=a.Y;y<a.Y+a.Side;y++) for(int x=a.X;x<a.X+a.Side;x++)
            {
                var v=g.At(x,y,k);
                if(n++==0 || !WebField.Equal(v,last)) transitions++;
                counts[v]=counts.GetValueOrDefault(v)+1;
                last=v;
            }
            if(transitions==1) continue;
            mixed++;total+=n;runs+=transitions;
            int e=n-counts.Values.Max();
            exceptions+=e;
            if(e==1) isolated++;
        }
        var set=g.Transfers.ToHashSet();
        long simple=new BlockField(writer).Payload;
        return new{mixed,total,runs,isolated,exceptions,transfer=g.Transfers.Length,distinct=set.Count,
            doublePartners=g.Transfers.Count(v=>set.Contains(v*2)),g.Topology,g.LookupBytes,g.ResponseBytes,
            hybrid=g.Topology+8L*g.Transfers.Length+simple,runDelta=20L*runs-16L*total,
            sparseDelta=20L*exceptions+20L*mixed-16L*total};
    }
    sealed class AirComparer:IEqualityComparer<AirSample>
    {
        public bool Equals(AirSample x,AirSample y)=>WebField.Equal(x,y);
        public int GetHashCode(AirSample a)=>a.GetHashCode();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeatherResponse Retained(WebCase scene,int d,int mode,long baseline,out object evidence)
    {
        long a=GC.GetAllocatedBytesForCurrentThread();
        var r=new WeatherResponse(scene,d,mode,mode==0?5:1,out var w,out long temp,out var writer);
        long allocation=GC.GetAllocatedBytesForCurrentThread()-a;
        long completed=CollectLive()-baseline;
        evidence=new{allocation,completed,temp,w.ScratchBytes,w.Writes,denseBytes=writer?.Dense.PayloadBytes??0,
            graph=r.Field is WindWeb g?Runs(g,writer!):null,blocks=r.Field is BlockField f?Distribution(f):null};
        GC.KeepAlive(writer);
        return r;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeatherResponse FirstWeather(string name,int d,int axis,int mode,long baseline,out long inputs)
    {
        var scene=WebFixtures.Make(name,false,axis);
        inputs=CollectLive()-baseline;
        return new(scene,d,mode,5,out _,out _,out _);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static object Ownership(string name,int d,int axis,int mode)
    {
        long empty=CollectLive();
        var r=FirstWeather(name,d,axis,mode,empty,out long inputs);
        long live=CollectLive()-empty;
        var info=GC.GetGCMemoryInfo();
        var second=new WeatherResponse(r.Input,19-d,mode,r.Speed,out _,out _,out _);
        long history=CollectLive()-empty-live;
        GC.KeepAlive(second);
        long packed=r.Field switch{WindWeb g=>r.Payload-12L*g.Samples,BlockField f=>4L*f.Blocks+(f.Payload-4L*f.Blocks)/4,_=>r.Payload/4};
        long before=CollectLive();
        Retained(r.Input,d,mode,before,out var detail);
        var row=new{name,d,axis,mode,inputs,live,history,r.Payload,packed,detail,loh=info.GenerationInfo[3].SizeAfterBytes,peak=Host.PeakWorkingSet64};
        GC.KeepAlive(r);
        return row;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static object Four(int d,int mode)
    {
        long empty=CollectLive();
        var s=WebCase.Original();
        var all=new[]{1,-1,3,-3}.Select(axis=>new WeatherResponse(s with{Box=s.Box with{Axis=axis}},d,mode,5,out _,out _,out _)).ToArray();
        long live=CollectLive()-empty;
        return new{d,mode,live,payload=all.Sum(r=>r.Payload)};
    }
    static void WeatherMemory(int round)
    {
        List<object> rows=[],four=[];
        for(int m=0;m<5;m++) Ownership("empty16",16,3,m);
        foreach(string name in new[]{"ordinary","sparse","dense","tall"})
        foreach(int d in new[]{16,3})
        for(int i=0;i<5;i++)
        {
            int m=(i+round)%5;
            foreach(int axis in name=="ordinary"?new[]{1,-1,3,-3}:new[]{3})
                rows.Add(Ownership(name,d,axis,m));
            if(name=="ordinary") four.Add(Four(d,m));
        }
        Save("ownership"+round,new{rows,four});
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static WeatherResponse WithoutWriter(WebCase s,int d,int m)=>new(s,d,m,5,out _,out _,out _);

    [MethodImpl(MethodImplOptions.NoInlining)]
    static object AdditionalReader(string name,int d,int m)
    {
        var s=WebFixtures.Make(name);
        long input=CollectLive();
        static long Large()=>GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes;
        long initial=Large();
        var first=WithoutWriter(s,d,m);
        long one=CollectLive(),loh=Large();
        var other=WithoutWriter(s,19-d,m);
        long two=CollectLive(),second=Large();
        GC.KeepAlive(first);GC.KeepAlive(other);
        return new{name,d,m,first=one-input,extra=two-one,firstLoh=loh-initial,extraLoh=second-loh};
    }
    static void WeatherHolds()
    {
        List<object> rows=[];
        for(int m=0;m<5;m++) AdditionalReader("empty16",16,m);
        foreach(string name in new[]{"ordinary","sparse","dense","tall"})
        foreach(int d in new[]{16,3})
        for(int m=0;m<5;m++) rows.Add(AdditionalReader(name,d,m));
        Save("held",rows);
        Console.WriteLine("PASS independent retained pairs");
    }

    static void WeatherLarge()
    {
        List<object> rows=[];
        foreach(string name in new[]{"prefix","high","crowded"})
        foreach(int d in new[]{16,3})
        {
            var s=WebFixtures.Make(name);
            long a=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
            var r=new WeatherResponse(s,d,4,1,out var work,out long temporary,out _);
            double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
            long alloc=GC.GetAllocatedBytesForCurrentThread()-a;
            t=Stopwatch.GetTimestamp();
            double checksum=0;
            for(int i=0;i<100000;i++) checksum+=r.Acquire(i%20).Sample(CenterOf(s.Box,i*79%(s.Box.Area*s.Box.Length))).Velocity.Z;
            double sample=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
            var f=(BlockField)r.Field!;
            ulong hash=14695981039346656037UL;
            for(int k=0;k<s.Box.Length;k++) for(int y=0;y<s.Box.Height;y++) for(int x=0;x<s.Box.Width;x++)
            {
                var v=f.At(x,y,k);
                void Mix(uint bits)=>hash=unchecked((hash^bits)*1099511628211UL);
                Mix((uint)v.State);Mix(BitConverter.SingleToUInt32Bits(v.Velocity.X));
                Mix(BitConverter.SingleToUInt32Bits(v.Velocity.Y));Mix(BitConverter.SingleToUInt32Bits(v.Velocity.Z));
            }
            Check(hash==s.Solve(d,false,true).Probe.Hash,"streamed parity");
            rows.Add(new{name,d,ms,alloc,temporary,sample,checksum,hash,r.Payload,work.ScratchBytes,blocks=Distribution(f)});
            Save("corridor",rows);
            Console.WriteLine($"PASS {name} {d}");
        }
    }
}
