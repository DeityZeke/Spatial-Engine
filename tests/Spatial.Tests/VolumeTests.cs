using Spatial.Objects;
using Spatial.Volumes;

internal static class VolumeTests
{
    private static readonly Box Room = new(-4, -2, -2, 4, 2, 2);
    private static readonly ChannelId Heat = new(1), Smoke = new(2);

    private static Volume Find(VolumeView view, VolumeId id) =>
        view.TryGet(id, out var v) ? v : throw new InvalidOperationException("Expected registered volume");

    public static void Lifecycle()
    {
        VolumeRegistry registry = new();
        var initial = registry.Acquire();
        GeometryRef[] panels = [new(8, 3), new(2, 7)];
        var id = registry.Register(19, Room, panels);
        panels[1] = new(99, 9);
        Check.Equal(false, registry.Acquire().TryGet(id, out _));
        var empty = registry.Publish();
        var bare = Find(empty, id);
        Check.Equal(19L, bare.OwnerId);
        Check.Equal(0, bare.Channels.Length);
        Check.Equal(new GeometryRef(2, 7), bare.Geometry[0]);
        Check.Equal(false, registry.SetGeometry(id, [new(2, 7), new(8, 3)]));
        Check.Equal(false, registry.SetBounds(id, Room));
        Check.Equal(false, registry.Detach(id, Smoke));
        Check.Equal(empty, registry.Publish());

        registry.SetChannel(id, Smoke, 44);
        registry.SetChannel(id, Heat, 44);
        var linked = Find(registry.Publish(), id);
        Check.Equal(Heat, linked.Channels[0].Channel);
        Check.Equal(bare.StructuralRevision, linked.StructuralRevision);
        Check.Equal(true, linked.MembershipRevision > bare.MembershipRevision);
        Check.Equal(false, registry.SetChannel(id, Smoke, 44));
        Check.Equal(true, registry.SetChannel(id, Heat, 55));
        Check.Equal(true, registry.Detach(id, Smoke));
        var changed = Find(registry.Publish(), id);
        Check.Equal(false, changed.TryGetChannel(Smoke, out _));
        Check.Equal(true, changed.TryGetChannel(Heat, out var key));
        Check.Equal(55L, key);
        Check.Equal(true, linked.TryGetChannel(Heat, out key));
        Check.Equal(44L, key);

        registry.SetGeometry(id, [new(2, 8)]);
        var revised = Find(registry.Publish(), id);
        Check.Equal(changed.MembershipRevision, revised.MembershipRevision);
        Check.Equal(true, revised.StructuralRevision > changed.StructuralRevision);
        Check.Equal(true, registry.SetBounds(id, Room with { X = -5 }));
        var moved = registry.Publish();
        Check.Equal(true, Find(moved, id).StructuralRevision > revised.StructuralRevision);
        Check.Equal(true, registry.Remove(id));
        Check.Equal(false, registry.Remove(id));
        Check.Equal(moved, registry.Acquire());
        Check.Equal(false, registry.Publish().TryGet(id, out _));
        Check.Equal(0, initial.Volumes.Length);
        Check.Equal(0, bare.Channels.Length);
        Check.Equal(2, linked.Channels.Length);
        Check.Throws<KeyNotFoundException>(() => registry.SetChannel(id, Smoke, 1));
        Check.Throws<KeyNotFoundException>(() => registry.SetBounds(id, Room));
        Check.Equal(true, registry.Register(19, Room) != id);
    }

