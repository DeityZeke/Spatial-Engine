using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab.Refinement;

// U,V are transverse. K increases with travel, including on negative world axes.
internal readonly record struct Corridor
{
    public readonly int Bits, Blocks, Axis, N;
    public Corridor(int bits, int blocks=2, int axis=3)
    {
        if (bits is <2 or >24 || bits%2!=0 || blocks is <1 or >256 || axis is not (-1 or 1 or -3 or 3))
            throw new ArgumentOutOfRangeException();
        Bits=bits; Blocks=blocks; Axis=axis; N=1<<Bits;
    }
    public long Area => (long)N*N;
    public long Exit => Axis>0 ? ((long)Blocks-1)*N : (1L-Blocks)*N;
    public GridPoint Cell(int u,int v,long k)
    {
        long a=u-2L*N, b=v+N, z=Axis>0?k-N:N-1L-k;
        return Math.Abs(Axis)==3 ? new(a,b,z) : new(z,b,a);
    }
}

internal enum Outcome : byte { Open, Blocked, Unknown, Branch }
internal struct Tile(int u,int v,int side)
{
    public int U=u,V=v,Side=side,First;
    public Outcome State;
    public bool Closed;
    public readonly long Area => (long)Side*Side;
}

internal struct Counts
{
    public int Incoming,Active,Peak,Generated,Splits,Terminals,Merges,Depth;
    public int Passes,Mixed,Visits,Classifications,Reads;
    public long Open,Blocked,Unknown,Skipped;
    public readonly int Queries => Classifications+Reads;
    public readonly int PeakBytes => Generated*Unsafe.SizeOf<Tile>();
    public readonly int Leaves => Active+Terminals;
}

internal readonly record struct Step(string Kind,int Id,int U,int V,int Side,long K,int Level,int FirstChild,int Children,
    long Area,int Active,int Records,int Terminal,int Merges,int Queries,int Visits,long Blocked,long Unknown,int Bytes);

// Operational records live in a bounded reusable arena. Trace collection is optional and excluded from timing.
internal sealed class Traversal
{
    private readonly Tile[] nodes;
    private OccupancyView view;
    private Corridor box;
    private int factor, order, budget;
    private List<Step>? events;
    private Counts c;
    public int CapacityBytes => nodes.Length*Unsafe.SizeOf<Tile>();
    public ReadOnlySpan<Tile> Records => nodes.AsSpan(0,c.Generated-c.Merges*factor*factor);
    public Traversal(int capacity=16384)
    {
        if(capacity is <1 or >131072) throw new ArgumentOutOfRangeException(nameof(capacity));
        nodes=new Tile[capacity];
    }
    private void Emit(string kind,int id,long k,int children=0)
    {
        if(events==null) return;
        ref var t=ref nodes[id];
        int level=(box.Bits-BitOperations.Log2((uint)t.Side))/(factor==4?2:1);
        if(events.Count>=100000) throw new InvalidOperationException("Trace budget");
        events.Add(new(kind,id,t.U,t.V,t.Side,k,level,t.First,children,t.Area,c.Active,c.Generated,c.Terminals,
            c.Merges,c.Queries,c.Visits,c.Blocked,c.Unknown,c.PeakBytes));
    }

    public Counts Run(OccupancyView snapshot,Corridor space,int width,List<Step>? trace=null,int siblingOrder=0,int proofBudget=int.MaxValue)
    {
        if(width is not (1 or 2 or 4) || space.N==0 || snapshot.Lattice.MaxDepth!=space.Bits ||
            width==1 && space.N>64 || proofBudget<0) throw new ArgumentOutOfRangeException();
        view=snapshot; box=space; factor=width; events=trace; order=siblingOrder; budget=proofBudget;
        int count=width==1?(int)space.Area:1;
        if(count>nodes.Length) throw new InvalidOperationException("Footprint budget");
        c=new(){Incoming=count,Generated=count,Active=count,Peak=count,Open=space.Area};
        if(width==1)
        {
            for(int i=0;i<count;i++)
            {
                nodes[i]=new(i%space.N,i/space.N,1);
                for(long k=0;k<(long)space.N*space.Blocks && !nodes[i].Closed;k++) Visit(i,k,space.Bits);
            }
        }
        else
        {
            nodes[0]=new(0,0,space.N);
            Emit("launch",0,0);
            for(int block=0;block<space.Blocks && !nodes[0].Closed;block++)
                Visit(0,(long)block*space.N,0);
            Emit("exit",0,(long)space.Blocks*space.N);
        }
        return c;
    }

