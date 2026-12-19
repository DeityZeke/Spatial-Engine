using Spatial.Objects;
using Spatial.Volumes;
using static Spatial.Volumes.Direction;

internal static class Workshop
{
    private static readonly ChannelId Heat = new(1), Air = new(2), Smoke = new(3),
        Water = new(4), Light = new(5), Sound = new(6), Power = new(7);

    private static void Check(bool ok)
    {
        if (!ok) throw new InvalidDataException("Unexpected workshop topology");
    }

    public static void Run(VolumeRegistry world, VolumeId west, VolumeId east, GeometryRef[] panels)
    {
        // A registered external provider has a finite interface. Missing ports never mean outside.
        var outside = world.Register(99, new(-500, 0, 0, 6000, 5000, 4000));
        var reservoir = world.Register(43, new(-3500, -1000, -1000, -500, 500, 0));
        var pipe = world.Register(44, new(-500, -200, -200, 100, 200, 100));
        Box wall = new(5999, 0, 900, 6001, 2200, 1900);
        Box glass = new(-1, 900, 700, 1, 1900, 2000);
        Box flue = new(100, 2900, 100, 600, 3000, 600);

        PortId Port(VolumeId owner, Box bounds, params ChannelId[] channels)
        {
            var id = world.RegisterPort(owner, bounds);
            foreach (var c in channels)
            {
                if (!(owner == west && c == Heat)) world.SetChannel(owner, c, owner.Value);
                world.SetPortChannel(id, new(c, id.Value));
            }
            return id;
        }

        var a = Port(west, wall, Air, Smoke, Water, Light, Sound);
        var b = Port(east, wall, Air, Smoke, Water, Light, Sound);
        var spare = Port(east, wall, Power);
        var door = world.Connect(a, b, new(1), [panels[0]]);
        // The consumer owns the aperture descriptions, including the hinge profile.
        var bands = new Dictionary<long, string>
        {
            [101] = "upper", [102] = "lower", [103] = "smoke profile",
            [104] = "lower water sill", [105] = "full opening"
        };
        world.SetPath(door, new(Air, 101, Outgoing));
        world.SetPath(door, new(Air, 102, Incoming, 2));
        world.SetPath(door, new(Smoke, 103, Outgoing));
        world.SetPath(door, new(Water, 104));
        world.SetPath(door, new(Light, 105));
        world.SetPath(door, new(Sound, 106, RequiresOpening: false));

        var window = world.Connect(Port(west, glass, Heat, Light, Air, Sound),
            Port(outside, glass, Heat, Light, Air, Sound), new(0), [panels[1]]);
        world.SetPath(window, new(Heat, 201, RequiresOpening: false));
        world.SetPath(window, new(Light, 202, RequiresOpening: false));
        world.SetPath(window, new(Air, 203));
        world.SetPath(window, new(Sound, 204, RequiresOpening: false));
        var vent = world.Connect(Port(west, flue, Air, Smoke), Port(outside, flue, Air, Smoke), new(1), [panels[2]]);
        world.SetPath(vent, new(Air, 301, Outgoing));
        world.SetPath(vent, new(Smoke, 302, Outgoing));

        // A bridge can be an ordinary volume with two independently operable ends.
        var supply = world.Connect(Port(reservoir, new(-501, -100, -100, -499, 0, 0), Water),
            Port(pipe, new(-501, -100, -100, -499, 0, 0), Water), new(1));
        var drain = world.Connect(Port(west, new(0, 0, 0, 50, 50, 50), Water, Power),
            Port(pipe, new(0, 0, 0, 50, 50, 50), Water, Power), new(1));
        world.SetPath(supply, new(Water, 401));
        world.SetPath(drain, new(Water, 402, Outgoing));
        world.SetPath(drain, new(Power, 403));
        var inventory = new Dictionary<long, int> { [402] = 1000 };
        var open = world.Publish();
        Span<PortId> free = stackalloc PortId[1];
        Check(open.QueryPorts(east, free, true) == 1 && free[0] == spare);

        void DoorCheck(VolumeView view, bool pass)
        {
            Span<Route> paths = stackalloc Route[2];
            Check(view.QueryRoutes(east, Air, paths) == 2);
            Check(paths[0].Connection == door && paths[1].Connection == door);
            Check(bands[paths[0].Path.ResourceId] == "upper" && bands[paths[1].Path.ResourceId] == "lower");
            Check(paths[0].Permission == (pass ? Incoming : None) && paths[1].Permission == (pass ? Outgoing : None));
            Check(view.QueryRoutes(east, Smoke, paths, Incoming) == (pass ? 1 : 0));
            Check(view.QueryRoutes(east, Water, paths, Both) == (pass ? 1 : 0));
            Check(view.QueryRoutes(east, Light, paths, Both) == (pass ? 1 : 0));
        }

        DoorCheck(open, true);
        world.SetState(door, new(0));
        var shut = world.Publish();
        DoorCheck(shut, false);
        DoorCheck(open, true);
        Check(shut.QueryRoutes(outside, Heat, [], Both) == 1 && shut.QueryRoutes(outside, Light, [], Both) == 1);
        Check(shut.QueryRoutes(outside, Air, [], Outgoing) == 0);
        world.SetState(door, new(.35));
        var partial = world.Publish();
        DoorCheck(partial, true);

        // Translated panel and new glazing. The application supplies the exact transform and material.
        var pieces = new Dictionary<long, (string Material, int OffsetMm)> { [2] = ("tinted glass", 40) };
        panels[1] = new(2, 1);
        var shifted = glass with { Z = glass.Z + pieces[2].OffsetMm, EndZ = glass.EndZ + pieces[2].OffsetMm };
        Check(partial.TryGetConnection(window, out var glazing));
        world.SetPortGeometry(glazing.A, shifted, [panels[1]]);
        world.SetPortGeometry(glazing.B, shifted, [panels[1]]);
        world.SetGeometry(west, panels);
        world.SetConnectionGeometry(window, [panels[1]]);
        world.SetPath(window, new(Light, 212, RequiresOpening: false));
        world.SetState(window, new(1)); // open the shutter
        Check(world.Publish().QueryRoutes(outside, Air, [], Outgoing) == 1);

        world.SetState(drain, new(1, Connected: false));
        var isolated = world.Publish();
        Check(isolated.QueryRoutes(pipe, Water, [], Both) == 1);
        Check(isolated.TryGetConnection(drain, out var stopped));
        var held = (Snapshot: isolated, Litres: inventory[402]);
        world.SetState(drain, new(1));
        world.RemovePath(drain, Power);
        var running = world.Publish();
        Check(running.TryGetConnection(drain, out var resumed));
        Check(resumed.Paths.Single() == stopped.Paths.Single(p => p.Channel == Water));
        Check(inventory[resumed.Paths.Single().ResourceId] == 1000);
        inventory[402] -= 10;
        Check(held.Litres == 1000 && world.Publish() == running);
        world.SetBounds(reservoir, new(-4000, -1000, -1000, -500, 500, 0));
        Check(world.Publish().TryGetConnection(door, out var unchanged) &&
            partial.TryGetConnection(door, out var previous) && previous == unchanged);

        // Remove a wall panel and stage a replacement portal. Readers still see the old vent.
        Check(world.RemoveConnection(vent, out var retired));
        world.RemovePort(retired.A);
        world.SetGeometry(west, panels.Where(p => p.PieceId != 3).ToArray());
        var replacement = world.Connect(Port(west, flue, Air), retired.B, new(1));
        world.SetPath(replacement, new(Air, 501));
        Check(world.Acquire().TryGetConnection(vent, out _));
        var latest = world.Publish();
        var restored = VolumeRegistry.Load(VolumeRegistry.Save(latest));
        var view = restored.Acquire();
        DoorCheck(view, true);
        Check(!view.TryGetConnection(vent, out _) && view.TryGetConnection(replacement, out _));
        Check(view.TryGet(outside, out var external) && external.OwnerId == 99);
        Check(view.TryGetConnection(drain, out var pipeEnd) && inventory[pipeEnd.Paths.Single().ResourceId] == 990);
        Check(view.QueryPorts(east, free, true) == 1 && free[0] == spare);
        restored.SetState(door, new(1));
        DoorCheck(restored.Publish(), true);
        DoorCheck(shut, false);
        Console.WriteLine($"PASS {view.Volumes.Length} volumes, {view.Ports.Length} ports, {view.Connections.Length} connections. " +
            "Opposing paths, shutter, flue replacement, spare socket, atmosphere and 990 L retained by the owner.");
    }
}
