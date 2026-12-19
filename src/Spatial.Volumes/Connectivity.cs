using System.Collections.Immutable;
using System.Text.Json.Serialization;
using Spatial.Objects;

namespace Spatial.Volumes;

public readonly record struct PortId(long Value, Guid History);
public readonly record struct ConnectionId(long Value, Guid History);

/// <summary>Relative to the port, to endpoint A for a pathway, or to the querying volume for a route.</summary>
[Flags]
public enum Direction : byte { None = 0, Incoming = 1, Outgoing = 2, Both = 3 }

public readonly record struct PortChannel(ChannelId Channel, long ResourceId,
    [property: JsonRequired] Direction Permission = Direction.Both);

/// <summary>PathId is local to this connection and channel. ResourceId resolves in that channel's store.</summary>
public readonly record struct Pathway(ChannelId Channel, long ResourceId,
    [property: JsonRequired] Direction Permission = Direction.Both,
    [property: JsonRequired] long PathId = 1, [property: JsonRequired] bool RequiresOpening = true);

/// <summary>Openness is a physical hint. A positive value does not prove usable area at any point.</summary>
public readonly record struct ConnectionState(double Openness, [property: JsonRequired] bool Connected = true,
    [property: JsonRequired] bool Enabled = true, [property: JsonRequired] bool Available = true);

public readonly record struct Port(PortId Id, VolumeId Volume, Box Bounds, ImmutableArray<GeometryRef> Geometry,
    ImmutableArray<PortChannel> Channels, long StructuralRevision, long MembershipRevision);

public readonly record struct Connection(ConnectionId Id, PortId A, PortId B, ConnectionState State,
    ImmutableArray<GeometryRef> Geometry, ImmutableArray<Pathway> Paths, long StructuralRevision, long MembershipRevision);

/// <summary>One candidate. Permission is structural only. None includes missing endpoint membership.</summary>
public readonly record struct Route(ConnectionId Connection, VolumeId Neighbor, Pathway Path, Direction Permission);

public sealed partial class VolumeRegistry
{
    private readonly SortedDictionary<long, Port> ports = new();
    private readonly SortedDictionary<long, Connection> connections = new();
    // Only owners with dependents appear. All identities use the same allocation sequence.
    private readonly Dictionary<long, int> dependents = new();
    private bool portsChanged, connectionsChanged, topologyChanged;

    private void RequireUnused(long id)
    {
        if (dependents.ContainsKey(id))
            throw new InvalidOperationException("Detach dependent connections or ports first.");
    }

    private void Count(long owner, int delta)
    {
        int count = dependents.GetValueOrDefault(owner) + delta;
        if (count == 0) dependents.Remove(owner);
        else dependents[owner] = count;
    }

    private Port Find(PortId id) => id.History == current.History ? ports[id.Value] : throw new KeyNotFoundException();
    private Connection Find(ConnectionId id) => id.History == current.History ? connections[id.Value] : throw new KeyNotFoundException();

    public PortId RegisterPort(VolumeId owner, Box bounds, ReadOnlySpan<GeometryRef> geometry = default)
    {
        if (!staged.ContainsKey(owner.Value)) throw new KeyNotFoundException("Missing volume.");
        bounds.Validate();
        long stamp = checked(revision + 1);
        PortId id = new(stamp, current.History);
        Add(new Port(id, owner, bounds, CanonicalGeometry(geometry), [], stamp, stamp));
        revision = stamp;
        return id;
    }

    private void Add(Port port)
    {
        ports.Add(port.Id.Value, port);
        Count(port.Volume.Value, 1);
        topologyChanged = portsChanged = true;
    }

    public bool RemovePort(PortId id)
    {
        if (id.History != current.History || !ports.TryGetValue(id.Value, out var port)) return false;
        RequireUnused(id.Value);
        long stamp = checked(revision + 1);
        ports.Remove(id.Value);
        Count(port.Volume.Value, -1);
        topologyChanged = portsChanged = true;
        revision = stamp;
        return true;
    }

    /// <summary>Each call intentionally creates a distinct relationship, even at identical endpoints.</summary>
    public ConnectionId Connect(PortId a, PortId b, ConnectionState state, ReadOnlySpan<GeometryRef> geometry = default)
    {
        if (Find(a).Volume == Find(b).Volume) throw new ArgumentException("Endpoints must belong to distinct volumes.");
        Validate(state);
        long stamp = checked(revision + 1);
        ConnectionId id = new(stamp, current.History);
        Add(new Connection(id, a, b, state, CanonicalGeometry(geometry), [], stamp, stamp));
        revision = stamp;
        return id;
    }

