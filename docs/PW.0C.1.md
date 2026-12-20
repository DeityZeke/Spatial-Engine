# Windward · PW.0C.1 · Using Survey

[Play](../games/Spatial.PlayableWorld/README.md) · [Mouse walkthrough](evidence/pw.0c.1/survey.mp4) · [Measurements](evidence/pw.0c.1/results.txt) · [PW.0C foundation and controls](PW.0C.md)

PW.0C is accepted after independent review and successful initial owner playtesting. This pass addresses use in the game and measurement correctness. The first complete environmental bridge is still outstanding.

![Survey toolbar in the workshop yard](evidence/pw.0c.1/toolbar.png)

## First walk

1. Walk toward the workshop and press **I**. **F7** gives the pointer to Survey. The camera and movement controls pause while you use it. Click the layer names to toggle them. The arrows beside Occupancy, Volumes, Probes and Cutaway open their settings. Press **F7** again or right-click to resume looking and walking. **I** exits Survey. F8 is an alternative in a standalone game window.
2. Aim at a wall. Click **Details** to see its physical stock, durability, orientation, contacts and published occupancy. **Lock** keeps the selected ID and position as you look elsewhere. **Hide** dismisses the card. Click **Display settings** for opacity, range and floating names.
3. Open **Probes**. Aim with the camera, then press **N** or click **Place**. Try two points on one panel, first Surface and then Adjacent at 100 mm. Their construction solid readings should differ. A shared half-metre cell can report occupied at both points.
4. Type a name or ID in the scrollable list filter. Select an item, then **Rename**, **Move here**, **Visible**, **Pause** or **Pin**. Click the interval to cycle 100, 500, 1,000 and 5,000 ms. Pin any four points. **Minimal** keeps the world layers and comparison while you walk. F7 restores the toolbar. **H** hides or restores the interface. **Escape** leaves text entry, closes a drawer, then returns to camera control. Right-click resumes immediately.
5. Enter **B** to build with the overlays. Build takes its usual controls. Check the physical target ID before acting. Press **I** to clear all Survey effects immediately outside text entry. Ordinary F1/F3/F4/F6 controls remain available after leaving text fields.

All four surface colour modes are mutually exclusive. Collision, grids, volume bounds, markers, slicing and X-ray can be combined. The settings drawers leave space for later groups of real consumer observations without imposing extra gameplay keys. There are no simulated environmental readings.

## Placing and reading points

| Mode | Preview and commit |
|---|---|
| [Surface](evidence/pw.0c.1/surface.png) | Move 2 mm into the struck face along the inward physical normal. The preview identifies the hit and the resulting measurement. |
| [Adjacent](evidence/pw.0c.1/adjacent.png) | Move outward along that normal. Presets span 10 mm to 1 m. Type 1–10,000 mm and press Enter or Set for precise distances. The preview keeps the requested position even when obstructed. |
| [Free](evidence/pw.0c.1/free.png) | Set camera-ray depth from 10 to 60,000 mm. A vertical drop line and cross show the footprint. Use **G** to choose the step and the axis buttons or arrow keys and PgUp/PgDn to refine a placed point down to 1 mm. |

World positions round to millimetres within ±100 m. The mode describes the placement gesture. The stored point stays put after an opening moves or a wall disappears. Repositioning starts a new 24-reading history. Probes, volume bounds and construction IDs persist. Pins, view controls and histories are session-local. The limit is 256 points and 128 registrations. Hidden markers continue sampling when enabled. The measurement layer and Survey must be on for persistent sampling. The pinned strip reports when sampling is off.

**Kit solid** tests the point in current oriented construction boxes. This includes the construction treads, while the physical movement collider uses a sloping hull. It excludes terrain, props, decorative meshes and environmental obstacles. A hit on scenery can still supply a placement normal. **Cell** reports the independently published 500 mm occupancy. Box contributions and distinct contributing parts count coverage of the cell. A point can lie outside all those solids. **Areas** counts overlapping half-open authored bounds. Nothing here certifies indoor air, enclosure, permeability or a particular field value.

