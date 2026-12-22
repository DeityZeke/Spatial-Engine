# EF.1 · Two sealed rooms and a changing doorway

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

**The rooms can store their fields separately and reproduce the continuous solution at similar single-thread cost. They still have to solve pressure together.** Every resolved step matched in the selected quantities and in field checksums. Synchronizing at the doorway took 32,501 pressure sweeps during the connected periods. The result supports a spatial partition. It leaves independent update clocks and distributed scalability open.

[Interactive cross-sections and exchange plots](evidence/ef.1/visual.html) · [Frozen plan](EF.1-plan.md) · [Code, data dictionary and reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Rooms/README.md) · [Performance by process](evidence/ef.1/summary.csv) · [Checks](evidence/ef.1/checks.csv)

## What changed after EF.0

[EF.0](EF.0.md) vented a passive tracer using prescribed supply and exhaust. Here the only edit is which faces connect two equal rooms. No external air, wall heat exchange, pressure boundary, lift applied to smoke or prescribed through-flow. Even the opening direction comes from the resolved fields. This is an insulated, small, scalar experiment. The old room, installed Compact backend, candidate Next backend and maintained environmental modules remain unchanged.

Each 3 × 2.5 × 2 m room has 960 air cells at 0.25 m. The central 1 × 2 m floor-level opening has 32 faces. Half closure leaves 16 faces on one side. Both rooms start at 20 °C. A's heater supplies 1,200 W over 1 m² from 5 to 85 s. A passive scalar enters over it at one unit/s from 20 to 30 s. Ambient equilibrium, including a separate cold door toggle, stays motionless. At 35 s A already has circulation and all ten tracer units. Physical states at an event time precede application of the next step's edit.

### What the air carried

| End time | Preceding state | Gross A → B m³/s | Tracer in B | Lower B | Net energy received by B, kJ |
|---|---|---:|---:|---:|---:|
| 35 s | Sealed | 0 | 0 | 0 | 0 |
| 36 s | First second open | .0121 | .0009 | <.0001 | .079 |
| 55 s | Full width | .1152 | 2.116 | .053 | 4.682 |
| 56 s | First second half width | .0699 | 2.229 | .051 | 4.906 |
| 70 s | Half width | .0689 | 3.222 | .078 | 8.333 |
| 85 s | Sealed again | 0 | 3.222 | .190 | 8.333 |
| 100 s | Sealed, heat off | 0 | 3.222 | .326 | 8.333 |
| 101 s | First second reopened | .0395 | 3.234 | .335 | 8.867 |
| 180 s | Full width, heat off | .0327 | 5.092 | 2.417 | 43.594 |

[History](evidence/ef.1/history.csv) includes the matching B → A gross volumes, signed upper and lower branches, pressure span, internal motion, both scalar directions, inventory and cumulative ledgers. Rates in the table use the preceding second. Arrival tests use the original 0.1 s steps.

* **First opening.** At 55 s the upper branch carried +.1152 m³/s and the lower branch −.1152 m³/s. During that second the two branches carried 366.6 J forward and 32.3 J back, plus 33.3 J by thermal diffusion. Tracer transfer was .1951 forward and .0016 back. The connected pressure span reached .395 Pa. This is a range of the pressure correction in physical units, not absolute atmospheric pressure. The mirrored heater reversed the signed response. The receiver first held 1% of the ten released units at 41.3 s, 6.3 s after opening.
* **Partial closure and isolation.** Halving area immediately cut the next one-second gross rate by about 39%. It did not halve it. Full closure stopped cross-room transfers exactly. The lower half of B first reached .1 units at **76.4 s, while the door was closed**. B redistributed its own stored tracer. A's peak motion decayed after cutoff. The maximum component across both rooms dropped from .341 m/s at 85 s to .083 at 100 s.
* **Reopening.** A was still 4.39 K warmer on average. The upper outflow and lower return resumed with the heater off, peaking at .175 m³/s per direction in the second ending at 107 s. At 180 s the room means still differed by .487 K and peak component speed was .060 m/s. Both upper layers remained warmer. The trajectory did not reach equilibrium. No automatic sleeping claim. Pressure work fell from 449 sweeps in the first reopened second to 180 in the last, while both domains continued updating.
* **Net versus gross.** Over the replay **10.182 m³ crossed each way**. Net air transfer was effectively zero. Advected sensible energy was 47.891 kJ forward and 8.431 kJ back, with another 4.135 kJ net diffusion. Tracer transfer was 6.141 forward and 1.050 back. Preserve the two gross directions and their donors through activity, history and remapping. A zero-net flag would miss most of this experiment.

## The partition test

