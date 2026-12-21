using System.Diagnostics;

namespace SpatialLab.Thermal;

// Sandbox.5C only. A branch is an address container, never a heat owner.
internal sealed partial class RoomHeat
{
    class Node(RoomPoint p,int h,bool solid,double born)
    {
        internal readonly RoomPoint P=p;
        internal readonly int H=h;
        internal double Born=born;
        internal bool Solid=solid,Active,Pending,Source;
        internal Node[]? Children;
        internal double E,C,K,Sum,Out,Impact;
        internal int Slot;
    }
    internal enum Phase { Predict,Split,Merge,Connect,Map,Stability,Conduct,Advect }
    internal readonly long[] Ticks=new long[8];
    internal readonly bool Trace;
    long Start()=>Trace?Stopwatch.GetTimestamp():0;
    void End(Phase p,long t) { if(Trace) Ticks[(int)p]+=Stopwatch.GetTimestamp()-t; }

    readonly Dictionary<RoomPoint,Node> roots=[];
    readonly List<Node> leaves=[],branches=[],requests=[];
    readonly SortedList<long,(RoomPoint P,double W)> heaters=new();
    readonly RoomPoint lo,hi;
    readonly bool background;
    readonly ThermalMaterial air,wall;
    readonly int mode,minH;
    OccupancyView geometry;
    RoomFlow? flow;
    double speed,initial,absolute;
    int count;
    bool dirty=true;
    internal double Seconds,Input,Boundary,Imported,Exported,LastStep,MaxDisturbance;
    internal long Steps,Classes,Reads,SourceSplits,TransferSplits,FixedSplits,MaterialSplits,Merges,
        HeldSource,HeldSpan,HeldNested,HeldMixed,HeldDemand,HeldYoung,Rebuilds,Bindings,Idle;
    internal readonly List<(RoomPoint P,int H,string Kind)> Events=[];
    internal int Count=>count;
    internal int Roots=>roots.Count;
    internal int Branches=>branches.Count;
    internal double Energy=>leaves.Sum(n=>n.E);
    internal double Residual=>Energy-(initial+Input+Boundary+Imported-Exported);
    internal double Tolerance=>Math.Max(1e-7,absolute*1e-9);

    internal RoomHeat(int candidate,RoomPoint min,RoomPoint max,OccupancyView occupancy,
        int finest=1,bool implicitAir=false,bool trace=false,ThermalMaterial? empty=null,
        ThermalMaterial? solid=null,double start=20,int locality=0)
    {
        if(candidate is <0 or >4 || finest is not (1 or 4) || min.Block(16)!=min ||
            max.Block(16)!=max || !min.Inside(min,max) || !double.IsFinite(start)) throw new ArgumentException();
        if(locality is <0 or >3 || locality!=0 && candidate!=4) throw new ArgumentException();
        Locality=locality;
        if(locality is 1 or 2) local=new();
        if(locality==3) halo=[];
        lo=min;hi=max;mode=candidate;minH=finest;geometry=occupancy;Trace=trace;
        air=empty??new(1000,100);wall=solid??new(4000,0);
        air.Validate();wall.Validate();
        background=implicitAir;
        if(background && (start!=20 || min.Y!=0 || min.Z!=0 || max.Y!=32 || max.Z!=32 ||
            min.X>0 || max.X<32 || candidate!=4)) throw new ArgumentException();
        for(int x=background?0:min.X;x<(background?32:max.X);x+=16)
        for(int y=min.Y;y<max.Y;y+=16)
        for(int z=min.Z;z<max.Z;z+=16)
        {
            var p=new RoomPoint(x,y,z);
            AddRoot(p,background?0:MaterialMask(occupancy,p));
        }
        Rebuild();
        foreach(var n in leaves) n.E=(start-20)*n.C;
        initial=Energy;absolute=Math.Abs(initial);
    }

    ulong MaterialMask(OccupancyView view,RoomPoint p)
    {
        var l=view.Lattice;
        GridPoint o=new(p.X/4,p.Y/4,p.Z/4);
        var r=view.Classify(l.ResolveFinest(o,l.MaxDepth-2));
        Classes++;
        if(r.Stop!=QueryStop.Complete) throw new InvalidOperationException("Unknown block");
        if(r.Occupancy==RegionOccupancy.Full) return ulong.MaxValue;
        if(r.Occupancy==RegionOccupancy.Empty) return 0;
        if(r.Occupancy!=RegionOccupancy.Mixed) throw new InvalidOperationException("Unknown block");
#if !LOCAL_LAYOUTS
        // Historical generated adapters and Lean require the point path.
        if(view.SupportsRegionalCells) return CopyMixed(view,o);
#endif
        ulong mask=0;
        for(int i=0;i<64;i++)
        {
            var occ=view.GetCell(new(o.X+i%4,o.Y+i/4%4,o.Z+i/16));
            Reads++;
            if(occ==PointOccupancy.Occupied) mask|=1UL<<i;
            else if(occ!=PointOccupancy.Empty) throw new InvalidOperationException("Unknown material");
        }
        return mask;
    }

#if !LOCAL_LAYOUTS
    // Keep the 64-coordinate buffer off the homogeneous and fallback paths.
    static ulong CopyMixed(OccupancyView view,GridPoint origin)
    {
        var lattice=view.Lattice;
        var region=lattice.ResolveFinest(origin,lattice.MaxDepth-2);
        Span<GridPoint> cells=stackalloc GridPoint[64];
        var copy=view.CopyOccupied(region,cells);
        if(!copy.IsExact) throw new InvalidOperationException("Unknown material");
        ulong mask=0;
        foreach(var cell in cells[..copy.Written])
        {
            long x=cell.X-origin.X,y=cell.Y-origin.Y,z=cell.Z-origin.Z;
            if((ulong)(x|y|z)>3) throw new InvalidOperationException("Outside material block");
            mask|=1UL<<(int)(x+4*y+16*z);
        }
        return mask;
    }
#endif

