# Windward · PW.0C · Spatial inspection

[Play](../games/Spatial.PlayableWorld/README.md) · [Watch the walkthrough](evidence/pw.0c/survey.mp4) · [Measurement log](evidence/pw.0c/measurements.txt) · [Settlement](PW.0B.1.md) · [Registration contract](EF.4A.md)

**Try the chimney first.** In a settlement with the workshop still standing, press F4 and fly above its chimney. Press **I**, aim at the brickwork and press **P**. The green line passes down the 0.56 m bore. The ray 360 mm to its side strikes brick. Yet the published half-metre cell at the centre reads occupied. Press **U** to resolve the opening with a finer local test. This is why the choice of representation matters for a future airflow consumer.

| Published, 500 mm | Local geometric overlap, 125 mm |
|---|---|
| ![Conservative occupancy](evidence/pw.0c/published.png) | ![Bore resolves at finer spacing](evidence/pw.0c/grid125.png) |

## Controls

Use a standalone window at 1920 × 1080. The game starts with Survey closed. F8 also stops play in some editor configurations. **I** avoids that shortcut.

| Key | Action |
|---|---|
| I or F8 | Enter or leave immediately. Closing restores construction visibility and releases retained views. |
| Tab, Shift+Tab | Layers, Regions, Probes. Entering the latter two enables their visualization. |
| 1–4 | Material, durability, support, identity. Pick one surface colour scheme or press it again to restore original finishes. |
| 5–8 | Toggle construction colliders, occupancy, region bounds and persistent probes independently. |
| 9, 0 | Slice at the point, toggle through-wall inspection of batched geometry. |
| L, J | Lock the current point and component ID, expand details. The fixed point stays put if the component moves. |
| O, U | Cycle published, counts, overlap and centre tests. U switches to a reconstruction and cycles 1, 0.5, 0.25 and 0.125 m. Shift reverses. |
| K, P | Retain or release one comparison. P locks the nearest chimney to the aimed point and sets a horizontal inspection slice. |
| Y, PgUp / PgDn, comma / period | Cycle slice normal through XYZ, move the plane on Layers, change full thickness by 0.25 m. |
| − / =, Shift with either, [ / ] | Adjust fill, outline and range (4–32 m). |
| M, H | Toggle floating names or hide the Survey interface. |
| Backspace | Clear filters, layers and lock on Layers. Cancel a pending corner in Regions. |
| B | Build with overlays. Construction takes priority for number keys, Tab, arrows, Delete, Ctrl+Z and Ctrl+Y. B returns to Survey. |
| F4, F9 | Detach or reattach the camera. Save on foot or in Build. |

The centre reticle uses a physical ray. A surface sample is nudged 2 mm along the ray. Terrain and props do not acquire construction stock. A miss gives a free point six metres ahead. Gold shows the selected construction solids, a white outline marks the published cell and expanded details add the world-aligned bounds. A gold tread and a cyan walkable ramp can occupy different space. Cyan uses the live box transforms and the edges and longitudinal faces of the game's stair hull. Terrain and prop collision are outside this drawing pass. The collision pose can lead the cosmetic animation of a swinging leaf.

Material colours are orange timber, blue stone and violet iron. Glazing is a visual finish on a frame. Durability goes from mint at full health to gold, orange and coral at 35% and 68% damage. Support uses ground roots, carriers and other pieces. Incoming mint and outgoing coral lines show immediate legal contacts using the builder's own support tests. A contact alone need not satisfy every requirement for a frame. No load or strength calculation is implied. Identity colours derive from piece IDs.

## Regions and probes

On either page, **T** cycles selection, Shift reverses, **R** edits a name, Enter confirms, Escape cancels, **V** controls visibility and **Delete** removes a user item. Use **G** for 1 m, 500, 100, 10 or 1 mm steps. Arrow keys move along world X/Z and PgUp/PgDn adjust height.

* **Regions** · Aim and press **N** twice for opposite snapped corners. A flat dimension gets one step. Shift with a movement key adjusts the maximum corner. **C** changes colour. **X** isolates the selected region. When no surface scheme is active its contributors take the region colour. Otherwise they receive outlines. Select another region to compare overlap counts, IDs, structure and membership revisions. The original eleven designations can be renamed, recoloured or hidden. Only user boxes can move or be deleted.
* **Probes** · **N** places a point at the live aim. **Enter** relocates it. Moving clears its history. **C** cycles the requested interval through 100, 500, 1,000 and 5,000 ms. **X** pauses observation independently of marker visibility. Sampling requires Survey and layer 8. Cadence is quantized to the roughly 10 Hz observation pass. A delayed frame gives one current sample. Compare the selected point and up to three neighbours in list order. The strip shows the latest 24 occupancy states, oldest first. Times are seconds of active inspection. The physical samples use motor position plus fixed offsets for feet, knees, torso and eyes with crouch adjustments, independent of animation. Body membership uses a one-metre offset.

