using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

internal static class WindShelterTests
{
    public static void Geometry()
    {
        var lattice = new DomainLattice(7, 9, 4, 7);
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
        {
            var world = new OccupancyWorld(lattice, profile);
            world.StageCell(new(-2, 4, -4), true); // X [-8,-4), Y [.5,.625), Z [-4,-3).
            var view = world.Publish();
            var positive = new WindField(lattice, WindSource.Constant(new(5, 7, 0)), 3);
            var axis = new WindShelter(positive, view, new(12, Query: RayQuery.Closest), new(.25f, WindShelterFalloff.Linear));
            var hit = axis.Inspect(new(2, .55, -3.5), 0);
            Check.Equal(new DomainPoint(-1, 0, 0), hit.DomainRay!.Value.Direction);
            Check.Equal(6d, hit.Sample.Evidence.ClosestDistance!.Value);
            Check.Equal(new Vector3(3.125f, 7, 0), hit.Sample.Velocity);
            Check.Equal(new GridPoint(-2, 4, -4), hit.Occupancy!.Value.Candidate!.Value.Cell);
            var shortRay = new WindShelter(positive, view, new(6), new(.25f));
            Check.Equal(RayProof.Miss, shortRay.Sample(new(2, .55, -3.5), 0).Evidence.Proof);
            foreach (var clear in new DomainPoint[] { new(-9, .55, -3.5), new(2, .625, -3.5), new(2, .499, -3.5), new(2, .55, -3), new(20, .55, -3.5) })
                Check.Equal(RayProof.Miss, axis.Sample(clear, 0).Evidence.Proof);
            foreach (double x in new[] { -6, -4, Math.BitDecrement(-4) })
            {
                var origin = axis.Sample(new(x, .55, -3.5), 0).Evidence;
                Check.Equal(true, origin.OccupiedAtOrigin);
                Check.Equal<double?>(0, origin.ClosestDistance);
            }
            Check.Equal(true, axis.Sample(new(Math.BitIncrement(-4), .55, -3.5), 0).Evidence.ClosestDistance > 0);
            Check.Equal(RayProof.Miss, axis.Sample(new(-8, .55, -3.5), 0).Evidence.Proof);

            var reversing = new WindShelter(positive.WithSource(WindSource.Constant(new(-5, 7, 0))), view, new(12), new(.25f));
            Check.Equal(true, reversing.Sample(new(-10, .55, -3.5), 0).Evidence.HasObstacle);
            Check.Equal(false, reversing.Sample(new(2, .55, -3.5), 0).Evidence.HasObstacle);

            var diagonal = new WindShelter(positive.WithSource(WindSource.Constant(new(1, 0, 1))), view,
                new(12, Query: RayQuery.Closest), new(0, WindShelterFalloff.Linear));
            var probe = diagonal.Inspect(new(-2, .55, -1), 0);
            Check.Equal(new GridPoint(-2, 4, -4), probe.Occupancy!.Value.Candidate!.Value.Cell);
            Check.Equal(true, Math.Abs(2 * Math.Sqrt(2) - probe.Sample.Evidence.ClosestDistance!.Value) < 1e-12);
            var grid = lattice.ToFinestRay(probe.DomainRay!.Value);
            Check.Equal(new DomainPoint(-.5, 4.4, -1), grid.Origin);
            Check.Equal(grid.Direction.X * 4, grid.Direction.Z);

            var disabled = new WindShelter(positive, view, new(0, 5), new(0));
            Check.Equal(positive.Evaluate(new(2, .55, -3.5), 0), disabled.SampleVelocity(new(2, .55, -3.5), 0));
            var calm = new WindShelter(positive.WithSource(WindSource.Constant(new(0, 7, 0))), view, new(12), new(0));
            Check.Equal(WindShelterState.Calm, calm.Sample(new(2, .55, -3.5), 0).State);
            var threshold = new WindShelter(positive, view, new(12), new(0, MinimumHorizontalSpeed: 5));
            Check.Equal(WindShelterState.Calm, threshold.Sample(new(2, .55, -3.5), 0).State);
            var binary = new WindShelter(positive, view, new(12), new(0));
            Check.Equal(true, binary.Sample(new(-4, .55, -3.5), 0).Evidence.OccupiedAtOrigin);
            foreach (float magnitude in new[] { float.Epsilon, float.MaxValue })
            {
                var extreme = new WindShelter(positive.WithSource(WindSource.Constant(new(magnitude, 7, 0))), view, new(12), new(0));
                Check.Equal(new Vector3(0, 7, 0), extreme.SampleVelocity(new(2, .55, -3.5), 0));
            }
        }
        Check.Throws<ArgumentOutOfRangeException>(() => lattice.ToFinestRay(new(default, default, 1)));
        Check.Throws<ArgumentOutOfRangeException>(() => lattice.ToFinestRay(new(default, new(1, 0, 0), double.PositiveInfinity)));
        Check.Throws<ArgumentOutOfRangeException>(() => lattice.ToFinestRay(new(new(double.NaN, 0, 0), new(1, 0, 0), 1)));
        Check.Throws<ArgumentOutOfRangeException>(() => lattice.ToFinestRay(new(new(double.MaxValue, 0, 0), new(1, 0, 0), 1)));
        var mismatch = new OccupancyWorld(new(7, 9, 4, 7)).Acquire();
        Check.Throws<ArgumentException>(() => new WindShelter(new(lattice, WindSource.Constant(Vector3.One), 3), mismatch, new(12), new(0)));
        var wide = new DomainLattice(30, 30, 30, 30);
        long seam = DomainLattice.MinFinestCoordinate;
        var large = new OccupancyWorld(wide);
        large.StageCell(new(seam, 0, 0), true);
        var bounded = new WindShelter(new(wide, WindSource.Constant(Vector3.UnitX), 9), large.Publish(), new(8, 30, 30, RayQuery.Closest), new(0));
        Check.Equal<double?>(1.5, bounded.Sample(new(seam + 2.5, .5, .5), 0).Evidence.ClosestDistance);
        var opposite = wide.ToFinestRay(new(new(DomainLattice.MaxFinestCoordinateExclusive, 0, 0), new(-1, 0, 0), 1));
        Check.Equal((double)DomainLattice.MaxFinestCoordinateExclusive, opposite.Origin.X);
    }

