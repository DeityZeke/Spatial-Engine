using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

internal static class PrevailingFlowTests
{
    public static void AxesAndReference()
    {
        var lattice = new DomainLattice(9, 8, 5, 4);
        CellAddress region = new(new(-1, -2, 1), default, 0);
        Vector3 baseline = new(2, -3, 4);
        Vector3[] x = Enumerable.Range(0, 8).Select(i => new Vector3(i, -i, 0)).ToArray();
        Vector3[] y = Enumerable.Range(0, 32).Select(i => new Vector3(12 - i, 0, i % 4)).ToArray();
        Vector3[] z = [new(-2, 3, 1), new(0, -3, -1)];
        for (int mask = 0; mask < 8; mask++)
        {
            bool ax = (mask & 1) != 0, ay = (mask & 2) != 0, az = (mask & 4) != 0;
            var source = FlowSource.Factorized(lattice, region, baseline, ax ? new(3, x) : default, ay ? new(5, y) : default, az ? new(1, z) : default);
            Check.Equal((FlowAxes)mask, source.Axes);
            Check.Equal(BitOperations.PopCount((uint)mask), source.Complexity);
            Check.Equal(ax ? 8 : 0, source.XEntries);
            Check.Equal(ay ? 32 : 0, source.YEntries);
            Check.Equal(az ? 2 : 0, source.ZEntries);
            Check.Equal(12L * (1 + source.XEntries + source.YEntries + source.ZEntries), source.RawBackingBytes);
            var expected = new Vector3[8 * 32 * 2];
            var positions = new DomainPoint[expected.Length];
            for (int iz = 0, slot = 0; iz < 2; iz++)
            for (int iy = 0; iy < 32; iy++)
            for (int ix = 0; ix < 8; ix++, slot++)
            {
                positions[slot] = new(-256 + (ix + .5) * 32, -64 + iy + .5, 16 + (iz + .5) * 8);
                expected[slot] = baseline + (ax ? x[ix] : default) + (ay ? y[iy] : default) + (az ? z[iz] : default);
            }
            var full = FlowSource.Full(lattice, region, new(3, 5, 1), expected);
            var output = new Vector3[expected.Length];
            source.SamplePositions(positions, output);
            Check.Equal(true, expected.AsSpan().SequenceEqual(output));
            full.SamplePositions(positions, output);
            Check.Equal(true, expected.AsSpan().SequenceEqual(output));
            var sample = source.Inspect(positions[expected.Length - 1]);
            Check.Equal(ax ? x[7] : default, sample.X);
            Check.Equal(ay ? y[31] : default, sample.Y);
            Check.Equal(az ? z[1] : default, sample.Z);
            Check.Equal(expected[^1], sample.Velocity);
            Check.Equal(4, full.Complexity);
            Check.Equal(FlowAxes.None, full.Axes);
        }

        var depthZero = FlowSource.Factorized(lattice, region, baseline, y: new(0, [new(-2, 3, -4)]));
        Check.Equal(1, depthZero.Complexity);
        Check.Equal(Vector3.Zero, depthZero.Sample(new(-45, -35, 18)));
        var nonseparable = FlowSource.Full(lattice, region, new(1, 1, 0), [Vector3.UnitX, -Vector3.UnitX, -Vector3.UnitX, Vector3.UnitX]);
        Vector3 a = nonseparable.Sample(new(-192, -56, 18)), b = nonseparable.Sample(new(-64, -56, 18));
        Vector3 c = nonseparable.Sample(new(-192, -40, 18)), d = nonseparable.Sample(new(-64, -40, 18));
        Check.Equal(Vector3.UnitX * 2, a + d);
        Check.Equal(-Vector3.UnitX * 2, b + c);

        float limit = float.MaxValue;
        var cancellation = FlowSource.Factorized(lattice, region, new(limit, 0, 0), new(0, [new(limit, 0, 0)]),
            new(0, [new(-limit, 0, 0)]));
        Check.Equal(new Vector3(limit, 0, 0), cancellation.Sample(new(-10, -50, 17)));
        Check.Throws<ArgumentOutOfRangeException>(() => FlowSource.Factorized(lattice, region, new(limit, 0, 0), new(0, [new(limit, 0, 0)])));
    }

