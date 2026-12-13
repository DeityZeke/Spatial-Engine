# AHFF.2B — Direct spatial records and operating depth masks

The branch started at `477255a3ea80465f3596114cc4cb1c8f138b2f2a`, which brought in the two architectural documents. The frozen implementation was `de90099eee0a5f6d37bced6afd6d952580e84e9a` (AHFF.2A). The Design Reference describes enduring project direction. The Adaptive Operating Band proposes research. This checkpoint reports measured results, and project memory records the decisions and handoff. [Design Reference](../SPATIALLAB_DESIGN_REFERENCE.md) · [Adaptive Operating Band](SPATIALLAB_ADAPTIVE_OPERATING_BAND.md) · [Project memory](../PROJECT_MEMORY/README.md)

## Exact representations

The experiment uses the existing Flow-specific 64-bucket immutable directory and the accepted lattice and owner boundaries. Earlier parent-local records informed the use of packed ranges and mask ranks. Context-derived addresses and compact pages informed local coordinates and compact keys. AHFF.2A prefix matching remains the hierarchy control. Direct iteration walks stored records. Arena rentals, compact branch pages and a new partitioned directory remain separate research questions. [Parent-local records](R1.7B3.md) · [Context-derived encoding](../PROJECT_MEMORY/CONTEXT_DERIVED_ENCODING.md) · [Compact pages](R1.7G2B.md) · [Sparse immutable partitions](R1.7H4.md) · [Arena research](../PROJECT_MEMORY/HIERARCHICAL_ARENA_STORAGE.md) · [AHFF.2A](AHFF.2A.md)

| Layout | Exact backing and lookup |
|---|---|
| Inline singleton | One 28 B authored record inline in a 64 B directory entry. Matching uses its owner-local cell at the record's own depth. Separate per-owner allocations for this record are zero. The tree entry is 32 B on this host. |
| Direct scan | Immutable contiguous 28 B records sorted coarse-to-fine and by owner-local coordinates. A scan checks each record's spatial membership and applies matches in depth order. |
| Depth mask | The scan's general records plus an owner-local 32-bit mask of occupied absolute depths. This layout holds record width fixed to compare lookup strategies. Trailing-zero enumeration visits set bits in increasing depth and slice offsets select a sorted range for binary address lookup. The address check establishes applicability. |
| Compact depth mask | The indexed read strategy with 16 B records in ranges. A 16-bit field holds 4 bits per axis at the authored depth and 1 operation-kind bit. The slice supplies depth, leaving 3 bits free. The configured window can span up to four refinements. Singleton entries share the general inline encoding. |
| Dense resolved control | A caller-prepared, independent array of exact finest-cell velocities copied into a bounded full source. This control covers effective reads. Its backing contains resolved velocities. |

The scan and general mask support the full depth-30 lattice. The configured owner and residual depths determine the permitted window. A changed owner recomputes its exact mask and slice offsets from the surviving records. Unchanged ranges and buckets are shared across views. Composition preserves authored addresses, kinds, signed-zero bit patterns and explicit calm, with one Float32 rounding per addition and finite intermediate results. Mask presence carries no ray or regional coverage proof.

## Complete read and iteration costs

The primary sweep used a 16 m cubic owner and normal 1 m detail, with disjoint and nested operations, inherited regions and empty owners. Beginning at four records, the fixture uses four authored depths. Nesting adds composition steps when a point shares several authored ancestors. Disjoint records at one depth share a single mask probe per point. The sweep combines these behaviors, so its timing crossover applies to the measured mix. The configurable fixture uses a 32 × 8 × 16 m owner, five refinements and anisotropic detail. The extreme cases cover sparse depth-30 addressing, including odd and mixed depths, signed roots, a large implicit extent, historical reads and 65,536 scattered singletons. The dense case has 4,096 authored finest cells.

Figures below are medians of three isolated Release workers with tiering off, on a Ryzen 7 7800X3D and .NET SDK 11.0.101. Point measurements include complete position validation, owner lookup and flow composition. Bulk timings include writing all 8,192 results and computing the output checksum. Tracer timings cover 10,000 tracers over eight steps, including position updates and a final checksum. [Timing and variation](evidence/ahff.2b/timing.csv) · [Runtime checks](evidence/ahff.2b/runtime.csv)

