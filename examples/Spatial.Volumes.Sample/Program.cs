using System.Text.Json;
using Spatial.Objects;
using Spatial.Volumes;

if (args is ["measure", var output])
{
    Measurements.Run(output);
    return;
}
QuickStart.Run();

// The building owner uses millimetres. The thermal consumer owns its own labels.
var registry = new VolumeRegistry();
ChannelId thermal = new(1);
var labels = new Dictionary<long, string> { [17] = "Workshop" };
GeometryRef[] panels = Enumerable.Range(1, 20).Select(i => new GeometryRef(i, 0)).ToArray();
var room = registry.Register(42, new Box(0, 0, 0, 6000, 3000, 4000), panels);
var adjacent = registry.Register(42, new Box(6000, 0, 0, 9000, 3000, 4000), [panels[0]]);
var region = registry.Register(8, new Box(4000, -500, 500, 8000, 4000, 3500));
var empty = registry.Publish();

Box probe = new(5999, 1000, 1000, 6001, 1001, 1001);
Span<VolumeId> matches = stackalloc VolumeId[3];
Require(empty.Query(probe, matches) == 3 && empty.Query(probe, matches, thermal) == 0);

registry.SetChannel(room, thermal, 17);
var occupied = registry.Publish();
Require(occupied.Query(probe, matches, thermal) == 1 && matches[0] == room);
if (!occupied.TryGet(room, out var registration) || !registration.TryGetChannel(thermal, out long key))
    throw new InvalidDataException("Missing room association");
Console.WriteLine($"{labels[key]} has {registration.Geometry.Length} independently identified panels.");

// Revise a shared panel in both rooms before exposing either change.
panels[0] = new GeometryRef(1, 1);
registry.SetGeometry(room, panels);
registry.SetGeometry(adjacent, [panels[0]]);
registry.Remove(region);
var edited = registry.Publish();
Require(edited.Query(probe, matches) == 2 && occupied.Query(probe, matches) == 3);
Require(registration.Geometry[0].Revision == 0 && edited.Volumes[0].Geometry[0].Revision == 1);

// This application saves the registry metadata. Resource payloads have separate owners.
byte[] data = JsonSerializer.SerializeToUtf8Bytes(new Save(edited.Revision, edited.Volumes.ToArray()));
var save = JsonSerializer.Deserialize<Save>(data)!;
var loaded = VolumeRegistry.Restore(save.Revision, save.Volumes);
Require(loaded.Acquire().TryGet(room, out var restored) && restored.TryGetChannel(thermal, out key) && labels[key] == "Workshop");
Require(loaded.Register(8, probe).Value > region.Value);
Console.WriteLine("PASS overlapping discovery, shared panel edit, held metadata and identity after reload");
Workshop.Run(VolumeRegistry.Load(data), room, adjacent, panels);

static void Require(bool condition)
{
    if (!condition) throw new InvalidDataException("Volume contract failed");
}

record Save(long Revision, Volume[] Volumes);
