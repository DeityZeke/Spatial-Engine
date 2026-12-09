using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private const long RootWidth = 4096;

    private void RootSpacing()
    {
        foreach (int gap in new[] { 1, 2, 3, 4, 5, 8, 16, 48, 256, 4096, 65536, 262144 })
        {
            long start = -RootWidth * gap;
            LabEdit[] edits = [Occupy(start, 0, 0), Occupy(start + RootWidth * (gap / 2) + 8, 3, 3), Occupy(1, 1, 1),
                new(LabEditKind.NonresidentBrick, new(start / 4, 1, 0)), Occupy(1, 5, 1)];
            var (snapshot, oracle) = RootFixture(edits);
            int operations = Math.Clamp(262144 / gap, 4, 4096);
            double length = -start + 4;
            var late = Ray(start - 1, 1.5, 1.5, length);
            var limited = Ray(start - 1, 5.5, 1.5, length);
            MeasureRootRay("late-hit", gap, operations, snapshot, oracle, late);
            MeasureRootRay("long-miss", gap, operations, snapshot, oracle, Ray(start - 1, 2.5, 2.5, length));
            MeasureRootRay("early-hit-long-ray", gap, 4096, snapshot, oracle, Ray(start - 1, .5, .5, length));
            MeasureRootRay("same-root-local", gap, 4096, snapshot, oracle, Ray(0, 1.5, 1.5, 3));
            var reverse = new VoxelRay(new(2, 5.5, 1.5), new(-1, 0, 0), length);
            MeasureRootRay("reverse-long-ray", gap, 4096, snapshot, oracle, reverse);
            MeasureRootRay("unavailable-closest", gap, operations, snapshot, oracle, limited);
            MeasureRootRay("unavailable-any", gap, operations, snapshot, oracle, limited, RayQuery.Any);
            var diagonal = late with { Direction = new DomainPoint(1, 0, 1 / (length * 16)) };
            MeasureRootRay("diagonal-control", gap, operations, snapshot, oracle, diagonal);
            Measure("bounded-after-unavailable", gap, 2048, _ => Hash(snapshot.Query(limited, RayQuery.Closest, budget: 13)),
                Trace(snapshot, limited, RayQuery.Closest, budget: 13));
            Measure("inspection-cap", gap, operations, _ => Hash(snapshot.Query(late, RayQuery.Closest, cap: 7)),
                Trace(snapshot, late, RayQuery.Closest, cap: 7));
        }
    }

    private void RootPopulations()
    {
        foreach (int roots in new[] { 16, 128, 1024, 8192 })
        foreach (string shape in new[] { "dense-row", "clustered", "off-axis" })
        {
            var edits = new List<LabEdit>(roots);
            for (int i = 0; i < roots - 1; i++)
            {
                (long x, long y, long z) = shape switch
                {
                    "dense-row" => (i, 0, 0),
                    "clustered" => ((i / 16) * 33L + i % 4, i / 4 % 4, 0),
                    _ => (i % 32 * 5L, 1 + i / 32 % 16, i / 512 * 2L)
                };
                edits.Add(Occupy(x * RootWidth, y * RootWidth + 2, z * RootWidth));
            }
            long last = (shape == "dense-row" ? roots - 1 : 18_000L) * RootWidth;
            edits.Add(Occupy(last, 0, 0));
            // Keep the off-axis row in the global slab, even when its hierarchy is rejected by the index.
            if (shape == "off-axis")
                edits[0] = Occupy(0, 0, 2);
            var inputs = edits.ToArray();
            long baseline = GC.GetTotalMemory(true);
            var (snapshot, oracle) = RootFixture(inputs);
            var memory = Memory(snapshot, baseline);
            RootBuild(shape + "-initial-build", roots, inputs, memory);
            int operations = shape == "dense-row" ? Math.Clamp(131072 / roots, 16, 4096) : 16;
            MeasureRootRay(shape + "-late", roots, operations, snapshot, oracle, Ray(-1, .5, .5, last + 2));
            MeasureRootRay(shape + "-early", roots, 256, snapshot, oracle,
                shape == "off-axis" ? Ray(-1, .5, 2.5, last + 2) : Ray(-1, 2.5, .5, last + 2));
            MeasureRootRay(shape + "-local", roots, 8192, snapshot, oracle, Ray(last - 1, .5, .5, 4));
        }

        foreach (int localBricks in new[] { 1, 16, 256 })
        {
            const long far = 48 * RootWidth;
            LabEdit[] edits = [.. Enumerable.Range(0, localBricks).Select(i => Occupy(4 * i, 2, 2)),
                Occupy(far, 0, 0), Occupy(0, 0, 1)];
            var (snapshot, oracle) = RootFixture(edits);
            MeasureRootRay("root-complexity-long", localBricks, 1024, snapshot, oracle, Ray(-1, .5, .5, far + 2));
            MeasureRootRay("root-complexity-cross", localBricks, 1024, snapshot, oracle, Ray(-1, 1.5, 1.5, far + 2));
            MeasureRootRay("root-complexity-local", localBricks, 4096, snapshot, oracle, Ray(-1, 1.5, 1.5, 1025));
        }
    }

    private void RootMembershipEdits()
    {
        foreach (int roots in new[] { 16, 256, 4096 })
        {
            const long far = 256 * RootWidth;
            LabEdit[] anchors = [.. Enumerable.Range(0, roots - 2).Select(i => Occupy((i % 64) * RootWidth, (2L + i / 64) * RootWidth, 0)),
                Occupy(0, 0, 0), Occupy(far, 1, 1)];
            VoxelRay[] rays = [Ray(-1, 1.5, 1.5, far + 4), Ray(-1, 2.5, .5, far + 4),
                Ray(-1, .5, .5, 6), Ray(-1, 1.5, 1.5, far + 4)];
            var stable = new EditFixture(anchors, [new(LabEditKind.Clear, new(1, 0, 0))], [Occupy(1, 0, 0)], rays);
            stable = stable with { Initial = [.. anchors, .. stable.Restore] };
            MeasureEdits(stable, roots, 0, 8, 16, "stable-root-edit", studyDirections: true);

            var single = MakeFixture([Occupy(-RootWidth, 1, 1)]);
            MeasureEdits(single, roots, 0, 8, 16, "single-membership", studyDirections: true);
            GridPoint unavailable = new(-RootWidth / 4, 0, 0);
            var missing = new LabEdit(LabEditKind.NonresidentBrick, unavailable);
            var availability = new EditFixture([.. anchors, missing], [new(LabEditKind.EmptyBrick, unavailable)], [missing], rays);
            MeasureEdits(availability, roots, 0, 8, 16, "nonresident-membership", studyDirections: true);
            foreach (int queries in new[] { 1, 16, 128 })
                MeasureEdits(single, roots, queries, 0, 16, $"membership-mixed-{queries}");

            foreach (bool scattered in new[] { false, true })
            {
                var added = Enumerable.Range(0, 16).Select(i => Occupy(-(i + 1) * RootWidth,
                    scattered ? i * 31 * RootWidth : 2, 0)).ToArray();
                MeasureEdits(MakeFixture(added), roots, 0, 8, 16, scattered ? "scattered-membership" : "nearby-membership", studyDirections: true);
            }

            EditFixture MakeFixture(LabEdit[] added) => new([.. anchors, .. added],
                added.Select(e => e with { Kind = LabEditKind.Clear }).ToArray(), added, rays);
        }
        var last = new EditFixture([Occupy(0, 0, 0)], [new(LabEditKind.Clear, default)], [Occupy(0, 0, 0)],
            [Ray(-1, .5, .5, 6), Ray(-1, 1.5, .5, 6), Ray(-1, .5, .5, 1), Ray(-1, .5, .5, 12)]);
        MeasureEdits(last, 1, 0, 8, 16, "first-last-root", studyDirections: true);
    }

    private (ComparedSnapshot Snapshot, LabReference Oracle) RootFixture(LabEdit[] edits)
    {
        var world = World();
        var oracle = new LabReference();
        Apply(world, edits);
        oracle.Apply(edits);
        return (world.Publish(), oracle);
    }

    private void MeasureRootRay(string name, int axis, int operations, ComparedSnapshot snapshot, LabReference oracle, VoxelRay ray,
        RayQuery mode = RayQuery.Closest)
    {
        CheckRay(oracle.Query(ray, mode), snapshot.Query(ray, mode), mode, name);
        Measure(name, axis, operations, _ => Hash(snapshot.Query(ray, mode)), Trace(snapshot, ray, mode));
    }

    private void RootBuild(string name, int count, LabEdit[] inputs, object memory)
    {
        var ns = new double[Samples];
        var bytes = new double[Samples];
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            var world = World();
            Apply(world, inputs);
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var published = world.Publish();
            long elapsed = Stopwatch.GetTimestamp() - start;
            long traffic = GC.GetAllocatedBytesForCurrentThread() - allocated;
            Check(published.Tree!.Memory.Roots == count, name);
            if (sample >= 0)
            {
                ns[sample] = ToNs(elapsed);
                bytes[sample] = traffic;
            }
        }

        var replay = World();
        var trace = new TreePublicationTrace();
        Apply(replay, inputs);
        replay.TracePublication(trace);
        replay.Publish();
        var diagnostics = new { RootIndexNs = ToNs(trace.RootIndexTicks), trace.RootIndexAllocatedBytes,
            trace.RootIndexNodesBuilt, trace.RootMembershipChanges, LocalUpdateNs = ToNs(trace.LocalUpdateTicks),
            DirectoryCopyNs = ToNs(trace.DirectoryCopyTicks), DirectoryReplaceNs = ToNs(trace.RootReplaceTicks) };
        _results.Add(new Result(name, count, 1, Hex((ulong)count), ns, bytes, new { Construction = diagnostics }, memory));
    }
}
