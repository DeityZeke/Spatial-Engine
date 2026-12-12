using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

internal static class WindPreparationTests
{
    public static void Quantization()
    {
        var random = new Random(61);
        foreach (var lattice in new[] { new DomainLattice(0, 0, -20, 30), new(7, 12, -20, 4), new(30, -20, 30, 4), new(30, 8, 4, 6) })
        {
            var finest = lattice.GetCellSize(lattice.MaxDepth);
            for (int depth = 0; depth <= lattice.MaxDepth; depth++)
            {
                var quantizer = lattice.PrepareQuantization(depth);
                var width = lattice.GetCellSize(depth);
                foreach (double scalar in new[] { 0.0, -0.0, double.Epsilon, -double.Epsilon, -1.0, 1.0 })
                    Compare(new(scalar, scalar, scalar));
                for (int i = -12; i <= 12; i++)
                {
                    DomainPoint p = new(i * width.X, i * width.Y, i * width.Z);
                    Compare(p);
                    Compare(new(Math.BitDecrement(p.X), Math.BitDecrement(p.Y), Math.BitDecrement(p.Z)));
                    Compare(new(Math.BitIncrement(p.X), Math.BitIncrement(p.Y), Math.BitIncrement(p.Z)));
                }
                double min = DomainLattice.MinFinestCoordinate, max = DomainLattice.MaxFinestCoordinateExclusive;
                Compare(new(min * finest.X, min * finest.Y, min * finest.Z));
                Compare(new(Math.BitDecrement(max * finest.X), Math.BitDecrement(max * finest.Y), Math.BitDecrement(max * finest.Z)));
                Compare(new(max * finest.X, 0, 0));
                Compare(new(Math.BitDecrement(min * finest.X), 0, 0));
                Compare(new(0, double.NaN, 0));
                Compare(new(0, 0, double.PositiveInfinity));
                for (int i = 0; i < 512; i++)
                {
                    double Axis(double unit) => (random.NextInt64(-(1L << 51), 1L << 51) + .25) * unit;
                    Compare(new(Axis(finest.X), Axis(finest.Y), Axis(finest.Z)));
                }

                void Compare(DomainPoint p)
                {
                    DomainPoint expected;
                    try { expected = lattice.GetCenter(lattice.Resolve(p, depth)); }
                    catch (ArgumentOutOfRangeException)
                    {
                        Check.Throws<ArgumentOutOfRangeException>(() => lattice.QuantizeToCenter(p, depth));
                        Check.Throws<ArgumentOutOfRangeException>(() => quantizer.QuantizeToCenter(p));
                        Check.Throws<ArgumentOutOfRangeException>(() => quantizer.GetHorizontalIndices(p));
                        Check.Throws<ArgumentOutOfRangeException>(() => quantizer.ValidatePosition(p));
                        return;
                    }
                    Same(expected, lattice.QuantizeToCenter(p, depth));
                    Same(expected, quantizer.QuantizeToCenter(p));
                    Same(expected, quantizer.GetCenter(quantizer.GetCellIndices(p)));
                    Same(expected with { Y = 0 }, quantizer.QuantizeHorizontalToCenter(p));
                    quantizer.ValidatePosition(p);
                }
            }
            Check.Throws<ArgumentOutOfRangeException>(() => lattice.QuantizeToCenter(default, lattice.MaxDepth + 1));
            Check.Throws<ArgumentOutOfRangeException>(() => lattice.PrepareQuantization(-1));
        }
    }

