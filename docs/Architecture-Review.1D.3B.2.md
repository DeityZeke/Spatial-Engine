# Architecture Review.1D.3B.2 · Public environmental operations

**Recommend acceptance with a velocity performance qualification.** All correctness, ownership, external build, compatibility and isolation gates passed. The 36,000-step workshop replay took 496.06 → 494.03 µs with project references and 496.04 µs with copied DLLs. Shuffled 4,096-probe calls were consistently slower in ordinary execution (+9.05% and +8.18%). Pinned confirmation was absent. Keep this open as an ordinary-runtime cost. Do not promise overall parity or speedup.

[Public guide and minimal programs](ENVIRONMENTAL_DYNAMICS.md) · [Offline demonstration](evidence/architecture.1d.3b.2/index.html) · [Frozen plan and friend audit](Architecture-Review.1D.3B.2-plan.md) · [Collected checks](evidence/architecture.1d.3b.2/checks.txt) · [Raw timing and JIT evidence](evidence/architecture.1d.3b.2/timing.zip)

## Decision and operating boundary

* **Dynamics.Motion.PrescribedVelocity** and **Dynamics.Motion.Axes**. Use factories on a readonly handle, double position and time, float Vector3 velocities and named coordinate tuples. A single immutable provider owns all sampling. Promoting global Position, Waves and Velocity directly would pollute callers' namespaces. Renaming them would break old friends. The handle adds no second heap allocation. A default handle fails explicitly.
* **Dynamics.Energy.HeatPair** and **Dynamics.Energy.HeatBalance**. Direct promotion keeps the same constructors, state, midpoint order and accounting. The preflight shares both stability tests with Step. A maximum-duration quotient could round across the boundary. The caller chooses subdivision. No new integration algorithm.
* [Manifest](../scripts/Architecture1D3B2/Public.txt) covers four types and 34 declared public members including accessors, record operations and generated members. The original assembly name and version, System.Runtime, Collections, Linq, Memory and Numerics.Vectors dependencies and six grants are unchanged. No public solver arrays, terrain, pressure, movement, inventory, source scheduling, mixing, section or island types. No mandatory observer, publication, clock or spatial reference. The grant list is a compatibility commitment, not a security boundary.
* Spatial.PlayableWorld and Windward.Replay still require coordinated migration. Dynamics.Sample can adopt public sampling but exercises private transport. Dynamics.Next retains its experimental terrain role. Comparison and Dynamics.Tests retain white-box historical and solver verification. No new grant. No game-owned changes.
* Use [the public console](../examples/Dynamics.Public.Sample/Program.cs) for an independent vane, heating and an illustrative speed-dependent conductance. The [separate client](../examples/Dynamics.Observation.Sample/Program.cs) advances ten 100 ms steps between observations on one immutable spatial publication, checks historical and incompatible reads and rejects outside coverage. No claim that a velocity sample defines conservative air exchange.

## Verification

[Public numerical controls](../tests/Dynamics.Public.Tests/Program.cs) ran against project and binary references. Tests used the original engine's signed basis, positive and negative inputs, tiny and maximum components, finite phase limits, invalid values, analytic phases, concurrent read schedules and independent seeds. All 4,104 public comparisons against existing Wind matched exactly. Recovered historical Wind also matched the existing implementation in 4,104 cases.

[Trace](../scripts/Architecture1D3B2/Trace.ps1) combined those positions with both temperatures, three energy totals and station velocity on each of the 50 Windward intervals. Included door events, appliance removal and restoration, exterior changes, shutoff and relighting. Original friend caller at 7908e72, unchanged caller binary with the candidate DLL, and public-only client matched all 51,848 bytes. An initial fixture entered +0 for steady world Z. Existing ENU conversion yields −0 for zero north. Exactly 20 sign bytes differed. Using the same physical input conversion fixed that fixture. The actual game replay also passed independent clocks, fractional continuation, rejected restoration, zero observers, 18,600 J and deployment inspection. Debug game build and console replay only. No live scene or player data used.

