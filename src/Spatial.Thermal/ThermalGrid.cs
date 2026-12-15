namespace SpatialLab.Thermal;

/// <summary>Cell counts, signed metre origin and homogeneous SI material properties.</summary>
public sealed class ThermalGrid
{
    public const double ReferenceCelsius = 20;
    public GridPoint Origin { get; }
    public int Width { get; }
    public int Height { get; }
    public int Depth { get; }
    public int CellMetres { get; }
    public int Count { get; }
    public long Faces { get; }
    public double Capacity { get; }
    public double Conductance { get; }
    internal int MaxNeighbors { get; }
    public double StableSeconds { get; }
    public DomainBounds Bounds { get; }

    public ThermalGrid(GridPoint origin, int width, int height, int depth, int cellMetres = 1,
        double volumetricCapacity = 1000, double conductivity = 100)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(depth);
        if (cellMetres is not (1 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(cellMetres));
        Count = checked(width * height * depth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(Count, Array.MaxLength);
        Origin = origin;
        Width = width;
        Height = height;
        Depth = depth;
        CellMetres = cellMetres;
        // Integer boundaries and half-cell centers must be exactly representable.
        long End(long min, int size)
        {
            long end = checked(min + (long)size * cellMetres);
            if (min < -(1L << 52) || end > 1L << 52) throw new ArgumentOutOfRangeException(nameof(origin));
            return end;
        }
        Bounds = new(new(origin.X,origin.Y,origin.Z), new(End(origin.X,width),End(origin.Y,height),End(origin.Z,depth)));
        Capacity = volumetricCapacity * cellMetres * cellMetres * cellMetres;
        Conductance = conductivity * cellMetres;
        if (!double.IsNormal(Capacity) || Capacity <= 0) throw new ArgumentOutOfRangeException(nameof(volumetricCapacity));
        if (!double.IsNormal(Conductance) || Conductance <= 0) throw new ArgumentOutOfRangeException(nameof(conductivity));
        int degree = Math.Min(2,width-1) + Math.Min(2,height-1) + Math.Min(2,depth-1);
        MaxNeighbors = degree;
        StableSeconds = degree == 0 ? double.PositiveInfinity : Capacity / (degree * Conductance);
        if (degree > 0 && !double.IsNormal(StableSeconds)) throw new ArgumentOutOfRangeException(nameof(conductivity));
        Faces = 3L * Count - width * height - width * depth - height * depth;
    }

    internal int Index(int x, int y, int z) => (z * Height + y) * Width + x;

    internal int Locate(DomainPoint p)
    {
        var max = Bounds.Max;
        if (!(p.X >= Origin.X && p.X < max.X && p.Y >= Origin.Y && p.Y < max.Y && p.Z >= Origin.Z && p.Z < max.Z))
            throw new ArgumentOutOfRangeException(nameof(p));
        return Index(Cell(p.X, Origin.X), Cell(p.Y, Origin.Y), Cell(p.Z, Origin.Z));
    }

    // Floor before subtracting the origin so the last representable point below a seam stays below it.
    internal int Cell(double coordinate, long min) => (int)(((long)Math.Floor(coordinate) - min) / CellMetres);

    public DomainPoint Center(int x, int y, int z)
    {
        if ((uint)x >= Width || (uint)y >= Height || (uint)z >= Depth) throw new ArgumentOutOfRangeException();
        return new(Origin.X + (x + .5)*CellMetres, Origin.Y + (y + .5)*CellMetres, Origin.Z + (z + .5)*CellMetres);
    }
}
