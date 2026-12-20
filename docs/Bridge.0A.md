# PW × EF Bridge.0A · Heating the Windward workshop

[Watch the 66.5-second walkthrough](evidence/bridge.0a/workshop.mp4) · [Player guide](../games/Spatial.PlayableWorld/README.md) · [Performance](Bridge.0A-performance.md) · [Checks](evidence/bridge.0a/checks.txt) · [Verification targets](Bridge.0A-plan.md)

**Implemented for review.** The upper air warmed from 25.13 to 27.54°C over 246 thermal seconds with Survey closed and zero reads. The lower layer rose from 17.53 to 19.39°C. Both rendered runs reproduced the same endpoints. A separate process recovered the lit stove, four probes, clock and energy balance.

[![Workshop air after heating](evidence/bridge.0a/warm.jpg)](evidence/bridge.0a/workshop.mp4)

## Try it

From the repository root in PowerShell with Godot 4.7.2 .NET installed at the configured location, run

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Play.ps1
```

1. Enter the workshop through the south entrance from the courtyard. Find the iron stove just left of the red chimney at X −7, Z −11 m. On foot, approach within 3.4 m, aim at the firebox and press **E** when prompted. The same action extinguishes it.
2. Open Survey with **I** or **F8**. Press **F7** for the pointer and choose **Temperature**. Try **30×**. This advances the air clock alone. Compare the Floor and Ceiling presets in Height or cut through the chimney in Vertical at Z −11 m.
3. In Probes use Free to place fixed points low and high, then pin both and enable Air °C. Inspect **Air history**. Try a wall Surface and a 100 mm room-side Adjacent point. **L** locks the inspected position. Use **Hold / release air** to keep an old field, **K** for independent occupancy history and **B** to build.
4. Switch to Minimal for the pins. **F7** or right-click releases the pointer. Close Survey with **I**, leave and return. Compare the new readings, extinguish and watch cooling. **F9** saves. To repeat a cold start choose **Reset air experiment**. It clears thermal history and resets the air clock, stove and model while preserving construction.

Existing settlements may have an altered workshop. Check the installation and support rules below before resetting. No owner save or preferences were used in the verification runs.

## Where the state lives

| Responsibility | Owner and contract |
|---|---|
| Construction and occupancy | Windward owns the pieces, physical solids, collisions and edits. The existing Survey map associates contributors with authored volumes. The workshop is the existing main room, ID 4 in the starting world. |
| Stove | [IronStove](../games/Spatial.PlayableWorld/IronStove.cs) provides the physical fixture, collision, flame and light. [WorkshopHeat](../games/Spatial.PlayableWorld/WorkshopHeat.cs) owns installation, the Foundry 01 source, power and lit state. Direct use requires an unobstructed interaction. Cutaways do not remove collision. |
| Numerical state | [LayeredAir](../src/Spatial.Thermal/LayeredAir.cs) owns temperatures, time, integration, energy and published values independently of Godot. The Windward adapter advances it during ordinary play. |
| Discovery | Spatial.Volumes associates channel 201, air temperature in kelvin, with resource 1001. Only structural membership and relevant construction changes require registry work. |
| Access | Spatial.Observations binds a typed immutable field to the room, structure, owner lifetime, revision and source time. A new numerical publication replaces the provider reference without structural publication. |
| Display | Survey consumes sampled values in °C and the published layers and support for its overlay. The fire effect, pins and mesh have no role in heating. |

The simulation runs while the player is elsewhere, in flight, in Build or using Survey's cursor. Game pause and menus that suspend play stop advancement. No offline advancement. The default is a 100 ms step and 200 ms publication. The panel offers 5 or 10 Hz stepping, 1, 2 or 5 Hz publication, air-only pause and 1/5/10/30/60× time. Each frame carries fractional time forward and processes due steps using the selected delivered power. A support change also publishes immediately. Probe deadlines remain independent. The adapter checks the actual current reference, registry instance, structure, quantity and age against the thermal clock with a publication interval plus one step of allowance. It reacquires on change.

## Heat balance

The authored box spans X [−14, −4), Y [0.18, 4.08), Z [−16, −4) m. The upper layer starts at Y 2.13 m. Each half uses **234 m³ gross**, including displaced space. This fixes capacity across edits. Density 1.2 kg/m³ and specific heat 1,005 J/(kg K) give C = 282,204 J/K per layer. Both start at ambient A = 283.15 K (10°C). The two well-mixed temperatures L and U obey

```text
C dL/dt = 0.22 P + 160 (U − L) + 105 (A − L)
C dU/dt = 0.78 P + 160 (L − U) + 135 (A − U)
```

Conductances are W/K. Delivered power P defaults to 8,000 W when installed and lit. Select 1, 3, 5, 8 or 10 kW or Off. Selecting a positive preset leaves ignition to E. These are gameplay assumptions. There is no fuel, local plume, masonry heat capacity, ventilation or changing heat loss through doors.

Double-precision explicit midpoint evaluates internal exchange once per substep and credits equal and opposite joules. Signed ambient energy and supply are integrated at the same midpoint. Residual equals change in stored energy less supply and signed ambient energy. The maximum substep is 0.2 s. Each layer's outgoing conductance divided by capacity must be at most 1/s. With constant forcing in a substep, this linear midpoint update equals averaging the original state with two forward Euler steps of that size. The supported coefficients keep both Euler steps nonnegative and stable.

| Elapsed air time | Power over preceding interval | Lower °C | Upper °C |
|---|---:|---:|---:|
| Start | Off | 10.00000 | 10.00000 |
| 1 min | 8 kW | 10.38561 | 11.29231 |
| 5 min | 8 kW | 12.10266 | 15.85075 |
| 20 min | 8 kW | 19.13479 | 27.22562 |
| 30 min | 3 kW | 20.46214 | 25.41697 |
| 60 min | Off | 16.08184 | 15.89259 |

The [portable test](../tests/Spatial.Tests/AirTests.cs) supplied 11.4 MJ with final residual +9.62 × 10⁻⁷ J against a 0.01 J bound. The lower layer can continue warming briefly as heat leaves the upper layer. Separate cases checked equilibrium, insulated exchange, 4.8 MJ closed heating, identical state at different publication schedules and restart. A symmetric 6 kW control with 105 W/K loss per layer gave absolute one-hour errors of 2.31 × 10⁻⁹ and 9.26 × 10⁻⁹ K at 10 and 5 Hz against the exponential solution, within 0.0001 K. This checks integration accuracy. The assumed workshop conductances still need empirical validation.

## Air support, edits and history

A position outside the half-open registration returns Outside. Inside, an immutable copy of contributing construction solids and the simplified stove solids checks bounding boxes then inverse-transformed local boxes. A solid point returns Unsupported. A gap can contain air in a conservatively occupied half-metre cell. Tests include timber, masonry, the clear chimney bore at (−6, 1.6, −11) m, a point 2 mm inside a wall and adjacent clear air. Removing the panel makes the wall point available. Undo restores exclusion. This describes construction and fixture geometry only. It does not prove an enclosure or model displacement by characters and scenery.

Material, geometry and applicable hinge changes rebuild support and publish a compatible field without erasing the energy balance. Wear and unrelated edits leave support alone. As a bounded safeguard the workshop needs at least twelve contributing ground-level FloorTiles and twelve UpperBays. Below that threshold the model suspends and its provider becomes unavailable. The installation also needs the floor tile centred at (−7, 0, −11) m and clearance. Losing either removes and extinguishes the stove. Restoring support permits relighting. Build checks conflicts. Loading or undoing conflicting construction preserves the pieces.

Body readings follow physical feet, knees, torso and eyes, including crouch. Aim and fixed probes distinguish surface, offset and free points. Up to four pins can compare temperatures. A 240-entry timestamped air ring per probe is separate from the 24 occupancy records. The plot uses active Survey seconds and leaves gaps for missed or unavailable measurements. Stale samples, changed coverage, paused sampling and missing providers are identified. A held air observation keeps its original values **and geometry** across live changes. Release, reset or reload ends that diagnostic retention. Graphs and holds are transient.

Filtered lists select a visible match and cycle only through visible matches. Empty results disable edits. Rename remains tied to the selected identity. Closing or switching away from management clears the editing context. Hidden controls cannot rename or delete items through gameplay input. Pins remain independent of list filters.

## Reading the images

The overlay uses two aggregate colours, a fixed adjustable 5–30°C default scale and 42% default opacity. Volume uses an inset shell. Vertical and Height display sections. Both layers can be isolated. Through walls shares the Survey X-ray control. Each 125 mm display patch tests its centre, so thin solids and exact boundaries deserve a point probe. Clear gaps in the tint represent exclusions. Row merging limits geometry. Two meshes reuse support between publications and refresh colours. No extra local temperature variation is drawn.

| Walkthrough | Actual rendered frames |
|---|---|
| Entry and ignition | [Courtyard](evidence/bridge.0a/outside.jpg) · [Inside](evidence/bridge.0a/inside.jpg) · [Cold](evidence/bridge.0a/cold.jpg) · [Lit](evidence/bridge.0a/lit.jpg) · [Stove](evidence/bridge.0a/stove.jpg) |
| Thermal vision | [Controls](evidence/bridge.0a/controls.jpg) · [Volume](evidence/bridge.0a/volume.jpg) · [Vertical](evidence/bridge.0a/vertical.jpg) · [Horizontal](evidence/bridge.0a/horizontal.jpg) · [Floor](evidence/bridge.0a/floor.jpg) · [Ceiling](evidence/bridge.0a/ceiling.jpg) |
| Support and edits | [Adjacent](evidence/bridge.0a/adjacent.jpg) · [Solid](evidence/bridge.0a/unsupported.jpg) · [Bore](evidence/bridge.0a/bore.jpg) · [Build](evidence/bridge.0a/build.jpg) · [Removed](evidence/bridge.0a/removed.jpg) · [Repaired](evidence/bridge.0a/repaired.jpg) |
| Observation | [Body](evidence/bridge.0a/body.jpg) · [Pins](evidence/bridge.0a/pins.jpg) · [History](evidence/bridge.0a/history.jpg) · [1280×720](evidence/bridge.0a/small.jpg) |
| Continued simulation | [Away](evidence/bridge.0a/away.jpg) · [Return](evidence/bridge.0a/return.jpg) · [Warm](evidence/bridge.0a/warm.jpg) · [Cooling](evidence/bridge.0a/cool.jpg) · [Restored](evidence/bridge.0a/restored.jpg) |

The 1080p movie uses 1,995 game frames at 30 fps with scripted movement and camera positions, actual input actions and [optional captions](evidence/bridge.0a/workshop.srt). The air clock is accelerated to 30× on screen. A brief obstructed camera transition and the final relighting for the restart test are omitted. No thermal results were generated by the edit.

## Saves and restart

Keep `windward.bin`, `windward.bin.inspection.json` and `windward.bin.air.json` together with original write times. Construction format 2 remains intact. Survey format 1 adds a pairing token and retains the construction fingerprint and write-time check. Its port rejection remains in place. Older saves without a thermal association initialize cold. [AirSave](../games/Spatial.PlayableWorld/AirSave.cs) stages the air file first with a temporary replacement and backup. The Survey token commits the pair. Validation covers history, volume, structure, resource, source, configuration, clock, bounds and energy. The model restores its lifetime, state, revision, source, rates and pending time, then publishes into the new registry instance. Readers from another instance cannot bind silently.

The restart case saved at 1,574.3 thermal seconds with 11.036 MJ delivered. The first processed frame reached 1,574.6 s at 30×. A deliberately corrupt air file triggered a warning and cold restart, preserving the invalid file on replacement. These files do not form one atomic transaction. Interrupted writes can lose the current experiment. Losing both sidecars can be indistinguishable from a first initialization. Prefer complete backups.

## Reproduce and interpret cost

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1
dotnet build games/Spatial.PlayableWorld -c ExportRelease
Set-Location games/Spatial.PlayableWorld
.\Verify.ps1 -Polish
.\VerifyBuild.ps1
.\VerifySurvey.ps1
.\VerifyHeat.ps1 -Film
.\VerifyHeat.ps1 -MeasureOnly
.\VerifyHeat.ps1 -EditOnly
```

