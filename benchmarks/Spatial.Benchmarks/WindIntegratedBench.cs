using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static readonly Vector3[] IntegratedDirections =
        [new(8, 0, 0), new(0, 0, 8), new(-8, 0, 0), new(0, 0, -8), new(8, 0, 8), new(-8, 0, 8), new(-8, 0, -8), new(8, 0, -8)];

    private static WindSource IntegratedSource(string scene)
    {
        if (scene is "coherent2" or "coherent4" or "interleaved4" or "interleaved8" or "mixed" or "door" or "distant" or "broad")
        {
            int directions = scene == "coherent2" ? 2 : scene == "interleaved8" ? 8 : 4;
            bool interleaved = scene.StartsWith("interleaved", StringComparison.Ordinal);
            var data = new Vector2[32 * 32];
            for (int z = 0; z < 32; z++)
            for (int x = 0; x < 32; x++)
            {
                int column = (x + 31) & 31;
                int row = (z + 31) & 31;
                int ordinal = interleaved ? (column + row * 3) % directions : column / (32 / directions);
                var v = IntegratedDirections[ordinal];
                float magnitude = 1 + ((column + row) % 3) * .25f;
                data[z * 32 + x] = new(v.X * magnitude, v.Z * magnitude);
            }
            return WindSource.FromTexture(new(32, 32, data), new(32, 32, default), WindInterpolation.Nearest);
        }
        return scene switch
        {
            "open" => BuildWind("bilinear", 256).Field.Source,
            "smooth-discrete" or "smooth-continuous" => WindSource.Procedural(new(new(8, .1f, 2), new(3, .3f, 6), .024, 0, 4)),
            "rotate-slow" => WindSource.Procedural(new(new(8, 0, 0), new(0, 0, 5), .015, .75, 2)),
            "rotate-fast" => WindSource.Procedural(new(new(8, 0, 0), new(0, 0, 7), .015, 15, 2)),
            "reverse" => WindSource.Procedural(new(default, new(8, 0, 0), 0, 12, 3)),
            "magnitude-slow" => WindSource.Procedural(new(new(8, 0, 0), new(4, 0, 0), .015, .75, 1)),
            "magnitude-fast" => WindSource.Procedural(new(new(8, 0, 0), new(4, 0, 0), .015, 15, 1)),
            _ => WindSource.Constant(IntegratedDirections[0])
        };
    }

    private static OccupancyWorld IntegratedWorld(string scene)
    {
        var world = DirectionRoom();
        if (scene is "building" or "opening" or "mixed" or "broad")
        {
            for (int y = 0; y < 7; y++)
            for (int z = 10; z < 24; z++) world.StageCell(new(19, y, z), true);
            for (int x = 19; x < 26; x++)
            for (int z = 10; z < 24; z++) world.StageCell(new(x, 6, z), true);
            if (scene == "opening") DirectionDoor(world, false);
            world.Publish();
        }
        return world;
    }

    private static WindDirectional IntegratedModel(WindField field, OccupancyView view, WindSampling sampling, string mode) =>
        new(new(field, view, new(24, 5, 7, mode == "closest" ? RayQuery.Closest : RayQuery.Any),
            new(.25f, mode == "closest" ? WindShelterFalloff.Linear : WindShelterFalloff.Binary), sampling),
            new(12, 4, 5, 7, Vertical: mode != "horizontal"), new(.55f));

    private static void MeasureWindIntegrated(List<AppMeasurement> rows, string mode, int count, string scene)
    {
        if (scene == "concurrent") { IntegratedReaders(rows, count, mode == "cell"); return; }

        int baseDepth = scene is "fixed" or "building" or "opening" or "open" or "runtime" ? 5 : 7;
        var field = new WindField(DirectionLattice, IntegratedSource(scene), baseDepth);
        var sampling = mode == "continuous" || scene == "smooth-continuous" ? WindSampling.Direct : WindSampling.Discrete;
        int height = scene is "mixed" or "building" or "opening" ? 12 : 4;
        var bounds = scene == "broad" ? new DomainBounds(new(-64, 0, -64), new(64, height, 64)) : new(default, new(32, height, 32));
        var extent = new DomainPoint(bounds.Max.X - bounds.Min.X, height, bounds.Max.Z - bounds.Min.Z);
        int partition = scene == "smooth-continuous" ? 5 : baseDepth;
        int side = 1 << (partition - 2);
        int layers = mode == "singlelayer" ? 1 : height * side / 32;
        var cover = new WindDirectionalCoverage(default, side, layers, side);
        int capacity = side * layers * side;
        var initial = new DomainPoint[count];
        WindAdvection.Initialize(initial, bounds, 941);
        if (scene == "broad")
        {
            for (int i = 0; i < count; i++)
            {
                var p = initial[i];
                double delta = (i & 1) != 0 ? -34 : 14;
                initial[i] = new(delta + p.X / 10, p.Y, delta + p.Z / 10);
            }
        }
        int steps = count >= 100_000 ? 4 : 8;
        bool influence = mode is not ("base" or "baseprep" or "continuous");
        bool approximate = mode is "holdwind" or "holdgeometry";
        var positions = initial.ToArray();
        var reference = initial.ToArray();
        using var process = Process.GetCurrentProcess();
        var world = IntegratedWorld(scene);
        var warmModel = influence ? IntegratedModel(field, world.Acquire(), sampling, mode) : null;
        long storageAlloc = GC.GetAllocatedBytesForCurrentThread();
        var storage = MakeStorage();
        storageAlloc = GC.GetAllocatedBytesForCurrentThread() - storageAlloc;
        var diag = new IntegratedWork();
        var fidelity = new IntegratedError();
        long auxiliarySize = storage.Directions?.Length * 24L ?? 0;
        Replay(positions, world, storage, true, ref diag, ref fidelity, reference);
        if (!approximate) Check(positions.AsSpan().SequenceEqual(reference), "integrated full exact trajectories");
        else fidelity.MeasureTrajectory(positions, reference, extent);
        ulong proof = positions.Aggregate(0UL, (h, p) => Mix(h, WindPointHash(p)));
        var elapsed = new double[5]; var cpu = new double[5]; var alloc = new double[5]; var coldNs = new double[5];
        var coldBytes = new double[5]; var bindNs = new double[5]; var publicationNs = new double[5]; var warmStep = new double[5];
        if (scene == "runtime")
        {
            var warm = MakeStorage();
            for (int step = 0; step < 100; step++)
            {
                Bind(warmModel, warm, step * DirectionStep, false, ref diag);
                Step(warmModel, warm, positions, step * DirectionStep, false, ref diag);
            }
        }
        for (int trial = -2; trial < elapsed.Length; trial++)
        {
            initial.CopyTo(positions, 0);
            var coldWorld = IntegratedWorld(scene);
            long before = GC.GetAllocatedBytesForCurrentThread();
            long timestamp = Stopwatch.GetTimestamp();
            var model = influence ? IntegratedModel(field, coldWorld.Acquire(), sampling, mode) : null;
            var cold = MakeStorage();
            Bind(model, cold, 0, false, ref diag);
            Step(model, cold, positions, 0, false, ref diag);
            double first = ToNs(Stopwatch.GetTimestamp() - timestamp);
            long firstBytes = GC.GetAllocatedBytesForCurrentThread() - before;

            initial.CopyTo(positions, 0);
            var timedWorld = IntegratedWorld(scene);
            var timed = MakeStorage();
            var cpuStart = process.TotalProcessorTime;
            before = GC.GetAllocatedBytesForCurrentThread();
            timestamp = Stopwatch.GetTimestamp();
            var timing = Replay(positions, timedWorld, timed, false, ref diag, ref fidelity, null);
            long cycles = Stopwatch.GetTimestamp() - timestamp;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            double cpuTime = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
            Check(proof == positions.Aggregate(0UL, (h, p) => Mix(h, WindPointHash(p))), "timed integrated replay parity");
            if (trial < 0) continue;
            elapsed[trial] = ToNs(cycles) / steps; cpu[trial] = cpuTime; alloc[trial] = (double)bytes / steps;
            coldNs[trial] = first; coldBytes[trial] = firstBytes; bindNs[trial] = ToNs(timing.Bind) / steps;
            publicationNs[trial] = ToNs(timing.Publication) / steps; warmStep[trial] = ToNs(timing.LastStep);
        }

        string name = approximate ? mode : mode switch
        {
            "continuous" => "base-continuous",
            "base" or "baseprep" => "base-discrete",
            "binary" or "shelterprep" => "binary",
            "closest" or "horizontal" => mode,
            _ => "directional"
        };
        rows.Add(new("I01", name, count, steps, Hex(proof), elapsed, alloc, 0, 0, 0, cpu,
            new { Counters = diag.Report(), Fidelity = fidelity.Report((long)count * steps, steps, count),
                ColdNs = coldNs, ColdBytes = coldBytes, BindNs = bindNs, PublicationNs = publicationNs, WarmStepNs = warmStep,
                CoverageCells = capacity, Heights = layers, BaseDepth = baseDepth, PartitionDepth = partition, Steps = steps },
            new { StructuralBytes = storage.InfluenceBytes + auxiliarySize, DirectionBytes = storage.DirectionBytes + auxiliarySize,
                storage.AllocatedCells, storage.StoredCells, storage.ComposedCells, storage.ContextCount, BufferAllocation = storageAlloc, SourceBytes = field.Source.TextureBacking?.PayloadBytes ?? 0,
                ParticleBytes = (long)Unsafe.SizeOf<DomainPoint>() * count, RetainedContexts = mode == "holdgeometry" ? 2 : 1 }));

        IntegratedStorage MakeStorage()
        {
            var kind = mode switch
            {
                "single" or "cell" or "holdwind" or "holdgeometry" or "singlelayer" => WindDirectionalPreparation.Evidence,
                "correction" => WindDirectionalPreparation.Correction,
                "final" or "cellfinal" => WindDirectionalPreparation.FinalVelocity,
                _ => (WindDirectionalPreparation?)null
            };
            bool perCell = mode is "cell" or "cellfinal" or "holdwind" or "holdgeometry" or "singlelayer";
            int contexts = mode.StartsWith("multi", StringComparison.Ordinal) ? int.Parse(mode.AsSpan(5)) : 0;
            return new(kind.HasValue ? new(kind.Value, capacity, perCell ? WindDirectionBinding.PerCell : WindDirectionBinding.Single) : null,
                contexts > 0 ? Enumerable.Range(0, contexts).Select(_ => new WindDirectionalRegion(WindDirectionalPreparation.Evidence, capacity)).ToArray() : null,
                contexts > 0 ? new DomainPoint[contexts] : null,
                mode == "baseprep" ? new(WindPreparationMode.Dense, side * side, packHorizontal: true) : null,
                mode == "shelterprep" ? new(WindShelterPreparation.OnDemand, RayQuery.Any, side * side) : null);
        }

        bool Edit(OccupancyWorld target, int tick)
        {
            if (tick != 2 && tick != 4 || scene is not ("door" or "distant")) return false;
            if (scene == "door") DirectionDoor(target, tick == 4);
            else target.StageCell(new(-1232, 0, 0), tick == 2);
            return true;
        }

        (long Bind, long Publication, long LastStep) Replay(DomainPoint[] buffer, OccupancyWorld publisher, IntegratedStorage state,
            bool track, ref IntegratedWork work, ref IntegratedError error, DomainPoint[]? oracle)
        {
            var current = influence ? IntegratedModel(field, publisher.Acquire(), sampling, mode) : null;
            var held = current;
            long bind = 0, publication = 0, last = 0;
            for (int tick = 0; tick < steps; tick++)
            {
                long stepStart = Stopwatch.GetTimestamp();
                if (scene is "door" or "distant" && Edit(publisher, tick))
                {
                    current = IntegratedModel(field, publisher.Publish(), sampling, mode);
                    publication += Stopwatch.GetTimestamp() - stepStart;
                    if (track) work.Publications++;
                }
                if (tick % 4 == 0) held = current;
                var selected = mode == "holdgeometry" ? held : current;
                double now = tick * DirectionStep;
                double sample = mode == "holdwind" ? tick / 4 * 4 * DirectionStep : now;
                long bindStart = Stopwatch.GetTimestamp();
                Bind(selected, state, sample, track, ref work);
                bind += Stopwatch.GetTimestamp() - bindStart;
                if (track && approximate)
                {
                    error.MaxAge = Math.Max(error.MaxAge, now - sample);
                    foreach (var p in buffer) error.Observe(current!.Sample(p, now), selected!.Sample(p, sample));
                }
                Step(selected, state, buffer, sample, track, ref work);
                last = Stopwatch.GetTimestamp() - stepStart;
                if (oracle is not null)
                {
                    if (mode is "base" or "baseprep" or "continuous") WindAdvection.Advance(oracle, field, bounds, now, DirectionStep, sampling);
                    else if (mode is "binary" or "closest" or "shelterprep") WindAdvection.AdvanceSheltered(oracle, current!.Shelter, bounds, now, DirectionStep);
                    else WindAdvection.AdvanceDirectional(oracle, current!, bounds, now, DirectionStep);
                }
            }
            return (bind, publication, last);
        }

        void Bind(WindDirectional? model, IntegratedStorage state, double time, bool track, ref IntegratedWork work)
        {
            if (state.Region is { } region)
            {
                WindDirectionalWork refresh;
                bool bound;
                if (region.DirectionBinding == WindDirectionBinding.Single)
                {
                    var pose = new DomainPoint(2.5, 2.5, 2.5);
                    var baseVelocity = sampling == WindSampling.Direct ? field.SampleSource(pose, time) : field.Evaluate(pose, time);
                    bound = region.TryBind(model!, cover, partition, baseVelocity, time, out refresh);
                    if (track) work.Directional.WindSamples++;
                }
                else bound = region.TryBind(model!, cover, partition, time, out refresh);
                Check(bound, "integrated directional region binds");
                if (track) work.AddBinding(refresh);
            }
            if (state.Multiple is { } multiple)
            {
                for (int i = 0; i < multiple.Length; i++)
                {
                    var velocity = IntegratedDirections[i];
                    Check(multiple[i].TryBind(model!, cover, partition, velocity, time, out var refresh), "bounded direction context binds");
                    var status = model!.GetDirections(velocity, out var axis, out _);
                    Check(status == WindShelterState.Queried, "authored context direction");
                    state.Directions![i] = axis;
                    if (track) work.AddBinding(refresh);
                }
            }
            if (state.Base is { } wind)
            {
                Check(wind.TryPrepare(field, new(0, 0, 0, 0, side, side), time), "integrated base prepares");
                if (track) work.Directional.WindSamples += side * side;
            }
            if (state.Shelter is { } shelter)
            {
                Check(shelter.TryPrepare(model!.Shelter, new(0, 0, 0, 0, side, side), 2, IntegratedDirections[0], out var refresh), "integrated shelter layer binds");
                if (track) work.Directional.Invalidated += refresh.Invalidated;
            }
        }

        void Step(WindDirectional? model, IntegratedStorage state, DomainPoint[] buffer, double time, bool track, ref IntegratedWork work)
        {
            if (mode is "base" or "continuous")
            {
                WindAdvection.Advance(buffer, field, bounds, time, DirectionStep, sampling);
                if (track) work.Directional.WindSamples += buffer.Length;
            }
            else if (state.Base is { } prepared)
            {
                if (track) WindAdvection.AdvancePreparedTracked(buffer, prepared, bounds, DirectionStep, ref work.Base);
                else WindAdvection.AdvancePrepared(buffer, prepared, bounds, DirectionStep);
            }
            else if (mode is "binary" or "closest" or "shelterprep")
            {
                if (track) WindAdvection.AdvanceShelteredTracked(buffer, model!.Shelter, bounds, time, DirectionStep, state.Shelter, ref work.Shelter);
                else WindAdvection.AdvanceSheltered(buffer, model!.Shelter, bounds, time, DirectionStep, state.Shelter);
            }
            else if (state.Multiple is null)
            {
                if (track) WindAdvection.AdvanceDirectionalTracked(buffer, model!, bounds, time, DirectionStep, state.Region, ref work.Directional);
                else WindAdvection.AdvanceDirectional(buffer, model!, bounds, time, DirectionStep, state.Region);
            }
            else
            {
                for (int i = 0; i < buffer.Length; i++)
                {
                    var p = buffer[i];
                    var velocity = field.Evaluate(p, time);
                    model!.GetDirections(velocity, out var axis, out _);
                    int bank = Array.IndexOf(state.Directions!, axis);
                    if (track)
                    {
                        work.Directional.WindSamples++;
                        if (bank < 0) { work.Directional.DirectionMismatches++; work.Directional.Fallbacks++; }
                    }
                    var result = bank >= 0
                        ? track ? state.Multiple[bank].SampleVelocityTracked(model, p, time, ref work.Directional) : state.Multiple[bank].SampleVelocity(model, p, time)
                        : track ? model.SampleTracked(p, time, ref work.Directional).Velocity : model.SampleVelocity(p, time);
                    buffer[i] = WindAdvection.Step(p, result, bounds, extent, DirectionStep);
                }
            }
        }
    }

    private sealed record IntegratedStorage(WindDirectionalRegion? Region, WindDirectionalRegion[]? Multiple, DomainPoint[]? Directions,
        WindRegionSampler? Base, WindShelterLayer? Shelter)
    {
        public long InfluenceBytes => (Region?.BackingBytes ?? 0) + (Multiple?.Sum(c => c.BackingBytes) ?? 0) + (Base?.BackingBytes ?? 0) + (Shelter?.BackingBytes ?? 0);
        public long DirectionBytes => Region?.DirectionBytes ?? 0;
        public int AllocatedCells => (Region?.Capacity ?? 0) + (Multiple?.Sum(c => c.Capacity) ?? 0) + (Base?.Capacity ?? 0) + (Shelter?.Capacity ?? 0);
        public int StoredCells => (Region?.PreparedCount ?? 0) + (Multiple?.Sum(c => c.PreparedCount) ?? 0) + (Base?.PreparedCount ?? 0) + (Shelter?.PreparedCount ?? 0);
        public int ComposedCells => Region?.VelocityCount ?? 0;
        public int ContextCount => Multiple?.Length ?? (AllocatedCells > 0 ? 1 : 0);
    }

    private struct IntegratedWork
    {
        public WindDirectionalWork Directional;
        public WindPreparationWork Base;
        public WindShelterWork Shelter;
        public int Publications;

        public void AddBinding(WindDirectionalWork binding)
        {
            Directional.Invalidated += binding.Invalidated;
            Directional.FinalInvalidated += binding.FinalInvalidated;
        }

        public readonly object Report() => new
        {
            WindSamples = Directional.WindSamples + Base.SourceEvaluations + Shelter.WindSamples,
            Rays = Directional.Rays + Shelter.RayQueries, PointProbes = Directional.PointProbes + Shelter.PointProbes,
            Hits = Directional.Hits + Base.Hits + Shelter.Hits, Directional.FinalHits,
            Misses = Directional.Misses + Base.Misses + Shelter.Misses, Fallbacks = Directional.Fallbacks + Base.Fallbacks + Shelter.Fallbacks,
            Directional.CoverageMismatches, Directional.DirectionMismatches, Directional.ContextMismatches, Directional.DirectionReplacements,
            Directional.Invalidated, Directional.FinalInvalidated, Directional.OutOfDomain, Unresolved = Directional.Unresolved + Shelter.Unresolved, Publications
        };
    }

    private struct IntegratedError
    {
        public double Square, Absolute, Angle, MaxAge, Trajectory;
        public long AngleCount, Classification, Unresolved;

        public void Observe(WindDirectionalSample a, WindDirectionalSample b)
        {
            double delta = Vector3.Distance(a.Velocity, b.Velocity);
            Square += delta * delta;
            Absolute = Math.Max(Absolute, delta);
            if (a.Velocity.LengthSquared() > 1e-10f && b.Velocity.LengthSquared() > 1e-10f)
            {
                Angle += AngleBetween(a.Velocity, b.Velocity);
                AngleCount++;
            }
            if (a.Shelter.Evidence.HasUnresolvedGeometry || b.Shelter.Evidence.HasUnresolvedGeometry ||
                a.Barrier == WindBarrier.Unresolved || b.Barrier == WindBarrier.Unresolved || a.Unresolved != 0 || b.Unresolved != 0) Unresolved++;
            else if (a.Shelter.Evidence.HasObstacle != b.Shelter.Evidence.HasObstacle || a.Barrier != b.Barrier || a.Clear != b.Clear) Classification++;
        }

        public void MeasureTrajectory(DomainPoint[] current, DomainPoint[] reference, DomainPoint extent)
        {
            for (int i = 0; i < current.Length; i++)
            {
                double x = WrappedDistance(current[i].X, reference[i].X, extent.X);
                double y = WrappedDistance(current[i].Y, reference[i].Y, extent.Y);
                double z = WrappedDistance(current[i].Z, reference[i].Z, extent.Z);
                Trajectory += x * x + y * y + z * z;
            }
        }

        public readonly object Report(long requests, int steps, int count) => new
        {
            Rms = Math.Sqrt(Square / requests), Max = Absolute, AngleDegrees = AngleCount == 0 ? 0 : Angle * 180 / (Math.PI * AngleCount),
            MaxAge, Classification, Unresolved, TrajectoryRms = Math.Sqrt(Trajectory / count), Steps = steps
        };
    }

    private static void IntegratedReaders(List<AppMeasurement> rows, int count, bool prepared)
    {
        const int readers = 4, batches = 64, publications = 96;
        var world = DirectionRoom();
        var closed = world.Acquire();
        DirectionDoor(world, false);
        var open = world.Publish();
        var points = new DomainPoint[count];
        WindAdvection.Initialize(points, new(default, new(32, 4, 32)), 941);
        var source = IntegratedSource("coherent4");
        var fields = Enumerable.Range(0, readers).Select(i => new WindField(DirectionLattice, source, 5 + i % 2)).ToArray();
        var oracle = new ulong[readers, 2, 2];
        for (int id = 0; id < readers; id++)
        for (int view = 0; view < 2; view++)
        for (int phase = 0; phase < 2; phase++)
        {
            var model = IntegratedModel(fields[id], view == 0 ? open : closed, WindSampling.Discrete, "direct");
            oracle[id, view, phase] = points.Aggregate(0UL, (hash, p) => Mix(hash, WindHash(model.SampleVelocity(p, id + phase * .5))));
        }
        var wall = new double[5]; var cpu = new double[5]; var writer = new double[5]; var writerBytes = new double[5]; var bytes = new double[5];
        long requests = (long)count * readers * batches;
        for (int trial = -1; trial < wall.Length; trial++)
        {
            using var ready = new CountdownEvent(readers);
            using var start = new ManualResetEventSlim();
            using var process = Process.GetCurrentProcess();
            var tasks = Enumerable.Range(0, readers).Select(reader => Task.Factory.StartNew(() =>
            {
                int side = 8 << (reader % 2), depth = fields[reader].EvaluationDepth;
                var coverage = new WindDirectionalCoverage(default, side, 1 << (reader % 2), side);
                var cache = prepared ? new WindDirectionalRegion(WindDirectionalPreparation.Evidence,
                    coverage.Width * coverage.Height * coverage.Depth, WindDirectionBinding.PerCell) : null;
                ready.Signal();
                start.Wait();
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                for (int batch = 0; batch < batches; batch++)
                {
                    var retained = reader < 2 ? closed : world.Acquire();
                    var model = IntegratedModel(fields[reader], retained, WindSampling.Discrete, "direct");
                    double time = reader + (batch % 2) * .5;
                    cache?.TryBind(model, coverage, depth, time, out _);
                    ulong hash = 0;
                    foreach (var p in points) hash = Mix(hash, WindHash(cache?.SampleVelocity(model, p, time) ?? model.SampleVelocity(p, time)));
                    Check(hash == oracle[reader, retained.Revision % 2, batch % 2], "integrated retained reader coherence");
                }
                return (GC.GetAllocatedBytesForCurrentThread() - allocated, cache?.BackingBytes ?? 0);
            }, TaskCreationOptions.LongRunning)).ToArray();
            ready.Wait();
            long allocationStart = GC.GetAllocatedBytesForCurrentThread();
            var cpuStart = process.TotalProcessorTime;
            long begin = Stopwatch.GetTimestamp();
            start.Set();
            for (int publication = 0; publication < publications; publication++) { DirectionDoor(world, publication % 2 == 0); world.Publish(); }
            long writerEnd = Stopwatch.GetTimestamp();
            long allocatedWriter = GC.GetAllocatedBytesForCurrentThread() - allocationStart;
            Task.WaitAll(tasks);
            long end = Stopwatch.GetTimestamp();
            double cpuTime = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
            if (trial < 0) continue;
            wall[trial] = ToNs(end - begin) / requests;
            writer[trial] = ToNs(writerEnd - begin);
            cpu[trial] = cpuTime;
            bytes[trial] = tasks.Sum(t => (double)t.Result.Item1) / requests;
            writerBytes[trial] = allocatedWriter;
        }
        ulong proof = 0;
        foreach (ulong hash in oracle) proof = Mix(proof, hash);
        rows.Add(new("I02", "sustained-publication", count, (int)requests, Hex(proof), wall, bytes, 0, 0, 0, cpu,
            new { Readers = readers, Batches = batches, Publications = publications, WriterNs = writer, WriterBytes = writerBytes },
            new { StructuralBytes = prepared ? 2L * (64 + 512) * 49 : 0, RetainedHistoricalPublications = 1 }));
    }
}
