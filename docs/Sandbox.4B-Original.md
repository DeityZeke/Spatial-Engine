# Sandbox.4B supplement — Wind queries in the original world

**Increasing the particle population 16× left preparation and wind geometry work unchanged.** In the 45 s edit replay, 4B made 61 full builds, 224,480 regional classifications, 656,664 fine occupancy reads and zero wind raycasts at all three populations. Work moved into preparation. At 512 particles the elapsed ranking against the original cyan control changed with run order. The new model also allocated about 143 MB per edit replay.

[Open the interactive dashboard locally](evidence/sandbox.4b/original/dashboard.html) · [Totals](evidence/sandbox.4b/original/totals.csv) · [All rates](evidence/sandbox.4b/original/rates.csv) · [Compact hierarchy trace](evidence/sandbox.4b/original/hierarchy.csv) · [Original 4B report](Sandbox.4B.md)

## What is comparable

This is a supplementary workload diagnostic starting at `17aaa4b`. [Tested code](evidence/sandbox.4b/original/revision.txt) `0f06d7a`. No change to the [preregistered 4B decision](Sandbox.4B-plan.md). The [study](../tools/Spatial.Viewer/SandboxWindStudy.cs) uses the original [Compact world](../tools/Spatial.Viewer/SandboxWorld.cs), signed bounds [−32,32) × [−8,24) × [−32,32), its actual occupancy publication, original navigation, selection, edits, demo and particle seeds 713 and 291. A signed inlet aligned to 8 m lets the sweep address the whole volume without copying or rebasing occupancy. The default inlet remains zero. The sweep now counts fine reads, neighbor inspections and beam sizes. Those counters can affect absolute timing, so the earlier archive remains separate.

Five seconds of warm motion precede each case. Keep positions and active state, then charge the first binding or full construction at measurement start. Run 2,700 deterministic display steps, 900 active advances, 540 publication attempts and 1,350 particle batches. This is a headless Godot simulation at fixed logical rates 60/20/12/30 Hz, executed unpaced. Wall cost includes navigation, aim, edits, active maintenance, preparation, sampling, periodic Euler motion and instrumentation. World creation, buffer allocation before warmup, instance uploads, terrain refresh, HUD and rendering are outside the measured loop. Per-frame values are normalized by logical display steps. No frame-rate or rendered speedup claim.

- **A** keeps the initial geometry and +X wind. After the nine-second navigation it holds the camera still. The original active demo can decay independently.
- **B** uses the [ordinary replay](../tools/Spatial.Viewer/SandboxReplay.cs) for navigation, local, seam, doorway and combined environment stages of nine seconds each. It performed 60 edits, 126 changed active publications and 2,745 selection rays, including the extra aim checks. The archived [Sandbox.2 controls](evidence/sandbox.2/host.csv) had 1,948,329 cyan rays. Fixed steps gave 246 more (0.013%). The timing of actions is quantized to the fixed display grid. An independent replay compared every cyan and amber position to the original consumer at every batch on this schedule, including warmup.
- **C** keeps initial geometry and applies the same uniform 5 m/s input to both populations, cycling +X, +Z, −X, −Z and +X every nine seconds. A and C each cast 2,700 selection rays.

**Control 0** uses the original cyan directional algorithm and unsheltered amber flow. **Control 2** adds responsive upstream shelter for amber. In A and B these retain 320 cyan particles at 5 m/s prevailing +X and 192 amber particles driven by (2, 0, .4) plus active disturbances. **4A** uses merged A3. **4B** uses merged Blend 2, spread 16 m, exterior recovery enabled. Both downstream models sample one uniform-input field with both populations. They cannot represent the oblique active amber input. An extra uniform-input control 2 in B isolates that mismatch. The active service still runs for all cases. In the CSV, the last part of each case key indicates shared uniform input.

