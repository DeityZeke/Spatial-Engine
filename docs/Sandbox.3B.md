# Sandbox.3B — Geometry-dependent conduction

**Ready for acceptance as a bounded reference.** A thermal writer can consume published occupancy without changing the occupancy implementation. Material replacement balances when the ledger includes what left and what arrived. A separate ideal partition controls subsequent conduction without exchanging material. The most important performance distinction is whether geometry changes often enough for full mapping to dominate.

Started on clean main at accepted [Sandbox.3A](Sandbox.3A.md) `b27c80b10e50b42e2bd36c83c7e7c409e99fcae4`. [Preregistered plan](Sandbox.3B-plan.md) `acf99210e3f70158ffd876df209faa494a97cbb3`. Tested implementation `f973df67c47d41573e0fb566eadbe52834b44164`. [Environment](evidence/sandbox.3b/environment.json) · [Independent example](Thermal-QuickStart.md) · [All evidence](evidence/sandbox.3b/)

## Try the experiment

Choose **Open thermal lab → Load partition**. The original lab remains available through **Load original**. The dedicated 64 × 32 × 64 m box uses synthetic coefficients, 1 m cells and a visible XZ slice at y = 2.5 m. The white partition lies at x = 0. **Run** advances 2 s at 10 Hz, publishes at 5 Hz and carries any backlog beyond eight updates per frame. Pause, step, publish or reset independently. Click to move the probe, move heater A to it, change power or add B. Colors saturate at 32 °C. The dashed square shows the 8 m averaging cube in plan. West and east point probes are half a metre from the partition, with separate 4 m cube means.

| Scripted action | Time, s | West / east °C | West / east means °C |
|---|---:|---:|---:|
| [Heat west at 4 kW while closed](evidence/sandbox.3b/thermal/04-sealed.png) | 20 | 31.031 / 20.000 | 20.894 / 20.000 |
| [Open door for 20 s](evidence/sandbox.3b/thermal/05-open.png) | 40 | 29.247 / 22.516 | 20.914 / 20.372 |
| [Close door, remove A and wait 10 s](evidence/sandbox.3b/thermal/06-retained.png) | 50 | 21.384 / 20.562 | 20.620 / 20.242 |
| [Place block at west probe while paused](evidence/sandbox.3b/thermal/07-block.png) | 50 | 22.000 / 20.562 | 20.629 / 20.242 |
| [Conduct across the whole plane, step and remove block](evidence/sandbox.3b/thermal/08-transmit.png) | 52 | 20.000 / 20.645 | 20.542 / 20.249 |

The 4 × 4 m opening changes the ideal boundary only. **Place block** and **Remove block** edit real Compact occupancy in this lab. The placed cell imports 8,000 J and exports 1,383.99 J. Stored heat remains after removing the heater. Temperatures can fall through redistribution even in a sealed half. [Replay data](evidence/sandbox.3b/thermal/rendered.json) · [Viewer](../tools/Spatial.Viewer/ThermalLab.cs)

## Model and independent publication

[Material mapping](../src/Spatial.Thermal/ThermalMaterials.cs) · [Solver](../src/Spatial.Thermal/ThermalField.cs) · [Observation](../src/Spatial.Thermal/ThermalView.cs)

The thermal component needs a pair of local material values and an optional insulating plane. Occupancy owns neither thermal properties nor heater state. Each cell holds Float64 energy E in joules relative to 20 °C. For cube width h m, capacity C = c h³ J/K and T = 20 + E/C °C. The average is volume weighted, while equilibrium is capacity weighted. At each positive-axis face, G = h² / (h/(2ki) + h/(2kj)) W/K. This symmetric series resistance gives zero conductance if either k is zero or the face is insulated. Apply G (Ti − Tj) dt once, subtracting from i and adding to j using the same old state. Exterior flux is zero. Apply sources in stable ID order after exchange. No thermostat or clamping.

