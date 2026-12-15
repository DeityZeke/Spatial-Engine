# Sandbox.4A — Adaptive downstream wind

**Accepted at `93c3dbb` as a bounded formation reference with the limitations below.** Artificial interruption changed the gap speed from 1 to 4 m/s. Competing routes emerged without destination tags. The rejection ledger matched all three contractions. A single vector lost opposing motion in four cells. Earlier turning helped the appearance but did not remove that loss. **No integrated speedup or production default is supported.**

Started at `4e0f28c064d47acf4c1e63a84c938d0bee9d26e6`. [Approved amendments and frozen plan](Sandbox.4A-plan.md) at `f5976504510369c87d95400bab4107f63e531e4a`. [Tested revision](evidence/sandbox.4a/revision.txt) `008a19e0b3ac346ed665f88e4559a8119fafc071`. [Quick start](Downstream-QuickStart.md) · [Evidence directory](evidence/sandbox.4a/) · [Longer-term proposal](ADAPTIVE_DOWNSTREAM_WIND.md)

## Inspect the result

Choose **Downstream wind** in SpatialLab. Cycle the first button between A3, early distances 1–4 and Blend 2. Compare raw cells with interpolation, then switch presentation without changing a trajectory. The left grid shows wall-plane arrows, normal flow and still cells. The right shows paths on the central slice. The counters include all slices.

[Raw A3 at 7.9 s](evidence/sandbox.4a/0-paths-948.png) · [Early 2](evidence/sandbox.4a/2-paths-948.png) · [Smoke comparison](evidence/sandbox.4a/2-smoke-948.png) · [After closure](evidence/sandbox.4a/0-paths-972.png) · [After reopening](evidence/sandbox.4a/0-paths-1452.png)

![The original single-layer turn and four stationary sites](evidence/sandbox.4a/0-paths-948.png)

[DownstreamWind](../src/Spatial.Flow/DownstreamWind.cs) binds a Compact observation and uniform active-flow observation. [WindSweep](../src/Spatial.Flow/WindSweep.cs) classifies aligned cubes, expands transverse solid masks into a one-cell halo and traverses clear spans with square beams. It uses the combined masks directly instead of materializing an 18-bit word per cell. A synchronous face-distance calculation finds reachable routes. A descending reduction collects arrivals before releasing any clear path. The reference uses six rounds at most, deterministic predecessor slots, binary64 work and one Float32 publication. It retains the one-layer turn, equal shortest splits and unchanged continuation. No geometry labels or learned destinations enter the algorithm.

## Structure, accounting and competing routes

The [independent caller](../examples/Spatial.Downstream.Sample/Checks.cs) rescanned occupancy and sampled the completed field. [Proofs and sends](evidence/sandbox.4a/proofs.json) · [Signed plane sums](evidence/sandbox.4a/planes.csv) · [Per-origin replay](evidence/sandbox.4a/shares.json). All values below are m³/s with 1 m/s prescribed inflow.

| Geometry | Prescribed | Inaccessible | Gap offer | Rejected at cap | Gap passed | Exterior passed | Outlet |
|---|---:|---:|---:|---:|---:|---:|---:|
| 7 × 7 duct | 49 | 0 | 49 | 45 | 4 | 0 | 4 |
| Freestanding, 11 × 11 inlet | 121 | 0 | 11 | 7 | 4 | 110 | 114 |
| 15 × 15 duct | 225 | 140 | 85 | 81 | 4 | 0 | 4 |

The free exterior includes 72 directly exposed units and 38 redirected from the wall footprint. A1, A2 and A3 offered 1, 5 and 11 at the central opening in free A. Capping the latter two hides the extra arrivals in a speed-only comparison. Through-plane sums at the turning layer, hole and outlet agree with the table. The preceding sums were 49, 121 and 225. These discontinuities expose exactly the untransmitted 45, 7 and 221. Six face steps cover 6 m of Manhattan travel here and would cover only 1.5 m on a 0.25 m grid.

The independently integrated normal components include the sign of each sample. Forward components are nonnegative in these fixtures, so the upstream one-sided plane sum is also the forward upwind sum. The absolute fluid-to-solid leakage sum was zero. Tangent velocities can cancel or be clipped even when routed offers are positive. The reduction is a game heuristic with explicit rejection. It supplies no incompressibility, momentum or tracer-volume guarantee.

