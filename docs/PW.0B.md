# Windward · PW.0B hybrid construction

18 December 2026 · [Launch, controls and first house](../games/Spatial.PlayableWorld/README.md) · [42-second gameplay video](evidence/pw.0b/build.mp4) · [Roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md#playableworld)

**A complete 34-piece house survived a process restart.** The scripted player walked from the trailhead to the eastern clearing, laid stone foundations, assembled a timber frame and infill, added direct sections, ceiling tiles, a door and a shutter, then entered and crossed the room. Both leaves opened and closed. The player dismantled and restored the shutter, punched the door once and saved. The next process verified the count and the door's 12 damage points. [Construction log](evidence/pw.0b/buildTour.log) · [Restart](evidence/pw.0b/buildRestore.log).

The [route](../games/Spatial.PlayableWorld/BuildRoute.cs) drives the ordinary motor and orbit with scripted movement and aim. It sends kit choices, snap cycling, clicks and interactions through the game's input handler. It uses no flight, direct insertion or teleport during construction. The restart check repositions the player to compare the house, then places and undoes a rotated freeform foundation. The silent 720p30 recording captures every other frame at fixed 60 Hz up to the save. It excludes the restart and timing passes. Personal playtesting of this new workflow remains open.

| Construction and interaction | Evidence |
|---|---|
| Placement | [Grid](evidence/pw.0b/grid.png) · [Object snap](evidence/pw.0b/joint.png) · [Unsupported post](evidence/pw.0b/unsupported.png) |
| Structure | [Stone](evidence/pw.0b/stone.png) · [Timber frame](evidence/pw.0b/frame.png) · [Partial mixed build](evidence/pw.0b/partial.png) |
| Occupation | [Closed exterior](evidence/pw.0b/closed.png) · [Open door](evidence/pw.0b/door.png) · [Open shutter](evidence/pw.0b/window.png) · [Interior](evidence/pw.0b/interior.png) |
| Editing | [Shutter removed](evidence/pw.0b/remove.png) · [Saved](evidence/pw.0b/saved.png) · [Restored](evidence/pw.0b/restored.png) |
| Further checks | [Freeform with 1 mm nudge](evidence/pw.0b/freeform.png) · [Rotated](evidence/pw.0b/rotated.png) · [Editable cottage](evidence/pw.0b/cottage.png) · [122-piece scene](evidence/pw.0b/yard.png) |

![Direct and manual construction in the same house](evidence/pw.0b/partial.png)

## Playing and authoring

The owner's trail.cfg supplied the new normal speed of 2.0 m/s and 1.0× playback (previously 3.5 and 1.12×), and Alt speed of 1.3 m/s (previously 1.4). Alt playback stays at 1.055×. The 1920 × 1080 setting, interpolation, separate stride tuning, punches, atmosphere desk and developer camera remain. Build eases the camera an additional 0.29 m across the shoulder to clear the reticle. The ordinary close arm returns on exit. The camera can fade Scout completely inside the 4 m room. The condition is visible in the interior capture.

The starter cottage at X 2–6, Z −4–0 uses 38 ordinary editable parts including a pitched roof and gables. The clearing to the east of the trail has fewer trees and ground details. Terrain rises farther south. A foundation test includes a slope at Z 21. The existing workshop, pump house, terrain and props retain their own authorship. Future workshop migration could replace ordinary bays with stable seeded piece IDs and save player overrides. Keep custom cellar cuts, stairs and ornamentation separate until the catalog can reproduce them. Avoid publishing a static collider and an editable copy simultaneously.

### Three kits, 27 selections

* Sections include 2 × 2 m foundations, complete wall, doorway and window bays, working door and shutter, flat ceiling, roof slope and stairs.
* Framing includes a 2.4 m stud, 2 m header, infill, door and window frames, brace, 2 m and 1 m posts and 4 m beam.
* Finishing includes full and half floor, 1 m beam, half-height and half-width walls, ridge, stepped triangular gable, fence and railing.

A 0.2 m header brings a full bay to 2.6 m. A 0.18 m floor matches the 2.78 m stair rise. Clear door size is 1.04 × 2.16 m for the 1.82 m character. The shutter fills a 1.2 × 1.1 m opening. A complete wall command expands to only missing studs, the header and an independent panel or opening frame. Reused posts retain their original IDs and materials. Leaves are separate. Dismantling infill leaves the frame. Undoing a placement reverses its whole change. Required framing suppresses automatic creation of missing supports. Direct-first selects the direct wall slot. Mode switches leave buildings unchanged.

[Joinery](../games/Spatial.PlayableWorld/Joinery.cs) ranks nearby compatible sites by aim and hit proximity. It retains a prior site within 0.16 m of the best score and supports explicit cycling. A selected site can still be invalid. Door and panel anchors can be found while aiming through an empty opening. The first foundation establishes an optional local grid. Near-lattice extensions recover their position relative to that origin. A 100-tile rotated run stayed within 1 mm of its reference. Integer millimetres and 0.1° yaw are local authoring increments. Godot transforms remain floating point. Vertical offset is independent of horizontal grid spacing.

### Ownership and support

[Kit](../games/Spatial.PlayableWorld/Kit.cs) defines immutable records and profiles. [Building](../games/Spatial.PlayableWorld/Building.cs) owns stable IDs, local member lookup, geometry checks and editable occupancy. [Edits](../games/Spatial.PlayableWorld/Edits.cs) validates transactions, tracks history and writes files. [Yard](../games/Spatial.PlayableWorld/Yard.cs) updates affected bodies and reuses mesh and collision resources. The small before/after callback has no global subscribers. No per-piece processing callbacks are required.

* Authoring uses a 3 m bucket index for nearby candidates. Final checks use oriented boxes with face and edge separation axes, intended joint exceptions, 6 mm overlap tolerance and 14 mm contact tolerance. Actor clearance is conservative. Placement reach is approximately 8 m, interaction 3.4 m. The static island uses its terrain triangles and a finite obstacle list with conservative boxes for round props. Decorative geometry can clip. Foundation tops start 18 cm above the highest of nine samples. All samples must reach the footing within the allowed terrain range.
* Foundations are roots. Decks, posts, beams, full-height narrow sections, low walls, roofs and stairs can carry compatible touching pieces. Floors can extend sideways. Posts and headers carry bays. Panels, frames and braces require both studs and a matching header. Leaves require the exact opening type and pose. Railings and infill cannot carry unrelated parts. A removal checks the affected contact islands from grounded roots. Unsupported cycles fail. Essential pieces resist both dismantling and the final destructive hit until dependents are removed. Arbitrarily long anchored cantilevers remain possible. There is no load or span model.
* A separate Spatial.Core.Next world counts conservative 0.5 m cell contributions from each box, including overlaps. An immutable observation retains its earlier occupancy across later edits. Removing the last contribution clears the cell. Wear and stock changes leave occupancy alone. Static planting observations remain independent. Thin and inclined parts can overstate occupied volume. Ray selection uses actual collision, and placement uses the geometric records. Future wind, heat, light and smoke consumers can choose their own resolution, boundary and material interpretation.
* Door and shutter swings test 17 padded poses against nearby components and player clearance. Collision and occupancy switch at acceptance. The visible hinge eases over 0.24 s. Very fast reversals can visually restart a swing. No air or thermal data is implied by the binary state.

### Creative materials and persistence

| Stock | Provisional density / durability scale / cost | Bare-hand damage | Future interpretation |
|---|---|---:|---|
| Timber | 0.6 / 50 / 1 | 12 | Light, combustible, insulating |
| Stone | 2.3 / 130 / 3 | 2 | Heavy, high heat capacity, compression |
| Iron | 7.8 / 175 / 6 | 1 | Reinforcement, conductive |

All stock is unlimited. Only appearance, durability and impact resistance currently affect play. Health uses `round(strength × (0.6 + √volume))` with summed collision-box volumes in m³. Wear darkens the piece. One strike applies at the 196 ms extension crossing with a facing, visibility and 1.65 m reach check. Replacing stock renews the part under its existing ID. No resource, combat or fire simulation runs.

The local binary format starts with WNDB, version 1, next ID and count (16 bytes). Each 23-byte little-endian record stores ID, catalog byte, three signed millimetre offsets, unsigned yaw in tenths of a degree, stock byte, unsigned wear and open byte. Catalog order and dimensions belong to this version. Connections are derived from validated geometry and poses on load. No meshes, colliders, observations, player preferences or runtime history are serialized. History holds 96 changed-record pairs of arrays, up to four new records for one wall. A new edit clears redo. Undo and redo recheck safety.

Dirty saves run synchronously every six active seconds and at normal shutdown. F9 forces a write. A temporary sibling is flushed and replaces the primary with a .bak fallback. Missing files seed the cottage. Invalid primary data protects the original, attempts the backup and blocks ordinary edits. A confirmed F10 reset copies the prior primary to a timestamped archive and writes an empty world. Check both primary and backup before resetting a damaged save. The loader validates bounds, lengths, identities, poses, intersections and grounded support. There is no checksum or cross-version migration yet.

## Placement and stair follow-up

After playtesting, the tile surface itself supplies wall, post and stair sites. Aimed floor positions take priority over projected edge centres. Q still cycles alternatives. Moving the aim more than 20 cm releases that selection. A perpendicular partition can join the body of a plain panel and its header. Openings retain collision checks. Stair centres can shift 30 cm either way across a 2 m tile, leaving 11 cm from the stair edge to the wall centreline.

Full and half floors can now root directly on terrain within 1 mm of the highest of nine footprint samples over at most 362 mm of relief. Adjacent floor and foundation tops snap flush. Terrain roots count during placement, support removal and reload. Elevated floors still require a valid path. Saves retain version 1.

Visible steps, edit checks and occupancy keep the tread geometry. Player and camera collision use a single walkable ramp with a 14 cm flat exit. The motor only applies step assist to steep contacts. In the [90 Hz traversal check](../games/Spatial.PlayableWorld/StairTrial.cs), maximum normal ascent motion fell from 220 mm to 17.45 mm per tick. Normal descent fell from 44.44 to 17.01 mm. Ground contact held throughout all eight passes at default movement and slope settings. Individual boot contact remains approximate. [Before](evidence/pw.0b/stairs-before.log) · [After](evidence/pw.0b/stairs-after.log) · [Wall placement](evidence/pw.0b/wall-stairs.png). The original performance table below predates these changes.

## Performance

One short development run per mode on Windows, Godot 4.7.2 .NET Forward+ Vulkan, RTX 4070 Ti SUPER, VSync off. Figures are median / p95 / p99 milliseconds between process callbacks. The 60 cap uses 180 measured frames per condition, uncapped uses 500. Each scenario settles for at least a second. The empty island and cottage share a camera. The 122-piece view deliberately changes visible demand. [1080p capped](evidence/pw.0b/buildHD.log) · [720p capped](evidence/pw.0b/buildPaced.log) · [720p uncapped](evidence/pw.0b/buildUnlimited.log).

| Workload | 1080p at 60 | 720p uncapped |
|---|---|---|
| Empty | 16.671 / 16.867 / 16.913 | 0.657 / 1.234 / 1.385 |
| Cottage | 16.700 / 16.863 / 16.899 | 0.682 / 1.236 / 1.450 |
| Stationary preview | 16.687 / 16.860 / 16.910 | 0.681 / 1.185 / 1.452 |
| Moving preview | 16.715 / 16.905 / 17.020 | 0.735 / 1.227 / 1.496 |
| Place and dismantle | 16.624 / 16.898 / 16.939 | 0.678 / 1.214 / 1.454 |
| Repeated door | 16.692 / 16.857 / 16.893 | 0.665 / 1.314 / 1.478 |
| 122 pieces | 16.715 / 16.872 / 16.903 | 0.682 / 1.231 / 1.498 |

At 1080p, preview evaluation averaged 55.11 µs per moving frame. Stationary preview evaluated once in 180 frames and published nothing. The moving window allocated 101,912 managed bytes. No collection occurred in the measured HD windows. The uncapped moving window reported one collection in each generation. The 720p capped idle window reached 19.45 ms p99. These short runs do not guarantee sustained frame pacing.

The 15 placements and 15 removals at 1080p took 0.828 and 0.694 ms median respectively to the first Godot post-draw callback. Maxima were 1.120 and 2.125 ms. This excludes input polling and display scanout. Publication totaled 1.087 ms, building 15 collision bodies took 0.646 ms and visual setup took 0.311 ms. Teardown is included in the complete interval only. Ten door changes rebuilt ten bodies, spending 0.343 ms on publication, 0.334 ms on collision creation and 1.522 ms on visual setup. Phase counters overlap complete latency.

### Fixed local demand

[Separate scale run](evidence/pw.0b/buildScale.log). A flat synthetic surface, the same 38 nearby cottage records and one candidate, with distant foundations added to vary residency. Each case measured 1,000 moving proposal and validation calls after 100 warmups, 200 local placement/removal pairs and one save/reload. No distant Godot bodies, meshes, terrain validation or rendering in this pass. This bounds conclusions about dense settlements.

| Residents | Remote X start | Preview median / p99 µs | Edit pair median ms | Save bytes | Save / load ms |
|---|---:|---:|---:|---:|---:|
| 38 | — | 52.5 / 57.1 | 1.544 | 890 | 2.97 / 3.83 |
| 100 | 50 | 37.9 / 42.4 | 1.101 | 2,316 | 3.75 / 3.06 |
| 1,000 | 50 | 37.4 / 41.8 | 1.033 | 23,016 | 7.30 / 20.00 |
| 1,000 | 3,000 | 37.7 / 42.3 | 1.032 | 23,016 | 7.62 / 19.14 |
| 10,000 | 50 | 39.6 / 43.9 | 1.099 | 230,016 | 8.35 / 198.91 |

The local search did not visit the distant owners. Timing order and runtime warmup limit small comparisons. The synthetic preview allocated 328 B per call. At 10,000 pieces Next reported 638,872 B payload and 143,264 B directory for 319,496 occupied cells. Loading allocated 35.96 MB managed in total. These measure different things. Dictionary residency, engine memory and GPU peaks remain unmeasured. Local edits can still traverse a large connected structure, and full saves grow with residency.

## Reproduction and next work

Debug, ExportDebug and ExportRelease builds passed. No packaged executable was tested. During a historical rerun the zoom check began at 3.25 m instead of the intended 3.05 m. Scripted routes now ignore unsolicited desktop input while calling the same input handler. The full historical suite passed afterward, including 60, 90, 120, 144 and uncapped motion. The repeated build and restart produced a byte-identical final save. The owner's trail.cfg hash remained unchanged.

Run from the repository root. Tests use isolated directories under artifacts.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\VerifyBuild.ps1 -Timing -Film
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Verify.ps1 -Polish
```

The first script imports, runs [correctness checks](evidence/pw.0b/buildChecks.log), builds and restarts, then collects scale and 720p runs. Film writes JPEG frames for 30 fps encoding. The additional HD pass used PW_TEST=buildHD, a fresh absolute PW_DIR, --resolution 1920x1080 --disable-vsync --max-fps 60. The second script retains the historical movement speeds and island-only route. The new gameplay replay uses the owner's preferred defaults. Check snap cycling, camera compression, manual building effort and doorway interaction by hand before acceptance. PW.0C should inspect local construction and spatial observations before coupling environmental solvers.
