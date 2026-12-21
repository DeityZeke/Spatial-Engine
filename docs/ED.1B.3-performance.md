# ED.1B.3 · Cost of reducing thermal transport error

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

[Findings](ED.1B.3.md) · [Reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Transport/README.md) · [Worker medians](evidence/ed.1b.3/timing/medians.csv) · [Activity](evidence/ed.1b.3/timing/activity.csv)

**T2 M3 took 60.76 ms per simulated hour on the 768-cell section.** That is an additional 15.49 ms/h or 34% over the current donor. It adds 24,576 B of scratch and incurred no recurring step allocation. At the same mixing and pitch T1 took 55.14 ms/h. Neither replaces the cheap historical control universally.

## Measurement boundary

Windows x64, Ryzen 7 7800X3D, .NET 11.0.1, Release, workstation Interactive, 2 GiB cap and 10 MHz clock. Three separate ordinary processes plus one with tiered compilation, PGO and ReadyToRun disabled. Rotated initial order and reversed repetitions. First exposure (0) and warm pass (−1) excluded, three measured two-hour repetitions per worker. Raw [one](evidence/ed.1b.3/timing/worker1.csv), [two](evidence/ed.1b.3/timing/worker2.csv), [three](evidence/ed.1b.3/timing/worker3.csv), [pinned](evidence/ed.1b.3/timing/worker4.csv). Each process took 12.73–15.10 s, 53.38 s total. Observed other work used about 0.30–0.54 cores. No competing benchmark was identified. CPU deltas have coarse process-clock granularity. No frame or hardware guarantee follows.

Each row below uses the median of the three ordinary per-worker medians independently for each statistic. Pinned values stay separate. Initialization includes pressure setup and is excluded from advancement. Wall time includes step timing, safety checks and any requested observations. Mean and ns per active cell-step divide this total by accepted steps and active work. Step percentiles use individual calls. Max column shows the median of run maxima, with actual worst calls given below. Historical runs use the independently compiled Mixing implementation and the same M3 pulse. The comparison wrapper for reading historical results is outside timed advancement.

| C pulse | ms/h workers 1, 2, 3 | pinned | init / factor µs | mean µs | ns/cell-step | p50 / p95 / p99 / max µs |
|---|---|---:|---:|---:|---:|---:|
| Historical M3 | 45.08, 44.36, 45.16 | 54.45 | 115.8 / 83.3 | 75.14 | 97.84 | 73.7 / 79.1 / 90.5 / 138 |
| Current T0 M3 | 45.27, 44.89, 45.56 | 55.05 | 116.0 / 81.9 | 75.45 | 98.24 | 74.4 / 80.1 / 94.8 / 126.5 |
| T0 M0 | 27.87, 27.58, 27.79 | 34.73 | 114.8 / 81.1 | 46.32 | 60.31 | 45.5 / 50.0 / 56.9 / 81.9 |
| T0 M1 | 33.87, 33.91, 34.03 | 41.15 | 110.2 / 82.7 | 56.51 | 73.58 | 55.1 / 62.2 / 80.8 / 112.1 |
| T1 M3 | 54.78, 55.38, 55.14 | 65.07 | 119.7 / 81.9 | 91.90 | 119.66 | 90.3 / 97.5 / 127.2 / 158.6 |
| T2 M3 | 61.53, 60.76, 58.62 | 73.31 | 121.8 / 82.6 | 101.27 | 131.86 | 97.9 / 105.5 / 133.2 / 157.1 |

Worst individual ordinary measured calls were 214.5, 207.6, 501.0 and 232.5 µs for historical, T0, T1 and T2 M3. Each trajectory took 1200 accepted steps and zero retries. K=100 M3 on this pitch took 45.29 ms/h for T0. Maximum explicit weight at this pitch was 0.0619. At the finest paired pitch K=100 and 6 s would require a shorter step (weight 0.990 > 0.85). That combination was outside the sweep.

