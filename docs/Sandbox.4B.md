# Sandbox.4B — Wind continuity, downstream expansion and recovery

**Ready for independent review as a bounded experiment.** The openings produced concentrated, widening streams. Exact beam recombination worked when the exposure rule explicitly restored uniform wind. Combined interpolation and anticipation reduced coarse trapping but retained a substantial stationary region. Keep the 4A controls and dense reader. Neither physical conservation nor a production layout follows from this result.

Start `93c3dbb81f111349f589727e126b50fbbde6d6de` (accepted [4A](Sandbox.4A.md)). [Frozen plan](Sandbox.4B-plan.md) `5b09a3c3acfee07f9d51a3b31da708b66364d5db`. [Tested implementation](evidence/sandbox.4b/revision.txt) `ea111ee5d452308eb7d8ea804d1d392c44c055a5`. [Quick start](Downstream-QuickStart.md) · [Evidence](evidence/sandbox.4b/)

**Supplement.** [Original-world workload comparison](Sandbox.4B-Original.md) · [Interval dashboard](evidence/sandbox.4b/original/dashboard.html). The separate diagnostic uses three additional diagnostic workers. The original results and decisions below stand.

## Visual review

Open **Wind recovery**. Compare A3 with spread disabled against Blend 2 and 16 m of spread. Streaklines and smoke display the same massless tracks. Switching interpolation affects consumption while the cell arrows continue to show raw velocity.

[Original posts](evidence/sandbox.4b/posts-control.png) · [Spread and recovery](evidence/sandbox.4b/posts.png) · [Smoke](evidence/sandbox.4b/posts-smoke.png) · [Constrained duct](evidence/sandbox.4b/duct.png) · [Raw wall](evidence/sandbox.4b/wall-raw.png) · [Interpolated wall](evidence/sandbox.4b/wall-interpolated.png) · [Wall smoke](evidence/sandbox.4b/wall-smoke.png)

![Workshop doorway and spreading interior stream](evidence/sandbox.4b/workshop-open.png)

The converging lanes, shelter and gradual broadening are readable. A single perfectly centered tracer can still follow a straight path while the velocity field spreads. Fixed lines remain conspicuous, especially in clear air. Right-angle changes and still points persist at obstacles. Smoke makes the grid less obvious and supplies no extra physics. No observed leak or resolution seam in the matched cases. Stills cannot rule out every temporal defect. The return to exact background at a fixed distance is a conspicuous modeling assumption.

## What changed

The [wind owner](../src/Spatial.Flow/WindExpansion.cs) handles propagation and publishes the existing immutable point/batch view. The consumer needs no route, exchange or beam state. The selected variant uses 4A Blend 2 on the approach, followed by up to 16 one-metre downstream updates in space. An emerging air lane starts a window. At each eligible transverse face the faster stream gives one eighth of the signed difference to its neighbor using frozen inputs. Receiving the first supply is expansion. Subsequent exchanges reduce variation. No transfer can propagate twice during one such step. A bounded lateral cue represents turning in the sampled vector. Neither that cue nor trajectories are the quantity being balanced.

Recovery is separate. Only an exterior-enabled, fully clear plane and an already supplied lane permit adjustment toward the authored background. The adjustment closes the remaining difference over the remaining steps. The last step sets exact equilibrium. An upstream anticipation window takes precedence. A small solid anywhere in the plane can inhibit recovery elsewhere. A newly opened lane can restart the window. These simplifications matter in a sequence of obstacles. No solver advances in time while inputs are unchanged.

### Directional conflict and turns

[Six paired diagnostics](evidence/sandbox.4b/continuity.csv). Each trajectory comparison uses the original 512 releases. Onset is the first lateral speed ≥0.05 m/s. Adjacent angles compare 0.125 m spaced samples. Path percentiles exclude steps ≤1° and the near-zero motion exclusions in the plan. Counts apply to all valid steps.

