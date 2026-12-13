using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab.Flow;

[Flags]
public enum FlowAxes : byte { None = 0, X = 1, Y = 2, Z = 4 }

public readonly record struct FlowDepths(int X, int Y, int Z);

/// <summary>One active axis at a lattice depth. Default selects an inactive axis.</summary>
public readonly ref struct FlowAxisSamples
{
    public FlowAxisSamples(int depth, ReadOnlySpan<Vector3> values)
    {
        if (values.IsEmpty) throw new ArgumentException("An active axis has at least one entry.", nameof(values));
        Depth = depth;
        Values = values;
    }

    public int Depth { get; }
    public ReadOnlySpan<Vector3> Values { get; }
    public bool IsActive => !Values.IsEmpty;
}

/// <summary>An observation index established for one immutable source. Position membership is the consumer's responsibility when reusing it.</summary>
public readonly struct FlowIndex
{
    internal FlowIndex(FlowSource owner, int x, int y, int z)
    {
        Owner = owner;
        X = x;
        Y = y;
        Z = z;
    }

    internal FlowSource? Owner { get; }
    public int X { get; }
    public int Y { get; }
    public int Z { get; }
}

public readonly record struct FlowObservation(FlowIndex Index, Vector3 Baseline, Vector3 X, Vector3 Y, Vector3 Z, Vector3 Velocity);

/// <summary>Immutable prevailing data. Axial records are additive velocity contributions in domain-local units.</summary>
public sealed class FlowSource
{
    public const int DefaultCapacity = 1_048_576;
    private readonly Entries? _x, _y, _z, _full;
    private readonly LatticeQuantizer _quantizer;
    private readonly GridPoint _origin;
    private readonly Vector3 _baseline;
    private readonly int _edge, _shiftX, _shiftY, _shiftZ;
    private readonly int _fullWidth, _fullHeight;

    private FlowSource(DomainLattice lattice, CellAddress? region, FlowAxes axes, FlowDepths depths, int indexDepth,
        Vector3 baseline, FlowFormat format, Entries? x, Entries? y, Entries? z, Entries? full)
    {
        Lattice = lattice;
        Region = region;
        Axes = axes;
        BackingDepths = depths;
        Format = format;
        MinimumOwnershipDepth = indexDepth;
        _baseline = baseline;
        _x = x;
        _y = y;
        _z = z;
        _full = full;
        _quantizer = lattice.PrepareQuantization(indexDepth);
        _shiftX = indexDepth - depths.X;
        _shiftY = indexDepth - depths.Y;
        _shiftZ = indexDepth - depths.Z;
        if (region is { } bounds)
        {
            int shift = lattice.MaxDepth - indexDepth;
            var min = lattice.GetFinestBounds(bounds).Min;
            _origin = new(min.X >> shift, min.Y >> shift, min.Z >> shift);
            _edge = 1 << (indexDepth - bounds.Depth);
            if (full is not null)
            {
                _fullWidth = 1 << (depths.X - bounds.Depth);
                _fullHeight = 1 << (depths.Y - bounds.Depth);
            }
        }
    }

    public DomainLattice Lattice { get; }
    /// <summary>Null identifies an implicit uniform source across the configured lattice.</summary>
    public CellAddress? Region { get; }
    public FlowAxes Axes { get; }
    public FlowDepths BackingDepths { get; }
    public FlowFormat Format { get; }
    public int Complexity => _full is not null ? 4 : BitOperations.PopCount((uint)Axes);
    public int MinimumOwnershipDepth { get; }
    public int XEntries => _x?.Count ?? 0;
    public int YEntries => _y?.Count ?? 0;
    public int ZEntries => _z?.Count ?? 0;
    public int FullEntries => _full?.Count ?? 0;
    public int StoredEntries => _full?.Count ?? 1 + XEntries + YEntries + ZEntries;
    public long RawBackingBytes => (_full is null ? 12L : 0) + (_x?.Bytes ?? 0) + (_y?.Bytes ?? 0) + (_z?.Bytes ?? 0) + (_full?.Bytes ?? 0);

