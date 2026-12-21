# Architecture Review.1D.1 · Installed thermal costs

[Decision](Architecture-Review.1D.1.md) · [Frozen plan](Architecture-Review.1D.1-plan.md) · [First campaign](evidence/architecture.1d.1/primary/summary.csv) · [Correction protocol](Architecture-Review.1D.1-confirmation.md) · [Confirmation](evidence/architecture.1d.1/confirm/summary.csv) · [All confirmed pairs](evidence/architecture.1d.1/confirm/pairs.csv)

## Complete operations

Elapsed µs per replay. Median of three ordinary worker medians. Percentages use those headline medians. Ranges use matched worker medians including the pinned check. Bytes are the 1C lower median across nine warmed ordinary allocation samples per lane. All three targets meet the gate in every worker.

| Operation | A installed original | B installed public copy | Saved | Reduction | Paired range | A and B bytes each |
|---|---:|---:|---:|---:|---:|---:|
| Historical views | 43.438 | 38.353 | 5.085 | 11.71% | 9.69–17.67% | 42,648 |
| With geometry writers | 45.465 | 39.957 | 5.507 | 12.11% | 11.85–15.44% | 54,624 |
| Editable workshop | 1,916.377 | 1,609.669 | 306.708 | 16.00% | 15.27–22.71% | 1,989,552 |

Historical uses eight roots, a heater, three advances and two replacements back to held geometry. Writers includes the original two geometry publications. Workshop builds a 3³-root surface, applies eight edit batches including cancellation, moves then removes the heater and advances ten times with publication and sampling. No extra history is held for shop0. The [original tape](../experiments/Architecture.1C/Tape.cs) is unchanged.

| Increment beyond installed B | Frozen public copy µs | C direct Compact µs | C saving vs B | Paired C range | E native Next µs |
|---|---:|---:|---:|---:|---:|
| Views | 39.186 | 37.897 | 0.455 µs / 1.19% | −0.80–3.40% | 37.903 |
| Writers | 40.299 | 39.870 | 0.087 µs / 0.22% | −1.21–2.30% | 38.576 |
| Workshop | 1,629.798 | 1,571.267 | 38.402 µs / 2.39% | 1.81–3.51% | 1,544.304 |

Direct C also saves only 3.59% versus the frozen public copy on workshop, 2.52–4.03% paired. E saves 4.06% versus B on workshop with mixed screening. These are comparative experimental implementations. Changing the owner of the world is a separate decision. No stable complete C-over-B win appeared in the original [336 comparisons](evidence/architecture.1d.1/primary/pairs.csv). Only sparse, surface and random isolated scans passed that incremental screen.

[Historical recomputation](evidence/architecture.1d.1/recheck.txt) from archived w1–4 shop0 raw rows gives A/B/C/E 1,938.4625 / 1,626.4947 / 1,566.4100 / 1,554.6476 µs. Relative gains over A were 16.09%, 19.19%, 19.80%. C over B reached 3.69%, with individual pairs 1.93%, 1.07%, 4.12%, 1.13%. E over C reached 0.75%. These original values provide context only. No cross-date subtraction enters selection.

## Measurement controls and qualification

[Comparison code](../experiments/Architecture.1D.1/) loads actual pinned and current Thermal binaries in separate AssemblyLoadContexts using the same Core bytes, same host IL and pre-bound delegates. Only isolated installed mask scans call a private delegate. C, E and PublicCopy are copied historical experimental drivers with their own code generation. Thus incremental comparisons include those implementation differences. The [release hashes](evidence/architecture.1d.1/confirm/release.csv) are verified against each build, with loaded paths and hashes checked per worker. Git revision and build paths can change PE hashes. The harness needs Next, the installed Thermal client does not.

