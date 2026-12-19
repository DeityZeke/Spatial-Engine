# PW.0B.1 · Reconstructing Windward

19 December 2026 · Implemented for playtesting in 08c16d9. [Play and controls](../games/Spatial.PlayableWorld/README.md) · [Roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md#playableworld) · [Previous construction tests](PW.0B.md)

![Windward’s starting settlement](evidence/pw.0b.1/harbour.png)

## One construction world

The [starting recipe](../games/Spatial.PlayableWorld/Settlement.cs) builds 357 editable pieces. The 38-piece cottage keeps its original position and initial IDs. The other 319 pieces form the red workshop and cellar, [blue pump house](evidence/pw.0b.1/pump.png), lighthouse, fences, steps and railings. The recipe uses ordinary assembly planning, clearance, support, insertion and occupancy counting. It batches the new pieces into one final publication and clears initialization history. There is no permanent building layer or special building ID range.

The workshop footprint is now 10 × 12 m and the pump house is 6 × 6 m to fit two-metre bays. Their front doors start open. Each house has two front casements, two side shutters and a hollow chimney built from one-metre sections through a matching roof opening. The 3.18 m cellar flight uses visible treads and a continuous walking surface. The striped tower has a solid plinth, hollow octagonal sections, an entry gap, a light and a removable cap. It has no internal staircase.

![The workshop before editing](evidence/pw.0b.1/workshop.png)

Aim at the panel just left of the entrance. Use **B** and **Delete** to dismantle it, then **Ctrl+Z** to put it back. Use **E** on the adjacent sash. The flowers belong to the window frame. **Tab** cycles five kits. **F4**, then **B**, lets you work from the camera on high roofs and the beacon. Space and Ctrl change height in this mode. The actor still blocks unsafe placement.

![Open left sash and removed timber infill, looking through to the stair and shelving](evidence/pw.0b.1/opened.png)

## Contributor boundaries

| Contributor | Current participation | Later interpretation |
|---|---|---|
| Construction | Stable IDs, stock, wear, pose, support and leaf state in [Building](../games/Spatial.PlayableWorld/Building.cs). [Yard](../games/Spatial.PlayableWorld/Yard.cs) derives visuals and collision. | Inspect actual parts, openings and material properties. Each consumer can group independently. |
| Furnishings | Fixed tables, shelves, racks, barrels, lamps and courtyard obstacles in [Village](../games/Spatial.PlayableWorld/Village.cs). Selected solids block movement and placement. | A future placeable object owner could provide storage, material and thermal mass. |
| Natural objects | [Orchard](../games/Spatial.PlayableWorld/Orchard.cs) supplies trunk and rock collision. Grass and foliage are visual. | Independently decide permeability, attenuation, harvesting and combustion. |
| Terrain | [Landscape](../games/Spatial.PlayableWorld/Landscape.cs) owns the ground, excavated soil and banks. The planting mask covers selected static props. | Removing a retaining wall exposes soil. Further excavation needs terrain editing. |
| Sources and decoration | Lamps and the beacon illuminate the scene. Gable trim, flag and flowers follow their owners. | Functional sources would supply their own state. Presentation alone implies no heat or flow. |

Removing floors can leave fixed furnishings suspended. A casement is one hinged solid with a transparent visual pane and selectable frame stock. It has no separate optical or thermal glass model yet. The half-metre Next publication counts overlapping box bounds for discovery. Thin gaps, pitched surfaces and the 0.56 m chimney bore require finer geometry checks. Sampled rays cannot certify an airtight enclosure. Structural checks establish support paths only. PW.0C inspection and the environmental bridge remain separate.

## Save contract

[Version 2](../games/Spatial.PlayableWorld/Edits.cs) keeps the 16-byte header and 23-byte piece layout. Existing enum values are unchanged. The version identifies a complete construction world, even if the player removed everything.

1. No primary file starts the complete settlement. A valid version 1 world already owns the cottage or its absence. Retain all existing records and allocate new IDs from its stored high-water mark.
2. On normal migration archive the validated primary as `windward.bin.v1.<ticks>` before adding anything. Attempt only the 319 new pieces in build order. Existing construction wins. A skipped assembly can leave dependent placements unsupported. The HUD reports the count and the adjacent `.conflicts.txt` lists failed placements, positions, orientation and reason.
3. Check support, flush a temporary save and replace the primary with a rolling `.bak`. Later saves leave the separate version 1 archive alone. Loading version 2 never replays the recipe.
4. Invalid data, an incompatible existing piece such as an overlap with fixed scenery, or a failed migration opens protected recovery with a backup when available. The game does not silently delete player pieces. Restore a known-good copy with the game closed. Keep the original archive when reverting to an older executable.

**F10 twice** in Build archives and empties construction, exposing the excavation. **Shift+F10 twice** archives and restores the whole starting settlement. Both require matching confirmation within four seconds. These are explicit resets.

## Reproduction and outcomes

Run from the repository root. Godot 4.7.2 .NET, Windows, Forward+ Vulkan for rendered checks. Both commands used isolated output. No live save was upgraded by testing.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\VerifyBuild.ps1 -Output artifacts/pw0b1/build
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Verify.ps1 -Output artifacts/pw0b1/route
```

| Check | Observed result |
|---|---|
| [Construction lifecycle](../games/Spatial.PlayableWorld/SettlementChecks.cs) | All 357 pieces belong to player kits. All 12 hinges cycled. Removed every piece in reverse order, reached zero occupied cells, reloaded empty, rebuilt via ordinary placement and recovered 11,502 occupied cells. Also checked the cellar flight snap and both reset choices. |
| Version 1 fixtures | Empty → 319. Damaged, opened cottage → 357. Cottage with conflicting foundation → 356, two placement attempts skipped and logged. Original archive and original piece payload compared byte for byte. Repeated loads retained records and next ID. |
| Local compatibility check | A separate disposable copy of an existing 84-piece save migrated to 403 with no conflicts. All legacy records matched byte for byte. No personal save is included in the repository. |
| Rendered settlement | Verified actual collision plus held and current occupancy around a sash, deleted a wall through the input handler, checked a clear ray and cell, reloaded the changes and restored collision with undo. Removed and snapped a replacement lighthouse cap from flight. |
| Roof samples | Both chimney centre rays clear down to 0.25 m above ground. Brickwork and four flashing probes per stack blocked rays. The two front gables blocked 318 horizontal probes at 5 cm spacing just under the slopes. |
| Previous controls | Build tour, 34-piece restart, freeform undo and eight 90 Hz stair runs passed. The historical route entered the workshop, descended, crouched, climbed, exited, jumped and recovered. Its fixed-speed control omits the demo cottage. The settlement replay includes it. |

The exhaustive rebuild used construction commands and recorded poses. Manual placement of every part with the mouse remains a playtest. No performance or environmental fidelity claim follows from these checks.
