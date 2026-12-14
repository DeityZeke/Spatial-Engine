namespace SpatialLab;

internal sealed class WsvtRayTrace
{
    public long Regions, RegionRejects, Pages, PageRejects, Bricks, BrickRejects, FineCells, Charged, UnknownCells, Hits;
}

internal sealed partial class WsvtSnapshot
{
    public BrickRayResult Cast(VoxelRay ray, RayQuery query, WsvtTraversal mode = WsvtTraversal.Summaries,
        int? maxInspectionDepth = null, int maxWork = int.MaxValue, WsvtRayTrace? trace = null)
    {
        ValidateDepth(maxInspectionDepth);
        ArgumentOutOfRangeException.ThrowIfNegative(maxWork);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)query, (uint)RayQuery.Closest);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)mode, (uint)WsvtTraversal.Summaries);
        BrickRayTraversal.ValidateRay(ray);
        if (Directory.Summary.Memory.Roots == 0 || !CellRayStepper.Clip(ray, Bounds, out var span)) return default;
        // Finite budgets use the same region and finest-cell charges across all three modes.
        if (maxWork != int.MaxValue)
        {
            var d = ray.Direction;
            // Each crossed plane adds at most one fine interval and one region interval.
            double upperBound = 2 * ((Math.Abs(d.X) + Math.Abs(d.Y) + Math.Abs(d.Z)) * (span.Exit - span.Enter) + 8);
            if (maxWork < upperBound) mode = WsvtTraversal.Direct;
        }
        if (!Summaries && mode == WsvtTraversal.Summaries) mode = WsvtTraversal.Bricks;
        var state = new RayState(ray, query, maxWork, trace);
        var regions = new CellRayStepper(ray, Bounds, 5, span);
        while (regions.MoveNext(out var key, out var interval))
        {
            if (interval.Enter >= interval.Exit) continue;
            if (!state.Charge()) return state.Result;
            if (trace is not null) trace.Regions++;
            if (!Directory.TryGet(key, out var region))
            {
                if (trace is not null) trace.RegionRejects++;
                continue;
            }
            if (region.Authority is { } uniform)
            {
                if (uniform == OccupancyAuthority.Unavailable) state.Unavailable();
                else
                {
                    var cells = new CellRayStepper(ray, region.Bounds, 0, interval);
                    if (cells.MoveNext(out var cell, out var first) && state.Charge()) state.Found(cell, first);
                    return state.Result;
                }
                continue;
            }

            if (mode == WsvtTraversal.Direct)
            {
                if (Fine(region, region.Bounds, interval, ref state, null)) return state.Result;
            }
            else if (mode == WsvtTraversal.Bricks)
            {
                if (Bricks(region, region.Bounds, interval, ref state, false)) return state.Result;
            }
            else
            {
                var pages = new CellRayStepper(ray, region.Bounds, 4, interval);
                while (pages.MoveNext(out var page, out var pageInterval))
                {
                    if (pageInterval.Enter >= pageInterval.Exit) continue;
                    if (trace is not null) trace.Pages++;
                    var bounds = WsvtAddress.Bounds(page, 4);
                    if (!region.InspectPage(WsvtAddress.Word(bounds.Min) >> 6))
                    {
                        if (trace is not null) trace.PageRejects++;
                        continue;
                    }
                    if (Bricks(region, bounds, pageInterval, ref state, true)) return state.Result;
                }
            }
        }
        return state.Result;
    }

    private static bool Bricks(WsvtRegion region, GridBounds bounds, RayInterval span, ref RayState state, bool summary)
    {
        var bricks = new CellRayStepper(state.Ray, bounds, 2, span);
        var trace = state.Trace;
        while (bricks.MoveNext(out var brick, out var interval))
        {
            if (interval.Enter >= interval.Exit) continue;
            if (trace is not null) trace.Bricks++;
            var volume = WsvtAddress.Bounds(brick, 2);
            int slot = WsvtAddress.Word(volume.Min);
            if (summary && !region.InspectBrick(slot))
            {
                if (trace is not null) trace.BrickRejects++;
                continue;
            }
            var word = region.Word(slot);
            if (word.Inspect == 0)
            {
                if (trace is not null) trace.BrickRejects++;
                continue;
            }
            if (Fine(region, volume, interval, ref state, word)) return true;
        }
        return false;
    }

    private static bool Fine(WsvtRegion region, GridBounds volume, RayInterval span, ref RayState state, WsvtWord? brick)
    {
        var cells = new CellRayStepper(state.Ray, volume, 0, span);
        while (cells.MoveNext(out var cell, out var interval))
        {
            if (interval.Enter >= interval.Exit) continue;
            if (!state.Charge()) return true;
            if (state.Trace is { } trace) trace.FineCells++;
            var word = brick ?? region.Word(WsvtAddress.Word(cell));
            ulong bit = 1UL << WsvtAddress.Bit(cell);
            if ((word.Occupied & bit) != 0)
            {
                state.Found(cell, interval);
                return true;
            }
            if ((word.Known & bit) == 0) state.Unavailable();
        }
        return false;
    }

    private struct RayState(VoxelRay ray, RayQuery query, int work, WsvtRayTrace? trace)
    {
        public readonly VoxelRay Ray = ray;
        public readonly WsvtRayTrace? Trace = trace;
        private int _remaining = work;
        private bool _unknown, _stopped;
        private WorldVoxelHit? _hit;

        public bool Charge()
        {
            if (_remaining-- == 0) { _stopped = true; return false; }
            if (Trace is not null) Trace.Charged++;
            return true;
        }

        public void Unavailable()
        {
            _unknown = true;
            if (Trace is not null) Trace.UnknownCells++;
        }

        public void Found(GridPoint cell, RayInterval interval)
        {
            _hit = new(cell, interval);
            if (Trace is not null) Trace.Hits++;
        }

        public BrickRayResult Result => _stopped
            ? new(RayProof.Unresolved, QueryStop.WorkBudget, EarlierGap: _unknown ? QueryStop.Nonresident : QueryStop.Complete)
            : _hit.HasValue && query == RayQuery.Any ? new(RayProof.Hit, QueryStop.Complete)
            : _unknown ? new(RayProof.Unresolved, QueryStop.Nonresident, _hit)
            : _hit.HasValue ? new(RayProof.Hit, QueryStop.Complete, _hit) : default;
    }
}
