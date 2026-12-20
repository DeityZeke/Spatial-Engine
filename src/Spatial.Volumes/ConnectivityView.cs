using System.Collections.Immutable;

namespace Spatial.Volumes;

public sealed partial class VolumeView
{
    public Guid History { get; }
    /// <summary>Shared by publications of one live registry. Reloads and forks get a fresh identity.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public Guid Instance { get; }
    public ImmutableArray<Port> Ports { get; }
    public ImmutableArray<Connection> Connections { get; }

    // Sorted by owner then registration ID. Only the published arrays change on rebind or closure.
    private readonly record struct Entry(long Owner, int Index) : IComparable<Entry>
    {
        public int CompareTo(Entry other) =>
            Owner == other.Owner ? Index.CompareTo(other.Index) : Owner.CompareTo(other.Owner);
    }

    private readonly Entry[] byVolume = [], byPort = [], volumePorts = [];
    private readonly (int A, int B)[] endpoints = [];

    internal VolumeView(Guid history)
    {
        History = history;
        Instance = Guid.NewGuid();
        Volumes = [];
        Ports = [];
        Connections = [];
    }

    internal VolumeView(VolumeView previous, long revision, ImmutableArray<Volume> volumes,
        ImmutableArray<Port> ports, ImmutableArray<Connection> connections, bool topologyChanged)
    {
        History = previous.History;
        Instance = previous.Instance;
        Revision = revision;
        Volumes = volumes;
        Ports = ports;
        Connections = connections;
        if (!topologyChanged)
        {
            (byVolume, byPort, volumePorts, endpoints) =
                (previous.byVolume, previous.byPort, previous.volumePorts, previous.endpoints);
            return;
        }

        volumePorts = new Entry[ports.Length];
        for (int i = 0; i < ports.Length; i++) volumePorts[i] = new(ports[i].Volume.Value, i);
        Array.Sort(volumePorts);
        endpoints = new (int, int)[connections.Length];
        byVolume = new Entry[checked(2 * connections.Length)];
        byPort = new Entry[byVolume.Length];
        for (int i = 0; i < connections.Length; i++)
        {
            ref readonly var link = ref connections.ItemRef(i);
            int a = PortIndex(link.A), b = PortIndex(link.B);
            endpoints[i] = (a, b);
            byPort[2 * i] = new(link.A.Value, i);
            byPort[2 * i + 1] = new(link.B.Value, i);
            byVolume[2 * i] = new(ports[a].Volume.Value, i);
            byVolume[2 * i + 1] = new(ports[b].Volume.Value, i);
        }
        Array.Sort(byPort);
        Array.Sort(byVolume);
    }

    private int PortIndex(PortId id)
    {
        if (id.History != History) return -1;
        int lo = 0, hi = Ports.Length;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            long value = Ports.ItemRef(mid).Id.Value;
            if (value == id.Value) return mid;
            if (value < id.Value) lo = mid + 1;
            else hi = mid;
        }
        return -1;
    }

    public bool TryGetPort(PortId id, out Port port)
    {
        int i = PortIndex(id);
        port = i >= 0 ? Ports[i] : default;
        return i >= 0;
    }

    public bool TryGetConnection(ConnectionId id, out Connection connection)
    {
        int lo = 0, hi = id.History == History ? Connections.Length : 0;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            ref readonly var item = ref Connections.ItemRef(mid);
            if (item.Id == id)
            {
                connection = item;
                return true;
            }
            if (item.Id.Value < id.Value) lo = mid + 1;
            else hi = mid;
        }
        connection = default;
        return false;
    }

    private static int Start(Entry[] rows, long owner)
    {
        int lo = 0, hi = rows.Length;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            if (rows[mid].Owner < owner) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }

    /// <summary>Unconnected means no registered relationship. Even a disabled link occupies its endpoints.</summary>
    public int QueryPorts(VolumeId owner, Span<PortId> ids, bool unconnectedOnly = false)
    {
        int total = 0;
        for (int i = Start(volumePorts, owner.Value); i < volumePorts.Length && volumePorts[i].Owner == owner.Value; i++)
        {
            var id = Ports.ItemRef(volumePorts[i].Index).Id;
            if (unconnectedOnly)
            {
                int first = Start(byPort, id.Value);
                if (first < byPort.Length && byPort[first].Owner == id.Value) continue;
            }
            if (total < ids.Length) ids[total] = id;
            total++;
        }
        return total;
    }

    public int QueryConnections(VolumeId volume, Span<ConnectionId> ids, ChannelId? channel = null) =>
        Registered(byVolume, volume.Value, ids, channel);

    public int QueryConnections(PortId port, Span<ConnectionId> ids, ChannelId? channel = null) =>
        port.History == History ? Registered(byPort, port.Value, ids, channel) : 0;

    private int Registered(Entry[] rows, long owner, Span<ConnectionId> ids, ChannelId? channel)
    {
        int total = 0;
        for (int i = Start(rows, owner); i < rows.Length && rows[i].Owner == owner; i++)
        {
            ref readonly var link = ref Connections.ItemRef(rows[i].Index);
            if (channel is { } filter)
            {
                int j = 0;
                while (j < link.Paths.Length && link.Paths[j].Channel.Value < filter.Value) j++;
                if (j == link.Paths.Length || link.Paths[j].Channel != filter) continue;
            }
            if (total < ids.Length) ids[total] = link.Id;
            total++;
        }
        return total;
    }

    private static Direction Reverse(Direction d) => d switch
    {
        Direction.Incoming => Direction.Outgoing,
        Direction.Outgoing => Direction.Incoming,
        _ => d
    };

    private Direction Support(in Port port, ChannelId channel)
    {
        foreach (var binding in port.Channels)
        {
            if (binding.Channel.Value > channel.Value) break;
            if (binding.Channel == channel && TryGet(port.Volume, out var volume) && volume.TryGetChannel(channel, out _))
                return binding.Permission;
        }
        return Direction.None;
    }

    /// <summary>Null selects all registered paths, None selects blocked paths, other masks select any allowed bit.
    /// Returns the full match count even with a short buffer. Neighbors may repeat.</summary>
    public int QueryRoutes(VolumeId volume, ChannelId channel, Span<Route> routes, Direction? direction = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channel.Value);
        if (direction is > Direction.Both) throw new ArgumentOutOfRangeException(nameof(direction));
        int total = 0;
        for (int i = Start(byVolume, volume.Value); i < byVolume.Length && byVolume[i].Owner == volume.Value; i++)
        {
            int index = byVolume[i].Index;
            ref readonly var link = ref Connections.ItemRef(index);
            var (a, b) = endpoints[index];
            ref readonly var left = ref Ports.ItemRef(a);
            ref readonly var right = ref Ports.ItemRef(b);
            bool forward = left.Volume == volume;
            Direction? shared = null;
            foreach (var path in link.Paths)
            {
                if (path.Channel.Value > channel.Value) break;
                if (path.Channel != channel) continue;
                var permit = Direction.None;
                if (link.State is { Connected: true, Enabled: true, Available: true } &&
                    (!path.RequiresOpening || link.State.Openness > 0))
                {
                    shared ??= Support(left, channel) & Reverse(Support(right, channel));
                    permit = shared.Value & path.Permission;
                    if (!forward) permit = Reverse(permit);
                }
                if (direction is { } mask && (mask == Direction.None ? permit != Direction.None : (permit & mask) == 0))
                    continue;
                if (total < routes.Length)
                    routes[total] = new(link.Id, forward ? right.Volume : left.Volume, path, permit);
                total++;
            }
        }
        return total;
    }
}
