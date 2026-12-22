# EF.2B · Independent convergence and adaptive synchronization

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

18 December 2026 · [Frozen plan](EF.2B-plan.md) · [Interactive replay](evidence/ef.2b/visual.html) · [Reproduction and units](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Convergence/README.md) · [Per-case summary](evidence/ef.2b/summary.csv)

**Keep exact synchronization for small local pressure solves.** All 25 policy and workload combinations passed the numerical screen using their own stopping decisions. Reduced saved 254,991 two-way refreshes across five replays but visited 99,275,520 more pressure cells and took 167 ms longer. None of the fallback policies demonstrated a necessary rescue. Geometry changes alone missed a sharp pressure disturbance.

## What changed since EF.2A

[EF.2A](EF.2A.md) identified a rapid edit failure under a borrowed iteration budget. Here every solve starts with the previous local pressure approximation, refreshes current neighbors and stops on its own maximum correction below 2e−8, including interface adjustment, with a 400-sweep cap. The stencil, 1.65 relaxation, 0.25 m cells and 0.1 s timestep stay fixed. A sweep visits all rooms once across two colors. Convergence is global even when the chain splits. This tests independence from a recorded schedule. All rooms still share a clock.

* Exact refreshes after each color and tests after each sweep. Reduced refreshes and tests after two whole sweeps. Both count initial refreshes at each open edge. With all doors closed the solve tests every sweep with zero exchanges.
* Structural uses Exact on edits with an open connection. Recovery adds four subsequent steps, restarting on edits. Initial configuration counts as an edit. Neither skips the immediate clearance of blocked normal velocity.
* Residual starts grouped and switches for the remainder of the step if the largest absolute continuity residual adjacent to an open aperture exceeds 0.01/s after exchange and offset adjustment. The test uses fresh neighbors on both sides, including the floor row. The audit checks that stencil against final corrected divergence. Intermediate peaks and final divergence answer different questions.

One side computes each shared normal and paired constituent transfers every step. Offsets accumulate along the sealed chain and restart across a closed edge. Zero net flux across a cut permits simultaneous opposing flows. This constraint requires reconsideration for cycles or prescribed through-flow.

## Complete replay costs

Three fresh rotated Release workers, Windows, Ryzen 7 7800X3D, .NET 11.0.1, workstation GC. Disposable 500-step warmup per case. Each cell below is median wall ms across workers, followed by the separate tiering and PGO disabled confirmation. Timers include edits, counters and convergence decisions. Setup, instrumentation for accuracy checks and file output are separate. These are unpaced serial runs on one machine.

| Replay | Exact | Reduced | Structural | Recovery | Residual |
|---|---:|---:|---:|---:|---:|
| Original 180 s | 363.0 / 375.2 | 400.8 / 405.5 | 400.4 / 408.4 | 396.7 / 401.6 | 410.6 / 419.0 |
| Reversal 135 s | 306.2 / 309.2 | 344.9 / 349.9 | 349.8 / 348.5 | 348.6 / 356.2 | 351.8 / 354.4 |
| Always open 75 s | 164.3 / 168.2 | 182.0 / 187.1 | 184.0 / 188.0 | 183.6 / 187.5 | 188.0 / 192.8 |
| Impulses 75 s | 162.7 / 170.2 | 187.6 / 191.1 | 186.9 / 189.6 | 186.4 / 192.2 | 188.9 / 192.3 |
| Chain 100 s | 461.3 / 483.0 | 525.2 / 543.7 | 521.8 / 546.0 | 520.8 / 536.4 | 533.3 / 552.4 |

Sum the five replays within each process first. CPU is process time with coarse timer granularity. The elapsed and CPU columns overlap.

| Policy | [Worker 0](evidence/ef.2b/default0/cost.csv) ms | [1](evidence/ef.2b/default1/cost.csv) ms | [2](evidence/ef.2b/default2/cost.csv) ms | Median ms | Median CPU ms | [Pinned](evidence/ef.2b/pinned/cost.csv) ms |
|---|---:|---:|---:|---:|---:|---:|
| Exact | 1495.10 | 1452.23 | 1478.17 | 1478.17 | 1484.38 | 1505.80 |
| Reduced | 1662.40 | 1632.04 | 1645.16 | 1645.16 | 1656.25 | 1677.23 |
| Structural | 1649.35 | 1651.41 | 1649.20 | 1649.35 | 1671.88 | 1680.51 |
| Recovery | 1632.43 | 1649.41 | 1629.01 | 1632.43 | 1640.63 | 1673.84 |
| Residual | 1679.51 | 1682.59 | 1692.05 | 1682.59 | 1703.13 | 1710.89 |

Exact had the lowest median in all five cases. Recovery's 0.8% aggregate advantage over Reduced reversed in worker 1. No grouped policy earned the 5% local speed claim. Every grouped case passed the separate coordination screen of at least 25% fewer refreshes within 25% added elapsed. Original p95 step times were 249, 301, 311, 277 and 312 µs respectively. Construction allocated 448,024 B per pair or 896,472 B per chain. All timed steps reported zero managed thread allocation. Per-worker files include construction, edit totals, tails and execution order.