    public static void Regions()
    {
        var lattice = new DomainLattice(30, 3, 0, 3);
        var texture = Texture();
        var region = new WindRegion(-1, 0, 2, 1, 3, 4);
        var points = new DomainPoint[] { new(-5.5, -.4, 1.1), new(-3.5, 4, 4.8), new(-3.001, -2, 4.8), new(-3, 0, 4), new(.5, 0, 2) };
        foreach (var source in new[]
        {
            WindSource.Constant(new(-3, 5, 0)),
            WindSource.Procedural(new(new(1, -3, 2), new(8, 4, 2), .125, .5, 42)),
            WindSource.FromTexture(texture, new(8, 8, new(1, -.5f)), WindInterpolation.Nearest),
            WindSource.FromTexture(texture, new(8, 8, new(1, -.5f)), WindInterpolation.Bilinear)
        })
        foreach (var mode in Enum.GetValues<WindPreparationMode>())
        {
            var field = new WindField(lattice, source, 3);
            var cache = new WindRegionSampler(mode, 12, packHorizontal: source.Representation == WindRepresentation.Texture);
            Check.Equal(true, cache.TryPrepare(field, region, 1));
            Check.Equal(true, cache.TryGetLocalIndex(points[0], out long index));
            Check.Equal(0L, index);
            Check.Equal(true, cache.TryGetLocalIndex(lattice.Resolve(points[1], 9), out index));
            Check.Equal(11L, index);
            Check.Equal(false, cache.TryGetLocalIndex(points[3], out _));
            foreach (var point in points) Check.Equal(field.Evaluate(point, 1), cache.Sample(point));
            Check.Equal(field.Evaluate(points[1], 1), cache.SampleLocal(index));
            int old = cache.PreparedCount;
            Check.Equal(true, cache.TryPrepare(field, region, 1));
            Check.Equal(old, cache.PreparedCount);
            Check.Equal(false, cache.Matches(field, region, -0.0));
            Check.Equal(field.Evaluate(points[0], 2), cache.SampleExact(field, points[0], 2));
            Check.Equal(1.0, cache.SampleTime);
            var alternate = field.WithSource(WindSource.FromTexture(texture, new(8, 8, new(-2, 1)), WindInterpolation.Bilinear));
            Check.Equal(false, cache.Matches(alternate, region, 1));
            Check.Equal(alternate.Evaluate(points[0], 1), cache.SampleExact(alternate, points[0], 1));
            var otherInterpolation = field.WithSource(WindSource.FromTexture(texture, new(8, 8, new(1, -.5f)), WindInterpolation.Bilinear));
            Check.Equal(false, cache.Matches(otherInterpolation, region, 1));
            var otherLattice = new WindField(new(30, 2, 0, 3), source, 3);
            Check.Equal(false, cache.Matches(otherLattice, region, 1));
            Check.Equal(true, cache.TryPrepare(field, region with { X = 3 }, 2));
            if (mode != WindPreparationMode.Dense) Check.Equal(0, cache.PreparedCount);
            Check.Equal(field.Evaluate(points[0], 2), cache.Sample(points[0]));
            Check.Throws<ArgumentOutOfRangeException>(() => cache.SampleLocal(12));
            Check.Throws<ArgumentOutOfRangeException>(() => cache.Sample(new(0, double.PositiveInfinity, 0)));
        }

        var sparse = new WindRegionSampler(WindPreparationMode.Sparse, 1);
        var fine = new WindField(lattice, WindSource.FromTexture(texture, new(8, 8, default), WindInterpolation.Bilinear), 3);
        Check.Equal(true, sparse.TryPrepare(fine, WindRegion.WholeRoot(0, 0, 3), 0));
        WindPreparationWork work = default;
        sparse.SampleTracked(default, ref work);
        sparse.SampleTracked(default, ref work);
        Check.Equal(fine.Evaluate(new(2.5, 0, 0), 0), sparse.SampleTracked(new(2.5, 0, 0), ref work));
        Check.Equal(1L, work.Hits);
        Check.Equal(2L, work.Misses);
        Check.Equal(1L, work.Fallbacks);
        Check.Equal(true, work.Collisions > 0);
        var depth30 = fine.WithEvaluationDepth(30);
        var huge = WindRegion.WholeRoot(0, 0, 30);
        Check.Equal(true, sparse.TryPrepare(depth30, huge, 0));
        Check.Equal(true, sparse.TryGetLocalIndex(new DomainPoint(Math.BitDecrement(8), 0, Math.BitDecrement(8)), out long last));
        Check.Equal((1L << 60) - 1, last);
        Check.Equal(depth30.Evaluate(new(Math.BitDecrement(8), 0, Math.BitDecrement(8)), 0), sparse.SampleLocal(last));
        Check.Equal(false, new WindRegionSampler(WindPreparationMode.Dense, 2048).TryPrepare(depth30, huge, 0));
        Check.Equal(false, new WindRegionSampler(WindPreparationMode.Dense, 64, true)
            .TryPrepare(fine.WithSource(WindSource.Constant(new(1, 2, 3))), WindRegion.WholeRoot(0, 0, 3), 0));
    }

