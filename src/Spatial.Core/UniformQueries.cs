using System.Numerics;

namespace SpatialLab;

internal sealed partial class UniformSnapshot
{
    public RegionResult Classify(CellAddress address, int? maxInspectionDepth = null, int maxRegions = int.MaxValue)
    {
        int cap = maxInspectionDepth ?? Lattice.MaxDepth;
        ValidateLimits(cap, maxRegions);
        var footprint = Lattice.GetFinestBounds(address);
        if (!BrickCoordinates.Overlaps(footprint, Bounds))
            return new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);
        if (maxRegions-- == 0)
            return new RegionResult(RegionOccupancy.Unresolved, QueryStop.WorkBudget);
        int shift = Lattice.MaxDepth;
        var origin = TreeCoordinates.RootMin(address.Root, shift);
        var node = Root(address.Root);
        if (node.Kind == CoverageKind.Empty || !BrickCoordinates.Overlaps(footprint, CoverageSummary.Translate(node.Summarize(shift).Bounds, origin)))
            return new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);
        UInt128 count = 0;
        var stop = Backing == UniformBacking.Slots
            ? Count<SlotUniformCursor>(node, footprint, origin, shift, shift - cap, ref maxRegions, ref count)
            : Count<CompactUniformCursor>(node, footprint, origin, shift, shift - cap, ref maxRegions, ref count);
        if (stop != QueryStop.Complete)
            return new RegionResult(RegionOccupancy.Unresolved, stop);
        return new RegionResult(count == 0 ? RegionOccupancy.Empty : count == Coverage.Volume(shift - address.Depth)
            ? RegionOccupancy.Full : RegionOccupancy.Mixed, QueryStop.Complete);
    }

    private static QueryStop Count<TCursor>(Coverage node, GridBounds footprint, GridPoint min, int shift, int stopShift,
        ref int work, ref UInt128 count) where TCursor : struct, IUniformCursor<TCursor>
    {
        switch (node.Kind)
        {
            case CoverageKind.Empty: return QueryStop.Complete;
            case CoverageKind.Unavailable: return QueryStop.Nonresident;
            case CoverageKind.Full:
                UInt128 width = (UInt128)Math.Min(1L << shift, footprint.Max.X - footprint.Min.X);
                count += width * width * width;
                return QueryStop.Complete;
        }

        if (shift == 2)
        {
            if (stopShift != 0)
                return QueryStop.InspectionDepth;
            var terminal = TCursor.ReadTerminal(node);
            long width = Math.Min(4, footprint.Max.X - footprint.Min.X);
            ulong mask = UniformTerminal.Mask(footprint.Min, BitOperations.Log2((ulong)width));
            if ((terminal.Unavailable & mask) != 0)
                return QueryStop.Nonresident;
            count += (uint)BitOperations.PopCount(terminal.Occupied & mask);
            return QueryStop.Complete;
        }

        int childShift = shift - 1;
        if (childShift < stopShift)
            return QueryStop.InspectionDepth;
        var branch = TCursor.Open(node.Data!);
        for (uint bits = branch.Covered; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            var childMin = TreeCoordinates.ChildMin(min, key, childShift);
            if (BrickCoordinates.Overlaps(footprint, TreeCoordinates.Box(childMin, 1L << childShift)))
            {
                if (work-- == 0)
                    return QueryStop.WorkBudget;
                var stop = Count<TCursor>(branch.Child(key), footprint, childMin, childShift, stopShift, ref work, ref count);
                if (stop != QueryStop.Complete)
                    return stop;
            }
        }
        return QueryStop.Complete;
    }

    public BrickRayResult Query(VoxelRay ray, RayQuery query, int? maxInspectionDepth = null, int maxRegions = int.MaxValue,
        TreeRayTrace? trace = null, RayOptions options = RayOptions.Scalar)
    {
        int depth = Lattice.MaxDepth, cap = maxInspectionDepth ?? depth;
        ValidateLimits(cap, maxRegions);
        BrickRayTraversal.ValidateRay(ray);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)query, (uint)RayQuery.Closest);
        trace?.Reset();
        if (_roots.Count == 0 || !CellRayStepper.Clip(ray, Bounds, out var range))
            return new BrickRayResult(RayProof.Miss, QueryStop.Complete);

        var min = TreeCoordinates.RootMin(TreeCoordinates.RootOf(Bounds.Min, depth), depth);
        var last = TreeCoordinates.RootMin(TreeCoordinates.RootOf(new GridPoint(Bounds.Max.X - 1, Bounds.Max.Y - 1, Bounds.Max.Z - 1), depth), depth);
        long width = 1L << depth;
        var aligned = new GridBounds(min, new GridPoint(last.X + width, last.Y + width, last.Z + width));
        var state = new UniformCast(ray, query, depth, cap, maxRegions, trace, options);
        return Backing == UniformBacking.Slots
            ? QueryRoots<SlotUniformCursor>(aligned, range, ref state)
            : QueryRoots<CompactUniformCursor>(aligned, range, ref state);
    }

    private BrickRayResult QueryRoots<TCursor>(GridBounds aligned, RayInterval range, ref UniformCast state)
        where TCursor : struct, IUniformCursor<TCursor>
    {
        int depth = state.Depth;
        long width = 1L << depth;
        var trace = state.Trace;
        var roots = state.Preparation.Stepper(state.Ray, aligned, depth, range);
        while (roots.MoveNext(out var key, out var interval))
        {
            if (!state.AllowWork())
                return state.Result;
            var root = Root(key);
            var origin = TreeCoordinates.RootMin(key, depth);
            if (trace is not null)
            {
                trace.RootTests++;
                trace.RootProbes++;
                if (root.Kind == CoverageKind.Empty)
                    trace.MissingRoots++;
                else
                    trace.Record(new TreeRayStep(TreeStepKind.Root, TreeCoordinates.Box(origin, width), interval, 0));
            }
            if (Visit<TCursor>(root, origin, depth, interval, ref state))
                return state.Result;
        }
        return state.Gap == QueryStop.Complete ? new BrickRayResult(RayProof.Miss, QueryStop.Complete)
            : new BrickRayResult(RayProof.Unresolved, state.Gap);
    }

    private static bool Visit<TCursor>(Coverage node, GridPoint min, int shift, RayInterval interval, ref UniformCast state)
        where TCursor : struct, IUniformCursor<TCursor>
    {
        if (interval.Enter >= interval.Exit)
            return false;
        int depth = state.Depth - shift;
        var bounds = TreeCoordinates.Box(min, 1L << shift);
        var trace = state.Trace;
        switch (node.Kind)
        {
            case CoverageKind.Empty:
                trace?.Record(new TreeRayStep(TreeStepKind.Empty, bounds, interval, depth));
                return false;
            case CoverageKind.Unavailable:
                state.AddGap(QueryStop.Nonresident);
                trace?.Record(new TreeRayStep(TreeStepKind.Nonresident, bounds, interval, depth));
                return false;
            case CoverageKind.Full:
                trace?.Record(new TreeRayStep(TreeStepKind.Uniform, bounds, interval, depth));
                if (state.Query == RayQuery.Any)
                    return state.Hit(default);
                if (state.Cap != state.Depth)
                    return Limited(bounds, interval, depth, ref state);
                var cells = state.Preparation.Stepper(state.Ray, bounds, 0, interval);
                while (cells.MoveNext(out var cell, out var hit))
                {
                    if (hit.Enter >= hit.Exit)
                        continue;
                    RecordFine(trace, cell, hit, state.Depth, TreeStepKind.Uniform);
                    return state.Hit(new WorldVoxelHit(cell, hit));
                }
                return false;
        }

        if (shift == 2)
            return state.Cap == state.Depth
                ? VisitTerminal(TCursor.ReadTerminal(node), bounds, interval, ref state)
                : Limited(bounds, interval, depth, ref state);
        if (depth >= state.Cap)
            return Limited(bounds, interval, depth, ref state);
        var branch = TCursor.Open(node.Data!);
        if (trace is not null)
        {
            trace.NodeVisits++;
            trace.Record(new TreeRayStep(TreeStepKind.Node, bounds, interval, depth, branch.Covered));
        }
        int childShift = shift - 1;
        // Match the original single-child strategy for mixed branches with only one covered child.
        if (BitOperations.IsPow2(branch.Covered))
        {
            if (!state.AllowWork())
                return true;
            if (trace is not null)
            {
                trace.ChildTests++;
                trace.ClipTests++;
            }
            int key = BitOperations.TrailingZeroCount((uint)branch.Covered);
            var childMin = (state.Preparation.Options & RayOptions.ChildTables) != 0
                ? RayChildTables.Min(min, key, childShift) : TreeCoordinates.ChildMin(min, key, childShift);
            var childBounds = TreeCoordinates.Box(childMin, 1L << childShift);
            double enter = interval.Enter, exit = interval.Exit;
            if (CellRayStepper.ClipAxis(childBounds.Min.X, childBounds.Max.X, state.Ray.Origin.X, state.Ray.Direction.X, ref enter, ref exit)
                && CellRayStepper.ClipAxis(childBounds.Min.Y, childBounds.Max.Y, state.Ray.Origin.Y, state.Ray.Direction.Y, ref enter, ref exit)
                && CellRayStepper.ClipAxis(childBounds.Min.Z, childBounds.Max.Z, state.Ray.Origin.Z, state.Ray.Direction.Z, ref enter, ref exit))
            {
                RecordEmpty(trace, bounds, interval.Enter, enter, depth + 1);
                if (VisitChild(branch, key, childMin, childShift, new RayInterval(enter, exit), ref state))
                    return true;
                RecordEmpty(trace, bounds, exit, interval.Exit, depth + 1);
            }
            else
                RecordEmpty(trace, bounds, interval.Enter, interval.Exit, depth + 1);
            return false;
        }

        var children = state.Preparation.Stepper(state.Ray, bounds, childShift, interval);
        bool table = (state.Preparation.Options & RayOptions.ChildTables) != 0;
        while (children.MoveNext(out var key, out var span))
        {
            if (!state.AllowWork())
                return true;
            if (trace is not null)
                trace.ChildTests++;
            int x = (int)key.X & 1, y = (int)key.Y & 1, z = (int)key.Z & 1;
            int child = table ? RayChildTables.Key(x, y, z) : TreeCoordinates.Morton(x, y, z);
            if (VisitChild(branch, child, TreeCoordinates.RootMin(key, childShift), childShift, span, ref state))
                return true;
        }
        return false;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static bool VisitChild<TCursor>(TCursor branch, int key, GridPoint min, int shift, RayInterval interval, ref UniformCast state)
        where TCursor : struct, IUniformCursor<TCursor>
    {
        var child = branch.Child(key);
        if (state.Trace is { } trace)
        {
            trace.NativeChildResolutions++;
            if (child.Kind == CoverageKind.Mixed)
            {
                if (child.TerminalSlot == 0)
                    trace.NativeMixedReferences++;
                else
                    trace.NativePackedTerminals++;
            }
        }
        return Visit<TCursor>(child, min, shift, interval, ref state);
    }

    private static bool VisitTerminal(UniformWords terminal, GridBounds bounds, RayInterval interval, ref UniformCast state)
    {
        var trace = state.Trace;
        if (trace is not null)
        {
            trace.Terminals++;
            trace.TerminalLoads++;
        }
        if (terminal.Unavailable == 0)
        {
            Span<VoxelVisit> fine = trace is null ? default : stackalloc VoxelVisit[BlockRayTraversal.MaxVisits];
            bool found = state.Preparation.TerminalExperiment || trace?.TerminalStudy is not null
                ? BlockRayExperiment.Walk(terminal.Occupied, state.Ray, bounds.Min, interval, in state.Preparation, fine, out var hit, out int steps, trace?.TerminalStudy)
                : BlockRayTraversal.Walk(terminal.Occupied, state.Ray, bounds.Min, interval, fine, out hit, out steps);
            trace?.Record(new TreeRayStep(TreeStepKind.Terminal, bounds, interval, state.Depth, terminal.Occupied), fine[..steps]);
            return found && state.Hit(new WorldVoxelHit(new GridPoint(bounds.Min.X + hit.Cell.X, bounds.Min.Y + hit.Cell.Y,
                bounds.Min.Z + hit.Cell.Z), hit.Interval));
        }

        var stepper = state.Preparation.Stepper(state.Ray, bounds, 0, interval);
        while (stepper.MoveNext(out var cell, out var span))
        {
            if (span.Enter >= span.Exit)
                continue;
            ulong bit = UniformTerminal.Mask(cell, 0);
            if ((terminal.Unavailable & bit) != 0)
            {
                state.AddGap(QueryStop.Nonresident);
                trace?.Record(new TreeRayStep(TreeStepKind.Nonresident, TreeCoordinates.Box(cell, 1), span, state.Depth));
            }
            else if ((terminal.Occupied & bit) != 0)
            {
                RecordFine(trace, cell, span, state.Depth, TreeStepKind.Terminal);
                return state.Hit(new WorldVoxelHit(cell, span));
            }
            else
                RecordEmpty(trace, TreeCoordinates.Box(cell, 1), span.Enter, span.Exit, state.Depth);
        }
        return false;
    }

    private static void RecordFine(TreeRayTrace? trace, GridPoint cell, RayInterval hit, int depth, TreeStepKind kind)
    {
        if (trace is not null)
        {
            Span<VoxelVisit> fine = stackalloc VoxelVisit[1];
            fine[0] = new VoxelVisit(default, hit, true);
            trace.Record(new TreeRayStep(kind, TreeCoordinates.Box(cell, 1), hit, depth), fine);
        }
    }

    private static bool Limited(GridBounds bounds, RayInterval interval, int depth, ref UniformCast state)
    {
        state.AddGap(QueryStop.InspectionDepth);
        state.Trace?.Record(new TreeRayStep(TreeStepKind.Limited, bounds, interval, depth));
        return false;
    }

    private static void RecordEmpty(TreeRayTrace? trace, GridBounds bounds, double from, double to, int depth)
    {
        if (trace is not null && from < to)
            trace.Record(new TreeRayStep(TreeStepKind.EmptySpan, bounds, new RayInterval(from, to), depth));
    }

    private void ValidateLimits(int cap, int work)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cap);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cap, Lattice.MaxDepth);
        ArgumentOutOfRangeException.ThrowIfNegative(work);
    }

    private struct UniformCast(VoxelRay ray, RayQuery query, int depth, int cap, int remaining, TreeRayTrace? trace, RayOptions options)
    {
        private int _remaining = remaining;
        public readonly VoxelRay Ray = ray;
        public readonly RayPreparation Preparation = new(options, ray.Direction);
        public readonly RayQuery Query = query;
        public readonly int Depth = depth, Cap = cap;
        public readonly TreeRayTrace? Trace = trace;
        public QueryStop Gap;
        public BrickRayResult Result;

        public void AddGap(QueryStop stop)
        {
            if (Gap == QueryStop.Complete)
                Gap = stop;
        }

        public bool AllowWork()
        {
            if (_remaining-- > 0)
                return true;
            Result = new BrickRayResult(RayProof.Unresolved, QueryStop.WorkBudget, EarlierGap: Gap);
            return false;
        }

        public bool Hit(WorldVoxelHit hit)
        {
            Result = Query == RayQuery.Any ? new BrickRayResult(RayProof.Hit, QueryStop.Complete)
                : new BrickRayResult(Gap == QueryStop.Complete ? RayProof.Hit : RayProof.Unresolved, Gap, hit);
            return true;
        }
    }
}
