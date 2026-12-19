using System.Diagnostics;
using System.Numerics;
using SpatialLab;
using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

enum Policy { Direct, Prepared, Full, Lazy, Caller, Threshold, Hysteresis, Estimate, Offline }
enum Supply { Native, Pages, All, Future }
record Batch(int Phase,int Site,string Edit,Pattern Pattern,Vector3[] World,Vector3[] Truth,ulong Dirty,int[] Future);

sealed class Window
{
    readonly Vector3[]?[] pages=new Vector3[128][];
    readonly int[] touched=new int[128];
    readonly ulong[] used=new ulong[128];
    readonly bool audit;
    readonly int limit;
    public int Live,Peak,Built,Retired,Unused,Hits,Evictions,Invalid;
    public long FillTime;
    public Window(int limit,bool audit)=>(this.limit,this.audit)=(limit,audit);
    public string Mask(int site)
    {
        ulong mask=0;
        for(int i=0;i<64;i++)if(pages[64*site+i]!=null)mask|=1UL<<i;
        return mask.ToString("X16");
    }
    public void Release(int id)
    {
        if(pages[id]==null)return;
        if(audit)Unused+=64-BitOperations.PopCount(used[id]);
        used[id]=0;pages[id]=null;Live--;Retired++;
    }
    public void Age(int frame,ulong dirty)
    {
        for(int i=0;i<128;i++)
        {
            if(pages[i]==null)continue;
            if(i<64&&(dirty&(1UL<<i))!=0){Invalid++;Release(i);}
            else if(frame-touched[i]>=3)Release(i);
        }
    }
    public Vector3[] Get(Air owner,int id,int frame,bool touch)
    {
        if(pages[id] is {} cached)
        {
            if(touch)touched[id]=frame;
            return cached;
        }
        if(Live>=limit)
        {
            int victim=-1;
            for(int i=0;i<128;i++)
                if(pages[i]!=null&&(victim<0||touched[i]<touched[victim]))victim=i;
            Release(victim);Evictions++;
        }
        long t=GetTimestamp();
        var block=owner.Fill(id%64);
        FillTime+=GetTimestamp()-t;
        pages[id]=block;touched[id]=frame;Built++;Live++;Peak=Max(Peak,Live);
        return block;
    }
    public Vector3 Evaluate(Air owner,Vector3 p,int site,int frame)
    {
        int id=64*site+Air.Page(p),i=Air.Index(p);
        if(audit)
        {
            if(pages[id]!=null)Hits++;
            used[id]|=1UL<<i;
        }
        return Get(owner,id,frame,true)[i];
    }
}

static partial class Bench
{
    static Vector3 Origin(int site)=>Lookup.Origin+new Vector3(512*site,0,0);
    static Batch[] Trace(bool held)
    {
        var batches=new List<Batch>();
        Air[] owners=[new(Source.Flow()),new(Source.Flow(1))];
        for(int phase=1;phase<=13;phase++)
        for(int j=0;j<(held?4+phase%5:6);j++)
        {
            int site=phase is >=9 and <=11?1:0;
            int n=phase switch {
                1 or 11 or 13=>0,2=>8,3=>512,4=>8192,5=>16384,6=>10000,7=>6000,
                8=>j%2==0?3600:4600,9=>8000,10=>128,12=>10000,_=>0
            };
            if(held&&phase!=8)n=n*(1+j%3)/3;
            var pattern=phase switch {
                2 or 10=>Pattern.Small,3 or 4 or 9=>Pattern.Cluster,
                5 or 6=>Pattern.Hotspots,7=>Pattern.Boundary,8=>Pattern.Random,_=>Pattern.Moving
            };
            if(held&&phase is 4 or 9)pattern=Pattern.Random;
            var edit=phase==6?(held&&j%2==0?"global":"local"):phase==7&&j==0?"boundary":"same";
            owners[0]=owners[0].Change(edit,out ulong dirty);
            var points=Points(pattern,n,true,false,batches.Count);
            var truth=new Vector3[n];
            for(int i=0;i<n;i++)
            {
                points[i].X+=512*site;
                var p=points[i]-Origin(site);
                truth[i]=owners[site].Read(p);
                Check(truth[i]==owners[site].Read(Reader.Snap(p,4)),"aligned flow support");
            }
            batches.Add(new(phase,site,edit,pattern,points,truth,dirty,new int[64]));
        }
        // Clairvoyant amortization control. Count upcoming page demand until
        // its content changes or three consecutive idle frames have elapsed.
        for(int f=0;f<batches.Count;f++)
        {
            var a=batches[f];
            int[] last=Enumerable.Repeat(f,64).ToArray();
            ulong stopped=0;
            for(int k=f;k<batches.Count;k++)
            {
                var b=batches[k];
                if(k>f&&a.Site==0)stopped|=b.Dirty;
                if(b.Site!=a.Site)continue;
                foreach(var w in b.World)
                {
                    int id=Air.Page(w-Origin(b.Site));
                    if(k-last[id]>=3||(stopped&(1UL<<id))!=0)continue;
                    last[id]=k;a.Future[id]++;
                }
            }
        }
        return batches.ToArray();
    }

