using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

internal static class WindDirectionalTests
{
    private static readonly DomainLattice Lattice = new(7, 7, 7, 7);
    private static readonly Vector3 Prevailing = new(8, 0, 0);

    public static void EdgesAndRecovery()
    {
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
        {
            var world = new OccupancyWorld(Lattice, profile);
            var empty = Model(world.Acquire());
            DomainPoint lowEdge = new(12.5, 2.5, 5.5), highEdge = lowEdge with { Z = 18.5 };
            Check.Equal(Prevailing, empty.SampleVelocity(lowEdge, 0));
            Check.Equal(WindBarrier.None, empty.Sample(lowEdge, 0).Barrier);
            StageWall(world, true);
            var view = world.Publish();
            var model = Model(view);
            var low = model.Sample(lowEdge, 0);
            var high = model.Sample(highEdge, 0);
            Check.Equal(WindBarrier.Upstream, low.Barrier);
            Check.Equal(WindCandidate.Left, low.Clear);
            Check.Equal(WindCandidate.Right, low.Blocked);
            Check.Equal(new Vector3(2, 0, 2.5f), low.Velocity);
            Check.Equal(new Vector3(2, 0, -2.5f), high.Velocity);
            Check.Equal(Vector3.Zero, model.Sample(lowEdge with { Z = 12.5 }, 0).Correction);
            var nearer = model.Sample(lowEdge with { X = 9.5 }, 0).Correction.Z;
            var farther = model.Sample(lowEdge with { X = 16.5 }, 0).Correction.Z;
            Check.Equal(true, nearer > low.Correction.Z && low.Correction.Z > farther && farther > 0);
            Check.Equal(Vector3.Zero, model.Sample(lowEdge with { X = 20.5 }, 0).Correction);
            Check.Equal(Prevailing, model.SampleVelocity(lowEdge with { X = 42.5 }, 0));

            var windward = model.Sample(lowEdge with { X = 2.5 }, 0);
            Check.Equal(WindBarrier.Forward, windward.Barrier);
            Check.Equal(-2.5f, windward.Correction.Z);
            Check.Equal(true, windward.Velocity.Length() <= Prevailing.Length() + 1e-5f);
            Check.Equal(WindBarrier.OccupiedOrigin, model.Sample(lowEdge with { X = 7.5 }, 0).Barrier);
            Check.Equal(Vector3.Zero, Model(view, strength: 0).Sample(lowEdge, 0).Correction);
            var calm = Model(view, velocity: new(0, 3, 0));
            WindDirectionalWork work = default;
            Check.Equal(new Vector3(0, 3, 0), calm.SampleTracked(lowEdge, 0, ref work).Velocity);
            Check.Equal(0L, work.Rays);
            Model(view, strength: 0).SampleTracked(lowEdge, 0, ref work);
            Check.Equal(1L, work.ShelterRays);
            Check.Equal(0L, work.BarrierRays);
            Check.Equal(1L, work.PointProbes);
            foreach (float speed in new[] { float.Epsilon, float.MaxValue })
            {
                var severe = Model(view, velocity: new(speed, speed, 0), vertical: true);
                var result = severe.Sample(new(2.5, 6.5, 5.5), 0);
                var final = result.Velocity;
                Check.Equal(true, float.IsFinite(final.X) && float.IsFinite(final.Y) && float.IsFinite(final.Z));
                Check.Equal(true, float.IsFinite(result.Correction.X) && float.IsFinite(result.Correction.Y) && float.IsFinite(result.Correction.Z));
            }
        }
    }

