using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab;
using SpatialLab.Flow;

internal static class LocalFlowCompressionTests
{
    public static void Contracts()
    {
        LocalFlowTests.Precedence(LocalFlowLayout.Compressed);
        LocalFlowTests.ReplacementAndSampling(LocalFlowLayout.Compressed);
        LocalFlowTests.NumericsAndDeepAddressing(LocalFlowLayout.Compressed);
    }

    public static void Transitions()
    {
        var lattice = new DomainLattice(30, 6, 4, 8);
        var p = new FlowField(FlowSource.Uniform(lattice, new(4, 2, -1)), 0, 30, 30);
        var origin = new CellAddress(new(-3, 12, -7), default, 0);
        var empty = new LocalFlowField(p, LocalFlowLayout.Compressed);
        for (int depth = 0; depth <= 30; depth++)
        {
            long m = (1L << depth) - 1;
            var target = new CellAddress(origin.Root, new(m, m >> 1, m ^ (m >> 1)), depth);
            var one = empty.SetDelta(target, Vector3.UnitY);
            var backing = LocalFlowField.MeasureStorage([one]);
            Check.Equal(1L, backing.OperationNodes);
            Check.Equal(0L, backing.RoutingNodes);
            Check.Equal(depth > 0 ? 1L : 0L, backing.CompressedPaths);
            Check.Equal((long)depth, backing.SkippedLevels);
            var exact = one.InspectTraversal(lattice.GetCenter(target));
            Check.Equal(new Vector3(4, 3, -1), exact.Observation.Velocity);
            Check.Equal(depth, exact.Work.LogicalLevels);
            Check.Equal(depth > 0 ? 2 : 1, exact.Work.PhysicalNodes);
            if (depth == 0) continue;
            var late = target with { Local = target.Local with { X = target.Local.X ^ 1 } };
            var early = target with { Local = target.Local with { Z = target.Local.Z ^ (1L << (depth - 1)) } };
            var lateTrace = one.InspectTraversal(lattice.GetCenter(late));
            Check.Equal(1, lateTrace.Work.PrefixMisses);
            Check.Equal(depth - 1, lateTrace.Work.LogicalLevels);
            Check.Equal(0, one.InspectTraversal(lattice.GetCenter(early)).Work.LogicalLevels);
            Check.Equal(new Vector3(4, 2, -1), lateTrace.Observation.Velocity);
            Check.Equal(true, ReferenceEquals(one, one.ClearSubtree(late)));
            Check.Equal(true, ReferenceEquals(one, one.SetDelta(target, Vector3.UnitY)));
        }

        var deep = new CellAddress(origin.Root, new(91731511, 109, 822156761), 30);
        var inside = AtAncestor(deep, 9);
        var earlyFork = deep with { Local = deep.Local with { Z = deep.Local.Z ^ (1L << 29) } };
        var lateFork = deep with { Local = deep.Local with { X = deep.Local.X ^ 1 } };
        var separate = deep with { Root = new(660103, -1521, 19) };
        FlowEdit[] edits = [
            new(deep, FlowEditKind.SetAbsolute, new(-0f, 5, 1)),
            new(inside, FlowEditKind.SetDelta, new(6, 0, 0)),
            new(earlyFork, FlowEditKind.SetDelta, Vector3.UnitZ),
            new(lateFork, FlowEditKind.SetAbsolute, Vector3.Zero),
            new(separate, FlowEditKind.SetAbsolute, Vector3.UnitY),
            new(inside, FlowEditKind.RemoveOperation),
            new(AtAncestor(earlyFork, 3), FlowEditKind.ClearSubtree),
            new(deep, FlowEditKind.SetAbsolute, Vector3.UnitX),
            new(lateFork, FlowEditKind.RemoveOperation),
            new(AtAncestor(deep, 17), FlowEditKind.ClearSubtree),
            new(separate, FlowEditKind.RemoveOperation),
            new(inside, FlowEditKind.SetAbsolute, Vector3.UnitZ),
            new(deep, FlowEditKind.SetDelta, Vector3.UnitY)
        ];
        var points = new[] { deep, earlyFork, lateFork, separate, inside, origin, AtAncestor(deep, 20) }.Select(lattice.GetCenter).ToArray();
        var explicitView = new LocalFlowField(p);
        var compressedView = empty;
        var retained = new List<(LocalFlowField Reference, LocalFlowField Compressed)>();
        int splits = 0, recompressions = 0;
        foreach (var edit in edits)
        {
            retained.Add((explicitView, compressedView));
            explicitView = explicitView.Apply([edit]);
            compressedView = compressedView.ApplyWithDiagnostics([edit], out var work);
            splits += (int)work.Splits;
            recompressions += (int)work.Recompressions;
            Equivalent(explicitView, compressedView, points);
        }
        Check.Equal(true, splits >= 3 && recompressions >= 2);
        foreach (var (reference, compressed) in retained) Equivalent(reference, compressed, points);
        Check.Equal(0, retained[11].Compressed.OwnerCount);
        Check.Equal(2L, LocalFlowField.MeasureStorage([compressedView]).OperationNodes);
        Check.Throws<ArgumentException>(() => compressedView.WithPrevailing(p.WithResidualLimit(29)));
        var changed = p.WithSource(FlowSource.Uniform(lattice, new(8, -2, 7)));
        Equivalent(explicitView.WithPrevailing(changed), compressedView.WithPrevailing(changed), points);
    }

