using System.Diagnostics;

namespace SpatialLab.Thermal;

/// <summary>J/(m³ K), W/(m K), and the temperature of incoming replacement material.</summary>
public readonly record struct ThermalMaterial(double VolumetricCapacity, double Conductivity, double IntroducedCelsius = 20)
{
    internal void Validate()
    {
        // Bound coefficient ratios and incoming energy for this finite reference.
        if (!(VolumetricCapacity is >= 1e-12 and <= 1e12 &&
              (Conductivity == 0 || Conductivity is >= 1e-12 and <= 1e12) &&
              IntroducedCelsius is >= -273.15 and <= 1e12))
            throw new ArgumentOutOfRangeException(nameof(ThermalMaterial));
    }
}

/// <summary>An insulating YZ plane in metres. An optional aligned half-open aperture transmits normally.</summary>
public readonly record struct ThermalPartition(long X, long MinY = 0, long MaxY = 0, long MinZ = 0, long MaxZ = 0)
{
    internal void Validate(ThermalGrid grid)
    {
        var a = grid.Origin;
        var b = grid.Bounds.Max;
        int h = grid.CellMetres;
        if (X <= a.X || X >= b.X || (X-a.X)%h != 0 ||
            ((MinY,MaxY,MinZ,MaxZ) != (0,0,0,0) &&
            (MinY < a.Y || MinY >= MaxY || MaxY > b.Y || MinZ < a.Z || MinZ >= MaxZ || MaxZ > b.Z ||
            (MinY-a.Y)%h != 0 || (MaxY-a.Y)%h != 0 || (MinZ-a.Z)%h != 0 || (MaxZ-a.Z)%h != 0)))
            throw new ArgumentException("Partition and aperture must follow interior cell faces.");
    }

    internal bool Blocks(long x, long y, long z) =>
        x == X && !(y >= MinY && y < MaxY && z >= MinZ && z < MaxZ);
}

// Frozen after construction. A reader only retains the capacities it needs for temperature conversion.
internal sealed class ThermalMap
{
    internal readonly OccupancyView Geometry;
    internal readonly ThermalMaterial Empty, Solid;
    internal readonly ThermalPartition? Partition;
    internal readonly bool[] Occupied;
    internal readonly double[] Capacity, Faces;
    internal readonly double StableSeconds;

    internal ThermalMap(ThermalGrid grid, OccupancyView geometry, ThermalMaterial empty, ThermalMaterial solid,
        ThermalPartition? partition, ThermalMap? previous = null, ThermalWork? work = null)
    {
        ArgumentNullException.ThrowIfNull(grid);
        empty.Validate();
        solid.Validate();
        partition?.Validate(grid);
        if (geometry.Lattice.GetCellSize(geometry.Lattice.MaxDepth) != new DomainPoint(1,1,1))
            throw new ArgumentException("Expected 1 m occupancy.", nameof(geometry));

        Geometry = geometry;
        Empty = empty;
        Solid = solid;
        Partition = partition;
        int w = grid.Width, plane = w*grid.Height, h = grid.CellMetres;
        var origin = grid.Origin;
        long start = work == null ? 0 : Stopwatch.GetTimestamp();
        Occupied = new bool[grid.Count];
        int i = 0;
        for (int z = 0; z < grid.Depth; z++)
        for (int y = 0; y < grid.Height; y++)
        for (int x = 0; x < w; x++, i++)
        {
            int count = 0;
            for (int dz = 0; dz < h; dz++)
            for (int dy = 0; dy < h; dy++)
            for (int dx = 0; dx < h; dx++)
            {
                var cell = new GridPoint(origin.X+(long)x*h+dx,origin.Y+(long)y*h+dy,origin.Z+(long)z*h+dz);
                count += geometry.GetCell(cell) switch
                {
                    PointOccupancy.Empty => 0,
                    PointOccupancy.Occupied => 1,
                    _ => throw new InvalidOperationException($"Unavailable occupancy at {cell}.")
                };
            }
            if (count != 0 && count != h*h*h)
                throw new InvalidOperationException($"Mixed thermal cell at {grid.Center(x,y,z)}.");
            Occupied[i] = count != 0;
        }
        if (work != null)
        {
            work.Queries += (long)grid.Count*h*h*h;
            work.MappingTicks += Stopwatch.GetTimestamp()-start;
            start = Stopwatch.GetTimestamp();
        }

        Capacity = new double[grid.Count];
        for (i = 0; i < Capacity.Length; i++)
        {
            Capacity[i] = (Occupied[i] ? solid : empty).VolumetricCapacity*h*h*h;
            if (work != null && previous != null && Occupied[i] != previous.Occupied[i]) work.ChangedCells++;
        }
        if (work != null)
        {
            work.CapacityTicks += Stopwatch.GetTimestamp()-start;
            start = Stopwatch.GetTimestamp();
        }

        Faces = new double[checked(3*grid.Count)];
        i = 0;
        for (int z = 0; z < grid.Depth; z++)
        for (int y = 0; y < grid.Height; y++)
        for (int x = 0; x < w; x++, i++)
        {
            if (x+1 < w && partition?.Blocks(origin.X+(long)(x+1)*h,origin.Y+(long)y*h,origin.Z+(long)z*h) != true)
                Faces[3*i] = Conductance(i,i+1);
            if (y+1 < grid.Height) Faces[3*i+1] = Conductance(i,i+w);
            if (z+1 < grid.Depth) Faces[3*i+2] = Conductance(i,i+plane);
        }
        if (work != null)
        {
            work.ConductanceTicks += Stopwatch.GetTimestamp()-start;
            if (previous != null)
                for (int j = 0; j < Faces.Length; j++)
                    if (Faces[j] != previous.Faces[j]) work.ChangedFaces++;
            start = Stopwatch.GetTimestamp();
        }

        StableSeconds = double.PositiveInfinity;
        for (i = 0; i < grid.Count; i++)
        {
            // Outgoing faces at a row or plane end are zero, including the previous row's last X face.
            int j = 3*i;
            double sum = Faces[j]+Faces[j+1]+Faces[j+2];
            if (i > 0) sum += Faces[j-3];
            if (i >= w) sum += Faces[j-3*w+1];
            if (i >= plane) sum += Faces[j-3*plane+2];
            if (sum > 0) StableSeconds = Math.Min(StableSeconds,Capacity[i]/sum);
        }
        if (work != null) work.StabilityTicks += Stopwatch.GetTimestamp()-start;

        double Conductance(int a, int b)
        {
            double ka = (Occupied[a] ? solid : empty).Conductivity;
            double kb = (Occupied[b] ? solid : empty).Conductivity;
            return ka == 0 || kb == 0 ? 0 : h*h / (.5*h/ka + .5*h/kb);
        }
    }
}
