using System.Collections.Immutable;
using System.Diagnostics.CodeAnalysis;
using Spatial.Objects;

namespace Spatial.Volumes;

/// <summary>Positive identity scoped to one registry history. Never reused in that history.</summary>
public readonly record struct VolumeId(long Value);

/// <summary>Application-defined channel, independent of volume ownership.</summary>
public readonly record struct ChannelId(long Value);

/// <summary>A geometric contributor and its external structural revision.</summary>
public readonly record struct GeometryRef(long PieceId, long Revision);

/// <summary>The channel owner resolves ResourceId and controls the resource's lifetime.</summary>
public readonly record struct ChannelBinding(ChannelId Channel, long ResourceId);

/// <summary>Immutable registration metadata. Bounds supply candidates for exact geometry tests.</summary>
public sealed record Volume(
    VolumeId Id, long OwnerId, Box Bounds, ImmutableArray<GeometryRef> Geometry,
    ImmutableArray<ChannelBinding> Channels, long StructuralRevision, long MembershipRevision)
{
    public bool TryGetChannel(ChannelId channel, out long resourceId)
    {
        foreach (var binding in Channels)
        {
            if (binding.Channel == channel)
            {
                resourceId = binding.ResourceId;
                return true;
            }
        }
        resourceId = default;
        return false;
    }
}

/// <summary>A coherent publication. Holding it retains metadata only, never external payloads.</summary>
public sealed class VolumeView
{
    public long Revision { get; }
    public ImmutableArray<Volume> Volumes { get; }

    internal VolumeView(long revision, IEnumerable<Volume> volumes)
    {
        Revision = revision;
        Volumes = [.. volumes];
    }

    public bool TryGet(VolumeId id, [NotNullWhen(true)] out Volume? volume)
    {
        int lo = 0, hi = Volumes.Length;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            var item = Volumes[mid];
            if (item.Id == id)
            {
                volume = item;
                return true;
            }
            if (item.Id.Value < id.Value) lo = mid + 1;
            else hi = mid;
        }
        volume = null;
        return false;
    }

    /// <summary>
    /// Write overlapping volume IDs in ascending order, optionally requiring channel membership.
    /// Return the full match count even if the caller supplied a short or empty buffer.
    /// </summary>
    public int Query(Box bounds, Span<VolumeId> ids, ChannelId? channel = null)
    {
        bounds.Validate();
        int count = 0;
        foreach (var volume in Volumes)
        {
            if (!volume.Bounds.Overlaps(bounds)) continue;
            if (channel is { } filter && !volume.TryGetChannel(filter, out _)) continue;
            if (count < ids.Length) ids[count] = volume.Id;
            count++;
        }
        return count;
    }
}
