# Windward · PW × ED.0A

## Courtyard wind and workshop air

Approach the workshop. The red tail and brass arrow on your right mark the courtyard station at (−6.8, 2.55, 0.5) m. The arrow points **downwind**. Press **I**, **F7**, then the arrow beside **Temperature**. The right card shows imposed free-stream speed and bearing toward travel, clockwise from north. **Wind** switches between a variable breeze and steady westward flow at 4 m/s. There is no indoor wind or shelter calculation.

Try **−5**, **10** or **30 °C** with the stove off. Outside air can remove or add heat. The signed MJ figure is cumulative exchange into the room. Watch a temperature change, leave with Survey closed and check again. [Evidence and limits](../../docs/PWED.0A.md).

From the courtyard, walk into the timber workshop through its open south entrance. The dark iron stove is just left of the red chimney as you face the back of the room, at **X −7, Z −11 m**. Approach within 3.4 m and aim at the firebox until the E prompt appears. E lights or extinguishes it. The initial room and ambient reference are 10°C. At 8 kW the upper layer gains about 1.3°C in the first minute. You can walk away, close Survey and come back.

1. Press **I**, then **F7**. Click **Temperature** to toggle the overlay, or its arrow to inspect settings. Try **30×** to accelerate wind and heat together. The overlay shows two aggregate air layers split at Y 2.13 m. No buoyant plume is simulated. Through walls shares Survey's X-ray switch.
2. Compare **Volume**, **Height** and **Vertical**. Choose Floor, Torso or Ceiling in Height. Set Z to −11 m to cut through the stove. Adjust the fixed scale and opacity. Clear gaps are excluded at the overlay's sampling resolution. For a precise test use a probe.
3. Open **Probes** and select **Free** for points above the floor and near the ceiling. Use Surface on a wall, then Adjacent with 100 mm on its room side. Choose **Air °C** for the pinned strip. Pin up to four. **Air history** compares their recent measurements and can hold or release a thermal snapshot. **L** locks a position. K still controls occupancy history.
4. **Minimal** keeps pins visible. Right-click or F7 returns to gameplay. Use B for construction while inspecting. I closes Survey. Esc in ordinary play pauses the world. Flight and Survey cursor mode leave air time running. The temperature panel can pause, change rates, set delivered power or reset the environment to its initial conditions.
5. **F9** saves. Restart and compare the readings. No time passes offline. Back up all `windward-ed01.bin*` files together, preserving modification times.

An occupied half-metre cell can contain usable air. Solid timber, chimney stone and the stove exclude air. The room uses a fixed heat-loss model even after doors or walls change. A missing floor or obstructed installation switches the stove off. Restore the workshop floor tile centred at (−7, 0, −11) m and clear the footprint to recover it. Removing a corner upper bay suspends the fixed experiment. Historical control available in [the report](../../docs/Bridge.0A.md) and [watch the walkthrough](../../docs/evidence/bridge.0a/workshop.mp4).

[Mouse controls, measurement guide and performance](../../docs/PW.0C.1.md) · [Watch the new walkthrough](../../docs/evidence/pw.0c.1/survey.mp4)

[Spatial inspection guide and results](../../docs/PW.0C.md) · [Watch the survey](../../docs/evidence/pw.0c/survey.mp4)

[Settlement reconstruction, saves and verification](../../docs/PW.0B.1.md)

[Build a house in Windward](../../docs/evidence/pw.0b/build.mp4) · [Construction report and evidence](../../docs/PW.0B.md)

