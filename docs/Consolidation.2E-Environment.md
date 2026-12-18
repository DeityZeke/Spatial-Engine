# 2E · Environmental owners and service boundaries

[Overview](Consolidation.2E.md) · [HeatRoom](Consolidation.2E-HeatRoom.md) · [Matched smoke](Consolidation.2E-Smoke.md) · [Memory](Consolidation.2E-Memory.md) · [Timing data](evidence/consolidation.2e/summary.csv)

## Wind and airflow

The [procedural field](../scripts/Consolidation1B/Consumers.cs) and prepared dense sampler agreed on the sampled tape. In the 512-sample row they cost 49.2 and 17.3 ns per sample. Preparation cost 9.21 µs. A calculated crossover is about 289 repeated samples per build, excluding invalidation and assuming the same locality. The responsive geometry sample took 423 ns and provides different information. These historical formats lack paired duplicates for every lane. Treat as descriptive. Flow step and publication cost 71 ns with zero evolving owners, 1.56 µs with one and 47.5 µs with 64. The [suite](evidence/consolidation.2e/verify/tests.log) separately checks encoded residuals, per-axis coverage and retained flow. No new compression selection.

For binary west-edge exposure in a 16 × 16 footprint, the [public adapter](../scripts/Consolidation2B/Exposure.cs) remembers first wall and first unknown. On a wall, a single direct ray took 130 ns against 3.02 µs to prepare and read. For 256 reads the complete costs were 49.56 vs 3.56 µs. This brackets an observed change in preference between 1 and 256. With posts they were 56.32 vs 5.04 µs for 256. For the [64 × 16 binary row](../scripts/Consolidation2C/Trials.cs) wall preparation allocated 73,200 B for 928 explicit blocked positions vs 360 B for 16 intervals. Wall build / edit times were 11.14 / 10.24 µs explicit vs 2.37 / 2.29 µs intervals, sample 4.7 vs 6.6 ns. Direct queries took 274 ns. All 1,024 answers per fixture were checked before and after an edit. These proofs say nothing about downstream redirection or velocity at an opening.

[Forest controls](evidence/consolidation.2e/air/1Benvironment1.jsonl) compare equal E responses under different traversal strategies. U2 lacks a matching duplicate of its own. Absolute elapsed medians describe a crossover hypothesis, without a selection claim.

| Fixture | Adaptive ms | Uniform U2 ms | Adaptive splits / merges | Queries |
|---|---:|---:|---:|---:|
| Sparse E16 | 7.26 | 8.73 | 1,097 / 963 | 1,152 |
| Sparse E3 | 3.19 | 6.19 | 383 / 349 | 1,152 |
| Dense E16 | 14.36 | 14.14 | 946 / 483 | 13,056 |
| Tall E16 | 72.45 | 84.34 | 3,565 / 3,180 | 16,384 |

The tall fixture materializes 1,048,576 cells. E3 changes lateral duration and recovery. Keep [F2](Sandbox.4B-F2.md) restrictions in ducts. Only the selected scalar variants were run. The complete original filtering sweep and oblique error study remain historical.

The [eager directional cache](../fixtures/Scaling/Directional.cs) on the ordinary sandbox spent 22.3 ms building four dense directions and 24.9 ms building four condensed ones. Payload fell from 8,388,608 to 3,302,752 B. At eight directions cost grew to 59.6 and 66.7 ms and payload to 16,777,216 and 8,655,776 B. The two lane IDs 2 and 4 mean four and eight headings. Speed change with sample took about 59–60 ns, rotation and sample 97–107 ns. Same-geometry strength changes issued zero new queries. First bind used 57,792 or 582,080. Geometry, restrictions or recovery distance invalidate the direction set. Rebuilding a changed directional field and holding many full weather histories were not separately timed. Retain [G2](Sandbox.4B-G2.md) accuracy qualifications around apertures, cancellation and interpolation. No claim of conservative airflow, thermal circulation or locally varying weather from this cache.

## Temperature, material and carrier

The [2A test copy](../scripts/Consolidation2A/Thermal.cs) binds materials, sets an 80 W heater, replaces geometry, removes heat and restores geometry over three 0.125 s advances. It checks matched cells and energy. Material acquisition fell from 5.17 µs Compact to 3.42 Next and 0.309 with direct Next words. Reconciliation fell from 14.83 to 9.76 µs. Complete replay fell from 54.27 to 44.31 µs, close to F2 words at 44.68 and fixed words at 45.15. This is a real end-to-end saving on this fixture. The historical public Thermal binary still consumes Core.

