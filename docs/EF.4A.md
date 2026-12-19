# EF.4A · Spatial volume identity and channel associations

[Library](../src/Spatial.Volumes/VolumeRegistry.cs) · [Published view](../src/Spatial.Volumes/VolumeView.cs) · [Runnable client](../examples/Spatial.Volumes.Sample/Program.cs) · [Tests](../tests/Spatial.Tests/VolumeTests.cs) · [Next checkpoints](../PROJECT_MEMORY/FUTURE_RESEARCH.md#environmentalfoundation)

A volume can exist before any solver, material, observation or geometry contributor exists. The application supplies an owner and a nonempty box. Channels attach independently when their owners have something to expose. The optional .NET 11 library depends only on Spatial.Objects. Its box validation and overlap operations are now public. Existing occupancy, drawing, gameplay and solver code need no reference to Spatial.Volumes.

```powershell
dotnet run -c Release --project examples/Spatial.Volumes.Sample
```

The sample uses millimetres like Windward. Twenty panels describe the workshop, one panel also contributes to a neighbouring room and a separate region overlaps both. A probe crossing the shared boundary finds three spatial candidates. Requiring the thermal channel returns only the workshop. The sample edits the common panel, removes the region and restores metadata from a JSON round trip. The application keeps the external thermal resource.

## Smallest integration

```csharp
using Spatial.Objects;
using Spatial.Volumes;

var volumes = new VolumeRegistry();
var room = volumes.Register(42, new Box(-3000, 0, 0, 3000, 3000, 4000));
var bare = volumes.Publish();

ChannelId heat = new(1);
volumes.SetGeometry(room, [new GeometryRef(77, 1)]);
volumes.SetChannel(room, heat, 17);
var ready = volumes.Publish();

Span<VolumeId> ids = stackalloc VolumeId[8];
var region = new Box(-1, 0, 0, 1, 1, 1);
int total = ready.Query(region, ids, heat);
foreach (var id in ids[..Math.Min(ids.Length, total)])
{
    if (ready.TryGet(id, out var volume) && volume.TryGetChannel(heat, out long resource))
        Console.WriteLine($"Volume {id.Value} uses thermal resource {resource}");
}
```

Use a single view throughout a read. The bare view still has no geometry or channels. If total exceeds capacity, retry with enough space on that same view. An empty span counts all matches. A point on the integer grid can use a unit box where the exclusive endpoint is representable.

## Ownership, discovery and revisions

| Responsibility | Contract |
|---|---|
| Identity | One registry per world history. A positive VolumeId comes from the monotonic edit sequence. IDs can have gaps and never recycle in that history. Different histories may use the same numbers. |
| Writer | The application serializes edits. OwnerId is a positive application key fixed for the registration's lifetime. The host controls access. Removal drops the registration and its links together. Removing an absent ID returns false. Other edits of absent volumes throw. |
| Bounds | Signed 64-bit half-open box in one application-defined coordinate system. Touching faces alone do not overlap. Results are exact for boxes. The geometry owner tests shapes, voids and coverage. No implied material, priority, enclosure, connection or merger. |
| Geometry | Zero or more distinct positive piece IDs with nonnegative external revisions. Several volumes may cite the same piece. SetGeometry takes the complete set and sorts it by ID. Piece edits inside the same box can change structural revision. The application updates all affected registrations before publication. |
| Channels | At most one positive resource key per positive channel ID per volume. The channel owner can point to a collection or share a resource across volumes. SetChannel attaches or replaces a binding. Detach removes one. Each owner chooses storage, units, cadence and sampling. |
| Revisions | Each effective writer change consumes a checked stamp. A new registration initializes both stamps. Bounds or contributor changes advance StructuralRevision. Channel edits advance MembershipRevision. Repeating an identical assignment does nothing. Data changes behind an unchanged handle belong to the external owner. |
| Publication | Publish exposes all staged metadata at once. An unchanged publish returns the same view. Acquire sees the last completed publication. Old immutable registrations remain readable. Individual invalid calls do not commit changes. Earlier valid staged calls remain staged. This is a visibility boundary with no automatic rollback. |
| Retention | A held view retains IDs, bounds, revisions and links only. For historical payloads the application must pair the view with the correct external snapshots or report unavailability. Avoid recycling external keys while they can still be resolved by held readers. Removing a volume never disposes external data. |
| Save and restore | Persist the published Revision and Volumes together, including the revision of an empty world. Restore validates IDs, stamps, boxes and associations. Store channel bindings in ascending order. Preserve external ID namespaces, resource data, coordinate scale and world identity separately. Loading an older save creates a distinct timeline for handles that originated later. |

The initial implementation favours small registries. A changed publication copies an ordered array of references and shares unchanged immutable registrations. Identity lookup uses binary search. Regional discovery scans registrations in ascending ID order with a caller buffer. An optional channel filter searches the memberships of overlapping candidates. Neither discovery nor publication has a large-world scaling guarantee. The cost of changing a contributor set includes copying and sorting its references. There is no per-frame service, background traversal or mandatory cache.

## Relationship to modular construction

The host can stage changes to several memberships from a single construction edit. Keep individual panel IDs stable through material, wear and door-state changes. Twenty pieces may later supply one thermal surface, several wind boundaries, twenty structural elements and an optimized render mesh. No solver decides the identity of a physical piece.

| Application action | EF.4A action or later consumer responsibility |
|---|---|
| Place another panel, remove a panel or add a roof | Update contributing IDs and bounds where needed. Consumers independently recompute obstruction, exposure and enclosure. |
| Change material or move a door | Revise affected contributors without replacing the room. Opening semantics and channel-specific exchange belong to EF.4B. |
| Light a fireplace | Attach any missing channel handle. The source owner advances existing state without repeatedly changing membership. |
| Leave the building | Observation demand can fall without unregistering the room or stopping transport. |
| Save and reload | Restore registry metadata with its allocation history and reconnect compatible external owners. |

## Checks and stopping point

The Release solution built without warnings. Ordinary verification passed all 181 groups, Next checks, public integration and the new client. Five groups cover lifecycle, seams and overlaps, invalid and exhausted restores, 180 randomized retained publications against an independent intersection oracle, and three concurrent readers during 1,000 publications. The sample uses only the two Spatial libraries and .NET. No Windward save format, Godot integration or simulation was changed.

EF.4B owns connections and ports. EF.4C owns observation preparation. EF.4D owns dependency and wake policy. EF.4E exercises the combined lifecycle. [EF.3C](EF.3C.md) remains a bounded research result. Indefinite reuse, changing nonlinear connected flows, compatibility across transfer laws, condensation of evolving state and geometry-dependent wind influence still need separate evidence.
