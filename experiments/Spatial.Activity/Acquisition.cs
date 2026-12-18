using Spatial.Next;

namespace Spatial.Activity;

public enum Acquisition { Point, Local, Words, Neighborhood }

/// <summary>Single consumer cursor tied to one immutable occupancy publication.</summary>
public sealed class MeterReader(OccupancyView view, Acquisition mode)
{
    OccupancyView.Local local;
    readonly record struct Entry(GridPoint Key,ulong Solid,ulong Unknown,bool Valid);
    readonly Entry[] words=mode==Acquisition.Words?new Entry[8]:[];
    public long Calls,Lookups,Hits,Words;
    public PointOccupancy Read(GridPoint p)
    {
        Calls++;
        switch(mode)
        {
            case Acquisition.Local:
                if(!local.Contains(p)){local=view.Resolve(p);Lookups++;}else Hits++;
                return local.GetCell(p);
            case Acquisition.Words:
                var key=new GridPoint(p.X&~3L,p.Y&~3L,p.Z&~3L);
                ref var slot=ref words[(int)((p.X>>2&1)|(p.Y>>1&2)|(p.Z&4))];
                if(!slot.Valid||slot.Key!=key)
                {
                    var (bits,gaps)=view.Mask(key);Words++;Lookups++;
                    slot=new(key,bits,gaps,true);
                }
                else Hits++;
                ulong bit=1UL<<(int)((p.X&3)+4*(p.Y&3)+16*(p.Z&3));
                return (slot.Unknown&bit)!=0?PointOccupancy.Nonresident:
                    (slot.Solid&bit)!=0?PointOccupancy.Occupied:PointOccupancy.Empty;
            default:Lookups++;return view.GetCell(p);
        }
    }
}

public sealed partial class Plume
{
    public Acquisition Access {get;init;}
    MeterReader? reader;
    long pastLookups,pastHits,pastWords;
    public long Lookups=>pastLookups+(reader?.Lookups??0);
    public long Reuses=>pastHits+(reader?.Hits??0);
    public long WordLoads=>pastWords+(reader?.Words??0);
    public long Prepared {get;private set;}
    int center;
    uint air;
    void InvalidateSupport()
    {
        pastLookups=Lookups;pastHits=Reuses;pastWords=WordLoads;reader=null;
        foreach(var (_,b) in live)b.Air=0;
    }
    void PrepareSupport(Cell p,Brick b)
    {
        if(Access!=Acquisition.Neighborhood||reader==null||e!=4||Domain.Scale!=4)return;
        if(b.Air==0)
        {
            uint mask=1u<<31;
            for(int z=-1;z<=1;z++)
            for(int y=-1;y<=1;y++)
            for(int x=-1;x<=1;x++)
                if(reader.Read(new((p.X>>2)+x,(p.Y>>2)+y,(p.Z>>2)+z))==PointOccupancy.Empty)
                    mask|=1u<<(13+x+3*y+9*z);
            b.Air=mask;Prepared++;
        }
        air=b.Air;center=(p.X>>2)+3*(p.Y>>2)+9*(p.Z>>2);
    }
    bool Open(Cell p,bool ceiling=false)
    {
        if(Diagnostics is {} t){t.Queries.Add(p);if(ceiling)t.Ceiling++;}
        if(reader==null)return Domain.State(p)==PointOccupancy.Empty;
        int side=Domain.Side;
        if((uint)p.X>=side||(uint)p.Y>=side||(uint)p.Z>=side)return false;
        if(air!=0)
        {
            pastHits++;
            int shift=13+(p.X>>2)+3*(p.Y>>2)+9*(p.Z>>2)-center;
            return (air&(1u<<shift))!=0;
        }
        int s=Domain.Scale;
        return reader.Read(new(p.X/s,p.Y/s,p.Z/s))==PointOccupancy.Empty;
    }
}