[Fresh source removal](evidence/consolidation.2e/check/2Dsecondary1.jsonl) left 1,200 J while conductive interfaces grew from 3 to 12 of 1,344. The uniform ambient control had none. The heater's lifetime and the energy's lifetime differ. The suite includes moving and overlapping sources, equilibrium, three resolutions, sustained conservation and signed bounds. The [134 transfer checks](evidence/consolidation.2e/verify/transferChecks.json) cover opposing streams, coverage, mirrored and sub-meter support, stale bindings, barriers, refinement and retirement. The refined two-volume fixture carried 15,000 with zero reported difference and a 12.8 stability interval vs 51.2 aligned. A prescribed compatible duct using independently owned Carrier is distinct from a projected flow derived from geometry.

Historical evidence for selection, outside fresh paired timing:

* [5C](Sandbox.5C.md) reduced maximum local temperature error from 0.0273 to 0.0060 K using predictive refinement. Both met room gates. The fixed halo around two known sites cost roughly one eighth of predictive work. That advantage presupposes the source sites. A dynamic heater needs event discovery, active receiving support and safe internal steps. Preserving total energy alone can hide a smeared arrival.
* [5C-L](Sandbox.5C-L.md) retained decisions bitwise and saved 11.2–11.6% on the moving replay. Live state rose from 1.73 to 3.81 MB. Preserve the full reconstruction control. Do not carry a permanent repair index for an unproven gameplay tolerance. Signed edits, topology changes and condensation remain required tests.
* [5D](Sandbox.5D.md) separates expanded D0, full lift fallback D1, selective incident D2 and optional D3 remapping. Experiments use original signed fluxes, fixed unknowns and specific boundary conventions. A smaller pressure problem with different physics cannot stand in for these transfers.

Fresh [transfer trials](evidence/consolidation.2e/transfer/) include setup, binding, evolution, publication and reads. Median milliseconds per trial. D0 was duplicated. Under the strict two-lane duplicate rule these results describe the trade-off without a new selection verdict.

| Scenario | D0 | D1 | D2 | D3 |
|---|---:|---:|---:|---:|
| A · 24 predictive updates | 3.806 | 4.445 | 3.208 | 3.269 |
| P · through-port pulse | 3.510 | 3.497 | 3.933 | — |
| S · one fixed-grid request | 1.216 | 0.760 | 0.749 | — |
| M · ten | 1.318 | 0.844 | 0.825 | — |
| L · one hundred | 2.466 | 1.791 | 1.817 | — |

D2's adaptive reduction accompanies a roughly 0.42 ms loss on the pulse. D1's full lift fallback is especially unattractive for A. Do not couple a fixed-grid consumer to adaptive remapping. [Timing code](../examples/Spatial.Scaling.Sample/TransferTiming.cs) includes pressure and partition in setup. Summing setup with those stages would double count.

## Integration

The [public room harness](../examples/Modules.Sample/Room.cs) separates prescribed inputs, missing support, known zero, provider replacement, valid observations and consumption by different clocks. Standalone Wind, Thermal and Smoke each load Core. Flow also uses Core. Objects and Carrier each load alone. Activity uses Next. [DLL checks](evidence/consolidation.2e/verify/) are independent of the friend benchmark host. No universal environment package is required.

The 12-step observed wind, heat and combined input cases cost 3.15, 3.03 and 4.72 ms including setup and door edits. The off control was unstable. The [16-step workshop](../scripts/Consolidation2D/Comparisons.cs) closes and opens at indices 4 and 9, turns the source off at 12, publishes every step and includes a separate compatible duct in combined mode. Wind is sampled at 10 Hz plus invalidation, heat at 20 and smoke at 40. These times include application work.

| Inputs | Full ms | Hybrid ms | Patch ms |
|---|---:|---:|---:|
| Wind | 4.681 | 5.249 | 4.167 |
| Heat | 4.388 | 5.027 | 3.851 |
| Both plus carrier | 6.876 | 8.394 | 6.117 |

Patch lowers elapsed time for these edit schedules. Hybrid's storage saving came with a 22% increase on the combined replay. Keep exact ordered Full as fallback. [Historical controls](evidence/consolidation.2e/verify/controls.json) include constant-temperature and projected inputs. Missing are a single shared world where every owner uses Next, two-way live thermal circulation with smoke and a measured CPU-to-GPU terrain submission comparison. Those require different adapters or new solver services.
