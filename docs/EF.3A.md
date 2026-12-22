# EF.3A · Dynamic computational grouping and independent volume ownership

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

18 December 2026 · [Plan](EF.3A-plan.md) · [Replay the edits](evidence/ef.3a/visual.html) · [Reproduce](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Grouping/README.md) · [Measurements](evidence/ef.3a/summary.csv)

**Keep each room's numerical state in place. Let disconnected pressure systems converge independently.** This reduced the original 180 s replay from 379.50 to 334.26 ms against the historical solver. A newly opened route wakes all affected rooms before prediction. A closed door can leave the system connected through another route. The largest gains came from avoiding unrelated work. A continuously connected building offered no comparable saving.

## Ownership and continuity

Each of the 14 scenes uses 12 × 10 × 8 cells per room at 0.25 m, one 0.1 s clock and sealed exterior walls. Geometry edits change prepared faces, masks, memberships and references. The west room still owns the normal at a shared face. Closing a face zeros that normal. Each room keeps its temperature, smoke, motion and pressure arrays. Preparation checks object identity, fingerprints of temperature, smoke and transverse velocities, and every surviving owned normal. Observations and audit copies have separate lifetimes. No authoritative repacking was needed. The relative cost of contiguous repacking remains open.

The four-room building starts disconnected, joins ABC on step 31, splits into AB and C on 81, reunites ABC on 151 and admits D on 201. In the diamond, A–B closes on 41 while A–C–D–B remains. A separates on 61, rejoins on 81 and regains its direct route on 91. The [trace](evidence/ef.3a/trace.csv) records post-step values at edits, every tenth step starting with 1, and the end. The smallest member ID labels each component. A relabel never changes a room ID.

On the five historical schedules, Common matched EF.2B Exact bit for bit on live cell temperature, smoke, pressure and owned velocities, with identical sweeps every step. Independent, Sleep and Incremental matched each other bit for bit across all 14 scenes. Incremental also prepared a view every seventh tick and held selected snapshots across subsequent edits. Their hashes stayed unchanged. The other two ran without that observation load. Removing a later disturbance in AB left CD's fields and iteration history unchanged. In the 32-room wake test, room 2 began solving on step 56 through an opening, room 31 on 81 from its own source, and room 3 never did. IDs here are zero-based.

## Pressure and numerical evidence

All groups refresh pressure halos after each red and black pass, relax at 1.65 and stop below a peak correction of 2 × 10⁻⁸. The general cap was 800 sweeps, maximum observed 102. The sealed chain shortcut balances each bridge to zero net volume. A loop permits a circulation. On the four-room branched or cyclic case we factor a grounded room Laplacian weighted by open face counts after edits. Each sweep solves for room pressure offsets from the signed net imbalance, preserving possible cycle flows. Peak sampled A–B net flow exceeded 9 × 10⁻⁶ m³/s. The diamond reference omitted this acceleration and used a 10⁻¹¹ stop, reaching 3,692 of 20,000 allowed sweeps. It shares the cell discretization. Its 324,423 room sweeps are a correctness control at a different tolerance.

[Quality](evidence/ef.3a/quality.csv) covers 71 runs. Differences are against Common except for the diamond, where every candidate faces the tighter Plain solve. These are worst observed absolute values across steps and cases.

| Quantity | Maximum | Criterion |
|---|---:|---:|
| Discrete divergence, /s | 4.15e−7 | 1e−5 |
| Room net flow imbalance, m³/s | 5.29e−10 | 1e−6 |
| Heat ledger, J | 3.93e−10 | 1e−8 × max(1, supplied) |
| Smoke ledger, units | 5.42e−14 | same scaling |
| Room mean or vertical contrast, K | 1.37e−7 | 1e−4 |
| Room or lower-half smoke, units | 4.71e−7 | 1e−4 |
| Gross directional rate, m³/s | 1.15e−8 | 1e−5 |
| First 0.1-unit crossing, steps | 0 | 1 |

All passed. Ledger checks include each room and the whole system. The threshold comparison includes matching non-arrivals within the window. Fields remained finite and nonnegative within tolerance, and sealed faces had zero flow. Additional local differences stayed below 1.93e−6 K, 5.16e−6 smoke units/m³, 8.49e−8 m/s and 6.19e−8 in adjacent pressure differences. These last values describe the tested schedules, without a universal local fidelity claim.

