# ED.0 · Regional cost and storage

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

[Island results and reproduction](ED.0.md) · [Plan](ED.0-plan.md) · [Runs](evidence/ed.0/runs.csv) · [Worker 1](evidence/ed.0/worker1.csv) · [Worker 2](evidence/ed.0/worker2.csv) · [Worker 3](evidence/ed.0/worker3.csv) · [Timing source](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Costs.cs)

**Measured 72 h in 19.649 s of solver wall time and 20.114 s with recording.** Logical solver storage was 1.207 MiB. This dense regional experiment fits its cost targets on one Ryzen 7 7800X3D, Windows, .NET 11.0.1, SDK 11.0.101, Release. The main uncertainty for a game is the cost of the fidelity actually required.

## Measured duration versus extrapolation

One full island tape. The solver includes per-step auditing and internal timers. The recorder also pays for sampling, archiving and output. Startup, rehearsal and warmed workers below are separate runs. Process CPU is available for workers only. Wall acceleration is simulated seconds divided by elapsed seconds.

| Workload | Wall µs per simulated second | ms per simulated minute | Wall s per day | Acceleration | ms per 12 s step | ns per active cell-step |
|---|---:|---:|---:|---:|---:|---:|
| First-hour Base median, day extrapolated | 41.10 | 2.466 | 3.551 | 24,333× | 0.493 | 82.2 |
| 48² horizontal first hour, extrapolated | 99.46 | 5.968 | 8.593 | 10,054× | 1.194 | 88.4 |
| Nine layers first hour, extrapolated | 61.62 | 3.697 | 5.324 | 16,229× | 0.739 | 82.2 |
| 72 h solver, measured average | 75.81 | 4.548 | 6.550 | 13,192× | 0.910 | 151.6 |
| 72 h with recording, measured average | 77.60 | 4.656 | 6.705 | 12,887× | 0.931 | 155.2 |

Day 1, 2 and 3 solver wall times were **4.338, 6.971 and 8.339 s**. Each used 7,200 steps. Rising cost coincides with cloud growth. Phase adjustment can invoke 30 bisections in wet cells. The warmed matrix samples only the first hour from calm and cannot attribute the late cost to any one function. Budgeting all days from that hour would miss almost half the observed total. Record wet-phase work counts and late-day profiles before choosing an optimization.

### Illustrative game budgets

| Simulated seconds per real second | First-hour process CPU ms per real second | 72 h average solver wall ms per real second | Third-day solver wall ms per real second |
|---:|---:|---:|---:|
| 1 | 0.048 | 0.076 | 0.097 |
| 10 | 0.477 | 0.758 | 0.965 |
| 30 | 1.432 | 2.274 | 2.896 |
| 60 | 2.865 | 4.548 | 5.791 |

These are average projections using 171.875 ms process CPU per 3,600 simulated seconds and the longer measured wall times. At 60× the solver runs five 12 s steps per real second. A single update can cost far more than an average per display frame. There was no host, rendering, scheduling, streaming, save, concurrent load or frame deadline measurement.

## Independent timing processes

Three sequential fresh launches. Each ran startup (600 simulated seconds with ten publications), a one-hour rehearsal with four retained views, and eight separately initialized one-hour tapes from 06:00. Worker 2 reversed the eight. One thread advances the model. No forced collections. Wall from Stopwatch, CPU from process TotalProcessorTime including runtime threads with coarse quantization. Initialization ends before the elapsed timer. Whole-loop times below include any requested publication and observation. Step percentiles are within each worker for the numerical step alone, then median across workers. No pooled samples. 300 steps per hour gives weak tail evidence.

| Case | Active | Init ms | Worker wall ms, 1 / 2 / 3 | Median ms | CPU ms | Step p50 / p99 µs |
|---|---:|---:|---|---:|---:|---:|
| Startup, 50 steps | 5,999 | 6.778 | 61.05 / 59.69 / 59.54 | 59.69 | 62.50 | 782 / 7401 |
| Rehearsal | 5,999 | 3.112 | 223.17 / 235.90 / 233.61 | 233.61 | 234.38 | 724 / 1020 |
| Base, 24 km, 32² × 6 | 5,999 | 0.823 | 147.94 / 146.80 / 170.73 | 147.94 | 171.88 | 486 / 597 |
| Extent, 36 km, 32² × 6 | 6,081 | 0.999 | 148.45 / 150.45 / 152.51 | 150.45 | 171.88 | 496 / 549 |
| Pitch, 36 km, 48² × 6 | 13,679 | 2.523 | 360.27 / 358.94 / 362.78 | 360.27 | 359.38 | 1184 / 1471 |
| Horizontal, 24 km, 48² × 6 | 13,505 | 2.738 | 357.51 / 358.06 / 358.57 | 358.06 | 359.38 | 1166 / 1544 |
| Vertical, 24 km, 32² × 9 | 8,998 | 1.104 | 221.83 / 234.25 / 219.63 | 221.83 | 218.75 | 726 / 1251 |
| Periodic, 6 frames | 5,999 | 1.574 | 160.53 / 148.15 / 159.55 | 159.55 | 156.25 | 490 / 545 |
| Frequent, 60 frames | 5,999 | 0.712 | 157.87 / 175.92 / 161.98 | 161.98 | 171.88 | 482 / 627 |
| History, 60 frames, last four held | 5,999 | 0.832 | 160.08 / 201.43 / 165.30 | 165.30 | 187.50 | 493 / 792 |

At fixed horizontal count, extending to 36 km changes pitch to 1,125 m, terrain sampling and the number of open cells. Cost rises 1.7% by median. Preserving 750 m pitch costs 2.44× with 2.28× the open cells. Refining at fixed extent to 500 m costs 2.42×. Adding half as many layers again costs 1.50×. These one-hour wet comparisons all use 12 s. Full-day fine dry coast uses 6 s. It measures a different workload. The three observations cases retain the Base physics.

