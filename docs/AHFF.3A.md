# AHFF.3A — Active local flow and immutable publication

AHFF.3A starts from accepted AHFF.2B at `97791a565c4bf665f1272af9e41324873b3b0d6a`. It uses the existing explicit and compressed local hierarchies for transient backing and keeps the AHFF.2B compact layout as an internal comparison. The primary fixture uses 16 m owners with 1 m normal detail. A configurable fixture uses 32 × 8 × 16 m owners with five refinements, and the tests exercise signed depth-30 addresses. The operating-band proposal informed the fixture dimensions. [Design Reference](../SPATIALLAB_DESIGN_REFERENCE.md) · [Adaptive Operating Band](SPATIALLAB_ADAPTIVE_OPERATING_BAND.md) · [AHFF.2B baseline](AHFF.2B.md)

## Implemented model

Each source has a writer-chosen ID, one aligned half-open influence cell, a finite direction vector, positive strength and a finite signed rate. The component holds one immutable authored view. `Advance(dt, edits)` applies ordered source commands and then evolves their final state. A command can replace a source's cell, direction, strength and rate or remove it. Binary64 evolution is `strength + rate * dt` per explicit step. A zero rate holds the source as represented but inactive. The model retires a source when its next strength is zero or negative, consistent with a nonnegative linear-strength model. It has no nonzero retirement threshold. The elapsed time must be finite and nonnegative and its sum must remain finite. Advancing zero seconds stages edits without evolving strength. Simulation step size controls when a decay crossing becomes observable. Split steps can round differently outside the binary-exact fixtures.

The source vector is the direction scaled by strength in binary64 and rounded to Float32. Sources sharing a cell accumulate in increasing ID order, with Float32 rounding and finite checks after every sum. A held zero aggregate needs no dynamic hierarchy record. The dynamic hierarchy resolves the applicable cell sums in increasing logical depth from zero. A nonzero dynamic result is added once to the authored result. This includes an authored absolute override or explicit calm. A zero dynamic result preserves the authored value bitwise. Movement changes the old and new influence cells, and overlapping contributors remain independently removable.

The writer maintains a set of nonzero-rate IDs and per-cell contributors. A staged edit copies only touched contributor collections. It resolves aligned coverage on placement and builds one final edit per changed cell at the publication boundary. The accepted hierarchy validates touched owners. A second traversal visits the union of applicable authored and dynamic routes in those owners to validate the composed Float32 prefixes. Both layers use the original owner partition. Affected owners without surviving dynamic backing can use the already validated authored result. This validates every joint prefix, including a prefix that finer operations fully replace.

`Publish()` builds and validates a new immutable dynamic view before a single reference write exposes the paired observation. Simulation can run through several steps between publications. An unchanged publication preserves observation identity and separately commits the writer clock. An invalid `Advance` leaves earlier pending steps intact. Failed publication reverts the pending writer state, touched cells and clock to the last successful boundary. Readers acquire once and can keep the observation indefinitely. Authored and dynamic views share untouched immutable backing across revisions. Each consumer selects point or quantized sampling at its own cadence.

The Godot **AHFF → Active Flow** tab runs this component with pause, step, publication, source editing, rate controls, and a comparison between current and held observations. The tracer view uses the existing periodic integration and shows where the dynamic contribution changes the authored result. Prevailing changes take effect on demo reset. [Independent quick start](AHFF-Active-QuickStart.md) · [Moving view](evidence/ahff.3a/viewer-moving.png) · [Held view](evidence/ahff.3a/viewer-held.png)

## Measurement design

The campaign compares known active-ID processing with full discovery by source scan, grouped and individual immutable edits, and the two supported hierarchy layouts. It includes an idle field, an isolated source lifecycle, a moving/dissipating three-source fixture with overlapping influence, clustered and scattered activity, and 11, 103 or 1,024 active sources out of 1,024 represented. The 8-step consumer replay includes 1,000 or 10,000 current tracers and a separate held consumer with one-tenth the population at half cadence. It samples actual velocities, integrates positions and verifies deterministic final trajectories. Publication every fourth step holds older velocity between updates, with fidelity measured separately from the exact replay of that cadence. Static authored replay, a bounded analytical list, and an isolated compact backing replacement are controls with their own costs.

Timing rows use isolated Release workers. Canonical batches include useful output and proof hashing. Pipeline counters and phase clocks come from separate instrumented updates. Mutation time includes hierarchy, validation and directory phases, and its allocation includes directory allocation. Staging and preparation have their own probes. Managed deltas come from eight constructed components with collected generations and caller inputs already held. Structural payload, retained graphs and process working set have separate measures. [Canonical timing](evidence/ahff.3a/timing.csv) · [Instrumented pipeline](evidence/ahff.3a/pipeline.csv) · [Memory](evidence/ahff.3a/memory.csv) · [Held-observation fidelity](evidence/ahff.3a/freshness.csv)

## Active updates and grouped editing