| Showcase workload | Explicit | Compressed | Scan | Depth mask | Compact |
|---|---:|---:|---:|---:|---:|
| Singleton, shuffled point | 49.1 ns | 49.5 ns | 47.4 ns | 46.9 ns | 47.2 ns |
| 16 records, shuffled point | 53.4 ns | 56.5 ns | 82.5 ns | 105.2 ns | 84.2 ns |
| 64 records, shuffled point | — | 56.8 ns | 174.9 ns | 113.2 ns | 92.6 ns |
| 128 records, shuffled point | — | 58.6 ns | 298.0 ns | 125.1 ns | — |
| 64 records, shuffled bulk | — | 0.461 ms | 1.424 ms | 0.915 ms | 0.745 ms |
| 64 records, authored iteration | — | 992 ns | 509 ns | 516 ns | 603 ns |
| 16 records, complete static tracer replay | 5.14 ms | 5.51 ms | 8.15 ms | 10.78 ms | 9.02 ms |

The general mask first beat the scan at 32 records for coherent points (102 vs 132 ns), shuffled points (109 vs 113 ns) and shuffled bulk (0.884 vs 0.920 ms). The shuffled point gap widened at 64 records. Across 8,192 shuffled requests at 64 records, 2,048 had no authored owner. The scan tested 393,216 records. The mask skipped 6,144 empty-depth lookups and issued 24,576 spatial lookups at populated depths, of which 15,489 found no applicable record. Compressed reads were faster than either at every measured multi-record showcase size. The anisotropic 32-record case also favored the mask over the scan, with a smaller margin on shuffled points. The depth-30 singleton took 32–34 ns on the direct path and 36–37 ns compressed. At eight mixed depth-30 records, the shuffled scan took 65 ns, the mask 125 ns and compressed 65 ns. [Read-work counters](evidence/ahff.2b/read-work.csv)

Authored enumeration reconstructs each logical address and hashes it with kind and exact value. Direct iteration helped within a busy owner. Across 65,536 scattered owners, the wider direct entries took 1.249 ms to enumerate versus 1.054 ms compressed. A future active consumer could benefit from direct range iteration if its work units follow authored records. Effective coverage and independent simulation units each require their own rules when parent and child operations overlap.

## Backing, construction, edits and retained views

Managed live values are per built view from repeated allocation and collection with the authored input, prevailing source and benchmark scratch held outside the measured delta. Build allocation is cumulative per-thread allocation for the first backing construction. It includes temporary edit, validation and layout scratch. Full worker peak working set includes runtime, scratch and the measurement harness, so it serves as a process-level bound. Structural-byte totals count selected immutable backing without object headers and allocation padding. The CSV records every worker. [Backing and allocation](evidence/ahff.2b/backing.csv)

| Fixture | Compressed live / build allocation | Scan live / build allocation | Mask live / build allocation | Compact live / build allocation |
|---|---:|---:|---:|---:|
| Showcase, 1 | 344 / 1,368 B | 280 / 1,232 B | 280 / 1,232 B | 280 / 1,232 B |
| Showcase, 16 | 1,976 / 4,968 B | 792 / 2,712 B | 840 / 2,760 B | 648 / 2,568 B |
| Showcase, 64 | 7,920 / 21,792 B | 2,136 / 6,792 B | 2,184 / 6,840 B | 1,416 / 6,072 B |
| Scattered, 65,536 | 8.00 / 16.61 MiB | 4.00 / 29.58 MiB | — | — |
| Dense authored, 4,096 | 229 / 1,939 KiB | — | 112 / 386 KiB | 64 / 338 KiB |

Direct live backing was already smaller for one isolated authored cell. At 64 records the general index cost 48 B live and the compact layout saved a further 768 B. At 16 records, warm construction plus one validated read took 2.20 µs for scan, 2.23 µs for mask and 2.75 µs compressed. For the large scattered fixture, it took 24.7 ms direct and 24.0 ms compressed. Scattered first construction took 42.4 ms direct and 32.3 ms compressed. On that fixture the process peak was about 203 MiB direct and 210 MiB compressed in the first trial.

The dense resolved control used 48.3 KiB live, with 48 KiB of caller-owned prepared values in addition during construction. Its shuffled point and bulk reads took 17.6 ns and 0.138 ms, versus 67.0 ns and 0.555 ms compressed and 113.0 ns and 0.942 ms compact. Preparing the input from authored values is outside those dense construction and read timings.