For isolated A initially 270 K and B 310 K, link 2 W/K and A capacity 10 J/K, compared against the capacity-weighted equilibrium plus the initial deviation times exp(−2(1/Ca + 1/Cb)t). Error at 5 s decreased about fourfold per halving.

| B capacity J/K | Equilibrium K | Absolute A error at 0.5 s step | 0.25 s | 0.125 s |
|---|---:|---:|---:|---:|
| 10 | 290 | 0.042255 K | 0.009743 K | 0.002343 K |
| 30 | 300 | 0.034606 K | 0.008215 K | 0.002002 K |

Stored residual ≤3.64 × 10⁻¹² J on those transients. Both long runs approached equilibrium within 10⁻⁹ K over 100,000 steps. Tests also cover fully insulated bodies, independent powers, adjacent temperatures, one-sided reservoir exponentials, reversal and changed conductance, exact 1 s stability boundary and neighboring doubles, invalid inputs and rejected overflow. The 200 ms pulse delivered 1,600 J between two off observations.

At one hour the workshop reached 289.2318352682 and 289.0425871530 K. Sources supplied 11,400,000 J. Exterior exchange was −8,020,770.0951 J and internal transfer into A was +1,984,752.4111 J. Accounting residual 9.62 × 10⁻⁷ J. Against the existing independent analytic control, absolute body errors at that endpoint were below 3 × 10⁻⁹ K. Exact agreement with [stored LayeredAir evidence](evidence/pwed.0a/cost.txt) and between retained continuation, frequent observations and no observations. Raising the reservoir to 303.15 K reversed the transfer.

* Release Foundation, Runtime, Supported and root solution builds passed. Ordinary 190/190 groups, Next proofs and concurrent publication, external voxel and panel clients, 1A/1B, full verification, RoomHeat, strict PrivateMath (2,271 rows, 6,813 worker cases, 4,068 pairs, zero failed runs), historical report recovery and optional observation clients passed.
* Standalone numerical export, existing sample, 1,283 archive hashes, historical recovery, manufactured scalar transport, movement and pressure checks, restart, source and inventory lifecycles passed. All 132 section rows (4,044 frames) and 80 island rows matched 3A histories excluding wall time. 100 × 100 seeded steps and 16 decimal advances passed. The **8,528,486.4 g** full-depletion probe still rejects T0 and T2 at time zero over a one-spacing difference of 1.862645149 × 10⁻⁹ g. Unit volumes pass. Preserve for ED.1B.3C.3. No inventory support implied.

## Distribution and ownership

The [exporter](../eng/Export-Spatial.ps1) adds Dynamics and Supported alongside Occupancy, Foundation and Compatibility. [External qualification](../scripts/Architecture1D3B2/Distribution.ps1) evaluated build inputs in fresh temporary directories, checked project closures and PE references and compared complete program output. Tests and the independent sample require only Dynamics.dll beyond .NET. The combined observation client also references Objects, Volumes and Observations. No dependency on Next for this client.

| Selection | Files | Source bytes including build inputs | Distinct C# files / physical lines | DLLs / bytes |
|---|---:|---:|---:|---:|
| Equivalent original numerical inputs | 28 | 96,635 | 25 / 2,264 | 1 / 112,640 |
| Dynamics | 29 | 98,767 | 26 / 2,313 | 1 / 113,664 |
| Supported | 48 | 179,223 | 40 / 4,191 | 5 / 228,352 |

The numerical DLL grew 1,024 B (0.91%). A diagnostic build with the three public-path sources, 174 lines and the same project produced 14,336 B. The remaining 23 files account for 2,139 lines and a 99,328 B DLL difference including metadata and alignment. Retain them for historical friends. No runtime split or speed inference. Source counts exclude generated files. Provider construction allocates 80 B and pair construction 56 B in all lanes. No arrays or secondary numerical owners in these constructors. The combined policy constructs 60 pairs (3,360 B) per 120 simulated seconds. Ordinary workshop allocation was zero, pinned 56 B including pair construction. No per-step or per-read allocation observed. The old LayeredAir history allocated 240 B per run.