[Punches in motion](../../docs/evidence/pw.0a.1/actions.mp4) · [Movement and lighting tests](../../docs/PW.0A.1.md) · [Original route](../../docs/evidence/pw.0a/trail.mp4) · [Roadmap](../../PROJECT_MEMORY/FUTURE_RESEARCH.md#playableworld)

![The workshop, cottage, pump house and lighthouse](../../docs/evidence/pw.0b.1/harbour.png)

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
| F4 | Detach camera or return. WASD, E/Q and Shift control flight. Press B while flying to build. Use Space/Ctrl for height in Build. |
| F5 | Reset to trailhead |
| F6 | Freeze the current view and open Rendering & atmosphere |
| F7 / Tab inside F6 | Toggle the original look / hide or reveal the panel |
| I / F8 | Enter or leave Survey. The standalone window avoids editor shortcuts. |
| F7 in Survey | Release the pointer. F7 or right click returns to the camera. |

## Inspect a building

**Start with I, then F7.** Click a layer name to toggle it. The chevrons open controls for occupancy, volumes, probes and cutaways. Click **Details** to expand the card, **Lock** to keep the selection, or **Minimal** to keep pinned readings while walking. F7 restores the toolbar. Escape dismisses text entry, settings and pointer control in that order. H hides the interface for a clean capture.

On **Probes**, choose **Surface** for a point 2 mm inside the hit face, **Adjacent** for an outward offset, or **Free** for depth along the camera ray. Enter a distance in millimetres and click **Set**. Use F7 to aim, N to place, or release the pointer again and click **Place**. Select by name or number in the scrollable list. **Pin** compares up to four chosen points. Measurements stay fixed as construction changes. The marker shows the latest published cell reading. A clear point can share an occupied cell with a nearby wall.

**Build uses physical targets.** Gold highlights the Survey selection and violet marks a lock. The physical target uses mint or red with an ID. Reveal a hidden part before using, punching, replacing or dismantling it. Press I to restore all visibility.

Approach the workshop, press **I** and point at a panel. Press **J** for its contributors and material definition. **2** shows condition. Punch with the left button, then use **3** to inspect support. Press **L** to pin the selection and **K** to hold the published grid. Enter **B**, dismantle with **Delete**, leave Build and inspect the red cells. **B**, **Ctrl+Z**, **B** restores the part. Press **K** to release the comparison. Build retains its normal keys while the selected overlays remain visible.

**Tab** cycles Layers, Regions and Probes. On Regions, **N** marks two opposite corners, **R** names the box and **X** isolates it. On Probes, aim at a closed door, press **N**, name it with **R**, then toggle the door with **E** in reach. Use **T** to select the next item. **9** slices the scene. **Backspace** on Layers clears the filters. Fly above the workshop with **F4**, aim at the chimney and press **P**, then **U** to inspect the bore at finer local resolutions.

Survey annotations and probe setups are optional. Missing or mismatched inspection metadata starts a new Survey history. Construction and environmental state restore together from the newest verified generation.

## Build your first home

At spawn, turn right and walk around the near end of the fence. The clear meadow east of the trail is approximately X 3–13, Z 8–17. F2 shows coordinates. Try editing the workshop first. Aim beside the doorway and press **B**. Check the target and ID, use **Delete** to remove a panel and **Ctrl+Z** to restore it. Use **E** on a closed glass sash or a shutter and stand clear of the swing. The cellar, cottage, fences, pump house and lighthouse use the same controls.

**Tab** cycles five kits. Kit four includes the glass sash, upper bays, wide gables, flue slope, chimney, cellar wall, wide stairs and steps. Kit five contains the tower sections and sill. Use timber for red roof slopes or iron for blue. The wide cellar flight spans two floor tiles. Aim along their seam at the bottom and use **Q** to cycle orientations. **F4**, then **B**, lets you work from the camera within 8 m of high roof and tower pieces.

1. Press **B** and aim down at the grass. Press **M** for stone and click to set a foundation. Aim toward each outside edge to add three more in a square. Green previews can be placed. Red previews explain the obstruction.
2. Cycle **M** back to timber. Choose **2** and aim at a foundation edge to build a complete wall. **Q** cycles nearby options, including shared edges. The gold dot marks the proposed anchor.
3. Use **3** for a doorway wall, then **4** aimed into the opening for the door. Use **5** then **6** for a window wall and shutter. Aim at headers with **7** for a flat ceiling or **8** for a roof slope. A pair of opposing slopes spans 4 m.
4. Press **B** again. Aim at the door and press **E** from a step back. Leave room for the swing. Open shutters the same way. Aim at the swung leaf to close it.
5. **F9** saves. A dirty world also saves every six active seconds and on normal exit. The next launch loads the same building. Player position resets at the trailhead.

For manual framing, **Tab** to the frame kit. Place two **1** posts 2 m apart, aim at their tops for a **2** header, then aim between them for **3** infill, **4** door frame or **5** window frame. Use **6** to add a brace. Direct placement shares those same parts.

**Interior walls and stairs.** Aim at the top of a floor or foundation. Walls and posts follow the tile's grid, including the centre and 0.5 m offsets at the default setting. Rotate with **R**. A partition can meet a plain wall between its corner posts. For stairs, aim at the floor toward the left or right of the run to tuck them beside a wall, or aim down the middle to centre them. The side positions leave clearance for timber trim. Turn off object snapping with **V** for independent positioning.

Full and half floors can sit directly on gentle terrain. Their top matches a neighbouring foundation on level ground. They rest on the highest sampled point, so the downhill edge can show a gap. Use foundations for a deeper base.

| Key | Action in Build |
|---|---|
| B, right click, Esc | Leave Build. Outside Build, B enters and left click punches |
| Tab, 1–9 | Cycle five kits, select a slot |
| M, F | Timber / stone / iron, optional / required / direct-first framing |
| R, Shift+R, T | Turn forward or backward, cycle 90°, 45°, 15°, 1° or 0.1° |
| G, Shift+G | Cycle 2, 1, 0.5 (default), 0.25, 0.1 m and off |
| V, Q | Toggle object snaps, cycle nearby joints |
| L | Set local grid from a target, or return to world axes over bare ground |
| Arrows, Page Up/Down | Nudge in the piece's horizontal axes or vertically by 100 mm. Hold Ctrl for 10 mm or Alt for 1 mm |
| X | Clear rotation and offsets |
| C, Delete | Replace targeted material at full durability, dismantle one piece |
| Ctrl+Z, Ctrl+Y | Undo / redo up to 96 edits during this session |
| F10 twice within four seconds | Archive and clear all construction. The excavation and furnishings remain. |
| Shift+F10 twice within four seconds | Archive and restore the starting settlement, then return to spawn |

For full freeform control turn off **both** grid and object snaps. Selecting a new piece resets its offsets. Required framing needs existing posts and a header. Direct-first selects the wall kit. All materials are unlimited. If a piece still carries another, remove its dependents first.

Windows stores `windward-ed01.bin*`, `ed01-trail.cfg` and `ed01-atmosphere.cfg` under `%APPDATA%\Godot\app_userdata\SpatialLab - Windward`. The old `windward.bin` lineage and preferences stay separate. If both generations fail validation the game protects them until you deliberately reset. Archive the whole folder before manual recovery.

## Movement and presentation

In **F3 → Movement speed**, change **Normal · WASD** for ordinary movement. **Slow walk · Alt** applies while you hold Alt with a movement key. The panel shows the active mode and measured speed in m/s. Changes apply immediately. Save keeps them for the next launch.

Run diagonally across the courtyard. **F2** shows the projected root's frame-to-frame motion on the logical canvas. **F3** lets you toggle interpolation and obstacle prediction independently. Keep the camera still and travel at constant speed for a meaningful comparison. Adjust the five animation multipliers separately from speed. Normal playback defaults to 1.0× and slow walking to 1.055×. Run, sprint and crouch retain their previous rates.

Click while moving or jumping. The [action layer](ActionLayer.cs) winds up, turns the chest, extends one fist and guards with the other. One follow-up can be buffered at a time. The pose releases automatically. An aimed strike can damage editable pieces.

Use **F6** on the trail or inside the workshop. Try Original, Vibrant, Soft natural, Stylized depth (default) and Indirect lighting. Adjustments create a custom look. **F7** temporarily shows the PW.0A lighting and materials. **Tab** keeps the comparison active with the panel hidden. Select Original from the menu to keep it after closing. Esc, F6 and Done resume the game. Save to one of three slots in `user://atmosphere.cfg` to persist a look. The last saved slot loads on launch. Loading a different slot previews it until you save. The measured interval includes rendering and any frame cap. Allow the sample to settle after changes.

![Lighting controls](../../docs/evidence/pw.0a.1/desk.png)

Settings live in `user://trail.cfg`. Default camera arm 3.05 m, pivot 1.53 m, right offset 0.215 m, pitch 7.5° down, vertical FOV 55°, zoom 1.5–5 m. Look 0.135/0.115 degrees per pixel, pitch −58° to 72°, inversion and recentering off. Follow rates 32/15 per second and obstruction recovery 6. Dynamic framing adds up to 15% distance and 2.75° pitch. [Orbit](Orbit.cs) sweeps a 17 cm sphere from inside the capsule, anticipates lateral obstructions and fades the player at close range. A low exit can hold the camera down until the arm clears.

[Motor](Motor.cs) uses a 90 Hz CharacterBody3D with 0.32 m radius and 1.82/1.43 m standing/crouching heights. Speeds 1.3 / 2.0 / 5.5 / 7.5 / 1.5 m/s for walk, normal, run, sprint and crouch. Acceleration 29, braking 37 and gravity 18 m/s². Turn rate 17 per second. Jump 6.1 m/s with 105 ms grace and 140 ms input buffer. Step assist 0.22 m, snap 0.32 m, slope limit 46°. Headroom query gates standing.

## Character and world

The supplied [Y Bot](Scout) imported with 65 Mixamo bones, two skinned surfaces, 35,440 combined vertices and 1.805 m rest height. It matched the four selected clips directly and had a run stride closer to the intended speeds than X Bot. Its FBX materials have no albedo maps. [Outfitter](Outfitter.cs) supplies painted materials, hat, scarf, pack and guards. It strips forward displacement from the walk and run, blends by actual speed, uses the airborne portion of jump and adapts idle/walk for crouch. No dedicated crouch, landing or sprint clip. Turns follow movement. Some foot drift, accessory overlap and stair contact error remain possible without IK.

Moved the five original FBXs and their import descriptors from tmp/Mobiles/y_bot. The alternate X Bot, the separately textured Ch36 mesh with different bone prefix, remaining clips and historical prefab files remain in tmp/Mobiles. Those prefab references belong to an older application. No licence or attribution file was found in the supplied set. Confirm rights before external distribution. The two supplied screenshots informed framing only.

One metre per unit, +Y up, initial forward −Z. [Settlement](Settlement.cs) supplies a starting recipe. [Building](Building.cs) owns all construction, including the workshop and lighthouse. Its half-metre observation counts overlapping contributors. Use piece geometry to resolve narrow features. [Yard](Yard.cs) supplies Godot visuals and collisions. [Landscape](Landscape.cs), [Village](Village.cs) and [Orchard](Orchard.cs) own terrain, fixed props and vegetation. The planting pass uses a separate prop footprint mask. Workshop heating runs independently of this planting pass. Environmental airflow and swimming remain deferred.

## Rendered verification

Run `powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\VerifyBuild.ps1 -Output artifacts/pw0b1/build` to test settlement edits, migration, construction, reload and stairs in isolated folders.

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

**Human review remains important.** Try the workshop turn at varying speeds, orbit against a corner and assess mouse sensitivity, stride and camera comfort over a longer session. PW.0A and PW.0A.1 were accepted after human playtesting. The historical automated routes retain their original speeds for reproducibility.
