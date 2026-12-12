using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

internal static class WindTests
{
    public static void Sources()
    {
        Vector3 wind = new(-3, 4, 12);
        var constant = WindSource.Constant(wind);
        Check.Equal(wind, constant.Sample(new(-40, 20, 1e30), -1e15));
        Check.Equal(13f, constant.Sample(default, 0).Length());
        Check.Equal(Vector3.Zero, WindSource.Constant(default).Sample(new(9, 2, 7), 1000));
        var waves = WindSource.Procedural(new(new(2, 0, -3), new(4, 0, 2), .25, .125, 0));
        Check.Equal(new Vector3(2, 0, -1), waves.Sample(default, 0));
        Check.Equal(new Vector3(6, 0, -3), waves.Sample(new(1, 5, 0), 0));
        Check.Equal(new Vector3(-2, 0, -3), waves.Sample(default, 2));
        var seeded = new WindWaves(new(3, 0, 2), new(2, 0, 3), .25, .125, 17);
        Check.Equal(WindSource.Procedural(seeded).Sample(default, -40), WindSource.Procedural(seeded).Sample(default, -40));
        Check.Equal(false, WindSource.Procedural(seeded with { Seed = 18 }).Sample(default, -40) ==
            WindSource.Procedural(seeded).Sample(default, -40));

        Vector2[] samples = [new(0, 20), new(8, 12), new(24, -4), new(32, -12)];
        var texture = new WindTexture(2, 2, samples);
        var mapping = new WindTextureMapping(4, 8, new(1, -2));
        var bilinear = WindSource.FromTexture(texture, mapping, WindInterpolation.Bilinear);
        var nearest = WindSource.FromTexture(texture, mapping, WindInterpolation.Nearest);
        samples[0] = new(100, 100);
        Check.Equal(new Vector3(0, 0, 20), bilinear.Sample(default, 0));
        Check.Equal(new Vector3(32, 0, -12), nearest.Sample(new(1, 99, 2), 0));
        Check.Equal(new Vector3(10, 0, 10), bilinear.Sample(new(1, -90, 1), 0));
        Check.Equal(new Vector3(10, 0, 10), bilinear.Sample(new(-3, 0, -7), 0));
        Check.Equal(new Vector3(10, 0, 10), bilinear.Sample(new(2, 2, -1), 1));
        Check.Equal(new Vector3(10, 0, 10), bilinear.Sample(new(1, 2, 1), -1e12));
        Check.Equal(new Vector3(0, 0, 20), bilinear.Sample(new(1L << 50, 2, 0), 0));
        Check.Equal(new Vector3(16, 0, 4), bilinear.Sample(new(1L << 50, 2, 0), 1));
        Close(bilinear.Sample(new(-1e-7, 0, 1), 0), bilinear.Sample(new(1e-7, 0, 1), 0), 2e-6f);
        var flat = WindSource.FromTexture(new(1, 1, [new(-8, 7)]), mapping, WindInterpolation.Bilinear);
        Check.Equal(new Vector3(-8, 0, 7), flat.Sample(new(111, 32, -2), -1e9));
        var extreme = WindSource.FromTexture(new(2, 1, [new(float.MaxValue, 0), new(-float.MaxValue, 0)]),
            new(2, 1, default), WindInterpolation.Bilinear);
        Check.Equal(Vector3.Zero, extreme.Sample(new(.5, 0, 0), 0));
        Check.Throws<ArgumentOutOfRangeException>(() => constant.Sample(new(double.NaN, 0, 0), 0));
        Check.Throws<ArgumentOutOfRangeException>(() => constant.Sample(default, double.PositiveInfinity));
        Check.Throws<ArgumentOutOfRangeException>(() => WindSource.FromTexture(texture, mapping with { PeriodZ = 0 }, WindInterpolation.Nearest));
        var fastDrift = WindSource.FromTexture(texture, mapping with { Drift = new(float.MaxValue, 0) }, WindInterpolation.Bilinear);
        Check.Throws<ArgumentOutOfRangeException>(() => fastDrift.Sample(default, double.MaxValue));
        Check.Throws<ArgumentException>(() => new WindTexture(int.MaxValue, int.MaxValue, samples));
        Check.Throws<ArgumentOutOfRangeException>(() => new WindTexture(1, 1, [new(float.NaN, 0)]));
        Check.Throws<ArgumentOutOfRangeException>(() => waves.Sample(new(0, 0, 0), double.NaN));
    }

