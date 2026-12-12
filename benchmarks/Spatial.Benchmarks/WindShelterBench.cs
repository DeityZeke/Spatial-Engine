using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private const double ShelterDt = 1d / 60;
    private static readonly DomainLattice ShelterLattice = new(9, 7, 7, 7);
    private static readonly DomainBounds ShelterBounds = new(new(0, 0, 0), new(32, 4, 32));
    private static readonly Vector3 ShelterVelocity = new(8, 0, 0);

    private static void MeasureWindShelter(List<AppMeasurement> rows, string profile, int count, string scene)
    {
        if (scene == "direct")
        {
            MeasureShelterDirect(rows, Enum.Parse<OccupancyProfile>(profile), count);
            return;
        }
        if (scene == "concurrent")
        {
            MeasureShelterConcurrent(rows, profile == "lazy", count);
            return;
        }
        var args = profile.Split('-');
        var world = MakeShelterWorld(Enum.Parse<OccupancyProfile>(args[^1]));
        int depth = int.Parse(args[^3]), inspection = int.Parse(args[^2]);
        if (scene == "fidelity")
        {
            MeasureShelterFidelity(rows, world.Acquire(), count, depth, inspection);
            return;
        }
        MeasureShelterReplay(rows, world, count, scene, string.Join('-', args[..^3]), depth, inspection);
    }

    private static OccupancyWorld MakeShelterWorld(OccupancyProfile profile)
    {
        var world = new OccupancyWorld(ShelterLattice, profile);
        for (int y = 0; y < 4; y++)
        for (int z = 4; z < 28; z++) StageUnit(world, 7, y, z, OccupancyAuthority.Occupied);
        world.Publish();
        return world;
    }

    private static void ShelterDoor(OccupancyWorld world, bool closed)
    {
        for (int y = 0; y < 4; y++)
        for (int z = 12; z < 16; z++) StageUnit(world, 7, y, z, closed ? OccupancyAuthority.Occupied : OccupancyAuthority.Empty);
    }

    private static void StageUnit(OccupancyWorld world, int x, int y, int z, OccupancyAuthority authority) =>
        world.StageRegion(ShelterLattice.ResolveFinest(new(4 * x, 4 * y, 4 * z), 7), authority);

    private static void MeasureShelterDirect(List<AppMeasurement> rows, OccupancyProfile profile, int requests)
    {
        var world = MakeShelterWorld(profile);
        StageUnit(world, -8, 2, 2, OccupancyAuthority.Unavailable);
        // The 4^3 authority block is equivalent across profiles and is native solid coverage in Uniform.
        if (profile == OccupancyProfile.Uniform)
            world.StageRegion(ShelterLattice.ResolveFinest(new(-272, 0, 16), 5), OccupancyAuthority.Occupied);
        else
            for (int y = 0; y < 4; y++)
            for (int z = 4; z < 8; z++)
            for (int x = -68; x < -64; x++) StageUnit(world, x, y, z, OccupancyAuthority.Occupied);
        var view = world.Publish();
        var field = new WindField(ShelterLattice, WindSource.Constant(ShelterVelocity), 3);
        foreach (var item in new (string Name, DomainPoint Position, double Distance, RayQuery Query, WindShelterState State,
            bool Found, QueryStop Stop, double? Closest, int? Cap, int Budget)[]
        {
            ("base", new(10, 2, 6), 0, RayQuery.Any, WindShelterState.Disabled, false, QueryStop.Complete, null, null, 16384),
            ("calm", new(10, 2, 6), 48, RayQuery.Any, WindShelterState.Calm, false, QueryStop.Complete, null, null, 16384),
            ("early-binary", new(9.5, 2, 6), 30, RayQuery.Any, WindShelterState.Queried, true, QueryStop.Complete, null, null, 16384),
            ("late-binary", new(29.5, 2, 6), 24, RayQuery.Any, WindShelterState.Queried, true, QueryStop.Complete, null, null, 16384),
            ("early-closest", new(9.5, 2, 6), 30, RayQuery.Closest, WindShelterState.Queried, true, QueryStop.Complete, 1.5, null, 16384),
            ("late-closest", new(29.5, 2, 6), 24, RayQuery.Closest, WindShelterState.Queried, true, QueryStop.Complete, 21.5, null, 16384),
            ("long-sparse-closest", new(129.5, 2, 6), 800, RayQuery.Closest, WindShelterState.Queried, true, QueryStop.Complete, 121.5, null, 16384),
            ("known-miss", new(10, 6, 6), 256, RayQuery.Closest, WindShelterState.Queried, false, QueryStop.Complete, null, null, 16384),
            ("unavailable", new(1, 2, 2), 16, RayQuery.Closest, WindShelterState.Queried, false, QueryStop.Nonresident, null, null, 16384),
            ("work-limited", new(10, 2, 6), 16, RayQuery.Closest, WindShelterState.Queried, false, QueryStop.WorkBudget, null, null, 0),
            ("inspection-limited", new(10, 2, 6), 16, RayQuery.Closest, WindShelterState.Queried, false, QueryStop.InspectionDepth, null, 5, 16384),
            ("large-solid", new(-61, 2, 6), 24, RayQuery.Closest, WindShelterState.Queried, true, QueryStop.Complete, 3, null, 16384)
        })
        {
            var selected = item.Name == "calm" ? field.WithSource(WindSource.Constant(Vector3.Zero)) : field;
            var shelter = new WindShelter(selected, view, new(item.Distance, null, item.Cap, item.Query, item.Budget), new(.25f,
                item.Query == RayQuery.Closest ? WindShelterFalloff.Linear : WindShelterFalloff.Binary));
            var sample = shelter.Sample(item.Position, 0);
            Check(sample.State == item.State && sample.Evidence.HasObstacle == item.Found && sample.Evidence.Stop == item.Stop &&
                sample.Evidence.ClosestDistance == item.Closest, $"authored shelter direct {item.Name}: {sample.Evidence.Stop}");
            var times = new double[7];
            var bytes = new double[times.Length];
            Vector3 sum = default;
            for (int trial = -2; trial < times.Length; trial++)
            {
                long allocated = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
                Vector3 accumulator = default;
                for (int i = 0; i < requests; i++)
                    accumulator += item.Name == "base" ? selected.Evaluate(item.Position, 0) : shelter.SampleVelocity(item.Position, 0);
                long elapsed = Stopwatch.GetTimestamp() - start, allocation = GC.GetAllocatedBytesForCurrentThread() - allocated;
                if (trial < 0) continue;
                times[trial] = ToNs(elapsed) / requests;
                bytes[trial] = (double)allocation / requests;
                sum = accumulator;
            }
            rows.Add(new("S01", item.Name, requests, requests, Hex(WindHash(sum)), times, bytes, 0, 0, 0, [],
                new { RaysPerSample = item.State == WindShelterState.Queried ? 1 : 0, Stop = item.Stop.ToString(), item.Closest, item.Distance }, null));
        }
    }

    private static void MeasureShelterReplay(List<AppMeasurement> rows, OccupancyWorld world, int count, string scene,
        string mode, int depth, int inspection)
    {
        const int steps = 12;
        bool final = mode == "final";
        bool prepared = mode is "dense" or "lazy" or "geometry" or "held-wind" or "held-geometry" or "held-both";
        bool closest = mode is "linear" or "geometry";
        bool holdWind = mode is "held-wind" or "held-both";
        bool holdGeometry = mode is "held-geometry" or "held-both";
        bool approximate = holdWind || holdGeometry;
        bool edits = scene is "door" or "distant" or "frequent" or "independent";
        var query = closest ? RayQuery.Closest : RayQuery.Any;
        var policy = new WindShelterPolicy(.25f, closest ? WindShelterFalloff.Linear : WindShelterFalloff.Binary);
        var geometry = new WindShelterGeometry(24, depth, inspection, query);
        int baseDepth = scene == "base-fine" ? 9 : 3;
        var source = scene switch
        {
            "magnitude" => WindSource.Procedural(new(ShelterVelocity, new(4, 0, 0), 0, 3, 0)),
            "rotate-slow" => WindSource.Procedural(new(ShelterVelocity, new(0, 0, 4), 0, 1, 0)),
            "rotate-fast" or "independent" => WindSource.Procedural(new(ShelterVelocity, new(0, 0, 7), 0, 15, 0)),
            "reverse" => WindSource.Procedural(new(default, ShelterVelocity, 0, 8, 1)),
            _ => WindSource.Constant(ShelterVelocity)
        };
        var field = new WindField(ShelterLattice, source, baseDepth);
        // Author an independent replay of the publication sequence for correctness comparison.
        var views = new OccupancyView[steps];
        views[0] = world.Acquire();
        for (int tick = 1; tick < steps; tick++)
        {
            Edit(world, tick);
            views[tick] = world.Publish();
        }
        var bounds = scene == "mixed-height" ? ShelterBounds with { Max = new(32, 12, 32) } : ShelterBounds;
        var initial = new DomainPoint[count];
        WindAdvection.Initialize(initial, bounds, 71);
        for (int i = 0; i < initial.Length; i++)
        {
            var p = initial[i];
            initial[i] = scene switch
            {
                "clustered" => new(8 + p.X / 8, p.Y, 8 + p.Z / 8),
                "edge" => new(6 + p.X / 4, p.Y, 3 + p.Z / 16),
                "boundary" => p with { X = p.X - 8 },
                "mostly-clear" => p with { X = p.X / 8 },
                "mostly-sheltered" => new(10 + p.X / 2, p.Y, 5 + p.Z / 2),
                _ => p
            };
        }
        if (scene == "boundary") bounds = bounds with { Min = new(-8, 0, 0), Max = new(24, 4, 32) };
        var positions = initial.ToArray();
        var expected = initial.ToArray();
        var context = new WindShelter[steps];
        for (int tick = 0; tick < steps; tick++) context[tick] = new(field, views[tick], geometry, policy);
        for (int tick = 0; tick < steps; tick++)
        {
            if (mode == "base") WindAdvection.Advance(expected, field, bounds, tick * ShelterDt, ShelterDt, WindSampling.Discrete);
            else WindAdvection.AdvanceSheltered(expected, context[tick], bounds, tick * ShelterDt, ShelterDt);
        }
        int edge = 1 << (depth - 2);
        int capacity = edge * edge;
        WindRegion region = new(0, 0, 0, 0, edge, edge);
        var quantizer = ShelterLattice.PrepareQuantization(depth);
        var extent = new DomainPoint(32, bounds.Max.Y, 32);
        var diagnostic = new WindShelterWork();
        var keys = new HashSet<GridPoint>();
        var allKeys = new HashSet<GridPoint>();
        long phaseAllocation = GC.GetAllocatedBytesForCurrentThread();
        var layer = NewLayer();
        var velocities = final ? new Vector3[capacity] : null;
        long coldBacking = GC.GetAllocatedBytesForCurrentThread() - phaseAllocation;
        long disagreement = 0, falseSheltered = 0, falseClear = 0, unresolvedComparison = 0, unique = 0;
        double ageSum = 0, velocityError = 0, velocityMax = 0, attenuationError = 0;
        for (int tick = 0; tick < steps; tick++)
        {
            var selected = context[holdGeometry ? tick / 6 * 6 : tick];
            double time = (holdWind ? tick / 4 * 4 : tick) * ShelterDt;
            ageSum += tick * ShelterDt - time;
            Bind(selected, layer, velocities, time, ref diagnostic);
            keys.Clear();
            foreach (var p in positions)
            {
                GridPoint key = quantizer.GetCellIndices(p);
                keys.Add(key);
                allKeys.Add(key);
                if (!approximate) continue;
                var measured = selected.Sample(p, time);
                var target = context[tick].Sample(p, tick * ShelterDt);
                if (measured.Evidence.HasUnresolvedGeometry || target.Evidence.HasUnresolvedGeometry) unresolvedComparison++;
                else if (measured.Evidence.HasObstacle != target.Evidence.HasObstacle)
                {
                    disagreement++;
                    if (measured.Evidence.HasObstacle) falseSheltered++;
                    else falseClear++;
                }
                double error = Vector3.Distance(measured.Velocity, target.Velocity);
                velocityError += error * error;
                velocityMax = Math.Max(velocityMax, error);
                attenuationError += Math.Abs(measured.Multiplier - target.Multiplier);
            }
            unique += keys.Count;
            Step(selected, positions, layer, velocities, time, true, ref diagnostic);
        }
        if (!approximate) Check(positions.AsSpan().SequenceEqual(expected), $"shelter full state {scene}/{mode}/{depth}");
        var proof = positions.Aggregate(0UL, (h, point) => Mix(h, WindPointHash(point)));
        double squaredTrajectory = 0, maxTrajectory = 0;
        for (int i = 0; i < count; i++)
        {
            double x = PeriodicDelta(positions[i].X, expected[i].X, extent.X);
            double z = PeriodicDelta(positions[i].Z, expected[i].Z, extent.Z);
            double d2 = x * x + z * z;
            squaredTrajectory += d2;
            maxTrajectory = Math.Max(maxTrajectory, Math.Sqrt(d2));
        }

        var elapsed = new double[5];
        var allocation = new double[5];
        var cold = new double[5];
        var coldAllocation = new double[5];
        var binding = new double[5];
        var publication = new double[5];
        var cpu = new double[5];
        using var process = Process.GetCurrentProcess();
        if (scene == "runtime")
            for (int tick = 0; tick < 240; tick++) Step(context[0], positions, layer, velocities, tick * ShelterDt, false, ref diagnostic);
        for (int trial = -2; trial < elapsed.Length; trial++)
        {
            initial.CopyTo(positions, 0);
            long startAlloc = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
            var fresh = NewLayer();
            var freshVelocity = final ? new Vector3[capacity] : null;
            Bind(context[0], fresh, freshVelocity, 0, ref diagnostic, false);
            Step(context[0], positions, fresh, freshVelocity, 0, false, ref diagnostic);
            double coldNs = ToNs(Stopwatch.GetTimestamp() - start);
            long coldBytes = GC.GetAllocatedBytesForCurrentThread() - startAlloc;

            initial.CopyTo(positions, 0);
            var replayLayer = NewLayer();
            var replayWorld = edits ? MakeShelterWorld(world.Profile) : world;
            var active = edits ? new WindShelter(field, replayWorld.Acquire(), geometry, policy) : context[0];
            var held = active;
            int publications = 0;
            long bindTicks = 0, publicationTicks = 0;
            var startCpu = process.TotalProcessorTime;
            startAlloc = GC.GetAllocatedBytesForCurrentThread();
            start = Stopwatch.GetTimestamp();
            for (int tick = 0; tick < steps; tick++)
            {
                if (edits && tick != 0)
                {
                    long editStart = Stopwatch.GetTimestamp();
                    if (Edit(replayWorld, tick))
                    {
                        active = new(field, replayWorld.Publish(), geometry, policy);
                        publications++;
                    }
                    publicationTicks += Stopwatch.GetTimestamp() - editStart;
                }
                if (tick % 6 == 0) held = active;
                var selected = holdGeometry ? held : active;
                double time = (holdWind ? tick / 4 * 4 : tick) * ShelterDt;
                long bindStart = Stopwatch.GetTimestamp();
                Bind(selected, replayLayer, velocities, time, ref diagnostic, false);
                bindTicks += Stopwatch.GetTimestamp() - bindStart;
                Step(selected, positions, replayLayer, velocities, time, false, ref diagnostic);
            }
            long stepTicks = Stopwatch.GetTimestamp() - start;
            long bytes = GC.GetAllocatedBytesForCurrentThread() - startAlloc;
            var spentCpu = (process.TotalProcessorTime - startCpu).TotalMilliseconds;
            Check(proof == positions.Aggregate(0UL, (h, point) => Mix(h, WindPointHash(point))), "timed shelter replay");
            Check(publications == views.Select(v => v.Revision).Distinct().Count() - 1, "publication sequence");
            if (trial < 0) continue;
            elapsed[trial] = ToNs(stepTicks) / steps;
            allocation[trial] = (double)bytes / steps;
            cold[trial] = coldNs;
            coldAllocation[trial] = coldBytes;
            binding[trial] = ToNs(bindTicks) / steps;
            publication[trial] = ToNs(publicationTicks) / steps;
            cpu[trial] = spentCpu;
        }
        rows.Add(new("S02", $"{(approximate ? mode : mode == "base" ? "base" : closest ? "linear" : "binary")}-{depth}-{inspection}", count, steps,
            Hex(proof), elapsed, allocation, 0, 0, 0, cpu,
            new { Steps = steps, ColdNs = cold, ColdAllocatedBytes = coldAllocation, BindNsPerStep = binding, PublishNsPerStep = publication,
                diagnostic.WindSamples, diagnostic.RayQueries, diagnostic.Hits, diagnostic.Misses, diagnostic.Fallbacks, diagnostic.Invalidated,
                diagnostic.Unresolved, diagnostic.Obstacles, diagnostic.Closest, diagnostic.KnownMisses, UniquePerStepSum = unique,
                UniqueTotal = allKeys.Count, Prepared = layer?.PreparedCount ?? (final ? capacity : 0), Publications = views.Select(v => v.Revision).Distinct().Count() - 1,
                WindTimeAgeMeanSeconds = ageSum / steps, VelocityRms = Math.Sqrt(velocityError / (steps * (long)count)), VelocityMax = velocityMax,
                MeanAttenuationError = attenuationError / (steps * (long)count), TrajectoryRms = Math.Sqrt(squaredTrajectory / count),
                TrajectoryMax = maxTrajectory, ClassificationDifferences = disagreement, FalseSheltered = falseSheltered, FalseClear = falseClear,
                UnresolvedCompared = unresolvedComparison },
            new { StructuralBytes = layer?.BackingBytes ?? (final ? capacity * 12L : 0), BufferAllocation = coldBacking,
                SourcePayload = source.TextureBacking?.PayloadBytes ?? 0, Particles = (long)count * Unsafe.SizeOf<DomainPoint>(),
                RetainedPublications = views.Select(v => v.Revision).Distinct().Count() }));

        WindShelterLayer? NewLayer() => prepared ? new(mode == "dense" ? WindShelterPreparation.Dense : WindShelterPreparation.OnDemand, query, capacity) : null;

        bool Edit(OccupancyWorld target, int tick)
        {
            int interval = scene == "frequent" ? 1 : scene == "independent" ? 3 : 4;
            if (!edits || tick % interval != 0) return false;
            bool closed = tick / interval % 2 == 0;
            if (scene == "distant") target.StageCell(new(1024, 0, 0), !closed);
            else ShelterDoor(target, closed);
            return true;
        }

        void Bind(WindShelter selected, WindShelterLayer? cache, Vector3[]? output, double time, ref WindShelterWork work, bool track = true)
        {
            if (cache is not null)
            {
                cache.TryPrepare(selected, region, 2, field.Evaluate(new(16, 2, 16), time), out var refresh);
                if (track) { work.WindSamples++; work.RayQueries += refresh.RayQueries; work.Invalidated += refresh.Invalidated; }
            }
            if (output is null) return;
            // Final-velocity control is valid here only for a constant or spatially uniform magnitude-varying source.
            for (int z = 0, i = 0; z < edge; z++)
            for (int x = 0; x < edge; x++, i++)
            {
                var cell = quantizer.GetCellIndices(new(0, 2, 0)) with { X = x, Z = z };
                output[i] = selected.SampleVelocity(quantizer.GetCenter(cell), time);
            }
            if (track) { work.WindSamples += output.Length; work.RayQueries += output.Length; }
        }

        void Step(WindShelter selected, DomainPoint[] buffer, WindShelterLayer? cache, Vector3[]? output, double time,
            bool track, ref WindShelterWork work)
        {
            if (mode == "base")
            {
                WindAdvection.Advance(buffer, field, bounds, time, ShelterDt, WindSampling.Discrete);
                if (track) work.WindSamples += buffer.Length;
            }
            else if (output is null)
            {
                if (track) WindAdvection.AdvanceShelteredTracked(buffer, selected, bounds, time, ShelterDt, cache, ref work);
                else WindAdvection.AdvanceSheltered(buffer, selected, bounds, time, ShelterDt, cache);
            }
            else for (int i = 0; i < buffer.Length; i++)
            {
                var p = buffer[i];
                var cell = quantizer.GetCellIndices(p);
                Vector3 velocity;
                if ((ulong)cell.X < (ulong)edge && (ulong)cell.Z < (ulong)edge && cell.Y == quantizer.GetCellIndices(new(0, 2, 0)).Y)
                {
                    velocity = output[cell.Z * edge + cell.X];
                    if (track) work.Hits++;
                }
                else
                {
                    velocity = selected.SampleVelocity(p, time);
                    if (track) { work.WindSamples++; work.RayQueries++; work.Fallbacks++; }
                }
                buffer[i] = WindAdvection.Step(p, velocity, bounds, extent, ShelterDt);
            }
        }

        static double PeriodicDelta(double a, double b, double width)
        {
            double delta = Math.Abs(a - b);
            return Math.Min(delta, width - delta);
        }
    }

    private static void MeasureShelterConcurrent(List<AppMeasurement> rows, bool prepared, int count)
    {
        const int readers = 4, publications = 32;
        var world = MakeShelterWorld(OccupancyProfile.Compact);
        var held = world.Acquire();
        var field = new WindField(ShelterLattice, WindSource.Constant(ShelterVelocity), 3);
        var config = new WindShelterGeometry(24, 5);
        var policy = new WindShelterPolicy(.25f);
        var data = new DomainPoint[count];
        WindAdvection.Initialize(data, ShelterBounds, 71);
        var historical = new WindShelter(field, held, config, policy);
        var expected = data.Aggregate(0UL, (hash, p) => Mix(hash, WindHash(historical.SampleVelocity(p, 0))));
        var samples = new double[5];
        var cpu = new double[samples.Length];
        var allocated = new double[samples.Length];
        var writes = new double[samples.Length];
        for (int trial = -1; trial < samples.Length; trial++)
        {
            using var ready = new CountdownEvent(readers);
            using var gate = new ManualResetEventSlim();
            using var process = Process.GetCurrentProcess();
            var proofs = new ulong[readers];
            var bytes = new long[readers];
            var jobs = new Task[readers];
            for (int i = 0; i < readers; i++)
            {
                int slot = i;
                jobs[i] = Task.Factory.StartNew(() =>
                {
                    WindShelterLayer? layer = prepared ? new(WindShelterPreparation.OnDemand, RayQuery.Any, 64) : null;
                    layer?.TryPrepare(historical, new(0, 0, 0, 0, 8, 8), 2, ShelterVelocity, out _);
                    ready.Signal();
                    gate.Wait();
                    long startBytes = GC.GetAllocatedBytesForCurrentThread();
                    ulong proof = 0;
                    foreach (var p in data)
                    {
                        var speed = layer is null ? historical.SampleVelocity(p, 0) : layer.Sample(historical, p, 0).Velocity;
                        proof = Mix(proof, WindHash(speed));
                    }
                    bytes[slot] = GC.GetAllocatedBytesForCurrentThread() - startBytes;
                    proofs[slot] = proof;
                }, TaskCreationOptions.LongRunning);
            }
            ready.Wait();
            var work = process.TotalProcessorTime;
            long start = Stopwatch.GetTimestamp();
            gate.Set();
            long writeStart = Stopwatch.GetTimestamp();
            for (int i = 0; i < publications; i++)
            {
                ShelterDoor(world, i % 2 != 0);
                world.Publish();
            }
            double writeNs = ToNs(Stopwatch.GetTimestamp() - writeStart);
            Task.WaitAll(jobs);
            double ns = ToNs(Stopwatch.GetTimestamp() - start);
            Check(proofs.All(p => p == expected), "coherent historical shelter readers");
            if (trial < 0) continue;
            samples[trial] = ns / (readers * count);
            cpu[trial] = (process.TotalProcessorTime - work).TotalMilliseconds;
            allocated[trial] = (double)bytes.Sum() / (readers * count);
            writes[trial] = writeNs;
        }
        rows.Add(new("S03", "held-publication-readers", count, readers * count, Hex(expected), samples, allocated, 0, 0, 0, cpu,
            new { Readers = readers, Publications = publications, WriterNs = writes }, new { PerReaderLayer = prepared ? 64 : 0 }));
    }

    private static void MeasureShelterFidelity(List<AppMeasurement> rows, OccupancyView view, int count, int depth, int cap)
    {
        var field = new WindField(ShelterLattice, WindSource.Constant(ShelterVelocity), 3);
        var policy = new WindShelterPolicy(.25f, WindShelterFalloff.Linear);
        var reference = new WindShelter(field, view, new(24, null, 9, RayQuery.Closest), policy);
        var selected = new WindShelter(field, view, new(24, depth, cap, RayQuery.Closest), policy);
        var points = new DomainPoint[count];
        WindAdvection.Initialize(points, new(new(4, 0, 2), new(34, 10, 30)), 207);
        int falseClear = 0, falseSheltered = 0, unresolved = 0;
        double error = 0, max = 0, multiplierError = 0;
        ulong checksum = 0;
        foreach (var p in points)
        {
            var exact = reference.Sample(p, 0);
            var actual = selected.Sample(p, 0);
            bool authored = p.X > 7 && p.X < 32 && p.Y < 4 && p.Z >= 4 && p.Z < 28;
            Check(exact.Evidence.HasObstacle == authored && !exact.Evidence.HasUnresolvedGeometry, "continuous wall analytic oracle");
            if (authored) Check(exact.Evidence.ClosestDistance == Math.Max(0, p.X - 8), "analytic obstacle distance");
            if (actual.Evidence.HasUnresolvedGeometry) unresolved++;
            else if (actual.Evidence.HasObstacle && !authored) falseSheltered++;
            else if (!actual.Evidence.HasObstacle && authored) falseClear++;
            double delta = Vector3.Distance(exact.Velocity, actual.Velocity);
            error += delta * delta;
            max = Math.Max(max, delta);
            multiplierError += Math.Abs(actual.Multiplier - exact.Multiplier);
            checksum = Mix(checksum, WindHash(actual.Velocity));
        }
        rows.Add(new("S04", $"spatial-fidelity-{depth}-{cap}", count, count, Hex(checksum), [], [], 0, 0, 0, [],
            new { Depth = depth, Inspection = cap, FalseClear = falseClear, FalseSheltered = falseSheltered, Unresolved = unresolved,
                VelocityRms = Math.Sqrt(error / count), VelocityMax = max, MeanAttenuationError = multiplierError / count }, null));
    }
}