| Approach, lookup | Onset m | Max adjacent ° | >30° / >60° turns | Turns >1° per m | Turning p50 / p95 ° | Near-still m³ | Grid trapped / pending |
|---|---:|---:|---:|---:|---:|---:|---:|
| A3 raw | 1 | 90 | 684 / 668 | .115 | 90 / 90 | 4 | 500 / 0 |
| A3 interpolated | 1.375 | 20.15 | 144 / 80 | .829 | 1.19 / 23.23 | 1.696 | 212 / 0 |
| Early 2 raw | 3 | 54.74 | 382 / 48 | .124 | 35.26 / 90 | 4 | 500 / 0 |
| Early 2 interpolated | 3.25 | 10.01 | 64 / 64 | .063 | 15.51 / 90 | 1.664 | 204 / 8 |
| Blend 2 raw | 3 | 54.74 | 382 / 48 | .123 | 35.26 / 90 | 4 | 500 / 0 |
| Blend 2 interpolated | 3.25 | 14.74 | 64 / 64 | .063 | 11.71 / 90 | 1.696 | 212 / 0 |

All six have 90° maximum path turns and 496/512 ordinary first passages. Maximum entry turns for interpolated A3, Early 2 and Blend 2 were 42.22°, 24.15° and 19.43°. Unexpanded controls have straight exits. In the expanded free-wall edit replay the maximum around an edit reached 90° raw and 84.95° interpolated. [Raw toggle](evidence/sandbox.4b/toggle-free16-False.json) · [Interpolated toggle](evidence/sandbox.4b/toggle-free16-True.json)

With spread enabled the maximum free-wall exit turn reached 40.77° in both replays. The [raw duct](evidence/sandbox.4b/toggle-duct16-False.json) and [interpolated duct](evidence/sandbox.4b/toggle-duct16-True.json) had maximum exit turns of 0° and 13.13°. Closure engulfed four points per free-wall replay and 13 raw or five interpolated duct points. All four replays recorded zero attempted invalid motions before correction and zero accepted crossings into closed geometry.

**Both combined cases clear the 50% reduction gates against A3 raw.** The 500 midpoint samples estimate only the four suspect cubic metres. All raw controls trapped all 500 grid and 240 repeated line points. Every interpolated variant passed exactly 288 grid points (120 gap, 168 outside) and 192/240 line points. The apparent eight-point improvement for Early 2 reflects pending points. Line non-arrivals were 48 trapped for interpolated A3, 44 trapped and four pending for Blend 2, and 48 pending for Early 2. Median grid residence fell from 32 s to 7.87, 8.12 and 9.47 s respectively, with the 95th percentile still 32 s. All interpolated variants freed 32/40 offset probes while exact centers remained. Opposite route shares of 0.5 toward each destination still yield zero at the axial sites. No invalid or blocked moves occurred on the sampled grids.

The grid and line interpolator fell back to raw on 822,744/1,394,356 samples with A3, 826,148/1,455,988 with Early 2 and 820,508/1,386,376 with Blend 2. This is substantial near the wall. The interpolation stencil rejects any solid or unresolved support. Retain **Blend 2** as the practical approach control. Raw Blend 2 matches the lowest >60° count without early sends. Add interpolation for off-center passage and fewer >30° turns. Early 2 interpolated has the smallest adjacent angle, without a passage gain. The six diagnostics are behavioral and do not establish a timing ranking among samplers.

## Transport, profiles and recombination

[Per-plane measurements](evidence/sandbox.4b/profiles.csv) · [Constant-flow duct width](evidence/sandbox.4b/width.png) · [Velocity sections](evidence/sandbox.4b/sections.png). Each column sum is signed axial velocity times 1 m² over the unblocked cross-section, independently sampled after publication. Compare with prescribed + supply − damping − rejection. The approach cue can lower sampled normal velocity without changing an offer. Signed sums in those layers remain explicitly separate. Fixed-window transfer has no pressure, time-dependent entrainment or vector momentum balance.

| Distance after opening m | Duct peak m/s | Duct area >0.05 m/s, m² | Duct RMS radius m | Free plane peak m/s | Free mean absolute deviation m/s |
|---:|---:|---:|---:|---:|---:|
| 1 | 2.000 | 5 | .707 | 2.172 | .541 |
| 2 | 1.250 | 13 | 1.000 | 1.731 | .417 |
| 4 | .660 | 13 | 1.412 | 1.333 | .275 |
| 8 | .323 | 21 | 1.941 | 1.176 | .130 |
| 16 | .162 | 37 | 2.457 | 1.000 | 0 |
| 32 | .162 | 37 | 2.457 | 1.000 | 0 |

