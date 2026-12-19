# EF.4B · Ports, connections and channel-specific connectivity

19 December 2026 · Implemented for review. [Interactive workshop](evidence/ef.4b/workshop.html) · [Compiling quick start](../examples/Spatial.Volumes.Sample/QuickStart.cs) · [Extended workshop](../examples/Spatial.Volumes.Sample/Workshop.cs) · [Performance and storage tables](EF.4B-performance.md) · [Plan](EF.4B-plan.md)

**A single registered doorway can carry two independent, opposing permissions.** The two paths can be found when blocked, survive reloading and reopen under the original identity. An ordinary volume can represent a filled pipe, with a separate owner for the inventory. No solver runs in the registry.

## Run the example

```powershell
dotnet run -c Release --project examples/Spatial.Volumes.Sample
```

The public client has no friend access, engine, solver or new package dependency. Its [entry point](../examples/Spatial.Volumes.Sample/Program.cs) still runs the EF.4A 20-panel overlap, shared contributor, historical metadata and JSON checks. It imports that exact unversioned payload into the extended example. The client then operates five volumes, eleven ports and five concurrent relationships. Run the small [two-room example](../examples/Spatial.Volumes.Sample/QuickStart.cs) by running the same command.

```csharp
using Spatial.Objects;
using Spatial.Volumes;

var world = new VolumeRegistry();
ChannelId air = new(2);
var west = world.Register(1, new(-4, 0, 0, 0, 3, 4));
var east = world.Register(1, new(0, 0, 0, 4, 3, 4));
Box opening = new(-1, 0, 1, 1, 2, 2);
var a = world.RegisterPort(west, opening);
var b = world.RegisterPort(east, opening);
var door = world.Connect(a, b, new(1));
world.SetChannel(west, air, 11);
world.SetChannel(east, air, 12);
world.SetPortChannel(a, new(air, 13));
world.SetPortChannel(b, new(air, 14));
world.SetPath(door, new(air, 15));
var open = world.Publish();
Span<Route> routes = stackalloc Route[1];
int total = open.QueryRoutes(west, air, routes, Direction.Outgoing);
if (total == 1) Console.WriteLine(routes[0].Neighbor);
world.SetState(door, new(0));
var closed = world.Publish();
Console.WriteLine(closed.QueryRoutes(west, air, [], Direction.None)); // 1 blocked
Console.WriteLine(open.QueryRoutes(west, air, [], Direction.Outgoing)); // still 1
```

## Shared contract

[Writer and public records](../src/Spatial.Volumes/Connectivity.cs) · [Discovery](../src/Spatial.Volumes/ConnectivityView.cs) · [Persistence](../src/Spatial.Volumes/VolumePersistence.cs) · [EF.4A contract](EF.4A.md)

Nine new public value types keep registration, physical state and per-consumer permission distinct.

| Types | Purpose |
|---|---|
| PortId, ConnectionId | Typed, stable number plus history GUID. Identical local values from independent histories cannot be interchanged. |
| Port, Connection | Published registrations with fixed ownership or endpoints, geometry contributors, structural and membership stamps, immutable sparse associations. |
| Direction | Two independent bits, including Both and None. No transfer magnitudes. |
| PortChannel | One positive external resource and local send/receive limits per supported channel. |
| Pathway | Positive external resource, channel, local path number, endpoint A permissions and a flag requiring some physical opening. |
| ConnectionState | Independent connected, enabled and available switches plus an opening fraction in [0,1]. Use an explicit constructor. The zero-initialized struct is inactive. |
| Route | Discovery result with connection, neighboring volume, path and effective permission relative to the requester. |

**Identity.** One serialized writer per registry history. The checked, never-recycled EF.4A revision sequence allocates all three record numbers. Gaps are expected. The history GUID lives on the view and each new typed identity. EF.4A VolumeId remains a bare world-local number. A foreign volume number with a matching local value is indistinguishable. Hosts must pair these IDs with the correct registry, including at RegisterPort. OwnerId, ChannelId, geometry piece IDs and resource IDs are application namespaces. Two restored copies of one history share a GUID. If forked, keep branch handles separate. No cross-history networking or authorization protocol is implied.

**Registration.** RegisterPort needs an existing volume and a nonempty signed half-open box. A point or surface can use a narrow candidate box. SetPortGeometry updates bounds and external contributors together. Exact shapes can be arbitrarily rotated, discontinuous or consumer-owned. There is no test for containment in an owner's box. Connect joins two existing ports on distinct volumes. Every successful call allocates a new relationship, including identical endpoints or geometry. There is no deduplication by endpoint pair or automatic application key. A host retrying a logical creation must remember its ID. Unlimited fan-out within collection limits, parallel edges, cycles and explicit junction volumes work. Self-links and hyperedges are unsupported.

