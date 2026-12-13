using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

internal static class DirectFlowTests
{
    private static readonly Vector3 Basis = new(4, -2, 8);
    private static readonly DirectFlowLayout[] Layouts = Enum.GetValues<DirectFlowLayout>();

    public static void Contracts()
    {
        var lattice = new DomainLattice(30, 8, 7, 9);
        var root = new CellAddress(new(-1, 0, 0), default, 0);
        var config = new FlowField(FlowSource.Uniform(lattice, Basis, root), 4, 8, 8);
        var owner = new CellAddress(root.Root, new(5, 8, 9), 4);
        var point = lattice.GetCenter(lattice.GetChild(lattice.GetChild(lattice.GetChild(lattice.GetChild(owner, 0), 1), 2), 3));
        var coarse = lattice.Resolve(point, 5);
        var fine = lattice.Resolve(point, 8);
        var peer = fine with { Local = fine.Local with { X = fine.Local.X ^ 1 } };
        foreach (var layout in Layouts)
        {
            var empty = new DirectFlowField(config, layout);
            Check.Equal(0u, empty.Inspect(point).PopulatedDepths);
            var old = empty.Apply([new(owner, FlowEditKind.SetAbsolute, new(-0f, 0, 0)), new(fine, FlowEditKind.SetDelta, Vector3.UnitY)]);
            var current = old.Apply([new(coarse, FlowEditKind.SetDelta, Vector3.One), new(peer, FlowEditKind.SetAbsolute, default)]);
            Check.Equal((1u << 4) | (1u << 5) | (1u << 8), current.Inspect(point).PopulatedDepths);
            Check.Equal((1u << 4) | (1u << 8), old.Inspect(point).PopulatedDepths);
            Check.Equal(new Vector3(1, 2, 1), current.Sample(point));
            Check.Equal(Vector3.UnitY, old.Sample(point));
            Check.Equal(Vector3.Zero, current.SampleAtCenter(peer));
            var removed = current.Apply([new(fine, FlowEditKind.RemoveOperation)]);
            Check.Equal(current.Inspect(point).PopulatedDepths, removed.Inspect(point).PopulatedDepths);
            var last = removed.Apply([new(peer, FlowEditKind.RemoveOperation)]);
            Check.Equal((1u << 4) | (1u << 5), last.Inspect(point).PopulatedDepths);
            var canceled = current.Apply([new(coarse, FlowEditKind.SetDelta, Vector3.UnitZ), new(coarse, FlowEditKind.SetDelta, Vector3.One)]);
            Check.Equal(true, ReferenceEquals(current, canceled));
            var cleared = last.Apply([new(coarse, FlowEditKind.ClearSubtree)]);
            Check.Equal(0x80000000u, BitConverter.SingleToUInt32Bits(cleared.Sample(point).X));
            var replacement = config.WithSource(FlowSource.Uniform(lattice, Vector3.One, root));
            var noParent = current.Apply([new(owner, FlowEditKind.RemoveOperation)]);
            var revised = noParent.WithPrevailing(replacement);
            Check.Equal(new Vector3(2, 3, 2), revised.Sample(point));
            Check.Equal(Vector3.Zero, revised.SampleAtCenter(peer));
            Check.Equal(Basis + new Vector3(1, 2, 1), noParent.Sample(point));
            Check.Equal(1, DirectFlowField.MeasureStorage([noParent, revised]).Directories);
            Check.Throws<ArgumentException>(() => current.WithPrevailing(config.WithOwnershipDepth(5)));
            Check.Throws<ArgumentException>(() => current.WithPrevailing(config.WithResidualLimit(7)));
            Check.Throws<ArgumentOutOfRangeException>(() => current.Apply([new(root, FlowEditKind.SetDelta, Vector3.One)]));
            Check.Throws<ArgumentOutOfRangeException>(() => current.Sample(default));
        }

        Check.Throws<ArgumentException>(() => new DirectFlowField(config.WithResidualLimit(9), DirectFlowLayout.Compact));
        Check.Throws<ArgumentOutOfRangeException>(() => CompactFlowRecord.Encode(new(0, 0, 0, 5, FlowOperationKind.Additive, default)));
        Check.Throws<ArgumentException>(() => CompactFlowRecord.Encode(new(4, 0, 0, 2, FlowOperationKind.Absolute, default)));
        for (byte d = 0; d <= 4; d++)
        {
            uint last = (1u << d) - 1;
            var authored = new DirectFlowRecord(last, 0, last, d, FlowOperationKind.Absolute, new(-0f, -9, 1));
            Check.Equal(true, authored.SameBits(CompactFlowRecord.Encode(authored).Decode(d)));
            Check.Equal(CompactFlowRecord.Encode(authored with { X = 0, Z = 0, Depth = 0 }),
                CompactFlowRecord.Encode(authored with { X = 0, Z = 0 }));
        }
    }

