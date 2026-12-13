using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab.Flow;

public enum FlowOperationKind : byte { Inherit, Additive, Absolute }

public enum FlowEditKind : byte { SetDelta, SetAbsolute, RemoveOperation, ClearSubtree }

public readonly record struct FlowEdit(CellAddress Address, FlowEditKind Kind, Vector3 Value = default);

public readonly record struct FlowStep(int Depth, FlowOperationKind Kind, Vector3 Value, Vector3 Inherited, Vector3 Resolved);

public readonly record struct LocalFlowObservation(CellAddress Owner, Vector3 Prevailing, Vector3 Velocity,
    bool HasLocalBacking, int Written, int Total)
{
    public bool Truncated => Written < Total;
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
    public long OwnerKeyBytes => OwnerEntries * Unsafe.SizeOf<GridPoint>();
    public long DirectoryIndexBytes => Directories * sizeof(ulong) + (OwnerEntries + BucketReferences) * IntPtr.Size;
    public long OperationBytes => OperationNodes * (1 + Unsafe.SizeOf<Vector3>());
    public long ChildMaskBytes => RoutingNodes + OperationNodes;
    public long ChildReferenceBytes => ChildReferences * IntPtr.Size;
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

    public static LocalFlowNode? Edit(LocalFlowNode? before, GridPoint local, int bit, FlowEditKind edit, Vector3 value)
    {
        var operation = before as LocalFlowValue;
        if (bit < 0)
        {
            if (edit == FlowEditKind.ClearSubtree) return null;
            if (edit == FlowEditKind.RemoveOperation)
                return operation is null ? before : Create(FlowOperationKind.Inherit, default, operation.Mask, operation.Children);
            var kind = edit == FlowEditKind.SetDelta ? FlowOperationKind.Additive : FlowOperationKind.Absolute;
            if (operation?.Kind == kind && SameBits(operation.Value, value)) return before;
            return Create(kind, value, before?.Mask ?? 0, before?.Children);
        }

        if (before is null && edit is FlowEditKind.RemoveOperation or FlowEditKind.ClearSubtree) return null;
        int flag = 1 << Octant(local, bit);
        byte mask = before?.Mask ?? 0;
        int index = BitOperations.PopCount((uint)(mask & (flag - 1)));
        var prior = (mask & flag) != 0 ? before!.Children![index] : null;
        var child = Edit(prior, local, bit - 1, edit, value);
        if (ReferenceEquals(prior, child)) return before;

        byte nextMask = (byte)(child is null ? mask & ~flag : mask | flag);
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
        return Create(operation?.Kind ?? FlowOperationKind.Inherit, operation?.Value ?? default, nextMask, children);
    }

    private static LocalFlowNode? Create(FlowOperationKind kind, Vector3 value, byte mask, LocalFlowNode[]? children) =>
        kind != FlowOperationKind.Inherit ? new LocalFlowValue(kind, value, mask, children)
        : mask != 0 ? new LocalFlowNode(mask, children) : null;

    public static int Octant(GridPoint cell, int bit) => (int)(((cell.X >> bit) & 1) | ((cell.Y >> bit) & 1) << 1 | ((cell.Z >> bit) & 1) << 2);

    private static bool SameBits(Vector3 a, Vector3 b) => BitConverter.SingleToInt32Bits(a.X) == BitConverter.SingleToInt32Bits(b.X) &&
        BitConverter.SingleToInt32Bits(a.Y) == BitConverter.SingleToInt32Bits(b.Y) &&
        BitConverter.SingleToInt32Bits(a.Z) == BitConverter.SingleToInt32Bits(b.Z);
}

internal sealed class LocalFlowValue(FlowOperationKind kind, Vector3 value, byte mask, LocalFlowNode[]? children)
    : LocalFlowNode(mask, children)
{
    public readonly FlowOperationKind Kind = kind;
    public readonly Vector3 Value = value;

    public Vector3 Compose(Vector3 inherited) => Kind == FlowOperationKind.Absolute ? Value : new(
        inherited.X + Value.X, inherited.Y + Value.Y, inherited.Z + Value.Z);
}