Times are medians of three workers with tiering off on a Ryzen 7 7800X3D and .NET SDK 11.0.101. The idle step and publication cost 57 ns with zero allocation or examined sources. A complete isolated introduction, strength change and retirement, with three observations and proof reads, took 5.97 µs and allocated 12.24 KiB. Its dynamic hierarchy returned to zero owners.

| Complete warm step and publication | Selective grouped | Comparison | What changed per step |
|---|---:|---:|---|
| 11 active of 1,024 resident | 9.69 µs | 25.86 µs full scan | 11 cells in one owner |
| 103 active of 1,024 resident | 110.50 µs | 123.67 µs full scan | 103 cells in two owners |
| 1,024 active of 1,024 resident | 803.45 µs | 784.19 µs full scan | 1,024 cells in 16 owners |
| 64 clustered | 65.84 µs | 111.33 µs individual | 64 cells in one owner |
| 64 scattered | 77.32 µs | 108.86 µs individual | 64 cells in 64 owners |

At the lowest active fraction, selective discovery examined 11 versus 1,024 sources. Both validated 64 dynamic operations in one affected owner. At full activity both examined the same population. Allocation was 17.7 KiB per step with 11 active and 1.63 MiB at full activity. Source discovery explained the difference at sparse activity. Grouping reduced the clustered case from 64 owner validation passes and directory replacements to one. The scattered case still required 64 owner validations, and grouping lowered the copied-entry total from 116 to 64 per step.

For the grouped clustered case, the first instrumented worker spent about 26.1 µs per step staging active changes, 7.9 µs replacing hierarchy paths, 6.1 µs preparing final edits, 1.7 µs on the strength calculation, 0.42 µs validating the dynamic owner and 1.26 µs validating composed prefixes. The same-owner individual case spent about 22.6 µs on dynamic validation and 6.2 µs on directory work. With all 1,024 sources active, staging took about 396 µs per step and the allocation probe attributed 1.20 MiB per step to `Advance`, including contributor copies and transaction scratch. Exact validation matters most when repeating the same work. Grouped staging and publication are the dominant writer-side costs in these fixtures. [Phase counters and allocations](evidence/ahff.3a/pipeline.csv)

The explicit layout completed clustered updates in 64.72 µs and compressed in 65.84 µs. Scattered compressed updates took 77.32 µs and explicit 80.88 µs, with roughly 12.5 KiB less allocation per compressed update. The isolated 64-cell compact backing change took 5.50 µs and 4,064 B versus 9.98 µs and 24,152 B for the hierarchy. That control starts from resolved edits and includes a proof read. The complete selective update also performs source staging and joint validation, and it uses the accepted layouts.

## Consumer cost and publication cadence

Initial validated point and 8,192-sample bulk costs were 20 ns and 0.131 ms in the idle field, 107 ns and 0.872 ms in the moving fixture, and 117 ns and 0.960 ms in the clustered fixture. The bulk operation includes the output checksum. The moving case's complete 10,000-tracer replay took 7.71 ms wall time and about 7.81 ms CPU time per replay from the batched process counter. The CPU counter is coarse for short cases. These are single-threaded headless timings.

| Eight-step replay, compressed | Every step | Every fourth step | RMS ending-position difference |
|---|---:|---:|---:|
| Moving, 1,000 current + 100 held tracers | 0.750 ms | 0.779 ms | 0.111 m |
| Moving, 10,000 current + 1,000 held tracers | 7.713 ms | 8.068 ms | 0.109 m |
| Clustered, 1,000 current + 100 held tracers | 1.249 ms | 1.151 ms | 0.041 m |
| Clustered, 10,000 current + 1,000 held tracers | 9.290 ms | 9.168 ms | 0.020 m |

The final-position error compares the current consumer with the every-step reference under periodic wrapping. In the moving fixture, fourth-step publication reduced seven actual publications to two and eleven final dynamic edits to four. Replay allocations fell from 34.0 KiB to 25.3 KiB. Keeping an older influence location changed which regions tracers sampled, and elapsed time rose. Point velocity error was 0.323 m/s RMS and 1.54 m/s maximum across 21,848 probes. The maximum final displacement was 0.542 m. In the clustered case, the velocity error was 0.093 m/s RMS and the maximum final displacement was 1.125 m as some trajectories crossed influence boundaries. The 1,000-tracer static controls took 0.430 ms moving and 0.456 ms clustered. Both retained and current consumers matched their own reference trajectories exactly at the selected cadence.

The three-source analytical list finished the 10,000-tracer moving replay in 5.61 ms with the same trajectories as every-step publication. Its initial construction plus 4,096 reads took 0.235 ms versus 0.407 ms for the materialized hierarchy. With 64 clustered sources, the analytical list led at 512 queries (0.077 ms vs 0.099 ms), and the hierarchy led at 4,096 (0.481 ms vs 0.495 ms). That brackets an observed crossover for this fixture. The analytical control uses bounded known-finite inputs and its own independently evolved snapshots. It provides a workload comparison with the full failure and validation contract measured on the hierarchy path. Limited tiered PGO trials changed absolute costs substantially and preserved the moving analytical advantage and sparse discovery ranking. [Freshness and trajectory evidence](evidence/ahff.3a/freshness.csv) · [Runtime mode](evidence/ahff.3a/runtime.csv)

