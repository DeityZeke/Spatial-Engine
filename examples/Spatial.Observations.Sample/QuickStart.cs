using static Measures;

internal static class QuickStart
{
    // External owners choose the lookup. This example uses a short typed list on the cold path.
    public static IEnumerable<Observation<double>> Resolve(VolumeView view, Point p, Quantity<double> q,
        IEnumerable<Observation<double>> published, long now, long age)
    {
        VolumeId[] ids = new VolumeId[view.Query(p.Bounds, [], q.Channel)];
        view.Query(p.Bounds, ids, q.Channel);
        foreach (var id in ids)
        {
            if (!view.TryGet(id, out var v) || !v.TryGetChannel(q.Channel, out long resource)) continue;
            foreach (var item in published)
                if (item.Volume.Id == id && item.Resource == resource &&
                    item.Check(view, item, q, now, age) == Status.Available)
                    yield return item;
        }
    }

    public static void Run()
    {
        var source = new Constant<double>(293);
        var registry = new VolumeRegistry();
        var room = registry.Register(1, new(-4000, 0, -4000, 4000, 4000, 4000));
        registry.SetChannel(room, Heat.Channel, 17);
        var view = registry.Publish();
        var current = new Observation<double>(view, room, Heat, 17, Guid.NewGuid(), 1, 0, source, 500);
        Point p = new(-300, 500, 100);
        var reader = Resolve(view, p, Heat, [current], 0, 0).Single();
        Require(reader.Read(p).Value == 293);
        var held = new Region<double>(current, new(-500, 0, 0, 500, 1000, 500), 500, 4);
        Require(current.Check(view, current, Heat, 0, 0) == Status.Available);
        Span<Reading<double>> results = stackalloc Reading<double>[2];
        current.Read([p, default], results);
        Require(results[1].Value == current.Read(p).Value && held.Read(p).Value == results[0].Value);

        current = new(view, room, Heat, 17, current.Lifetime, 2, 100, new Constant<double>(295), 500);
        Require(registry.Acquire() == view && current.Read(p).Value == 295 && held.Read(p).Value == 293);
        Require(held.Source.Check(view, current, Heat, 100, 100) == Status.Incompatible);
        held = null; // release this consumer's reference
        registry.Detach(room, Heat.Channel);
        Require(current.Check(registry.Publish(), current, Heat, 100, 0) == Status.Incompatible);
    }
}
