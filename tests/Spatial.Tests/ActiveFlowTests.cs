using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

internal static class ActiveFlowTests
{
    public static void Contracts()
    {
        var lattice = new DomainLattice(30, 8, 7, 9);
        var authored = new LocalFlowField(new(FlowSource.Uniform(lattice, new(3, 0, 0)), 4, 8, 8));
        var left = lattice.Resolve(new DomainPoint(-.5, .25, .5), 8);
        var right = lattice.Resolve(new DomainPoint(.5, .25, .5), 8);
        var owner = lattice.Resolve(new DomainPoint(-.5, .25, .5), 4);
        authored = authored.SetAbsolute(owner, new(-0f, 0, 0));
        foreach (var layout in Enum.GetValues<LocalFlowLayout>())
        {
            var component = new ActiveLocalFlow(authored, layout);
            var idle = component.Acquire();
            Check.Equal(default(ActiveFlowStep), component.Advance(.25));
            Check.Equal(default(ActiveFlowPublication), component.Publish());
            Check.Equal(true, ReferenceEquals(idle, component.Acquire()));
            var source = new FlowDisturbance(left, Vector3.UnitY, 4, -2);
            component.Advance(0, [DisturbanceEdit.Set(12, source), DisturbanceEdit.Set(2, source with { StrengthPerSecond = 0, Strength = 2 })]);
            Check.Equal((2, 1, 1), (component.DisturbanceCount, component.ActiveCount, component.RepresentedCells));
            Check.Equal(true, ReferenceEquals(idle, component.Acquire()));
            Check.Equal(new ActiveFlowPublication(1, 1, true), component.Publish());

            var overlap = component.Acquire();
            var p = lattice.GetCenter(left);
            var q = lattice.GetCenter(right);
            Check.Equal(Vector3.UnitY * 6, overlap.Sample(p));
            Check.Equal(0x80000000u, BitConverter.SingleToUInt32Bits(idle.Sample(p).X));
            Check.Equal(Vector3.UnitX * 3, overlap.Sample(new(0, p.Y, p.Z)));
            Check.Equal(Vector3.UnitY * 6, overlap.Sample(new(-1, p.Y, p.Z)));
            Check.Equal(0f, overlap.Evaluate(p, 4).Y);
            Check.Equal(6f, overlap.Evaluate(p).Y);
            Check.Throws<ArgumentException>(() => overlap.SamplePositions([p], []));

            component.Advance(.5);
            component.Advance(.5, [DisturbanceEdit.Remove(2)]);
            Check.Equal(6f, component.Acquire().Sample(p).Y);
            component.Publish();
            Check.Equal(2f, component.Acquire().Sample(p).Y);
            component.Advance(0, [DisturbanceEdit.Set(12, source with { Cell = right, Strength = 2 })]);
            Check.Equal(new ActiveFlowPublication(2, 2, true), component.Publish());
            var moved = component.Acquire();
            Check.Equal(0x80000000u, BitConverter.SingleToUInt32Bits(moved.Sample(p).X));
            Check.Equal(new Vector3(3, 2, 0), moved.Sample(q));
            Check.Equal(6f, overlap.Sample(p).Y);
            Check.Equal(1, component.Advance(1).Retired);
            component.Publish();
            Check.Equal((0, 0, 0), (component.ActiveCount, component.RepresentedCells, component.Acquire().DynamicOwners));
            Check.Equal(2f, moved.Sample(q).Y);
            Check.Equal(Vector3.UnitX * 3, component.Acquire().Sample(q));

            component.Advance(0, [DisturbanceEdit.Set(9, source)]);
            component.Advance(0, [DisturbanceEdit.Remove(9)]);
            var held = component.Acquire();
            Check.Equal(false, component.Publish().Changed);
            Check.Equal(true, ReferenceEquals(held, component.Acquire()));
            for (int i = 0; i < 10; i++) component.Advance(0);
            Check.Equal(2.25, component.SimulationSeconds);
            component.Advance(.25, [DisturbanceEdit.Set(9, source with { StrengthPerSecond = 2 })]);
            component.Publish();
            Check.Equal(4.5f, component.Acquire().Sample(p).Y);

            var cancellation = new ActiveLocalFlow(authored, layout);
            var unit = new FlowDisturbance(right, Vector3.UnitY, 1, 0);
            cancellation.Advance(0, [DisturbanceEdit.Set(3, unit with { Strength = 16777216, Direction = -Vector3.UnitY }),
                DisturbanceEdit.Set(1, unit with { Strength = 16777216 }), DisturbanceEdit.Set(2, unit)]);
            Check.Equal(false, cancellation.Publish().Changed);
            Check.Equal(0, cancellation.Acquire().DynamicOwners);
            cancellation.Advance(0, [DisturbanceEdit.Remove(2), DisturbanceEdit.Set(4, unit)]);
            cancellation.Publish();
            Check.Equal(1f, cancellation.Acquire().Sample(q).Y);
            var heldCancellation = cancellation.Acquire();
            Check.Equal(default(ActiveFlowStep), cancellation.Advance(1));
            Check.Equal(false, cancellation.Publish().Changed);
            Check.Equal(true, ReferenceEquals(heldCancellation, cancellation.Acquire()));
        }
    }