Windows x64, .NET 11.0.1, workstation concurrent GC, interactive latency, 10 MHz clock, 2 GiB managed limit. Three fresh sequential Release workers at ordinary runtime defaults then one with tiering, PGO and ReadyToRun off. Pinned refers to runtime settings. No processor affinity claim. Reverse, rotate one third, then reverse rotated order. Each window checks result and accumulated checksum, and the summary verifies answer equality across lanes and workers. Timing excludes proof logging, setup where indicated and diagnostic collections. Per-window rows retain counts, wall ticks, current-thread allocated bytes, collections by generation and pause ticks.

First run at e92fead, 197 cases per worker. Four interleaved 12 ms warmups, 25 ms calibration toward ~32 ms samples, three samples with alternating order. Workshop 1,891.02 → 1,627.33 µs and writers 45.46 → 39.82 were unstable. Workshop max/min reached 1.3445 and 1.4649, writers 1.4809 and 1.2685. Views 43.19 → 38.34 had mixed paired effects. No repeatable screened complete regression. No gate relaxation.

One [confirmation](evidence/architecture.1d.1/confirm/) at e973caa on all targets and B expansion controls, 22 cases per worker. Six 32 ms warmups, 64 ms calibration, each sample sums twelve interleaved windows including interruptions. Raw parts retained. Required within-worker max/min ≤1.25, ordinary median max/min ≤1.15, and ≥5% plus ≥1 µs in all four pairs. Worst A or B primary ratios were 1.0881 and 1.0329. Minimum matched savings were 4.21, 5.32 and 289.37 µs. Pinned A → B was 55.55 → 45.73, 57.08 → 48.27, 2,484.38 → 1,920.26 µs. No further timing reruns.

[First activity](evidence/architecture.1d.1/primary/activity.csv) and [confirmation activity](evidence/architecture.1d.1/confirm/activity.csv) estimate 0.49–0.76 other cores by differencing processes surviving each worker. Short-lived work can be missed. No claim of an idle system or identified cause. Total timed process envelopes about 310 s. Worker wall 32–47 s, process CPU 32.73–46.55 s, peak working set 91.6–107.1 MB including experimental contexts. These are process totals. No per-operation CPU attribution. Repeat zero captures first invocation after case setup, sensitive to JIT and order. Ordinary confirmation workshop cold ranges A 28.90–33.89 ms and B 22.88–30.15 ms. These are neither application startup nor repeatable cold advantages.

## Other workloads and attribution

Original screen only. µs per operation, rounded. Mixed or noisy means inconclusive. Keep these observations separate from confirmed targets.

| Work | A | B | Interpretation |
|---|---:|---:|---|
| Read 8 roots | 2.877 | 0.468 | strong isolated |
| Initialize small room | 6.953 | 7.030 | noisy |
| Replace after prepared start | 10.674 | 8.334 | noisy |
| Publish and sample | 1.465 | 1.398 | noisy |
| Advance after replacement | 2.653 | 2.645 | immaterial |
| Construct two geometry views | 1.255 | 1.307 | noisy |
| Workshop retaining 1 / 8 | 1,893.76 / 1,900.79 | 1,636.25 / 1,641.07 | both pass |
| Static 100 updates | 291.58 | 291.13 | immaterial |
| Edit every 1 / 10 / 100 updates | 1,411.86 / 403.42 / 304.98 | 1,209.59 / 389.57 / 302.91 | pass / mixed / noisy |
| Few cells in one root / seam | 34.33 / 43.40 | 30.86 / 38.07 | both pass |
| No-op / cancellation / one / eight | 37.49 / 37.43 / 34.07 / 96.84 | 36.05 / 35.55 / 30.58 / 84.97 | noisy |
| All / unknown edit list / external | 791.31 / 772.08 / 39.14 | 730.04 / 712.23 / 37.57 | mixed / noisy / noisy |