The duct admitted 4 of 49 m³/s. The −3 and −2 m approach samples measured 37 and 25 against the unchanged offer of 49. At the posts the corresponding measurements were 244 and 232 against 256. Every downstream section retained 4 with no background term. The A3 control stayed at one active square and peak 4. Peak, width and initial participation passed. **The doubling target missed** using the observed 2 m area as denominator. At 8 m, 21 < 2 × 13. The fixed 16-step limit leaves a residual profile to the boundary.

Free A retained the 4 m³/s gap and 110 m³/s outside. [Mixing alone](evidence/sandbox.4b/free-16.json) stayed at 114 and left .152 m/s mean deviation at 16 m. [Recovery over 16 m](evidence/sandbox.4b/free16.json) supplied 20.147 and damped 13.147 m³/s cumulatively, giving 121. The [8 m case](evidence/sandbox.4b/free8.json) supplied 25.500 and damped 18.500. These are explicitly external adjustments. Neither restored total is evidence of conservative expansion. Both reach zero mean deviation against .7355 m/s for A3.

### Three posts

[Post variations](evidence/sandbox.4b/posts.csv) · [Full baseline](evidence/sandbox.4b/posts-baseline.json) · [Beam count](evidence/sandbox.4b/fragmentation.png) · [Peak speed](evidence/sandbox.4b/peak.png)

| Case | Left / right m³/s | Peak left / right m/s | Exterior / over top m³/s | Left / right tracers out of 512 |
|---|---:|---:|---:|---:|
| 2 m gaps | 32 / 32 | 2 / 2 | 192 / 0 | 64 / 64 |
| 1 m gaps | 24 / 24 | 3 / 3 | 208 / 0 | 48 / 48 |
| 3 m gaps | 40 / 40 | 2 / 2 | 176 / 0 | 80 / 80 |
| 4 m deep | 32 / 32 | 2 / 2 | 192 / 0 | 64 / 64 |
| Middle shifted +1 m | 40 / 24 | 2 / 3 | 192 / 0 | 80 / 48 |
| Half height | 15 / 15 | 2 / 2 | 183 / 43 | 28 / 28 |

All post cases completed 512/512. Half height sent 88 points above the obstacle band and 368 outside. Classification uses actual passage coordinates. The legacy tracker's wall-specific exterior flag does not identify post gaps. Baseline median and p95 residence were 42.50 and 46.94 s versus 42.50 and 42.50 s in A3. The extended channel delayed spreading. At 4 m, baseline velocities in lanes 11, 15 and 19 behind the three posts were .727, .763 and .758 m/s. All three were zero under A3. Standard deviation fell from .421 at exit to .037 at 8 m and zero at 16 m.

The four inlet squares split into 106 at the posts and peaked at 256, fragmentation 64×. By 16 m they returned to four, merge recovery 100%. The plane at the posts still had two intact 8 × 8 footprints. Cumulative external supply and damping each reached 10.125 m³/s. The unchanged total alone would conceal that intervention. A3 ended at its peak of 106. Baseline required 84 splits and 84 merges. The last restoration step drove exact equality, with 340 visits on that plane and four on the following plane. Intermediate differences persisted almost to the end. This supports **possible recombination**, without showing that checks repay their cost. No tolerance merging, deduplication or storage backend was used.

## Workshop

[Open](evidence/sandbox.4b/workshop-open.png) · [Closed](evidence/sandbox.4b/workshop-closed.png) · [Reopened](evidence/sandbox.4b/workshop-reopened.png) · [Jamb blocked](evidence/sandbox.4b/workshop-partial.png) · [Reversal](evidence/sandbox.4b/workshop-reversed.png) · [Replay](evidence/sandbox.4b/rendered.json)

The lab has its own instance of the Compact workshop. It samples the actual door and edit results within x = −24…7, y = 1…9, z = −12…9, maps ±X onto the sweep and checks every solid against the retained view. The workshop has no exterior recovery term. Door and rear window sums below are signed along world X. Interior (x = −10, below y = 8) and full exterior section (x = −20) follow the current sweep. All are in m³/s. They cover different apertures.

