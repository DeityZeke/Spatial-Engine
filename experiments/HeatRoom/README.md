# HeatRoom

[Measured run and progress report](Results/Report.md) · [Temperature history](Results/History.svg) · [Test plan](Plan.md) · [Godot project](Player/project.godot)

![Godot, just after the plume has reached the ceiling](Results/frame-30.png)

## Play or repeat

From the repository root, play the included recording with the installed Godot 4.7.2 Mono executable.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\experiments\HeatRoom\Run.ps1 -Mode Replay
```

Or open `Player/project.godot` and press F5. No .NET editor build is required for playback. The independent simulation uses the repository's .NET SDK. Run the script without `-Mode` to calculate a fresh run, check it at half the time step and open its recording. `-Mode Measure` runs the solver alone. `-Mode Verify` also plays a 261-frame render check, saves three screenshots and adds Godot performance to the report. Pass `-Godot` with an alternative executable path if needed.

New runs go to a timestamped directory under `artifacts/HeatRoom`. Use `-Output` with an absolute directory to choose another location or to replay an earlier run. A new measurement replaces matching output files in that directory.

* Space toggles pause. R restarts. Click or drag the timeline, or use the left and right keys to seek. Up and down change playback speed. V toggles velocity arrows.
* A 65-second timeline expands early motion and compresses the long cooldown. The hold plays for two real seconds at default speed. The upper clock shows simulated time. The bottom right shows the current time multiplier.
* The left section cuts through the convector. Arrows show projected cell-centered velocities, with square-root length scaling and a 3 mm/s visibility threshold. The upper right shows the highest air layer. The box marks the source footprint and the dashed line the section. Both use the same nonlinear °C scale. The room statistics cover all cells in 3D.
* The player interpolates time samples and smooths display colors between cells. The solver makes every decision on the unsmoothed full grid. The heater switches discretely. Recorded intervals are denser during the rise, settling and hold.

## What is being simulated

This is an independent finite-volume experiment. [Room.cs](Simulation/Room.cs) builds the shell with Spatial.Core.Next, publishes one immutable occupancy view, rejects unresolved support and compiles air pairs and exposed wall faces once. Every step reuses that topology. No existing smoke, heat, wind or activity solver participates. Godot only reads recordings.

| Input | Assumption |
|---|---|
| Enclosure | Closed 4 m wide × 2.5 m high × 3 m deep, 16 × 10 × 12 cells, 944 exposed faces |
| Source | Single ideal convector, x = 0.75–1.75 m, z = 1–2 m, heat delivered to the 16 bottom cells above it |
| Initial and exterior state | Still dry air and inside lining at 20 °C, constant exterior reservoir at 20 °C |
| Air | Density 1.2 kg/m³, specific heat 1,005 J/(kg K), gravity 9.81 m/s² |
| Mixing | Constant effective kinematic viscosity 0.012 m²/s and thermal diffusivity 0.010 m²/s |
| Envelope | Lining capacity 1,000 J/(m² K), air film 2.5 W/(m² K), liner-to-exterior conductance 0.45 W/(m² K) |
| Timing | 0.2 s fixed integration step, 0.1 s sensitivity repeat, 6 h simulated timeout |

[Flow.cs](Simulation/Flow.cs) advances momentum on staggered faces using upwind advection, viscous mixing and vertical Boussinesq acceleration `g (T − 20) / 293.15`. A pressure projection removes divergence with an over-relaxed Poisson solve. Wall-normal velocities are zero and tangential velocity decays toward zero in the solid stencil. A vertical plume, lateral ceiling flow, entrainment and a cooler return path can develop without specifying a circulation pattern.

For each connected face the upstream air temperature carries sensible heat. Diffusion transports heat down its gradient. Each flux is subtracted from one cell and added to its neighbor. Each closed face has its own lining temperature. The air transfers `h A (Tair − Tliner)` watts to it. The liner loses `U A (Tliner − Texterior)` watts. This allows the surfaces to store energy and give it back. The room exchanges no air with the exterior. The energy check covers sensible heat, excluding mechanical work.

[Experiment.cs](Simulation/Experiment.cs) uses a feedback controller to avoid sustaining a hot plume indefinitely. While warming, power in watts is the previous air-to-wall loss plus 600 W/K times the mean air shortfall from 24.3 °C, limited to 12–1,800 W. The small overshoot allows the air to settle toward 24 °C. Once all cells have reached 21 °C and the average lining reaches 23.3 °C, the same source drops to 12 W. These controller parameters were tuned in exploratory runs for this room.

The first qualifying sample starts the clock. Every air cell must remain within 23.5–24.5 °C, with a total range ≤ 0.9 K and mean drift ≤ 0.002 K/s. A failed sample resets the clock. After two complete seconds the source stops. Cooling continues until both the hottest air cell and warmest surface are within 0.1 K of the exterior. Exact uniformity and exact return to ambient are asymptotic ideals. The two-second condition concerns air, not equilibrium of the whole building.

## Reading the evidence

* The [report](Results/Report.md) shows the milestones, clock times, energy, rates, phase costs, timing percentiles, CPU, RAM and sensitivity. The graph changes scales between windows. The air floor and ceiling columns average the lowest and highest layers. The near probe is at (1.375, 2.375, 1.375) m. The far probes average the last 0.5 m of width at ceiling and floor. Arrival means a rise of 0.25 K.
* `ticks-5Hz.csv.gz` and `ticks-10Hz.csv.gz` are generated full-resolution logs. Decompress with a gzip reader. One row describes the interval ending at the stated time, so the row at switch-off contains the last 12 W interval. The next row carries zero. Rates are backward differences and temperatures are endpoint samples. The report and player show the new command at a switch. Large tick files are kept locally and excluded from Git.
* `process-*.csv` samples the .NET process. CPU seconds are cumulative. The 10 Hz check follows the primary run in the same process and retains its history. Compare thermal outcomes between the runs. The timings are single measurements with different JIT and memory histories. `replay.json.gz` stores the selected cuts, air statistics and timing. Per-cell values use millikelvin above ambient and mm/s.
* The late-cooling comparison uses the slower eigenvalue of two well-mixed heat capacities coupled by the film with exterior loss from the liner. The room-scale balance is independent of the grid update. A stationary ambient control and an insulated 500 W × 10 s pulse also run before measurement.

## Basis and limits

The flow sequence follows [Hunt, Cooper and Linden's enclosed plume study](https://doi.org/10.1016/S0360-1323(01)00013-0). The [Boussinesq formulation](https://www.comsol.com/blogs/using-the-boussinesq-approximation-for-natural-convection) retains density variation in the buoyancy force. The surface exchange uses the air-film relation in the [EnergyPlus Engineering Reference, section 3.6.2.3](https://energyplus.net/assets/nrel_custom/pdfs/pdfs_v25.1.0/EngineeringReference.pdf#page=114). The room, coefficients and controller are illustrative choices.

A coarse 25 cm mesh, first-order transport and effective mixing smooth small eddies and steep gradients. The lightweight liner stands in for a multilayer wall. Radiation, furnishings, infiltration, moisture, heater thermal mass and detailed boundary layers are omitted. Mesh convergence and comparison to measured room data remain open. The model illustrates physical behavior and computational cost for this setup. It cannot predict an actual building's heating bill or comfort.