The compact reading shows time since sampling in active Survey seconds. The selected history includes the observation timestamp, occupancy publication revision and logical cell. Gold means occupied, mint empty, grey paused and violet awaiting information. The strip runs oldest to newest. A live placement preview may change before a saved observation is due. Its marker and pinned reading retain the last sample together. The nominal 10 Hz observation pass and frame timing quantize delivery. Each schedule keeps its phase across frame jitter and skips missed slots. No synthetic past readings are created.

## What the camera and builder see

[Construction selection](evidence/pw.0c.1/locked.png) · [Blocked action](evidence/pw.0c.1/blocked.png) · [Removal](evidence/pw.0c.1/edit.png) · [Basement](evidence/pw.0c.1/cellar.png) · [Roof](evidence/pw.0c.1/roof.png)

Survey skips cut meshes in its inspection ray. Gold marks the inspected component, violet a locked one. The builder keeps its own collision ray, clearance, reach and placement preview. A second mint outline marks the physical action target in Build or on a mismatch. Red means that target is hidden and blocked. The guard runs on use, material replacement, dismantling and the punch impact event. Reveal the piece to proceed. Locking a visible piece never redirects the builder. Undo and redo remain explicit history operations. Cutaways retain whole intersecting components. They do not change physical movement or authorize placement through an obstruction.

Use the Volumes drawer to filter and select regions. The selected registration highlights contributors. Create a box from two opposite reticle corners. Adjust its lower position with **Move** and upper extent with **Size**. Only custom regions can move or be deleted. Visibility does not affect discovery. A floor shared across two rooms keeps a single construction identity.

## Verification highlights

| Evidence | Result |
|---|---|
| [Comparison](evidence/pw.0c.1/pins.png) · [Minimal](evidence/pw.0c.1/minimal.png) | Selected nonconsecutive points remain visible without keeping the list open. |
| [Open](evidence/pw.0c.1/measuredOpen.png) · [Closed](evidence/pw.0c.1/measuredClosed.png) · [720p](evidence/pw.0c.1/small.png) | The five-second doorway probe retains its previous reading immediately after the edit. With camera and player stationary, the next observation changes the history, pin text and actual submitted mesh colour together. The main geometry refresh counter stays fixed between the edit rebuild and the sample. |
| [Inside bore](evidence/pw.0c.1/bore.png) · [Masonry](evidence/pw.0c.1/brick.png) | Two free points at the same height separate a clear kit point from brick. Both published cells read occupied. The saved set also covers an infill, air 100 mm outside, interior free space, the threshold and outdoors. |
| [Published](evidence/pw.0c.1/published.png) · [250 mm](evidence/pw.0c.1/quarter.png) · [125 mm](evidence/pw.0c.1/fine.png) | The central physical ray clears the bore and the offset ray hits brick. The aligned centre is occupied in published and 500 mm overlap views. Both finer overlap views clear it. At 250 mm, translating the chimney 150 mm changes the cell result for a point 120 mm off centre inside the same opening. Alignment matters. |

Other checks cover a pitched roof, a thin sash, relocation and waiting, marker hiding and pausing, negative coordinates, unchanged assignments, overlap counts, removal and restoration, input isolation, scroll, sliders, locks, boundary contributions and history. Each settlement member's centre is checked against a full contributor count. The performance path culls local members whose bounds miss the cell before examining their solids. A stationary probe reuses its point and contributor result while the construction revision holds. Volume candidates and occupancy still use the current views.

The walkthrough pushes mouse and key events through the Godot viewport. It uses a drawn pointer for capture. Movement, some camera positions and fixtures are scripted. The second door toggle uses the ordinary construction command directly so the camera can remain still after the leaf swings away. Human playtesting should check pointer handoff, marker contrast at range, precision on narrow faces, and the visibility of physical targets during indoor work.

## Save safety

Construction stays at version 2. Survey still reads version 1 sidecars, including a copied PW.0C walkthrough pair tested with original timestamps. Continue to preserve `windward.bin` and `windward.bin.inspection.json` together with file times. A timestamp-only change can represent a separate history with identical bytes. It therefore starts a new survey history and produces a warning. On replacement, an incompatible original is copied to a timestamped `.recovered-*` sibling before normal backup rotation. If the recovery copy fails, the old metadata stays in place. A missing sidecar simply starts fresh. The broken-sidecar, timestamp and failed temporary-write tests use disposable fixtures.

