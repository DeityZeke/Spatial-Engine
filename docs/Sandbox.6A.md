# Sandbox.6A | Independent smoke

2026-12-16 · [Frozen equations and protocol](Sandbox.6A-plan.md) `c52f993` · [Implementation](evidence/sandbox.6a/revision.txt) `f257def` · [Lab](Smoke-QuickStart.md) · [Evidence](evidence/sandbox.6a/) · [Future research](ENVIRONMENTAL_SMOKE_RESEARCH.md)

**Retain S0 as the reference and S2 as a qualified gameplay candidate.** The plume rose, accumulated beneath a ceiling, spread and developed a descending layer without wind or heat. In the sealed room both models retained 96 U through source removal. S2 saved 23.6–26.6% of the complete 12 s replay time. It used **4.22 times the live owner memory** of S0 at 8 s. It also missed the vertical centroid gate during late clearance. The result supports another bounded experiment with explicit opening conditions. It does not qualify smoke for production, health or fire-safety use.

![S2 at eight seconds](evidence/sandbox.6a/stage4-0.png)

## Independence and model

Accept [5D](Sandbox.5D.md) with its limits. D2 remains the preferred experimental adaptive transport candidate and D0 the expanded reference. Opposite flows survived reduction. Heat refinement needed no producer wind samples or global projections. The 24 s replay saved 13.6–14.6%. At 128 m, 22,354 expanded faces served 975 distinct stationary relationships with 89.6% upstream storage savings. Full detail still required full reconstruction. Pulse elapsed increased under drift qualifications. Park D3. Global projection remained expensive and complete unrelated-extent scaling unresolved. None of these transport implementations runs in smoke.

[Spatial.Smoke](../src/Spatial.Smoke/SmokeField.cs) references only Spatial.Core among project assemblies. Smoke is a single writer with its own clock, ordered emitter IDs, occupancy binding, mass and immutable [views](../src/Spatial.Smoke/SmokeView.cs). The [consumer](../examples/Spatial.Smoke.Sample/Independent.cs) sees published geometry and smoke through public contracts. No occupancy, wind or thermal algorithm changed. No general environmental manager was added.

* Signed quarter-meter positions identify half-open supports. The 8 m room spans [−4,4) × [0,8) × [−4,4) m. Omitting occupancy explicitly asserts a clear interior. A supplied meter-pitch publication must completely resolve every meter before replacement. Unavailable coverage fails. The view distinguishes outside, solid and air. Only verified clear background may return implicit zero. Geometry replacement debits covered mass, refuses an intersecting registered source and leaves newly uncovered air clean. Extended domains are fixed known-clear controls.
* Abstract units U are authoritative. Concentration is U/m³. A shared face transports signed net quantity from frozen concentrations exactly once. No diagonal or wall transfer. A source adds U/s for its registered interval. The experiment groups four adjacent quarter-cell deposits into a small emitter at y = .375 m. The emitter stays independently movable. An opaque display cannot limit inventory.
* [S0 and S1](../src/Spatial.Smoke/Dense.cs) independently enumerate positive neighbors in regular arrays at 0.25 and 1 m. [S2](../src/Spatial.Smoke/Adaptive.cs) begins with eight 4 m roots in the room or implicit empty air in the extended test. Meter geometry forces intermediate support where necessary. A split partitions mass over 64 children. A merge sums children. Branches do not contribute quantity. S3 uses the same adaptive contact machinery with meter roots subdivided in a fixed 3 × 3 × 3 neighborhood of each current source site, clipped to support. Old detail retreats by eligibility. No future coordinates are supplied.
* On an upward interface, the net rate per area is 1.5 cₗ / (1 + cₕ / 1.5) + 0.09 (cₗ − cₕ) / d, using normal center spacing d. A high receiving concentration reduces rise. Vertical diffusion can then reverse net exchange. Horizontal diffusion starts at 0.035 m²/s, increases by up to 0.15 with concentration and uses 0.22 when either top is fully obstructed. This gives early lateral leakage and faster ceiling equalization without uniform mixing. A partially open top with an accessible contact is treated as open for this coefficient. At the open exterior only upward escape is charged. No displaced carrier air, pressure, combustion, thermal buoyancy or imposed wind is modeled.
* Prediction uses actual incoming areas. For a coarse receiver, bound a single child-face contribution by multiplying its incoming rate by the smaller of one and the child-area fraction. Compare the largest such contribution per child volume with the incoming average over .05 s. A difference above .004 U/m³ with incoming quantity above 1e−8 U triggers demand. A .06 U/m³ face jump also requests detail. This distinguishes broad from narrow input without assigning all contributions to one child. It does not sum every coincident subface into a full child distribution. One request per leaf, two refinement passes, then use the resulting support. Splitting a source reaches fine pitch directly. Flux and stability are evaluated on the final topology. All changes still rebuild the resident contact list.
* Every .5 s check compatible, source-free direct children, age ≥1.5 s, concentration span ≤.001 and current gradient and incoming demand. Gold in the inspector identifies newly eligible families already combined. Nonzero mass alone neither prevents a merge nor authorizes sleep. There is no active-set index. Performance includes scanning the retained region. Near-zero tails can keep many records active.
* The stability bound in the plan uses the smallest live pitch and maximum face coefficients. The full surface of each orientation is the sum of its tiles. At default settings the fine limit is about 34.84 ms. A single fine patch therefore constrains the entire field. S0, S2 and S3 took 384 native substeps over 48 quarter-second requests, S1 took 48. Matched accuracy trials use .025 s steps in all lanes. Transfer precedes analytical first-order decay and integrated source deposit. With no sources and decay enabled, the owner retires the final residual below 1e−7 U explicitly.

