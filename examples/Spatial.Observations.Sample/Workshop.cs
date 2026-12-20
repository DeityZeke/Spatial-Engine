using static Measures;

internal sealed class Workshop
{
    public static readonly Box Basin = new(-9000, 0, -11000, -7000, 2000, -9000);
    public static readonly Box Slice = new(-12000, 1000, -14000, -4000, 1250, -6000);
    public static readonly Point Probe = new(-8100, 1100, -10100);
    public static readonly Point Still = new(-7900, 1100, -9900);
    public readonly VolumeRegistry Registry = new();
    public VolumeView View => Registry.Acquire();
    public readonly VolumeId Island, Building, Room, Chimney, User;
    public Observation<Vector3> Air;
    public Observation<double> Temperature, Water;
    public Observation<Material> MaterialAt;
    public readonly Guid Lifetime = Guid.NewGuid();

    public Workshop(int scale = 1)
    {
        var r = Registry;
        long edge = 64000L * scale;
        Island = r.Register(1, new(-edge, -edge, -edge, edge, edge, edge));
        r.Register(2, new(-30000, -4000, -30000, 30000, 12000, 30000)); // settlement
        Building = r.Register(3, new(-15000, -3000, -16000, -3000, 8000, -4000), [new(41, 1), new(42, 1)]);
        Room = r.Register(4, new(-14000, 0, -15000, -4000, 4000, -5000), [new(41, 1)]);
        r.Register(5, new(-13000, -3000, -14000, -5000, 0, -6000)); // cellar
        r.Register(6, new(-14000, 4000, -15000, -4000, 8000, -5000)); // roof
        Chimney = r.Register(7, new(-6500, 0, -11500, -5500, 8000, -10500), [new(42, 1)]);
        User = r.Register(8, new(-11000, 0, -12000, -5000, 3000, -8000));
        r.SetChannel(Building, Wind.Channel, 11);
        r.SetChannel(Room, Heat.Channel, 22);
        r.SetChannel(Room, Depth.Channel, 33);
        r.SetChannel(Chimney, Surface.Channel, 44);
        r.Publish();
        Air = PublishWind(new(3), 1, 0);
        Temperature = new(View, Room, Heat, 22, Guid.NewGuid(), 1, 0, new Layers(290, 302));
        Water = new(View, Room, Depth, 33, Guid.NewGuid(), 1, 0, new Tank(5000));
        MaterialAt = new(View, Chimney, Surface, 44, Guid.NewGuid(), 1, 0, new Flue(true, Material.Stone));
    }

    public Observation<Vector3> PublishWind(Breeze field, long rev, long ms, Guid? lifetime = null) =>
        new(View, Building, Wind, 11, lifetime ?? Lifetime, rev, ms, field, 250);

    public void Edit(long rev)
    {
        Registry.SetGeometry(Building, [new(41, rev), new(42, 1)]);
        Registry.SetGeometry(Room, [new(41, rev)]);
    }

    // Caller supplies the current immutable source. An overlapping annotation has no implicit priority.
    public static Reading<T> At<T>(VolumeView view, Observation<T>? current, Quantity<T> q, Point p,
        long ms, long age, VolumeId? known = null) where T : unmanaged
    {
        if (known is null)
        {
            Span<VolumeId> ids = stackalloc VolumeId[1];
            int n = view.Query(p.Bounds, ids, q.Channel);
            if (n != 1) return Reading<T>.Absent(n == 0 ? Status.Missing : Status.Ambiguous);
            known = ids[0];
        }
        if (current is null || current.Volume.Id != known) return Reading<T>.Absent(Status.Missing);
        var status = current.Check(view, current, q, ms, age);
        return status == Status.Available ? current.Read(p) : Reading<T>.Absent(status);
    }
}