## Work attribution

[Counts and accuracy](evidence/ef.2b/results.csv) over 5,650 steps per policy. Pressure payload counts eight bytes each way per face. Scalar offsets, stopping decisions and material traffic sit outside that count. These are local copies. A refresh has no measured distributed latency here.

| Policy | Sweeps | Relaxed cells | Tests | Refreshes | Copied B | Additional shifted cells | Fallback steps |
|---|---:|---:|---:|---:|---:|---:|---:|
| Exact | 169,770 | 384,535,680 | 169,770 | 386,053 | 184,973,568 | 182,330,880 | — |
| Reduced | 212,860 | 483,811,200 | 121,142 | 131,062 | 62,947,584 | 119,870,400 | 0 |
| Structural | 212,600 | 483,158,400 | 121,483 | 133,013 | 63,749,632 | 120,370,560 | 18 |
| Recovery | 212,071 | 481,749,120 | 122,425 | 138,179 | 65,882,880 | 121,755,840 | 18 + 69 |
| Residual | 212,638 | 483,275,520 | 121,831 | 134,311 | 64,282,880 | 120,808,320 | 23 |

Reduced cut refreshes 66.1% with 25.8% more relaxation work and 11.3% more elapsed. On the original alone, Exact and Reduced used 50,288 and 61,065 sweeps, 50,288 and 39,426 tests, 66,152 and 22,789 refreshes, 31,538,688 and 10,921,216 B. The work matches EF.2A P1 and Q2 in the post-run comparison. Exact reproduced the historical EF.1 trajectory. Peak sweeps across all steps were 98, 108, 108, 108 and 100 respectively. Residual spent 90,807 scans covering 7,430,016 cell samples for 23 switches (0.41% of steps).

## Disturbances and outcomes

[Step history](evidence/ef.2b/trace.csv) · [Inventory](evidence/ef.2b/inventory.csv) · [Integrated door ledgers](evidence/ef.2b/exchange.csv). Times below are first passage at 0.1 tracer units. Signed upper-branch reversal uses a 0.001 m³/s deadband.

* Original B reached threshold at 41.3 s and its lower half at 76.4 s. B ended at 5.09163 units in Exact.
* Partial openings, rapid closures and the heater moving from A to B at 38.6 s yielded B arrival at 32.8 s, lower arrival at 46.7 s and first reversal at 68.3 s. Structural covered seven open edits, Recovery 32 steps and Residual nine steps.
* The always-open control had zero residual switches. Adding +0.30 and −0.30 m/s on an internal tentative face sheet introduced a divergence dipole without changing the door or injecting volume. Residual switched after the first pair of sweeps on steps starting at 31.7, 31.8, 44.3 and 44.4 s. Intermediate peaks ranged from 1.35 to 1.38/s. Neither edit policy responded there. Exact gross A→B volume changed from 4.94526 to 4.94160 m³ and final B mass from 3.7100 to 3.7028. Both arrivals stayed at 30.8 and 45.2 s. This shows detection beyond edits. Reduced still passed unassisted.
* Simultaneous changes across three doors split and rejoined four rooms. B arrived at 28.6 s, lower B at 51.5 s and C at 82.3 s. Lower C and D never reached threshold. Exact gross eastward volumes fell from 6.031 to 1.351 to 0.0202 m³. D ended near 9.14e−13 tracer units. This tests reconfiguration with a weak distant signal.

All arrival and first reversal ticks matched. Across all steps and modes the worst absolute final divergence was 4.15e−7/s or less, net door rate below 1.05e−16 m³/s and ledger errors below 4.66e−10 J and 5.51e−14 tracer units. Maximum differences from Exact were 3.33e−8 m³/s or less in gross rate, 1.66e−6 K in mean or stratification and 3.52e−6 units in room or lower inventory. Pointwise differences reached 1.14e−5 K, 8.54e−8 tracer units per cell, 2.95e−7 m/s in velocity and 6.51e−7 in discrete pressure gradient (rounded upper bounds). The policies meet this tolerance contract without requiring bitwise agreement.

## Decision

Retain Reduced as the simple comparison when coordination becomes expensive. Revisit fallback on a demonstrated independent-convergence failure or a measured cost advantage. The earlier fixed-work failure cannot establish a general need for edit fallback. Preserve independent storage, publication and consumer cadence while testing pressure clocks owned by connected calculations.

Proposed [EF.2C](../PROJECT_MEMORY/FUTURE_RESEARCH.md) should attribute interior work directly, isolate the benefit of the existing warm start and compare bounded alternatives at matched final residual and environmental quality. These measurements do not isolate the cost of every relaxation or establish independent scheduling. No runtime change or subsequent checkpoint started.

Plan 0bfce2a, implementation 2e8c558, evidence 9e8624c. Four timed processes matched the audit on final hashes, sweeps, tests and refreshes. Regenerated summary and dashboard matched the archived files byte for byte. EF.2A evidence verification, EF.1 checks, ordinary verification and the Release solution build passed.