    public static void FailedUpdates()
    {
        var lattice = new DomainLattice(30, 8, 8, 8);
        var root = new CellAddress(new(-3, 2, -1), default, 0);
        var owner = root;
        for (int i = 0; i < 26; i++) owner = lattice.GetChild(owner, i % 8);
        var fine = owner;
        for (int i = 0; i < 4; i++) fine = lattice.GetChild(fine, i % 8);
        var corner = lattice.GetChild(owner, 7);
        var config = new FlowField(FlowSource.Uniform(lattice, Vector3.Zero, root), 26, 30, 30);
        var authored = new LocalFlowField(config, LocalFlowLayout.Compressed).SetAbsolute(fine, new(float.MaxValue, 0, 0));
        var active = new ActiveLocalFlow(authored);
        var safe = new FlowDisturbance(corner, Vector3.UnitZ, 1, 1);
        active.Advance(1, [DisturbanceEdit.Set(1, safe)]);
        active.Publish();
        var prior = active.Acquire();
        var sample = lattice.GetCenter(corner);
        Check.Equal(Vector3.UnitZ * 2, prior.Sample(sample));
        Check.Throws<ArgumentOutOfRangeException>(() => active.Advance(double.NaN));
        Check.Throws<ArgumentOutOfRangeException>(() => active.Advance(-1));
        Check.Throws<ArgumentOutOfRangeException>(() => active.Advance(0, [DisturbanceEdit.Set(4, safe with { Cell = root })]));
        Check.Throws<ArgumentOutOfRangeException>(() => active.Advance(0, [DisturbanceEdit.Set(4, safe with { Direction = new(0, float.NaN, 0) })]));
        Check.Throws<OverflowException>(() => active.Advance(1,
            [DisturbanceEdit.Remove(1), DisturbanceEdit.Set(2, safe with { Direction = new(float.MaxValue, 0, 0) })]));
        Check.Equal(1, active.DisturbanceCount);
        Check.Equal(1d, active.SimulationSeconds);

        // The transient is finite by itself. It overflows only where the coarse region intersects a deep authored value.
        active.Advance(0, [DisturbanceEdit.Set(2, new(owner, new(float.MaxValue, 0, 0), 1, 0))]);
        active.Advance(1, [DisturbanceEdit.Remove(1)]);
        Check.Throws<OverflowException>(() => active.Publish());
        Check.Equal(true, ReferenceEquals(prior, active.Acquire()));
        Check.Equal(1d, active.SimulationSeconds);
        Check.Equal((1, 1), (active.DisturbanceCount, active.ActiveCount));
        active.Advance(1);
        active.Publish();
        Check.Equal(Vector3.UnitZ * 3, active.Acquire().Sample(sample));
        Check.Equal(Vector3.UnitZ * 2, prior.Sample(sample));
        Check.Throws<ArgumentOutOfRangeException>(() => active.Acquire().Evaluate(default, 30));
    }