## Behavior and quantitative accuracy

[Behavior gates](evidence/sandbox.6a/behavior.csv) · [Accuracy and failures](evidence/sandbox.6a/accuracy.csv) · [Numerical replay code](../examples/Spatial.Smoke.Sample/SmokeReplay.cs)

Samples are one simulated second apart. Height percentiles use bin centers. Arrival at a selected height is the first sample with ≥.01 U above that height. A zero arrival or clearance index means the event was not observed. The filled threshold is .10 U/m³. Layer thickness counts contiguous quarter-meter planes from the ceiling with at least half of their area filled. The top meter mass test is more sensitive than the filled threshold. All four lanes met the broad qualitative screen. The local comparisons below distinguish them.

### A | Open top

[Open data](evidence/sandbox.6a/plume.json) · [Rise and percentiles](evidence/sandbox.6a/rise.svg) · [Horizontal spread](evidence/sandbox.6a/spread.svg)

At 4 s S0's center rose 2.223 m versus a 0.729 m horizontal RMS radius. S2 rose 2.213 m, about 0.553 m/s for the inventory centroid, with 0.737 m RMS. This average includes ongoing deposits near the floor. S2 horizontal drift remained below 1.3e−14 m. S0 arrived above 2/4/7 m at 1/2/4 s and S2 at 1/2/3 s. By 12 s S0 escaped 11.1642 of 24 U, S2 11.1519 U. The early top arrival was at the one-second tolerance. The centroid is distinct from both front speed and the configured local rise coefficient.

### B and H | Accumulation, removal and retreat

[Sealed data](evidence/sandbox.6a/room.json) · [Inventory](evidence/sandbox.6a/mass.svg) · [Vertical profiles](evidence/sandbox.6a/profile.svg) · [Ceiling coverage](evidence/sandbox.6a/cover.svg)

| S2 time | Stored U | Top meter U | Top plane covered | Layer m | Leaves |
|---:|---:|---:|---:|---:|---:|
| 3 s | 6 | .026 | 0% | 0 | 5,300 |
| 8 s | 16 | 4.815 | 30.9% | 0 | 8,576 |
| 12 s | 24 | 12.493 | 64.1% | .25 | 10,340 |
| 24 s | 48 | 36.268 | 100% | .50 | 10,592 |
| 48 s | 96 | 83.785 | 100% | .75 | 12,860 |
| 52 s | 96 | 91.662 | 100% | .75 | 12,104 |
| 62 s | .00436 | .00109 | 0% | 0 | 8 |
| 76 s | 0 | 0 | 0% | 0 | 8 |

![Layer development](evidence/sandbox.6a/layer.svg)

S0 and S2 first met the top-meter contact criterion at 3 s. Its mean exceeded .10 at 9 s. The outside-plume bottom-meter coverage never reached 25%. At 48 s both had a whole-room mean of .1875 U/m³ and a .75 m layer. S2 peak was 5.871 U/m³. Its top-plane coefficient of variation fell from 1.359 at 12 s to .306 at 48 s. This supports progressive horizontal equalization and a deepening **upper** layer. The room did not fill to the floor. S1 and S3 produced 2 m layers at 48 s, illustrating the resolution error.

