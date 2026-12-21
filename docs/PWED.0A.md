# Windward × Environmental Dynamics.0A

21 December 2026 · Implemented for review. Owner playtesting remains open. [Launch and controls](../games/Spatial.PlayableWorld/README.md) · [Plan](PWED.0A-plan.md) · [Frame data](evidence/pwed.0a/frames.csv)

## Try it

From spawn, approach the timber workshop and look to the right of the path. The vane's brass end points downwind. Press I then F7 and click the arrow beside Temperature. Compare the station with the vane and switch Wind to westward flow. Start at 10 °C. Close Survey, approach the iron stove and press E. Reopen Temperature and try 30× with two pinned probes at different heights. Walk outside with Survey closed. Return, check the gap and new temperatures, extinguish the stove, then try −5 and +30 °C. F9 and relaunch to check the saved source and clock. Existing saves stay in their original lineage.

## Who owns what

* Landscape retains a separate Next world for prop footprints. Building still publishes half-metre Next occupancy and retains the continuous construction pieces, transforms and exact physical shapes. The coincident world origin is in metres. Floor twice each signed component for a half-open cell. Convert authored millimetres separately. The 125 mm section samples and two air temperatures have independent support. A 500 mm occupied cell still contains the clear chimney bore.
* [SettlementSpace](../games/Spatial.PlayableWorld/SettlementSpace.cs) updates contributor stamps after committed changes. The authored owner and main bounds identify the room independently of labels and selection. Volumes provides registration and associations. Objects supplies neutral bounds. Observations checks lifetime, view identity, resource, geometry revision, source time and numerical revision. [RoomChannel](../games/Spatial.PlayableWorld/RoomChannel.cs) retains copied inverse transforms and values. Edits can replace support without moving a clock. Hinges matter even where a coarse bit stays set. Wear, user regions and remote edits leave local heat intact.
* The room remains a fixed experiment while the four authored corner upper bays are present. Losing an anchor freezes heat, removes readings and switches the stove off. Losing its floor or obstructing its footprint withdraws the appliance. Reinstatement never relights it. These checks do not prove enclosure. Removing infill changes sample coverage only.
* [EnvironmentRun](../games/Spatial.PlayableWorld/EnvironmentRun.cs) is the same Godot-free client in play and console. It supplies independent watts, reservoir temperature and conductances to [HeatPair](../experiments/Environmental.Dynamics/HeatPair.cs). No section grid, atmospheric arrays or pressure solver. The two finite regions each use 234 m³ × 1.2 kg/m³ × 1005 J/(kg K). Lower and upper exchange at 160 W/K. Exterior links use 105 and 135 W/K. The upper region receives 78%. A single paired midpoint transfer has opposite signs. Positive reservoir joules heat the room. Energy change equals cumulative delivered plus reservoir joules.
* The vane and Survey independently sample ED Velocity at (−6.8, 2.55, 0.5) m at accepted seconds. Procedural mean (3,0,−1) and amplitude (1,0,2.8) m/s use 0.05 cycles/m, 0.09 cycles/s and seed 43. Constant wind uses WindAxes to map east −4 m/s once. World +X east, +Y up, −Z north. This free stream supplies neither face flux nor indoor ventilation. A later provider must supply compatible physical inputs, time and support.
* Simulation accepts 100 or 200 ms intervals. Publications on 200/500/1000 ms deadlines take the first accepted state at or after each deadline. A 500 ms deadline at 5 Hz therefore publishes at 600, 1000, 1600, 2000 ms and so on. Support changes publish separately. Changing output rate starts a fresh deadline. Commands affect subsequent accepted steps. Partial time carries forward. Speed multiplies the environmental clock only. Pause and menus stop its advance. Probe deadlines use gameplay seconds independent of acceleration. Closing Survey suspends reads while its time axis continues. The vane remains an ordinary wind consumer.
* [WorldJournal](../games/Spatial.PlayableWorld/WorldJournal.cs) writes synchronously. Two numbered, checksummed manifests identify the world, model version, room key, source lifetime, support flags, weather, power, accepted time, pending time, next deadline and lifetime energy ledger. Construction bytes include all piece identities and hinge states. The manifest names one of two slots by digest. Write and flush inactive data before replacing the inactive manifest. A time-only save reuses construction and skips unchanged diagnostics. A manual full save refreshes both. A missing inspection sidecar loses annotations and registration history only. Startup validates on temporary owners and restores the newest usable pair, republishes the accepted state and starts a new live reader instance. A failed save leaves the previous head. This covers interrupted writes, without guarantees against media failure or loss of both slots.

## Evidence

[Frame analysis and historical comparisons](PWED.0A-performance.md) · [Deployment and clock checks](evidence/pwed.0a/deployment.txt) · [Game replay](evidence/pwed.0a/replay.txt) · [Numerical checks](evidence/pwed.0a/dynamics.txt) · [Verification](evidence/pwed.0a/checks.txt)

[Ordinary vane](evidence/pwed.0a/vane.png) · [Station probe at 1080p](evidence/pwed.0a/station.png) and [720p](evidence/pwed.0a/station720.png) · [−5 °C and steady wind](evidence/pwed.0a/winter.png) · [Lit stove](evidence/pwed.0a/stove.png) · [Departure](evidence/pwed.0a/away.png) · [Return](evidence/pwed.0a/return.png) · [Independent restart](evidence/pwed.0a/restored.png)

