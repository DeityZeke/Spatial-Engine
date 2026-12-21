# ED.1B.3C · independent airborne inventories

**Recommend acceptance for experimental use.** A quantity needs one immutable plan, one mutable inventory and a caller supplying compatible motion. Adding pollen required only test client code. Keep bare Scalar available for cheaper transport. No supported deployment or game change.

[Open the recorded replay locally](evidence/ed.1b.3c/replay.html) · [Compiling example](../examples/Environmental.Dynamics.Sample/InventoryDemo.cs) · [Implementation](../experiments/Environmental.Dynamics/Inventory.cs) · [Frozen plan](ED.1B.3C-plan.md) · [Checks](evidence/ed.1b.3c/checks.txt)

## Capability boundary

| Owner | Available | Limit |
|---|---|---|
| Existing SectionGrid, Movement and ScalarFlux | Closed rectangular or masked X/Z section, prescribed shared faces, independent T0 or T2 | Equal cells, unit depth. T1 remains a separate gradient-aware scalar option. No change to transport, pressure or atmospheric code. |
| InventoryPlan | One identity, fixed schedule, unique nonnegative endpoint IDs | Same plan instance required for in-memory restore. One finite account per endpoint. |
| Inventory | Air, stores, accepted time, retirement cutoffs and separate diagnostic totals | One writer, atomic per quantity. No multi-owner transaction, asynchronous input queue or durable save codec. |
| Client | Declares motion intervals, source rules, capacities, channel choices and plane diagnostics | Friend assembly access required. No spatial engine, legacy library, game or atmosphere needed. |

The authoritative field is concentration in g/m³. Cell mass is concentration × Dx × Dz × 1 m. Stores are grams. AirMass is a derived sum. Stage in reusable scratch, integrate g/s over overlap with [start,end) in seconds, release before withdrawal, then move for the entire step. Lower IDs take priority within a phase. This can move a late pulse early and under-resolve time ordering inside one step. Split steps at motion changes. A caller supplies the exact duration and the next accepted start. The owner cannot detect an undisclosed change inside a supplied interval.

Scheduled material remains outside until accepted, except for finite pickup stock already counted in the system. A retirement shortens future exposure. Duplicate IDs, late cuts, wrong starts, incompatible motion or restores and arithmetic failures leave physical state unchanged. Unmet demand expires. A full receiver leaves the remainder in air. An amount too small to change either endpoint is unmet. Tiny negative concentrations down to −1e−12 g/m³ go to zero with a reported mass adjustment. Larger negatives fail. No renormalization. A snapshot retains the plan, air, supplies, collectors, cutoffs and consumption time. Restore starts fresh ledgers. The client retains the motion schedule.

## Falsification

* [Independent explicit faces](../experiments/Environmental.Dynamics.Tests/InventoryChecks.cs) exercised 100 seeds × 100 steps with 2 m³ cells and disconnected components. Worst mass discrepancy 2.31e−14 g, field discrepancy 9.99e−16 g/m³. Air change versus releases minus removal and combined change versus external additions minus loss each stayed within 2.31e−14 g. Limits were 1e−9 g or 1e−10 g/m³ plus 1e−11 relative. No negative roundoff adjustment recorded in this sweep. Exact bare field agreement, nontrivial T2 bounds, rollback and rejection passed. Seed 27 step 3 initially failed on a representability check. Exact capacity assignment and leaving unrepresentable transfers unmet fixed it. The same seeds passed.
* Both endpoint observations miss the 0.35–0.55 s smoke source. Five schedules still receive 2 g. With 3 g airborne, 5 g demand and 1 g free capacity the collectors accept 1 g. Mid-pulse saves, cold and live restore, repeated consumption attempts, overflow after staging, cancellation, simultaneous supply competition and unseen pollen across four motion segments passed.
* At 88 s the smoke filter holds 0.4 g and permanent loss is 0.677003 g. Dust began with 9 g available and deposited 7.80158 g. Each sealed pocket retained 0.5 g. Dust crossing x=9 m was 13.72931 g east and 5.01032 g west. Gross 18.73963 g includes recirculation. Net 8.71899 g matches downstream gain including collection. This is a T0 face calculation away from endpoints. No dust physics or T2 flux inference.
* Standalone, reversed, joint and swapped-method runs agreed for matching methods. The viewer shares identical fields and records standalone totals. Offline Edge verified 178 displayed records, balances and controls. Clean export reproduced identical capture bytes. [Previous comparisons](evidence/ed.1b.3c/prior.txt), [132 section trajectories and 4,044 states](evidence/ed.1b.3c/sections.csv), [80 island records](evidence/ed.1b.3c/islands.csv), 126 manufactured records, 3B.1 tests, Next contracts, ordinary and full verification passed. Full verification reported 4,068 pairs and zero failures.