Removal at 48 s stopped injection. The upper inventory and local peak continued rising during redistribution. This is expected from material already in transit. Dissipation began at 52 s. All lanes crossed below .01 U by the 62 s sample and explicitly retired about 9.83e−8 U each. S2 had 204 splits and zero merges at 48 s, then 212 splits and 212 merges by 62 s. [Refinement history](evidence/sandbox.6a/splits.svg) · [Active and retained records](evidence/sandbox.6a/records.svg)

### C through G | Adverse geometry, lifetime and symmetry

* [Corner and multiple-source checks](evidence/sandbox.6a/symmetry.json) mirrored and rotated an offset corner source. S2 moved inward from (−3.5, −3.25) to (−3.253, −3.103) m horizontally by 8 s. Transformed concentration differences were below 1e−14 U/m³. Three overlapping groups emitted 1, 2 and 3 U/s. Removing only the second after 3 s gave 38 U by 8 s. Reversing registration order produced identical cell records.
* [Obstruction and movement](evidence/sandbox.6a/features.json) combine a suspended shelf, overhang, beam and a one-meter gap in a secondary obstruction. Before movement, S2 held 4.312 U beneath the shelf and .02394 U above y = 4 m at 4 s. None occupied solids. There are alternative paths around the geometry. This establishes bypass without attributing a measured flow to the gap alone. Moving to x = 2.5 m at 4 s left 1.589 U in the old lower box and 1.700 U in the new box at 5 s. Removing the source at 8 s left 16 U. At 16 s, 10.121 U was above 4 m.
* [Structural checks](evidence/sandbox.6a/checks.json) verified zero mass beyond a fully sealed wall, point and regional ownership across signed seams, adaptive contact area against enumerated tiles, held observations and unknown rejection. Both .025 and .2 s requests agreed with the analytical on/off decay integral. A nonempty weak deposit retained 1e−8 U through eight merges with no sink.
* [Independent integration](evidence/sandbox.6a/consumer.json) sampled every fifth .05 s step. Upper and lower sums closed within 6.4e−14 U. A new meter solid displaced .78147 U. Its removal restored clear air, and the prior observation remained unchanged. Two observations included nonempty merges while another source still had fine support. The merged totals were only 2.33e−8 and 3.62e−6 U. **Meaningful condensation of a concentrated upper layer with a live plume remains unproved.**

### Errors against S0

| S2 fixture | Maximum mean absolute error | Worst local and seam error U/m³ | Largest height error | Failed observations |
|---|---:|---:|---:|---:|
| Open | .000351 | .03101 | .0096 m | 0/12 |
| Sealed | .000535 | .04587 | 1.8723 m | 11/76 |
| Obstructed and moving | .000869 | .05550 | .0104 m | 0/16 |

The diagnostic expands observations onto quarter-meter samples solely for comparison and overlap checks. Compare absolute error with the preregistered floors plus relative terms. Seam reference scale uses the maximum on the two-sided seam sample set. S2 stayed below even the .10 absolute seam floor. S1 missed local error on all 12 open samples. S3 missed seam error on all 12. Both missed 55 sealed and all 16 obstructed samples. Their speed cannot qualify them for the same fidelity.

**Failure retained.** S2 missed the .5 m centroid gate on every sample from 62 through 72 s. It had condensed to eight roots. Only .00436 U remained at 62 s, but averaging over 4 m volumes shifted the center 1.825 m below the fine result. The largest error at 72 s was 1.872 m. The centroid becomes very sensitive to representation near clearance. No tolerance was changed. Separate the passed mass and concentration checks from the failed location check. [Local errors](evidence/sandbox.6a/errors.svg) · [Centroid failure](evidence/sandbox.6a/tail.svg)

All measured ledgers met max(1e−9 U, 1e−9 times accounted quantity). The largest integrated error was about 3.08e−9 U in S0 at large inventory. S2's maximum was 3.28e−11 U or less. The checks independently integrated published concentration times accessible volume and compared with initial + emitted + imported − escaped − dissipated − displaced − retired. Initial and imported are zero here. Internal fluxes cancel. No accepted negative mass, duplicate support, ongoing removed-source input or sealed leakage was observed.