| Event | Door area m² | Door | Interior | Exterior | Rear window |
|---|---:|---:|---:|---:|---:|
| Initial open | 6 | 23.563 | 24.320 | 194 | 7.232 |
| 8 s closed | 0 | 0 | .760 | 194 | .663 |
| 12 s restored | 6 | 23.563 | 24.320 | 194 | 7.232 |
| 16 s one cell blocked | 5 | 20 | 20.757 | 194 | 7.014 |
| 20 s restored | 6 | 23.563 | 24.320 | 194 | 7.232 |
| 24 s reversed | 6 | −6.307 | 17.018 | 108.821 | −16 |

The opening concentrates the incoming stream, which spreads into the room. Closing withdraws the aperture on the same edit. Residual interior through-flow is consistent with the existing windows. Reversal has different upstream access. Swept motion uses the current geometry, retires engulfed points and keeps earlier tracks. No measured workshop solid leakage, accepted invalid passage or change to the held probe. Geometry and direction are scheduled, the response comes from the occupancy and wind inputs. This is useful interactive through-flow evidence in a bounded slice. No claim of whole-building ventilation or a physical transient.

### Rendered cadence

[Three hosts](evidence/sandbox.4b/hosts.csv), Windows Godot 4.7.2 mono, optimized Debug, OpenGL compatibility, RTX 4070 Ti SUPER, 1440 × 930, vsync disabled, cap 60, default timer. Each ran 1,920 intervals of two 1/120 s steps. Times in ms.

| Run | Mean frame | p50 | p95 | p99 | Max | Frames >25 ms | Max wind rebuild | Max geometry + rebuild |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 33.34 | 33.97 | 54.46 | 56.69 | 63.86 | 1,183 | 14.60 | 14.66 |
| 2 | 33.71 | 34.67 | 54.77 | 59.36 | 81.21 | 1,210 | 14.47 | 14.53 |
| 3 | 33.74 | 34.77 | 55.12 | 57.11 | 61.15 | 1,196 | 14.70 | 14.76 |

The paced hosts achieved about 30 Hz. A 32 s simulation took 64–65 s of wall time. Frame intervals include rendering, diagnostics, pacing and host work. No cause isolated, no high-resolution override and no demonstrated 60 Hz presentation. The measured synchronous edits cleared the 100 ms requirement. That interval ends at authoritative availability. Arrival of downstream particles requires further simulated travel.

## Sustained sparse comparison

[Runtime](evidence/sandbox.4b/dotnet.txt) · [CPU](evidence/sandbox.4b/cpu.json) · [Power](evidence/sandbox.4b/power.txt) · [Workers](evidence/sandbox.4b/workers.csv) · [All windows](evidence/sandbox.4b/windows.csv) · [Early, middle and late](evidence/sandbox.4b/phases.csv) · [Absolute costs](evidence/sandbox.4b/costs.csv) · [Decisions](evidence/sandbox.4b/verdicts.csv) · [Plot](evidence/sandbox.4b/dynamic.png)

One Ryzen 7 7800X3D, Windows 10.0.19045 x64, Balanced, SDK 11.0.101, runtime 11.0.1 Release, concurrent workstation GC, default tiering and dynamic PGO, 10 MHz stopwatch. Raw perf JSON includes the GC configuration and all trials. 15 fresh canonical processes, three detailed workers, two separate non-tiered diagnostics and three rendered workers. No substitutions. Correctness and capture runs excluded.

The 64 × 32 × 64 m three-screen case retains the original 512 releases. Each pair runs static then edited for 10 simulated seconds each, 100 binds at 10 Hz and 1,200 motion steps each. Static builds once. Dynamic builds eleven times and holds the old view through the following tick on each of ten edits. No isolated hold-time attribution. A is merged 4A A3. F and R repeat fine 4B. N splits and M also merges. All 4B variants use Blend 2 and 16 m exterior recovery. The raw consumer issues 614,400 live samples on D for 4B. A loses some active samples. A vs M prices the complete change including those trajectory differences.

