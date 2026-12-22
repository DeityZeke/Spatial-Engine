# ED.1B.3C.1 · Reliable conservation and simulation intervals

**Recommend acceptance for experimental use with a dense workload cost.** Both predicted failures reproduced in C#. Identical physical continuations now agree across diagnostic histories. A shared movement works at common game rates within a declared precision horizon. The provisional measurement showed about 6 µs extra per dense hot update in this test. Retain the cheaper bare scalar option.

[Plan](ED.1B.3C.1-plan.md) · [Engine capability map and proposed doorway proof](ED.1B.3C.1-capabilities.md) · [Test output](evidence/ed.1b.3c1/corrected.txt) · [Historical comparisons](evidence/ed.1b.3c1/history.csv)

Started from clean local main 5ab4c61195032f31aef3e787db0a89755a607df5. Compared with reviewed 6593d586627f88fec0bb05bcc32d85714ecd0265, the inventory, section motion and scalar flux sources were unchanged. Preserve PW × ED.0A HeatPair, energy tests and game access. Plan 34f9884, reproducer 204e515, correction 8fcae3d, harness 1adbc07, final numerical source dde89dc, continuation tests 6742963 and paired data b4795ee. The 586846b control in the old harness predates Inventory.

## Actual baseline and corrected balances

[Unmodified owner output](evidence/ed.1b.3c1/baseline.txt) · [Executable control](../scripts/ED1B3C1/Control.ps1) · [Shared regression](../experiments/Environmental.Dynamics.Tests/InventoryRegression.cs)

1. On flat 32², unit m³, T0 at rest, each second releases 0.3 g, collects 0.1 g and loses up to 0.2 g per cell. The old owner rejected step ten with ArithmeticException (mass balance) alone, when publishing, and under probes. At 9 s each collector held 0.8999999999999999 g and air was empty. Trial air was still zero, tentative store 0.9999999999999999 g. Sequential gross sums 3072.000000000402 and 3071.9999999990323 g implied a fictitious residual of −1.36969902087003e−9 g. The accepted clock and counters stayed at nine. Loading the 5 s frame into either owner passed ten and failed at 15. The physical trajectory had no reason to change.
2. At rest and in a 0.5 m/s closed circulation the old duration check threw ArgumentException before staging on the third additive and indexed step. Actual durations for nominal 0.1, 0.2, 1/30, 1/60 s were 0.10000000000000003, 0.20000000000000007, 0.03333333333333334 and 0.01666666666666667 s. Dividing integer deadlines separately gave 0.09999999999999998 and 0.19999999999999996 s. At 200 ms cadence 0.5 g already present should reach 2 g at 600 ms. Other failed third steps had zero demand. Binary 0.25 passed.

All five corrected dense lanes reached 20 s. At ten, against independent integer tenths, emission was 3072 g, collection 1024 g to precision, loss 2047.9999999999998 g, airborne zero. Local residuals accumulated to 0 g for air and −1.7053e−13 g combined. Every field, store and accepted amount was checked against the appropriate interval. At 20 s the uninterrupted system residual was 3.41e−13 g.

### Commit contract

[Inventory](../experiments/Environmental.Dynamics/Inventory.cs) stages concentration, stores and per-event reporting. Preserve release before withdrawal, lower ID first in each phase, rate × overlap, actual available mass and finite capacity. For an accepted amount check both represented air change (after converting through cell volume) and the opposite finite endpoint against that amount. If either cannot change, leave both untouched and report unmet. Detect a materially wrong represented change even with a very large unrelated balance.

Use compensated gross sums **within this step**. With A for air, S for endpoint stores and Δ for staged minus committed, check

* A′ against A + (released − removed).
* ΔA + ΣΔS − (external additions − permanent losses) against zero, independently reading both store buffers. Pickups and collections affect the air ledger. They are internal to the combined balance.

