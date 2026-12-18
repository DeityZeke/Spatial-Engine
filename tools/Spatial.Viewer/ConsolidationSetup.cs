// Comparison types remain outside the candidate.
using SpatialLab;
namespace Consolidation;
static partial class Program
{
    internal static readonly DomainLattice Grid=new(4,4,4,4);
    internal static readonly GridBounds Bounds=new(new(-2097152,-2097152,-2097152),new(2097152,2097152,2097152));
    internal static readonly Spatial.Next.GridBounds World=new(new(-2097152,-2097152,-2097152),new(2097152,2097152,2097152));
    internal static Spatial.Next.VoxelRay ToNext(VoxelRay r)=>new(new(r.Origin.X,r.Origin.Y,r.Origin.Z),new(r.Direction.X,r.Direction.Y,r.Direction.Z),r.MaxParameter);
    static GridPoint Cell(int i)=>new(i&15,(i>>4)&15,i>>8);
}