## Performance

[Summary](evidence/architecture.1d.3b.2/summary.csv) · [Worker medians, CPU, spread and rounds](evidence/architecture.1d.3b.2/workers.csv) · [Paired differences](evidence/architecture.1d.3b.2/pairs.csv) · [Caller tape](../scripts/Architecture1D3B2/Payload/Work.cs)

Ryzen 7 7800X3D, Windows 10.0.19045, SDK 11.0.101, .NET 11.0.1 workstation GC, 2 GiB managed ceiling. Lane A is the unmodified privileged numerical baseline. B uses public project references and C copied Dynamics.dll only. B and C share a byte-identical numerical DLL. Same optimized caller source with conditional API binding. Baseline preflight uses caller arithmetic. Combined measures equivalent policy including setup and subdivision without console output. The consumer example adds speed in float while the measurement uses double addition to 10, equally across timed lanes. No timing of save, logging or display in this table.

Ordinary median of three worker medians, ns per complete invocation including stated batch count. Changes are percentages relative to A. Each public lane has 14 within, 16 unstable and one mixed result. Twelve tests pass both stability screens and neither regression gate. A within result means no confirmed material regression under the plan. It cannot establish equivalence.

| Job | A ns | B ns | C ns | Ordinary B / C % | Pinned B / C % | B / C disposition |
|---|---:|---:|---:|---:|---:|---|
| Accounting | 2.46 | 2.32 | 2.29 | -5.93 / -6.84 | 0.15 / 0.28 | unstable / unstable |
| Axes | 2.45 | 2.46 | 2.48 | 0.37 / 1.13 | -0.22 / 0.35 | unstable / unstable |
| Coherent1 | 55.92 | 56.23 | 56.23 | 0.54 / 0.55 | -0.97 / -0.24 | within / within |
| Coherent16 | 286.70 | 290.73 | 290.63 | 1.40 / 1.37 | 0.52 / 1.14 | unstable / unstable |
| Coherent256 | 4964.00 | 4991.92 | 4984.77 | 0.56 / 0.42 | 2.12 / 2.16 | unstable / within |
| Coherent4096 | 105558.60 | 106129.55 | 106011.86 | 0.54 / 0.43 | 0.23 / 0.00 | within / within |
| Combined | 4866.53 | 4914.20 | 4907.66 | 0.98 / 0.85 | -9.87 / -9.72 | within / within |
| Constant | 2.95 | 2.75 | 2.77 | -6.63 / -5.89 | 3.63 / 8.38 | unstable / unstable |
| Cooling256 | 3487.06 | 3489.72 | 3478.05 | 0.08 / -0.26 | 0.04 / -0.25 | within / within |
| CreateConstant | 6.96 | 6.96 | 6.96 | 0.06 / 0.10 | 0.39 / -0.08 | within / unstable |
| CreateHeat | 6.66 | 6.56 | 6.54 | -1.41 / -1.82 | -2.15 / -6.29 | unstable / unstable |
| CreateProcedural | 8.83 | 8.90 | 8.93 | 0.81 / 1.14 | 0.97 / -1.28 | unstable / within |
| Fixed256 | 4205.69 | 4278.88 | 4279.69 | 1.74 / 1.76 | 0.97 / 1.08 | unstable / unstable |
| Heating256 | 3499.28 | 3489.96 | 3487.85 | -0.27 / -0.33 | 0.34 / 0.55 | within / within |
| Initial | 2.73 | 2.70 | 2.70 | -1.10 / -1.29 | -1.20 / 0.98 | unstable / unstable |
| Insulated256 | 3512.81 | 3495.76 | 3503.31 | -0.49 / -0.27 | 0.80 / -0.39 | within / within |
| Large | 31.24 | 31.18 | 31.21 | -0.20 / -0.11 | -0.39 / -0.25 | unstable / unstable |
| Movement256 | 6853.78 | 6841.31 | 6842.13 | -0.18 / -0.17 | -39.15 / -38.88 | within / within |
| Population100000 | 2532235.71 | 2630700.00 | 2627675.00 | 3.89 / 3.77 | -0.40 / -0.81 | unstable / unstable |
| Power256 | 3482.50 | 3486.43 | 3484.02 | 0.11 / 0.04 | 0.00 / 0.16 | within / within |
| Preflight | 2.54 | 2.72 | 2.56 | 6.97 / 0.83 | -5.87 / 6.10 | unstable / unstable |
| Procedural | 18.60 | 18.80 | 18.79 | 1.04 / 1.00 | 2.28 / 1.69 | within / within |
| Reservoir256 | 3485.33 | 3483.77 | 3485.54 | -0.04 / 0.01 | -0.06 / -0.02 | within / within |
| Shuffled4096 | 97111.06 | 105902.27 | 105051.28 | 9.05 / 8.18 | -0.08 / -0.08 | mixed / mixed |
| Step | 8.73 | 8.71 | 8.71 | -0.26 / -0.28 | 0.16 / 0.23 | unstable / unstable |
| Subdivision | 48.42 | 47.74 | 47.32 | -1.41 / -2.27 | -1.63 / -1.50 | within / within |
| Systems16 | 137.56 | 137.17 | 137.34 | -0.29 / -0.17 | -0.02 / 1.00 | unstable / unstable |
| Systems256 | 2188.46 | 2198.58 | 2187.17 | 0.46 / -0.06 | 0.56 / -0.58 | unstable / unstable |
| Systems4096 | 35018.13 | 34979.60 | 35007.85 | -0.11 / -0.03 | 0.26 / 0.15 | within / unstable |
| Time256 | 4126.10 | 4144.74 | 4135.69 | 0.45 / 0.23 | 0.54 / 0.63 | unstable / unstable |
| Workshop36000 | 496064.71 | 494030.30 | 496042.42 | -0.41 / -0.00 | 0.54 / 0.73 | within / within |

