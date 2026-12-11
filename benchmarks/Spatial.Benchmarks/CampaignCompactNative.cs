using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class CampaignUniformBatch
{
    private void NativeDensity()
    {
        foreach (int depth in new[] { 3, 7 })
        foreach (var basis in new[] { CoverageKind.Empty, CoverageKind.Full, CoverageKind.Unavailable })
        foreach (int mixed in new[] { 0, 1, 2, 4, 8 })
        {
            var lattice = Lattice(depth);
            int span = 1 << (depth - 1);
            var edits = new List<Edit> { At(lattice, default, 0, basis) };
            var probes = new (GridPoint Cell, PointOccupancy Expected)[16];
            const ulong word = 0xA55A_A55A_A55A_A55AUL;
            for (int rank = 0; rank < 8; rank++)
            {
                int key = rank * 5 & 7;
                var min = new GridPoint((key & 1) * span, (key >> 1 & 1) * span, (key >> 2) * span);
                var next = new GridPoint(min.X + 1, min.Y, min.Z);
                if (rank < mixed)
                {
                    edits.Add(At(lattice, min, depth - 2, CoverageKind.Full) with { Brick = word });
                    if (basis == CoverageKind.Unavailable)
                        edits.Add(At(lattice, min with { Z = min.Z + 1 }, depth, CoverageKind.Unavailable));
                    probes[rank * 2] = (min, PointOccupancy.Empty);
                    probes[rank * 2 + 1] = (next, PointOccupancy.Occupied);
                }
                else
                {
                    var kind = (CoverageKind)(rank % 3);
                    edits.Add(At(lattice, min, 1, kind));
                    var occupancy = kind switch
                    {
                        CoverageKind.Empty => PointOccupancy.Empty,
                        CoverageKind.Full => PointOccupancy.Occupied,
                        _ => PointOccupancy.Nonresident
                    };
                    probes[rank * 2] = (min, occupancy);
                    probes[rank * 2 + 1] = (next, occupancy);
                }
            }
            var fixture = new Fixture("native-density", mixed, lattice, edits.ToArray(), [], [], []);
            var addresses = probes.Select(p => lattice.ResolveFinest(p.Cell, depth)).ToArray();
            long before = GC.GetTotalMemory(true);
            var writer = new Writer(fixture, _writer);
            long start = Stopwatch.GetTimestamp();
            writer.Apply(fixture.Initial);
            var snapshot = writer.Publish().Native!;
            double construction = Ns(Stopwatch.GetTimestamp() - start);
            long live = GC.GetTotalMemory(true) - before;
            for (int i = 0; i < probes.Length; i++)
            {
                var expected = probes[i].Expected switch
                {
                    PointOccupancy.Empty => new RegionResult(RegionOccupancy.Empty, QueryStop.Complete),
                    PointOccupancy.Occupied => new RegionResult(RegionOccupancy.Full, QueryStop.Complete),
                    _ => new RegionResult(RegionOccupancy.Unresolved, QueryStop.Nonresident)
                };
                if (snapshot.GetCell(probes[i].Cell) != probes[i].Expected || snapshot.Classify(addresses[i]) != expected)
                    throw new InvalidOperationException($"Density oracle mismatch at {depth}/{basis}/{mixed}/{i}.");
            }
            var memory = new UniformAccounting();
            snapshot.Account(memory);
            int[] order = [8, 3, 14, 5, 2, 11, 0, 13, 6, 15, 4, 9, 12, 1, 10, 7];
            var shuffled = order.Select(i => probes[i]).ToArray();
            foreach (var (mode, classify, points) in new[]
            {
                ("point", false, probes), ("point-shuffled", false, shuffled), ("region", true, probes)
            })
            {
                const int operations = 8192;
                var times = new double[Samples];
                var bytes = new double[Samples];
                ulong hash = 0;
                for (int sample = -Warmups; sample < Samples; sample++)
                {
                    long allocated = GC.GetAllocatedBytesForCurrentThread();
                    start = Stopwatch.GetTimestamp();
                    hash = Seed;
                    if (classify)
                    {
                        for (int i = 0; i < operations; i++)
                        {
                            var result = snapshot.Classify(addresses[i & 15]);
                            hash = Mix(hash, (ulong)result.Occupancy | ((ulong)result.Stop << 8));
                        }
                    }
                    else
                    {
                        for (int i = 0; i < operations; i++)
                            hash = Mix(hash, (ulong)snapshot.GetCell(points[i & 15].Cell));
                    }
                    long elapsed = Stopwatch.GetTimestamp() - start;
                    if (sample >= 0)
                    {
                        times[sample] = Ns(elapsed) / operations;
                        bytes[sample] = (GC.GetAllocatedBytesForCurrentThread() - allocated) / (double)operations;
                    }
                }
                _results.Add(new
                {
                    Case = $"density-L{depth}-{basis}-{mode}", Axis = mixed,
                    Operations = operations, Checksum = hash.ToString("X16"), NsPerOp = times, AllocatedBytesPerOp = bytes,
                    Work = new { ConstructionNs = construction },
                    Memory = new
                    {
                        BackingBytes = memory.AccountedBytes, memory.DirectoryBytes, memory.Descriptors, memory.Terminals,
                        memory.Branches, memory.CompactBranches, memory.BranchSummaryBytes, memory.MixedReferences,
                        memory.PackedTerminalGroups, memory.PackedTerminals, memory.PackedWordBytes, memory.ArrayHeaders,
                        memory.NonemptyBases, memory.Overrides, ManagedLiveBytes = live
                    }
                });
            }
            GC.KeepAlive(writer);
        }
    }
}