For M, process start to campaign entry took 30.63–37.60 ms by system clock. First fixture setup took 20.80–23.89 ms, first preparation 49.95–53.53 ms inside first static episode 135.63–142.60 ms. All workers passed after five warm windows. Each then reset the scene and measured ten fresh windows ≥1 s. Across canonical processes **9/15** exceeded 10% early-to-late drift in static preparation and through publication, up to +40.16%. None exceeded it in integrated or dynamic measurements. Static phase rankings remain inconclusive. The two non-tiered F/M diagnostics stayed within the limit and gave 76.14/56.63 ms of dynamic preparation. One pair under different runtime settings cannot diagnose cause or replace canonical results.

### Absolute costs and gates

Median of ten window medians in ms per episode. Each range spans the three independent rounds. Preparation is included in through-publication time, which includes acquisition and all unchanged binds. Both are included in full cost along with world edits and consumer execution.

| Model | Static preparation | Static full | Edit preparation | Edit through publication | Edit full |
|---|---:|---:|---:|---:|---:|
| A | .60–.65 | 7.94–8.09 | 3.90–4.23 | 3.90–4.23 | 11.32–11.87 |
| F | 4.82–5.42 | 12.25–12.77 | 54.63–57.78 | 54.63–57.79 | 62.11–65.33 |
| R | 4.97–5.23 | 12.44–12.78 | 55.66–58.20 | 55.66–58.21 | 63.56–65.71 |
| N | 4.40–4.87 | 11.64–12.34 | 49.60–51.42 | 49.61–51.43 | 56.91–59.00 |
| M | 4.35–4.89 | 11.72–12.28 | 49.38–51.46 | 49.39–51.46 | 56.86–58.84 |

M added 45.24–47.56 ms of preparation and 45.14–47.51 ms of full work per edit episode over A. Full costs rose 385–420% on edits and 46–55% on static episodes. This includes approach, exchange and restoration together.

| Workload and phase | Repeat noise % | Required % | N vs faster fine % | M vs faster fine % | M vs N % |
|---|---:|---:|---|---|---|
| Static preparation | 5.04 | 10.08 | −.84 / 8.72 / 15.42 | .73 / −1.48 / 16.80 | 1.56 / −11.17 / 1.62 |
| Static published | 5.08 | 10.15 | −.86 / 8.69 / 15.42 | .73 / −1.48 / 16.79 | 1.57 / −11.14 / 1.62 |
| Static full | 3.99 | 10 | −.72 / 5.31 / 5.45 | .36 / .14 / 6.61 | 1.08 / −5.46 / 1.23 |
| Edit preparation | 6.55 | 13.10 | 5.86 / 9.22 / 10.75 | 6.56 / 5.83 / 12.38 | .75 / −3.73 / 1.83 |
| Edit published | 6.55 | 13.10 | 5.86 / 9.22 / 10.75 | 6.56 / 5.83 / 12.38 | .74 / −3.73 / 1.83 |
| Edit full | 5.80 | 11.60 | 5.01 / 8.58 / 9.56 | 5.90 / 5.49 / 10.93 | .94 / −3.39 / 1.51 |

Positive means faster. **No adaptive or independent merge comparison cleared its threshold in all three rounds.** Even the consistent dynamic direction is below the planned effect size. The 4A finding does not carry forward automatically.

### Edit and consumer costs

M individual preparation medians were 4.40–4.52 ms across dynamic workers. A took .215–.275 ms. For M the measured changed bind including acquisition took the following times in ms, excluding occupancy editing.

| Round | Changes | Median | p95 | p99 | Max |
|---|---:|---:|---:|---:|---:|
| 1 | 1,480 | 4.492 | 5.257 | 5.725 | 6.556 |
| 2 | 1,440 | 4.519 | 5.798 | 6.305 | 6.845 |
| 3 | 1,490 | 4.407 | 5.171 | 5.964 | 8.674 |

The slowest canonical change across layouts took 12.692 ms (N). M occupancy edits totaled 25.2–25.7 µs per dynamic episode. The 89 unchanged binds together took a median 2.0–2.1 µs, near timer overhead. M episode medians translate to 5.68–5.86 ms per simulated second with edits, or 94.7–97.7 µs per nominal display tick at 60 Hz. Static equivalents were 1.18–1.22 ms and 19.6–20.4 µs. These amortizations hide rebuild spikes. Whole-pair process CPU averaged 70.57–73.89 ms against 69.55–72.43 ms wall per pair, or 3.53–3.69 CPU ms per mixed simulated second and 58.8–61.6 CPU µs per nominal display tick.