## Backing and next experiment

| Compressed fixture, first memory worker | Managed live per producer and current view | Extra live with eight predecessors | Dynamic hierarchy payload | Managed live after removing sources and dropping predecessors |
|---|---:|---:|---:|---:|
| Idle | 0.87 KiB | 0.08 KiB | 0 B | 0.88 KiB |
| Isolated source | 2.72 KiB | 3.16 KiB | 83 B | 2.73 KiB |
| 64 clustered | 55.09 KiB | 37.84 KiB | 1.62 KiB | 40.86 KiB |
| 64 scattered | 59.94 KiB | 76.65 KiB | 4.53 KiB | 46.32 KiB |
| 11 active of 1,024 resident | 0.998 MiB | 14.59 KiB | 25.73 KiB | 0.704 MiB |
| 1,024 active of 1,024 resident | 1.035 MiB | 576.65 KiB | 25.73 KiB | 0.810 MiB |

Managed live deltas include producer collections and exclude the shared authored baseline supplied to all copies. The memory CSV records authored hierarchy, dynamic directory, source and active ID payload, staged-only live estimates, and worker peaks. For 1,024 resident sources, raw source payload was 88 KiB and the authored hierarchy used 1.64 KiB. Before first publication, staged live memory was about 0.93–0.96 MiB. The retired dynamic hierarchy had no records and the source, active, cell and undo collections retained their capacity. Explicit scattered history added 176.65 KiB live versus 76.65 KiB compressed. Worker peak working set was roughly 37–112 MiB across the first trials, including the process runtime and benchmark copies.

The next experiment should target selective writer staging. A large share of its cost comes from rebuilding touched contributor collections and recording rollback state. Test a simpler path for the common single-contributor cell while retaining grouped edits, exact overlap, rollback and historical reads. Use the complete clustered and scattered workloads plus a small analytical consumer as controls. The present evidence gives a narrower reason to revisit hierarchy packing or localized validation, especially where a workload makes many changes to one owner before it can group them.

## Verification and reproduction

All 138 Release groups passed, including independent list replay, signed and anisotropic bounds, depth-30 overflow and concurrent retained readers. Independent project-reference and binary consumers passed all three guides. Godot 4.7.2 Mono passed the existing and active AHFF headless checks, and both active views rendered. There were 69 primary workers, 65 distinct proofs, 42 frozen workers and 61 matching observation pairs. The largest frozen timing ratio was the prevailing quantized-position case at 25.7 ns frozen and 27.9 ns current. Local-flow controls ranged from 0.968 to 1.050 times frozen. [Independent integration](evidence/ahff.3a/independent-flow.json) · [Frozen observations](evidence/ahff.3a/frozen-controls.csv)

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
Set-ExecutionPolicy -Scope Process Bypass -Force
git worktree add --detach artifacts/frozen-ahff3a 97791a565c4bf665f1272af9e41324873b3b0d6a
dotnet build artifacts/frozen-ahff3a/benchmarks/Spatial.Benchmarks -c Release
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.3a.json -Suite Application,Runtime -Runs 3 -NoBuild -ReportPath artifacts/ahff.3a-workers.json
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.3a-frozen.json -Suite Application -Runs 3 -NoBuild -FrozenCheckout artifacts/frozen-ahff3a -ReportPath artifacts/ahff.3a-frozen.json
./scripts/Report-AHFF3A.ps1
./scripts/Check-AHFF0Integration.ps1 -Output artifacts/ahff.3a-integration/prevailing -RequiredOutput 'PASS independent compressed flow*'
./scripts/Check-AHFF0Integration.ps1 -Output artifacts/ahff.3a-integration/residuals -Guide docs/AHFF-Residuals-QuickStart.md -GuideChecks 7 -RequiredOutput 'PASS independent compressed flow*'
./scripts/Check-AHFF0Integration.ps1 -Output artifacts/ahff.3a-integration/active -Guide docs/AHFF-Active-QuickStart.md -GuideChecks 6 -RequiredOutput 'PASS independent active flow*'
Copy-Item artifacts/ahff.3a-integration/active/independent-flow.json docs/evidence/ahff.3a/independent-flow.json
./scripts/Check-AHFF3AViewer.ps1
```

The report script also accepts the raw gzip archives through `-Workers` and `-Frozen`. [Primary raw workers](evidence/ahff.3a/ahff.3a-workers.json.gz) · [Frozen raw workers](evidence/ahff.3a/ahff.3a-frozen.json.gz) · [Frozen comparisons](evidence/ahff.3a/frozen-controls.csv) · [Runtime mode](evidence/ahff.3a/runtime.csv) · [Validation metadata](evidence/ahff.3a/validation.json)