## Complete operation costs

[Costs, drift, GC and synchronous peaks](evidence/sandbox.6a/cost.csv) · [Phase diagnostics](evidence/sandbox.6a/phases.csv) · [Complete comparison](evidence/sandbox.6a/replay.svg) · [Stage breakdown](evidence/sandbox.6a/periods.svg)

A separate native schedule runs 12 simulated seconds. Construct, register, move at 6 s, remove at 8 s and enable decay at 10 s. Each .25 s call publishes, samples a point and integrates a region. Costs below include the whole operation. The native replay is shorter than the 76 s accuracy test. Do not extrapolate its savings to a prolonged fully accumulated layer.

| Median elapsed ms per replay | Worker 1 | Worker 2 | Worker 3 |
|---|---:|---:|---:|
| S0 | 167.99 | 172.47 | 171.72 |
| S0 duplicate | 165.27 | 172.30 | 164.61 |
| S1 | .55 | .66 | .54 |
| S2 | 128.41 | 126.59 | 126.99 |
| S3 | 23.19 | 22.53 | 22.95 |
| S2 reduction | 23.56% | 26.60% | 26.05% |

Scalar Release, [one 7800X3D](evidence/sandbox.6a/cpu.json), [Windows, .NET 11](evidence/sandbox.6a/dotnet.txt), workstation GC. Independent [first](evidence/sandbox.6a/time1.json), [second](evidence/sandbox.6a/time2.json) and [third](evidence/sandbox.6a/time3.json) processes. Lane order rotated and reversed. All stabilized with the frozen last-three criterion. Five windows per lane, each at least 100 ms. Absolute drift between the first and last two window means stayed below 5.6%. Largest duplicate gap was 4.14%, so the 10% floor applied in every worker. S2 passed the speed test independently of the failed late accuracy check.

* S2 first lane trials took 296–308 ms, versus 164–208 ms for S0. Shared JIT work makes cold comparisons order-sensitive. Warm S2 used 10.55–10.70 ms elapsed and 10.42 ms process CPU per simulated second. S0 used 14.00–14.37 and 14.32 ms respectively. At 60 Hz S2's illustrative amortized elapsed is .176–.178 ms. Actual .25 s synchronous advances averaged about 2.47–2.49 ms. S2's worst timed advance was 8.92 ms, its worst operation including publication and reads 9.26 ms, higher than S0's 5.47 ms. This is a latency trade-off.
* Worker 1 S2 spent 15.44 ms in the first four seconds, 47.83 ms accumulating and moving, 34.25 ms redistributing and 21.84 ms with decay. Publications cost 7.50 ms, point reads .009 ms, regional reads 1.05 ms. Initial construction .006 ms. Register, move and remove were individually below .001 ms with actual source refinement charged to the following step. Stage medians need not sum to the complete median.
* [Instrumented S2](evidence/sandbox.6a/work.svg) evaluated 10,003,866 faces, versus 36,569,088 in S0. In worker 1, flux including incoming estimation took 58.04 ms and connectivity rebuilds 45.44 ms. Demand selection added 3.62 ms, split .13 ms, merge checks .18 ms, frozen update 4.46 ms, loss 1.95 ms and injection .04 ms. Timers exclude some loop overhead and are separate from canonical costs. Contact reconstruction remains global within the resident region.
* Allocation dropped from 50.93 MB to 33.12 MB per complete replay. Across five windows per process S2 recorded 38–39 generation-0 and 36–39 generation-2 collections, 5.92–6.99 ms total GC pauses, and last-GC LOH high observations of 8.29–8.93 MB. S0 recorded 64–74 generation-2 collections. LOH observations describe the process at collection, without isolating one lane or exact transient peak. No forced collection in canonical samples.

## Memory and scaling

[Live bytes and scaling phases](evidence/sandbox.6a/scale.csv) · [First process](evidence/sandbox.6a/scale1.json) · [Second process](evidence/sandbox.6a/scale2.json) · [Room memory](evidence/sandbox.6a/memory.svg)

| 8 s stationary room | Records | Owner B | B/record | Additional view B | Contact capacity B |
|---|---:|---:|---:|---:|---:|
| S0 | 32,768 | 590,800 | 18.0 | 1,048,736 | 0 |
| S1 | 512 | 10,192 | 19.9 | 16,520 | 0 |
| S2 | 8,576 | 2,494,296 | 290.8 | 638,384 | 1,310,720 |
| S3 | 2,528 | 671,680 | 265.7 | 181,976 | 327,680 |

