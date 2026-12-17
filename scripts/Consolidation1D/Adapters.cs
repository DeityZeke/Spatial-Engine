using ChunkLab;
namespace Baseline;
static partial class Program
{
    static readonly string[] Extra=["single","brick64","spread64","wall64","room","door"];
    static PointOccupancy[] Map(string scene)
    {
        if(!Extra.Contains(scene))return Truth(scene);
        return Enumerable.Range(0,4096).Select(i=>{
            var (x,y,z)=Cell(i);
            bool wall=x is 0 or 15||y is 0 or 15||z is 0 or 15;
            bool hit=scene switch{
                "single"=>i==0,"brick64"=>x<4&&y<4&&z<4,"spread64"=>(x|y|z)%4==0,
                "wall64"=>x<8&&y<8&&z==0,"room"=>wall,
                _=>wall&&!(x==0&&z==7&&y is >=1 and <5)};
            return hit?Occupied:Empty;
        }).ToArray();
    }
    static void Timed(string scene,string m,string op,int n,Func<long> fn,bool duplicate,Action? reset=null)
    {
        Add(scene,m,op,n,fn,reset);
        if(duplicate)Add(scene,m+"-dup",op,n,fn,reset);
    }
    static (ulong bits,ulong gaps) PointMask(Observation v,GridPoint p)
    {
        ulong b=0,g=0;
        for(int i=0;i<64;i++)
        {
            var q=v.GetCell(new(p.X+i%4,p.Y+i/4%4,p.Z+i/16));
            if(q==Occupied)b|=1UL<<i;
            if(q==Nonresident)g|=1UL<<i;
        }
        return (b,g);
    }
    // RoomHeat.MaterialMask acquisition, with explicit evidence in the diagnostic.
    static (ulong bits,ulong gaps) Classified(Observation v,GridPoint p)
    {
        var r=v.Path!=null?v.Path.Classify(p,4):v.Chunks!=null?v.Chunks.Classify(p,4):v.Existing.Core.Classify(Grid.ResolveFinest(p,2));
        return r.Occupancy switch{RegionOccupancy.Full=>(ulong.MaxValue,0UL),RegionOccupancy.Empty=>(0UL,0UL),_=>PointMask(v,p)};
    }
    static (ulong bits,ulong gaps) ViaCopy(Observation v,GridPoint p)
    {
        Span<GridPoint> cells=stackalloc GridPoint[64];
        var a=v.Path!=null?v.Path.Copy(p,cells,4):v.Chunks!=null?v.Chunks.Copy(p,cells,4):v.Existing.Core.CopyOccupied(Grid.ResolveFinest(p,2),cells);
        if(!a.IsExact)return PointMask(v,p);
        ulong mask=0;
        foreach(var q in cells[..a.Written])mask|=1UL<<(int)(q.X-p.X+4*(q.Y-p.Y)+16*(q.Z-p.Z));
        return(mask,0);
    }
    static (ulong bits,ulong gaps) Direct(Observation v,GridPoint p)
    {
        if(v.Path!=null){var b=v.Path.Mask(p);return(b.OccupiedBits,~b.KnownBits);}
        if(v.Chunks!=null)return v.Chunks.Mask(p);
        var brick=((BrickGridSnapshot)v.Existing.Core.Backing).GetBrick(BrickCoordinates.OfCell(p));
        return brick.Nonresident?(0UL,ulong.MaxValue):(Address.ToXyz(brick.Block.Mask),0UL);
    }
}
