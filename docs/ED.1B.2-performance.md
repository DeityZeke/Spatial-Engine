# ED.1B.2 · What did the additional spreading cost?

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

[Physical findings](ED.1B.2.md) · [Reproduce](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Mixing/README.md) · [Worker medians](evidence/ed.1b.2/timing/medians.csv)

**On the ordinary C pulse, explicit thermal mixing added 7.40 ms per simulated hour. Momentum mixing added 12.04 ms. Both together added 18.89 ms (+69%).** M1 was sufficient for the ordinary paired width screen. M3 changed the return flow, spreading and decay. The additional cost buys a different response.

## Evolution

Windows x64, Ryzen 7 7800X3D, .NET 11.0.1, SDK 11.0.101, Release, scalar CPU, workstation Interactive GC, 2 GiB managed cap. One process at a time. [One](evidence/ed.1b.2/timing/worker1.csv), [two](evidence/ed.1b.2/timing/worker2.csv) and [three](evidence/ed.1b.2/timing/worker3.csv) use defaults. [Fourth](evidence/ed.1b.2/timing/worker4.csv) disables tiering, PGO and ReadyToRun. This pins runtime options only. [Surviving other processes](evidence/ed.1b.2/timing/activity.csv) averaged roughly 0.40–0.77 cores. No control over short interruptions.

Each row represents a complete two-hour replay from rest, 768 active cells, 1200 accepted steps and no retries. Time includes Step, audits, timer sampling and driver overhead. Initialization is separate. Rep 0 first exposure and −1 warmup excluded. Three subsequent repetitions per worker with changing order. Values below use a median within each worker then medians across ordinary workers, except the maximum which is the largest individual step across all nine ordinary windows. No pooling of percentiles.

| Pulse | Wall ms/h W1 / W2 / W3 | Pinned ms/h | Mean µs/step | ns/cell-step | p50 / p95 / p99 / max µs | Simulated time / wall |
|---|---|---:|---:|---:|---|---:|
| Original B | 18.25 / 17.75 / 17.79 | 22.62 | 29.65 | 38.61 | 29.5 / 31.7 / 34.1 / 64.8 | 202k× |
| B M0 | 18.05 / 17.84 / 17.84 | 22.53 | 29.73 | 38.71 | 29.6 / 31.1 / 34.2 / 87.3 | 202k× |
| B M1 | 24.46 / 23.62 / 24.42 | 29.29 | 40.69 | 52.98 | 40.2 / 43.7 / 50.9 / 72.2 | 147k× |
| B M2 | 25.61 / 25.25 / 25.26 | 30.67 | 42.11 | 54.82 | 41.9 / 43.3 / 48.4 / 104.6 | 143k× |
| B M3 | 31.84 / 31.09 / 31.69 | 38.31 | 52.81 | 68.77 | 52.6 / 54.7 / 57.5 / 77.3 | 114k× |
| Original C | 27.93 / 27.32 / 28.05 | 34.23 | 46.54 | 60.60 | 45.5 / 49.6 / 61.5 / 104.9 | 129k× |
| C M0 | 28.25 / 27.15 / 27.26 | 34.18 | 45.43 | 59.16 | 45.3 / 46.9 / 49.8 / 1252.9 | 132k× |
| C M1 | 34.66 / 33.01 / 35.72 | 40.35 | 57.77 | 75.22 | 56.5 / 60.8 / 70.7 / 127.6 | 104k× |
| C M2 | 39.74 / 38.97 / 39.30 | 46.76 | 65.50 | 85.28 | 64.8 / 68.8 / 84.8 / 122.4 | 91.6k× |
| C M3 | 46.37 / 44.48 / 46.15 | 53.56 | 76.92 | 100.15 | 75.9 / 81.2 / 101.1 / 636.7 | 78.0k× |

The disabled differences are small beside the new operators. The historical lane constructs its case inside the initialization window and converts its arrays for equality checks after timing. CPU totals for the full two-hour C M0/M1/M2/M3 windows were 62.5/62.5/78.1/93.8 ms with coarse process accounting. Use elapsed time for small deltas. No GC in those nine warm windows per lane. The two large observed maxima have no established cause. These short windows cannot predict rare pauses.

## Construction, memory and observation

Ordinary B M0/M3 construction 9.2/13.0 µs, C 93.7/75.8 µs including factorization. Identical setup code per model. Historical first B in worker 1 cost 2.88 ms to initialize and 131.51 ms to advance, including first-use effects. No demonstrated setup advantage for mixing.

B owns 81,152 logical bytes, C 160,920 including 79,768 factor bytes. Four live cell fields and nine work arrays (55,296 temporary bytes at default), two column arrays and one floor map. Mixing reuses the inactive delta array. Incremental grid scratch **zero**. Extra counters/configuration are scalar. Managed initialization allocated 82,424/162,256 bytes for current B/C across all modes. Warm evolution allocated zero bytes on the advancing thread. Peak sampled managed process heap across ordinary workers reached 30,907,552 bytes with recording. This includes harness, held controls and garbage, sampled every 300 simulated seconds. Peak working set in raw rows is process lifetime.

* Readers published every 300 s and sampled 128 cells from each snapshot. 46.06 ms/h holding one and 46.38 holding four. Payload 25,088 or 100,352 bytes, same 606,528 bytes allocated over two hours. Four-frame case spent 50.8 µs publishing and 16.8 µs reading in total. Differences at this size sit within ordinary scatter.
* Passive C M3 with traced conservation, pressure reapplication, internal timers and four row measurements per frame took 61.58 ms/h. The row calls alone took 273 µs per two hours. Retaining 24 compressed display strings in a separate run took 49.37 ms/h, including 6.22 ms encoding over two hours, 1,520,928 bytes allocated and 528,080 bytes string payload. Disk writes and browser excluded.
* Separate [traced C3-Pulse](evidence/ed.1b.2/mixed/ledgers.jsonl) exclusive ms/h were 8.83 prediction, 13.43 momentum diffusion, 7.36 solve, 9.10 correction with verification, 3.42 boundary/CFL, 4.55 donor transfer and face accounting, 6.97 thermal diffusion and 2.47 audit. Surface includes ledger accumulation. These single diagnostic timings are intrusive. Avoid adding them to ordinary totals. No rejected work during trajectories. Direct [retry tests](evidence/ed.1b.2/tests.txt) cover rejection correctness only. Retry time overlaps the stages it repeats.

## Extent and scaling

C M3 at ±2³² m cost 45.96/45.95 ms/h and declaring 48 km with 24 km active cost 45.91. All retained identical local answers and array payloads. Doubling active width gave 90.55 ms/h and 321,944 bytes. Doubling height gave 103.11 ms/h and 468,024 bytes. Halving both pitches gave 206.41 ms/h and 936,248 bytes. The taller banded pressure factor increases solve work per cell. These are dense two-dimensional experiments on one machine. The 105 recorded atmospheric windows totalled about 45.15 seconds with instrumentation. All four worker processes together took 46.44 seconds. Historical checks, passive runs and diagnostic replays were separate and well inside the cumulative cap. Three-dimensional cost and playable frame deadlines remain untested.
