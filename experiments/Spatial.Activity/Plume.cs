using System.Numerics;
using Spatial.Next;

namespace Spatial.Activity;

public readonly record struct Influence(double X=0,double Y=0,double Rise=1.5);
public sealed class Trace
{
    public readonly List<Cell> Queries=[];
    public int Ceiling;
    public readonly List<Cell> Modified=[],Fading=[],Native=[];
    public readonly HashSet<Cell> Endpoints=[];
    public readonly List<Cell> New=[],Removed=[],Arrivals=[];
    public readonly List<(Cell From,Cell To)> Faces=[];
    internal void Clear(){Modified.Clear();Fading.Clear();Native.Clear();Endpoints.Clear();Queries.Clear();Ceiling=0;New.Clear();Removed.Clear();Arrivals.Clear();Faces.Clear();}
}

/// <summary>Sealed support. Unknown faces block transport. Prescribed inputs use upwind donor values.</summary>
public sealed partial class Plume
{
    readonly Dictionary<Cell,Brick> pages=[];
    readonly List<(Cell Key,Brick Page)> live=[];
    readonly SortedList<int,(Cell Site,double Rate)> sources=[];
    Observation? cached;
    readonly int e;
    readonly bool condense,scan;
    readonly double h;
    public Region Domain {get;private set;}
    public Trace? Diagnostics {get;init;}
    public Func<Cell,Influence?>? Provider {get;set;}
    public double Decay {get;set;}
    public double Seconds,Issued,Dissipated,Displaced,Discarded;
    public long Starts,Stops,Refinements,Collapses,Inspections,Visits,Transfers,Crossings,Samples,Missing,Revision,Peak;
    public int Blocks=>live.Count;
    public int Capacity=>pages.Capacity;
    public int Active=>live.Sum(x=>x.Page.Count);
    public int Values=>live.Sum(x=>x.Page.Data.Length);
    public int Slots=>Blocks*e*e*e;
    public long Payload=>8L*(Values+Slots+Slots/64);
    public Plume(Region domain,int edge=4,bool adaptive=false,bool scan=false)
    {
        if(domain.Scale is not (1 or 2 or 4)||domain.Metres is <1 or >65536||edge is not(4 or 8 or 16))
            throw new ArgumentOutOfRangeException();
        Domain=domain;e=edge;condense=adaptive;this.scan=scan;h=1d/domain.Scale;
    }

    public Publication Publishing {get;init;}
    Dictionary<Cell,int>? indices;
    public Observation Publish()=>cached??=Copy();
    public Observation Copy()=>new(Domain,e,Revision,pages,Publishing,ref indices);
    void Changed(){Revision++;cached=null;}
    public void Set(int id,Cell p,double rate)
    {
        if(Domain.State(p)!=PointOccupancy.Empty||!(rate>=0&&rate<=1000))throw new ArgumentException();
        if(rate==0)sources.Remove(id);else sources[id]=(p,rate);
    }
    public void Remove(int id)=>sources.Remove(id);
    Brick Allocate(Cell key)
    {
        var b=new Brick(e);
        indices=null;pages.Add(key,b); live.Add((key,b));Starts++;
        Peak=Math.Max(Peak,Blocks);
        Diagnostics?.New.Add(key);
        return b;
    }
    Brick Ensure(Cell p)=>pages.TryGetValue(p.Key(e),out var b)?b:Allocate(p.Key(e));

    // Explicitly accounted initial mass, for checkpoint import and slab tests.
    public void Seed(Cell p,double mass)
    {
        if(Seconds!=0||!(mass>0&&double.IsFinite(mass))||Domain.State(p)!=PointOccupancy.Empty)
            throw new ArgumentException();
        var b=Ensure(p);
        int i=p.Offset(e);
        if(b.Get(i)!=0)throw new ArgumentException();
        b.Store(i,mass);Issued+=mass;Changed();
    }
    public void Replace(OccupancyView geometry)
    {
        var next=Domain with {Geometry=geometry};
        foreach(var src in sources.Values)
            if(next.State(src.Site)!=PointOccupancy.Empty)throw new ArgumentException("Covered source");
        foreach(var (p,b) in live)
        for(int i=0;i<b.Delta.Length;i++)
            if(b.Get(i)>0&&next.State(p.At(i,e))==PointOccupancy.Nonresident)
                throw new ArgumentException("Loss of coverage");
        InvalidateSupport();air=0;
        Domain=next;
        foreach(var (p,b) in live)
        {
            b.Expand();
            for(int i=0;i<b.Data.Length;i++)
                if(b.Data[i]>0&&next.State(p.At(i,e))==PointOccupancy.Occupied)
                {Displaced+=b.Data[i];b.Store(i,0);}
        }
        Finish();Changed();
    }
    void Finish()
    {
        for(int j=live.Count-1;j>=0;j--)
        {
            var (p,b)=live[j];
            if(b.Count==0)
            {
                indices=null;pages.Remove(p);live[j]=live[^1];live.RemoveAt(live.Count-1);
                Stops++;Diagnostics?.Removed.Add(p);
            }
            else if(condense&&b.Data.Length==b.Delta.Length&&b.Compress())Collapses++;
        }
    }

