using System.Numerics;

namespace SpatialLab.Wind;

/// <summary>An aligned XZ rectangle inside one logical root at the field's evaluation depth.</summary>
public readonly record struct WindRegion(long RootX, long RootZ, int X, int Z, int Width, int Height)
{
    public static WindRegion WholeRoot(long x, long z, int depth)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)depth, (uint)DomainLattice.MaximumDepth, nameof(depth));
        int edge = 1 << depth;
        return new(x, z, 0, 0, edge, edge);
    }
}

public enum WindPreparationMode { Dense, LazyDense, Sparse }

public struct WindPreparationWork
{
    public long Hits, Misses, SourceEvaluations, Fallbacks, Probes, Collisions;
}

/// <summary>Consumer-owned mutable preparation. Serialize binding and reads through one owner.</summary>
public sealed class WindRegionSampler
{
    private readonly Vector3[]? _vectors;
    private readonly Vector2[]? _horizontal;
    private readonly ulong[]? _valid;
    private readonly ulong[]? _keys;
    private WindField _field;
    private WindRegion _region;
    private LatticeQuantizer _quantizer;
    private long _minX, _minZ, _area;
    private double _sampleTime;
    private bool _ready;

    public WindRegionSampler(WindPreparationMode mode, int capacity, bool packHorizontal = false)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)mode, (uint)WindPreparationMode.Sparse, nameof(mode));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(capacity, mode == WindPreparationMode.Sparse ? 1 << 29 : Array.MaxLength);
        Mode = mode;
        Capacity = capacity;
        int slots = mode == WindPreparationMode.Sparse ? (int)BitOperations.RoundUpToPowerOf2((uint)capacity * 2) : capacity;
        if (packHorizontal) _horizontal = new Vector2[slots];
        else _vectors = new Vector3[slots];
        if (mode == WindPreparationMode.LazyDense) _valid = new ulong[(int)((capacity + 63L) >> 6)];
        if (mode == WindPreparationMode.Sparse) _keys = new ulong[slots];
    }

    public WindPreparationMode Mode { get; }
    public int Capacity { get; }
    public int PreparedCount { get; private set; }
    public long VelocityBytes => _vectors is { } vectors ? 12L * vectors.Length : 8L * _horizontal!.Length;
    public long ValidityBytes => 8L * (_valid?.Length ?? 0);
    public long KeyBytes => 8L * (_keys?.Length ?? 0);
    public long BackingBytes => VelocityBytes + ValidityBytes + KeyBytes;
    public bool IsReady => _ready;
    public double SampleTime => _ready ? _sampleTime : throw new InvalidOperationException("Bind a prepared region first.");

    public bool Matches(WindField field, WindRegion region, double sampleTime) =>
        Matches(field, sampleTime) && _region == region;

    private bool Matches(WindField field, double sampleTime) =>
        _ready && ReferenceEquals(_field.Source, field.Source) && ReferenceEquals(_field.Lattice, field.Lattice) &&
        _field.EvaluationDepth == field.EvaluationDepth &&
        BitConverter.DoubleToInt64Bits(_sampleTime) == BitConverter.DoubleToInt64Bits(sampleTime);

    /// <summary>Reuses a matching context or binds storage to an exact sample time. Capacity refusal preserves the previous binding.</summary>
    public bool TryPrepare(WindField field, WindRegion region, double sampleTime)
    {
        WindSource.ValidateTime(sampleTime);
        if (Matches(field, region, sampleTime)) return true;
        var source = field.Source;
        long edge = 1L << field.EvaluationDepth;
        if (region.X < 0 || region.Z < 0 || region.Width <= 0 || region.Height <= 0 ||
            (long)region.X + region.Width > edge || (long)region.Z + region.Height > edge)
            throw new ArgumentOutOfRangeException(nameof(region));
        field.Lattice.GetFinestBounds(new(new(region.RootX, 0, region.RootZ), new(region.X, 0, region.Z), field.EvaluationDepth));
        long area = (long)region.Width * region.Height;
        if (!source.IsHeightIndependent || (_horizontal is not null && source.Representation != WindRepresentation.Texture) ||
            (Mode != WindPreparationMode.Sparse && area > Capacity))
            return false;

        _ready = false;
        _field = field;
        _region = region;
        _sampleTime = sampleTime;
        _quantizer = field.Lattice.PrepareQuantization(field.EvaluationDepth);
        _minX = region.RootX * edge + region.X;
        _minZ = region.RootZ * edge + region.Z;
        _area = area;
        PreparedCount = 0;
        if (_valid is not null) Array.Clear(_valid);
        if (_keys is not null) Array.Clear(_keys);
        if (Mode == WindPreparationMode.Dense)
        {
            // Each integer index identifies one center. Increment positions in index space for exact parity at signed seams.
            for (int z = 0, slot = 0; z < region.Height; z++)
            for (int x = 0; x < region.Width; x++)
                Store(slot++, ReadSource(new(_minX + x, 0, _minZ + z)));
            PreparedCount = (int)area;
        }
        _ready = true;
        return true;
    }

    /// <summary>Uses the bound time throughout, including misses and out-of-region fallback.</summary>
    public Vector3 Sample(DomainPoint position)
    {
        WindPreparationWork ignored = default;
        return AtPosition<NoTrace>(position, ref ignored);
    }

    /// <summary>Uses this binding only for an exact match, otherwise evaluates the requested field and time directly.</summary>
    public Vector3 SampleExact(WindField field, DomainPoint position, double time) =>
        Matches(field, time) ? Sample(position) : field.Evaluate(position, time);

    public Vector3 SampleTracked(DomainPoint position, ref WindPreparationWork work) => AtPosition<Trace>(position, ref work);

    public bool TryGetLocalIndex(DomainPoint position, out long index)
    {
        RequireReady();
        return TryIndex(_quantizer.GetHorizontalIndices(position), out index);
    }

    public bool TryGetLocalIndex(CellAddress address, out long index)
    {
        RequireReady();
        return TryIndex(_quantizer.GetHorizontalIndices(_field.Lattice.GetCenter(address)), out index);
    }

    /// <summary>Reads a previously established local index in the current bound context.</summary>
    public Vector3 SampleLocal(long index)
    {
        RequireReady();
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((ulong)index, (ulong)_area, nameof(index));
        WindPreparationWork ignored = default;
        return Mode == WindPreparationMode.Dense ? Load((int)index) : AtIndex<NoTrace>(index,
            new(_minX + index % _region.Width, 0, _minZ + index / _region.Width), ref ignored);
    }

    public bool IsStored(long index)
    {
        if (!_ready || (ulong)index >= (ulong)_area) return false;
        if (_keys is { } keys)
        {
            ulong tag = (ulong)index + 1;
            int slot = HashSlot(index, keys.Length);
            while (keys[slot] != 0 && keys[slot] != tag) slot = (slot + 1) & (keys.Length - 1);
            return keys[slot] == tag;
        }
        return _valid is not { } valid || (valid[(int)index >> 6] & (1UL << ((int)index & 63))) != 0;
    }

    private Vector3 AtPosition<T>(DomainPoint position, ref WindPreparationWork work)
    {
        RequireReady();
        var cell = _quantizer.GetHorizontalIndices(position);
        if (TryIndex(cell, out long index)) return AtIndex<T>(index, cell, ref work);
        if (typeof(T) == typeof(Trace))
        {
            work.Fallbacks++;
            work.SourceEvaluations++;
        }
        return ReadSource(cell);
    }

    private Vector3 AtIndex<T>(long index, GridPoint cell, ref WindPreparationWork work)
    {
        if (_keys is { } keys)
        {
            ulong tag = (ulong)index + 1;
            int slot = HashSlot(index, keys.Length);
            while (true)
            {
                if (typeof(T) == typeof(Trace)) work.Probes++;
                ulong entry = keys[slot];
                if (entry == tag) return Hit<T>(slot, ref work);
                if (entry == 0)
                {
                    Vector3 value = Miss<T>(cell, ref work);
                    if (PreparedCount == Capacity)
                    {
                        if (typeof(T) == typeof(Trace)) work.Fallbacks++;
                        return value;
                    }
                    Store(slot, value);
                    keys[slot] = tag;
                    PreparedCount++;
                    return value;
                }
                if (typeof(T) == typeof(Trace)) work.Collisions++;
                slot = (slot + 1) & (keys.Length - 1);
            }
        }
        int slotIndex = (int)index;
        if (_valid is not { } valid) return Hit<T>(slotIndex, ref work);
        int word = slotIndex >> 6;
        ulong bit = 1UL << (slotIndex & 63);
        if ((valid[word] & bit) != 0) return Hit<T>(slotIndex, ref work);
        Vector3 resolved = Miss<T>(cell, ref work);
        Store(slotIndex, resolved);
        valid[word] |= bit;
        PreparedCount++;
        return resolved;
    }

    private Vector3 Hit<T>(int slot, ref WindPreparationWork work)
    {
        if (typeof(T) == typeof(Trace)) work.Hits++;
        return Load(slot);
    }

    private Vector3 Miss<T>(GridPoint cell, ref WindPreparationWork work)
    {
        if (typeof(T) == typeof(Trace))
        {
            work.Misses++;
            work.SourceEvaluations++;
        }
        return ReadSource(cell);
    }

    private static int HashSlot(long index, int length)
    {
        ulong hash = unchecked((ulong)index * 11400714819323198485UL);
        return (int)(hash >> (64 - BitOperations.Log2((uint)length)));
    }

    private bool TryIndex(GridPoint cell, out long index)
    {
        long x = cell.X - _minX, z = cell.Z - _minZ;
        if ((ulong)x >= (uint)_region.Width || (ulong)z >= (uint)_region.Height)
        {
            index = -1;
            return false;
        }
        index = x + z * _region.Width;
        return true;
    }

    private Vector3 ReadSource(GridPoint cell) => _field.Source.Read(_quantizer.GetCenter(cell), _sampleTime);
    private Vector3 Load(int slot) => _vectors is { } vectors ? vectors[slot] : new(_horizontal![slot].X, 0, _horizontal[slot].Y);
    private void Store(int slot, Vector3 value)
    {
        if (_vectors is { } vectors) vectors[slot] = value;
        else _horizontal![slot] = new(value.X, value.Z);
    }

    private void RequireReady()
    {
        if (!_ready) throw new InvalidOperationException("Bind a prepared region first.");
    }

    private struct NoTrace { }
    private struct Trace { }
}
