# Windward · PlayableWorld.0A.1

[Punches in motion](../../docs/evidence/pw.0a.1/actions.mp4) · [Movement and lighting tests](../../docs/PW.0A.1.md) · [Original route](../../docs/evidence/pw.0a/trail.mp4) · [Roadmap](../../PROJECT_MEMORY/FUTURE_RESEARCH.md#playableworld)

![Scout on the workshop trail](../../docs/evidence/pw.0a.1/depth.png)

## Play

From the repository root on Windows, with .NET SDK 11 and Godot 4.7.2 .NET installed, run

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Play.ps1
```

The script builds the C# project, imports on first use and starts the island. Use `-Godot 'path-to-console.exe'` for another installation. Alternatively import this folder's `project.godot` in the .NET editor, build and press Play. Use a separate game window for captured input.

Follow the path straight into the workshop. Turn left before the stair rail and descend beside the west wall. Circle around the back of the cellar and duck under the timber on the far side. Outside, cross the courtyard toward the blue roof, try jumping the low barriers and follow the eastern slope toward the beacon. Entering deep water returns you to the trail.

| Input | Action |
|---|---|
| WASD / mouse / wheel | Move relative to camera / orbit / zoom |
| Alt / Shift / Shift + forward | Walk / run / sprint after 0.8 s |
| Space / Ctrl | Jump / hold to crouch |
| Left click | Punch. Click again during the swing to queue the opposite hand. |
| Esc / Home | Pause and release cursor / restore camera behind player |
| F1 / F2 | Guide / diagnostics |
| F3 | Live tuning, save, load or restore defaults. WASD remains active. |
| F4 | Detach camera or return. WASD, E/Q and Shift control flight. |
| F5 | Reset to trailhead |
| F6 | Freeze the current view and open Rendering & atmosphere |
| F7 / Tab inside F6 | Toggle the original look / hide or reveal the panel |

## Try the new controls

In **F3 → Movement speed**, change **Normal · WASD** for ordinary movement. **Slow walk · Alt** applies while you hold Alt with a movement key. The panel shows the active mode and measured speed in m/s. Changes apply immediately. Save keeps them for the next launch.

Run diagonally across the courtyard. **F2** shows the projected root's frame-to-frame motion on the logical canvas. **F3** lets you toggle interpolation and obstacle prediction independently. Keep the camera still and travel at constant speed for a meaningful comparison. Adjust the five animation multipliers separately from speed. The default normal stride is 12% faster and slow walking is 5.5% faster. Run, sprint and crouch retain their previous rates.

Click while moving or jumping. The [action layer](ActionLayer.cs) winds up, turns the chest, extends one fist and guards with the other. One follow-up can be buffered at a time. The pose releases automatically. There are no hits or damage.

Use **F6** on the trail or inside the workshop. Try Original, Vibrant, Soft natural, Stylized depth (default) and Indirect lighting. Adjustments create a custom look. **F7** temporarily shows the PW.0A lighting and materials. **Tab** keeps the comparison active with the panel hidden. Select Original from the menu to keep it after closing. Esc, F6 and Done resume the game. Save to one of three slots in `user://atmosphere.cfg` to persist a look. The last saved slot loads on launch. Loading a different slot previews it until you save. The measured interval includes rendering and any frame cap. Allow the sample to settle after changes.

![Lighting controls](../../docs/evidence/pw.0a.1/desk.png)

Settings live in `user://trail.cfg`. Default camera arm 3.05 m, pivot 1.53 m, right offset 0.215 m, pitch 7.5° down, vertical FOV 55°, zoom 1.5–5 m. Look 0.135/0.115 degrees per pixel, pitch −58° to 72°, inversion and recentering off. Follow rates 32/15 per second and obstruction recovery 6. Dynamic framing adds up to 15% distance and 2.75° pitch. [Orbit](Orbit.cs) sweeps a 17 cm sphere from inside the capsule, anticipates lateral obstructions and fades the player at close range. A low exit can hold the camera down until the arm clears.

[Motor](Motor.cs) uses a 90 Hz CharacterBody3D with 0.32 m radius and 1.82/1.43 m standing/crouching heights. Speeds 1.4 / 3.5 / 5.5 / 7.5 / 1.5 m/s for walk, normal, run, sprint and crouch. Acceleration 29, braking 37 and gravity 18 m/s². Turn rate 17 per second. Jump 6.1 m/s with 105 ms grace and 140 ms input buffer. Step assist 0.22 m, snap 0.32 m, slope limit 46°. Headroom query gates standing.

## Character and world

The supplied [Y Bot](Scout) imported with 65 Mixamo bones, two skinned surfaces, 35,440 combined vertices and 1.805 m rest height. It matched the four selected clips directly and had a run stride closer to the intended speeds than X Bot. Its FBX materials have no albedo maps. [Outfitter](Outfitter.cs) supplies painted materials, hat, scarf, pack and guards. It strips forward displacement from the walk and run, blends by actual speed, uses the airborne portion of jump and adapts idle/walk for crouch. No dedicated crouch, landing or sprint clip. Turns follow movement. Some foot drift, accessory overlap and stair contact error remain possible without IK.

Moved the five original FBXs and their import descriptors from tmp/Mobiles/y_bot. The alternate X Bot, the separately textured Ch36 mesh with different bone prefix, remaining clips and historical prefab files remain in tmp/Mobiles. Those prefab references belong to an older application. No licence or attribution file was found in the supplied set. Confirm rights before external distribution. The two supplied screenshots informed framing only.

One metre per unit, +Y up, initial forward −Z. The sandbox's workshop, pump house, cellar, open court and raised perimeter informed a new human-scale layout. [Landscape](Landscape.cs), [Village](Village.cs) and [Orchard](Orchard.cs) build deterministic visual batches, physical solids and a separate half-metre Spatial.Core.Next occupancy publication. The planting pass uses the latter to reject structural overlap. It covers static axis-aligned building boxes, with separate exclusion areas for open interiors. It is not a full physics proxy. Godot handles terrain, ramps, collisions and shadows. Scenery, water and the beacon are illustrative. No construction, environmental solver, swimming or saved world state yet.

## Rendered verification

Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Verify.ps1 -Polish -Output artifacts/pw01/replay` for the new action pairs, matched camera captures and actual frame caps in addition to controls and traversal. Tests use separate settings files. See [PW.0A.1](../../docs/PW.0A.1.md) for results and remaining limitations.

### Original PW.0A baseline

Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Verify.ps1 -Timing` from the repository root. Omit `-Timing` for just controls and shots. The default output is artifacts/pw0a. The [route](Route.cs) uses automated input and camera commands. The player walks into the workshop, descends, turns, climbs back out and exits without teleporting. Subsequent independent test scenes reset position. The silent 720p30 clip samples every other frame of a fixed 60 Hz render. It includes these cuts. Capture runs are separate from timing.

The [standing view](../../docs/evidence/pw.0a/standing.png) places the hat near 41%, feet near 96% and centre near 46% of width. The silhouette spans about 55% of screen height. The 1.81 m centreline projects from 41.2% to 94.8%, with the boot and hat extending past it. [4:3 check](../../docs/evidence/pw.0a/standing43.png) retains the same vertical projection.

| Outdoors | Indoors | Tools |
|---|---|---|
| [Walk](../../docs/evidence/pw.0a/walking.png) | [Doorway](../../docs/evidence/pw.0a/doorway.png) | [Live tuning](../../docs/evidence/pw.0a/tuning.png) |
| [Sprint](../../docs/evidence/pw.0a/sprint.png) | [Inside](../../docs/evidence/pw.0a/inside.png) | [Flight overview](../../docs/evidence/pw.0a/overview.png) |
| [Side](../../docs/evidence/pw.0a/side.png) | [Stairs](../../docs/evidence/pw.0a/stairs.png) | [Near wall](../../docs/evidence/pw.0a/wall.png) |
| [Approach](../../docs/evidence/pw.0a/approach.png) | [Cellar](../../docs/evidence/pw.0a/cellar.png) | [Crouch clearance](../../docs/evidence/pw.0a/crouch.png) |

Godot 4.7.2 .NET Debug on Windows, Ryzen 7 7800X3D and RTX 4070 Ti SUPER. Forward+ Vulkan, 1600×900, VSync off. The project setting of 2 maps to 4× MSAA, verified in PW.0A.1. One run per mode. Frame intervals measure time between process callbacks for 33.5 s, excluding the first second and the final pose. These are engine timings. Display latency and GPU counters were outside this test.

| Mode | Frames | Median ms | p95 | p99 | Max | Mean reported physics ms | Managed B |
|---|---:|---:|---:|---:|---:|---:|---:|
| [60 cap](../../docs/evidence/pw.0a/paced.log) | 2,008 | 16.670 | 16.914 | 17.012 | 20.862 | 0.575 | 82,000 |
| [Uncapped](../../docs/evidence/pw.0a/uncapped.log) | 38,147 | 0.728 | 1.560 | 1.745 | 6.234 | 0.589 | 1,368,000 |

No measured managed collections or GC pauses. No sustained physics bottleneck evident. GPU costs were not isolated. The paced camera arm reached 1.28 m, with a largest recorded change of 0.34 m between samples. Fast corners can still contract abruptly. Initial renders exposed a flooded basement, interior tree, close-camera snaps and unreleased clip imports. The corrected route passed the checks for transitions, jump, overhead clearance, settings, free flight, step assist, recentering, slopes and recovery. Fresh-cache launch and repeated shutdown worked. Debug, ExportDebug, ExportRelease and the existing Viewer build passed. No packaged game export was tested.

**Human review remains important.** Try the workshop turn at varying speeds, orbit against a corner and assess mouse sensitivity, stride and camera comfort over a longer session. Next proposed milestone is PW.0B, modular building edits and basic edit persistence.