Detailed M sampled live batches in 3.39 ms per dynamic episode (~181 million points/s including gathering), with 4.09 ms for movement and collision. Timing affects work. F dynamic preparation rose to 95.77 ms with instrumentation. The acquisition probe summed to a median 1.9 µs for 100 acquisitions. Sub-100-tick totals cannot support microcost rankings.

## Dense work, publication and retention

[Detailed controls](evidence/sandbox.4b/detail.csv) report the first 64 measured builds in each diagnostic worker. Median M validation, arrays and zero initialization took 23.05 µs, geometry classification 40.4 µs. The dense output is filled in place. Per-record float conversion, status, ceiling check and writes on continued tiles together measured 263.7 µs. Other direct writes are embedded in routing. There is no separate conversion pass. The 20 µs clear-span measurement refers to traversal through obstacle-free spans. These timers overlap. The 4.203 ms front includes exchange (1.978 ms) and other front work. Merge checks took .400 ms. Instrumenting short writes makes fine especially expensive.

First open visits F / N / M were 102,825 / 82,426 / 62,625. All inspected 172,000 transverse edges and wrote 131,072 samples. Visit reductions leave substantial common work. The view wraps the completed private array and publishes a reference, copying **zero payload bytes**. The M handoff timer summed to 20.8 µs over 64 builds. Treat this as an instrumented aggregate. The allocation and retention cost occurs even with that cheap handoff.

M used 231,745 bytes of scratch array payload at build time. New and retained fields each require 2 MiB, giving 4,426,049 bytes together with scratch, excluding headers, scene, tracers and garbage. Median managed allocations per episode were 2.40 MB static and 25.77 MB dynamic on the measured thread. Each rebuilt array crosses the 85,000-byte large-object threshold. M window samples peaked at 15.63 MB managed and 10.49 MB last-collection LOH. Detailed M sampled up to 19.18 MB at rebuilds. Those are process observations at different instants. An exact transient heap peak was unavailable.

M recorded gen0/gen1/gen2 counts of 601/595/592, 586/584/577 and 607/604/598 during measurement. Pause totals were 55.27, 55.48 and 56.29 ms. The total-pause counter advanced across 594, 532 and 559 dynamic build intervals respectively. Overlap cannot establish a cause of drift. Do not add pauses to elapsed costs.

### How much could be condensed?

On [D](evidence/sandbox.4b/sparse.json), 2,048 prescribed + 65.533 supplied − 43.809 damped − 24 rejected = 2,045.724 m³/s at the outlet. Internal transfers totaled 206.222 across the domain, including 38.386 into previously empty lanes. The accumulated absolute exchange residual was about 9 × 10⁻¹⁴. M made 711 splits and 235 merges. Recovery encounters subsequent screens and does not undo every split.

| Exact statistic | Open | Middle closed |
|---|---:|---:|
| Velocity equal to prevailing / 131,072 | 100,557 | 100,496 |
| Exposed | 99,629 | 99,607 |
| Known still / solid | 88 / 158 | 102 / 159 |
| Equal neighbors / 385,024 | 292,989 | 293,026 |
| Longitudinal runs | 31,306 | 31,328 |
| Uniform / mixed 4³ | 1,406 / 642 | 1,405 / 643 |
| Uniform / mixed 8³ | 143 / 113 | 143 / 113 |

Velocity matched in 76.72% of cells. Only 76.01% were marked exposed. Preserve provenance even at equal velocity. Runs, neighbors and blocks compare state and velocity. Every mixed block contained modifications. No uniform block was modified at either scale. No tolerance test.

**Theoretical payloads in bytes, open D.** Dense float records cost 2,097,152. Four bytes per cell would take 524,288 before precision and state checks. Storing one float record per uniform block and dense mixed blocks gives 679,904 at 4³ or 927,984 at 8³. One per run gives 500,896. One per non-exposed cell gives 503,088 plus the default. These alternatives omit addresses, lengths, indexes, masks, coverage, updates and retention. No backend was built.

## Decisions and answers

