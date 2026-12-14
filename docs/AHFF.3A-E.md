# AHFF.3A-E — Analytical crossover and sustained runtime evidence

This evidence pass starts at documentation alignment commit `40f34e28bc347dff532de13e193429a416858f50`. The accepted active-flow implementation and frozen control are `fe55eea15c7e2b832f6f55a43862f662049a36c7`. Both investigations use the existing source evolution and aligned-cell semantics. The materialized path retains its source validation, rollback, grouped immutable publication and acquired views. The analytical controls use the benchmark's bounded known-finite fixtures and publish read-only snapshots of pre-aggregated cell contributions. They provide numerical and read-lifetime parity for these cases. Their construction and update costs cover the fixture's analytical work with a narrower validation contract. [Accepted AHFF.3A report](AHFF.3A.md) · [Committed protocol](../benchmarks/ahff.3a-e.json)

## Workloads and measurements

The crossover uses twelve cases and three isolated workers per profile and case, with candidate order rotated across trials. It compares a flat analytical list, one benchmark-only analytical owner bucket, and the compressed hierarchy. One local case also checks the explicit hierarchy. Both analytical variants scan sources for evolution, aggregate same-cell contributors in ID order and compose cells by increasing logical depth. The bucket groups already-aggregated records by the existing owner address once at each publication. Its reader checks the applicable owner's records. The flat reader checks all cell records. The bucket adds no runtime provider or public API.

The unrelated-residency cases hold 64 local sources, 11 active sources, one queried owner, sample order and 4,096 queries per step fixed as other dormant sources bring total residency to 1,024 and 10,000. The overlap cases increase contributor count while keeping the same four nested influence cells. The distributed fixtures vary owner coverage and applicable work. Each replay builds the initial view, advances eight deterministic steps and samples the same positions after each step. Moving cases also integrate the same 256 tracers. An independent exact address oracle verifies outputs and bit-level replay checksums. Timings include construction, evolution, publication, sample output, proof hashing and integration when applicable. Point timing uses the first 4,096 or fewer precomputed probes. Separate instrumentation records phase costs and discovery work. Live backing uses collected managed estimates outside canonical timing, including eight every-step predecessors for each candidate and excluding the shared authored fixture. An analytical candidate count represents cell tests, with contributor counts reported separately.

The paced runtime matrix has six primary workloads at 20 or 60 Hz, with three independent 60-second workers each after five seconds of warm-up. The clustered case has a separate 512-sample reader on the same wall-clock cadence. Current-only and eight-predecessor full-activity cases run the same writer at 60 Hz. The moving fixture repeats placement, movement and retirement throughout the measurement. Simulated seconds advance in binary-exact 0.125-second increments independently of wall-clock cadence. The worker sleeps toward absolute deadlines and spins briefly at the end of its wait. Process CPU therefore includes pacing and diagnostics. Writer service timing starts at wake and ends after acquiring the new view and retaining the predecessor where selected. The last retirement removes sources, releases held views and samples the heap for five seconds without forcing a collection.

