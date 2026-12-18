# Consolidation.2A | Compatibility and migration limits

[Review](Consolidation.2A.md) · [Standalone instructions](../src/Spatial.Core.Next/README.md) · [Public client](../examples/Next.Sample/Program.cs) · [Independent tests](../tests/Next.Tests/Program.cs)

Level A is semantic correctness on the declared domain. Level B is consumer function. Level C is source compatibility. The candidate targets A and the demonstrated subset of B. Namespace, value types, setup and several calls change. Existing assemblies continue to use their existing Core.

| Installed concept | Candidate | Status, obligation and limit |
| --- | --- | --- |
| DomainLattice, CellAddress | GridPoint, GridBounds, edge | Revised API. Integer axes from −2⁵¹ inclusive to 2⁵¹ exclusive. Caller owns scale, floor and alignment. Arbitrary hierarchical addresses unsupported. |
| StageCell, StageRegion | Set, SetCells, Replace | Rewritten. Last assignment wins. Offset writes work. Native regional overwrite limited to edges 4, 8 and 16. No general inherited assignment. |
| Occupied, known empty, nonresident | Separate solid and unavailable bits | Retained semantics. Missing means known air. Populate unknown explicitly. Some controls mark whole bricks, so compare matched coverage only. |
| Publish, Acquire, identity | Concrete immutable reference and revision | Simplified. One serialized writer, any number of readers. Discard abandons staged work. Equal results preserve identity. No multiwriter transaction or independent cross-module commit. |
| GetCell, Classify | GetCell, Classify, Resolve | Point states retained. Aligned regions of edge 4, 8 or 16. A handle remains tied to one historical root. Re-resolve on boundary or observation change. |
| Presence, Count | Known results plus coverage evidence | A known positive can establish existence. An incomplete count is a lower bound. Never silently substitute empty. |
| CopyOccupied | Copy to caller span | Revised ordered x-fast prefix, capacity stop and unavailable evidence. Last examined row can report gaps past a truncated prefix. Require complete coverage and output for exact enumeration. |
| Material acquisition | Mask | Any valid 4³ origin, solid and unavailable planes. Revise hot consumers to request their actual logical unit. |
| Bounded Any and Closest | Cast with explicit aligned bounds | Half-open parameter intervals. Any can prove a hit without a witness. A hit after earlier unknown support remains an unresolved closest candidate. Subsequent unknown support cannot invalidate an earlier proven hit. |
| Inspection and work budgets | Depth 0–4, physical interval limit | Below 4 stops at a resident root. Traversal policies consume different physical work. Exact historical logical budgets, arbitrary depth and extreme floating-point precision are unqualified. |
| Uniform, object and distance queries, fine composition | Independent owners | Optional or deferred. No automatic fallback inside Next. |

## Independent verification

The sample references only the built Next DLL and framework. It exercises a basic reader, editor, retained reader, ray client and material user, then checks a coherent independent attachment and referenced assemblies. [Client log](evidence/consolidation.2a/quick/client1.log).

The [literal oracle](evidence/consolidation.2a/quick/proof1.log) passed 2,847 aligned groups, 9,216 offset masks and 3,000 independent box-intersection rays, plus state transitions and isolation. Absolute interval tolerance is 10⁻⁹ on the small fixtures. These cover signed boundaries, ties, gaps and ordering. They do not establish all double-precision inputs. Later [batch checks](../scripts/Consolidation2A/Bulk.cs) cover duplicates, negative coordinates, all states, invalid span rejection before any write, empty input, held views, complete source membership and every mask in touched terrain roots against frozen F2.

Two stress processes each published 6,000 multi-partition revisions with four readers checking 32 positions and retaining historical observations. Readers acquired 133,162–152,653 times each. No mixed revisions or stale local values observed. Readers may skip intermediate versions. [Run one](evidence/consolidation.2a/quick/concurrent1.log) · [Run two](evidence/consolidation.2a/quick/concurrent2.log). Only Acquire and immutable reads are concurrent operations. Serialize access to pending state and writer diagnostics.

## Actual integration boundaries

The [comparison adapter](../scripts/Consolidation2A/Owners.cs) is a test and viewer dependency. It converts coordinates, spans and proof values for a bounded subset, including a temporary output span for ordered copies. It is unsuitable as an unrestricted public facade. The [project](../scripts/Consolidation2A/Experiment.csproj) and [preparation script](../scripts/Consolidation2A/Prepare.ps1) identify the linked sources and adapted historical routines.

| Consumer | Verified result | Recommended change and difficulty |
| --- | --- | --- |
| [Terrain](../scripts/Consolidation2A/Terrain.cs) and [building](../scripts/Consolidation2A/Play.cs) | Matched initial and door face output and door probes. Replays include history and edits. | Moderate. Keep discovery and meshing. Generate native input positions, replace uniform edits directly and bound output conversion. |
| [Thermal](../scripts/Consolidation2A/Thermal.cs) | Adapted heat reconciliation matches actual RoomHeat cells, input, import and export. Export 3,020, residual zero. Unknown replacement rejected without changing cells. | Moderate. Request masks and reject unresolved support before mutation. The original solver supplies the oracle. Timed paths use adapted copies, including the Compact control. |
| [Wind and smoke](../scripts/Consolidation2A/Environmental.cs) | Same 64 upstream results with 60 hits. Same 123 solids in 512 points as literal membership. | Small geometry change, larger ownership question. Resolve locally for solids, keep proof checks for wind. These are extracted acquisition paths only. |
| Objects, flow, balanced air, optional coupling | No end-to-end migration tested. | High. Identify the owning publication, version dependencies and support policies before splitting internal helpers. |

For a later 2B, start from the [dependency audit](Consolidation.1A-Dependencies.md). Replace internal-only entry points with independently testable owner APIs when justified. AssociationItemIndex and PortProjection still fail external access probes as expected. Test Core, object indexing, wind, flow, balanced airflow, heat and smoke as separate binaries, then opt into each coupling. Avoid exposing research internals or making all clients carry a comparison adapter. Keep Compact available for unsupported contracts.
