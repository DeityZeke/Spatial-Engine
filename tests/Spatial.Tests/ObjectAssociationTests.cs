using System.Runtime.CompilerServices;
using SpatialLab;

internal static class ObjectAssociationTests
{
    public static void Slots()
    {
        var mutable = new MutableAssociationTerminal();
        var members = new Dictionary<int, List<int>>();
        for (int bit = 63; bit >= 0; bit--)
        {
            Check.Equal(true, mutable.Add(bit, bit * 2));
            members.Add(bit, [bit * 2]);
            if (bit % 3 != 0) continue;
            Check.Equal(false, mutable.Add(bit, bit * 2 + 1));
            members[bit].Add(bit * 2 + 1);
        }
        var prior = ImmutableAssociationTerminal.Apply(null, members)!;
        Check.Equal(ulong.MaxValue, prior.Mask);
        Check.Equal(42, prior.SingletonSlots);
        Check.Equal(44, prior.MultiIds);
        for (int bit = 0; bit < 64; bit++)
        {
            var slot = prior.At(bit);
            Check.Equal(members[bit].Count, slot.Count);
            for (int i = 0; i < slot.Count; i++)
                Check.Equal(members[bit][i], slot[i]);
        }
        for (int bit = 0; bit < 64; bit++)
            if (bit % 3 == 0)
                Check.Equal(false, mutable.Remove(bit, bit * 2));
        Check.Equal(true, mutable.Remove(4, 8));
        Check.Equal(0, mutable.At(4).Count);
        Check.Equal(1, mutable.At(63).Count);
        Check.Equal(127, mutable.At(63)[0]);
        var compact = ImmutableAssociationTerminal.Apply(prior, new() { [4] = [], [63] = [127] })!;
        Check.Equal(0, compact.At(4).Count);
        Check.Equal(1, compact.At(63).Count);
        Check.Equal(127, compact.At(63)[0]);
        Check.Equal(2, prior.At(63).Count);

        var coincident = Enumerable.Range(0, 4096).ToList();
        var large = ImmutableAssociationTerminal.Apply(compact, new() { [0] = coincident })!;
        coincident.Clear();
        Check.Equal(4096, large.At(0).Count);
        Check.Equal(4095, large.At(0)[4095]);
    }

    public static void Mutable()
    {
        var authored = ItemWorkload.Scene(192, "objects");
        foreach (var layout in Enum.GetValues<AssociationLayout>())
        {
            var items = (WorkloadItem[])authored.Clone();
            var index = new AssociationItemIndex(items, layout, hashShift: 6);
            for (int i = 0; i < items.Length; i++) index.Add(i);
            index.Finish();
            var lab = new ItemWorkload(items, index);

            long writes = index.PresenceWrites;
            index.Move(0, items[0]);
            index.Move(0, items[0] with { Center = new(-7, 0, 0) });
            index.Move(0, items[0] with { Center = new(-32, 7, 0) });
            index.Move(0, authored[0]);
            index.Finish();
            if (layout != AssociationLayout.Coordinates)
                Check.Equal(writes, index.PresenceWrites);

            var random = new Random(1183);
            for (int step = 0; step < 40; step++)
            {
                for (int edit = 0; edit < 8; edit++)
                {
                    int i = random.Next(items.Length);
                    var point = new GridPoint(random.Next(-80, 81), random.Next(-62, 63), random.Next(-30, 31));
                    index.Move(i, items[i] with { Center = point });
                }
                index.Finish();
                var center = new GridPoint(random.Next(-96, 97), random.Next(-96, 97), 0);
                var box = WorkloadGeometry.Around(center, 40);
                var ids = Enumerable.Range(0, items.Length);
                lab.Range(box);
                Sequence(ids.Where(id => WorkloadGeometry.Intersects(box, items[id].Bounds)), lab.Results);
                lab.Radius(center, 40);
                Sequence(ids.Where(id => Distance(center, items[id].Center) <= 1600), lab.Results);
                foreach (int k in new[] { 0, 1, 8, 16, 32, 250 })
                {
                    lab.Nearest(center, k);
                    Sequence(ids.OrderBy(id => Distance(center, items[id].Center)).ThenBy(id => id).Take(k), lab.Results);
                }
                if ((step & 7) == 0)
                {
                    lab.OverlappingPairs(16);
                    var expected = from a in Enumerable.Range(0, 16)
                                   from b in Enumerable.Range(a + 1, items.Length - a - 1)
                                   where WorkloadGeometry.Intersects(items[a].Bounds, items[b].Bounds)
                                   select ((long)a << 32) | (uint)b;
                    Sequence(expected, lab.Pairs);
                }
            }
        }

        // Coarse bounds near the signed lattice limits still enclose the exact centers.
        long edge = (DomainLattice.MaxFinestCoordinateExclusive << AssociationQueries.Shift) - 1;
        WorkloadItem[] limitItems = [new(new(-edge, 0, 0), 0), new(new(edge - 8, 0, 0), 0), new(new(edge, 0, 0), 0)];
        var coarse = new AssociationItemIndex(limitItems, AssociationLayout.Hash, hashShift: 6);
        for (int id = 0; id < limitItems.Length; id++) coarse.Add(id);
        var nearest = new List<int>();
        ItemQueryWork visited = default;
        coarse.Nearest(new(edge, 0, 0), 3, nearest, ref visited);
        Sequence(new[] { 2, 1, 0 }, nearest);
    }