    public static FlowSource Uniform(DomainLattice lattice, Vector3 velocity, CellAddress? region = null)
    {
        ArgumentNullException.ThrowIfNull(lattice);
        FlowVectorCodec.ValidateVector(velocity);
        if (region is { } address) lattice.GetFinestBounds(address);
        return new(lattice, region, FlowAxes.None, default, region?.Depth ?? 0, velocity, default, null, null, null, null);
    }

    public static FlowSource Factorized(DomainLattice lattice, CellAddress region, Vector3 baseline,
        FlowAxisSamples x = default, FlowAxisSamples y = default, FlowAxisSamples z = default,
        FlowFormat format = default, int maxEntries = DefaultCapacity)
    {
        ArgumentNullException.ThrowIfNull(lattice);
        lattice.GetFinestBounds(region);
        ValidateCapacity(maxEntries);
        format.Validate();
        FlowVectorCodec.ValidateVector(baseline);
        int nx = CountAxis(x), ny = CountAxis(y), nz = CountAxis(z);
        if ((long)nx + ny + nz > maxEntries) throw new ArgumentOutOfRangeException(nameof(maxEntries), "Axial entries exceed capacity.");
        if ((nx | ny | nz) == 0) return Uniform(lattice, baseline, region);
        var axes = (nx != 0 ? FlowAxes.X : FlowAxes.None) | (ny != 0 ? FlowAxes.Y : FlowAxes.None) | (nz != 0 ? FlowAxes.Z : FlowAxes.None);
        var depths = new FlowDepths(x.Depth, y.Depth, z.Depth);
        int depth = Math.Max(region.Depth, Math.Max(depths.X, Math.Max(depths.Y, depths.Z)));
        Entries? ex = nx != 0 ? new(x.Values, format) : null;
        Entries? ey = ny != 0 ? new(y.Values, format) : null;
        Entries? ez = nz != 0 ? new(z.Values, format) : null;
        ValidateComposition(baseline, ex, ey, ez);
        return new(lattice, region, axes, depths, depth, baseline, format, ex, ey, ez, null);

        int CountAxis(FlowAxisSamples axis)
        {
            if (!axis.IsActive) return 0;
            int count = CountAtDepth(axis.Depth, region.Depth, lattice.MaxDepth);
            if (count != axis.Values.Length) throw new ArgumentException("Axis entries must match the region and backing depth.");
            return count;
        }
    }

    /// <summary>Stores absolute velocity in X-fastest, then Y, then Z order inside one logical region.</summary>
    public static FlowSource Full(DomainLattice lattice, CellAddress region, FlowDepths depths, ReadOnlySpan<Vector3> velocities,
        FlowFormat format = default, int maxEntries = DefaultCapacity)
    {
        ArgumentNullException.ThrowIfNull(lattice);
        lattice.GetFinestBounds(region);
        ValidateCapacity(maxEntries);
        format.Validate();
        int nx = CountAtDepth(depths.X, region.Depth, lattice.MaxDepth);
        int ny = CountAtDepth(depths.Y, region.Depth, lattice.MaxDepth);
        int nz = CountAtDepth(depths.Z, region.Depth, lattice.MaxDepth);
        UInt128 count = (UInt128)(uint)nx * (uint)ny * (uint)nz;
        if (count > (uint)maxEntries) throw new ArgumentOutOfRangeException(nameof(maxEntries), "Full-field entries exceed capacity.");
        if (count != (uint)velocities.Length) throw new ArgumentException("Entry count must match the full field dimensions.", nameof(velocities));
        int depth = Math.Max(depths.X, Math.Max(depths.Y, depths.Z));
        return new(lattice, region, FlowAxes.None, depths, depth, default, format, null, null, null, new(velocities, format));
    }

