using System.Runtime.CompilerServices;
using Spatial.Objects;
using Spatial.Volumes;

internal static class Measurements
{
    private static readonly ChannelId Air = new(1);
    private static readonly Box Opening = new(-1, 0, 0, 1, 2, 1);

    public static void Run(string file)
    {
        using var output = new StreamWriter(file);
        Discovery bench = new(output);
        Console.WriteLine($"Port {Unsafe.SizeOf<Port>()}, Connection {Unsafe.SizeOf<Connection>()}, " +
            $"PortChannel {Unsafe.SizeOf<PortChannel>()}, Pathway {Unsafe.SizeOf<Pathway>()}");
        bench.Run(false);
        using var discard = new StreamWriter(Stream.Null);
        for (int i = 0; i < 3; i++)
        {
            Graph(new Discovery(discard), "chain", 128, 1);
            Graph(new Discovery(discard), "sparse", 128, 8);
            Thread.Sleep(150);
        }
        foreach (int n in new[] { 16, 1024, 16384 })
        {
            foreach (var name in new[] { "empty", "chain", "cycle", "hub", "parallel", "sparse" })
                Graph(bench, name, n, name == "sparse" ? 8 : 1);
            if (n == 1024)
                foreach (int count in new[] { 4, 8 }) Graph(bench, "chain", n, count);
        }
        foreach (int extent in new[] { 32, 64, 1000000000 }) Graph(bench, "workshop" + extent, 16, 4, extent);
        foreach (int n in new[] { 1024, 16384 }) Graph(bench, "workshop1000000000", n, 4, 1000000000);
    }

    // Logical published payload, excluding allocator, object headers, writer and scratch.
    private static long Backing(VolumeView view) =>
        view.Volumes.Sum(v => 104L + 16L * (v.Geometry.Length + v.Channels.Length)) +
        view.Ports.Sum(p => (long)Unsafe.SizeOf<Port>() + 16 + 16 * p.Geometry.Length + Unsafe.SizeOf<PortChannel>() * p.Channels.Length) +
        view.Connections.Sum(c => (long)Unsafe.SizeOf<Connection>() + 72 + 16 * c.Geometry.Length + Unsafe.SizeOf<Pathway>() * c.Paths.Length);

