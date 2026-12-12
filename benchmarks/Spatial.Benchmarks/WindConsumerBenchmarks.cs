using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void WindReaderScreen(List<AppMeasurement> rows, int readers, int size)
    {
        var (field, raw, _, _) = BuildWind("bilinear", 512);
        var positions = WindPositions(size);
        const int repetitions = 16;
        var expected = new ulong[readers];
        for (int i = 0; i < readers; i++)
        {
            double time = i - 4;
            var hashes = VerifySamples(field, "bilinear", raw, 512, positions, _ => time);
            expected[i] = 0;
            for (int r = 0; r < repetitions; r++)
            foreach (ulong hash in hashes) expected[i] = Mix(expected[i], hash);
        }
        var elapsed = new double[readers];
        var bytes = new long[readers];
        var actual = new ulong[readers];
        using var ready = new CountdownEvent(readers);
        using var start = new ManualResetEventSlim();
        using var process = Process.GetCurrentProcess();
        var workers = new Thread[readers];
        for (int i = 0; i < readers; i++)
        {
            int slot = i;
            workers[i] = new Thread(() =>
            {
                double time = slot - 4;
                Read(time, 1);
                ready.Signal();
                start.Wait();
                long before = GC.GetAllocatedBytesForCurrentThread(), clock = Stopwatch.GetTimestamp();
                actual[slot] = Read(time, repetitions);
                elapsed[slot] = ToNs(Stopwatch.GetTimestamp() - clock);
                bytes[slot] = GC.GetAllocatedBytesForCurrentThread() - before;
            });
            workers[i].Start();
        }
        ready.Wait();
        var cpu = process.TotalProcessorTime;
        long wall = Stopwatch.GetTimestamp();
        start.Set();
        foreach (var worker in workers) worker.Join();
        double ns = ToNs(Stopwatch.GetTimestamp() - wall);
        int perReader = size * repetitions, samples = perReader * readers;
        Check(actual.AsSpan().SequenceEqual(expected), "independent wind reader proofs");
        rows.Add(new("W04", $"readers-{readers}", size, samples, Hex(actual.Aggregate(0UL, Mix)), [ns / samples],
            [(double)bytes.Sum() / samples], 0, 0, 1e9 * samples / ns, [(process.TotalProcessorTime - cpu).TotalMilliseconds],
            new { Readers = readers, PerReader = perReader, WallNs = ns, ReaderNs = elapsed, ReaderAllocation = bytes },
            new { StructuralBytes = field.Source.TextureBacking!.PayloadBytes, Positions = size * (long)Unsafe.SizeOf<DomainPoint>() }));

        ulong Read(double time, int repeats)
        {
            ulong hash = 0;
            for (int j = 0; j < repeats; j++)
            foreach (var p in positions) hash = Mix(hash, WindHash(field.SampleSource(p, time)));
            return hash;
        }
    }

    private static void WindParticleScreen(List<AppMeasurement> rows, string profile, int size)
    {
        string source = profile switch
        {
            "direct-control" or "constant" => "constant",
            "discrete" => "bilinear",
            _ => profile
        };
        var (field, raw, _, _) = BuildWind(source, 256);
        var policy = profile == "discrete" ? WindSampling.Discrete : WindSampling.Direct;
        var initial = new DomainPoint[size];
        WindAdvection.Initialize(initial, WindBox, 71);
        var particles = initial.ToArray();
        const double dt = .0625;
        Step(0);
        for (int i = 0; i < Math.Min(size, 256); i++) CheckParticle(i);
        CheckParticle(size - 1);

        int steps = size switch { <= 1000 => 32, <= 10000 => 12, <= 100000 => 6, _ => 2 };
        var samples = new double[5];
        var allocation = new double[samples.Length];
        var latency = new double[samples.Length * steps];
        var cpu = new double[samples.Length];
        ulong proof = 0;
        using var process = Process.GetCurrentProcess();
        for (int sample = -2; sample < samples.Length; sample++)
        {
            initial.CopyTo(particles, 0);
            var processor = process.TotalProcessorTime;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long started = Stopwatch.GetTimestamp();
            for (int i = 0; i < steps; i++)
            {
                long stepStart = Stopwatch.GetTimestamp();
                Step(i * dt);
                if (sample >= 0) latency[sample * steps + i] = ToNs(Stopwatch.GetTimestamp() - stepStart);
            }
            double ns = ToNs(Stopwatch.GetTimestamp() - started);
            long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
            ulong actual = 0;
            foreach (var p in particles)
            {
                Check(p.X is >= -256 and < 0 && p.Y is >= 0 and < 16 && p.Z is >= -256 and < 0, "bounded wind tracer state");
                actual = Mix(actual, WindPointHash(p));
            }
            if (sample == -2) proof = actual;
            else Check(proof == actual, "deterministic whole wind particle step");
            if (sample < 0) continue;
            samples[sample] = ns / steps;
            allocation[sample] = (double)bytes / steps;
            cpu[sample] = (process.TotalProcessorTime - processor).TotalMilliseconds;
        }
        Array.Sort(latency);
        // The direct uniform control and the constant provider solve the same motion and share a case proof.
        rows.Add(new("W05", source == "constant" ? "uniform-advection" : $"{profile}-advection",
            size, steps, Hex(proof), samples, allocation, Tail(.95), Tail(.99), 1e9 * size / samples.Order().ElementAt(2), cpu,
            new { Particles = size, TimeStepSeconds = dt, CpuIncludesBoundsAndChecksum = true },
            new { StructuralBytes = field.Source.TextureBacking?.PayloadBytes ?? 0,
                ActiveParticleBytes = size * (long)Unsafe.SizeOf<DomainPoint>(), BenchmarkResetBytes = size * (long)Unsafe.SizeOf<DomainPoint>() }));

        double Tail(double fraction) => latency[(int)Math.Ceiling(latency.Length * fraction) - 1];
        void Step(double time)
        {
            if (profile == "direct-control") WindAdvection.AdvanceUniform(particles, PrevailingWind, WindBox, dt);
            else WindAdvection.Advance(particles, field, WindBox, time, dt, policy);
        }

        void CheckParticle(int i)
        {
            var p = initial[i];
            var at = policy == WindSampling.Discrete ? WindLattice.GetCenter(WindLattice.Resolve(p, field.EvaluationDepth)) : p;
            Vector3 velocity = WindReference(source, raw, 256, at, 0);
            double x = Keep(p.X + dt * velocity.X, -256, 256);
            double z = Keep(p.Z + dt * velocity.Z, -256, 256);
            Check(Math.Abs(particles[i].X - x) < .000001 && Math.Abs(particles[i].Z - z) < .000001 && particles[i].Y == p.Y,
                "independent wind advection step");
        }

        static double Keep(double value, double min, double width) => value - width * Math.Floor((value - min) / width);
    }
}
