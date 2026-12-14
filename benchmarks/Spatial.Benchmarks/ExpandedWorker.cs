using System.Diagnostics;
using System.Numerics;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Text.Json;
using SpatialLab;
using static SandboxWorld;
using static SandboxExpanded;

internal sealed class ExpandedWorker
{
    private readonly List<object> _results = [];
    private readonly Dictionary<string, object> _details = [];
    private readonly Process _process = Process.GetCurrentProcess();
    private readonly GridPoint[] _buffer = new GridPoint[512];
    private SandboxWorld _world = null!;
    private long _sink;
    private record Sample(double Us, long Bytes, double ProcessMs, long? Thread100Ns, ulong? Cycles, int G0, int G1, int G2);
    private static void Require(bool condition) { if (!condition) throw new InvalidOperationException("Fixture or proof mismatch"); }

    private void Batch(string name, int count, Func<long> run)
    {
        var samples = new Sample[5];
        for (int i = -2; i < 5; i++)
        {
            int a = GC.CollectionCount(0), b = GC.CollectionCount(1), c = GC.CollectionCount(2);
            var process = _process.TotalProcessorTime;
            var cpu = SandboxWindowsTiming.ReadThread();
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            long value = run();
            double us = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
            var after = SandboxWindowsTiming.ReadThread();
            _sink ^= value;
            if (i >= 0) samples[i] = new(us, allocated, (_process.TotalProcessorTime - process).TotalMilliseconds,
                after.Cpu100Ns - cpu.Cpu100Ns, after.Cycles - cpu.Cycles, GC.CollectionCount(0) - a, GC.CollectionCount(1) - b, GC.CollectionCount(2) - c);
        }
        _results.Add(new
        {
            Name = name,
            Count = count,
            Samples = samples,
            Us = samples.Select(s => s.Us).Order().ElementAt(2),
            Bytes = samples.Select(s => s.Bytes).Order().ElementAt(2)
        });
    }

    private static long Hash(GridPoint p) => unchecked((p.X * 73856093) ^ (p.Y * 19349663) ^ (p.Z * 83492791));
    private static long Mix(long value, long next) => unchecked((value ^ next) * 1099511628211L);
    private static string Checksum(long value) => value.ToString("X16");

    private void Queries(string prefix, GridPoint[] points, VoxelRay[] rays, GridPoint[] origins)
    {
        var view = _world.Read;
        var addresses = origins.Select(p => view.Lattice.ResolveFinest(p, 1)).ToArray();
        Batch(prefix + "Point", points.Length, () =>
        {
            long sum = 0;
            foreach (var p in points) sum += (int)view.GetCell(p);
            return sum;
        });
        Batch(prefix + "Ray", rays.Length, () =>
        {
            long sum = 0;
            foreach (var r in rays) sum += view.Cast(r).Candidate?.Cell.Y ?? -100;
            return sum;
        });
        Batch(prefix + "Class", addresses.Length, () =>
        {
            long sum = 0;
            foreach (var a in addresses) sum += (int)view.Classify(a).Occupancy;
            return sum;
        });
        Batch(prefix + "Copy", addresses.Length, () =>
        {
            long sum = 0;
            foreach (var a in addresses) sum += view.CopyOccupied(a, _buffer).Written;
            return sum;
        });
        long hash = 0;
        foreach (var p in points) hash = Mix(hash, (int)view.GetCell(p));
        foreach (var ray in rays)
        {
            var hit = view.Cast(ray);
            Require(hit.Stop == QueryStop.Complete && hit.Proof != RayProof.Unresolved);
            hash = Mix(hash, (int)hit.Proof);
            if (hit.Candidate is { } h)
            {
                hash = Mix(hash, Hash(h.Cell));
                hash = Mix(hash, BitConverter.DoubleToInt64Bits(h.Interval.Enter));
                hash = Mix(hash, BitConverter.DoubleToInt64Bits(h.Interval.Exit));
            }
        }
        foreach (var a in addresses)
        {
            var copy = view.CopyOccupied(a, _buffer);
            Require(copy.IsExact);
            long sum = 0;
            for (int i = 0; i < copy.Written; i++) sum += Mix(Hash(_buffer[i]), 0);
            hash = Mix(Mix(hash, (int)view.Classify(a).Occupancy), sum);
        }
        _details[prefix + "Proof"] = Checksum(hash);
        _details[prefix + "Work"] = Work(rays);
    }

