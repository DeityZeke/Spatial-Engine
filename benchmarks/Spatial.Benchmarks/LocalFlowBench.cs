using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Flow;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static readonly GridPoint LocalFlowRoot = new(-1, 0, -1);
    private static readonly Vector3 LocalFlowBase = new(6, 0, 2);

    private static void MeasureLocalFlow(List<AppMeasurement> rows, string profile, int count, string scene)
    {
        if (scene is "clustered" or "scattered" or "density" or "replacement" or "broad-build")
        {
            LocalFlowConstruction(rows, scene, profile, count);
            return;
        }

        var lattice = new DomainLattice(30, 6, 5, 7);
        bool deep = scene == "deep", broad = scene == "broad";
        int maxDepth = deep || broad ? 30 : 6;
        int ownership = deep || broad ? 0 : 2;
        var region = new CellAddress(LocalFlowRoot, default, 0);
        var bounds = lattice.GetBounds(region);
        var extent = new DomainPoint(64, 32, 128);
        var source = FlowSource.Uniform(lattice, LocalFlowBase, deep || broad ? null : region);
        var prevailing = new FlowField(source, ownership, maxDepth, maxDepth);
        var local = new LocalFlowField(prevailing, FlowLayout(profile));
        CellAddress At(int x, int y, int z, int depth) => new(region.Root, new(x, y, z), depth);
        var owner = At(1, 1, 1, 2);
        var fine = At(19, 19, 19, 6);
        var critical = deep ? At(2181, 65481, 9841, 30) : fine;
        FlowEdit Delta(CellAddress a, float x, float y, float z) => new(a, FlowEditKind.SetDelta, new(x, y, z));
        FlowEdit Absolute(CellAddress a, float x, float y, float z) => new(a, FlowEditKind.SetAbsolute, new(x, y, z));
        FlowEdit[] authored = scene switch
        {
            "empty" => [],
            "miss" or "owner-delta" => [Delta(owner, -2, 1, 2)],
            "owner-absolute" => [Absolute(owner, -2, 0, 1)],
            "fine" => [Delta(fine, -5, 2, 0)],
            "deep" => [Delta(region, 2, 0, 0), Delta(critical, 0, -7, 0)],
            "broad" => [Delta(region, -2, 0, 1), Delta(new(new(500011, -410, 7300), default, 0), 0, 4, 2)],
            "nested" or "coherent" or "shuffled" or "mixed" => [Delta(owner, -2, 0, 0), Delta(At(2, 2, 2, 3), 0, 1, 1),
                Absolute(At(4, 4, 4, 4), -2, -2, 3), Delta(At(9, 9, 9, 5), 0, -2, 0), Delta(fine, 1, 2, 3)],
            "river" => [Absolute(At(1, 1, 0, 2), 0, 0, 8), Absolute(At(1, 1, 1, 2), 3, 0, 8),
                Absolute(At(1, 1, 2, 2), 1, -5, 8), Absolute(At(1, 0, 2, 2), 0, 0, 7), Absolute(At(2, 0, 3, 2), 0, 0, 8),
                Absolute(At(3, 2, 4, 3), 0, -11, 4), Delta(At(6, 2, 8, 4), -2, 0, 3)],
            "environment" => [Delta(At(4, 2, 11, 4), -4, 0, 1), Delta(At(8, 4, 22, 5), 0, 1, 0),
                Absolute(At(24, 16, 3, 5), 0, 0, 11), Delta(At(61, 28, 55, 6), 3, -2, 0)],
            _ => throw new ArgumentException($"Unknown local flow scene {scene}.")
        };
        if (profile != "empty") local = local.Apply(authored);
        var ordered = authored.OrderBy(edit => edit.Address.Depth).ToArray();
        FlowSource? dense = profile == "dense" ? FlowSource.Full(lattice, region, new(6, 6, 6), Bake()) : null;
        var points = new DomainPoint[count];
        var cells = new CellAddress[count];
        var expected = new Vector3[count];
        var output = new Vector3[count];
        var indices = new LocalFlowIndex[count];
        var random = new Random(81203);
        for (int i = 0; i < count; i++)
        {
            var cell = scene switch
            {
                "miss" => At(random.Next(32, 64), random.Next(64), random.Next(64), 6),
                "owner-delta" or "owner-absolute" => At(random.Next(16, 32), random.Next(16, 32), random.Next(16, 32), 6),
                "fine" or "deep" or "nested" => critical,
                "coherent" => At(16 + (i & 7), 16 + ((i >> 3) & 7), 16 + ((i >> 6) & 7), 6),
                "mixed" when (i & 3) != 0 => At(random.Next(16, 32), random.Next(16, 32), random.Next(16, 32), 6),
                "broad" => new(i % 3 == 0 ? new(500011, -410, 7300) : i % 3 == 1 ? LocalFlowRoot : new(-800029, 87, 1),
                    new(random.Next(1 << 30), random.Next(1 << 30), random.Next(1 << 30)), 30),
                _ => At(random.Next(64), random.Next(64), random.Next(64), 6)
            };
            cells[i] = cell;
            points[i] = lattice.GetCenter(cell);
            expected[i] = Oracle(cell, LocalFlowBase);
            indices[i] = local.Locate(points[i]);
            Check(Read(points[i]) == expected[i] && local.Sample(points[i]) == expected[i], "local complete position vs independent oracle");
        }
        var store = LocalFlowField.MeasureStorage([local]);
        var memory = new { StructuralBytes = dense?.RawBackingBytes ?? (profile == "prevailing" ? 0 : RawLocalBytes(store)),
            PrevailingBytes = source.RawBackingBytes, DenseBytes = dense?.RawBackingBytes,
            Storage = store, PointBytes = count * Unsafe.SizeOf<DomainPoint>(), AddressBytes = count * Unsafe.SizeOf<CellAddress>(),
            ContextBytes = count * Unsafe.SizeOf<LocalFlowIndex>(), OutputBytes = count * Unsafe.SizeOf<Vector3>() };
        ulong expectedBatch = FlowProof(expected);
        var work = profile is "local" or "compressed" or "empty" ? ObserveRouting(local, points) : null;
        MeasureApp(rows, "L01", "position", count, count, i => WindHash(Read(points[i])), i => WindHash(expected[i]), work, memory);
        MeasureApp(rows, "L01", "address", count, count, i => WindHash(ReadAddress(cells[i])), i => WindHash(expected[i]));
        MeasureApp(rows, "L02", "bulk-position", count, 12, _ => { ReadBulk(); return FlowProof(output); }, _ => expectedBatch);
        MeasureApp(rows, "L02", "bulk-address", count, 12, _ => { ReadAddresses(); return FlowProof(output); }, _ => expectedBatch);
        if (profile is "local" or "compressed" or "empty")
        {
            MeasureApp(rows, "L01", "established", count, count, i => WindHash(local.SampleIndex(indices[i])), i => WindHash(expected[i]));
            MeasureApp(rows, "L02", "bulk-established", count, 12,
                _ => { local.SampleIndices(indices, output); return FlowProof(output); }, _ => expectedBatch);
            var prepared = new LocalFlowIndex[count];
            MeasureApp(rows, "L02", "bulk-prepare-and-read", count, 12, _ =>
            {
                for (int i = 0; i < count; i++) prepared[i] = local.Locate(points[i]);
                local.SampleIndices(prepared, output);
                return FlowProof(output);
            }, _ => expectedBatch, memory: memory);
        }
        if (scene == "empty" && profile == "empty")
            MeasureApp(rows, "L04", "construct-empty", count, 64,
                _ => WindHash(new LocalFlowField(prevailing).Sample(points[0])), _ => WindHash(expected[0]), memory: memory);

        if (scene is "river" or "environment")
        {
            const int steps = 8;
            var moving = new DomainPoint[count];
            ulong exact = Replay(AtPoint);
            var oracleTrajectory = moving.ToArray();
            Check(Replay(Read) == exact && moving.AsSpan().SequenceEqual(oracleTrajectory), "complete exact composed tracer positions");
            MeasureApp(rows, "L03", "composed-tracers", count, 8, _ => Replay(Read), _ => exact, new { Steps = steps, Observations = count * steps });
            if (profile is "local" or "compressed")
            {
                ulong baselineProof = Replay(_ => LocalFlowBase);
                MeasureApp(rows, "L03", "prevailing-tracers", count, 8, _ => Replay(prevailing.Sample), _ => baselineProof,
                    new { Steps = steps, Observations = count * steps });
            }
            ulong Replay(Func<DomainPoint, Vector3> sample)
            {
                points.CopyTo(moving, 0);
                for (int step = 0; step < steps; step++)
                for (int i = 0; i < moving.Length; i++)
                    moving[i] = WindAdvection.Step(moving[i], sample(moving[i]), bounds, extent, .125);
                ulong result = 0;
                foreach (var position in moving) result = Mix(result, WindPointHash(position));
                return result;
            }
        }

        if (scene == "mixed" && profile is "local" or "compressed")
        {
            var newBase = new Vector3(9, -1, 3);
            var newView = local.WithPrevailing(prevailing.WithSource(FlowSource.Uniform(lattice, newBase, region)));
            var nextOutput = cells.Select(a => Oracle(a, newBase)).ToArray();
            for (int i = 0; i < points.Length; i++) Check(newView.Evaluate(points[i]) == nextOutput[i], "replacement value with absolute controls");
            MeasureLocalFlowReaders(rows, points, local, newView, expectedBatch, FlowProof(nextOutput));
        }

        Vector3 Read(DomainPoint p) => profile switch { "prevailing" => prevailing.Sample(p), "dense" => dense!.Sample(p), _ => local.Sample(p) };
        Vector3 ReadAddress(CellAddress a) => profile switch
        {
            "prevailing" => prevailing.SampleAtCenter(a), "dense" => dense!.SampleAtCenter(a), _ => local.SampleAtCenter(a)
        };
        void ReadBulk()
        {
            if (profile == "prevailing") source.SamplePositions(points, output);
            else if (dense is not null) dense.SamplePositions(points, output);
            else local.SamplePositions(points, output);
        }
        void ReadAddresses()
        {
            if (profile == "prevailing") source.SampleAddresses(cells, output);
            else if (dense is not null) dense.SampleAddresses(cells, output);
            else local.SampleAddresses(cells, output);
        }
        Vector3 Oracle(CellAddress cell, Vector3 basis)
        {
            foreach (var op in ordered)
            {
                int shift = cell.Depth - op.Address.Depth;
                if (cell.Root != op.Address.Root || shift < 0) continue;
                long scale = 1L << shift;
                if (cell.Local.X / scale != op.Address.Local.X || cell.Local.Y / scale != op.Address.Local.Y || cell.Local.Z / scale != op.Address.Local.Z)
                    continue;
                basis = op.Kind == FlowEditKind.SetAbsolute ? op.Value : new((float)((double)basis.X + op.Value.X),
                    (float)((double)basis.Y + op.Value.Y), (float)((double)basis.Z + op.Value.Z));
            }
            return basis;
        }
        Vector3 AtPoint(DomainPoint p) => Oracle(At((int)(p.X - bounds.Min.X), (int)((p.Y - bounds.Min.Y) * 2),
            (int)((p.Z - bounds.Min.Z) * .5), 6), LocalFlowBase);
        Vector3[] Bake()
        {
            var result = new Vector3[64 * 64 * 64];
            for (int z = 0; z < 64; z++)
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++) result[(z * 64 + y) * 64 + x] = Oracle(At(x, y, z, 6), LocalFlowBase);
            return result;
        }
    }

    private static void LocalFlowConstruction(List<AppMeasurement> rows, string scene, string profile, int count)
    {
        var lattice = new DomainLattice(30, 6, 5, 7);
        var region = new CellAddress(LocalFlowRoot, default, 0);
        int ownership = scene is "density" or "clustered" or "broad-build" ? 0 : 2;
        int limit = scene switch { "density" => 4, "broad-build" => 30, _ => 8 };
        var source = FlowSource.Uniform(lattice, LocalFlowBase, ownership == 0 ? region : null);
        var p = new FlowField(source, ownership, limit, limit);
        var empty = new LocalFlowField(p, FlowLayout(profile));
        var edits = new FlowEdit[count];
        for (int i = 0; i < edits.Length; i++)
        {
            int key = scene == "density" ? (i * 1601) & 4095 : i;
            int groupSize = scene == "replacement" ? 64 : 1;
            var root = ownership == 0 ? region.Root : new(-17L * (i / groupSize) - 1, i / groupSize & 127, -2);
            var address = new CellAddress(root, new(key & 15, (key >> 4) & 15, ownership == 0 ? (key >> 8) & 255 : 0),
                scene == "broad-build" ? ownership : limit);
            edits[i] = new(address, FlowEditKind.SetDelta, new(i % 17 + 1, i % 4, -3));
        }
        var point = lattice.GetCenter(edits[0].Address);
        Vector3 expected = LocalFlowBase + edits[0].Value;
        var denseData = scene == "density" ? Enumerable.Repeat(LocalFlowBase, 4096).ToArray() : [];
        if (denseData.Length != 0)
            foreach (var edit in edits)
                denseData[(int)((edit.Address.Local.Z * 16 + edit.Address.Local.Y) * 16 + edit.Address.Local.X)] = LocalFlowBase + edit.Value;
        var uninitialized = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        var field = profile == "dense" ? null : empty.Apply(edits);
        var dense = profile == "dense" ? FlowSource.Full(lattice, region, new(4, 4, 4), denseData) : null;
        long coldTicks = Stopwatch.GetTimestamp() - start;
        long coldAllocated = GC.GetAllocatedBytesForCurrentThread() - uninitialized;
        for (int i = 0; i < count; i++)
            Check((dense?.SampleAtCenter(edits[i].Address) ?? field!.SampleAtCenter(edits[i].Address)) == LocalFlowBase + edits[i].Value,
                "constructed operation matches authored value");
        var storage = field is null ? default : LocalFlowField.MeasureStorage([field]);
        int copies = count > 1024 ? 3 : count > 64 ? 8 : 32;
        var live = new object[copies];
        long liveStart = GC.GetTotalMemory(true);
        for (int i = 0; i < live.Length; i++)
            live[i] = profile == "dense" ? FlowSource.Full(lattice, region, new(4, 4, 4), denseData) : empty.Apply(edits);
        double managedLive = (GC.GetTotalMemory(true) - liveStart) / (double)copies;
        GC.KeepAlive(live);
        var memory = new { StructuralBytes = dense?.RawBackingBytes ?? RawLocalBytes(storage), ManagedLiveBytes = managedLive, Storage = storage,
            PrevailingBytes = source.RawBackingBytes, AuthoredBytes = count * Unsafe.SizeOf<FlowEdit>(), DenseInputBytes = denseData.Length * 12,
            ColdAllocatedBytes = coldAllocated, LiveProbeCopies = copies };
        ulong proof = WindHash(expected);
        rows.Add(new("L04", "first-build", count, 1, Hex(proof), [ToNs(coldTicks)], [coldAllocated], 0, 0, 0, [], null, memory));
        int repeats = count > 1024 ? 2 : count > 64 ? 4 : 16;
        MeasureApp(rows, "L04", "build-and-read", count, repeats, _ => WindHash(profile == "dense"
            ? FlowSource.Full(lattice, region, new(4, 4, 4), denseData).Sample(point)
            : empty.Apply(edits).Sample(point)), _ => proof, memory: memory);
        var sampleWork = field is null ? null : ObserveRouting(field, edits.Take(4096).Select(e => lattice.GetCenter(e.Address)));
        MeasureApp(rows, "L01", "authored-address", count, 4096, i => WindHash(dense?.SampleAtCenter(edits[i % count].Address)
            ?? field!.SampleAtCenter(edits[i % count].Address)), i => WindHash(LocalFlowBase + edits[i % count].Value), sampleWork);
        if (scene == "clustered")
        {
            var change = edits[0] with { Value = new(-8, 2, 1) };
            var diagnosed = field!.ApplyWithDiagnostics([change], out var work);
            Check(diagnosed.Sample(point) == LocalFlowBase + change.Value, "large owner edit");
            var diagnosticRuns = new List<object>(9);
            for (int i = 0; i < 11; i++)
            {
                diagnosed = field.ApplyWithDiagnostics([change], out work);
                if (i >= 2) diagnosticRuns.Add(FlowEditMetrics(work));
            }
            ulong replaced = Mix(WindHash(LocalFlowBase + change.Value), proof);
            MeasureApp(rows, "L05", "replace-in-large-owner", count, 12, _ =>
                Mix(WindHash(field.Apply([change]).Sample(point)), WindHash(field.Sample(point))), _ => replaced,
                FlowEditMetrics(work), new { DiagnosticRuns = diagnosticRuns });
        }
        if (scene != "replacement") return;

        var before = field!;
        var changed = edits[0] with { Value = new(-4, 3, -1) };
        var complete = edits.ToArray();
        complete[0] = changed;
        var owner = p.ResolveResidualOwner(changed.Address);
        var ownerEdits = new FlowEdit[Math.Min(64, count) + 1];
        ownerEdits[0] = new(owner, FlowEditKind.ClearSubtree);
        edits.AsSpan(0, ownerEdits.Length - 1).CopyTo(ownerEdits.AsSpan(1));
        ownerEdits[1] = changed;
        var next = before.SetDelta(changed.Address, changed.Value);
        var whole = empty.Apply(complete);
        var reset = before.Apply(ownerEdits);
        var historical = new LocalFlowField[9];
        historical[0] = before;
        for (int i = 1; i < historical.Length; i++)
            historical[i] = historical[i - 1].SetDelta(changed.Address, changed.Value with { Y = i });
        for (int i = 0; i < edits.Length; i++)
        {
            var value = LocalFlowBase + complete[i].Value;
            var sample = lattice.GetCenter(edits[i].Address);
            Check(next.Sample(sample) == value && whole.Sample(sample) == value && reset.Sample(sample) == value, "reconstruction parity");
        }
        for (int i = 0; i < historical.Length; i++)
            Check(historical[i].Sample(point) == LocalFlowBase + (i == 0 ? edits[0].Value : changed.Value with { Y = i }), "held replacement history");
        var other = edits[edits.Length / 2].Address;
        var otherPoint = lattice.GetCenter(other);
        var editMemory = new { Before = storage, Current = LocalFlowField.MeasureStorage([next]),
            FullHistory = LocalFlowField.MeasureStorage([before, whole]), OwnerHistory = LocalFlowField.MeasureStorage([before, reset]),
            PathHistory = LocalFlowField.MeasureStorage([before, next]), EightHeld = LocalFlowField.MeasureStorage(historical),
            ManagedLiveExtraFullCopy = RetainedExtra(false), ManagedLiveExtraEightPathEdits = RetainedExtra(true) };
        ulong pair = Mix(WindHash(next.Sample(point)), WindHash(next.Sample(otherPoint)));
        _ = before.ApplyWithDiagnostics([changed], out var pathWork);
        MeasureApp(rows, "L05", "rebuild-all", count, repeats, _ => ReadPair(empty.Apply(complete)), _ => pair, memory: editMemory);
        MeasureApp(rows, "L05", "rebuild-owner", count, 12, _ => ReadPair(before.Apply(ownerEdits)), _ => pair, memory: editMemory);
        MeasureApp(rows, "L05", "replace-path", count, 12, _ => ReadPair(before.SetDelta(changed.Address, changed.Value)), _ => pair,
            FlowEditMetrics(pathWork), editMemory);
        var insertion = new CellAddress(new(832811, -52, 9), default, ownership);
        var insertPoint = lattice.GetCenter(insertion);
        var inserted = before.SetAbsolute(insertion, Vector3.UnitY);
        MeasureApp(rows, "L05", "insert-owner", count, 12, _ => WindHash(before.SetAbsolute(insertion, Vector3.UnitY).Sample(insertPoint)),
            _ => WindHash(Vector3.UnitY));
        MeasureApp(rows, "L05", "remove-final", count, 12, _ => WindHash(inserted.RemoveOperation(insertion).Sample(insertPoint)), _ => WindHash(LocalFlowBase));
        MeasureApp(rows, "L05", "clear-owner", count, 12, _ => WindHash(before.ClearSubtree(owner).Sample(point)), _ => WindHash(LocalFlowBase));
        MeasureApp(rows, "L05", "edit-parent", count, 12, _ => WindHash(before.SetAbsolute(owner, Vector3.UnitY).Sample(point)),
            _ => WindHash(Vector3.UnitY + edits[0].Value));
        var revised = p.WithSource(FlowSource.Uniform(lattice, new(8, 0, 2)));
        MeasureApp(rows, "L05", "replace-prevailing", count, repeats, _ => WindHash(before.WithPrevailing(revised).Sample(point)),
            _ => WindHash(new Vector3(8, 0, 2) + edits[0].Value));
        ulong ReadPair(LocalFlowField view) => Mix(WindHash(view.Sample(point)), WindHash(view.Sample(otherPoint)));

        double RetainedExtra(bool path)
        {
            const int copies = 16;
            int generations = path ? 8 : 1;
            var snapshots = new LocalFlowField[copies * generations];
            long startBytes = GC.GetTotalMemory(true);
            for (int copy = 0; copy < copies; copy++)
            {
                var version = before;
                for (int edit = 0; edit < generations; edit++)
                {
                    version = path ? version.SetDelta(changed.Address, changed.Value with { Y = edit + 1 }) : empty.Apply(complete);
                    snapshots[copy * generations + edit] = version;
                }
            }
            long bytes = GC.GetTotalMemory(true) - startBytes;
            GC.KeepAlive(snapshots);
            return (double)bytes / copies;
        }
    }

    private static void MeasureLocalFlowReaders(List<AppMeasurement> rows, DomainPoint[] points, LocalFlowField held,
        LocalFlowField latest, ulong heldProof, ulong latestProof)
    {
        const int readers = 4, repeats = 64;
        double[] wall = new double[5], cpu = new double[5], allocated = new double[5];
        var proofs = new ulong[readers];
        var bytes = new long[readers];
        ulong expected = 0;
        for (int r = 0; r < repeats; r++) expected = Mix(Mix(expected, heldProof), latestProof);
        using var process = Process.GetCurrentProcess();
        for (int trial = -1; trial < wall.Length; trial++)
        {
            using var ready = new CountdownEvent(readers);
            using var go = new ManualResetEventSlim();
            var threads = new Thread[readers];
            for (int i = 0; i < readers; i++)
            {
                int slot = i;
                var oldView = held.WithSamplingDepth(6 + slot);
                var newView = latest.WithSamplingDepth(9 + slot);
                threads[i] = new Thread(() =>
                {
                    ready.Signal();
                    go.Wait();
                    var allocBefore = GC.GetAllocatedBytesForCurrentThread();
                    ulong combined = 0;
                    for (int r = 0; r < repeats; r++)
                    {
                        ulong oldHash = 0, newHash = 0;
                        foreach (var point in points)
                        {
                            oldHash = Mix(oldHash, WindHash(oldView.Evaluate(point)));
                            newHash = Mix(newHash, WindHash(newView.Evaluate(point)));
                        }
                        combined = Mix(Mix(combined, oldHash), newHash);
                    }
                    proofs[slot] = combined;
                    bytes[slot] = GC.GetAllocatedBytesForCurrentThread() - allocBefore;
                });
                threads[i].Start();
            }
            ready.Wait();
            var cpuStart = process.TotalProcessorTime;
            long start = Stopwatch.GetTimestamp();
            go.Set();
            foreach (var thread in threads) thread.Join();
            double elapsed = ToNs(Stopwatch.GetTimestamp() - start);
            Check(proofs.All(value => value == expected), "four independent readers of old and new local flow");
            if (trial < 0) continue;
            wall[trial] = elapsed;
            cpu[trial] = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
            allocated[trial] = bytes.Sum();
        }
        int observations = readers * repeats * 2 * points.Length;
        rows.Add(new("L03", "four-held-readers", points.Length, 1, Hex(expected), wall, allocated, 0, 0,
            observations * 1e9 / wall.Order().ElementAt(2), cpu, new { Readers = readers, Observations = observations },
            new { SharedStorage = LocalFlowField.MeasureStorage([held, latest]), PrevailingBytes = 24 }));
    }

    private static ulong FlowProof(ReadOnlySpan<Vector3> values)
    {
        ulong result = 0;
        foreach (var value in values) result = Mix(result, WindHash(value));
        return result;
    }

    private static long RawLocalBytes(LocalFlowStorage storage) => storage.PayloadBytes;
}