The console workers use workstation GC with concurrent collection enabled, tiered compilation and dynamic PGO enabled, and ReadyToRun enabled. GC collection counts and total pause duration use the runtime counters already present in earlier campaigns. A bounded runtime listener pairs GC or GC-preparation execution-engine suspension events with restart-completion events using the runtime timestamps. This measures blocking suspension intervals and excludes concurrent background work between them. Event sums and the runtime total can differ near window boundaries and by the scope of runtime accounting. The trace records clipped intervals, dropped or unpaired events, and collection counts. A separate three-worker 20-second tracing-off check is paired with the first 20 seconds of the traced full-activity held case to screen instrumentation overhead. Heap records distinguish a current managed estimate, last-collection heap and fragmentation, committed GC memory, and process working set. [Runtime GC event definitions](https://learn.microsoft.com/en-us/dotnet/fundamentals/diagnostics/runtime-garbage-collection-events) · [GC configuration](https://learn.microsoft.com/en-us/dotnet/core/runtime-config/garbage-collector)

The protocol flags writer p99 above 10% of the period (5.00 ms at 20 Hz, 1.67 ms at 60 Hz), a blocking pause above 2 ms, second-half post-collection live-heap slope above the larger of 64 KiB/min or 1% of the sampled heap per minute, and post-retirement managed estimates more than the larger of 1 MiB or 10% above pre-seed. The slope uses at least three distinct collection observations spanning 15 seconds. Retirement heap interpretation is conditional on collection coverage, especially gen2 after dropping views. Deadline counts separate slow execution from wake delay and late completion. The report also counts slow service intervals that overlap a traced suspension, which records timing coincidence. These screens are investigative targets on one console host. Godot's host, render traffic and frame pacing need their own confirmation in Sandbox.0.

## Analytical and materialized crossover

These are medians of the per-worker replay medians, in milliseconds, on a Ryzen 7 7800X3D with .NET 11. Each replay includes initial construction and eight update-and-sample steps. Query counts are per step. In the held moving fixture, 2,048 queries are served between scheduled publications. The explicit layout measured 14.41 ms in the 64-local, 4,096-query control.

| Fixture | Queries per step | Flat list | Owner bucket | Compressed |
|---|---:|---:|---:|---:|
| 3 moving | 512 | 2.38 | 3.32 | 2.71 |
| 3 moving | 65,536 | 17.64 | 38.06 | 27.92 |
| 3 moving, publish every fourth step | 512 | 2.40 | 3.27 | 2.68 |
| 64 local | 512 | 5.56 | 6.40 | 2.74 |
| 64 local | 4,096 | 10.70 | 14.90 | 15.29 |
| 64 local | 65,536 | 52.18 | 76.06 | 27.79 |
| 1,024 resident, same 64 local | 4,096 | 51.33 | 26.24 | 22.21 |
| 10,000 resident, same 64 local | 4,096 | 318.47 | 86.59 | 52.89 |
| 64 overlapping | 4,096 | 6.97 | 10.63 | 13.68 |
| 1,024 overlapping | 4,096 | 13.98 | 17.24 | 30.61 |
| 1,024 distributed, all active | 65,536 | 484.81 | 64.40 | 108.30 |
| 10,000 distributed, 100 active | 4,096 | 325.39 | 90.06 | 57.78 |

**Query and influence shape changed the ranking.** The three-source list led at both tested demands. In the 64-local case the list led at 4,096 and the hierarchy led at 512 and 65,536. These sampled reversals under tiered execution give workload-specific brackets. For the overlapping fixtures the mean applicable source count rose from 17.2 to 275.3 per probe, and both analytical readers still tested four cell records. The flat list's point cost on the final published frame was 402 and 421 ns. In the 1,024 overlapping replay the hierarchy spent about 17.05 ms advancing sources and staging contributors, compared with 3.84 ms for the list's evolution pass. Materialization can save repeated spatial evaluation while still carrying a larger producer cost.

**Unrelated residency separated search from maintenance.** All three local-residency fixtures produced identical outputs. The flat list examined 10,000 cells per probe at the largest size, and the bucket examined 64, with a mean of 0.51 applicable sources. Bucketing reduced complete time from 318.47 to 86.59 ms. It spent 57.66 ms rebuilding published buckets across eight updates. The selective hierarchy examined 88 active IDs over those steps, spent about 0.27 ms publishing and led the complete replay at 52.89 ms, including 34.56 ms of initial construction. Initial managed live backing at 10,000 resident sources was about 2.30 MiB for the list, 5.53 MiB for the bucket and 9.79 MiB for the hierarchy. Eight held predecessors added about 8.00 MiB, 33.84 MiB and 0.054 MiB respectively. High-residency cases can make either frequent analytical rebuilding or full hierarchy construction expensive.

**The real bucket advantage was workload-specific.** At 1,024 active distributed sources and 65,536 queries per step, the owner bucket reduced examination to one cell per sampled owner. It finished in 53.66–67.01 ms across workers versus 68.71–116.97 ms for the compressed hierarchy, with extra live history of about 3.56 MiB and 1.02 MiB respectively. At 10,000 distributed sources with sparse activity and fewer queries, rebuilding all analytical buckets cost more than localized hierarchy maintenance. These results justify retaining owner filtering as a benchmark control and reconsidering an analytical index when a consumer faces many irrelevant groups, frequent samples and tolerable publication and history costs. [Crossover trials and counts](evidence/ahff.3a-e/cross-trials.csv) · [Complete timing summaries](evidence/ahff.3a-e/cross-summary.csv) · [Instrumented phases](evidence/ahff.3a-e/cross-phases.csv)

Publishing every fourth step in the moving fixture produced 0.563 m/s RMS and 1.677 m/s maximum velocity error over 4,096 probes. Ending tracer displacement was 0.193 m RMS and 0.524 m maximum. The profiles matched their own cadence oracle bitwise, including tracer outputs. Held cadence remains a consumer fidelity choice. [Fidelity results](evidence/ahff.3a-e/fidelity.csv)

## Sustained writer and reader results

The table shows the range of per-worker values from the three 60-second trials in each case. The workers measured 1,200 updates at 20 Hz and 3,600 at 60 Hz. Allocation rate is process-wide. Gen2 counts are displayed alongside the observed pauses so that quiet workloads with little collection activity have their proper scope.

| Paced case | Writer median / p99 | Process allocation | Gen2 collections | Longest blocking pause | Late completions per trial |
|---|---:|---:|---:|---:|---:|
| Idle, 20 Hz | ≤0.001 / ≤0.001 ms | <0.01 MiB/s | 0 | 0 observed | 0 |
| 11 of 1,024 active, 20 Hz | 0.030–0.031 / 0.058–0.062 ms | 0.35 MiB/s | 0 | 0 observed | 0 |
| 64 clustered with a reader, 60 Hz | 0.071–0.074 / 0.115–0.121 ms | 5.41 MiB/s | 0 | 1.07–1.39 ms | 0–1 |
| 1,024 active, current only, 60 Hz | 0.796–0.819 / 1.632–1.965 ms | 97.66–97.67 MiB/s | 450 | 1.36–1.77 ms | 0 |
| 1,024 active, eight predecessors, 60 Hz | 0.788–0.819 / 15.880–16.225 ms | 97.68–97.69 MiB/s | 455–456 | 3.45–4.19 ms | 50–62 |
| Moving and retiring, eight predecessors, 20 Hz | 0.009 / 0.034–0.039 ms | 0.06 MiB/s | 0 | 0 observed | 0 |

The clustered reader acquired one observation per cycle and completed its 512 samples in 0.050–0.051 ms at p99. Its writer stayed within the service budget. Idle, sparse and moving cases saw zero collections of any generation during the measured interval. The clustered workers recorded seven gen0, one gen1 and zero gen2 collections each. The table uses .NET's cumulative generation counts, which include higher-generation collections.

At full activity, current-only exceeded the 1.67 ms service-p99 screen in two trials. The eight-predecessor case exceeded it in all three and spent 381–403 ms in runtime-reported total pauses, versus 257–269 ms current-only. It allocated almost the same bytes per update (about 1,666 KiB) and held 210,880 additional bytes of unique hierarchy payload at the measurement endpoint. Each retained worker had 63–73 blocking intervals above 2 ms. Between 112 and 160 slow writer intervals per retained worker overlapped a traced pause, out of 149–163 slow intervals. The largest measured blocking interval is smaller than the retained service tail. The overlap establishes a timing relationship and leaves the remaining service delay unexplained. In common 20-second windows, tracing-off p99 was 16.05–16.21 ms and tracing-on p99 was 15.40–16.37 ms. Wake-delay p99 was around 14 ms across paced cases and is reported separately from writer service. [Per-trial latency, allocation and collections](evidence/ahff.3a-e/sustained-trials.csv) · [Trace overhead](evidence/ahff.3a-e/trace-overhead.csv)

No traced worker reported dropped or unpaired suspensions. Paired intervals accounted for about 98–99% of the runtime total in the full-activity trials. Idle, sparse and moving trials had insufficient fresh collection samples for a heap slope. Clustered trials showed positive second-half slopes of about 0.36–0.38 MiB/min without a gen2 collection. Full-activity slopes had mixed signs, including one positive retained-history flag. These estimates depend on collection timing and survivor promotion. They provide a reason to instrument the real consumer and leave steady-state heap ownership open.

The moving workload naturally retired 150 disturbances per measured trial. Final cleanup removed all remaining sources and dynamic owners in every case, and the next update examined zero sources. Full-activity source and cell collections retained capacity for 1,931 entries. No paced worker collected during the five-second retirement observation window, so the remaining process-wide managed estimates cannot establish post-collection retention or recovery. Two tracing-off checks observed gen2 during drain, with managed estimates still above the pre-seed readings. A longer integrated test can distinguish retained capacity, other process allocations and recoverable garbage more clearly. [Retirement and memory records](evidence/ahff.3a-e/sustained-trials.csv)

## Verification and reproduction

All 138 Release correctness groups passed, as did the independent active-flow project and binary integrations. The 111 crossover workers covered 12 cases and matched independent frame proofs. Each worker also checked every sampled component bit in an instrumented replay. All 21 sustained workers passed current, retained or concurrent sample proofs as applicable. The 18 frozen workers matched all 29 paired observation checksums. The widest frozen median increase was 0.483 µs for the eight-query analytical setup case (1.76 to 2.24 µs). The active moving point control rose from about 110 to 111 ns. Sustained workers used the benchmark build with the sustained command before the crossover entry point was added. The accepted runtime and sustained measurement code stayed the same between builds. Both fingerprints are archived. [Validation metadata](evidence/ahff.3a-e/validation.json) · [Frozen timings](evidence/ahff.3a-e/frozen-controls.csv)

Carry the full-activity writer tail, blocking pause budget and retirement behavior into Sandbox.0 with its actual write frequency, held views, meshing, visual consumers and host GC. The analytical comparison supports an owner-filtered source control in that context if query demand warrants it. The sustained screen gives a concrete reason to measure staging and collection costs there. Provider selection and causal attribution remain open. Sandbox.0 remains the next implementation checkpoint.

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
Set-ExecutionPolicy -Scope Process Bypass -Force
./scripts/Run-AHFF3AE.ps1 -Mode Cross -NoBuild
./scripts/Run-AHFF3AE.ps1 -Mode Sustained -NoBuild
git worktree add --detach artifacts/frozen-ahff3ae fe55eea15c7e2b832f6f55a43862f662049a36c7
dotnet build artifacts/frozen-ahff3ae/benchmarks/Spatial.Benchmarks -c Release
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.3a-e-frozen.json -Suite Application -Runs 3 -NoBuild -FrozenCheckout artifacts/frozen-ahff3ae -ReportPath artifacts/ahff.3a-e/frozen.json
./scripts/Report-AHFF3AE.ps1
```

Run the two benchmark modes separately on an idle host. The report script accepts the archived gzip workers. Raw crossover results retain the individual replay samples and phase data. Raw sustained results retain individual writer and reader intervals, per-second memory records and recorded GC suspensions. [Crossover workers](evidence/ahff.3a-e/cross.json.gz) · [Sustained workers](evidence/ahff.3a-e/sustained.json.gz) · [Frozen workers](evidence/ahff.3a-e/frozen.json.gz)