    private object Work(IEnumerable<VoxelRay> rays)
    {
        var view = _world.Read;
        var tree = new TreeRayTrace(0, 0);
        var wide = new WsvtRayTrace();
        var chunks = new SandboxChunks.Counters();
        long probes = 0, missing = 0, nodes = 0, children = 0, terminals = 0, fine = 0;
        foreach (var ray in rays)
        {
            BrickRayResult result;
            if (view.Chunks is { } directory) result = SandboxChunks.Cast(directory, _world.Bounds, ray, chunks);
            else if (view.Core.Backing is TreeSnapshot t) result = TreeRayTraversal.Query(t, ray, RayQuery.Closest, trace: tree);
            else result = ((WsvtSnapshot)view.Core.Backing).Cast(ray, RayQuery.Closest, view.Mode, trace: wide);
            probes += tree.RootProbes;
            missing += tree.MissingRoots;
            nodes += tree.NodeVisits;
            children += tree.ChildTests;
            terminals += tree.Terminals;
            fine += tree.LocalSteps;
            Require(result == view.Cast(ray).Backing);
        }
        if (view.Chunks is not null) return chunks;
        if (view.Core.Backing is WsvtSnapshot) return wide;
        return new { probes, missing, nodes, children, terminals, fine };
    }

    private void LongRays()
    {
        foreach (var lane in Lanes().Append(new("represented", 12, new(new(.5, 14.5, .5), new(1, 0, 0), 12), null))
            .Append(new("settlement", 80, new(new(155, 4.5, 1.5), new(1, 0, 0), 80), new(160, 4, 1))))
        {
            string name = lane.Name + lane.Distance;
            int count = lane.Name == "early" ? 4096 : Math.Clamp(262144 / lane.Distance, 16, 4096);
            var view = _world.Read;
            var ray = lane.Ray;
            Batch(name, count, () =>
            {
                long sum = 0;
                for (int i = 0; i < count; i++) sum += view.Cast(ray).Candidate?.Cell.X ?? -1;
                return sum;
            });
            var hit = view.Cast(ray);
            Require(hit.Candidate?.Cell == lane.Expected && hit.Stop == QueryStop.Complete &&
                hit.Proof == (lane.Expected is null ? RayProof.Miss : RayProof.Hit));
            _details[name] = new { Result = hit.Backing, Work = Work([ray]) };
        }
    }

    private struct Factory : ISandboxVertices<Vector3, Vector4>
    {
        public static Vector3 Vector(Vector3 value) => value;
        public static Vector4 Color(float r, float g, float b) => new(r, g, b, 1);
    }

    private void Preparation()
    {
        DomainPoint eye = new(24, 20, 29);
        var home = SandboxDemand.Around(eye, _world.Bounds);
        var demand = new SandboxDemand();
        var surface = new SandboxSurface();
        var meshes = new Dictionary<GridPoint, SandboxBuffers<Vector3, Vector4>>();
        SandboxSurfaceWork work = default;
        int faces = 0;
        long Refresh(DomainPoint camera)
        {
            demand.Reconcile(SandboxDemand.Around(camera, _world.Bounds), _world.Dirty);
            if (demand.Leave.Count + demand.Prepare.Count == 0) return 0;
            work = default;
            foreach (var key in demand.Leave) if (meshes.Remove(key, out var m)) faces -= m.Indices.Length / 6;
            foreach (var key in demand.Prepare)
            {
                surface.Extract(_world.Read, _world.Bounds, key, ref work);
                if (surface.Faces.Count == 0) continue;
                meshes.Add(key, surface.Build<Factory, Vector3, Vector4>(key));
                faces += surface.Faces.Count;
            }
            return faces;
        }
        // Fresh discovery with preexisting consumer objects, no retained meshes.
        Batch("prepare", 1, () => { meshes.Clear(); demand = new(); faces = 0; return Refresh(eye); });
        Require(demand.Count == 2025 && demand.Window == home && faces > 0);
        _details["home"] = new { demand.Count, Meshes = meshes.Count, Faces = faces, work };
        Batch("stationary", 4096, () => { long n = 0; for (int i = 0; i < 4096; i++) n += Refresh(eye); return n; });
        Batch("moveReturn", 2, () => Refresh(new(32, 20, 29)) + Refresh(eye));
        _details["return"] = new { demand.Entered, Retired = demand.Leave.Count, Faces = faces, work };
        Require(demand.Entered == 135 && demand.Count == 2025);
    }

