# EF.2A · How much pressure synchronization does a doorway need?

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

**Retain exact coupling for small connected regions.** A change to which values are copied saved 50.9% of the pressure payload with identical recorded fields. Cutting the number of refreshes by 73.2% passed the original 180 s replay at fixed interior work, then failed one rapid reopening. A single tightly coupled edit step removed that failure on this trace. The best reason to investigate less frequent coordination is reducing future scheduling dependencies. The measured local CPU opportunity is small.

[Interactive fields, errors and trade-offs](evidence/ef.2a/visual.html) · [Original criteria](EF.2A-plan.md) · [Edit diagnostic](EF.2A-edit-check.md) · [All primary comparisons](evidence/ef.2a/comparison.csv) · [Code and reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Coupling/README.md)

## A · What was being counted?

[EF.1](EF.1.md) advances two sealed, insulated 15 m³ rooms at 10 Hz, 960 air cells each. Warm A from 5–85 s, add ten tracer units during 20–30 s, open the 32-face aperture at 35 s, narrow to 16 faces at 55 s, close at 70 s and reopen at 100 s. Only geometry changes. The two historical [implementations](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Rooms/Resolved.cs) are linked unchanged. [Worked accounting](EF.2A-plan.md) covers disconnected, full, partial and whole-replay observations.

The pressure halo is a cached strip of neighboring values. There were **1,150 connected steps plus two refreshes per 32,501 connected red/black sweeps**. Thus 66,152 nonempty two-way calls, 132,304 directed strips, 1,971,168 face pairs and 3,942,336 double copies. That is 31,538,688 B of written payload and the corresponding scalar reads. Memory bus traffic was not measured. Adding normal, momentum, scalar and constant-shift information gives EF.1's 35,174,696 logical B. The 650 closed steps still called an empty helper 36,224 times. No cross-wall data moved.

Velocity prediction uses current face neighbors. The pressure right-hand side is its divergence. Warm-started red/black over-relaxation uses 1.65 and a maximum correction threshold of 2 × 10⁻⁸, capped at 400 sweeps. Within a color, rooms can work locally. The next color ordinarily reads the newly updated neighbors. At each completed sweep the mean normal-speed error supplies a constant pressure adjustment for B. The global stopping decision also requires a maximum reduction. Neither dependency is included as a halo call. Corrected west-owned normal velocity is sent to the receiving room. Each shared face computes paired energy and tracer increments once. Physical transfer still occurs every open step.

A single address space is optional for this stencil. Same-time boundary conditions, the pressure gauge relationship, convergence checks and the agreed transfer remain coupled. Equivalent ordering is needed for bitwise replay. Less frequent exchange changes the iteration, even with identical arithmetic inside each color.

### Cost attribution

The [hot-copy probe](evidence/ef.2a/default0/copies.csv) yields medians across three default process summaries of 31.9 ns for 16 pairs and 59.9 ns for 32. Weighting 9,106 partial and 57,046 full calls gives **about 3.7 ms per replay** in that isolated model. It repeatedly touches hot arrays and excludes coordination latency. The instrumented P1 refresh block took 7.06 ms including timer overhead, decisions and empty paths. Neither number is a measured network cost.

| P1 diagnostic block | Default median ms |
|---|---:|
| Geometry check and rebuild | .118 |
| Momentum halo, prediction and buoyancy | 65.8 |
| Tentative normal and divergence assembly | 5.43 |
| Interior pressure colors | 218.8 |
| Boundary initialization and refresh | 7.06 |
| Constant shift and sweep control | 17.38 |
| Velocity correction and agreed normal | 9.00 |
| Stability and fused heat/tracer face pass | 42.45 |
| Port transaction, sources and commit | 6.09 |