    public static void OpeningsAndVertical()
    {
        var world = new OccupancyWorld(Lattice, OccupancyProfile.Uniform);
        StageWall(world, true);
        var current = world.Publish();
        var closed = Model(current);
        DomainPoint near = new(12.5, 2.5, 13.5), aligned = near with { Z = 17.5 };
        Check.Equal(Vector3.Zero, closed.Sample(near, 0).Correction);
        SetOpening(false);
        Check.Equal(true, current.SharesPublicationWith(world.Acquire()));
        Check.Equal(Vector3.Zero, Model(world.Acquire()).Sample(near, 0).Correction);
        var openedView = world.Publish();
        var opened = Model(openedView);
        Check.Equal(-2.5f, opened.Sample(near, 0).Correction.Z);
        Check.Equal(Prevailing, opened.SampleVelocity(aligned, 0));
        Check.Equal(Vector3.Zero, closed.Sample(near, 0).Correction);
        Check.Equal(new Vector3(2, 0, 0), opened.Sample(aligned with { Y = 5.5 }, 0).Shelter.Velocity);
        // Close only the cross-segment. The parallel path through the doorway remains clear.
        world.StageCell(new(12, 2, 15), true);
        var blocked = Model(world.Publish());
        Span<WindDirectionalProbe> proofs = stackalloc WindDirectionalProbe[WindDirectional.MaxDirectionalRays];
        var stopped = blocked.Inspect(near, 0, proofs, out int written);
        Check.Equal(WindCandidate.Right, stopped.Blocked & WindCandidate.Right);
        Check.Equal(Vector3.Zero, stopped.Correction);
        Check.Equal(false, proofs[..written].ContainsParallel(WindCandidate.Right));
        SetOpening(true);
        var reclosed = Model(world.Publish());
        Check.Equal(Vector3.Zero, reclosed.Sample(near, 0).Correction);
        for (int z = 16; z < 20; z++) world.StageCell(new(7, 6, z), false);
        var window = Model(world.Publish());
        Check.Equal(Prevailing, window.SampleVelocity(aligned with { Y = 6.5 }, 0));
        Check.Equal(true, window.Sample(aligned, 0).Shelter.Evidence.HasObstacle);

        DomainPoint high = new(12.5, 6.5, 12.5);
        var vertical = Model(current, velocity: new(8, 1, 0), vertical: true);
        Check.Equal(WindCandidate.Above, vertical.Sample(high, 0).Clear);
        Check.Equal(new Vector3(2, -1.5f, 0), vertical.SampleVelocity(high, 0));
        Check.Equal(new Vector3(8, 1, 0), vertical.SampleVelocity(high with { Y = 8.5 }, 0));
        for (int x = 4; x < 18; x++)
        for (int z = 8; z < 17; z++) world.StageCell(new(x, 9, z), true);
        var roof = Model(world.Publish(), velocity: new(8, 1, 0), vertical: true);
        Check.Equal(0f, roof.Sample(high, 0).Correction.Y);

        var sealedRoom = new OccupancyWorld(Lattice, OccupancyProfile.Uniform);
        for (int a = 8; a <= 16; a++)
        for (int b = 8; b <= 16; b++)
        {
            sealedRoom.StageCell(new(8, a, b), true); sealedRoom.StageCell(new(16, a, b), true);
            sealedRoom.StageCell(new(a, 8, b), true); sealedRoom.StageCell(new(a, 16, b), true);
            sealedRoom.StageCell(new(a, b, 8), true); sealedRoom.StageCell(new(a, b, 16), true);
        }
        var enclosed = Model(sealedRoom.Publish(), vertical: true).Sample(new(12.5, 12.5, 12.5), 0);
        Check.Equal(WindCandidate.None, enclosed.Clear);
        Check.Equal(Vector3.Zero, enclosed.Correction);

        void SetOpening(bool closedDoor)
        {
            for (int z = 16; z < 20; z++)
            for (int y = 0; y < 4; y++) world.StageCell(new(7, y, z), closedDoor);
        }
    }