    private static object Storage(params SandboxRead[] reads)
    {
        if (reads[0].Chunks is not null)
        {
            var seen = new HashSet<object>();
            long bytes = 0, slots = 0, chunks = 0, entries = 0;
            foreach (var read in reads)
            {
                if (!seen.Add(read.Chunks!)) continue;
                bytes += read.Chunks!.Buckets.Length * IntPtr.Size;
                foreach (var table in read.Chunks.Buckets)
                {
                    if (table is null || !seen.Add(table)) continue;
                    entries += table.Count;
                    slots += table.EnsureCapacity(0);
                    foreach (var c in table.Values) if (seen.Add(c)) chunks++;
                }
            }
            // x64 dictionary bucket index plus hash, next index, 3 x Int64 and reference.
            long directory = bytes + slots * 44;
            return new { RawBytes = directory + chunks * 512, DirectoryBytes = directory, chunks, entries, slots };
        }
        if (reads[0].Core.Backing is WsvtSnapshot)
        {
            var a = WsvtSnapshot.Measure(reads.Select(r => (WsvtSnapshot)r.Core.Backing).ToArray());
            return new { a.RawBytes, a.DirectoryBytes, a.AuthorityBytes, a.Regions, a.Units, a.Tables, a.Summaries };
        }
        var t = new SnapshotAccounting();
        foreach (var read in reads) ((TreeSnapshot)read.Core.Backing).Account(t);
        return new
        {
            RawBytes = t.ReservedBytes,
            DirectoryBytes = t.DirectoryReservedBytes + t.DirectoryTableBytes,
            t.Pages,
            t.NodeBytes,
            t.TerminalBytes,
            t.ShardSlotsBytes
        };
    }

    private void Local()
    {
        var random = new Random(SeedId);
        var points = Enumerable.Range(0, 4096).Select(i => new GridPoint(random.Next(-32, 32), random.Next(-8, 16), random.Next(-32, 32))).ToArray();
        var rays = points.Select((p, i) => new VoxelRay(new(p.X + .5, 14.5, p.Z + .5),
            i % 2 == 0 ? new(0, -1, 0) : new(1, -1, 1), 32)).ToArray();
        Queries("local", points, rays, points.Take(256).Select(RegionOf).ToArray());
        Batch("acquire", 4096, () => { long n = 0; for (int i = 0; i < 4096; i++) n += _world.Acquire().Revision; return n; });
        foreach (var (name, group) in new (string, GridPoint[])[] { ("interior",[LocalEdit]),("seam",[RenderSeamEdit]),
            ("group",Enumerable.Range(0,8).Select(i => new GridPoint(i,2,11)).ToArray()) })
        {
            var edits = new SandboxBlockEdit[group.Length];
            Batch(name, 32, () =>
            {
                long n = 0;
                for (int i = 0; i < 32; i++)
                {
                    for (int j = 0; j < group.Length; j++) edits[j] = new(group[j], (i & 1) == 0);
                    n += _world.Edit(edits).Changed;
                    _world.ClearDirty();
                }
                Require(n == 32 * group.Length);
                return n;
            });
            _details[name] = _world.Publication;
        }
        Preparation();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Distributed(GridPoint[] sites, bool retain)
    {
        var ring = new SandboxRead[retain ? 8 : 0];
        var cells = sites.Select(p => Add(p, new(6, 6, 6))).ToArray();
        int groups = cells.Length / 8;
        var times = new List<double>();
        Batch(retain ? "heldGroups" : "remoteGroups", groups * 2, () =>
        {
            long ticks = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int group = 0; group < groups; group++)
                {
                    if (retain) ring[group % 8] = _world.Read;
                    for (int j = 0; j < 8; j++) _world.Stage(cells[group * 8 + j], pass == 0);
                    long start = Stopwatch.GetTimestamp();
                    _world.Publish();
                    ticks += Stopwatch.GetTimestamp() - start;
                }
            times.Add(ticks * 1e6 / Stopwatch.Frequency);
            return _world.Read.Revision;
        });
        foreach (var p in cells) Require(_world.Read.GetCell(p) == PointOccupancy.Empty);
        if (retain)
            for (int i = 0; i < 8; i++)
                for (int j = 0; j < 64; j++)
                    Require(ring[i].GetCell(cells[^(64 - j)]) == (j / 8 >= i ? PointOccupancy.Occupied : PointOccupancy.Empty));
        _details[retain ? "eight" : "current"] = new
        {
            PublishUs = times.Skip(2).ToArray(),
            Last = _world.Publication,
            Live = GC.GetTotalMemory(true),
            Backing = Storage([_world.Read, .. ring])
        };
    }