### Work attribution

Exclusive median milliseconds per simulated hour. Individual medians need not add to the loop median. The audit checks bounds and ledgers. Boundary includes bottom-up W, lid closure and outgoing CFL. Geometry lists and factorization are initialization. Momentum includes the hydrostatic integral. Pressure includes right-hand side, solve, face correction, horizontal divergence and anomaly output. Transport includes committing velocities and four advected scalars. Thermal covers radiation and sensible exchange. Moisture covers surface evaporation, saturation adjustment and fallout.

| Tape | Thermal | Momentum | Pressure | Boundary | Transport | Moisture | Audit |
|---|---:|---:|---:|---:|---:|---:|---:|
| Base | 2.34 | 30.63 | 31.01 | 8.07 | 30.12 | 32.37 | 13.47 |
| Extent | 2.33 | 30.89 | 31.73 | 8.06 | 31.10 | 32.73 | 13.57 |
| Pitch | 5.27 | 72.86 | 83.55 | 17.75 | 77.38 | 73.58 | 31.02 |
| Horizontal | 5.20 | 72.27 | 82.47 | 17.28 | 77.12 | 72.51 | 30.36 |
| Vertical | 2.33 | 48.70 | 42.50 | 13.81 | 49.34 | 45.93 | 20.37 |

A single direct pressure solve per step, no iterative convergence count. For N × N columns it performs forward and backward substitution over N²−1 unknowns with half-bandwidth N, plus face assembly and correction. The 72 h case used one factorization and 21,600 solves. The band needs 8(N²−1)(N+1) bytes, O(N⁴) initial work and O(N³) recurring substitution work. Ordinary field passes scale with cells and open faces. Pressure consumed about 21% of Base versus 23% of Horizontal. An iterative or multilevel control makes sense at larger counts where band storage and solve work grow faster than the fixed-depth atmosphere. Verify pressure residual and total wall at equal fidelity.

## Memory and publication

Logical payload in bytes. Active and blocked cells occupy the same dense storage. State includes persisted and derived outputs, eight doubles per 3D slot and six per slab. Scratch has nine doubles per slot plus one per column. Mesh includes open indices, cover, floor, bottom and factor. Excludes object headers, setup temporaries, timing samples and recorder.

| Case | State | Scratch | Mesh | Total solver | One frame |
|---|---:|---:|---:|---:|---:|
| Base | 442,368 | 450,560 | 372,460 | 1,265,388 | 499,712 |
| Extent | 442,368 | 450,560 | 373,864 | 1,266,792 | 499,712 |
| Pitch | 995,328 | 1,013,760 | 1,137,516 | 3,146,604 | 1,124,352 |
| Horizontal | 995,328 | 1,013,760 | 1,134,608 | 3,143,696 | 1,124,352 |
| Vertical | 638,976 | 671,744 | 419,556 | 1,730,276 | 720,896 |

A Base frame copies nine doubles per layer and six per column plus two 32-bit maps. Four retain 1,998,848 B. Base initialization allocated 1,267,248 B on the current thread. All warmed unobserved loops reported zero current-thread allocation and zero collections. Base median end managed heap was 6,713,840 B and process working set 35,753,984 B. History reached median end heap 5,805,576 B and working set 41,537,536 B. The heap includes previous work and uncollected garbage. Different collection timing can make higher retention look smaller. These are snapshots, not peak process residency.

| Publication cadence | Calls to Sample | Publish ms | Sample ms | Loop allocations B | Gen 0 / 1 / 2 counts, median | Total pause ms, median |
|---|---:|---:|---:|---:|---:|---:|
| 600 s, retain one | 768 | 0.862 | 10.088 | 2,999,040 | 0 / 0 / 0 | 0 |
| 60 s, retain one | 7,680 | 10.852 | 0.205 | 29,990,400 | 7 / 7 / 7 | 0.755 |
| 60 s, retain four | 7,680 | 9.566 | 0.167 | 29,990,400 | 8 / 8 / 8 | 0.637 |

Each snapshot costs 499,840 allocated bytes. Tests issue 128 valid reads at 1,500 m and retain a checksum. **The first observed case after rehearsal has a roughly 10–11 ms sampling outlier in every process.** This lands on Periodic in workers 1 and 3 and History in worker 2. Worker 2 Periodic reports 0.023 ms. There is no isolated cause. The order effect precludes a clean marginal read or retention latency estimate. Frequent worker 2 step p99 reached 2.006 ms. GC pause is summed from GetTotalPauseDuration, with no event maxima. Do not sum generation counts as separate pauses.

If frequent observation becomes useful, compare requested-channel or regional copies against direct access and immutable frames. Require bounded retirement and unaltered historical answers. Reducing output demand will not remove active atmospheric work. Resolve upper-layer fidelity before considering finer active columns, coastal or source patches and conservative regional exchange.

## Recording cost

The 72 h series occupied 1.78 ms initialization, 19.649 s solving, 11.65 ms publishing 73 hourly frames and 451.65 ms remaining recorder work including CSV, diagnostic scans and compression. The complete 11-case series took 65.984 s. Final HTML packing of all runs took 0.113 s separately. The 38,291,191-byte local file embeds metadata and compressed integer frames, decoded by scenario. Browser memory and playback cost are outside the solver numbers. [Offline checks and lane logs](evidence/ed.0/verification.txt) cover recorded data and the local controls. The [supplement](evidence/ed.0/supplement.txt) also checks the rounded deposition mean against the direct ledger. No feasibility limit was reached.
