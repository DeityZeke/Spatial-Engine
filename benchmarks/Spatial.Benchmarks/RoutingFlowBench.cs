using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Flow;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static LocalFlowLayout FlowLayout(string profile) => profile == "compressed" ? LocalFlowLayout.Compressed : LocalFlowLayout.Explicit;

    private static object ObserveRouting(LocalFlowField field, IEnumerable<DomainPoint> points)
    {
        long nodes = 0, prefixes = 0, misses = 0, levels = 0, logical = 0, operations = 0, branches = 0, links = 0,
            ownerProbes = 0, reads = 0, bucketEntries = 0, count = 0;
        int maxBucket = 0;
        foreach (var p in points)
        {
            var w = field.InspectTraversal(p).Work;
            count++;
            nodes += w.PhysicalNodes;
            prefixes += w.PrefixHits + w.PrefixMisses;
            misses += w.PrefixMisses;
            levels += w.SkippedLevels;
            logical += w.LogicalLevels;
            operations += w.AuthoredOperations;
            branches += w.BranchNodes;
            links += w.ChildLinks;
            ownerProbes += w.OwnerProbes;
            reads += w.SampleReadsPrevailing ? 1 : 0;
            bucketEntries += w.BucketEntries;
            maxBucket = Math.Max(maxBucket, w.BucketEntries);
        }
        return new { Samples = count, PhysicalNodes = nodes, PrefixTests = prefixes, PrefixMatches = prefixes - misses, PrefixMisses = misses,
            SkippedLevels = levels, LogicalLevels = logical, Operations = operations, Branches = branches, ChildLinks = links,
            OwnerProbes = ownerProbes, PrevailingSamples = reads, BucketEntries = bucketEntries, MaxBucketEntries = maxBucket };
    }

    private static object FlowEditMetrics(LocalFlowEditWork work) => new
    {
        work.InspectedNodes, work.PrefixComparisons, work.Splits, work.Recompressions, work.ValidationNodes, work.ValidationOperations,
        work.TouchedBuckets, work.ReplacedBucketEntries, work.DirectoryAllocatedBytes,
        work.HierarchyAllocatedBytes, HierarchyNs = ToNs(work.HierarchyTicks), InstrumentedEditNs = ToNs(work.TotalTicks),
        ValidationNs = ToNs(work.ValidationTicks), DirectoryNs = ToNs(work.DirectoryTicks),
        ValidationFraction = work.TotalTicks == 0 ? 0 : work.ValidationTicks / (double)work.TotalTicks
    };

    private static void MeasureRoutingFlow(List<AppMeasurement> rows, string profile, int count, string scene)
    {
        if (scene.StartsWith("encoding-", StringComparison.Ordinal))
        {
            MeasureRouteEncoding(rows, count, int.Parse(scene.AsSpan(9)));
            return;
        }
        if (scene == "split-edits") { MeasureRouteEdits(rows, profile, count); return; }

        int depth = int.Parse(scene.AsSpan(5));
        var lattice = new DomainLattice(30, 6, 5, 7);
        var p = new FlowField(FlowSource.Uniform(lattice, LocalFlowBase), 0, 30, 30);
        var empty = new LocalFlowField(p, FlowLayout(profile));
        long mask = (1L << depth) - 1;
        var address = new CellAddress(LocalFlowRoot, new(mask & 0x1A4E38B1, mask & 0x02135781, mask & 0x11A7D0B1), depth);
        var value = new Vector3(-3, 1, 0);
        long allocated = GC.GetAllocatedBytesForCurrentThread(), tick = Stopwatch.GetTimestamp();
        var field = empty.SetDelta(address, value);
        double firstNs = ToNs(Stopwatch.GetTimestamp() - tick);
        long firstBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        var hit = lattice.GetCenter(address);
        var storage = LocalFlowField.MeasureStorage([field]);
        var copies = new LocalFlowField[64];
        long before = GC.GetTotalMemory(true);
        for (int i = 0; i < copies.Length; i++) copies[i] = empty.SetDelta(address, value);
        double live = (GC.GetTotalMemory(true) - before) / (double)copies.Length;
        GC.KeepAlive(copies);
        ulong proof = WindHash(LocalFlowBase + value);
        var memory = new { StructuralBytes = storage.PayloadBytes, ManagedLiveBytes = live, PrevailingBytes = 12, Storage = storage,
            AuthoredBytes = Unsafe.SizeOf<FlowEdit>(), DenseInputBytes = 0, ColdAllocatedBytes = firstBytes, LiveProbeCopies = copies.Length };
        rows.Add(new("T02", "first-build", 1, 1, Hex(proof), [firstNs], [firstBytes], 0, 0, 0, [], null, memory));
        MeasureApp(rows, "T02", "build-singleton", 1, 32, _ => WindHash(empty.SetDelta(address, value).Sample(hit)), _ => proof, memory: memory);

        Sample("hit", hit, LocalFlowBase + value);
        if (depth > 0)
        {
            Sample("early-miss", lattice.GetCenter(address with { Local = address.Local with { X = address.Local.X ^ (1L << (depth - 1)) } }), LocalFlowBase);
            Sample("late-miss", lattice.GetCenter(address with { Local = address.Local with { Z = address.Local.Z ^ 1L } }), LocalFlowBase);
        }
        void Sample(string name, DomainPoint position, Vector3 expected)
        {
            ulong expectedHash = WindHash(expected);
            var input = Enumerable.Repeat(position, count).ToArray();
            var output = new Vector3[count];
            var work = ObserveRouting(field, [position]);
            MeasureApp(rows, "T01", name, count, count, _ => WindHash(field.Sample(position)), _ => expectedHash, work, memory);
            ulong sum = FlowProof(Enumerable.Repeat(expected, count).ToArray());
            MeasureApp(rows, "T01", "bulk-" + name, count, 12, _ =>
            {
                field.SamplePositions(input, output);
                return FlowProof(output);
            }, _ => sum, work);
        }
    }

    private static void MeasureRouteEdits(List<AppMeasurement> rows, string profile, int count)
    {
        var lattice = new DomainLattice(30, 6, 5, 7);
        var p = new FlowField(FlowSource.Uniform(lattice, LocalFlowBase), 0, 30, 30);
        var empty = new LocalFlowField(p, FlowLayout(profile));
        var target = new CellAddress(LocalFlowRoot, new(1022801, 883108, 97779001), 30);
        var early = target with { Local = target.Local with { X = target.Local.X ^ (1L << 29) } };
        var late = target with { Local = target.Local with { Y = target.Local.Y ^ 1L } };
        var inner = new CellAddress(target.Root, new(target.Local.X >> 19, target.Local.Y >> 19, target.Local.Z >> 19), 11);
        var outsider = late with { Root = new(-800201, 79, -10091) };
        var a = lattice.GetCenter(target);
        var b = lattice.GetCenter(early);
        var c = lattice.GetCenter(late);
        var d = lattice.GetCenter(outsider);
        var initial = empty.SetDelta(target, Vector3.UnitX);
        var parent = initial.SetDelta(inner, Vector3.UnitY);
        var branch = initial.SetAbsolute(late, Vector3.Zero);
        var leaf = LocalFlowBase + Vector3.UnitX;
        Edit("replace-destination", initial, new(target, FlowEditKind.SetAbsolute, Vector3.UnitZ), a, Vector3.UnitZ, leaf);
        Edit("ancestor-insertion", initial, new(inner, FlowEditKind.SetDelta, Vector3.UnitY), a, leaf + Vector3.UnitY, leaf);
        Edit("descendant-insertion", empty.SetDelta(inner, Vector3.UnitY), new(target, FlowEditKind.SetDelta, Vector3.UnitX),
            a, leaf + Vector3.UnitY, LocalFlowBase + Vector3.UnitY);
        Edit("early-divergent-insertion", initial, new(early, FlowEditKind.SetAbsolute, Vector3.UnitY), b, Vector3.UnitY, LocalFlowBase);
        Edit("late-divergent-insertion", initial, new(late, FlowEditKind.SetAbsolute, Vector3.Zero), c, Vector3.Zero, LocalFlowBase);
        Edit("separate-owner", initial, new(outsider, FlowEditKind.SetAbsolute, Vector3.UnitY), d, Vector3.UnitY, LocalFlowBase);
        Edit("remove-intermediate", parent, new(inner, FlowEditKind.RemoveOperation), a, leaf, leaf + Vector3.UnitY);
        Edit("remove-final", initial, new(target, FlowEditKind.RemoveOperation), a, LocalFlowBase, leaf);
        Edit("clear-compressed-interior", initial, new(inner, FlowEditKind.ClearSubtree), a, LocalFlowBase, leaf);
        Edit("branch-to-singleton", branch, new(late, FlowEditKind.RemoveOperation), c, LocalFlowBase, Vector3.Zero);
        Edit("no-op-replace", initial, new(target, FlowEditKind.SetDelta, Vector3.UnitX), a, leaf, leaf);
        Edit("no-op-clear", initial, new(late, FlowEditKind.ClearSubtree), a, leaf, leaf);

        FlowEdit[] changes = [new(late, FlowEditKind.SetAbsolute, Vector3.Zero), new(late, FlowEditKind.RemoveOperation),
            new(inner, FlowEditKind.SetDelta, Vector3.UnitY), new(inner, FlowEditKind.RemoveOperation)];
        var versions = new LocalFlowField[9];
        versions[0] = initial;
        for (int i = 1; i < versions.Length; i++)
        {
            versions[i] = versions[i - 1].Apply([changes[(i - 1) % changes.Length]]);
            Check(versions[i].Sample(a) == (i % 4 == 3 ? leaf + Vector3.UnitY : leaf), "held split history at destination");
            Check(versions[i].Sample(c) == (i % 4 == 1 ? Vector3.Zero : i % 4 == 3 ? LocalFlowBase + Vector3.UnitY : LocalFlowBase),
                "held split history at sibling");
        }
        var held = LocalFlowField.MeasureStorage(versions);
        var liveChains = new LocalFlowField[32 * 8];
        long liveBefore = GC.GetTotalMemory(true);
        for (int i = 0; i < liveChains.Length; i++)
        {
            int slot = i & 7;
            liveChains[i] = (slot == 0 ? initial : liveChains[i - 1]).Apply([changes[slot % changes.Length]]);
        }
        double liveExtra = (GC.GetTotalMemory(true) - liveBefore) / 32d;
        GC.KeepAlive(liveChains);
        ulong proof = versions.Aggregate(0UL, (hash, v) => Mix(hash, Mix(WindHash(v.Sample(a)), WindHash(v.Sample(c)))));
        MeasureApp(rows, "T03", "eight-held-split-replay", 8, 12, _ =>
        {
            var view = initial;
            ulong hash = Mix(0, Mix(WindHash(view.Sample(a)), WindHash(view.Sample(c))));
            for (int v = 0; v < 8; v++)
            {
                view = view.Apply([changes[v % changes.Length]]);
                hash = Mix(hash, Mix(WindHash(view.Sample(a)), WindHash(view.Sample(c))));
            }
            return hash;
        }, _ => proof, memory: new { StructuralBytes = held.PayloadBytes, ManagedLiveBytes = liveExtra, Before = LocalFlowField.MeasureStorage([initial]), Held = held });

        void Edit(string label, LocalFlowField before, FlowEdit edit, DomainPoint probe, Vector3 afterValue, Vector3 priorValue)
        {
            var after = before.ApplyWithDiagnostics([edit], out _);
            Check(after.Sample(probe) == afterValue && before.Sample(probe) == priorValue, "split and old view parity");
            int probes = 24;
            var observations = new List<object>(probes);
            for (int i = 0; i < probes; i++)
            {
                _ = before.ApplyWithDiagnostics([edit], out var work);
                observations.Add(FlowEditMetrics(work));
            }
            var current = LocalFlowField.MeasureStorage([after]);
            var earlier = LocalFlowField.MeasureStorage([before]);
            var retained = LocalFlowField.MeasureStorage([before, after]);
            var memory = new { StructuralBytes = current.PayloadBytes, Current = current, Before = earlier, Retained = retained,
                SharedPayload = current.PayloadBytes + earlier.PayloadBytes - retained.PayloadBytes };
            ulong proof = Mix(WindHash(afterValue), WindHash(priorValue));
            MeasureApp(rows, "T03", label, 1, count, _ => Mix(WindHash(before.Apply([edit]).Sample(probe)), WindHash(before.Sample(probe))),
                _ => proof, observations[0], memory: new { memory.StructuralBytes, memory.Current, memory.Before, memory.Retained,
                    memory.SharedPayload, DiagnosticRuns = observations });
        }
    }

    private static void MeasureRouteEncoding(List<AppMeasurement> rows, int count, int depth)
    {
        uint mask = (1u << depth) - 1;
        uint x = 0x18DE5F11 & mask, y = 0x3076C122 & mask, z = 0x2911A72C & mask;
        var code = Pack(x, y, z, depth);
        var points = new (uint X, uint Y, uint Z)[count];
        var codes = new UInt128[count];
        for (int i = 0; i < count; i++)
        {
            uint flip = (i & 1) == 0 ? 0 : 1u << (i % depth);
            points[i] = (x ^ flip, y, z);
            codes[i] = Pack(points[i].X, points[i].Y, points[i].Z, depth);
        }
        var memory = new { AxisRecordBytes = Unsafe.SizeOf<(uint, uint, uint, byte)>(), Packed128Bytes = Unsafe.SizeOf<UInt128>(),
            Packed32BytesAtDepth8 = sizeof(uint), LengthBytes = sizeof(byte), PackedBits = 3 * depth };
        MeasureApp(rows, "T04", "axis-match", count, count, i =>
        {
            var p = points[i];
            return (((p.X ^ x) | (p.Y ^ y) | (p.Z ^ z)) & mask) == 0 ? 1UL : 0UL;
        }, Exact, memory: memory);
        MeasureApp(rows, "T04", "prepared-packed-match", count, count, i => codes[i] == code ? 1UL : 0UL, Exact, memory: memory);
        MeasureApp(rows, "T04", "encode-and-packed-match", count, count, i => Pack(points[i].X, points[i].Y, points[i].Z, depth) == code ? 1UL : 0UL,
            Exact, memory: memory);
        if (depth <= 10)
        {
            var shortCodes = codes.Select(c => (uint)c).ToArray();
            uint shortCode = (uint)code;
            MeasureApp(rows, "T04", "prepared-packed32-match", count, count, i => shortCodes[i] == shortCode ? 1UL : 0UL, Exact, memory: memory);
        }
        static ulong Exact(int i) => (i & 1) == 0 ? 1u : 0u;
        static UInt128 Pack(uint x, uint y, uint z, int length)
        {
            UInt128 code = 0;
            for (int i = length - 1; i >= 0; i--)
                code = (code << 3) | (((x >> i) & 1) | (((y >> i) & 1) << 1) | (((z >> i) & 1) << 2));
            return code;
        }
    }
}
