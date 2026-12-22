# Source relocation · cost and publication evidence

[Qualification](Architecture-Review.1D.3B.1.md) · [Frozen gates](Architecture-Review.1D.3B.1-plan.md) · [Offline inspector](evidence/architecture.1d.3b.1/index.html) · [Measurement files](evidence/architecture.1d.3b.1/corrected/)

## Timing result

**No confirmed regression. Timing parity remains unproven.** A is 8b67212. B is 13ebe21. The same benchmark assembly and linked public voxel example load against each rebuilt Release set in separate contexts. [Machine and binary hashes](evidence/architecture.1d.3b.1/corrected/machine.txt) record Windows 10 build 19045, Ryzen 7 7800X3D, SDK 11.0.101, runtime 11.0.1, workstation GC and 2 GiB managed per process. Workers 1–3 use ordinary settings. Worker 4 disables tiering, dynamic PGO and ReadyToRun, without CPU affinity. No known overlapping heavy verification or compilation. Host scheduling and background load are uncontrolled.

[Harness](../scripts/Architecture1D3B1/Timing/Program.cs) at e8efa09 checked a deterministic offset and reversal schedule independently in each process, wrote plans before windows and compared actual rows afterwards. Every case has six pairs and three first positions per lane. [Raw example](evidence/architecture.1d.3b.1/corrected/worker1.csv) separates first invocation after setup, doubling warm-up, three calibrations and matched windows targeting 32 ms. Cold includes prior shared setup effects. Times use 10 MHz ticks, CPU is process time in 100 ns units and may include compiler and GC threads. Coarse CPU quantization prevents using it as isolated method time. See [per-worker medians, CPU means and spread](evidence/architecture.1d.3b.1/corrected/medians.csv). [Initial campaign](evidence/architecture.1d.3b.1/measure/) 40.25 s, identical-binary sensitivity 7.80 s, one [corrective run](Architecture-Review.1D.3B.1-correction.md) at ffdd4a6 64.15 s. All DLL hashes matched between runs. The correction calibrated after warming all cases, then repeated checked equal-size blocks to reach 32 ms. Both lanes use the same work per call, with different repetition counts possible. All 1,008 corrected windows lasted ≥32.0104 ms.

Ordinary median of worker medians, elapsed ns per call, percentage changes and managed bytes per call. Positive changes are slower. Unstable denotes max/min above 1.15 between ordinary workers or 1.25 inside a worker. Require repeatable >5% and >2 ns for sub-100 ns work with pinned confirmation. Four within screen, 17 unstable. Unstable means at least one spread gate failed, including pinned windows. None of the corrected ordinary medians rose by more than 5%.

| Work | A ns | B ns | Δ % | Pinned Δ % | B/call A/B | Screen |
|---|---:|---:|---:|---:|---:|---|
| aligned | 8.75 | 8.69 | -0.7 | 2.11 | 0/0 | unstable |
| classify | 5.84 | 5.84 | -0.1 | 0.89 | 0/0 | unstable |
| copy | 498.47 | 521.78 | 4.68 | 0.63 | 0/0 | unstable |
| Core.boundary | 167.13 | 157.3 | -5.88 | 0.01 | 0/0 | unstable |
| Core.budget | 87.72 | 86.45 | -1.45 | 1.85 | 0/0 | within |
| Core.empty | 2155.48 | 2124.86 | -1.42 | -0.62 | 0/0 | unstable |
| Core.gap | 292.38 | 289.44 | -1.01 | 0.37 | 0/0 | unstable |
| Core.short | 142.61 | 133.42 | -6.44 | -0.37 | 0/0 | unstable |
| Heat.views | 38522.2 | 38108.38 | -1.07 | -1.21 | 42648/42528 | unstable |
| held | 5.2 | 5.18 | -0.44 | -0.56 | 0/0 | unstable |
| Next.boundary | 301.24 | 300.24 | -0.33 | -0.83 | 0/0 | unstable |
| Next.budget | 96.39 | 95.37 | -1.06 | -0.47 | 0/0 | unstable |
| Next.empty | 3036.04 | 3068.58 | 1.07 | -2.47 | 0/0 | within |
| Next.gap | 580.06 | 583.75 | 0.64 | -0.31 | 0/0 | unstable |
| Next.short | 119.31 | 117.2 | -1.77 | -1.51 | 0/0 | unstable |
| offset | 136.56 | 131.83 | -3.46 | 2.83 | 0/0 | within |
| point | 4.82 | 4.81 | -0.12 | -0.14 | 0/0 | unstable |
| publish1 | 202.86 | 202.57 | -0.14 | -4.77 | 2920/2920 | unstable |
| publish256 | 31425.65 | 32315.2 | 2.83 | -7.25 | 218944/218944 | unstable |
| Quarter.64 | 167.42 | 166.8 | -0.37 | 0.23 | 0/0 | within |
| voxel | 61651.65 | 62901.44 | 2.03 | -5.97 | 188729.37/188729.37 | unstable |

### Interpreting the correction

