using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal static class NativeCompositionTests
{
    private const RayOptions Combined = RayOptions.PreparedSigns | RayOptions.MovingMorton | RayOptions.AxisRows | RayOptions.ChildTables;

    public static void DeepAuthorityAndProofs()
    {
        const int depth = 30;
        var lattice = new DomainLattice(depth, depth, depth, depth);
        var key = new GridPoint(-1, 0, 0);
        var root = new CellAddress(key, default, 0);
        var left = new GridPoint(-1, 0, 0);
        var lost = lattice.ResolveFinest(left, depth);
        var other = lattice.ResolveFinest(new(-2, 1, 1), depth);
        var hit = lattice.ResolveFinest(default, depth);
        var ray = new VoxelRay(new(-.5, .5, .5), new(1, 0, 0), 8);
        var tied = new VoxelRay(new(-1, -1, -1), new(1, 1, 1), 8);
        UInt128 volume = UInt128.One << (depth * 3);
        UInt128 width = UInt128.One << depth;
        UInt128 moment = volume * (width - 1) / 2;
        foreach (var layout in Enum.GetValues<UniformLayout>())
        foreach (var backing in Enum.GetValues<UniformBacking>())
        foreach (bool retain in new[] { false, true })
        {
            var writer = new BatchedUniformBrickGrid(lattice, layout, reuseScratch: retain, maskSummaries: true, backing: backing);
            var baseline = new UniformBrickGrid(lattice, layout);
            Apply(root, CoverageKind.Full);
            Apply(hit, CoverageKind.Full);
            var initial = writer.Publish();
            baseline.Publish();
            Apply(lost, CoverageKind.Unavailable);
            Apply(other, CoverageKind.Empty);
            Check.Equal(PointOccupancy.Occupied, initial.GetCell(left));
            Check.Equal(PointOccupancy.Nonresident, writer.GetStagedCell(left));
            var held = writer.Publish();
            var scalar = baseline.Publish();
            Check.Equal(scalar.Bounds, held.Bounds);
            Check.Equal((BigInteger)volume - 1, held.OccupiedCells);
            var aggregate = new AggregateReader(AggregateIdentity.Backing, 1024);
            var measured = aggregate.Read(new(held), root, AggregateKind.Moments, out _);
            Check.Equal(volume - 2, measured.Occupied);
            Check.Equal(UInt128.One, measured.Unavailable);
            Check.Equal(moment - (width - 1) - (width - 2), measured.X);
            Check.Equal(moment - 1, measured.Y);
            Check.Equal(moment - 1, measured.Z);
            Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident,
                new WorldVoxelHit(default, new RayInterval(.5, 1.5))), held.Query(ray, RayQuery.Closest, options: Combined));
            Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete), held.Query(ray, RayQuery.Any, options: RayOptions.OctantCull));
            foreach (var probe in new[] { ray, tied, ray with { Origin = new(1, .5, .5), Direction = new(-1, 0, 0) } })
            foreach (var option in new[] { RayOptions.AxisRows, RayOptions.OctantCull, Combined })
            foreach (var query in Enum.GetValues<RayQuery>())
            foreach (int cap in new[] { 0, 27, 29, depth })
            foreach (int work in new[] { 0, 1, 12, int.MaxValue })
            {
                var trace = new TreeRayTrace(0, 0);
                var referenceTrace = new TreeRayTrace(0, 0);
                Check.Equal(scalar.Query(probe, query, cap, work, referenceTrace), held.Query(probe, query, cap, work, trace, option));
                Check.Equal(referenceTrace.RootTests, trace.RootTests);
                Check.Equal(referenceTrace.ChildTests, trace.ChildTests);
            }
            var reads = Task.Run(() =>
            {
                for (int i = 0; i < 256; i++)
                {
                    Check.Equal(measured, aggregate.Read(new(held), root, AggregateKind.Moments, out _));
                    Check.Equal(QueryStop.Nonresident, held.Query(ray, RayQuery.Closest, options: Combined).Stop);
                }
            });
            Apply(root, CoverageKind.Empty);
            Check.Equal(PointOccupancy.Empty, writer.Publish().GetCell(left));
            Apply(root, CoverageKind.Full);
            Check.Equal(PointOccupancy.Occupied, writer.Publish().GetCell(left));
            reads.GetAwaiter().GetResult();
            if (!retain)
                Check.Equal(0L, writer.ScratchBytes);

            void Apply(CellAddress address, CoverageKind kind)
            {
                writer.SetRegion(address, kind);
                baseline.SetRegion(address, kind);
            }
        }
    }

    public static void CancellationAndContext()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var root = new CellAddress(default, default, 0);
        var point = lattice.ResolveFinest(default, 7);
        foreach (var layout in Enum.GetValues<UniformLayout>())
        foreach (var backing in Enum.GetValues<UniformBacking>())
        foreach (var policy in new[] { AggregatePolicy.OnDemand, AggregatePolicy.Cached, AggregatePolicy.Batched, AggregatePolicy.Hybrid })
        foreach (var identity in Enum.GetValues<AggregateIdentity>())
        {
            var writer = new BatchedUniformBrickGrid(lattice, layout, maskSummaries: true, backing: backing);
            Check.Throws<ArgumentException>(() => new AggregateMaintenance(writer, AggregatePolicy.Eager, identity, 1024));
            var coordinator = new AggregateMaintenance(writer, policy, identity, 1024);
            coordinator.SetBrick(new(0, 0, 0), new(1));
            coordinator.SetBrick(new(16, 0, 0), new(1));
            var before = coordinator.Publish(out _, out _);
            var expected = new RegionAggregate(2, 0, 2, 64, 0, 0);
            Check.Equal(expected, coordinator.Reader.Read(before, root, AggregateKind.Moments, out _));
            coordinator.SetRegion(point, CoverageKind.Empty);
            coordinator.SetRegion(point, CoverageKind.Full);
            var canceled = coordinator.Publish(out _, out var maintenance);
            Check.Equal(before, canceled);
            Check.Equal(0L, maintenance.Computations);
            Check.Equal(0L, writer.LastBatch.Writes.BranchesWritten);

            var provider = AggregateProvider.Create(3);
            var frame = new ComponentFrame(5, provider);
            Check.Equal(new ComponentAggregate(2, 0, 16), coordinator.Reader.ReadComponent(before, default, frame, out _));
            var shifted = frame with { Base = 7, Provider = provider.ChangeUnrelated() };
            Check.Equal(new ComponentAggregate(2, 0, 20), coordinator.Reader.ReadComponent(canceled, default, shifted, out var reused));
            if (policy != AggregatePolicy.OnDemand)
                Check.Equal(1L, reused.RelativeReads);
            var changed = shifted with { Provider = provider.SetDelta(6), AbsoluteChild = 0, Absolute = 2 };
            Check.Equal(new ComponentAggregate(2, 0, 15), coordinator.Reader.ReadComponent(canceled, default, changed, out _));
            coordinator.SetRegion(point, CoverageKind.Unavailable);
            var after = coordinator.Publish(out _, out _);
            Check.Equal(new ComponentAggregate(1, 1, 13), coordinator.Reader.ReadComponent(after, default, changed, out _));
            Check.Equal(expected, coordinator.Reader.Read(before, root, AggregateKind.Moments, out _));
            Check.Equal(1L, writer.LastBatch.DirtyTerminals);
        }
        foreach (var backing in Enum.GetValues<UniformBacking>())
        {
            var (owner, sidecar, reference) = DropHistoricalBacking(lattice, backing);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Check.Equal(false, reference.IsAlive);
            Check.Equal(BigInteger.Zero, owner.Published.OccupiedCells);
            GC.KeepAlive(sidecar);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (BatchedUniformBrickGrid, AggregateMaintenance, WeakReference) DropHistoricalBacking(DomainLattice lattice, UniformBacking backing)
    {
        var root = new CellAddress(default, default, 0);
        var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, maskSummaries: true, backing: backing);
        var sidecar = new AggregateMaintenance(writer, AggregatePolicy.Cached, AggregateIdentity.Backing, 128);
        sidecar.SetBrick(default, new(1));
        var original = sidecar.Publish(out _, out _);
        sidecar.Reader.Read(original, root, AggregateKind.Moments, out _);
        sidecar.SetRegion(root, CoverageKind.Empty);
        sidecar.Publish(out _, out _);
        return (writer, sidecar, new WeakReference(original.RootIdentity(default)));
    }
}