    public static void Randomized()
    {
        const int maximum = 7, ownerDepth = 3;
        var lattice = new DomainLattice(30, 6, 5, 7);
        var config = new FlowField(FlowSource.Uniform(lattice, Basis), ownerDepth, maximum, maximum);
        var explicitView = new LocalFlowField(config);
        var compressed = new LocalFlowField(config, LocalFlowLayout.Compressed);
        var directs = Layouts.Select(l => new DirectFlowField(config, l)).ToArray();
        var history = new List<(DirectFlowField[] Views, Dictionary<CellAddress, FlowEdit> Authored)>();
        var authored = new Dictionary<CellAddress, FlowEdit>();
        var random = new Random(8471);
        for (int epoch = 0; epoch < 10; epoch++)
        {
            var edits = new FlowEdit[67];
            for (int i = 0; i < edits.Length; i++)
            {
                int depth = random.Next(ownerDepth, maximum + 1);
                int size = 1 << (depth - ownerDepth);
                var address = new CellAddress(new(random.Next(-2, 1), 1, -1), new(size + random.Next(size),
                    2 * size + random.Next(size), 3 * size + random.Next(size)), depth);
                var kind = (FlowEditKind)random.Next(4);
                var value = kind is FlowEditKind.SetDelta or FlowEditKind.SetAbsolute
                    ? new Vector3(i % 2 == 0 ? -0f : 0f, random.Next(-8, 9), random.Next(-5, 6) * .25f) : default;
                edits[i] = new(address, kind, value);
                if (kind == FlowEditKind.ClearSubtree)
                    foreach (var a in authored.Keys.Where(a => Contains(address, a)).ToArray()) authored.Remove(a);
                else if (kind == FlowEditKind.RemoveOperation) authored.Remove(address);
                else authored[address] = edits[i];
            }
            directs = directs.Select(v => v.Apply(edits)).ToArray();
            explicitView = explicitView.Apply(edits);
            compressed = compressed.Apply(edits);
            history.Add((directs, new(authored)));
            var points = authored.Keys.Select(lattice.GetCenter).ToArray();
            foreach (var position in points)
            {
                var v = explicitView.Sample(position);
                AssertBits(v, compressed.Sample(position));
                foreach (var direct in directs) AssertBits(v, direct.Sample(position));
            }
        }

        Span<FlowStep> steps = stackalloc FlowStep[31];
        foreach (var (views, source) in history)
        {
            var ordered = source.Values.OrderBy(e => e.Address.Depth).ToArray();
            var cells = ordered.Select(x => lattice.Resolve(lattice.GetCenter(x.Address), maximum)).ToList();
            for (int i = 0; i < 160; i++)
                cells.Add(new(new(random.Next(-3, 1), 1, -1), new(random.Next(16, 32), random.Next(32, 48), random.Next(48, 64)), maximum));
            var probes = cells.Select(lattice.GetCenter).ToArray();
            var exact = new Vector3[probes.Length];
            foreach (var view in views)
            {
                var visited = new Dictionary<CellAddress, FlowEdit>();
                view.VisitOperations((address, kind, value) => visited.Add(address,
                    new(address, kind == FlowOperationKind.Absolute ? FlowEditKind.SetAbsolute : FlowEditKind.SetDelta, value)));
                Check.Equal(source.Count, visited.Count);
                foreach (var item in source.Values)
                {
                    Check.Equal(item.Kind, visited[item.Address].Kind);
                    AssertBits(item.Value, visited[item.Address].Value);
                }
                view.SamplePositions(probes, exact);
                for (int i = 0; i < probes.Length; i++)
                {
                    var expectation = Basis;
                    int step = 0;
                    var info = view.Inspect(probes[i], steps);
                    foreach (var op in ordered)
                    {
                        if (!Contains(op.Address, cells[i])) continue;
                        var before = expectation;
                        expectation = op.Kind == FlowEditKind.SetAbsolute ? op.Value : new(
                            (float)((double)before.X + op.Value.X), (float)((double)before.Y + op.Value.Y), (float)((double)before.Z + op.Value.Z));
                        Check.Equal(op.Address.Depth, steps[step].Depth);
                        Check.Equal(op.Kind == FlowEditKind.SetAbsolute ? FlowOperationKind.Absolute : FlowOperationKind.Additive, steps[step].Kind);
                        AssertBits(op.Value, steps[step].Value);
                        AssertBits(before, steps[step].Inherited);
                        AssertBits(expectation, steps[step++].Resolved);
                    }
                    Check.Equal(step, info.Observation.Total);
                    var owner = config.ResolveOwnership(probes[i]);
                    uint mask = 0;
                    foreach (var op in ordered)
                        if (Contains(owner, op.Address)) mask |= 1u << op.Address.Depth;
                    Check.Equal(mask, info.PopulatedDepths);
                    AssertBits(expectation, exact[i]);
                    AssertBits(expectation, view.Evaluate(probes[i]));
                }
            }
        }
    }

