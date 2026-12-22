# Environmental.Foundation.0 · What should environmental systems share?

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

**Share the room definition and, where the physics agree, the movement through its open faces. Keep inventories and their representations independent.** The strongest result is from putting a passive tracer into the existing heated room. It rose, traversed the ceiling and descended on the cooler side without any smoke lift rule. That cost 2.6–3.1% extra elapsed time in the three default runs. A cheap four-box model reproduced a circulation direction but predicted the wrong sign of temperature stratification at heater cutoff. Evidence supports a common description and optional exchanges. It does not yet justify a universal runtime, new spatial backend or common pressure field.

[Interactive comparison](evidence/ef.0/visual.html) · [Architecture and next decision](EF.0-Architecture.md) · [Frozen criteria](EF.0-plan.md) · [Implementation and reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Foundation/README.md) · [Six worker tables](evidence/ef.0/medians-us.csv) · [Raw records](evidence/ef.0/raw)

## What actually moved in HeatRoom? · C and D

The existing [HeatRoom](Consolidation.2E-HeatRoom.md) is both the unchanged control and the physically motivated numerical reference. Counting it twice would give a false independent validation. Its signed Next shell is compiled once into 1,920 air cells, 5,288 pairs, 944 wall contacts and 16 heater cells. The 4 × 2.5 × 3 m enclosure has no external flow. At 0.25 m pitch the existing code predicts staggered momentum with effective viscosity and thermal buoyancy, projects it with a warm-started pressure solve, transports sensible heat, then exchanges heat with a liner and exterior. We supply a 1,200 W pulse for 60 s followed by 60 s off. Unlike the old thermostat replay this fixes the input across models.

[Passive transfer](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Foundation/Circulation.cs) uses the just-corrected normal velocity on each open face. Each step stages the same signed mass on the two endpoints, using the donor's old inventory times |u| Δt / h. Inject 1 unit/s above the heater from 20 to 30 s after motion has developed. No scalar lift, diffusion, decay, particles or visual feedback. The independent control carries the same injection vertically at 0.2 m/s, stopping at the ceiling. This deliberately limited control isolates what a rise rule misses. It does not represent maintained C3 smoke.

| Measured at 10 Hz | 10 s | 30 s | 60 s | 90 s | 120 s |
|---|---:|---:|---:|---:|---:|
| Up over heater, m/s | .203 | .263 | .185 | .006 | .008 |
| Right near ceiling | .020 | .123 | .111 | .014 | −.001 |
| Down near far wall | .008 | .057 | .059 | .022 | .005 |
| Left near floor | .055 | .086 | .092 | .012 | −.001 |
| Upper minus lower mean, K | −.470 | .582 | .789 | .705 | .391 |
| Upper half, units | 0 | 4.28 | 7.92 | 4.71 | 4.41 |
| Upper right | 0 | .126 | 5.56 | 2.90 | 2.63 |
| Lower right | 0 | <.001 | 1.19 | 3.64 | 3.87 |

[Branch definitions and trace](evidence/ef.0/reference/room.csv) · [Distribution, centroid and export](evidence/ef.0/reference/tracer.csv) · [Depth sections](evidence/ef.0/reference/section.csv). The upper right and lower right are half-width quadrants. Branch averages are through the central horizontal plane over the heater and final three x columns, and through the mid-width plane in the top and bottom two rows. Positive follows the loop. First-second upflow was 0.00036 m/s. Peak face component was 0.480 m/s at 15 s. Return motion persisted after shutoff and the horizontal averages weakly reversed late. This is a transient.

At the one-second sampling interval, ceiling layer (top 0.5 m), upper right and lower right first exceeded 1% of eventual release at 25, 30 and 47 s. Ceiling layer peaked at **79.8%** at 40 s. Upper right peaked at **58.0%** at 55 s. At 120 s the vertical control kept all ten units in the ceiling layer and zero in either far quadrant. The mass maps and signed averages together support a return path. Numerical mixing prevents assigning unique particle paths.

**Opening limitation.** A separate replica matched the closed tracer bit for bit until 50 s. Four low intake faces and four high exhaust faces on the right wall then supplied 0.04 m³/s of clean air and equal exhaust. [Carrier](../src/Spatial.Carrier/Carrier.cs) projects this fixed additional flux across the connected interior once. The overlay participates only in tracer transport. It exported 1.550 units by 120 s and reduced lower-right inventory from 3.866 to 2.217. This demonstrates supply and export under imposed ventilation. A door changing the circulation, heat loss and pressure together remains untested.

