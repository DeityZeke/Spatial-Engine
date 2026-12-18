# Consolidation.2E · Post-consolidation assessment

18 December 2026 · Ready for independent review. [Frozen plan](Consolidation.2E-plan.md) · [Interactive dashboard](evidence/consolidation.2e/index.html) · [Reproduction and viewer instructions](../scripts/Consolidation2E/README.md)

**Keep Compact installed. Recommend Next for a controlled ordinary consumer pilot.** Fresh comparisons support smaller occupancy storage, faster common reads and edits, useful reuse of acquired geometry and cheaper sparse observations. An implementation that wins in empty space can lose in a loaded room. Fixed chunks, explicit contacts, dense Fine and direct calculations remain important alternatives. No whole-application multiplier can be inferred without an actual migrated application.

[Core and objects](Consolidation.2E-Core.md) · [Wind, heat and integration](Consolidation.2E-Environment.md) · [Smoke](Consolidation.2E-Smoke.md) · [Independent HeatRoom](Consolidation.2E-HeatRoom.md) · [Runtime](Consolidation.2E-Performance.md) · [Memory](Consolidation.2E-Memory.md) · [Implementation matrix](Consolidation.2E-Selection.md) · [Decision record](Consolidation.2E-Decision.md)

## Measured performance

Same-machine elapsed medians with median paired changes. Compare within each row. F0 is installed Compact. Sparse and full smoke observations each include step, publish and sample. No dynamic switching. Workshop has its own environmental owners. Heat uses the matched adapter.

| Service | Control | Candidate | Paired time change |
|---|---:|---:|---:|
| Random point, 4,096 sites | F0 57.6 ns | Next 19.3 ns | −66.5% |
| Aligned mask with extraction | F0 2,391 ns | Next 35.2 ns | −98.5% |
| Copy 256 positions | F0 654 ns | Next 515 ns | −20.9% |
| 256 scattered edits to visibility | F0 130.06 µs | Next 57.64 µs | −55.7% |
| Closest approach 4,096 m | F0 217 ns | Direct Next 2,692 ns | +1,160% |
| Material and heat replay | F0 54.27 µs | Next words 44.31 µs | −18.3% |
| Combined workshop | Full 6.876 ms | Patch 6.117 ms | −11.1% |
| Combined workshop | Full 6.876 ms | Hybrid 8.394 ms | +21.7% |
| Smoke tick 12 | Fine 1.133 ms | Local 0.093 ms | −91.8% |
| Smoke tick 112 | Fine 1.263 ms | Local 2.148 ms | +70.1% |

Fixed chunks beat Next on copying and large edit batches. Clipping fixes the distant approach here but can cost 21 µs on membership changes. Mixed detail can slow an unrelated ray. Reuse loses on scattered reads. The workshop saves wall time at higher allocation and without demonstrated CPU savings. Loaded smoke crosses over between sampled wet populations in one history. A reliable switch would require transition and retention evidence.

## Managed ownership

First memory worker per fixture, bytes. History includes the current view. These are overlapping ownership states. Allocation, temporary storage and process peaks have separate boundaries.

| Fixture | Before B | After B | Change |
|---|---:|---:|---:|
| Ordinary writer and current view, Compact → Next | 32,384 | 23,448 | −27.6% |
| 65,536 isolated roots, Compact → Next | 26,597,416 | 3,154,448 | −88.1% |
| Eight extra spread histories, Compact → Next | 2,054,376 | 1,126,120 | −45.2% |
| Sparse smoke live, Fine → Local | 592,680 | 58,304 | −90.2% |
| Loaded smoke live, Fine → Local | 591,248 | 648,128 | +9.6% |
| Loaded smoke with eight older views, Fine → Local | 10,030,032 | 3,170,696 | −68.4% |
| Local edits and eight older views, Copy → Pages | 3,234,480 | 973,312 | −69.9% |
| Hatch edge capacity, Full → Patch | 1,310,720 | 2,621,440 | +100% |

## Independent finding

HeatRoom reproduced both complete histories and the original primary replay frames. All three linked runs met the four directional probe criterion at 5.0 s. Air at the ceiling above the heater crossed +0.25 K at 9.8 s. Mean tick time 169.44 µs hides the more expensive rise and long cheap cooldown. A synchronized update across 64 independent active rooms averaged 37.9 ms in the initial window. The fixed closed room demonstrates a missing validation target for cheaper thermal models. See the [future thermal revisit](THERMAL_REVISIT.md) for conditions on circulation, energy and visual fidelity.

## Coverage and reproducibility

[29 workload groups](evidence/consolidation.2e/coverage.csv) include 22 with representative fresh measurements, five verified for correctness and two deliberately deferred historical sweeps. Individual unsupported services and unstable cases remain in the evidence. Terrain, changing weather over irregular geometry, general mixed detail, rich public object discovery, arbitrary cross-room flow, dense transitions and live rendered game cost remain unresolved in whole or in part. Of 1,179 primary timing rows 272 failed stability. Control-only duplicates limit some original harnesses to descriptive use.

The [revision map](evidence/consolidation.2e/implementations.csv) covers unchanged implementation input ae6a3d1 including independent HeatRoom and three viewer UIDs after 7bfb1b9. The separate frozen Activity control uses 0d52f51. The plan was committed at 64f5e4f before collection. [Launch records](evidence/consolidation.2e/launches.csv) identify 43 workers at d9790ce and 17 at 8736a7a. Source adapters were added at 44e5bb4. Raw and derived evidence committed at 86f2294. Offline verification at a0b31da.

| Category | Groups | Used / cap |
|---|---|---:|
| Core and traversal | core, travel, detail, extra, options | 15 / 15 |
| Objects and terrain | terrain, objects | 6 / 6 |
| Environmental | air, smoke, transfer, legacy, thermal, dense | 18 / 18 |
| Integration | mix, fire | 6 / 9 |
| HeatRoom | reference, room | 4 / 6 |
| Memory | memory, ownership | 4 / 8 |
| Diagnostics | check | 1 / 8 |
| Godot | visual, ordinary, player | 6 / 6 |
| Total | No worker failures or retries | 60 / 76 |

[Verification](evidence/consolidation.2e/verify/) includes clean Release solution and optimized Debug viewer builds, [176/176 groups](evidence/consolidation.2e/verify/tests.log), 2,847 aligned groups, 3,000 independent rays, 9,216 offset masks, four concurrent 6,000-revision tests, 38 smoke controls, 134 transfer checks and standalone Next, Objects, Carrier, Wind, Flow, Thermal, Smoke and Activity clients. These checks are separate from benchmark launches. The [ordinary](evidence/consolidation.2e/ordinary/) and [Activity](evidence/consolidation.2e/visual/) labs produced identical headless and rendered state files for 33 and 15 recorded states respectively. The [player](evidence/consolidation.2e/player/) traversed 261 frames in both modes. Reviewed 12 ordinary, six Activity and three player captures separately from timing. Offline regeneration matched all nine Git blobs. All seven dashboard views populated with saved data.

**Stop here.** Recommend a separately authorized 2F after independent review, with dependency checks and a verified restore path before archival. Keep the thermal revisit separate. No production transition, archival or further implementation in this checkpoint.