Residual limits remain 1e−9 g + 1e−11 times the larger magnitude of expected and actual for the corresponding mass, including a local amount check at each changed endpoint. Keep the 1e−10 g/m³ + 1e−11 relative test and report any negative correction within 1e−12 g/m³ per cell. No global rescaling. Reject invalid physical arithmetic before commit. The audit shares the existing store scan. Staged buffers and attempted profiling may change on rejection. Accepted arrays, substance ledger, cutoffs and clock do not.

Budget gross columns and both signed residuals now sum accepted per-step terms with compensation since initialization or Load. Residuals need not equal a subtraction of rounded lifetime totals. Requested and accepted per-event diagnostics remain ordinary double sums. At extraordinary cumulative demand they can overflow and subtraction for unmet can become undefined. Such diagnostics are unavailable beyond range. Individual request overflow still rejects. A same-plan physical snapshot keeps time, air, stores and cutoffs. Load starts new reporting, including compensation. The exact immutable plan and the caller's future motion schedule remain necessary. No durable inventory format.

[Negative and long controls](../experiments/Environmental.Dynamics.Tests/IntervalChecks.cs) detected ±1e−7 g artificial air, external and finite partner errors even when the air ledger agreed, including every position across two groups of four and a tail. A 0.1 g pickup against 10¹⁶ g was wholly unmet. A 1.5 g request would debit 2 g and credit 1.5 g. Both attempts failed transactionally. Retirement of the bad input allowed retry. Also exercised overflow after staging, exhausted and partially full stores and a near-balanced source.

### Accepted time

[StepInterval and Movement](../experiments/Environmental.Dynamics/SectionGrid.cs) are internal. Inventory owns accepted seconds. Caller supplies the next half-open [start,end) and one immutable movement on that exact grid. Start must equal accepted time, including after load. Reject nonfinite, empty, reversed, repeated, skipped, overlapping or unresolved intervals. Split at movement changes. One set of copied and validated faces can serve multiple compatible owners.

* Prefer `StepInterval.Fixed(i,dt)` for contiguous zero-based indexed endpoints i·dt and (i+1)·dt. Use explicit accepted start and external end for variable intervals. A millisecond client can map each absolute deadline once using `endMs / 1000d`. Keep a consistent convention across events and motion changes. Repeated addition can accumulate drift. No timestamp snapping.
* Let u be the spacing to the next larger double at end. Each rounded indexed product contributes at most u/2 for nonnegative increasing times. The first difference starts at zero, later nearby endpoints subtract exactly by Sterbenz's lemma. The precision cap keeps useful indices far below 2⁵³. Require |(end−start)−nominal| ≤ u and u ≤ nominal/2²⁰. This also defines admission for explicit deadlines. It does not promise arbitrary conversions or independently rounded schedules will agree. A one-spacing difference is a distinct accepted duration. Even one spacing of error in the authoritative start is forbidden.
* At nominal 0.1 s, a start of 2²⁸ s passes, 2²⁹ s fails resolution and 2⁵³ s cannot advance. An external clock such as Windward's 10¹² ms maximum can outlive that horizon. A future long-lived adapter must choose a supported epoch and consistently translate all events, or define a new clock contract. Do not silently reset accepted time.
* Apply end−start to transport and the same endpoints to overlap, reporting and commit. Recheck peak donor outflow × duration ≤ 0.85 and peak absolute divergence × duration ≤ 1e−10. Test one- versus two-spacing deviations, including the one-spacing longer CFL failure. Bare Scalar still uses nominal time. Heat or local clients could consume the interval without adopting a shared scheduler.

The 10 g/s [0.35,0.55) pulse supplied 2 g across five schedules. Adjacent doubles, pre/mid saves, retirement, 100 → 200 → 100 ms, reversal, delayed consumption and short final intervals passed. Accurate mass does not give substep arrival accuracy. All accepted input is staged before whole-step transport. Compare trajectories only for matched subdivisions.

| 100,000 indexed T0 steps each, 2.5 m³ | Peak airborne g | Peak store error g | Peak reported added error g |
|---|---:|---:|---:|
| 100 ms | 5.55e−17 | 1.82e−12 | 7.28e−12 |
| 200 ms | 1.11e−16 | 3.64e−12 | 1.46e−11 |
| 1/30 s | 1.39e−17 | 4.55e−13 | 1.82e−12 |
| 1/60 s | 6.94e−18 | 2.27e−13 | 9.09e−13 |
| 250 ms | 0 | 0 | 0 |

