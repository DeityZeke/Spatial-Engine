# Sandbox.4B-D — Local wind eligibility and runtime diagnostics

2026-12-15 · Complete for review · [Preregistration](Sandbox.4B-D-plan.md) · [Presentation amendment](Sandbox.4B-D-render-amendment.md) · [Evidence](evidence/sandbox.4b-d/) · [Interactive guide](Downstream-QuickStart.md)

**Keep local recovery experimental.** Both missing mechanisms now operate above actual terrain. Sealing the workshop removes all interior motion. The ordinary replay costs 521–525 ms for 45 logical seconds, against 199–200 ms for interpolated A3 and 304–306 ms for local Blend 2 without spread. Choose A3 for basic obstruction, Blend 2 for smoother approaches, and full local only when exposed wake recovery matters. All three leave the same 1.696 m³ near-still on the opposing-route probes. No default changes.

## What changed

The [frozen control](Sandbox.4B.md) shares one exit distance and requires clear planes for anticipation and exterior supply. Every transverse cut of the [original world](Sandbox.4B-Original.md) includes ground. That experiment was a partial model. A plane occupancy bit can safely rule out an approaching obstruction on an empty cut. It cannot tell whether a particular lane is clear or exposed. The new path retains local beam splitting, exact sibling tests, mask construction, face routing, signed accounting and the 4U cap. It visits successive cuts for local work. No added occupancy rays.

- [Anticipation](../src/Spatial.Flow/WindLocal.cs) tests each footprint against prepared masks. At distance d = 1 or 2 before the final approach, a first obstruction at k+d+1 can influence a lane with positive axial output. The escape route must stay clear from k through k+d and reach a clear lane at the obstruction within six face steps. Blend by 2⁻ᵈ toward the axial speed times the mean shortest first directions. This overwrites a published sample during construction. It leaves the offers and transport ledger intact.
- [Exchange](../src/Spatial.Flow/WindExpansion.cs) begins on solid-to-air transitions with exclusive expiry k+16. An edge needs both endpoints clear now and next, at least one live endpoint and |Δq| > 10⁻⁹ for actual transfer. Apply signed Δq/8 simultaneously on the metre grid. Pass the later expiry along actual transfers from the frozen input. A solid cuts activity. A remote exit cannot refresh it globally. The two temporary arrays track spatial distance only.
- **Exterior recovery** requires a live lane, positive mixed flow, explicit exterior permission and a clear vertical column to the authored open top. Add (U−q)/remaining, reaching U on the final step. Record supply and damping separately. A roof withholds restoration even in a ventilated space. This conservative choice cannot classify general outdoor connectivity. It distinguishes withheld supply from unavailable geometry, solid, still, modified and exposed flow. The model has no pressure solve or general conservation guarantee.
- Changed geometry or input triggers reconstruction from a coherent observation. Staged changes remain invisible. Retained readers own their previous dense arrays. Missing proof cannot serve as a fresh field. The plane path remains the default. The local comparison covers the Blend cue and spread, with Early transfer variants frozen.

## Structural results

[Fixture records](evidence/sandbox.4b-d/exchange.json) · [Workshop and full-world checks](evidence/sandbox.4b-d/local-check.json) · [Duct](evidence/sandbox.4b-d/duct-local.json) · [Posts](evidence/sandbox.4b-d/posts-local.json)

| Fixture | Finding |
|---|---|
| A · Empty | Uniform prevailing air. No turns, stalls, mixing or restoration. |
| B · Floor | Bare air matched A above ground. The elevated panel retained the early approach and wake response with and without ground. The terrain panel had 30 cue writes and 6,162 transfers with local restoration. |
| C · Extra column | At x=40 and 56, zero changes in each 735-record near-panel comparison. At x=8, 581 changed. Local dependencies remain effective. |
| D · Duct and wall | Duct admitted 4 of 49 m³/s with zero external supply. Active area went from 13 to 21 m² at 2 and 8 m, missing the unchanged 26 m² gate. The free wall retained expansion and face checks. |
| D · Three posts | Equal 32 m³/s gaps, peak 2 m/s, exterior 192 m³/s. Positive wake by 4 m. Local beams went 4 → 106 → 4, with standard deviation .4213 → 0 by 16 m. Both supplied and damped about 9.75 m³/s each versus 10.12 each for plane. Recombination still depends on restoration. |
| E · Workshop | Six door, four rear and sixteen side aperture cells. Verified all 26 sealed by ordinary edits. Zero interior supply in all cases, zero sealed motion for both wind signs. |
| F · Full terrain | Matched fine and merged field states and velocities within tolerance over 524,288 cells for ±X and ±Z. No solid leakage, no speed above 20 m/s at U=5. Historical and staged reads passed. |

