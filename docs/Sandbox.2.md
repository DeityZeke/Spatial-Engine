# Sandbox.2 — Obstacle-responsive flow

**Accepted at `bd89e13` as a read-only experiment.** The workshop door now changes the velocity sampled by independent callers and optionally by the amber tracers. Published flow remains valid across edits. In the ordinary Godot workload, direct upstream shelter added about 31 µs of amber sampling per 60 Hz tick. Keep it direct and optional.

Started with clean main at accepted Sandbox.1B-M `fcd137b2cdf3cad8f9955ea589352774d252254b`. [Preregistration and capability table](Sandbox.2-plan.md) committed at `189a1a9113d3ef07a6412e85ac5d29e2f3bdc0b9`. Tested implementation `292565d632dd82c499ea2ba3fb6511b536b58f5d`. [Environment](evidence/sandbox.2/environment.json) · [Worker records](evidence/sandbox.2/workers/) · [Per-worker distributions](evidence/sandbox.2/timing.csv)

## Using the sampler

Acquire a view and ask for airflow at one position or a batch. Each answer contains the velocity and a flag indicating whether the geometry was conclusive.

[Independently compiled example](Responsive-QuickStart.md) · [Sampler](../src/Spatial.Flow/ResponsiveFlow.cs) · [Viewer](../tools/Spatial.Viewer/SandboxEnvironment.cs)

1. **Caller requirements.** Bind the acquired occupancy and active flow once in a common domain. Supply positions and an output buffer for batches. Consume the result or defer unresolved work. Ownership of older views is optional.
2. **Internal requirements.** AHFF resolves authored and published active contributions. Binary shelter needs a bounded any-hit proof. Existing R2 steering and block selection still need closest evidence. Detailed rays, identity comparisons, work counters, replay history and GC traces serve diagnostics and verification.
3. **Complexity.** The caller never selects pages or traversal, transforms rays, reconciles source contributions or assembles proofs. R2's full shelter object expects a wind provider and can probe origin occupancy. Sharing only [direction normalization and attenuation](../src/Spatial.Wind/HorizontalShelter.cs) as source preserves the independent binary dependencies. No additional point probe is needed.
4. **Consistency.** A stable pair suffices. Each view holds the actual occupancy snapshot and the active object, which owns its authored field, transient hierarchy and evaluation time. An unchanged publication retains the previous sample time. The viewer rebinds geometry with cyan wind after each edit and reads active flow once per amber batch. Every response is evaluated directly, so there is no invalidation scan. Reacquire for the current result. This guarantees repeatable reads across a batch without a global transaction. No additional versioning contract was needed. Evolving write-back and conservation remain open questions.

## What the geometry changes

For composed velocity v, cast opposite its horizontal direction from the continuous position over [0,8 m), at finest inspection with a 16,384 work limit. A hit returns (0.25 vX, vY, 0.25 vZ). These are the existing workshop range and R2 sheltered fraction. Miss, zero range, unity factor or zero horizontal speed preserves v. An unresolved proof preserves v and sets **Resolved=false**. A definite solid beyond unavailable space proves binary presence. The same ray cannot establish closest distance. In the gap test the unobstructed fallback was (−4,3,0), the proved binary result (−1,3,0), and closest remained unresolved with candidate (4,0,0). [Coverage](evidence/sandbox.2/probes/coverage.json)

This is upstream attenuation. Direction follows the input, with no added steering. It predicts neither collision avoidance nor conserved transport. Tracers integrate and wrap, can cross walls and have no collision guard. Cyan still uses independent prevailing (5,0,0), shelter and steering. Original amber still samples authored (2,0,0.4) plus published disturbances.

## Interactive experiment

[Open the seven-frame replay locally](evidence/sandbox.2/replay.html) to step through actual Godot captures. Playback timing is illustrative.

Open **Interactive sandbox** and fly to (−22,3.5,−1.4) facing east. Enable **Shelter active flow**. Use B to open or close all six cells. Right-click against the inside jamb to place one block at (−14,2,−2). F places a disturbance at the aimed placement cell, G moves it and X removes it. Step advances, publishes and consumes once. Publish flushes already advanced state. Paused edits still publish geometry. The sidebar displays both leeward X,Z vectors, occupancy and flow revisions and cumulative tracer queries. HUD probes are separate from tracer counts.