The second owner reloaded every 997 steps with alternating fresh and same-owner loads. Exact fields and stores agreed. Another 120-step test per T0/T2 with circulation and competition compared direct, heavy reads and restore every step, checking pulse overlap in hundredths, consumption, cutoffs and local reporting. Random 100 × 100 controls peaked at 2.00e−14 g mass and 9.99e−16 g/m³ concentration error.

[Replay comparison](evidence/ed.1b.3c1/compared.txt) found the rebuilt old JSON embedded verbatim in the stored HTML. For both substances at all 89 times serialized data outside Budget matched exactly. Sealed 0.5 g each, smoke collected 0.4 g, dust deposited 7.801579530010218 g, dust east/west 13.729314213069705 / 5.010319433793715 g. Budget changes were around 1e−14 g or less. Separate decimal re-sums from parsed captures were within 5e−15 g. These last figures describe reporting precision.

## Performance and memory

[Initial raw pass](evidence/ed.1b.3c1/measure/) · [Corrective pass](evidence/ed.1b.3c1/rerun/) · [Worker changes and flags](evidence/ed.1b.3c1/rerun/pairs.csv) · [Three-way stage and byte table](evidence/ed.1b.3c1/history.csv)

5ab4c61 and each numerical candidate were archived independently, compiled as Previous and Dynamics, and addressed by separate aliases in a single Release executable. Identical lane code checked weighted field/read checksum and stored sum at runtime. Each row covers 160 accepted steps. 32² T2 uses 37.5 m pitch and seconds, 64² T0 uses 1 m and 1 s. Sparse has an emitter and collector per quantity, dense one pair per cell. Swap rebuilds motion each step, reversing after the first. The failed original trajectories are excluded. Total covers setup through loads, excluding generation of shared inputs, conversion of episode descriptors, checksums and logging. Hot covers Advance. Stage medians overlap the totals and are not additive.

Ryzen 7 7800X3D, Windows, .NET 11.0.1 workstation GC, 2 GiB managed limit per worker. Each pass used three ordinary processes and one with tiering, PGO and ReadyToRun off. CSV rep −1 first encounter, 0 warm-up, 1–3 measured. Use median of three ordinary worker medians and show fourth separately. Screen >5% and >2 ns per owner step in all four. Mark instability above 1.25 within or 1.15 across ordinary workers. 32.71 worker seconds across both passes, peak process working set 82,583,552 B. No concurrent heavy game verification. Measured windows summed to 8/8/8 generation counts per pass and 5.426 / 5.487 ms pause across lanes. Pauses may reflect earlier work. Process CPU is coarse at these durations.

**Order limitation.** Raw order review found that job rotation cancelled the inherited lane offset for two-lane workloads. Dense and sparse always ran candidate first. Four-lane jobs also lacked full counterbalancing. Treat direction and size as provisional even where the numerical screen flagged a slowdown. The two passes exhausted the allowed corrective rerun. 4f3d337 separates lane order from rotated loop position for future measurements. [Untimed order preflight](evidence/ed.1b.3c1/order-check.txt) verified 6/6 or 3/3/3/3 first positions over 12 measured slots per job. No new timing claims from that correction.