    private void Visit(int id,long k,int depth)
    {
        ref Tile t=ref nodes[id];
        c.Visits++;
        var point=box.Cell(t.U,t.V,k);
        RegionOccupancy state;
        if(t.Side==1)
        {
            c.Reads++;
            state=view.GetCell(point) switch
            {
                PointOccupancy.Empty=>RegionOccupancy.Empty,
                PointOccupancy.Occupied=>RegionOccupancy.Full,
                _=>RegionOccupancy.Unresolved
            };
        }
        else
        {
            c.Classifications++;
            var a=view.Lattice.ResolveFinest(point,box.Bits-BitOperations.Log2((uint)t.Side));
            var proof=view.Classify(a,maxWork:budget);
            if(proof.Stop==QueryStop.WorkBudget) { Close(id,k,Outcome.Unknown); return; }
            state=proof.Occupancy;
        }
        if(state==RegionOccupancy.Empty)
        {
            c.Passes++;
            c.Skipped+=t.Side;
            Emit("pass",id,k);
            return;
        }
        if(state==RegionOccupancy.Full || t.Side==1)
        {
            Close(id,k,state==RegionOccupancy.Full?Outcome.Blocked:Outcome.Unknown);
            return;
        }
        c.Mixed++;
        int side=t.Side/factor, count=factor*factor;
        if(t.State!=Outcome.Branch)
        {
            if(c.Generated>nodes.Length-count) throw new InvalidOperationException("Footprint budget");
            t.State=Outcome.Branch;
            t.First=c.Generated;
            for(int j=0;j<count;j++)
                nodes[c.Generated++]=new(t.U+j%factor*side,t.V+j/factor*side,side);
            c.Splits++;
            c.Active+=count-1;
            c.Peak=Math.Max(c.Peak,c.Active);
            c.Depth=Math.Max(c.Depth,depth+1);
            Emit("split",id,k,count);
        }
        else Emit("revisit",id,k);

        // The same transverse owner spans successive longitudinal slices.
        bool closed=true;
        for(int j=0;j<count;j++)
        {
            int index=order switch {1=>count-1-j,2=>(j*5+depth+1)%count,_=>j};
            int child=t.First+index;
            for(int z=0;z<factor && !nodes[child].Closed;z++) Visit(child,k+z*side,depth+1);
            closed &= nodes[child].Closed;
        }
        t.Closed=closed;
    }

    private void Close(int id,long k,Outcome outcome)
    {
        ref Tile t=ref nodes[id];
        if(t.Closed) return;
        t.Closed=true;
        if(t.State==Outcome.Branch)
        {
            for(int i=0;i<factor*factor;i++) Close(t.First+i,k,outcome);
            return;
        }
        t.State=outcome;
        c.Active--; c.Terminals++; c.Open-=t.Area;
        if(outcome==Outcome.Blocked) c.Blocked+=t.Area; else c.Unknown+=t.Area;
        Emit(outcome==Outcome.Blocked?"block":"unknown",id,k);
    }

    // Explicitly revalidate the whole old topology against a now clear corridor.
    // No mutation if any proof is insufficient. Diagnostic only, never used by Run.
    public Counts CollapseClear(OccupancyView fresh)
    {
        if(factor<2 || c.Merges!=0 || !ReferenceEquals(fresh.Lattice,view.Lattice)) throw new InvalidOperationException();
        for(int b=0;b<box.Blocks;b++)
        {
            var a=fresh.Lattice.ResolveFinest(box.Cell(0,0,(long)b*box.N),0);
            if(fresh.Classify(a).Occupancy!=RegionOccupancy.Empty) throw new InvalidOperationException("Missing clear proof");
        }
        view=fresh;
        c.Classifications+=box.Blocks; c.Visits+=box.Blocks;
        for(int id=c.Generated-1;id>=0;id--)
        {
            ref Tile t=ref nodes[id];
            if(t.State==Outcome.Branch)
            {
                c.Active-=factor*factor-1;
                c.Merges++;
                Emit("merge",id,0,factor*factor);
            }
            else if(t.Closed)
            {
                if(t.State==Outcome.Blocked) c.Blocked-=t.Area; else c.Unknown-=t.Area;
                c.Open+=t.Area; c.Terminals--; c.Active++;
                c.Peak=Math.Max(c.Peak,c.Active);
                Emit("restore",id,0);
            }
            t.State=Outcome.Open; t.Closed=false; t.First=0;
        }
        return c;
    }
}
