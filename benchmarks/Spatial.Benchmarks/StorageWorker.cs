using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;
using static SandboxWorld;

internal static partial class StorageWorker
{
    internal static void Run(string[] args)
    {
        if (args is not ["sandbox.1b-m", var job, var profile, var input, var rep, var output])
            throw new ArgumentException("Expected job, profile, input, round and output.");
        var settings = new
        {
            Job = job,
            Profile = profile,
            Input = input,
            Round = int.Parse(rep),
            Seed = SandboxExpanded.SeedId,
            Args = args[..^1],
            RuntimeInformation.FrameworkDescription,
            RuntimeInformation.OSDescription,
            Environment.ProcessorCount,
            Environment.ProcessId,
            GCSettings.IsServerGC,
            Latency = GCSettings.LatencyMode.ToString(),
            HeapLimit = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
            Tiered = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ?? "default",
            Pgo = Environment.GetEnvironmentVariable("DOTNET_TieredPGO") ?? "default",
            Timer = SandboxWindowsTiming.ReadTimer(),
            Stopwatch.Frequency,
            Hash = profile == "legacy" ? "low-byte" : "Hash256",
            Partitions = 256
        };
        object results = job switch
        {
            "edit" => Edits(profile, int.Parse(input)),
            "memory" => Memory(profile, StorageFixture.Parse(input)),
            _ => throw new ArgumentException(nameof(job))
        };
        File.WriteAllText(output, JsonSerializer.Serialize(new { Settings = settings, Results = results },
            new JsonSerializerOptions { IncludeFields = true }));
    }

    private static void Require(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
    }

    private record struct Change(int Buckets, int Entries, long DirectoryBytes, int Payloads, long PayloadBytes);

    private static Change Copied(SandboxRead read, object publication, GridPoint[] changes)
    {
        if (read.Chunks is { } chunks)
        {
            var report = (SandboxChunkWork)publication;
            int buckets = changes.Select(p => chunks.Index(SandboxChunks.Key(p))).Distinct().Count();
            return new(buckets, report.CopiedEntries, 2048L + report.CopiedEntries * 40L, report.ChangedChunks, 512L * report.ChangedChunks);
        }
        var t = (TreePublication)publication;
        var d = t.Directory;
        return new(d.PartitionsChanged, d.EntriesCopied, d.EntrySlotBytesCopied + 8L * d.ReferencesCopied,
            t.Incremental.PagesWritten, t.Incremental.PageBytesWritten);
    }

    private static object Distribution(SandboxRead view)
    {
        int[] sizes = new int[256];
        long reserved;
        if (view.Chunks is { } d)
        {
            for (int i = 0; i < sizes.Length; i++) sizes[i] = d.Buckets[i]?.Count ?? 0;
            reserved = 2048L + d.Buckets.Sum(t => (long)(t?.Capacity ?? 0)) * 44;
        }
        else
        {
            var tree = (TreeSnapshot)view.Core.Backing;
            foreach (var entry in tree.PartitionedSiblings!.Entries())
                sizes[RootPartitioning.Index(entry.Key, RootDirectoryMode.Hash256)]++;
            var a = new SnapshotAccounting();
            tree.Account(a);
            reserved = a.DirectoryReservedBytes + a.DirectoryTableBytes;
            Require(tree.DirectoryOccupancy().Largest == sizes.Max(), "Compact distribution");
        }
        var sorted = sizes.Order().ToArray();
        return new
        {
            Entries = sizes.Sum(),
            Nonempty = sizes.Count(n => n > 0),
            Mean = sizes.Average(),
            Median = (sorted[127] + sorted[128]) / 2.0,
            Maximum = sorted[^1],
            Sizes = sizes,
            DirectoryBytes = reserved
        };
    }

    private readonly record struct Pass(int Index, string Operation, double BatchUs, long Allocated);
    private static object Edits(string profile, int population)
    {
        Require(profile is "compact" or "legacy" or "mixed", "edit profile");
        var seed = SandboxExpanded.Generate(true, population);
        var world = new SandboxWorld(1000, profile == "compact" ? "compact" : "published", seed, profile == "legacy");
        Require(world.Read.Chunks?.LegacyHash == (profile == "compact" ? null : profile == "legacy"), "hash");
        var before = Distribution(world.Read);
        var traces = new (string Name, GridPoint[] Cells)[] {
            ("interior",[LocalEdit]),("seam",[RenderSeamEdit]),
            ("group",Enumerable.Range(0,8).Select(i=>new GridPoint(i,2,11)).ToArray()) };
        const int operations = 4096, warm = 8, measured = 7;
        var passes = new List<Pass>();
        for (int index = -warm; index < measured; index++)
            foreach (var (name, cells) in traces)
            {
                var edits = new SandboxBlockEdit[cells.Length];
                long bytes = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                int changed = 0;
                for (int i = 0; i < operations; i++)
                {
                    for (int j = 0; j < cells.Length; j++) edits[j] = new(cells[j], (i & 1) == 0);
                    changed += world.Edit(edits).Changed;
                    world.ClearDirty();
                }
                double elapsed = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
                Require(changed == operations * cells.Length, "changed edits");
                passes.Add(new(index, name, elapsed, allocated));
            }
        var after = Distribution(world.Read);
        var work = new Dictionary<string, Change>();
        var stageAndPublishBytes = new Dictionary<string, long>();
        var distributed = SandboxExpanded.Remote(population).TakeLast(8).Select(p => Add(p, new(6, 6, 6))).ToArray();
        foreach (var (name, cells) in traces.Append(("distributed", distributed)))
        {
            var old = world.Read;
            long startBytes = GC.GetAllocatedBytesForCurrentThread();
            foreach (var p in cells) world.Stage(p, true);
            world.Publish();
            stageAndPublishBytes[name] = GC.GetAllocatedBytesForCurrentThread() - startBytes;
            foreach (var p in cells) Require(old.GetCell(p) == PointOccupancy.Empty &&
                world.Read.GetCell(p) == PointOccupancy.Occupied, "isolated publication");
            work[name] = Copied(world.Read, world.Publication, cells);
            foreach (var p in cells) world.Stage(p, false);
            world.Publish();
        }
        foreach (var p in seed) Require(world.Read.GetCell(p) == PointOccupancy.Occupied, "seed parity");
        return new { Before = before, After = after, Work = work, StageAndPublishBytes = stageAndPublishBytes, Passes = passes, Operations = operations, Occupied = seed.Length, world.Read.Revision };
    }
}