| Workload | Stored 3C total ms | Rebuilt → corrected total ms | Change | Pinned | Hot ms before → after | Total screen |
|---|---:|---:|---:|---:|---:|---|
| Fixed 1 | 4.2981 | 4.2450 → 4.2354 | −0.23% | −0.82% | 4.2273 → 4.2148 | Mixed |
| Fixed 2 | 8.6401 | 8.5760 → 8.5614 | −0.17% | −0.19% | 8.5561 → 8.5099 | Mixed |
| Fixed 4 | 17.5348 | 17.3052 → 17.3783 | +0.42% | +3.39% | 17.2753 → 17.2877 | Mixed |
| Fixed 8 | 35.2698 | 35.0965 → 35.2041 | +0.31% | +2.29% | 35.0434 → 35.0725 | Mixed |
| Sparse 1 | 4.3220 | 4.2450 → 4.1931 | −1.22% | −0.70% | 4.2281 → 4.1749 | Mixed |
| Sparse 2 | 8.6652 | 8.6234 → 8.5553 | −0.79% | +0.03% | 8.6018 → 8.5347 | Mixed |
| Sparse 4 | 17.5128 | 17.3124 → 17.3470 | +0.20% | −2.28% | 17.2614 → 17.3026 | Mixed |
| Sparse 8 | 35.4744 | 35.3970 → 35.1985 | −0.56% | −0.40% | 35.3038 → 35.0459 | Mixed |
| Swap 1 | 5.4205 | 5.4611 → 5.3860 | −1.38% | −4.73% | 4.0506 → 4.0021 | Mixed, unstable |
| Dense | 7.0216 | 7.0762 → 7.9185 | +11.90% | +9.55% | 6.7885 → 7.7511 | Below, worker 1 +4.11% |
| Sparse observed | 4.4177 | 4.4200 → 4.4733 | +1.21% | −0.61% | 4.2641 → 4.2877 | Mixed, unstable |
| Dense observed + profiling | 7.4754 | 7.4194 → 8.4306 | +13.63% | +9.93% | 6.8237 → 7.7478 | Slower |
| 64² | 2.9675 | 2.8884 → 2.9664 | +2.70% | −4.55% | 2.8402 → 2.9168 | Mixed |
| 64² profiled | 6.0242 | 2.9790 → 2.9703 | −0.29% | −4.10% | 2.9334 → 2.9239 | Mixed |

The older 64² diagnostic used separate short processes with slower ordinary workers. It cannot establish a 2× gain. Bare Scalar remains a separate control. Rebuilt → current totals for fixed 1/2/4/8 were 4.141 → 4.169, 8.320 → 8.281, 16.773 → 16.879 and 34.281 → 34.042 ms. Bare 64² took 2.369 → 2.365 ms, mixed and unstable. The [3C historical reference](ED.1B.3C.md) includes the 3B.1 signed 32² T2 result of 4.338 ms. Signed and unrelated Slice or Passive clients cannot serve as inventory controls.

### Attribution

* Initial dense total 6.9239 → 8.8362 ms (+27.62%). Serial compensated store reduction dominated the extra work. The one correction uses four independent compensated lanes in the existing scan and checks physical sums for finiteness at the audit boundary. Profiled audit and commit went from 0.4455 → 1.6975 ms initially to 0.4452 → 0.6700 ms on rerun. Final release 0.7407 → 0.9660, removal 0.9453 → 1.4121, transport 4.1475 → 4.1155 ms. Remaining cost concentrates in endpoint checks and sums. Both dense hot rows exceeded the screen (+14.18% ordinary and +11.17% pinned uninstrumented, +13.54% and +10.23% profiled). The ordinary 0.9626 ms hot delta over 327,680 endpoint visits averages 2.94 ns per visit including all other update differences. Do not remove endpoint checks.
* Indexed generation plus old equality versus new interval checks took 1.217 → 2.122 ns per call ordinary, 1.256 → 2.361 pinned, zero allocation. This isolated million-call loop excludes face stability and transport. Constructing and validating one motion in fixed 1 took 7.4 → 7.6 µs. Rebuilding 160 with reversals took 1.3551 → 1.3770 ms. Fixed 1 setup took 5.1 → 5.4 µs and dense setup 171.3 → 180.7 µs.
* Sparse observed included 20 publications (13.6 → 14.3 µs total), 20,480 reads (106.2 → 106.5 µs), and 128 loads (8.7 → 8.7 µs). Dense observed loads 279.8 → 276.0 µs. Profiling also includes observations, so subtracting plain dense cannot isolate instrumentation alone. The profiled 64² matched control provides a rough diagnostic comparison against plain 64².

