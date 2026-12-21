namespace SpatialLab;

public enum RayProof : byte { Miss, Hit, Unresolved }
public enum RayQuery { Any, Closest }

public readonly record struct WorldVoxelHit(GridPoint Cell, RayInterval Interval);
internal readonly record struct BrickRayResult(
    RayProof Proof, QueryStop Stop, WorldVoxelHit? Candidate = null, QueryStop EarlierGap = QueryStop.Complete);

internal readonly record struct BrickStep(
    GridPoint Brick, BrickKind Kind, RayInterval Interval, QueryStop Stop, int FineStart, int FineCount);

internal readonly record struct BrickRayCounters(
    int DirectoryProbes, int EmptyBricks, int ResidentBricks, int NonresidentBricks, int OccupancyLoads, int LocalSteps);

internal ref struct BrickRayTrace
{
    private readonly Span<BrickStep> _bricks;
    private readonly Span<VoxelVisit> _fine;

    public BrickRayTrace(Span<BrickStep> bricks, Span<VoxelVisit> fine)
    {
        Enabled = true;
        _bricks = bricks;
        _fine = fine;
    }

    public bool Enabled { get; }
    public bool Truncated { get; private set; }
    public BrickRayCounters Counters { get; private set; }
    public int BrickCount { get; private set; }
    public int FineCount { get; private set; }

    internal void Record(GridPoint brick, BrickKind kind, RayInterval interval, QueryStop stop,
        bool loaded, scoped ReadOnlySpan<VoxelVisit> fine)
    {
        var counts = Counters;
        Counters = new BrickRayCounters(
            counts.DirectoryProbes + 1, counts.EmptyBricks + (kind == BrickKind.Empty ? 1 : 0),
            counts.ResidentBricks + (kind == BrickKind.Resident ? 1 : 0),
            counts.NonresidentBricks + (kind == BrickKind.Nonresident ? 1 : 0),
            counts.OccupancyLoads + (loaded ? 1 : 0), counts.LocalSteps + fine.Length);

        if (BrickCount == _bricks.Length)
        {
            Truncated = true;
            return;
        }

        int copied = Math.Min(fine.Length, _fine.Length - FineCount);
        fine[..copied].CopyTo(_fine[FineCount..]);
        _bricks[BrickCount++] = new BrickStep(brick, kind, interval, stop, FineCount, copied);
        FineCount += copied;
        Truncated |= copied != fine.Length;
    }
}

internal static class BrickRayTraversal
{
    public static BrickRayResult Query(BrickGridSnapshot snapshot, VoxelRay ray, RayQuery query,
        int? maxInspectionDepth = null, int maxProbes = int.MaxValue, RayOptions options = RayOptions.Scalar)
    {
        BrickRayTrace trace = default;
        return Query(snapshot, ray, query, ref trace, maxInspectionDepth, maxProbes, options);
    }