[Example profile](evidence/ef.2a/default1/profile.csv). Separate P1 diagnostic elapsed median 372.7 ms versus ordinary 368.9 ms, about 1% higher. Per-worker differences include noise and changes in tiering. No subtraction to infer precise self-time. Heat and tracer share a donor traversal, so each has a staged pair per open interior face and each opening gets one scalar transaction. Timing either scalar alone would change the loop. Most time went to interior relaxation. Uniform refresh intervals do little to remove that work.

## B and C · Fixed work, matched quality and retained information

Canonical medians across three fresh default .NET 11.0.1 Release processes on the Ryzen 7 7800X3D under Windows 10, workstation GC. Times are unpaced. The historical continuous control took 365.0 ms. Compare policy costs to experimental P1 as well as original P0. The table shows the median update, complete elapsed, total sweeps, peak divergence per second, first arrival errors in B and lower B, and net heat error relative to 43,594.42486236527 J. [Worker data and tails](evidence/ef.2a/comparison.csv). No pooling of step samples.

| Policy | Events | Saved | µs/update | ms total | Sweeps | Max div | Arrival Δ s | Heat Δ J | Ledger | Disposition |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---|---|
| P0 historical split | 66,152 | — | 208.5 | 373.7 | 50,288 | 4.14e−7 | 0 / 0 | 0 | Pass | Reference |
| P1 replica | 66,152 | 0% | 207.9 | 368.9 | 50,288 | 4.14e−7 | 0 / 0 | 0 | Pass | Exact |
| Thin | 65,005 | 1.7% | 204.5 | 360.0 | 50,288 | 4.14e−7 | 0 / 0 | 0 | Pass | Exact |
| F1 every full sweep | 33,651 | 49.1% | 207.3 | 369.5 | 50,288 | 7.53e−7 | 0 / 0 | −.0012 | Pass | Numerical on original |
| P2 | 17,727 | 73.2% | 200.0 | 356.8 | 50,288 | 2.49e−6 | 0 / 0 | +.0029 | Pass | Restricted |
| P4 | 9,754 | 85.3% | 199.1 | 351.5 | 50,288 | 1.76e−5 | 0 / 0 | +.029 | Pass | Reject |
| P8 | 5,678 | 91.4% | 197.7 | 350.1 | 50,288 | 5.33e−4 | 0 / 0 | +.079 | Pass | Reject |
| P16 | 3,633 | 94.5% | 194.3 | 351.9 | 50,288 | .0116 | 0 / 0 | +.151 | Pass | Reject |
| Q2 converged | 22,789 | 65.6% | 217.6 | 410.2 | 61,065 | 3.94e−7 | 0 / 0 | −.0031 | Pass | Numerical |
| Q8 converged | 15,960 | 75.9% | 456.1 | 714.5 | 136,267 | 3.94e−7 | 0 / 0 | −.0044 | Pass | Numerical, too expensive |
| PS = S1 | 1,150 | 98.3% | 196.6 | 343.6 | 50,288 | .00955 | −.1 / 0 | +7.97 | Pass | Reject |
| S2 | 575 | 99.1% | 192.2 | 337.8 | 50,288 | .00960 | −.1 / 0 | +13.1 | Pass | Reject |
| S4 | 288 | 99.6% | 196.8 | 345.5 | 50,288 | .0116 | −.1 / −.1 | +21.4 | Pass | Reject |
| S8 | 144 | 99.8% | 196.8 | 347.7 | 50,288 | .195 | −.1 / −.2 | +41.3 | Pass | Reject |

**Fixed work is an offline experiment.** The [driver](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Coupling/Network.cs) gives F1, P and S the exact reference's per-step sweep counts. Only an oracle can supply this schedule in advance. Q2 and Q8 stop independently at a fresh group boundary when the maximum correction throughout the group meets the original tolerance. The guard is unchanged. P1 reproduces the original after each color. F1 is the separate once-per-red-plus-black test.

