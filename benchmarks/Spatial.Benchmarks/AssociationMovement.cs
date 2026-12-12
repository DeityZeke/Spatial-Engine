namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureAssociations(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        if (profile.StartsWith("cow", StringComparison.Ordinal))
        {
            MeasureCoherent(rows, profile == "cow-full" ? size : int.Parse(profile.AsSpan(3)), size, scene);
            return;
        }

        var items = AssociationItems(size, scene == "matrix" ? "objects" : scene);
        if (scene == "matrix")
        {
            // A mover, a source companion, a target companion, and an independent singleton.
            items[0] = new(new(-24, 0, 0), 2);
            items[1] = items[0];
            items[2] = new(new(-16, 0, 0), 2);
            items[3] = new(new(-80, 0, 0), 2);
        }
        var authored = (WorkloadItem[])items.Clone();
        var index = ItemIndex(profile, items);
        long setup = System.Diagnostics.Stopwatch.GetTimestamp();
        BuildIndex(index, size);
        double setupNs = ToNs(System.Diagnostics.Stopwatch.GetTimestamp() - setup);
        var lab = new ItemWorkload(items, index);
        var original = index as PublishedItemBins;
        var compact = index as AssociationItemIndex;
        var memory = new
        {
            StructuralBytes = index.BackingBytes(), AssociationBytes = compact?.AssociationBytes(), ExactPayloadBytes = 24 + 32L * size,
            SetupNs = setupNs
        };

        if (scene == "matrix")
        {
            Probe("no-effective-change", [0], "noop", 0);
            Probe("same-bin", [0], "same", 0);
            Probe("existing-to-existing", [0], "adjacent", 0);
            Probe("first-arrival", [0], "cross-terminal", 0);
            Probe("last-departure", [3], "join", 0);
            Probe("cross-terminal", [3], "cross-terminal", 0);
            Probe("cross-parent", [3], "cross-parent", 0);
            Probe("cross-root", [3], "cross-root", 0);
            Probe("group-canceled", Enumerable.Range(0, Math.Min(size, 16)).ToArray(), "cancel", 0);
        }

        int[] fractions = scene == "matrix" ? [0, 1, 10, 50, 100] : [1, 10];
        foreach (int fraction in fractions)
        {
            int count = fraction == 0 ? 0 : Math.Max(1, size * fraction / 100);
            // Spread movers throughout the authored ID space.
            int[] movers = Enumerable.Range(0, count).Select(i => (int)((long)i * size / count)).ToArray();
            Probe($"batch-{fraction}pct", movers, "cross-terminal", 0);
            if (fraction <= 10)
                Probe($"batch-{fraction}pct-plus-4-queries", movers, "cross-terminal", 4);
        }

        void Probe(string name, int[] movers, string pattern, int demand)
        {
            var moved = (WorkloadItem[])authored.Clone();
            var work = new AssociationMutationTrace();
            foreach (int id in movers)
            {
                var item = authored[id];
                var center = item.Center;
                var next = pattern switch
                {
                    "join" => authored[2].Center,
                    "cross-root" => center with { X = -center.X },
                    "cancel" => AssociationTarget(center, "adjacent"),
                    _ => AssociationTarget(center, pattern)
                };
                moved[id] = item with { Center = next };
                work.Record(AssociationQueries.Bin(center), AssociationQueries.Bin(next), item == moved[id]);
            }

            GridPoint point = scene == "sparse" ? authored[size / 2].Center : default;
            var box = WorkloadGeometry.Around(point, 96);
            ulong[] expected = [Expected(pattern == "cancel" ? authored : moved), Expected(authored)];
            long first = compact?.FirstArrivals ?? 0, last = compact?.LastDepartures ?? 0, writes = compact?.PresenceWrites ?? 0;
            for (int state = 0; state < 2; state++)
            {
                Check(Operation(state) == expected[state], "movement result");
                var model = state == 0 && pattern != "cancel" ? moved : authored;
                lab.Range(box);
                Check(lab.Results.SequenceEqual(Enumerable.Range(0, size).Where(id => WorkloadGeometry.Intersects(model[id].Bounds, box))), "movement range");
                lab.Nearest(point, 8);
                Check(lab.Results.SequenceEqual(Enumerable.Range(0, size).OrderBy(id => WorkloadGeometry.Distance(model[id].Center, point))
                    .ThenBy(id => id).Take(8)), "movement nearest");
            }

            MeasureApp(rows, "A03", name, size, movers.Length > 2000 ? 8 : 32, Operation, i => expected[i & 1],
                new
                {
                    MovedOrSubmitted = movers.Length, QueryDemand = demand, Canceled = pattern == "cancel",
                    work.NoChange, work.SameBin, work.CrossBin, work.CrossTerminal, work.CrossParent, work.CrossRoot,
                    FirstArrivalsPerCycle = compact?.FirstArrivals - first, LastDeparturesPerCycle = compact?.LastDepartures - last,
                    PresenceWritesPerCycle = compact?.PresenceWrites - writes
                }, memory);

            ulong Operation(int i)
            {
                bool outbound = (i & 1) == 0;
                var next = outbound ? moved : authored;
                foreach (int id in movers) Move(id, next[id]);
                if (pattern == "cancel" && outbound)
                    for (int p = movers.Length - 1; p >= 0; p--) Move(movers[p], authored[movers[p]]);
                index.Finish();
                ulong hash = movers.Length == 0 ? 0 : MixPoint(0, items[movers[^1]].Center);
                if (demand > 0)
                    hash = Query(hash);
                return hash;
            }

            ulong Expected(WorkloadItem[] model)
            {
                ulong hash = movers.Length == 0 ? 0 : MixPoint(0, model[movers[^1]].Center);
                if (demand == 0)
                    return hash;
                var ids = Enumerable.Range(0, model.Length);
                hash = Mix(hash, HashItems(ids.Where(id => WorkloadGeometry.Intersects(box, model[id].Bounds))));
                hash = Mix(hash, HashItems(ids.Where(id => WorkloadGeometry.Distance(model[id].Center, point) <= 96 * 96)));
                var order = ids.OrderBy(id => WorkloadGeometry.Distance(model[id].Center, point)).ThenBy(id => id).Take(16).ToArray();
                return Mix(Mix(hash, HashItems(order.Take(8))), HashItems(order));
            }

            ulong Query(ulong hash)
            {
                lab.Range(box);
                hash = Mix(hash, HashItems(lab.Results));
                lab.Radius(point, 96);
                hash = Mix(hash, HashItems(lab.Results));
                lab.Nearest(point, 8);
                hash = Mix(hash, HashItems(lab.Results));
                lab.Nearest(point, 16);
                return Mix(hash, HashItems(lab.Results));
            }
        }

        void Move(int id, WorkloadItem next)
        {
            if (compact is not null)
                compact.Move(id, next);
            else if (profile == "assoc-fast")
                original!.MoveMembership(id, next);
            else
            {
                index.Remove(id);
                items[id] = next;
                index.Add(id);
            }
        }
    }
}