The checks passed for the open and closed controls, shifted, reflected, rotated, reversed and twin gaps, steady downstream continuity, a sealed cavity, diagonal-only contact, calm and changed speeds. An unavailable brick and exhausted proof budget returned unresolved for the whole solve. No known fixture exhausted its budget. The area check sums the partition on affected fronts. Exact dense parity, write counts, classified coverage and tagged route replay complement it. The unchanged, reversed and shuffled schedules agreed exactly on tested cells. Fine, split and merged B matched, including 512 positions per tick over both 100-tick histories.

### Routes versus particles

[First passages and terminal status](evidence/sandbox.4a/cohorts.csv) · [Trajectory summaries](evidence/sandbox.4a/traces.json) · [Static free A records](evidence/sandbox.4a/wall-5-6-False-False.json). For the four evenly spaced 49-site sheets, each site has four releases. Fixed emitters are separate.

| Static free A cohort | Offered sites | Gap / exterior / rejected weight | Released | Gap / exterior / trapped particles |
|---|---:|---:|---:|---:|
| Center | 1 | 4/11, 0, 7/11 | 4 | 4 / 0 / 0 |
| Inner | 4 | 16/11, 0, 28/11 | 16 | 16 / 0 / 0 |
| Intermediate | 20 | 24/11, 14, 42/11 | 80 | 16 / 48 / 16 |
| Outer | 24 | 0, 24, 0 | 96 | 0 / 96 / 0 |

**Inner and outer supported.** The inner accepted share is 36.36% and all of it takes the gap. All outer input bypasses. Both exceed their respective one-third and 90% participation floors. Both tracer cohorts completed 100%, with median transit 1.958 and 2.242 s. Across all 512 releases, 273 went through, 223 bypassed and 16 remained trapped. There were no pending, engulfed or unresolved particles in this static case. All 496 completing particles exited. The asymmetric emitters include a positive-X exterior line. At 8 s the downstream raw centroid was (1.220, 0.554, 13.279) m and transverse RMS spread 2.942 m, versus (1.012, 0.550, 13.275) and 2.998 m interpolated. Do not infer axis preference from the offset of that mixed population. The mirrored field and paired sheet routes are the symmetry controls.

**Intermediate behavior is limited.** The four relative sites (±2,0) and (0,±2) each send 0.5 inward and 0.5 outward. Both axes produce a zero vector. Four of 49 wall-aligned unit cells are stationary at the turn, distinct from the expected still shadow. Only 64/80 intermediate releases completed. Median intermediate transit was 2.842 s among arrivals. The 16 trapped releases remained for the remaining 20–32 s. The routed fractions at these sites do not move their centered tracers.

[Offset probes](evidence/sandbox.4a/offsets.json) repeated five positions per site at each of two starting depths. Raw sampling trapped 40/40. Interpolation freed all 32 off-center points (8 gap, 24 bypass) while all eight exact centers stayed trapped. No attempted or accepted violations occurred. The interpolator fell back on 4,224/61,780 samples (6.84%), versus 41,583/426,332 (9.75%) in ordinary static free A. A narrow dividing streamline is plausible. Immobilizing an entire unit cell because opposite vectors average away is a representation artifact. These discrete probes do not establish a continuous stationary volume.

## Turning and upstream anticipation

[Isolated diagnostic](../src/Spatial.Flow/WindAnticipation.cs) · [Raw sweep](evidence/sandbox.4a/diagnostic.json) · [Derived table](evidence/sandbox.4a/upstream.csv) · [Sharp-turn plot](evidence/sandbox.4a/turns.png). One process, one warm-up and nine preparations per case. A3-U uses only the free canonical wall for comparison. A clear lookahead window ends at the nearest obstacle plane. All transfers use frozen offers. Blend changes only the direction cue. Early transfer also changes subsequent inputs. The cumulative early amount can include material transferred at more than one distance.

| Case | First lateral signal before wall (m) | Turns >60° | Gap-entry turns >60° | Median inner / intermediate transit (s) | Extra lookups / sends | Early amount | Median preparation (µs) |
|---|---:|---:|---:|---:|---:|---:|---:|
| A3 | 1 | 668 | 190 | 1.958 / 2.842 | 0 / 0 | 0 | 369.3 |
| Early 1 | 2 | 80 | 16 | 1.725 / 4.175 | 307 / 64 | 24 | 338.2 |
| Early 2 | 3 | 48 | 0 | 1.608 / 4.800 | 614 / 128 | 32.5 | 320.2 |
| Early 3 | 4 | 48 | 0 | 1.650 / 5.325 | 921 / 192 | 36 | 304.1 |
| Early 4 | 5 | 48 | 0 | 1.675 / 5.600 | 1,228 / 256 | 37.590 | 345.1 |
| Blend 2 | 3 | 48 | 0 | 2.258 / 3.175 | 614 / 0 | 0 | 111.0 |

