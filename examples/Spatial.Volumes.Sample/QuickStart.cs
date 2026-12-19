using Spatial.Objects;
using Spatial.Volumes;

internal static class QuickStart
{
    public static void Run()
    {
        VolumeRegistry world = new();
        ChannelId air = new(2);
        var west = world.Register(1, new Box(-4, 0, 0, 0, 3, 4));
        var east = world.Register(1, new Box(0, 0, 0, 4, 3, 4));
        Box opening = new(-1, 0, 1, 1, 2, 2);
        var a = world.RegisterPort(west, opening);
        var b = world.RegisterPort(east, opening);
        var door = world.Connect(a, b, new(1));
        world.SetChannel(west, air, 11);
        world.SetChannel(east, air, 12);
        world.SetPortChannel(a, new(air, 13));
        world.SetPortChannel(b, new(air, 14));
        world.SetPath(door, new(air, 15));
        var open = world.Publish();

        Span<Route> routes = stackalloc Route[1];
        int total = open.QueryRoutes(west, air, routes, Direction.Outgoing);
        if (total != 1 || routes[0].Neighbor != east) throw new InvalidDataException();
        world.SetState(door, new(0));
        var closed = world.Publish();
        if (closed.QueryRoutes(west, air, [], Direction.Outgoing) != 0 ||
            open.QueryRoutes(west, air, [], Direction.Outgoing) != 1) throw new InvalidDataException();
    }
}