    public static void Discovery()
    {
        VolumeRegistry registry = new();
        GeometryRef shared = new(7, 4);
        var west = registry.Register(1, Room with { EndX = 0 }, [shared]);
        var east = registry.Register(2, Room with { X = 0 }, [shared]);
        var overlay = registry.Register(3, Room);
        registry.SetChannel(west, Smoke, 5);
        registry.SetChannel(east, Heat, 6);
        registry.SetChannel(overlay, Heat, 6);
        var held = registry.Publish();
        Span<VolumeId> ids = stackalloc VolumeId[3];
        Check.Equal(3, held.Query(Room, ids[..1]));
        Check.Equal(west, ids[0]);
        Check.Equal(2, held.Query(Room, ids, Heat));
        Check.Equal(east, ids[0]);
        Check.Equal(overlay, ids[1]);
        Check.Equal(2, held.Query(new Box(0, 0, 0, 1, 1, 1), []));
        Check.Equal(0, held.Query(new Box(0, 0, 0, 1, 1, 1), ids, Smoke));
        Check.Equal(0, held.Query(new Box(-1, 2, 0, 1, 3, 1), ids));
        Check.Equal(0, held.Query(new Box(-1, 0, -3, 1, 1, -2), ids));
        registry.SetGeometry(west, []);
        registry.SetGeometry(east, [new(7, 5)]);
        registry.Detach(east, Heat);
        registry.SetBounds(overlay, new Box(long.MinValue, 0, 0, long.MaxValue, 1, 1));
        var now = registry.Publish();
        Check.Equal(1, now.Query(Room, ids, Heat));
        Check.Equal(overlay, ids[0]);
        Check.Equal(1, now.Query(new Box(long.MaxValue - 1, 0, 0, long.MaxValue, 1, 1), ids));
        Check.Equal(1, now.Query(new Box(long.MinValue, 0, 0, long.MinValue + 1, 1, 1), ids));
        Check.Equal(shared, Find(held, west).Geometry[0]);
        Check.Equal(shared, Find(held, east).Geometry[0]);
        Check.Equal(0, Find(now, west).Geometry.Length);
        Check.Equal(5L, Find(now, east).Geometry[0].Revision);
    }

    public static void Restore()
    {
        VolumeRegistry registry = new();
        Check.Throws<ArgumentException>(() => registry.Register(1, default));
        Check.Throws<ArgumentOutOfRangeException>(() => registry.Register(0, Room));
        var id = registry.Register(8, Room, [new(9, 2)]);
        registry.SetChannel(id, Heat, 56);
        var retired = registry.Register(3, Room);
        registry.Remove(retired);
        var saved = registry.Publish();
        Check.Throws<ArgumentException>(() => registry.SetGeometry(id, [new(5, 1), new(5, 2)]));
        Check.Throws<ArgumentException>(() => registry.SetGeometry(id, [new(1, -1)]));
        Check.Throws<ArgumentOutOfRangeException>(() => registry.SetChannel(id, default, 1));
        Check.Throws<ArgumentOutOfRangeException>(() => registry.SetChannel(id, Heat, 0));
        Check.Throws<ArgumentException>(() => registry.SetBounds(id, default));
        Check.Throws<ArgumentException>(() => saved.Query(default, []));
        Check.Equal(saved, registry.Publish());

        var record = Find(saved, id);
        Check.Throws<ArgumentException>(() => VolumeRegistry.Restore(0, [record]));
        Check.Throws<ArgumentException>(() => VolumeRegistry.Restore(saved.Revision, [record, record]));
        Check.Throws<ArgumentException>(() => VolumeRegistry.Restore(saved.Revision,
            [record with { Channels = [new(Heat, 1), new(Heat, 2)] }]));
        Check.Throws<ArgumentException>(() => VolumeRegistry.Restore(saved.Revision,
            [record with { Geometry = default }]));
        var restored = VolumeRegistry.Restore(saved.Revision, saved.Volumes);
        Check.Equal(record.Channels[0], Find(restored.Acquire(), id).Channels[0]);
        Check.Equal(saved.Revision, restored.Acquire().Revision);
        Check.Equal(true, restored.Register(8, Room).Value > retired.Value);
        var vacant = VolumeRegistry.Restore(saved.Revision, []);
        Check.Equal(true, vacant.Register(1, Room).Value > saved.Revision);

        var exhausted = VolumeRegistry.Restore(long.MaxValue, [record]);
        Check.Throws<OverflowException>(() => exhausted.Register(8, Room));
        Check.Throws<OverflowException>(() => exhausted.Remove(id));
        Check.Throws<OverflowException>(() => exhausted.SetChannel(id, Heat, 13));
        Check.Equal(record.Channels[0], Find(exhausted.Publish(), id).Channels[0]);
    }