E used no internal source. With side openings present, signed doorway/rear flow in m³/s was 120/36.05 open/open, 0/2.92 closed/open and 120/0 open/closed. Side ventilation explains residual motion. Sealing everything gave 0/0 and zero interior speed sum. Reopening restored 120/36.05. Reversing gave −31.84/−80. The 140 door/window face sweeps include blocked crossing attempts. No invalid passage was accepted.

![Full terrain activity](evidence/sandbox.4b-d/terrain.svg)

The map is a slice. Two separate +X probes from the full volume illustrate the mechanisms. At (−21,2,5) a solid at (−18,2,5) changes (5,0,0) to (3.75,1.25,0) m/s at d=2. At (−19,2,−10) the sky is clear and the first of 16 steps raises axial speed from 4.375 to 4.4140625 m/s. The output retains −.625 m/s along Z. All four orientations registered both mechanisms.

## Original-world replay

[Raw per-second intervals](evidence/sandbox.4b-d/matrix.json) · [25 totals](evidence/sandbox.4b-d/matrix.csv) · [Per second, update, batch, frame and reconstruction](evidence/sandbox.4b-d/rates.csv)

The original 64 × 32 × 64 m Compact world retains terrain, pre-roll of five seconds and 45 seconds at 60 logical frames/s, 20 environmental advances/s, 12 publications/s and 30 particle batches/s. Use 320 cyan and 192 amber periodic particles. A holds geometry and input, B uses ordinary navigation with 60 edits, C cycles +X, +Z, −X, −Z, +X every nine seconds. Shared cases use 5 m/s cardinal flow. Separate native B controls keep original steering and active amber disturbances. Their physical behaviour differs. Selection is separate (2,745 B queries), HUD and particle collision queries zero. Display frames here are scheduled ticks. Actual presentation is measured separately.

| Local condition | Builds / reuse | Wind occupancy calls | Adjusted approach | Recovery changes | Meaningful exchanges |
|---|---:|---:|---:|---:|---:|
| A | 1 / 1,349 | 14,448 | 961 | 21,192 | 37,515 |
| B | 61 / 1,289 | 881,144 | 59,747 | 1,299,518 | 2,316,478 |
| C | 5 / 1,345 | 72,240 | 3,699 | 120,833 | 206,650 |

B direct used 1,948,575 actual rays. Responsive added 259,200, reaching 2,207,775. Both native controls reproduced these counts. All downstream B models used **zero wind rays**, 224,480 classifications and 656,664 fine reads, 60.1% fewer API calls than responsive. Costs per operation differ. The [prior independent trace](evidence/sandbox.4b/original/trace.json) counted 2,525,625 / 2,865,879 root probes and 7,496,196 / 8,611,675 local steps for direct / responsive. This run did not repeat shadow rays. Regional classifications expose no equivalent internal node trace. Beam and neighbor counts measure solver work.

| Ordinary B | Beam visits | Splits / merges | Neighbor checks | Mask lookups / eligible approaches | Dense writes + cue overwrites |
|---|---:|---:|---:|---:|---:|
| Plane | 7,450,048 | 52,136 / 27,065 | 12,522,263 | 0 / 0 | 7,995,392 + 0 |
| Local | 5,851,709 | 68,673 / 57,266 | 7,498,529 | 41,625,400 / 62,540 | 7,995,392 + 59,747 |

Local B counted 154,210 starts including propagated activation, 102,959 extensions, 103,718 expirations, 26,641 solid cuts and 23,851 live at the box ends. Summing steady rates across builds gives 42,513.2 supplied and 58,921.2 damped in m³/s. These sums are diagnostic, with no time integration. Plane had zero cues and zero restoration.

Duplicating B positions to 2,048 and 8,192 preserved every preparation count. Field requests rose from 691,200 to 2,764,800 and 11,059,200, excluding individual stencil taps. Instrumented sampling took 41.07, 163.63 and 646.34 ms. Integration took 7.44, 30.07 and 119.13 ms. This establishes reuse under fixed inputs. It says nothing about independent observation-driven refinement.

## Exchange utilization