    public static void EvidenceAndCoordinates()
    {
        var world = new OccupancyWorld(Lattice);
        StageWall(world, true);
        world.StageRegion(Lattice.ResolveFinest(new(4, 0, 0), 5), OccupancyAuthority.Unavailable);
        var view = world.Publish();
        var model = Model(view);
        DomainPoint p = new(12.5, 2.5, 5.5);
        Span<WindDirectionalProbe> probes = stackalloc WindDirectionalProbe[WindDirectional.MaxDirectionalRays];
        var sample = model.Inspect(p, 0, probes, out int written);
        Check.Equal(WindCandidate.Left, sample.Unresolved);
        Check.Equal(Vector3.Zero, sample.Correction);
        Check.Equal(QueryStop.Nonresident, probes[..written].FindStop(WindCandidate.Left));
        world.StageRegion(Lattice.ResolveFinest(new(8, 0, 4), 5), OccupancyAuthority.Unavailable);
        var gap = Model(world.Publish()).Inspect(p, 0, probes, out written);
        Check.Equal(WindBarrier.Unresolved, gap.Barrier);
        Check.Equal(1, written);
        Check.Equal(true, probes[0].Evidence is { Proof: RayProof.Unresolved, Candidate: not null });

        var limited = new WindDirectional(model.Shelter, model.Geometry with { MaxWorkPerRay = 0 }, new(.5f));
        Check.Equal(WindBarrier.Unresolved, limited.Inspect(p, 0, probes, out _).Barrier);
        Check.Equal(QueryStop.WorkBudget, probes[0].Evidence!.Value.Stop);
        limited = new WindDirectional(model.Shelter, model.Geometry with { InspectionDepth = 4 }, new(.5f));
        Check.Equal(WindBarrier.Unresolved, limited.Inspect(p, 0, probes, out _).Barrier);
        Check.Equal(QueryStop.InspectionDepth, probes[0].Evidence!.Value.Stop);

        var anisotropic = new DomainLattice(7, 9, 4, 7);
        var signed = new OccupancyWorld(anisotropic);
        signed.StageCell(new(-2, 4, -4), true);
        var field = new WindField(anisotropic, WindSource.Constant(new(1, 0, 1)), 3);
        var angled = new WindDirectional(new(field, signed.Publish(), new(12), new(.25f)), new(12, 2, null, 7), new(.5f));
        Check.Equal(WindBarrier.Upstream, angled.Inspect(new(-2, .55, -1), 0, probes, out written).Barrier);
        Check.Equal(true, Math.Abs(probes[0].Evidence!.Value.Candidate!.Value.Interval.Enter - Math.Sqrt(8)) < 1e-12);
        Check.Equal(new GridPoint(-2, 4, -4), probes[0].Evidence!.Value.Candidate!.Value.Cell);
        var halfOpen = new WindDirectional(new(field.WithSource(WindSource.Constant(Prevailing)), signed.Acquire(), new(0), new(1)),
            new(6, 1), new(.5f));
        Check.Equal(WindBarrier.None, halfOpen.Sample(new(2, .55, -3.5), 0).Barrier);

        var wide = new DomainLattice(30, 30, 30, 30);
        long seam = DomainLattice.MinFinestCoordinate;
        var deep = new OccupancyWorld(wide);
        deep.StageCell(new(seam, 0, 0), true);
        var finest = new WindDirectional(new(new(wide, WindSource.Constant(Prevailing), 9), deep.Publish(), new(8, 30, 30), new(.25f)),
            new(8, 1, 30, 30, Vertical: true), new(.5f));
        Check.Equal(WindBarrier.Upstream, finest.Inspect(new(seam + 2.5, .5, .5), 0, probes, out written).Barrier);
        Check.Equal(1.5, probes[0].Evidence!.Value.Candidate!.Value.Interval.Enter);
        Check.Equal(true, written <= WindDirectional.MaxDirectionalRays);
        var signedRegion = new WindDirectionalRegion(WindDirectionalPreparation.Evidence, 1);
        Check.Equal(true, signedRegion.TryBind(finest, new(new(seam + 2, 0, 0), 1, 1, 1), 30, Prevailing, 0, out _));
        var signedPosition = new DomainPoint(seam + 2.5, .5, .5);
        Check.Equal(finest.Sample(signedPosition, 0), signedRegion.Sample(finest, signedPosition, 0));
    }