    public static void Replay()
    {
        var lattice = new DomainLattice(30, 7, 5, 6);
        var authored = new LocalFlowField(new(FlowSource.Uniform(lattice, new(1, 2, 3)), 2, 7, 7));
        DomainPoint[] points = [new(-2, 2, 1), new(-1, 2, 1), new(0, 2, 1), new(1, 2, 1), new(30, 5, 6), new(2, 5, 4)];
        authored = authored.SetAbsolute(lattice.Resolve(points[1], 6), default);
        var controls = new[] { new ActiveLocalFlow(authored), new ActiveLocalFlow(authored, LocalFlowLayout.Compressed),
            new ActiveLocalFlow(authored, LocalFlowLayout.Compressed, true, false) };
        var random = new Random(906);
        var reference = new SortedDictionary<long, FlowDisturbance>();
        var history = new List<(ActiveFlowObservation View, Vector3[] Values)>();
        for (int step = 0; step < 60; step++)
        {
            var edits = new DisturbanceEdit[4];
            for (int i = 0; i < edits.Length; i++)
            {
                long id = random.Next(18);
                if (random.Next(5) == 0)
                {
                    edits[i] = DisturbanceEdit.Remove(id);
                    reference.Remove(id);
                }
                else
                {
                    var cell = lattice.Resolve(points[random.Next(points.Length)], random.Next(2, 8));
                    var source = new FlowDisturbance(cell, new(random.Next(-3, 4), random.Next(-3, 4), random.Next(-3, 4)),
                        random.Next(1, 8) * .25, random.Next(-3, 3) * .5);
                    edits[i] = DisturbanceEdit.Set(id, source);
                    reference[id] = source;
                }
            }
            foreach (var (id, source) in reference.ToArray())
            {
                double strength = source.Strength + source.StrengthPerSecond / 4;
                if (strength <= 0) reference.Remove(id);
                else reference[id] = source with { Strength = strength };
            }
            foreach (var control in controls) control.Advance(.25, edits);
            if (step % 3 != 2) continue;
            var expected = points.Select(p => Oracle(p, reference, lattice, authored)).ToArray();
            foreach (var control in controls)
            {
                control.Publish();
                var view = control.Acquire();
                history.Add((view, expected));
                Check.Equal(reference.Count, control.DisturbanceCount);
                Check.Equal(reference.Values.Count(v => v.StrengthPerSecond != 0), control.ActiveCount);
            }
        }
        foreach (var (view, values) in history)
        {
            var bulk = new Vector3[points.Length];
            view.SamplePositions(points, bulk);
            for (int i = 0; i < points.Length; i++) AssertBits(values[i], bulk[i]);
        }
    }

    public static void Readers()
    {
        var lattice = new DomainLattice(30, 6, 6, 6);
        var component = new ActiveLocalFlow(new LocalFlowField(new(FlowSource.Uniform(lattice, Vector3.Zero), 2, 6, 6)));
        var p = new DomainPoint(-.5, 0, 0);
        var q = new DomainPoint(.5, 0, 0);
        var left = lattice.Resolve(p, 6);
        var right = lattice.Resolve(q, 6);
        var held = component.Acquire();
        using var start = new Barrier(3);
        Task[] readers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
        {
            start.SignalAndWait();
            for (int i = 0; i < 4000; i++)
            {
                var observation = component.Acquire();
                Check.Equal((float)observation.Revision, observation.Sample(p).Y);
                Check.Equal((float)observation.Revision, observation.Sample(q).Y);
                Check.Equal(Vector3.Zero, held.Sample(p));
                Thread.Yield();
            }
        })).ToArray();
        start.SignalAndWait();
        for (int i = 1; i <= 250; i++)
        {
            component.Advance(.25, [DisturbanceEdit.Set(1, new(left, Vector3.UnitY, i, 0)),
                DisturbanceEdit.Set(2, new(right, Vector3.UnitY, i, 0))]);
            component.Publish();
        }
        Task.WaitAll(readers);
        Check.Equal(250L, component.Acquire().Revision);
    }

    private static Vector3 Oracle(DomainPoint p, SortedDictionary<long, FlowDisturbance> sources, DomainLattice lattice, LocalFlowField authored)
    {
        var applicable = sources.Values.Where(s => Inside(p, lattice.GetBounds(s.Cell))).GroupBy(s => s.Cell).OrderBy(g => g.Key.Depth);
        Vector3 dynamic = default;
        foreach (var cell in applicable)
        {
            Vector3 sum = default;
            foreach (var s in cell)
                sum = new((float)((double)sum.X + (float)(s.Strength * s.Direction.X)),
                    (float)((double)sum.Y + (float)(s.Strength * s.Direction.Y)),
                    (float)((double)sum.Z + (float)(s.Strength * s.Direction.Z)));
            dynamic = new((float)((double)dynamic.X + sum.X), (float)((double)dynamic.Y + sum.Y), (float)((double)dynamic.Z + sum.Z));
        }
        var basis = authored.Sample(p);
        return dynamic == Vector3.Zero ? basis : new((float)((double)basis.X + dynamic.X),
            (float)((double)basis.Y + dynamic.Y), (float)((double)basis.Z + dynamic.Z));
    }

    private static bool Inside(DomainPoint p, DomainBounds b) => p.X >= b.Min.X && p.X < b.Max.X &&
        p.Y >= b.Min.Y && p.Y < b.Max.Y && p.Z >= b.Min.Z && p.Z < b.Max.Z;

    private static void AssertBits(Vector3 expected, Vector3 actual)
    {
        Check.Equal(BitConverter.SingleToUInt32Bits(expected.X), BitConverter.SingleToUInt32Bits(actual.X));
        Check.Equal(BitConverter.SingleToUInt32Bits(expected.Y), BitConverter.SingleToUInt32Bits(actual.Y));
        Check.Equal(BitConverter.SingleToUInt32Bits(expected.Z), BitConverter.SingleToUInt32Bits(actual.Z));
    }
}
