using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace SpatialLab.Flow;

internal readonly record struct DirectFlowRead(LocalFlowObservation Observation, uint PopulatedDepths, int DepthLookups, int RecordTests);

internal sealed class DirectFlowEditWork
{
    public long ValidationTicks, LayoutTicks, DirectoryTicks, TotalTicks, DirectoryBytes, ValidationRecords, AncestorProbes;
    public int ChangedOwners, CopiedEntries, TouchedBuckets;
}

internal readonly record struct DirectFlowStorage(int Views, int Directories, int Buckets, long BucketLinks, long Entries,
    long InlineSlots, long Ranges, long GeneralRecords, long CompactRecords, long IndexSlots)
{
    public static int EntryStride => Unsafe.SizeOf<LocalFlowDirectory<DirectFlowOwner>.Entry>();
    public long DirectoryBytes => Entries * EntryStride + Directories * sizeof(ulong) + BucketLinks * IntPtr.Size;
    public long RangeBytes => GeneralRecords * Unsafe.SizeOf<DirectFlowRecord>() + CompactRecords * Unsafe.SizeOf<CompactFlowRecord>() +
        IndexSlots * sizeof(int) + Ranges * sizeof(uint);
    public long StructuralBytes => DirectoryBytes + RangeBytes;
}

/// <summary>Internal comparison of node-free immutable local operation layouts.</summary>
internal sealed class DirectFlowField
{
    private readonly LocalFlowDirectory<DirectFlowOwner>? _owners;
    private readonly LatticeQuantizer _quantizer;
    private readonly int _relativeLimit;
    public readonly DirectFlowLayout Layout;
    public FlowField Prevailing { get; }
    public int OwnerCount => _owners?.Count ?? 0;

    public DirectFlowField(FlowField prevailing, DirectFlowLayout layout) : this(prevailing, layout, null) { }