    public Vector3 Sample(DomainPoint position)
    {
        if (Region is null)
        {
            _quantizer.ValidatePosition(position);
            return _baseline;
        }
        return Read(LocateBounded(position));
    }

    public Vector3 SampleAtCenter(CellAddress address) => Sample(Lattice.GetCenter(address));

    public FlowIndex Locate(DomainPoint position)
    {
        if (Region is not null) return LocateBounded(position);
        _quantizer.ValidatePosition(position);
        return new(this, 0, 0, 0);
    }

    public Vector3 SampleIndex(FlowIndex index)
    {
        if (!ReferenceEquals(this, index.Owner)) throw new ArgumentException("The index belongs to a different source.", nameof(index));
        return Read(index);
    }

    public FlowObservation Inspect(DomainPoint position)
    {
        var index = Locate(position);
        if (_full is not null) return new(index, default, default, default, default, Read(index));
        Vector3 x = _x?.Read(index.X) ?? default, y = _y?.Read(index.Y) ?? default, z = _z?.Read(index.Z) ?? default;
        return new(index, _baseline, x, y, z, Compose(_baseline, x, y, z));
    }

    /// <summary>Writes in input order. Short output fails before writing. Invalid positions leave any earlier prefix written.</summary>
    public void SamplePositions(ReadOnlySpan<DomainPoint> positions, Span<Vector3> output)
    {
        if (output.Length < positions.Length) throw new ArgumentException("Output must fit all samples.", nameof(output));
        if (Region is null)
        {
            for (int i = 0; i < positions.Length; i++)
            {
                _quantizer.ValidatePosition(positions[i]);
                output[i] = _baseline;
            }
        }
        else for (int i = 0; i < positions.Length; i++) output[i] = Read(LocateBounded(positions[i]));
    }

    public void SampleAddresses(ReadOnlySpan<CellAddress> addresses, Span<Vector3> output)
    {
        if (output.Length < addresses.Length) throw new ArgumentException("Output must fit all samples.", nameof(output));
        for (int i = 0; i < addresses.Length; i++) output[i] = SampleAtCenter(addresses[i]);
    }

    public void SampleIndices(ReadOnlySpan<FlowIndex> indices, Span<Vector3> output)
    {
        if (output.Length < indices.Length) throw new ArgumentException("Output must fit all samples.", nameof(output));
        for (int i = 0; i < indices.Length; i++) output[i] = SampleIndex(indices[i]);
    }

    internal void RequireOwnershipCoverage(CellAddress owner)
    {
        if (Region is not { } region) return;
        int shift = owner.Depth - region.Depth;
        if (owner.Root != region.Root || (owner.Local.X >> shift) != region.Local.X ||
            (owner.Local.Y >> shift) != region.Local.Y || (owner.Local.Z >> shift) != region.Local.Z)
            throw new ArgumentOutOfRangeException(nameof(owner), "The owning cell is outside the prevailing region.");
    }

    private FlowIndex LocateBounded(DomainPoint position)
    {
        var cell = _quantizer.GetCellIndices(position);
        long x = cell.X - _origin.X, y = cell.Y - _origin.Y, z = cell.Z - _origin.Z;
        if ((ulong)x >= (uint)_edge || (ulong)y >= (uint)_edge || (ulong)z >= (uint)_edge)
            throw new ArgumentOutOfRangeException(nameof(position), "Position is outside the prevailing region.");
        return new(this, (int)(x >> _shiftX), (int)(y >> _shiftY), (int)(z >> _shiftZ));
    }

    private Vector3 Read(FlowIndex index)
    {
        if (_full is not null) return _full.Read((index.Z * _fullHeight + index.Y) * _fullWidth + index.X);
        if (Axes == FlowAxes.None) return _baseline;
        return Compose(_baseline, _x?.Read(index.X) ?? default, _y?.Read(index.Y) ?? default, _z?.Read(index.Z) ?? default);
    }

