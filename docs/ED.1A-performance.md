# ED.1A · What makes the wet island slower?

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

**The main cost is phase adjustment.** On the original grid an established dry hour of the moist simulation took 143 ms and a wet hour took 351 ms. Moisture work alone increased by 203 ms. Deep simulations also pay for smaller accepted steps and repeated pressure work. See the [fidelity findings](ED.1A.md), [plan](ED.1A-plan.md) and [reproduction instructions](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.IslandFidelity/README.md).

## Continuous advancement

One scalar CPU trajectory per process. On the [7800X3D](evidence/ed.1a/machine.json), Windows x64, SDK 11.0.101, .NET 11.0.1 Release, workstation GC, interactive latency, 2 GiB process managed heap limit, ordinary runtime defaults otherwise. No forced collections. The [fresh ED.0 control](evidence/ed.1a/baseline.csv) cost about 4.56, 7.09 and 8.69 s for days 1–3 versus 4.34, 6.97 and 8.34 historically. Both have the same increasing trend. The fresh wet day suggested about 261 s for 30 wet days at A, well inside 900 s. The deeper C was limited to seven days. Historical timings are context, not paired performance trials.

[Instrumented A](evidence/ed.1a/A.csv) includes per-step audit, face and phase accounting. Times below are seconds of solver wall. Counts are millions of cell events. Each day had 7,200 steps, 7,200 substitutions, 43.193 million adjustment calls. Cloud presence is before adjustment. Saturated counts the positive residual liquid population after adjustment, before fallout. A completely liquid-free cell at exact saturation can escape this proxy.

| Day | Wall | Moisture | Pressure | Cloud present | Saturated | Condense | Re-evaporate | Fall | Bisection iterations |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 4.754 | 1.721 | .762 | 1.589 | 1.261 | .523 | 1.066 | .341 | 37.826 |
| 2 | 7.325 | 4.340 | .765 | 6.689 | 5.372 | 2.260 | 4.429 | 1.110 | 161.162 |
| 3 | 8.992 | 5.828 | .800 | 10.333 | 7.560 | 6.377 | 3.956 | 1.395 | 226.789 |
| 30 | 8.846 | 5.659 | .792 | 10.040 | 7.469 | 7.434 | 2.606 | 7.419 | 224.066 |

Moisture accounts for 4.107 of the extra 4.238 seconds from day 1 to 3. Day 30 has over five times as many fallout events as day 3 at a slightly smaller total cost. Adjustment first evaluates liquid saturation, exits early for subsaturated clear cells or complete re-evaporation, and only then pays 30 bisections. Wet hours sustain many more such solves. There is no continued doubling of daily cost with elapsed time.

| Case | Hours | Open / allocated cells | First 72 h steps / solves | Solver seconds at 72 h | Full instrumented solver s | Process wall s |
|---|---:|---:|---:|---:|---:|---:|
| A | 720 | 5999 / 6144 | 21600 / 21600 | 21.07 | 260.17 | 261.00 |
| B | 72 | 11998 / 12288 | 21600 / 21600 | 35.67 | 35.67 | 35.83 |
| C | 168 | 12143 / 12288 | 22089 / 23060 | 36.16 | 92.29 | 92.59 |
| D | 72 | 24286 / 24576 | 26391 / 37485 | 95.82 | 95.82 | 96.01 |
| E | 12 complete | 20335 / 20480 | stopped | — | 7.79 | 8.72 including failure |

A averaged 8.67 s/day or 9,963 simulated seconds per wall second. Binary recording alone took 0.550 s over A. Process wall also includes startup, checks, writing logs and shutdown. Across cases, 2.70 GB of temporary hourly restart evidence was used for analysis, independent of resident state. Only selected spatial frames go into the 42.0 MiB offline replay. Packaging, browser decoding and rendering run separately from the solver.

## Matched windows

[Worker one](evidence/ed.1a/worker1.csv), [two](evidence/ed.1a/worker2.csv) and [three](evidence/ed.1a/worker3.csv) validated every restart to the next hour before timing, warmed twice and ran in different orders. End fingerprints were checked again. Load, construction, sorting and hashing are outside hot wall. Timers for major phases and the audit stay on. Normal windows disable transfer traces, per-cell timers and publication. The label coast means A at hour 5. All observations below are summaries of individual workers, with no pooled step samples. CPU is process time in coarse 15.625 ms increments. Maximum is the largest of the three observed maxima, other step statistics are medians across workers.

| Window | Steps / solves | Wall ms in worker order | Median CPU ms | Mean step ms | p50 / p95 / p99 ms | Max ms | Equivalent s/day | Speed × |
|---|---:|---|---:|---:|---|---:|---:|---:|
| A 0–1 | 300 / 300 | 146.6, 145.7, 147.0 | 141 | .489 | .486 / .511 / .541 | .650 | 3.52 | 24563 |
| A 5–6 | 300 / 300 | 143.2, 142.3, 144.2 | 141 | .477 | .476 / .489 / .509 | .725 | 3.44 | 25134 |
| A 11–12 | 300 / 300 | 161.8, 156.0, 156.4 | 156 | .521 | .520 / .547 / .557 | .901 | 3.75 | 23021 |
| A 59–60 | 300 / 300 | 371.5, 350.7, 349.9 | 344 | 1.169 | 1.164 / 1.195 / 1.240 | 2.772 | 8.42 | 10266 |
| A 719–720 | 300 / 300 | 336.9, 333.7, 334.4 | 344 | 1.115 | 1.109 / 1.142 / 1.273 | 1.584 | 8.03 | 10765 |
| B 59–60 | 300 / 300 | 574.0, 570.1, 571.7 | 578 | 1.906 | 1.902 / 1.950 / 1.994 | 3.335 | 13.72 | 6297 |
| C 59–60 | 386 / 557 | 774.0, 769.4, 773.4 | 766 | 2.004 | 1.834 / 2.274 / 2.304 | 3.032 | 18.56 | 4655 |
| D 59–60 | 545 / 1085 | 2369.6, 2375.9, 2370.0 | 2375 | 4.349 | 4.352 / 5.365 / 5.398 | 5.739 | 56.88 | 1519 |

