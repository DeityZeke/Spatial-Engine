using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

internal static class WindIntegrationTests
{
    public static void SeamAndCadence()
    {
        var unit = new DomainBounds(default, new(1, 1, 1));
        DomainPoint[] particle = [default];
        WindAdvection.AdvanceUniform(particle, new(-float.Epsilon, 0, 0), unit, 1);
        Check.Equal(new DomainPoint(Math.BitDecrement(1), 0, 0), particle[0]);
        double scale = Math.ScaleB(1, 1020);
        particle[0] = new(10 * scale, 0, 0);
        WindAdvection.AdvanceUniform(particle, default, new(new(-12 * scale, 0, 0), new(-9 * scale, 1, 1)), 0);
        Check.Equal(new DomainPoint(-11 * scale, 0, 0), particle[0]);
        particle[0] = new(1, 0, 0);
        WindAdvection.AdvanceUniform(particle, default, unit, 0);
        Check.Equal(default, particle[0]);

        var cadence = new WindRefreshCadence(3);
        double large = Math.ScaleB(1, 53);
        Check.Equal(true, cadence.Select(large).Refreshed);
        Check.Equal(false, cadence.Select(large + 2).Refreshed);
        Check.Equal(true, cadence.Select(large + 4).Refreshed);
        Check.Equal(false, cadence.Select(large + 4).Refreshed);
        Check.Equal(true, cadence.Select(large).Refreshed);
        cadence.SetInterval(double.MaxValue);
        cadence.Select(double.MaxValue / 2);
        Check.Equal(false, cadence.Select(double.MaxValue).Refreshed);
        Check.Throws<ArgumentOutOfRangeException>(() => cadence.Select(double.NaN));
    }