### Timing qualifications

**Shuffled4096** increased by 8.79 µs (project) and 7.94 µs (DLL) per batch. Both slower in all three ordinary workers. Pinned changes were −0.08% each. One bounded sensitivity process using identical B and C callers produced medians of 96.78 / 105.28 / 105.39 µs A/B/C. That makes a deployment-only explanation unlikely. The diagnostic Tier1 Probes bodies using synthesized PGO were 920 B for A and 975 B for both public lanes. Both inline the arithmetic. The public path tests the handle and has an extra invalid-operation exception path. Layout, branch effects and runtime optimization remain confounded. No isolated cause established. The wrapper reported an exit-status failure after the worker emitted PASS and empty stderr. The saved schedule, 630 answers/windows and durations [revalidated independently](../scripts/Architecture1D3B2/CheckSensitivity.ps1). Fixed wrapper handle retention and validation without rerunning. Keep the ordinary cost in budgets for shuffled consumers. Revisit on real demand with a focused, separately authorized investigation. No corrective campaign.

The 100,000-probe increase is below the material screen but unstable. Default worker A sped up within these runs while B and C stayed closer to their first rounds. Pinned B and C had large first-window variation. Pinned movement and combined results differ materially from ordinary direction or magnitude. Do not use them as speedup estimates.

| Worker | Last slower (31 jobs × 3 lanes) | Median change vs round 1, rounds 2–6 % | Measured wall / CPU s | Gen 0 / 1 / 2 | Process pause ms |
|---|---:|---|---:|---:|---:|
| Ordinary 1 | 46 | −0.08, −0.08, −0.06, −0.03, −0.01 | 21.058 / 21.063 | 355 / 2 / 0 | 18.812 |
| Ordinary 2 | 37 | −0.31, −0.18, −0.32, −0.22, −0.29 | 21.075 / 21.063 | 370 / 2 / 0 | 19.379 |
| Ordinary 3 | 42 | +0.21, 0, +0.18, −0.13, −0.10 | 20.992 / 20.984 | 356 / 2 / 0 | 19.347 |
| Tiering, PGO and ReadyToRun off | 35 | −0.15, −0.09, −0.25, −0.24, −0.25 | 21.085 / 21.109 | 296 / 2 / 0 | 19.901 |