    private DirectFlowField(FlowField prevailing, DirectFlowLayout layout, LocalFlowDirectory<DirectFlowOwner>? owners)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)layout, (uint)DirectFlowLayout.Compact);
        _relativeLimit = prevailing.MaximumResidualDepth - prevailing.OwnershipDepth;
        if (layout == DirectFlowLayout.Compact && _relativeLimit > 4)
            throw new ArgumentException("Compact records require a local operating window of at most four binary levels.", nameof(prevailing));
        Prevailing = prevailing;
        Layout = layout;
        _owners = owners;
        var lattice = prevailing.Source.Lattice;
        if (owners is not null) _quantizer = lattice.PrepareQuantization(prevailing.MaximumResidualDepth);
    }

    public DirectFlowField Apply(ReadOnlySpan<FlowEdit> edits) => Apply(edits, null);

    public DirectFlowField ApplyWithDiagnostics(ReadOnlySpan<FlowEdit> edits, out DirectFlowEditWork work)
    {
        work = new();
        long start = Stopwatch.GetTimestamp();
        var result = Apply(edits, work);
        work.TotalTicks = Stopwatch.GetTimestamp() - start;
        return result;
    }

    private DirectFlowField Apply(ReadOnlySpan<FlowEdit> edits, DirectFlowEditWork? work)
    {
        if (edits.IsEmpty) return this;
        var staged = new Dictionary<GridPoint, DirectFlowPending>();
        int ownerDepth = Prevailing.OwnershipDepth;
        long phase = work is null ? 0 : Stopwatch.GetTimestamp();
        foreach (var edit in edits)
        {
            var owner = Prevailing.ResolveResidualOwner(edit.Address);
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)edit.Kind, (uint)FlowEditKind.ClearSubtree);
            bool set = edit.Kind is FlowEditKind.SetDelta or FlowEditKind.SetAbsolute;
            if (set) FlowVectorCodec.ValidateVector(edit.Value);
            else if (edit.Value != default) throw new ArgumentException("Removal edits do not carry a velocity.", nameof(edits));
            var key = LocalFlowField.OwnerKey(owner);
            ref var pending = ref CollectionsMarshal.GetValueRefOrAddDefault(staged, key, out bool exists);
            if (!exists) pending = new(_owners?.Get(key) ?? default, ownerDepth);
            var kind = edit.Kind == FlowEditKind.SetAbsolute ? FlowOperationKind.Absolute : FlowOperationKind.Additive;
            pending.Edit(DirectFlowRecord.At(edit.Address, ownerDepth, kind, edit.Value), edit.Kind);
        }
        if (work is not null) work.LayoutTicks = Stopwatch.GetTimestamp() - phase;
        var changes = new Dictionary<GridPoint, DirectFlowOwner>();
        Span<DirectFlowRecord> singleton = stackalloc DirectFlowRecord[1];
        foreach (var (key, pending) in staged)
        {
            var records = pending.Records(singleton);
            var before = _owners?.Get(key) ?? default;
            if (Same(before, records, ownerDepth)) continue;
            uint depths = 0;
            foreach (var record in records) depths |= 1u << (ownerDepth + record.Depth);
            phase = work is null ? 0 : Stopwatch.GetTimestamp();
            if (!records.IsEmpty)
                Validate(Prevailing, LocalFlowField.OwnerAddress(key, ownerDepth), records, depths >> ownerDepth, work);
            if (work is not null) work.ValidationTicks += Stopwatch.GetTimestamp() - phase;
            phase = work is null ? 0 : Stopwatch.GetTimestamp();
            changes.Add(key, records.Length switch
            {
                0 => default,
                1 => new(records[0]),
                _ => new(default, new DirectFlowRange(records, depths, ownerDepth, Layout))
            });
            if (work is not null) work.LayoutTicks += Stopwatch.GetTimestamp() - phase;
        }
        if (changes.Count == 0) return this;
        static bool Present(DirectFlowOwner owner) => owner.Single.Present || owner.Range is not null;
        if (work is null) return new(Prevailing, Layout, LocalFlowDirectory<DirectFlowOwner>.Replace(_owners, changes, Present));
        var directoryWork = new LocalFlowEditWork();
        long allocationStart = GC.GetAllocatedBytesForCurrentThread();
        phase = Stopwatch.GetTimestamp();
        var directory = LocalFlowDirectory<DirectFlowOwner>.Replace(_owners, changes, Present, directoryWork);
        work.DirectoryTicks = Stopwatch.GetTimestamp() - phase;
        work.DirectoryBytes = GC.GetAllocatedBytesForCurrentThread() - allocationStart;
        work.ChangedOwners = changes.Count;
        work.CopiedEntries = directoryWork.ReplacedBucketEntries;
        work.TouchedBuckets = directoryWork.TouchedBuckets;
        return new(Prevailing, Layout, directory);

        static bool Same(DirectFlowOwner before, ReadOnlySpan<DirectFlowRecord> records, int ownerDepth)
        {
            if (before.Count != records.Length) return false;
            for (int i = 0; i < records.Length; i++)
                if (!before.At(i, ownerDepth).SameBits(records[i])) return false;
            return true;
        }
    }

    public DirectFlowField WithPrevailing(FlowField replacement)
    {
        if (!ReferenceEquals(replacement.Source.Lattice, Prevailing.Source.Lattice))
            throw new ArgumentException("Replacement must use the same domain lattice.", nameof(replacement));
        if (_owners is not null && replacement.OwnershipDepth != Prevailing.OwnershipDepth)
            throw new ArgumentException("A different ownership partition requires migration.", nameof(replacement));
        var next = new DirectFlowField(replacement, Layout, _owners);
        if (_owners is null || ReferenceEquals(replacement.Source, Prevailing.Source) &&
            replacement.MaximumResidualDepth == Prevailing.MaximumResidualDepth) return next;
        Span<DirectFlowRecord> scratch = stackalloc DirectFlowRecord[64];
        foreach (var bucket in _owners.Buckets)
        foreach (var entry in bucket)
        {
            var owner = LocalFlowField.OwnerAddress(entry.Key, replacement.OwnershipDepth);
            var backing = entry.Root;
            Span<DirectFlowRecord> records = backing.Count <= scratch.Length ? scratch[..backing.Count] : new DirectFlowRecord[backing.Count];
            for (int i = 0; i < records.Length; i++) records[i] = backing.At(i, owner.Depth);
            Validate(replacement, owner, records, backing.Depths(owner.Depth) >> owner.Depth, null);
        }
        return next;
    }

    public Vector3 Sample(DomainPoint position) => _owners is null ? Prevailing.Sample(position) : SampleLocal(position);
    public Vector3 SampleAtCenter(CellAddress address) => Sample(Prevailing.Source.Lattice.GetCenter(address));

    public Vector3 Evaluate(DomainPoint position)
    {
        if (_owners is null) return Prevailing.Evaluate(position);
        var source = Prevailing.Source;
        if (source.Region is not null) _ = Prevailing.ResolveOwnership(position);
        return SampleLocal(source.Lattice.QuantizeToCenter(position, Prevailing.SamplingDepth));
    }

    public void SamplePositions(ReadOnlySpan<DomainPoint> input, Span<Vector3> output)
    {
        if (output.Length < input.Length) throw new ArgumentException("Output must fit all samples.", nameof(output));
        if (_owners is null) { Prevailing.Source.SamplePositions(input, output); return; }
        for (int i = 0; i < input.Length; i++) output[i] = SampleLocal(input[i]);
    }

    public DirectFlowRead Inspect(DomainPoint position, Span<FlowStep> steps = default)
    {
        var basis = Prevailing.Sample(position);
        var owner = Prevailing.ResolveOwnership(position);
        var backing = _owners?.Get(LocalFlowField.OwnerKey(owner)) ?? default;
        uint mask = backing.Depths(owner.Depth);
        if (mask == 0) return new(new(owner, basis, basis, false, 0, 0), 0, 0, 0);
        var cell = _quantizer.GetCellIndices(position);
        Vector3 v = basis;
        int total = 0;
        for (int i = 0; i < backing.Count; i++)
        {
            var op = backing.At(i, owner.Depth);
            if (!op.Matches(cell, _relativeLimit)) continue;
            Vector3 incoming = v;
            v = op.Compose(v);
            if (total < steps.Length) steps[total] = new(owner.Depth + op.Depth, op.Kind, op.Value, incoming, v);
            total++;
        }
        bool indexed = backing.Range?.Starts is not null;
        return new(new(owner, basis, v, true, Math.Min(total, steps.Length), total), mask,
            indexed ? BitOperations.PopCount(mask) : 0, indexed ? 0 : backing.Count);
    }

    public void VisitOperations(Action<CellAddress, FlowOperationKind, Vector3> emit)
    {
        if (_owners is null) return;
        foreach (var bucket in _owners.Buckets)
        foreach (var entry in bucket)
        {
            var owner = LocalFlowField.OwnerAddress(entry.Key, Prevailing.OwnershipDepth);
            for (int i = 0; i < entry.Root.Count; i++)
            {
                var op = entry.Root.At(i, owner.Depth);
                emit(op.Address(owner), op.Kind, op.Value);
            }
        }
    }

    public static DirectFlowStorage MeasureStorage(ReadOnlySpan<DirectFlowField> fields)
    {
        var unique = new HashSet<object>(ReferenceEqualityComparer.Instance);
        int views = 0, dirs = 0, buckets = 0;
        long links = 0, entries = 0, singles = 0, ranges = 0, general = 0, compact = 0, starts = 0;
        foreach (var field in fields)
        {
            if (!unique.Add(field)) continue;
            views++;
            if (field._owners is not { } directory || !unique.Add(directory)) continue;
            dirs++;
            links += directory.Buckets.Length;
            foreach (var bucket in directory.Buckets)
            {
                if (!unique.Add(bucket)) continue;
                buckets++;
                entries += bucket.Length;
                foreach (var entry in bucket)
                {
                    if (entry.Root.Range is not { } range) { singles++; continue; }
                    if (!unique.Add(range)) continue;
                    ranges++;
                    if (range.Values is CompactFlowRecord[] records) compact += records.Length;
                    else general += range.Values.Length;
                    starts += range.Starts?.Length ?? 0;
                }
            }
        }
        return new(views, dirs, buckets, links, entries, singles, ranges, general, compact, starts);
    }

    private Vector3 SampleLocal(DomainPoint position)
    {
        var cell = _quantizer.GetCellIndices(position);
        var key = LocalFlowField.Shift(cell, _relativeLimit);
        int ownerDepth = Prevailing.OwnershipDepth;
        var source = Prevailing.Source;
        if (source.Region is not null) source.RequireOwnershipCoverage(LocalFlowField.OwnerAddress(key, ownerDepth));
        var backing = _owners!.Get(key);
        if (backing.Range is not { } range)
        {
            var op = backing.Single;
            bool applies = op.Present && op.Matches(cell, _relativeLimit);
            if (applies && op.Kind == FlowOperationKind.Absolute) return op.Value;
            var basis = source.Sample(position);
            return applies ? op.Compose(basis) : basis;
        }

        var first = range.At(0, ownerDepth);
        var v = first is { Depth: 0, Kind: FlowOperationKind.Absolute } ? first.Value : source.Sample(position);
        if (range.Starts is null)
        {
            foreach (var op in (DirectFlowRecord[])range.Values)
                if (op.Matches(cell, _relativeLimit)) v = op.Compose(v);
        }
        else
        {
            int slot = 0;
            for (uint active = range.Depths; active != 0; active &= active - 1)
            {
                int depth = BitOperations.TrailingZeroCount(active) - ownerDepth;
                if (range.TryFind(DirectFlowRecord.Query(cell, _relativeLimit, depth), slot, out var op)) v = op.Compose(v);
                slot++;
            }
        }
        return v;
    }

    private static void Validate(FlowField config, CellAddress owner, ReadOnlySpan<DirectFlowRecord> records, uint relativeDepths, DirectFlowEditWork? work)
    {
        config.Source.RequireOwnershipCoverage(owner);
        if (owner.Depth + records[^1].Depth > config.MaximumResidualDepth)
            throw new ArgumentException("The residual depth limit excludes an existing operation.");
        Vector3 basis = config.SampleAtCenter(owner);
        Span<Vector3> established = records.Length <= 64 ? stackalloc Vector3[records.Length] : new Vector3[records.Length];
        for (int i = 0; i < records.Length; i++)
        {
            var op = records[i];
            var inherited = basis;
            if (op.Kind == FlowOperationKind.Additive)
            {
                // Earlier records are resolved already. The closest authored ancestor supplies the exact incoming value.
                uint ancestors = relativeDepths & ((1u << op.Depth) - 1);
                while (ancestors != 0)
                {
                    int depth = BitOperations.Log2(ancestors);
                    ancestors ^= 1u << depth;
                    int shift = op.Depth - depth;
                    int parent = DirectFlowRecord.Find(records[..i], new(op.X >> shift, op.Y >> shift, op.Z >> shift, (byte)depth, default, default));
                    if (work is not null) work.AncestorProbes++;
                    if (parent < 0) continue;
                    inherited = established[parent];
                    break;
                }
            }
            Vector3 value = op.Compose(inherited);
            if (!(float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z)))
                throw new OverflowException("A local flow operation produces a nonfinite Float3 component.");
            established[i] = value;
        }
        if (work is not null) work.ValidationRecords += records.Length;
    }
}
