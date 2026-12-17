# Sandbox.5C-L | Localized thermal connectivity and maintenance

16 December 2026 · [Frozen plan](Sandbox.5C-L-plan.md) `12a2374` · [implementation](../src/Spatial.Thermal/RoomLocal.cs) `f4e3111` · [raw evidence](evidence/sandbox.5c-l/) · [lab guide](Thermal-QuickStart.md#inspect-thermal-connections)

**L1 matched the predictive reference bit for bit and saved 11.2–11.6% of complete replay time.** Retained thermal memory went from 1.73 to 3.81 MB. The number of spatial relationships changed stayed constant under unrelated residency. Elapsed maintenance failed the locality gate. Keep L1 as an experimental trade-off. L2 saved almost no prediction work in the active room. The L3 source halo passed the original move and missed gates under the other three schedules. Production defaults remain unchanged.

[Sandbox.5C](Sandbox.5C.md) is accepted at `6c2f6ab` with its numerical, synthetic coefficient, advance knowledge, timestep and upstream scaling limits. These new comparisons use fresh controls. The failed uniform coarse case is excluded.

## What is local

The [reference path](../src/Spatial.Thermal/RoomInterfaces.cs) enumerates six sides of every resident leaf. The smaller face owns a seam. Positive direction breaks equal ties. The order of those owners and sides determines floating-point addition order for both power and energy.

1. **L1** adds two incident entries per physical connection. A reverse entry identifies the other endpoint and carries the same conductance. When a leaf retires, remove both entries. This also handles simultaneous retirement of both endpoints. After all edits, visit each new leaf's six sides. Descend into finer neighbors only across the touching face. Resolve two fresh endpoints once by traversal order. New links mark only incident lists for insertion sorting. A surviving list stays ordered when its slot numbers shift monotonically.
2. **Remaining global work** includes gathering and numbering the tree, checking freshness and ordering flags, repacking contacts, summing conductance in original order, zeroing outflow, remapping any expanded air list and reducing stability. Material replacement validates the whole geometry binding and drops every local incidence. This is a conservative full fallback. Unchanged weights survive thermal subdivision and retreat. The solver still copies them to a packed execution buffer on each topology change.
3. **L2** marks changed-energy leaves and both ends of all incident faces. Even a receiver with zero net change is marked if a neighbor changed. Recompute absolute incident power in original order, including cooling. Reuse clean decisions. Revisit branches after active children, pending changes and cooldown. Reset cached vetoes on changes in topology, source position or activation, prediction horizon and air binding. All prepared flow steps fall back to full prediction. L2 still scans resident flags and branch lists. There is no general sleeping.
4. **L3** uses the original full contact path. Activation and movement rebuild the set of required clipped Chebyshev halo blocks from current sources only. Overlap is deduplicated. Old blocks lose protection and can condense under the same material, pending, source, spread and age vetoes. The prediction pass still supplies merge vetoes. Transfer requests never expand this halo. C2 alone preconfigures every destination.

## Exactness and history

[Exact traces](evidence/sandbox.5c-l/localExact.json) · [churn](evidence/sandbox.5c-l/localChurn.json) · [audit implementation](../src/Spatial.Thermal/RoomAudit.cs)

* Compare integers and IEEE words directly in memory. Check request addresses, step lengths, limits, source and transfer decisions, event order, energy, activity, material, capacity, derived temperatures, signed donor transfers and boundary and source ledgers. The audit recomputes individual transfers from the frozen operands and compares actual committed cell energy. Separate full six-side enumeration checks physical endpoints and conductances in traversal order on observed topology revisions. No diagnostic reconstruction in timing.
* Across all three lanes the matched 360 s replay handled 513,113,124 words and 378 reconstructions. Native 24 s handled 49,455,483 words and 144 reconstructions. L1 and L2 matched L0. Published samples and ordered leaves matched at observation times. L0 also matched archived 5C counts, total energy, probe and box readings. Checks cover these schedules on the recorded machine.
* Signed boundaries, adjoining simultaneous splits and merges, splitting beside a retiring patch, toggled and overlapping moving sources, an insulating replacement, unavailable geometry, stale rates, preserved snapshots and a balanced circuit passed. After 32 cycles there were 128 merges per lane. Eight cold leaves remained. L1/L2 retained a bounded 216 incidence slots at retreat. There is no free list, handle registry or tombstone collection. Held-branch counters are diagnostic. For example L2 recorded 1,644 nested vetoes vs 4,004 in L0 because it reused decisions.
* The first [diagnostic launch](evidence/sandbox.5c-l/attempt1.log) failed before simulation on an uninitialized optional timing counter. Guarding that counter fixed the launch. The [next run](evidence/sandbox.5c-l/localExact.log) passed 11,006 checks through exact replay and 11,831 cumulative through churn. Its optional work objects serialized as empty objects. Counter fields were exposed for subsequent measurement workers. Comparisons and reconstruction totals were already recorded separately.

## Fixed edit and increasing residency

Split one interior 1 m volume with six fixed meter neighbors into 64 quarter-meter children and merge it back. Independent identity differences were six retired, **240 created** (144 internal and 96 exterior), then the inverse, at every size. No surviving weight or air donor changed in this still-air fixture. L1/L2 made 384 spatial probes on split, 19 reciprocal-list comparisons and 629 insertion comparisons. The L0 split regenerated all contacts. [All observations and capacities](evidence/sandbox.5c-l/resident.csv) · [worker 1](evidence/sandbox.5c-l/localScale1.json) · [worker 2](evidence/sandbox.5c-l/localScale2.json)

| Resident leaves before | Contacts before | L0 split µs | L1 split µs | L1 merge µs | L1 advance µs |
|---:|---:|---:|---:|---:|---:|
| 138 | 329 | 127.9 | 106.5 | 39.9 | 17.7 |
| 516 | 1,463 | 277.4 | 113.0 | 54.4 | 35.7 |
| 2,028 | 6,014 | 885.0 | 80.5 | 67.2 | 67.6 |
| 8,202 | 23,801 | 799.2 | 252.7 | 239.0 | 260.5 |
| 32,772 | 94,451 | 3,061.5 | 901.6 | 885.0 | 927.0 |

Worker 1 medians, 32 cycles after three warm cycles. Each advancement is a separate 0.01 s call on the restored cold layout. Short diagnostic windows show warm-up effects. Worker 2 L1 split rose from 116.6 to 847.8 µs. Both workers clearly failed the frozen elapsed tolerance. L1 split visits 32,835 slots at the largest size, including 32,771 survivors for 64 new leaves, packs 94,685 entries and examines 32,835 stability records. These are cardinalities per pass. The freshness test, list traversal and reductions each have their own pass. The global work precludes a claim of bounded maintenance time.

![Contact counts](evidence/sandbox.5c-l/work.svg)
![Repair elapsed](evidence/sandbox.5c-l/repair.svg)

## Complete moving replay

[Canonical windows 1](evidence/sandbox.5c-l/localTime1.json) · [2](evidence/sandbox.5c-l/localTime2.json) · [3](evidence/sandbox.5c-l/localTime3.json) · [summary](evidence/sandbox.5c-l/timing.csv) · [phase breakdown](evidence/sandbox.5c-l/phases.csv)

Each trial includes construction, inactive registration, heater events, 24 one-second requests with safe internal steps, publication and point and region reads each second. Three fresh scalar Release processes rotated and reversed lanes. Five windows per lane after bounded stabilization. All warm-ups passed. Maximum absolute early/late shift across lanes was 7.43%. No observations removed. Duplicate L0 gaps were 2.17%, 1.82% and 0.65%. The 10% complete elapsed threshold dominated twice the noise in every worker.

| Lane | Median elapsed ms 1 / 2 / 3 | Median process CPU ms 1 / 2 / 3 |
|---|---|---|
| C0 fine | 109.74 / 106.75 / 112.99 | 109.38 / 109.38 / 109.38 |
| C2 known halo | 7.38 / 6.96 / 7.44 | 7.81 / 7.29 / 7.81 |
| L0 predictive | 55.66 / 52.51 / 55.91 | 62.50 / 54.69 / 54.69 |
| D0 duplicate | 54.46 / 53.46 / 55.55 | 54.69 / 54.69 / 54.69 |
| L1 incidence | 49.43 / 46.48 / 49.44 | 52.08 / 46.88 / 52.08 |
| L2 eligibility | 54.33 / 54.81 / 55.08 | 62.50 / 54.69 / 54.69 |
| L3 event halo | 11.43 / 10.60 / 11.76 | 12.15 / 10.94 / 12.15 |

L1 saved 6.23 / 6.02 / 6.47 ms. Per simulated second L1 cost 1.94–2.06 ms elapsed, equivalent to 0.032–0.034 ms per illustrative 60 Hz tick. Actual synchronous advance calls averaged 1.78–1.93 ms in median windows. The worst L1 construction, update or publication reached 5.66 ms. CPU resolution is coarse. There is no sustained latency or CPU percentage guarantee.

![Elapsed](evidence/sandbox.5c-l/replay.svg)
![CPU](evidence/sandbox.5c-l/processor.svg)

**Instrumented separately.** L0 contact work took 19.01–19.43 ms. L1 took 6.95–7.38 ms plus 0.12–0.13 ms detaching links within split and merge. About 60–63% of this phase was avoidable. L1 spent 1.61–1.99 ms gathering slots and 3.87–3.97 ms ordering and packing. Probes fell from 1,310,940 to 50,116 after construction. There were 29,491 new and 5,176 retired edges. Both paths packed 652,734 entries and reduced stability over 218,490 slots. The instrumented L0 removed counter starts after creation and omits the initial 12. Prediction and conduction were slower in L1. The complete saving was smaller than the isolated saving. Construction and update include nested phases. Do not add inclusive and exclusive columns.

**Eligibility.** L2 tested 1,367,012 of L1's 1,367,823 prediction sites, skipping only 811. It visited 5,283,438 incident entries marking dirty neighbors and fell back 92 times. Condensation checks fell from 21,807 to 21,719. A cold 32,772-leaf two-call control halved prediction evaluations from 65,544 to 32,772. This did not translate to the active replay. No performance win for L2.

## Ownership cost

[Live measurements](evidence/sandbox.5c-l/live.csv) use post-collection managed deltas outside the timing workers at 24 s on the matched schedule. A held publication adds 631,176 bytes to each L0/L1/L2 owner.

| Owner | Thermal bytes | Additional structure |
|---|---:|---|
| C0 | 6,634,360 | uniform fine control |
| C2 | 470,624 | fixed halo |
| L0 | 1,726,392 | packed arrays only |
| L1 | 3,808,616 | per-site incidence lists, parent reference, flags and maintenance state |
| L2 | 3,808,616 | same layout, reuses embedded flags |
| L3 | 472,704 | active halo hash set, 2,080 bytes above C2 at matched final detail |

L1 adds 2,082,224 bytes. At peak 48,654 directed incidences occupy 58,998 capacity slots. At 24 bytes per entry on this x64 layout, about 1,415,952 bytes are entry payload including reverse entries and slack. The remaining approximately 666,272 bytes include array and list headers, site extensions and fixed state. No separate reverse table, dirty queue or sort scratch. Both keep 524,288 bytes of packed edge capacity, 131,168 numeric scratch and 133,184 list slots in bytes. Isolated split/merge allocation rose from 7,192 to 21,528 bytes per cycle. Capacities did not grow during the 32 measured cycles. Managed measurements do not include native or device resources.

Complete allocated bytes per replay rose from about 16.8 to 19.1 MB. L1 recorded 39/45/43 Gen2 collections across the five windows in each process and 8.30/19.49/9.34 ms total pause. L0 had 31/33/33 and 5.33/7.28/5.63 ms. Faster lanes can run more trials per window. [Timing data](evidence/sandbox.5c-l/timing.csv) include each generation and maximum observed last-GC large-object heap size. These process observations include preceding lanes. They do not establish per-object attribution or individual pause bounds.

## Source events and behavior

[All matched gates](evidence/sandbox.5c-l/policy.csv) · [trajectories, split locations and vetoes](evidence/sandbox.5c-l/localPolicy.json). Schedule IDs 0, 1, 2 and 3 denote stationary, original move, four sites and simultaneous sources. Mode −1 is C0 and −2 is C2. L3 received only current events. All schedules used 800 W per active heater for 12 s, followed by redistribution to 360 s at 0.1 s per step. Compare quarter-meter centers at the original 28 times. Include both original boxes and the 2 m box of each additional visited site.

| Schedule | L3 peak leaves | L3 worst local K | L3 worst seam K | Failed observations C2 / L0 / L3 | Worker 1 native ms C2 / L0 / L3 |
|---|---:|---:|---:|---:|---:|
| Stationary | 575 | .06838 | .19098 | 12 / 11 / 12 | 1.68 / 22.91 / 3.34 |
| Original move | 2339 | .03230 | .11935 | 0 / 0 / 0 | 7.38 / 55.66 / 11.43 |
| Four destinations | 6056 | .05952 | .08361 | 7 / 15 / 7 | 19.48 / 134.88 / 29.73 |
| Two heaters | 2339 | .04876 | .18935 | 3 / 0 / 3 | 7.31 / 62.09 / 14.04 |

All first arrivals matched at 1 s. All passed peak, local temperature, centroid and ledger requirements. The stationary L3 run missed seam at three observations and box energy at eleven, with overlap. Four-site L3 missed box energy seven times. Simultaneous L3 missed seam three times. C2 showed the same failure patterns. L0 missed box energy in stationary and four-site cases and a seam in the latter. The wider schedules expose limitations even with prediction. The 3C slab and reactive 3C recovery were outside this comparison.

L3 retired to eight leaves in all four runs after 9, 37, 96 and 37 merges. Maximum instantaneous merge change stayed below .0031 K. Dynamic discovery and retirement cost more than the prescient fixed layout. The native cost trials cover the original 24 s window including removal, eligibility and publication. Late retirement is covered by the 360 s correctness run. There is no separate lifetime timing claim.

![Event-driven detail](evidence/sandbox.5c-l/mobile.svg)

### Why two complete roots refined

The original C4 transfer rule multiplies absolute incident energy by 63 divided by the receiver's capacity. It models an entire impulse reaching one of 64 children. The source directly split two roots and two meter leaves. The other **126 meter leaves** crossed the same transfer threshold, filling both roots. Peak distribution was 6 coarse, 0 meter and 8,192 quarter-meter leaves. At 360 s all eight roots were coarse again.

* The raw split list contains each center distance to the current or most recent heater, time, delay from first nonzero incident power, largest individual face share, estimate and pre-split maximum error relative to C0. Transfers occurred from 0.1 to 21 s, at 0.82–5.72 m, median delay 3.6 s and longest delay 15 s. Source splits occur immediately and have no transfer estimate.
* 120 of 126 transfer events had no individual face above half the total absolute power. Median largest share was 8.8%. The other six were strongly directed near the sources. Median estimated dilution was .01048 K against a .01 K trigger. The largest estimate was .3241 K. Median already-existing local discrepancy was .00526 K and maximum .00968 K. The latter is a pre-transfer error. The counterfactual outcome without a split was not measured. Diffuse contributions make the concentration assumption suspect. Systematic avoidable error cannot be proved from this trajectory alone.
* At frozen states only 14 transfer thresholds would still be exceeded with half the horizon. This demonstrates sensitivity to the 0.1 s horizon. High synthetic conductivity increases estimated power at fixed contrast. The prior atmospheric control had zero transfer splits and a different forcing schedule. An isolated conductivity effect remains unquantified. Preserve concentration-aware estimates for future research only.
* There were 13,024,404 over-threshold evaluations already at minimum width. Cumulative occupancy in leaf-seconds at 4, 1 and 0.25 m was 2,479.6 / 3,441.1 / 1,419,808. Of 13,883,008 fine leaf-steps outside merge steps, 54,974 (0.396%) changed at most 1e−6 K. Negligible change here is a reporting criterion only. Pending demand vetoed 221,658 branch checks in L0, nested detail 4,004, cooldown 100, source 61 and spread 26. A branch can remain busy despite locally small net change.

## Prepared air and extent

[Replay 1](evidence/sandbox.5c-l/localAir1.json) · [replay 2](evidence/sandbox.5c-l/localAir2.json) · [instrumented phases](evidence/sandbox.5c-l/air.csv)

Each replay retained 536 air unknowns, the same owner map, rates and wind sample count. Heat has no call path to projection or wind preparation. An extra meter patch retired under the 60 s uniform control, with drift 2.48 × 10⁻¹⁰ K. The original channel pulse varied strength 1 → 2 → 0.5, matched archived downstream and boundary readings and passed exact comparison over changing subdivisions. Each worker processed 6,992,511 comparison words across three lanes. The signed circuit in churn and the historical 25 J opposing-transfer check cover opposite directions.

One cold preparation cost 44.41 / 44.24 ms plus 4.98 / 4.79 ms for conversion. With the solution already prepared, L0 vs L1 median contact work was 1.08 vs .75 ms and 1.09 vs .76 ms. Mapping remained 3.33–3.41 ms. Five bindings inspect 27,290 routes, including the initial binding. Complete prepared consumption took 10.09 vs 9.90 ms and 10.05 vs 9.78 ms. These are two instrumented diagnostic processes. No material integrated win established.

[Extent controls](evidence/sandbox.5c-l/extent.csv) distinguish inherited, unmaterialized air from resident records. Fixed interior observations at 128 / 256 / 512 m gave identical checksums. L1 live thermal storage was 271,752 bytes across lengths, compared with 121,080 for L0. L1 time was .456 / .460 / .459 ms and .470 / .475 / .479 ms. Both lanes passed the 10% gate in both processes. The initial eight-root region expands only into known homogeneous material within a ten-step reach.

Full 32 / 64 / 128 m port ownership still grew. L1 thermal bytes rose from 184,608 to 338,056 vs 100,760 to 232,704 in L0. Air and adapter bytes rose from 488,088 to 1,877,784 in both. L1 complete elapsed rose from 1.38 to 3.50 ms in worker 1 and 3.89 to 5.24 ms in worker 2. L0 ranged from 2.89 to 6.42 and 1.32 to 3.35 ms respectively. Execution order reversed the apparent advantage. Incremental elapsed regression is inconclusive. Added memory is clear. Dense A1 coverage, meter ownership and imbalance arrays, full lifted faces, adapter copies, retained port roots and global remaps still scale.

## Verification and reproduction

[Godot guide](Thermal-QuickStart.md#inspect-thermal-connections) · [L1](evidence/sandbox.5c-l/links.png) · [L2](evidence/sandbox.5c-l/dirty.png) · [L3](evidence/sandbox.5c-l/halo.png)

[Headless](evidence/sandbox.5c-l/headless.log) and [rendered](evidence/sandbox.5c-l/rendered.log) produced the same seven observations, preserved the original four and exited cleanly. Viewer contact sets and diagnostic overlays are excluded from timing.

Run the [checkpoint script](../scripts/Run-Sandbox5CL.ps1) from the repository root in a fresh output directory. The 5C archive supplies numerical controls. For report-only reproduction copy the JSON files to a new directory and use the Report phase with the Release build. Seven CSVs and five SVGs were regenerated byte for byte and SVGs parsed successfully.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox5CL.ps1 -Phase All -Output artifacts/replay-5c-l
```

[Release solution](evidence/sandbox.5c-l/build.txt) · [viewer build](evidence/sandbox.5c-l/viewer.txt) · [regressions](evidence/sandbox.5c-l/regression.txt) · [scaling](evidence/sandbox.5c-l/verify.txt) · [F2](evidence/sandbox.5c-l/f2.txt). The Release suite passed 176/176 groups, independent readers and historical viewer, wind and thermal checks through 5C. All four historical room files matched excluding timers and working-set readings. A historical headless build launcher stalled after its child exited. Repeating the historical viewer chain with build node reuse disabled passed. No original application process was stopped.

Used three timing, two integrated, two memory, four targeted launches including one failed start and headless, and one rendered launch. Retained evidence under 3 MiB. Diagnostics sampled resource limits between bounded batches. No continuous Godot memory trace. Measurements were collected incrementally after the plan, before the implementation commit. The final viewer hooks and report code are outside the timed path.

## Disposition and stopping point

1. **Supported** for tested trajectories. L1 and L2 matched L0 bitwise.
2. **Partial.** Incident repair counts stay fixed. Total maintenance still scales with residency.
3. **Supported.** About 60–63% of original contact time was avoided, including detachment cost.
4. **Correct but uneconomic.** Exact eligibility reuse worked with global fallbacks. Stop pursuing L2.
5. **Supported only for the original thermal replay.** L1 cleared the complete gate. Integrated advantage remains inconclusive.
6. **Measured cost.** Additional incidence ownership and ordering cost 2.08 MB at peak room detail, with increased allocation.
7. **Restricted.** L3 needs no future sites and passes the original move. Broader fidelity is unsupported.
8. **Evidence for over-refinement.** Diffuse absolute power crossed a concentrated-child threshold throughout both roots. A better rule remains untested.
9. **Unresolved.** Slot and contact packing, stability, advancement, publication and airflow expansion remain global over their respective supports.
10. **Next boundary, pending approval.** Test one aligned coarse air interface and one refined receiver in the 5B channel, including opposing donor temperatures. Compare direct signed coarse rates plus selective subface lift against exact expanded rates. Charge preparation and repeated consumption. The measured 536–632 volumes expand into 5,458–22,354 faces. Follow this bounded 5D comparison with independent Sandbox.6 smoke. [Network proposals](ENVIRONMENTAL_TRANSPORT_NETWORK.md) remain documentation only. Stop at 5C-L.
