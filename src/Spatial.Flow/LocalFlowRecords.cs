using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab.Flow;

public enum FlowOperationKind : byte { Inherit, Additive, Absolute }

public enum FlowEditKind : byte { SetDelta, SetAbsolute, RemoveOperation, ClearSubtree }

public enum LocalFlowLayout : byte { Explicit, Compressed }

public readonly record struct FlowEdit(CellAddress Address, FlowEditKind Kind, Vector3 Value = default);

public readonly record struct FlowStep(int Depth, FlowOperationKind Kind, Vector3 Value, Vector3 Inherited, Vector3 Resolved);

public readonly record struct LocalFlowObservation(CellAddress Owner, Vector3 Prevailing, Vector3 Velocity,
    bool HasLocalBacking, int Written, int Total)
{
    public bool Truncated => Written < Total;
}

public enum FlowRouteKind : byte { Routing, Branch, Operation, PrefixHit, PrefixMiss }

public readonly record struct FlowRouteStep(int Depth, int EndDepth, FlowRouteKind Kind, GridPoint Prefix = default);

public readonly record struct LocalFlowTraversal(int PhysicalNodes, int BranchNodes, int ChildLinks, int AuthoredOperations,
    int PrefixHits, int PrefixMisses, int SkippedLevels, int LogicalLevels, int OwnerProbes, int BucketEntries, bool SampleReadsPrevailing);

public readonly record struct LocalFlowTrace(LocalFlowObservation Observation, LocalFlowTraversal Work, int RouteWritten);

/// <summary>Optional operation counters and phase timings. Timing fields use Stopwatch ticks.</summary>
public sealed class LocalFlowEditWork
{
    internal LocalFlowEditWork() { }
    public long InspectedNodes { get; internal set; }
    public long PrefixComparisons { get; internal set; }
    public long Splits { get; internal set; }
    public long Recompressions { get; internal set; }
    public long ValidationNodes { get; internal set; }
    public long ValidationOperations { get; internal set; }
    internal int ValidationOwners { get; set; }
    public int TouchedBuckets { get; internal set; }
    public int ReplacedBucketEntries { get; internal set; }
    public long TotalTicks { get; internal set; }
    public long HierarchyTicks { get; internal set; }
    public long HierarchyAllocatedBytes { get; internal set; }
    public long ValidationTicks { get; internal set; }
    internal long ValidationAllocatedBytes { get; set; }
    public long DirectoryTicks { get; internal set; }
    public long DirectoryAllocatedBytes { get; internal set; }
}

/// <summary>An established local velocity observation bound to one immutable view.</summary>
public readonly struct LocalFlowIndex
{
    internal LocalFlowIndex(LocalFlowField view, Vector3 velocity) => (View, Velocity) = (view, velocity);
    internal LocalFlowField? View { get; }
    internal Vector3 Velocity { get; }
}

/// <summary>Unique backing counts across the supplied views. Byte counts exclude object and array headers and alignment.</summary>
public readonly record struct LocalFlowStorage(int Views, int Directories, int Buckets, int BucketReferences, long OwnerEntries, long RoutingNodes,
    long OperationNodes, long ChildArrays, long ChildReferences)
{
    public long CompressedPaths { get; init; }
    public long SkippedLevels { get; init; }
    public long BranchNodes { get; init; }
    public long SingletonPaths { get; init; }
    public long OwnerKeyBytes => OwnerEntries * Unsafe.SizeOf<GridPoint>();
    public long DirectoryIndexBytes => Directories * sizeof(ulong) + (OwnerEntries + BucketReferences) * IntPtr.Size;
    public long OperationBytes => OperationNodes * (1 + Unsafe.SizeOf<Vector3>());
    public long ChildMaskBytes => RoutingNodes + OperationNodes;
    public long ChildReferenceBytes => ChildReferences * IntPtr.Size;
    public long PrefixBytes => CompressedPaths * (3 * sizeof(uint) + sizeof(byte) + IntPtr.Size);
    public long PayloadBytes => OwnerKeyBytes + DirectoryIndexBytes + OperationBytes + ChildMaskBytes + ChildReferenceBytes + PrefixBytes;
}

internal class LocalFlowNode
{
    public readonly byte Mask;
    public readonly LocalFlowNode[]? Children;

    protected LocalFlowNode(byte mask, LocalFlowNode[]? children) => (Mask, Children) = (mask, children);

    public LocalFlowNode? Child(int octant)
    {
        int bit = 1 << octant;
        return (Mask & bit) == 0 ? null : Children![BitOperations.PopCount((uint)(Mask & (bit - 1)))];
    }