First exposure includes process and ordering effects. Historical 120.90–129.63 ms/h and T2 58.40–91.72 ms/h across ordinary workers. The latter shares most of its code with earlier jobs. Do not rank isolated cold starts from those exposures. Median CPU over two hours was 78.1 / 93.8 / 109.4 / 125 ms for historical / donor / T1 / T2 M3. Elapsed and CPU are separate measurements.

## Traced work

[Separate numerical ledgers](evidence/ed.1b.3/ledgers.jsonl) include tracing and physical accounting. Representative 12,288-cell O3 M3 total stage time in ms over 7200 s. Transport includes proposal and application. Application includes building the limiting ratios. Pressure correction includes independent residual checks. Observation and output outside Step are excluded.

| T | momentum predict | viscous | solve | correct | boundary | transport | of which proposal / limit | thermal mix | surface | audit |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 0 | 302.2 | 452.5 | 782.3 | 301.5 | 112.4 | 166.8 | 0 / 0 | 202.0 | 3.5 | 80.4 |
| 1 | 302.8 | 456.5 | 786.3 | 303.6 | 113.0 | 476.9 | 41.8 / 268.2 | 203.8 | 3.5 | 80.9 |
| 2 | 299.8 | 455.8 | 779.9 | 302.5 | 112.6 | 668.5 | 192.6 / 311.0 | 202.2 | 3.5 | 80.2 |

T2 processed 28,481,350 nonzero proposals, 36 reduced including four suppressed. T1 processed 14,426,368, 8460 reduced including 400 suppressed. This cost is paid to establish bounds even when very few fluxes change. Zero MC slopes do not enter the proposal count. No pressure retries were needed in the main runs. Rejected trial costs in stress tests should never be added again to inclusive prediction or solve time.

## Memory, access and extent

The historical arrays use 13 doubles per cell (four state, nine work), two doubles plus an integer per column and a band factor of 8(N−1)(Z+1) bytes. The additional four correction arrays cost 32N B when enabled. Each scalar or face array costs 8N B. The observation-only origin calculation adds two more double arrays outside the numerical logical total. A held publication copies four fields and one surface vector. Logical bytes omit headers, solver object scalars, managed spare capacity and viewer state. Historical/current T0 allocated 162,384 / 162,424 B at initialization, enabled methods 187,096 B. No GC collections or pause deltas were recorded inside timed windows. Peak sampled process working set reached 68,993,024 B. Short runs cannot establish sustained GC behavior.

| T2 M3 | Cells | ms/h | logical B | interpretation |
|---|---:|---:|---:|---|
| Base | 768 | 60.76 | 185496 | 24 km, 1800 m lid |
| Declared double | 768 | 59.81 | 185496 | identical active section |
| ±2³² m | 768 | 60.38 / 60.32 | 185496 | translated local arithmetic |
| Double active width | 1536 | 120.52 | 371096 | more columns |
| Half x pitch | 1536 | 120.55 | 371096 | more columns |
| Double height | 1536 | 135.66 | 517176 | deeper factor |
| Half z pitch | 1536 | 132.22 | 517176 | deeper factor |

Extent and translation controls matched state exactly and stayed within timing gates. Pitch and depth alter physical work. The 3072-cell O2 T2 logical total was 1,034,552 B including 614,200 B of factor. At O3 it reached 6,492,792 B including 4,816,504 B of factor. This increasingly dominant ownership is specific to the current band solver.

Four retained snapshots occupied 100,352 B payload. Publishing 24 with 128 probes each took 51.1 µs publishing and 17.9 µs reading in total, allocating 606,528 B over two simulated hours. Tracing plus width observations took 77.42 ms/h, including 291.5 µs width reads per two hours. Recording 24 compressed field sets without the extra marker took 64.20 ms/h, including 6.40 ms encoding over two hours and about 528 kB retained string payload. Small differences under noise do not demonstrate that taking snapshots accelerates simulation.

At 1×, 60× and 360× the ordinary T2 median implies about 0.017, 1.01 and 6.08 ms advancement per real second averaged over a long run. Steps can be bursty. These estimates cover only the measured two-dimensional section. They exclude gameplay, presentation and unmeasured three-dimensional solver costs.