| Captured stage | Occupancy / flow | Left X,Z | Right X,Z |
|---|---|---|---|
| [Original, closed](evidence/sandbox.2/door/01-original.png) | 1 / 1 | 2, .4 | 2, .4 |
| [Responsive, closed](evidence/sandbox.2/door/02-closed.png) | 1 / 1 | .5, .1 | .5, .1 |
| [Open](evidence/sandbox.2/door/03-open.png) | 2 / 1 | 2, .4 | 2, .4 |
| [One block](evidence/sandbox.2/door/04-partial.png) | 3 / 1 | .5, .1 | 2, .4 |
| [Disturbed](evidence/sandbox.2/door/05-disturbed.png) | 3 / 2 | .5, 1.5925 | .5, 1.5925 |
| [Moved away](evidence/sandbox.2/door/06-moved.png) | 3 / 3 | .5, .1 | 2, .4 |
| [Closed and retired](evidence/sandbox.2/door/07-restored.png) | 4 / 4 | .5, .1 | .5, .1 |

At x=−12.5, y=2.5, z=−1.5 and −0.5 the partial opening separates two independent rays. Changing the right probe's input to (2,3.8804998,6.37) turns its upstream ray into the wall. Y remains 3.8804998. The upstream probes at x=−15.5 stay clear. The opening probes at x=−13.5 start in solid when closed. [Rendered vectors](evidence/sandbox.2/rendered.json.door.json) · [Seven-stage replay](../tools/Spatial.Viewer/SandboxResponseVerification.cs)

![Two leeward probes](evidence/sandbox.2/door.png)

[Deterministic tests](../tests/Spatial.Tests/ResponsiveTests.cs) retain closed A and open B over the same active publication. The first, split-across-opening and replayed A batches agree bit for bit. B remains current through two private advances. C sees the new vertical contribution while retaining B's geometry. Closing immediately, opening during advance, multiple edits before publication, reversing, moving and retiring the source and a distant edit preserve both historical answers. A failed composition rolls back two advances. The 4 m source overlaps independent 1 m cells. A separate 60-tick sequence edits every tick, advances every third, publishes every fifth and samples every second and eleventh. Axis fixtures check upstream, downstream, range endpoint, exact signed boundaries and R2 parity. [Dependency trace](evidence/sandbox.2/probes/coherence.json) · [Cadence](evidence/sandbox.2/probes/cadence.json)

## Frozen positions and writer stress

27 primary and six supplemental Release processes, no replacements. Each has eight warm and seven measured two-second logical cycles run unpaced. Per worker, 420 batches, 280 advances, 168 publications (140 changed, 28 unchanged ordinary, all changed stress), 35 edits and seven historical batches. The complete cycle includes generation of positions, copying and integration, writer work, history and instrumentation. Acquisition and diagnostic replay are separate. [Worker](../benchmarks/Spatial.Benchmarks/ResponseWorker.cs) · [Console results](evidence/sandbox.2/console.csv)

All three modes use the same frozen positions for each tick. The stationary fixture includes the two door probes. Moving positions translate by 2 m along X over each cycle near the workshop. A single depth-2 source starts on tick 3, relocates with a refreshed strength on 51 and retires on 96. Stress instead evolves 1,024 sources throughout. The held read is captured before opening and replayed after reclosure. Separately recorded mutation events give the change of occupancy revision at ticks 20, 40, 60, 80 and 100. The diagnostic cycle records the flow and geometry revisions at each publication attempt.

| Trace | A original µs | B directional µs | C responsive µs | Complete A → C µs/tick |
|---|---:|---:|---:|---:|
| Stationary 192 | 27.0–27.9 | 234–251 | 273–531 | 16.96–17.20 → 146.51–272.33 |
| Moving 192 | 29.0–30.8 | 278–307 | 415–427 | 18.20–18.97 → 178.43–222.67 |
| Moving 1,920 | 298–313 | 2,831–2,865 | 604–617 | 175.77–187.10 → 324.61–337.12 |
| Moving 192, 1,024 sources | 4.5–4.8 | — | 61.1–64.4 | 211.65–217.17 → 241.12–250.46 |

Sampling columns are ranges of worker medians. Complete costs use each worker's elapsed time divided by 840. B consumes wind at the same positions with the active writer still running. Its steering semantics differ.

