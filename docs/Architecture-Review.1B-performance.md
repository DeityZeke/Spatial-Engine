# Architecture Review.1B · Acquisition, JIT and scale

[Decision](Architecture-Review.1B.md) · [Variants and deployment](Architecture-Review.1B-assemblies.md) · [All paired costs](evidence/architecture.1b/measured/summary.csv) · [Per-worker medians, allocation and spread](evidence/architecture.1b/measured/medians.csv) · [Raw files](evidence/architecture.1b/measured/)

## Scope and admission

Measured one Ryzen 7 7800X3D, Windows x64, 16 logical processors, .NET 11.0.1 SDK 11.0.101, workstation GC, Interactive. Three ordinary Release processes **per variant**, sequential in ABCDE, EDCBA and CDEAB order. Changed case order inside workers. Fourth BACDE pass disabled tiering, PGO and ReadyToRun in child processes. All other ordinary runtime switches inherited. Each log records overrides and directly loaded application dependencies. [Tiered listings](evidence/architecture.1b/measured/A-tiered.asm) show actual instrumented compilation, on-stack replacement and optimized dynamic PGO. Pinned listings show FullOpts. No AOT, non-inlining directives, forced GC, game integration or machine-wide setting changes.

* [Excluded setup](evidence/architecture.1b/excluded.txt) identified Debug dependency builds under the generated Release solution before comparative timing. Explicitly include both stock projects and verify control DLL hashes. The [preliminary run](evidence/architecture.1b/preliminary/summary.csv) at 9c0a597 then showed tier changes during measurement. For example A1 Native went from 141 to 21 ns within one row. PreparedAll also used a different scan loop. Keep that entire pass separate.
* One timing correction at ae98e08 interleaved four warm passes of ≥12 ms per case before bounded doubling, rehearsal and calibration to about 32 ms. PreparedAll now calls the same Scan loop. Timed work retained checksums, with three samples per operation per process. All 1,044 windows lasted 25.42–45.61 ms. The tables give median of three worker medians, without pooling. Batch µs are derived from those medians. Worker 4 remains separate. Instrumented listings are from other launches.
* [Background activity](evidence/architecture.1b/measured/activity.csv) estimates CPU seconds in other surviving processes divided by elapsed seconds. Includes the launching shell and sampling overhead, misses short-lived tasks. Range 0.27–2.17 logical core equivalents. MEGAsync approached one core during early workers, falling later. No evidence of another climate benchmark dominating. Frequency, affinity and cache interference are uncontrolled. The numerical gates take precedence. Require ≥5% improvement in each ordinary pairing and confirmation on the same complete operation with no unresolved noise. No packaging candidate earned it.
* Seven worker rows exceeded the 15% spread screen. A1 OffsetFar, MM256, Prepare and TwoEdits, A2 Prepared and PreparedAll, B2 Rebuild. These comparisons are **inconclusive** for formal speed admission. No replacement samples. Small differences, especially among nanosecond cases, remain descriptive.

## Collection and code generation

An external app discovers and loads direct non-System references, then starts the first method that constructs both owners, stages one signed cell, publishes it and requests both masks. The second interval includes JIT and data work. The first includes enumeration and loader bookkeeping. These are fresh processes with potentially warm file caches. Other runtime costs before Main are excluded. The logs give process total allocations during these two intervals combined.

| Build | Load ms | First use ms | Allocated B | Pinned load / first ms |
|---|---:|---:|---:|---|
| A | 1.545 | 24.606 | 18,312 | 10.28 / 51.54 |
| B | 1.365 | 25.396 | 24,144 | 10.42 / 51.54 |
| C | 1.682 | 24.924 | 24,824 | 10.39 / 51.85 |
| D | 1.348 | 24.820 | 24,144 | 10.30 / 51.60 |
| E | 1.545 | 25.141 | 24,480 | 10.39 / 52.80 |

Separate per-scene setup includes both publications, fixture arrays, seeded construction and initial mask preparation. See [A1](evidence/architecture.1b/measured/A1.log). Working set is process-wide, including all fixtures in that worker. Highest observed process peak 92,385,280 B. Extended A holds more scenes than B–E. Use matched logical backing and app closures for architecture decisions. All repeating non-edit workloads reported zero **timed-thread** allocation. Raw totalB also captures runtime and background allocations. Process CPU is coarsely quantized relative to 32 ms. Use Stopwatch elapsed for ns/op.

