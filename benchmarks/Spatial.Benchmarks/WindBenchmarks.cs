using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static readonly DomainLattice WindLattice = new(30, 8, 4, 8);
    private static readonly DomainBounds WindBox = new(new(-256, 0, -256), new(0, 16, 0));
    private static readonly Vector3 PrevailingWind = new(3, 0, -4);
    private static readonly WindTextureMapping WindMapping = new(256, 256, new(1, -2));

    private static void MeasureWind(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        switch (scene)
        {
            case "sampling": WindSamplingScreen(rows, profile, size); break;
            case "granularity": WindDepthScreen(rows, size); break;
            case "bulk": WindBulkScreen(rows, size); break;
            case "readers": WindReaderScreen(rows, int.Parse(profile.AsSpan("readers-".Length)), size); break;
            case "particles": WindParticleScreen(rows, profile, size); break;
            default: throw new ArgumentException("Unknown wind benchmark scene.", nameof(scene));
        }
    }

    private static (WindField Field, Vector2[] Raw, long Allocation, double SetupNs) BuildWind(string profile, int extent)
    {
        var raw = profile is "constant" or "waves" ? [] : new Vector2[checked(extent * extent)];
        for (int z = 0; z < extent && raw.Length != 0; z++)
        for (int x = 0; x < extent; x++)
            raw[z * extent + x] = new((x * 13 + z * 7 & 31) - 12, (x * 3 - z * 5 & 31) - 18);
        long before = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
        var source = profile switch
        {
            "constant" => WindSource.Constant(PrevailingWind),
            "waves" => WindSource.Procedural(new(PrevailingWind, new(8, 0, 9), .03125, .125, 0)),
            "nearest" or "bilinear" => WindSource.FromTexture(new(extent, extent, raw), WindMapping,
                profile == "nearest" ? WindInterpolation.Nearest : WindInterpolation.Bilinear),
            _ => throw new ArgumentException("Unknown wind source.", nameof(profile))
        };
        var field = new WindField(WindLattice, source, 5);
        return (field, raw, GC.GetAllocatedBytesForCurrentThread() - before, ToNs(Stopwatch.GetTimestamp() - start));
    }

    private static void WindSamplingScreen(List<AppMeasurement> rows, string profile, int size)
    {
        var (field, raw, allocation, setup) = BuildWind(profile, size);
        var source = field.Source;
        var positions = WindPositions(4096);
        var memory = new { StructuralBytes = source.TextureBacking?.PayloadBytes ?? 0, CreationAllocatedBytes = allocation,
            SetupNs = setup, FieldBytes = Unsafe.SizeOf<WindField>(), PositionBytes = Unsafe.SizeOf<DomainPoint>() };
        foreach (string mode in new[] { "local", "coherent", "clustered", "shuffled", "wrap" })
        {
            DomainPoint Point(int i) => mode switch
            {
                "local" => new(-12.25, 0, -19.75),
                "coherent" => new(-128 + (i & 127) * .25, 0, -128 + (i >> 7 & 31) * .25),
                "clustered" => positions[i & 4095] with { X = -32 + (positions[i & 4095].X % 16), Z = -16 + (positions[i & 4095].Z % 16) },
                "wrap" => new(-256 + ((i & 127) - 64) * .125, 0, -256 + ((i >> 7 & 31) - 16) * .125),
                _ => positions[i & 4095]
            };
            var input = Enumerable.Range(0, 4096).Select(Point).ToArray();
            var proofs = VerifySamples(field, profile, raw, size, input, i => 3);
            MeasureApp(rows, "W01", $"{profile}-{mode}", input.Length, 16384,
                i => WindHash(field.SampleSource(input[i & 4095], 3)), i => proofs[i & 4095], memory: memory);
            if (mode == "local")
                MeasureApp(rows, "W01", $"{profile}-bare-source", input.Length, 16384,
                    i => WindHash(source.Sample(input[i & 4095], 3)), i => proofs[i & 4095], memory: memory);
            if (mode == "local" && profile == "constant")
                MeasureApp(rows, "W01", "constant-direct-value", 1, 16384,
                    _ => WindHash(PrevailingWind), _ => proofs[0], memory: memory);
        }
        if (profile != "bilinear" || size != 256) return;
        foreach (bool jump in new[] { false, true })
        {
            double AtTime(int i) => jump ? 1e12 + i * 4096.25 : i * .125;
            var position = new[] { new DomainPoint(-15.25, 0, 205.5) };
            var proofs = Enumerable.Range(0, 4096).Select(i =>
            {
                var expected = WindReference(profile, raw, size, position[0], AtTime(i));
                var actual = field.SampleSource(position[0], AtTime(i));
                Check(Vector3.Distance(actual, expected) <= .00001f, "wind temporal oracle");
                return WindHash(actual);
            }).ToArray();
            MeasureApp(rows, "W01", jump ? "bilinear-time-jumps" : "bilinear-time-varying", 4096, 16384,
                i => WindHash(field.SampleSource(position[0], AtTime(i & 4095))), i => proofs[i & 4095], memory: memory);
        }
        MeasureApp(rows, "W01", "change-drift-share-texture", 1, 8192, i =>
        {
            var replacement = WindSource.FromTexture(source.TextureBacking!, WindMapping with { Drift = new(i & 3, -2) }, WindInterpolation.Bilinear);
            return ReferenceEquals(replacement.TextureBacking, source.TextureBacking) ? 1UL : 0;
        }, _ => 1, memory: memory);
        MeasureApp(rows, "W01", "copy-source-texture", size * size, 8,
            _ => (ulong)new WindTexture(size, size, raw).PayloadBytes, _ => (ulong)(raw.Length * 8), memory: memory);
    }

    private static void WindDepthScreen(List<AppMeasurement> rows, int size)
    {
        var (field, raw, _, _) = BuildWind("bilinear", 256);
        var positions = WindPositions(size);
        var output = new Vector3[size];
        foreach (int depth in new[] { 3, 5, 6, 9, 15, 30 })
        {
            var configured = field.WithEvaluationDepth(depth);
            var addresses = positions.Select(p => WindLattice.Resolve(p, depth)).ToArray();
            var centers = addresses.Select(WindLattice.GetCenter).ToArray();
            var expected = VerifySamples(field, "bilinear", raw, 256, centers, _ => 0);
            Check(ReferenceEquals(configured.Source, field.Source), "wind depth source identity");
            var memory = new { StructuralBytes = field.Source.TextureBacking!.PayloadBytes, FieldBytes = Unsafe.SizeOf<WindField>(),
                OutputBytes = output.Length * 12L, HorizontalCells = 1L << (2 * depth) };
            MeasureApp(rows, "W02", $"discrete-position-{depth}", size, 8192, i => WindHash(configured.Evaluate(positions[i % size], 0)),
                i => expected[i % size], memory: memory);
            MeasureApp(rows, "W02", $"direct-address-{depth}", size, 8192, i => WindHash(configured.SampleAtCenter(addresses[i % size], 0)),
                i => expected[i % size], memory: memory);
            MeasureApp(rows, "W02", $"address-conversion-{depth}", size, 8192, i =>
                WindPointHash(WindLattice.GetCenter(WindLattice.Resolve(positions[i % size], depth))),
                i => WindPointHash(centers[i % size]), memory: memory);
            MeasureApp(rows, "W02", $"discrete-bulk-{depth}", size, 32, _ =>
            {
                configured.SamplePositions(positions, 0, output, WindSampling.Discrete);
                return WindHash(output[0]) ^ WindHash(output[^1]);
            }, _ => expected[0] ^ expected[^1], memory: memory);

            int count = Math.Min(size, (int)Math.Min(int.MaxValue, 1L << (2 * depth)));
            ulong prefix = WindHash(field.SampleAtCenter(new(default, default, depth), 0)) ^ WindHash(field.SampleAtCenter(
                new(default, new((count - 1) & ((1L << depth) - 1), 0, (count - 1) >> depth), depth), 0));
            MeasureApp(rows, "W02", $"bounded-slice-{depth}", count, 32, _ =>
            {
                var result = field.SampleRootSlice(default, depth, 0, 0, 0, output);
                return (uint)result.Written ^ WindHash(output[0]) ^ WindHash(output[result.Written - 1]);
            }, _ => (uint)count ^ prefix, memory: memory);
        }
        int[] depths = [3, 9, 5, 3];
        MeasureApp(rows, "W02", "change-eval-depth", 1, 16384, i =>
        {
            var configured = field.WithEvaluationDepth(depths[i & 3]);
            return ReferenceEquals(configured.Source, field.Source) ? (uint)configured.EvaluationDepth : ulong.MaxValue;
        }, i => (uint)depths[i & 3], memory: new { StructuralBytes = field.Source.TextureBacking!.PayloadBytes });
    }

    private static void WindBulkScreen(List<AppMeasurement> rows, int size)
    {
        var (field, raw, _, _) = BuildWind("bilinear", 512);
        var input = WindPositions(size);
        var output = new Vector3[size];
        var addresses = input.Select(p => WindLattice.Resolve(p, 9)).ToArray();
        var reference = input.Select(p => WindReference("bilinear", raw, 512, p, 0)).ToArray();
        field.SamplePositions(input, 0, output);
        for (int i = 0; i < size; i++)
            Check(Vector3.Distance(reference[i], output[i]) <= .00001f, "wind complete bulk oracle");
        ulong proof = WindVectorTriple(output);
        var memory = new { StructuralBytes = field.Source.TextureBacking!.PayloadBytes,
            PositionBufferBytes = size * (long)Unsafe.SizeOf<DomainPoint>(), AddressBufferBytes = size * (long)Unsafe.SizeOf<CellAddress>(),
            OutputBytes = size * (long)Unsafe.SizeOf<Vector3>() };
        int loops = size >= 262_144 ? 3 : 12;
        MeasureApp(rows, "W03", "position-bulk", size, loops,
            _ => { field.SamplePositions(input, 0, output); return WindVectorTriple(output); }, _ => proof, memory: memory);
        MeasureApp(rows, "W03", "position-scalar-loop", size, loops, _ =>
        {
            for (int i = 0; i < input.Length; i++) output[i] = field.SampleSource(input[i], 0);
            return WindVectorTriple(output);
        }, _ => proof, memory: memory);
        field.SampleAddresses(addresses, 0, output);
        for (int i = 0; i < size; i++)
            Check(output[i] == field.SampleAtCenter(addresses[i], 0), "wind complete logical bulk parity");
        proof = WindVectorTriple(output);
        MeasureApp(rows, "W03", "address-bulk", size, loops,
            _ => { field.SampleAddresses(addresses, 0, output); return WindVectorTriple(output); }, _ => proof, memory: memory);
    }

    private static DomainPoint[] WindPositions(int size)
    {
        var random = new Random(73);
        var points = new DomainPoint[size];
        for (int i = 0; i < points.Length; i++) points[i] = new(random.Next(-16384, 16384) / 16.0, 0, random.Next(-16384, 16384) / 16.0);
        return points;
    }

    private static ulong[] VerifySamples(WindField field, string profile, Vector2[] raw, int extent, DomainPoint[] input, Func<int, double> time)
    {
        var hashes = new ulong[input.Length];
        for (int i = 0; i < input.Length; i++)
        {
            var actual = field.SampleSource(input[i], time(i));
            var expected = WindReference(profile, raw, extent, input[i], time(i));
            Check(Vector3.Distance(actual, expected) <= .00001f, "wind scalar reference");
            hashes[i] = WindHash(actual);
        }
        return hashes;
    }

    private static Vector3 WindReference(string profile, Vector2[] raw, int size, DomainPoint p, double time)
    {
        if (profile == "constant") return PrevailingWind;
        if (profile == "waves")
        {
            double a = Math.Tau * (p.X / 32 + p.Z / 32 - time / 8);
            double b = Math.Tau * (p.Z / 32 - p.X / 32 + time / 8);
            return new((float)(3 + 8 * Math.Sin(a)), 0, (float)(-4 + 9 * Math.Cos(b)));
        }
        double u = (p.X - time) * size / 256;
        double v = (p.Z + 2 * time) * size / 256;
        long x = (long)Math.Floor(u), z = (long)Math.Floor(v);
        if (profile == "nearest")
        {
            var nearest = Raw((long)Math.Floor(u + .5), (long)Math.Floor(v + .5));
            return new(nearest.X, 0, nearest.Y);
        }
        var a0 = Raw(x, z);
        var a1 = Raw(x + 1, z);
        var b0 = Raw(x, z + 1);
        var b1 = Raw(x + 1, z + 1);
        double tx = u - x, tz = v - z;
        return new(Weighted(a0.X, a1.X, b0.X, b1.X), 0, Weighted(a0.Y, a1.Y, b0.Y, b1.Y));

        Vector2 Raw(long px, long pz) => raw[(int)(pz & (size - 1)) * size + (int)(px & (size - 1))];
        float Weighted(float a, float b, float c, float d) =>
            (float)((1 - tz) * ((1 - tx) * a + tx * b) + tz * ((1 - tx) * c + tx * d));
    }

    private static ulong WindHash(Vector3 v) => Mix(Mix(BitConverter.SingleToUInt32Bits(v.X), BitConverter.SingleToUInt32Bits(v.Y)),
        BitConverter.SingleToUInt32Bits(v.Z));
    private static ulong WindVectorTriple(Vector3[] v) => Mix(Mix(WindHash(v[0]), WindHash(v[v.Length / 2])), WindHash(v[^1]));
    private static ulong WindPointHash(DomainPoint p) => Mix(Mix(BitConverter.DoubleToUInt64Bits(p.X), BitConverter.DoubleToUInt64Bits(p.Y)),
        BitConverter.DoubleToUInt64Bits(p.Z));
}