* **Exact path.** Thin copies the changed color only and carries the prior final strip across steps where connectivity is unchanged. Initialize both directions at opening, narrowing and reopening. Apply the same pressure shift to the receiver and its cached copy. Relative to P0, 1,147 refreshes and 16,043,264 copied B disappear. This saves bandwidth but preserves every iterative color dependency. All 1,800 signatures match both historical controls.
* **Grouped path.** Every open step starts with a current two-way strip. Both partitions hold it through k full local sweeps, then expose both sides, compute the offset and update the caches together. F1/P include a final short group if necessary. No neighbor pressure reads between refreshes. Reductions at convergence still matter. P2's largest directional volume-rate error was 5.62e−8 m³/s, mean/contrast error 2.36e−6 K and room mass error 8.67e−7. Its measured 3.3% median elapsed gain over P1 varied by worker, including a slowdown in one run. P2 misses the original peak pressure quality despite passing the general numerical screen.
* **Across steps.** S refreshes before the solve on its clock and immediately at structural edits, never at the end. It uses the west owner's cached neighbor pressure to correct normal velocity. Subtract the resulting mean normal speed over the aperture before sending that one agreed velocity. This explicit zero-volume constraint replaces repeated room pressure shifts. It cannot enforce local continuity inside both rooms. No material correction, hidden current-pressure read or final pressure refresh. S8 retained the strip for up to seven intervening steps and 738 half-sweeps. Sealed faces are invalidated immediately. In the ordinary trace all open policies include three structural initializations. Their counts already include these events.

### Storage and matching pressure quality

| Case | Pressure copies MB | Offset edge adjustments | Interior ms profiled | Mean absolute divergence /s | Max pressure residual /s | Pinned total ms |
|---|---:|---:|---:|---:|---:|---:|
| P1 | 31.539 | 32,501 | 218.8 | 8.24e−8 | 4.14e−7 | 380.5 |
| Thin | 15.495 | 32,501 | 222.4 | 8.24e−8 | 4.14e−7 | 364.3 |
| P2 | 8.449 | 16,577 | 225.0 | 1.30e−7 | 2.49e−6 | 364.6 |
| Q2 | 10.921 | 21,639 | 266.8 | 5.00e−8 | 3.94e−7 | 418.7 |
| S1 | .550 | 0 | 224.6 | 6.16e−6 | .267 | 349.1 |
| S8 | .069 | 0 | 220.9 | .00133 | .726 | 359.3 |

Existing padded pressure slots hold the two strips (512 B live at full width). No added retained pressure array. Primary tracked experimental payload 445,984 B versus EF.1's 445,824 B. Managed constructor 448,144 versus 447,528 B. Timed steps allocated zero managed bytes. Fixed tests additionally use a common 1,800-int work trace outside simulation state. P1 update p95 247.4 µs, P2 239.6, Q2 278.2 and Q8 604.4. A pinned process with tiering and PGO off confirms the high Q8 cost (727.6 ms). Default P1/P2 paired times were 381.2/356.8, 363.2/371.4 and 368.9/354.4 ms. [Process CPU and wall times](evidence/ef.2a/default0/cost.csv) are separate. No measured parallel speedup.

Q2 used 21.4% more sweeps than P2, Q8 171% more than P8. Q2 is the useful autonomy comparison because it derives its own stopping condition. Q8 saves another 6,829 exchanges versus Q2 but breaches the 25% cost screen. P2's cheaper schedule cannot be counted as independent scheduling.

[Diagnostics](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Coupling/Audit.cs) compare gradients in Pa/m, independent of pressure gauge. They separately reconstruct divergence using current neighbor pressure after the update. The latter equals the discrete Poisson residual expressed as a rate. For S, it exposes a larger defect than the corrected shared velocity alone. S8 peaked at .0509 m/s velocity error, 2.25 Pa/m gradient error and .0259 tracer units of room discrepancy. Its final mass error was just .00330 units and thermal error .095%. Near-correct endpoints concealed an unacceptable field. P2 peak errors were 2.36e−7 m/s and 2.08e−6 Pa/m.

