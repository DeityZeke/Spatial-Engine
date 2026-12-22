# ED.1B.3C.2 · Depletion and timing confirmation

**Recommend acceptance for experimental use with documented regressions.** The false depletion failure is resolved on the declared cases. Relative to 3C.1 the clearest costs are 1.90 µs per 64² T0 advance and 3.86 µs per dense restoration. Keep the protections. Stop for independent review before the [proposed foundation assessment](../PROJECT_MEMORY/FUTURE_RESEARCH.md#foundation-sequence).

[Plan](ED.1B.3C.2-plan.md) · [Starting owner](evidence/ed.1b.3c2/previous.txt) · [Original 3C](evidence/ed.1b.3c2/legacy.txt) · [Corrected output](evidence/ed.1b.3c2/corrected.txt) · [Evidence directory](evidence/ed.1b.3c2/)

Clean local main b5699e6bf59022757b8aef9a70f520ef2b1f93d9. 3C.1 was provisionally accepted subject to these controls. No supported core, game, historical code or historical evidence changes. All executable numerical changes are confined to [Inventory](../experiments/Environmental.Dynamics/Inventory.cs) at 99140e8. No promotion.

## Diagnosis

The predicted failure reproduced. One loss endpoint per unit-volume cell requested the entire mass over one second. Every rejected trial contained exactly zero airborne material. The exception was ArithmeticException (mass balance). The unchanged 3C.1 owner rolled back to time zero for initial inventory and one for the emitted case. The [shared C# control](../experiments/Environmental.Dynamics.Tests/Depletion.cs) ran against isolated unmodified assemblies.

| Section | g/cell | Sequential initial or post-fill mass g | Compensated removal minus sequential mass g | Corrected initial and lost g |
|---|---:|---:|---:|---:|
| 64² | 10.1 | 41369.59999999682 | +3.179593477398157e−9 | 41369.6 |
| 32² | 100.1 | 102502.40000000148 | −1.4842953532934189e−9 | 102502.4 |
| 96² | 1.1 | 10137.60000000176 | −1.7589627532288432e−9 | 10137.6 |
| 128² | 0.3 | 4915.20000000152 | −1.519765646662563e−9 | 4915.2 |

With T0/T2 and initial/emitted material, **3C.1 rejected 16/16 drains** after eight accepted fills. 3C and the candidate each accepted 40 advances including same-plan pre-drain continuations. 3C used matching sequential sums on both sides, so the same error cancelled. Its historical gross ledger still fails the [high-throughput test](ED.1B.3C.1.md). No reason to reinstate it.

### Decision

3C.1 improved the transfer reductions but still computed starting and post-transport air by ordinary addition. The old error was permissible relative to the filled mass. At depletion the expected and actual final masses are near zero and the unchanged 1e−9 g absolute term dominates. The discrepancy alone failed the gate.

Use the same compensated reduction of represented concentration × volume at initialization and on staged fields. Four independent lanes follow the [3C.1 audit precedent](ED.1B.3C.1.md#attribution) to shorten the serial dependency chain, with a compensated finish and scalar tail. Fold validation and the existing negative correction into the same scan. Sum initial and restored store reporting with compensation. The independent reduction of staged store differences remains authoritative. The ordinary staged store sum only sets the scale of the combined gate. Preserve endpoint checks, before/after buffers, exact accepted time and history-independent authorization. Same-plan Load reuses accepted air mass and starts fresh reporting. No extra array or pass.

An incremental change ledger would require another read of old concentrations and a separate strategy against drift in the reported absolute inventory. A reduction tree adds grouping and tail complexity. Reverting transfer accuracy, loosening depletion gates, truncating residues and mass redistribution were excluded. No claim of a timed comparison of these alternatives.

**Limits.** The mass gate is 1e−9 g + 1e−11 relative to the larger magnitude, the field comparison 1e−10 g/m³ + 1e−11 relative. Only previously allowed negative roundoff within 1e−12 g/m³ per cell can be corrected and reported. Compensation does not make sums exact or permutation invariant. At much larger scales even one representable spacing can exceed the absolute gate. A request which cannot change both physical endpoints remains unmet. A 1.5 g request that would actually debit 2 g at 10¹⁶ g still fails. Lifetime reporting may overflow outside double range without conferring physical authority. No new pressure, transport accuracy or unbounded-precision claim.

## Correctness

* [Additional controls](../experiments/Environmental.Dynamics.Tests/DepletionCycles.cs) cover 16 decimal advances across four 64² cycles including fresh reporting after each advance in the second owner. Uniform then mixed 100.1, 0.3 and 1.1 g cells, reversed and shuffled withdrawal IDs (seed 3233), 457312.4 g total emitted and removed. Zero peak discrepancy against rounded decimal expectations and zero final system residual.
* Another 37 advances include 33 × 31 with a three-cell tail, 2 m³, 0.25 s, both schemes, forward, reversed and shuffled (3232) IDs, 1/1024 to 10000 g, two partial drains and finite pickup to collection. Peak discrepancy zero. The near-drain retained exactly 2⁻³⁰ g in every cell, 9.527429938316345e−7 g total.
* Seeds 3200–3215 each exercise eight fill, collection, partial loss and final loss cycles, alternating T0/T2 across seeds. A four-cell loop with randomized rest, a sealed 0.5 g pocket and one solid cell share a section. Direct and repeatedly restored owners agree exactly despite retention and probes. 1024 accepted advances, 128 expected wrong-duration rejections after staging, no unexpected failures. Peak physical and independent decimal combined discrepancies both zero in these small binary-exact cases. These checks bound accounting, not dispersion error.
* Retained 100 × 100 randomized controls peaked at 1.9984e−14 g mass error and 9.9921e−16 g/m³ concentration error. Five 100,000-step runs, strict duration bounds, rollback, retry, overflow and ±1e−7 g injected air, partner and external balance faults passed. Historical failures were exercised separately from timing.
* [89 smoke and dust times](evidence/ed.1b.3c2/compare.txt) matched serialized cells, stores, transfers, times and crossings exactly. The historical sample was rebuilt and checked against the stored HTML. Single and combined runs still agree. Derived air totals shifted by at most about 6e−15 g in parsed output. Budget changes stayed below 1e−14 g. Both pockets retained 0.5 g. The final smoke filter and dust deposit held 0.4 and 7.801579530010218 g respectively.

## Timing design

**First positions missed the bias.** [Independent order checks](../scripts/ED1B3C2/Order.ps1) reproduce the inherited 14-job expression. For fixed1 the recorded 3C.1 order had old before new 12/12. For dense it was 0/12. The subsequent patch gave fixed1 three first slots per lane and **9/12** old before new. A cyclic shift usually leaves adjacent lanes in their original relative order.

The [frozen schedule](evidence/ed.1b.3c2/measure/schedule.csv) pairs every cyclic offset with its reverse. Each of the three ordinary workers and the separate pinned worker independently gives each lane two visits to every position. Each pair gets 3/3 or 4/4 relative order in that worker. The ordinary group therefore gives 9/9 or 12/12. First encounter (−1) and warm-up (0) are separate. [Preflight](evidence/ed.1b.3c2/measure/order.txt) covers every worker, job, lane and position. [Postflight](evidence/ed.1b.3c2/measure/confirmed.txt) checks execution against all 2,240 rows and verifies the separate arithmetic probes.

[Three Git identities and source blobs](evidence/ed.1b.3c2/measure/revisions.txt) compile into isolated Release assemblies from 6593d58 (C), b5699e6 (C1) and 99140e8 (C2). Only assembly names change inside exported control projects. The same [lane](../scripts/ED1B3C2/Lane.cs) is compiled against each. Bare uses current Scalar on fixed and coarse workloads. ScalarFlux is identical in all three. Every trial checks weighted output including observations and actual ending stores across lanes. The new binary-exact cases also require exact expected final cells and stores. Failed decimal controls provide correctness evidence only.

* The original 160-step workloads use 32² T2 with 37.5 m spacing and seconds, or 64² T0 with 1 m and 1 s. Each fixed or sparse job has 1/2/4/8 owners sharing one motion. Sparse has two episodes per owner. Dense has 2,048. Swap reverses on each replacement. Observe publishes 20 frames, reads 20,480 samples and loads the last frame 128 times. Retain also keeps all 20 frames live through the loop.
* New unit-cell workloads run 16 one-second steps at rest. Empty removes 10.125 g per 64² cell in sixteenths. Near leaves 2⁻¹⁶ g per cell. Collect transfers the same 10.125 g to finite accounts on 32². Mixed combines emission, pickup, collection and permanent loss on 32². Cycles alternates eight releases and drains of 10.125 g per 32² cell. It scans 16 scheduled episodes per cell per step with just one active.
* Total covers construction, movement, hot updates, requested publication, reads and loads. Shared input creation, episode descriptor conversion, checksums and logging are outside. The retained history is touched after timing to prove lifetime. Stage medians are inclusive diagnostics and cannot be added to a canonical run. CPU is process time with coarse timer granularity. Raw per-trial zeros are possible. CPU means use ordinary measured windows. Elapsed and stage summaries use the median of the three ordinary worker medians.
* Screen both hot and complete times. A direction must exceed 5% and 2 ns per owner advance in every worker. Within-worker max/min over 1.25 or ordinary median spread over 1.15 leaves the result inconclusive. Report all measurements regardless. [Raw data](evidence/ed.1b.3c2/measure/) includes cold rows, warm-up, CPU, allocation, GC and worker settings. [Stage and storage summary](evidence/ed.1b.3c2/measure/summary.csv) · [Worker medians](evidence/ed.1b.3c2/measure/medians.csv) · [All pair comparisons](evidence/ed.1b.3c2/measure/pairs.csv).

### Historical comparison limits

[Stored totals](evidence/ed.1b.3c1/history.csv) distinguish original 3C results, 3C rebuilt for the last 3C.1 pass and that pass's candidate. Earlier schedule bias and process differences preclude longitudinal speed claims from these columns alone. Instrumented 64² in the original campaign used separate busy short processes. Earlier signed 3B.1 and older Smoke/Carrier partition workloads use different semantics and work counts. Preserve the proven 3C.1 local gates, four independent compensated lanes and the historical control strategy. No dependency on archived numerical implementations was introduced.

## Matched results

One campaign, no timing rerun. 30.52 cumulative worker seconds on a Ryzen 7 7800X3D, Windows 10.0.19045, SDK 11.0.101 and .NET 11.0.1 workstation GC, 2 GiB managed limit per process. Same recorded CPU, OS, runtime and GC mode as stored runs. Historical compiler identity is not inferred from runtime version. Fourth worker disables tiering, PGO and ReadyToRun. Peak process working set 79,769,600 B. The initial correctness-only preflight caught a collector incorrectly mapped to pickup in the new harness. The mapping was fixed and verified before the frozen schedule and first timing.

**Dense result.** All four workers put C1 behind C by 9.85%, 12.19%, 15.50% and 11.48% pinned. The median +12.72% supports the previous +11.90% direction. Worker 1 ranged from 7.4365 to 9.9467 ms (1.34×), so the exact C1 regression remains inconclusive by plan. C2 versus C exceeded both gates without that instability (+13.98%, pinned +12.89%). The additional C2 versus C1 difference of +1.12% was mixed and unstable. No basis to attribute the entire dense cost to the depletion correction.

### Complete elapsed milliseconds per run

C is 3C, C1 is 3C.1 and C2 is this correction. Stored C1 is the previous final rerun. Percent changes use unrounded rebuilt worker summaries. S means slower in all workers beyond both thresholds, B below the screen, M mixed. **? overrides the letter and means inconclusive due to instability.** Profile and audit are instrumented.

| Job | Stored C / C1 | Rebuilt C | Rebuilt C1 | C2 | C1 vs C | C2 vs C | C2 vs C1 |
|---|---:|---:|---:|---:|---:|---:|---:|
| audit | 6.024 / 2.970 | 3.024 | 3.043 | 3.339 | 0.6% M | 10.4% S | 9.7% S |
| coarse | 2.967 / 2.966 | 2.924 | 2.910 | 3.214 | -0.5% M | 9.9% S | 10.4% S |
| collect | – / – | 0.289 | 0.342 | 0.360 | 18.2% S? | 24.5% S? | 5.3% B? |
| cycles | – / – | 3.912 | 4.024 | 4.095 | 2.9% M? | 4.7% B? | 1.7% M |
| dense | 7.022 / 7.918 | 6.808 | 7.675 | 7.760 | 12.7% S? | 14.0% S | 1.1% M? |
| empty | – / – | 0.999 | 1.110 | 1.336 | 11.1% B? | 33.7% S? | 20.3% S? |
| fixed1 | 4.298 / 4.235 | 4.108 | 4.140 | 4.177 | 0.8% M? | 1.7% B | 0.9% B? |
| fixed2 | 8.640 / 8.561 | 8.306 | 8.337 | 8.430 | 0.4% B | 1.5% B | 1.1% B |
| fixed4 | 17.535 / 17.378 | 16.755 | 16.874 | 17.141 | 0.7% M | 2.3% B | 1.6% B |
| fixed8 | 35.270 / 35.204 | 34.312 | 34.472 | 35.276 | 0.5% M | 2.8% B | 2.3% B |
| mixed | – / – | 0.990 | 1.119 | 1.146 | 13.0% S? | 15.8% S? | 2.5% B? |
| near | – / – | 0.920 | 1.048 | 1.108 | 13.9% S? | 20.5% S? | 5.8% B? |
| observe | 4.418 / 4.473 | 4.323 | 4.319 | 4.349 | -0.1% M? | 0.6% B? | 0.7% B? |
| profile | 7.475 / 8.431 | 7.285 | 8.067 | 8.724 | 10.7% S | 19.7% S | 8.1% S |
| retain | – / – | 4.280 | 4.287 | 4.343 | 0.2% B | 1.5% B? | 1.3% B? |
| sparse1 | 4.322 / 4.193 | 4.119 | 4.174 | 4.198 | 1.3% M | 1.9% B | 0.6% B |
| sparse2 | 8.665 / 8.555 | 8.297 | 8.329 | 8.511 | 0.4% M | 2.6% B | 2.2% B |
| sparse4 | 17.513 / 17.347 | 16.860 | 16.929 | 17.303 | 0.4% M? | 2.6% B? | 2.2% B? |
| sparse8 | 35.474 / 35.199 | 34.248 | 34.590 | 35.057 | 1.0% M | 2.4% B | 1.4% B |
| swap1 | 5.420 / 5.386 | 5.521 | 5.859 | 5.321 | 6.1% M? | -3.6% M? | -9.2% M? |

Bare C2 Scalar took 3.960, 8.036, 16.156 and 33.156 ms for fixed 1/2/4/8 and 2.298 ms for coarse. It omits inventory staging and accounting. C2 fixed and sparse costs scale approximately with active owners. There is no fixed-volume world scaling claim. The apparent saving in swap1 is inconclusive. C1 and C2 have identical Movement source and the changing-motion job had unstable replacement times.

### Attribution and trade-offs

* **64² T0.** C1 → C2 2.9104 → 3.2136 ms, +10.4% or 1.90 µs per advance. The instrumented audit and commit rose 0.4969 → 0.8025 ms per run, with transport 2.372 → 2.387 ms. Higher precision has a visible cost in cheap donor updates. Retain it for inventory. Bare remains available for clients without finite supplies and balances.
* **32² T2 dense.** C → C2 adds 0.952 ms total or 5.95 µs per advance. Hot 6.646 → 7.585 ms, +2.87 ns per scheduled endpoint including all hot work. The instrumented dense stages below identify where the cost occurs. Times include local work and any instrumentation effects. Audit includes concentration validation, independent store balance and transactional commit. Staging includes copy and request integration. Component medians cannot be added to reconstruct a separately measured complete run.
* **Dense restoration.** The new reduction of initial stored mass also runs during Load. At 2,048 endpoints, 128 repeated loads rose 0.2748 → 0.7695 ms from C1 to C2, about 3.86 µs extra per load. This is the main reason for the profiled total increase. Sparse C2 loads took 0.0089 ms for all 128. Dense restoration warrants separate cost review if it becomes frequent. Retain the accurate initial diagnostic instead of reviving sequential sums.
* **Depletion.** Complete empty and near totals are noisy. Hot C → C2 was +29.5% and +28.4% respectively. Hot C1 → C2 was +7.45% and +8.49%, with pinned changes of +3.27% and +4.41% below the threshold. Cycles spends 2.163 ms of 4.095 ms in setup and examines 262,144 scheduled entries for 16,384 active contributions. Avoid interpreting its per-active figure as pure transfer time.

| Dense profile stage, ms | C | C1 | C2 |
|---|---:|---:|---:|
| Staging and overlap | 0.525 | 0.526 | 0.512 |
| Release | 0.733 | 0.895 | 0.996 |
| Collection | 0.933 | 1.296 | 1.428 |
| Transport | 3.952 | 3.983 | 3.991 |
| Audit and commit | 0.444 | 0.621 | 0.694 |
| Publish / read / load | 0.034 / 0.103 / 0.273 | 0.037 / 0.103 / 0.275 | 0.036 / 0.103 / 0.770 |

[Diagnostic probes](evidence/ed.1b.3c2/measure/probe.csv) extract only the candidate exchange loop into a private executable. No ablated result advances an owner. Each disposable calculation includes amount evaluation, finite partner arithmetic, bounds and tentative writes at 327,680 visits, using fixed store inputs without full commit or transport. Pinned medians were 1.675 ms plain, 2.375 ms with represented endpoint validation, 1.706 ms with compensated sums alone and 2.449 ms with both. The incremental checked-only cost was 0.700 ms versus 0.030 ms for sums alone. Interactions prevent exact allocation of total cost. Ordinary probes were unstable (up to 8.03× within a worker). Treat the pinned ranking as diagnostic evidence only. Finite accounting is included in collection and audit, without a separate causal estimate for each array or copy. The evidence favors keeping the checks. The localized four-lane reduction avoids a single long dependency chain. No claim of a measured gain over a serial alternative.

### C2 work and storage

| C2 job | Hot µs/owner advance | Hot ns/active endpoint | CPU mean ms/run | Total allocation B | State + diagnostics B | Scratch B | Held payload B |
|---|---:|---:|---:|---:|---:|---:|---:|
| coarse | 19.80 | – | 2.60 | 165344 | 32824 | 65536 | 0 |
| collect | 18.54 | 18.11 | 0.00 | 323528 | 41016 | 81920 | 0 |
| cycles | 115.22 | 112.52 | 6.08 | 3645088 | 532536 | 573440 | 0 |
| dense | 47.41 | 23.15 | 10.42 | 577808 | 73784 | 114688 | 0 |
| empty | 52.49 | 12.81 | 2.60 | 1181592 | 163896 | 196608 | 0 |
| fixed1 | 26.02 | – | 3.26 | 75200 | 8248 | 49152 | 0 |
| fixed8 | 27.52 | – | 35.16 | 484448 | 65984 | 393216 | 0 |
| mixed | 47.89 | 11.69 | 0.00 | 1093404 | 139320 | 180224 | 0 |
| near | 52.17 | 12.74 | 0.87 | 1181592 | 163896 | 196608 | 0 |
| observe | 26.29 | 13146.56 | 6.08 | 243168 | 8312 | 49216 | 8224 |
| profile | 47.53 | 23.21 | 9.55 | 1399728 | 73784 | 114688 | 40960 |
| retain | 26.26 | 13129.38 | 2.60 | 243352 | 8312 | 49216 | 164480 |

Hot cost divided by active visits includes transport and audit. CPU means are coarse over short processes. Zero means no sampled CPU tick in those windows. First fixed setup and motion construction took 4.7 and 7.3 µs, dense setup 155.6 µs. Swap spent 1.367 ms constructing and reversing 160 motions. Sparse observation took 13.15 µs publishing and 103.55 µs reading. Keeping 20 sparse frames added 184 B of reference-array allocation over observe, with identical publication allocations of 167,200 B.

**Zero measured hot managed bytes across all owner and bare lanes.** No C2 persistent, scratch, per-cell, per-endpoint, movement or snapshot payload additions over C1. C1's 56 B per owner and 16 B per movement remain relative to C. State excludes headers, plan payload and shared face arrays (16,384 B at 32² or 65,536 B at 64²). Plan payload ranges from zero to 786,432 B for cycles. Allocation includes headers and construction, unlike payload. Across measured windows, 136 collections at each generation and 27.379 ms summed pause. All 72 measured cycles windows included a gen2 collection. This contributes to uncertainty on allocation-heavy jobs. No forced collections or discarded outliers.

## Verification and disposition

[Verification extracts](evidence/ed.1b.3c2/verification.txt) · [Headless game replay](evidence/ed.1b.3c2/windward.txt)

Release clean exports, sample and current tests passed, including a final export after the additional repeated decimal test. A local test rebuild encountered the active historical verifier's DLL lock. The isolated build and final clean export passed without interrupting verification. The historical run used 99140e8 for the current numerical sources. Recovery verified 1,283 hashes, 73 frozen island fingerprints, manufactured and intermediate controls, prior physical and accounting comparisons, 132 sections (4,044 frames) and 80 island records outside timing. Ordinary and full repository verification exited zero including 190/190 groups and Next proof and concurrency. Isolated Windward Debug build and Release headless replay passed. No game launch or player saves. No unavailable requested verification. The archived and live runs finished before timing.

Local commits before the report include 3ba9913 plan, c84238b reproductions, 99140e8 correction, 76337f7 frozen schedule and harness, b8a8c74 additional tests and analysis, ab82f5c replay and aee6b98 verified timing evidence. No concurrent source edits observed. Follow the [engine direction](../PROJECT_MEMORY/ENGINE_DIRECTION.md) and [decisions](../PROJECT_MEMORY/DECISIONS.md). Windward remains an independent active consumer. No architecture review, migration or new environmental capability started.

## Reproduction

PowerShell at the repository root with a fresh ignored destination. Each verification should exit zero. The historical C# control explicitly reports predicted rejection rows. Run timing alone after verification. The build-only command freezes and verifies the schedule, exercises equal outputs and writes no performance rows. Execute uses the same build once. Analysis independently rechecks the actual order.

```powershell
$b='artifacts/review-ed3c2'
$s='scripts/ED1B3C2'
$a='experiments/Environmental.Dynamics'
New-Item -ItemType Directory $b
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Control.ps1" -Revision 6593d58 -Output "$b/legacy"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Control.ps1" -Revision b5699e6 -Output "$b/control"
powershell -NoProfile -ExecutionPolicy Bypass -File "$a/Verify.ps1" -CleanExport -Output "$b/clean"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/ED1B3C1/Control.ps1 -Output "$b/original"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/CompareReplay.ps1" -Root $b
powershell -NoProfile -ExecutionPolicy Bypass -File "$a/Verify.ps1" -History -Output "$b/history"
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Output "$b/repository"
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Full -Output "$b/full"

git archive --format=zip -o "$b/game.zip" HEAD -- Directory.Build.props global.json games/Spatial.PlayableWorld src/Spatial.Core.Next src/Spatial.Core/CellRayStepper.cs src/Spatial.Objects src/Spatial.Volumes src/Spatial.Observations experiments/Environmental.Dynamics tests/Windward.Replay
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path "$b/game.zip").Path,(Join-Path (Resolve-Path $b).Path 'game'))
$project="$b/game/games/Spatial.PlayableWorld"
dotnet build "$project/Spatial.PlayableWorld.csproj"
dotnet run -c Release --project "$b/game/tests/Windward.Replay" -- "$project/.godot/mono/temp/bin/Debug"

powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Measure.ps1" -Revision 99140e8 -BuildOnly -Output "$b/measure"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Measure.ps1" -Execute -Output "$b/measure"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Analyze.ps1" -Dir "$b/measure"
```