[Fixture breakdown and histograms](evidence/sandbox.4b-d/exchange.csv) · [Full-world counters](evidence/sandbox.4b-d/matrix.csv)

| Fixture | Plane meaningful / eligible | Local meaningful / eligible |
|---|---:|---:|
| Empty or floor alone | 0 / 0 | 0 / 0 |
| Panel on floor | 6,872 / 29,456 | 6,162 / 6,277 |
| Duct | 1,116 / 1,344 | 1,116 / 1,344 |
| Free wall | 3,360 / 3,520 | 3,252 / 3,356 |
| Posts | 3,024 / 7,552 | 2,832 / 5,704 |
| Sparse | 51,452 / 172,000 | 29,572 / 30,730 |
| Original B | 5,201,690 / 8,330,342 (62.44%) | 2,316,478 / 2,588,284 (89.50%) |

Both B paths scanned 6,371,328 cells over 3,111 active and 793 idle planes in total. Of 12,444,000 candidate edges, geometry rejected 4,113,658. Local windows excluded 5,742,058 additional pairs. Among eligible pairs 237,750 were equal and 34,056 below or at threshold with nonzero difference. Only **18.62% of all candidates** transferred. Absolute transfer counts in ascending bins ending at 10⁻⁹, 10⁻⁶, .001, .01, .1 and above .1 were 38,670 / 292,702 / 833,238 / 481,047 / 490,575 / 180,246. Epsilon applies to the input difference before division by eight.

The simultaneous update commits at most once per cell per build. Local B modified 1,318,002 distinct cell-build pairs, leaving 5,053,326 inspected unchanged including skipped and solid cells. Zero recovery-only changes under the strict zero net exchange and zero lateral cue test (four in C). Plane modified 2,836,256. This excludes later approach overwrites. Local removed 68.9% of geometry-valid numerical comparisons while retaining the scan. An ideal active mask might bypass up to the 46.1% of candidate pairs found inactive here before numerical work. Geometry validation, building the mask, propagation and dense output still cost time. Even sparse local scanned 176,000 candidates versus 172,000 plane. No scan speedup is inferred.

## Why tracers stall

[Counts](evidence/sandbox.4b-d/stalls.csv) · [Local per-point support, velocity, route and trajectory](evidence/sandbox.4b-d/stalls-local-smooth.json) · [Motion](evidence/sandbox.4b-d/motion-local-smooth.json)

![Four opposing-route probes](evidence/sandbox.4b-d/attribution.svg)

Each of four wall sites uses 5³ midpoint releases at .2 m spacing. Each represents .008 m³ **within those four cells**. The additional 40 center and offset releases are separate. The wall comparison retains the historical Blend 2 control. The ordinary terrain timing uses local Blend 2 without spread so that its cue actually participates.

- All three raw fields had opposing routes and 500/500 stationary starts, 4 m³. All three interpolated fields had 212/500 at ≤.05 m/s, 1.696 m³.
- Of those 212, solid support forced the sampler back to raw zero at 200 (1.600 m³ or 94.3%). Four exact symmetric centers (.032 m³) are consistent with a narrow dividing streamline. Eight (.064 m³) had cancelling weighted vectors. The measurements cannot prove a physical dividing surface. No legitimate enclosed air was identified in these probes.
- At 32 s the trapped count was also 212, with different membership. Eight initially near-zero interpolations escaped. Eight initially moving tracers eventually had nonzero speed too small to change their float position at 120 Hz. The 200 fallback points and four centers persisted. No invalid crossing or unavailable sample. Offset passages rose from 0 to 32 of 40.
- Turns above 60° in the separate motion replay numbered 668/80 for A3 raw/smooth and 48/64 each for Blend and local. Above 30° raw local had 1,534 versus 684 A3 and 382 Blend. Interpolated counts were 64 local, 144 A3 and 64 Blend. Better extreme turns can coexist with frequent smaller raw discontinuities.

The sampler deliberately rejects any positive-weight solid support. Relaxing that policy without checking the intervening barrier would risk borrowing velocity through walls. No isolated faulty stencil lookup or crossing rule emerged. Retain the original sampler and all six records. No jitter or forced movement.

## Matched consumer cost

[Cold, warm, individual reconstructions and GC](evidence/sandbox.4b-d/trials.csv) · [Phase drift](evidence/sandbox.4b-d/phases.csv) · [Gates](evidence/sandbox.4b-d/verdicts.csv) · [Round 1](evidence/sandbox.4b-d/round1.json) · [Round 2](evidence/sandbox.4b-d/round2.json) · [Round 3](evidence/sandbox.4b-d/round3.json)

