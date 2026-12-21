// Research carrier. Only the selected owner is constructed.
internal sealed class Page(Lane kind,Box box,OccupancyView core=default,N.OccupancyView? next=null,
    Pair[]? words=null,int fetched=0)
{
    internal readonly Lane Kind=kind;
    internal readonly OccupancyView Core=core;
    internal readonly N.OccupancyView? Next=next;
    internal readonly Pair[]? Words=words;
    internal readonly int Fetched=fetched;
    internal Page ViewArg=>this;
    internal bool SharesPublicationWith(Page other)
    {
        if(Kind<=Lane.C) return other.Kind<=Lane.C && Core.SharesPublicationWith(other.Core);
        if(Next!=null) return ReferenceEquals(Next,other.Next);
        return ReferenceEquals(this,other);
    }

    internal static Pair Native(N.OccupancyView v,GridPoint o)
    {
        var (bits,gaps)=v.Mask(new(o.X,o.Y,o.Z));
        return new(bits,gaps);
    }

    internal static Pair Points(N.OccupancyView v,GridPoint p)
    {
        ulong bits=0,gaps=0;
        for(int i=0;i<64;i++)
        {
            var state=v.GetCell(new(p.X+i%4,p.Y+i/4%4,p.Z+i/16));
            if(state==N.PointOccupancy.Occupied) bits|=1UL<<i;
            if(state==N.PointOccupancy.Nonresident) gaps|=1UL<<i;
        }
        return new(bits,gaps);
    }

    internal Pair Read(RoomPoint p)
    {
        var o=Origin(p);
        return Kind switch {
            Lane.B=>Gather.Public(Core,o), Lane.C=>Gather.Direct(Core,o),
            Lane.D=>Points(Next!,o), Lane.E=>Native(Next!,o),
            Lane.F or Lane.G or Lane.H=>Words![box.Slot(o) is int i and >=0 ? i :
                throw new ArgumentOutOfRangeException(nameof(p))],
            _=>throw new InvalidOperationException("A uses RoomHeat.Original")};
    }
}

internal sealed partial class Writer
{
    readonly Lane kind;
    readonly Box box;
    readonly OccupancyWorld? core;
    readonly N.OccupancyWorld? next;
    readonly Pair[]? dense;
    internal Writer(Lane lane,Box support)
    {
        kind=lane; box=support;
        if(lane<=Lane.C) core=new(new DomainLattice(support==Box.Mixed?5:4,support==Box.Mixed?5:4,
            support==Box.Mixed?5:4,support==Box.Mixed?5:4));
        else if(lane==Lane.F) dense=new Pair[box.Size];
        else next=new();
    }

    internal void Apply(Edit[] edits)
    {
        foreach(var edit in edits) Set(edit.P,edit.Solid?1:0);
    }

    internal void Set(GridPoint p,int state)
    {
        if(core!=null)
        {
            if(state!=2) core.StageCell(p,state==1);
            else
            {
                if(((p.X|p.Y|p.Z)&3)!=0) throw new ArgumentException("Whole gap required");
                core.StageRegion(core.Lattice.ResolveFinest(p,core.Lattice.MaxDepth-2),OccupancyAuthority.Unavailable);
            }
        }
        else if(dense!=null)
        {
            int i=box.Slot(p);
            if(i<0) throw new ArgumentOutOfRangeException(nameof(p));
            ulong b=1UL<<(int)((p.X&3)+4*(p.Y&3)+16*(p.Z&3));
            var old=dense[i];
            dense[i]=new((old.Bits&~b)|(state==1?b:0),(old.Gaps&~b)|(state==2?b:0));
        }
        else
        {
            next!.Set(new(p.X,p.Y,p.Z),state switch {
                0=>N.PointOccupancy.Empty,1=>N.PointOccupancy.Occupied,2=>N.PointOccupancy.Nonresident,
                _=>throw new ArgumentException()});
            Track(p);
        }
    }

    internal Page Publish(bool completeList=true)
    {
        if(core!=null) return new(kind,box,core.Publish());
        if(dense!=null) return new(kind,box,words:(Pair[])dense.Clone());
        var view=next!.Publish();
        return kind is Lane.G or Lane.H ? Prepare(view,completeList) : new(kind,box,next:view);
    }
}