    private static Vector3 Compose(Vector3 basis, Vector3 x, Vector3 y, Vector3 z) => new(
        (float)((double)basis.X + x.X + y.X + z.X),
        (float)((double)basis.Y + x.Y + y.Y + z.Y),
        (float)((double)basis.Z + x.Z + y.Z + z.Z));

    private static int CountAtDepth(int depth, int regionDepth, int maxDepth)
    {
        if (depth < regionDepth || depth > maxDepth) throw new ArgumentOutOfRangeException(nameof(depth));
        return 1 << (depth - regionDepth);
    }

    private static void ValidateCapacity(int capacity)
    {
        if (capacity <= 0 || capacity > Array.MaxLength) throw new ArgumentOutOfRangeException(nameof(capacity));
    }

    private static void ValidateComposition(Vector3 basis, Entries? x, Entries? y, Entries? z)
    {
        var minX = x?.Min ?? default; var minY = y?.Min ?? default; var minZ = z?.Min ?? default;
        var maxX = x?.Max ?? default; var maxY = y?.Max ?? default; var maxZ = z?.Max ?? default;
        if (!InRange(basis.X, minX.X, minY.X, minZ.X, maxX.X, maxY.X, maxZ.X) ||
            !InRange(basis.Y, minX.Y, minY.Y, minZ.Y, maxX.Y, maxY.Y, maxZ.Y) ||
            !InRange(basis.Z, minX.Z, minY.Z, minZ.Z, maxX.Z, maxY.Z, maxZ.Z))
            throw new ArgumentOutOfRangeException(nameof(basis), "The decoded contributions can overflow Float32.");

        static bool InRange(float basis, float minX, float minY, float minZ, float maxX, float maxY, float maxZ) =>
            (double)basis + minX + minY + minZ >= -float.MaxValue && (double)basis + maxX + maxY + maxZ <= float.MaxValue;
    }

    private sealed class Entries
    {
        private readonly Vector3[]? _vectors;
        private readonly FlowDirectionSpeed[]? _directions;
        private readonly uint[]? _packed;
        private readonly FlowEncoding _encoding;
        private readonly double _scale;

        public Entries(ReadOnlySpan<Vector3> values, FlowFormat format)
        {
            Count = values.Length;
            _encoding = format.Encoding;
            _scale = format.VelocityLimit / 511d;
            Bytes = (long)Count * (_encoding switch
            {
                FlowEncoding.Float3 => Unsafe.SizeOf<Vector3>(),
                FlowEncoding.PackedVelocity => sizeof(uint),
                _ => Unsafe.SizeOf<FlowDirectionSpeed>()
            });
            if (_encoding == FlowEncoding.Float3)
            {
                foreach (var value in values) FlowVectorCodec.ValidateVector(value);
                _vectors = values.ToArray();
            }
            else if (_encoding == FlowEncoding.PackedVelocity)
            {
                _packed = new uint[Count];
                for (int i = 0; i < Count; i++) _packed[i] = FlowVectorCodec.EncodeVelocity(values[i], format.VelocityLimit);
            }
            else
            {
                _directions = new FlowDirectionSpeed[Count];
                for (int i = 0; i < Count; i++) _directions[i] = FlowVectorCodec.EncodeDirection(values[i], _encoding);
            }
            Vector3 min = Read(0), max = min;
            for (int i = 1; i < Count; i++)
            {
                var value = Read(i);
                min = Vector3.Min(min, value);
                max = Vector3.Max(max, value);
            }
            Min = min;
            Max = max;
        }

        public int Count { get; }
        public long Bytes { get; }
        public Vector3 Min { get; }
        public Vector3 Max { get; }

        public Vector3 Read(int index)
        {
            if (_vectors is not null) return _vectors[index];
            if (_packed is not null) return FlowVectorCodec.DecodeVelocity(_packed[index], _scale);
            return FlowVectorCodec.DecodeDirection(_directions![index], _encoding);
        }
    }
}
