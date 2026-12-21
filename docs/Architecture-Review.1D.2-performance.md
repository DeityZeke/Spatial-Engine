# Architecture Review.1D.2 · Cost of sharing the private stepper

[Decision](Architecture-Review.1D.2.md) · [Frozen gates](Architecture-Review.1D.2-plan.md) · [41 comparisons](evidence/architecture.1d.2/timing/results.csv) · [Per-worker medians](evidence/architecture.1d.2/timing/medians.csv) · [Unpooled samples](evidence/architecture.1d.2/timing/samples.csv) · [Raw records](evidence/architecture.1d.2/timing/) · [Reproduce](../experiments/Architecture.1D.2/README.md)

**23 comparisons stayed inside the timing screen, nine were mixed and nine unstable.** No complete comparison passed the repeatable regression gate. Several ordinary Core differences are large enough to withhold a general performance parity claim. The case for the source change rests on reduced duplication, unchanged work and emitted code. The smaller timings are not evidence of a speedup.

## Complete held queries

A is integrated ef0e627. B is the private source link at 321e8b9 measured with harness 2107d35. Ordinary median of worker medians, nanoseconds per operation. Each public call casts for closest evidence against an old publication after a subsequent edit. Timed work includes the outer delegate and consuming the result. No trace instrumentation. **Every Next row below passed the timing screen.**

| Case | Core A | Core B | Core status | Next A | Next B |
|---|---:|---:|---|---:|---:|
| Inside | 138.7 | 153.3 | mixed | 125.4 | 129.2 |
| Axis | 248.7 | 270.8 | unstable | 374.2 | 378.7 |
| Three-axis corner ties | 147.1 | 161.9 | mixed | 251.6 | 255.1 |
| Oblique | 262.8 | 289.3 | unstable | 401.6 | 405.4 |
| Full 16³ | 253.6 | 264.9 | unstable | 196.2 | 200.1 |
| Gap before hit | 299.9 | 344.6 | unstable | 592.4 | 590.9 |
| Work budget 1 | 88.4 | 99.7 | mixed | 99.4 | 100.8 |
| Long empty path | 2130.1 | 2103.4 | mixed | 2907.5 | 2883.4 |
| Late hit near 4096 | 2161.7 | 2102.2 | mixed | 2918.9 | 2884.1 |

Isolated Core clip, setup, stepping and checksum took 78.50 → 79.11 ns axis and 270.26 → 269.43 ns mixed. Same method bodies in Next, exercised through its public rays. Next does not expose an isolated private timing route. All measured windows for public and isolated rays and the arithmetic batch allocated **zero managed bytes** on the timed thread.

Core axis B/A in ordinary workers was 1.004, 1.089 and 1.125. With tiering, dynamic PGO and ReadyToRun off it was 0.999. Gap was 1.003, 1.181 and 1.221, pinned 1.009. The worst ordinary worker-median spread was 1.209 on that gap. The [pinned stepper listings](evidence/architecture.1d.2/stepper-jit.txt) were byte-identical across builds before text normalization, including the emitted Clip, ClipAxis, constructors, Initial and MoveNext. This does not compare every inlined caller or dynamic optimization decision.

## Thermal and Smoke controls

No quarter-metre source edit. These cases assess the two complete dependency builds. Times are inclusive µs. Initialization is included wherever a new solver is created. Do not add the rows. Allocations in B/op rounded to whole bytes.

| Control | A µs | B µs | A / B bytes | Result |
|---|---:|---:|---:|---|
| 64 paired point operations | 0.168 | 0.168 | 0 / 0 | within |
| Initialize eight roots | 5.45 | 6.06 | 21824 / 21864 | mixed |
| Initialize and replace | 14.94 | 15.28 | 41840 / 41880 | within |
| Initialize, heat and advance | 16.71 | 16.94 | 41848 / 41848 | within |
| Three-step replay on held geometry | 38.06 | 38.23 | 42608 / 42648 | within |
| Replay including writers | 39.92 | 40.13 | 54401 / 54440 | within |
| Eight-edit workshop | 1647.92 | 1628.27 | 1989083 / 1989107 | within |
| Adaptive Smoke initialization | 0.683 | 0.636 | 4664 / 4664 | mixed |
| Smoke lifecycle | 1384.95 | 1364.27 | 606218 / 606234 | mixed |

The alignment loop uses Thermal shift, block and child index plus Smoke shift and alignment. The [thermal replay](../experiments/Architecture.1D.2/Consumers.cs) follows the 1C geometry, heater and replacement schedule directly using installed types. Compared to [1D.1](Architecture-Review.1D.1-performance.md) the history and workshop retain the same material counts and terminal state. Earlier confirmed installed times were 38.35, 39.96 and 1609.67 µs. Different hosts and dates preclude a paired claim. No new mask API. The workshop still traversed 243 classes with zero individual point reads and 4752 final contacts. The history ended with 134 cells, 1542000 J and zero residual. Smoke initialized a closed adaptive room, emitted for 0.25 s, replaced geometry, removed the source, advanced a further 0.25 s and read both snapshots. It retained 0.125 and 0.25 within rounding, 1078 records, 16 steps and residual 1.67×10⁻¹⁶. The full suite additionally ran the existing 38 Smoke and 134 thermal controls.