    // Optional presentation policy. Never invoked by exact stepping.
    public void Cull(double threshold)
    {
        if(!(threshold>0&&double.IsFinite(threshold)))throw new ArgumentException();
        foreach(var (_,b) in live)
        {
            b.Expand();
            for(int i=0;i<b.Data.Length;i++)
                if(b.Data[i]<threshold){Discarded+=b.Data[i];b.Store(i,0);}
        }
        Finish();Changed();
    }

    Influence Input(Cell p)
    {
        if(Provider!=null)
        {
            Samples++;
            if(Provider(p) is {} v)
            {
                if(!(Math.Abs(v.X)<=1&&Math.Abs(v.Y)<=.5&&v.Rise>=0&&v.Rise<=2))
                    throw new ArgumentException("Prescribed bounds");
                return v;
            }
            Missing++;
        }
        return new(Rise:1.5);
    }

    void Send(Cell p,Brick a,int i)
    {
        double inv=1/(h*h*h),c=a.Get(i)*inv;
        var flow=Input(p);
        // In a verified clear cube only the six outer planes can obstruct a face.
        // Keep traced calls on the general path for acquisition diagnostics.
        bool clear=Domain.Geometry==null&&Diagnostics==null;
        int side=Domain.Side;
        for(int axis=0;axis<3;axis++)
        for(int sign=-1;sign<=1;sign+=2)
        {
            var q=p.Move(axis,sign);
            Inspections++;
            if(clear)
            {
                if((uint)q.X>=side||(uint)q.Y>=side||(uint)q.Z>=side)continue;
            }
            else if(!Open(q))continue;
            bool local=p.Key(e)==q.Key(e);
            Brick? b=local?a:pages.GetValueOrDefault(q.Key(e));
            int k=q.Offset(e);
            double d=(b?.Get(k)??0)*inv;
            if(sign<0&&d>0)continue; // positive neighbor owns a shared wet face
            double flux;
            if(axis==1)flux=(sign>0?flow.Rise*c/(1+d/1.5):0)+.09*(c-d)/h;
            else
            {
                bool lid=clear?p.Y==side-1:!Open(p.Move(1,1),true)||!Open(q.Move(1,1),true);
                flux=(lid?.22:.035+.15*Math.Min(1,(c+d)*.25))*(c-d)/h;
            }
            if(Provider!=null&&axis!=2)
            {
                // Separate bounded donor outflows permit opposing local influences.
                var other=d>0?Input(q):default;
                flux+=Math.Max(0,sign*(axis==0?flow.X:flow.Y))*c-Math.Max(0,-sign*(axis==0?other.X:other.Y))*d;
            }
            double moved=h*h*Dt*flux;
            if(moved==0)continue;
            b??=Allocate(q.Key(e));
            a.Delta[i]-=moved;b.Delta[k]+=moved;Transfers++;
            if(Application!=Execution.Full&&e==4){a.Changed|=1UL<<i;b.Changed|=1UL<<k;}
            if(!local)Crossings++;
            if(Diagnostics is {} trace)
            {
                if(d==0)trace.Arrivals.Add(q);
                trace.Endpoints.Add(p);trace.Endpoints.Add(q);
                trace.Faces.Add(moved>0?(p,q):(q,p));
            }
        }
    }

    public const double Dt=.025;
    public void Step()
    {
        if(!(Decay>=0&&Decay<=4))throw new ArgumentException();
        Diagnostics?.Clear();
        Seconds+=Dt;
        if(Blocks==0&&sources.Count==0)return;
        Changed();
        if(Domain.Geometry!=null&&Access!=Acquisition.Point)reader??=new(Domain.Geometry,Access);
        int frozen=Blocks;
        for(int j=0;Transport&&j<frozen;j++)
        {
            var (p,b)=live[j];
            PrepareSupport(p,b);
            if(scan)
            {
                for(int i=0;i<b.Delta.Length;i++)
                {Visits++;if(b.Get(i)>0)Send(p.At(i,e),b,i);}
            }
            else for(int w=0;w<b.Mask.Length;w++)
            for(ulong bits=b.Mask[w];bits!=0;bits&=bits-1)
            {
                int i=64*w+BitOperations.TrailingZeroCount(bits);
                Visits++;Send(p.At(i,e),b,i);
            }
        }
        double keep=Math.Exp(-Decay*Dt);
        foreach(var (key,b) in live)Apply(key,b,keep);
        double deposit=Decay*Dt<1e-6?Dt*(1-Decay*Dt/2+Decay*Dt*Decay*Dt/6):(1-keep)/Decay;
        for(int j=0;j<sources.Count;j++)
        {
            var (p,rate)=sources.Values[j];
            var b=Ensure(p);int i=p.Offset(e);
            Issued+=rate*Dt;Dissipated+=rate*(Dt-deposit);
            b.Expand();b.Store(i,b.Data[i]+rate*deposit);Diagnostics?.Modified.Add(p);
        }
        Finish();
    }
}
