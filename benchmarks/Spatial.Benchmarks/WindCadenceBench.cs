using System.Diagnostics;
using System.Numerics;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureTemporal(List<AppMeasurement> rows, string profile, int count)
    {
        const int steps = 120, hz = 60;
        var field = profile switch
        {
            "constant" => BuildWind("constant", 256).Field,
            "wave-slow" or "wave-fast" => BuildWind("waves", 256).Field.WithSource(WindSource.Procedural(
                new(new(3, 0, -4), new(8, 0, 9), .03125, profile == "wave-slow" ? .125 : 2, 0))),
            "drift-slow" or "drift-fast" => TextureField(profile == "drift-slow" ? new(1, -2) : new(32, -56)),
            _ => throw new ArgumentException("Unknown wind time fixture.", nameof(profile))
        };
        var region = WindRegion.WholeRoot(-1, -1, field.EvaluationDepth);
        var initial = new DomainPoint[count];
        WindAdvection.Initialize(initial, WindBox, 71);
        var reference = initial.ToArray();
        for (int i = 0; i < steps; i++) WindAdvection.Advance(reference, field, WindBox, i / (double)hz, 1.0 / hz, WindSampling.Discrete);
        foreach (int rate in new[] { -1, 60, 30, 10, 5, 1 })
        {
            var cache = rate == -1 ? null : new WindRegionSampler(WindPreparationMode.Dense, 1024);
            var held = initial.ToArray();
            var clock = NewClock();
            double error = 0, square = 0, max = 0, age = 0, maxAge = 0;
            for (int i = 0; i < steps; i++)
            {
                double time = i / (double)hz;
                if (cache is not null)
                {
                    var selection = clock.Select(time);
                    cache.TryPrepare(field, region, selection.SampleTime);
                    age += selection.Age;
                    maxAge = Math.Max(maxAge, selection.Age);
                    foreach (var position in held)
                    {
                        double distance = Vector3.Distance(cache.Sample(position), field.Evaluate(position, time));
                        error += distance;
                        square += distance * distance;
                        max = Math.Max(max, distance);
                    }
                }
                Step(time);
            }
            if (rate is -1 or 60 || profile == "constant")
                Check(held.AsSpan().SequenceEqual(reference), "exact cadence analytical/full particle parity");
            double pathSum = 0, pathMax = 0;
            for (int i = 0; i < count; i++)
            {
                double x = Distance(held[i].X, reference[i].X, 256), y = Distance(held[i].Y, reference[i].Y, 16);
                double z = Distance(held[i].Z, reference[i].Z, 256);
                double delta = Math.Sqrt(x * x + y * y + z * z);
                pathSum += delta;
                pathMax = Math.Max(pathMax, delta);
            }
            ulong proof = held.Aggregate(0UL, (h, p) => Mix(h, WindPointHash(p)));
            int queries = count * steps;
            var diagnostic = new { Steps = steps, IntegrationHz = hz, RefreshHz = rate, Refreshes = clock.RefreshCount,
                SourceEvaluations = cache is null ? queries : clock.RefreshCount * 1024,
                MeanAge = age / steps, MaxAge = maxAge, MeanVelocityError = error / queries,
                RmsVelocityError = Math.Sqrt(square / queries), MaxVelocityError = max,
                MeanWrappedDisplacement = pathSum / count, MaxWrappedDisplacement = pathMax };
            var samples = new double[5];
            var bytes = new double[samples.Length];
            var cpu = new double[samples.Length];
            using var process = Process.GetCurrentProcess();
            for (int trial = -2; trial < samples.Length; trial++)
            {
                initial.CopyTo(held, 0);
                cache?.TryPrepare(field, region, -1);
                clock = NewClock();
                var cpuStart = process.TotalProcessorTime;
                long before = GC.GetAllocatedBytesForCurrentThread(), started = Stopwatch.GetTimestamp();
                for (int i = 0; i < steps; i++)
                {
                    double time = i / (double)hz;
                    if (cache is not null) cache.TryPrepare(field, region, clock.Select(time).SampleTime);
                    Step(time);
                }
                long elapsed = Stopwatch.GetTimestamp() - started, allocation = GC.GetAllocatedBytesForCurrentThread() - before;
                double processTime = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
                Check(held.Aggregate(0UL, (h, p) => Mix(h, WindPointHash(p))) == proof, "deterministic temporal trajectory");
                if (trial < 0) continue;
                samples[trial] = ToNs(elapsed) / steps;
                bytes[trial] = (double)allocation / steps;
                cpu[trial] = processTime;
            }
            rows.Add(new("Q04", $"{profile}-{(rate == -1 ? "direct" : rate)}", count, steps, Hex(proof), samples, bytes, 0, 0,
                1e9 * count / samples.Order().ElementAt(2), cpu, diagnostic,
                new { StructuralBytes = cache?.BackingBytes ?? 0, SourceBytes = field.Source.TextureBacking?.PayloadBytes ?? 0 }));

            WindRefreshCadence NewClock() => new(rate is > 0 and < hz ? 1.0 / rate : 0);
            void Step(double time)
            {
                if (cache is null) WindAdvection.Advance(held, field, WindBox, time, 1.0 / hz, WindSampling.Discrete);
                else WindAdvection.AdvancePrepared(held, cache, WindBox, 1.0 / hz);
            }
        }

        static double Distance(double a, double b, double period)
        {
            double d = Math.Abs(a - b);
            return Math.Min(d, period - d);
        }

        static WindField TextureField(Vector2 drift)
        {
            var f = BuildWind("bilinear", 256).Field;
            return f.WithSource(WindSource.FromTexture(f.Source.TextureBacking!, WindMapping with { Drift = drift }, WindInterpolation.Bilinear));
        }
    }

    private static void MeasurePreparedReaders(List<AppMeasurement> rows, string profile, int count)
    {
        bool prepared = profile.StartsWith("prepared-", StringComparison.Ordinal);
        bool held = prepared || profile.StartsWith("held-", StringComparison.Ordinal);
        int readers = int.Parse(profile.AsSpan(profile.LastIndexOf('-') + 1));
        const int loops = 16;
        var field = BuildWind("bilinear", 256).Field;
        var positions = new DomainPoint[count];
        WindAdvection.Initialize(positions, WindBox, 57);
        var expected = new ulong[readers];
        var actual = new ulong[readers];
        var readTimes = new double[readers];
        var setupTimes = new double[readers];
        var allocation = new long[readers];
        var backing = new long[readers];
        var refreshed = new long[readers];
        using var ready = new CountdownEvent(readers);
        using var go = new ManualResetEventSlim();
        using var process = Process.GetCurrentProcess();
        var threads = new Thread[readers];
        for (int i = 0; i < readers; i++)
        {
            int slot = i, depth = (i & 1) == 0 ? 3 : 5;
            var ownField = field.WithEvaluationDepth(depth);
            var region = WindRegion.WholeRoot(-1, -1, depth);
            var expectedCadence = new WindRefreshCadence(slot % 2 == 0 ? .25 : .5);
            for (int step = 0; step < loops; step++)
            {
                double now = SlotTime(slot, step);
                double time = held ? expectedCadence.Select(now).SampleTime : now;
                foreach (var p in positions) expected[slot] = Mix(expected[slot], WindHash(ownField.Evaluate(p, time)));
            }
            threads[slot] = new Thread(() =>
            {
                if (positions.Length != 0) ownField.Evaluate(positions[0], 0);
                ready.Signal();
                go.Wait();
                long before = GC.GetAllocatedBytesForCurrentThread(), started = Stopwatch.GetTimestamp();
                var cache = prepared ? new WindRegionSampler(WindPreparationMode.Dense, 1 << (depth * 2), true) : null;
                var clock = new WindRefreshCadence(slot % 2 == 0 ? .25 : .5);
                double prep = 0;
                if (cache is not null) backing[slot] = cache.BackingBytes;
                ulong hash = 0;
                for (int step = 0; step < loops; step++)
                {
                    double now = SlotTime(slot, step);
                    long pivot = Stopwatch.GetTimestamp();
                    double time = held ? clock.Select(now).SampleTime : now;
                    if (cache is not null) cache.TryPrepare(ownField, region, time);
                    prep += ToNs(Stopwatch.GetTimestamp() - pivot);
                    foreach (var p in positions)
                        hash = Mix(hash, WindHash(cache is null ? ownField.Evaluate(p, time) : cache.Sample(p)));
                }
                readTimes[slot] = ToNs(Stopwatch.GetTimestamp() - started);
                setupTimes[slot] = prep;
                allocation[slot] = GC.GetAllocatedBytesForCurrentThread() - before;
                refreshed[slot] = clock.RefreshCount;
                actual[slot] = hash;
            });
            threads[slot].Start();
        }
        ready.Wait();
        var cpuStart = process.TotalProcessorTime;
        long wallStart = Stopwatch.GetTimestamp();
        go.Set();
        foreach (var thread in threads) thread.Join();
        double wall = ToNs(Stopwatch.GetTimestamp() - wallStart);
        Check(actual.AsSpan().SequenceEqual(expected), "independent prepared consumer proofs");
        int samples = readers * count * loops;
        rows.Add(new("Q05", profile, count, samples, Hex(actual.Aggregate(0UL, Mix)), [wall / samples],
            [(double)allocation.Sum() / samples], 0, 0, samples * 1e9 / wall, [(process.TotalProcessorTime - cpuStart).TotalMilliseconds],
            new { Readers = readers, WallNs = wall, ThreadNs = readTimes, PreparationNs = setupTimes, Allocations = allocation,
                Refreshes = refreshed, Fidelity = held ? "Held" : "Exact" },
            new { StructuralBytes = backing.Sum(), SourceBytes = field.Source.TextureBacking!.PayloadBytes }));

        static double SlotTime(int slot, int step) => slot * 3.0 + step * .125;
    }
}