| Material | ρ kg/m³ | cp J/(kg K) | c J/(m³ K) | k W/(m K) | α = k/c m²/s |
|---|---:|---:|---:|---:|---:|
| Synthetic air | — | — | 1,000 | 100 | .1 |
| Synthetic block | — | — | 4,000 | 50 | .0125 |
| [Air at 300 K, table A.11](https://www.me.psu.edu/cimbala/me433/Links/Appendix_10_11.pdf#page=2) | 1.1614 | 1,007 | 1,169.5298 | .0263 | 2.24877e−5 |
| [EnergyPlus heavy concrete](https://bigladdersoftware.com/epx/docs/26-2/engineering-reference/ground-heat-transfer-calculations-using-c.html) | 2,240 | 900 | 2,016,000 | 1.95 | 9.67262e−7 |

Use constant atmospheric air cp as effective heat storage. EnergyPlus specifies an equivalent construction layer. Room conditions for the concrete are an assumption with no test temperature stated there. The slab dimensions here are our own. These calculations cover conduction alone. Airflow, convection, radiation and phase changes are outside the model. The mapped API bounds c and nonzero k to [10⁻¹²,10¹²], allows zero k and bounds incoming temperatures to [−273.15,10¹²] °C for numerical headroom.

**Binding.** Acquire once and pass the view to the constructor or `BindGeometry`. Read every covered 1 m occupancy cell. Reject incompatible scale, mixed coverage, unavailable cells and misaligned partitions before committing a change. Identical publication identity and partition skip work. Revisions alone can collide across worlds. Initial temperatures use the initial mapping. Reconciliation compares final bound states only. Staged, canceled or intermediate edits with the same observed endpoints cannot imply a transfer. For actual replacements export the signed old E and import Cnew (Tintroduced − 20), default 20 °C. This opens the domain to material transfer. A source remains registered at its position with its original power.

The writer uses the new mapping immediately, even if paused. Only thermal publication exposes the result. A publication clones energy, shares immutable capacities and carries geometry revision, partition, thermal time, substeps and ledger. Readers require no current occupancy. Holding an old reader preserves its old capacities without retaining the old conductance array. The writer retains its bound occupancy snapshot.

**Coherence proof.** [Trace](evidence/sandbox.3b/probes/binding.json) starts with two isolated cells. T1 reads 31 / 15 °C and 6,000 J. Staged edits are invisible. Publishing B and binding exports +11,000 and −5,000 J and imports 16,000 J. Another private second adds 1,000 J. T1 and its interrupted batch still read 31 / 15. T2 reads 22.25 / 22 and 17,000 J. Rebinding B and canceled edits have no ledger effect. Restoring air at 19 °C exports 17,000 J and imports −2,000 J while paused. The same heater raises this to −1,000 J. Both retained reads reproduce. In a separate equilibrium control, keeping two 25 °C cells at 25 through the capacity change requires +30,000 J externally.

## Physical checks

[Six additional groups](../tests/Spatial.Tests/ThermalMaterialTests.cs) · [Mapping controls](evidence/sandbox.3b/probes/mapping.json)

Mapped homogeneous control errors were at most 3.56 × 10⁻¹⁵ K. Use the minimum C/ΣG over connected cells, recomputed on binding. An isolated field has no conductive limit. Equal Euler substeps cover the entire interval. Reject requests above 4,096 steps. The synthetic pair had G = 66.667 W/K and a 15 s limit. Exactly at the limit took one step and the next larger representable request took two. A central 500 J/K cell with six 150 W/K interfaces lowered the limit to .5556 s. Removal restored 1.6667 s. The bound prevents new source-free extrema. Accuracy can still require smaller steps.

- **Dissimilar cells.** A 40 / 20 °C pair approaches 24 °C. The hot solution is 24 + 16 exp(−t/12). At 12 s errors fell from .25414 to .12480, .06185 and .03079 K for 1, .5, .25 and .125 s steps. The discrete decay and equilibrium met 10⁻⁹ K tolerance. [Pair plot](evidence/sandbox.3b/pair.png) · [All steps](evidence/sandbox.3b/probes/pair.json)
- **Air and concrete.** A 1 m pair gives G = .051900 W/K, a 22,534 s stability limit and 20.011596 °C equilibrium. After 288 × 600 s the air was 20.019978 °C against 20.020897 analytical, concrete 20.011591 °C. Balance error was 2.18 × 10⁻¹¹ J. The synthetic comparison uses 288 × 1 s. [Separate time scales](evidence/sandbox.3b/materials.png) · [Traces](evidence/sandbox.3b/probes/materials.json)
- **Opening and closing.** Two 45 m³ regions start at 40 / 20 °C, stepping 1 s. From 10 to 20 s, opening zero, one central, one offset, three or all 15 faces produced cold means of 20, 20.3243, 20.2912, 20.9065 and 23.5542 °C. Closing froze each side's total through 35 s. Reopening three faces through 45 s raised the cold mean to 21.7193 °C, retained at 60 s. Zero material transfer. [Both sides](evidence/sandbox.3b/sides.png) · [Door comparison](evidence/sandbox.3b/doors.png) · [Data](evidence/sandbox.3b/probes/doors.json)
- **Sustained ledger.** Independent bookkeeping uses scheduled input, previous sampled temperatures, known replacement capacities and signed incoming temperatures. Reconstruct every step by compensated summation of (T − 20) C. Tolerance 10⁻⁵ J + 10⁻¹⁰ times absolute throughput. After 10,000 one-second steps, 200 replacements and source changes, initial 0 + injected 6,500,000 + imported 1,100,000 − exported 7,312,973.182 + boundary 0 gave 287,026.818 J stored. Final range 36.810–41.414 °C. Ledger absolute residual 1.86 × 10⁻⁹ J, relative 6.49 × 10⁻¹⁵. Maximum reconstruction discrepancy 3.96 × 10⁻⁹ J. [Energy](evidence/sandbox.3b/ledger.png) · [Residual](evidence/sandbox.3b/residual.png) · [Every 50th step](evidence/sandbox.3b/probes/transfers.json)

## Matched localized heat

The [shared slab fixture](../fixtures/ThermalSlab.cs) places solid at x ∈ [0,4) m in the original box. Heat [−4,0) × [0,4) × [0,4) at 100 W/m³, 6,400 W total. Each grid receives 307,200 J over the first 24 advances of 2 s with 12 publications. The static synthetic worker replay reproduces these exact means and local readings at (−.5,1.5,1.5). Radius is the energy-weighted RMS distance from the source center using 1 m sample centers. Error compares piecewise constant fields on that same grid.

| h | Actual step × count | Local °C | Source mean °C | Radius m | Domain RMS K vs 1 m |
|---|---|---:|---:|---:|---:|
| 1 m | 1 s × 48 | 21.489 | 21.363 | 3.934 | reference |
| 2 m | 2 s × 24 | 21.725 | 21.700 | 3.965 | .01173 |
| 4 m | 2 s × 24 | 22.452 | 22.452 | 4.024 | .02799 |

The 4 m source mean differs by 1.089 K despite low whole-box RMS. The comparison includes the change in stable numerical step. The 1 m result is a reference solution with its own error. Coarser cells average away internal gradients. Exact aligned air and block layers work. A one-cell door or misaligned 1 m wall makes the affected coarse cube unsupported. This avoids inventing connectivity. [Errors](evidence/sandbox.3b/error.png) · [Data](evidence/sandbox.3b/probes/localized.json)

## What costs time

[Worker](../benchmarks/Spatial.Benchmarks/MaterialWorker.cs) · [42 raw records](evidence/sandbox.3b/workers/) · [Worker summary](evidence/sandbox.3b/summary.csv) · [294 windows](evidence/sandbox.3b/windows.csv) · [Operation distributions](evidence/sandbox.3b/operations.csv) · [Comparison plot](evidence/sandbox.3b/cost.png)

36 primary and six cadence workers, no replacements. Three independent x64 Release processes per configuration on one Ryzen 7 7800X3D with .NET 11.0.1. Warm for ≥.75 s and ≥8 cycles, restart, then seven windows. Each window used 1 / 4 / 16 cycles by width, one for dynamic. Largest slowest/fastest window ratio 1.252 in a dynamic 1 m worker. Short windows, tiering and collection timing limit attribution. Keep outliers.

All ranges below are worker medians of window averages in **µs**. Illustrative 10 Hz advance, 5 Hz publication, point and box after every advance. A 60 Hz tick averages 20 simulated seconds over 60 ticks. Complete cost includes edits, binding, advances, publication and reads. Individual columns overlap. Setup, instrumentation replays and display are separate.

| h | Case | Advance / solver step | Publish | Complete / simulated s | Complete / tick |
|---|---|---:|---:|---:|---:|
| 1 | Homogeneous | 857–877 / 429–439 | 56–59 | 444–454 | 148–151 |
| 1 | Static | 1330–1340 / 665–670 | 91–94 | 681–685 | 227–228 |
| 1 | Dynamic | 1384–1423 / 692–711 | 74–92 | 877–922 | 292–307 |
| 1 | Air/concrete | 659–664 / 659–664 | 67–235 | 354–390 | 118–130 |
| 2 | Homogeneous | 51.5–55.8 / same | 5.2–7.4 | 27.7–29.2 | 9.2–9.7 |
| 2 | Static | 84–86 / same | 4.1–7.8 | 43–45 | 14–15 |
| 2 | Dynamic | 81–85 / same | 5.3–8.8 | 100–106 | 33–35 |
| 2 | Air/concrete | 84–88 / same | 4.2–7.4 | 44–45 | 14.7–14.9 |
| 4 | Homogeneous | 6.2–6.4 / same | .49–.58 | 3.28–3.39 | 1.09–1.13 |
| 4 | Static | 9.6–9.9 / same | .66–.92 | 5.05–5.18 | 1.68–1.73 |
| 4 | Dynamic | 9.8–10.7 / same | .81–1.14 | 50.5–51.9 | 16.8–17.3 |
| 4 | Air/concrete | 9.6 / same | .61–.73 | 5.00–5.06 | 1.67–1.69 |

Synthetic limits are 1.667 / 6.667 / 26.667 s. Only 1 m synthetic takes two 1 s steps per advance. All others take one 2 s step. The representative slab limits are 6,377 / 25,508 / 102,031 s. The fixed request limits how much of that stability margin becomes useful. Static physical means at 48 s were 24.101 / 24.102 / 24.103 °C. The hot region spreads much more slowly. Equal simulation time does not imply equivalent thermal evolution.

**Work.** Each substep visits 131,072 / 16,384 / 2,048 cells and 385,024 / 47,104 / 5,632 internal faces. Mapped exchange checks three slots per cell including zero exterior slots. At 1 m static, advancement consumes 96.6–96.7% of elapsed. A diagnostic replay measured 652–671 µs exchange and .17–.19 µs source deposition per step. Process CPU was 234 ms against 230–231 ms elapsed over 336 simulated seconds. Dynamic CPU was 328 ms against 304–313 ms wall. CPU increments near 15.6 ms limit precision, particularly at 4 m. No CPU/wall addition.

**Reconciliation.** Dynamic replaces [0,4)³ with air at cycle start and restores the block after 24 s. Each changed bind queries 131,072 points with zero region classifications. Full rebuilding changes 64 / 8 / 1 materials and 240 / 36 / 6 conductances. The following separate diagnostic passes use the dynamic workers. Phase averages include allocation and instrumentation. Never add these estimates to the measured complete bind.

| h | Occupancy edit and publish µs | Bind ms | Bind share | Map points µs | Capacities µs | Conductances µs | Stability µs |
|---|---:|---:|---:|---:|---:|---:|---:|
| 1 | 9.7–11.9 | 3.60–3.63 | 17–17.5% | 1378–1419 | 323–350 | 1416–1419 | 373–388 |
| 2 | 2.2–5.9 | 1.37–1.48 | 57–58% | 1130–1190 | 22–36 | 160–164 | 45–48 |
| 4 | 1.1–1.3 | 1.08–1.11 | 89–90% | 1053–1083 | 2.7–3.6 | 17.7–18.6 | 5.9 |

Static workers measured first explicit geometry acquisition at 38–40 µs including cold call overhead. Cold field setup including source registration and initial publication took 24.7–28.5 ms after building the world. Isolated static map construction measured 7.25–7.41 / 1.78–1.82 / 1.55–3.50 ms. Its phases differ substantially from workers doing repeated edits. Do not assume a universal map cost. Bulk operations include loop and timer effects. Reacquiring occupancy took 11–12 ns, same-input binding about 1.3 ns, thermal acquisition 5–6 ns, point sampling about 8 ns and the 4 m box 261–267 / 44–46 / 18–19 ns. A previously held point plus box cost 269–272 / 51–52 / 25 ns.

## Allocation and host behavior

| h | Energy buffer B | Changed publish B | Live mapped writer + current B | Two extra static readers B | Two across edits B |
|---|---:|---:|---:|---:|---:|
| 1 | 1,048,576 | 1,048,760 | 7,473,368 | 2,097,496 | 4,201,608 |
| 2 | 131,072 | 131,256 | 934,808 | 262,488 | 531,592 |
| 4 | 16,384 | 16,568 | 117,416 | 33,232 | 72,984 |

Representative first workers. Two writer energy buffers plus current clone cost 24 B per cell in payload. Add one byte of occupancy, eight of capacity and 24 for conductance. Changed mapping temporarily holds old and new arrays, allocating about 4.33 MB / .54 MB / .068 MB per changed bind. Same-geometry publications share capacities. Separate post-timing forced-collection probes used a pre-existing world and grid. After releasing readers, live deltas relative to current were 0–3,592 B. This includes measurement noise and changed occupancy backing. Committed memory and working set alone cannot diagnose leaks.

Timed observations allocated zero and advances totaled 24 B per worker. Static ordinary workers allocated 363–366 / 697–723 / 765–781 MiB per **unpaced wall second**. Runtime configuration reported concurrent workstation GC and an 85,000 B LOH threshold. The 1 and 2 m energy arrays exceed that [threshold](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/large-object-heap). Placement is inferred by size. Last reported LOH after GC in ordinary static workers was about 30.8 / 3.8–5.25 / 0 MB including free space. These are last-collection observations, not live array attribution.

At illustrative 5 Hz, full publication produces about 5 / .626 MiB/s at 1 / 2 m. Reducing to 2.5 Hz halved publication bytes and preserved final energy. At 1 m the three generation counts each went from seven to zero over 336 simulated seconds. Total pauses went from .383–.488 ms to zero. However, per-publication medians rose to 226–235 µs and complete cost was 684–688 µs/s. At 2 m counts fell from 13–14 to seven over 1,344 simulated seconds and pauses from .881–.999 to .469–.527 ms. Complete cost was 41.8–43.8 µs/s. The short no-collection windows provide no rare-event assurance. [Allocation plot](evidence/sandbox.3b/allocation.png) · [Collections](evidence/sandbox.3b/collections.png)

**One paced Godot replay.** After 180 warm frames the visible 1 m closed partition produced 1,200 intervals over 20 s at a 60 Hz target. The endpoints span 100 publications and about 105.7 MB of process-wide managed allocation. Gen0/1/2 each increased by 12. Cumulative pause deltas totaled 1.93 ms across 12 intervals, largest .239 ms. Frame p99 was 16.673 ms, maximum 16.695 ms. No interval exceeded 25 ms or 2 ms pause delta. Counters report overlap by interval, without individual event attribution. Frame pacing can hide work inside idle time. This single short observation demonstrates no consumer-level publication problem. It does not establish tail safety during prolonged editing or sustained history. [Host summary](evidence/sandbox.3b/host.json) · [Frame records](evidence/sandbox.3b/thermal/paced.json)

## Verification and reproduction

[170/170 Release groups](evidence/sandbox.3b/release-tests.txt), [solution, managed builds and Godot labs](evidence/sandbox.3b/verification.txt), binary [occupancy](evidence/sandbox.3b/independent-integration.json), [wind](evidence/sandbox.3b/independent-integrated.json), [active](evidence/sandbox.3b/independent-flow.json), [responsive](evidence/sandbox.3b/independent-response.json) and [thermal](evidence/sandbox.3b/independent-thermal.json) checks passed. Sandbox passed 28 checks at each of three sizes and 32 graphical checks. Expanded Compact passed 368,119 points across seven destinations. Both thermal replays matched byte for byte through reset and return. [Campaign](evidence/sandbox.3b/campaign.txt) · [Regression](evidence/sandbox.3b/regression.txt) · [Thermal log](evidence/sandbox.3b/check-thermal.txt) · [Paced log](evidence/sandbox.3b/paced.txt)

Run from a clean checkout with a fresh output directory. For the exact historical measurement revision use the tested hash for collection and the final scripts for reporting. The report and plot scripts default to archived data when invoked without arguments.

```powershell
$out = (New-Item -ItemType Directory artifacts/replay-3b).FullName
$env:THERMAL_EVIDENCE = "$out/probes"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Thermal.ps1 -Output "$out"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Sandbox2.ps1 -Output "$out/regression"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox3B.ps1 -Output "$out"
$godot = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
& $godot --path tools/Spatial.Viewer --resolution 1440x930 --quit-after 2500 -- --verify-thermal --thermal-gc "--thermal-output=$out/thermal"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox3B.ps1 -Directory "$out"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Plot-Sandbox3B.ps1 -Directory "$out"
```

## Decision

Retain this dense conductive control. The only added concepts needed were thermal-local mapping and a face condition. No foundational optimization is justified. If real edits exceed budget, first compare localized mapping with this full reference. A future airflow study can use the field as a zero-flow control. It would need separately defined transported energy, mass and boundary accounting and its own stability and accuracy checks. No transport or storage experiment started. The smallest next action is to review the captured door and replacement sequence against the intended application semantics.