All models preserve the periodic, non-colliding original tracer policy. Independent particle collision queries and timed HUD rays were zero. Positions are continuous and converted to float for downstream point batches. Solid lookups return zero velocity. In B these accounted for 62,119 of 691,200 dense lookups for 4A and 144,173 for 4B. Repeated samples at a stalled location count repeatedly. This measures consumer demand even where the tracer cannot move. It supplies no collision or physical fidelity evidence.

## Geometry work

| Condition | Cyan rays, both direct controls | Additional amber rays for 2 | 4A and 4B regional calls each | Fine reads each | Builds / unchanged binds | Reduction in call count vs 0 / 2 |
|---|---:|---:|---:|---:|---:|---:|
| A | 1,956,361 | 259,200 | 3,680 | 10,768 | 1 / 1,349 | 99.26% / 99.35% |
| B | 1,948,575 | 259,200 | 224,480 | 656,664 | 61 / 1,289 | 54.78% / 60.09% |
| C | 1,842,627 | 259,200 | 18,400 | 53,840 | 5 / 1,345 | 96.08% / 96.56% |

**Wind raycasts fell 100% in each downstream comparison.** Direct controls issued zero separate fine or regional calls. Adding counts of occupancy API requests describes call volume only. Costs differ with operation type, proof and location. The 4A and 4B solvers read the same geometry on a rebuild and incur very different internal work. Unchanged binds return the retained observation. Direct bindings create the directional wrapper on changed geometry or input and do no field construction.

| Ordinary workload | Total | Per second | Per environmental update | Per display step |
|---|---:|---:|---:|---:|
| 0 wind rays | 1,948,575 | 43,301.67 | 2,165.08 | 721.69 |
| 2 wind rays | 2,207,775 | 49,061.67 | 2,453.08 | 817.69 |
| Either downstream, regional classifications | 224,480 | 4,988.44 | 249.42 | 83.14 |
| Either downstream, fine reads | 656,664 | 14,592.53 | 729.63 | 243.21 |
| Either downstream, total occupancy calls | 881,144 | 19,580.98 | 979.05 | 326.35 |
| Either downstream, output writes | 7,995,392 | 177,675.38 | 8,883.77 | 2,961.26 |
| Either downstream, dense lookups | 691,200 | 15,360 | 768 | 256 |

The separate [trace host](evidence/sandbox.4b/original/trace.json) replayed each actual direct ray on the same Compact snapshot and compared proofs. Control 0 / 2 produced 2,525,625 / 2,865,879 root probes, 4,248,422 / 4,866,590 child tests and 7,496,196 / 8,611,675 local steps. These internal steps are distinct from public fine reads. The trace uses aggregate counters with no stored path arrays. The shadow queries and original-consumer checks are excluded from timed hosts. The classification API exposes no equivalent node trace.

| Internal sweep work in B | 4A | 4B |
|---|---:|---:|
| Beam visits including split and merge checks | 4,728,625 | 7,450,048 |
| Sum of post-plane beam counts | 3,276,596 | 5,664,989 |
| Peak post-plane beams / final outlet | 1,016 / 236 | 2,003 / 1,265 |
| Splits / exact merges | 41,689 / 37,617 | 52,136 / 27,065 |
| Distance and gather neighbor checks | 2,039,467 | 12,522,263 |
| Eligible transverse exchange edges | 0 | 8,330,342 |

The full world exposes a limitation of the plane-wide eligibility rule. Ground intersects every travel plane. **4B recorded zero anticipation lookups and zero supplied or damped transport in all three conditions.** Local exchange still ran. The original world therefore exercises only part of the selected model. The freestanding post and wall results remain necessary when evaluating exterior recovery. Beam counts describe computational footprints at build time. Between rebuilds there is no active sweep.

## Complete cost and population sensitivity

Godot 4.7.2 mono optimized Debug, .NET 11.0.1, workstation GC, Ryzen 7 7800X3D, 10 MHz stopwatch. Times in ms per 45 simulated seconds, in [forward](evidence/sandbox.4b/original/forward.json) / [reverse](evidence/sandbox.4b/original/reverse.json) model order. The supplemental shared control always runs after the primary cases.

