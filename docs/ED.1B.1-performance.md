# ED.1B.1 · Cost of independently advancing vertical momentum

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

[Results](ED.1B.1.md) · [Frozen limits](ED.1B.1-plan.md) · [Reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.VerticalMomentum/README.md) · [All comparisons](evidence/ed.1b.1/timing/cost.csv) · [Per-process medians](evidence/ed.1b.1/timing/medians.csv)

In the default pulse, the projected section C added **9.40 ms per simulated hour (+51%)** over hydrostatic section B. Halving both pitches raised that premium to **62.70 ms/h (+85%)**. The extra pressure factor alone occupies almost as much space as B at default resolution. These results describe two scalar dry sections. Neither the original 3D coast nor a game update is priced by these ratios.

## Timing boundary

Windows x64, Ryzen 7 7800X3D, SDK 11.0.101, .NET 11.0.1 Release, workstation GC, Interactive, 10 MHz clock, 2 GiB managed limit. [Timing harness](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.VerticalMomentum/Timing.cs) at 517d6ec. The later gross heat correction changes traced accounting and expands diagnostic fields. Ordinary loops have tracing disabled. Timings belong to the earlier revision. State replay confirmed the correction did not change advancement.

[Worker 1](evidence/ed.1b.1/timing/worker1.csv), [2](evidence/ed.1b.1/timing/worker2.csv) and [3](evidence/ed.1b.1/timing/worker3.csv) used runtime defaults for tiering, PGO and ReadyToRun. [Worker 4](evidence/ed.1b.1/timing/worker4.csv) disabled all three as a diagnostic. No processor affinity. Sequential processes, normal, reversed, rotated seven positions and rotated reversed. Each ran 24 cases once for first use, once for warmup and three times with fresh state and alternating order. Results below take each worker's median then the median of the three ordinary workers by metric. Ratios in cost.csv use paired workers. All twelve C/B comparisons clear the frozen 5% direction and 1.15 spread rules.

Each window covers the **first two simulated hours**, 1,200 accepted 6 s steps, zero retries, 1,200 cut corrections in B or forward/back substitution pairs in C. No iterative pressure loop. Includes step clocks, normal validation and requested observations. Step percentiles exclude publication and reads. Initialization includes pressure setup. Harness buffers, final state comparisons, percentile sorting, detailed traces and file writing are outside advancement. Each model reproduced its own final frame exactly across repetitions and equivalent scenarios.

## Ordinary costs

| Case | B ms/h | C ms/h | B / C mean µs per step | B / C ns per active cell-step | B / C p99 µs |
|---|---:|---:|---:|---:|---:|
| Pulse, 768 cells | 18.420 | 27.816 | 30.70 / 46.36 | 39.97 / 60.36 | 42.6 / 65.1 |
| Both pitches halved, 3,072 | 73.689 | 136.385 | 122.82 / 227.31 | 39.98 / 73.99 | 154.8 / 361.3 |

Pulse took 36.84 / 55.63 ms elapsed for two hours, equivalent to 195,439× / 129,421× simulated seconds per real second. Process CPU was 46.875 / 62.50 ms with coarse 15.625 ms increments. Median step 29.7 / 45.4 µs, p95 36.4 / 52.6 µs. Paired ratios 1.520, 1.510, 1.519 with B and C max/min 1.016 each. Diagnostic worker 22.98 / 34.49 ms/h (1.501×). Both pitches halved gave 1.799, 1.880, 1.857 and diagnostic 1.731. The slowest individual warmed step across the campaign was 1.659 ms. The limited repetitions do not constrain rare stalls.

Other B / C ms per hour were 17.81 / 27.86 for Coast, 17.79 / 27.95 for Unstable, 17.73 / 27.56 for Ridge and 17.94 / 27.80 for Solar. Solar covers early warming only.

Worker 1 first use of Pulse took 2.664 / 0.932 ms to construct and 131.755 / 187.883 ms to advance, including first-use effects shared across cases. Warm initialization was 23.7 / 124.0 µs including 0 / 91.7 µs pressure setup. Halving pitches raised initialization to 96.9 / 1,270.6 µs including 1,233.4 µs C setup.

### Separate instrumented observations

From [corrected ledgers](evidence/ed.1b.1/ledgers.jsonl), one diagnostic Pulse trajectory each. Exclusive milliseconds over **two hours** with additional counters. The first diagnostic cases include startup effects. These numbers locate work and cannot be added to ordinary times or used as warmed shares.

| Model | Predict | Solve | Correct | Boundaries | Thermal transport and flux records | Surface | Audit |
|---|---:|---:|---:|---:|---:|---:|---:|
| B | 15.03 | 3.16 | 23.82 | 19.60 | 18.67 | 1.63 | 17.89 |
| C | 23.46 | 21.24 | 35.36 | 17.71 | 17.09 | 1.50 | 15.10 |

## Ownership and observation

For N rectangular slots including blocked cells and nz vertical levels, B owns 13 doubles per slot and two doubles and one integer per column. C adds 8(N−1)(nz+1) bytes for the lower band including solid identity rows. Logical B / C payloads were 81,152 / 160,920 bytes (79,768 factor) then 322,048 / 936,248 (614,200 factor) at double resolution. C factor construction scales as O(N nz²), substitutions as O(N nz). B cut work is linear. Pulse initialization allocated 82,328 / 162,160 managed bytes. Unobserved hot loops allocated zero on the measured thread.

Readers published 24 copies at five-minute intervals with 128 reads each and retained the latest. History kept four. Payload was 25,088 or 100,352 bytes. Both policies allocated 606,528 bytes over two hours for either solver. History publication took 185.5 / 184.8 µs total and sampling 18.5 / 19.8 µs, already inside 18.46 / 28.50 ms/h. Readers measured 18.36 / 27.66 ms/h. Small elapsed differences against Pulse are inconclusive.

No collections or recorded GC pause during warmed sample windows. Maximum sampled managed heap 36,735,808 bytes and process peak working set 72,777,728 bytes include the harness, earlier cases and unreclaimed state. Neither measures isolated solver residency or long-run stability.

## Greater extent and limits

Translating the origin ±2³² m preserved answers and storage (east 18.21 / 27.72, west 18.13 / 28.05 ms/h). Doubling declared support to 48 km with unchanged 24 km active cells gave 18.19 / 27.90 ms/h. B exceeded the 10% band in worker 1 (+12.6%), so its extent timing is inconclusive. This checks coordinate handling and bounds metadata. Timed cases had no readers. Physical probe correspondence was checked separately. Expanding the actual active domain to 48 km doubled the cells, moved walls and changed the physical problem, costing 36.06 / 55.51 ms/h.

[Activity samples](evidence/ed.1b.1/timing/activity.csv) show about 0.37–0.74 other logical cores from surviving processes. Short-lived contention can escape detection. Workers took 35.54 s combined. The two section campaigns took about 13 s each and historical controls about 25 s with recording. No case approached 900 s or cumulative work 3,600 s. No forced collections, parallel numerical runs or extra optimization campaign.