**Numerical checks.** At 10 Hz the maximum weight was .291 or less, divergence ≤1.18 × 10⁻⁶/s. Across both steps energy including wall and outside loss closed to within 3 × 10⁻¹⁰ J on 72 kJ supplied. This ledger excludes mechanical energy. Peak-normalized discrepancies against 20 Hz were below 0.5% for all twelve [one-second comparisons](evidence/ef.0/sensitivity.csv), comfortably inside 10%. All tracer ledgers include exhaust and passed on every step. This checks timestep sensitivity at fixed pitch and effective coefficients. It cannot establish grid convergence, plume calibration or hazardous-smoke accuracy.

### How much detail paid for itself?

The [four-box comparison](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Foundation/Loop.cs) divides the same 30 m³ and 59 m² liner equally. A loop with 2.5 m² effective passage and 13 m path integrates g × 2.5 × (left−right column temperature) / (293.15 × 13) minus 0.15/s drag times speed. This geometry and drag are explicit hypotheses. A signed circulating volume moves heat and optional smoke through well-mixed boxes. Surface coefficients and source energy match. Heater localization stops at the lower-left quadrant. No within-box jet, stratification or independent parallel branches.

* The loop reached 0.100 m/s, persisted at .022 m/s at 120 s and conserved energy. At 60 s upper/lower contrast was **−0.430 K** versus **+0.789 K** resolved. Upper-right inventory was 1.77 versus 5.56, lower-right .57 versus 1.19. At 120 s lower-right remained 1.87 versus 3.87. See [box histories](evidence/ef.0/reference/loop.csv). A single speed imposes the route. It cannot discover it.
* A complete 120 s four-box replay cost 67.5 µs thermal and 90.7 µs attached (32.2 and 35.1 µs pinned). Both allocate 264 B including three four-double arrays, even when tracer is disabled. This extreme cost difference buys a different service. Coarse circulation is useful for aggregate experiments. Reject it for exposure timing or ceiling temperature here.

### Marginal cost of sharing

[Per-worker totals, CPU, first, median and p95](evidence/ef.0/steps.csv). Default values below are medians across three worker summaries. Each replay uses 1,200 updates. No per-step managed allocations observed. Complete elapsed includes instrumentation, excludes setup, file output and visualization.

| Trajectory | Median step µs | p95 µs | Complete ms | Pinned complete ms |
|---|---:|---:|---:|---:|
| Air and thermal control | 413.6 | 484.0 | 469.75 | 471.58 |
| Same plus shared tracer | 424.2 | 501.8 | 484.35 | 484.63 |
| Two independent identical air/heat solves plus one tracer | 844.1 | 994.3 | 963.47 | 952.90 |
| Thermal plus prescribed vertical drift | 418.5 | 498.1 | 478.65 | 475.93 |

The first driver's momentum and projection together cost a median 396.4 µs within the default thermal step. This is inclusive component timing. Standalone air without temperature forcing would change the trajectory. Marginal paired default totals for tracer were +12.60, +13.37 and +14.62 ms (+10.5–12.2 µs/update). Pinned overhead was 2.4–4.2%. Sharing saved about 49–50% against deliberately repeating the solve, with identical tracer arrays. It cost slightly more than rise-only movement. **No evidence of halving the existing workshop cost**. Its smoke control does not run a second HeatRoom.

Default median constructor probes for shell, flow and scalar were 332, 56.8 and 9.7 µs. Worker zero allocated 151,512, 249,944 and 48,480 B respectively. Flow's ten padded double arrays and liner account for 249,472 B, the two tracer arrays for 48,384 B. Optional port preparation cost 1.14 ms and allocated 868,760 B in that worker's allocation probe. It is outside the closed timed cases. No resolution mapping or independent publication is charged here.

## How much geometry should channels share? · A

[Storage code](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Foundation/Storage.cs) · [Storage and held copies](evidence/ef.0/raw/default0-storage.csv). All layouts must preserve **every** declared 24 B box. Owned rows store a box and double per keyed attachment plus a dictionary for unattached declarations. Shared keyed rows hold just doubles beside one box array. Direct uses the same array, byte membership and a double column per configured type. Fixed integer IDs, deterministic sparsity (one in sixteen per channel, disjoint here), pre-sized maps and independent deep snapshots. Storage differences include index choice and the cost of empty declarations. An owner allowed to drop empty boxes could reverse a sparse result.

