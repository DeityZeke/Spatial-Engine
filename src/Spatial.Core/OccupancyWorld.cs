namespace SpatialLab;

/// <summary>Selects an established occupancy implementation at construction.</summary>
public enum OccupancyProfile { Compact, Lean, Uniform }

/// <summary>Effective authority assigned by a staged region replacement.</summary>
public enum OccupancyAuthority { Empty, Occupied, Unavailable }

/// <summary>One occupancy domain. Serialize staging and publication. Readers acquire immutable views independently.</summary>
public sealed class OccupancyWorld
{
    private readonly object _writer;

    public OccupancyWorld(DomainLattice lattice, OccupancyProfile profile = OccupancyProfile.Compact)
    {
        ArgumentNullException.ThrowIfNull(lattice);
        ArgumentOutOfRangeException.ThrowIfLessThan(lattice.MaxDepth, 2, nameof(lattice));
        _writer = profile switch
        {
            OccupancyProfile.Lean => new SparseBrickGrid(lattice),
            OccupancyProfile.Compact => new HierarchicalBrickGrid(lattice, TreeLayout.Wide64,
                pages: TreePageMode.TwoLevels, directory: RootDirectoryMode.Hash256),
            OccupancyProfile.Uniform => new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay,
                maskSummaries: true, backing: UniformBacking.PackedTerminals, directPoints: true,
                directory: RootDirectoryMode.Hash256),
            _ => throw new ArgumentOutOfRangeException(nameof(profile))
        };
        Lattice = lattice;
        Profile = profile;
    }

    public DomainLattice Lattice { get; }
    public OccupancyProfile Profile { get; }

    /// <summary>Acquires one coherent publication, including when the writer has unpublished edits.</summary>
    public OccupancyView Acquire() => new(_writer switch
    {
        HierarchicalBrickGrid compact => compact.Published,
        BatchedUniformBrickGrid uniform => uniform.Published,
        _ => ((SparseBrickGrid)_writer).Published
    });

    /// <summary>Stages a known value. Replace unavailable authority before using this operation.</summary>
    public void StageCell(GridPoint cell, bool occupied)
    {
        switch (_writer)
        {
            case HierarchicalBrickGrid compact: compact.SetCell(cell, occupied); break;
            case BatchedUniformBrickGrid uniform: uniform.SetCell(cell, occupied); break;
            default: ((SparseBrickGrid)_writer).SetCell(cell, occupied); break;
        }
    }

    public bool SupportsRegionEdit(int depth, OccupancyAuthority authority)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)depth, (uint)Lattice.MaxDepth, nameof(depth));
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)authority, (uint)OccupancyAuthority.Unavailable);
        return Profile == OccupancyProfile.Uniform || depth == Lattice.MaxDepth - 2 ||
            (depth == Lattice.MaxDepth && authority != OccupancyAuthority.Unavailable);
    }

    /// <summary>Stages replacement of effective authority throughout a supported logical region.</summary>
    public void StageRegion(CellAddress address, OccupancyAuthority authority)
    {
        if (_writer is BatchedUniformBrickGrid uniform)
        {
            var coverage = authority switch
            {
                OccupancyAuthority.Empty => CoverageKind.Empty,
                OccupancyAuthority.Occupied => CoverageKind.Full,
                OccupancyAuthority.Unavailable => CoverageKind.Unavailable,
                _ => throw new ArgumentOutOfRangeException(nameof(authority))
            };
            uniform.SetRegion(address, coverage);
            return;
        }

        var cell = Lattice.GetFinestBounds(address).Min;
        if (!SupportsRegionEdit(address.Depth, authority))
            throw new NotSupportedException("This profile does not support that region depth and authority.");
        bool occupied = authority == OccupancyAuthority.Occupied;
        if (address.Depth == Lattice.MaxDepth)
        {
            StageCell(cell, occupied);
            return;
        }

        var brick = BrickCoordinates.OfCell(cell);
        var block = occupied ? new SpatialBlock64(ulong.MaxValue) : default;
        switch (_writer)
        {
            case HierarchicalBrickGrid compact when authority == OccupancyAuthority.Unavailable:
                compact.SetNonresident(brick);
                break;
            case HierarchicalBrickGrid compact:
                compact.SetBrick(brick, block);
                break;
            case SparseBrickGrid lean when authority == OccupancyAuthority.Unavailable:
                lean.SetNonresident(brick);
                break;
            default:
                ((SparseBrickGrid)_writer).SetBrick(brick, block);
                break;
        }
    }

    /// <summary>Releases pending edits without changing the published view.</summary>
    public void Discard()
    {
        switch (_writer)
        {
            case HierarchicalBrickGrid compact: compact.Discard(); break;
            case BatchedUniformBrickGrid uniform: uniform.Discard(); break;
            default: ((SparseBrickGrid)_writer).Discard(); break;
        }
    }

    /// <summary>Publishes all staged edits together and returns the coherent result.</summary>
    public OccupancyView Publish() => new(_writer switch
    {
        HierarchicalBrickGrid compact => compact.Publish(),
        BatchedUniformBrickGrid uniform => uniform.Publish(),
        _ => ((SparseBrickGrid)_writer).Publish()
    });
}
