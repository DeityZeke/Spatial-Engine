# ED.1B.3A · What did Next cost?

**Close to the original cost on this machine.** All 20 ordinary atmospheric workloads finished within −0.93% to +1.59% of their historical medians with Next masks, including registration, acquisition, initialization, advancement and observation. Points ranged from −0.67% to +2.66%. No complete atmospheric comparison or advancement passed the repeatable 5% slowdown screen. The individual numerical checks were exact. This does not establish equal speed. Keep direct inputs for procedural domains and permit compiled masks when an application already owns occupancy.

[Interactive comparison](evidence/ed.1b.3a/timing/compare.html) · [14,268 metric comparisons](evidence/ed.1b.3a/timing/pairs.csv) · [worker medians](evidence/ed.1b.3a/timing/medians.csv) · [run record](evidence/ed.1b.3a/verification.md) · [reproduction](../experiments/Environmental.Dynamics/README.md)

## Before, recomposed and spatially acquired

Frozen is the earlier ED.1A/ED.1B.3 numerical source from ad49eb1, compiled into a separate assembly. Current historical inputs passed the [manifest check](evidence/ed.1b.3a/compare.txt). The baseline is measured again in this host. Old campaign stopwatch readings have different workloads. Direct changes the numerical assembly only. Point and Mask add the adapter to that assembly. Occupancy was previously absent from these solver loops. This experiment cannot rank original Core against Next.

Elapsed ms per complete run. Median of three ordinary worker medians for each value. Instrumented jobs are separated below. Each section runs 1,800 simulated seconds. Each island runs 3,600. Compare horizontally.

| Workload | Frozen | Direct | Next point | Next mask |
|---|---:|---:|---:|---:|
| B hydrostatic | 8.928 | 8.921 | 8.949 | 8.928 |
| C T0 M0 | 13.771 | 13.744 | 13.747 | 13.786 |
| T0 M1 thermal | 16.648 | 16.680 | 16.744 | 16.720 |
| T0 M2 momentum | 19.476 | 19.515 | 19.497 | 19.523 |
| T0 M3 both | 22.532 | 22.640 | 22.783 | 22.596 |
| T1 M3 | 27.079 | 27.463 | 27.442 | 27.467 |
| T2 M3 | 29.384 | 29.629 | 29.617 | 29.604 |
| Coast | 22.428 | 22.596 | 22.527 | 22.570 |
| Ridge | 13.603 | 13.574 | 13.552 | 13.555 |
| Extent 48 km | 13.757 | 13.687 | 13.763 | 13.748 |
| East | 13.761 | 13.715 | 13.710 | 13.754 |
| West | 13.730 | 13.764 | 13.772 | 13.787 |
| Remote | 13.743 | 13.788 | 14.108 | 13.921 |
| Wider | 27.710 | 27.637 | 27.594 | 27.618 |
| Deeper | 33.280 | 33.653 | 33.301 | 33.174 |
| Finer | 66.668 | 66.414 | 67.070 | 66.365 |
| Demand | 13.979 | 14.058 | 14.048 | 13.981 |
| History | 13.866 | 13.792 | 13.773 | 13.737 |
| Dry island | 96.730 | 98.009 | 98.299 | 97.201 |
| Wet island | 150.477 | 154.180 | 153.065 | 152.867 |

Direct to Mask ranges from −1.42% (Deeper) to +0.97% (Remote). Eighteen of twenty Frozen to Mask comparisons have conflicting signs across workers. The wet change of +2.390 ms includes +2.633 ms advancement, with overlap in those measurements. Direct wet already measures +3.704 ms. Pinned wet Frozen to Mask is +0.4%. The added spatial acquisition cannot explain the entire wet difference.

For an overall comparison, sum one median from each row per worker. This is a calculated exposure to these cases, **not** elapsed time of a continuous game session or an estimate of a typical player workload.

| Worker | Frozen ms | Direct ms | Point ms | Mask ms |
|---|---:|---:|---:|---:|
| 1 | 630.55 | 639.78 | 639.01 | 636.17 |
| 2 | 633.48 | 641.21 | 639.14 | 638.79 |
| 3 | 629.96 | 634.88 | 636.80 | 634.26 |
| 4 pinned | 742.43 | 728.98 | 730.68 | 729.86 |

Median of ordinary sums 630.55 → 636.17 ms (+0.89%). Pinned reverses (−1.69%). Neither is a dependable win. Default to the simpler path when there is no spatial owner.

## Where the cost goes

Inputs are declared before timing. Registration builds a new world and writes a prepared fixture's occupied cells, including 1,024 distant cells only in Remote. Acquisition includes publication, point or clipped mask reads and validated conversion. Timing includes all resulting allocations. Direct evaluates terrain internally. Island cover remains procedural in all lanes. The fixture raster is supplied, so there is no timed export from an existing atmospheric solver. The same geometry is reused for every accepted step. No per-cell occupancy calls during advancement.