Managed deltas after forced collection outside timing. S2 plus one retained view used 3,132,680 B versus 1,639,536 B for S0. S2 had 8,712 nodes including ancestors and 26,376 active-topology connections. Its volume records hold prediction, frozen update and activity scratch. Contact capacity estimates count 40 B per allocated slot, already included in the owner. Dense solvers pay regular neighbor access and 262,144 or 4,096 B of delta scratch. Adaptive publication copies leaves and builds a lookup index. Dense clear views use direct arithmetic. Peak S2 during the separate moving cost replay was 12,608 leaves, 12,808 sites, 38,247 contacts and 2,621,440 B of contact capacity. A retreat to eight leaves does not imply shrinking all reserved capacity. Reporting traffic and high-water capacity separately avoids assuming they are simultaneous live memory.

### Fixed content versus populated support

Nine rotated windows in each process after at least 2 s of warming. Fixed clear extension, sealed boundaries, .5 s of simulation in two .25 s requests. The horizontal length changes. Height and depth stay 8 m. No geometry writer, external solver or display in these trials. Actual furthest retained single-source support was 40 m from center. Even the smallest half-length was 256 m. No added end-wall work or external transfers.

| Length or source variation | First / second total ms | Active / retained | Owner B | Filled m³ |
|---|---:|---:|---:|---:|
| 512 m, one | 1.640 / 1.675 | 1,084 / 1,084 | 316,440 | 1.625 |
| 1,024 m, one | 1.638 / 1.654 | 1,084 / 1,084 | 316,440 | 1.625 |
| 2,048 m, one | 1.619 / 1.634 | 1,084 / 1,084 | 316,440 | 1.625 |
| 512 m, four separated | 6.425 / 6.467 | 4,156 / 4,156 | 1,236,984 | 6.5 |
| 512 m, sixteen separated | 24.253 / 24.624 | 16,444 / 16,444 | 4,905,912 | 26 |
| 512 m, sixteen colocated | 3.249 / 3.227 | 2,092 / 2,092 | 621,768 | 4.875 |

[Empty extent](evidence/sandbox.6a/extent.svg) · [Emitter population](evidence/sandbox.6a/population.svg)

Both elapsed and retained deltas met 10% per doubling. Empty owner 696 B, one additional view 74,616 B, same point and region checksum in all three lengths. Typical single-source initial .25 s cost .33–.35 ms and next .25 s 1.27–1.31 ms. The 16 separated emitters were 16 m apart. Their concentration supports and active boundaries cost far more than 16 at the same position. This does not independently fit separate coefficients for volume, boundary and source count. The geometry test verified correctness, without an isolated structural complexity timing sweep. Known background permits omitted remote records. Any nonzero quantity can extend the resident halo, so a long run may spend work on negligible tails. These results do not establish arbitrary world scalability.

## Visual audit

Choose **Smoke lab** from home or launch with `-- --smoke`. The [quick start](Smoke-QuickStart.md) covers placement, controls, color and observation boundaries.

| Stage | Natural projection | Raw section |
|---|---|---|
| Empty | [0 s](evidence/sandbox.6a/stage1-0.png) | [0 s](evidence/sandbox.6a/stage1-3.png) |
| Plume | [2 s](evidence/sandbox.6a/stage2-0.png) | [2 s](evidence/sandbox.6a/stage2-3.png) |
| First sampled contact | [3 s](evidence/sandbox.6a/stage3-0.png) | [3 s](evidence/sandbox.6a/stage3-3.png) |
| Spreading | [8 s](evidence/sandbox.6a/stage4-0.png) | [8 s](evidence/sandbox.6a/stage4-3.png) |
| Accumulation | [16 s](evidence/sandbox.6a/stage5-0.png) | [16 s](evidence/sandbox.6a/stage5-3.png) |
| Descending layer | [48 s](evidence/sandbox.6a/stage6-0.png) | [48 s](evidence/sandbox.6a/stage6-3.png) |
| Removed | [50 s](evidence/sandbox.6a/stage7-0.png) | [50 s](evidence/sandbox.6a/stage7-3.png) |
| Retreat | [76 s](evidence/sandbox.6a/stage8-0.png) | [76 s](evidence/sandbox.6a/stage8-3.png) |