    static Supply Select(Policy policy,Batch b,int previous,ref int low,ref bool dense)
    {
        int n=b.World.Length;
        switch(policy)
        {
            case Policy.Full:return Supply.All;
            case Policy.Lazy:return Supply.Pages;
            case Policy.Caller:
                bool local=b.Pattern is Pattern.Cluster or Pattern.Hotspots or Pattern.Boundary or Pattern.Small;
                return local?(n>128?Supply.Pages:Supply.Native):n>4096?Supply.All:Supply.Native;
            case Policy.Threshold:return previous>=4096?Supply.All:Supply.Native;
            case Policy.Hysteresis:
                low=previous<2048?low+1:0;
                if(previous>=4096)dense=true;
                if(low>=3)dense=false;
                return dense?Supply.All:Supply.Native;
            case Policy.Estimate:
                ulong seen=0;
                for(int i=0;i<Min(n,32);i++)seen|=1UL<<Air.Page(b.World[i]-Origin(b.Site));
                int count=BitOperations.PopCount(seen);
                return n<96*count?Supply.Native:count<=8?Supply.Pages:Supply.All;
            case Policy.Offline:return Supply.Future;
            default:return Supply.Native;
        }
    }
    static void Dynamic()
    {
        using var csv=Csv("dynamic","trace,policy,budget,reads,total,setup,advance,find,decision,maintenance,fill,p95,p99,max,peakPrep,alloc,peakPages,endPages,built,retired,evicted,invalid,changes,unused,hits,g0,g1,g2,pause,heapBefore,heapAfter,workingSet,check");
        using var detail=Csv("frames","trace,policy,budget,frame,phase,site,pattern,reads,revision,strategy,total,prep,decision,pages,built,retired,hits,dirty,local,remote,demand");
        foreach(bool held in new[]{false,true})
        {
            var batches=Trace(held);
            // Exercise every hot loop before the first scored pair, including
            // the per-point registry control and the eviction path.
            if(!held)
                foreach(var p in Enum.GetValues<Policy>())
                    Execute(batches,p,p==Policy.Lazy?16:128,true,new Frame[batches.Length],null,false);
            foreach(var policy in Rotate(Enum.GetValues<Policy>(),held?4:0))
            foreach(int limit in !held&&policy==Policy.Lazy?new[]{128,2,16,0}:new[]{128})
            {
                var rows=new Frame[batches.Length];
                var evidence=new Frame[batches.Length];
                Execute(batches,policy,limit,true,evidence,null,held);
                Execute(batches,policy,limit,false,rows,csv,held);
                for(int i=0;i<rows.Length;i++)
                {
                    var r=rows[i];var a=evidence[i];var b=batches[i];
                    Check(r.Built==a.Built&&r.Total==a.Total&&r.Live==a.Live,"diagnostic parity");
                    detail.WriteLine($"{(held?"held":"main")},{policy},{limit},{i},{b.Phase},{b.Site},{b.Pattern},{b.World.Length},{a.Version},{a.Mode},{r.Time},{r.Prep},{r.Select},{a.Live},{a.Built},{a.Retired},{a.Hits},{b.Dirty:X16},{a.Local},{a.Remote},{a.Demand}");
                }
            }
        }
    }
    record struct Frame(double Time,double Prep,double Select,double Total,int Live,int Built,int Retired,int Hits,int Version,Supply Mode,string? Local,string? Remote,string? Demand);
    static void Execute(Batch[] run,Policy policy,int limit,bool audit,Frame[] frames,StreamWriter? csv,bool held)
    {
        var lattice=new DomainLattice(17,20,20,20);
        CellAddress Key(Vector3 p)=>lattice.Resolve(new(p.X,p.Y,p.Z),17);
        Air[] owners=[new(Source.Flow()),new(Source.Flow(1))];
        long heap=GC.GetTotalMemory(false),gc=GC.GetTotalPauseDuration().Ticks;
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        long bytes=Bytes(),start=GetTimestamp();
        var registry=new Dictionary<CellAddress,Air>{{Key(Origin(0)),owners[0]},{Key(Origin(1)),owners[1]}};
        Window? cache=limit>0&&policy is not (Policy.Direct or Policy.Prepared)?new(limit,audit):null;
        long init=GetTimestamp()-start,advance=0,find=0,choose=0,maint=0;
        int[] counts=[0,0],low=[0,0];bool[] dense=[false,false];
        Supply[] last=[Supply.Native,Supply.Native];
        int changes=0,reads=0;
        double sum=0;
        for(int i=0;i<run.Length;i++)
        {
            var b=run[i];
            int site=b.Site,n=b.World.Length;
            long t=GetTimestamp();
            owners[0]=owners[0].Change(b.Edit,out ulong dirty);
            if(dirty!=0)registry[Key(Origin(0))]=owners[0];
            long a=GetTimestamp();
            var owner=n>0&&policy!=Policy.Direct?registry[Key(b.World[0])]:owners[site];
            long f=GetTimestamp();
            var mode=limit==0?Supply.Native:Select(policy,b,counts[site],ref low[site],ref dense[site]);
            if(mode!=last[site])changes++;
            last[site]=mode;
            if(policy is Policy.Threshold or Policy.Hysteresis)counts[site]=n;
            long c=GetTimestamp();
            long fill=cache?.FillTime??0;
            int built=cache?.Built??0,retired=cache?.Retired??0,hits=cache?.Hits??0;
            cache?.Age(i,dirty);
            long m=GetTimestamp();
            if(mode==Supply.All&&n>0)
                for(int j=0;j<64;j++)cache!.Get(owner,site*64+j,i,true);
            var origin=Origin(site);
            ulong demand=0;
            for(int j=0;j<n;j++)
            {
                var w=b.World[j];var p=w-origin;
                Vector3 v;
                if(policy==Policy.Direct)v=registry[Key(w)].Read(p);
                else if(mode==Supply.Native||mode==Supply.Future&&b.Future[Air.Page(p)]<96)v=owner.Read(p);
                else v=cache!.Evaluate(owner,p,site,i);
                if(audit){Check(v==b.Truth[j],"stale replay");demand|=1UL<<Air.Page(p);}
                sum+=Sum(v);
            }
            long stop=GetTimestamp();
            advance+=a-t;find+=f-a;choose+=c-f;maint+=m-c;reads+=n;
            frames[i]=new(Us(stop-t),Us((cache?.FillTime??0)-fill),Us(c-f),sum,cache?.Live??0,
                (cache?.Built??0)-built,(cache?.Retired??0)-retired,(cache?.Hits??0)-hits,owner.Version,mode,
                audit?cache?.Mask(0):null,audit?cache?.Mask(1):null,audit?demand.ToString("X16"):null);
        }
        double elapsed=Us(GetTimestamp()-start);
        long allocated=Bytes()-bytes;
        Check((cache?.Live??0)==0,"unretired");
        if(audit)
        {
            proofHits=cache?.Hits??0;proofUnused=cache?.Unused??0;
            return;
        }
        double pause=(GC.GetTotalPauseDuration().Ticks-gc)*.1;
        var endHeap=GC.GetTotalMemory(false);
        int gen0=GC.CollectionCount(0)-g0,gen1=GC.CollectionCount(1)-g1,gen2=GC.CollectionCount(2)-g2;
        var time=frames.Select(r=>r.Time).Order().ToArray();
        using var process=Process.GetCurrentProcess();
        csv!.WriteLine($"{(held?"held":"main")},{policy},{limit},{reads},{elapsed},{Us(init)},{Us(advance)},{Us(find)},{Us(choose)},{Us(maint)},{Us(cache?.FillTime??0)},{time[(int)Ceiling(.95*time.Length)-1]},{time[(int)Ceiling(.99*time.Length)-1]},{time[^1]},{frames.Max(r=>r.Prep)},{allocated},{cache?.Peak??0},{cache?.Live??0},{cache?.Built??0},{cache?.Retired??0},{cache?.Evictions??0},{cache?.Invalid??0},{changes},{proofUnused},{proofHits},{gen0},{gen1},{gen2},{pause},{heap},{endHeap},{process.WorkingSet64},{sum:R}");
    }
    static int proofHits,proofUnused;
}