    public static void Granularity()
    {
        var lattice = new DomainLattice(30, 6, 2, 4);
        var source = WindSource.FromTexture(new(2, 2, [new(0, 0), new(16, 0), new(0, 8), new(16, 8)]),
            new(64, 16, default), WindInterpolation.Bilinear);
        var coarse = new WindField(lattice, source, 3);
        DomainPoint p = new(-63.125, .01, -15.75), same = new(-57, .01, -14.01);
        Check.Equal(new Vector3(2, 0, 1), coarse.Evaluate(p, 0));
        Check.Equal(coarse.Evaluate(p, 0), coarse.Evaluate(same, 0));
        Check.Equal(new Vector3(6, 0, 1), coarse.Evaluate(new(-56, 0, -15.75), 0));
        Check.Equal(new Vector3(2, 0, 1), coarse.Evaluate(new(Math.BitDecrement(-56), 0, -15.75), 0));
        Check.Equal(new Vector3(2, 0, 1), coarse.Evaluate(new(0, 0, 0), 0));
        var fine = lattice.Resolve(p, 9);
        Check.Equal(new GridPoint(-1, 0, -1), fine.Root);
        Check.Equal(new Vector3(.46875f, 0, .265625f), coarse.WithEvaluationDepth(9).Evaluate(p, 0));
        Check.Equal(new Vector3(.5f, 0, .25f), coarse.WithEvaluationDepth(5).Evaluate(p, 0));
        Check.Equal(coarse.Evaluate(p, 0), coarse.EvaluateAtCenter(fine, 0));
        Check.Equal(coarse.SampleSource(lattice.GetCenter(fine), 0), coarse.SampleAtCenter(fine, 0));
        Check.Equal(false, coarse.SampleAtCenter(fine, 0) == coarse.EvaluateAtCenter(fine, 0));
        var moved = coarse;
        foreach (int depth in new[] { 9, 5, 3, 0, 30, 3 })
        {
            moved = moved.WithEvaluationDepth(depth);
            Check.Equal(true, ReferenceEquals(source, moved.Source));
            Check.Equal(true, ReferenceEquals(source.TextureBacking, moved.Source.TextureBacking));
            Check.Equal(coarse.SampleSource(p, 0), moved.SampleSource(p, 0));
            Check.Equal(moved.SampleAtCenter(lattice.Resolve(p, depth), 0), moved.Evaluate(p, 0));
        }
        Check.Equal(coarse.Evaluate(p, 0), moved.Evaluate(p, 0));
        var edge = lattice.ResolveFinest(new(DomainLattice.MinFinestCoordinate, 0, DomainLattice.MaxFinestCoordinateExclusive - 1), 30);
        var edgePosition = lattice.GetCenter(edge);
        Check.Equal(edge, lattice.Resolve(edgePosition, 30));
        Check.Equal(coarse.SampleSource(edgePosition, 0), coarse.WithEvaluationDepth(30).EvaluateAtCenter(edge, 0));
        Check.Equal((1L << 60), moved.SampleRootSlice(default, 30, 0, 0, 0, Span<Vector3>.Empty).Total);
        Check.Throws<ArgumentOutOfRangeException>(() => coarse.WithEvaluationDepth(31));
        Check.Throws<ArgumentOutOfRangeException>(() => coarse.EvaluateAtCenter(new CellAddress(default, new(-1, 0, 0), 5), 0));
        Check.Throws<ArgumentOutOfRangeException>(() => coarse.SampleRootSlice(default, 30, 0, long.MaxValue, 0, []));
        Check.Throws<InvalidOperationException>(() => default(WindField).SampleSource(default, 0));
    }

