// Same six ordinary reader / writer adapters as the measurement host.
using SpatialLab;
namespace Baseline;
static partial class Program
{
    internal static readonly DomainLattice Grid=new(4,4,4,4);
    internal static readonly GridBounds Bounds=new(new(-2097152,-2097152,-2097152),new(2097152,2097152,2097152));
    static GridPoint Cell(int i)=>new(i&15,(i>>4)&15,i>>8);
}
