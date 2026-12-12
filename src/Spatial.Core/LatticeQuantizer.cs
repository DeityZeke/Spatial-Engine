namespace SpatialLab;

/// <summary>Value configuration for locating and reconstructing logical cells at a fixed depth.</summary>
public readonly struct LatticeQuantizer
{
    private readonly DomainPoint _inverseFinest, _cellSize;
    private readonly int _shift;
    public DomainLattice Lattice { get; }
    public int Depth { get; }

    internal LatticeQuantizer(DomainLattice lattice, int depth, int shift, DomainPoint finest, DomainPoint cellSize)
    {
        Lattice = lattice;
        Depth = depth;
        _shift = shift;
        _inverseFinest = new(1 / finest.X, 1 / finest.Y, 1 / finest.Z);
        _cellSize = cellSize;
    }

    /// <summary>Signed domain-wide logical indices at this depth, in units of whole logical cells.</summary>
    public GridPoint GetCellIndices(DomainPoint position)
    {
        RequireConfigured();
        return new(
            DomainLattice.ToFinestIndexScaled(position.X, position.X * _inverseFinest.X) >> _shift,
            DomainLattice.ToFinestIndexScaled(position.Y, position.Y * _inverseFinest.Y) >> _shift,
            DomainLattice.ToFinestIndexScaled(position.Z, position.Z * _inverseFinest.Z) >> _shift);
    }

    /// <summary>Returns X and Z logical indices with Y set to zero. The original Y coordinate is still validated.</summary>
    public GridPoint GetHorizontalIndices(DomainPoint position)
    {
        RequireConfigured();
        long x = DomainLattice.ToFinestIndexScaled(position.X, position.X * _inverseFinest.X) >> _shift;
        DomainLattice.ToFinestIndexScaled(position.Y, position.Y * _inverseFinest.Y);
        long z = DomainLattice.ToFinestIndexScaled(position.Z, position.Z * _inverseFinest.Z) >> _shift;
        return new(x, 0, z);
    }

    public DomainPoint QuantizeToCenter(DomainPoint position) => Center(GetCellIndices(position));

    /// <summary>Reconstructs XZ centers and validates all three input components.</summary>
    public DomainPoint QuantizeHorizontalToCenter(DomainPoint position)
    {
        var cell = GetHorizontalIndices(position);
        return new((cell.X + .5) * _cellSize.X, 0, (cell.Z + .5) * _cellSize.Z);
    }

    public void ValidatePosition(DomainPoint position)
    {
        RequireConfigured();
        DomainLattice.ValidateFinestScale(position.X * _inverseFinest.X);
        DomainLattice.ValidateFinestScale(position.Y * _inverseFinest.Y);
        DomainLattice.ValidateFinestScale(position.Z * _inverseFinest.Z);
    }

    public DomainPoint GetCenter(GridPoint indices)
    {
        RequireConfigured();
        long min = DomainLattice.MinFinestCoordinate >> _shift;
        long max = DomainLattice.MaxFinestCoordinateExclusive >> _shift;
        if (indices.X < min || indices.X >= max || indices.Y < min || indices.Y >= max || indices.Z < min || indices.Z >= max)
            throw new ArgumentOutOfRangeException(nameof(indices));
        return Center(indices);
    }

    internal DomainPoint Center(GridPoint indices) => new(
        (indices.X + .5) * _cellSize.X,
        (indices.Y + .5) * _cellSize.Y,
        (indices.Z + .5) * _cellSize.Z);

    private void RequireConfigured()
    {
        if (Lattice is null) throw new InvalidOperationException("Prepare a lattice quantizer first.");
    }
}
