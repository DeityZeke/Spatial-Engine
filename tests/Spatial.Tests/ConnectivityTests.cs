using System.Text.Json;
using System.Text.Json.Nodes;
using Spatial.Objects;
using Spatial.Volumes;
using static Check;
using static Spatial.Volumes.Direction;

internal static class ConnectivityTests
{
    private static readonly ChannelId Air = new(10), Light = new(1000), Water = new(3);
    private static readonly Box Left = new(-8, -2, -4, 0, 4, 6), Right = Left with { X = 0, EndX = 8 };
    private static readonly Box Slot = new(-1, 0, 0, 1, 3, 1);

    private sealed class Pair
    {
        public readonly VolumeRegistry World = new();
        public readonly VolumeId A, B;
        public readonly PortId P, Q;
        public readonly ConnectionId Door;

        public Pair()
        {
            A = World.Register(1, Left);
            B = World.Register(1, Right);
            P = World.RegisterPort(A, Slot);
            Q = World.RegisterPort(B, Slot);
            Door = World.Connect(P, Q, new(1), [new(7, 0)]);
        }

        public void Enable(ChannelId channel)
        {
            World.SetChannel(A, channel, 1);
            World.SetChannel(B, channel, 2);
            World.SetPortChannel(P, new(channel, 3));
            World.SetPortChannel(Q, new(channel, 4));
        }
    }

    private static Connection Get(VolumeView view, ConnectionId id) =>
        view.TryGetConnection(id, out var link) ? link : throw new InvalidOperationException();
    private static Port Get(VolumeView view, PortId id) =>
        view.TryGetPort(id, out var port) ? port : throw new InvalidOperationException();

    public static void Lifetime()
    {
        Pair f = new(), foreign = new();
        var w = f.World;
        var zero = w.Register(8, Left);
        var spare = w.RegisterPort(f.A, Slot);
        var parallel = w.Connect(f.P, f.Q, new(1), [new(7, 0)]);
        var view = w.Publish();
        Equal(0, view.QueryPorts(zero, []));
        Span<PortId> ports = stackalloc PortId[1];
        Equal(2, view.QueryPorts(f.A, ports));
        Equal(f.P, ports[0]);
        Equal(1, view.QueryPorts(f.A, ports, true));
        Equal(spare, ports[0]);
        Span<ConnectionId> links = stackalloc ConnectionId[1];
        Equal(2, view.QueryConnections(f.Q, links));
        Equal(f.Door, links[0]);
        Equal(2, view.QueryConnections(f.A, []));
        Equal(0, view.QueryRoutes(f.A, Air, []));
        Equal(false, view.TryGetPort(foreign.P, out _));
        Equal(false, view.TryGetConnection(foreign.Door, out _));
        Equal(0, view.QueryConnections(foreign.P, []));
        Throws<KeyNotFoundException>(() => w.Connect(foreign.P, f.Q, new(1)));
        Throws<KeyNotFoundException>(() => w.RegisterPort(default, Left));
        Throws<KeyNotFoundException>(() => w.SetState(foreign.Door, new(0)));
        Throws<ArgumentException>(() => w.Connect(f.P, spare, new(1)));
        Throws<ArgumentException>(() => w.Connect(f.P, f.P, new(1)));
        Throws<ArgumentException>(() => w.RegisterPort(f.A, default));
        Throws<ArgumentException>(() => w.SetConnectionGeometry(f.Door, [new(0, 1)]));
        Throws<ArgumentException>(() => w.SetPortGeometry(spare, Slot, [new(3, 2), new(3, 4)]));
        Throws<ArgumentOutOfRangeException>(() => w.SetState(f.Door, new(double.NaN)));
        Throws<ArgumentOutOfRangeException>(() => w.SetPath(f.Door, new(Air, 2, (Direction)4)));
        Throws<InvalidOperationException>(() => w.Remove(f.A));
        Throws<InvalidOperationException>(() => w.RemovePort(f.P));
        Equal(view, w.Publish());
        Equal(true, w.RemoveConnection(f.Door, out _));
        Equal(false, w.RemoveConnection(f.Door, out _));
        Equal(1, w.Publish().QueryConnections(f.P, links));
        Equal(parallel, links[0]);
        w.RemoveConnection(parallel, out _);
        w.RemovePort(f.P);
        Throws<KeyNotFoundException>(() => w.Connect(f.P, f.Q, new(1)));
        w.RemovePort(spare);
        Equal(true, w.Remove(f.A));
        var next = w.Register(1, Left);
        var replacement = w.RegisterPort(next, Slot);
        Equal(false, f.P == replacement);
        Equal(false, w.Publish().TryGetPort(f.P, out _));
        Equal(f.A, Get(view, f.P).Volume);
        Equal(2, view.QueryConnections(f.P, []));
    }