**Observed adverse result.** Heat initialization rose 0.61 µs (+11.2%), with ordinary ratios 1.120, 1.112 and 1.086. Pinned 1.009. The ordinary allocation difference of 40 B was absent in worker 3 and pinned. Initialization already allocates. The complete workshop had a much smaller relative difference. No source change to this solver or its acquisition method. No causal attribution to ray sharing.

One [diagnostic identity worker](evidence/architecture.1d.2/timing/identity-summary.csv) repeated the worker 3 order with identical A binaries on both sides. Core axis measured 247.8 and 233.0 ns and Heat initialization 5.99 and 5.64 µs. Differences over 5% can occur with exactly the same binaries. This single control cannot explain the full magnitude or sign of other rows. Keep the mixed and unstable verdicts. No replacement of primary samples.

## Scale and retained storage

[Paired ratios](evidence/architecture.1d.2/timing/scale.csv) · [Separate work counts](evidence/architecture.1d.2/timing/audit.txt)

* Increase X half-width 64 → 128 → 16,777,216 with the identical local ray, publication and demand. Next consumes the bounds. Core is a negative control with no envelope argument. In B the greatest absolute elapsed difference for either owner was under 1.4%. A Core worker 1 double-width was +12.45%, outside the band even on this nominal repeat. Extent timing is therefore qualified. Axis B at doubled width took 267.8 / 379.3 ns Core / Next. At greatest width it took 268.3 / 381.2 ns.
* Shift the original box adjacent to both ±2⁵¹ limits. B east 269.9 / 383.5 ns, west 268.5 / 378.0. The hit, interval, stop, work and payload stayed the same after translation. Separate neighbour tests cover boundary rounding. The axis case recorded four Core root probes, two node visits, two terminal visits, seven local steps and 23 Next probes. Next work is the minimum completing budget by binary search, capped by requested budget. Core tracing reruns the public input and checks result equality. Different work units.
* Retaining 4096 distant cells in distinct roots changed B to 276.2 / 391.1 ns. Same traversal work. Selected Core node and terminal bytes grew 64 → 131136, Next directory, payload and gap bytes 2144 → 198752. Excludes writers, headers and additional indexes. Increasing local path length to 192 raised Core root probes to 13 and Next probes to 32, with B costs 332.3 / 466.2 ns. The 4096 approach required 257 Core root probes and 276 Next probes for a hit. Storage remained sparse.
* Separate managed heap deltas across eight retained sets of all fixtures averaged 2,291,400 / 2,291,397 B after collections outside timing. The [initial retention diagnostic](evidence/architecture.1d.2/first-retention.txt) allowed the preceding set to be reclaimed during the next estimate, producing −10 B. A separate method now bounds the references. [Preflight metadata](evidence/architecture.1d.2/preflight-metadata.txt) initially entered the outcome comparison including elapsed ticks and distinct PE hashes. The corrected comparison excludes those labeled lines and checks all results and counters. Neither correction involved timing replacement.

## Collection

Windows x64, Ryzen 7 7800X3D, SDK 11.0.101, .NET 11.0.1 Release, Interactive workstation concurrent GC, 2 GiB managed cap. Three fresh sequential ordinary processes with default tiering, then one pinned process. No affinity. Two isolated load contexts per process, same host bytes, separate stock dependency builds. Rotation by a third, reversal on even workers and direction reversal per pass. Clock 10 MHz. Raw files preserve first call (rep 0), four ≥16 ms warmups (−1), ≥50 ms calibration (−2), then three sums of eight interleaved windows. Each of 7,872 measured parts lasted 17.62–47.11 ms. No trimming. Median sample per process then median of ordinary processes. Spread limits 1.15 between ordinary medians and 1.25 inside any worker. Flag conflicts beyond 5% and 2 ns. Require all three ordinary pairs and pinned to establish a regression. Every answer and batch checksum was checked.

Ordinary dependency loading 0.75–1.16 ms per context and aggregate fixture setup 48.62–55.71 ms, combined allocations 8.10–8.11 MB. First workshop A 24.18–43.03 ms, B 25.38–40.45 ms. First call includes JIT effects after fixture creation. A shared routine may already have run. No disk-cold guarantee. [Activity](evidence/architecture.1d.2/timing/activity.csv) estimated 0.28–0.46 other cores across surviving processes. Short-lived load is unobserved. Primary wall time 253.7 s, each worker under 65 s and process CPU 63.75–64.35 s. Peak process working set 116,723,712 B including both contexts. The identity diagnostic added about 64 s. No forced GC in timed processes.

Installed DLL bytes unchanged at 372224 Core, 44032 Next, 113152 Thermal and 82432 Smoke. No additional assembly or retained runtime field. [Binary verification](evidence/architecture.1d.2/checks.txt) includes isolated client dependencies and matching inventories.