**Conservation and fidelity are separate.** [All outcomes](evidence/ef.2a/outcomes.csv) include gross volumes, opposing energy and tracer, diffusive exchange, sources, corrections and errors. Canonical input 96,000 J and ten passive units, zero external sinks. The exact endpoints were 10.1820427393 m³ each way, 43,594.4248624 J net and 5.09162766077 units in B. Across all scenarios the maximum ledger errors were below 3.7e−10 J and 6.8e−14 units. Peak net volume rate was below 1.1e−16 m³/s. Rejected traces continued in diagnostic mode past 1e−5/s with the separate safety limits in the plan. No inventory clamping or renormalization.

## D · When does staleness hurt?

[Ten phases for every policy](evidence/ef.2a/by-phase.csv) · [Step trace](evidence/ef.2a/steps.csv). Times here are median sums of the ordinary per-step intervals, distinct from phase profiling. Gross forward volumes equal the return volumes within the ledger limits.

| Interval, s | P1 / P2 events | P2 elapsed ms | P2 forward m³ | P2 / P4 peak divergence in 10⁻⁶/s |
|---|---:|---:|---:|---:|
| Rest 0–5 | 0 / 0 | 3.7 | 0 | 0 / 0 |
| Isolated heating 5–20 | 0 / 0 | 30.3 | 0 | .38 / .38 |
| Internal circulation 20–35 | 0 / 0 | 30.0 | 0 | .38 / .38 |
| Opening 35–37 | 1,298 / 346 | 4.6 | .042 | 2.43 / 14.94 |
| Established 37–55 | 10,532 / 2,836 | 37.7 | 1.624 | 2.49 / 17.61 |
| Narrow 55–70 | 9,106 / 2,449 | 32.0 | .971 | 1.20 / 6.40 |
| Closure 70–72 | 0 / 0 | 4.4 | 0 | .36 / .36 |
| Isolated 72–100 | 0 / 0 | 51.6 | 0 | .39 / .39 |
| Reopening 100–102 | 1,690 / 441 | 5.6 | .134 | 2.30 / 12.89 |
| Decay 102–180 | 43,526 / 11,655 | 156 | 7.41 | 2.36 / 8.66 |

The 10-unit limit in the last column catches P4 during sustained full flow as well as opening and reopening. It first crossed at zero-based step 360. Partial closure reduced sensitivity on this trajectory. Width, history and forcing all changed, so this is not a universal aperture threshold. Flow responded in the first open and reopened steps. Closure stopped all transfer. Internal circulation carried smoke into lower B at 76.4 s with the door shut. P2's accumulated absolute directional volume error during decay was 1.45e−6 m³. Its error persisted inside the isolated rooms even with zero fresh exchanges. No spurious dominant reversal appeared in the main trace.

## E · Extra disturbances

[Separate scenario results](evidence/ef.2a/scenarios.csv) · [Rapid transition detail](evidence/ef.2a/rapid.csv). P2, P4 and Q2 were the three carry-forward candidates. Values below are peak divergence in 10⁻⁶/s. Pressure and transport march together at 10 Hz.

| Scenario | P1 | P2 | P4 | Q2 | Observation |
|---|---:|---:|---:|---:|---|
| Connected 1,800 W pulse, 15–35 s | .39 | 3.89 | 22.2 | .27 | All reached .001 m³/s at 18.1 s and B tracer threshold at 38.7 s |
| Rapid toggles, 35–37.8 s | .38 | **20.45** | **20.96** | .38 | All arrived at 42.4 / 63.3 s despite two pressure failures |
| Move heater to B at 35 s | .40 | 2.58 | 16.6 | .26 | Exactly one dominant upper-flow reversal at 69.6 s for each |
| Extended decay to 360 s | .41 | 2.49 | 17.6 | .39 | P2 maximum room mass error 1.93e−6, B still moving at .0126 m/s |
| Reverse room processing order | .41 | 2.49 | 17.6 | .39 | Same reference-relative maxima, endpoints and arrivals |