    public static void Permissions()
    {
        Pair f = new();
        var w = f.World;
        w.SetPath(f.Door, new(Air, 102, Incoming, 2));
        w.SetPath(f.Door, new(Air, 101, Outgoing));
        Equal(2, w.Publish().QueryRoutes(f.A, Air, [], None));
        f.Enable(Air);
        f.Enable(Light);
        w.SetPath(f.Door, new(Light, 103, RequiresOpening: false));
        var open = w.Publish();
        Span<Route> r = stackalloc Route[1];
        Equal(2, open.QueryRoutes(f.A, Air, r));
        Equal(Outgoing, r[0].Permission);
        Equal(1, open.QueryRoutes(f.B, Air, r, Outgoing));
        Equal(102L, r[0].Path.ResourceId);
        Equal(f.A, r[0].Neighbor);
        Equal(1, open.QueryConnections(f.A, [], Air));
        Equal(false, w.SetPath(f.Door, new(Air, 101, Outgoing)));
        Equal(false, w.SetPortChannel(f.P, new(Air, 3)));
        Equal(false, w.SetState(f.Door, new(1)));
        Equal(open, w.Publish());
        foreach (double fraction in new[] { .25, 0, 1 })
        {
            w.SetState(f.Door, new(fraction));
            var current = VolumeRegistry.Load(VolumeRegistry.Save(w.Publish())).Acquire();
            Equal(2, current.QueryRoutes(f.B, Air, []));
            Equal(fraction == 0 ? 0 : 2, current.QueryRoutes(f.B, Air, [], Both));
            Equal(1, current.QueryRoutes(f.B, Light, [], Both));
            Equal(3, Get(current, f.Door).Paths.Length);
            Equal(1d, Get(open, f.Door).State.Openness);
        }
        w.Detach(f.B, Air);
        Equal(2, w.Publish().QueryRoutes(f.A, Air, [], None));
        w.SetChannel(f.B, Air, 20);
        w.DetachPortChannel(f.P, Air);
        Equal(2, w.Publish().QueryRoutes(f.A, Air, [], None));
        w.SetPortChannel(f.P, new(Air, 13, Outgoing));
        w.SetPortChannel(f.Q, new(Air, 14, Outgoing));
        Equal(0, w.Publish().QueryRoutes(f.A, Air, [], Both));
        w.SetPortChannel(f.Q, new(Air, 14, Incoming));
        Equal(1, w.Publish().QueryRoutes(f.A, Air, [], Outgoing));
        w.SetPath(f.Door, new(Air, 900, Outgoing));
        Equal(1, w.Publish().QueryRoutes(f.B, Air, r, Incoming));
        Equal(900L, r[0].Path.ResourceId);
        var prior = Get(w.Acquire(), f.Door);
        w.RemovePath(f.Door, Light);
        w.RemovePath(f.Door, Air, 2);
        Equal(0, w.Publish().QueryConnections(f.A, [], Light));
        var now = Get(w.Acquire(), f.Door);
        Equal(prior.StructuralRevision, now.StructuralRevision);
        Equal(true, prior.MembershipRevision < now.MembershipRevision);
        Equal(1, w.Acquire().QueryRoutes(f.A, Air, []));
        w.SetState(f.Door, new(0));
        var closed = w.Publish();
        w.RemoveConnection(f.Door, out _);
        var replacement = w.Connect(f.P, f.Q, new(1));
        Equal(closed, w.Acquire());
        var next = w.Publish();
        Equal(1d, Get(open, f.Door).State.Openness);
        Equal(0d, Get(closed, f.Door).State.Openness);
        Equal(false, next.TryGetConnection(f.Door, out _));
        Equal(true, Get(next, replacement).Paths.IsEmpty);
        Equal(0, next.QueryRoutes(f.A, Air, []));
    }