**Independent time.** The [standalone replay](../tests/Windward.Replay/Program.cs) links the same two client files as the game and references only Dynamics. The timed input includes two hinge changes, floor removal and undo, 8 and 3 kW, off, and colder and warmer forcing. It projects construction commands to support transitions without loading scenery. A separate settlement in the headless game executes real edits without Survey. The same inputs also run with Survey closed, active with one probe and with 256. SHA-256 over all 50 accepted records matched across the five runs, normalizing only the random lifetime. The first three had zero requests. Open Survey made 66 and 2616 heat reads. The console and heat-only timing have zero wind reads. During the rendered walkthrough the upper region rose from 25.12 to 27.54 °C over 246 simulated seconds with Survey closed, zero heat reads and the vane operating. All six rate pairs passed, including ten 5 Hz / 2 Hz publications in five seconds. The independent restart loaded 1585.1 s, 44.44 ms pending, 30× speed, steady wind, −5 °C outside and a lit 8 kW stove.

**Control.** Adapted the paired midpoint operation from 0e1dac0, keeping the old source and tests independently runnable. The new owner accepts a single dt in seconds, two independent powers and an exterior K input. It checks finiteness and caps each dimensionless outgoing rate at 0.2. It owns no game defaults or publication. Tests include a 10:30 J/K isolated pair, convergence under step halving and a pulse. The workshop control uses the exact matrix exponential around each segment's equilibrium. The 36,000-interval run ends with the same two temperatures and three joule totals as the historical operator. Errors below are rounded-up bounds against the independent calculation.

| Minute | Lower °C | Upper °C | Largest error K | Absolute residual J |
|---|---:|---:|---:|---:|
| 1 | 10.38561 | 11.29231 | 2.23e−9 | 2.11e−7 |
| 5 | 12.10266 | 15.85075 | 7.90e−9 | 1.81e−7 |
| 20 | 19.13479 | 27.22562 | 9.56e−9 | 1.23e−6 |
| 30 | 20.46214 | 25.41697 | 3.65e−9 | 4.59e−7 |
| 60 | 16.08184 | 15.89259 | 2.59e−9 | 9.63e−7 |
| 61, outside now 30 °C | 16.38448 | 16.29636 | 2.01e−9 | 1.16e−6 |

At minute 60 input was 11.4 MJ and reservoir exchange −8.02077 MJ. With zero source, the warmer reservoir added 199,354 J in the next minute. This checks the direction independently of the visual display.

**Isolation.** The clean game exports use the editor's deployed Debug binaries, not a standalone Windows installer. The PE check verifies every local DLL identity, assembly references and dependency manifest. The only game-side assemblies are Spatial.PlayableWorld, Dynamics, Spatial.Core.Next, Spatial.Objects, Spatial.Volumes and Spatial.Observations. Godot supplies its bindings. Next still compiles the shared CellRayStepper source. Core and Thermal were in the control export only. No historical solver fallback. Internal access is limited here to the game and its standalone test. Initial clean verification caught a collision with ED's existing Balance type in 4fab54a. dbe20e6 qualified the heat state as HeatBalance before game measurement. Ordinary verification passed 190/190 groups plus Next proof and four concurrent lanes. The full suite, standalone Dynamics CleanExport, movement and polish, construction and stairs, Survey and heat scripts passed. The earlier Bridge implementation and supported clients stay intact.

## Reproduce

Use Windows PowerShell from the root with the game prerequisites. Use fresh output directories. The harness exports the control at 6593d58 and the playable candidate at 0947824. Verification at 72beeca adds the standalone replay, script and test changes and a path guard for non-build test modes. These do not change the measured route.

```powershell
$game = 'games/Spatial.PlayableWorld'
$out = 'artifacts/pwed0a'
& "$game/MeasureWorld.ps1" -Revision 6593d58 -Folder "$out/before"
& "$game/MeasureWorld.ps1" -Revision 0947824 -Folder "$out/after" -Candidate
& "$game/CheckStartup.ps1" -Folder "$out/before"
& "$game/CheckStartup.ps1" -Folder "$out/after"
& ./tests/Windward.Replay/Report.ps1
& ./tests/Windward.Replay/CompareExchange.ps1
& "$game/VerifyHeat.ps1" -Output "$out/suiteHeat"
& "$game/VerifyBuild.ps1" -Output "$out/suiteBuild"
& "$game/VerifySurvey.ps1" -Output "$out/suiteSurvey"
& "$game/Verify.ps1" -Polish -Output "$out/suite"
dotnet tests/Windward.Replay/bin/Release/net11.0/Windward.Replay.dll "$out/after/src/$game/.godot/mono/temp/bin/Debug"
& ./experiments/Environmental.Dynamics/Verify.ps1 -CleanExport -Output "$out/clean"
& ./eng/Verify.ps1 -Output "$out/repository"
& ./eng/Verify.ps1 -Full -Output "$out/full"
```

Launch each script with `powershell -NoProfile -ExecutionPolicy Bypass -File` if required by local policy. Timings ran separately from verification. Some functional checks ran concurrently. Any timing lines in those checks are incidental.

## Stop

Owner review remains open. Proposed PW × ED.0B would version the actual workshop south doorway, close the initially open leaf, compare open and reclosed, leaf removed from an intact frame, blocked aperture, undo and restart. Keep signed background and doorway exchange separate and check warm-exterior reversal at matched temperatures. No door-driven heat, discovered enclosures, combustion, smoke, new solver, regional weather or voxel integration here.