    public static void PreparationAndHistory()
    {
        var world = new OccupancyWorld(Lattice);
        StageWall(world, true);
        var view = world.Publish();
        var source = WindSource.Procedural(new(Prevailing, new(3, 0, 0), .025, .5, 0));
        var config = new WindShelter(new(Lattice, source, 5), view, new(24, 6, 7), new(.25f));
        var model = new WindDirectional(config, new(12, 4, 7, 7, Vertical: true), new(.5f));
        var region = new WindDirectionalCoverage(new(8, 0, 0), 8, 4, 16);
        DomainPoint p = new(12.5, 2.5, 5.5);
        var bounds = new DomainBounds(new(8, 0, 0), new(16, 4, 16));
        var initial = new DomainPoint[256];
        WindAdvection.Initialize(initial, bounds, 111);
        foreach (var mode in Enum.GetValues<WindDirectionalPreparation>())
        {
            var prep = new WindDirectionalRegion(mode, 512);
            Check.Equal(true, prep.TryBind(model, region, 7, config.Wind.Evaluate(p, 0), 0, out _));
            Check.Equal(false, prep.TryBind(model, region with { Width = 999 }, 7, Prevailing, 0, out _));
            Check.Equal(model.Sample(p, 0), prep.Sample(model, p, 0));
            Check.Equal(model.SampleVelocity(p, 0), prep.SampleVelocity(model, p, 0));
            Check.Equal(model.SampleVelocity(p with { Y = 12.5 }, 0), prep.SampleVelocity(model, p with { Y = 12.5 }, 0));
            var direct = initial.ToArray(); var prepared = initial.ToArray();
            for (int step = 0; step < 8; step++)
            {
                double time = step / 60d;
                prep.TryBind(model, region, 7, config.Wind.Evaluate(p, time), time, out var refresh);
                Check.Equal(0L, refresh.Invalidated);
                WindAdvection.AdvanceDirectional(direct, model, bounds, time, 1d / 60);
                WindAdvection.AdvanceDirectional(prepared, model, bounds, time, 1d / 60, prep);
                Check.Equal(true, direct.AsSpan().SequenceEqual(prepared));
            }
            var newStrength = new WindDirectional(config, model.Geometry, new(.25f));
            WindDirectionalWork work = default;
            Check.Equal(newStrength.SampleVelocity(p, 1), prep.SampleVelocityTracked(newStrength, p, 1, ref work));
            Check.Equal(0L, work.Rays);
            var reverseShelter = new WindShelter(config.Wind.WithSource(WindSource.Constant(-Prevailing)), view, config.Geometry, config.Policy);
            var reverse = new WindDirectional(reverseShelter, model.Geometry, model.Policy);
            Check.Equal(reverse.SampleVelocity(p, 1), prep.SampleVelocityTracked(reverse, p, 1, ref work));
            Check.Equal(1L, work.Fallbacks);
            Check.Equal(true, prep.TryBind(reverse, region, 7, -Prevailing, 1, out var reverseWork));
            Check.Equal(true, reverseWork.Invalidated > 0);
        }
        var incompatible = new WindDirectionalRegion(WindDirectionalPreparation.FinalVelocity, 512);
        var continuous = new WindDirectional(new(config.Wind, view, config.Geometry, config.Policy, WindSampling.Direct), model.Geometry, model.Policy);
        Check.Equal(false, incompatible.TryBind(continuous, region, 7, Prevailing, 0, out _));
        Check.Equal(false, incompatible.TryBind(model, region, 6, Prevailing, 0, out _));

        using var ready = new CountdownEvent(2);
        using var start = new ManualResetEventSlim();
        var readers = Enumerable.Range(0, 2).Select(i => Task.Factory.StartNew(() =>
        {
            var prepared = new WindDirectionalRegion(WindDirectionalPreparation.Evidence, 512);
            prepared.TryBind(model, region with { Height = 4 - i }, 7, Prevailing, 0, out _);
            ready.Signal();
            start.Wait();
            for (int request = 0; request < 1024; request++)
                Check.Equal(model.Sample(p, request), prepared.Sample(model, p, request));
        }, TaskCreationOptions.LongRunning)).ToArray();
        ready.Wait();
        start.Set();
        for (int i = 0; i < 32; i++)
        {
            world.StageCell(new(7, 3, 5), i % 2 != 0);
            world.Publish();
        }
        Task.WaitAll(readers);
        world.StageCell(new(7, 3, 5), false);
        var current = new WindDirectional(new(config.Wind, world.Publish(), config.Geometry, config.Policy), model.Geometry, model.Policy);
        Check.Equal(true, model.Sample(p, 0).Shelter.Evidence.HasObstacle);
        Check.Equal(false, current.Sample(p, 0).Shelter.Evidence.HasObstacle);
    }

    private static WindDirectional Model(OccupancyView view, Vector3? velocity = null, float strength = .5f, bool vertical = false,
        int? directionalDepth = null) => new(new(new(Lattice, WindSource.Constant(velocity ?? Prevailing), 3), view, new(30), new(.25f)),
        new(12, 4, directionalDepth, 7, vertical), new(strength));

    private static void StageWall(OccupancyWorld world, bool occupied)
    {
        for (int y = 0; y < 8; y++)
        for (int z = 4; z < 20; z++) world.StageCell(new(7, y, z), occupied);
    }

    private static bool ContainsParallel(this Span<WindDirectionalProbe> probes, WindCandidate candidate)
    {
        foreach (var p in probes)
            if (p.Candidate == candidate && p.Kind == WindProbeKind.ParallelClearance) return true;
        return false;
    }

    private static QueryStop? FindStop(this Span<WindDirectionalProbe> probes, WindCandidate candidate)
    {
        foreach (var p in probes)
            if (p.Candidate == candidate && p.Evidence is { Proof: RayProof.Unresolved } evidence) return evidence.Stop;
        return null;
    }
}