    public static void Randomized()
    {
        LocalFlowTests.Randomized(LocalFlowLayout.Compressed);
        var lattice = new DomainLattice(30, 6, 5, 9);
        const int ownerDepth = 3;
        var p = new FlowField(FlowSource.Uniform(lattice, new(8, -6, 4)), ownerDepth, 30, 25);
        var a = new LocalFlowField(p);
        var b = new LocalFlowField(p, LocalFlowLayout.Compressed);
        var random = new Random(82479);
        var retained = new List<(LocalFlowField A, LocalFlowField B)>();
        var probes = new List<DomainPoint>();
        var baseAddress = new CellAddress(new(-131, 18, -28), new(61_890_822, 34_149_874, 877_489_381), 30);
        for (int batch = 0; batch < 24; batch++)
        {
            var edit = new FlowEdit[25];
            for (int i = 0; i < edit.Length; i++)
            {
                int fork = random.Next(0, 30 - ownerDepth), depth = random.Next(ownerDepth, 31);
                var neighbor = baseAddress with { Local = new(baseAddress.Local.X ^ (1L << fork),
                    baseAddress.Local.Y ^ (1L << random.Next(0, 30 - ownerDepth)), baseAddress.Local.Z) };
                var cell = AtAncestor(i % 3 == 0 ? baseAddress : neighbor, depth);
                var kind = (FlowEditKind)random.Next(4);
                Vector3 value = kind is FlowEditKind.ClearSubtree or FlowEditKind.RemoveOperation
                    ? default : new(i % 2 == 0 ? +0f : -0f, random.Next(-20, 21) * .5f, random.Next(-20, 21) * .125f);
                edit[i] = new(cell, kind, value);
                probes.Add(lattice.GetCenter(cell));
                probes.Add(lattice.GetCenter(neighbor));
            }
            a = a.Apply(edit);
            b = b.Apply(edit);
            if ((batch & 3) == 0) retained.Add((a, b));
            Equivalent(a, b, probes.ToArray());
        }
        foreach (var (before, compressed) in retained) Equivalent(before, compressed, probes.ToArray());
    }

    public static void ReadersAndLifetime()
    {
        LocalFlowTests.Concurrent(LocalFlowLayout.Compressed);
        var lattice = new DomainLattice(30, 5, 6, 7);
        var p = new FlowField(FlowSource.Uniform(lattice, Vector3.UnitX), 0, 30, 30);
        var address = new CellAddress(new(-10, 0, 7), new(50019, 773, 682888), 30);
        var retired = Create(p, address, out var current);
        for (int attempt = 0; attempt < 4 && retired.IsAlive; attempt++) GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true);
        Check.Equal(false, retired.IsAlive);
        Check.Equal(Vector3.UnitY, current.SampleAtCenter(address));