[Same-assembly A](evidence/architecture.1b/measured/A-fixed.asm) · [Split C](evidence/architecture.1b/measured/C-fixed.asm) · [Tiered C](evidence/architecture.1b/measured/C-tiered.asm)

* The identical StaticCalls caller and RootKey helper move from one module in A to Probe and Arithmetic in C. Early instrumented code contains calls. Optimized Tier1 and pinned loops are 113 bytes in both. Their only call is on the range failure path. Three scalar loads, signed shifts, register arithmetic, a bounds check and loop branch remain. Key medians were 1.110 and 1.137 ns/op (111.0 and 113.7 µs per 100,000). Pinned 1.110 and 1.108. There is no recurring out-of-line transition in these optimized loops.
* NativeValue, Copy and Shared perform the same root calculation from native values, from Core triples reconstructed as Next triples, or via common P3. Ordinary A was 1.111, 1.109 and 1.129 ns/op, pinned 1.111, 1.124 and 1.111. All three final loops were also 113 bytes. Temporary triples disappear. These are synthetic best cases.
* A pinned Native and Rebuild have 166 and 173 bytes. The out-of-line Next Mask still receives a 24-byte struct via stack storage, with register and vector moves, a return buffer, overlap and range checks. Checked (182 bytes) retains NextPort.Convert. Consume handles missing support, with allocation helpers on exceptional branches only. Scan has an indirect Func call per request (84 bytes pinned). No interface boxing was required. This shared harness overhead matters for tiny operations. These observations cover the listed code shapes, not arbitrary dispatch or serialized data movement.

## Complete external acquisition

The thermal-style consumer requests 256 signed mixed 4 m blocks, 1 m cells, from (−32,−32,−4) to (32,32,0) exclusive, identical random occupancy seed 17117. Each request consumes a linear 64-bit solid mask and rejects gaps. Core Compact classifies then scans mixed blocks using its public points. Next has a 64-point control and a direct Mask. All positions and every precomputed word were checked against independently enumerated expected bits. Signed offset and missing fixtures also checked pointwise, including held and replaced versions. Main timed blocks have known coverage. No claim for unresolved costs, all-full shortcuts, thermal topology construction or simulation.

| ns per request | A stock | B combined | C shared | D combined shared | E linked | A / B pinned |
|---|---:|---:|---:|---:|---:|---|
| Core classify + points | 1589.21 | 1623.01 | 1606.91 | 1613.77 | 1620.63 | 2924.95 / 2919.11 |
| Core from checked mm | 1599.56 | 1616.13 | 1607.49 | 1612.15 | 1606.94 | 2901.30 / 2915.04 |
| Next aligned | 17.37 | 17.35 | 17.75 | 18.54 | 17.90 | 27.98 / 27.55 |
| Next shuffled | 19.71 | 21.01 | 21.48 | 21.63 | 19.40 | 33.88 / 34.38 |
| Next reconstructed point | 15.64 | 16.03* | 16.06 | 16.59 | 16.10 | 27.82 / 26.96 |
| Next from checked mm | 17.58 | 18.16 | 18.15 | 18.61 | 18.09 | 31.99 / 31.05 |
| Next offset all axes | 185.90 | 194.08 | 184.83 | 190.64 | 194.70 | 229.46 / 216.46 |
| Next through Morton and back | 22.49 | 23.41 | 22.62 | 23.54 | 22.64 | 36.76 / 35.63 |

Asterisk marks a flagged worker. Checked inputs are aligned mm coordinates with divisibility validation on all axes. Rebuild uses a different array of equal integer triples. Its ordinary A result looks faster, but pinned advantage is below 1%. No portable credit for that difference.

**Equal 256-request workload, stock separate implementations.** One bar unit represents approximately 10 µs.

```text
Compact classify + points   █████████████████████████████████████████  406.84 µs
Next points                 ██████████████████████                     220.05 µs
Next native mask            ▍                                            4.43 µs
```