    private void Execute(string job, string backend, int level, int repeat, string path)
    {
        int scale = job == "A" ? level : 1000;
        int population = job == "C" ? level : 0;
        bool history = population == 8192 && backend != "mutable";
        var seed = Generate(job != "A", population);
        var sites = Remote(population);
        var roots = seed.Select(SandboxChunks.Key).Distinct().Count();
        var regions = seed.GroupBy(RegionOf).Select(g => g.Count()).ToArray();
        var start = Stopwatch.GetTimestamp();
        long baseline = GC.GetTotalMemory(true);
        long before = GC.GetAllocatedBytesForCurrentThread();
        long construction = Stopwatch.GetTimestamp();
        _world = new(scale, backend, seed, legacyHash: true);
        double buildMs = Stopwatch.GetElapsedTime(construction).TotalMilliseconds;
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        long live = GC.GetTotalMemory(true) - baseline;
        var storage = Storage(_world.Read);
        long signature = 0;
        foreach (var p in seed)
        {
            Require(_world.Read.GetCell(p) == PointOccupancy.Occupied);
            signature = Mix(signature, Hash(p));
        }
        if (job != "B") Local();
        if (job == "B" || population == 8192) LongRays();
        int visited = sites.Select(SandboxChunks.Key).Distinct().Count();
        Require(visited == population);
        if (population != 0)
        {
            var rays = sites.Select(p => new VoxelRay(new(p.X + .5, 10.5, p.Z + .5), new(0, -1, 0), 12)).ToArray();
            Queries("remote", sites, rays, sites);
            Distributed(sites, false);
            if (history)
            {
                Distributed(sites, true);
                _details["released"] = new { Live = GC.GetTotalMemory(true), Backing = Storage(_world.Read) };
            }
        }
        _process.Refresh();
        var g = GC.GetGCMemoryInfo();
        var output = new
        {
            Job = job,
            Backend = backend,
            Level = level,
            Repeat = repeat,
            Scale = scale,
            Population = population,
            Visited = visited,
            _world.Bounds,
            Seed = SeedId,
            Occupied = seed.Length,
            Roots16 = roots,
            Full = regions.Count(n => n == 512),
            Mixed = regions.Count(n => n < 512),
            History = history ? 8 : 0,
            Timer = "default",
            Diagnostics = "separate",
            Ownership = backend == "mutable" ? "mutable" : "published",
            Tiered = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ?? "default",
            Pgo = Environment.GetEnvironmentVariable("DOTNET_TieredPGO") ?? "default",
            Runtime = Environment.Version.ToString(),
            GCSettings.IsServerGC,
            GCSettings.LatencyMode,
            Environment.ProcessId,
            Environment.ProcessorCount,
            Signature = Checksum(signature),
            BuildMs = buildMs,
            BuildBytes = allocated,
            LiveDelta = live,
            Storage = storage,
            Results = _results,
            Details = _details,
            ElapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            _process.PrivateMemorySize64,
            _process.WorkingSet64,
            _process.PeakWorkingSet64,
            CpuMs = _process.TotalProcessorTime.TotalMilliseconds,
            g.FragmentedBytes,
            g.TotalCommittedBytes,
            Sink = _sink
        };
        GC.KeepAlive(seed);
        GC.KeepAlive(sites);
        GC.KeepAlive(regions);
        File.WriteAllText(path, JsonSerializer.Serialize(output, new JsonSerializerOptions { IncludeFields = true }));
    }

    public static void Run(string job, string backend, string level, string repeat, string path) =>
        new ExpandedWorker().Execute(job, backend, int.Parse(level), int.Parse(repeat), path);
}
