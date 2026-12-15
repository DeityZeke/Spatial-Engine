using System.Numerics;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Wind;

internal static class ResponsiveTests
{
    private static ActiveLocalFlow Create(DomainLattice lattice, Vector3 velocity) =>
        new(new LocalFlowField(new(FlowSource.Uniform(lattice, velocity), 0, 4, 4), LocalFlowLayout.Compressed));

    private static void Same(FlowSample expected, FlowSample actual)
    {
        Check.Equal(expected.Resolved, actual.Resolved);
        Check.Equal(BitConverter.SingleToInt32Bits(expected.Velocity.X), BitConverter.SingleToInt32Bits(actual.Velocity.X));
        Check.Equal(BitConverter.SingleToInt32Bits(expected.Velocity.Y), BitConverter.SingleToInt32Bits(actual.Velocity.Y));
        Check.Equal(BitConverter.SingleToInt32Bits(expected.Velocity.Z), BitConverter.SingleToInt32Bits(actual.Velocity.Z));
    }

    private static void Save(string name, object value)
    {
        if (Environment.GetEnvironmentVariable("SANDBOX2_PROBES") is not { } directory) return;
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, name + ".json"), JsonSerializer.Serialize(value,
            new JsonSerializerOptions { IncludeFields = true, WriteIndented = true }));
    }

    public static void Door()
    {
        var world = new SandboxWorld(new SandboxSize(64, 32, 64));
        var active = Create(world.Lattice, new(2, 0, .4f));
        DomainPoint[] points = [new(-12.5, 2.5, -1.5), new(-12.5, 2.5, -.5), new(-13.5, 2.5, -1.5),
            new(-13.5, 2.5, -.5), new(-15.5, 2.5, -1.5), new(-15.5, 2.5, -.5)];
        var steps = new List<object>();
        var source = new FlowDisturbance(world.Lattice.Resolve(points[0], 2), Vector3.UnitY, 1, 1);
        active.Advance(0, [DisturbanceEdit.Set(1, source)]);
        active.Publish();
        ResponsiveFlow Read() => new(world.Acquire().Core, active.Acquire());
        var a = Read();
        var first = Batch(a);
        var split = new FlowSample[points.Length];
        a.SamplePositions(points.AsSpan(0, 2), split);
        Check.Equal(6, world.Door(false).Changed);
        a.SamplePositions(points.AsSpan(2), split.AsSpan(2));
        var b = Read();
        var second = Batch(b);
        Replay(a, first);
        for (int i = 0; i < points.Length; i++)
        {
            Same(first[i], split[i]);
            Same(new(i < 4 ? new(.5f, 1, .1f) : new(2, 1, .4f), true), first[i]);
            Same(new(new(2, 1, .4f), true), second[i]);
        }
        Check.Equal(false, a.Geometry.SharesPublicationWith(b.Geometry));
        Check.Equal(true, ReferenceEquals(a.Flow, b.Flow));
        Record("closed A", a);
        Record("interrupted A", a);
        Record("open B", b);
        active.Advance(.25);
        active.Advance(.25);
        Check.Equal(true, ReferenceEquals(b.Flow, Read().Flow));
        Replay(Read(), second);
        Record("private", Read());
        active.Publish();
        var c = Read();
        Check.Equal(true, c.Geometry.SharesPublicationWith(b.Geometry));
        Check.Equal(false, ReferenceEquals(c.Flow, b.Flow));
        Same(new(new(2, 1.5f, .4f), true), c.Sample(points[0]));
        Record("published C", c);
        world.Door(true);
        Same(new(new(.5f, 1.5f, .1f), true), Read().Sample(points[0]));
        Record("closed", Read());
        active.Advance(.5);
        world.Door(false);
        Record("between", Read());
        Check.Equal(true, ReferenceEquals(c.Flow, Read().Flow));
        world.Edit([new(new(-14, 2, -2), true)]);
        Same(new(new(.5f, 1.5f, .1f), true), Read().Sample(points[0]));
        Same(new(new(2, 1.5f, .4f), true), Read().Sample(points[1]));
        Record("partial", Read());
        world.Door(true);
        active.Publish();
        Same(new(new(.5f, 2, .1f), true), Read().Sample(points[0]));
        Record("closed published", Read());
        active.Advance(0, [DisturbanceEdit.Set(1, source with { Direction = -Vector3.UnitX, Strength = 5 })]);
        active.Publish();
        Same(new(new(-3, 0, .4f), true), Read().Sample(points[0]));
        Record("reversed", Read());
        active.Advance(0, [DisturbanceEdit.Set(1, source with { Cell = world.Lattice.Resolve(new DomainPoint(5,2,3), 2) })]);
        active.Publish();
        var moved = Batch(Read());
        Same(new(new(.5f, 0, .1f), true), moved[0]);
        Record("moved", Read());
        active.Advance(0, [DisturbanceEdit.Remove(1)]);
        active.Publish();
        world.Edit([new(SandboxWorld.LocalEdit, true)]);
        Replay(Read(), moved);
        Record("retired and remote edit", Read());
        Same(new(new(2, 0, .4f), true), new ResponsiveFlow(world.View, active.Acquire(), 0).Sample(points[0]));
        Replay(a, first);
        Replay(b, second);
        Record("held A", a);
        Record("held B", b);
        Save("coherence", new { steps, First = first, Interrupted = split, Replay = Batch(a), Open = second });

        FlowSample[] Batch(ResponsiveFlow view)
        {
            var output = new FlowSample[points.Length];
            Check.Equal(points.Length, view.SamplePositions(points, output));
            return output;
        }
        void Replay(ResponsiveFlow view, FlowSample[] expected)
        {
            var result = Batch(view);
            for (int i = 0; i < result.Length; i++) Same(expected[i], result[i]);
        }
        void Record(string state, ResponsiveFlow view)
        {
            var probes = points.Select(p =>
            {
                var sample = view.Inspect(p);
                Same(sample.Result, view.Sample(p));
                var closest = view.Geometry.Cast(world.Lattice.ToFinestRay(sample.DomainRay!.Value), RayQuery.Closest);
                Check.Equal(closest.Proof, sample.Evidence!.Value.Proof);
                return new { Position = p, sample.Input, sample.Multiplier, sample.Result,
                    Proof = closest.Proof.ToString(), Barrier = closest.Candidate?.Cell, Clearance = closest.Candidate?.Interval.Enter };
            }).ToArray();
            steps.Add(new { state, Geometry = view.Geometry.Revision, Flow = view.Flow.Revision, view.Flow.SimulationSeconds,
                GeometryIsA = a.Geometry.SharesPublicationWith(view.Geometry), GeometryIsB = b.Geometry.SharesPublicationWith(view.Geometry),
                FlowIsA = ReferenceEquals(a.Flow, view.Flow), AuthoredIsA = ReferenceEquals(a.Flow.Authored, view.Flow.Authored),
                view.Distance, view.ShelteredMultiplier, view.MaxWork, probes });
        }
    }

    public static void Coverage()
    {
        var lattice = new DomainLattice(4,4,4,4);
        var world = new OccupancyWorld(lattice);
        var active = Create(lattice, new(-4, 3, 0));
        var p = new DomainPoint(-1.5, .5, .5);
        var solid = new GridPoint(4, 0, 0);
        world.StageRegion(lattice.ResolveFinest(new(0,0,0), 2), OccupancyAuthority.Unavailable);
        var gap = new ResponsiveFlow(world.Publish(), active.Acquire());
        Same(new(new(-4,3,0), false), gap.Sample(p));
        world.StageCell(solid, true);
        var hit = new ResponsiveFlow(world.Publish(), active.Acquire());
        var ray = lattice.ToFinestRay(hit.Inspect(p).DomainRay!.Value);
        var candidate = hit.Geometry.Cast(ray, RayQuery.Closest);
        Check.Equal(RayProof.Unresolved, candidate.Proof);
        Check.Equal(solid, candidate.Candidate!.Value.Cell);
        Same(new(new(-1,3,0), true), hit.Sample(p));
        var limited = new ResponsiveFlow(hit.Geometry, active.Acquire(), maxWork: 0);
        Same(new(new(-4,3,0), false), limited.Sample(p));
        var stale = new FlowSample[2];
        gap.SamplePositions([p,p], stale);
        Same(gap.Sample(p), stale[1]);
        Save("coverage", new { Gap = gap.Inspect(p), Behind = hit.Inspect(p), Closest = candidate, Limited = limited.Inspect(p),
            GapStatus = gap.Inspect(p).Evidence!.Value.Stop.ToString(), BehindProof = hit.Inspect(p).Evidence!.Value.Proof.ToString(),
            ClosestProof = candidate.Proof.ToString(), BudgetStop = limited.Inspect(p).Evidence!.Value.Stop.ToString() });
        Check.Throws<ArgumentException>(() => hit.SamplePositions([p], []));
        Check.Throws<ArgumentException>(() => new ResponsiveFlow(new OccupancyWorld(new(4,4,4,4)).Acquire(), active.Acquire()));
        Check.Throws<ArgumentOutOfRangeException>(() => new ResponsiveFlow(hit.Geometry, active.Acquire(), double.NaN));
        Check.Throws<ArgumentOutOfRangeException>(() => hit.Sample(new(double.NaN,0,0)));
    }

    public static void Geometry()
    {
        var l = new DomainLattice(4,4,4,4);
        foreach (int x in new[] { -16, -8, 0, 8, 16 })
        {
            var world = new OccupancyWorld(l);
            var east = Create(l, new(4,1,0)).Acquire();
            var west = Create(l, new(-4,1,0)).Acquire();
            var point = new DomainPoint(x, -1, -1);
            var block = new GridPoint(x - 1, -1, -1);
            var clear = new FlowSample(new(4,1,0),true);
            var sheltered = new FlowSample(new(1,1,0),true);
            world.StageCell(block, true);
            Same(clear, new ResponsiveFlow(world.Acquire(), east).Sample(point));
            var view = new ResponsiveFlow(world.Publish(), east);
            Same(sheltered, view.Sample(point));
            Same(new(new(-4,1,0), true), new ResponsiveFlow(world.Acquire(), west).Sample(point));
            Same(sheltered, view.Sample(new(x-.5,-1,-1)));
            var wind = new WindShelter(new(l, WindSource.Constant(new(4,1,0)), 4), world.Acquire(), new(8), new(.25f));
            Same(new(wind.Sample(point,0).Velocity, true), view.Sample(point));
            world.StageCell(block, false);
            world.StageCell(new(x+1,-1,-1), true);
            world.StageCell(new(x-9,-1,-1), true);
            world.Publish();
            Same(clear, new ResponsiveFlow(world.Acquire(), east).Sample(point));
            Same(new(new(-1,1,0),true), new ResponsiveFlow(world.Acquire(), west).Sample(point));
            Same(sheltered, view.Sample(point));
            foreach (var v in new[] { Vector3.Zero, Vector3.UnitY })
                Check.Equal(null, new ResponsiveFlow(view.Geometry, Create(l,v).Acquire()).Inspect(point).DomainRay);
        }
    }

    public static void Cadence()
    {
        var world = new SandboxWorld(new SandboxSize(64,32,64));
        var active = Create(world.Lattice, new(2,0,0));
        var point = new DomainPoint(-12.5,2.5,-1.5);
        active.Advance(0, [DisturbanceEdit.Set(1, new(world.Lattice.Resolve(point,2), Vector3.UnitY,1,1))]);
        active.Publish();
        var trace = new List<object>();
        int advances = 0, published = 0;
        for (int tick = 1; tick <= 60; tick++)
        {
            if (tick % 3 == 0) { active.Advance(1d / 20); advances++; }
            world.Door(tick % 2 == 0);
            if (tick % 5 == 0) { active.Publish(); published = advances; }
            bool fast = tick % 2 == 0, slow = tick % 11 == 0;
            if (!fast && !slow) continue;
            var view = new ResponsiveFlow(world.View, active.Acquire());
            var sample = view.Sample(point);
            Same(new(new(tick % 2 == 0 ? .5f : 2, (float)(1 + published / 20d), 0), true), sample);
            trace.Add(new { tick, fast, slow, advances, published, Geometry = world.View.Revision,
                Flow = view.Flow.Revision, view.Flow.SimulationSeconds, sample });
        }
        Save("cadence", trace);
        var huge = Create(world.Lattice, new(float.MaxValue,0,0));
        var before = new ResponsiveFlow(world.View, huge.Acquire());
        huge.Advance(.25);
        huge.Advance(.25, [DisturbanceEdit.Set(1, new(world.Lattice.Resolve(point, 2), Vector3.UnitX, float.MaxValue, 0))]);
        Check.Throws<OverflowException>(() => huge.Publish());
        Check.Equal(0d, huge.SimulationSeconds);
        Check.Equal(true, ReferenceEquals(before.Flow, huge.Acquire()));
        Same(before.Sample(point), new ResponsiveFlow(world.View, huge.Acquire()).Sample(point));
    }
}