    public static void OwnershipAndBounds()
    {
        var lattice = new DomainLattice(30, 8, 5, 10);
        var implicitSource = FlowSource.Uniform(lattice, new(5, -2, 1));
        var broad = new FlowField(implicitSource, 0, 30, 30);
        Check.Equal((UInt128)1 << 90, broad.FinestResidualCellsPerOwner);
        var fine = broad.WithOwnershipDepth(29);
        Check.Equal((UInt128)8, fine.FinestResidualCellsPerOwner);
        var finest = new GridPoint(DomainLattice.MinFinestCoordinate, DomainLattice.MaxFinestCoordinateExclusive - 1, -1);
        var residual = lattice.ResolveFinest(finest, 30);
        var center = lattice.GetCenter(residual);
        Check.Equal(lattice.ResolveFinest(finest, 29), fine.ResolveOwnership(center));
        Check.Equal(fine.ResolveOwnership(finest), fine.ResolveOwnership(residual));
        Check.Equal(fine.ResolveOwnership(finest), fine.ResolveResidualOwner(residual));
        Check.Equal(fine.ResolveOwnership(finest), fine.ResolveResidualOwner(fine.ResolveOwnership(finest)));
        Check.Throws<ArgumentOutOfRangeException>(() => fine.ResolveResidualOwner(lattice.ResolveFinest(finest, 28)));
        Check.Throws<ArgumentOutOfRangeException>(() => fine.WithResidualLimit(28));
        Check.Equal(true, ReferenceEquals(broad.Source, fine.Source));
        Check.Equal(broad.Sample(center), fine.Sample(center));
        Check.Equal(12L, implicitSource.RawBackingBytes);

        var region = lattice.ResolveFinest(finest, 29);
        var zoom = FlowSource.Factorized(lattice, region, default, x: new(30, [Vector3.UnitX, Vector3.UnitY]));
        var zoomField = new FlowField(zoom, 30, 30, 30);
        Check.Equal(Vector3.UnitX, zoomField.Sample(center));
        Check.Equal(Vector3.UnitY, zoomField.SampleAtCenter(lattice.ResolveFinest(finest with { X = finest.X + 1 }, 30)));
        Check.Throws<ArgumentOutOfRangeException>(() => zoomField.WithOwnershipDepth(29));
        Check.Throws<ArgumentOutOfRangeException>(() => zoomField.SampleAtCenter(lattice.ResolveFinest(finest with { X = finest.X + 2 }, 30)));
        Check.Throws<ArgumentOutOfRangeException>(() => zoomField.ResolveResidualOwner(lattice.ResolveFinest(finest with { X = finest.X + 2 }, 30)));
        Check.Throws<ArgumentOutOfRangeException>(() => FlowSource.Full(lattice, new(default, default, 0), new(30, 30, 30), []));
        Check.Throws<ArgumentOutOfRangeException>(() => FlowSource.Full(lattice, region, new(30, 30, 30), new Vector3[8], maxEntries: 7));
        Check.Throws<ArgumentOutOfRangeException>(() => FlowSource.Factorized(lattice, region, default, x: new(30, [Vector3.UnitX, Vector3.UnitY]), maxEntries: 1));
        Check.Throws<ArgumentOutOfRangeException>(() => implicitSource.Sample(new(double.PositiveInfinity, 0, 0)));
        Check.Throws<ArgumentOutOfRangeException>(() => implicitSource.Sample(new(double.NaN, 0, 0)));
        Check.Throws<ArgumentOutOfRangeException>(() => implicitSource.Sample(lattice.GetBounds(new(new(2097151, 0, 0), default, 0)).Max));

        var negative = FlowSource.Uniform(lattice, Vector3.UnitX, new(new(-1, 0, 0), default, 0));
        Check.Equal(Vector3.UnitX, negative.Sample(new(-double.Epsilon, 0, 0)));
        Check.Throws<ArgumentOutOfRangeException>(() => negative.Sample(default));

        var root = new GridPoint(-1, 0, 0);
        var lowerRegion = new CellAddress(root, default, 1);
        var upperRegion = new CellAddress(root, new(1, 1, 1), 1);
        var lower = new FlowField(FlowSource.Uniform(lattice, Vector3.UnitX, lowerRegion), 1, 30, 0);
        var upper = new FlowField(FlowSource.Uniform(lattice, Vector3.UnitY, upperRegion), 1, 30, 0);
        var lowerPoint = lattice.GetCenter(lowerRegion);
        Check.Equal(Vector3.UnitX, lower.Sample(lowerPoint));
        Check.Throws<ArgumentOutOfRangeException>(() => lower.Evaluate(lowerPoint));
        Check.Throws<ArgumentOutOfRangeException>(() => upper.Evaluate(lowerPoint));
        Check.Equal(Vector3.UnitY, upper.Evaluate(lattice.GetCenter(upperRegion)));
    }