Order reversal holds physical source and authoritative face orientation fixed. Updates become visible after both partitions complete their local work. The experiment detects no processing-order preference. It cannot exclude a bias from choosing which side owns a stale normal in S.

**Supplementary result.** At 36.6 s the rapid trace reopened after five sealed steps. P2 immediately initialized both sides but then ran grouped updates. The first step breached the screen, falling back to 1.11e−6/s on the next step. The [separately registered check](EF.2A-edit-check.md) restored exact color synchronization for each accessible edit step only. Peak divergence fell to **2.89e−6/s** over the whole rapid trace. It used 7,303 events versus P2's 6,956 and P1's 26,024, at identical 22,638 sweeps. No additional iterations or pressure reset were necessary in that test. The edit rule has no independent holdout. P4's sustained failures caution against relaxing immediately on every topology.

## F and G · Small networks and world extent

Even one open door requires agreement before transport. The network screen repeats EF.1 rooms at the same pitch for 100 s with a localized heater and tracer in the first room. Doors are open from the start except in the closed control. The fork has one incoming full opening and two separate outgoing half-width openings at the center. Its local geometry and total area differ from the chain. Times are single secondary replays after diagnostics, outside the primary timing matrix.

| Layout | Whole / P1 / P2 / Q2 ms | P1 ms/room | P1 sweeps | P1 / P2 / Q2 edge events |
|---|---|---:|---:|---:|
| 2 chain | 210 / 218 / 208 / 253 | 109 | 28,698 | 58,396 / 15,627 / 19,891 |
| 4 chain | 453 / 473 / 457 / 534 | 118 | 29,412 | 179,472 / 47,949 / 62,004 |
| 8 chain | 960 / 994 / 922 / 1,107 | 124 | 29,412 | 418,768 / 111,881 / 144,676 |
| 4 fork | — / 470 / 441 / 536 | 117 | 29,400 | 179,400 / 47,970 / 61,761 |
| 8 isolated | 784 / 791 / 788 / — | 99 | 28,124 | 0 / 0 / — |
| 4 chain expanded | — / 476 / 441 / — | 119 | 29,412 | 179,472 / 47,949 / — |

The continuous chain uses one long array with identical internal cuts. Its selected field differences versus P1 were zero. On a tree every cut separates two sealed subvolumes, so each edge independently needs zero net volume. Compute pressure offsets along the tree and apply a constant per room at refresh. This **prefix dependency** is additional to nearest-neighbor stencil reads. The degree-three fork uses local blocks with no equivalent straight contiguous array. Cycles allow through-flow around a loop. Imposing zero flow across each cut would remove that mode. A loop needs a different coupled constraint and was excluded. No 16-room extension given the limited disturbance reach.

P1's eight-room traffic was 13.40 million pressure pairs or 214.4 MB, P2 3.58 million or 57.3 MB. The 418,768 events are sums across seven edges, not sequential global barriers. Sweeps barely changed beyond four rooms, but every sweep still processed all cells including the almost undisturbed far end. Even the isolated control computes all interiors with a common stopping decision. These timings cannot predict the cost of independently sleeping rooms.

| Distance from source, eight-room P2 | First motion ≥.001 m/s | First .1 tracer units | Peak component error m/s |
|---|---:|---:|---:|
| 0 | 5.4 s | 20.1 s | 2.91e−7 |
| 1 | 8.8 s | 40.1 s | 1.77e−7 |
| 2 | 38.3 s | 80.5 s | 1.18e−7 |
| 3 | 88.5 s | unreached | 1.66e−8 |
| 4–7 | unreached | unreached | ≤1.01e−9 |

