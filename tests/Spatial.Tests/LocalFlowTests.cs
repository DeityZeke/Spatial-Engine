using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

internal static class LocalFlowTests
{
    public static void Precedence() => Precedence(LocalFlowLayout.Explicit);
    internal static void Precedence(LocalFlowLayout layout)
    {
        var lattice = new DomainLattice(9, 8, 6, 7);
        var root = new CellAddress(new(-1, 0, 1), default, 0);
        var p = new FlowField(FlowSource.Uniform(lattice, new(10, 0, 0), root), 2, 8, 8);
        var empty = new LocalFlowField(p, layout);
        var owner = new CellAddress(root.Root, new(2, 1, 3), 2);
        var child = lattice.GetChild(owner, 6);
        var calm = lattice.GetChild(child, 3);
        var absolute = lattice.GetChild(child, 4);
        var fine = lattice.GetChild(lattice.GetChild(absolute, 2), 1);
        var field = empty.Apply([
            new(owner, FlowEditKind.SetDelta, new(-2, 0, 0)),
            new(child, FlowEditKind.SetDelta, new(-3, 0, 0)),
            new(calm, FlowEditKind.SetAbsolute, default),
            new(absolute, FlowEditKind.SetAbsolute, new(0, 0, 4)),
            new(fine, FlowEditKind.SetDelta, new(0, -1, 0))
        ]);
        Check.Equal(1, field.OwnerCount);
        Check.Equal(0, empty.OwnerCount);
        Check.Equal(new Vector3(8, 0, 0), field.SampleAtCenter(lattice.GetChild(owner, 0)));
        Check.Equal(new Vector3(5, 0, 0), field.SampleAtCenter(lattice.GetChild(child, 1)));
        Check.Equal(Vector3.Zero, field.SampleAtCenter(calm));
        Check.Equal(new Vector3(0, -1, 4), field.SampleAtCenter(fine));
        Check.Equal(new Vector3(10, 0, 0), empty.SampleAtCenter(fine));
        Span<FlowStep> trace = stackalloc FlowStep[2];
        var observation = field.Inspect(lattice.GetCenter(fine), trace);
        Check.Equal(owner, observation.Owner);
        Check.Equal(true, observation.HasLocalBacking && observation.Truncated);
        Check.Equal(4, observation.Total);
        Check.Equal(2, observation.Written);
        Check.Equal(new FlowStep(2, FlowOperationKind.Additive, new(-2, 0, 0), new(10, 0, 0), new(8, 0, 0)), trace[0]);
        Check.Equal(new FlowStep(3, FlowOperationKind.Additive, new(-3, 0, 0), new(8, 0, 0), new(5, 0, 0)), trace[1]);
        Check.Equal(new Vector3(0, -1, 4), observation.Velocity);

        var changed = field.SetDelta(owner, new(1, 0, 0));
        Check.Equal(new Vector3(8, 0, 0), changed.SampleAtCenter(lattice.GetChild(child, 1)));
        Check.Equal(field.SampleAtCenter(fine), changed.SampleAtCenter(fine));
        var detached = changed.RemoveOperation(absolute);
        Check.Equal(new Vector3(8, -1, 0), detached.SampleAtCenter(fine));
        Check.Equal(true, ReferenceEquals(detached, detached.RemoveOperation(absolute)));
        var cleared = detached.ClearSubtree(child);
        Check.Equal(new Vector3(11, 0, 0), cleared.SampleAtCenter(fine));
        Check.Equal(new Vector3(8, -1, 0), detached.SampleAtCenter(fine));
        Check.Equal(0, cleared.RemoveOperation(owner).OwnerCount);
        var sequential = empty.Apply([new(owner, FlowEditKind.SetDelta, Vector3.One), new(owner, FlowEditKind.SetDelta, Vector3.UnitX),
            new(owner, FlowEditKind.SetAbsolute, Vector3.Zero), new(owner, FlowEditKind.SetAbsolute, Vector3.One),
            new(owner, FlowEditKind.SetDelta, Vector3.UnitZ)]);
        Check.Equal(new Vector3(10, 0, 1), sequential.SampleAtCenter(fine));
        Check.Equal(1L, LocalFlowField.MeasureStorage([sequential]).OperationNodes);
        var zeroDelta = empty.SetDelta(owner, default);
        Check.Equal(1, zeroDelta.Inspect(lattice.GetCenter(owner)).Total);
        Check.Equal(p.SampleAtCenter(owner), zeroDelta.SampleAtCenter(owner));
    }