**Discovery.** Use TryGet, TryGetPort and TryGetConnection for identity. QueryPorts optionally restricts to ports on no registered connection. A disconnected but registered cable still occupies its port. QueryConnections accepts either owner type and optionally requires at least one registered path of the specified channel. It includes blocked connections once. QueryRoutes returns one row per matching pathway, so neighbors and link IDs can repeat. A null filter includes all, None only blocked, Both either bit, Incoming or Outgoing the requested bit. Inspect equality with Both if both bits must be present. Results follow ID then path order. All span queries return total matches, including for empty buffers. Retry with more space on the same view if total exceeds length. Missing owners produce empty discovery, use identity lookup to distinguish absence.

**Permissions.** Both volumes and both ports must support the channel. The connection must have a matching path, be connected, enabled and available, and have positive openness if the path requires it. For A to send, A's port must allow outgoing, B's port incoming, and the path outgoing. The opposite test is independent. Reverse the result for a query from B. Missing or incompatible memberships are legitimate blocked registrations. SetPortChannel and SetPath replace the keyed association or insert it in order. DetachPortChannel, RemovePath and volume Detach only affect the specified entries. Restoring compatibility can immediately restore structural permission on publication.

**Meaning.** Discovery first identifies a registered possibility, then evaluates structural permission. Consumer verification of support, exact aperture, material, availability and effective area remains separate from actual transfer. A probe in a concave room's bounds can be outdoors. A point in the air can lie above the water. A half-open shutter can cover the whole upper probe. Openness is a finite normalized hint. It supplies neither shape nor a multiplier for arbitrary physical laws. A blocked row can be explained using the published state, memberships and binding masks. Missing external data behind an apparently valid resource must be reported by the owner.

## Lifecycle and ownership

| Change | Registry action | Consequence |
|---|---|---|
| Door closed, partially opened, reopened | SetState at 0, 0.35, 1 | Same ID and separate upper exhaust and lower intake. Both remain discoverable. Smoke uses its own profile, water the sill, light the full opening. |
| Tinted glass moved, shutter opened | Revise piece and both port boxes, rebind light, change state | Closed glass still permits designated heat, sound and light paths. Exact transmission belongs to those consumers. |
| Panel removed but opening retained | Replace geometry references, adjust openness | Physical relationship can survive a contributor change. |
| New solid wall | Revise geometry and close aperture, explicitly detach or retain chosen paths | Conductive permission can remain. Permanent removal is a separate decision. |
| Valve disabled, pipe uncoupled, provider unavailable | Change Enabled, Connected or Available independently | All paths blocked, metadata intact. No inventory disposal. An empty but available reservoir is a consumer value. |
| Endpoint replacement | RemoveConnection, then RemovePort. Register replacement and paths, publish once | New IDs, no inherited owner or unrequested pathways. Readers see either side of the batch. |
| Port or volume still in use | Reject removal with InvalidOperationException | No cascade. Retire links before ports, then volumes. Missing removals return false. Ordinary updates of absent IDs throw. |

The registry owns topology. External owners retain geometry, stock and transforms, pressure, inventory, transit progress, observation lifetimes, exact verification and numerical calculations. RemoveConnection returns final staged metadata to let the host settle, move or retain external state. Collect relevant handles before detaching individual bindings. No external object is serialized or disposed by this library. Keep keys unique while historical readers might resolve them.

The workshop's owner 99 explicitly supplies the atmospheric boundary. Its bounds overlap the workshop, and only authored links can exchange. A spare socket has no counterpart. The pipe volume has separate supply and drain ports. A water pathway refers to inventory key 402. Disconnection leaves 1,000 L intact. After resumption the external example changes it to 990 L without a registry change. A retained pair of view and immutable value still reports 1,000 L. Retiring a view only releases metadata references. This demonstrates ownership, with no transport solve or invented source or sink.

## Publication, dependencies and persistence

All successful changes advance one checked stamp, except identical assignments. Bounds, contributor revision, connection state or availability change structural stamps. Changing support, a resource, direction or path changes the relevant membership stamp. Topology changes alter owner query results, without bumping unchanged parent registrations. Acquire returns the last completed view. Publish swaps one coherent view, or returns the current reference for no edits. Preserve the same view throughout a read. There is no automatic rollback of earlier valid staged calls if a later call fails.

For reuse, compare endpoint and connection identities and relevant structural stamps. On changed membership stamps compare the particular channel's binding and permissions. Include external owner revisions. To detect **new or removed** links, requery relevant adjacency after a changed publication and compare IDs. There is no per-owner adjacency revision. Opening a door can invalidate airflow. Replacing a pane can change heat or light without retiring the room. Removing power need not invalidate an unchanged water binding. A remote bounds edit need not alter a local door. Smoke inventory and observer count can change without publishing topology. A stable handle alone cannot certify stable external state.