    public static void Geometry()
    {
        Pair f = new();
        var w = f.World;
        var held = w.Publish();
        // The north-west quadrant lies outside an L-shaped interior. Water stops at Y=1.
        static bool Inside(Box q) => q.X >= -4 || q.Z < 0;
        static bool Submerged(Box q) => Inside(q) && q.Y < 1;
        var outside = new Box(-7, 0, 1, -6, 1, 2);
        Equal(1, held.Query(outside, []));
        Equal(false, Inside(outside));
        var above = outside with { X = -2, EndX = -1, Y = 2, EndY = 3 };
        Equal(true, Inside(above));
        Equal(false, Submerged(above));
        var moved = Slot with { X = -13, EndX = -12 };
        w.SetPortGeometry(f.P, moved, [new(7, 1)]);
        w.SetConnectionGeometry(f.Door, [new(7, 1)]);
        w.SetState(f.Door, new(.5));
        var next = w.Publish();
        Equal(moved, Get(next, f.P).Bounds);
        Equal(Slot, Get(held, f.P).Bounds);
        Equal(true, Get(next, f.P).StructuralRevision > Get(held, f.P).StructuralRevision);
        Equal(0L, Get(held, f.Door).Geometry.Single().Revision);
        Equal(1L, Get(next, f.Door).Geometry.Single().Revision);
        var upper = moved with { Y = 2 };
        Equal(true, moved.Overlaps(upper));
        Equal(false, (moved with { EndY = 1 }).Overlaps(upper));
        w.SetConnectionGeometry(f.Door, []); // panel removed
        w.SetState(f.Door, new(1));
        Equal(true, Get(w.Publish(), f.Door).Geometry.IsEmpty);
        w.SetConnectionGeometry(f.Door, [new(8, 0)]); // filled by another panel
        w.SetState(f.Door, new(0));
        Equal(8L, Get(w.Publish(), f.Door).Geometry[0].PieceId);
    }

    public static void Ownership()
    {
        Pair f = new();
        var w = f.World;
        f.Enable(Water);
        var inventory = new Dictionary<long, int> { [17] = 1000 };
        w.SetPath(f.Door, new(Water, 17));
        var before = w.Publish();
        var retained = (View: before, Litres: inventory[17]);
        inventory[17] -= 10;
        Equal(before, w.Publish());
        foreach (var state in new ConnectionState[] { new(0), new(1, Enabled: false), new(1, Connected: false), new(1, Available: false) })
        {
            w.SetState(f.Door, state);
            var read = w.Publish();
            Equal(1, read.QueryRoutes(f.A, Water, [], None));
            Equal(990, inventory[Get(read, f.Door).Paths.Single().ResourceId]);
        }
        w.SetState(f.Door, new(1));
        var through = w.Register(22, Slot);
        var ambient = w.Register(99, Right);
        PortId Endpoint(VolumeId volume)
        {
            w.SetChannel(volume, Water, 3);
            var port = w.RegisterPort(volume, Slot);
            w.SetPortChannel(port, new(Water, 2));
            return port;
        }
        ConnectionId Join(PortId a, PortId b)
        {
            var id = w.Connect(a, b, new(1));
            w.SetPath(id, new(Water, 8));
            return id;
        }
        var first = Join(f.P, Endpoint(through));
        var second = Join(Endpoint(through), f.Q);
        var boundary = Join(f.Q, Endpoint(ambient));
        var active = w.Publish();
        Equal(2, active.QueryRoutes(f.A, Water, [], Both));
        Equal(2, active.QueryRoutes(through, Water, [], Both));
        Equal(3, active.QueryRoutes(f.B, Water, [], Both));
        w.SetState(second, new(0));
        Equal(1, w.Publish().QueryRoutes(through, Water, [], Both));
        Equal(Get(active, first), Get(w.Acquire(), first));
        Equal(Get(active, boundary), Get(w.Acquire(), boundary));
        w.RemoveConnection(f.Door, out var retired);
        var fresh = w.Connect(f.P, f.Q, new(1));
        var after = w.Publish();
        Equal(990, inventory[retired.Paths.Single().ResourceId]);
        Equal(1000, retained.Litres);
        Equal(false, after.TryGetConnection(f.Door, out _));
        Equal(true, Get(after, fresh).Paths.IsEmpty);
        Equal(17L, Get(retained.View, f.Door).Paths[0].ResourceId);
    }