Construction and inspection writes are separate. An interruption can leave a valid construction save without matching inspection metadata. A future explicit world identity and lineage scheme is needed to re-associate ambiguous copies safely. Keep original pairs when recovering data. No verifier uses the owner's live world or preferences.

## Rendered performance

One Windows machine, Godot 4.7.2 .NET Debug application, Forward+, RTX 4070 Ti SUPER, 1920 × 1080 with VSync off. Each cap ran in a separate process. Each scenario warms for 30 frames and measures three wall-clock seconds. Camera yaw and edit times follow the clock. Compare intervals within each cap. Rare tails, OS scheduling and process CPU quantization limit the conclusions.

Frame columns give median / p95 / p99 elapsed milliseconds. The last three columns use the 60 Hz run. Entry is the first instrumented Survey pass in this sequence, excluding the initial control tree, first process launch and presentation. Samples count persistent readings plus applicable preview and body observations. Allocation covers the main thread's frame loop.

| Case | 60 Hz ms | Uncapped ms | Entry ms | Samples | B/frame |
|---|---|---|---:|---:|---:|
| Closed | 16.666/16.721/16.741 | 1.078/1.852/2.085 | 0.00 | 0 | 0 |
| Compact | 16.663/16.938/17.178 | 1.101/1.864/1.938 | 19.24 | 0 | 626 |
| Expanded | 16.668/17.905/18.183 | 1.083/1.882/2.277 | 8.29 | 0 | 2408 |
| Materials | 16.664/16.925/16.994 | 1.126/1.873/2.135 | 10.78 | 0 | 665 |
| Wear and undo | 16.672/17.336/17.668 | 1.128/1.915/2.145 | 1.36 | 0 | 932 |
| Structure | 16.665/16.996/17.110 | 1.118/1.898/2.152 | 2.03 | 0 | 4120 |
| Identity | 16.674/16.971/17.102 | 1.109/1.860/2.130 | 2.97 | 0 | 559 |
| Collision | 16.660/16.903/17.001 | 1.119/1.903/2.135 | 9.54 | 0 | 635 |
| Published | 16.673/17.890/18.137 | 1.163/2.146/2.354 | 6.58 | 0 | 2439 |
| 125 mm overlap | 16.669/20.801/21.497 | 1.097/1.883/4.661 | 6.20 | 0 | 2312 |
| Volume bounds | 16.661/17.107/17.173 | 1.124/1.908/2.139 | 1.46 | 0 | 686 |
| Volume drawer | 16.666/17.219/17.387 | 1.153/1.952/2.193 | 3.72 | 0 | 1143 |
| Probe drawer | 16.658/17.522/17.763 | 1.135/1.880/2.257 | 3.11 | 155 | 2400 |
| 1 point | 16.668/18.889/19.527 | 1.084/1.882/2.578 | 3.03 | 186 | 9029 |
| 16 points | 16.666/19.174/20.122 | 1.096/1.890/3.300 | 1.23 | 651 | 11355 |
| 64 points | 16.662/19.148/19.975 | 1.101/1.894/3.381 | 2.20 | 2139 | 11360 |
| 256 points | 16.661/19.621/20.313 | 1.115/1.917/3.703 | 6.05 | 8091 | 11532 |
| 4 pinned | 16.672/17.022/17.070 | 1.077/1.873/2.080 | 1.11 | 124 | 1423 |
| Combined | 16.661/19.190/19.918 | 1.260/2.261/2.520 | 3.39 | 496 | 45783 |
| Build | 16.672/18.095/18.302 | 1.220/2.241/2.515 | 1.56 | 0 | 12767 |
| Door and window | 16.659/18.054/18.361 | 1.192/2.187/2.367 | 1.90 | 31 | 11440 |
| Repeated UI | 16.666/17.955/18.190 | 1.109/1.913/2.169 | 0.88 | 0 | 1182 |

Closed Survey recorded zero readings, queries, overlay refreshes and main-thread loop allocation. Edit callbacks and loading still have costs. The first compact pass took 19.24 ms in the paced process and 23.20 ms uncapped, including first-use effects. The steady compact p99 of 17.18 ms excludes that entry. Fine reconstruction reached 21.50 ms p99. In the 256-point drawer, the interface averaged 430 µs/frame and persistent sampling averaged 36 µs/frame. The four-point pinned case is a different demand level. Its UI averaged 37 µs/frame.