Save one chosen publication with `VolumeRegistry.Save(view)`. Load the returned UTF-8 JSON with `VolumeRegistry.Load(bytes)`. Format 2 stores the history GUID, allocation revision, ordered volumes, ports and connections, geometry references, structural and membership stamps, directional restrictions, pathway identities and external keys. Derived indexes rebuild. The unversioned EF.4A Revision/Volumes envelope and the original Restore method remain supported for volume-only imports, with a fresh history GUID. Persist external owners separately and restore their namespaces before interpreting a path.

Loading constructs a separate registry. Invalid IDs, duplicate identities or keys, bad ordering, missing owners, inconsistent endpoint histories, invalid state, bounds, masks or revisions, malformed JSON and unknown formats reject the load. Swap the host reference only after validation. The registry cannot detect a syntactically valid external ID pointing at the wrong application object. Keep allocation history even for an empty world.

## Capability assessment

[Seven new correctness groups](../tests/Spatial.Tests/ConnectivityTests.cs) · [Five preserved groups](../tests/Spatial.Tests/VolumeTests.cs)

| Capability | Implemented | Verified | Limit |
|---|---|---|---|
| Stable port identity | Yes | Move, retire, reload, foreign registry | Owner fixed |
| Stable connection identity | Yes | Close, remove, replace and reload | Endpoint change needs replacement |
| Unconnected ports | Yes | Empty room and spare socket | Disconnected registration still counts |
| Multiple relationships | Yes | Hub, cycle and alternate route | Binary links |
| Parallel links | Yes | Same ports and geometry, independent removal | Caller owns logical retry policy |
| Channel applicability | Yes | Late attach, detach, rebind and sparse membership | Linear membership lists |
| Directional restrictions | Yes | Opposing paths, incompatible port masks | No flux calculation |
| Temporary closure | Yes | Glass and disabled or unavailable pipe | Link switches affect all paths |
| Partial opening | Yes | Closure sequence and round trips | Exact coverage external |
| External boundaries | Yes | Authored atmosphere survives reload | Ordinary volume and owner convention |
| Persistent external state | Yes | Retired metadata and separately held inventory | Persistence coordinated by host |
| Bridging volumes | Yes | Two-ended pipe, independent disconnect | Junction equations external |
| Historical views | Yes | Old door open, closed, replaced, eight retained | Payload versions separate |
| Identity-preserving reload | Yes | Both formats, malformed references and revision exhaustion | Independent timelines require isolation |
| Concurrent readers | Yes | Three readers, 6,000 reads each, 700 publications including initial | Single serialized writer |

Release solution build passed with zero warnings and errors. Ordinary verification passed **188/188** groups, Next proofs and four concurrent lanes, public integration on three profiles and standalone clients. Seed 42041 exercised 600 staged topology edits over 200 publications against an independent global reference, retaining eight historical views. Checks cover stale references, ordered paths, truncation, negative coordinates, translated apertures, partial coverage, detachment and rebinding. [Measured scale](EF.4B-performance.md) includes 100,000 boxes, 16,384 volumes, 16,383 parallel connections and matched expanded bounds.

```powershell
dotnet build SpatialLab.slnx -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1
```

## Next boundary

[EF.0](EF.0.md) and [EF.1](EF.1.md) motivate independent ownership and gross opposing routes. [EF.2D](EF.2D.md) and [EF.2F](EF.2F.md) separate geometry and observation. [EF.2G](EF.2G.md) and [EF.2H](EF.2H.md) motivate retaining ordered state even when stopped. [EF.3A](EF.3A.md) and [EF.3C](EF.3C.md) leave computation groups, feedback and guarded reuse outside topology.

**Proposed EF.4C.** Demonstrate a direct channel provider and an optional prepared observation for the same request. Declare support, fidelity, units, age, external version, resolution, invalidation and retirement. Preserve the direct control, held observations and unavailable results. Avoid a mandatory cache.

**Proposed PW × EF Bridge.0 after EF.4C.** An adapter for [PW.0B](PW.0B.md) and [PW.0B.1](PW.0B.1.md) would supply stable piece and material IDs, exact geometry or transform references, structural changes, door and window aperture states, manually declared room and port mappings, connection identities and coordinated save epochs. Update all affected associations before publishing. Inspection can stack colored boundaries around a shared volume. Automatic enclosure discovery, segmentation and environmental solvers require separate work. The same contracts can describe meshes, destructible voxels, authored regions or procedural infrastructure.

Start 749f032 clean. Plan b3e2a59, library d179411, public example and measurement driver 5674126, measurement revision 111aa58, final example and reader checks d5a2c70 and bca1d7f. Compact remains installed and Next retains its previous disposition. No Windward file or save changed. Stop for review.
