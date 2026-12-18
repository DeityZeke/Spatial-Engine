global using System.Numerics;
namespace Spatial.Next;

/// <summary>Signed ordinary cell. Each component is in [-2^51, 2^51).</summary>
public readonly record struct GridPoint(long X, long Y, long Z)
{
    public const long Limit = 1L << 51;
    internal void Validate(int edge = 1)
    {
        if (X < -Limit || X > Limit - edge || Y < -Limit || Y > Limit - edge || Z < -Limit || Z > Limit - edge)
            throw new ArgumentOutOfRangeException(nameof(GridPoint));
    }

    internal GridPoint Root => new(X >> 4, Y >> 4, Z >> 4);
    internal bool Aligned(int edge) => ((X | Y | Z) & (edge - 1)) == 0;
}

public readonly record struct GridBounds(GridPoint Min, GridPoint Max);
public enum PointOccupancy { Empty, Occupied, Nonresident }
public enum RegionOccupancy { Empty, Full, Mixed, Unresolved }
public enum QueryStop : byte { Complete, InspectionDepth, WorkBudget, Nonresident }
public readonly record struct RegionResult(RegionOccupancy Occupancy, QueryStop Stop);
public enum OccupancyRegionStop : byte { Complete, OutputCapacity }
public readonly record struct OccupiedCells(int Written, OccupancyRegionStop Stop, bool SawUnavailable)
{
    public bool IsExact => Stop == OccupancyRegionStop.Complete && !SawUnavailable;
}

public enum Travel { Direct, Clip, Coarse }
public enum RayQuery { Any, Closest }
public enum RayProof : byte { Miss, Hit, Unresolved }
public readonly record struct DomainPoint(double X, double Y, double Z);
/// <summary>Origin + Direction * t for 0 ≤ t &lt; MaxParameter, in ordinary grid units.</summary>
public readonly record struct VoxelRay(DomainPoint Origin, DomainPoint Direction, double MaxParameter);
public readonly record struct RayInterval(double Enter, double Exit);
public readonly record struct WorldVoxelHit(GridPoint Cell, RayInterval Interval);
public readonly record struct RayResult(RayProof Proof, QueryStop Stop, WorldVoxelHit? Candidate = null,
    QueryStop EarlierGap = QueryStop.Complete);
