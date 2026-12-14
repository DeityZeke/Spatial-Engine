using System.Diagnostics;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using SpatialLab;
using static StorageFixture;

internal static partial class StorageWorker
{
    // Measured graphs never own a fixture, verification buffer, storage walk or log.
    private static readonly Process Host = Process.GetCurrentProcess();
    private readonly record struct Sample(SandboxWindowsTiming.MemorySample GC, long Private, long WorkingSet, long PeakWorkingSet);
    private sealed class Measurements
    {
        public Sample Baseline, Frozen, Dropped;
        public Sample? Current;
        public long ConstructionBytes, ManagedAtStage, ManagedAtPublish, PeakWorkingSet, PrivateAtPublish;
        public int? StagingSlots;
        public Backing Storage;
        public Composition Shape;
        public History? Retention;
    }

    private sealed class History
    {
        public Sample Baseline, Held, Released, Dropped;
        public Backing All, Latest, AfterRelease;
        public readonly Change[] Changes = new Change[8];
        public int Checks;
    }

    private record struct Backing(long Directory, long UsedEntryBytes, long RootReferences, long Payload,
        long BranchBytes, long TerminalBytes, int Pages, int Planes, int SparseArrays, int UniformSentinels,
        long SparseBytes, int Records)
    {
        public long Tracked => Directory + Payload;
    }

    private struct Composition
    {
        public int Locations, Empty, Uniform, Sparse, Dense;
        public long Cells, RepresentedBricks, FullBricks, MixedBricks, EmptyBricks, PointChecks, Faces;
        public string Checksum;
    }

    private static Sample Collect()
    {
        Host.Refresh();
        long priv = Host.PrivateMemorySize64, working = Host.WorkingSet64, peak = Host.PeakWorkingSet64;
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
        return new(SandboxWindowsTiming.Memory(), priv, working, peak);
    }