CPU is coarse process time, wall and GC counts cover measured windows including historical jobs. Pauses and peak working sets (83.2–85.9 MB) cover whole workers. Counts overlap. No gen2 inference. The broad upward drift in [3B.1](../SpatialLab-Experiment-Method.md#drift-across-rounds) did not recur. No affinity or frequency control. Cold lane load and setup ranged from 2.45 to 4.91 ms for ordinary A/B/C and included changing JIT state. No process startup attribution.

All six permutations per worker per job, two appearances per slot, reversed pairs, rotating workload offsets. Checked plan and execution plus repeated equal-size answer blocks. Cold, warm, pilot, calibration and measurement rows remain separate. Minimum 32.0 ms over 2,520 primary windows against the 12 ms floor. 148.283 worker seconds primary plus 35.827 sensitivity, well under 1,800 s. Never sum inclusive timers.

### Historical context

Four extra jobs use the same historical delegate in each slot as technical repeats. Compare only the actual operations. Compatibility Wind measured roughly 2.60 ns constant, 22.5 ns procedural and 3.21 ms per 100,000 probes. The public project client observed 2.75 ns, 18.80 ns and 2.63 ms. These are descriptive. Historical Wind also supports textures. [ED.1B.3B](evidence/ed.1b.3b/timing/compare.html) reported mixed unstable 131,072-read operator comparisons of 3.69 → 3.71 ns constant and 44.46 → 39.28 ns waves with a different tape. The original operation already supplied the phase mechanism. No case to import texture infrastructure.

The historical 6593d58 LayeredAir operation on this same workshop measured about 555 µs versus 494 µs public. The earlier [PW × ED.0A](evidence/pwed.0a/cost.txt) ordinary sequence included warmed intervals around 15.7 ns old and 17.0 ns Dynamics with a much slower first old window. The current corresponding intervals are roughly 15.4 and 13.7 ns. Different timing protocols and owner duties preclude a longitudinal speed claim. The midpoint exchange already lives in Dynamics. Preserve the older integrated owner as a control. Material grids, stratified smoke and atmospheric pressure solves provide different services.

## Reproduce and stop

From the repo root in separate PowerShell processes, use a new output root for verification. The [verification script](../scripts/Architecture1D3B2/Verify.ps1) consolidates the commands run during qualification. The expensive historical and full checks are independent of the small `eng/Verify-Dynamics.ps1` gate.

```powershell
$tools = 'scripts/Architecture1D3B2'
powershell -NoProfile -ExecutionPolicy Bypass -File "$tools/Verify.ps1" -Revision f62e62f
powershell -NoProfile -ExecutionPolicy Bypass -File "$tools/Trace.ps1"
dotnet run -c Release --project "$tools/Demo" -- artifacts/b2/demo.html
# Only under a new approved timing budget
powershell -NoProfile -ExecutionPolicy Bypass -File "$tools/Measure.ps1" -Prepare
powershell -NoProfile -ExecutionPolicy Bypass -File "$tools/Measure.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$tools/Summary.ps1"
```

Started clean on primary main 7908e72. No concurrent tracked changes observed. Plan 05f319f, numerical implementation 10476b7, external clients and isolated verification revision f62e62f, measurement harness 3321f8d, evidence bd9942a, guide and demo 047797e, research memory d4807c4. The final report commit closes this checkpoint. No push, new branch, relocation, archival or game changes.

Next proposed milestone is **Architecture Review.1D.3B.3** after independent review. Preserve the [structural and environmental sequence](../PROJECT_MEMORY/FUTURE_RESEARCH.md#foundation-sequence). [ESC.0–7](EXTERNAL_SPATIAL_COMPARISON.md) follows foundation acceptance. [CDST.0–6](SPATIALLAB_CONTENT_DRIVEN_SPATIAL_COMPACTION_AND_TRAVERSAL.md) follows the first applicable ESC baseline. No external builds or compaction implementation.