**The short runs did not all stabilize.** Moving C1 and C2 fell from about 27 ms per cycle to 6.3 ms in their last measured cycle. C3 stayed near 27 ms. Stationary C varied sharply too. Tiered code changes are plausible but unattributed. Keep all results. Do not infer a particle scaling law or an advantage from adding sources. Large C stabilized near 39–40 ms per cycle after two warm cycles, about 0.60–0.62 ms per batch versus 0.30–0.31 ms original. Its post-edit medians were 601–614 µs, historical 595–604 µs and mutation 4.1–5.1 µs. Seven historical observations per worker cannot establish a tail. [Sampling plot](evidence/sandbox.2/sampling.png)

Ordinary C setup took 44–47 ms and first sample 6.4–10.3 ms, including startup effects. Warm C acquisition averaged 8–63 ns per bind across median 4,096-call batches. Warm sampling allocated zero managed bytes in all 33 workers. A and C each allocated 806,176 B per ordinary measured span including 390,936 B advancing and 237,776 B publishing. Neither collected. At 1,024 sources the same total rose to 427,553,336 B including 352,067,520 B advancing and 75,308,352 B publishing, with 40 collections counted in each generation and 41.76–42.94 ms total pause. Stress CPU was 172–188 ms A and 203 ms C. CPU accounting is coarse for these short runs. Writer cost dominates stress. Tracked active flow payload at tick 30 was 83 B ordinary and 26,384 B stress, excluding object overhead. Responsive sampling retains the supplied references and scalar configuration only.

## Which work repeats

[Diagnostic replay](../benchmarks/Spatial.Benchmarks/ResponseQueries.cs) counts exact ray inputs including publication identity, continuous origin, direction, support, query and limits. The replay runs one further cycle, so stress strengths continue evolving. Closest witness diagnostics and traversal traces run outside measured service. A hit's barrier key is publication plus witness cell.

| C trace | Rays | Exact repeats | Cells / directions | Hits / misses | Distinct barriers | Root probes / fine steps |
|---|---:|---:|---:|---:|---:|---:|
| Stationary | 11,520 | 10,325 | 187 / 17 | 5,356 / 6,164 | 476 | 15,704 / 58,630 |
| Moving | 11,520 | 0 | 320 / 11 | 7,140 / 4,380 | 268 | 15,766 / 48,596 |
| Large | 115,200 | 0 | 500 / 11 | 74,174 / 41,026 | 345 | 154,233 / 480,543 |
| Stress | 11,520 | 0 | 320 / 81 | 6,799 / 4,721 | 256 | 16,165 / 50,711 |

About 89.6% of stationary queries repeated exactly. A common cell or barrier alone provides no proof of equivalent inputs. B's discrete moving geometry had 6,103 unique rays among 65,367 calls. Large C cast-only replay took 474–493 µs per batch equivalent, roughly 77–81% of median sampling. Stress C replay took 43–48 µs. These are separate loops with different locality and runtime state. They indicate material geometry cost and cannot be subtracted as exclusive phase times. The unstable short runs preclude finer attribution. [Reuse plot](evidence/sandbox.2/queries.png)

## Advected particles in Godot

Five optimized Debug hosts ran ordinary navigation, local and seam edits, door toggles and disturbance movement at 1440 × 930 with VSync off and the standard 60 FPS cap. Warm-up was 5 s, measured work 45 s and retirement 12 s. Each measured interval contained 2,700 frames, 900 advances, 540 publication attempts (126 changed), 60 edits and 1,350 consumer batches. All kept 320 cyan and 192 amber tracers, 1,948,329 cyan rays and zero unresolved amber answers. C added 259,200 amber tracer rays. The sidebar's two probes per HUD refresh are outside that count. [Host totals](evidence/sandbox.2/host.csv) · [Phase plot](evidence/sandbox.2/phases.png)

For comparable throughput, each host delivered 5,760 amber and 9,600 cyan samples per nominal second. Archived host times use milliseconds and console phase arrays use microseconds. Worker arguments and effective configuration are in each record. Five measured graphical hosts, one scripted doorway verification and one expanded verification fit the rendered budget. A short five-second host feasibility check before the implementation commit was excluded from performance evidence.