    private static void Graph(Discovery bench, string name, int n, int channels, int extent = 0)
    {
        var world = new VolumeRegistry();
        var rooms = new VolumeId[n];
        var ports = new PortId[n];
        int focus = name == "chain" || name == "cycle" || name == "sparse" ? 1 : 0;
        var request = new ChannelId(channels);
        ConnectionId door = default;

        void Register()
        {
            world = new();
            void Room(int i)
            {
                long x = i == 0 ? -8 : i == 1 ? 0 : 10L * i;
                Box box = extent > 0 && i == 15 ? new(-extent, -4, -4, 0, 8, 8) : new(x, 0, 0, x + 8, 4, 4);
                var v = rooms[i] = world.Register(1, box);
                if (name == "empty") return;
                var aperture = extent > 0 && i > 2 ? new Box(x, 0, 0, x + 1, 2, 1) : Opening;
                var p = ports[i] = world.RegisterPort(v, aperture);
                for (int k = 1; k <= channels; k++)
                {
                    world.SetChannel(v, new(k), i + 1);
                    world.SetPortChannel(p, new(new(k), i + 1));
                }
            }
            for (int i = 0; i < (extent > 0 ? 16 : n); i++) Room(i);
            if (name == "empty") return;
            void Join(int a, int b)
            {
                var id = world.Connect(ports[a], ports[b], new(1));
                if (a == 0 && b == 1) door = id;
                int count = name == "sparse" && b % 8 != 1 ? 1 : channels;
                for (int k = 1; k <= count; k++) world.SetPath(id, new(new(k), id.Value));
            }
            if (extent > 0)
            {
                Join(0, 1); Join(0, 1); Join(0, 2);
                for (int i = 16; i < n; i++) Room(i);
                for (int i = 17; i < n; i++) Join(i - 1, i);
            }
            else
            {
                for (int i = 1; i < n; i++)
                    Join(name is "hub" or "parallel" ? 0 : i - 1, name == "parallel" ? 1 : i);
                if (name == "cycle") Join(n - 1, 0);
            }
        }
        Register();
        var view = world.Publish();
        int degree = view.QueryConnections(rooms[focus], []);
        int links = view.Connections.Length;
        long backing = Backing(view);
        int copies = n + view.Ports.Length + links;
        int iterations = Math.Clamp(10000 / n, 5, 128);
        void Measure(string op, int runs, Func<long> action, int copied = 0, long retained = 0, int history = 0) =>
            bench.Measure(name, n, op, runs, action, links, degree, name == "empty" ? 0 : channels, copied, backing, retained, history);

        Measure("stage", iterations, () => { Register(); return rooms[^1].Value; });
        Measure("build", iterations, () => { Register(); return world.Publish().Revision; }, copies);
        view = world.Acquire();
        var ids = new ConnectionId[degree];
        var routes = new Route[degree];
        int attempts = Math.Clamp(150000 / Math.Max(1, degree), 12, 30000);
        long Local() => view.QueryConnections(rooms[focus], ids);
        long Paths() => view.QueryRoutes(rooms[focus], request, routes, Direction.Both);
        Measure("local", attempts, Local);
        Measure("routes", attempts, Paths);
        Measure("unchanged", 20000, () => world.Publish().Revision);
        if (name == "empty") return;
        var expected = view.Connections.Where(c => c.A == ports[focus] || c.B == ports[focus]).ToArray();
        if (Local() != expected.Length || !ids.SequenceEqual(expected.Select(c => c.Id)) ||
            Paths() != expected.Count(c => c.Paths.Any(p => p.Channel == request)))
            throw new InvalidDataException("Adjacency mismatch");
        if (extent > 0 && (routes.Length != 3 || routes[0].Neighbor != rooms[1] ||
            routes[1].Neighbor != rooms[1] || routes[2].Neighbor != rooms[2] ||
            !ids.Select(i => i.Value - rooms[0].Value).SequenceEqual(new long[] { 160, 165, 170 })))
            throw new InvalidDataException("Expanded workshop changed");
        long Scan()
        {
            int total = 0;
            foreach (ref readonly var c in view.Connections.AsSpan())
                if (c.A == ports[focus] || c.B == ports[focus]) ids[total++] = c.Id;
            return total;
        }
        Measure("global", Math.Clamp(1000000 / n, 16, 30000), Scan);
        if (name != "chain" || channels != 1) return;
        bool open = true;
        long Toggle()
        {
            open = !open;
            return world.SetState(door, new(open ? 1 : 0)) ? 1 : 0;
        }
        Measure("toggle", 5000, Toggle);
        world.Publish();
        int edits = Math.Clamp(120000 / n, 32, 512);
        foreach (int count in new[] { 0, 1, 8 })
        {
            VolumeView[] held = new VolumeView[count];
            int next = 0;
            long Step()
            {
                if (count != 0) held[next++ % count] = world.Acquire();
                Toggle();
                return world.Publish().Revision;
            }
            Measure("togglePublish", edits, Step, links, (long)count * links * Unsafe.SizeOf<Connection>(), count);
            GC.KeepAlive(held);
        }
        // A single changed row still copies its entire category. Topology edits also regenerate adjacency.
        long key = 2;
        Measure("rebindPublish", edits, () =>
        {
            world.SetPath(door, new(Air, ++key));
            return world.Publish().Revision;
        }, links);
        void Pair(string label, Func<long> add, Func<long> remove, int size)
        {
            // Prepare the opposite state outside each measured interval.
            foreach (bool creating in new[] { true, false })
            {
                Func<long> work = creating ? add : remove;
                Func<long> reset = creating ? remove : add;
                if (!creating) add();
                bench.Measure(name, n, (creating ? "add" : "remove") + label, iterations, work,
                    links, degree, channels, creating ? size + 1 : size, backing, reset: reset);
                if (!creating) remove();
            }
        }
        PortId extra = default;
        ConnectionId other = default;
        Pair("Port", () => { extra = world.RegisterPort(rooms[0], Opening); return world.Publish().Revision; },
            () => { world.RemovePort(extra); return world.Publish().Revision; }, n);
        Pair("Link", () => { other = world.Connect(ports[0], ports[1], new(1)); return world.Publish().Revision; },
            () => { world.RemoveConnection(other, out _); return world.Publish().Revision; }, links);
        var tiny = world.RegisterPort(rooms[0], Opening);
        var local = world.Connect(tiny, ports[1], new(1));
        world.Publish();
        Measure("rebuild", iterations, () =>
        {
            world.RemoveConnection(local, out _);
            world.RemovePort(tiny);
            tiny = world.RegisterPort(rooms[0], Opening);
            local = world.Connect(tiny, ports[1], new(1));
            return world.Publish().Revision;
        }, n + links + 2);
        byte[] data = VolumeRegistry.Save(view);
        Measure("save", iterations, () => VolumeRegistry.Save(view).Length);
        Measure("reload", iterations, () => VolumeRegistry.Load(data).Acquire().Revision, copies);
    }
}