Use disposable verifier outputs. Film records frames, while timing runs exclude capture. The [check log](evidence/bridge.0a/checks.txt) includes 189 groups, Next concurrency, public clients, 13 observation groups, Survey, construction, movement, both window sizes, cross-process restore and corruption handling. The older gameplay regressions preceded the mask optimization. The heat routes and ExportRelease build passed again after the final unavailable-provider label fix.

The [timing report](Bridge.0A-performance.md) keeps capped and unlimited results separate. The 60 fps feature-disabled baseline p99 was 16.73 ms and active heating with Survey closed was 16.74 ms. Mean stepping plus publication was about 0.58 µs per displayed frame. The original 60 s, 72.6 m route with 40 edits had 50 frames over 25 ms, p99 79.16 ms. Restricting coverage work to projected bounds reduced isolated panel-edit p99 from 78.62 to 18.63 ms. The corrected **15 s** route with ten edits had p99 19.73 ms. All three frames over 25 ms coincided with synchronous saves, maximum 91.04 ms. There was no repeat full minute on the corrected path. A fresh run measures the checked-out code. Use 44e9b52 to reproduce the original timing path and 9871dc1 for the corrected measurements.

## Next decision

Review ordinary indoor targeting, visual clarity and the time scale in play. Investigate synchronous save stalls separately. For Bridge.0B, start with a versioned topology archive and one editable opening between declared spaces. Verify conservative heat exchange, closed and reopened connections, invalidation, held observations and restart before expanding the building. The current fixed losses cannot establish aperture behaviour. Keep EF.4D and EF.4E on their independent review tracks.
