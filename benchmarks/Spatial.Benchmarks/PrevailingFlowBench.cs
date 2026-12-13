using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Flow;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasurePrevailingFlow(List<AppMeasurement> rows, string profile, int count, string scene)
    {
        if (scene == "encoding") { MeasureFlowEncoding(rows, profile, count); return; }
        if (scene == "factorization") { MeasureFlowFactorization(rows); return; }

        var lattice = new DomainLattice(30, 5, 4, 6);
        var region = new CellAddress(new(-1, 0, -1), default, 0);
        var bounds = lattice.GetBounds(region);
        var extent = new DomainPoint(32, 16, 64);
        var basis = new Vector3(8, 0, -2);
        bool constant = scene == "constant";
        bool texture = scene == "nearest";
        bool wind = profile == "r24";
        bool full = profile == "full";
        var format = FlowBenchFormat(profile);
        int dx = scene is "matched-large" ? 5 : 3;
        int dy = scene switch { "tall" => 16, "matched-large" => 6, "equal" => 3, _ => 4 };
        int dz = scene switch { "matched-large" => 5, "equal" => 3, _ => 2 };
        if (constant) dx = dy = dz = 0;
        if (texture) { dx = dz = 3; dy = 0; }
        var xs = Axis(dx, 0, !constant && profile != "y" && profile != "yz");
        var ys = Axis(dy, 1, !constant && !texture);
        var zs = Axis(dz, 2, !constant && profile != "y");
        var dense = full ? new Vector3[xs.Length * ys.Length * zs.Length] : [];
        for (int z = 0; full && z < zs.Length; z++)
        for (int y = 0; y < ys.Length; y++)
        for (int x = 0; x < xs.Length; x++) dense[(z * ys.Length + y) * xs.Length + x] = basis + xs[x] + ys[y] + zs[z];

        long startAlloc = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        var source = MakeSource();
        long coldTicks = Stopwatch.GetTimestamp() - start;
        long coldBytes = GC.GetAllocatedBytesForCurrentThread() - startAlloc;
        var evaluation = new FlowField(source, Math.Max(18, source.MinimumOwnershipDepth), 30, Math.Max(dx, Math.Max(dy, dz)));
        var positions = new DomainPoint[count];
        var addresses = new CellAddress[count];
        var indices = new FlowIndex[count];
        var values = new Vector3[count];
        var exact = new Vector3[count];
        var random = new Random(7214);
        int precision = Math.Max(dx, Math.Max(dy, dz));
        int side = 1 << precision;
        for (int i = 0; i < count; i++)
        {
            int x = scene == "sequential" ? i % side : random.Next(side);
            int y = scene == "clustered" ? random.Next(2) : random.Next(side);
            int z = scene == "clustered" ? random.Next(2) : random.Next(side);
            var root = constant && i % 4 == 1 ? new GridPoint(16383, 0, -8192) :
                constant && i % 4 == 2 ? new GridPoint(-16384, -200, 8191) : region.Root;
            addresses[i] = new(root, new(x, y, z), precision);
            positions[i] = lattice.GetCenter(addresses[i]);
            indices[i] = source.Locate(positions[i]);
            exact[i] = Expected(positions[i], true);
            Check(source.Sample(positions[i]) == exact[i], "flow point against analytic backing oracle");
        }
        var retained = new FlowSource[scene == "tall" || full ? 8 : 32];
        long liveBefore = GC.GetTotalMemory(true);
        for (int i = 0; i < retained.Length; i++) retained[i] = MakeSource();
        long liveBytes = GC.GetTotalMemory(true) - liveBefore;
        GC.KeepAlive(retained);
        var memory = new
        {
            StructuralBytes = source.RawBackingBytes, ConstructionBytes = coldBytes,
            ManagedLiveBytes = (double)liveBytes / retained.Length, RetainedCopies = retained.Length,
            ConfigurationBytes = Unsafe.SizeOf<FlowField>(),
            source.StoredEntries, source.XEntries, source.YEntries, source.ZEntries, source.FullEntries,
            InputBytes = (xs.Length + ys.Length + zs.Length + dense.Length) * 12L,
            PointBytes = count * Unsafe.SizeOf<DomainPoint>(), AddressBytes = count * Unsafe.SizeOf<CellAddress>(),
            ContextBytes = count * Unsafe.SizeOf<FlowIndex>(), OutputBytes = count * Unsafe.SizeOf<Vector3>(),
            OwnerDepth = evaluation.OwnershipDepth, OwnershipCellsInRoot = ((UInt128)1 << (3 * evaluation.OwnershipDepth)).ToString()
        };
        string Case(string name) => format.Encoding == FlowEncoding.Float3 ? name : $"{name}-{profile}";
        ulong At(int i) => WindHash(exact[i % count]);
        ulong Proof(ReadOnlySpan<Vector3> data)
        {
            ulong hash = 0;
            foreach (var v in data) hash = Mix(hash, WindHash(v));
            return hash;
        }
        ulong sampleProof = Proof(exact);
        var r24 = new WindField(lattice, texture ? Texture() : WindSource.Constant(basis), evaluation.SamplingDepth);
        if (wind)
        {
            foreach (var p in positions) Check(ReadWind(p) == Expected(p, false), "R2.4 equivalent source");
        }
        else
        {
            rows.Add(new("A01", Case("first-construction") + "-" + profile, source.StoredEntries, 1,
                Hex((ulong)source.StoredEntries), [ToNs(coldTicks)], [coldBytes], 0, 0, 0, [], null, memory));
            MeasureApp(rows, "A01", Case("construct") + "-" + profile, source.StoredEntries, scene == "tall" ? 5 : 12,
                _ => (ulong)MakeSource().StoredEntries, _ => (ulong)source.StoredEntries, memory: memory);
            MeasureApp(rows, "A02", Case("position"), count, count, i => WindHash(source.Sample(positions[i])), At, memory: memory);
            MeasureApp(rows, "A02", Case("address"), count, count, i => WindHash(source.SampleAtCenter(addresses[i])), At);
            MeasureApp(rows, "A02", Case("context"), count, count, i => WindHash(source.SampleIndex(indices[i])), At);
            MeasureApp(rows, "A02", Case("build-context"), count, count, i => IndexProof(source.Locate(positions[i])), i => IndexProof(indices[i]));
            int ownerShift = evaluation.OwnershipDepth - precision;
            long centerOffset = ownerShift > 0 ? 1L << (ownerShift - 1) : 0;
            var owners = addresses.Select(a => new CellAddress(a.Root, new(
                (a.Local.X << ownerShift) + centerOffset, (a.Local.Y << ownerShift) + centerOffset,
                (a.Local.Z << ownerShift) + centerOffset), evaluation.OwnershipDepth)).ToArray();
            MeasureApp(rows, "A02", "ownership", count, count, i => OwnerProof(evaluation.ResolveOwnership(positions[i])),
                i => OwnerProof(owners[i]));
            MeasureApp(rows, "A02", "residual-owner-validation", count, count,
                i => OwnerProof(evaluation.ResolveResidualOwner(lattice.Resolve(positions[i], 30))),
                i => OwnerProof(owners[i]));
            MeasureApp(rows, "A03", Case("bulk-position"), count, 12,
                _ => { source.SamplePositions(positions, values); return Proof(values); }, _ => sampleProof, memory: memory);
            MeasureApp(rows, "A03", Case("bulk-address"), count, 12,
                _ => { source.SampleAddresses(addresses, values); return Proof(values); }, _ => sampleProof);
            MeasureApp(rows, "A03", Case("bulk-context"), count, 12,
                _ => { source.SampleIndices(indices, values); return Proof(values); }, _ => sampleProof);
            var buffer = new FlowIndex[count];
            MeasureApp(rows, "A03", Case("bulk-build-and-context"), count, 12, _ =>
            {
                for (int i = 0; i < count; i++) buffer[i] = source.Locate(positions[i]);
                source.SampleIndices(buffer, values);
                return Proof(values);
            }, _ => sampleProof);
        }
        MeasureApp(rows, "A02", Case("quantized-position"), count, count,
            i => WindHash(wind ? ReadWind(positions[i]) : evaluation.Evaluate(positions[i])), At);
        if (constant)
        {
            var quantizer = lattice.PrepareQuantization(evaluation.SamplingDepth);
            MeasureApp(rows, "A02", "validated-constant", count, count, i => WindHash(wind
                ? WindField.ReadQuantized(r24.Source, quantizer, positions[i], 0) : source.Sample(positions[i])), At);
        }
        MeasureApp(rows, "A03", Case("bulk-quantized-position"), count, 12, _ =>
        {
            if (wind)
            {
                if (texture) foreach (var position in positions) RequireTextureRegion(position);
                r24.SamplePositions(positions, 0, values, WindSampling.Discrete);
            }
            else for (int i = 0; i < count; i++) values[i] = evaluation.Evaluate(positions[i]);
            return Proof(values);
        }, _ => sampleProof);

        if (scene is "constant" or "nearest" or "matched-large" or "mixed")
        {
            const int steps = 8;
            var trajectories = new DomainPoint[count];
            ulong oracle = Advect(p => Expected(p, true));
            Func<DomainPoint, Vector3> sample = wind ? ReadWind : evaluation.Evaluate;
            MeasureApp(rows, "A04", Case("tracer-step"), count, 8,
                _ => Advect(sample), _ => oracle,
                new { Steps = steps, Observations = count * steps, SampleDepth = evaluation.SamplingDepth, ResetBytes = count * 24L });

            ulong Advect(Func<DomainPoint, Vector3> field)
            {
                for (int i = 0; i < trajectories.Length; i++)
                    trajectories[i] = constant ? new(bounds.Min.X + .5 + i % 31, .5 + i % 15, bounds.Min.Z + .5 + i % 63) : positions[i];
                for (int step = 0; step < steps; step++)
                for (int i = 0; i < trajectories.Length; i++)
                    trajectories[i] = WindAdvection.Step(trajectories[i], field(trajectories[i]), bounds, extent, .0625);
                ulong hash = 0;
                foreach (var position in trajectories) hash = Mix(hash, WindPointHash(position));
                return hash;
            }
        }

        if (scene == "mixed")
        {
            var replacement = FlowSource.Uniform(lattice, -basis, region);
            var revised = evaluation.WithSource(replacement).WithOwnershipDepth(22).WithSamplingDepth(7);
            ulong revisedProof = Proof(Enumerable.Repeat(-basis, count).ToArray());
            ulong mixedProof = Mix(sampleProof, revisedProof);
            MeasureApp(rows, "A04", Case("replace-sample-hold"), count, 12, _ =>
            {
                var current = evaluation.WithSource(FlowSource.Uniform(lattice, -basis, region)).WithOwnershipDepth(22).WithSamplingDepth(7);
                evaluation.Source.SampleIndices(indices, values);
                ulong old = Proof(values);
                current.Source.SamplePositions(positions, values);
                return Mix(old, Proof(values));
            }, _ => mixedProof, new { Publications = 1, Observations = 2 * count, HeldViews = 1 },
                new { StructuralBytes = source.RawBackingBytes + replacement.RawBackingBytes, OldBytes = source.RawBackingBytes });
            MeasureApp(rows, "A04", "reconfigure-shared-source", count, 1024, i =>
            {
                var field = evaluation.WithOwnershipDepth(22).WithSamplingDepth(i & 15);
                return Mix((uint)field.OwnershipDepth, (uint)field.SamplingDepth);
            }, i => Mix(22, (uint)(i & 15)), memory: new { StructuralBytes = source.RawBackingBytes });
            MeasureFlowReaders(rows, Case("immutable-readers"), positions, evaluation, revised, sampleProof, revisedProof);
        }

        Vector3[] Axis(int depth, int a, bool active)
        {
            var result = new Vector3[active ? 1 << depth : 0];
            for (int i = 0; i < result.Length; i++)
            {
                int q = i % 9 - 4;
                result[i] = texture ? new(q, 0, (i + a) % 7 - 3) : a switch
                {
                    0 => new(q, q * .25f, -q * .5f),
                    1 => new(q * 1.5f, -q * .125f, q),
                    _ => new(q * .5f, q * .125f, q * 1.75f)
                };
            }
            return result;
        }
        FlowSource MakeSource() => constant ? FlowSource.Uniform(lattice, basis) : full
            ? FlowSource.Full(lattice, region, new(dx, dy, dz), dense, format)
            : FlowSource.Factorized(lattice, region, basis, Samples(dx, xs), Samples(dy, ys), Samples(dz, zs), format);
        static FlowAxisSamples Samples(int depth, Vector3[] items) => items.Length == 0 ? default : new(depth, items);
        Vector3 Expected(DomainPoint p, bool encoded)
        {
            if (constant) return basis;
            var a = ReadAxis(xs, (p.X - bounds.Min.X) / extent.X);
            var b = ReadAxis(ys, (p.Y - bounds.Min.Y) / extent.Y);
            var c = ReadAxis(zs, (p.Z - bounds.Min.Z) / extent.Z);
            return new((float)((double)basis.X + a.X + b.X + c.X),
                (float)((double)basis.Y + a.Y + b.Y + c.Y), (float)((double)basis.Z + a.Z + b.Z + c.Z));
            Vector3 ReadAxis(Vector3[] items, double t)
            {
                if (items.Length == 0) return default;
                var v = items[(int)(t * items.Length)];
                return encoded ? FlowRoundTrip(v, format) : v;
            }
        }
        WindSource Texture()
        {
            var table = new Vector2[64];
            for (int z = 0; z < 8; z++)
            for (int x = 0; x < 8; x++)
            {
                var v = basis + xs[x] + zs[z];
                table[((z + 1) & 7) * 8 + ((x + 1) & 7)] = new(v.X, v.Z);
            }
            return WindSource.FromTexture(new(8, 8, table), new(32, 64, default), WindInterpolation.Nearest);
        }
        Vector3 ReadWind(DomainPoint position)
        {
            if (texture) RequireTextureRegion(position);
            return r24.Evaluate(position, 0);
        }
        void RequireTextureRegion(DomainPoint p)
        {
            if (!(p.X >= bounds.Min.X && p.X < bounds.Max.X && p.Y >= bounds.Min.Y && p.Y < bounds.Max.Y &&
                p.Z >= bounds.Min.Z && p.Z < bounds.Max.Z)) throw new ArgumentOutOfRangeException(nameof(p));
        }
        static ulong IndexProof(FlowIndex i) => Mix(Mix((uint)i.X, (uint)i.Y), (uint)i.Z);
        static ulong GridProof(GridPoint point) => Mix(Mix((ulong)point.X, (ulong)point.Y), (ulong)point.Z);
        static ulong OwnerProof(CellAddress address) => Mix(GridProof(address.Root), GridProof(address.Local));
    }

    private static void MeasureFlowReaders(List<AppMeasurement> rows, string name, DomainPoint[] positions,
        FlowField old, FlowField current, ulong oldProof, ulong currentProof)
    {
        const int readers = 4, repeats = 32;
        double[] wall = new double[5], cpu = new double[5], allocated = new double[5];
        var expected = new ulong[readers];
        for (int reader = 0; reader < readers; reader++)
        for (int r = 0; r < repeats; r++)
        foreach (ulong h in new[] { oldProof, currentProof }) expected[reader] = Mix(expected[reader], h);
        var actual = new ulong[readers];
        var readerBytes = new long[readers];
        var output = Enumerable.Range(0, readers).Select(_ => new Vector3[positions.Length]).ToArray();
        using var process = Process.GetCurrentProcess();
        for (int trial = -1; trial < wall.Length; trial++)
        {
            using var ready = new CountdownEvent(readers);
            using var go = new ManualResetEventSlim();
            var threads = new Thread[readers];
            for (int i = 0; i < readers; i++)
            {
                int slot = i;
                var held = old.WithSamplingDepth(6 + slot).WithOwnershipDepth(18 + slot);
                var latest = current.WithSamplingDepth(9 + slot).WithOwnershipDepth(22 + slot);
                Check(held.ResolveResidualOwner(held.Source.Lattice.Resolve(positions[0], 30)) == held.ResolveOwnership(positions[0]),
                    "concurrent reader ownership contract");
                threads[i] = new Thread(() =>
                {
                    ready.Signal();
                    go.Wait();
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    ulong proof = 0;
                    for (int r = 0; r < repeats; r++)
                    {
                        for (int p = 0; p < positions.Length; p++) output[slot][p] = held.Evaluate(positions[p]);
                        AddOutput();
                        for (int p = 0; p < positions.Length; p++) output[slot][p] = latest.Evaluate(positions[p]);
                        AddOutput();
                    }
                    actual[slot] = proof;
                    readerBytes[slot] = GC.GetAllocatedBytesForCurrentThread() - before;
                    void AddOutput()
                    {
                        ulong hash = 0;
                        foreach (var v in output[slot]) hash = Mix(hash, WindHash(v));
                        proof = Mix(proof, hash);
                    }
                });
                threads[i].Start();
            }
            ready.Wait();
            var cpuStart = process.TotalProcessorTime;
            long start = Stopwatch.GetTimestamp();
            go.Set();
            foreach (var thread in threads) thread.Join();
            double elapsed = ToNs(Stopwatch.GetTimestamp() - start);
            Check(actual.AsSpan().SequenceEqual(expected), "parallel historical flow proof");
            if (trial < 0) continue;
            wall[trial] = elapsed;
            cpu[trial] = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
            allocated[trial] = readerBytes.Sum();
        }
        rows.Add(new("A04", name, positions.Length, 1, Hex(actual.Aggregate(0UL, Mix)), wall, allocated, 0, 0,
            readers * repeats * 2d * positions.Length * 1e9 / wall.Order().ElementAt(2), cpu,
            new { Readers = readers, HeldViews = 1, Observations = readers * repeats * 2 * positions.Length }, null));
    }

    private static FlowFormat FlowBenchFormat(string profile) => profile switch
    {
        "weighted" => new(FlowEncoding.Weighted18),
        "signed" => new(FlowEncoding.Signed18),
        "signs" => new(FlowEncoding.Signs6),
        "packed" => new(FlowEncoding.PackedVelocity, 32),
        _ => default
    };

    private static Vector3 FlowRoundTrip(Vector3 vector, FlowFormat format)
    {
        if (format.Encoding == FlowEncoding.Float3) return vector;
        if (format.Encoding == FlowEncoding.PackedVelocity)
        {
            Check(FlowVectorCodec.TryDecodeVelocity(FlowVectorCodec.EncodeVelocity(vector, format.VelocityLimit),
                format.VelocityLimit, out var packed), "valid packed velocity");
            return packed;
        }
        Check(FlowVectorCodec.TryDecodeDirection(FlowVectorCodec.EncodeDirection(vector, format.Encoding),
            format.Encoding, out var decoded), "valid encoded direction");
        return decoded;
    }

    private static void MeasureFlowEncoding(List<AppMeasurement> rows, string profile, int count)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 7);
        var format = FlowBenchFormat(profile);
        var values = new Vector3[count];
        for (int i = 0; i < count - 6; i++)
        {
            double height = 1 - 2 * (i + .5) / (count - 6);
            double angle = i * Math.PI * (3 - Math.Sqrt(5));
            double plane = Math.Sqrt(1 - height * height);
            double magnitude = .5 + i % 151 * .125;
            values[i] = new((float)(Math.Cos(angle) * plane * magnitude), (float)(height * magnitude), (float)(Math.Sin(angle) * plane * magnitude));
        }
        values[^5] = new(1, .5f, .5f);
        values[^4] = new(-7, 4, -1);
        values[^3] = new(-3, 7, 4);
        values[^2] = new(.00001f, -.00001f, 0);
        values[^1] = new(32, 32, -32);
        var decoded = values.Select(v => FlowRoundTrip(v, format)).ToArray();
        var directionCodes = new FlowDirectionSpeed[count];
        var packedCodes = new uint[count];
        int recordBytes = format.Encoding switch
        {
            FlowEncoding.Float3 => Unsafe.SizeOf<Vector3>(),
            FlowEncoding.PackedVelocity => sizeof(uint),
            _ => Unsafe.SizeOf<FlowDirectionSpeed>()
        };
        var speed = new double[count]; var vector = new double[count]; var angles = new List<double>();
        int calmLosses = 0, exact = 0;
        for (int i = 0; i < count; i++)
        {
            if (values[i] == decoded[i]) exact++;
            speed[i] = Math.Abs(Length(values[i]) - Length(decoded[i]));
            vector[i] = Length(values[i] - decoded[i]);
            if (values[i] != default && decoded[i] != default) angles.Add(AngleBetween(values[i], decoded[i]));
            if (values[i] != default && decoded[i] == default) calmLosses++;
            if (format.Encoding == FlowEncoding.PackedVelocity) packedCodes[i] = FlowVectorCodec.EncodeVelocity(values[i], format.VelocityLimit);
            else if (format.Encoding != FlowEncoding.Float3) directionCodes[i] = FlowVectorCodec.EncodeDirection(values[i], format.Encoding);
        }
        uint DirectionCount(int max)
        {
            uint total = 0;
            for (int z = -max; z <= max; z++)
            for (int y = -max; y <= max; y++)
            for (int x = -max; x <= max; x++)
                if (Gcd(Gcd(Math.Abs(x), Math.Abs(y)), Math.Abs(z)) == 1) total++;
            return total;
            static int Gcd(int a, int b) => b == 0 ? a : Gcd(b, a % b);
        }
        int max = format.Encoding switch { FlowEncoding.Weighted18 => 7, FlowEncoding.Signed18 => 31, FlowEncoding.Signs6 => 1, _ => 0 };
        var cancel = new Vector3(7, 4, 1);
        var equalOpposite = FlowRoundTrip(cancel, format) + FlowRoundTrip(-cancel, format);
        Check(equalOpposite == default, "exact cancellation of encoded opposite pairs");
        var nearOpposite = FlowRoundTrip(cancel, format) + FlowRoundTrip(new(-7, -4, -1.001f), format);
        var stats = new { Exact = exact, CalmLosses = calmLosses, FiniteDirections = max == 0 ? 0 : DirectionCount(max),
            Angular = Spread(angles), Magnitude = Spread(speed), Vector = Spread(vector),
            EqualCancellation = Length(equalOpposite), NearCancellationResidual = Length(nearOpposite), NearCancellationExpected = .001f };
        var memory = new { StructuralBytes = (long)count * recordBytes, RecordBytes = recordBytes };
        MeasureApp(rows, "A05", "encode-" + profile, count, count, i =>
        {
            if (format.Encoding == FlowEncoding.Float3) return WindHash(values[i]);
            if (format.Encoding == FlowEncoding.PackedVelocity) return FlowVectorCodec.EncodeVelocity(values[i], format.VelocityLimit);
            return Code(FlowVectorCodec.EncodeDirection(values[i], format.Encoding));
        }, i => format.Encoding == FlowEncoding.Float3 ? WindHash(values[i])
            : format.Encoding == FlowEncoding.PackedVelocity ? packedCodes[i] : Code(directionCodes[i]), stats, memory);
        MeasureApp(rows, "A05", "decode-" + profile, count, count, i =>
        {
            if (format.Encoding == FlowEncoding.Float3) return WindHash(values[i]);
            if (format.Encoding == FlowEncoding.PackedVelocity)
            {
                Check(FlowVectorCodec.TryDecodeVelocity(packedCodes[i], format.VelocityLimit, out var v), "packed");
                return WindHash(v);
            }
            Check(FlowVectorCodec.TryDecodeDirection(directionCodes[i], format.Encoding, out var directional), "direction");
            return WindHash(directional);
        }, i => WindHash(decoded[i]), stats, memory);
        if (max != 0)
        {
            var ratios = new Vector3[count];
            for (int i = 0; i < ratios.Length; i++)
            {
                var value = values[i];
                double largest = Math.Max(Math.Max(Math.Abs(value.X), Math.Abs(value.Y)), Math.Abs(value.Z));
                ratios[i] = largest == 0 ? default : new((int)Math.Round(value.X / largest * max, MidpointRounding.AwayFromZero),
                    (int)Math.Round(value.Y / largest * max, MidpointRounding.AwayFromZero),
                    (int)Math.Round(value.Z / largest * max, MidpointRounding.AwayFromZero));
            }
            MeasureApp(rows, "A05", "normalize-and-scale-" + profile, count, count, i =>
            {
                var q = ratios[i];
                double scale = q == default ? 0 : directionCodes[i].Speed / Length(q);
                return WindHash(new((float)(q.X * scale), (float)(q.Y * scale), (float)(q.Z * scale)));
            }, i => WindHash(decoded[i]), stats, memory);
        }
        static ulong Code(FlowDirectionSpeed value) => Mix(value.DirectionBits, BitConverter.SingleToUInt32Bits(value.Speed));
    }

    private static void MeasureFlowFactorization(List<AppMeasurement> rows)
    {
        const int side = 8;
        var lattice = new DomainLattice(30, 3, 3, 3);
        var region = new CellAddress(default, default, 0);
        var x = new Vector3[side]; var y = new Vector3[side]; var z = new Vector3[side];
        for (int i = 0; i < side; i++)
        {
            x[i] = new(i, i * .25f, 0);
            y[i] = new(7 - 2 * i, 0, i * .5f);
            z[i] = new(0, i * .25f, i);
        }
        var separable = FlowSource.Factorized(lattice, region, default, new(3, x), new(3, y), new(3, z));
        var fullData = new Vector3[side * side * side];
        var centers = new DomainPoint[fullData.Length];
        var factor = new Vector3[fullData.Length];
        var component = new Vector3[fullData.Length];
        var reference = new Vector3[fullData.Length];
        for (int c = 0; c < side; c++)
        for (int b = 0; b < side; b++)
        for (int a = 0; a < side; a++)
        {
            int i = (c * side + b) * side + a;
            centers[i] = new(a + .5, b + .5, c + .5);
            var cross = ((a ^ b ^ c) & 1) == 0 ? 1 : -1;
            reference[i] = x[a] + y[b] + z[c];
            component[i] = new(x[a].X, 1.75f, z[c].Z + 1.75f);
            fullData[i] = reference[i] + cross * new Vector3(0, 2, 1);
            factor[i] = separable.Sample(centers[i]);
            Check(factor[i] == reference[i], "exact additive field");
        }
        var full = FlowSource.Full(lattice, region, new(3, 3, 3), fullData);
        var output = new Vector3[centers.Length];
        full.SamplePositions(centers, output);
        Check(output.AsSpan().SequenceEqual(fullData), "nonseparable full field");
        double[] error = fullData.Zip(factor, (a, b) => Length(a - b)).ToArray();
        double[] componentError = fullData.Zip(component, (a, b) => Length(a - b)).ToArray();
        Check(error.All(e => e == Math.Sqrt(5)), "balanced cross-term analytical residual");
        ulong fullProof = fullData.Aggregate(0UL, (h, v) => Mix(h, WindHash(v)));
        MeasureApp(rows, "A06", "nonseparable-full", fullData.Length, 8, _ =>
        {
            full.SamplePositions(centers, output);
            return output.Aggregate(0UL, (h, v) => Mix(h, WindHash(v)));
        }, _ => fullProof, new { AdditiveError = Spread(error), ComponentSeparableError = Spread(componentError), BalancedCrossTerm = true },
            new { StructuralBytes = full.RawBackingBytes, AdditiveBytes = separable.RawBackingBytes, ComponentSeparableBytes = 3L * side * sizeof(float) });
        var aParts = centers.Select(p => x[(int)p.X]).ToArray();
        var bParts = centers.Select(p => y[(int)p.Y]).ToArray();
        var cParts = centers.Select(p => z[(int)p.Z]).ToArray();
        MeasureApp(rows, "A06", "compose-preselected-float3", fullData.Length, fullData.Length, i =>
        {
            var a = aParts[i]; var b = bParts[i]; var c = cParts[i];
            return WindHash(new((float)((double)a.X + b.X + c.X), (float)((double)a.Y + b.Y + c.Y),
                (float)((double)a.Z + b.Z + c.Z)));
        }, i => WindHash(reference[i]));
    }

    private static object Spread(IEnumerable<double> data)
    {
        var samples = data.Order().ToArray();
        double Percentile(double q) => samples[(int)Math.Ceiling(q * samples.Length) - 1];
        return new { Mean = samples.Average(), Rms = Math.Sqrt(samples.Average(x => x * x)),
            P50 = Percentile(.5), P95 = Percentile(.95), P99 = Percentile(.99), Max = samples[^1] };
    }

    private static double Length(Vector3 v) => Math.Sqrt((double)v.X * v.X + (double)v.Y * v.Y + (double)v.Z * v.Z);
}