Registration and probe authoring are limited to ±100 m, 128 total registrations and 256 probes. Unavailable environmental fields have no placeholder values. Estimates of enclosure, transmission and environmental connectivity would need separate evidence.

## What changes after a build edit

Windward owns editable pieces, geometry, stock, names, contributor revisions and probe data. [SurveyMap](../games/Spatial.PlayableWorld/SurveyMap.cs) uses the public Spatial.Volumes registry, immutable views and archive. The island, settlement, workshop, main room, cellar, roof space, workshop flue, cottage, pump house, lighthouse and courtyard are manually designated. Island and settlement start hidden. Owner 1 identifies settlement designations, owner 2 identifies player boxes. Piece IDs belong to the current construction world. Always pair volume numbers with registry history.

Signed world metres map to millimetres, X/Y/Z with Y up. Point discovery floors into a 1 mm half-open query. A shared upper face does not admit a point to the lower region. Construction solids intersecting a region or touching its boundary within 0.1 mm contribute to that registration. The inspector separates interior intersection, contact and outside. A single floor can supply both room and cellar. Body and reticle candidates depend solely on bounds. A removed wall changes references while the room designation survives.

The edit callback stamps changed contributors, checks the previous and current solids against registrations and publishes affected geometry together. Numeric stamps share the registry allocation sequence and can skip values. Material and hinge changes matter. Wear alone skips structural publication. Channel membership changes independently. Gameplay creates no ports, connections or environmental resources. Held metadata retains references and versions. Earlier external piece payloads are outside that snapshot.

Published occupancy comes from Spatial.Core.Next, including regional copies of occupied cells and point queries. Count mode shows actual contributing boxes in cyan (1), mint (2), yellow (3–4), orange (5–8) and red (9+). Expanded details separately list distinct pieces. **K** compares occupied sets with mint additions, coral removals and muted blue unchanged cells. Switching grid policy releases the comparison. Both diagnostic policies use current oriented construction boxes in a 17³ cell neighbourhood. Overlap tests positive intersection with a small contact tolerance. Centre tests check a sample in local box coordinates. Neither changes published coverage. See the [physical stack](evidence/pw.0c/chimney.png), [1 m](evidence/pw.0c/grid1000.png), [500 mm](evidence/pw.0c/grid500.png) and [250 mm](evidence/pw.0c/grid250.png) tests. Grid alignment can change which solids reach a cell. Two vertical rays establish only those paths.

Slices keep whole intersecting parts, without clipping individual triangles. Cutaways hide nearby meshes and skip them for Survey targeting. Movement, camera obstruction, building selection and physical flue tests retain the actual colliders. Distant pieces outside the working range can still obscure a cut. The grid uses one instanced cube with a 128 KiB managed transform/colour buffer allocated on demand. Published inspection spans at most 21³ cells. Drawing stops at 2,048 occupied cells or 768 colour/collision pieces with a warning. Floating labels are culled at screen edges, to avoid overlap and at 16 labels. The selection card remains available.

## Persistence

Version 2 `user://windward.bin` stays authoritative. Survey uses a separate version 1 `windward.bin.inspection.json` beside it. This contains the registry archive, allocation history, contributor stamps, signed scale, names, styling and probe definitions. Live histories, held views and transient filters are omitted. Ordinary saves and clean exit save changes. Camera-only flight suspends the builder's periodic save until Build or return.

A valid sidecar must match the construction file's SHA-256 and UTC write timestamp. Restore reconciles geometry references against loaded pieces. Missing data starts a new history. A mismatch, interrupted two-file save, migration, malformed sidecar or timestamp-changing copy can lose the association. Incompatible metadata is set aside on replacement. Preserve both files and timestamps. Recovery mode protects the original construction file. The existing double-confirmed F10 and Shift+F10 resets in Build archive the previous pair and start a fresh history. Restoring version 2 never respawns dismantled buildings.

## Rendered walkthrough

All captures use a separate test world. The recording uses real game frames with scripted movement, key events and direct construction commands. Some views use positioned flight cameras. A person placing every piece with the mouse remains a playtest.

