# Sandbox.6C | Independent wind influence and cross-ventilation

**Ready for qualified review. A verified horizontal draft below the layer did almost nothing for the accumulated smoke.** The same smoke model exported 959.5 U through high openings and 65.94 U when a prescribed stream rose into the layer and descended to the lower window. The input path matters. Keep independent passive V1 as the default experimental control, sampled W1 for prescribed movement and balanced W2 for compatible carrier tests. Raw environmental velocity failed the uniform concentration criterion. C3 missed one early shear export gate. No production selection.

[Launch](Smoke-QuickStart.md#wind-and-cross-drafts) · [Matched frames](evidence/sandbox.6c/index.html) · [Plan](Sandbox.6C-plan.md) · [Bound correction](Sandbox.6C-corrections.md) · [Supplement](Sandbox.6C-supplement.md) · [Evidence](evidence/sandbox.6c/)

![Velocity and concentration in the prescribed arch](evidence/sandbox.6c/arch-040-air.png)

## Ownership, inputs and accounting

Started on clean main at `e219c368c058a6b5157c584986ad1523ff7657f1`, accepting [6B](Sandbox.6B.md) with its documented limits. Its 2 m passive roof vent removed 85.6% net by 160 s. At +16 s connected supply was 17.92 U/s, discharge 18.06 and generation 2. Keep V2 as an optional historical comparator. Its 4.61% extra removal cost about 14.5–18% more. Air replacement and pressure remained unresolved.

[SmokeDrift](../src/Spatial.Smoke/SmokeDrift.cs) supplies one normal observation per requested face under a consumer-issued support token. Smoke owns quantity U, support, time, source, loss, advancement and publication. Immutable fixture values are held during Advance. The caller is responsible for freezing its implementation and supplying full coverage and a valid outgoing bound. Geometry edits invalidate the token. A requested missing or mismatched observation selects intrinsic movement and exposes AwaitingDrift. Explicit disable and verified zero select the original transport path. The environmental adapter rejects uncovered samples while preparing. It has no partial patch fallback.

[Lab adapters](../fixtures/Draft/Atmosphere.cs) use the existing normalized cardinal wind, blended headings and 5B PortProjection. The new standalone host references the scaling research executable via internal visibility to avoid extracting or changing its thermal-dependent research code. The viewer already compiles those fixtures. Spatial.Smoke retains its Core-only project dependency. No new solver, scheduler, heat coupling or production dependency. Audit the research assembly boundary in [consolidation](POST_SMOKE_CONSOLIDATION.md).

- **W0** is V1 passive rise, concentration-dependent spreading, diffusion and opening transfer. Zero reproduced the first second of the loaded hatch exactly on both representations, with zero wind calls.
- **W1** adds Q × upstream concentration once per open interface, with Q = signed normal velocity × verified contact area. Adjacent owners receive opposite changes in the frozen stage. The transfer participates in adaptive prediction and retries. The prescribed low, high and arched paths use differences of a streamfunction across the actual face. The arch raises the center of the 1 m high path by 6 m at midroom. Open-air horizontal wind uses face-center values. A1, D2 and D4 use 1 m cell observations, adjacent normal means, one-sided open-wall normals and blocked closed faces.
- **W2** balances 512 air cells with prescribed equal opposing port volume, zero initial interior flow, and a linear correction. One connected component, 48 iterations, maximum unit imbalance 1 → 4.86×10⁻¹² m³/s. Interpolate normals inside each meter and average tangential support where faces span meters. A 9³ × 3 double staging grid costs 17,496 B payload. This applies the selective support principle of [5D](Sandbox.5D.md) without materializing the 95,232 interior fine faces or requiring a thermal owner. Each contact still performs sampling. There is no measured reuse of 5D's thermal transfer graph.
- **W3 was not activated.** The one-cell separation case exceeded passive by 1.758 U, above the .1 U activation bound. No forced draw, turbulence or ad hoc minimum concentration.

Wall carrier imports are charged separately from exports. V1 diffusion remains relative to clean surroundings. The compatible inlet test disables spread and rise. Roof crossing is internal until the plume leaves the represented exterior. Outdoor sources use a finite open-top box with lateral outflow from horizontal advection, clean incoming air and top removal by rise. No applied vertical wind crosses an outdoor top or roof. W2 is restricted to aligned meter wall fixtures. The discrete stability limit adds the sum of outgoing component bounds to the rise and diffusion budget at the finest .25 m support. No renormalization or donor cloning. Numerical controls reconstruct every represented cell plus exterior against initial + emitted + imported − escaped − dissipated − displaced − retired within 1e−9 × max(1, supply).

## What the lower stream actually moved

[Room observations and volume cuts](evidence/sandbox.6c/room.json) · [Series](evidence/sandbox.6c/observations.csv)

From a sealed 8 m cube at 1,024 s, remove the source with 2,048 U and 2.5 m depth. Independently restore each branch. West door spans height 0–2 m and east window 1–3 m. Each spans z = −1 to +1 m. The prescribed connected strip occupies their overlap at 1–2 m. Its top lies 3.5 m below the measured layer. The lower test supplies 2 m/s and measures 4 m³/s through **all 33** vertical cuts with zero divergence. The arch also delivers 4 m³/s. High and near paths span the full port height. Both ports shift together. W2 at 2 m/s drives twice the lower strip's total volume. A separate matched-volume check removes that confound.

| C0 after 12 s | Passive export U | Driven export U | Increment U | Net upward U across 5.5 m | Last wall U/s |
|---|---:|---:|---:|---:|---:|
| Lower stream | 8.58×10⁻⁹ | .10447 | .10447 | +9.57 | <1e−9 |
| Below layer by .25 m | .03019 | 1.78798 | 1.75779 | +7.91 | .0232 |
| Immediately below | .15400 | 3.33638 | 3.18238 | +6.40 | .1149 |
| Direct, y=6–8 | 293.72470 | 959.51407 | 665.78937 | +11.02 | 38.841 |
| Arch to lower window | 8.58×10⁻⁹ | 65.93849 | 65.93849 | −138.66 | 6.466 |
| W2 lower, 8 m³/s | 8.58×10⁻⁹ | .00748 | .00748 | +6.15 | .000073 |
| W2 lower, 4 m³/s | 8.58×10⁻⁹ | .00014 | .00014 | +8.91 | — |

![Dense export from direct, arched and lower runs](evidence/sandbox.6c/crossing.svg)

The meaningful extraction gate was **both** 20.48 U additional export and 20% relative gain over max(.01 U, passive). Direct gained 227%. Near and gap gained roughly 2,066% and 5,823% yet missed the absolute requirement. Lower gained 1,045% with the floor and also missed. Arch passed both. W2 missed both at matched volume. Direct crossed the first 25% milestone by 5 s, falling just short at 4 s. None reached 50% here. End states are bounded observations. [Detail at low throughput](evidence/sandbox.6c/lower.svg)

* At +12 the low branch retained 2,047.896 U, with 2,046.21 U above 5.5 m, 100% ceiling coverage and 2.5 m depth. Only .844 U net passed x=0 and 3.54 U moved **up** through y=2. The last meter near the lower outlet was effectively empty. The small residual source plume was cleared first. No sustained downward feeding was established. Passive diffusion and horizontal advection suffice to explain the modest near-layer gain.
* Arch moved 186.76 U across x=0, with 51.90 U net downward through y=2 and near-window concentration .789 U/m³. The direct stream moved 526.68 U across x=0 and left 1,088.49 U, 2.25 m depth and 99.8% ceiling coverage. Its outlet probe retained 7.50 U/m³. Probes use the top meter of stream height over 2 m width, with the terminal meter in X for near-window concentration. The upper cut is a fixed physical plane. Coarse cells spanning a cut have no explicit internal flux. Use C0 for physical plane totals.
* Source-off export comes from pre-existing inventory. The lower emitting branch supplied 24 new U, exported .863 U and retained 2,071.137 U. Its larger escape cannot be credited to ceiling extraction. No molecular provenance is inferred. A solid y=4–5 m partition isolated the upper supply and still allowed .105 U of lower residual removal. Explicit displacement is in that ledger.
* With a single door or window the **prescribed** stream is absent by construction and escape is <1e−8 U. Closed crossing was zero. A reversed independent start exported .09395 U with −.844 U through x=0. Sequentially, after sealed redistribution, wind-only, door-only and window-only stages of 2 s each, the residual plume was already gone. The paired 12 s, reversed 4 s, single 2 s and closed 2 s stages together ended at only 1.03×10⁻⁸ U total export. A speed reversal can exchange inlet and outlet roles without enough smoke to see it. The [compatible tracer test](evidence/sandbox.6c/roles.json) measured west/east −4/+4, 0/0 and +4/−4 U/s in the same chamber.
* No lower-room pressure or entrainment prediction follows. The prescribed arch demonstrates what vertical connectivity can achieve. It supplies that movement explicitly. The balanced geometry solves a specified throughput distribution rather than predicting exterior pressure.

## Outdoor response and altitude

![Wind over the Y-dependent plume](evidence/sandbox.6c/bands-120-air.png)

[Outdoor data](evidence/sandbox.6c/outdoor.json) · [Plume centers](evidence/sandbox.6c/bend.svg) · [Scaling](evidence/sandbox.6c/meter.json)

A 1 m/s translating parcel moved .5 m in .5 s within .02 m. With the continuing 2 U/s source the 1 s centroid moved .487 m. At 3 s the following dense results include clipping at the 8 m box boundary.

| Profile | X center m | Y center m | Horizontal RMS width m | X below 2 m / at or above 4 m |
|---|---:|---:|---:|---:|
| Calm | 0 | 2.03 | .65 | 0 / 0 |
| .25 m/s | .37 | 2.07 | .74 | .23 / .62 |
| 1 m/s | 1.42 | 2.15 | 1.14 | .89 / 2.33 |
| 2 m/s | 1.91 | 1.73 | 1.26 | 1.45 / 3.16 |
| 4 m/s | 1.93 | 1.07 | 1.23 | 1.79 / 3.41 |
| 8 m/s | 1.93 | .74 | 1.21 | 1.91 / 3.53 |
| Stepped | .80 | 2.06 | 1.05 | .30 / 2.18 |
| Smooth | 1.03 | 1.99 | 1.16 | .43 / 2.62 |
| Upper 90° turn | .72 | 2.09 | 1.05 | .30 / 1.39 |

Horizontal speed knots .25/.5/1/2/4/6 m/s at 0/1/2/4/8/16 m occupy 48 B of double speed payload, with fixed breakpoints in code. Only the first four bands were traversed. Interpolation approaches 4 at the upper edge. Upper shear moved the total Z center .12 m. Ground-to-upper bending exceeded .1 m. Faster runs leave the box sooner, limiting displacement of the retained fraction. No atmospheric accuracy claim. This builds on [factorized wind](AHFF.0.md) and independent axis resolution.

Equivalent dense scalar speeds require 262,144 B. At fine centers sampled error was zero. The tested one-second smoke centers also agreed per lane. The dense lookup uses a center tick for wider faces so equivalence is scoped to tested aligned profiles. Ten sweeps of 32,768 samples took 11.33 / 15.98 ms (bands / table) then 5.88 / 3.51 ms in the second order block. No stable evaluation time winner. A constant 1 m versus 4 m supplied grid uses 512 versus eight initial samples, then the same meter staging and fine smoke sampling. C0 measured 184 / 128 ms and C3 150 / 128 ms per simulated second in single diagnostics. This does not demonstrate cheaper staging. Both inputs are spatially uniform. No 4 m obstacle-resolution claim.

The reversed outdoor centroid began moving back by the first .25 s observation. Acquisition preserved all published cells. The prescribed lee plus wall reduced X displacement to .02 m versus 1.42 exposed at 3 s. The upstream plume stayed windward, centered at −2.28 m. The obstacle clips transfers independently from the wind field. An interrupted source in a 2 m square chimney sheltered to 5 m first exceeded .001 U/s across its rim at 1.35 / 1.35 / 1.325 s, last above at 9.925 / 9.90 / 9.90 s for still / constant / bands. The higher profile used extra substeps even below the rim. Preserve as [future transit controls](ENVIRONMENTAL_TRANSPORT_NETWORK.md#emergent-reservoirs-and-moving-segments).

A 2 m/s wind only above the 6B hatch moved exterior X from 0 to 1.81 m by 8 s. Cumulative roof crossing rose from 183.26 to 214.78 U, exterior inventory fell from 104.77 to 46.89 U and patch replenishment rose from 18.94 to 22.30 U/s. The upper cells feed back through the ordinary V1 concentration difference. This single direction and finite exterior establish no universal benefit.

## Concentration, balance and fidelity

[Uniform controls and independent clocks](evidence/sandbox.6c/controls.json) used concentration one with matched inlet and intrinsic rise and spread disabled. Vertical diffusion vanishes in the initial uniform state. The measured local response includes subsequent diffusion. The larger the mismatch between incoming and outgoing carrier volume, the less a closed smoke ledger says about local quality.

| Input | West / middle / east, +X m³/s | Max divergence s⁻¹ | Max deviation after 1 s |
|---|---:|---:|---:|
| Compatible prescribed strip | 4 / 4 / 4 | 0 | 0 |
| Balanced W2 | 4 / 4 / 4 | 4.86e−12 | 4.85e−12 |
| Converging or diverging sine | ≈0 / 0 / ≈0 | .780 | 112.15% |
| A1 cardinal | 11.25 / 14 / 11.86 | .907 | 57.74% |
| D2 blended 30° | 9.74 / 12.12 / 10.27 | .792 | 59.41% |
| D4 blended 30° | 6.54 / 10.15 / 4.47 | .918 | 146.95% |

The 1 m shell uses E16 with a 16 m surrounding box. Nonzero P4 cuts show directional movement but unequal rates fail a compatible through-stream test. A1 reached .531 to 1.577 U/m³ from a uniform 1. All three exceed the 5% raw limit. This is a failure of **using the uncorrected samples as a bulk carrier**, not a verdict on their use for directional perception. No clamping. W2 fixes the uniform tracer test under compatible prescribed rates. It does not validate any G2 model as physical truth or establish that the full tilted weather field was projected.

C0 independently traverses dense neighbors. Both representations share input and outlet equations. Half-step C0 direct export was 959.371 U versus 959.514 and W2 .00747 versus .00748. The [gate list](evidence/sandbox.6c/exceptions.csv) includes all current comparisons including C3 half-step against nominal C0. All sampled room gates passed. Across 232 nominal C3 room rows maximum center, layer, local concentration and export differences were .00637 m, .25 m, 2.289 U/m³ and 1.186 U. C3 exported .10561 U lower, 958.426 U direct and 65.747 U arched. It ended those runs at 1,868 / 10,640 / 12,500 records. W2 ended at 6,902 and exported .02208 U, within the absolute tolerance but about three times the small C0 signal.

Of 592 C3 outdoor rows **one failed**. In directional shear at 3.25 s, C3 exported .091615 U versus dense .034801 U, difference .056814 against .055220 allowed. Center error was .0380 m and local concentration error .0313 U/m³. At 3.5 s the difference was .05917 against .06082 allowed. Preserve this early escape discrepancy. Outdoor maximum center error .3871 m includes weak tails. There was no mass failure. No claims of universal adaptive accuracy.

Wind withdrawal, stale token rejection after both aperture and occupancy changes, zero-image continuity, source removal, sign reversal, repeated activation and dormant sources were checked. At 1/5/10 Hz the 40 Hz simulation made 120 presentation reads over 2 s and retained independent subdivision. No measured disabled sampling work. The benchmark does not isolate every extra null check against an older binary.

## Complete cost and memory

Ryzen 7 7800X3D, Windows, .NET 11 scalar Release. [Individual distributions](evidence/sandbox.6c/costs.csv) · [Workers 1](evidence/sandbox.6c/cost1.json), [2](evidence/sandbox.6c/cost2.json), [3](evidence/sandbox.6c/cost3.json). Each trial restores a deep state outside timing and removes the source, then times binding, acquisition and 40 × .025 s advance, publication, point and region requests. W2 receives a prepared grid. Five rotating, reversing windows per process. All warm checks passed. Absolute drift ≤7.34%, largest duplicate gap about 1.93%. Material threshold stays 10%. Each column lists individual worker elapsed medians of window means, process CPU trial medians or ranges. Process CPU has coarse clock resolution. Frame equivalents are amortized, with actual tails below.

| Model | Elapsed ms/s by worker | CPU ms/s | ms per 60 Hz frame | MB allocated per s |
|---|---:|---:|---:|---:|
| C0 W0 | 45.16 / 42.17 / 44.88 | 46.88 / 46.88 / 46.88 | .703–.753 | 47.49 |
| C0 W0 duplicate | 44.29 / 42.93 / 44.81 | 46.88 / 46.88 / 46.88 | .715–.747 | 47.49 |
| C3 W0 | 20.98 / 25.18 / 22.58 | 15.63 / 31.25 / 15.63 | .350–.420 | 27.41–27.42 |
| D1, C0 W1 | 87.03 / 84.34 / 100.67 | 78.13 / 85.94 / 93.75 | 1.406–1.678 | 47.49–47.50 |
| C3 W1 | 47.00 / 51.13 / 48.11 | 46.88 / 54.69 / 46.88 | .783–.852 | 29.46–29.48 |
| C3 W2 | 55.22 / 64.02 / 54.95 | 62.50 / 62.50 / 62.50 | .916–1.067 | 27.64 |

C3 W1 saved 46.0 / 39.4 / 52.2% against matched C0 W1. Wind added 26.02 / 25.94 / 25.54 ms/s over C3 W0. W2 added 34.24 / 38.84 / 32.37 with different volume support. Lower extraction did not justify W2's cost. A consumer requiring carrier balance has a separate reason to keep it.

| C3 W1 worker | Requests | Mean / median ms | p95 / p99 / maximum ms |
|---|---:|---:|---:|
| 1 | 600 | 1.149 / .802 | 2.326 / 2.575 / 2.960 |
| 2 | 400 | 1.254 / .908 | 2.424 / 2.536 / 2.944 |
| 3 | 600 | 1.175 / .826 | 2.357 / 2.557 / 2.696 |

W1 median per trial was .95–1.11 ms bind, .0017–.0020 ms acquire, 36.72–40.62 ms advance, 7.42–8.23 ms publish and .99–1.10 ms sample. Request distributions exclude initial binding. W2 p99 ranged 3.40–3.72 ms. W1 gen2 counts 115 / 77 / 114, pauses 13.17 / 7.89 / 12.76 ms summed over each process's measured W1 windows. Last LOH 6.45–7.63 MB. No rare-event claim.

[Separate phase instrumentation](evidence/sandbox.6c/cost1.json) saw 1,231,868 C3 W1 sampler calls (30,797 per request), 44,488 nonzero carrier contributions including predictor passes, 982,486 total nonzero transfer events, 28 splits, 2 merges and 273,282 contacts rebuilt. Worker 1 traced 10.62 ms connectivity, 23.29 transport including prediction, .56 inspection and 2.61 exterior. C0 W1 issued 3,814,400 calls, 40,960 nonzero contributions. C3 W2 needed 80 substeps versus W1's 40, with 1,971,160 calls. These counts include retries. They are neither unique faces nor independent smoke withdrawals.

### Producer ownership and sensitivity

[Three dedicated hosts](evidence/sandbox.6c/integrated.csv) run initial, reuse, strength, turn, close and reopen for 1 s each. Each has one publication and region read per second, unlike canonical 40 Hz publication. Keep these complete costs separate. From the same initial state at unit strength W2 formed in 3.49 / 3.49 / 5.61 ms with complete cost 45.37 / 49.05 / 50.38 ms. Reuse cost 42.56 / 48.39 / 45.78 including advancement, <.001 ms for provider reuse. Strength scaling and reversal reuse the solve. Reopening reformed it in .398–.503 ms. A1 first preparation took 23.08 / 3.09 / 11.49 ms plus shell setup 21.67 / .21 / .41 ms, with total 259.91 / 64.40 / 76.07 ms. Cold order effects are substantial. Treat host observations as descriptive. Dedicated costs include geometry, formation, acquisition, consumption and publication. A shared provider avoids rebuilding the supplied grid. If only raw wind is shared, staging remains chargeable and this experiment combines that with formation. [Host traces](evidence/sandbox.6c/host1.json) retain individual carriers, payload, query work and field response.

| Live decimal MB after 1 s | Owner + retained working state | Incremental reader | Owner estimate after forced loss |
|---|---:|---:|---:|
| C0 W1 | .857–.926 | 1.180–1.183 | .855–.924 |
| C3 W0 | 2.593 | .676 | 1.647 |
| C3 W1 | 2.797 | .773 | 1.712 |
| C3 W2 | 2.641 | .684 | 1.664 |
| C3 A1 input | 2.973–3.045 | .795 | 1.807–1.879 |

[Live 1](evidence/sandbox.6c/live1.json) · [Live 2](evidence/sandbox.6c/live2.json). Forced collections only in memory probes. Loaded owners have a different capacity history from continuous C3. Retained estimates subtract one live reader after 30 s of explicit decay. C3 returned to eight leaves with 1,310,720 B contact capacity. These are process deltas including order effects and any retained fixture objects, not isolated full weather caches.

The [targeted sampling run](evidence/sandbox.6c/meter.json) found 5,287 distinct sampled faces touching 1,646 influenced C3 records on the next weak-wind request, versus 6,043 and 1,898 for strong wind. These are unique face keys and adjacent pre-request records with nonzero normal in that probe. Empty C3 had no sampler calls and still took steps. Weak .25 and strong 8 m/s needed 40 and 80 steps per second. Raising exterior height 4 → 8 m at fixed demand took C3 from 34.35 to 44.00 ms and C0 from 63.14 to 77.26 ms for one diagnostic second. No asymptotic claim.

## Visual and regression review

The [interactive lab](Smoke-QuickStart.md) shows the current published state. [Matched sequence](evidence/sandbox.6c/index.html) includes still, crosswind, steps, smooth profile, shear, chimney, sealed, low, reverse, direct, near, arch and roof. Wind arrows show the sampled field and can be inspected alone. The raw section exposes the lower remnant moving sideways and the arch drawing a sloping plume. No visible sealed crossing, abrupt global reset, mirrored smoke at reversal, unexplained remote clearing, repeated oscillation or obvious condensation pop in the captures. The chamber remains bright at high concentration. Dense opacity masks detail and the cut plane can lose out-of-plane flow. The chimney shows a sharp rim and the bands change slope. No detached upper plume in the observed open hatch. Side clipping and under-resolved wisps limit inference about wall trapping or temporal seams. The raw environmental drift remains a defect even without an obvious visual explosion. No cosmetic particle drives transport.

Headless and both rendered replays produced identical state files. Input tests exercised playback, pause, step, toggles, jumps, direction reversal, gusts, providers and sync, with clean exit. Auto reversal is a separate viewer timeline. Comparable standalone scenes agreed on retained quantity and rate. [Drawing diagnostics](evidence/sandbox.6c/rendered-cost.json) averaged 1.30 / 1.16 / 1.25 ms CPU per volume / raw / wind frame over 16 frames each. Paced frame waits were 14.05 / 14.97 / 15.20 ms. This includes short-lived runtime effects and excludes GPU completion from canvas CPU. No sustained hardware target.

[Release solution](evidence/sandbox.6c/build.txt) and [viewer](evidence/sandbox.6c/viewer.txt) built cleanly. [176/176 groups](evidence/sandbox.6c/tests.txt), [wind](evidence/sandbox.6c/f2.txt), [scaling](evidence/sandbox.6c/verify.txt), [thermal, balanced, independent consumer and 304 historical smoke rows](evidence/sandbox.6c/history.log) passed. [6A-C starts and 6B](evidence/sandbox.6c/legacy.log) reproduced six archived starts and matched 978 deep, 836 matrix and 1,876 supply rows excluding timers.

The [script](../scripts/Run-Sandbox6C.ps1) supports Verify, Bench, Lab and Report. Build the draft sample in Release then run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6C.ps1 -Phase Report -Output docs/evidence/sandbox.6c` to regenerate summaries without new trials. Report checked 123 conditions. Eight files matched byte for byte. Use a fresh directory for any future full replication.

Plan `61f4424`, smoke and control code `32aeec2`, corrected outdoor guard `1fd69f9`, timing `d6597d5`, lab `e15b689` and `cf0343f`, roles and verification `b801cae`, report generation `03492a0`, evidence `d573471`. Per-launch .rev files preserve hashes. Four of five behavior slots used including the [aborted outdoor worker](evidence/sandbox.6c/outdoor-first.log), three of four targeted (meter, roles, headless), two of three rendered, all three canonical and three integrated hosts and both memory probes. About 36 MB retained. No budget stops. Failed report regeneration during development identified missing crosswind and chimney label mappings. Both were corrected before regeneration. Historical replication was separate.

## Decisions by research question

1. **Ownership supported.** One optional face observation leaves smoke independent.
2. **Zero supported.** W0 matches V1 in checked states with no carrier calls.
3. **Outdoor behavior supported within the fixture.** Finite deflection, reversal and shelter are visible.
4. **Altitude supported with limits.** A small profile produced bending. Early shear export needs work.
5. **Direct extraction supported.** The high stream substantially exceeded passive removal.
6. **Lower extraction unsupported.** A through-stream alone barely reached the layer.
7. **Mechanisms separated.** Horizontal motion and diffusion fed small amounts. The prescribed vertical path moved substantially more. Spontaneous entrainment was not demonstrated.
8. **Balance conditionally useful.** It protects local uniformity but did not justify extra cost for low extraction.
9. **Raw carrier rejected.** A1, D2 and D4 materially distorted uniform concentration.
10. **C3 qualified.** Strong lower replay and record savings, greater live ownership and one shear failure.
11. **Costs measured.** W1 added about 26 ms per simulated second for C3. Dedicated preparation varies considerably.
12. **Limits.** Wind supplies direction without continuity. Integration must choose appropriate carrier semantics. Smoke lacks induced circulation. Storage still incurs global repair, repeated sampling and dense exterior work.
13. **Foundation preserved.** No changes to Core, wind, active flow or thermal behavior. Research host dependency remains for audit.
14. **Recommend accepting the bounded investigation with recorded exceptions.** No general physical claim.
15. **Next proposal only.** [6D](ENVIRONMENTAL_SMOKE_RESEARCH.md#6d--thermal-coupling) should test whether independent heat information changes plume behavior and combined ownership without duplicating rise. Finish meaningful smoke questions before [consolidation](POST_SMOKE_CONSOLIDATION.md). Stop here.
