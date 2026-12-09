namespace SpatialLab;

internal enum TreeStepKind { Root, Uniform, Node, Empty, EmptySpan, Terminal, Nonresident, Limited, Ascend }

internal readonly record struct TreeRayStep(
    TreeStepKind Kind, GridBounds Bounds, RayInterval Interval, int Depth, ulong Presence = 0, ulong Full = 0,
    int FineStart = 0, int FineCount = 0);

internal sealed class TreeRayTrace(int stepCapacity, int fineCapacity, bool expandUniformAny = true)
{
    public readonly TreeRayStep[] Steps = new TreeRayStep[stepCapacity];
    public readonly VoxelVisit[] Fine = new VoxelVisit[fineCapacity];
    public int Count;
    public int FineCount;
    public bool Truncated;
    public bool ExpandUniformAny { get; } = expandUniformAny;
    public int RootProbes, NodeVisits, MasksUsed, ChildTests, ChildIndices, Descents, Ascents, Terminals, TerminalLoads, LocalSteps, Deepest;
    public double EmptyParameter;

    public void Reset()
    {
        Count = FineCount = RootProbes = NodeVisits = MasksUsed = ChildTests = ChildIndices =
            Descents = Ascents = Terminals = TerminalLoads = LocalSteps = Deepest = 0;
        EmptyParameter = 0;
        Truncated = false;
    }

    public void Record(TreeRayStep step, ReadOnlySpan<VoxelVisit> fine = default)
    {
        Deepest = Math.Max(Deepest, step.Depth);
        LocalSteps += fine.Length;
        if (step.Kind is TreeStepKind.Empty or TreeStepKind.EmptySpan)
            EmptyParameter += step.Interval.Exit - step.Interval.Enter;
        if (Count == Steps.Length)
        {
            Truncated = true;
            return;
        }

        int copied = Math.Min(fine.Length, Fine.Length - FineCount);
        fine[..copied].CopyTo(Fine.AsSpan(FineCount));
        Steps[Count++] = step with { FineStart = FineCount, FineCount = copied };
        FineCount += copied;
        Truncated |= copied != fine.Length;
    }
}