    public static void SharingAndIdentity()
    {
        var writer = new CoherentObjectWriter(97, 32);
        var start = new WorkloadItem(new(-8, 0, 0), 3);
        var companion = writer.Create(0, start);
        var mover = writer.Create(1, start);
        var unrelated = writer.Create(96, new(new(8200, 0, 0), 0));
        var prior = writer.Publish();
        var bin = AssociationQueries.Bin(start.Center);
        var terminal = BrickCoordinates.OfCell(bin);
        var prepared = new PreparedObjectBin(bin);
        Check.Equal((true, true), prepared.Refresh(prior));
        Sequence(new[] { 0, 1 }, prepared.IDs.ToArray());
        Check.Equal((false, false), prepared.Refresh(prior));
        var same = start with { Center = new(-7, 0, 0) };
        writer.Move(mover, same);
        var shifted = writer.Publish();
        Check.Equal(true, ReferenceEquals(prior.Associations, shifted.Associations));
        Check.Equal(true, ReferenceEquals(prior.Presence, shifted.Presence));
        Check.Equal(true, ReferenceEquals(prior.Payload.Dependency(unrelated.Id), shifted.Payload.Dependency(unrelated.Id)));
        Check.Equal(false, ReferenceEquals(prior.Payload.Dependency(mover.Id), shifted.Payload.Dependency(mover.Id)));
        Check.Equal(1, writer.LastWork.PayloadPages);
        Check.Equal(0, writer.LastWork.PresenceWrites);
        Check.Equal((false, true), prepared.Refresh(shifted));
        Check.Equal(same.Center, prepared.Positions[1]);

        var across = start with { Center = new(8200, 0, 0) };
        writer.Move(mover, across);
        writer.Move(mover, same);
        Check.Equal(true, ReferenceEquals(shifted, writer.Publish()));
        writer.Move(mover, across);
        var crossed = writer.Publish();
        Check.Equal(true, ReferenceEquals(shifted.Presence, crossed.Presence));
        Check.Equal(0, writer.LastWork.PresenceWrites);
        Check.Equal(2, writer.LastWork.Terminals);
        Check.Equal(1, crossed.Associations.At(terminal)!.At(BrickCoordinates.LocalIndex(bin)).Count);
        Check.Equal((true, true), prepared.Refresh(crossed));
        Sequence(new[] { 0 }, prepared.IDs.ToArray());

        writer.Remove(mover);
        var reused = writer.Create(mover.Id, start);
        Check.Throws<InvalidOperationException>(() => writer.Move(mover, start));
        Check.Throws<InvalidOperationException>(() => writer.Create(companion.Id, start));
        var next = writer.Publish();
        Check.Equal(2, reused.Generation);
        Check.Equal(false, next.TryGet(mover, out _));
        Check.Equal(true, next.TryGet(reused, out _));
        Check.Equal(true, crossed.TryGet(mover, out var old));
        Check.Equal(across, old);
        Check.Equal(false, prior.TryGet(reused, out _));
        writer.Remove(companion);
        writer.Remove(reused);
        Check.Equal(true, writer.Acquire().TryGet(companion, out _));
        var cleared = writer.Publish();
        Check.Equal(PointOccupancy.Empty, cleared.Presence.GetCell(bin));
        Check.Equal(PointOccupancy.Occupied, prior.Presence.GetCell(bin));
        Check.Equal(true, prior.TryGet(companion, out _));
        Check.Equal(1, cleared.Count);
        Check.Equal((true, false), prepared.Refresh(cleared));

        var (owner, retired) = ReleaseFixture();
        Collect();
        Check.Equal(true, retired.All(reference => !reference.IsAlive));
        GC.KeepAlive(owner);
    }

