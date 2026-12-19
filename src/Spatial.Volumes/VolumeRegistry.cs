using System.Collections.Immutable;
using Spatial.Objects;

namespace Spatial.Volumes;

/// <summary>
/// One serialized writer, concurrent readers. Publish after staging related edits.
/// The registry owns registrations, application stores own geometry and channel data.
/// </summary>
public sealed partial class VolumeRegistry
{
    private readonly SortedDictionary<long, Volume> staged = new();
    private VolumeView current;
    private bool volumesChanged;
    private long revision;

    public VolumeRegistry() : this(Guid.NewGuid()) { }
    private VolumeRegistry(Guid history) => current = new VolumeView(history);

    public VolumeView Acquire() => Volatile.Read(ref current);

    public VolumeView Publish()
    {
        if (current.Revision == revision) return current;
        var next = new VolumeView(current, revision,
            volumesChanged ? [.. staged.Values] : current.Volumes,
            portsChanged ? [.. ports.Values] : current.Ports,
            connectionsChanged ? [.. connections.Values] : current.Connections, topologyChanged);
        Volatile.Write(ref current, next);
        volumesChanged = portsChanged = connectionsChanged = topologyChanged = false;
        return next;
    }

    /// <summary>Allocate from the same monotonic sequence as edits. Gaps are expected.</summary>
    public VolumeId Register(long ownerId, Box bounds, ReadOnlySpan<GeometryRef> geometry = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(ownerId);
        bounds.Validate();
        var pieces = CanonicalGeometry(geometry);
        long stamp = checked(revision + 1);
        VolumeId id = new(stamp);
        staged.Add(stamp, new Volume(id, ownerId, bounds, pieces, [], stamp, stamp));
        volumesChanged = true;
        revision = stamp;
        return id;
    }

    public bool Remove(VolumeId id)
    {
        if (!staged.ContainsKey(id.Value)) return false;
        RequireUnused(id.Value);
        long stamp = checked(revision + 1);
        staged.Remove(id.Value);
        volumesChanged = true;
        revision = stamp;
        return true;
    }

    public bool SetBounds(VolumeId id, Box bounds)
    {
        bounds.Validate();
        var volume = staged[id.Value];
        if (bounds == volume.Bounds) return false;
        return SetStructure(volume, bounds, volume.Geometry);
    }

    /// <summary>Replace the whole set, including piece revisions for edits within unchanged bounds.</summary>
    public bool SetGeometry(VolumeId id, ReadOnlySpan<GeometryRef> geometry)
    {
        var volume = staged[id.Value];
        var pieces = CanonicalGeometry(geometry);
        if (volume.Geometry.AsSpan().SequenceEqual(pieces.AsSpan())) return false;
        return SetStructure(volume, volume.Bounds, pieces);
    }

    /// <summary>Attach or rebind one channel without modifying other memberships.</summary>
    public bool SetChannel(VolumeId id, ChannelId channel, long resourceId)
    {
        var volume = staged[id.Value];
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channel.Value);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(resourceId);
        var entries = volume.Channels;
        int i = 0;
        while (i < entries.Length && entries[i].Channel.Value < channel.Value) i++;
        var binding = new ChannelBinding(channel, resourceId);
        if (i < entries.Length && entries[i].Channel == channel)
        {
            if (entries[i] == binding) return false;
            return SetMembership(volume, entries.SetItem(i, binding));
        }
        return SetMembership(volume, entries.Insert(i, binding));
    }

    public bool Detach(VolumeId id, ChannelId channel)
    {
        var volume = staged[id.Value];
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channel.Value);
        for (int i = 0; i < volume.Channels.Length; i++)
            if (volume.Channels[i].Channel == channel)
                return SetMembership(volume, volume.Channels.RemoveAt(i));
        return false;
    }

    private bool SetMembership(Volume volume, ImmutableArray<ChannelBinding> channels)
    {
        long stamp = checked(revision + 1);
        staged[volume.Id.Value] = volume with { Channels = channels, MembershipRevision = stamp };
        volumesChanged = true;
        revision = stamp;
        return true;
    }

    private bool SetStructure(Volume volume, Box bounds, ImmutableArray<GeometryRef> geometry)
    {
        long stamp = checked(revision + 1);
        staged[volume.Id.Value] = volume with { Bounds = bounds, Geometry = geometry, StructuralRevision = stamp };
        volumesChanged = true;
        revision = stamp;
        return true;
    }

    private static ImmutableArray<GeometryRef> CanonicalGeometry(ReadOnlySpan<GeometryRef> geometry)
    {
        var pieces = ImmutableArray.Create(geometry).Sort(static (a, b) => a.PieceId.CompareTo(b.PieceId));
        long last = 0;
        foreach (var piece in pieces)
        {
            if (piece.PieceId <= last || piece.Revision < 0)
                throw new ArgumentException("Expected distinct positive piece IDs and nonnegative revisions.", nameof(geometry));
            last = piece.PieceId;
        }
        return pieces;
    }

    /// <summary>
    /// Restore one complete publication. Persist its revision even when every volume was removed.
    /// The caller supplies the corresponding external owner and resource namespaces.
    /// </summary>
    public static VolumeRegistry Restore(long revision, IEnumerable<Volume> volumes) =>
        RestoreVolumes(revision, volumes, Guid.NewGuid());

    private static VolumeRegistry RestoreVolumes(long revision, IEnumerable<Volume> volumes, Guid history)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(revision);
        ArgumentNullException.ThrowIfNull(volumes);
        var registry = new VolumeRegistry(history);
        foreach (var v in volumes)
        {
            if (v is null || v.Id.Value <= 0 || v.OwnerId <= 0 ||
                v.StructuralRevision < v.Id.Value || v.StructuralRevision > revision ||
                v.MembershipRevision < v.Id.Value || v.MembershipRevision > revision ||
                v.Geometry.IsDefault || v.Channels.IsDefault)
                throw new ArgumentException("Invalid volume or revision.", nameof(volumes));
            v.Bounds.Validate();
            var pieces = CanonicalGeometry(v.Geometry.AsSpan());
            long last = 0;
            foreach (var binding in v.Channels)
            {
                if (binding.Channel.Value <= last || binding.ResourceId <= 0)
                    throw new ArgumentException("Expected unique ascending channels and positive resource IDs.", nameof(volumes));
                last = binding.Channel.Value;
            }
            registry.staged.Add(v.Id.Value, v with { Geometry = pieces });
        }
        registry.revision = revision;
        registry.volumesChanged = true;
        registry.Publish();
        return registry;
    }
}