| Objective | Disposition | Evidence and implication |
|---|---|---|
| Structural correctness | Supported in bounds | **5.** Zero measured solid leakage or accepted invalid crossing. Geometry checks, area, finite 4× cap, envelope withdrawal, sealed cavity, schedules, transforms, repeated binding and history passed. |
| Directional continuity | Qualified | **2.** Prefer Blend 2 plus interpolation for the entry shape and off-center movement. Raw Blend 2 gives fewer extreme turns and avoids extra samples. No precise cost optimum established. |
| Behavioural credibility | Qualified | **3–4.** Gaps concentrate, broaden and equalize. Posts split and rejoin symmetrically and respond to geometry. The duct missed the doubling target. Free recovery depends on supplied background. |
| Stagnation | Partial | **1.** The combination substantially improves raw A3. Successful grid passage is unchanged from interpolation alone. Cancellations and fallback leave a finite stalled volume. |
| Transport accounting | Supported for modeled normal transport | **5.** The ledger balances rejection, internal exchange and external adjustments. Sampled approach velocities can depart from offers. No general physical conservation established. |
| Propagation efficiency | Advantage unproven | **6–8.** Beams can recombine fully. M costs about 45–48 ms extra preparation per ten-edit episode. Adaptive dynamic preparation missed the threshold. Static rank is inconclusive. |
| Publication efficiency | Cheap handoff, no established adaptive win | **10.** Investigate construction and ownership pressure. Copy elimination alone has no remaining payload here. |
| Integrated consumer performance | Speedup unsupported | **8.** No comparison met all three gates. Dynamic M improved by 5.49–10.93% over the faster fine control. |
| Memory efficiency | Dense cost established, alternative unproven | **9–10.** 76% exposed and 69% uniform 4³ blocks justify a later lossless storage control with complete reader and retention costs. |
| Interactive usability | Qualified | **11.** Convincing door, partial obstruction and reversal in the checked slice without scripted wind. Measured frames were uneven. |
| Architectural suitability | Supported as an experiment | The same independent sampler and held observations work. Compact and existing consumers remain available. A whole-box rebuild and plane-wide exposure decision limit scale. |

**12. Smallest next investigation, subject to authorization.** Replay only the four existing opposing-route sites and separate raw cancellation from stencil rejection at each stalled point. Compare a single locally supported interpolation rule under the same swept, sealed and unavailable controls. Require improved passage without false exposure or jitter. Before scaling or packing, also resolve exposure across separate passages, the bounded spreading cutoff and dense edit costs. Keep [procedural scaling](ADAPTIVE_DOWNSTREAM_WIND.md#sandbox4b-s--procedural-obstacle-and-resolution-scaling-deferred) and representation changes deferred.

## Verification and reproduction

[176/176 Release groups](evidence/sandbox.4b/tests.txt) · [2,132,448 new assertions](evidence/sandbox.4b/checks.txt) · [Regression log](evidence/sandbox.4b/regression.txt) · [Campaign](evidence/sandbox.4b/campaign.txt) · [Headless](evidence/sandbox.4b/headless.json) · [Rendered](evidence/sandbox.4b/rendered.json)

Release solution and optimized viewer builds passed. The quick start compiled against Release binaries. Independent occupancy, wind, active flow, responsive flow, thermal and original downstream readers passed, including 4,300,438 original downstream checks. 4A rendered JSON matched its archived hash. The 4B headless and rendered replays matched byte for byte. The 12 captures were separate from paced measurement. Existing Sandbox scene sizes, expanded and remote edits, thermal refinement and AHFF viewer regressions passed.

From the repository root on Windows, use an empty output directory and the [runner](../scripts/Run-Sandbox4B.ps1). Supply `-Godot` for another local executable. For correctness and captures alone use `-Phase Verify`. The [report script](../scripts/Report-Sandbox4B.ps1) regenerates tables and plots from saved JSON without repeating workers. Omit its directory argument for the archived data.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4B.ps1 -Output artifacts/replay-4b
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox4B.ps1 -Directory artifacts/replay-4b
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4A.ps1 -Phase Verify -Output artifacts/4b-ref
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Thermal.ps1 -Output artifacts/4b-thermal
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Sandbox2.ps1 -Output artifacts/4b-sandbox
```