| Job | Point / mask calls | Discovery µs point / mask | Mask conversion µs | Mask numerical init / factor µs | Cached ns | Edit + recompile + new init µs, mask |
|---|---:|---:|---:|---:|---:|---:|
| T0M0 | 768 / 48 | 5.0 / 1.6 | 2.0 | 63.5 / 55.4 | 8.67 | 0.8 + 3.9 + 63.8 |
| Ridge | 768 / 48 | 8.3 / 2.1 | 2.1 | 63.9 / 55.5 | 9.06 | 0.9 + 4.2 + 63.9 |
| Wet | 6,144 / 128 | 109.2 / 11.3 | 16.8 | 602.1 / 373.9 | 8.67 | 1.1 + 27.8 + 598.7 |

The mask saves calls, with unstable short discovery timings. Wet edit recompilation drops from 124.5 to 27.8 µs, passing the stability screen. Wet total including edit initialization is 153.737 vs 153.434 ms for Point and Mask. Repeated acquisition measures 4,096 cache hits per trial outside the main interval. The separate edit publishes one new solid at the origin and holds the old view while initializing a fresh solver. It measures topology reconstruction, with no conservative migration of evolved state. WorkflowWithEditMs adds just the three edit spans to TotalMs and is comparable only between Point and Mask. No equivalent historical arbitrary-edit facility. Acquisition scratch excludes temporary writer internals. Topology construction shares the constructor with initial state and heating. Factor is a measured subset. Subtracting it leaves an initialization remainder, not isolated connectivity.

A doubled declaration and ±2³⁴ translations keep the 64 × 12 section. Actual width or lid doubles the active rectangle separately. Finer halves both pitches, increasing cells fourfold and band factor from 79,768 to 614,200 B. The mask step goes from 45.72 to 218.96 µs, 59.54 to 71.28 ns per active cell. Remote adds 49.3 µs registration and 95.6 µs spatial publication in its mask row, while local discovery stays at 2.1 µs. Changes to unrelated residency can invalidate the cache on a new publication. No localized repair claim.

## Observation regression and step diagnostics

Held section reads are slower. For 32,768 queries the medians were 5.26 ns frozen, 6.67 direct, 8.31 point and 8.33 mask. The last difference costs about 0.10 ms per batch. The complete Demand run differed by 0.002 ms for mask amid mixed directions. Small batches are noisy. A [supplemental control](../experiments/Environmental.Dynamics.Check/Attribution.cs) removed occupancy registration and used manually supplied flat columns, keeping exact state. One million reads per batch reproduced the ordering. Ordinary medians were 4.49, 6.11 and 7.81 ns respectively for frozen, direct and supplied, pinned 5.17, 6.15 and 7.28. The new reader validates ownership and coordinates. Supplied geometry also resolves the actual floor. These checks remain warranted. No Next lookup occurs here. Prevalidate mapping once per batch if high observation demand becomes material. The separate repeated publication test did not reproduce a consistent slowdown. Copies allocated 25,272 vs 25,296 B with the new frame metadata. The original 1.5 vs 1.9 µs T1 publication flag had unstable spreads. No general publication regression established.

Trace0/1/2 time every section step with ledger work on. TraceDry/Wet time 900 s of island steps. The T2 traced total went from 37.088 to 37.686 ms, p99 from 136.8 to 140.4 µs. Wet traced total went from 39.507 to 40.441 ms. Only 75 wet samples per trial make p99 the maximum. Those 851.9 vs 617.9 µs medians do not show a reliable tail gain. Use the raw per-trial tails. The main runs exclude the added step timer. Existing island stage clocks stay enabled throughout.

Wet advancement 149.08 → 151.71 ms includes momentum prediction 32.07 → 32.79, hydrostatic pressure 31.32 → 31.22, boundary 8.38 → 8.36, transport 28.77 → 30.89, surface 2.47 → 2.45, water 32.20 → 32.21 and audit 13.58 → 13.73. Transport varied in sign under pinned evaluation. Pressure includes the lid solve. Water includes evaporation. Reconstruction times are within transport, retry time overlaps stages, and factor setup is within initialization. Never sum independently computed component medians as an observed total.

## Storage and disabled capabilities

Logical bytes count array payload, permanent scratch capacity, factors, geometry, reported spatial directory plus payload and held numerical frames. Spatial coverage gaps are zero here. HeldSpatialUpperB sums separate editions without deducting sharing. Headers, runtime metadata, GC fragmentation, dictionary capacity and scratch peaks inside occupancy writers are outside logical storage. Managed allocation measures actual thread traffic separately. Peak working sets of the combined benchmark processes were 70.4–77.6 MB. No retained-heap or cache-miss profiling claim.