* 467 initial windows fell below the planned 12 ms. That screen (five within, 15 unstable, one mixed) is excluded. The largest ratio, Next.short, came from two distinct timing bands. Worker A/B medians were 117.8/39.7, 40.1/115.8 and 42.7/122.4 ns. The faster assembly switches. Pinned medians were 118.2/120.7. Next.empty, gap, budget and boundary also change bands. Optimized stepper listings and strict answers agree. Tier or layout sensitivity is plausible, precise cause unresolved.
* In that initial run Core.empty increased in all ordinary workers. Pinned +0.17%. A [same-baseline DLL diagnostic](evidence/architecture.1d.3b.1/identical/worker1.csv) produced 1,978.26/2,098.84 ns (+6.1%) with identical bytes. It also yielded Next.short 114.19/117.72 ns. It demonstrates sensitivity for Core.empty and did not reproduce the largest Next swing. It cannot establish equivalence.
* Initial Heat.views and 256 scattered presence-preserving edits increased in all ordinary workers. They failed stability and pinned confirmation. Identical-binary medians were 38,108/37,579 and 34,464/34,471 ns. The corrected Heat.views and batch changes were −1.07% and +2.83%.
* **Corrected observations.** Next.short now spans 116.88–120.69 ns for A and 104.13–119.03 for B, with one pinned window spread of 1.26. No short-ray regression established. Copy was slower on all three ordinary workers (+23.31 ns median), below the frozen threshold, +0.63% pinned. Voxel includes building terrain, oracle copies, edits, checks and retained history with logging disabled. It took 58.05/62.15, 62.32/62.90 and 61.65/64.16 µs. Its median change was +1.25 µs, pinned −5.97%, with A worker 1 spread 1.79. Voxel process CPU ranged from 53.78 to 69.93 µs for A and 58.67 to 64.24 µs for B across ordinary workers. No new recurring allocation on free operations. Do not ascribe small allocation differences on complete jobs to the move.
* [1D.2A](Architecture-Review.1D.2A-performance.md) measured corrected Next.empty 3,095.9 ns, Next.gap 584.9 ns and Heat.views 39,746.7 ns with related fixtures. The present candidate gives 3,068.58, 583.75 and 38,108.38. That report also flagged unstable rays. Different caller mix, calibration and schedules preclude longitudinal speed claims. [2E](Consolidation.2E-Core.md) Next random point 19.3, aligned word 35.2, seam 228, copy 515 and single write 417 ns used different residency, acquisition and staging. Here point and word reuse one held view, copy returns 256 cells, and the writer alternates a second cell in already-present roots. No cross-study ratio is a migration effect.

## Fixed local demand and shallow worlds

The [structural harness](../scripts/Architecture1D3B1/Structure/Program.cs) ran against the unchanged start and candidate with no algorithm changes. Each listed root is resident with one occupied cell. The partition mix is independently expressed and verified against the public census. For histogram n, the mean rows encountered by a uniform resident choice is Σ n² / Σ n. Deleting one root copies one fewer row in that partition. The face fraction for a full X×Y×Z box is one minus the product of max(d−2,0)/d over the axes.

| Shape in roots | Roots | Max | Weighted mean | Face % | Centre removal copied | Clip/Coarse rescanned |
|---|---:|---:|---:|---:|---:|---:|
| 64×1×64 | 4,096 | 28 | 16.997 | 100 | 21 | 4,095 |
| 64×2×32 | 4,096 | 27 | 16.861 | 100 | 17 | 4,095 |
| 16×16×16 | 4,096 | 26 | 17.206 | 33.008 | 23 | 0 |
| 64×16×64 | 65,536 | 302 | 256.953 | 17.883 | 263 | 0 |
| 256×1×256 | 65,536 | 303 | 257.076 | 100 | 259 | 65,535 |

All independent predictions agree at requested precision. The two short layouts and the wide sheet have no interior Y root. Removing a horizontally central root touches only a vertical face, triggering complete accelerated rescans even when the final box is unchanged. A changed occupied cell leaving the root resident incurs no such scan. Direct avoids all envelope scans. It still copies touched partitions.

[Histograms](evidence/architecture.1d.3b.1/layouts.csv) also cover negative and translated 64×2×32 (max 28 each), line, seeded sparse and concentrated layouts. At 4,096 roots the line and collision case match [3A](Architecture-Review.1D.3A-performance.md) on 16 and 4,096 rows respectively for the existing-root edit. Translation changes bucket selection. Enlarging the declared clip box around the same short probe preserved answers. This does not establish demand-independent cost for long paths.

[Before](evidence/architecture.1d.3b.1/work.csv) and [after](evidence/architecture.1d.3b.1/moved.csv) each contain 960 records across ten layouts, three modes, with and without retaining the initial reader, 16 operations in sequence. Checks cover discard, no-op, edit and undo, centre and edge deletion with restoration, eight-root batch and three add/remove cycles of a unique outer extreme. Diagnostic reflection checks exact post-edit envelope and Coarse counts against a separate set. Summary replacement occurs on presence changes only in Coarse. Current and retained point and ray answers, expanded extent and zero-budget stops are checked. Removal of a unique outside root can permit accelerated rejection without spending a probe. A stale oversized envelope could instead exhaust the budget.

Publish B covers the calling thread during Publish alone. Directory B is logical table and row storage, excluding headers, writer, payload, summary and transient work. Extra held directory B counts only replaced arrays still needed by the initial reader. Its singleton blocks have zero separate payload. Summary entry counts are distinct from capacity. Current-only excludes long-term history, retaining the immediately previous view during inspection. No measurement of reclaimed heap or peak RSS is implied. All 960 rows agree on work and outcomes. One isolated allocation difference occurred for held Direct collision removal (198,840 versus 200,688 B, see raw rows for lane order). No recurrence established. A 65,536-root sheet centre removal retained 14,528 additional directory bytes and copied 259 rows independent of accelerated rescanning.

**Keep Direct as ordinary default.** Revisit per-axis face counts, incremental envelope repair, adaptive partition counts, persistent hierarchical or ordered directories, streaming-specific organization and historical inherited/storage controls in 3B.4. Match proof and budget semantics, history, memory, construction and complete edit/query time. No optimization or world-scale timing extrapolation here.