| 100k declarations, 8 channels | Backing MB | Build ms | Copy ms | 4,096 probes µs | Scan µs | Move pair ns | Detach/restore ns |
|---|---:|---:|---:|---:|---:|---:|---:|
| Sparse owned | 5.01 | 1.14 | .527 | 18.3 | 43.5 | 41 | 50 |
| Sparse shared | 3.97 | 1.09 | .768 | 16.5 | 82.7 | 4 | 15 |
| Sparse direct | 8.90 | .791 | 1.06 | 5.65 | 376 | 4 | 5 |
| All owned | 45.19 | 6.46 | 3.56 | 39.9 | 651 | 99 | 22 |
| All shared | 26.73 | 4.61 | 2.18 | 43.5 | 768 | 4 | 15 |
| All direct | 8.90 | 1.54 | 1.11 | 14.1 | 818 | 4 | 5 |

Decimal MB. At full attachment the held pair measured 90.38 / 53.47 / 17.80 MB managed in default0. One retained full copy nearly doubles cost. The dense eight-channel backing trend holds at 100 declarations (44,512 / 26,368 / 8,900 B) and 10,000 (4.20 / 2.50 / .89 MB). At 100k full, one channel gives 5.65 / 5.44 / 3.30 MB and four give 22.60 / 14.57 / 5.70 MB. One shared keyed channel misses the 20% saving. Four and eight full pass the saving and read/iteration screens. At eight sparse, keyed shared saves 20.8% but nearly doubles scan time and increases default copy time. Direct reserves 750,000 unused values and scans 8.6× slower than owned. The keyed sparse saving comes from cheap addressing of empty boxes, since there are **no duplicated attached boxes** in this distribution.

Pinned dense-eight scans were 1,580 / 1,650 / 810 µs. Even the scan ordering changes. Default0 full-copy p95 was 9.14 / 4.64 / 2.06 ms. Local edit timings include a confirming read on hot ID zero. Tiny pair times are throughput only. No basis for a compulsory byte per spatial node. Test sparse side tables and dense columns by cohort when a second consumer needs the same declaration. The prototype does not test shared spatial search, irregular shapes or incremental snapshots.

## Can a quiet connection disappear? · B

[Bridge trace](evidence/ef.0/reference/bridge.csv) · [Equations and tests](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Foundation/Exchange.cs). Two tanks at 1,000 L/m and a free-surface connecting region at 40 L/m start at equal 0.5 m head. This models a storage-bearing pipe by an open-channel surrogate. It has no pressurized transient. At one-second steps each open end transfers 10 L per metre of head difference from the old state. The series edge uses 5 L/(s m) and retains a passive hold-up ledger. Both sleep below 10⁻¹² L per step and wake on explicit events.

| State | Bridge A / pipe / B in L | Series approximation in L |
|---|---|---|
| Rest, one update then asleep | 500 / 20 / 500 | 500 / 20 / 500 |
| Redistribute 100 L, then 500 steps | 500.657 / 20 / 499.343 | same |
| Equalized, close both, withdraw 10 and detach | 500 / 10 / 500 | same |
| Reconnect left only | 490.385 / 19.615 / 500 | 500 / 10 / 500 |
| Reopen both | 495.098 / 19.804 / 495.098 | 500 / 10 / 500 |

The symmetric difference follows 200 × .99ⁿ L and drops below 1% after 459 steps. Total plus withdrawal remains 1,020 L. Symmetry hides the missing response of the intermediate region. A fixed hold-up preserves mass and still fails both reopening tests. Full 3,000-step symmetric replays cost 30.0 and 30.4 µs respectively, no useful savings at this scale. Preserve the bridge's capacity law, actual inventory, ports and future responses even asleep.

## What does a doorway need? · E

[Paired transfers](evidence/ef.0/reference/door.csv). Two internally mixed 30 m³ rooms have a 10 K initial contrast and 1 / 0 smoke units. For a 2 m high opening use a fixed mid-height neutral plane. Each branch integrates 0.6 × width × √(2g |ΔT| |z−1| / 293.15) with direction set by the hotter side. Equal gross volumes carry their own donor concentrations. The closed-form integral per branch multiplies the constant by 2/3. This is an analytical check of a chosen stack approximation. External pressure offsets and stratified donors would require more information.

