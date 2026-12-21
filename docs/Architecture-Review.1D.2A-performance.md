# Architecture Review.1D.2A · Performance and resources

[Review](Architecture-Review.1D.2A.md) · [Frozen gates](Architecture-Review.1D.2A-plan.md) · [Commands](../experiments/Architecture.1D.2A/README.md) · [Raw evidence](evidence/architecture.1d.2a/)

**No confirmed material slowdown. Ray performance remains inconclusive.** Of 52 same-answer primary comparisons, five stayed within the thresholds in all processes, four had mixed signals and 43 were unstable. No speed claim or basis for replacing the correction. Two additional initialization checks deliberately change answer.

## Measurement

A is the independent 27fb83c export. B is 4d00a83 in the primary run and fbb60d5 in the diagnostic, identical runtime sources. One compiled host per run loads the libraries in separate contexts, alternates load order and reverses the operation sequence between passes. Release x64, Ryzen 7 7800X3D, SDK 11.0.101, .NET 11.0.1, 10 MHz stopwatch, workstation concurrent GC, Interactive, 2 GiB managed limit. Three ordinary processes and a fourth with tiering, PGO and ReadyToRun off. Pinned refers to runtime settings. Other-process CPU deltas estimate 0.41–0.62 cores in primary and 0.39–0.72 in focus, with no attribution to specific operations. Single machine, no isolation guarantee.

Each lane records first exposure, four 16 ms warm-ups, 50 ms calibration and three samples of eight calibrated windows targeting 16 ms each. Each timed aggregate divides total ticks by operations. Use medians within a process, then separate ordinary medians per lane. [Primary results](evidence/architecture.1d.2a/primary/results.csv) include per-process ratios, pinned times, absolute differences and spreads. See [samples](evidence/architecture.1d.2a/primary/samples.csv), [medians](evidence/architecture.1d.2a/primary/medians.csv) and w1–w4 CSVs for every window. Max/min limits are 1.15 between ordinary workers and 1.25 within each worker. Require consistent >5% change and >2 ns if below 100 ns, with pinned confirmation. The following are descriptive, including failed screens.

| Operation | A ns | B ns | Pinned B/A | Screen |
|---|---:|---:|---:|---|
| Initial stationary | 2.6 | 2.4 | 0.807 | within absolute gate |
| Initial moving | 3.2 | 3.1 | 1.044 | within |
| Axis step sequence | 82.9 | 81.3 | 0.993 | unstable |
| Mixed step sequence | 275.7 | 278.5 | 0.958 | within |
| Core axis | 282.8 | 248.3 | 0.988 | unstable |
| Core gap | 340.8 | 322.9 | 1.047 | unstable |
| Core mixed | 293.1 | 268.2 | 0.991 | mixed |
| Core late | 2148.6 | 2260.4 | 1.005 | mixed |
| Next axis | 374.2 | 367.2 | 1.071 | unstable |
| Next gap | 587.7 | 584.9 | 0.990 | unstable |
| Next empty | 2902.8 | 3095.9 | 0.989 | unstable |
| Next late | 2881.5 | 3092.7 | 1.033 | unstable |
| Heat.views | 39302.5 | 39746.7 | 1.015 | within |
| Quarter.64 | 174.0 | 175.2 | 0.963 | within |

Core and Next labels here use held readers after an intervening edit. Also measured short hit, miss, stationary −1e−9, tie, dense, work stop and expanded worlds. Compact, Lean, Uniform and Direct, Clip, Coarse pairs instead query the current second publication with the new hit at x=20. See the results table for all rows. Different fixtures cannot rank profiles against held readers. The two correction probes isolate private operations. Subnormal old 0 → new −1 took 4.00 → 2.36 ns and local predecessor 3 → 2 took 2.33 → 2.34 ns. A corrected hit can change subsequent work entirely.

### One follow-up