    public static void ReplacementAndSampling() => ReplacementAndSampling(LocalFlowLayout.Explicit);
    internal static void ReplacementAndSampling(LocalFlowLayout layout)
    {
        var lattice = new DomainLattice(9, 6, 5, 8);
        var region = new CellAddress(new(-1, 0, 1), new(1, 1, 1), 1);
        var origin = lattice.GetBounds(region).Min;
        var a = new DomainPoint(origin.X + .5, origin.Y + .5, origin.Z + .5);
        var b = new DomainPoint(origin.X + 20, origin.Y + .5, origin.Z + .5);
        var c = new DomainPoint(origin.X + .25, origin.Y + 9, origin.Z + .5);
        var prevailing = new FlowField(FlowSource.Uniform(lattice, new(10, 0, 0), region), 2, 8, 8);
        var aOwner = prevailing.ResolveOwnership(a);
        var bOwner = prevailing.ResolveOwnership(b);
        var old = new LocalFlowField(prevailing, layout).SetDelta(aOwner, new(-4, 0, 0)).SetAbsolute(bOwner, new(2, 0, 0));
        var replacement = prevailing.WithSource(FlowSource.Uniform(lattice, new(15, 0, 0)));
        var current = old.WithPrevailing(replacement);
        Check.Equal(new Vector3(6, 0, 0), old.Sample(a));
        Check.Equal(new Vector3(11, 0, 0), current.Sample(a));
        Check.Equal(new Vector3(2, 0, 0), current.Sample(b));
        Check.Equal(new Vector3(15, 0, 0), current.Sample(c));
        Check.Equal(1, LocalFlowField.MeasureStorage([old, current]).Directories);
        Check.Throws<ArgumentException>(() => old.WithPrevailing(replacement.WithOwnershipDepth(3)));
        Check.Throws<ArgumentException>(() => old.WithPrevailing(new(FlowSource.Uniform(new(9, 6, 5, 8), default), 2, 8, 8)));
        Check.Throws<ArgumentOutOfRangeException>(() => old.WithPrevailing(prevailing.WithSource(FlowSource.Uniform(lattice, default, aOwner))));
        var refined = old.SetDelta(lattice.Resolve(a, 7), Vector3.UnitY);
        Check.Throws<ArgumentException>(() => refined.WithPrevailing(prevailing.WithResidualLimit(6)));
        Check.Equal(refined.Sample(a), refined.WithPrevailing(prevailing.WithResidualLimit(7)).Sample(a));
        Check.Throws<ArgumentOutOfRangeException>(() => old.SetDelta(region, Vector3.One));
        Check.Throws<ArgumentOutOfRangeException>(() => old.SetDelta(lattice.Resolve(a, 9), Vector3.One));
        Check.Equal(old.Sample(a), old.WithSamplingDepth(2).Evaluate(a));
        Check.Equal(1, LocalFlowField.MeasureStorage([old, old.WithSamplingDepth(3)]).Directories);
        Check.Throws<ArgumentOutOfRangeException>(() => old.WithSamplingDepth(0).Evaluate(default));
        Check.Throws<ArgumentOutOfRangeException>(() => old.Sample(lattice.GetBounds(region).Max));
        Check.Throws<ArgumentOutOfRangeException>(() => old.Sample(new(double.NaN, 0, 0)));

        var oldIndex = old.Locate(a);
        Check.Equal(old.Sample(a), old.SampleIndex(oldIndex));
        Check.Throws<ArgumentException>(() => current.SampleIndex(oldIndex));
        Check.Throws<ArgumentException>(() => old.SampleIndex(default));
        DomainPoint[] input = [b, a, c, a];
        Vector3[] expected = [new(2, 0, 0), new(11, 0, 0), new(15, 0, 0), new(11, 0, 0)];
        var output = new Vector3[5];
        output[^1] = Vector3.One;
        current.SamplePositions(input, output);
        Check.Equal(true, expected.AsSpan().SequenceEqual(output.AsSpan(0, 4)));
        Check.Equal(Vector3.One, output[^1]);
        Array.Clear(output);
        current.SampleAddresses(input.Select(q => lattice.Resolve(q, 9)).ToArray(), output);
        Check.Equal(true, expected.AsSpan().SequenceEqual(output.AsSpan(0, 4)));
        Array.Clear(output);
        current.SampleIndices(input.Select(current.Locate).ToArray(), output);
        Check.Equal(true, expected.AsSpan().SequenceEqual(output.AsSpan(0, 4)));
        Check.Throws<ArgumentException>(() => old.SamplePositions(input, new Vector3[3]));
        Array.Fill(output, Vector3.One);
        Check.Throws<ArgumentOutOfRangeException>(() => old.SamplePositions([b, new(double.PositiveInfinity, 0, 0)], output));
        Check.Equal(new Vector3(2, 0, 0), output[0]);
        Check.Equal(Vector3.One, output[1]);
    }