### Arbitrary pressure references

Before joining distinct systems, subtract the anchor cell's pressure from every member of its old system. A split retains the warm start. [Eight challenges](evidence/ef.3a/gauges.csv) injected (old label − 1.5) × 128 before each edit, comparing shifted and ordinary histories under the same common stopping rule. EF.3A added a diagnostic 1e−10 m/s still-air guard beyond the plan's ordinary error gates.

| Shifted fixture | Peak velocity difference without alignment | With alignment |
|---|---:|---:|
| Still building | 2.55e−8 | 0 |
| Still diamond | 2.38e−8 | 0 |
| Forced building | 8.13e−9 | 3.17e−13 |
| Forced diamond | 3.43e−8 | 6.31e−13 |

Both unaligned still controls failed the extra guard despite small divergence. Both forced controls passed the ordinary behavior checks. Keep alignment for robustness against unrelated gauge choices. Changing the warm start can increase iterations.

## What saved time?

Historical is EF.2B Exact. Common implements the same stop across all components. Aligned changes only the pressure reference policy at joins. Independent then lets each component stop separately. Sleep also skips untouched zero-initialized components until a source, impulse or connection to an exposed room activates them. Exposure persists through splits. Incremental changes only connectivity maintenance relative to Sleep. No heuristic for returning to rest, time dilation or parallel solver is involved.

| Complete replay | Common ms | Sleep ms | Time saved | Qualified gain | Room sweeps, Common → Sleep |
|---|---:|---:|---:|:---:|---:|
| Original | 376.25 | 334.26 | 11.16% | yes | 100,576 → 88,319 |
| Building | 111.51 | 80.79 | 27.55% | yes | 30,236 → 20,119 |
| Toggle every three steps | 96.00 | 98.18 | −2.26% | no | 24,200 → 24,448 |
| Two independent disturbances | 108.13 | 85.86 | 20.59% | yes | 27,680 → 20,126 |
| Diamond | 58.41 | 52.70 | 9.78% | yes | 14,984 → 13,189 |
| Narrow chain of 16 | 159.79 | 160.18 | −0.24% | no | 34,208 → 34,208 |
| Wide chain of 16 | 167.69 | 166.87 | 0.49% | no | 35,456 → 35,456 |
| Eight connected | 92.36 | 92.11 | 0.28% | no | 22,192 → 22,192 |
| Same eight plus 24 idle | 328.34 | 94.69 | 71.16% | yes | 88,768 → 22,192 |
| Wake among 32 | 347.07 | 33.42 | 90.37% | yes | 98,496 → 8,062 |

* Against Historical, Sleep saved 45.25 ms (11.92%). Common alone saved 0.86%, below the gate. On the original replay, independent stopping saved 7.05% against Aligned. Adding sleep saved another observed 3.94% against Independent, below the gate.
* In the 32-room case with eight connected, Aligned → Independent → Sleep measured 328.92 → 177.50 → 94.69 ms. Both reductions qualified. Sleep skipped 2,160 room steps. Pressure halo payload stayed at 20,206,592 B as 24 idle owners were added. Full ownership and publication costs still grew.
* The toggle case made 60 plans and shifted 74,880 cells. Alignment raised common work from 24,200 to 27,176 sweeps and elapsed time to 104.45 ms. Independent stopping recovered 6.44% to 97.72 ms, and only six room steps could sleep. Overall the observed cost rose 2.17 ms. The wider 16-room apertures carried 34.59 MB of pressure halo payload versus 16.70 MB narrow. The short sealed runs do not establish long-distance delivery.
* Independent stopping alone qualified on seven of ten timed scenes. Sleep beyond independent stopping qualified on building, islands32 and wake. No complete replay qualified for incremental relabeling over Sleep. Its median change ranged from 0.29% slower to 1.10% faster.

## Connectivity costs and limits

