using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum TreeStepKind { Root, Uniform, Node, Empty, EmptySpan, Terminal, Nonresident, Limited, Ascend, Path,
    RootIndexNode, RootIndexRejected, RootIndexCandidate, RootSkip, ReaderHandoff, AnalyticalFull }

internal readonly record struct TreeRayStep(
    TreeStepKind Kind, GridBounds Bounds, RayInterval Interval, int Depth, ulong Presence = 0, ulong Full = 0,
    int FineStart = 0, int FineCount = 0, int EndpointDepth = 0);

internal sealed class TreeRayTrace(int stepCapacity, int fineCapacity, bool expandUniformAny = true, bool measureRootLookup = false,
    BlockStudy? terminalStudy = null)
{
    public readonly TreeRayStep[] Steps = new TreeRayStep[stepCapacity];
    public readonly VoxelVisit[] Fine = new VoxelVisit[fineCapacity];
    public int Count;
    public int FineCount;
    public bool Truncated;
    public bool ExpandUniformAny { get; } = expandUniformAny;
    public int RootProbes, NodeVisits, MasksUsed, ChildTests, ChildIndices, Descents, Ascents, Terminals, TerminalLoads, LocalSteps, Deepest;
    public int Paths, LogicalPathSteps, ClipTests;
    public int PrefixMisses, ReplayedPathSteps, PathEndpoints;
    public int AwarePageRoots, OrdinaryPageRoots, AwarePageVisits, OrdinaryPageVisits, SubtreeHandoffs, HandoffChecks;
    public int NativeChildResolutions, NativeMixedReferences, NativePackedTerminals;
    public int AnalyticalFullRegions, HierarchyAxisStarts;
    public int RootTests, MissingRoots, IndexVisits, IndexCandidates, SkippedRoots;
    public long RootLookupTicks;
    public BlockStudy? TerminalStudy { get; } = terminalStudy;
    public bool UsedRootIndex;
    public double SkippedParameter;
    public double EmptyParameter;

    public void Reset()
    {
        Count = FineCount = RootProbes = NodeVisits = MasksUsed = ChildTests = ChildIndices =
            Descents = Ascents = Terminals = TerminalLoads = LocalSteps = Deepest = 0;
        Paths = LogicalPathSteps = ClipTests = 0;
        PrefixMisses = ReplayedPathSteps = PathEndpoints = 0;
        AwarePageRoots = OrdinaryPageRoots = AwarePageVisits = OrdinaryPageVisits = SubtreeHandoffs = HandoffChecks = 0;
        NativeChildResolutions = NativeMixedReferences = NativePackedTerminals = 0;
        AnalyticalFullRegions = HierarchyAxisStarts = 0;
        RootTests = MissingRoots = IndexVisits = IndexCandidates = SkippedRoots = 0;
        RootLookupTicks = 0;
        TerminalStudy?.Reset();
        UsedRootIndex = false;
        SkippedParameter = 0;
        EmptyParameter = 0;
        Truncated = false;
    }

    public void Record(TreeRayStep step, ReadOnlySpan<VoxelVisit> fine = default)
    {
        Deepest = Math.Max(Deepest, step.Depth);
        LocalSteps += fine.Length;
        if (step.Kind is TreeStepKind.Empty or TreeStepKind.EmptySpan or TreeStepKind.RootSkip)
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

    public long LookupStart() => measureRootLookup ? Stopwatch.GetTimestamp() : 0;
    public void EndLookup(long start) { if (measureRootLookup) RootLookupTicks += Stopwatch.GetTimestamp() - start; }
}

internal static partial class TreeRayTraversal
{
    public static BrickRayResult Query(TreeSnapshot snapshot, VoxelRay ray, RayQuery query,
        int? maxInspectionDepth = null, int maxRegions = int.MaxValue, TreeRayTrace? trace = null, RayOptions options = RayOptions.Scalar)
    {
        int cap = maxInspectionDepth ?? snapshot.Lattice.MaxDepth;
        snapshot.ValidateLimits(cap, maxRegions);
        BrickRayTraversal.ValidateRay(ray);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)query, (uint)RayQuery.Closest, nameof(query));
        trace?.Reset();
        if (snapshot.Memory.Roots == 0 || !CellRayStepper.Clip(ray, snapshot.Bounds, out var range))
            return new BrickRayResult(RayProof.Miss, QueryStop.Complete);

        return options == RayOptions.Scalar
            ? QueryLayout(snapshot, ray, query, cap, maxRegions, trace, range, default(ScalarTreeRay))
            : QueryLayout(snapshot, ray, query, cap, maxRegions, trace, range, new OptionalTreeRay(RayPreparation.ForTree(options, ray.Direction)));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static BrickRayResult QueryLayout<TMode>(TreeSnapshot snapshot, VoxelRay ray, RayQuery query, int cap,
        int maxRegions, TreeRayTrace? trace, RayInterval range, TMode mode) where TMode : struct, ITreeRayMode
    {
        if (snapshot.PackedRoots is { } packed)
            return Query<FlatRootLookup<PackedTreeRoot>, PackedTreeRoot, PackedCursor, TreeNode, TMode>(snapshot, new(packed), ray, query, cap, maxRegions, trace, range, mode);
        if (snapshot.SiblingRoots is { } siblings)
        {
            var lookup = new FlatRootLookup<SiblingTreeRoot>(siblings);
            if (snapshot.Compress)
                return Query<FlatRootLookup<SiblingTreeRoot>, SiblingTreeRoot, PathCursor, SiblingNode, TMode>(
                    snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode);
            return snapshot.Pages == TreePageMode.None
                ? Query<FlatRootLookup<SiblingTreeRoot>, SiblingTreeRoot, SiblingCursor, SiblingNode, TMode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode)
                : QueryPageLayout(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode);
        }
        if (snapshot.PartitionedSiblings is { } partitioned)
        {
            var lookup = new PartitionRootLookup<SiblingTreeRoot, SiblingCursor>(partitioned);
            if (snapshot.Compress)
                return Query<PartitionRootLookup<SiblingTreeRoot, SiblingCursor>, SiblingTreeRoot, PathCursor, SiblingNode, TMode>(
                    snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode);
            return snapshot.Pages == TreePageMode.None
                ? Query<PartitionRootLookup<SiblingTreeRoot, SiblingCursor>, SiblingTreeRoot, SiblingCursor, SiblingNode, TMode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode)
                : QueryPageLayout(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode);
        }
        return Query<PartitionRootLookup<PackedTreeRoot, PackedCursor>, PackedTreeRoot, PackedCursor, TreeNode, TMode>(
            snapshot, new(snapshot.PartitionedPacked!), ray, query, cap, maxRegions, trace, range, mode);
    }

    // Only the existing opt-in page edge reaches this dispatcher.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static BrickRayResult QueryPageLayout<TDirectory, TMode>(TreeSnapshot snapshot, TDirectory lookup,
        VoxelRay ray, RayQuery query, int cap, int maxRegions, TreeRayTrace? trace, RayInterval range, TMode mode)
        where TDirectory : struct, IRootLookup<SiblingTreeRoot>
        where TMode : struct, ITreeRayMode =>
        snapshot.Pages == TreePageMode.UpperCompressedPages
            ? QueryUpperPages(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode)
            : ParentColumnWriter.UsesPaths(snapshot.Pages)
                ? Query<TDirectory, SiblingTreeRoot, ColumnPathCursor, SiblingNode, TMode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode)
                : ParentColumnWriter.UsesFieldTraversal(snapshot.Pages)
                    ? Query<TDirectory, SiblingTreeRoot, ParentFieldCursor, ParentFieldBranch, TMode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode)
                    : ParentColumnWriter.Enabled(snapshot.Pages)
                        ? Query<TDirectory, SiblingTreeRoot, ParentColumnCursor, SiblingNode, TMode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode)
                        : Query<TDirectory, SiblingTreeRoot, PageCursor, PageBranch, TMode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode);

    private static BrickRayResult QueryUpperPages<TDirectory, TMode>(TreeSnapshot snapshot, TDirectory lookup,
        VoxelRay ray, RayQuery query, int cap, int maxRegions, TreeRayTrace? trace, RayInterval range, TMode mode)
        where TDirectory : struct, IRootLookup<SiblingTreeRoot>
        where TMode : struct, ITreeRayMode => snapshot.Awareness switch
    {
        CompressionAwareness.Handoff => Query<TDirectory, SiblingTreeRoot, TrackedPageCursor<PageHandoff>, SiblingNode, TMode>(
            snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode),
        CompressionAwareness.Track => Query<TDirectory, SiblingTreeRoot, TrackedPageCursor<TrackPageGroups>, SiblingNode, TMode>(
            snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode),
        _ => Query<TDirectory, SiblingTreeRoot, UpperPageCursor, SiblingNode, TMode>(snapshot, lookup, ray, query, cap, maxRegions, trace, range, mode)
    };

    private static BrickRayResult Query<TDirectory, TRoot, TCursor, TBranch, TMode>(TreeSnapshot snapshot, TDirectory roots,
        VoxelRay ray, RayQuery query, int cap, int maxRegions, TreeRayTrace? trace, RayInterval range, TMode mode)
        where TDirectory : struct, IRootLookup<TRoot>
        where TRoot : class, ITreeRoot<TCursor>
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        where TMode : struct, ITreeRayMode
    {
        int shift = snapshot.Lattice.MaxDepth;
        long width = 1L << shift;
        var min = snapshot.Bounds.Min;
        var max = snapshot.Bounds.Max;
        var aligned = new GridBounds(
            new GridPoint((min.X >> shift) << shift, (min.Y >> shift) << shift, (min.Z >> shift) << shift),
            new GridPoint(((max.X - 1) >> shift << shift) + width, ((max.Y - 1) >> shift << shift) + width,
                ((max.Z - 1) >> shift << shift) + width));
        var state = new CastState<TMode>(ray, query, cap, maxRegions, shift, snapshot.BrickDepth, snapshot.MaxStep, trace, mode);
        if (snapshot.Accelerator is { } index && RootLine.TryCreate(ray, aligned, shift, range, out var line))
        {
            if (trace is not null)
                trace.UsedRootIndex = true;
            if (VisitRootIndex<TDirectory, TRoot, TCursor, TBranch, TMode>(index.Nodes, 0, roots, ref line, ref state)
                || SkipRoots(line.AfterLast, ref line, ref state))
                return state.Result;
            return Finish(state.Gap);
        }

        var stepper = TMode.Experimental ? mode.Prepared.TreeStepper(ray, aligned, shift, range)
            : new CellRayStepper(ray, aligned, shift, range);
        while (stepper.MoveNext(out var key, out var interval))
        {
            if (!state.AllowWork())
                return state.Result;

            long start = 0;
            if (trace is not null)
            {
                trace.RootProbes++;
                trace.RootTests++;
                start = trace.LookupStart();
            }
            var origin = TreeCoordinates.RootMin(key, shift);
            var bounds = TreeCoordinates.Box(origin, width);
            bool present = roots.TryGet(key, out var root);
            trace?.EndLookup(start);
            if (!present)
            {
                if (trace is not null)
                {
                    trace.MissingRoots++;
                    trace.Record(new TreeRayStep(TreeStepKind.Empty, bounds, interval, 0));
                }
                continue;
            }

            trace?.Record(new TreeRayStep(TreeStepKind.Root, bounds, interval, 0));
            if (VisitRoot<TRoot, TCursor, TBranch, TMode>(root, origin, interval, ref state))
                return state.Result;
        }

        return Finish(state.Gap);
    }

    private static BrickRayResult Finish(QueryStop gap) => gap == QueryStop.Complete
            ? new BrickRayResult(RayProof.Miss, QueryStop.Complete)
            : new BrickRayResult(RayProof.Unresolved, gap);

    private static bool ProbeRoot<TDirectory, TRoot, TCursor, TBranch, TMode>(TDirectory roots, GridPoint key,
        RayInterval interval, ref CastState<TMode> state)
        where TDirectory : struct, IRootLookup<TRoot>
        where TRoot : class, ITreeRoot<TCursor>
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        where TMode : struct, ITreeRayMode
    {
        if (!state.AllowWork())
            return true;
        var trace = state.Trace;
        long start = 0;
        if (trace is not null)
        {
            trace.RootTests++;
            trace.RootProbes++;
            start = trace.LookupStart();
        }
        bool found = roots.TryGet(key, out var root);
        trace?.EndLookup(start);
        var origin = TreeCoordinates.RootMin(key, state.MaxDepth);
        var bounds = TreeCoordinates.Box(origin, 1L << state.MaxDepth);
        if (!found)
        {
            if (trace is not null)
            {
                trace.MissingRoots++;
                trace.Record(new TreeRayStep(TreeStepKind.Empty, bounds, interval, 0));
            }
            return false;
        }
        trace?.Record(new TreeRayStep(TreeStepKind.Root, bounds, interval, 0));
        return VisitRoot<TRoot, TCursor, TBranch, TMode>(root, origin, interval, ref state);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool VisitRoot<TRoot, TCursor, TBranch, TMode>(TRoot root, GridPoint min, RayInterval interval, ref CastState<TMode> state)
        where TRoot : class, ITreeRoot<TCursor>
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        where TMode : struct, ITreeRayMode
    {
        var cursor = root.Cursor;
        if (TCursor.HasPageSeam)
        {
            if (!root.HasCompressedPaths)
            {
                if (state.Trace is { } ordinary)
                    ordinary.OrdinaryPageRoots++;
                return Visit<PageCursor, PageBranch, TMode>(cursor.AsPageCursor(), 0, min, 0, root.Full, interval, ref state);
            }
            if (state.Trace is { } mixed)
                mixed.AwarePageRoots++;
        }
        else if (typeof(TCursor) == typeof(PageCursor) && state.Trace is { } pages)
            pages.OrdinaryPageRoots++;
        return Visit<TCursor, TBranch, TMode>(cursor, 0, min, 0, root.Full, interval, ref state);
    }

    private static bool Visit<TCursor, TBranch, TMode>(TCursor cursor, int index, GridPoint min, int depth, bool full,
        RayInterval interval, ref CastState<TMode> state)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        where TMode : struct, ITreeRayMode
    {
        if (TCursor.HasSubtreeHandoff)
        {
            if (state.Trace is { } diagnostic)
                diagnostic.HandoffChecks++;
            if (cursor.HasOrdinaryPageBacking)
            {
                if (state.Trace is { } handoff && state.BrickDepth - depth > UpperPageWriter.PageSpan)
                    RecordHandoff(handoff, min, state.MaxDepth - depth, interval, depth);
                return Visit<PageCursor, PageBranch, TMode>(cursor.AsPageCursor(), index, min, depth, full, interval, ref state);
            }
        }
        else if (TCursor.HasPageSeam && state.BrickDepth - depth <= UpperPageWriter.PageSpan)
            return Visit<PageCursor, PageBranch, TMode>(cursor.AsPageCursor(), index, min, depth, full, interval, ref state);
        int shift = state.MaxDepth - depth;
        var bounds = TreeCoordinates.Box(min, 1L << shift);
        var trace = state.Trace;

        if (full && state.Query == RayQuery.Any && (trace is null || !trace.ExpandUniformAny || state.Cap < state.MaxDepth))
        {
            if (trace is not null)
                RecordRegion(trace, TreeStepKind.Uniform, bounds, interval, depth);
            state.Result = new BrickRayResult(RayProof.Hit, QueryStop.Complete);
            return true;
        }

        if (TMode.Experimental && full && state.CanResolveFull && TryFullClosest(bounds, depth, interval, ref state))
            return true;

        if (depth == state.BrickDepth)
            return Terminal(cursor.Terminal(index), min, bounds, depth, interval, ref state);

        int next = depth + Math.Min(state.MaxStep, state.BrickDepth - depth);
        if (next > state.Cap)
        {
            if (trace is not null)
                RecordRegion(trace, TreeStepKind.Limited, bounds, interval, depth);
            state.AddGap(QueryStop.InspectionDepth);
            return false;
        }

        if (TCursor.HasPaths && cursor.TryPath(index, out var prefix, out var endpoint))
            return VisitPath<TCursor, TBranch, TMode>(endpoint, prefix, bounds, depth, interval, ref state);
        var node = cursor.Branch(index);
        if (trace is not null)
        {
            trace.NodeVisits++;
            trace.MasksUsed++;
            if (TCursor.HasPageSeam)
                trace.AwarePageVisits++;
            else if (typeof(TCursor) == typeof(PageCursor))
                trace.OrdinaryPageVisits++;
            RecordBranch(trace, bounds, interval, depth, node.Presence, node.Full);
        }

        int childShift = state.MaxDepth - next;
        if ((node.Presence & (node.Presence - 1)) == 0)
            return VisitOnlyChild(cursor, bounds, node, depth, next, childShift, interval, ref state);

        int levelStep = next - depth;
        var children = TMode.Experimental ? state.Mode.Prepared.TreeStepper(state.Ray, bounds, childShift, interval)
            : new CellRayStepper(state.Ray, bounds, childShift, interval);
        if (trace is not null && TMode.Experimental && state.Mode.Prepared.UsesHierarchyAxis)
            trace.HierarchyAxisStarts++;
        bool table = TMode.Experimental && (state.Mode.Prepared.Options & RayOptions.ChildTables) != 0;
        while (children.MoveNext(out var key, out var childInterval))
        {
            if (!state.AllowWork())
                return true;

            int mask = (1 << levelStep) - 1;
            int x = (int)key.X & mask, y = (int)key.Y & mask, z = (int)key.Z & mask;
            int morton = table ? RayChildTables.Key(x, y, z) : TreeCoordinates.Morton(x, y, z);
            ulong bit = 1UL << morton;
            var childMin = TreeCoordinates.RootMin(key, childShift);
            if (trace is not null)
            {
                trace.ChildTests++;
                trace.Deepest = Math.Max(trace.Deepest, next);
            }
            if ((node.Presence & bit) == 0)
            {
                if (trace is not null)
                    RecordRegion(trace, TreeStepKind.Empty, TreeCoordinates.Box(childMin, 1L << childShift), childInterval, next);
                continue;
            }

            var child = cursor.Child(node, TreeReadStorage.Rank(node.Presence, bit), out int childIndex);
            if (trace is not null)
            {
                trace.ChildIndices++;
                trace.Descents++;
            }
            bool childFull = (!TCursor.UsesDirectFields || state.Query == RayQuery.Any || (TMode.Experimental && state.CanResolveFull))
                && (node.Full & bit) != 0;
            if (Visit<TCursor, TBranch, TMode>(child, childIndex, childMin, next, childFull, childInterval, ref state))
                return true;
            if (trace is not null)
            {
                trace.Ascents++;
                RecordRegion(trace, TreeStepKind.Ascend, bounds, childInterval, depth);
            }
        }
        return false;
    }

    private static bool VisitOnlyChild<TCursor, TBranch, TMode>(TCursor cursor, GridBounds parent, TBranch node, int depth, int next,
        int childShift, RayInterval interval, ref CastState<TMode> state)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        where TMode : struct, ITreeRayMode
    {
        if (!state.AllowWork())
            return true;

        var trace = state.Trace;
        if (trace is not null)
        {
            trace.ChildTests++;
            trace.ClipTests++;
            trace.Deepest = Math.Max(trace.Deepest, next);
        }
        int key = System.Numerics.BitOperations.TrailingZeroCount(node.Presence);
        var min = TMode.Experimental && (state.Mode.Prepared.Options & RayOptions.ChildTables) != 0
            ? RayChildTables.Min(parent.Min, key, childShift) : TreeCoordinates.ChildMin(parent.Min, key, childShift);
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
        bool childFull = (!TCursor.UsesDirectFields || state.Query == RayQuery.Any || (TMode.Experimental && state.CanResolveFull)) && node.Full != 0;
        if (Visit<TCursor, TBranch, TMode>(child, index, min, next, childFull, span, ref state))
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

    private static bool VisitPath<TCursor, TBranch, TMode>(TCursor endpoint, PathPrefix prefix, GridBounds parent,
        int depth, RayInterval original, ref CastState<TMode> state)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        where TMode : struct, ITreeRayMode
    {
        int shift = state.MaxDepth - depth;
        int endDepth = depth + prefix.Length;
        var end = prefix.Descendant(parent.Min, shift, prefix.Length);
        int steps = prefix.Steps(state.MaxStep);
        var trace = state.Trace;
        if (trace is not null)
        {
            trace.Paths++;
            trace.NodeVisits++;
            if (TCursor.HasPageSeam)
                trace.AwarePageVisits++;
            trace.Record(new TreeRayStep(TreeStepKind.Path, parent, original, depth, EndpointDepth: endDepth));
        }

        var current = original;
        bool wholePrefixEligible = endDepth <= state.Cap && state.CanCharge(steps);
        if (wholePrefixEligible
            && ClipPath(state.Ray, end, shift - prefix.Length, original, trace, out current))
        {
            state.Charge(steps);
            PathWork(trace, steps, endDepth);
            RecordEmptySpan(trace, parent, original.Enter, current.Enter, endDepth);
        }
        else
        {
            // Reproduce the original logical stepping order on a miss or when either limit
            // could stop within the prefix. A skipped branch never supplies finer evidence.
            current = original;
            if (trace is not null && wholePrefixEligible)
                trace.PrefixMisses++;
            int consumed = 0;
            var bounds = parent;
            while (consumed < prefix.Length)
            {
                int next = Math.Min(consumed + state.MaxStep, prefix.Length);
                if (depth + next > state.Cap)
                {
                    trace?.Record(new TreeRayStep(TreeStepKind.Limited, bounds, current, depth + consumed));
                    state.AddGap(QueryStop.InspectionDepth);
                    RecordEmptySpan(trace, parent, current.Exit, original.Exit, depth);
                    return false;
                }
                if (!state.AllowWork())
                    return true;

                PathWork(trace, 1, depth + next);
                if (trace is not null)
                    trace.ReplayedPathSteps++;
                var child = prefix.Descendant(parent.Min, shift, next);
                if (!ClipPath(state.Ray, child, shift - next, current, trace, out var overlap))
                {
                    trace?.Record(new TreeRayStep(TreeStepKind.EmptySpan, bounds, current, depth + next));
                    RecordEmptySpan(trace, parent, current.Exit, original.Exit, depth);
                    return false;
                }
                RecordEmptySpan(trace, bounds, current.Enter, overlap.Enter, depth + next);
                current = overlap;
                bounds = TreeCoordinates.Box(child, 1L << (shift - next));
                consumed = next;
            }
        }
        if (trace is not null)
        {
            trace.PathEndpoints++;
            trace.ChildIndices++;
            trace.Descents++;
        }
        if (Visit<TCursor, TBranch, TMode>(endpoint, 0, end, endDepth, prefix.EndpointFull, current, ref state))
            return true;
        if (trace is not null)
        {
            trace.Ascents++;
            trace.Record(new TreeRayStep(TreeStepKind.Ascend, parent, current, depth));
            RecordEmptySpan(trace, parent, current.Exit, original.Exit, depth);
        }
        return false;
    }

    private static bool ClipPath(VoxelRay ray, GridPoint min, int shift, RayInterval range, TreeRayTrace? trace, out RayInterval clipped)
    {
        if (trace is not null)
            trace.ClipTests++;
        long width = 1L << shift;
        double enter = range.Enter, exit = range.Exit;
        bool intersects = CellRayStepper.ClipAxis(min.X, min.X + width, ray.Origin.X, ray.Direction.X, ref enter, ref exit)
            && CellRayStepper.ClipAxis(min.Y, min.Y + width, ray.Origin.Y, ray.Direction.Y, ref enter, ref exit)
            && CellRayStepper.ClipAxis(min.Z, min.Z + width, ray.Origin.Z, ray.Direction.Z, ref enter, ref exit);
        clipped = new RayInterval(enter, exit);
        return intersects;
    }

    private static void PathWork(TreeRayTrace? trace, int steps, int depth)
    {
        if (trace is null)
            return;
        trace.ChildTests += steps;
        trace.LogicalPathSteps += steps;
        trace.Deepest = Math.Max(trace.Deepest, depth);
    }

    private static void RecordEmptySpan(TreeRayTrace? trace, GridBounds bounds, double start, double end, int depth)
    {
        if (trace is not null && start < end)
            trace.Record(new TreeRayStep(TreeStepKind.EmptySpan, bounds, new RayInterval(start, end), depth));
    }

    private static bool Terminal<TMode>(BrickEntry entry, GridPoint min, GridBounds bounds, int depth,
        RayInterval interval, ref CastState<TMode> state) where TMode : struct, ITreeRayMode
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
        bool found;
        VoxelHit hit;
        int steps;
        if (TMode.Experimental && state.Mode.Prepared.TerminalExperiment)
        {
            var preparation = state.Mode.Prepared;
            found = BlockRayExperiment.Walk(entry.Block.Mask, state.Ray, min, interval, in preparation, fine, out hit, out steps, trace?.TerminalStudy);
        }
        else
            found = BlockRayTraversal.Walk(entry.Block.Mask, state.Ray, min, interval, fine, out hit, out steps);
        if (trace is not null)
        {
            if ((!TMode.Experimental || !state.Mode.Prepared.TerminalExperiment) && trace.TerminalStudy is { } study)
            {
                study.ScalarCalls++;
                study.OccupancyTests += steps;
            }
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

    // Use one reader body while letting the JIT erase experiment switches for scalar queries.
    private interface ITreeRayMode
    {
        static abstract bool Experimental { get; }
        RayPreparation Prepared { get; }
    }

    private readonly struct ScalarTreeRay : ITreeRayMode
    {
        public static bool Experimental => false;
        public RayPreparation Prepared => default;
    }

    private readonly record struct OptionalTreeRay(RayPreparation Prepared) : ITreeRayMode
    {
        public static bool Experimental => true;
    }

    private struct CastState<TMode>(VoxelRay ray, RayQuery query, int cap, int remaining, int maxDepth,
        int brickDepth, int maxStep, TreeRayTrace? trace, TMode mode) where TMode : struct, ITreeRayMode
    {
        private int _remaining = remaining;
        public readonly VoxelRay Ray = ray;
        public readonly TMode Mode = mode;
        public readonly bool CanResolveFull = TMode.Experimental && (mode.Prepared.Options & RayOptions.FullClosest) != 0
            && query == RayQuery.Closest && cap == maxDepth && EligibleFullRay(ray, mode.Prepared.Signs.Axis);
        public readonly RayQuery Query = query;
        public readonly int Cap = cap, MaxDepth = maxDepth, BrickDepth = brickDepth, MaxStep = maxStep;
        public readonly TreeRayTrace? Trace = trace;
        public QueryStop Gap;
        public BrickRayResult Result;

        public bool CanCharge(int steps) => _remaining >= steps;
        public void Charge(int steps) => _remaining -= steps;
        public int Remaining => _remaining;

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