    public static void RandomizedHistory()
    {
        const int capacity = 144;
        var writer = new CoherentObjectWriter(capacity, 32, 64);
        var model = new (ObjectHandle Handle, WorkloadItem Item)?[capacity];
        var held = new Queue<(CoherentObjectView View, (ObjectHandle Handle, WorkloadItem Item)?[] Model)>();
        var random = new Random(120017);
        var scratch = new ObjectQueryScratch();
        var output = new List<int>();
        for (int round = 0; round < 80; round++)
        {
            for (int edit = 0; edit < 40; edit++)
            {
                int id = random.Next(capacity);
                int x = random.Next(-80, 81) + (edit % 5 == 0 ? 8200 : 0);
                var item = new WorkloadItem(new(x, random.Next(-20, 21), random.Next(-12, 13)), random.Next(0, 41));
                if (model[id] is not { } entry)
                    model[id] = (writer.Create(id, item), item);
                else if (edit % 4 == 0)
                {
                    writer.Remove(entry.Handle);
                    model[id] = null;
                }
                else
                {
                    writer.Move(entry.Handle, item);
                    model[id] = (entry.Handle, item);
                }
            }
            var view = writer.Publish();
            held.Enqueue((view, ((ObjectHandle, WorkloadItem)?[])model.Clone()));
            if (held.Count > 32) held.Dequeue();
            Verify(view, model, new(-16, 0, 0));
            var old = held.Peek();
            Verify(old.View, old.Model, new(8200, 0, 0));
        }

        void Verify(CoherentObjectView view, (ObjectHandle Handle, WorkloadItem Item)?[] expected, GridPoint point)
        {
            var items = expected.OfType<(ObjectHandle Handle, WorkloadItem Item)>().ToArray();
            Check.Equal(items.Length, view.Count);
            foreach (var entry in items)
            {
                Check.Equal(true, view.TryGet(entry.Handle, out var item));
                Check.Equal(entry.Item, item);
            }
            var box = WorkloadGeometry.Around(point, 38);
            ItemQueryWork work = default;
            output.Clear();
            view.Range(box, output, scratch, ref work);
            Sequence(items.Where(entry => WorkloadGeometry.Intersects(box, entry.Item.Bounds)).Select(entry => entry.Handle.Id), output);
            foreach (int k in new[] { 1, 8, 16, 32, 200 })
            {
                output.Clear();
                view.Nearest(point, k, output, scratch, ref work);
                Sequence(items.OrderBy(entry => Distance(point, entry.Item.Center)).ThenBy(entry => entry.Handle.Id).Take(k)
                    .Select(entry => entry.Handle.Id), output);
            }
            var source = items[0];
            output.Clear();
            view.Overlaps(source.Handle, output, scratch, ref work);
            Sequence(items.Where(entry => entry.Handle != source.Handle && WorkloadGeometry.Intersects(source.Item.Bounds, entry.Item.Bounds))
                .Select(entry => entry.Handle.Id), output);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (CoherentObjectWriter, WeakReference[]) ReleaseFixture()
    {
        var writer = new CoherentObjectWriter(64);
        var handle = writer.Create(0, new(new(-8200, 0, 0), 0));
        var prior = writer.Publish();
        var terminal = BrickCoordinates.OfCell(AssociationQueries.Bin(new(-8200, 0, 0)));
        WeakReference[] weak = [new(prior), new(prior.Associations.At(terminal)!), new(prior.Payload.Dependency(0)!), new(prior.Presence)];
        writer.Move(handle, new(new(8200, 0, 0), 0));
        writer.Publish();
        Collect();
        Check.Equal(true, weak.All(reference => reference.IsAlive));
        GC.KeepAlive(prior);
        return (writer, weak);
    }

    private static long Distance(GridPoint a, GridPoint b)
    {
        long x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
        return x * x + y * y + z * z;
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static void Sequence<T>(IEnumerable<T> expected, IEnumerable<T> actual) =>
        Check.Equal(string.Join(",", expected), string.Join(",", actual));
}