All retained 4 through the gap, 110 outside and 7 rejected, with zero additional early rejection, four stationary sites and identical final first-passage counts. Median and p95 path turn angles were zero across the raw sweep because most steps are straight. Maximum was 90° in every static variant. The center transit fell from 1.758 to 0.750 s in Early 2 and stayed 1.758 s with Blend 2. Interpolation alone reduced A3 sharp turns to 80, moved onset to 1.375 m and reduced the maximum adjacent column turn at 0.125 m sampling from 90° to 20.15°. The path maximum still reached 90°. Around a toggle the raw maximum reached 180°.

**Visual verdict.** The original right-angle elbows and rails of equally spaced points are visibly mechanical. Earlier turning softens the approach. The narrow jet remains visible and sharply bounded. The stationary spots remain conspicuous. No sealed crossing or evidence of a seam introduced by adaptive traversal appeared. Flashing, jitter and presentation delay cannot be ruled out by stills. Smoke softens point spacing but retains the same trajectory checksum. A3-U at one or two cells merits retention as a control. The two-cell blend tied the sharp-turn count with fewer sends. Early transfer also increased intermediate travel time. Preparation traces contain large outliers and order-dependent changes, so no cost advantage or reason to select actual early transfer over blending is established. Distances 3–4 add work without a further reduction in sharp events.

[Population sensitivity](evidence/sandbox.4a/counts.csv) used 128, 512, 2,048 and 8,192 releases, respectively 92,781, 360,096, 1,410,960 and 5,587,584 steps. Descriptive movement totals were 1.21, 4.48, 17.94 and 72.21 ms. The opening share held at 53.32% from 512 upward and downstream RMS width at 8 s changed from 2.942 to 2.915 m. At 128 it was 3.407 m with a different schedule. No measured visual equivalence or general particle saving follows.

## Costs and limits

**Campaign.** 24 independent Release processes, four diagnostics including the shared sensitivity and upstream process, and three paced rendered processes. No extra performance workers or selective replacement runs. Ordinary builds, correctness and deterministic viewer checks are separate. One Windows 10 build 19045 machine with [Ryzen 7 7800X3D](evidence/sandbox.4a/cpu.json), [Balanced power](evidence/sandbox.4a/power.txt), [.NET 11.0.1](evidence/sandbox.4a/dotnet.txt), concurrent workstation GC, default tiering and PGO, no supplied runtime overrides. Godot 4.7.2 Mono optimized Debug on [RTX 4070 Ti SUPER](evidence/sandbox.4a/render-1.log).

F and Repeat (F′) are the identical forced-fine control. N groups clear space and splits. M also merges compatible siblings. All retain the mandatory same-cell reduction. The fine control shares region proofs and empty axial skips. No time credit for replacing the algorithm. One episode covers 10 simulated seconds, with one initial build, 100 ticks and 512 points. The edit case adds ten geometry changes and ten full builds. [Worker medians and tails](evidence/sandbox.4a/workers.csv) · [Every-round gates](evidence/sandbox.4a/verdicts.csv) · [Three-episode windows](evidence/sandbox.4a/windows.csv) · [Static preparation](evidence/sandbox.4a/prep-static.png) · [Edit preparation](evidence/sandbox.4a/prep-edit.png)

| Workload and median ms per episode | F and F′ range | N range | M range | Noise / threshold | Numerical gate |
|---|---:|---:|---:|---:|---|
| Static propagation | 1.744–2.324 | 1.710–1.967 | 2.745–2.802 | 19.16% / 38.33% | None |
| Static published wind | 1.747–2.335 | 1.735–1.977 | 2.762–2.824 | 19.38% / 38.77% | None |
| Static integrated | 10.710–11.601 | 11.189–12.449 | 11.103–11.429 | 5.78% / 11.57% | None |
| Edit propagation | 7.891–9.008 | 4.106–4.783 | 4.203–5.200 | 9.69% / 19.38% | N and M vs fine |
| Edit published wind | 7.899–9.019 | 4.113–4.798 | 4.211–5.215 | 9.64% / 19.29% | N and M vs fine |
| Edit integrated | 16.434–22.159 | 13.041–15.765 | 12.774–19.067 | 25.83% / 51.67% | None |

