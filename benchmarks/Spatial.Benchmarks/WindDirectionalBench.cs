using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private const double DirectionStep = 1d / 60;
    private static readonly DomainLattice DirectionLattice = new(7, 7, 7, 7);
    private static readonly Vector3 DirectionVelocity = new(8, 0, 0);

    private static void MeasureWindDirectional(List<AppMeasurement> rows, string profile, int count, string scene)
    {
        if (scene == "fidelity") { DirectionFidelity(rows, count, profile); return; }
        if (scene == "concurrent") { DirectionReaders(rows, count, profile == "evidence"); return; }
        if (scene == "sample") { DirectionSamples(rows, count, profile); return; }
        DirectionParticles(rows, count, scene, profile);
    }

    private static OccupancyWorld DirectionRoom()
    {
        var world = new OccupancyWorld(DirectionLattice, OccupancyProfile.Compact);
        for (int y = 0; y < 8; y++)
        for (int z = 4; z < 28; z++) world.StageCell(new(7, y, z), true);
        world.Publish();
        return world;
    }

    private static WindDirectional DirectionCase(WindField field, OccupancyView view, int depth, bool vertical = true, bool linear = false) =>
        new(new(field, view, new(24, 5, 7, linear ? RayQuery.Closest : RayQuery.Any), new(.25f, linear ? WindShelterFalloff.Linear : WindShelterFalloff.Binary)),
            new(12, 4, depth, 7, vertical), new(.55f));

    private static WindDirectionalPreparation? DirectionPreparation(string mode) => mode switch
    {
        "evidence" or "single" or "holdwind" or "holdgeometry" => WindDirectionalPreparation.Evidence,
        "correction" => WindDirectionalPreparation.Correction,
        "final" => WindDirectionalPreparation.FinalVelocity,
        _ => null
    };

    private static WindField DirectionSource(string scene) => new(DirectionLattice, scene switch
    {
        "magnitude" => WindSource.Procedural(new(DirectionVelocity, new(3, 0, 0), .025, 3, 0)),
        "rotate-slow" => WindSource.Procedural(new(DirectionVelocity, new(0, 0, 4), 0, 1, 0)),
        "rotate-fast" => WindSource.Procedural(new(DirectionVelocity, new(0, 0, 7), 0, 15, 0)),
        _ => WindSource.Constant(DirectionVelocity)
    }, scene == "magnitude" ? 6 : 3);

    private static void DirectionDoor(OccupancyWorld world, bool closed)
    {
        for (int y = 0; y < 4; y++)
        for (int z = 12; z < 16; z++) world.StageCell(new(7, y, z), closed);
    }

    private static void DirectionSamples(List<AppMeasurement> rows, int count, string mode)
    {
        var world = DirectionRoom();
        DirectionDoor(world, false);
        var field = DirectionSource("sample");
        var model = DirectionCase(field, world.Publish(), 5, vertical: mode != "horizontal", linear: mode == "closest");
        var positions = new DomainPoint[count];
        for (int i = 0; i < count; i++) positions[i] = new(2 + (i % 11), 2, 2 + (i % 13) * 2);
        var region = DirectionPreparation(mode) is { } kind ? new WindDirectionalRegion(kind, 64) : null;
        region?.TryBind(model, new(default, 8, 1, 8), 5, DirectionVelocity, 0, out _);
        WindDirectionalWork work = default;
        ulong proof = 0;
        foreach (var p in positions)
        {
            Vector3 result = Read(p, true, ref work);
            if (region is not null) Check(result == model.SampleVelocity(p, 0), "positional prepared directional parity");
            proof = Mix(proof, WindHash(result));
        }
        var elapsed = new double[7];
        var allocated = new double[elapsed.Length];
        for (int trial = -2; trial < elapsed.Length; trial++)
        {
            ulong hash = 0;
            long bytes = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
            foreach (var p in positions) hash = Mix(hash, WindHash(Read(p, false, ref work)));
            double ns = ToNs(Stopwatch.GetTimestamp() - start);
            long allocation = GC.GetAllocatedBytesForCurrentThread() - bytes;
            Check(hash == proof, "timed directional sample parity");
            if (trial < 0) continue;
            elapsed[trial] = ns / count;
            allocated[trial] = (double)allocation / count;
        }
        string name = region is null ? mode : "vertical";
        rows.Add(new("D01", name, count, count, Hex(proof), elapsed, allocated, 0, 0, 0, [],
            DirectionWork(work, region), new { StructuralBytes = region?.BackingBytes ?? 0, Capacity = region?.Capacity ?? 0 }));

        Vector3 Read(DomainPoint p, bool track, ref WindDirectionalWork diagnostics)
        {
            if (mode == "base")
            {
                if (track) diagnostics.WindSamples++;
                return field.Evaluate(p, 0);
            }
            if (mode is "binary" or "closest")
            {
                var result = model.Shelter.Sample(p, 0);
                if (track)
                {
                    diagnostics.WindSamples++;
                    diagnostics.ShelterRays++;
                    if (mode == "binary" && result.Evidence.HasObstacle) diagnostics.PointProbes++;
                }
                return result.Velocity;
            }
            if (region is null) return track ? model.SampleTracked(p, 0, ref diagnostics).Velocity : model.SampleVelocity(p, 0);
            return track ? region.SampleVelocityTracked(model, p, 0, ref diagnostics) : region.SampleVelocity(model, p, 0);
        }
    }

    private static void DirectionParticles(List<AppMeasurement> rows, int count, string scene, string profile)
    {
        var split = profile.Split('-');
        string mode = split[0];
        int depth = int.Parse(split[1]);
        bool horizontal = mode == "horizontal", approximate = mode is "holdwind" or "holdgeometry";
        bool publication = scene is "door" or "distant" or "frequent";
        const int steps = 8;
        var field = DirectionSource(scene);
        int top = scene == "mixed" ? 12 : 4;
        var bounds = new DomainBounds(default, new(32, top, 32));
        var initial = new DomainPoint[count];
        WindAdvection.Initialize(initial, bounds, 237);
        for (int i = 0; i < initial.Length; i++)
        {
            var p = initial[i];
            initial[i] = scene switch
            {
                "edge" => new(9 + p.X / 3, p.Y, 2 + p.Z / 8),
                "clustered" => new(9 + p.X / 8, p.Y, 4 + p.Z / 8),
                "unobstructed" => new(25 + p.X / 5, p.Y, p.Z / 8),
                "door" or "frequent" => new(8 + p.X / 3, p.Y, 8 + p.Z / 3),
                _ => p
            };
        }
        int partition = Math.Max(Math.Max(depth, 5), field.EvaluationDepth);
        int side = 1 << (partition - 2), heights = mode == "single" ? 1 : top * side / 32;
        // Place the single layer near the ground on the same partition as its multiple-height control.
        var coverage = new WindDirectionalCoverage(default, side, heights, side);
        var quantizer = DirectionLattice.PrepareQuantization(partition);
        var positions = initial.ToArray();
        var direct = initial.ToArray();
        var cache = NewCache();
        long allocStart = GC.GetAllocatedBytesForCurrentThread();
        var sizing = NewCache();
        long bufferBytes = GC.GetAllocatedBytesForCurrentThread() - allocStart;
        GC.KeepAlive(sizing);
        var world = DirectionRoom();
        var view = world.Acquire();
        var held = view;
        var model = DirectionCase(field, view, depth, !horizontal, linear: mode == "closest");
        var heldModel = model;
        var work = new WindDirectionalWork();
        var unique = new HashSet<GridPoint>();
        double error = 0, maxError = 0, speedError = 0, angleSum = 0, age = 0;
        long angles = 0, changedClassification = 0, unresolvedComparisons = 0;
        int publications = 0;
        for (int tick = 0; tick < steps; tick++)
        {
            if (Edit(world, tick))
            {
                view = world.Publish();
                model = DirectionCase(field, view, depth, !horizontal, linear: mode == "closest");
                publications++;
            }
            if (tick % 4 == 0) { held = view; heldModel = model; }
            var selected = mode == "holdgeometry" ? heldModel : model;
            double time = (mode == "holdwind" ? tick / 4 * 4 : tick) * DirectionStep;
            age += tick * DirectionStep - time;
            Bind(cache, selected, time, ref work, true);
            foreach (var p in positions)
            {
                unique.Add(quantizer.GetCellIndices(p));
                if (!approximate) continue;
                var expected = model.Sample(p, tick * DirectionStep);
                var actual = selected.Sample(p, time);
                double delta = Vector3.Distance(expected.Velocity, actual.Velocity);
                error += delta * delta;
                maxError = Math.Max(maxError, delta);
                double expectedSpeed = expected.Velocity.Length(), actualSpeed = actual.Velocity.Length();
                speedError += Math.Abs(expectedSpeed - actualSpeed);
                if (expectedSpeed > 1e-5 && actualSpeed > 1e-5)
                {
                    angleSum += AngleBetween(expected.Velocity, actual.Velocity);
                    angles++;
                }
                if (expected.Barrier == WindBarrier.Unresolved || actual.Barrier == WindBarrier.Unresolved ||
                    expected.Unresolved != 0 || actual.Unresolved != 0) unresolvedComparisons++;
                else if (expected.Barrier != actual.Barrier || expected.Clear != actual.Clear) changedClassification++;
            }
            Step(selected, positions, cache, time, true, ref work);
            WindDirectionalWork ignored = default;
            Step(model, direct, null, tick * DirectionStep, false, ref ignored);
        }
        GC.KeepAlive(held);
        if (!approximate) Check(positions.AsSpan().SequenceEqual(direct), "complete exact directional trajectories");
        ulong proof = positions.Aggregate(0UL, (hash, p) => Mix(hash, WindPointHash(p)));
        double trajectory = 0, maxTrajectory = 0;
        for (int i = 0; i < count; i++)
        {
            double x = WrappedDistance(positions[i].X, direct[i].X, 32);
            double y = WrappedDistance(positions[i].Y, direct[i].Y, top);
            double z = WrappedDistance(positions[i].Z, direct[i].Z, 32);
            double squared = x * x + y * y + z * z;
            trajectory += squared;
            maxTrajectory = Math.Max(maxTrajectory, Math.Sqrt(squared));
        }

        var elapsed = new double[5]; var bytes = new double[5]; var cold = new double[5];
        var coldBytes = new double[5]; var bindNs = new double[5]; var publicationNs = new double[5]; var cpu = new double[5];
        using var process = Process.GetCurrentProcess();
        var initialModel = DirectionCase(field, DirectionRoom().Acquire(), depth, !horizontal, linear: mode == "closest");
        if (scene == "runtime")
        {
            var warm = NewCache();
            for (int i = 0; i < 120; i++)
            {
                Bind(warm, initialModel, i * DirectionStep, ref work, false);
                Step(initialModel, positions, warm, i * DirectionStep, false, ref work);
            }
        }
        for (int trial = -2; trial < elapsed.Length; trial++)
        {
            initial.CopyTo(positions, 0);
            long alloc = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var fresh = NewCache();
            Bind(fresh, initialModel, 0, ref work, false);
            Step(initialModel, positions, fresh, 0, false, ref work);
            long first = Stopwatch.GetTimestamp() - start;
            long coldAllocation = GC.GetAllocatedBytesForCurrentThread() - alloc;

            initial.CopyTo(positions, 0);
            var replay = NewCache();
            var activeWorld = publication ? DirectionRoom() : world;
            var active = initialModel;
            var retained = active;
            long binding = 0, publishing = 0;
            var cpuStart = process.TotalProcessorTime;
            alloc = GC.GetAllocatedBytesForCurrentThread();
            start = Stopwatch.GetTimestamp();
            for (int tick = 0; tick < steps; tick++)
            {
                if (publication)
                {
                    long publishStart = Stopwatch.GetTimestamp();
                    if (Edit(activeWorld, tick)) active = DirectionCase(field, activeWorld.Publish(), depth, !horizontal, linear: mode == "closest");
                    publishing += Stopwatch.GetTimestamp() - publishStart;
                }
                if (tick % 4 == 0) retained = active;
                var selected = mode == "holdgeometry" ? retained : active;
                double time = (mode == "holdwind" ? tick / 4 * 4 : tick) * DirectionStep;
                long bindStart = Stopwatch.GetTimestamp();
                Bind(replay, selected, time, ref work, false);
                binding += Stopwatch.GetTimestamp() - bindStart;
                Step(selected, positions, replay, time, false, ref work);
            }
            long duration = Stopwatch.GetTimestamp() - start;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - alloc;
            double cpuTime = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
            Check(positions.Aggregate(0UL, (hash, p) => Mix(hash, WindPointHash(p))) == proof, "timed directional replay");
            if (trial < 0) continue;
            elapsed[trial] = ToNs(duration) / steps; bytes[trial] = (double)allocated / steps;
            cold[trial] = ToNs(first); coldBytes[trial] = coldAllocation;
            bindNs[trial] = ToNs(binding) / steps; publicationNs[trial] = ToNs(publishing) / steps; cpu[trial] = cpuTime;
        }

        string modelName = mode is "base" or "binary" or "closest" or "horizontal" or "holdwind" or "holdgeometry" ? mode : "vertical";
        rows.Add(new("D02", $"{modelName}-{depth}", count, steps, Hex(proof), elapsed, bytes, 0, 0, 0, cpu,
            new { Work = DirectionWork(work, cache), Unique = unique.Count, Publications = publications, Partition = partition, Heights = heights,
                ColdNs = cold, ColdBytes = coldBytes, BindNs = bindNs, PublicationNs = publicationNs, MeanWindAge = age / steps,
                Rms = Math.Sqrt(error / (steps * (long)count)), Max = maxError, MeanSpeedError = speedError / (steps * (long)count),
                Angle = angles == 0 ? 0 : angleSum * 180 / (Math.PI * angles), ChangedClassification = changedClassification, UnresolvedComparisons = unresolvedComparisons,
                TrajectoryRms = Math.Sqrt(trajectory / count), TrajectoryMax = maxTrajectory },
            new { StructuralBytes = cache?.BackingBytes ?? 0, BufferAllocation = bufferBytes, Capacity = cache?.Capacity ?? 0,
                Particles = count * (long)Unsafe.SizeOf<DomainPoint>(), ViewSlots = publication ? 2 : 1 }));

        WindDirectionalRegion? NewCache() => DirectionPreparation(mode) is { } kind ? new(kind, side * side * heights) : null;

        bool Edit(OccupancyWorld target, int tick)
        {
            int interval = scene switch { "frequent" => 1, "door" => 3, "distant" => 3, _ => 0 };
            if (tick == 0 || interval == 0 || tick % interval != 0) return false;
            bool close = tick / interval % 2 == 0;
            if (scene == "distant") target.StageCell(new(912, 0, 0), !close);
            else DirectionDoor(target, close);
            return true;
        }

        void Bind(WindDirectionalRegion? preparation, WindDirectional selected, double time, ref WindDirectionalWork diagnostics, bool track)
        {
            if (preparation is null) return;
            var reference = field.Evaluate(new(12, 2, 6), time);
            Check(preparation.TryBind(selected, coverage, partition, reference, time, out var refresh), "directional partition binds");
            if (!track) return;
            diagnostics.WindSamples++;
            diagnostics.Invalidated += refresh.Invalidated;
            diagnostics.FinalInvalidated += refresh.FinalInvalidated;
        }

        void Step(WindDirectional selected, DomainPoint[] output, WindDirectionalRegion? preparation, double time, bool track, ref WindDirectionalWork diagnostics)
        {
            if (mode == "base")
            {
                WindAdvection.Advance(output, field, bounds, time, DirectionStep, WindSampling.Discrete);
                if (track) diagnostics.WindSamples += output.Length;
            }
            else if (mode is "binary" or "closest")
            {
                WindAdvection.AdvanceSheltered(output, selected.Shelter, bounds, time, DirectionStep);
                if (track) { diagnostics.WindSamples += output.Length; diagnostics.ShelterRays += output.Length; }
            }
            else if (track) WindAdvection.AdvanceDirectionalTracked(output, selected, bounds, time, DirectionStep, preparation, ref diagnostics);
            else WindAdvection.AdvanceDirectional(output, selected, bounds, time, DirectionStep, preparation);
        }
    }

    private static object DirectionWork(WindDirectionalWork work, WindDirectionalRegion? preparation) => new
    {
        work.WindSamples, work.Rays, work.ShelterRays, work.BarrierRays, work.ClearanceRays, work.PointProbes, work.Hits, work.Misses,
        work.Fallbacks, work.Invalidated, work.FinalInvalidated, work.Verified, work.KnownMisses, work.Unresolved, work.OutOfDomain,
        Prepared = preparation?.PreparedCount ?? 0, Velocities = preparation?.VelocityCount ?? 0
    };

    private static double WrappedDistance(double a, double b, double period)
    {
        double difference = Math.Abs(a - b);
        return Math.Min(difference, period - difference);
    }

    private static double AngleBetween(Vector3 a, Vector3 b)
    {
        double x = (double)a.Y * b.Z - (double)a.Z * b.Y;
        double y = (double)a.Z * b.X - (double)a.X * b.Z;
        double z = (double)a.X * b.Y - (double)a.Y * b.X;
        double dot = (double)a.X * b.X + (double)a.Y * b.Y + (double)a.Z * b.Z;
        return Math.Atan2(Math.Sqrt(x * x + y * y + z * z), dot);
    }

    private static void DirectionFidelity(List<AppMeasurement> rows, int count, string profile)
    {
        bool horizontal = profile == "horizontal";
        int depth = horizontal ? 7 : int.Parse(profile);
        var world = DirectionRoom();
        DirectionDoor(world, false);
        var view = world.Publish();
        var field = DirectionSource("fidelity");
        var expected = DirectionCase(field, view, 7);
        var selected = DirectionCase(field, view, depth, !horizontal);
        var positions = new DomainPoint[count];
        WindAdvection.Initialize(positions, new(new(6, 0, 0), new(24, 12, 32)), 134);
        double sum = 0, maximum = 0, magnitude = 0, angles = 0;
        int unresolved = 0, differing = 0;
        ulong hash = 0;
        WindDirectionalWork work = default;
        foreach (var p in positions)
        {
            var a = expected.Sample(p, 0);
            var b = selected.SampleTracked(p, 0, ref work);
            double error = Vector3.Distance(a.Velocity, b.Velocity);
            sum += error * error;
            maximum = Math.Max(maximum, error);
            double la = a.Velocity.Length(), lb = b.Velocity.Length();
            magnitude += Math.Abs(la - lb);
            angles += AngleBetween(a.Velocity, b.Velocity);
            if (a.Unresolved != 0 || b.Unresolved != 0 || a.Barrier == WindBarrier.Unresolved || b.Barrier == WindBarrier.Unresolved) unresolved++;
            else if (a.Clear != b.Clear || a.Barrier != b.Barrier) differing++;
            Check(lb <= DirectionVelocity.Length() + 1e-5, "bounded corrected speed");
            hash = Mix(hash, WindHash(b.Velocity));
        }
        rows.Add(new("D03", $"fidelity-{profile}", count, count, Hex(hash), [], [], 0, 0, 0, [],
            new { Depth = depth, Horizontal = horizontal, Rms = Math.Sqrt(sum / count), Max = maximum,
                MeanSpeedError = magnitude / count, Angle = angles * 180 / (Math.PI * count), UnresolvedComparisons = unresolved,
                ChangedClassification = differing, Work = DirectionWork(work, null) }, null));
    }

    private static void DirectionReaders(List<AppMeasurement> rows, int count, bool prepare)
    {
        const int readers = 4;
        var world = DirectionRoom();
        var view = world.Acquire();
        var model = DirectionCase(DirectionSource("concurrent"), view, 5);
        var points = new DomainPoint[count];
        WindAdvection.Initialize(points, new(default, new(32, 4, 32)), 237);
        ulong oracle = points.Aggregate(0UL, (hash, p) => Mix(hash, WindHash(model.SampleVelocity(p, 0))));
        var elapsed = new double[5]; var cpu = new double[5]; var writer = new double[5];
        for (int trial = -1; trial < elapsed.Length; trial++)
        {
            using var ready = new CountdownEvent(readers);
            using var start = new ManualResetEventSlim();
            using var process = Process.GetCurrentProcess();
            var tasks = Enumerable.Range(0, readers).Select(reader => Task.Factory.StartNew(() =>
            {
                var cache = prepare ? new WindDirectionalRegion(WindDirectionalPreparation.Evidence, 64) : null;
                cache?.TryBind(model, new(default, 8, 1, 8), 5, DirectionVelocity, 0, out _);
                ready.Signal(); start.Wait();
                ulong hash = 0;
                foreach (var p in points) hash = Mix(hash, WindHash(cache?.SampleVelocity(model, p, 0) ?? model.SampleVelocity(p, 0)));
                return hash;
            }, TaskCreationOptions.LongRunning)).ToArray();
            ready.Wait();
            var cpuStart = process.TotalProcessorTime;
            long timestamp = Stopwatch.GetTimestamp();
            start.Set();
            for (int i = 0; i < 24; i++) { DirectionDoor(world, i % 2 != 0); world.Publish(); }
            long writerEnd = Stopwatch.GetTimestamp();
            Task.WaitAll(tasks);
            long duration = Stopwatch.GetTimestamp() - timestamp;
            double cpuTime = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
            Check(tasks.All(t => t.Result == oracle), "historical directional reader proofs");
            if (trial < 0) continue;
            elapsed[trial] = ToNs(duration) / (readers * count);
            cpu[trial] = cpuTime;
            writer[trial] = ToNs(writerEnd - timestamp);
        }
        rows.Add(new("D04", "historical-readers", count, readers * count, Hex(oracle), elapsed, [], 0, 0, 0, cpu,
            new { Readers = readers, Publications = 24, WriterNs = writer }, null));
    }
}