    private void Add(Connection link)
    {
        connections.Add(link.Id.Value, link);
        Count(link.A.Value, 1);
        Count(link.B.Value, 1);
        topologyChanged = connectionsChanged = true;
    }

    /// <summary>Returns the final staged metadata for the owner to settle or retain external state.</summary>
    public bool RemoveConnection(ConnectionId id, out Connection removed)
    {
        removed = default;
        if (id.History != current.History || !connections.TryGetValue(id.Value, out removed)) return false;
        long stamp = checked(revision + 1);
        connections.Remove(id.Value);
        Count(removed.A.Value, -1);
        Count(removed.B.Value, -1);
        topologyChanged = connectionsChanged = true;
        revision = stamp;
        return true;
    }

    private static void Validate(ConnectionState state)
    {
        if (!double.IsFinite(state.Openness) || state.Openness is < 0 or > 1)
            throw new ArgumentOutOfRangeException(nameof(state));
    }

    private static void Validate(ChannelId channel, long resource, Direction permission, long path = 1)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channel.Value);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(resource);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(path);
        if ((permission & ~Direction.Both) != 0) throw new ArgumentOutOfRangeException(nameof(permission));
    }

    private bool Update(Port port, bool membership)
    {
        long stamp = checked(revision + 1);
        ports[port.Id.Value] = membership ? port with { MembershipRevision = stamp } : port with { StructuralRevision = stamp };
        portsChanged = true;
        revision = stamp;
        return true;
    }

    private bool Update(Connection link, bool membership)
    {
        long stamp = checked(revision + 1);
        connections[link.Id.Value] = membership ? link with { MembershipRevision = stamp } : link with { StructuralRevision = stamp };
        connectionsChanged = true;
        revision = stamp;
        return true;
    }

    public bool SetPortGeometry(PortId id, Box bounds, ReadOnlySpan<GeometryRef> geometry)
    {
        var port = Find(id);
        bounds.Validate();
        var next = CanonicalGeometry(geometry);
        if (bounds == port.Bounds && port.Geometry.AsSpan().SequenceEqual(next.AsSpan())) return false;
        return Update(port with { Bounds = bounds, Geometry = next }, false);
    }

    public bool SetConnectionGeometry(ConnectionId id, ReadOnlySpan<GeometryRef> geometry)
    {
        var link = Find(id);
        var next = CanonicalGeometry(geometry);
        if (link.Geometry.AsSpan().SequenceEqual(next.AsSpan())) return false;
        return Update(link with { Geometry = next }, false);
    }

    public bool SetState(ConnectionId id, ConnectionState state)
    {
        var link = Find(id);
        Validate(state);
        return link.State != state && Update(link with { State = state }, false);
    }

    public bool SetPortChannel(PortId id, PortChannel binding)
    {
        var port = Find(id);
        Validate(binding.Channel, binding.ResourceId, binding.Permission);
        var entries = port.Channels;
        int i = 0;
        while (i < entries.Length && entries[i].Channel.Value < binding.Channel.Value) i++;
        if (i < entries.Length && entries[i] == binding) return false;
        var next = i < entries.Length && entries[i].Channel == binding.Channel
            ? entries.SetItem(i, binding) : entries.Insert(i, binding);
        return Update(port with { Channels = next }, true);
    }

    public bool DetachPortChannel(PortId id, ChannelId channel)
    {
        var port = Find(id);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channel.Value);
        for (int i = 0; i < port.Channels.Length; i++)
            if (port.Channels[i].Channel == channel)
                return Update(port with { Channels = port.Channels.RemoveAt(i) }, true);
        return false;
    }

    public bool SetPath(ConnectionId id, Pathway path)
    {
        var link = Find(id);
        Validate(path.Channel, path.ResourceId, path.Permission, path.PathId);
        var paths = link.Paths;
        int i = 0;
        while (i < paths.Length && (paths[i].Channel.Value < path.Channel.Value ||
            paths[i].Channel == path.Channel && paths[i].PathId < path.PathId)) i++;
        if (i < paths.Length && paths[i] == path) return false;
        var next = i < paths.Length && paths[i].Channel == path.Channel && paths[i].PathId == path.PathId
            ? paths.SetItem(i, path) : paths.Insert(i, path);
        return Update(link with { Paths = next }, true);
    }

    public bool RemovePath(ConnectionId id, ChannelId channel, long pathId = 1)
    {
        var link = Find(id);
        Validate(channel, 1, Direction.None, pathId);
        for (int i = 0; i < link.Paths.Length; i++)
            if (link.Paths[i].Channel == channel && link.Paths[i].PathId == pathId)
                return Update(link with { Paths = link.Paths.RemoveAt(i) }, true);
        return false;
    }
}