    public static void Randomized()
    {
        var rng = new Random(471);
        Box Region()
        {
            int x = rng.Next(-12, 12), y = rng.Next(-8, 8), z = rng.Next(-10, 10);
            return new(x, y, z, x + rng.Next(1, 15), y + rng.Next(1, 9), z + rng.Next(1, 10));
        }
        VolumeRegistry registry = new();
        var truth = new Dictionary<VolumeId, (Box Bounds, bool Heated)>();
        var held = new List<(VolumeView View, Box Query, VolumeId[] Expected)>();
        for (int round = 0; round < 180; round++)
        {
            for (int edit = 0; edit < 6; edit++)
            {
                int op = truth.Count == 0 ? 0 : rng.Next(5);
                if (op <= 1)
                {
                    Box box = Region();
                    truth.Add(registry.Register(1, box), (box, false));
                    continue;
                }
                var id = truth.Keys.ElementAt(rng.Next(truth.Count));
                var (bounds, heated) = truth[id];
                if (op == 2)
                {
                    registry.Remove(id);
                    truth.Remove(id);
                }
                else if (op == 3)
                {
                    var next = Region();
                    registry.SetBounds(id, next);
                    truth[id] = (next, heated);
                }
                else
                {
                    if (heated) registry.Detach(id, Heat);
                    else registry.SetChannel(id, Heat, 1);
                    truth[id] = (bounds, !heated);
                }
            }
            var view = registry.Publish();
            Box q = Region();
            var expected = truth.Where(entry =>
            {
                var (b, heated) = entry.Value;
                return heated && Math.Max(b.X, q.X) < Math.Min(b.EndX, q.EndX)
                    && Math.Max(b.Y, q.Y) < Math.Min(b.EndY, q.EndY)
                    && Math.Max(b.Z, q.Z) < Math.Min(b.EndZ, q.EndZ);
            }).Select(x => x.Key).OrderBy(x => x.Value).ToArray();
            held.Add((view, q, expected));
        }
        foreach (var (view, q, expected) in held)
        {
            var ids = new VolumeId[expected.Length];
            Check.Equal(expected.Length, view.Query(q, ids, Heat));
            Check.Equal(true, ids.SequenceEqual(expected));
            foreach (var id in ids) Check.Equal(true, Find(view, id).TryGetChannel(Heat, out _));
        }
    }

    public static void Concurrent()
    {
        VolumeRegistry registry = new();
        var id = registry.Register(1, Room);
        void Publish(int tick)
        {
            registry.SetBounds(id, Room with { X = -tick });
            registry.SetGeometry(id, [new(5, tick)]);
            registry.SetChannel(id, Heat, tick);
            registry.Publish();
        }
        Publish(1);
        using var start = new ManualResetEventSlim();
        var readers = Enumerable.Range(0, 3).Select(_ => Task.Run(() =>
        {
            start.Wait();
            long last = 0;
            for (int j = 0; j < 5000; j++)
            {
                var view = registry.Acquire();
                Check.Equal(true, view.Revision >= last);
                last = view.Revision;
                var v = Find(view, id);
                Check.Equal(-v.Bounds.X, v.Geometry[0].Revision);
                Check.Equal(-v.Bounds.X, v.Channels[0].ResourceId);
            }
        })).ToArray();
        start.Set();
        for (int i = 2; i <= 1000; i++) Publish(i);
        Task.WaitAll(readers);
    }
}