**Propagation.** On edits, subdivision alone saved 45.92%, 48.97% and 39.39% against the faster fine repeat in matched rounds. M saved 36.08–46.74% against fine. M versus N changed cost by +18.20%, +12.14% and −12.12%. Coalescence has no independent win. Static N saved only 1.96–14.02%. Static M increased cost by 20.56–57.41%.

**Published wind.** The buffer is built privately and handed off without a second payload copy. Publication and acquisition preserved the measured edit-stage savings (N 39.26–48.93%, M 36.01–46.69%). All other stage comparisons missed. Times include unchanged binds. No claim about alternative ownership models.

**Integrated.** No configuration cleared its complete-workload threshold. N saved 4.07–21.69% on edits and cost 4.47–12.81% more on static reuse. M ranged from 16.02% slower to 23.22% faster on edits. Across labels the elapsed medians correspond to 1.071–1.245 ms per simulated second static and 1.277–2.216 ms with edits. Mean process CPU per episode across the nine recorded windows ranged from 20.83–32.99 ms static and 22.57–34.72 ms with edits. CPU sampling is coarse and includes runtime work. Do not add it to elapsed time.

**Runtime transitions limit interpretation.** First-to-last group drift exceeded 20% in 19/24 propagation and published-wind workers and 20/24 complete workers. Static complete times dropped as much as 85.86%. The exact cause was not traced. The last three edit episodes still favored N over the faster fine median in all rounds (3.254 vs 7.900, 3.203 vs 7.234, 3.751 vs 7.331 ms propagation). The two fine controls themselves differed materially in that window. The frozen nine-episode edit preparation gate is met. Its direction has support in this campaign, but **steady-state magnitude and repeatability remain inconclusive**. No new threshold, reordering or reduced window replaces the primary comparison.

[Reuse](evidence/sandbox.4a/reuse.csv) covers cumulative tick intervals at 1, 10 and 100 ticks (1.826–2.946, 2.567–3.823 and 10.681–12.419 ms across worker medians). The final 99 ticks took 8.341–8.929 ms. No robust reuse crossover emerged. Cold first preparation ranged from 10.005 to 19.402 ms. Timing includes initial runtime transitions. Median tick times were 0.081–0.089 ms, p99 0.967–2.334 ms, largest tick 14.682 ms in measured episodes. A tick includes 12 tracer substeps. Checksums and sample counts matched across labels in each workload.

### What consumed the work

[Detailed diagnostics](evidence/sandbox.4a/detail.csv) for B counted 880 geometry queries, 364 interacting air cells, 216 directed sends and 131,072 output writes on the initial open geometry. Beam visits fell from 19,958 F to 3,772 N and 3,519 M. N split 122 times. M split 127 times and merged 38. M spent a median 75–97 µs on merge checks in the two diagnostics. Reducing visits alone did not repay that cost reliably. The additional diagnostics measured 3.29–3.42 ms sampling with live-point collection and 4.50–5.13 ms movement with swept checks per episode. Detailed totals ranged from 10.76–11.85 ms static and 18.14–25.44 ms edit. Some exceed primary times substantially. Separate processes and drift prevent attributing the difference solely to instrumentation. Routing and merge times are included in front times.

B used a 2,097,152-byte published array and 182,593 bytes of tracked temporary array payload, excluding object headers, runtime metadata, diagnostics and input providers. Retaining one predecessor doubles live wind payload while held. Median managed allocation was 2,350,984 bytes static and 25,220,696–25,228,832 bytes edit per episode including measurement bookkeeping. Sampled managed totals peaked near 11.85 MB static and 9.53 MB edit. These are collection-dependent heap estimates, not exact live ownership. Last-GC large-object sizes reached 12.58 and 10.49 MB respectively. Each static worker reported two collections in each generation over the nine episodes, each edit worker 33. Aggregate pause totals ranged 0.294–0.343 ms and 3.24–11.07 ms respectively. No forced GC. Episode deltas cannot place an individual pause within a tick or exclude rare stalls.

Enlarging root sides from 64 to 512 to 4,096 m at fixed solve and geometry left query, interaction and visit counts unchanged. One, two and three screens produced 128/288/416 exposed solid faces, 114/250/364 interacting cells and 670/1,874/3,519 visits with M. Editing the first, middle or last hole changed 721/607/214 samples, reaching 51/31/12 planes away. Each rebuild still wrote all 131,072 cells. Local interactions track geometry, while dense publication depends on solve volume. These three controls do not isolate an asymptotic law.

## Edits, viewer and verification