    public static LocalFlowNode? Edit(LocalFlowNode? before, GridPoint local, int bit, FlowEditKind edit, Vector3 value,
        bool compress, LocalFlowEditWork? work)
    {
        if (before is not null && work is not null) work.InspectedNodes++;
        if (compress && before is LocalFlowPath path) return EditPath(path, local, bit + 1, edit, value, work);
        var operation = before as LocalFlowValue;
        if (bit < 0)
        {
            if (edit == FlowEditKind.ClearSubtree) return null;
            if (edit == FlowEditKind.RemoveOperation)
                return operation is null ? before : Create(FlowOperationKind.Inherit, default, operation.Mask, operation.Children, compress, work);
            var kind = edit == FlowEditKind.SetDelta ? FlowOperationKind.Additive : FlowOperationKind.Absolute;
            if (operation?.Kind == kind && SameBits(operation.Value, value)) return before;
            return new LocalFlowValue(kind, value, before?.Mask ?? 0, before?.Children);
        }

        if (before is null)
        {
            if (IsRemoval(edit)) return null;
            if (compress) return NewPath(local, bit + 1, edit, value);
        }
        int flag = 1 << Octant(local, bit);
        byte mask = before?.Mask ?? 0;
        int index = BitOperations.PopCount((uint)(mask & (flag - 1)));
        var prior = (mask & flag) != 0 ? before!.Children![index] : null;
        var child = Edit(prior, local, bit - 1, edit, value, compress, work);
        if (ReferenceEquals(prior, child)) return before;

        byte nextMask = (byte)(child is null ? mask & ~flag : mask | flag);
        if (compress && operation is null && BitOperations.IsPow2(nextMask))
        {
            if (work is not null) work.Recompressions++;
            return Prepend(LocalFlowPrefix.Child(BitOperations.TrailingZeroCount(nextMask)), child ?? before!.Children![1 - index]);
        }
        LocalFlowNode[]? children = null;
        if (nextMask != 0)
        {
            children = new LocalFlowNode[BitOperations.PopCount(nextMask)];
            ReadOnlySpan<LocalFlowNode> previous = before?.Children;
            previous[..index].CopyTo(children);
            if (child is not null) children[index] = child;
            int sourceTail = index + (prior is null ? 0 : 1);
            int targetTail = index + (child is null ? 0 : 1);
            previous[sourceTail..].CopyTo(children.AsSpan(targetTail));
        }
        return Create(operation?.Kind ?? FlowOperationKind.Inherit, operation?.Value ?? default, nextMask, children, compress, work);
    }

    private static LocalFlowNode? Create(FlowOperationKind kind, Vector3 value, byte mask, LocalFlowNode[]? children,
        bool compress, LocalFlowEditWork? work)
    {
        if (kind != FlowOperationKind.Inherit) return new LocalFlowValue(kind, value, mask, children);
        if (mask == 0) return null;
        if (!compress || !BitOperations.IsPow2(mask)) return new LocalFlowNode(mask, children);
        if (work is not null) work.Recompressions++;
        return Prepend(LocalFlowPrefix.Child(BitOperations.TrailingZeroCount(mask)), children![0]);
    }

    private static LocalFlowNode? EditPath(LocalFlowPath path, GridPoint local, int remaining, FlowEditKind edit, Vector3 value,
        LocalFlowEditWork? work)
    {
        var prefix = path.Prefix;
        int tested = Math.Min(remaining, prefix.Length);
        var requested = LocalFlowPrefix.From(local, remaining, tested);
        int common = prefix.Take(tested).Common(requested);
        if (work is not null) work.PrefixComparisons++;
        if (common == prefix.Length)
        {
            var end = Edit(path.Endpoint, local, remaining - common - 1, edit, value, true, work);
            if (ReferenceEquals(end, path.Endpoint)) return path;
            if (end is LocalFlowPath && work is not null) work.Recompressions++;
            return Prepend(prefix, end);
        }
        if (common == remaining)
        {
            if (edit == FlowEditKind.RemoveOperation) return path;
            if (edit == FlowEditKind.ClearSubtree) return null;
            if (work is not null) work.Splits++;
            int existingOctant = prefix.OctantAt(common);
            var inner = Prepend(prefix.Drop(common + 1), path.Endpoint)!;
            return Prepend(prefix.Take(common), new LocalFlowValue(ValueKind(edit), value, (byte)(1 << existingOctant), [inner]));
        }
        if (IsRemoval(edit)) return path;

        if (work is not null) work.Splits++;
        int oldOctant = prefix.OctantAt(common), newOctant = requested.OctantAt(common);
        var oldChild = Prepend(prefix.Drop(common + 1), path.Endpoint)!;
        var newChild = NewPath(local, remaining - common - 1, edit, value);
        var branch = new LocalFlowNode((byte)((1 << oldOctant) | (1 << newOctant)),
            oldOctant < newOctant ? [oldChild, newChild] : [newChild, oldChild]);
        return Prepend(prefix.Take(common), branch);
    }