## Complete cost

[Worker medians](evidence/ed.1b.3c/measure/medians.csv) · [Matched changes and spread flags](evidence/ed.1b.3c/measure/pairs.csv) · [Raw measurements](evidence/ed.1b.3c/measure/) · [Donor attribution](evidence/ed.1b.3c/audit/medians.csv)

Milliseconds for 160 updates including setup, movement construction and validation. T2 uses 32² cells with 37.5 m pitches. Replacement also reverses input faces each step. Sparse adds one emission and one collection per owner. No intervening observations in this table.

| Motion | Quantities | Rebuilt 3B.1 | Bare now | Inventory | Sparse |
|---|---:|---:|---:|---:|---:|
| Fixed | 1 | 4.182 | 4.221 | 4.298 | 4.322 |
| Fixed | 2 | 8.367 | 8.443 | 8.640 | 8.665 |
| Fixed | 4 | 16.932 | 16.922 | 17.535 | 17.513 |
| Fixed | 8 | 34.103 | 34.452 | 35.270 | 35.474 |
| Replaced | 1 | 5.337 | 5.284 | 5.443 | 5.421 |
| Replaced | 2 | 9.421 | 9.195 | 9.567 | 9.499 |
| Replaced | 4 | 17.277 | 17.508 | 17.833 | 17.730 |
| Replaced | 8 | 33.690 | 33.172 | 34.346 | 34.344 |

No equivalent bare path breached the 5% gate. Fixed T2 ownership added 1.8–3.6%. Small sparse deltas were mixed. A replacement costs a validated copy shared across owners. For one sparse field movement rose from 0.0075 to 1.3723 ms and 16,480 to 2,636,800 allocated bytes. Alternating the motion changes numerical work, so isolate these clocks. At 96² bare versus inventory was 35.831 → 37.335 ms. The dense local API has no world extent or origin parameter. Existing translated Next controls passed. No sparse or geographical scaling inference follows.

**Material overhead.** At 64² T0, 2.357 → 2.968 ms (+25.9%, pinned +24.9%). The 0.610 ms increment buys transaction and balance checks. In a separate instrumented pinned run, staging took 0.083 ms and audit plus commit 0.505 ms versus 2.355 ms transport. Ordinary short diagnostic processes were slower and busier. Keep the bare option. With 2,048 dense endpoints on 32², 4.305 → 7.022 ms. A separate diagnostic with observations measured 0.534 ms staging and overlap, 0.741 release, 0.928 collection, 4.141 transport and 0.443 audit and commit. These inclusive stages cannot be added to the ordinary total.

Sparse setup took 0.0056 ms. One sparse 32² T2 owner uses 8,256 B array state including diagnostics, 49,216 B scratch, 96 B endpoint definitions and 16,384 B shared movement. Array payload excludes headers and scalar fields. One retained observation holds 8,224 B plus shared plan. Twenty publications cost 0.0135 ms and allocated 167,200 B. 20,480 reads took 0.1032 ms and 128 physical restores took 0.009 ms. Observed sparse total 4.418 ms. No measured hot advancement allocations. Worker collection counts in measured windows were 3/3/3/2 generation zero and zero higher generations. Pauses totaled 0.770/0.597/0.646/0.323 ms by worker.