    void AddRoot(RoomPoint p,ulong mask)
    {
        var n=Make(p,16,mask==ulong.MaxValue,null);
        roots.Add(p,n);
        if(++count>160000) throw new InvalidOperationException("Leaf cap");
        dirty=true;
        if(mask!=0 && mask!=ulong.MaxValue)
        {
            Split(n,"material");
            for(int i=0;i<64;i++) n.Children![i].Solid=(mask&(1UL<<i))!=0;
        }
        if(mode==0)
        {
            if(n.Children==null) Split(n,"fixed");
            if(minH==1) foreach(var child in n.Children!) Split(child,"fixed");
        }
    }

    internal void Replace(OccupancyView next)
    {
        if(background) throw new InvalidOperationException("Implicit fixture requires unchanged air");
        var masks=roots.Values.Select(n=>(n,mask:MaterialMask(next,n.P))).ToArray();
        endpoints=null;flow=null;geometry=next;
        if(local!=null) foreach(var n in leaves) Retire((Site)n);
        foreach(var (root,mask) in masks)
        {
            if(root.Children==null && mask!=0 && mask!=ulong.MaxValue) Split(root,"material");
            ReplaceNode(root,mask,root.P);
        }
        dirty=true;Rebuild();
    }

    void ReplaceNode(Node n,ulong mask,RoomPoint p)
    {
        if(n.Children!=null)
        {
            foreach(var c in n.Children) ReplaceNode(c,mask,p);
            return;
        }
        bool solid=(mask&(1UL<<n.P.Index(p,4)))!=0;
        if(solid==n.Solid) return;
        Exported+=n.E;absolute+=Math.Abs(n.E);
        n.Solid=solid;n.Active=false;
        var m=solid?wall:air;
        n.E=Volume(n)*m.VolumetricCapacity*(m.IntroducedCelsius-20);
        Imported+=n.E;absolute+=Math.Abs(n.E);
    }

    Node? Find(RoomPoint p)
    {
        if(!roots.TryGetValue(p.Block(16),out var n)) return null;
        while(n.Children!=null) n=n.Children[p.Index(n.P,n.H/4)];
        return n;
    }

    static double Volume(Node n)=>n.H*n.H*n.H/64d;

    void Split(Node n,string reason)
    {
        if(n.Children!=null || n.H<=minH || count+63>160000) throw new InvalidOperationException("Invalid split");
        int h=n.H/4;
        if(local!=null) Retire((Site)n);
        n.Children=new Node[64];
        for(int i=0;i<64;i++)
        {
            var c=Make(n.P.Offset(i%4*h,i/4%4*h,i/16*h),h,n.Solid,n);
            c.E=n.E/64;c.Active=n.Active;c.Source=n.Source;
            n.Children[i]=c;
        }
        n.E=0;n.Born=Seconds;
        count+=63;dirty=true;
        switch(reason)
        {
            case "material":MaterialSplits++;break;
            case "fixed":FixedSplits++;break;
            case "source":SourceSplits++;break;
            default:TransferSplits++;break;
        }
        if(Trace) Events.Add((n.P,n.H,reason));
    }

    internal void Refine(RoomPoint p,int h,bool defer=false)
    {
        if(h<minH || h is not (1 or 4)) throw new ArgumentException();
        while(Find(p) is {} n && n.H>h) Split(n,"fixed");
        if(!defer) Rebuild();
    }

    internal void Heater(long id,RoomPoint p,double watts)
    {
        if(!double.IsFinite(watts) || watts<0 || watts>1e9 || Find(p)==null) throw new ArgumentException();
        if(!heaters.TryGetValue(id,out var old) || old.P!=p || (old.W>0)!=(watts>0)) SourceEvent();
        heaters[id]=(p,watts);
    }
    internal bool Remove(long id)
    {
        if(!heaters.Remove(id)) return false;
        SourceEvent();
        return true;
    }
    internal RoomView Publish()
    {
        var data=new RoomCell[count];
        foreach(var n in leaves) data[n.Slot]=new(n.P,n.H,n.E,n.C,n.Solid,n.Active);
        return new(data,lo,hi,background);
    }
}
