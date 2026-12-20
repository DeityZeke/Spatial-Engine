// A prepared list of permissions depends on all local routes, including blocked ones.
// A geometric answer additionally depends on the aperture and its structural stamp.
internal sealed class Permissions(VolumeView view, VolumeId room, ChannelId channel)
{
    private readonly Route[] routes = Capture(view, room, channel);

    private static Route[] Capture(VolumeView view, VolumeId room, ChannelId channel)
    {
        Route[] result = new Route[view.QueryRoutes(room, channel, [])];
        view.QueryRoutes(room, channel, result);
        return result;
    }

    public bool Valid(VolumeView next, Span<Route> scratch) =>
        next.Instance == view.Instance && next.TryGet(room, out _) &&
        (view == next || (scratch.Length >= routes.Length &&
        next.QueryRoutes(room, channel, scratch) == routes.Length &&
        scratch[..routes.Length].SequenceEqual(routes)));
}

internal sealed class Openings
{
    public readonly VolumeRegistry Registry = new();
    public readonly VolumeId Left, Right;
    public readonly PortId A, B;
    public readonly ConnectionId Link;
    public static readonly ChannelId Air = new(1), Water = new(3), Smoke = new(5), Light = new(6);
    private static readonly Box Door = new(-1, 0, 0, 1, 2000, 1000);

    public Openings()
    {
        Left = Registry.Register(1, new(-3000, 0, 0, 0, 3000, 3000));
        Right = Registry.Register(2, new(0, 0, 0, 3000, 3000, 3000));
        A = Registry.RegisterPort(Left, Door);
        B = Registry.RegisterPort(Right, Door);
        Link = Registry.Connect(A, B, new(1));
        foreach (var ch in new[] { Air, Water, Smoke, Light })
        {
            Registry.SetChannel(Left, ch, 1);
            Registry.SetChannel(Right, ch, 2);
            Registry.SetPortChannel(A, new(ch, 3));
            Registry.SetPortChannel(B, new(ch, 4));
            Registry.SetPath(Link, new(ch, 5));
        }
        Registry.SetPath(Link, new(Air, 6, PathId: 2));
        Registry.Publish();
    }

    public void Changes()
    {
        var r = Registry;
        var view = r.Acquire();
        var prepared = new Permissions(view, Left, Air);
        void Changed()
        {
            var next = r.Publish();
            Require(next.Volumes[0] == view.Volumes[0] && !prepared.Valid(next, new Route[8]));
            prepared = new(next, Left, Air);
        }
        var extra = r.Connect(A, B, new(1));
        r.SetPath(extra, new(Air, 7));
        Changed();
        r.RemoveConnection(extra, out _);
        Changed();
        r.SetPath(Link, new(Air, 9, PathId: 3));
        Changed();
        r.RemovePath(Link, Air, 3);
        Changed();
        r.SetPath(Link, new(Air, 5, Direction.Outgoing));
        Changed();
        r.DetachPortChannel(B, Air);
        Changed();
        r.SetPortChannel(B, new(Air, 4));
        Changed();
        r.Detach(Right, Air);
        Changed();
        r.SetChannel(Right, Air, 2);
        Changed();
        r.SetState(Link, new(0));
        Changed();
        var p = r.RegisterPort(r.Register(6, Door), Door);
        var q = r.RegisterPort(r.Register(7, Door), Door);
        r.SetPath(r.Connect(p, q, new(1)), new(Air, 8));
        Require(prepared.Valid(r.Publish(), new Route[8]));
    }

    private sealed record Aperture(ConnectionId Id, long Stamp, int Bottom, int Top)
    {
        public Reading<bool> Covers(VolumeView view, Route route, int y)
        {
            if (route.Connection != Id || !view.TryGetConnection(Id, out var link) ||
                link.StructuralRevision != Stamp) return Reading<bool>.Absent(Status.Unverified);
            return new(route.Permission != Direction.None && y >= Bottom && y < Top);
        }
    }

    public void Coverage()
    {
        Aperture? previous = null;
        foreach (var (low, high, expected) in new[] { (0,0,"00000"), (0,2000,"11111"),
            (0,1000,"10100"), (1000,2000,"01011") })
        {
            Registry.SetState(Link, new((high - low) / 2000d));
            Registry.SetConnectionGeometry(Link, [new(17, low + high + 1)]);
            var view = Registry.Publish();
            Require(view.TryGetConnection(Link, out var link));
            var aperture = new Aperture(Link, link.StructuralRevision, low, high);
            string actual = "";
            foreach (var (channel, path, y) in new[] { (Air,1,500), (Air,2,1500), (Water,1,50),
                (Smoke,1,1950), (Light,1,1200) })
            {
                Route[] routes = new Route[2];
                int n = view.QueryRoutes(Left, channel, routes);
                var route = routes.Take(n).Single(x => x.Path.PathId == path);
                Require((route.Permission == Direction.Both) == (high > low));
                if (previous != null) Require(previous.Covers(view, route, y).Status == Status.Unverified);
                actual += aperture.Covers(view, route, y).Value ? "1" : "0";
            }
            Require(actual == expected);
            previous = aperture;
        }
    }

    private sealed record Stock(Guid Instance, ConnectionId Link, long Resource, long Revision, double Litres)
    {
        public Reading<double> Read(VolumeView view)
        {
            if (view.Instance != Instance || !view.TryGetConnection(Link, out var c) ||
                !c.Paths.Any(x => x.Channel == Water && x.PathId == 1 && x.ResourceId == Resource))
                return Reading<double>.Absent(Status.Missing);
            return new(Litres);
        }
    }

    public void Pipe()
    {
        var first = Registry.Acquire();
        Require(first.TryGetPort(A, out var port) && port.Volume == Left);
        var stock = new Stock(first.Instance, Link, 5, 1, 1000);
        var held = (first, stock);
        Require(stock.Read(first).Value == 1000);
        Registry.SetState(Link, new(1, Enabled: false));
        var stopped = Registry.Publish();
        Require(stopped.QueryRoutes(Left, Water, [], Direction.Both) == 0 && stock.Read(stopped).Value == 1000);
        Registry.SetState(Link, new(1));
        var resumed = Registry.Publish();
        Require(resumed.QueryRoutes(Left, Water, [], Direction.Both) == 1);
        stock = stock with { Litres = 990, Revision = 2 };
        Require(Registry.Acquire() == resumed && stock.Read(resumed).Value == 990 &&
            held.stock.Read(held.first).Value == 1000);
    }
}
