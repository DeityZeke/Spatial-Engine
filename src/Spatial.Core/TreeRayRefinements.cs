using System.Runtime.CompilerServices;

namespace SpatialLab;

internal static partial class TreeRayTraversal
{
    private static bool EligibleFullRay(VoxelRay ray, int axis)
    {
        double direction = axis switch { 0 => ray.Direction.X, 1 => ray.Direction.Y, 2 => ray.Direction.Z, _ => 0 };
        double origin = axis switch { 0 => ray.Origin.X, 1 => ray.Origin.Y, 2 => ray.Origin.Z, _ => 0 };
        // Adjacent planes stay distinct over this moving range. Half-integer stationary coordinates
        // have exact ownership in both global coordinates and the ordinary terminal's local subtraction.
        return Math.Abs(direction) == 1 && Math.Abs(origin) <= 1L << 50
            && (axis == 0 || HalfInteger(ray.Origin.X)) && (axis == 1 || HalfInteger(ray.Origin.Y))
            && (axis == 2 || HalfInteger(ray.Origin.Z));
    }

    private static bool HalfInteger(double value) => Math.Truncate(value * 2) == value * 2;

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool TryFullClosest<TMode>(GridBounds bounds, int depth, RayInterval interval, ref CastState<TMode> state)
        where TMode : struct, ITreeRayMode
    {
        int layers = (state.BrickDepth - depth + state.MaxStep - 1) / state.MaxStep;
        if (interval.Enter >= interval.Exit || !state.CanCharge(layers))
            return false;

        // Each first intersected child contributes one logical charge. Evaluate the first fine
        // cell directly using the same global planes and original parameter interval.
        var ray = state.Ray;
        double exit = interval.Exit;
        var cell = new GridPoint(
            FirstFullAxis(bounds.Min.X, bounds.Max.X, ray.Origin.X, ray.Direction.X, interval.Enter, ref exit),
            FirstFullAxis(bounds.Min.Y, bounds.Max.Y, ray.Origin.Y, ray.Direction.Y, interval.Enter, ref exit),
            FirstFullAxis(bounds.Min.Z, bounds.Max.Z, ray.Origin.Z, ray.Direction.Z, interval.Enter, ref exit));
        if (interval.Enter >= exit)
            return false;

        state.Charge(layers);
        if (state.Trace is { } trace)
            RecordFull(trace, cell, new(interval.Enter, exit), state.MaxDepth, layers);
        var candidate = new WorldVoxelHit(cell, new(interval.Enter, exit));
        state.Result = new BrickRayResult(state.Gap == QueryStop.Complete ? RayProof.Hit : RayProof.Unresolved, state.Gap, candidate);
        return true;
    }

    private static long FirstFullAxis(long min, long max, double origin, double direction, double enter, ref double exit)
    {
        if (direction == 0)
            return (long)Math.Floor(origin);
        long cell = CellRayStepper.Initial(min, max, origin, direction, 0, enter);
        exit = Math.Min(exit, (cell + (direction > 0 ? 1 : 0) - origin) / direction);
        return cell;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RecordFull(TreeRayTrace trace, GridPoint cell, RayInterval hit, int depth, int layers)
    {
        trace.AnalyticalFullRegions++;
        trace.ChildTests += layers;
        Span<VoxelVisit> fine = stackalloc VoxelVisit[1] { new(default, hit, true) };
        trace.Record(new TreeRayStep(TreeStepKind.AnalyticalFull, TreeCoordinates.Box(cell, 1), hit, depth), fine);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RecordHandoff(TreeRayTrace trace, GridPoint min, int shift, RayInterval interval, int depth)
    {
        trace.SubtreeHandoffs++;
        trace.Record(new TreeRayStep(TreeStepKind.ReaderHandoff, TreeCoordinates.Box(min, 1L << shift), interval, depth));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RecordRegion(TreeRayTrace trace, TreeStepKind kind, GridBounds bounds, RayInterval interval, int depth) =>
        trace.Record(new TreeRayStep(kind, bounds, interval, depth));

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void RecordBranch(TreeRayTrace trace, GridBounds bounds, RayInterval interval, int depth, ulong presence, ulong full) =>
        trace.Record(new TreeRayStep(TreeStepKind.Node, bounds, interval, depth, presence, full));
}