| Run | Amber median / p95 / p99 / max µs | Consumer µs/tick | Script p99 ms | Frame p99 ms | Frame intervals over 1/60 s | Process CPU s | Allocation MB |
|---|---|---:|---:|---:|---:|---:|---:|
| A1 | .5 / 3.0 / 3.3 / 270.6 | 301.51 | 3.731 | 16.681 | 587 | 3.844 | 3.591 |
| C1 | 62.6 / 67.5 / 84.4 / 92.1 | 334.27 | 3.770 | 16.683 | 629 | 4.141 | 3.596 |
| C2 | 62.4 / 68.0 / 85.9 / 99.6 | 337.14 | 3.762 | 16.687 | 683 | 4.156 | 3.596 |
| A2 | .5 / 3.0 / 3.7 / 296.3 | 310.52 | 3.842 | 16.686 | 680 | 4.422 | 3.591 |
| C with GC listener | 61.8 / 66.5 / 82.8 / 117.3 | 332.69 | 3.599 | 16.682 | 640 | 4.047 | 3.671 |

In clean A → C, amber sampling including acquisition and result extraction rose from 0.69–0.71 to 31.66 µs per nominal display tick. The entire consumer including cyan and both submissions rose by 27–33 µs/tick in paired runs. The ordinary demo exhausts disturbances and spends much of its time on authored flow alone. Amber integration medians stayed at 2.0–2.1 µs/batch. Amber submission alone took 76.5–76.7 µs/batch in C. Advance plus publish averaged 0.86–0.93 µs/tick. Active script including consumers averaged 384–393 µs/tick A and 417–420 µs/tick C. These are nested elapsed costs. The CPU ranges overlap. No active script exceeded one period. Strict frame misses include pacing jitter. Each clean C frame maximum was below 17.11 ms. Neither frame pacing nor script time measures GPU completion.

Edit-to-post-draw p95 was 2.94–3.07 ms A and 2.90–3.04 ms C. C mutation medians were 26–29 µs, existing wind rebind 7.9 µs. C introduced no additional geometry preparation. Maxima up to 5.99 ms to post-draw remain unattributed. Whole-process managed allocation ran at about 79.8 kB/s clean and 81.6 kB/s with the listener. The listener ran separately. It reported zero dropped or unpaired events. No measured host collected in any generation. There were zero diagnostic intervals meeting the 20 ms frame or 2 ms writer or consumer thresholds, hence no observed GC intersections. This cannot bound rare pauses. The roughly 4.8 kB allocation difference per clean replay is small compared with a per-particle allocation. [CPU](evidence/sandbox.2/cpu.png) · [Allocation](evidence/sandbox.2/allocation.png) · [Slow intervals](evidence/sandbox.2/slow.csv)

## Verification and reproduction

[157/157 Release groups](evidence/sandbox.2/release-tests.txt), [solution, managed viewer, lab and startup checks](evidence/sandbox.2/verification.txt), independent [occupancy](evidence/sandbox.2/independent-integration.json), [wind](evidence/sandbox.2/independent-integrated.json), [active](evidence/sandbox.2/independent-flow.json) and [responsive](evidence/sandbox.2/independent-response.json) checks. Original headless runs passed 28 checks at each of three sizes. [Graphical verification](evidence/sandbox.2/rendered.json) passed 32 including lab return. [Expanded Compact](evidence/sandbox.2/expanded.json) verified 368,119 occupied cells and seven destinations, opening outside demand, one 192-ray batch and reentry with current geometry. The exhaustive terrain oracle is verification-only. Local response does no enumeration.

From the repository root with the recorded SDK and Godot path, use a fresh output directory. Verification includes the scripted doorway replay. The two measurement commands refuse existing worker paths. The final two commands regenerate tables and plots directly from archived JSON and gzip files. Pass `-Directory artifacts/sandbox.2` for a fresh campaign. In timing.csv all duration columns are microseconds, including phases named for the original host fields ending in Ms.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Sandbox2.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox2.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox2.ps1 -Rendered
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox2.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Plot-Sandbox2.ps1
```

## Decision

Independent publications worked, the independent consumer sampled coherent batches and retained observations reproduced. The additional ordinary cost fits the preregistered screen on this machine. No missing foundational spatial contract emerged. An exact reuse study could make sense for sustained stationary probe workloads with a measured constraint. The moving results and current budget give little reason to optimize this path now. Keep Compact provisional, W1 reference, W2 experimental and W3 deferred.

The smallest next action is acceptance review. The evidence supports separately planning a bounded heat reference with explicit boundary conditions, time stepping, conservation and an independent oracle. It does not establish a write-back contract for that consumer. Stop at Sandbox.2.