        var fork = address with { Local = address.Local with { Z = address.Local.Z ^ 1 } };
        var probe = lattice.GetCenter(address);
        var sibling = lattice.GetCenter(fork);
        var held = new LocalFlowField(p, LocalFlowLayout.Compressed).SetDelta(address, Vector3.UnitY);
        var context = held.Locate(probe);
        var published = held;
        using var ready = new Barrier(5);
        var readers = Enumerable.Range(0, 4).Select(_ => Task.Factory.StartNew(() =>
        {
            ready.SignalAndWait();
            for (int i = 0; i < 1500; i++)
            {
                var snapshot = Volatile.Read(ref published);
                var a = snapshot.Sample(probe);
                var b = snapshot.Sample(sibling);
                Check.Equal(true, (a == Vector3.UnitX + Vector3.UnitY && b == Vector3.UnitX) ||
                    (a == Vector3.UnitZ && b == Vector3.Zero));
                Check.Equal(Vector3.UnitX + Vector3.UnitY, held.SampleIndex(context));
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
        ready.SignalAndWait();
        for (int i = 0; i < 64; i++)
        {
            Volatile.Write(ref published, published.Apply([new(address, FlowEditKind.SetAbsolute, Vector3.UnitZ),
                new(fork, FlowEditKind.SetAbsolute, Vector3.Zero)]));
            Volatile.Write(ref published, published.Apply([new(address, FlowEditKind.SetDelta, Vector3.UnitY),
                new(fork, FlowEditKind.RemoveOperation)]));
        }
        Task.WaitAll(readers);
        Check.Equal(Vector3.UnitX + Vector3.UnitY, published.Sample(probe));
        Check.Equal(1L, LocalFlowField.MeasureStorage([published]).CompressedPaths);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference Create(FlowField p, CellAddress a, out LocalFlowField current)
        {
            var old = new LocalFlowField(p, LocalFlowLayout.Compressed).SetAbsolute(a, Vector3.UnitZ);
            current = old.SetAbsolute(a, Vector3.UnitY);
            return new(old);
        }
    }

    private static void Equivalent(LocalFlowField a, LocalFlowField b, DomainPoint[] probes)
    {
        Check.Equal(a.OwnerCount, b.OwnerCount);
        Span<FlowStep> explicitSteps = stackalloc FlowStep[31];
        Span<FlowStep> compressedSteps = stackalloc FlowStep[31];
        var explicitBatch = new Vector3[probes.Length];
        var compressedBatch = new Vector3[probes.Length];
        a.SamplePositions(probes, explicitBatch);
        b.SamplePositions(probes, compressedBatch);
        for (int i = 0; i < probes.Length; i++)
        {
            var p = probes[i];
            AssertBits(explicitBatch[i], compressedBatch[i]);
            AssertBits(a.Evaluate(p), b.Evaluate(p));
            AssertBits(a.SampleIndex(a.Locate(p)), b.SampleIndex(b.Locate(p)));
            var left = a.Inspect(p, explicitSteps);
            var right = b.Inspect(p, compressedSteps);
            Check.Equal(left.Owner, right.Owner);
            Check.Equal(left.Total, right.Total);
            Check.Equal(left.HasLocalBacking, right.HasLocalBacking);
            for (int step = 0; step < left.Total; step++)
            {
                Check.Equal(explicitSteps[step].Depth, compressedSteps[step].Depth);
                Check.Equal(explicitSteps[step].Kind, compressedSteps[step].Kind);
                AssertBits(explicitSteps[step].Value, compressedSteps[step].Value);
                AssertBits(explicitSteps[step].Inherited, compressedSteps[step].Inherited);
                AssertBits(explicitSteps[step].Resolved, compressedSteps[step].Resolved);
            }
        }
    }

    private static void AssertBits(Vector3 a, Vector3 b)
    {
        Check.Equal(BitConverter.SingleToInt32Bits(a.X), BitConverter.SingleToInt32Bits(b.X));
        Check.Equal(BitConverter.SingleToInt32Bits(a.Y), BitConverter.SingleToInt32Bits(b.Y));
        Check.Equal(BitConverter.SingleToInt32Bits(a.Z), BitConverter.SingleToInt32Bits(b.Z));
    }

    private static CellAddress AtAncestor(CellAddress cell, int depth)
    {
        int shift = cell.Depth - depth;
        return new(cell.Root, new(cell.Local.X >> shift, cell.Local.Y >> shift, cell.Local.Z >> shift), depth);
    }
}
