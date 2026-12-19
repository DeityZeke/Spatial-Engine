using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Spatial.Volumes;

public sealed partial class VolumeRegistry
{
    private sealed record Archive(int Format, Guid History, long Revision, ImmutableArray<Volume> Volumes,
        ImmutableArray<Port> Ports, ImmutableArray<Connection> Connections);
    private sealed record Original(long Revision, ImmutableArray<Volume> Volumes);

    private static readonly JsonSerializerOptions Strict = new()
    {
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowDuplicateProperties = false
    };

    /// <summary>Save a single publication, excluding external payloads.</summary>
    public static byte[] Save(VolumeView view) => JsonSerializer.SerializeToUtf8Bytes(
        new Archive(2, view.History, view.Revision, view.Volumes, view.Ports, view.Connections), Strict);

    /// <summary>Build a separate validated history. Accept the unversioned EF.4A sample as volume-only input.</summary>
    public static VolumeRegistry Load(ReadOnlySpan<byte> json)
    {
        var reader = new Utf8JsonReader(json);
        bool versioned = false;
        while (reader.Read())
            if (reader is { CurrentDepth: 1, TokenType: JsonTokenType.PropertyName } && reader.ValueTextEquals("Format"))
            {
                versioned = true;
                break;
            }
        if (!versioned)
        {
            var original = JsonSerializer.Deserialize<Original>(json, Strict) ?? throw new JsonException();
            if (original.Volumes.IsDefault) throw new InvalidDataException("Missing volumes.");
            return Restore(original.Revision, original.Volumes);
        }

        var saved = JsonSerializer.Deserialize<Archive>(json, Strict) ?? throw new JsonException();
        if (saved.Format != 2 || saved.History == Guid.Empty || saved.Volumes.IsDefault ||
            saved.Ports.IsDefault || saved.Connections.IsDefault)
            throw new InvalidDataException("Unsupported or incomplete volume archive.");

        var result = RestoreVolumes(saved.Revision, saved.Volumes, saved.History);
        var ids = saved.Volumes.Select(v => v.Id.Value).ToHashSet();
        void CheckId(Guid history, long value, long structure, long membership)
        {
            if (history != saved.History || value <= 0 || !ids.Add(value) ||
                structure < value || membership < value || structure > saved.Revision || membership > saved.Revision)
                throw new InvalidDataException("Invalid registration identity or revision.");
        }

        foreach (var port in saved.Ports)
        {
            CheckId(port.Id.History, port.Id.Value, port.StructuralRevision, port.MembershipRevision);
            if (!result.staged.ContainsKey(port.Volume.Value) || port.Volume.Value >= port.Id.Value ||
                port.Channels.IsDefault || port.Geometry.IsDefault)
                throw new InvalidDataException("Invalid port owner or associations.");
            port.Bounds.Validate();
            long last = 0;
            foreach (var binding in port.Channels)
            {
                Validate(binding.Channel, binding.ResourceId, binding.Permission);
                if (binding.Channel.Value <= last) throw new InvalidDataException("Invalid port channel order.");
                last = binding.Channel.Value;
            }
            result.Add(port with { Geometry = CanonicalGeometry(port.Geometry.AsSpan()) });
        }
        foreach (var link in saved.Connections)
        {
            CheckId(link.Id.History, link.Id.Value, link.StructuralRevision, link.MembershipRevision);
            if (link.Geometry.IsDefault || link.Paths.IsDefault ||
                link.A.History != saved.History || link.B.History != saved.History ||
                !result.ports.TryGetValue(link.A.Value, out var a) || !result.ports.TryGetValue(link.B.Value, out var b) ||
                link.A.Value >= link.Id.Value || link.B.Value >= link.Id.Value || a.Volume == b.Volume)
                throw new InvalidDataException("Invalid connection endpoints or associations.");
            Validate(link.State);
            (long, long) last = default;
            foreach (var path in link.Paths)
            {
                Validate(path.Channel, path.ResourceId, path.Permission, path.PathId);
                var key = (path.Channel.Value, path.PathId);
                if (key.CompareTo(last) <= 0) throw new InvalidDataException("Invalid pathway order.");
                last = key;
            }
            result.Add(link with { Geometry = CanonicalGeometry(link.Geometry.AsSpan()) });
        }
        // Rebuild derived indexes without consuming an edit stamp, even at long.MaxValue.
        if (result.topologyChanged)
        {
            result.current = new VolumeView(result.current, saved.Revision, result.current.Volumes,
                [.. result.ports.Values], [.. result.connections.Values], true);
            result.topologyChanged = result.portsChanged = result.connectionsChanged = false;
        }
        return result;
    }
}