These day rates extrapolate one hour. Actual daily totals are in [daily.csv](evidence/ed.1a/daily.csv). Wet versus established A and the successive A, B, C, D wet wall differences pass the frozen 5% direction and 15% worker spread checks. Small late versus wet differences, observer deltas, initialization and unstable tails are descriptive. Worker 1 shows a higher wet tail. The [activity log](evidence/ed.1a/activity.csv) samples other surviving processes' CPU deltas between endpoints, 0.32–0.38 other logical cores across formal workers, no proof of uninterrupted scheduling. Worker Hours means ordinal there. The log totals 954 s including failures, corrected damping replay and workers. Separate fresh baseline, controls and verification leave substantial margin under the 3600 s cap. No attempt to benchmark competing architecture work.

### Where the time goes

Median milliseconds in A 5–6 → 59–60, rounded independently. Thermal 2.43 → 2.42, momentum 29.54 → 31.19, pressure 30.81 → 30.91, vertical continuity 8.18 → 8.30, transport 26.86 → 29.87, water 31.84 → 234.65, audit 13.54 → 13.67. Pressure includes substitution 9.95 → 10.35, leaving about 21 ms for assembly, correction and pressure publication into state. Water includes slab evaporation 5.93 → 5.95. Do not add nested values again. C and D incur repeated prediction, solve and continuity before an accepted donor-safe transport.

Intrusive detail runs raised total medians to 227.0 and 435.7 ms. Adjustment alone measured 68.26 → 266.58 ms for 1,799,700 calls each, about 38 → 148 ns/call including timer effects. Wet work comprised 308,708 positive adjustments (195.9 ms), 233,116 negative (23.0 ms), 9,706,050 bisection iterations and 125,028 fallout conversions (3.49 ms). About 635 ns per positive event vs 99 ns per negative. Saturation evaluations are inside adjustment and evaporation. Untraced water per open cell-step was 17.7 → 130.4 ns including slab costs. Zero detail counters in plain worker rows mean uninstrumented. Equal step counts, stable pressure time and reproduction after warmup with zero hot allocation and zero collections in ordinary windows argue against timing drift, flow cost or GC as the main A explanation.

## Ownership and delivery

Logical array payload in bytes. Mesh includes the pressure factor. Solver sum includes it once. No CLR headers, code, observer, evidence or temporary construction objects in that sum.

| Case | State | Scratch | Mesh | Solver sum | Allocated at construction | One copied frame |
|---|---:|---:|---:|---:|---:|---:|
| A | 442368 | 450560 | 372460 | 1265388 | 1267280 | 499712 |
| B | 835584 | 892928 | 466656 | 2195168 | 2197048 | 942080 |
| C | 835584 | 892928 | 469228 | 2197740 | 2199632 | 942080 |
| D | 1622016 | 1777664 | 660192 | 4059872 | 4061752 | 1826816 |

A wet initialization median 0.684 ms includes 0.338 ms for factor setup. Optional interval trace arrays add 40 bytes per column and 64 per allocated atmospheric cell. Largest sampled process working set across workers including warmups was 78.79 MB, managed heap 43.53 MB. Endpoint samples cannot bound transient peaks.

History at hour 59 published 30 frames, retained four (1,998,848 B), performed 3,840 probes and allocated 14,995,200 B on the simulation thread. Median publication 5.84 ms total, sampling 5.28 ms total, inclusive wall 362.1 ms. Worker 2 saw four collections in each generation and 0.522 ms aggregate pause, others zero collections in that window. Small process pause deltas also occur near measurement boundaries. See [settings](evidence/ed.1a/benchmark.txt). No per-event pause or host-game latency claim.

### Illustrative wall milliseconds per real second

Calculated from wet median wall × game speed / 3600, no observers or rendering. CPU has similar order on one thread.

| Case | 1× | 10× | 30× | 60× |
|---|---:|---:|---:|---:|
| A | .097 | .974 | 2.922 | 5.845 |
| B | .159 | 1.588 | 4.764 | 9.529 |
| C | .215 | 2.148 | 6.445 | 12.890 |
| D | .658 | 6.583 | 19.750 | 39.500 |

One coarse region looks affordable for research on this machine. Even A at 60× normally performs five discrete updates per second. D can consume over 5 ms on a single update, and a catch-up burst could consume much of a frame. No measured multi-region, streaming, slower-device or Godot budget follows.

[The original factor](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Lid.cs) removes one gauge column and stores N+1 doubles per remaining column. Each run asserts 8(N²−1)(N+1) bytes, 270,072 at 32 and 902,776 at 48. Calculated factor alone at 64, 128, 256, 512, 1024 is 2.03, 16.12, 128.50, 1026.00, 8199.99 MiB. Revisit an iterative or hierarchical solve before dense regional growth, particularly by 256 or multiple resident factors. EF.2D's room-scale hierarchy is precedent for matched residual and setup comparisons. Its operator, forcing and boundaries differ. No alternative pressure or storage implementation here.
