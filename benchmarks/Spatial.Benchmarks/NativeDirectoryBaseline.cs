using System.Diagnostics;
using System.Text.Json;

namespace SpatialLab;

internal sealed partial class Campaign
{
    public static void RunNativeDirectoryBaseline(int roots)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(roots, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(roots, 65_536);
        var lattice = new DomainLattice(7, 7, 7, 7);
        var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, maskSummaries: true, backing: UniformBacking.PackedTerminals,
            directPoints: true);
        var cell = new GridPoint(61, 61, 61);
        for (int i = 0; i < roots; i++)
            writer.SetRegion(lattice.ResolveFinest(new(i * 128L, 0, 0), 0), CoverageKind.Full);
        var initial = writer.Publish();
        for (int i = 0; i < 4; i++)
        {
            writer.SetCell(cell, (i & 1) != 0);
            writer.Publish();
        }
        var phase = new UniformResolveTrace();
        var history = new UniformSnapshot[8];
        const int operations = 32;
        long staged = 0, wall = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();
        writer.Trace = phase;
        for (int i = 0; i < operations; i++)
        {
            history[i % history.Length] = writer.Published;
            long start = Stopwatch.GetTimestamp();
            bool solid = (i & 1) != 0;
            writer.SetCell(cell, solid);
            long staging = Stopwatch.GetTimestamp();
            var next = writer.Publish();
            wall += Stopwatch.GetTimestamp() - start;
            staged += staging - start;
            Check(next.GetCell(cell) == (solid ? PointOccupancy.Occupied : PointOccupancy.Empty), "native baseline local state");
        }
        writer.Trace = null;
        long allocation = GC.GetAllocatedBytesForCurrentThread() - before;
        var published = writer.Published;
        Check(published.OccupiedCells == initial.OccupiedCells, "native baseline restores coverage");
        var storage = new UniformAccounting();
        published.Account(storage);
        long live = storage.AccountedBytes, directory = storage.DirectoryBytes;
        foreach (var view in history) view.Account(storage);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Roots = published.RootCount, Operations = operations, AllocatedBytes = allocation / operations, StageNs = ToNs(staged) / operations,
            CycleNs = ToNs(wall) / operations, ResolveInclusiveNs = ToNs(phase.ResolveTicks) / operations,
            TerminalNs = ToNs(phase.TerminalTicks) / operations, CondenseNs = ToNs(phase.CondenseTicks) / operations,
            SummaryNs = ToNs(phase.SummaryTicks) / operations, BackingReconstructNs = ToNs(phase.ReconstructTicks) / operations,
            DirectoryInclusiveNs = ToNs(phase.DirectoryTicks) / operations, CopyNs = ToNs(phase.DirectoryCopyTicks) / operations,
            ReplaceNs = ToNs(phase.RootReplaceTicks) / operations, SnapshotReductionNs = ToNs(phase.SnapshotReductionTicks) / operations,
            SnapshotConstructionNs = ToNs(phase.SnapshotConstructionTicks - phase.SnapshotReductionTicks) / operations,
            ReplacedRoots = published.Publication.RootsChanged, EntriesCopied = published.Publication.DirectoryEntriesCopied,
            phase.DirectoryRootsInspected, Capacity = published.FlatCapacity, CurrentBytes = live, DirectoryBytes = directory,
            AdditionalHistoryBytes = storage.AccountedBytes - live, HistoryDirectoryBytes = storage.DirectoryBytes - directory,
            LastStages = writer.LastBatch
        }, new JsonSerializerOptions { IncludeFields = true }));
    }
}