    public static void Persistence()
    {
        Pair f = new();
        var w = f.World;
        f.Enable(Air);
        w.SetPath(f.Door, new(Air, 31));
        w.SetState(f.Door, new(0));
        var parallel = w.Connect(f.Q, f.P, new(.5));
        var spare = w.RegisterPort(f.B, Slot);
        var retired = w.Connect(f.P, spare, new(0));
        w.RemoveConnection(retired, out _);
        var live = w.Publish();
        var bytes = VolumeRegistry.Save(live);
        var loaded = VolumeRegistry.Load(bytes);
        Equal(true, bytes.SequenceEqual(VolumeRegistry.Save(loaded.Acquire())));
        Equal(2, loaded.Acquire().QueryConnections(f.P, []));
        Equal(.5, Get(loaded.Acquire(), parallel).State.Openness);
        Equal(1, loaded.Acquire().QueryPorts(f.B, [], true));
        Equal(true, loaded.Connect(f.P, spare, new(1)).Value > retired.Value);
        Equal(true, loaded.RegisterPort(f.A, Slot).Value > live.Revision);
        var legacy = JsonSerializer.SerializeToUtf8Bytes(new { live.Revision, live.Volumes });
        var prior = VolumeRegistry.Load(legacy);
        Equal(0, prior.Acquire().Ports.Length);
        Equal(true, prior.RegisterPort(f.A, Slot).Value > live.Revision);

        void Invalid(Action<JsonNode> corrupt)
        {
            var tree = JsonNode.Parse(bytes)!;
            corrupt(tree);
            try { VolumeRegistry.Load(JsonSerializer.SerializeToUtf8Bytes(tree)); }
            catch (Exception ex) when (ex is InvalidDataException or ArgumentException or JsonException) { return; }
            throw new Exception("Accepted an invalid topology");
        }
        Invalid(t => t["Format"] = 3);
        Invalid(t => t.AsObject().Remove("Format"));
        Invalid(t => t["Revision"] = 1);
        Invalid(t => t["Ports"]![0]!["Volume"]!["Value"] = 9999);
        Invalid(t => t["Ports"]![0]!["Id"]!["History"] = Guid.NewGuid());
        Invalid(t => t["Connections"]![0]!["A"]!["Value"] = 9999);
        Invalid(t => t["Connections"]![0]!["B"] = t["Connections"]![0]!["A"]!.DeepClone());
        Invalid(t => t["Connections"]![0]!["State"]!["Openness"] = -1);
        Invalid(t => t["Connections"]![0]!["State"]!.AsObject().Remove("Connected"));
        Invalid(t => t["Connections"]![0]!["Paths"]![0]!["Permission"] = 128);
        Invalid(t => t["Connections"]![0]!["Geometry"]![0]!["Revision"] = -1);
        Invalid(t => t["Ports"]![0]!["Channels"]![0]!["ResourceId"] = 0);
        foreach (string key in new[] { "Connections", "Ports", "Volumes" })
            Invalid(t => t[key]!.AsArray().Add(t[key]![0]!.DeepClone()));
        Equal(live, w.Acquire());
        var exhausted = JsonNode.Parse(bytes)!;
        exhausted["Revision"] = long.MaxValue;
        var full = VolumeRegistry.Load(JsonSerializer.SerializeToUtf8Bytes(exhausted));
        Throws<OverflowException>(() => full.SetState(f.Door, new(1)));
        Throws<OverflowException>(() => full.RemoveConnection(f.Door, out _));
        Equal(0d, Get(full.Acquire(), f.Door).State.Openness);
    }