| Model | Initial upper m³/s | Lower m³/s | Gross branch error | Contrast K at 600 s | Right smoke | 6,000 steps µs |
|---|---:|---:|---:|---:|---:|---:|
| Net only | 0 | 0 | 100% | 10 | 0 | 104 |
| Two strips | .34709 | −.34709 | +6.07% | .166 | .492 | 107 |
| 32 strips | .32767 | −.32767 | +.13% | .183 | .491 | 250 |
| Integral | .32724 | −.32724 | 0 | .183 | .491 | 121 |

Full width 1 m until 10 s, half to 20 s, closed to 30 s, then reopened. Zero ΔT stops both branches. Reversing ΔT flips them. Heat and mass conserved, no crossings while closed. A first diagnostic incorrectly expected <0.1 K at 600 s. Retain that **failed expectation**. With 585 effective open seconds the analytical contrast is 10/(1+585 Q₀/30)². All models matched their own decay within .001 K without tuning. Two branches pass the 10% screen, while one signed net value erases exchange entirely. A bidirectional pair with known rates suffices here without a grid.

## Does pressure explain wind? · F

[Common wall](../fixtures/Downstream/WindScene.cs) · [Measured sections](evidence/ef.0/reference/wind.csv) · [Code](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Foundation/Obstacle.cs). Maintained [ResponsiveFlow](../src/Spatial.Flow/ResponsiveFlow.cs) asks an eight-unit upstream question per air center. Its binary shelter multiplier is .25. Compare the pressure-correction mechanism used in principle in C through existing Carrier on a unit-pitch 11 × 11 × 17 duct with prescribed unit inflow and outflow, sealed sides and a 7 × 7 wall at z=8. Start with axial flux on open internal faces. Correct once for continuity and average faces to centers. This isolates redistribution without evolving C's momentum. Boundaries differ from free-space rays. No atmospheric calibration.

| Wall and method | Approach | Outward | Bypass | Center throat | Near rear | Far rear | Reverse cells |
|---|---:|---:|---:|---:|---:|---:|---:|
| Block, rays | 1 | 0 | 1 | solid | .25 | .25 | 0 |
| Block, projection | .211 | .826 | 1.982 | solid | .211 | .959 | 0 |
| Hole, rays | 1 | 0 | 1 | 1 | .25 | .25 | 0 |
| Hole, projection | .230 | .750 | 1.921 | 2.993 | .230 | .964 | 0 |

Central slice x,z probes respectively (2,7), (3,7) transverse, (4,8), (0,8), (2,9), (2,14). Blocked normal faces carry zero. Both restored uniform flow after removal. Projection preserved 121 volume units per second per plane and reflected laterally, with peak residual <10⁻¹¹ after 60/61 iterations. It produced acceleration and a short near-wall deficit, **no sustained wake reversal**. A continuity correction alone cannot demonstrate separated turbulent flow.

Full hole-grid evaluation took 2.36 ms rays vs 1.56 ms projected by default, **.379 vs 1.00 ms pinned**. Allocation 35,080 vs 803,672 B, including temporary topology. Default0 p95 2.82 vs 1.79 ms. Unobstructed .938 vs .394 ms default. No winner across runtime and boundary assumptions. A few requested probes can avoid whole-grid construction. A static solve could amortize it, which this test does not measure.

## How stale can feedback be? · G

[Feedback observations](evidence/ef.0/reference/feedback.csv). Base order samples temperature, advances speed and transports heat. The delayed variant uses the prior tick's column difference. Slow momentum holds between updates and samples the latest available head when due. Slow heat accumulates signed moved volume and delivers elapsed heating on its clock. No interpolation or iteration. Heat transitions align with every schedule. Cost probes use thermal and air only. Diagnostic mass also follows the resulting exchanges.