Release .NET 11.0.1, Ryzen 7 7800X3D, workstation Interactive GC. First encounter and warm-up separate, three rotated measured repetitions in each of three ordinary workers plus one with tiering, PGO and ReadyToRun disabled. Use median of ordinary worker medians. Mixed signs or unstable ratios (>1.25 within, >1.15 between) are inconclusive. All total/hot times greatly exceed the 2 ns floor. CPU resolution is coarse. Other activity 0.46–0.64 cores in primary runs and 1.10–1.30 in short attribution runs. About 28 cumulative worker-seconds with 2 GiB managed limits. No numerical campaign overlapped timing.

## Reuse decisions

* [Carrier](../src/Spatial.Carrier/Carrier.cs) cf22aa2 verifies network balance. [Duct](../examples/Modules.Sample/Room.cs) 6bcdeb6 advances explicit donor transfers with through-flow. Keep the finite-supply principle and independent face arithmetic. The [3.21/3.93 ms D2 transfer workloads](Consolidation.2E-Selection.md) at 61fa961 include partition maps, so provide context only. Carrier has no inventory collector to import.
* [Smoke](../src/Spatial.Smoke/SmokeField.cs) aa931e1 stages mass, decay and keyed source deposits. [Regression.1](Regression.1.md) measured 8.171 s for 40,960 sustained advances under different settings. Layered ventilation and cleanup have different semantics. An isolated adaptation of the zero-decay branch matched direct addition exactly on 4,096 cells × 256 iterations. It measured 0.507 versus 0.574 ms but one ordinary worker reversed. Retain simpler rate × overlap. Preserve timed episodes instead of reading only current emitter membership.
* [Stored 3B](ED.1B.3B.md) and [3B.1](evidence/ed.1b.3b1/timing.zip) signed 32² T2 standalone medians were 4.634 and 4.338 ms. Rebuilt 3B.1 and current signed controls measured 4.176 and 4.162 ms. The earlier 7.312 ms full Slice client held unrelated state. Signed inputs are excluded from nonnegative inventories. Historical 64² Passive independent scans (3B.1 one field 2.034 ms) use Courant fractions, signed fields and one midpoint reversal. Keep the validated Movement contract. These historical differences are context only.

## Reproduce

Run from the repository root in PowerShell with fresh output folders. [Historical verification prerequisites](../experiments/Environmental.Dynamics/README.md). The comparison host alone uses an isolated alias for the old owner. Clean controls need neither old code nor Godot.

~~~powershell
$ed='experiments/Environmental.Dynamics'
powershell -NoProfile -ExecutionPolicy Bypass -File "$ed/Verify.ps1" -CleanExport -Output artifacts/quantity-clean
dotnet run --project examples/Environmental.Dynamics.Sample -c Release -- artifacts/states.json
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ED1B3C/Replay.ps1 -States artifacts/states.json -Output artifacts/quantity.html
powershell -NoProfile -ExecutionPolicy Bypass -File "$ed/Verify.ps1" -History -Output artifacts/quantity-history
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ED1B3C/Measure.ps1 -Output artifacts/quantity-cost -Revision be6c9be
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ED1B3C/Analyze.ps1 -Dir artifacts/quantity-cost
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ED1B3C/Measure.ps1 -Output artifacts/quantity-audit -Revision 0451065 -Audit
~~~

Started at 586846b. Historical controls used the verified 3A recovery and original pinned inputs. The comparable assembly included Inventory as committed in 25f3dec. The current numerical run included ecf8c7c tests. Clean client verification repeated at 1fcac90. Timing source pins are in each measurement directory. No Windward changes or supported migrations. Stop here for independent review.