The independent caller needs an acquired observation and point or batch samples. The writer owns invalidation and input pairing. Held reads survived changes and equal revision numbers on different owners did not alias. The tested contract assumes one serialized writer that immediately rebinds. Readers must distinguish unresolved, solid, still, modified and exposed. This does not prove atomic transactions between independently mutating providers.

- Sparse geometry staging plus publication medians totaled 0.058–0.082 ms for ten edits. Geometry publication to readable wind included the entire solve and handoff. Worker median response was 0.363–0.976 ms, p95 2.389–4.394 ms, p99 4.375–8.795 ms. The maximum including cold and warm-up edit events was **12.9733 ms** against 100 ms.
- [Rendered workers](evidence/sandbox.4a/hosts.csv) ran both modes for 1,920 frames each. Geometry staging and publication took 44.6–511.3 µs per toggle, then 77.9–654.7 µs to readable wind. Across 11,520 intervals p99 by run was 16.676–16.682 ms. Four intervals exceeded 25 ms, maximum 37.916 ms. The first interval includes setup. Presentation was queued in the same update. Frame intervals measure host pacing, not the exact time a changed pixel reached the display.
- In both raw toggle replays there were zero new sealed crossings. The last free-wall gap crossing before closure occurred at step 955 of 960. Previously transported points remained downstream. Six points engulfed at closure in free A were retired separately. The three preclosure windows counted 2, 3 and 2 central-emitter arrivals. After reopening at 12 s, a newly released point reached z = 10 at 14.258 s, and three occupied half-second windows were established by 15.258 s. Travel and plume establishment took 2.258 and 3.258 simulated seconds respectively. Interpolated times were 2.10 and 3.10 s.
- No A3 structural violation occurred in the checked runs. A0 generated 1,158,588 and 952,872 attempted blocked **steps** in duct and free A respectively, including repeated stationary retries. The collision guard accepted none. This isolates the direct sampler's lack of avoidance. Raw A3 reported no such attempts in either static wall. The [duct](evidence/sandbox.4a/wall-3--1-False-False.json.gz) and [free](evidence/sandbox.4a/wall-5--1-False-False.json.gz) A0 logs are losslessly gzip-compressed.

[Release solution](evidence/sandbox.4a/build.txt) and [viewer](evidence/sandbox.4a/viewer.txt) built. [176/176 groups passed](evidence/sandbox.4a/tests.txt) and the [independent sample](evidence/sandbox.4a/independent.txt) passed 4,300,438 assertions including many per-cell comparisons. [Headless](evidence/sandbox.4a/headless.json) and [rendered](evidence/sandbox.4a/rendered.json) summaries matched byte for byte across the two A3 and two Early 2 replays. [Regression checks](evidence/sandbox.4a/regression.txt) covered a binary-only quick start, direct shelter, earlier thermal and sandbox modes, occupancy and independent flow clients. Initial development checks looked for a populated interval ending exactly at 20 s after releases had stopped. The tested check finds the first three consecutive qualifying windows **by** 20 s as preregistered.

### Reproduction

From the repository root on Windows with the documented SDK and Godot installation, run into an unused directory. The default campaign executes the entire planned worker budget once. Verification alone uses `-Phase Verify`. The report script reads archived measurements without launching experiments.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4A.ps1 -Output artifacts/replay-4a
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox4A.ps1 -Directory artifacts/replay-4a
```

The [campaign script](../scripts/Run-Sandbox4A.ps1) writes uncompressed raw replays. [Reporting](../scripts/Report-Sandbox4A.ps1) uses Windows PowerShell and .NET charting. Each worker file includes configuration, cold episode −3, warm-ups −2 and −1, nine measured records 0–8 and timer frequency. Headline labels are F, Repeat, N and M. Detailed B workers each ran both workloads. The remaining diagnostic combined offsets, A3-U and sensitivity. No benchmark reruns were used.

## Disposition

Accepted for bounded formation, explicit rejection and independently sampled diagnostics. Retain A0 as the read-only control and A3 as the experimental reference. Keep the upstream variants isolated. The integrated performance gate and independent merging case are unsupported. A single-layer turn is visibly abrupt and coarse cancellation remains a fidelity limit. Pressure and conservative fluid transport are unestablished. [4B](Sandbox.4B.md) investigates spreading, distance-based recovery, equilibrium and the workshop. Persistent disturbance lifetime remains open. Preserve directional conflicts and alternative capacity-aware paths as open questions. Encoding belongs to 4C.
