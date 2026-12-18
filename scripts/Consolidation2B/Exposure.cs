using RayProof = Spatial.Next.RayProof;
using RayQuery = Spatial.Next.RayQuery;
using OccupancyView = Spatial.Next.OccupancyView;
using OccupancyWorld = Spatial.Next.OccupancyWorld;
using PointOccupancy = Spatial.Next.PointOccupancy;

namespace ModuleExample;

// A finite +X passage with a prescribed west edge. A blocker proves no direct
// exposure behind it even if another cell is unavailable. No wake or bypass model.
public sealed class Exposure
{
    readonly byte[] firstGap = new byte[16];
    readonly byte[] firstWall = new byte[16];
    public Exposure(OccupancyView geometry)
    {
        for (int z=0; z<16; z++)
        {
            firstWall[z] = firstGap[z] = 16;
            for (byte x=0; x<16; x++)
            {
                var s = geometry.GetCell(new(x,0,z));
                if (s == PointOccupancy.Occupied) { firstWall[z] = x; break; }
                if (s == PointOccupancy.Nonresident && firstGap[z] == 16) firstGap[z] = x;
            }
        }
    }

    public RayProof Read(int x,int z)
    {
        if ((uint)x >= 16 || (uint)z >= 16) throw new ArgumentOutOfRangeException();
        return x >= firstWall[z] ? RayProof.Hit : x >= firstGap[z] ? RayProof.Unresolved : RayProof.Miss;
    }

    public static RayProof Direct(OccupancyView v,int x,int z) =>
        v.Cast(new(default,new(16,16,16)), new(new(x+.5,.5,z+.5),new(-1,0,0),x+.5), RayQuery.Any).Proof;

    public static OccupancyWorld Scene(string name)
    {
        var w = new OccupancyWorld();
        for (int z=0; z<16; z++)
        {
            if (name == "sealed")
            {
                for (int x=0; x<16; x++) w.Set(new(x,-1,z),PointOccupancy.Occupied);
                for(int x=0; x<16; x++)
                {
                    w.Set(new(x,1,z),PointOccupancy.Occupied);
                    if (z is 0 or 15 || x is 0 or 15) w.Set(new(x,0,z),PointOccupancy.Occupied);
                }
            }
            if (name == "wall" && z is >= 2 and < 14 || name == "opening" && z is >= 2 and < 14 and not (7 or 8)
                || name == "posts" && z is 4 or 8 or 12)
                w.Set(new(6,0,z),PointOccupancy.Occupied);
            if (name == "gap") w.Set(new(4,0,z),PointOccupancy.Nonresident);
        }
        w.Publish();
        return w;
    }
}