    public static void Cadence()
    {
        var a = new WindRefreshCadence(.25);
        var b = new WindRefreshCadence(1);
        Check.Equal(new WindSampleTime(0, 0, true), a.Select(0));
        Check.Equal(new WindSampleTime(0, 0, true), b.Select(0));
        Check.Equal(new WindSampleTime(.125, 0, false), a.Select(.125));
        Check.Equal(new WindSampleTime(.25, .25, true), a.Select(.25));
        Check.Equal(new WindSampleTime(.25, 0, false), b.Select(.25));
        Check.Equal(.375, b.Select(.375).Age);
        Check.Equal(new WindSampleTime(.25, .25, false), a.Select(.25));
        Check.Equal(new WindSampleTime(1e12, 1e12, true), a.Select(1e12));
        Check.Equal(new WindSampleTime(-1, -1, true), a.Select(-1));
        Check.Equal(new WindSampleTime(-1, -1, true), a.Select(-1, contextChanged: true));
        a.SetInterval(0);
        Check.Equal(new WindSampleTime(-1, -1, true), a.Select(-1));
        Check.Equal(new WindSampleTime(-.99, -.99, true), a.Select(-.99));
        Check.Equal(1L, b.RefreshCount);
        Check.Throws<ArgumentOutOfRangeException>(() => a.Select(double.NaN));
        Check.Throws<ArgumentOutOfRangeException>(() => a.SetInterval(-.5));
        var field = new WindField(new(9, 3, 2, 3), WindSource.FromTexture(Texture(), new(8, 8, new(2, 0)), WindInterpolation.Bilinear), 3);
        var held = new WindRegionSampler(WindPreparationMode.LazyDense, 64);
        Check.Equal(true, held.TryPrepare(field, WindRegion.WholeRoot(0, 0, 3), b.Select(.5).SampleTime));
        DomainPoint point = new(2, 0, 1);
        Check.Equal(field.Evaluate(point, 0), held.Sample(point));
        Check.Equal(field.Evaluate(point, .5), held.SampleExact(field, point, .5));
        Check.Equal(false, held.Sample(point) == held.SampleExact(field, point, .5));
        Check.Equal(field.Evaluate(new(-2, 0, 0), 0), held.Sample(new(-2, 0, 0)));
    }

    public static void Particles()
    {
        var initial = new DomainPoint[1024];
        var box = new DomainBounds(new(-8, -2, -8), new(8, 2, 8));
        WindAdvection.Initialize(initial, box, 38);
        var lattice = new DomainLattice(30, 3, 1, 3);
        var source = WindSource.Procedural(new(new(5, 3, -2), new(8, 2, 6), .125, .25, 13));
        var direct = new WindField(lattice, source, 3);
        var region = WindRegion.WholeRoot(-1, -1, 3);
        var expected = initial.ToArray();
        for (int i = 0; i < 8; i++) WindAdvection.Advance(expected, direct, box, i / 8.0, .125, WindSampling.Discrete);
        Parallel.For(0, 4, i =>
        {
            var positions = initial.ToArray();
            var sampler = new WindRegionSampler((WindPreparationMode)(i % 3), i == 2 ? 9 : 64);
            var clock = new WindRefreshCadence(0);
            for (int step = 0; step < 8; step++)
            {
                double time = clock.Select(step / 8.0).SampleTime;
                if (i == 3) WindAdvection.AdvanceCoherent(positions, direct, box, time, .125);
                else
                {
                    Check.Equal(true, sampler.TryPrepare(direct, region, time));
                    WindAdvection.AdvancePrepared(positions, sampler, box, .125);
                }
            }
            Check.Equal(true, positions.SequenceEqual(expected));
            var slower = new WindRegionSampler(WindPreparationMode.Sparse, 17);
            var coarse = direct.WithEvaluationDepth(0);
            Check.Equal(true, slower.TryPrepare(coarse, WindRegion.WholeRoot(-1, 0, 0), -2));
            Check.Equal(coarse.Evaluate(new(-.5, 0, 1), -2), slower.Sample(new(-.5, 0, 1)));
        });
        var constant = direct.WithSource(WindSource.Constant(default));
        Check.Throws<ArgumentOutOfRangeException>(() => constant.SamplePositions([new(0, double.NaN, 0)], 0, new Vector3[1], WindSampling.Discrete));
    }

    private static WindTexture Texture() => new(2, 2, [new(4, 3), new(7, 6), new(-2, 1), new(8, 0)]);

    private static void Same(DomainPoint a, DomainPoint b)
    {
        Check.Equal(BitConverter.DoubleToInt64Bits(a.X), BitConverter.DoubleToInt64Bits(b.X));
        Check.Equal(BitConverter.DoubleToInt64Bits(a.Y), BitConverter.DoubleToInt64Bits(b.Y));
        Check.Equal(BitConverter.DoubleToInt64Bits(a.Z), BitConverter.DoubleToInt64Bits(b.Z));
    }
}