Windows, Ryzen 7 7800X3D, Godot 4.7.2 optimized Debug host, .NET 11.0.1 workstation GC. Three fresh headless processes rotated B order with duplicate A3. First episode recorded separately, including shared host warmup effects (local 522–546 ms, first build 7.93–8.58 ms). All 15 series met the preregistered warmup rule within 5.06–7.10 s. Each then ran ten windows of at least one second, 20–50 episodes per series. No phase exceeded the 10% drift limit. Duplicate noise was ≤.40% in every phase. The per-phase gate stayed at 10% against the faster A3 each round.

Ranges of three independent medians of window medians, in ms per 45 s of logical B. Ready includes preparation and acquisition. Full wall time includes selection, edits, environment, preparation, sampling and integration, excluding world setup, pre-roll and rendering. These columns overlap. CPU is median process time per episode with coarse OS granularity.

| Model | Preparation | Ready | Sampling | Full wall | CPU | What the cost buys |
|---|---:|---:|---:|---:|---:|---|
| A3 | 141.16–143.16 | 141.22–143.22 | 48.48–48.80 | 198.51–200.28 | 203 | Cheapest tested interpolated obstruction |
| Blend 2 | 249.24–250.99 | 249.30–251.05 | 45.83–46.00 | 303.96–305.73 | 313 | 32,866 approach changes, fewer sharp turns |
| Plane 4B | 401.83–403.32 | 401.89–403.39 | 45.23–45.37 | 455.81–457.31 | 453–469 | Exchange but no outdoor cues or supply here |
| Local 4B | 465.67–468.98 | 465.77–469.05 | 46.68–46.95 | 521.45–524.74 | 531 | Local cues, redistribution and verified restoration |

**No phase win.** Local sampling improved 3.24–3.70% versus the faster A3. Preparation, availability and full time regressed in every round. Full local adds about 65–67 ms over plane and 217–219 ms over Blend per replay. Its total is about 11.6 ms per simulated second, .194 ms per scheduled frame averaged over idle and active ticks. This average would hide the following rebuild spikes.

| Individual rebuilds, ms | Median | p95 | p99 | Worst observed |
|---|---:|---:|---:|---:|
| A3 | 2.18–2.22 | 2.82–2.86 | 2.99–3.06 | 4.28 |
| Blend | 3.97–3.99 | 4.58–4.62 | 4.73–4.80 | 6.36 |
| Plane | 6.45–6.48 | 7.09–7.15 | 7.24–7.34 | 10.16 |
| Local | 7.51–7.57 | 8.13–8.19 | 8.27–8.32 | 9.52 |

The 1,220 local events per round reached availability within 9.521 ms of starting preparation, inside the 100 ms service target. This excludes any wait to the next scheduled consumer. Earlier sparse 4A/4B costs are fixture-specific.

**Single-pass diagnostics only.** B local sampled raw in 5.33 versus 41.07 ms interpolated, with the stagnation cost above. Removing exterior recovery changed the result and increased visits to 7.61 million and preparation to 536 ms versus 481 ms. Disabling merges kept the checksum, increased visits to 6.19 million and took 477 ms. Expansion and equalization share one transfer. Their isolated benefits and an independent merge speedup remain inconclusive. Likewise shared direct and responsive totals of 541 and 624 ms against instrumented local 537 ms lack matched replicated timing. Do not select an execution backend from these observations.

### Storage and retention

Every downstream model constructs 131,072 × 16 bytes = 2 MiB per field. The 61 arrays alone account for 122 MiB of allocation. Each additional distinct historical array retained keeps 2 MiB live. Publication hands off a reference with **zero payload bytes copied**. Median local handoff time summed over a replay was 17.85–19.15 µs. In the instrumented case solver setup including array allocation took 2.08 ms and continuation writes 15.84 ms within construction. Local scratch payload was 248,129 bytes versus 231,745 plane.

Median measured-thread allocation was 144.22–144.24 MB per local episode versus 140.23–140.24 MB A3. Over 20 measured local episodes per round, gen0/1/2 counts were 414–415 / 412–414 / 407–408 and total GC pause 76.19–76.41 ms per round. Largest observed post-GC LOH size was 10,983,584 bytes. This snapshot cannot bound peak live memory. The accelerated workload creates considerable reclamation pressure.