    public static void NumericsAndDeepAddressing() => NumericsAndDeepAddressing(LocalFlowLayout.Explicit);
    internal static void NumericsAndDeepAddressing(LocalFlowLayout layout)
    {
        var lattice = new DomainLattice(30, 8, 5, 10);
        var fineIndex = new GridPoint(DomainLattice.MinFinestCoordinate, DomainLattice.MaxFinestCoordinateExclusive - 1, -1);
        var address = lattice.ResolveFinest(fineIndex, 30);
        var p = new FlowField(FlowSource.Uniform(lattice, new(16777216, 0, 0)), 0, 30, 30);
        var implicitField = new LocalFlowField(p, layout);
        var owner = p.ResolveOwnership(fineIndex);
        var nearParent = lattice.ResolveFinest(fineIndex, 29);
        var deep = implicitField.SetDelta(owner, Vector3.UnitX).SetDelta(nearParent, Vector3.UnitX).SetDelta(address, new(-16777216, 0, 0));
        Check.Equal(Vector3.Zero, deep.SampleAtCenter(address));
        Check.Equal(new Vector3(16777216, 0, 0), deep.SampleAtCenter(lattice.ResolveFinest(fineIndex with { X = fineIndex.X + 1 }, 30)));
        var backing = LocalFlowField.MeasureStorage([deep]);
        bool compressed = layout == LocalFlowLayout.Compressed;
        Check.Equal(compressed ? 0L : 28L, backing.RoutingNodes);
        Check.Equal(compressed ? 28L : 0L, backing.SkippedLevels);
        Check.Equal(3L, backing.OperationNodes);
        Check.Equal(compressed ? 2L : 30L, backing.ChildReferences);
        Check.Equal(0L, LocalFlowField.MeasureStorage([implicitField]).OwnerEntries);
        var sign = deep.SetAbsolute(owner, new(-0f, 0, 0));
        Check.Equal(int.MinValue, BitConverter.SingleToInt32Bits(sign.SampleAtCenter(owner).X));
        var opposite = sign.SetAbsolute(owner, Vector3.Zero);
        Check.Equal(0, BitConverter.SingleToInt32Bits(opposite.SampleAtCenter(owner).X));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.SetDelta(address, new(float.NaN, 0, 0)));
        var magnitude = new Vector3(float.MaxValue, 0, 0);
        var large = new LocalFlowField(p.WithSource(FlowSource.Uniform(lattice, magnitude)), layout);
        Check.Throws<OverflowException>(() => large.SetDelta(address, magnitude));
        var valid = large.Apply([new(address, FlowEditKind.SetDelta, magnitude), new(address, FlowEditKind.SetAbsolute, -magnitude)]);
        Check.Equal(-magnitude, valid.SampleAtCenter(address));
        var old = implicitField.SetDelta(address, magnitude);
        Check.Throws<OverflowException>(() => old.WithPrevailing(large.Prevailing));
        Check.Equal(magnitude, old.SampleAtCenter(address));
        var all = implicitField;
        for (int depth = 0; depth <= 30; depth++) all = all.SetDelta(lattice.ResolveFinest(fineIndex, depth), new(0, .5f, 0));
        Check.Equal(new Vector3(16777216, 15.5f, 0), all.SampleAtCenter(address));
        Check.Equal(31, all.Inspect(lattice.GetCenter(address)).Total);
        Check.Equal(0, all.ClearSubtree(owner).OwnerCount);
    }

    public static void Randomized() => Randomized(LocalFlowLayout.Explicit);
    internal static void Randomized(LocalFlowLayout layout)
    {
        const int depth = 5;
        var lattice = new DomainLattice(depth, 5, 4, 7);
        var prev = new FlowField(FlowSource.Uniform(lattice, new(4, -2, 8)), 1, depth, depth);
        var field = new LocalFlowField(prev, layout);
        var map = new Dictionary<CellAddress, FlowEdit>();
        var random = new Random(1704);
        var history = new List<(LocalFlowField View, Dictionary<CellAddress, FlowEdit> Map)>();
        for (int epoch = 0; epoch < 9; epoch++)
        {
            var edits = new FlowEdit[128];
            for (int i = 0; i < edits.Length; i++)
            {
                int d = random.Next(1, depth + 1);
                var address = new CellAddress(new(random.Next(-2, 3), -1, 0),
                    new(random.Next(1 << d), random.Next(1 << d), random.Next(1 << d)), d);
                var kind = (FlowEditKind)random.Next(4);
                var value = kind is FlowEditKind.SetDelta or FlowEditKind.SetAbsolute
                    ? new Vector3(random.Next(-7, 8) * .25f, random.Next(-8, 9), random.Next(-7, 8) * .125f) : default;
                edits[i] = new(address, kind, value);
                if (kind == FlowEditKind.ClearSubtree)
                {
                    foreach (var cell in map.Keys.Where(cell => Contains(address, cell)).ToArray()) map.Remove(cell);
                }
                else if (kind == FlowEditKind.RemoveOperation) map.Remove(address);
                else map[address] = edits[i];
            }
            field = field.Apply(edits);
            history.Add((field, new(map)));
        }
        foreach (var (snapshot, operations) in history)
        {
            Check.Equal((long)operations.Count, LocalFlowField.MeasureStorage([snapshot]).OperationNodes);
            var oracle = operations.Values.OrderBy(op => op.Address.Depth).ToArray();
            var locations = operations.Keys.Select(a => new CellAddress(a.Root, new(
                a.Local.X << (depth - a.Depth), a.Local.Y << (depth - a.Depth), a.Local.Z << (depth - a.Depth)), depth)).ToList();
            for (int i = 0; i < 1024; i++)
                locations.Add(new(new(random.Next(-3, 4), -1, 0), new(random.Next(32), random.Next(32), random.Next(32)), depth));
            foreach (var cell in locations)
            {
                var expected = new Vector3(4, -2, 8);
                foreach (var operation in oracle)
                    if (Contains(operation.Address, cell)) expected = operation.Kind == FlowEditKind.SetAbsolute ? operation.Value :
                        new((float)((double)expected.X + operation.Value.X), (float)((double)expected.Y + operation.Value.Y), (float)((double)expected.Z + operation.Value.Z));
                Check.Equal(expected, snapshot.SampleAtCenter(cell));
            }
        }

        static bool Contains(CellAddress parent, CellAddress cell)
        {
            int shift = cell.Depth - parent.Depth;
            if (shift < 0 || parent.Root != cell.Root) return false;
            long side = 1L << shift;
            return cell.Local.X / side == parent.Local.X && cell.Local.Y / side == parent.Local.Y && cell.Local.Z / side == parent.Local.Z;
        }
    }

    public static void Concurrent() => Concurrent(LocalFlowLayout.Explicit);
    internal static void Concurrent(LocalFlowLayout layout)
    {
        var lattice = new DomainLattice(9, 5, 6, 7);
        var p = new FlowField(FlowSource.Uniform(lattice, Vector3.UnitZ), 2, 8, 8);
        var a = new CellAddress(new(-1, 0, 0), new(1, 1, 1), 2);
        var b = new CellAddress(new(197, -27, 1), new(1, 1, 1), 2);
        var old = new LocalFlowField(p, layout).SetAbsolute(a, Vector3.UnitX).SetDelta(b, Vector3.UnitX);
        var aPoint = lattice.GetCenter(a);
        var bPoint = lattice.GetCenter(b);
        var current = old;
        using var gate = new Barrier(5);
        var readers = Enumerable.Range(0, 4).Select(slot => Task.Factory.StartNew(() =>
        {
            gate.SignalAndWait();
            var held = old.WithSamplingDepth(3 + slot);
            var index = held.Locate(aPoint);
            for (int i = 0; i < 1024; i++)
            {
                Check.Equal(Vector3.UnitX, held.SampleIndex(index));
                Check.Equal(Vector3.UnitX, held.Evaluate(aPoint));
                var view = Volatile.Read(ref current);
                var y = view.Sample(aPoint).Y;
                Check.Equal(y, view.Sample(bPoint).Y);
                Check.Equal(true, y is >= 0 and <= 32);
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
        gate.SignalAndWait();
        for (int i = 1; i <= 32; i++)
            Volatile.Write(ref current, old.Apply([new(a, FlowEditKind.SetAbsolute, new(0, i, 0)), new(b, FlowEditKind.SetAbsolute, new(0, i, 0))]));
        Task.WaitAll(readers);
        Check.Equal(Vector3.UnitX, old.Sample(aPoint));
        Check.Equal(new Vector3(0, 32, 0), current.Sample(aPoint));
    }
}
