namespace SpatialLab;

internal static partial class TreeRayTraversal
{
    private static bool VisitRootIndex<TDirectory, TRoot, TCursor, TBranch, TMode>(ReadOnlySpan<RootIndexNode> nodes,
        int index, TDirectory roots, ref RootLine line, ref CastState<TMode> state)
        where TDirectory : struct, IRootLookup<TRoot>
        where TRoot : class, ITreeRoot<TCursor>
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        where TMode : struct, ITreeRayMode
    {
        ref readonly var node = ref nodes[index];
        var trace = state.Trace;
        if (trace is not null)
            trace.IndexVisits++;

        double enter = line.Range.Enter, exit = line.Range.Exit;
        var min = node.Bounds.Min;
        var max = node.Bounds.Max;
        var ray = state.Ray;
        if (!CellRayStepper.ClipAxis(min.X, max.X, ray.Origin.X, ray.Direction.X, ref enter, ref exit)
            || !CellRayStepper.ClipAxis(min.Y, max.Y, ray.Origin.Y, ray.Direction.Y, ref enter, ref exit)
            || !CellRayStepper.ClipAxis(min.Z, max.Z, ray.Origin.Z, ray.Direction.Z, ref enter, ref exit))
        {
            trace?.Record(new TreeRayStep(TreeStepKind.RootIndexRejected, node.Bounds, default, 0));
            return false;
        }

        var interval = new RayInterval(enter, exit);
        if (node.Leaf)
        {
            if (trace is not null)
            {
                trace.IndexCandidates++;
                trace.Record(new TreeRayStep(TreeStepKind.RootIndexCandidate, node.Bounds, interval, 0));
            }
            var key = RootAcceleration.Key(min, state.MaxDepth);
            long coordinate = RootAcceleration.Component(key, line.Axis);
            if (SkipRoots(coordinate, ref line, ref state))
                return true;
            line.Next = coordinate + line.Step;
            return ProbeRoot<TDirectory, TRoot, TCursor, TBranch, TMode>(roots, key, interval, ref state);
        }

        trace?.Record(new TreeRayStep(TreeStepKind.RootIndexNode, node.Bounds, interval, 0));
        int first = index + 1, second = node.Right;
        // Subtree envelopes are separated on the split axis, even when many roots have the same coordinate.
        if (node.SplitAxis == line.Axis && line.Step < 0)
            (first, second) = (second, first);
        return VisitRootIndex<TDirectory, TRoot, TCursor, TBranch, TMode>(nodes, first, roots, ref line, ref state)
            || VisitRootIndex<TDirectory, TRoot, TCursor, TBranch, TMode>(nodes, second, roots, ref line, ref state);
    }

    private static bool SkipRoots<TMode>(long until, ref RootLine line, ref CastState<TMode> state) where TMode : struct, ITreeRayMode
    {
        long count = (until - line.Next) * line.Step;
        if (count == 0)
            return false;

        int charged = (int)Math.Min(count, state.Remaining);
        state.Charge(charged);
        if (state.Trace is { } trace && charged != 0)
        {
            long stop = line.Next + charged * (long)line.Step;
            double from = Math.Max(line.Range.Enter, line.Entry(line.Next));
            double to = Math.Min(line.Range.Exit, line.Entry(stop));
            var interval = new RayInterval(from, to);
            var bounds = BrickCoordinates.Union(line.Box(line.Next), line.Box(stop - line.Step));
            trace.RootTests += charged;
            trace.SkippedRoots += charged;
            trace.SkippedParameter += to - from;
            trace.Record(new TreeRayStep(TreeStepKind.RootSkip, bounds, interval, 0));
        }
        line.Next = until;
        return count > charged && !state.AllowWork();
    }

    private struct RootLine(int axis, int step, int shift, double origin, double direction,
        GridPoint anchor, RayInterval range, long first, long end)
    {
        private const int MinimumRootWidths = 4;
        public readonly int Axis = axis, Step = step;
        public readonly RayInterval Range = range;
        public readonly long AfterLast = end;
        public long Next = first;

        public double Entry(long key) => ((((Step < 0 ? key + 1 : key) << shift)) - origin) / direction;

        public GridBounds Box(long key)
        {
            long along = key << shift;
            var min = Axis == 0 ? anchor with { X = along } : Axis == 1 ? anchor with { Y = along } : anchor with { Z = along };
            return TreeCoordinates.Box(min, 1L << shift);
        }

        public static bool TryCreate(VoxelRay ray, GridBounds aligned, int shift, RayInterval range, out RootLine line)
        {
            line = default;
            var d = ray.Direction;
            int axis = d.X != 0 ? 0 : d.Y != 0 ? 1 : 2;
            if ((axis == 0 && (d.Y != 0 || d.Z != 0)) || (axis == 1 && d.Z != 0))
                return false;

            double direction = RootAcceleration.Component(d, axis);
            if ((range.Exit - range.Enter) * Math.Abs(direction) < ((long)MinimumRootWidths << shift))
                return false;

            double origin = RootAcceleration.Component(ray.Origin, axis);
            long min = RootAcceleration.Component(aligned.Min, axis), max = RootAcceleration.Component(aligned.Max, axis);
            int step = Math.Sign(direction);
            long first = CellRayStepper.Initial(min, max, origin, direction, shift, range.Enter);
            long last = CellRayStepper.Initial(min, max, origin, direction, shift, range.Exit);
            long lastBoundary = (step < 0 ? last + 1 : last) << shift;
            if ((lastBoundary - origin) / direction == range.Exit)
                last -= step; // The next nominal root owns the boundary, but the query interval excludes its exit.

            long width = 1L << shift;
            var anchor = new GridPoint((long)Math.Floor(ray.Origin.X / width) << shift,
                (long)Math.Floor(ray.Origin.Y / width) << shift, (long)Math.Floor(ray.Origin.Z / width) << shift);
            line = new RootLine(axis, step, shift, origin, direction, anchor, range, first, last + step);
            return true;
        }
    }
}
