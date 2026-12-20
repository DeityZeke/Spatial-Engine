using Spatial.Objects;
using Spatial.Volumes;

namespace Spatial.Observations;

/// <summary>Signed integer world millimetres. Point queries use a half-open unit box.</summary>
public readonly record struct Point(long X, long Y, long Z)
{
    public Box Bounds => checked(new Box(X, Y, Z, X + 1, Y + 1, Z + 1));
    public bool In(Box b) => X >= b.X && X < b.EndX && Y >= b.Y && Y < b.EndY && Z >= b.Z && Z < b.EndZ;
}

public enum Status : byte
{
    Missing, Available, Outside, Unverified, Unsupported, Ambiguous, Expired, Incompatible, HistoryUnavailable
}

/// <summary>Zero is a value. Default initialization means missing.</summary>
public readonly struct Reading<T> where T : unmanaged
{
    private readonly T value;
    public Status Status { get; }
    public T Value => Status == Status.Available ? value : throw new InvalidOperationException(Status.ToString());
    public Reading(T value) => (this.value, Status) = (value, Status.Available);
    private Reading(Status status) => Status = status;
    public static Reading<T> Absent(Status reason) => reason == Status.Available
        ? throw new ArgumentException(nameof(reason)) : new(reason);
}

/// <summary>Immutable snapshot. Coverage belongs to the provider and may be smaller than registration.</summary>
public interface IField<T> where T : unmanaged
{
    Reading<T> Read(Point point);
}

public readonly record struct Quantity<T>(ChannelId Channel, string Name, string Unit) where T : unmanaged;

/// <summary>
/// An immutable, resolved association. Keep it to retain history. Check against the owner's actual
/// published reference and current structure once per current batch. Times use one simulation ms clock.
/// Positive CellMm promises constant value AND coverage inside each world-origin aligned cell.
/// Zero denotes point evaluation without this guarantee.
/// </summary>
public sealed class Observation<T> : IField<T> where T : unmanaged
{
    public Quantity<T> Quantity { get; }
    public long Resource { get; }
    public Guid Lifetime { get; }
    public long Revision { get; }
    public long SourceMs { get; }
    public int CellMm { get; }
    public Volume Volume { get; }
    public Guid History { get; }
    public Guid Instance { get; }
    public IField<T> Field { get; }

    public Observation(VolumeView view, VolumeId id, Quantity<T> quantity, long resource,
        Guid lifetime, long revision, long sourceMs, IField<T> field, int cellMm = 0)
    {
        ArgumentNullException.ThrowIfNull(field);
        if (lifetime == Guid.Empty || revision <= 0 || sourceMs < 0 || cellMm < 0 ||
            string.IsNullOrWhiteSpace(quantity.Name) || string.IsNullOrWhiteSpace(quantity.Unit))
            throw new ArgumentException("Invalid source descriptor");
        if (!view.TryGet(id, out var v) || !v.TryGetChannel(quantity.Channel, out long key) || key != resource)
            throw new ArgumentException("Missing registration");
        (History, Instance, Volume) = (view.History, view.Instance, v);
        (Quantity, Resource, Lifetime) = (quantity, resource, lifetime);
        (Revision, SourceMs, Field, CellMm) = (revision, sourceMs, field, cellMm);
    }

    public Status Check(VolumeView view, Observation<T>? published, Quantity<T> requested,
        long nowMs, long maxAgeMs, int maxCellMm = int.MaxValue)
    {
        if (requested != Quantity) return Status.Unsupported;
        if (published is null) return Status.Missing;
        if (this != published || nowMs < SourceMs || maxCellMm < CellMm || view.Instance != Instance ||
            !view.TryGet(Volume.Id, out var v) || v.StructuralRevision != Volume.StructuralRevision ||
            !v.TryGetChannel(Quantity.Channel, out long key) || key != Resource)
            return Status.Incompatible;
        return nowMs - SourceMs <= maxAgeMs ? Status.Available : Status.Expired;
    }

    public Reading<T> Read(Point point) => point.In(Volume.Bounds)
        ? Field.Read(point) : Reading<T>.Absent(Status.Outside);

    public void Read(ReadOnlySpan<Point> points, Span<Reading<T>> results)
    {
        if (results.Length < points.Length) throw new ArgumentException("Short output");
        for (int i = 0; i < points.Length; i++) results[i] = Read(points[i]);
    }
}