    public static void Encoding()
    {
        for (uint code = 1; code < 64; code++)
        {
            int a = (int)(code & 3), b = (int)((code >> 2) & 3), c = (int)(code >> 4);
            bool legal = a != 3 && b != 3 && c != 3;
            Check.Equal(legal, FlowVectorCodec.TryDecodeDirection(new(code, 2), FlowEncoding.Weighted18, out var decoded));
            if (legal) Check.Equal(new Vector3(2 * Math.Sign(4 * Digit(a) + 2 * Digit(b) + Digit(c)), 0, 0), decoded);
        }
        Check.Equal(true, FlowVectorCodec.TryDecodeDirection(new(1u | (2u << 2) | (1u << 4) | (2u << 16), 4), FlowEncoding.Weighted18, out var diagonal));
        Check.Equal(new Vector3((float)(12 / Math.Sqrt(10)), 0, (float)(-4 / Math.Sqrt(10))), diagonal);
        Check.Equal(false, FlowVectorCodec.TryDecodeDirection(new(32, 1), FlowEncoding.Signed18, out _));
        Check.Equal(false, FlowVectorCodec.TryDecodeDirection(new(3, 1), FlowEncoding.Signs6, out _));
        Check.Equal(false, FlowVectorCodec.TryDecodeDirection(new(1, 0), FlowEncoding.Weighted18, out _));
        Check.Equal(false, FlowVectorCodec.TryDecodeDirection(new(1u << 18, 1), FlowEncoding.Weighted18, out _));
        foreach (var encoding in new[] { FlowEncoding.Weighted18, FlowEncoding.Signed18, FlowEncoding.Signs6 })
        {
            Check.Equal(default, FlowVectorCodec.EncodeDirection(default, encoding));
            Check.Equal(true, FlowVectorCodec.TryDecodeDirection(FlowVectorCodec.EncodeDirection(new(float.Epsilon, 0, 0), encoding), encoding, out var tiny));
            Check.Equal(new Vector3(float.Epsilon, 0, 0), tiny);
            Check.Equal(true, FlowVectorCodec.TryDecodeDirection(FlowVectorCodec.EncodeDirection(new(-float.MaxValue, 0, 0), encoding), encoding, out var large));
            Check.Equal(new Vector3(-float.MaxValue, 0, 0), large);
            Check.Throws<ArgumentOutOfRangeException>(() => FlowVectorCodec.EncodeDirection(new(float.MaxValue, float.MaxValue, 0), encoding));
            double bound = encoding == FlowEncoding.Weighted18 ? 7 : encoding == FlowEncoding.Signed18 ? 1.4 : 36;
            for (int i = 0; i < 4000; i++)
            {
                double y = (i + .5) / 2000 - 1, rho = Math.Sqrt(1 - y * y), theta = i * 2.399963229728653;
                var v = new Vector3((float)(rho * Math.Cos(theta) * 10), (float)(10 * y), (float)(rho * Math.Sin(theta) * 10));
                Check.Equal(true, FlowVectorCodec.TryDecodeDirection(FlowVectorCodec.EncodeDirection(v, encoding), encoding, out var roundTrip));
                double angle = Math.Atan2(Vector3.Cross(v, roundTrip).Length(), Vector3.Dot(v, roundTrip)) * 180 / Math.PI;
                Check.Equal(true, angle <= bound && Math.Abs(roundTrip.Length() - v.Length()) <= 2e-6);
            }
        }
        Check.Equal(false, FlowVectorCodec.TryDecodeVelocity(512, 8, out _));
        Check.Equal(false, FlowVectorCodec.TryDecodeVelocity(1u << 30, 8, out _));
        Check.Equal(true, FlowVectorCodec.TryDecodeVelocity(FlowVectorCodec.EncodeVelocity(new(-8, 4, 8), 8), 8, out var packed));
        Check.Equal(-8f, packed.X);
        Check.Equal(8f, packed.Z);
        Check.Equal(true, Math.Abs(packed.Y - 4) <= 8f / (2 * 511) + 1e-6);
        Check.Throws<ArgumentOutOfRangeException>(() => FlowVectorCodec.EncodeVelocity(new(9, 0, 0), 8));

        static int Digit(int code) => code == 1 ? 1 : code == 2 ? -1 : 0;
    }