A fresh breadth-first relabel after each changed edge competes with visiting the old higher-label component on a join and searching for a remaining path on closure. A true cut can require visiting both sides. Every forward edit matched a fresh union oracle. The [topology counts](evidence/ef.3a/topology.csv) use 256 forward edits at 16, 256 and 4,096 vertices. Timings also apply the reverse sequence to restore the stream. They exclude construction and field work.

| 4,096 volumes | Fresh → incremental visits | Fresh → incremental ns/edit | Qualified gain |
|---|---:|---:|:---:|
| Local pairs | 1,048,576 → 384 | 13,933 → 14 | no, 18.33% control spread |
| Chain cuts | 1,048,576 → 807,146 | 22,890 → 16,391 | yes |
| Ring detours | 1,048,576 → 524,160 | 22,718 → 8,679 | yes |
| Chain with short chords | 1,048,576 → 1,886 | 32,312 → 36 | yes |

The 4,096-volume mesh had 253 alternate closures and no split, so its short searches describe this particular stream. Eight of twelve graph comparisons qualified. The smallest pair, chain and ring comparisons had excessive worker spread. The largest graph has no numerical rooms. The largest connected numerical system here is a chain of 16. The dense grounded factor costs quadratic storage and cubic setup on general components and was only exercised at four rooms. Whole-world masks, cell stencils and schedules still rebuild once per edit batch. Reference alignment scans labels and shifts affected cells. Idle steps still inspect group descriptors and clear visit counts. Use simple relabeling at this scale. Revisit localized plan repair when edits dominate complete workloads.

## Measurement and resource accounting

Single Windows host, .NET 11.0.1, workstation GC, scalar serial Release. Each process warmed each case then collected three batches of at least 15 ms. Complete replays rotated order. Reported times are the median of the three ordinary worker medians. A gain requires at least 5% in each worker, both ordinary time series within 15% max/min spread above unity and at least 5% in a fourth process with tiering and PGO disabled. This last confirmation is conservative. Wall time includes setup, edits, solve, transport, copies of temperature, smoke, labels and apertures starting at step 1 every ten steps plus the end, and a delayed reader. No separate CPU time or interactive frame claim.

[Complete batches](evidence/ef.3a/default0/runtime.csv) include allocations and GC counts. [Separate phase samples](evidence/ef.3a/default0/phases.csv) include step p50, p99 and maximum edited step. Example Sleep measurements from ordinary worker 0 follow. Phase timings are independent instrumented passes. Do not add them to complete times.

| Replay | Setup / preparation / advance / views, ms | Step p99, ms | Logical peak backing B | One view B | Allocated to views B |
|---|---|---:|---:|---:|---:|
| Original | 0.010 / 0.132 / 337.510 / 0.510 | 0.308 | 446,047 | 30,736 | 5,584,936 |
| Toggle | 0.026 / 1.936 / 96.488 / 0.105 | 1.102 | 892,627 | 61,472 | 1,170,248 |
| Eight connected | 0.032 / 0.069 / 93.051 / 0.291 | 2.671 | 1,785,787 | 122,944 | 1,230,640 |
| Same plus 24 idle | 0.153 / 0.253 / 92.756 / 1.275 | 2.766 | 7,144,555 | 491,776 | 4,918,960 |

All 200 instrumented replays allocated zero managed bytes in their advance phase. Preparation and snapshots allocate. Logical backing estimates include room payload, edge buffers, widths, masks, flags, visit and graph arrays, plus peak numeric plan data. They exclude input links, reference arrays, runtime headers, transient plan overlap, retained views and allocator overhead. The archive measures allocation traffic. Process peak residency was outside this measurement. Halo counts represent pressure copy payload only. The other workers and graph batches are [archived together](evidence/ef.3a/).

## Disposition

Retain reference-based coordination, explicit gauge handling, independent stopping and proof-based skipping as research candidates. Keep separate connectivity per channel. The same four IDs supported thermal labels 0,0,0,0 and air labels 0,0,2,3 in a topology check. That check did not simulate wall conduction. See [ownership and channel contracts](ENVIRONMENTAL_TRANSPORT_NETWORK.md#coordination-and-persistence). EF.3A stops here. Sustained externally driven flow, finer local grids, asynchronous clocks, production migration and the separate playable track remain outside this experiment.