Reviewed all eight pairs, the [raw density](evidence/sandbox.6a/stage4-1.png) and [volume view](evidence/sandbox.6a/stage4-2.png). The raw plume is straight and grid-aligned with visible stepped edges and a thin horizontal cap. There was no isolated block stacking, clear detached seam, sudden room-wide filling, excessive early spread, unexplained central asymmetry or disappearance at removal in these captures. The upper peak grew after removal while material arrived from below. Solid penetration and trapped pockets require geometry checks beyond the clear-room images. The tests established barrier rejection and accessible bypass, without ruling out all trapping. The natural view modulates column opacity and texture coordinates with procedural noise. It softens grid edges and adds apparent motion absent from the solver. Captures cannot exclude transient flicker or opacity popping between samples. The centroid defect occurred below visible concentration. Render timings in the UI are observational and excluded from solver evidence.

## Decision by research question

1. **Supported within this gameplay fixture.** Intrinsic rise and redistribution require no external environmental solver.
2. **Supported for a descending upper layer.** Continued input increased coverage and depth. Whole-room saturation remains untested.
3. **Supported.** Independent sums, sealed controls, unequal contacts, source changes, decay, edits and history met the ledger requirements.
4. **Supported for storage count.** S2 never initialized the complete quarter-meter domain. Lower retained bytes did not follow.
5. **Supported for the tested fidelity.** The plume, incoming front and ceiling needed detail beyond meter or emitter-only coverage. Exact minimum support is unresolved.
6. **Inconclusive for a meaningful loaded layer.** Nonempty retreat alongside a live source occurred only at very weak concentrations. Cubic cells retain steep vertical gradients.
7. **Supported at short fixed demand.** Unrelated length stayed flat. Increasing real plume support increased work and storage.
8. **Supported.** Flux and connectivity dominate time. Adjacency, node metadata and history dominate adaptive ownership.
9. **Qualified.** S2 beat the dense fine replay on time and allocation, lost on resident storage and worst synchronous latency, and missed late centroid fidelity. S1 and S3 were much faster with materially larger errors.
10. **Unresolved for ventilation.** Need aperture support, exterior conditions, replacement and opposing flow semantics, access changes and a new reference.
11. **Supported independence.** No other solver or shared runtime change was required. Home-screen registration and project references integrate the optional lab.
12. **Yes for separately authorized research only.** Start 6B with one measured opening versus a sealed control, including late clearance and boundary ledgers. Preserve the centroid failure. [Future proposal](ENVIRONMENTAL_SMOKE_RESEARCH.md) stages wind, thermal coupling and alternative layers separately.

## Reproduction and verification

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6A.ps1 -Phase All -Output artifacts/replay-6a
```

Use a fresh directory. The [script](../scripts/Run-Sandbox6A.ps1) builds and runs the suite, targeted checks, numerical and cost workers, lab and report. For report-only reproduction copy the evidence JSON into a fresh folder and use `-Phase Report` with the Release sample already built. All 16 plots and five tables regenerated byte-identically. Every SVG parsed. [Verification](evidence/sandbox.6a/verification.txt) · [Build](evidence/sandbox.6a/build.txt) · [Viewer](evidence/sandbox.6a/viewer.txt) · [Tests](evidence/sandbox.6a/tests.txt)

176/176 Release groups passed. [Separate historical regressions](evidence/sandbox.6a/regression.txt) include independent readers, thermal and occupancy verification, 4A–G2 wind references, 5A–5D checks, exact maintenance and churn. [Headless](evidence/sandbox.6a/headless.log) and [rendered](evidence/sandbox.6a/rendered.log) exited zero with identical JSON. Counts and ledgers agreed with the separate integrated replay. A strict bit check on the top meter integral exposed a different addition order in the expanded profile sums versus leaf integration. Largest absolute difference 2.7e−13 U. No experimental limit changed.

Four targeted launches including headless, three integrated, three timing, two scaling and one rendered. No failed experimental launches or measurement retries. Peak recorded console working set 98,496,512 B. Console guards are sampled. Viewer peak was not instrumented. Evidence about 4.4 MB. Builds, historical regressions and report regeneration separate. No production default changed. Stop at 6A.