| Job | Frozen / direct retained B | Mask retained B | Frozen / mask allocation B |
|---|---:|---:|---:|
| T0M0 | 186,008 | 188,312 | 187,696 / 191,592 |
| T2M3 | 210,584 | 212,888 | 212,368 / 216,264 |
| Finer | 1,035,576 | 1,038,136 | 1,037,264 / 1,043,976 |
| Wet | 1,765,100 | 1,771,726 | 1,767,120 / 1,790,000 |
| Remote | 186,008 | 237,464 | 187,696 / 1,056,624 |

T0M0 uses 25,600 state, 55,296 scratch, 256 mesh, 79,768 factor and 25,088 history bytes. B avoids the factor. T1/T2 add four scratch doubles per cell (24,576 B here). Holding twelve section frames consumes 301,056 B instead of 25,088. History includes 128 reads at each of twelve publication times, so reader count also changes. Demand isolates reads at one publication. The atmospheric island uses 442,368 state, 450,560 scratch, 102,388 mesh, 270,072 factor and 499,712 history bytes. Minimal dry removes 172,032 B of wet state, retains the same frame layout and measured 95.025 ms vs 98.009 direct dry. No wet simulation was removed from a wet run.

## Reusable scalar work

No atmospheric baseline for these independent fields. This compares four T0 implementations within the standalone assembly. One 64² closed vortex, 160 prescribed updates and one reversal with revalidation. All paths use the same supplied fractions and independent scratch. Complete elapsed ms include copies, initial preparation if applicable, reversal and invalidation.

| Scalars | Independent | Shared scan | Prepared by field | Prepared grouped |
|---:|---:|---:|---:|---:|
| 1 | 2.022 | 2.868 | 3.129 | 3.030 |
| 2 | 4.014 | 4.929 | 5.252 | 5.057 |
| 4 | 8.061 | 9.400 | 10.386 | 9.456 |
| 8 | 15.983 | 18.837 | 20.699 | 19.387 |

**Keep independent scans as the control and default.** Every alternative exceeded +5% in all four worker medians. Complete repetitions had unstable spreads, so do not promote precise penalty ratios. The one-field prepared advancement alone had a stable +30.0% penalty (+29.9% pinned). The extra list stores 8,064 nonzero faces, 129,024 B. It skips effectively no interior work. At eight fields state is 327,680 B plus 262,144 B scratch. Preparation and re-preparation are tens of microseconds. Even excluding both, grouped eight-field advancement was 18.6% slower in ordinary medians. A shared scan without the list also lost. Field switching and extra indexed loads are plausible costs. Hardware counters were not collected. No observed break-even or basis for extrapolation to sparse motion. This issue is independent of Next.

## Reading the evidence

* [Workers one](evidence/ed.1b.3a/timing/w1.csv), [two](evidence/ed.1b.3a/timing/w2.csv), [three](evidence/ed.1b.3a/timing/w3.csv) and [pinned](evidence/ed.1b.3a/timing/w4.csv) cover 117 configurations each. Release .NET 11.0.1 on one Windows Ryzen 7 7800X3D, workstation Interactive GC, 2 GiB cap. Worker four disables tiering, PGO and ReadyToRun, with no affinity guarantee. Rotated job and lane order, first encounter −1, warm-up 0, measured 1–3. Same process per worker. First encounters share JIT and cache state. The first timed operations cost 112.23, 54.79, 128.50 and 49.97 ms on different workloads. Wet frozen first encounters ranged from 152.90 to 229.61 ms in ordinary workers. No matched process startup ranking.
* The 87 metrics include all time, storage, numerical and work counters. 2,340 raw rows, 1,404 measured. No measured allocation in advancement, reads or cache hits. Three first uses of cached map equality each recorded 136 B outside the main operation. Measured complete intervals saw 58 collections counted at each generation and 26.202 ms total pause change. Maximum interval increase was 0.794 ms. This is not a per-event pause trace. Process CPU measured separately at coarse OS resolution, with runtime threads. Measured row sums of elapsed / CPU seconds were 10.31 / 10.39, 10.37 / 10.48, 10.26 / 10.33, 11.67 / 11.70. These include alternatives and instrumentation. [External activity](evidence/ed.1b.3a/timing/activity.csv) observed 0.10–0.17 core equivalents among surviving other processes. Short-lived or inaccessible activity can be missed.
* Delta is the difference between ordinary medians. Worker percentages compare the same worker's medians. Flags apply to time only. Over 5% and over 2 ns in every ordinary worker plus pinned triggers investigation. A spread above 1.15 across ordinary medians or 1.25 within a worker flags instability. Treat contradictory or unstable results as inconclusive. Zero means either an actual zero or an inactive counter. No ratio to a zero denominator. Only trace cases carry step percentiles. Section pressure residual and work ledgers need tracing. Island pressure time includes solve, section SolveMs measures its own solve. Solves for C count predicted attempts in these runs with no diffusion-only rejects. CellStepNs includes all enabled quantities. HourMs normalizes advancement alone. Complete cost per simulated hour is TotalMs × 3600 / Seconds for that lifecycle. Passive uses dimensionless intervals.