    private static LocalFlowNode NewPath(GridPoint local, int length, FlowEditKind edit, Vector3 value) =>
        Prepend(LocalFlowPrefix.From(local, length, length), new LocalFlowValue(ValueKind(edit), value, 0, null))!;

    private static LocalFlowNode? Prepend(LocalFlowPrefix prefix, LocalFlowNode? endpoint)
    {
        if (endpoint is null || prefix.Length == 0) return endpoint;
        return endpoint is LocalFlowPath path ? new LocalFlowPath(prefix.Append(path.Prefix), path.Endpoint) : new LocalFlowPath(prefix, endpoint);
    }

    private static bool IsRemoval(FlowEditKind edit) => edit is FlowEditKind.RemoveOperation or FlowEditKind.ClearSubtree;
    private static FlowOperationKind ValueKind(FlowEditKind edit) => edit == FlowEditKind.SetDelta ? FlowOperationKind.Additive : FlowOperationKind.Absolute;

    public static int Octant(GridPoint cell, int bit) => (int)(((cell.X >> bit) & 1) | ((cell.Y >> bit) & 1) << 1 | ((cell.Z >> bit) & 1) << 2);

    private static bool SameBits(Vector3 a, Vector3 b) => BitConverter.SingleToInt32Bits(a.X) == BitConverter.SingleToInt32Bits(b.X) &&
        BitConverter.SingleToInt32Bits(a.Y) == BitConverter.SingleToInt32Bits(b.Y) &&
        BitConverter.SingleToInt32Bits(a.Z) == BitConverter.SingleToInt32Bits(b.Z);
}

// Three right-aligned owner-local coordinate fragments. Length is counted in binary lattice levels.
internal readonly record struct LocalFlowPrefix(uint X, uint Y, uint Z, byte Length)
{
    public bool Matches(GridPoint cell, int remaining)
    {
        int shift = remaining - Length;
        uint mask = Mask(Length);
        return ((((uint)(cell.X >> shift) ^ X) | ((uint)(cell.Y >> shift) ^ Y) | ((uint)(cell.Z >> shift) ^ Z)) & mask) == 0;
    }

    public static LocalFlowPrefix From(GridPoint cell, int remaining, int length)
    {
        int shift = remaining - length;
        uint mask = Mask(length);
        return new((uint)(cell.X >> shift) & mask, (uint)(cell.Y >> shift) & mask, (uint)(cell.Z >> shift) & mask, (byte)length);
    }

    public int Common(LocalFlowPrefix other)
    {
        uint different = (X ^ other.X) | (Y ^ other.Y) | (Z ^ other.Z);
        return different == 0 ? Length : Length - BitOperations.Log2(different) - 1;
    }

    public LocalFlowPrefix Take(int count) => From(new(X, Y, Z), Length, count);
    public LocalFlowPrefix Drop(int count) => From(new(X, Y, Z), Length - count, Length - count);
    public LocalFlowPrefix Append(LocalFlowPrefix suffix) => new((X << suffix.Length) | suffix.X,
        (Y << suffix.Length) | suffix.Y, (Z << suffix.Length) | suffix.Z, (byte)(Length + suffix.Length));
    public int OctantAt(int index) => LocalFlowNode.Octant(new(X, Y, Z), Length - 1 - index);
    public static LocalFlowPrefix Child(int octant) => new((uint)octant & 1, (uint)(octant >> 1) & 1, (uint)octant >> 2, 1);
    private static uint Mask(int length) => (1u << length) - 1;
}

internal sealed class LocalFlowPath(LocalFlowPrefix prefix, LocalFlowNode endpoint) : LocalFlowNode(0, null)
{
    public readonly LocalFlowPrefix Prefix = prefix;
    public readonly LocalFlowNode Endpoint = endpoint;
}

internal sealed class LocalFlowValue(FlowOperationKind kind, Vector3 value, byte mask, LocalFlowNode[]? children)
    : LocalFlowNode(mask, children)
{
    public readonly FlowOperationKind Kind = kind;
    public readonly Vector3 Value = value;

    public Vector3 Compose(Vector3 inherited) => Compose(Kind, Value, inherited);

    internal static Vector3 Compose(FlowOperationKind kind, Vector3 value, Vector3 inherited) =>
        kind == FlowOperationKind.Absolute ? value : new(inherited.X + value.X, inherited.Y + value.Y, inherited.Z + value.Z);
}