The 256-point case requests 100 ms intervals. Its first instrumented pass took 6.05 ms versus 65.20 ms in the development run before the bounding check and cadence correction. The earlier run processed 3990 total samples in three seconds. The final one processed 8091. The code preserves the scheduled phase and skips missed observations. A stable state can generate hundreds of readings without changing the marker mesh. Probe management also incurs list, body and reticle work. Use compact pins for ongoing observation.

In the paced hinge case, 6 changed sampling passes reached post-draw in 2.335/2.689/2.689 ms (median / p95 / p99). That clock starts after sampling detects a change. It excludes the wait for the requested interval. The separate command-to-updated-overlay figures were 18.935/19.411/19.411 ms for hinges and 19.781/20.915/20.915 ms for construction. With twelve commands and only a few marker changes, the upper percentiles effectively describe maxima. Post-draw excludes display scan-out.

The combined row ended with 154 pieces, 1692 cells, 7 volumes and 16 markers. It rebuilt the main batch 16 times. The [raw data](evidence/pw.0c.1/results.txt) records average microseconds per frame for observation, persistent sampling, marker preparation, main preparation, main submission and UI. Persistent sampling is included in observation. Query costs are nested in their callers. UI includes card-specific body queries. The first-use figure includes the main timers once. No separate GPU timestamp was collected. CPU ms is aggregate process CPU per frame. GC counts are generation 0/1/2 deltas. Heap is a process-wide managed snapshot.

### Comparison with PW.0C

[Archived results at 5880836](evidence/pw.0c/measurements.txt) used 180 frames per row. At 60 Hz these cover approximately the same duration as the new windows. The original uncapped runs were too short for a matched cadence comparison. The compact UI does less routine reporting. Probe management now includes geometry and preview information. Hinge timing now includes a marker. Treat the figures as workload comparisons across runs, without attributing every difference to one change.

| Case | Previous p99 ms | Current p99 ms | Previous B/frame | Current B/frame |
|---|---:|---:|---:|---:|
| Closed | 16.767 | 16.741 | 0 | 0 |
| Materials | 17.020 | 16.994 | 2133 | 665 |
| Published | 17.701 | 18.137 | 3174 | 2439 |
| 125 mm overlap | 20.879 | 21.497 | 3011 | 2312 |
| 256 points | 17.672 | 20.313 | 13615 | 11532 |
| Combined | 18.921 | 19.918 | 49178 | 45783 |
| Build | 19.009 | 18.302 | 13170 | 12767 |
| Door and window | 17.556 | 18.361 | 11844 | 11440 |

### Sustained gameplay

The 60-second paced replay covered 72.8 m on foot, 40 door and wall edits, 16 active half-second probes and three pins. It recorded 3598 frames, 1920 samples, 244 main refreshes and 274 marker passes. Median / p95 / p99 were 16.671/18.766/19.441 ms. The maximum was 95.57 ms. 10 frames exceeded 25 ms and 1 exceeded 50 ms. Managed allocation was 112.36 MiB with 3/3/2 collections. The maximum includes all game work, including ordinary save handling. This run does not establish its cause or long-session stability.

## Broad contributor scaling

The isolated Godot fixture times 12 successful edits per type after three warmups, undoing outside each sample. The 357-piece settlement includes its ordinary game-side view callback. The synthetic fixtures use the same 38-piece cottage plus distant foundations, without rendering them. Extending the island registration includes all remote pieces while retaining identical local edits and resident construction. The synthetic research bound deliberately exceeds the UI authoring range. Compare broad and distant rows at the same population.