internal static class TreeRayTraversal
{
    public static BrickRayResult Query(TreeSnapshot snapshot, VoxelRay ray, RayQuery query,
        int? maxInspectionDepth = null, int maxRegions = int.MaxValue, TreeRayTrace? trace = null)
    {
        int cap = maxInspectionDepth ?? snapshot.Lattice.MaxDepth;
        snapshot.ValidateLimits(cap, maxRegions);
        BrickRayTraversal.ValidateRay(ray);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)query, (uint)RayQuery.Closest, nameof(query));
        trace?.Reset();
        if (snapshot.Memory.Roots == 0 || !CellRayStepper.Clip(ray, snapshot.Bounds, out var range))
            return new BrickRayResult(RayProof.Miss, QueryStop.Complete);

        if (snapshot.PackedRoots is { } packed)
            return Query<FlatRootLookup<PackedTreeRoot>, PackedTreeRoot, PackedCursor, TreeNode>(snapshot, new(packed), ray, query, cap, maxRegions, trace, range);
        if (snapshot.SiblingRoots is { } siblings)
        {
            var lookup = new FlatRootLookup<SiblingTreeRoot>(siblings);
            return snapshot.Pages == TreePageMode.None
                ? Query<FlatRootLookup<SiblingTreeRoot>, SiblingTreeRoot, SiblingCursor, SiblingNode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range)
                : Query<FlatRootLookup<SiblingTreeRoot>, SiblingTreeRoot, PageCursor, PageBranch>(snapshot, lookup, ray, query, cap, maxRegions, trace, range);
        }
        if (snapshot.PartitionedSiblings is { } partitioned)
        {
            var lookup = new PartitionRootLookup<SiblingTreeRoot, SiblingCursor>(partitioned);
            return snapshot.Pages == TreePageMode.None
                ? Query<PartitionRootLookup<SiblingTreeRoot, SiblingCursor>, SiblingTreeRoot, SiblingCursor, SiblingNode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range)
                : Query<PartitionRootLookup<SiblingTreeRoot, SiblingCursor>, SiblingTreeRoot, PageCursor, PageBranch>(snapshot, lookup, ray, query, cap, maxRegions, trace, range);
        }
        return Query<PartitionRootLookup<PackedTreeRoot, PackedCursor>, PackedTreeRoot, PackedCursor, TreeNode>(
            snapshot, new(snapshot.PartitionedPacked!), ray, query, cap, maxRegions, trace, range);
    }

    private static BrickRayResult Query<TDirectory, TRoot, TCursor, TBranch>(TreeSnapshot snapshot, TDirectory roots,
        VoxelRay ray, RayQuery query, int cap, int maxRegions, TreeRayTrace? trace, RayInterval range)
        where TDirectory : struct, IRootLookup<TRoot>
        where TRoot : class, ITreeRoot<TCursor>
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        int shift = snapshot.Lattice.MaxDepth;
        long width = 1L << shift;
        var min = snapshot.Bounds.Min;
        var max = snapshot.Bounds.Max;
        var aligned = new GridBounds(
            new GridPoint((min.X >> shift) << shift, (min.Y >> shift) << shift, (min.Z >> shift) << shift),
            new GridPoint(((max.X - 1) >> shift << shift) + width, ((max.Y - 1) >> shift << shift) + width,
                ((max.Z - 1) >> shift << shift) + width));
        var stepper = new CellRayStepper(ray, aligned, shift, range);
        var state = new CastState(ray, query, cap, maxRegions, shift, snapshot.BrickDepth, snapshot.MaxStep, trace);
        while (stepper.MoveNext(out var key, out var interval))
        {
            if (!state.AllowWork())
                return state.Result;

            if (trace is not null)
                trace.RootProbes++;
            var origin = TreeCoordinates.RootMin(key, shift);
            var bounds = TreeCoordinates.Box(origin, width);
            if (!roots.TryGet(key, out var root))
            {
                trace?.Record(new TreeRayStep(TreeStepKind.Empty, bounds, interval, 0));
                continue;
            }

            trace?.Record(new TreeRayStep(TreeStepKind.Root, bounds, interval, 0));
            if (Visit<TCursor, TBranch>(root.Cursor, 0, origin, 0, root.Full, interval, ref state))
                return state.Result;
        }

        return state.Gap == QueryStop.Complete
            ? new BrickRayResult(RayProof.Miss, QueryStop.Complete)
            : new BrickRayResult(RayProof.Unresolved, state.Gap);
    }

    private static bool Visit<TCursor, TBranch>(TCursor cursor, int index, GridPoint min, int depth, bool full,
        RayInterval interval, ref CastState state)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        int shift = state.MaxDepth - depth;
        var bounds = TreeCoordinates.Box(min, 1L << shift);
        var trace = state.Trace;

        if (full && state.Query == RayQuery.Any && (trace is null || !trace.ExpandUniformAny || state.Cap < state.MaxDepth))
        {
            trace?.Record(new TreeRayStep(TreeStepKind.Uniform, bounds, interval, depth));
            state.Result = new BrickRayResult(RayProof.Hit, QueryStop.Complete);
            return true;
        }

        if (depth == state.BrickDepth)
            return Terminal(cursor.Terminal(index), min, bounds, depth, interval, ref state);

        int next = depth + Math.Min(state.MaxStep, state.BrickDepth - depth);
        if (next > state.Cap)
        {
            trace?.Record(new TreeRayStep(TreeStepKind.Limited, bounds, interval, depth));
            state.AddGap(QueryStop.InspectionDepth);
            return false;
        }

        var node = cursor.Branch(index);
        if (trace is not null)
        {
            trace.NodeVisits++;
            trace.MasksUsed++;
            trace.Record(new TreeRayStep(TreeStepKind.Node, bounds, interval, depth, node.Presence, node.Full));
        }

        int childShift = state.MaxDepth - next;
        if ((node.Presence & (node.Presence - 1)) == 0)
            return VisitOnlyChild(cursor, bounds, node, depth, next, childShift, interval, ref state);

        int levelStep = next - depth;
        var children = new CellRayStepper(state.Ray, bounds, childShift, interval);
        while (children.MoveNext(out var key, out var childInterval))
        {
            if (!state.AllowWork())
                return true;

            int mask = (1 << levelStep) - 1;
            int morton = TreeCoordinates.Morton((int)key.X & mask, (int)key.Y & mask, (int)key.Z & mask);
            ulong bit = 1UL << morton;
            var childMin = TreeCoordinates.RootMin(key, childShift);
            if (trace is not null)
            {
                trace.ChildTests++;
                trace.Deepest = Math.Max(trace.Deepest, next);
            }
            if ((node.Presence & bit) == 0)
            {
                trace?.Record(new TreeRayStep(TreeStepKind.Empty, TreeCoordinates.Box(childMin, 1L << childShift), childInterval, next));
                continue;
            }

            var child = cursor.Child(node, TreeReadStorage.Rank(node.Presence, bit), out int childIndex);
            if (trace is not null)
            {
                trace.ChildIndices++;
                trace.Descents++;
            }
            if (Visit<TCursor, TBranch>(child, childIndex, childMin, next, (node.Full & bit) != 0, childInterval, ref state))
                return true;
            if (trace is not null)
            {
                trace.Ascents++;
                trace.Record(new TreeRayStep(TreeStepKind.Ascend, bounds, childInterval, depth));
            }
        }
        return false;
    }

    private static bool VisitOnlyChild<TCursor, TBranch>(TCursor cursor, GridBounds parent, TBranch node, int depth, int next,
        int childShift, RayInterval interval, ref CastState state)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        if (!state.AllowWork())
            return true;

        var trace = state.Trace;
        if (trace is not null)
        {
            trace.ChildTests++;
            trace.Deepest = Math.Max(trace.Deepest, next);
        }
        int key = System.Numerics.BitOperations.TrailingZeroCount(node.Presence);
        var min = TreeCoordinates.ChildMin(parent.Min, key, childShift);
        var box = TreeCoordinates.Box(min, 1L << childShift);
        var ray = state.Ray;
        double enter = interval.Enter, exit = interval.Exit;
        if (!CellRayStepper.ClipAxis(box.Min.X, box.Max.X, ray.Origin.X, ray.Direction.X, ref enter, ref exit)
            || !CellRayStepper.ClipAxis(box.Min.Y, box.Max.Y, ray.Origin.Y, ray.Direction.Y, ref enter, ref exit)
            || !CellRayStepper.ClipAxis(box.Min.Z, box.Max.Z, ray.Origin.Z, ray.Direction.Z, ref enter, ref exit))
        {
            trace?.Record(new TreeRayStep(TreeStepKind.EmptySpan, parent, interval, next));
            return false;
        }

        if (trace is not null)
        {
            trace.ChildIndices++;
            trace.Descents++;
            if (enter > interval.Enter)
                trace.Record(new TreeRayStep(TreeStepKind.EmptySpan, parent, new RayInterval(interval.Enter, enter), next));
        }

        var span = new RayInterval(enter, exit);
        var child = cursor.Child(node, 0, out int index);
        if (Visit<TCursor, TBranch>(child, index, min, next, node.Full != 0, span, ref state))
            return true;

        if (trace is not null)
        {
            trace.Ascents++;
            trace.Record(new TreeRayStep(TreeStepKind.Ascend, parent, span, depth));
            if (exit < interval.Exit)
                trace.Record(new TreeRayStep(TreeStepKind.EmptySpan, parent, new RayInterval(exit, interval.Exit), next));
        }
        return false;
    }

    private static bool Terminal(BrickEntry entry, GridPoint min, GridBounds bounds, int depth,
        RayInterval interval, ref CastState state)
    {
        var trace = state.Trace;
        if (trace is not null)
            trace.Terminals++;
        if (entry.Nonresident)
        {
            trace?.Record(new TreeRayStep(TreeStepKind.Nonresident, bounds, interval, depth));
            state.AddGap(QueryStop.Nonresident);
            return false;
        }
        if (state.Cap < state.MaxDepth)
        {
            trace?.Record(new TreeRayStep(TreeStepKind.Limited, bounds, interval, depth));
            state.AddGap(QueryStop.InspectionDepth);
            return false;
        }

        Span<VoxelVisit> fine = trace is null ? default : stackalloc VoxelVisit[BlockRayTraversal.MaxVisits];
        bool found = BlockRayTraversal.Walk(entry.Block.Mask, state.Ray, min, interval, fine, out var hit, out int steps);
        if (trace is not null)
        {
            trace.MasksUsed++;
            trace.TerminalLoads++;
            trace.Record(new TreeRayStep(TreeStepKind.Terminal, bounds, interval, state.MaxDepth, entry.Block.Mask), fine[..steps]);
        }
        if (!found)
            return false;

        if (state.Query == RayQuery.Any)
            state.Result = new BrickRayResult(RayProof.Hit, QueryStop.Complete);
        else
        {
            var candidate = new WorldVoxelHit(new GridPoint(min.X + hit.Cell.X, min.Y + hit.Cell.Y, min.Z + hit.Cell.Z), hit.Interval);
            state.Result = state.Gap == QueryStop.Complete ? new BrickRayResult(RayProof.Hit, QueryStop.Complete, candidate)
                : new BrickRayResult(RayProof.Unresolved, state.Gap, candidate);
        }
        return true;
    }

    private struct CastState(VoxelRay ray, RayQuery query, int cap, int remaining, int maxDepth,
        int brickDepth, int maxStep, TreeRayTrace? trace)
    {
        private int _remaining = remaining;
        public readonly VoxelRay Ray = ray;
        public readonly RayQuery Query = query;
        public readonly int Cap = cap, MaxDepth = maxDepth, BrickDepth = brickDepth, MaxStep = maxStep;
        public readonly TreeRayTrace? Trace = trace;
        public QueryStop Gap;
        public BrickRayResult Result;

        public bool AllowWork()
        {
            if (_remaining-- > 0)
                return true;

            Result = new BrickRayResult(RayProof.Unresolved, QueryStop.WorkBudget, EarlierGap: Gap);
            return false;
        }

        public void AddGap(QueryStop stop)
        {
            if (Gap == QueryStop.Complete)
                Gap = stop;
        }
    }
}