    public static void Proofs()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
        {
            var world = new OccupancyWorld(lattice, profile);
            world.StageRegion(lattice.ResolveFinest(new(4, 0, 0), 5), OccupancyAuthority.Unavailable);
            world.StageCell(default, true);
            var view = world.Publish();
            var wind = new WindField(lattice, WindSource.Constant(Vector3.UnitX), 3);
            DomainPoint p = new(10.5, .5, .5);
            var any = new WindShelter(wind, view, new(18), new(.2f));
            var binary = any.Sample(p, 0);
            Check.Equal(RayProof.Hit, binary.Evidence.Proof);
            Check.Equal(true, binary.Evidence.HasObstacle);
            Check.Equal(.2f, binary.Multiplier);
            var closest = new WindShelter(wind, view, new(18, Query: RayQuery.Closest), new(.2f, WindShelterFalloff.Linear, .7f));
            var unresolved = closest.Sample(p, 0);
            Check.Equal(RayProof.Unresolved, unresolved.Evidence.Proof);
            Check.Equal(QueryStop.Nonresident, unresolved.Evidence.Stop);
            Check.Equal(view.Cast(new(p, new(-1, 0, 0), 18), RayQuery.Closest).EarlierGap, unresolved.Evidence.EarlierGap);
            Check.Equal(true, unresolved.Evidence.HasObstacle);
            Check.Equal<double?>(null, unresolved.Evidence.ClosestDistance);
            Check.Equal(.7f, unresolved.Multiplier);
            Check.Equal<double?>(1.5, closest.Sample(new(2.5, .5, .5), 0).Evidence.ClosestDistance);
            var unknownOnly = closest.Sample(new(10.5, 1.5, .5), 0);
            Check.Equal(false, unknownOnly.Evidence.HasObstacle);
            Check.Equal(QueryStop.Nonresident, unknownOnly.Evidence.Stop);
            var discrete = new WindShelter(wind, view, new(18, 7, 7, RayQuery.Closest), new(.2f, WindShelterFalloff.Linear, .7f));
            var layer = new WindShelterLayer(WindShelterPreparation.OnDemand, RayQuery.Closest, 16);
            Check.Equal(true, layer.TryPrepare(discrete, new(0, 0, 8, 0, 4, 4), .5, Vector3.UnitX, out _));
            Check.Equal(unresolved, layer.Sample(discrete, p, 0));
            WindShelterWork diagnostic = default;
            Check.Equal(unresolved, layer.SampleTracked(discrete, p, 0, ref diagnostic));
            Check.Equal(1L, diagnostic.Hits);
            Check.Equal(1L, diagnostic.Unresolved);
            var work = new WindShelter(wind, view, new(18, MaxWork: 0), new(.2f));
            Check.Equal(QueryStop.WorkBudget, work.Sample(p, 0).Evidence.Stop);
            var coarse = new WindShelter(wind, view, new(5, InspectionDepth: 5), new(.2f));
            Check.Equal(QueryStop.InspectionDepth, coarse.Sample(new(2.5, .5, .5), 0).Evidence.Stop);
        }
    }

    public static void PreparationAndHistory()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var world = new OccupancyWorld(lattice);
        for (int y = 0; y < 16; y++)
        for (int z = 0; z < 32; z++) world.StageCell(new(15, y, z), true);
        var closed = world.Publish();
        var source = WindSource.Constant(Vector3.UnitX);
        var wind = new WindField(lattice, source, 3);
        var geometry = new WindShelterGeometry(32, 5, 7, RayQuery.Closest);
        var policy = new WindShelterPolicy(.25f);
        var shelter = new WindShelter(wind, closed, geometry, policy);
        DomainPoint probe = new(22, 2, 10);
        var region = new WindRegion(0, 0, 4, 0, 4, 4);
        var dense = new WindShelterLayer(WindShelterPreparation.Dense, RayQuery.Closest, 16);
        var lazy = new WindShelterLayer(WindShelterPreparation.OnDemand, RayQuery.Closest, 16);
        Check.Equal(true, dense.TryPrepare(shelter, region, probe.Y, Vector3.UnitX, out var refresh));
        Check.Equal(16L, refresh.RayQueries);
        Check.Equal(true, lazy.TryPrepare(shelter, region, probe.Y, Vector3.UnitX, out _));
        Check.Equal(true, lazy.TryGetLocalIndex(probe, out int index));
        Check.Equal(false, lazy.TryReadEvidence(index, out _));
        foreach (var p in new[] { probe, new DomainPoint(21, 3, 9), new(21, 21, 9), new(33, 2, 10) })
        {
            var expected = shelter.Sample(p, 0);
            Check.Equal(expected, dense.Sample(shelter, p, 0));
            Check.Equal(expected, lazy.Sample(shelter, p, 0));
        }
        Check.Equal(true, lazy.TryReadEvidence(index, out var stored));
        Check.Equal<double?>(6, stored.ClosestDistance);
        Check.Equal(false, dense.TryPrepare(shelter, WindRegion.WholeRoot(0, 0, 5), 2, Vector3.UnitX, out _));
        Check.Equal(16, dense.PreparedCount);
        var stronger = new WindShelter(wind.WithSource(WindSource.Constant(new(8, 3, 0))).WithEvaluationDepth(7),
            closed, geometry, new(.5f, WindShelterFalloff.Linear));
        WindShelterWork work = default;
        Check.Equal(stronger.Sample(probe, 1), dense.SampleTracked(stronger, probe, 1, ref work));
        Check.Equal(1L, work.Hits);
        Check.Equal(0L, work.RayQueries);
        var reverse = new WindShelter(wind.WithSource(WindSource.Constant(-Vector3.UnitX)), closed, geometry, policy);
        Check.Equal(false, dense.SampleTracked(reverse, probe, 0, ref work).Evidence.HasObstacle);
        Check.Equal(1L, work.Fallbacks);
        foreach (var change in new[] { geometry with { InspectionDepth = 5 }, geometry with { EvaluationDepth = 3 }, geometry with { MaxWork = 0 } })
        {
            var different = new WindShelter(wind, closed, change, policy);
            Check.Equal(different.Sample(probe, 0), dense.Sample(different, probe, 0));
        }
        for (int y = 0; y < 4; y++)
        for (int z = 8; z < 12; z++) world.StageCell(new(15, y, z), false);
        Check.Equal(true, world.Acquire().SharesPublicationWith(closed));
        Check.Equal(true, dense.Sample(shelter, probe, 0).Evidence.HasObstacle);
        var opened = world.Publish();
        var next = new WindShelter(wind, opened, geometry, policy);
        Check.Equal(false, dense.Sample(next, probe, 0).Evidence.HasObstacle);
        Check.Equal(true, shelter.Sample(probe, 0).Evidence.HasObstacle);
        Check.Equal(true, ReferenceEquals(source, next.Wind.Source));
        Check.Equal(true, dense.TryPrepare(next, region, 2, Vector3.UnitX, out refresh));
        Check.Equal(16L, refresh.Invalidated);
        var sameRevision = new OccupancyWorld(lattice);
        sameRevision.StageCell(new(15, 2, 10), true);
        sameRevision.Publish();
        sameRevision.StageCell(new(15, 3, 10), true);
        var other = sameRevision.Publish();
        Check.Equal(opened.Revision, other.Revision);
        Check.Equal(false, opened.SharesPublicationWith(other));
        Check.Equal(true, dense.Sample(new(wind, other, geometry, policy), probe, 0).Evidence.HasObstacle);
    }

    public static void Consumer()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var world = new OccupancyWorld(lattice, OccupancyProfile.Uniform);
        for (int z = 0; z < 32; z++) world.StageCell(new(15, 2, z), true);
        var view = world.Publish();
        var wind = new WindField(lattice, WindSource.Constant(new(8, 0, 0)), 3);
        var geometry = new WindShelterGeometry(32, 5);
        var shelter = new WindShelter(wind, view, geometry, new(.25f));
        var bounds = new DomainBounds(new(0, 2, 0), new(32, 3, 32));
        var a = new DomainPoint[1024];
        WindAdvection.Initialize(a, bounds, 22);
        var b = a.ToArray();
        var layer = new WindShelterLayer(WindShelterPreparation.OnDemand, RayQuery.Any, 64);
        Check.Equal(true, layer.TryPrepare(shelter, new(0, 0, 0, 0, 8, 8), 2.5, new(8, 0, 0), out _));
        for (int step = 0; step < 12; step++)
        {
            WindAdvection.AdvanceSheltered(a, shelter, bounds, step / 60d, 1d / 60);
            WindAdvection.AdvanceSheltered(b, shelter, bounds, step / 60d, 1d / 60, layer);
            Check.Equal(true, a.AsSpan().SequenceEqual(b));
        }
        DomainPoint[] across = [new(14.5, 2.5, .5), new(31.5, 2.5, .5)];
        WindAdvection.AdvanceSheltered(across, shelter, bounds, 0, .25);
        Check.Equal(new DomainPoint(16.5, 2.5, .5), across[0]); // Tracers cross walls.
        Check.Equal(new DomainPoint(0, 2.5, .5), across[1]);

        var tasks = Enumerable.Range(0, 3).Select(reader => Task.Run(() =>
        {
            var independent = new WindShelterLayer(WindShelterPreparation.OnDemand, RayQuery.Any, 64);
            Check.Equal(true, independent.TryPrepare(shelter, new(0, 0, 0, 0, 8, 8), reader == 2 ? 6 : 2, Vector3.UnitX, out _));
            for (int i = 0; i < 1024; i++)
            {
                var p = new DomainPoint(18, reader == 2 ? 6 : 2, i % 32);
                Check.Equal(shelter.Sample(p, 0), independent.Sample(shelter, p, i));
            }
        })).ToArray();
        for (int i = 0; i < 32; i++)
        {
            world.StageCell(new(15, 2, i), false);
            world.Publish();
        }
        Task.WaitAll(tasks);
        Check.Equal(false, new WindShelter(wind, world.Acquire(), geometry, new(.25f)).Sample(new(18, 2, 4), 0).Evidence.HasObstacle);
        Check.Equal(true, shelter.Sample(new(18, 2, 4), 0).Evidence.HasObstacle);
    }
}
