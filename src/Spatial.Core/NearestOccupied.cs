using System.Numerics;

namespace SpatialLab;

internal struct NearestOccupied : IDistanceSink
{
    public GridPoint? Cell { get; private set; }
    private UInt128 _distance;
    public readonly UInt128 Cutoff => Cell.HasValue ? _distance : UInt128.MaxValue;

    public bool Offer(GridPoint cell, UInt128 distance)
    {
        if (Cell is not { } prior || distance < Cutoff || (distance == Cutoff && Before(cell, prior)))
        {
            Cell = cell;
            _distance = distance;
        }
        return true;
    }

    public bool AcceptSolid(GridPoint min, int shift, LatticeDistance metric)
    {
        var cell = metric.Closest(min, shift);
        Offer(cell, metric.Point(cell));
        return true;
    }

    private static bool Before(GridPoint a, GridPoint b) =>
        a.X != b.X ? a.X < b.X : a.Y != b.Y ? a.Y < b.Y : a.Z < b.Z;
}

internal sealed partial class UniformSnapshot
{
    // Native feasibility screen. Distance is to the integer finest-cell address, with lexicographic ties.
    public DistanceReadResult FindNearestOccupied(GridPoint query, out NearestOccupied nearest, int maxWork = int.MaxValue,
        DistanceTrace? trace = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxWork);
        var metric = new LatticeDistance(query, 0, Bounds);
        var reader = new NativeDistance(metric, maxWork, trace);
        if (Backing == UniformBacking.Slots)
            Scan<SlotUniformCursor>(ref reader);
        else
            Scan<CompactUniformCursor>(ref reader);
        nearest = reader.Sink;
        return reader.Result;
    }

    private void Scan<TCursor>(ref NativeDistance reader) where TCursor : struct, IUniformCursor<TCursor>
    {
        int shift = Lattice.MaxDepth;
        var local = TreeCoordinates.RootOf(reader.Metric.Query, shift);
        bool seeded = _roots.TryGetValue(local, out var root);
        if (reader.Trace is { } probe) probe.RootProbes++;
        if (seeded)
            reader.Visit<TCursor>(root, TreeCoordinates.RootMin(local, shift), shift);
        foreach (var (key, value) in _roots)
        {
            if (seeded && key == local)
                continue;
            if (!reader.Advance())
                break;
            if (reader.Trace is { } trace) trace.ResidentRoots++;
            var min = TreeCoordinates.RootMin(key, shift);
            if (reader.Metric.Lower(min, shift) <= reader.Sink.Cutoff)
                reader.Visit<TCursor>(value, min, shift);
        }
    }

    private struct NativeDistance(LatticeDistance metric, int work, DistanceTrace? trace)
    {
        public readonly LatticeDistance Metric = metric;
        public readonly DistanceTrace? Trace = trace;
        public NearestOccupied Sink = new();
        private UInt128 _unknown = UInt128.MaxValue;
        private int _remaining = work;
        private bool _exhausted;
        public readonly DistanceReadResult Result => new(_exhausted ? DistanceStop.WorkBudget : DistanceStop.Complete,
            _unknown != UInt128.MaxValue && _unknown <= Sink.Cutoff);

        public bool Advance()
        {
            if (_remaining > 0)
            {
                _remaining--;
                return true;
            }
            _exhausted = true;
            return false;
        }

        public void Visit<TCursor>(Coverage value, GridPoint min, int shift) where TCursor : struct, IUniformCursor<TCursor>
        {
            if (!Advance())
                return;
            switch (value.Kind)
            {
                case CoverageKind.Empty: return;
                case CoverageKind.Full: Sink.AcceptSolid(min, shift, Metric); return;
                case CoverageKind.Unavailable: _unknown = UInt128.Min(_unknown, Metric.Lower(min, shift)); return;
            }
            if (shift == 2)
            {
                if (Trace is { } terminal) terminal.Terminals++;
                var words = TCursor.ReadTerminal(value);
                ulong bits = words.Occupied | words.Unavailable;
                while (bits != 0 && Advance())
                {
                    int key = BitOperations.TrailingZeroCount(bits);
                    ulong bit = 1UL << key;
                    bits ^= bit;
                    var cell = TreeCoordinates.ChildMin(min, key, 0);
                    UInt128 distance = Metric.Point(cell);
                    if ((words.Unavailable & bit) != 0)
                        _unknown = UInt128.Min(_unknown, distance);
                    else
                        Sink.Offer(cell, distance);
                }
                return;
            }
            if (Trace is { } trace) trace.Branches++;
            var branch = TCursor.Open(value.Data!);
            uint children = branch.Covered;
            var closest = Metric.Closest(min, shift);
            int facing = TreeCoordinates.Key(closest, shift - 1, 1);
            uint first = 1u << facing;
            if ((children & first) != 0)
            {
                children ^= first;
                Descend<TCursor>(branch, min, shift - 1, facing);
            }
            while (children != 0 && !_exhausted)
            {
                int key = BitOperations.TrailingZeroCount(children);
                children &= children - 1;
                Descend<TCursor>(branch, min, shift - 1, key);
            }
        }

        private void Descend<TCursor>(TCursor branch, GridPoint min, int shift, int key)
            where TCursor : struct, IUniformCursor<TCursor>
        {
            if (Trace is { } trace) trace.ChildBounds++;
            var child = TreeCoordinates.ChildMin(min, key, shift);
            if (Metric.Lower(child, shift) <= Sink.Cutoff)
                Visit<TCursor>(branch.Child(key), child, shift);
        }
    }
}