| Walkthrough | Evidence |
|---|---|
| Inspect and edit | [Normal](evidence/pw.0c/normal.png) · [Toolbar and materials](evidence/pw.0c/material.png) · [Panel](evidence/pw.0c/component.png) · [Supports](evidence/pw.0c/supports.png) · [Punch, 66 → 54 HP](evidence/pw.0c/damage.png) · [Held removal before undo](evidence/pw.0c/history.png) |
| Walk downstairs | [Outside](evidence/pw.0c/outside.png) · [Workshop](evidence/pw.0c/workshop.png) · [Cellar](evidence/pw.0c/cellar.png) · [Treads and ramp](evidence/pw.0c/ramp.png) · [Cutaway](evidence/pw.0c/cutaway.png) · [Shared floor changed to stone](evidence/pw.0c/shared.png) |
| Inspect the chimney | Compare the published and diagnostic grids above. [Multiple contributions at a frame](evidence/pw.0c/counts.png) also shows identity colouring. |
| Measure and restart | [Open door](evidence/pw.0c/hinge.png) · [Three probes](evidence/pw.0c/probes.png). A fresh process checks names, settings, registration history, revision and annex identity. |
| Build and modify | [Ordinary assembly](evidence/pw.0c/construction.png) · [Name the annex](evidence/pw.0c/annex.png) · [Partition, open shutter and missing wall](evidence/pw.0c/combined.png) · [33° foundation](evidence/pw.0c/rotated.png) |

## Measurements

Godot 4.7.2 .NET, Debug game assembly, Windows, RTX 4070 Ti SUPER, Forward+, 1920 × 1080, VSync off. One paced and one uncapped process, each with a moving aim from a fixed workshop viewpoint, 357 resident pieces and 11 authored registrations. Each row warms for 30 frames then measures 180 frames. The two caps cover different wall times and therefore different numbers of 10 Hz observations. Compare whole frame times within each cap. Short runs give indicative tails.

Frame intervals are median / p95 / p99 in ms. The remaining columns are paced averages per frame. Observation includes targeting, card work and focus submission. Preparation covers main batches and model updates. Submit measures main batch handoff on the CPU. None of these isolate GPU execution. Bytes are main-thread managed allocation deltas for the frame loop.

| Case | 60 Hz ms | Uncapped ms | Observe µs | Prepare µs | Submit µs | B/frame |
|---|---|---|---:|---:|---:|---:|
| Closed | 16.666/16.719/16.767 | 1.074/1.567/1.641 | 0.00 | 0.00 | 0.00 | 0 |
| Material | 16.657/16.916/17.020 | 1.092/1.438/1.599 | 31.74 | 0.00 | 0.00 | 2133 |
| Durability edits | 16.665/17.145/17.330 | 1.097/1.630/2.102 | 28.49 | 25.71 | 0.08 | 2618 |
| Support | 16.663/16.948/17.086 | 1.089/1.570/1.664 | 36.86 | 0.00 | 0.00 | 2454 |
| Identity | 16.655/16.843/16.922 | 1.088/1.575/1.637 | 22.89 | 0.00 | 0.00 | 1950 |
| Collision | 16.668/16.854/16.919 | 1.095/1.600/1.643 | 23.77 | 0.00 | 0.00 | 2024 |
| Published | 16.671/17.543/17.701 | 1.140/1.629/2.488 | 33.04 | 52.25 | 5.06 | 3174 |
| 125 mm overlap | 16.663/20.413/20.879 | 1.076/1.603/4.057 | 40.13 | 489.38 | 8.04 | 3011 |
| Region bounds | 16.662/16.886/17.012 | 1.094/1.563/1.646 | 30.72 | 0.00 | 0.00 | 2062 |
| Region contributors | 16.664/17.044/17.085 | 1.127/1.516/1.624 | 47.42 | 0.00 | 0.00 | 2864 |
| Body and aim | 16.654/16.854/16.996 | 1.067/1.508/1.589 | 31.13 | 0.00 | 0.00 | 6583 |
| 1 probe | 16.661/16.935/16.990 | 1.064/1.483/1.585 | 39.18 | 0.00 | 0.00 | 9037 |
| 16 probes | 16.660/17.056/17.097 | 1.060/1.555/1.655 | 53.43 | 0.00 | 0.00 | 13398 |
| 64 probes | 16.672/17.147/17.270 | 1.068/1.550/1.719 | 68.50 | 0.00 | 0.00 | 13401 |
| 256 probes | 16.666/17.538/17.672 | 1.086/1.580/2.342 | 132.86 | 0.00 | 0.00 | 13615 |
| Combined | 16.660/18.676/18.921 | 1.229/1.656/3.421 | 52.69 | 118.66 | 37.62 | 49178 |
| Build edits | 16.660/18.881/19.009 | 1.256/3.686/15.247 | 203.49 | 89.95 | 14.39 | 13170 |
| Door and window | 16.674/17.448/17.556 | 1.191/2.864/3.934 | 41.32 | 64.21 | 13.51 | 11844 |