Only Next.late exceeded +5% in all ordinary primary comparisons (1.073, 1.086, 1.081). Between-worker spread reached 2.18 and the pinned ratio was 1.033. A [nine-operation diagnostic](evidence/architecture.1d.2a/focus/results.csv) kept the same gates and fixtures with fewer interleaved operations. Next.late measured 2804.4 → 2959.7 ns, ratios 1.049, 1.067, 0.441 and pinned 1.000. Next.empty also reversed in worker three. Core axis and gap remained mixed, Next axis and gap unstable. Step.axis and Quarter.64 stayed within. Keep both runs separate. No candidate retuning or additional correction was triggered.

## Expanded world

The [work audit](evidence/architecture.1d.2a/primary/audit.txt) checks identical held results and traces, recording Core probes and the minimum successful Next work budget separately. [Per-worker scaling](evidence/architecture.1d.2a/primary/scale.csv) divides each lane by its own axis time. Absolute ordinary corrected medians follow.

| Change | Core ns | Next ns | Core root probes | Next budget | Core node + terminal B | Next directory + payload B |
|---|---:|---:|---:|---:|---:|---:|
| Local x radius 64 | 248.3 | 367.2 | 4 | 23 | 64 | 2144 |
| Radius 128 | 258.5 | 365.3 | 4 | 23 | 64 | 2144 |
| Radius 2²⁴ | 246.6 | 366.0 | 4 | 23 | 64 | 2144 |
| Near +2⁵¹ | 267.2 | 379.5 | 4 | 23 | 64 | 2144 |
| Near −2⁵¹ | 271.2 | 377.2 | 4 | 23 | 64 | 2144 |
| 4096 additional remote regions | 273.4 | 388.2 | 4 | 23 | 131136 | 198752 |
| Length parameter 48 → 192 | 331.5 | 460.7 | 13 | 32 | 64 | 2144 |

Only Next consumes the declared box. Core infers coverage. Translations put the center 64 units inside either limit. Core retained two node visits, two child tests, two terminals and seven local steps. Remote occupancy increased roots and regions from 2 to 4098 with unchanged local counts. Ordinary corrected ratios reached 1.10 Core and 1.08 Next for remote residency, so equal counts do not establish constant latency. Longer local travel increased measured work and elapsed time. Long empty and late cases each probed 257 roots with Next budgets 278 and 276. Logical byte columns cover distinct storage components and omit managed overhead. The complete held fixture estimate from forced-GC deltas in the separate audit was 2,345,008 → 2,345,005 B per set, within measurement noise. No new stored fields.

## Cost and deployment

* Primary workers used 57.87–59.09 s wall each including launch, 58.27–59.45 s process CPU. Follow-up 9.71–10.33 s wall. Total worker wall 274.68 s under 1800 s. Peak working set at most 103,608,320 B. Primary ordinary setup 67.45–73.83 ms, about 8.23 MB allocated per lane, excluding load. This initializes the whole fixture collection and depends on order.
* No allocation bytes recorded outside Heat.views across 10,368 primary and 1,728 supplementary measured windows. Heat.views ordinary medians 42,648 → 42,528 B/op. Primary measured windows across all four workers observed A 30/4/1 and B 35/4/3 Gen0/1/2 collections, total pause deltas 3.327 and 4.091 ms respectively. Both lanes share a heap and calibrated operation counts differ. These are window observations, insufficient to attribute GC to a particular implementation. Focus recorded zero collections.
* [Old](evidence/architecture.1d.2a/old-code.txt) and [new](evidence/architecture.1d.2a/new-code.txt) pinned FullOpts emitted sizes in bytes per separate body include Initial 348 → 433 in each assembly, BeginAxis 337 → 277, InitialBrick 339 → 400, InitialCell 260 → 262 and RootLine.TryCreate 957 → 944. MoveNext stayed 481 in both. Inlined code and total process code are outside this sample. Core 372,224 B and Next 44,032 B were unchanged on disk. See worker TXT files for hashes, settings and setup.
