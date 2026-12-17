using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab.Smoke;

internal static partial class Program
{
    static void Budget()
    {
        Host.Refresh();
        Check(Host.PeakWorkingSet64<3900L<<20 && GC.GetTotalAllocatedBytes()<250L<<30 &&
              Stopwatch.GetElapsedTime(start).TotalMinutes<29,"6A-C budget");
    }
    static void Archive(object o)
    {
        Budget();
        File.WriteAllText(Path.Combine(output,task+".json"),JsonSerializer.Serialize(
            new{task,checks,Host.PeakWorkingSet64,allocated=GC.GetTotalAllocatedBytes(),Stopwatch.Frequency,data=o},
            new JsonSerializerOptions{IncludeFields=true}));
    }
    static double[] Profile(double[] a)
    {
        var p=new double[32];
        for(int i=0;i<a.Length;i++)p[i/32%32]+=a[i]/1024;
        return p;
    }
    static double Center(double[] p)
    {
        double weighted=0;
        for(int i=0;i<p.Length;i++)weighted+=p[i]*(i+.5)/4;
        return p.Sum()==0?0:weighted/p.Sum();
    }
    static double[] CoverageOf(double[] a)
    {
        var coverage=new double[32];
        for(int i=0;i<a.Length;i++)if(a[i]>=.1)coverage[i/32%32]+=1/1024d;
        return coverage;
    }
    static double Layer(double[] coverage)=>coverage.Reverse().TakeWhile(c=>c>=.5).Count()/4d;
    static object Difference(double[] a,int[] sizes,double[] b)
    {
        var p=Profile(a);var q=Profile(b);
        double mae=0,max=0,filled=0,load=0,seam=0,baseSeam=0;
        int count=0;
        for(int i=0;i<a.Length;i++)
        {
            double e=Math.Abs(a[i]-b[i]);mae+=e;max=Math.Max(max,e);
            if(b[i]>=.1){filled+=e;load+=b[i];count++;}
            void Face(int j)
            {
                if(sizes[i]==sizes[j])return;
                seam=Math.Max(seam,Math.Max(e,Math.Abs(a[j]-b[j])));
                baseSeam=Math.Max(baseSeam,Math.Max(b[i],b[j]));
            }
            if(i%32!=31)Face(i+1);
            if(i/32%32!=31)Face(i+32);
            if(i<31744)Face(i+1024);
        }
        var ac=CoverageOf(a);var bc=CoverageOf(b);
        double centroid=Math.Abs(Center(p)-Center(q)),depth=Math.Abs(Layer(ac)-Layer(bc)),
            moment=16*Math.Abs(p.Sum()*Center(p)-q.Sum()*Center(q)),
            profile=p.Zip(q,(x,y)=>Math.Abs(x-y)).Max(),top=Math.Abs(ac[31]-bc[31]);
        double mean=mae/a.Length,loaded=filled/Math.Max(1,count);
        return new{mean,max,loaded,seam,centroid,profile,moment,depth,top,
            fail=new{mean=mean>.015+.15*b.Average(),peak=max>.2+.25*b.Max(),seam=seam>.1+.2*baseSeam,
                loaded=loaded>.05+.15*load/Math.Max(1,count),centroid=centroid>.5,relevant=centroid>.5&&q.Sum()*16>=.01,
                moment=moment>.5*q.Sum()*16+1e-9,profile=profile>.05+.15*q.Max(),top=top>.10,depth=depth>.5}};
    }
    static SmokeField Lane(int lane,bool diag=false)=>new(lane==0?SmokeMode.Fine:SmokeMode.Adaptive,diagnostics:diag,policy:lane<2?0:(Condensation)(lane-1));
    static string Cache=>Path.Combine(output,"controls.tmp");
    static void Extended(bool alternative)
    {
        using var cache=File.Open(Cache,alternative?FileMode.Open:FileMode.Create);
        var fields=new[]{Lane(alternative?2:0,true),Lane(alternative?3:1,true)};
        foreach(var f in fields){f.AuditEnabled=true;Source(f);}
        List<object> rows=[];
        int stop=alternative?(int)(cache.Length/(2*32768*8))-152:1024;
        var prev=new (int split,int merge,long eval,long moved)[2];
        var cpu=Host.TotalProcessorTime;
        for(int t=1;t<=stop+152;t++)
        {
            double[][] reference=[new double[32768],new double[32768]];
            if(alternative)foreach(var b in reference)cache.ReadExactly(MemoryMarshal.AsBytes(b.AsSpan()));
            for(int j=0;j<2;j++)
            {
                int lane=j+(alternative?2:0);
                var f=fields[j];
                if(t==stop+1)Off(f);
                if(t==stop+121)f.Decay=1;
                long before=GC.GetAllocatedBytesForCurrentThread();
                long startTick=Stamp();
                for(int i=0;i<40;i++)f.Advance(.025);
                double ms=Stopwatch.GetElapsedTime(startTick).TotalMilliseconds;
                long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                var v=f.Publish();
                double residual=Audit(v);
                Check(Math.Abs(v.Ledger.Emitted-2*Math.Min(t,stop))<1e-7,"source lifetime");
                var a=Expand(v,out var sizes);
                Check(!sizes.Contains(0),"gap");
                if(!alternative){reference[j]=a;cache.Write(MemoryMarshal.AsBytes(a.AsSpan()));}
                var p=Profile(a);var cov=CoverageOf(a);double depth=Layer(cov);
                if(depth>=7.75&&t<stop)stop=t;
                int slab=0,active=0,empty=0,root=0,meter=0,fine=0;
                foreach(var c in v.Cells)
                {
                    if(c.Mass==0)empty++;
                    if(c.Active)active++;
                    if(c.Slab)slab++;else if(c.H==16)root++;else if(c.H==4)meter++;else fine++;
                }
                var (regular,meaningful,area)=f.ContactAudit();
                var last=prev[j];
                rows.Add(new{t,lane,v.Ledger.Current,residual,depth,top=cov[31],filled=cov.Sum()*16,
                    topMeter=p.Skip(28).Sum()*16,centroid=Center(p),peak=a.Max(),profile=p,coverage=cov,
                    cv=p[31]==0?0:Math.Sqrt(a.Where((x,i)=>i/32%32==31).Average(x=>Math.Pow(x-p[31],2)))/p[31],
                    f.Records,active,empty,root,meter,fine,slab,branches=f.Sites>0?f.Sites-f.Records:0,
                    emitter=sizes[15+32+15*1024],fineInside=sizes.Where((x,i)=>i/32%32>=33-depth*4&&x==1).Count(),
                    fineFront=sizes.Where((x,i)=>i/32%32==32-depth*4&&x==1).Count(),
                    f.Splits,f.Merges,split=f.Splits-last.split,merge=f.Merges-last.merge,f.EmptyMerges,
                    f.LoadedMerges,f.RootLoaded,f.FirstLoaded,f.MergedMass,f.Reopened,f.Groups,f.Links,
                    regular,meaningful,area,f.EdgeCapacityBytes,f.EstimatedBytes,bytes,ms,
                    evaluated=f.Evaluations-last.eval,moved=f.Transfers-last.moved,
                    vs0=j==0&&!alternative?null:Difference(a,sizes,reference[0]),
                    vs1=alternative?Difference(a,sizes,reference[1]):null});
                prev[j]=(f.Splits,f.Merges,f.Evaluations,f.Transfers);
            }
            if(t%50==0||t==48){Budget();Console.WriteLine($"{t} s {fields[1].Records} records");cache.Flush();}
        }
        Archive(new{stop,rows,cpu=(Host.TotalProcessorTime-cpu).TotalMilliseconds,summary=fields.Select(f=>
            new{f.Ticks,f.PeakEdges,f.PeakRecords,f.PeakSites,f.Rebuilt,f.Losses,f.Steps,f.Evaluations,f.Publish().Ledger})});
    }
}