NextPoints versus Native256 isolates access shape on the same published authority. Worker medians in ns were 903.15/17.62, 854.76/17.24 and 859.55/17.31. Pinned 1488.81/27.97. **The acquisition improvement passes the speed screen** for these mixed blocks. The cross-owner comparison additionally changes implementation and classification strategy. It cannot predict the benefit in RoomHeat, which can skip homogeneous scans, pay for edits and reuse existing topology.

### Arithmetic, word orders and preparation

| External workload in A | ns/op | µs per 4,096 except where stated | Pinned ns/op |
|---|---:|---:|---:|
| Aligned direct | 17.37 | 71.14 | 27.98 |
| Checked whole metres from mm | 17.58 | 71.99 | 31.99 |
| Pre-resolved generic rational conversion and read | 34.35 | 140.70 | 83.28 |
| Same with scale constructed per point | 34.87 | 142.82 | 83.54 |
| Half-metre pitch, same indices and generic conversion | 34.56 | 141.55 | 83.06 |
| Reorder both planes to Morton and back | 22.49 | 92.10 | 36.76 |
| Decode two already held Morton planes and consume | 4.16 | 17.05 | 5.69 |
| Prepare 256 by reading Next* | 13.72 | 3.51 per 256 | 25.39 |
| Reuse prepared linear* | 2.03 | 8.32 | 2.55 |
| Prepare 256 and consume 4,096 in one loop sequence* | 3.13 | 12.84 | 4.25 |
| Two edit / publish / repair / 4,096-read cycles* | 1.22 | 10.03 per 8,192 | 0.71 |

Asterisks retain flagged results. Generic Int128 handling roughly doubled ordinary aligned cost for this exact subset. Precomputing a fixed ratio alone changed little. The narrower specialized path has different admissible inputs. Half pitch holds cell count and topology fixed and halves physical block length. It is not a fixed-extent refinement.

A single occupied plane took 68.01 ns via reference permutation, 5.26 by lookup and 2.78 via fixed swaps, including the harness. The three swaps need no lookup table. The standalone multiplication to 256,000/m took 1.90 ns* versus 7.33 ns with the generic ratio (one coordinate). These primitive numbers cannot be multiplied into consumer speedups. Already-held Morton words are a constructed fixture, with no claim of a direct public Core word reader.

The prepared payload is 4,096 B for 256 pairs plus array overhead. A simplistic calculated crossover is 3,512 ns / (17.37 − 2.03) ≈ 229 repeated requests per full refresh. No observed crossover bracket. Timing noise, allocation of the reusable array at setup and invalidation policy matter. TwoEdits holds the initial publication, alternates one known cell and repairs its known cache slot each time. It allocates 6,952 B per pair. Its direct array loop has lower overhead than Scan. Compare it only as a separate workload. It excludes dirty discovery, unknown edits and long historical chains.

### Larger worlds

The symmetric permitted half-width grows from 128 to 131,072 cells while keeping the signed local scene identical. Bounds are checked inside each request. Both views hold 16 regions, 2,816 directory bytes and 8,054 payload bytes by Next.Measure. The larger declared range needs no allocation. This is a mathematical window on an unbounded reader.

| Request | ns/op | µs per 4,096 | Pinned ns/op |
|---|---:|---:|---:|
| Bounded near | 16.62 | 68.07 | 27.68 |
| 1,024× width | 16.51 | 67.64 | 27.68 |
| +2⁴⁰ / −2⁴⁰ shifted centres | 16.31 / 16.39 | 66.79 / 67.12 | 27.67 / 27.51 |
| Highest / lowest legal 64-cell strip | 16.32 / 16.29 | 66.85 / 66.74 | 27.40 / 27.74 |
| 4,096 additional distant residents | 20.02 | 82.02 | 34.49 |
| Offset near / far* | 185.90 / 192.92 | 761.44 / 790.22 | 229.46 / 228.64 |

Interior extent pairs were within 5% in every worker, with unchanged logical storage and no hot thread allocation. Adding actual residents raised directory bytes to 199,424 for 4,112 regions. Inline singletons add no separate payload. Offset requests subtract one on every axis and may cross chunk seams. They exercise different output regions and have their own oracle. Far offset timing is inconclusive. None of these numbers measure a larger active atmosphere, arbitrarily distant floating-point ties or retained storage of a running game.