[Block](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Rooms/Block.cs) adapts [HeatRoom's predictor](../experiments/HeatRoom/Simulation/Flow.cs) with upwind momentum, effective viscosity .012 m²/s, buoyancy from temperature, pressure correction, heat diffusivity .010 m²/s and donor-cell tracer transport. Temperature is excess over 20 °C with volumetric heat capacity 1,206 J/(m³ K). The sensible heat ledger excludes mechanical work. A zero-thickness internal wall blocks normal motion and scalar exchange. Removing a face clears its normal momentum. Tangential stencils span the partition only where both supporting cells are open. Geometry events rebuild local stencil and face lists in existing arrays.

[Resolved](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Rooms/Resolved.cs) runs one 24 × 10 × 8 array domain or two 12 × 10 × 8 domains with separate padded velocities, pressure, scalar state and scratch. The continuous path reads its neighbors directly. The split path exchanges aperture samples and the extra tangential edge needed for prediction. Both apply the same pressure equation with red/black relaxation (1.65, correction threshold 2 × 10⁻⁸, cap 400). Each sealed room must conserve volume. After a sweep, the mean tentative through-speed across equal open faces provides a constant offset to B's scaled pressure. That offset adjusts the room-to-room pressure difference without changing gradients inside B. It enforces the aggregate continuity constraint while allowing either sign at every face. No neutral height, gross magnitude or branch direction is imposed.

Each room performs its own interior prediction, relaxation, correction and transport. A owns each positive x doorway velocity. A single face calculation stages equal and opposite energy and tracer deltas. The split path synchronizes pressure initially and after each color, applies the same shift to cached samples, and shares the corrected normal velocities. The driver uses the larger local pressure error. When closed there is no doorway payload, though both solvers still run under the same stopping rule and clock. No pressure range is reported between disconnected gauges.

**Numerical result.** [Maximum errors](evidence/ef.1/partition.csv) in gross rates, room means, contrasts and tracer probes were zero in both source orientations. Every step's 64-bit checksum over pressure, three velocity components, temperature and tracer in physical order matched. Arrivals matched exactly. Shared arithmetic and identical iteration order make this a stringent check of indexing and interface exchange. An error common to both models would survive. The independent checks are conservation, symmetry, aperture response, rest, stability and sensitivity. There is no independent physical calibration.

**Communication cost.** Of 50,288 full-replay pressure sweeps, 32,501 occurred over 1,150 open steps. The split path therefore required 66,152 pressure halo exchanges including the initial exchange on each open step. The [per-step records](evidence/ef.1/default0/updates.csv) account for about 35.17 MB of logical boundary data across 180 s. The first reopened step used 76 sweeps and 82,080 B. The estimate covers exchanged doubles including the shift and paired transfer inputs and outputs. Local reads and copies in one process avoid network latency. Convergence reductions, synchronization primitives, remote serialization and cache traffic are outside this estimate. A small face count alone does not guarantee cheap independent execution.

## Can the simpler methods replace the resolved solution?

[Simple](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Rooms/Simple.cs) applies the EF.0 analytical stack integral in both directions, with a mid-door neutral plane and room-mean density difference. Mixed mode remixes both donors after every step. Layered mode retains two equal-volume donors per room with a closed volume loop, vertical thermal diffusion and buoyant exchange when the lower layer is warmer. The upper-source case instantaneously routes the localized inputs to the upper layer. The matched floor ablation changes only the deposition layer. Neither evolves velocity history or includes separate doorway heat diffusion. This is an approximation to test, not a fitted plume law.

| Model | A upper minus lower K at 70 s | Cumulative A → B m³ | Net B heat kJ | B tracer | First B s | First lower B s |
|---|---:|---:|---:|---:|---:|---:|
| Resolved, either layout | +1.01 | 2.64 | 8.33 | 3.22 | 41.3 | 76.4 |
| Mixed | 0 | 4.35 | 12.37 | 2.20 | 36.1 | 37.1 |
| Upper source | +4.47 | 3.95 | 19.73 | 3.94 | 35.6 | 43.0 |
| Floor source | −1.13 | 4.45 | 11.02 | 2.16 | 37.1 | 48.6 |

[Predeclared comparisons](evidence/ef.1/closure.csv). None of the cheap models met the combined signs, 20% inventory and transfer, and 3 s arrival requirements. Even the closest lower arrival was 27.8 s early. The upper-source variant fixed the stratification sign but overestimated thermal delivery by 137%. The floor variant nearly matched the final B inventory (5.00 versus 5.09) while failing the earlier exposure test. Endpoint similarity is insufficient.

**What EF.0's failure might mean.** The sign changes with source routing at fixed resolution. Retaining more vertical records alone cannot be assumed to fix an unresolved plume. Premature horizontal mixing also makes inventory immediately available at the door. These tests isolate deposition within this two-layer model. They do not identify a unique cause in the different EF.0 loop. A separate source column and ceiling route would make a more informative next ablation than a large undirected resolution sweep.

## Stability and fidelity

* Both resolved orientations stayed below 4.15 × 10⁻⁷/s divergence, 1.1 × 10⁻¹⁶ m³/s net through-flow and 77 sweeps per step. All 180 s cases respected non-negativity and explicit weight guards. Across these cases energy error stayed below 1.1 × 10⁻⁹ J with 96 kJ supplied and tracer error below 3.1 × 10⁻¹⁴ units. Total and B ledgers together constrain A. No wall loss to explain redistribution.
* At 20 Hz instead of 10 Hz, first closure differed by −.17% in cumulative positive volume, −.084% in B heat and −.63% in B tracer. Arrivals moved by −.10 and −.15 s. At 180 s B held 5.086 versus 5.092. Same geometry, no multirate conclusion.
* [Short aperture check](evidence/ef.1/aperture.csv) starts with a uniform 4 K step and opens immediately. Over 2 s at 0.025 s per step, halving pitch throughout from .25 to .125 m changed gross forward volume from .11831 to .11545 m³ (−2.4%) and heat from 984 to 1,033 J (+5.0%). Both comparisons pass 10%. This is sensitivity evidence for initial exchange only. The main heated plume has no full fine-grid control.

## Cost and ownership

180 simulated seconds, 1,800 updates, one thread, unpaced Release .NET 11.0.1 on the Ryzen 7 7800X3D, workstation GC. Three fresh processes per setting. Cells show **continuous / split**. Default tiering and separate runs with tiering and PGO off. [Each worker and allocation](evidence/ef.1/summary.csv).

| Worker | Elapsed ms | Process CPU ms | Median update µs | p95 µs | Four edit steps ms |
|---|---:|---:|---:|---:|---:|
| Default 0 | 390.3 / 371.2 | 375 / 375 | 211 / 208 | 283 / 252 | 3.59 / 2.14 |
| Default 1 | 374.2 / 393.9 | 391 / 391 | 207 / 204 | 245 / 293 | 1.93 / 3.78 |
| Default 2 | 382.9 / 372.1 | 375 / 391 | 207 / 205 | 276 / 239 | 3.90 / 2.13 |
| Pinned 0 | 360.2 / 369.4 | 359 / 375 | 209 / 210 | 233 / 241 | 1.68 / 1.72 |
| Pinned 1 | 363.7 / 364.6 | 375 / 359 | 204 / 207 | 245 / 235 | 1.67 / 1.69 |
| Pinned 2 | 364.9 / 373.3 | 359 / 375 | 209 / 212 | 239 / 248 | 1.71 / 1.73 |

Split elapsed changed by −4.9% to +5.3% default and +.2% to +2.5% pinned, all within 25%. No consistent speed advantage. Tracked primary arrays rose from 422,784 to 445,824 B (+5.45%). Managed construction was 423,704 versus 447,528 B. No managed update allocations observed. Example first construction in default0 was 649 versus 103 µs, order and JIT sensitive. Reconfiguration is included in event steps, with no separate edit charge. No snapshot storage, asynchronous publication, parallel speedup, pacing, rendering or application performance measured.

Cheap models used 64 B array payload and 176 B managed construction. Pinned totals ranged from .147 to .234 ms for the whole trajectory. Default totals were .173–.247 ms except the **11.685 ms** default0 floor run. Retain that outlier. Individual steps approach clock resolution, and complete times include instrumentation and any runtime interruptions. Even the worst result met the speed screen. Behaviour disqualifies these approximations for the tested exposure task.

## Disposition and reproduction

The practical candidate is **independently stored components with an explicitly coupled solve when connected**. Keep pressure and momentum with the air owner. Publish velocity or signed face observations where appropriate. Heat and tracer inventories remain separate. Never infer sleep from net volume. Observe gross transport, constituent changes, sources, pressure residual and internal motion. Closed rooms may still need to evolve.

**Recommended next bounded test, subject to authorization.** Preserve the paired trace and continuous control. Compare a small fixed number of local relaxation sweeps per interface refresh against the current per-color exchange. Charge stopping reductions, report boundary rounds, convergence spikes, divergence, energy, gross fluxes and both arrivals after edits. Reject any communication saving that loses the current behaviour. This directly tests the main scalability risk before introducing different room clocks, resolutions or a registry. No production infrastructure or next checkpoint started.

Clean start 9c64aa1. Plan da37b34, numerical implementation and driver 23ff198, evidence and report scripts 846e0e7. Run the [documented commands](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Rooms/README.md). The diagnostic process passed 78,775 repeated checks. All six workers reproduced matching final B inventories. Release solution built with zero warnings or errors. Ordinary eng/Verify.ps1 passed 176/176 groups, Next proof and concurrency checks and public samples. Interactive report inspected in headless Edge. EF.0 and all existing implementations remain available.