    public static BrickRayResult Query(BrickGridSnapshot snapshot, VoxelRay ray, RayQuery query,
        ref BrickRayTrace trace, int? maxInspectionDepth = null, int maxProbes = int.MaxValue, RayOptions options = RayOptions.Scalar)
    {
        int depth = maxInspectionDepth ?? snapshot.Lattice.MaxDepth;
        snapshot.ValidateLimits(depth, maxProbes);
        ValidateRay(ray);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)query, (uint)RayQuery.Closest, nameof(query));

        GridBounds bounds = snapshot.Bounds;
        var origin = ray.Origin;
        var direction = ray.Direction;
        double enter = 0;
        double exit = ray.MaxParameter;
        if (snapshot.Memory.DirectoryEntries == 0 || exit == 0
            || !ClipAxis(bounds.Min.X, bounds.Max.X, origin.X, direction.X, ref enter, ref exit)
            || !ClipAxis(bounds.Min.Y, bounds.Max.Y, origin.Y, direction.Y, ref enter, ref exit)
            || !ClipAxis(bounds.Min.Z, bounds.Max.Z, origin.Z, direction.Z, ref enter, ref exit))
            return new BrickRayResult(RayProof.Miss, QueryStop.Complete);
        if (depth < snapshot.Lattice.MaxDepth - 2)
            return new BrickRayResult(RayProof.Unresolved, QueryStop.InspectionDepth);

        long x = InitialBrick(bounds.Min.X, bounds.Max.X, origin.X, direction.X, enter);
        long y = InitialBrick(bounds.Min.Y, bounds.Max.Y, origin.Y, direction.Y, enter);
        long z = InitialBrick(bounds.Min.Z, bounds.Max.Z, origin.Z, direction.Z, enter);
        var preparation = new RayPreparation(options, direction);
        bool prepared = (options & RayOptions.PreparedSigns) != 0;
        int sx = prepared ? preparation.Signs.X : Math.Sign(direction.X);
        int sy = prepared ? preparation.Signs.Y : Math.Sign(direction.Y);
        int sz = prepared ? preparation.Signs.Z : Math.Sign(direction.Z);
        double tx = BrickExit(x, sx, origin.X, direction.X);
        double ty = BrickExit(y, sy, origin.Y, direction.Y);
        double tz = BrickExit(z, sz, origin.Z, direction.Z);
        QueryStop unresolved = QueryStop.Complete;
        Span<VoxelVisit> local = trace.Enabled ? stackalloc VoxelVisit[BlockRayTraversal.MaxVisits] : default;

        while (enter < exit)
        {
            if (maxProbes-- == 0)
                return new BrickRayResult(RayProof.Unresolved, QueryStop.WorkBudget, EarlierGap: unresolved);

            double next = Math.Min(exit, Math.Min(tx, Math.Min(ty, tz)));
            var interval = new RayInterval(enter, next);
            var brick = new GridPoint(x, y, z);
            var entry = snapshot.FindBrick(brick);
            BrickKind kind = entry.Kind;
            QueryStop stop = QueryStop.Complete;
            WorldVoxelHit? candidate = null;
            bool loaded = false;
            int steps = 0;
            if (kind == BrickKind.Nonresident)
                stop = QueryStop.Nonresident;
            else if (kind == BrickKind.Resident)
            {
                if (depth < snapshot.Lattice.MaxDepth)
                    stop = QueryStop.InspectionDepth;
                else
                {
                    loaded = true;
                    var min = BrickCoordinates.MinCell(brick);
                    if (query == RayQuery.Any && entry.Block.IsFull && !trace.Enabled)
                        return new BrickRayResult(RayProof.Hit, QueryStop.Complete);
                    bool found = preparation.TerminalExperiment
                        ? BlockRayExperiment.Walk(entry.Block.Mask, ray, min, interval, in preparation, local, out var hit, out steps)
                        : BlockRayTraversal.Walk(entry.Block.Mask, ray, min, interval, local, out hit, out steps);
                    if (found)
                        candidate = new WorldVoxelHit(new GridPoint(min.X + hit.Cell.X, min.Y + hit.Cell.Y, min.Z + hit.Cell.Z), hit.Interval);
                }
            }

            if (trace.Enabled)
                trace.Record(brick, kind, interval, stop, loaded, local[..steps]);
            if (stop != QueryStop.Complete && unresolved == QueryStop.Complete)
                unresolved = stop;
            if (candidate.HasValue)
                return query == RayQuery.Any || unresolved == QueryStop.Complete
                    ? new BrickRayResult(RayProof.Hit, QueryStop.Complete, query == RayQuery.Closest ? candidate : null)
                    : new BrickRayResult(RayProof.Unresolved, unresolved, candidate);

            if (next == exit)
                break;

            if (tx == next)
            {
                x += sx;
                tx = BrickExit(x, sx, origin.X, direction.X);
            }
            if (ty == next)
            {
                y += sy;
                ty = BrickExit(y, sy, origin.Y, direction.Y);
            }
            if (tz == next)
            {
                z += sz;
                tz = BrickExit(z, sz, origin.Z, direction.Z);
            }
            enter = next;
        }

        return unresolved == QueryStop.Complete
            ? new BrickRayResult(RayProof.Miss, QueryStop.Complete)
            : new BrickRayResult(RayProof.Unresolved, unresolved);
    }

    private static bool ClipAxis(long min, long max, double origin, double direction, ref double enter, ref double exit)
    {
        if (direction == 0)
            return origin >= min && origin < max;

        double a = (min - origin) / direction;
        double b = (max - origin) / direction;
        enter = Math.Max(enter, Math.Min(a, b));
        exit = Math.Min(exit, Math.Max(a, b));
        return enter < exit;
    }

    private static long InitialBrick(long min, long max, double origin, double direction, double enter)
    {
        if (direction == 0)
            return CellRayStepper.Stationary(origin, 2);

        long minBrick = min >> 2;
        long lastBrick = (max >> 2) - 1;
        double atEntry = Math.FusedMultiplyAdd(direction, enter, origin);
        long brick = Math.Clamp((long)Math.Floor(atEntry * 0.25), minBrick, lastBrick);
        if (direction > 0)
        {
            while (brick > minBrick && ((brick << 2) - origin) / direction > enter)
                brick--;
            while (brick < lastBrick && (((brick + 1) << 2) - origin) / direction <= enter)
                brick++;
        }
        else if (direction < 0)
        {
            while (brick > minBrick && ((brick << 2) - origin) / direction <= enter)
                brick--;
            while (brick < lastBrick && (((brick + 1) << 2) - origin) / direction > enter)
                brick++;
        }

        return brick;
    }

    private static double BrickExit(long brick, int step, double origin, double direction) =>
        step == 0 ? double.PositiveInfinity : (((brick + (step > 0 ? 1 : 0)) << 2) - origin) / direction;

    internal static void ValidateRay(VoxelRay ray)
    {
        const double limit = DomainLattice.MaxFinestCoordinateExclusive;
        if (!(Math.Abs(ray.Origin.X) <= limit && Math.Abs(ray.Origin.Y) <= limit && Math.Abs(ray.Origin.Z) <= limit)
            || !double.IsFinite(ray.Direction.X) || !double.IsFinite(ray.Direction.Y) || !double.IsFinite(ray.Direction.Z)
            || ray.Direction == default || !double.IsFinite(ray.MaxParameter) || ray.MaxParameter < 0)
            throw new ArgumentOutOfRangeException(nameof(ray), "Use finest-grid domain units, finite parameters and a nonzero direction.");
    }
}