| Bytes | Fixed 1 | Sparse observed | Dense observed + profiling |
|---|---:|---:|---:|
| State plus diagnostic payload, before → after | 8192 → 8248 | 8256 → 8312 | 73728 → 73784 |
| Scratch unchanged | 49152 | 49216 | 114688 |
| Episode payload unchanged | 0 | 96 | 98304 |
| One retained frame unchanged | 0 held | 8224 | 40960 |
| All publication allocations unchanged | 0 | 167200 | 821920 |
| Complete allocation before → after | 75192 → 75264 | 243160 → 243232 | 1399720 → 1399792 |

Seven diagnostic doubles add 56 B per owner. Two peak rates add 16 B per constructed Movement, shared across quantities. 32² face arrays remain 16,384 B payload, construction allocation 16,480 → 16,496 B including overhead. Swap allocates 2,616 additional bytes including 160 constructions. No additional bytes per cell, endpoint or snapshot. StepInterval is two doubles by value. No new recurring allocation on reusable updates, including bare. Payload counts exclude headers and unrelated object metadata.

[Carrier](../src/Spatial.Carrier/Carrier.cs) verifies network balance, [Smoke](../src/Spatial.Smoke/SmokeField.cs) stages deposits and decay. D2 partitioned workloads and the 40,960-step Regression.1 smoke run have different units of work. The earlier zero-decay adaptation had mixed evidence. Retain finite supply, staged debits and rate × overlap. Preserve 3B.1 physical restart and Windward's external integer deadlines. No archived implementation or dependency imported.

## Verification

[Selected output](evidence/ed.1b.3c1/verification.txt) · [Game binary references](evidence/ed.1b.3c1/windward.txt)

Clean ED exports passed, including the final 6742963 continuation tests. The historical run used the same numerical sources and passed all archive, manufactured and replay checks. All 132 section rows (4,044 frames) and 80 island rows matched 3A outside timing. Ordinary and full repository verification exited successfully including 190/190 groups and Next proof and concurrency. The isolated Godot C# Debug build and Release headless Windward replay passed. Deployment contained Next, Objects, Volumes, Observations and Dynamics, with no original Core or legacy environmental assemblies. No interactive game, player saves or GPU tests were involved. No gameplay or supported core changes. No concurrent changes observed. Stop here for independent review.

## Reproduction

From primary project root in PowerShell using a fresh ignored output tree. The clean export builds current Dynamics, tests and sample in Release without archived dependencies. Its quick run contains the entire inventory suite. History additionally reconstructs the pinned atmospheric control. Keep timing separate. No game launch or player data required.

```powershell
$b='artifacts/review-ed3c1'
New-Item -ItemType Directory $b
$a='experiments/Environmental.Dynamics'
$s='scripts/ED1B3C1'
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Control.ps1" -Revision 5ab4c61 -Output "$b/control"
powershell -NoProfile -ExecutionPolicy Bypass -File "$a/Verify.ps1" -CleanExport -Output "$b/clean"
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
```

For a separate replication, these were the timing commands with the original order. The historical script expects the project root two levels above its own directory. Place its files directly under a fresh artifacts subdirectory. The last command checks the corrected order without timing.

```powershell
Add-Type -AssemblyName System.IO.Compression.FileSystem
$old='artifacts/ed3c1-old-harness'
git archive --format=zip -o "$b/measure.zip" b4795ee:scripts/ED1B3C1
[IO.Compression.ZipFile]::ExtractToDirectory((Resolve-Path "$b/measure.zip").Path,(Join-Path (Get-Location).Path $old))
foreach($run in 'measure','rerun'){
    $rev=if($run -eq 'measure'){'8fcae3d'}else{'dde89dc'}
    powershell -NoProfile -ExecutionPolicy Bypass -File "$old/Measure.ps1" -Revision $rev -Output "$b/$run"
    powershell -NoProfile -ExecutionPolicy Bypass -File "$old/Analyze.ps1" -Dir "$b/$run"
}
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/HistoryTable.ps1" -Root $b
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Measure.ps1" -Revision dde89dc -BuildOnly -Output "$b/order"
```