| Distribution | Scan A → B | Construct and publish A → B | Screen scan / construction |
|---|---:|---:|---|
| Empty | 0.916 → 0.877 | 5.695 → 5.694 | mixed / immaterial |
| Full | 2.377 → 2.277 | 7.023 → 7.053 | noisy / noisy |
| Rare | 6.134 → 1.349 | 37.069 → 29.218 | pass / noisy |
| Sparse | 92.658 → 15.559 | 690.53 → 588.03 | noisy / pass |
| Surface | 80.665 → 17.187 | 525.70 → 458.93 | pass / noisy |
| Alternating | 92.435 → 21.603 | 642.31 → 588.78 | noisy / mixed |
| 256 mixed, seed 17117 | 452.154 → 58.826 | 3,496.70 → 3,166.43 | noisy / noisy |

Other distributions use 64 roots. Random C and E scans cost 17.15 and 5.52 µs. The 256 classifications formerly required 16,384 points and now 256 copies. Historical and workshop keep 24 and 243 classifications, respectively. Their 256 and 15,104 points become four and 236 copies. [Work trace](evidence/architecture.1d.1/primary/work.jsonl) traversal fields describe a separate direct visitor. Do not charge those counts to public enumeration.

Example instrumented replacement, 64 roots, one local change. 144.5 µs inclusive, of which connection work took 98.1, mapping 1.5 and stability 2.1. The remaining 42.8 includes acquisition, mask staging, reconciliation and overhead. No separate pure reconciliation timing. 190 global leaves, 1,140 probes and 502 packed contacts. These individual traced intervals indicate structure only. Do not add isolated operations or traced timings to complete replay costs.

## Extent, occupancy and storage

The expanded-world test varies a caller-declared half-extent in ticks around a fixed 8-root operation. Core stores no dense extent. B took 20.714, 20.608 and 20.612 µs at 128, 256 and 536,870,912. Doubling varied by less than 1.4% in every matched worker. All allocated 65,616 B by the summary convention. X translations ±100 million metres took 20.568 / 20.575 µs, versus 20.953 at origin. Treat small translation differences cautiously. Exact relative state, 12,416 B local logical payload and 14,977 B held managed estimate persisted throughout.

Adding 256 distant occupied roots raised complete B time to 88.747 µs, allocation to 395,752 B and held estimate to 155,089 B. It includes writing the extra geometry. Local thermal payload stayed fixed. Increasing actual local demand to 64 / 256 / 512 roots gave B 30.58 / 62.88 / 105.85 µs versus A 34.07 / 66.52 / 110.13 in the original campaign. Inconclusive gains. Local payload grew to 13,312 / 26,624 / 51,200 B. [Supplemental retention](evidence/architecture.1d.1/retention.csv) distinguishes current solver edge/list/scratch bytes, selected geometry arrays and held managed history. These overlap or describe different lifetimes and must not be summed.

[Before](evidence/architecture.1d.1/before-work.jsonl) and [after](evidence/architecture.1d.1/confirm/work.jsonl) measured 142,577 and 1,129,489 B per workshop history retaining one and eight observations respectively. These are approximate managed deltas across 24 groups with explicit collections outside timing. Weak sentinels retired. Logical workshop solver payload ended at 175,360 B in both. No new retained fields. No recurring mixed acquisition allocation in the 10,000-call tests. Complete operations still allocate, e.g. noisy 256-root construction ~5.81 MB with a ~536 B difference in reported allocation. No claim of universally identical allocation or bounded lifetime beyond these tests.

[Stack extract](evidence/architecture.1d.1/stack.txt) from a separate tiering-off x64 diagnostic shows five pushes and 208 B fixed reservation plus 0x600 B for 64 × 24-byte GridPoint. This is 1,784 B in the helper excluding return address and callees on this JIT. Storage lasts one mixed invocation, outside the caller's unbounded loop frame. Homogeneous and Lean reads skip it. Release Thermal grew 112,640 → 113,152 B (+512). Core remains 372,224 B. Next's 44,032 B stay outside this deployment.