    public static void BulkAndReaders()
    {
        var lattice = new DomainLattice(8, 8, 6, 8);
        CellAddress region = new(new(-1, 0, 0), default, 0);
        Vector3[] altitude = [new(2, 0, 0), new(4, 0, 0), new(6, 0, 0), new(-8, 0, 0)];
        var source = FlowSource.Factorized(lattice, region, default, y: new(2, altitude), format: new(FlowEncoding.Weighted18));
        Check.Equal(44L, source.RawBackingBytes);
        altitude[0] = new(1, 2, 3);
        var field = new FlowField(source, 3, 8, 6);
        var copy = field.WithSource(FlowSource.Uniform(lattice, Vector3.UnitY));
        Check.Equal(Vector3.UnitY, copy.Sample(new(-2, 2, 5)));
        Check.Equal(new Vector3(2, 0, 0), field.Sample(new(-2, 2, 5)));
        Check.Throws<ArgumentException>(() => field.WithSource(FlowSource.Uniform(new(8, 8, 6, 8), default)));
        DomainPoint[] points = [new(-127, .5, 5), new(-127, 16, 5), new(-127, 32, 5), new(-127, 48, 5)];
        Vector3[] answer = [new(2, 0, 0), new(4, 0, 0), new(6, 0, 0), new(-8, 0, 0)];
        FlowIndex[] indices = points.Select(source.Locate).ToArray();
        CellAddress[] addresses = points.Select(p => lattice.Resolve(p, 6)).ToArray();
        var output = new Vector3[4];
        source.SampleIndices(indices, output);
        Check.Equal(true, answer.AsSpan().SequenceEqual(output));
        source.SampleAddresses(addresses, output);
        Check.Equal(true, answer.AsSpan().SequenceEqual(output));
        Check.Throws<ArgumentException>(() => source.SampleIndex(default));
        Check.Throws<ArgumentException>(() => copy.Source.SampleIndex(indices[0]));
        Check.Throws<ArgumentException>(() => source.SamplePositions(points, new Vector3[3]));
        Check.Throws<ArgumentOutOfRangeException>(() => source.SamplePositions([points[0], default], output));
        Check.Equal(answer[0], output[0]);
        Check.Equal(answer[1], output[1]);
        Parallel.For(0, 4, reader =>
        {
            var configured = field.WithSamplingDepth(reader + 2).WithOwnershipDepth(reader + 3);
            for (int i = 0; i < 4096; i++)
            {
                int slot = i & 3;
                Check.Equal(answer[slot], configured.Evaluate(points[slot]));
                Check.Equal(answer[slot], source.SampleIndex(indices[slot]));
            }
        });
    }
}