The original +X field had 41,305 solid, 66,901 exposed at exact prevailing velocity, 21,138 modified, 1,728 still and zero unavailable. Exact uniform blocks numbered 1,322/2,048 at 4³ and 127/256 at 8³, none uniformly modified. There were 25,320 longitudinal runs. One local edit changed 3,401 value/state records (2.59%). Other directions changed 3,780 to 7,399. This separates geometry coverage, value repetition, active exchanges, changed output and repeated sampling demand.

An illustrative one-record-per-uniform-4³ scheme with dense exceptions would store 764,576 payload bytes. One record per run would use 405,120 bytes before lengths, indexing, alignment and ownership. Even the 97.41% unchanged fraction cannot establish which dependencies must be revisited. No storage or incremental cost saving has been demonstrated.

## Rendering diagnosis

[Stage table](evidence/sandbox.4b-d/render.csv) · [Original replay](evidence/sandbox.4b-d/replay.json) · [Batched replay](evidence/sandbox.4b-d/batched.json)

![Render isolation and replay](evidence/sandbox.4b-d/frames.svg)

Frozen workshop, fixed camera, 1440 × 930 OpenGL compatibility on RTX 4070 Ti SUPER, VSync off, normal timers. With 30 settling frames then 120 measured per stage the 60 cap held minimal presentation at 16.67 ms. Uncapped medians were .707 ms minimal, 1.035 static geometry, .713 prepared idle, .705 active without drawing, 11.93 tracks, 6.34 overlays and 17.83 full (17.61 capped). The active stage advances the clock and edits once without particles. Drawing stages start after 810 substeps and include motion. The short stages understate late trail cost.

In the 1,920-frame original replay median frame intervals rose from 16.67 to 52.93 ms across first and last quarters. Trail command generation rose from .95 to 10.60 ms and reported viewport CPU from 6.35 to 34.84 ms. Static grid drawing recurs with redraw. Whole-run median script was .039 ms, grid 1.353, HUD .102, draw calls about 2,200. Five rebuilds, .509 ms total GC pauses and 60.08 physics ticks/s provide little support for a second limiter, duplicated solver ticks, GC or per-frame reconstruction as the sustained cause. The diagnostic explicitly advances two 120 Hz steps per displayed frame, so slow frames stretch its 32 s timeline. Interactive delta stepping differs.

| Submission | Wall s | FPS | Frame p50 / p95 / p99 ms | Trail generation ms | Viewport CPU / GPU ms |
|---|---:|---:|---:|---:|---:|
| Original | 64.76 | 29.65 | 34.39 / 55.03 / 56.79 | 6.59 | 23.60 / 10.38 |
| Batched per trail | 61.81 | 31.07 | 32.81 / 52.16 / 54.54 | 5.03 | 23.42 / 10.25 |

Growing streakline drawing and rendering dominate the observed slowdown. CPU, GPU and script stages may overlap. Explicit presentation waits and the exact backend split are unavailable. Batching preserved all 12 frozen PNG hashes and replay data but improved median intervals only 4.6%, below the 10% diagnostic gate. Neither achieved ≥59 FPS and p95 ≤18 ms. Keep batching opt-in. Sustained 60 FPS remains unresolved.

## Reproduction and verification

Starting HEAD `4132969e594517b899e911f63e5c927217371ec2`. [Plan](Sandbox.4B-D-plan.md) committed at `db2872f` before code or measurements. The [amendment](Sandbox.4B-D-render-amendment.md) at `ff3c311` preceded the batched comparison. Tested implementation `7582879f7e40beb974334df894e7093c43908af9`. The evidence commit containing this report is the checkpoint tip, retrievable with `git log -1 --diff-filter=A --format=%H -- docs/Sandbox.4B-D.md`.

From the repository root in Windows PowerShell with .NET 11 and the configured Godot Mono executable, use a fresh output directory. To regenerate only the archived plots and tables, run the reporting script without parameters.

```powershell
./scripts/Run-Sandbox4BD.ps1 -Output artifacts/replay-4bd
./scripts/Report-Sandbox4BD.ps1 -Directory artifacts/replay-4bd
```

