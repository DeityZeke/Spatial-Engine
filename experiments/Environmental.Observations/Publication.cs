using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;
using static System.Diagnostics.Stopwatch;
using static System.Math;
namespace Rooms;

enum Refresh { Native, Rebuild, Reuse, Dirty, Lazy }
sealed class Air
{
    public readonly LocalFlowField Data;
    public readonly int Version;
    public Air(LocalFlowField data,int version=0)=>(Data,Version)=(data,version);
    public Vector3 Read(Vector3 p)=>Data.Sample(new(p.X,p.Y,p.Z));
    public static int Page(Vector3 p)=>(int)p.X+4*((int)p.Y+4*(int)p.Z);
    public static int Index(Vector3 p)=>((int)(p.X*4)&3)+4*(((int)(p.Y*4)&3)+4*((int)(p.Z*4)&3));
    public static Vector3 Position(int page,int i)=>new((page&3)+((i&3)+.5f)/4,((page>>2)&3)+(((i>>2)&3)+.5f)/4,(page>>4)+((i>>4)+.5f)/4);
    public Vector3[] Fill(int id)
    {
        var a=new Vector3[64];
        for(int j=0;j<a.Length;j++)a[j]=Read(Position(id,j));
        return a;
    }
    public Air Change(string change,out ulong dirty)
    {
        dirty=0;
        if(change=="same")return this;
        int n=Version+1;
        if(change is "global" or "geometry")
        {
            dirty=ulong.MaxValue;
            return new(Source.Flow(n),n);
        }
        var p=change=="boundary"?new Vector3(.875f,.375f,.375f):new Vector3(.375f);
        var q=change=="boundary"?p+new Vector3(.25f,0,0):new Vector3(3.375f);
        CellAddress At(Vector3 x)=>Source.Lattice.Resolve(new(x.X,x.Y,x.Z),6);
        var v=new Vector3(.1f*n,.2f,0);
        dirty=1UL<<Page(p);
        var updated=Data.SetDelta(At(p),v);
        if(change is "boundary" or "move")
        {
            dirty|=1UL<<Page(q);
            updated=change=="move"?updated.RemoveOperation(At(p)).SetDelta(At(q),v):updated.SetDelta(At(q),v);
        }
        return new(updated,n);
    }
}

// Freeze the directory and every page before a reader receives a reference.
// A lazy miss remains a direct read if the page was not in declared support.
sealed class Snapshot
{
    public readonly Air Owner;
    public readonly int Epoch;
    public readonly Vector3[]?[] Pages;
    public readonly int Built,Shared;
    public Snapshot(Air owner,int epoch,Snapshot? last,ulong dirty,Refresh how,ulong requested)
    {
        Owner=owner;Epoch=epoch;
        if(how==Refresh.Native){Pages=[];return;}
        if(how==Refresh.Rebuild||last==null||how==Refresh.Reuse&&dirty!=0)dirty=ulong.MaxValue;
        Pages=new Vector3[64][];
        for(int i=0;i<64;i++)
        {
            ulong bit=1UL<<i;
            if((dirty&bit)==0&&last!.Pages[i] is {} old){Pages[i]=old;Shared++;}
            else if(how!=Refresh.Lazy||(requested&bit)!=0){Pages[i]=owner.Fill(i);Built++;}
        }
    }
    public Vector3 Read(Vector3 p)=>Pages.Length!=0&&Pages[Air.Page(p)] is {} page?page[Air.Index(p)]:Owner.Read(p);
    public void Validate()
    {
        for(int i=0;i<64;i++)
        for(int j=0;j<64;j++)
        {
            var p=Air.Position(i,j);
            Bench.Check(Read(p)==Owner.Read(p),"historical page");
        }
    }
}