    public static void DomainLimitedProbes()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        long edge = DomainLattice.MaxFinestCoordinateExclusive;
        var world = new OccupancyWorld(lattice);
        world.StageCell(new(edge - 2, 2, 8), true);
        var field = new WindField(lattice, WindSource.Constant(new(4, 0, 0)), 3);
        var shelter = new WindShelter(field, world.Publish(), new(12), new(.25f), WindSampling.Direct);
        var directional = new WindDirectional(shelter, new(12, 2), new(.5f));
        Span<WindDirectionalProbe> probes = stackalloc WindDirectionalProbe[WindDirectional.MaxDirectionalRays];
        DomainPoint origin = new(edge - 5.5, 2.5, 8.5);
        var result = directional.Inspect(origin, 0, probes, out int written);
        Check.Equal(WindBarrier.Forward, result.Barrier);
        Check.Equal(WindCandidate.Left | WindCandidate.Right, result.Unresolved);
        Check.Equal(WindCandidate.None, result.Clear);
        Check.Equal(Vector3.Zero, result.Correction);
        Check.Equal(6, written);
        Check.Equal(RayProof.Hit, probes[1].Evidence!.Value.Proof);
        Check.Equal(false, probes[1].DomainLimited);
        Check.Equal(RayProof.Miss, probes[3].Evidence!.Value.Proof);
        Check.Equal(true, probes[3].DomainLimited);
        Check.Equal(true, probes[5].DomainLimited);
        var endingAtFace = new WindDirectional(shelter, new(5.5, 2), new(.5f));
        result = endingAtFace.Inspect(origin, 0, probes, out _);
        Check.Equal(WindCandidate.Left | WindCandidate.Right, result.Clear);
        Check.Equal(WindCandidate.None, result.Unresolved);
    }

    public static void BindingFailure()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var constant = new WindField(lattice, WindSource.Constant(Vector3.UnitX), 3);
        var texture = constant.WithSource(WindSource.FromTexture(new(1, 1, [Vector2.UnitX]), new(128, 128, new(2, 0)), WindInterpolation.Nearest));
        WindRegion full = WindRegion.WholeRoot(0, 0, 3);
        var dense = new WindRegionSampler(WindPreparationMode.Dense, 64);
        Check.Equal(true, dense.TryPrepare(constant, full, 0));
        Check.Equal(false, dense.TryPrepare(constant.WithEvaluationDepth(5), WindRegion.WholeRoot(0, 0, 5), 0));
        Check.Equal(Vector3.UnitX, dense.Sample(default));
        Check.Throws<ArgumentOutOfRangeException>(() => dense.TryPrepare(texture, full, double.MaxValue));
        Check.Equal(false, dense.IsReady);
        Check.Equal(0, dense.PreparedCount);
        Check.Throws<InvalidOperationException>(() => dense.Sample(default));
        Check.Equal(true, dense.TryPrepare(constant, full, 1));

        foreach (var mode in new[] { WindPreparationMode.LazyDense, WindPreparationMode.Sparse })
        {
            var region = new WindRegionSampler(mode, 64);
            Check.Equal(true, region.TryPrepare(texture, full, double.MaxValue));
            Check.Throws<ArgumentOutOfRangeException>(() => region.Sample(default));
            Check.Equal(0, region.PreparedCount);
            Check.Equal(false, region.IsStored(0));
        }
        Check.Throws<InvalidOperationException>(() => default(WindField).SampleSource(default, 0));
        Check.Throws<ArgumentOutOfRangeException>(() => constant.SamplePositions([], 0, [], (WindSampling)99));
        Check.Throws<ArgumentNullException>(() => new WindField(lattice, null!, 1));
    }

    public static void VaryingDirection()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var world = new OccupancyWorld(lattice);
        for (int z = 0; z < 20; z++) world.StageCell(new(7, 2, z), true);
        var held = world.Publish();
        var texture = new WindTexture(4, 1, [new(4, 0), new(0, 4), new(-4, 0), new(0, -4)]);
        var source = WindSource.FromTexture(texture, new(32, 32, new(2, 0)), WindInterpolation.Nearest);
        var field = new WindField(lattice, source, 7);
        var model = Build(field, held);
        var coverage = new WindDirectionalCoverage(new(0, 2, 4), 32, 1, 4);
        DomainPoint[] positions = [new(5.5, 2.5, 5.5), new(12.5, 2.5, 5.5), new(21.5, 2.5, 5.5), new(28.5, 2.5, 5.5)];
        foreach (var mode in Enum.GetValues<WindDirectionalPreparation>())
        {
            var cache = new WindDirectionalRegion(mode, 128, WindDirectionBinding.PerCell);
            Check.Equal(true, cache.TryBind(model, coverage, 7, 0, out _));
            WindDirectionalWork counts = default;
            foreach (var p in positions) Check.Equal(model.SampleVelocity(p, 0), cache.SampleVelocityTracked(model, p, 0, ref counts));
            Check.Equal(4, cache.PreparedCount);
            counts = default;
            foreach (var p in positions) Check.Equal(model.SampleVelocity(p, 0), cache.SampleVelocityTracked(model, p, 0, ref counts));
            Check.Equal(4L, counts.Hits);
            Check.Equal(0L, counts.Rays);
            Check.Equal(mode == WindDirectionalPreparation.FinalVelocity ? 4L : 0L, counts.FinalHits);
            Check.Equal(true, cache.TryBind(model, coverage, 7, 4, out var refresh));
            Check.Equal(0L, refresh.Invalidated);
            counts = default;
            foreach (var p in positions) Check.Equal(model.SampleVelocity(p, 4), cache.SampleVelocityTracked(model, p, 4, ref counts));
            Check.Equal(4L, counts.DirectionReplacements);
            Check.Equal(false, cache.TryBind(model, coverage with { Height = 2 }, 7, 4, out _));
            Check.Throws<ArgumentOutOfRangeException>(() => cache.TryBind(model, coverage with { Min = new(long.MaxValue, 0, 0) }, 7, 4, out _));
            Check.Equal(4, cache.PreparedCount);
            Check.Throws<ArgumentOutOfRangeException>(() => cache.SampleVelocity(model, positions[0] with { Y = double.NaN }, 4));
            Check.Throws<ArgumentOutOfRangeException>(() => cache.SampleVelocity(model, positions[0], double.NaN));
            var stronger = Build(field.WithSource(WindSource.Constant(new(24, 0, 0))), held);
            Check.Equal(stronger.SampleVelocity(positions[0], 4), cache.SampleVelocity(stronger, positions[0], 4));
            var changedWorld = new OccupancyWorld(lattice, OccupancyProfile.Uniform);
            changedWorld.StageCell(new(1, 1, 1), true);
            var changed = Build(field, changedWorld.Publish());
            Check.Equal(held.Revision, changed.Shelter.Occupancy.Revision);
            counts = default;
            Check.Equal(changed.SampleVelocity(positions[0], 4), cache.SampleVelocityTracked(changed, positions[0], 4, ref counts));
            Check.Equal(1L, counts.ContextMismatches);
            cache.Clear();
            Check.Equal(0, cache.PreparedCount);
            Check.Equal(false, cache.TryGetLocalIndex(positions[0], out _));
            Check.Equal(model.SampleVelocity(positions[0], 4), cache.SampleVelocity(model, positions[0], 4));
        }

        var constant = field.WithSource(WindSource.Constant(new(8, 0, 0)));
        var continuous = new WindDirectional(new(constant, held, new(24, 7), new(.25f), WindSampling.Direct), new(12, 4, 7), new(.5f));
        var final = new WindDirectionalRegion(WindDirectionalPreparation.FinalVelocity, 128, WindDirectionBinding.PerCell);
        Check.Equal(true, final.TryBind(continuous, coverage, 7, 0, out _));
        Check.Equal(continuous.SampleVelocity(positions[0], 0), final.SampleVelocity(continuous, positions[0], 0));
        Check.Equal(1, final.VelocityCount);
        var outOfRange = positions[0] with { Y = DomainLattice.MaxFinestCoordinateExclusive };
        Check.Throws<ArgumentOutOfRangeException>(() => continuous.SampleVelocity(outOfRange, 0));
        Check.Throws<ArgumentOutOfRangeException>(() => final.SampleVelocity(continuous, outOfRange, 0));
        var calm = new WindDirectional(new(field.WithSource(WindSource.Constant(Vector3.Zero)), held, continuous.Shelter.Geometry, continuous.Shelter.Policy,
            WindSampling.Direct), continuous.Geometry, continuous.Policy);
        Check.Equal(Vector3.Zero, final.SampleVelocity(calm, outOfRange, 0));

        WindDirectional Build(WindField wind, OccupancyView view) =>
            new(new(wind, view, new(24, 7), new(.25f)), new(12, 4, 7), new(.5f));
    }
}