[Per-room inventories and errors](evidence/ef.2a/distance.csv). No error amplification with distance was observed. This is weak evidence about long routes because the plume barely reached the third interface. At 100 s P2 mean rises in rooms 0–2 were 3.57, 1.62 and .115 K. An eight-room continuous solve with 2e−10 tolerance and 800 cap took 64,378 sweeps (peak 80), about 1.74 s and 4.09e−9/s peak divergence. Its peak component difference from the ordinary continuous control was 1.54e−7 m/s, comparable to P2's 2.91e−7. Small discrepancies therefore include ordinary solver tolerance. The historical 400 cap was never approached. Spatial discretization remains common to these paths.

The 4-room setup checks room positions against the 1,024 × 256 × 1,024 m base bounds or 1,000× each dimension. No world grid, traversal or empty-region index is added. Backing, events, copied bytes, sweeps, divergence and endpoint transfers matched exactly. Elapsed moved +.7% P1 and −3.6% P2. This isolates extent by construction, with a measured work check. It cannot determine discovery or publication scalability.

## Architectural decision

* **H1/H2/H6.** Retention works over some local iterations. Exact traffic savings concern the changed color and valid starting strip. The ordinary fixed-work numerical boundary lies between two and four sweeps. Every tested cross-step retention failed. No independent physical stepping recommendation follows from fixed-work schedules.
* **H3.** Reassess immediately on geometry changes. Local applied velocity divergence is available during transport but can be late. Aperture changes are cheap advance signals. Gross flow, pressure-gradient change, velocity change, reversal, external forcing and a maximum age could trigger earlier renewal. Measuring live pressure jumps on both sides is itself communication. A local residual can miss a stale neighbor. No predictor was trained or validated.
* **H4.** Q2 saves real coordination rounds with independent convergence, at 11.2% more elapsed versus P1. Keep P1 or exact Thin for small regions. No case for a scheduler from the copy time alone. Permit a temporary common pressure calculation with independent thermal and tracer storage if later tests show strong coupling and lower complete cost. Bound component size, path length and transition work before allowing transitive aggregation.
* **H5.** More links increased traffic. Degree, path length, component size and active reach were not independently isolated. Consider coarse reference pressure plus vertical and optional horizontal gradients, aperture corrections and local residuals. Keep multiple elevations because gross opposing branches carry distinct donors. [Dolean, Jolivet and Nataf on coarse spaces](https://epubs.siam.org/doi/abs/10.1137/1.9781611974065.ch4) motivate comparing a coarse correction when local iteration requirements grow. Their Schwarz results are not a prediction for this particular iteration. Compartment exposure failures do not settle their value as pressure approximations.
* **Conservative ownership.** A future transfer needs an edge and geometry generation, time interval, subface direction, authoritative volume, donor state revision, bounded energy and mass amounts, endpoint application sequence and pending balance until both commit. Never silently drop an outstanding debit on closure. Coordination of inventory alone cannot satisfy pressure continuity. Keep fluid integration, constraint synchronization, scalar exchange and publication clocks conceptually separate.

**Smallest next experiment for authorization.** Compare Q2 and exact coupling on one held-out sequence of fast edits with an active reversed source. Test one exact edit step followed by Q2, holding global convergence, transfer and timestep fixed. Charge halo rounds, prefix work and reductions. Require convergence without reference-supplied budgets. Only if broader scheduling freedom becomes credible should independent stepping be attempted. No EF.2B or production changes here.

## Validation

Started clean at 595743e. Accounting and plan 230d686, supplementary pilot finding bb9e5fa, executable 7bc0285, raw workers, verification and dashboard 4314c9b. [Reproduction and column definitions](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Coupling/README.md). Historical EF.0 and EF.1 diagnostics passed, including 78,775 EF.1 assertions. EF.2A verified each historical sweep, all exact endpoint signatures, per-step exact replicas, phase sums, ordering and extent controls. Ordinary eng/Verify.ps1 passed 176/176 groups plus Next and public integration. SpatialLab.slnx Release built cleanly. Dashboard inspected locally in Edge. Compact remains installed and Next remains the ordinary migration candidate.