    public static void Extremes()
    {
        var lattice = new DomainLattice(30, 8, 5, 10);
        var deepest = lattice.ResolveFinest(new(DomainLattice.MinFinestCoordinate, DomainLattice.MaxFinestCoordinateExclusive - 1, -1), 30);
        var position = lattice.GetCenter(deepest);
        var configuration = new FlowField(FlowSource.Uniform(lattice, new(16777216, 0, 0)), 0, 30, 30);
        foreach (var layout in Layouts.Where(l => l != DirectFlowLayout.Compact))
        {
            var empty = new DirectFlowField(configuration, layout);
            var child = lattice.Resolve(position, 17);
            var old = empty.Apply([new(child, FlowEditKind.SetDelta, Vector3.UnitX),
                new(deepest, FlowEditKind.SetDelta, new(-16777216, 0, 0))]);
            Check.Equal((1u << 17) | (1u << 30), old.Inspect(position).PopulatedDepths);
            Check.Equal(Vector3.Zero, old.Sample(position));
            Check.Equal(new Vector3(16777216, 0, 0), old.SampleAtCenter(deepest with { Local = deepest.Local with { Z = deepest.Local.Z ^ 1 } }));
            Check.Throws<ArgumentOutOfRangeException>(() => old.Sample(new(double.NaN, 0, 0)));
            Check.Throws<ArgumentOutOfRangeException>(() => old.Apply([new(deepest, FlowEditKind.SetDelta, new(float.NaN))]));
            var largest = configuration.WithSource(FlowSource.Uniform(lattice, new(float.MaxValue, 0, 0)));
            Check.Throws<OverflowException>(() => empty.WithPrevailing(largest).Apply([
                new(child, FlowEditKind.SetDelta, new(float.MaxValue, 0, 0)), new(deepest, FlowEditKind.SetAbsolute, default)]));
            Check.Equal(Vector3.Zero, old.Sample(position));
            Check.Equal(0, empty.OwnerCount);
            var buffer = new Vector3[2];
            Check.Throws<ArgumentException>(() => old.SamplePositions([position, position], buffer.AsSpan(0, 1)));
            Check.Throws<ArgumentOutOfRangeException>(() => old.SamplePositions([position, new(double.PositiveInfinity, 0, 0)], buffer));
            Check.Equal(Vector3.Zero, buffer[0]);
        }
    }

    private static bool Contains(CellAddress parent, CellAddress cell)
    {
        int d = cell.Depth - parent.Depth;
        if (d < 0 || parent.Root != cell.Root) return false;
        long edge = 1L << d;
        return cell.Local.X / edge == parent.Local.X && cell.Local.Y / edge == parent.Local.Y && cell.Local.Z / edge == parent.Local.Z;
    }

    private static void AssertBits(Vector3 a, Vector3 b)
    {
        Check.Equal(BitConverter.SingleToUInt32Bits(a.X), BitConverter.SingleToUInt32Bits(b.X));
        Check.Equal(BitConverter.SingleToUInt32Bits(a.Y), BitConverter.SingleToUInt32Bits(b.Y));
        Check.Equal(BitConverter.SingleToUInt32Bits(a.Z), BitConverter.SingleToUInt32Bits(b.Z));
    }
}
