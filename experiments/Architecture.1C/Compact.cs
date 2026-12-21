using Boundary;

internal struct Gather(GridPoint origin) : IRegionVisitor
{
    internal ulong BitsLinear, Missing;
    public RegionStop Solid(GridBounds bounds,PointOccupancy state)
    {
        var part=RegionGeometry.Clip(bounds,new(origin,new(origin.X+4,origin.Y+4,origin.Z+4)));
        if(!RegionGeometry.Empty(part))
        {
            ulong mask=RegionGeometry.RowMask(part,origin);
            if(state==PointOccupancy.Occupied) BitsLinear|=mask;
            if(state==PointOccupancy.Nonresident) Missing|=mask;
        }
        return RegionStop.Complete;
    }

    public RegionStop Bits(GridPoint min,ulong occupied,ulong unavailable)
    {
        // The query is one aligned brick. The traversal masks any partial words.
        if(min!=origin) throw new InvalidOperationException("Wrong terminal origin");
        BitsLinear|=Order.Linear(occupied);
        if(unavailable!=0) Missing|=Order.Linear(unavailable);
        return RegionStop.Complete;
    }

    internal static Pair Direct(OccupancyView view,GridPoint o,int budget=int.MaxValue,RegionReadTrace? trace=null)
    {
        if(view.Backing is not TreeSnapshot tree) throw new NotSupportedException("Compact only");
        if(((o.X|o.Y|o.Z)&3)!=0) throw new ArgumentException("unaligned");
        var bounds=new GridBounds(o,new(checked(o.X+4),checked(o.Y+4),checked(o.Z+4)));
        // tree.Bounds encloses resident content only. Outside it the default is known air.
        const long limit=DomainLattice.MaxFinestCoordinateExclusive;
        if(o.X< -limit || o.Y< -limit || o.Z< -limit || bounds.Max.X>limit ||
           bounds.Max.Y>limit || bounds.Max.Z>limit) throw new ArgumentOutOfRangeException(nameof(o));
        var visitor=new Gather(o);
        var read=tree.ReadRegion(bounds,ref visitor,new RegionBox(),maxWork:budget,trace:trace);
        if(read.Stop!=RegionStop.Complete || read.HasUnavailable!=(visitor.Missing!=0) ||
           (visitor.BitsLinear&visitor.Missing)!=0) throw new InvalidOperationException("Incomplete region");
        return new(visitor.BitsLinear,visitor.Missing);
    }

    internal static Pair Public(OccupancyView view,GridPoint o,int capacity=64,int budget=int.MaxValue)
    {
        var lattice=view.Lattice;
        var address=lattice.ResolveFinest(o,lattice.MaxDepth-2);
        var r=view.Classify(address,maxWork:budget);
        if(r.Stop!=QueryStop.Complete) throw new InvalidOperationException("Unknown block");
        if(r.Occupancy==RegionOccupancy.Empty) return default;
        if(r.Occupancy==RegionOccupancy.Full) return new(ulong.MaxValue);
        if(r.Occupancy!=RegionOccupancy.Mixed) throw new InvalidOperationException("Unknown block");
        Span<GridPoint> cells=stackalloc GridPoint[64];
        var result=view.CopyOccupied(address,cells[..capacity],budget);
        if(!result.IsExact) throw new InvalidOperationException("Incomplete region");
        ulong mask=0;
        foreach(var p in cells[..result.Written])
        {
            long x=p.X-o.X,y=p.Y-o.Y,z=p.Z-o.Z;
            if((ulong)(x|y|z)>3) throw new InvalidDataException("Outside material support");
            mask|=1UL<<(int)(x+4*y+16*z);
        }
        return new(mask);
    }
}
