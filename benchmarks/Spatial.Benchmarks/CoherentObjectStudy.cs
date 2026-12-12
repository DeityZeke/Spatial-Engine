using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureCoherent(List<AppMeasurement> rows, int pageSize, int size, string scene)
    {
        var authored = AssociationItems(size, "objects");
        var writer = new CoherentObjectWriter(size, pageSize);
        var handles = new ObjectHandle[size];
        long setupAllocated = GC.GetAllocatedBytesForCurrentThread();
        long setupStart = Stopwatch.GetTimestamp();
        for (int i = 0; i < size; i++)
            handles[i] = writer.Create(i, authored[i]);
        var setupTrace = new ObjectPublishTrace();
        writer.Publish(setupTrace);
        double setupNs = ToNs(Stopwatch.GetTimestamp() - setupStart);
        setupAllocated = GC.GetAllocatedBytesForCurrentThread() - setupAllocated;
        if (scene is "concurrent" or "sustained")
        {
            MeasureCoherentConcurrent(rows, writer, handles, authored, sustained: scene == "sustained");
            return;
        }
        if (scene == "prepared")
        {
            MeasurePrepared(rows, writer, handles, authored);
            return;
        }

        var center = new GridPoint(-8, 0, 0);
        var box = WorkloadGeometry.Around(center, 96);
        var scratch = new ObjectQueryScratch();
        var output = new List<int>();
        var changed = (WorkloadItem[])authored.Clone();
        var key = handles[0];
        var same = authored[0] with { Center = authored[0].Center with { X = authored[0].Center.X ^ 1 } };
        var across = authored[0] with { Center = new(72, 13, 3) };
        var baseline = new ObjectBackingAccount();
        writer.Acquire().Account(baseline);
        var setupMemory = new { baseline.Associations, baseline.Payload, baseline.Spatial, baseline.Total, SetupNs = setupNs,
            SetupAllocation = setupAllocated, SetupPublish = PublishPhases(setupTrace), PageSize = pageSize, writer.LastWork };

        MeasureApp(rows, "A04", "idle-acquire-publish", size, 4096, _ =>
        {
            var previous = writer.Acquire();
            Check(ReferenceEquals(writer.Publish(), previous), "idle identity");
            return (ulong)previous.Count;
        }, _ => (ulong)size, memory: setupMemory);
        foreach (int history in new[] { 0, 2, 8, 32 })
            Retained(history);
        foreach (int percent in new[] { 1, 10, 50, 100 })
            Batch(percent);

        void Retained(int depth)
        {
            WorkloadItem[] targets = [same, authored[0], across, authored[0]];
            ulong[] expected = targets.Select(target =>
            {
                changed[0] = target;
                return CoherentOracle(changed, center, box, 8);
            }).ToArray();
            var held = new CoherentObjectView?[depth];
            var oldItems = new WorkloadItem[depth];
            long sequence = 0;
            var trace = new ObjectPublishTrace();
            MoveAndRead(0, trace);
            var sameWork = writer.LastWork;
            MoveAndRead(1, trace);
            MoveAndRead(2, trace);
            var crossWork = writer.LastWork;
            MoveAndRead(3, trace);
            for (int i = 0; i < depth; i++)
                Check(MoveAndRead(i, null) == expected[i & 3], "history probe");
            var account = new ObjectBackingAccount();
            var current = writer.Acquire();
            current.Account(account);
            long total = account.Total, assoc = account.Associations, payload = account.Payload, spatial = account.Spatial;
            foreach (var view in held) view?.Account(account);
            var memory = new { Current = total, AdditionalHistory = account.Total - total, HistoryAssociation = account.Associations - assoc,
                HistoryPayload = account.Payload - payload, HistorySpatial = account.Spatial - spatial, Depth = depth, PageSize = pageSize };
            MeasureApp(rows, "A04", $"publish-mixed-history-{depth}", size, 32, i => MoveAndRead(i, null), i => expected[i & 3],
                new { SameBin = sameWork, AcrossBin = crossWork, FourPublications = PublishPhases(trace) }, memory);

            ulong MoveAndRead(int i, ObjectPublishTrace? phases)
            {
                var previous = writer.Acquire();
                if (depth > 0)
                {
                    int slot = (int)(sequence++ % depth);
                    previous.TryGet(key, out var old);
                    held[slot] = previous;
                    oldItems[slot] = old;
                }
                writer.Move(key, targets[i & 3]);
                var view = writer.Publish(phases);
                var result = CoherentRead(view, key, center, box, 8, scratch, output);
                if (depth > 0)
                {
                    int oldest = (int)(sequence % depth);
                    if (held[oldest] is { } prior)
                        Check(prior.TryGet(key, out var item) && item == oldItems[oldest], "held payload");
                }
                return result;
            }
        }

        void Batch(int percent)
        {
            int count = Math.Max(1, size * percent / 100);
            int[] ids = Enumerable.Range(0, count).Select(i => (int)((long)i * size / count)).ToArray();
            var targets = ids.Select(id => authored[id] with { Center = AssociationTarget(authored[id].Center, "cross-terminal") }).ToArray();
            var trace = new ObjectPublishTrace();
            Publish(0, trace);
            var copyWork = writer.LastWork;
            Publish(1, trace);
            MeasureApp(rows, "A04", $"publish-batch-{percent}pct", size, count > 2000 ? 4 : 16,
                i => Publish(i, null), i => MixPoint((ulong)size, (i & 1) == 0 ? targets[^1].Center : authored[ids[^1]].Center),
                new { Changed = count, Copy = copyWork, TwoPublications = PublishPhases(trace) }, setupMemory);

            ulong Publish(int iteration, ObjectPublishTrace? phases)
            {
                bool outbound = (iteration & 1) == 0;
                for (int i = 0; i < ids.Length; i++)
                    writer.Move(handles[ids[i]], outbound ? targets[i] : authored[ids[i]]);
                var view = writer.Publish(phases);
                Check(view.TryGet(handles[ids[^1]], out var item), "published last batch item");
                return MixPoint((ulong)view.Count, item.Center);
            }
        }
    }

    private static object PublishPhases(ObjectPublishTrace phase) => new
    {
        ClassifyNs = ToNs(phase.ClassificationTicks), AssociationsNs = ToNs(phase.AssociationTicks),
        PayloadNs = ToNs(phase.PayloadTicks), PresenceNs = ToNs(phase.PresenceTicks), SwapNs = ToNs(phase.SwapTicks)
    };

    private static ulong CoherentRead(CoherentObjectView view, ObjectHandle key, GridPoint center, GridBounds box, int k,
        ObjectQueryScratch scratch, List<int> output)
    {
        ItemQueryWork work = default;
        output.Clear();
        view.Range(box, output, scratch, ref work);
        ulong hash = HashItems(output);
        output.Clear();
        view.Nearest(center, k, output, scratch, ref work);
        hash = Mix(hash, HashItems(output));
        output.Clear();
        view.Overlaps(key, output, scratch, ref work);
        Check(view.TryGet(key, out var item), "active object handle");
        return MixPoint(Mix(hash, HashItems(output)), item.Center);
    }

    private static ulong CoherentOracle(WorkloadItem[] model, GridPoint center, GridBounds box, int k)
    {
        var ids = Enumerable.Range(0, model.Length);
        ulong range = HashItems(ids.Where(id => WorkloadGeometry.Intersects(box, model[id].Bounds)));
        ulong near = HashItems(ids.OrderBy(id => WorkloadGeometry.Distance(center, model[id].Center)).ThenBy(id => id).Take(k));
        ulong pairs = HashItems(ids.Where(id => id != 0 && WorkloadGeometry.Intersects(model[0].Bounds, model[id].Bounds)));
        return MixPoint(Mix(Mix(range, near), pairs), model[0].Center);
    }

    private static void MeasurePrepared(List<AppMeasurement> rows, CoherentObjectWriter writer, ObjectHandle[] handles, WorkloadItem[] items)
    {
        var id = handles[0];
        var prior = writer.Acquire();
        var origin = items[0].Center;
        var bin = AssociationQueries.Bin(origin);
        var same = items[0] with { Center = origin with { X = origin.X ^ 1 } };
        writer.Move(id, same);
        var shifted = writer.Publish();
        writer.Move(id, items[0] with { Center = origin with { X = origin.X + 32 } });
        var crossed = writer.Publish();
        var prepared = new PreparedObjectBin(bin);
        var list = Enumerable.Range(0, items.Length).Where(i => AssociationQueries.Bin(items[i].Center) == bin).ToArray();
        var box = PublishedItemBins.TickBounds(TreeCoordinates.Box(bin, 1));
        var output = new List<int>();
        var scratch = new ObjectQueryScratch();
        ulong expected = HashItems(list);
        var states = new[] { prior, shifted, crossed, prior };
        var payloadExpected = states.Select((view, step) =>
        {
            var members = step == 2 ? list.Where(member => member != 0).ToArray() : list;
            ulong hash = HashItems(members);
            foreach (int member in members)
                hash = MixPoint(hash, member == 0 && step == 1 ? same.Center : items[member].Center);
            return hash;
        }).ToArray();
        MeasureApp(rows, "A04", "prepare-cold", items.Length, 64, _ =>
        {
            var cold = new PreparedObjectBin(bin);
            cold.Refresh(prior);
            return PositionHash(cold);
        }, _ => payloadExpected[0]);
        prepared.Refresh(prior);
        MeasureApp(rows, "A04", "prepared-reuse", items.Length, 64, _ =>
        {
            prepared.Refresh(prior);
            return PositionHash(prepared);
        }, _ => payloadExpected[0], memory: new { PreparedBytes = prepared.BackingBytes, Occupants = prepared.IDs.Length });
        MeasureApp(rows, "A04", "prepared-refresh-and-process", items.Length, 64, i =>
        {
            prepared.Refresh(states[i & 3]);
            return PositionHash(prepared);
        }, i => payloadExpected[i & 3]);
        MeasureApp(rows, "A04", "direct-bin-ids-and-position", items.Length, 64, i =>
        {
            var view = states[i & 3];
            output.Clear();
            ItemQueryWork work = default;
            view.Range(box, output, scratch, ref work, points: true);
            ulong hash = HashItems(output);
            foreach (int member in output)
                hash = MixPoint(hash, view.Payload.Entry(member).Item.Center);
            return hash;
        }, i => payloadExpected[i & 3], new { InitialIds = expected });

        MeasureApp(rows, "A04", "direct-terminal-rank-and-position", items.Length, 64, i =>
        {
            var view = states[i & 3];
            var members = view.Members(bin);
            ulong hash = 14695981039346656037UL;
            for (int j = 0; j < members.Count; j++) hash = Mix(hash, (ulong)members[j]);
            for (int j = 0; j < members.Count; j++) hash = MixPoint(hash, view.Payload.Entry(members[j]).Item.Center);
            return hash;
        }, i => payloadExpected[i & 3]);

        static ulong PositionHash(PreparedObjectBin prepared)
        {
            ulong hash = 14695981039346656037UL;
            foreach (int member in prepared.IDs) hash = Mix(hash, (ulong)member);
            foreach (var point in prepared.Positions) hash = MixPoint(hash, point);
            return hash;
        }
    }
}