The runner also accepts individual Verify, World, Diagnostics and Render phases. Interactive Godot arguments are `-- --continuity --local-wind`. Compare Blend 2 with spread off and 16 m, raw and interpolated, then omit the local flag to compare plane. The interactive workshop is an unsupplied slice. Use the full-world evidence for outdoor supply. Compare [local posts](evidence/sandbox.4b-d/posts.png) with [plane](evidence/sandbox.4b/posts.png), [wall raw](evidence/sandbox.4b-d/wall-raw.png) with [interpolation](evidence/sandbox.4b-d/wall-interpolated.png), and [open](evidence/sandbox.4b-d/workshop-open.png), [closed](evidence/sandbox.4b-d/workshop-closed.png) and [reopened](evidence/sandbox.4b-d/workshop-reopened.png).

- [Release solution](evidence/sandbox.4b-d/build.txt) and [optimized Debug viewer](evidence/sandbox.4b-d/viewer.txt) built. [Local checks](evidence/sandbox.4b-d/checks.txt) passed 4,515,650 assertions and [attribution](evidence/sandbox.4b-d/stalls.txt) passed 5,538. The [headless](evidence/sandbox.4b-d/headless.json) and [rendered](evidence/sandbox.4b-d/rendered.json) local runs matched exactly.
- [Regressions](evidence/sandbox.4b-d/regression.txt) passed 176/176 Release groups, 4,300,438 downstream 4A checks and 2,132,448 4B assertions. Archived 4A and 4B rendered JSON hashes matched. Independent occupancy, wind, active-flow, responsive and thermal readers passed alongside Sandbox.2 original and expanded checks, viewer and thermal replays. Reproduce with the Verify phases of Run-Sandbox4A and Run-Sandbox4B, plus Check-Sandbox2 and Check-Thermal under scripts, each with its own fresh output.
- Actual performance workers were **0/30** standalone Release timing, **4/6** original-world hosts (one diagnostic matrix then three principal rounds), **4/6** rendered diagnostics (capped, uncapped, original and batched replay) and **1/6** targeted attribution run. Exchange instrumentation ran in structural verification. Build, deterministic tests and capture verification are separate.
- The first instrumented host wrote its complete 25 cases and reported PASS, then attempted an extra interactive tick on shutdown with an unbound wind input. Processing is now disabled for the study host before the timed runs. Retained the original matrix. All principal checksums and build counts matched. No replacement timing runs. Performance data were gathered during implementation. Verification and capture checks were repeated on the implementation commit.

## Research decisions

| Question | Disposition |
|---|---|
| 1. Anticipation above terrain? | **Supported** for the tested cardinal sweeps, including an identified outdoor turn. |
| 2. Recovery without supplying sealed rooms? | **Supported** with authored open top and verified columns. General connectivity remains unresolved. |
| 3. Independence from distant geometry? | **Supported** for both remote columns with a responsive near control. |
| 4. Complete model in the original world? | **Supported** for the declared shared-input local model. Native active amber dynamics remain outside it. |
| 5. Benefit over A3 and Blend? | **Conditional.** Blend improves approach continuity. Local adds exposed recovery. Neither reduces the residual stalled volume or wins a timing gate. |
| 6. Useful exchange? | **Measured** at 89.50% of eligible and 18.62% of candidate B edges. Active-mask speedup is untested. |
| 7. Residual stalls? | **Attributed** to 200 initial fallback, four centers and eight interpolated cancellations. Eight later precision stops. Complete resolution unsupported. |
| 8. Roughly 30 FPS? | **Partly isolated, unresolved.** Growing trail and render cost dominates. Batching missed both gates. |
| 9. Absolute cost? | **Measured** at 7.51–7.57 ms median local rebuild, 46.68–46.95 ms sampling and 521–525 ms full B, 2 MiB per view and about 144 MB allocated per replay. |
| 10. Locality remaining? | **Measured** at 64.6% uniform 4³ blocks and 2.59% changed records for one +X edit. Savings unproven. |
| 11. Structural scaling justified? | **Yes, conditionally.** No demonstrated structural correctness blocker. Hold the sampler fixed and keep beam replication independent of restoration. Duct widening and stalls remain behavioural misses. |
| 12. Smallest useful next test? | Compare one barrier-aware, one-sided interpolation policy with the frozen sampler on the four sites and sealed controls. Require zero cross-wall borrowing and measure fallback and passage. For future structural work start separately with [single-branch replication](ADAPTIVE_DOWNSTREAM_WIND.md#sandbox4b-s--procedural-obstacle-and-resolution-scaling-deferred). |

Stop at Sandbox.4B-D. No follow-on experiment authorized.