| Schedule | Heat / air updates | Max speed error / peak | Max contrast error / peak | First .01 m/s | Default / pinned µs per replay |
|---|---:|---:|---:|---:|---:|
| Current | 1200 / 1200 | — | — | 8.4 s | 67.5 / 32.2 |
| Previous | 1200 / 1200 | .27% | .31% | 8.5 | 69.1 / 19.0 |
| Heat ×2 period | 600 / 1200 | .15% | .64% | 8.4 | 43.6 / 19.7 |
| Heat ×4 | 300 / 1200 | .45% | 1.91% | 8.5 | 29.6 / 12.9 |
| Air ×2 | 1200 / 600 | .24% | .15% | 8.4 | 63.5 / 22.4 |
| Air ×4 | 1200 / 300 | .72% | .44% | 8.4 | 59.6 / 19.0 |

All passed the lag screen with one speed turning point, no reversals and absolute energy residual below 4 × 10⁻¹⁰ J. This supports lagged observations for this damped example. The double values mimic held observations on one thread. Publication overhead is absent. A reversing branch can cancel gross transport if accumulated as a signed sum. Preserve both directions before trying rapid reversal, stiff forcing, unaligned edits or independent writers. The pinned lag timing is surprising given near-identical work. Avoid attributing that difference to less physics.

## How local was the work? · H

[Activity fixture](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Foundation/Activity.cs) · [Counters and memory](evidence/ef.0/raw/default0-activity.csv). Match [Sandbox.1B](Sandbox.1B.md) bounds and distant placement pattern, substituting disconnected four-box rooms for settlement geometry. A sparse origin dictionary holds resident states. Wake validates the four ordered links before using a fixed compiled loop. Active-list updates never search resident links. The counters describe four logical transfers per step, not four dynamic index reads. Reports publish a hot-box temperature and speed per active room. Held reports stay unchanged.

| Extent m or change | Rooms / links | Backing B | Init µs | Idle / lookup / wake+sleep ns | Tick / publish ns |
|---|---:|---:|---:|---:|---:|
| 1024 × 256 × 1024 | 1 / 4 | 292 | .3 | .64 / 75 / 127 | 72.5 / 22 |
| Double x | 1 / 4 | 292 | .2 | .64 / 76 / 119 | 75.5 / 20 |
| 1000× each axis | 1 / 4 | 292 | .2 | .64 / 76 / 119 | 74.4 / 20 |
| Add 8192 sleeping sites | 8193 / 4 | 1,350,052 | 695 | .64 / 75 / 126 | 73.9 / 29 |
| Also attach their ports | 8193 / 32772 | 1,874,340 | 318 | .64 / 76 / 118 | 72.3 / 19 |

No idle simulation steps. Identical active results after 1,200 loop updates and 4,800 link transfers. Four active compartments throughout. The extent medians pass 20% in both modes (pinned 26.5–27 ns). Default worker 2 double-x was 34.2 vs 44.7 ns, outside that band individually. Sub-nanosecond empty dispatch is near measurement limits. Actual heap rose from about 720 B to 2.46 and 2.98 MB. Publication allocates 48 B for a 24 B payload. The cheaper connected construction median is misleading alone. Default0 p95 rose from .872 to 5.77 ms. No claim that more links improve initialization. Lookup probes the last origin, wake targets the hot site. No broad-phase overlap discovery, dynamic topology repair, connected pressure wake or full-world publishing tested.

## Evidence boundary and validation

Clean main at 2920394b417458078c3116f897a365e92dbcf192. Plan db05d60, benchmark 2dcec8b, raw evidence and reporting 080ac02. [Run guide](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Foundation/README.md) describes the order-only comparison fix, scopes, retained copies, settings and reproduction. Six sequential .NET 11.0.1 Release processes, SDK 11.0.101, workstation GC, Windows 10 Pro 19045, Ryzen 7 7800X3D. Three default, three with tiering and PGO off. No pacing or frame claims. Tables take the median of three separate worker statistics within one configuration. Default unless labelled. Never combine samples across workers or add inclusive timings. Small-sample p95 is descriptive. Only B, the four-box loop and E introduce new primary model families.

Each worker passed 10,712,882 assertions including deterministic per-slot checks, analytical ledgers and held-state checks. Counts are repeated checks, not independent tests. Correctness-only mode passed 10,712,867. Both ordinary and full eng/Verify.ps1 passed, including the runtime and research solution builds, 176/176 groups, Next proof and concurrent readers, HeatRoom, public samples, transfer checks and viewer build. Visual report checked in headless Edge. No changes to maintained runtime or historical results. Local commits only. Review [architectural decisions and open tests](EF.0-Architecture.md) before continuing.