    public static void Randomized()
    {
        var rng = new Random(42041);
        VolumeRegistry w = new();
        var rooms = Enumerable.Range(0, 9).Select(_ => w.Register(1, Left)).ToArray();
        var ports = rooms.Select(v => w.RegisterPort(v, Slot)).ToArray();
        var member = new bool[rooms.Length];
        var support = new Direction[rooms.Length];
        var oracle = new SortedDictionary<long, (ConnectionId Id, int A, int B, bool Open, Direction? Path)>();
        var held = new Queue<(VolumeView View, byte[] Bytes)>();
        for (int step = 0; step < 600; step++)
        {
            int a = rng.Next(rooms.Length), b = (a + rng.Next(1, rooms.Length)) % rooms.Length;
            int op = rng.Next(8);
            if (oracle.Count == 0 || op < 2)
            {
                var id = w.Connect(ports[a], ports[b], new(1));
                oracle.Add(id.Value, (id, a, b, true, null));
            }
            else if (op == 2)
            {
                member[a] = !member[a];
                if (member[a]) w.SetChannel(rooms[a], Air, 1);
                else w.Detach(rooms[a], Air);
            }
            else if (op == 3)
            {
                support[a] = (Direction)rng.Next(4);
                w.SetPortChannel(ports[a], new(Air, 2, support[a]));
            }
            else
            {
                var e = oracle.Values.ElementAt(rng.Next(oracle.Count));
                if (op == 4) { w.RemoveConnection(e.Id, out _); oracle.Remove(e.Id.Value); }
                else
                {
                    if (op == 5) { e.Open = !e.Open; w.SetState(e.Id, new(e.Open ? 1 : 0)); }
                    else if (op == 6) { e.Path = null; w.RemovePath(e.Id, Air); }
                    else { e.Path = (Direction)rng.Next(4); w.SetPath(e.Id, new(Air, 3, e.Path.Value)); }
                    oracle[e.Id.Value] = e;
                }
            }
            if (step % 3 != 2) continue;
            var view = w.Publish();
            for (int v = 0; v < rooms.Length; v++)
            {
                var actual = new Route[oracle.Count];
                int n = view.QueryRoutes(rooms[v], Air, actual), j = 0;
                foreach (var e in oracle.Values)
                {
                    if (e.Path is not { } d || e.A != v && e.B != v) continue;
                    bool common = e.Open && member[e.A] && member[e.B];
                    bool ab = common && d.HasFlag(Outgoing) && support[e.A].HasFlag(Outgoing) && support[e.B].HasFlag(Incoming);
                    bool ba = common && d.HasFlag(Incoming) && support[e.A].HasFlag(Incoming) && support[e.B].HasFlag(Outgoing);
                    var expected = (ab ? (v == e.A ? Outgoing : Incoming) : None) |
                                   (ba ? (v == e.B ? Outgoing : Incoming) : None);
                    Equal(new Route(e.Id, rooms[v == e.A ? e.B : e.A], new(Air, 3, d), expected), actual[j++]);
                }
                Equal(j, n);
            }
            held.Enqueue((view, VolumeRegistry.Save(view)));
            if (held.Count > 8)
            {
                var old = held.Dequeue();
                Equal(true, old.Bytes.SequenceEqual(VolumeRegistry.Save(old.View)));
            }
        }
    }

    public static void Concurrent()
    {
        Pair f = new();
        var w = f.World;
        f.Enable(Air);
        w.SetPath(f.Door, new(Air, 1));
        var initial = w.Publish();
        using var barrier = new Barrier(4);
        using var replaced = new ManualResetEventSlim();
        var readers = Enumerable.Range(0, 3).Select(readerIndex => Task.Run(() =>
        {
            var old = initial;
            barrier.SignalAndWait();
            for (int i = 0; i < 6000; i++)
            {
                if (i == 1000) Equal(true, replaced.Wait(TimeSpan.FromSeconds(10)));
                var read = w.Acquire();
                if (i >= 1000) Equal(false, read.TryGetConnection(f.Door, out _));
                Equal(true, read.Revision >= old.Revision);
                var link = read.Connections.Single();
                Equal(f.A, Get(read, link.A).Volume);
                Equal(f.B, Get(read, link.B).Volume);
                Equal(link.Paths.Single().ResourceId % 2 == 1, link.State.Openness == 1);
                Equal((int)link.State.Openness, read.QueryRoutes(f.A, Air, [], Both));
                Equal(1, old.QueryConnections(f.A, []));
                old = read;
                if (i % 50 == 0) Thread.Yield();
            }
        })).ToArray();
        barrier.SignalAndWait();
        var door = f.Door;
        var port = f.Q;
        for (int i = 2; i <= 700; i++)
        {
            if (i % 7 == 0)
            {
                w.RemoveConnection(door, out _);
                w.RemovePort(port);
                port = w.RegisterPort(f.B, Slot);
                w.SetPortChannel(port, new(Air, 3));
                door = w.Connect(f.P, port, new(1));
            }
            w.SetState(door, new(i % 2));
            w.SetPath(door, new(Air, i));
            w.Publish();
            if (i == 7) replaced.Set();
        }
        Task.WaitAll(readers);
        Equal(1d, Get(initial, f.Door).State.Openness);
        Equal(false, w.Acquire().TryGetConnection(f.Door, out _));
    }
}