| Pieces | Fixture | Action | Affected | Examined | Copied | Volume µs | Occupancy µs | B/edit |
|---:|---|---|---:|---:|---:|---:|---:|---:|
| 357 | Settlement | door | 4 | 821 | 820 | 259.600 | 26.200 | 86392 |
| 1000 | Distant | door | 3 | 112 | 112 | 50.200 | 21.600 | 18744 |
| 1000 | Broad | door | 3 | 1074 | 1074 | 360.800 | 23.400 | 111096 |
| 10000 | Distant | door | 3 | 112 | 112 | 48.900 | 20.800 | 19896 |
| 10000 | Broad | place | 2 | 10038 | 10040 | 298.700 | 13.100 | 813848 |
| 10000 | Broad | remove | 2 | 10040 | 10038 | 379.600 | 14.000 | 492264 |
| 10000 | Broad | door | 3 | 10074 | 10074 | 1586.000 | 14.100 | 976248 |
| 10000 | Broad | stock | 4 | 10089 | 10089 | 1556.000 | 0.000 | 972680 |
| 10000 | Broad | wear | 0 | 0 | 0 | 0.000 | 0.000 | 432 |

Volume time is the median entire game-side change callback, including reference filtering, staging and publication. Occupancy time includes occupancy maintenance and publication when needed. Examined counts previous references traversed in affected lists. Copied counts the replacement entries handed to the registry once. Internal sorting, temporary lists and immutable copies can allocate more. Managed bytes include the whole command. Geometry payload is 16 bytes per retained logical ID/stamp pair before the edit, excluding storage overhead. The log also includes placement, removal, material and wear rows at every population.

For the same door at 10,000 pieces, three registrations changed either way. Expanding one registration increased median volume work by 1.537 ms and whole-command allocation by 956,352 bytes. The distant control also had a 6.20 ms callback outlier. The broad case peaked at 5.68 ms. These small samples support a median cost finding, with insufficient evidence to order the tails.

**Finding for the independent research track.** The growing affected collection materially increases cost even with a fixed number of registrations and fixed local demand. Simply increasing unrelated resident records outside the registered bounds does much less here. Study contributor replacement and retained metadata separately from spatial discovery. Wear alone avoided structural changes. This experiment leaves Spatial.Volumes and the publication architecture intact.

## Reproduce

From the repository root on Windows with Godot 4.7.2 .NET and SDK 11, run the following commands in sequence. The default output roots are under `artifacts`. Timing and film use different processes. The survey script creates a timestamped directory, runs the original walkthrough and new UX route and restores both saved sets in new processes. It exercises the new route at 1280 × 720 and 1920 × 1080. The expected warnings in the headless test cover a timestamp mismatch, a failed metadata write and malformed JSON.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\VerifySurvey.ps1 -Film -Timing
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\VerifyBuild.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Verify.ps1 -Polish
powershell -NoProfile -ExecutionPolicy Bypass -File .\eng\Verify.ps1
```

Omit the switches for checks and screenshots only. Use `-MeasureOnly` for the scaling, timed and sustained fixtures. The silent film is encoded from every second frame at fixed 60 Hz with slower playback around short interactions. Use an unmodified checkout of 5880836 and its original `VerifySurvey.ps1 -Timing` for the earlier protocol. To repeat the cross-version check separately, copy the original verifier's **demo** directory including both exercise files and `survey.txt` to a fresh absolute directory outside game data, preserving write times. Set process-local PW_DIR to that copy and PW_TEST to buildSurveyRestore for an isolated Godot launch. Clear both before playing.

[Ordinary view](evidence/pw.0c.1/normal.png) · [Hover](evidence/pw.0c.1/hover.png) · [Material](evidence/pw.0c.1/stock.png) · [Display slider](evidence/pw.0c.1/slider.png) · [Context](evidence/pw.0c.1/context.png) · [Expanded card](evidence/pw.0c.1/expanded.png) · [Occupancy](evidence/pw.0c.1/grid.png) · [Volumes](evidence/pw.0c.1/regions.png) · [Combined](evidence/pw.0c.1/combined.png)

The ordinary runtime verification passed 188/188 groups, Next proof and concurrent checks, public integrations and samples. The original builder, migration, settlement, stair, camera, action, appearance and movement routes passed, including five movement caps. No owner save, backup, movement setting or atmosphere preference was used for the tests.

## Next review

Try repeated inside/outside point placement and locking with an existing settlement. Prioritize construction usability or functional objects as independent playable work. The environmental track retains separate review of [EF.4B](EF.4B.md). EF.4C, the first environmental simulation bridge, solver integration, moving attachments and the separate voxel application remain outside this change.