| Edit and history workload | Compressed | Scan | Depth mask | Compact |
|---|---:|---:|---:|---:|
| Showcase 16, replace / insert / remove | 0.64 / 0.74 / 0.73 µs | 1.37 / 1.62 / 1.41 µs | 1.41 / 1.64 / 1.40 µs | 1.44 / 1.67 / 1.43 µs |
| Showcase 16, extra live for eight held predecessors | 2.25 KiB | 6.19 KiB | 6.56 KiB | 5.06 KiB |
| Scattered, replace one singleton | 4.88 µs | 11.35 µs | — | — |
| Scattered, extra live for eight held predecessors | 261 KiB | 514 KiB | — | — |
| Dense authored 4,096, replace one cell | 18.43 µs | — | 84.55 µs | 112.77 µs |
| Dense authored 4,096, extra live for eight held predecessors | 6 KiB | — | 899 KiB | 515 KiB |

Each scattered replacement copied 1,018 directory entries in the instrumented trial. Directory allocation was 33,776 B compressed and 65,848 B direct, including the copied array and index. Unique structural backing across current and historical views was 4.44 MiB compressed and 4.50 MiB direct, while total live backing remained lower for the direct representation on this fixture. In the first 4,096-operation trial, the instrumented replacement spent 17.2 µs validating the compressed owner, 9.8 µs validating the masked owner and 16.8 µs validating the compact owner. Direct layout rebuild alone took 33.9 µs masked and 72.1 µs compact. Those phase measurements come from instrumented edits and are separate from the canonical edit totals. Single-owner history duplicates direct ranges, while the hierarchy shares unaffected paths. [Edit phases and retained backing](evidence/ahff.2b/edits-and-retention.csv)

## Review and next experiment

Keep the inline singleton and scan as internal controls for stable sparse owners and authored-record processing. Keep the mask and packed range as experimental memory baselines. A depth-wide index alone failed to match hierarchical point or full consumer times. Its observed scan crossover changed with query order and the populated-depth distribution. The packed range reduced live backing and partially recovered read latency, while rebuilding and retaining whole ranges was expensive. The full resolved array remains a useful read control for bounded, dense regions. The public explicit default and opt-in compressed hierarchy continue to serve existing callers.

Run a small consumer that uses the existing hierarchy and processes a genuinely active subset. Separate discovery, authored iteration, exact validation, publication and consumer work. Use its measured edit cadence and query volume to decide whether localized validation or compact branching deserves another isolated test. The current measurements are from static fields on one host and include a limited runtime-mode sample. The short point cases shifted under tiered PGO, while both indexed variants still took longer than compressed in the complete tracer replay. Regional masks and other windows would require their own workloads.

## Verification and reproduction

All 134 Release groups passed. The independent list oracle checked exact operation sequences and values against the experimental and hierarchical layouts, including deterministic edit replay and retained views. Public project-reference and compiled-binary consumers passed both guides, and the Godot 4.7.2 Mono headless viewer smoke passed. The benchmark campaign ran 162 primary workers with 120 distinct proof checksums, plus 42 frozen comparison workers and 57 matched observation pairs. The local-flow frozen ratios ranged from 0.950 to 1.105. The largest ratio came from the explicit established-context microbenchmark at 1.9 ns frozen and 2.1 ns current. Prevailing flow, public occupancy and wind retained checksum parity. [Validation metadata](evidence/ahff.2b/validation.json) · [Frozen comparisons](evidence/ahff.2b/frozen-controls.csv)

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
Set-ExecutionPolicy -Scope Process Bypass -Force
git worktree add --detach artifacts/frozen-ahff2b de90099eee0a5f6d37bced6afd6d952580e84e9a
dotnet build artifacts/frozen-ahff2b/benchmarks/Spatial.Benchmarks -c Release
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.2b.json -Suite Application,Runtime -Runs 3 -NoBuild -ReportPath artifacts/ahff.2b-workers.json
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.2b-frozen.json -Suite Application -Runs 3 -NoBuild -FrozenCheckout artifacts/frozen-ahff2b -ReportPath artifacts/ahff.2b-frozen.json
./scripts/Report-AHFF2B.ps1
./scripts/Check-AHFF0Integration.ps1 -Output artifacts/ahff.2b-integration/prevailing -RequiredOutput 'PASS independent compressed flow*'
./scripts/Check-AHFF0Integration.ps1 -Output artifacts/ahff.2b-integration/residuals -Guide docs/AHFF-Residuals-QuickStart.md -GuideChecks 7 -RequiredOutput 'PASS independent compressed flow*'
./scripts/Check-AHFF2AViewer.ps1 -SkipCaptures
```

The report script also accepts the archived raw gzip files via `-Workers` and `-Frozen`. The archives preserve per-worker timings, diagnostics, hashes and source fingerprints. [Primary raw workers](evidence/ahff.2b/ahff.2b-workers.json.gz) · [Frozen raw workers](evidence/ahff.2b/ahff.2b-frozen.json.gz)