    public static void BulkAndReaders()
    {
        var lattice = new DomainLattice(30, 3, 1, 3);
        var source = WindSource.FromTexture(new(2, 2, [new(1, -1), new(2, -3), new(4, -5), new(7, -9)]),
            new(8, 8, new(1, 2)), WindInterpolation.Bilinear);
        var held = new WindField(lattice, source, 3);
        var positions = new[] { new DomainPoint(-2.2, 0, -.4), new DomainPoint(6.1, 0, 7.99), default };
        var addresses = positions.Select(p => lattice.Resolve(p, 9)).ToArray();
        var newer = held.WithSource(WindSource.Constant(new(40, 0, 0))).WithEvaluationDepth(9);
        Parallel.For(0, 8, reader =>
        {
            double time = reader - 4;
            Span<Vector3> actual = stackalloc Vector3[4];
            actual[3] = new(100, 100, 100);
            foreach (var policy in Enum.GetValues<WindSampling>())
            {
                held.SamplePositions(positions, time, actual, policy);
                for (int i = 0; i < positions.Length; i++)
                    Check.Equal(policy == WindSampling.Direct ? held.SampleSource(positions[i], time) : held.Evaluate(positions[i], time), actual[i]);
                held.SampleAddresses(addresses, time, actual, policy);
                for (int i = 0; i < positions.Length; i++)
                    Check.Equal(policy == WindSampling.Direct ? held.SampleAtCenter(addresses[i], time) : held.EvaluateAtCenter(addresses[i], time), actual[i]);
                Check.Equal(new Vector3(100, 100, 100), actual[3]);
            }
            Check.Equal(new Vector3(40, 0, 0), newer.SampleSource(positions[0], time));
            Check.Equal(false, newer.SampleSource(positions[0], time) == held.SampleSource(positions[0], time));
        });
        Span<Vector3> slice = stackalloc Vector3[3];
        Check.Equal(new WindSliceResult(2, 64), held.SampleRootSlice(new(-1, 0, 0), 3, 0, 62, 0, slice));
        Check.Equal(held.SampleAtCenter(new(new(-1, 0, 0), new(6, 0, 7), 3), 0), slice[0]);
        Check.Equal(held.SampleAtCenter(new(new(-1, 0, 0), new(7, 0, 7), 3), 0), slice[1]);
        Check.Throws<ArgumentException>(() => held.SamplePositions(positions, 0, new Vector3[2]));
        Check.Throws<ArgumentOutOfRangeException>(() => held.SampleAddresses(addresses, 0, new Vector3[3], (WindSampling)99));
        Check.Throws<ArgumentOutOfRangeException>(() => held.SamplePositions([], double.NaN, []));
    }

    public static void Particles()
    {
        var lattice = new DomainLattice(9, 3, 3, 3);
        var bounds = new DomainBounds(new(-4, -4, -4), new(4, 4, 4));
        DomainPoint[] particles = [new(3, 0, 0), new(-1, 0, -2)];
        Vector3 velocity = new(2, 1, -3);
        var field = new WindField(lattice, WindSource.Constant(velocity), 3);
        var control = particles.ToArray();
        WindAdvection.Advance(particles, field, bounds, 1000, .5);
        Check.Equal(new DomainPoint(-4, .5, -1.5), particles[0]);
        Check.Equal(new DomainPoint(0, .5, -3.5), particles[1]);
        WindAdvection.AdvanceUniform(control, velocity, bounds, .5);
        Check.Equal(true, control.SequenceEqual(particles));
        DomainPoint[] split = [new(3, 0, 0), new(-1, 0, -2)];
        WindAdvection.Advance(split, field, bounds, 1000, .25);
        WindAdvection.Advance(split, field, bounds, 1000.25, .25);
        Check.Equal(true, split.SequenceEqual(particles));
        WindAdvection.Advance(particles, new(lattice, WindSource.Constant(default), 3), bounds, -10, 31, WindSampling.Discrete);
        Check.Equal(true, control.SequenceEqual(particles));
        WindAdvection.Initialize(control, bounds, 71);
        WindAdvection.Initialize(particles, bounds, 71);
        Check.Equal(true, control.SequenceEqual(particles));
        Check.Equal(false, particles[0] == particles[1]);
        Check.Throws<ArgumentOutOfRangeException>(() => WindAdvection.Advance(particles, field, bounds, 0, -1));
    }

    private static void Close(Vector3 a, Vector3 b, float tolerance) =>
        Check.Equal(true, Vector3.Distance(a, b) <= tolerance);
}
