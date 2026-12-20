using static Measures;

internal static class QuickStart
{
    public static void Run()
    {
        var source = new Constant<double>(293);
        var registry = new VolumeRegistry();
        var room = registry.Register(1, new(-4000, 0, -4000, 4000, 4000, 4000));
        registry.SetChannel(room, Heat.Channel, 17);
        var view = registry.Publish();
        var current = new Observation<double>(view, room, Heat, 17, Guid.NewGuid(), 1, 0, source, 500);
        Point p = new(-300, 500, 100);
        Require(Workshop.At(view, current, Heat, p, 0, 0).Value == 293);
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