| Model | A elapsed | B elapsed | B process CPU | C elapsed |
|---|---:|---:|---:|---:|
| 0 | 624 / 579 | 557 / 547 | 625 / 547 | 529 / 540 |
| 2 | 659 / 657 | 666 / 629 | 719 / 656 | 577 / 590 |
| 4A | 75 / 116 | 333 / 170 | 406 / 234 | 32 / 32 |
| 4B | 89 / 127 | 430 / 583 | 469 / 703 | 54 / 53 |
| 2 shared | — | 615 / 644 | 609 / 641 | — |

B preparation including binding took 410 / 540 ms for 4B, sampling 5.36 / 22.91 ms and integration 7.23 / 7.40 ms. Control 2 sampling took 648 / 613 ms. The 4B replay allocated 143.23 MB on its thread against 140.18 / 140.22 MB for 4A and 0.984 MB for native control 2. Gen2 counts were 21 / 20 for 4B and 20 / 22 for 4A, with 4.27 / 4.34 ms and 4.38 / 5.71 ms of process pauses respectively. Neither native control collected in B. No forced collections. Process counts can include other host activity.

Windows thread CPU for 4B preparation measured 422 / 516 ms and sampling 15.6 / 46.9 ms. The clock increments in about 15.6 ms units. The dashboard also shows thread cycles. Short individual phases can measure zero CPU or exceed their wall duration because of quantization and probes. Phase timings are included in total elapsed. Two instrumented hosts with substantial timing variation establish no stable ranking. Direct steering uses the same tracked sample and Euler step split across phases. This also changes loop and validation overhead from the interactive host.

| B, 4B forward | Field samples | Occupancy calls | Builds | Preparation ms | Sampling ms | Integration ms | Elapsed / process CPU ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| 512 | 691,200 | 881,144 | 61 | 409.75 | 5.36 | 7.23 | 430 / 469 |
| 2,048 | 2,764,800 | 881,144 | 61 | 405.68 | 20.84 | 28.96 | 464 / 469 |
| 8,192 | 11,059,200 | 881,144 | 61 | 401.29 | 81.46 | 116.03 | 607 / 609 |

This single sensitivity check repeats the same seeded 512 positions four and sixteen times. All copies are integrated individually. Positions, per-copy checksums and unchanged geometry counters were checked. The population adds sampling and motion while preserving spatial demand. A wider distribution, collision-aware motion or new environmental edits could change the cost.

## Reproduction and checks

Two timed diagnostic hosts and one trace host use the three remaining diagnostic slots. Combined 4B totals are 15 canonical, eight diagnostic and three rendered workers. No scaling campaign or additional rendered performance runs. The [verification host](evidence/sandbox.4b/original/check.log) checked 1,048,576 cell states across both models and four cardinal axes, inlet validation, unchanged reuse and 60 actual edits. [Regressions](evidence/sandbox.4b/original/regression.txt) passed 176/176 Release groups, 4,300,438 reference checks, 2,132,448 4B assertions, both archived rendered replay hashes, original Sandbox cases and independent integrations.

Open the saved dashboard in a browser. Select a worker, condition and interval. The first nine seconds of B contain one charged build. Compare seconds 1–9 to see query-free reuse. Use **Reset interval** to restore the full replay. Existing live counters remain unchanged. The dashboard uses recorded one-second buckets with no runtime overlay cost.

Regenerate the tables and offline dashboard from saved data with the first command. The second runs just the full-volume and schedule checks. A fresh reproduction of the measured campaign uses the second command without `-VerifyOnly` in a separate empty output directory.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox4BOriginal.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BOriginal.ps1 -VerifyOnly -Output artifacts/original-check
```

The [runner](../scripts/Run-Sandbox4BOriginal.ps1) accepts a local Godot path. The [report generator](../scripts/Report-Sandbox4BOriginal.ps1) rejects count or checksum mismatches across the two orders and checks scaled work against the 512-particle reference.
