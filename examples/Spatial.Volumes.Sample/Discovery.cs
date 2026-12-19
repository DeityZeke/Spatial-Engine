using System.Diagnostics;
using System.Globalization;
using Spatial.Objects;
using Spatial.Volumes;

// This file also builds directly against the historical EF.4A library.
internal sealed class Discovery(StreamWriter output)
{
    private readonly Stopwatch elapsed = Stopwatch.StartNew();
    private static long sink;

    public void Measure(string fixture, int count, string operation, int repetitions, Func<long> run,
        int links = 0, int degree = 0, int channels = 0, int copies = 0, long backing = 0, long retained = 0,
        int history = 0, bool cold = false, Func<long>? reset = null)
    {
        if (!cold)
        {
            int warm = Math.Clamp(repetitions / 8, 2, 10000);
            for (int i = 0; i < warm; i++)
            {
                sink ^= run();
                if (reset != null) sink ^= reset();
            }
        }
        int gc = GC.CollectionCount(0);
        long answer = 0, ticks = 0, bytesTotal = 0;
        int batch = reset == null ? repetitions : 1;
        for (int i = 0; i < repetitions; i += batch)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            for (int j = 0; j < batch; j++) answer += run();
            ticks += Stopwatch.GetTimestamp() - start;
            bytesTotal += GC.GetAllocatedBytesForCurrentThread() - allocated;
            if (reset != null) sink ^= reset();
        }
        double ns = ticks * (1e9 / Stopwatch.Frequency) / repetitions;
        double bytes = bytesTotal / (double)repetitions;
        sink ^= answer;
        output.WriteLine(FormattableString.Invariant(
            $"{fixture},{count},{links},{degree},{channels},{operation},{history},{repetitions},{ns:F2},{bytes:F2},{GC.CollectionCount(0)-gc},{copies},{backing},{retained},{answer}"));
        using var process = Process.GetCurrentProcess();
        if (elapsed.Elapsed.TotalSeconds > 120 || process.PeakWorkingSet64 > 1L << 30)
            throw new InvalidOperationException("Worker exceeded limit.");
    }

    public void Run(bool historical, bool rehearsal = false)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        output.WriteLine("fixture,volumes,links,degree,channels,operation,history,repeats,ns,allocatedBytes,gen0,copiedRecords,logicalBytes,extraHistoryBytes,checksum");
        foreach (int n in rehearsal ? new[] { 16, 100, 1000 } : new[] { 1, 16, 100, 1000, 10000, 100000 })
        {
            const string tag = "boxes";
            static Box Cell(int i) => new(4L * i, -2, -1, 4L * i + 2, 2, 1);
            VolumeView Build()
            {
                VolumeRegistry registry = new();
                for (int i = 0; i < n; i++) registry.Register(1, Cell(i));
                return registry.Publish();
            }

            int builds = Math.Clamp(50000 / n, 3, 1000);
            if (n == 1)
            {
                Measure(tag, n, "firstBuild", 1, () => Build().Revision, cold: true);
                // Let ordinary tiering settle before comparing the early, small fixtures.
                using var discard = new StreamWriter(Stream.Null);
                for (int i = 0; i < 3; i++)
                {
                    new Discovery(discard).Run(historical, true);
                    Thread.Sleep(150);
                }
            }
            Measure(tag, n, "registerPublish", builds, () => Build().Revision, copies: n);
            var view = Build();
            var ids = new VolumeId[1];
            // Half the probes hit. The second half lie in the gaps between known cells.
            var probes = Enumerable.Range(0, 256).Select(i =>
            {
                long x = 4L * ((i * 7919) % n) + 2 * (i % 2);
                return new Box(x, 0, 0, x + 1, 1, 1);
            }).ToArray();
            int calls = Math.Clamp(6000000 / n, 256, 100000);
            int cursor = 0;
            long Scan()
            {
                var q = probes[cursor++ & 255];
                return view.Query(q, ids) == 0 ? 0 : ids[0].Value;
            }
            Measure(tag, n, "query", calls, Scan);
            if (historical) continue;

            ObjectView Objects()
            {
                ObjectIndex index = new();
                for (int i = 0; i < n; i++) index.Set(i + 1, Cell(i));
                return index.Publish();
            }
            var objects = Objects();
            var matches = new long[1];
            long ObjectScan()
            {
                var q = probes[cursor++ & 255];
                return objects.Query(q, matches) == 0 ? 0 : matches[0];
            }

            // Optional overlay for this fixture only. The caller knows cell alignment and maximum width.
            Dictionary<long, VolumeId> Prepare()
            {
                var cells = new Dictionary<long, VolumeId>(n);
                foreach (var v in view.Volumes) cells.Add(v.Bounds.X >> 2, v.Id);
                return cells;
            }
            var lookup = Prepare();
            static long Probe(Dictionary<long, VolumeId> cells, Box q) =>
                (q.X & 3) < 2 ? cells[q.X >> 2].Value : 0;
            foreach (var q in probes)
            {
                long expected = Probe(lookup, q);
                if ((view.Query(q, ids) == 0 ? 0 : ids[0].Value) != expected ||
                    (objects.Query(q, matches) == 0 ? 0 : matches[0]) != expected)
                    throw new InvalidDataException("Discovery control mismatch");
            }
            Measure(tag, n, "objectBuild", builds, () => Objects().Revision, copies: n);
            Measure(tag, n, "objects", calls, ObjectScan);
            Measure(tag, n, "prepare", builds, () => Prepare().Count);
            Measure(tag, n, "cell", 100000, () => Probe(lookup, probes[cursor++ & 255]));
            foreach (int volume in new[] { 1, 16, 256 })
            {
                int batches = Math.Clamp(calls / volume, 8, Math.Max(8, builds));
                long Batch(bool useCells)
                {
                    var cells = useCells ? Prepare() : null;
                    long sum = 0;
                    for (int i = 0; i < volume; i++)
                        sum += cells == null ? Scan() : Probe(cells, probes[cursor++ & 255]);
                    return sum;
                }
                cursor = 0;
                Measure(tag, n, "scanBatch" + volume, batches, () => Batch(false));
                cursor = 0;
                Measure(tag, n, "cellBatch" + volume, batches, () => Batch(true));
            }
        }
    }
}