    private static object Memory(string profile, StorageFixture f)
    {
        Require(profile is "compact" or "fixed" or "adaptive", "memory profile");
        bool history = profile != "adaptive" && f.Name is "r819200" or "terrain";
        // Warm all probe and validation paths, including the reflection-only staging probe.
        Measure(profile, Parse("r8192") with { Locations = 256 }, profile != "adaptive");
        return Measure(profile, f, history);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Measurements Measure(string profile, StorageFixture input, bool history)
    {
        var m = new Measurements();
        m.Baseline = Collect();
        ReaderScope(profile, input, m);
        m.Dropped = Collect();
        if (history)
        {
            var h = m.Retention = new();
            h.Baseline = Collect();
            HistoryScope(profile, input, h);
            h.Dropped = Collect();
        }
        return m;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ReaderScope(string profile, StorageFixture f, Measurements m)
    {
        object reader = BuildReader(profile, f, m);
        m.Frozen = Collect();
        m.Storage = Account([reader]);
        m.Shape = Verify(reader, f);
        Require(m.Shape.Locations == m.Storage.Records, "resident directory");
        GC.KeepAlive(reader);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static object BuildReader(string profile, StorageFixture f, Measurements m)
    {
        long start = GC.GetAllocatedBytesForCurrentThread();
        object owner = profile == "adaptive" ? new FrozenChunks(f) : BuildWriter(profile, f, m);
        m.ConstructionBytes = GC.GetAllocatedBytesForCurrentThread() - start;
        m.ManagedAtPublish = GC.GetTotalMemory(false);
        Host.Refresh();
        m.PrivateAtPublish = Host.PrivateMemorySize64;
        m.PeakWorkingSet = Host.PeakWorkingSet64;
        if (owner is FrozenChunks) return owner;
        m.StagingSlots = Capacity(owner);
        m.Current = Collect();
        return Acquire(owner);
    }

    // Probe a private capacity only here, without adding measurement accessors to Spatial.Core.
    private static int Capacity(object writer)
    {
        if (writer is SandboxChunks chunks) return chunks.StagingCapacity;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var grid = typeof(OccupancyWorld).GetField("_writer", flags)!.GetValue(writer);
        var pending = typeof(HierarchicalBrickGrid).GetField("_dirty", flags)!.GetValue(grid);
        return ((Dictionary<GridPoint, Dictionary<GridPoint, BrickEntry>>)pending!).Capacity;
    }

    private static object BuildWriter(string profile, StorageFixture input, Measurements? m)
    {
        object writer = profile == "compact" ? new OccupancyWorld(new(4, 4, 4, 4)) : new SandboxChunks(true);
        Span<ulong> words = stackalloc ulong[64];
        for (int i = 0; i < input.Locations; i++)
        {
            input.Fill(i, words);
            var k = input.Key(i);
            for (int j = 0; j < 64; j++)
                for (ulong bits = words[j]; bits != 0; bits &= bits - 1)
                    Stage(writer, Cell(k, j * 64 + BitOperations.TrailingZeroCount(bits)), true);
        }
        if (m != null) m.ManagedAtStage = GC.GetTotalMemory(false);
        Publish(writer);
        return writer;
    }

    private static void Stage(object writer, GridPoint p, bool on)
    {
        if (writer is OccupancyWorld core) core.StageCell(p, on);
        else ((SandboxChunks)writer).Set(p, on ? PointOccupancy.Occupied : PointOccupancy.Empty);
    }

    private static void Publish(object writer)
    {
        if (writer is OccupancyWorld core) core.Publish();
        else ((SandboxChunks)writer).Publish();
    }

    private static object Acquire(object writer) => writer is OccupancyWorld core ? core.Acquire().Backing :
        ((SandboxChunks)writer).Acquire();

    private static PointOccupancy Point(object reader, GridPoint cell) => reader switch
    {
        TreeSnapshot tree => tree.GetCell(cell),
        SandboxChunks.Directory d => SandboxChunks.Point(d.Find(SandboxChunks.Key(cell)), cell),
        FrozenChunks frozen => frozen.Point(cell) ? PointOccupancy.Occupied : PointOccupancy.Empty,
        _ => throw new InvalidOperationException()
    };

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void HistoryScope(string profile, StorageFixture f, History h)
    {
        var writer = BuildWriter(profile, f, null);
        Retain(writer, f, h);
        h.Released = Collect();
        h.AfterRelease = Account([Acquire(writer)]);
        Require(h.Latest == h.AfterRelease, "released slots");
        GC.KeepAlive(writer);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Retain(object writer, StorageFixture f, History h)
    {
        var views = new object[9];
        var cells = new GridPoint[8];
        var lattice = new DomainLattice(4, 4, 4, 4);
        views[0] = Acquire(writer);
        bool add = f.Name != "terrain";
        for (int gen = 0; gen < 8; gen++)
        {
            for (int i = 0; i < 8; i++)
            {
                var p = cells[i] = f.Change(8 * gen + i);
                Require(Point(views[gen], p) == (add ? PointOccupancy.Empty : PointOccupancy.Occupied), "history initial cell");
                Stage(writer, p, add);
            }
            Publish(writer);
            var view = views[gen + 1] = Acquire(writer);
            if (writer is SandboxChunks chunks)
                h.Changes[gen] = Copied(new((SandboxChunks.Directory)view, lattice, SandboxExpanded.Bounds(1000)),
                    new SandboxChunkWork(chunks.ChangedChunks, chunks.CopiedEntries), cells);
            else h.Changes[gen] = Copied(new SandboxRead(new OccupancyView(view)), ((TreeSnapshot)view).Publication, cells);
            Require(h.Changes[gen].Payloads == 8, "changed units");
        }
        for (int gen = 0; gen <= 8; gen++)
            for (int i = 0; i < 64; i++)
            {
                bool occupied = (i < 8 * gen) == add;
                Require(Point(views[gen], f.Change(i)) == (occupied ? PointOccupancy.Occupied : PointOccupancy.Empty), "history parity");
                h.Checks++;
            }
        h.Held = Collect();
        h.Latest = Account([views[8]]);
        h.All = Account(views);
        GC.KeepAlive(writer);
    }

    private static Backing Account(object[] readers)
    {
        var a = new SnapshotAccounting();
        if (readers[0] is TreeSnapshot first)
        {
            foreach (TreeSnapshot t in readers) t.Account(a);
            return new(a.DirectoryReservedBytes + a.DirectoryTableBytes, a.DirectoryLiveBytes, a.DirectoryTableBytes,
                a.NodeBytes + a.TerminalBytes, a.NodeBytes, a.TerminalBytes, a.Pages, 0, 0, 0, 0, first.Memory.Roots);
        }
        long root = 0, bytes = 0, sparse = 0;
        int planes = 0, arrays = 0, uniform = 0, records = 0;
        var visited = new HashSet<object>(ReferenceEqualityComparer.Instance);
        foreach (var reader in readers)
        {
            if (reader is SandboxChunks.Directory d)
            {
                Require(!d.LegacyHash, "mixed storage partitions");
                root += a.Array(d.Buckets);
                foreach (var table in d.Buckets)
                {
                    if (table == null || !visited.Add(table)) continue;
                    a.Directory(table);
                    foreach (var chunk in table.Values)
                    {
                        if (!visited.Add(chunk)) continue;
                        Require(chunk.Unknown == null, "known coverage");
                        bytes += 512;
                        planes++;
                    }
                }
                records = d.Buckets.Sum(b => b?.Count ?? 0);
            }
            else
            {
                var frozen = (FrozenChunks)reader;
                root += a.Array(frozen.Buckets);
                foreach (var table in frozen.Buckets)
                {
                    if (table == null) continue;
                    records += table.Count;
                    a.Directory(table);
                    foreach (var data in table.Values)
                    {
                        if (data.Length == 0) uniform++;
                        else if (data is ushort[] indices) { sparse += indices.Length * 2; arrays++; }
                        else { bytes += 512; planes++; }
                    }
                }
            }
        }
        return new(a.DirectoryReservedBytes + root, a.DirectoryLiveBytes, root, bytes + sparse, 0, 0, 0, planes, arrays, uniform, sparse, records);
    }

    private static Composition Verify(object reader, StorageFixture f)
    {
        var shape = new Composition();
        var expected = new ulong[64];
        var actual = new ulong[64];
        var buffer = new GridPoint[4096];
        var bricks = new int[64];
        var random = new Random(SandboxExpanded.SeedId);
        ulong hash = 14695981039346656037UL;
        var core = reader is TreeSnapshot tree ? new OccupancyView(tree) : default;
        for (int i = 0; i < f.Locations; i++)
        {
            GridPoint key = f.Key(i);
            f.Fill(i, expected);
            Array.Clear(actual);
            int count = 0;
            if (reader is FrozenChunks frozen) count = FrozenChunks.Copy(frozen.Find(key), actual);
            else
            {
                var min = Cell(key, 0);
                if (reader is SandboxChunks.Directory d)
                {
                    for (int oct = 0; oct < 8; oct++)
                    {
                        GridPoint origin = new(min.X + (oct & 1) * 8, min.Y + (oct & 2) * 4, min.Z + (oct & 4) * 2);
                        var output = SandboxChunks.Copy(d, origin, buffer.AsSpan(count));
                        Require(output.IsExact, "dictionary coverage");
                        count += output.Written;
                    }
                    Require((d.Find(key)?.Count ?? 0) == count, "chunk count");
                }
                else
                {
                    var output = core.CopyOccupied(core.Lattice.ResolveFinest(min, 0), buffer);
                    Require(output.IsExact, "Compact coverage");
                    count = output.Written;
                }
                for (int j = 0; j < count; j++)
                {
                    Require(SandboxChunks.Key(buffer[j]) == key, "enumerated outside chunk");
                    Set(actual, Local(buffer[j]));
                }
            }
            Require(actual.AsSpan().SequenceEqual(expected) && count == Count(expected), "exact set");
            if (f.Density != 0) Require(count == f.Density, "density target");
            for (int sample = 0; sample < 3; sample++)
            {
                int j = sample == 0 ? 0 : sample == 1 ? 4095 : random.Next(4096);
                bool occupied = (expected[j >> 6] & (1UL << (j & 63))) != 0;
                Require(Point(reader, Cell(key, j)) == (occupied ? PointOccupancy.Occupied : PointOccupancy.Empty), "point parity");
                shape.PointChecks++;
            }
            Mix((ulong)key.X); Mix((ulong)key.Y); Mix((ulong)key.Z);
            if (count == 0) shape.Empty++;
            else if (count == 4096) shape.Uniform++;
            else if (count <= FrozenChunks.SparseLimit) shape.Sparse++;
            else shape.Dense++;
            shape.Cells += count;
            if (count > 0) shape.Locations++;
            Array.Clear(bricks);
            for (int w = 0; w < 64; w++)
            {
                Mix(actual[w]);
                for (ulong bits = actual[w]; bits != 0; bits &= bits - 1)
                {
                    int j = w * 64 + BitOperations.TrailingZeroCount(bits);
                    bricks[(j >> 2 & 3) + 4 * (j >> 6 & 3) + 16 * (j >> 10)]++;
                    if (f.Name == "terrain")
                    {
                        var p = Cell(key, j);
                        foreach (var n in SandboxWorld.Faces)
                            if (!Terrain((int)(p.X + n.X), (int)(p.Y + n.Y), (int)(p.Z + n.Z))) shape.Faces++;
                    }
                }
            }
            foreach (int n in bricks)
            {
                if (n == 0) shape.EmptyBricks++;
                else if (n == 64) shape.FullBricks++;
                else shape.MixedBricks++;
            }
        }
        shape.RepresentedBricks = shape.FullBricks + shape.MixedBricks;
        if (f.Name[0] == 'r') Require(shape.Cells == 133L * (f.Locations / 4), "remote population");
        if (reader is TreeSnapshot t) Require(t.Memory.OccupiedVoxels == shape.Cells && t.Memory.AvailabilityBytes == 0, "tree count");
        shape.Checksum = hash.ToString("X16");
        return shape;
        void Mix(ulong word) => hash = unchecked((hash ^ word) * 1099511628211UL);
    }
}