static partial class Bench
{
    static double Sum(Vector3 a)=>a.X+.375*a.Y+.125*a.Z;
    static readonly string[] edits=["local","boundary","move","geometry","global","same"];
    static void Lifecycle()
    {
        using var csv=Csv("life","trace,mode,retain,steps,publications,changes,reads,total,advance,refresh,sample,allocated,built,shared,heldPages,heldViews,peakStep,check");
        var input=Points(Pattern.Hotspots,512,true).Select(p=>p-Lookup.Origin).ToArray();
        ulong support=0;
        foreach(var p in input)support|=1UL<<Air.Page(p);
        foreach(var (name,sim,publish,sample,interval,eventName) in new[]{
            ("Static",1,48,1,0,"same"),("Unchanged",1,1,1,0,"same"),
            ("Slow",1,1,1,8,"local"),("Local",1,1,1,1,"local"),("Global",1,1,1,1,"global"),
            ("SparsePublish",1,4,1,1,"local"),("SparseRead",1,1,4,1,"local"),
            ("SlowSim",4,1,1,1,"local"),("History",1,1,1,1,"mixed")})
        foreach(int retain in name=="History"?new[]{0,1,8,32}:new[]{0})
        {
            double? reference=null;
            foreach(var mode in Rotate(Enum.GetValues<Refresh>(),retain))
            {
                var air=new Air(Source.Flow());
                Snapshot? current=null;
                var history=new Queue<Snapshot>(retain+1);
                int steps=0,pubs=0,changes=0,reads=0,built=0,shared=0;
                ulong dirty=ulong.MaxValue;
                double sum=0;
                long advance=0,refresh=0,consume=0,peak=0;
                long b=Bytes(),start=GetTimestamp();
                for(int t=0;t<48;t++)
                {
                    long t0=GetTimestamp();
                    if(t%sim==0)
                    {
                        if(interval>0&&steps%interval==0)
                        {
                            var change=eventName=="mixed"?edits[steps%edits.Length]:eventName;
                            air=air.Change(change,out ulong changed);
                            dirty|=changed;
                            if(changed!=0)changes++;
                        }
                        steps++;
                    }
                    long t1=GetTimestamp();
                    if(t%publish==0)
                    {
                        current=new(air,++pubs,current,dirty,mode,t%sample==0?support:0);
                        dirty=0;
                        built+=current.Built;shared+=current.Shared;
                        if(history.Count>retain)history.Dequeue();
                        history.Enqueue(current);
                    }
                    long t2=GetTimestamp();
                    if(t%sample==0)
                    {
                        foreach(var p in input)sum+=Sum(current!.Read(p));
                        reads+=input.Length;
                    }
                    long t3=GetTimestamp();
                    advance+=t1-t0;refresh+=t2-t1;consume+=t3-t2;peak=Max(peak,t3-t0);
                }
                double time=Us(GetTimestamp()-start);
                long allocated=Bytes()-b;
                reference??=sum;Check(reference==sum,"invalidation");
                var held=new HashSet<Vector3[]>();
                foreach(var snap in history)
                {
                    snap.Validate();
                    foreach(var page in snap.Pages)if(page!=null)held.Add(page);
                }
                csv.WriteLine($"{name},{mode},{retain},{steps},{pubs},{changes},{reads},{time},{Us(advance)},{Us(refresh)},{Us(consume)},{allocated},{built},{shared},{held.Count},{history.Count},{Us(peak)},{sum:R}");
            }
        }
    }

    // Timed end-to-end reproduction with the actual 10 Hz authoritative driver.
    static void Complete()
    {
        using var csv=Csv("complete","family,n,route,total,simulation,publish,prepare,sample,allocated,publications,iterations,mass,check");
        foreach(var k in new[]{Family.Knots,Family.Tuned,Family.Feature})
        foreach(int n in k==Family.Knots?new[]{0,1,10,100,1000,10000,100000}:new[]{0,1000,10000})
        {
            var points=Enumerable.Range(0,10).Select(i=>Points(Pattern.Moving,n,false,false,i)).ToArray();
            double? check=null;
            foreach(var r in Rotate(k==Family.Knots?new[]{Route.Native,Route.Baked}:new[]{Route.Native,Route.Prepared,Route.Find},n))
            {
                var m=Source.Advance(k==Family.Tuned?Kind.Tuned:Kind.Feature,400);
                long sim=0,pub=0,prepare=0,read=0;
                double sum=0;
                long before=Bytes(),start=GetTimestamp();
                for(int i=0;i<100;i++)
                {
                    long t=GetTimestamp();
                    m.Advance(m.S.At(400+i));
                    long a=GetTimestamp();
                    sim+=a-t;
                    if(n==0||i%10!=9)continue;
                    var s=Source.Publish(k,m,null,i);
                    long b=GetTimestamp();
                    var access=new Reader(s,r);
                    long c=GetTimestamp();
                    sum+=Consume(access,points[i/10]);
                    long d=GetTimestamp();
                    pub+=b-a;prepare+=c-b;read+=d-c;
                }
                double total=Us(GetTimestamp()-start);
                long allocated=Bytes()-before;
                check??=sum;Check(check==sum,"complete");
                csv.WriteLine($"{k},{n},{r},{total},{Us(sim)},{Us(pub)},{Us(prepare)},{Us(read)},{allocated},{(n>0?10:0)},{m.Iterations},{m.Region(0).Mass:R},{sum:R}");
            }
        }
    }
}