* Closed Survey performed zero samples, queries, mesh rebuilds or tracked loop allocations. Initial registration and edit-driven associations still cost work. Entry preparation plus submission reached 8.94 ms for the first material view and 8.82 ms for collision. The grid initially used 4.96 ms. These include first-use effects. Cached layers can have zero repeat preparation.
* An earlier development sweep expanded individual boxes into vertices and allocated 314,086 B/frame for the published grid. Instancing brought it to 3,174 B/frame with the same 17 refreshes and final 1,692 cells. The initial sweep overlapped some regression work. Use it only as an allocation diagnostic. The final measurements ran separately. With 125 mm overlap, 28 refreshes took 489 µs/frame in aggregate preparation. Its 20.88 ms p99 exceeds a 60 Hz frame. Prefer the published grid for normal traversal.
* At 256 points the paced case drew 256 markers and sampled 7,680 persistent points plus 120 body positions. The combined case used 154 pieces, 1,692 cells at the final frame, seven regions and 16 probes. The draw cap can truncate the grid, including at the end of the uncapped combined case. No collections occurred inside paced sampling windows. This says little about longer sessions or native GPU memory.
* Each edit scenario exercised 12 commands. Median / maximum command-to-first-updated-post-draw was 18.78 / 19.22 ms for damage and undo, 20.58 / 22.98 ms for removal and undo, and 19.89 / 19.97 ms for door and window changes. This includes the wait until the next Survey update and excludes display scan-out. The uncapped build p99 was 15.25 ms despite a 1.26 ms median. Build edits averaged 525 µs for contributor handling and publication and 40 µs for occupancy publication. Timers have different scopes. Do not add discovery to its parent observation or process CPU to elapsed frame times.
* Separate headless discovery with two matches took median 0.2, 1.4 and 12.8 µs at 11, 100 and 1,000 synthetic registrations. The application keeps linear discovery. With a local 38-piece search and 240 returned cells, median local search plus one aligned tile copy took 44.4 µs at 38 pieces, 43.7 µs at 1,000 pieces and 44.2 µs after moving the extra construction to a 3 km offset. This isolates local demand from world extent. It excludes startup, full publication, render and save costs.

[Raw results](evidence/pw.0c/measurements.txt) include whole-process CPU ms/frame, GC counts, managed heap snapshots in bytes, first-use main batch µs, refresh and sample totals, mean timed point query µs, per-edit costs, last local candidates and drawn counts. Vertices count logical submissions with 60 per instanced cell. The retained registry, mesh buffers and Godot objects do not have an isolated resident-memory census.

## Verification and next step

Run these commands from the repository root. All routes use isolated output. Only the survey script needs the new fixtures. Omit `-Film` to skip JPEG sequence capture. The linked silent video uses every second 60 Hz game frame and slows selected inspection sequences for readability.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\VerifySurvey.ps1 -Timing -Film
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\VerifyBuild.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Verify.ps1 -Polish
powershell -NoProfile -ExecutionPolicy Bypass -File .\eng\Verify.ps1
```

The survey route, separate restore process and headless checks passed. They cover shared contacts and final contributor removal, damage and materials, hinge state, historical observations, cutaway authority, negative seams, empty volumes, independent test-only bindings, stale contributors, corrupted metadata, probe movement, pause, removal, history limits and both resets. The broken-sidecar warning is intentional. The existing settlement, migration, construction, stair, motion, camera, action and look routes passed. The runtime verification passed 188/188 groups, Next proof and concurrent lanes and public examples.

Review controls and visibility in an existing player world before expanding the scope. The independent [EF.4B](EF.4B.md) implementation remains in review. A proposed EF.4C observation contract and a separately authorized, read-only Bridge.0 could bring one real consumer-owned field into Survey. No environmental simulation is running here. The [independent voxel application](../PROJECT_MEMORY/FUTURE_RESEARCH.md#independent-voxel-application--deferred) remains deferred until after the first bridge and separate approval.
