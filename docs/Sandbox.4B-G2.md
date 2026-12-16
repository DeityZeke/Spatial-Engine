# Sandbox.4B-G2 — Independent oblique wind and continuous directional response

| E16 measurement | D1 Four nearest | D2 Four blended | D3 Eight nearest | D4 Eight blended |
|---|---:|---:|---:|---:|
| Initial preparation ms | 20.92 | 21.07 | 49.69 | 49.74 |
| Complete retained MB | 3.339 | 3.339 | 8.693 | 8.693 |
| Direction update ns | 91.8* | 41.4 | 25.1 | 39.2 |
| Combined update ns | 25.0 | 42.0 | 25.1 | 39.2 |
| Raw sample ns | 133.5* | 45.7 | 27.3 | 45.6 |
| Interpolated sample ns | 318.6* | 231.0 | 114.9 | 240.7 |
| Continuous rotation ms | 91 | 143 | 124 | 177 |
| Weather + edits ms, eager / lazy | 1368 / 460 | 1435 / 845 | 3281 / 644 | 3278 / 1072 |
| Independent intermediate RMS | 42.87% | 14.86% | 40.96% | 8.15% |
| Worst sector step m/s | 28.07 | 1.92e−6 | 24.74 | 1.97e−6 |
| Sealed violations observed | 0 | 0 | 0 | 0 |

| E3 measurement | D1 Four nearest | D2 Four blended | D3 Eight nearest | D4 Eight blended |
|---|---:|---:|---:|---:|
| Initial preparation ms | 12.46 | 12.88 | 41.16 | 41.38 |
| Complete retained MB | 1.796 | 1.796 | 4.133 | 4.133 |
| Direction update ns | 24.0 | 40.3 | 24.4 | 37.0 |
| Combined update ns | 24.2 | 43.2 | 25.4 | 38.2 |
| Raw sample ns | 27.2 | 39.5 | 28.4 | 40.8 |
| Interpolated sample ns | 110.4 | 215.0 | 111.0 | 217.7 |
| Continuous rotation ms | 77 | 129 | 108 | 166 |
| Weather + edits ms, eager / lazy | 855 / 307 | 901 / 539 | 2594 / 521 | 2577 / 876 |
| Independent intermediate RMS | 43.79% | 15.69% | 41.31% | 9.03% |
| Worst sector step m/s | 37.50 | 1.93e−6 | 27.07 | 1.94e−6 |
| Sealed violations observed | 0 | 0 | 0 | 0 |

[Summary](evidence/sandbox.4b-g2/summary.csv) · [Frozen plan](Sandbox.4B-G2-plan.md) · [Interactive instructions](WindWeb-QuickStart.md#directional-wind) · [Archive](evidence/sandbox.4b-g2/)

**Use D4 for the next directional gameplay experiments and keep D2 as the lower-cost control. Neither passed the complete local fidelity target.** D4 reduced mean intermediate RMS by 45.2% for E16 and 42.4% for E3. Near obstacles its mean RMS was still 49.5% and 55.3% of inlet speed. The 67.5° wall is the strongest reason to withhold general acceptance. A different choice of interpolation changed even the independent control's opening passage substantially.

Times are for the original 64 × 32 × 64 m sandbox. Preparation is median initial W3 wait. Host totals cover 45 simulated seconds. Sector steps compare neighboring probes around switching headings at 5 m/s. MB are decimal managed heap deltas. Starred E16 D1 diagnostics ran first and exhibited startup effects. Interpolated windows ranged from 117 to 718 ns. Treat those microtimings as inconclusive. No application tick target or frame guarantee is assumed.

## 1–3. Independent environmental calculation

**1.** A bounded independent calculation works on the existing occupancy observation. [D0](../fixtures/Scaling/Oblique.cs) uses the accepted A1 unit solver at the four axes. Elsewhere it sweeps uniform one-metre cells on signed X+Z fronts. It reads geometry directly and never consumes a blended field. It shares occupancy semantics, the velocity ceiling, Float32 output and block storage. The comparison tests a particular gameplay model. It cannot establish the physically correct wind.

**2.** [Entry and balance evidence](evidence/sandbox.4b-g2/areaD.json) reproduced 28 unique incoming cells, 32 faces and 22.627417 m² projected area for a 4³ diagonal, versus 16 cells, faces and m² for a cardinal. Each incoming face contributes its own absolute directional component. With c = |cos θ|, s = |sin θ| and L = c+s, each cell's normalized through speed is incoming flux / L. A free cell sends cq and sq to its downstream faces. Projected entry equals blocked entry plus accepted transport. The independent ledger adds external supply, removes damping, inaccessible and capacity loss and compares the result with the outlet to relative tolerance 1e−8. Every tested complete oblique calculation checked this balance. The sampled velocity and later blend have no such conservation guarantee.

**3.** A single open face receives the turn, bounded by its capacity. Two blocked faces try a connected vertical escape up to 6 m. Equal-distance escape alternatives split. Without escape the contribution is rejected. A lateral front exchange requires both bridging cells open. Air can follow a stair of open faces. Point contacts cannot transmit directly. The guarded sheet sweep separately tests simultaneous ties. Unavailable coverage withdraws the response, including at calm. The open and closed diagonal fixtures, touching solids, single adjacent block, channel, intersection, roof, sealed duct and enclosed room exercised these rules.

Positive wind can enter at either upstream edge and leave at either downstream edge. Vertical boundaries admit no added transport. Recovery starts at obstacle exits, observes local roof and restricted exposure, and requires positive mixed input. Windows inherit existing deadlines on transfers above the A1 cutoff. Each front consumes 1/L m. At 45° two fronts advance √2 m. Elsewhere this is a mean projected distance. The two-metre upstream cue uses open-axis lookahead and affects published vectors. No travel delay was simulated.

[312 repeat and transformation comparisons](evidence/sandbox.4b-g2/symmetryD.json) at 45° and 22.5° had zero mapped velocity and state difference on the tested cuboids, including signed translations, reflection and quarter turns. Dense and block samples agreed. [Geometry checks](evidence/sandbox.4b-g2/geometryD.log) exercised exact cell boundaries, history across edits, unavailable coverage, calm, symmetric cases, empty air and gain. A1 freezes strength-dependent routing by definition. Its internal threshold remains. [G1A](Sandbox.4B-G1A.md) established limited stability. E3 changes recovery behavior and retains its restricted-duct limitation. The 26-direction structural masks do not establish environmental propagation.

**Important reference limitation.** The oblique solver's two outgoing faces, mean travel distance, transverse mixing and vertical escape differ from cardinal plane routing. At very shallow angles it can turn flow onto the weak axis as soon as the dominant face closes. Switching to the historical cardinal rule at an exact axis does not establish a continuous obstacle limit. In the workshop at 5° D4 differs from D0 by 29.5% RMS for E16 and 36.8% for E3, versus exact identity at 0°. The artifact could include reference discretization. A progressive near-axis study with a finer geometric control would isolate it. The reference is independent enough to test the stated approximation, with no claim that all observed differences are blending defects.

## 4–7. Empty and obstructed wind

**4.** Compass travel goes east at 0°, south at 90°, west at 180° and north at 270°. [Readers](../fixtures/Scaling/Directional.cs) select nearest with ties to the increasing heading or combine the enclosing pair with sine weights. At 45° D2 uses 0.707107 twice. At 22.5° D4 uses 0.541196 twice. Each reconstructs the requested free vector mathematically. Over the [1° sweep and boundary neighbors](evidence/sandbox.4b-g2/anglesD.json), D2/D4 maximum relative speed errors were 5.96e−8 and 1.19e−7, angular deviation ≤1.71e−6°. The linear midpoint control would lose 29.3% between cardinal inputs. Exact heading selection preserves the selected sample, including status. Mixed air is modified unless both contributions are exposed, and exact cancellation or calm produces still air. Unknown and solid cannot be rescued by weighting.

[Requested and actual heading](evidence/sandbox.4b-g2/heading.svg) · [Magnitude](evidence/sandbox.4b-g2/magnitude.svg) · [Angular error](evidence/sandbox.4b-g2/angular.svg)

**5.** At 45° the four primary scenes averaged 15.98% E16 and 15.76% E3 RMS error under D2. The original workshop alone reached 29.59% and 32.99%. Selecting a prepared 45° D3 or D4 sample gives identity, which earns no intermediate-angle credit.

**6.** Independent intermediate results follow. Each cell reports D2 → D4 raw vector RMS as a percent of inlet speed. The primary aggregate weights each of these eight cases equally within each distance. No spatial smoothing entered these comparisons.

| Scene | E16 22.5° | E16 67.5° | E3 22.5° | E3 67.5° |
|---|---:|---:|---:|---:|
| Isolated block | 7.0 → 4.5 | 7.0 → 4.5 | 6.5 → 4.1 | 6.5 → 4.1 |
| Central aperture | 10.2 → 4.1 | 19.6 → 11.5 | 8.9 → 4.6 | 17.6 → 10.7 |
| Three posts | 7.3 → 3.6 | 12.7 → 7.6 | 6.1 → 2.9 | 12.5 → 7.7 |
| Original workshop | 32.0 → 18.0 | 23.2 → 11.4 | 37.5 → 21.8 | 29.9 → 16.4 |

![Intermediate heading accuracy](evidence/sandbox.4b-g2/intermediate.svg)

D4 cleared the proposed 25% reduction on the aggregate. Only **three posts at 22.5°** cleared every applicable gate with D4 at each distance. D1, D2 and D3 cleared none of the eight per distance. The latter result for nearest readers includes their intentional heading bias. The thresholds were 10% whole-air RMS, 25% one-cell-neighborhood RMS, median/p95 moving angles 5°/20°, opening share within 10 percentage points and isolated wake width within 20%. Angular evidence excludes either speed below 1% of incoming. The [per-case table](evidence/sandbox.4b-g2/fidelity.csv) preserves failures and separates inapplicable quantities.

**7.** The largest problems are near obstructions, competing paths, one-cell openings and rapidly changing exposure. At 22.5° in the E16 workshop D4 near-solid RMS was 64.1% and peak error 3.30× inlet. Removing two horizontal boundary layers still gave 18.6% interior RMS. At 67.5° D4 near-wall RMS was 95.1%. At 22.5° the E16 isolated block wake span was 4.15 m for D0, 6.39 m for D2 and 4.54 m for D4. In E3 it was 3.23, 4.54 and 2.31 m. D4 therefore still missed the E3 width target. Width bins and deficit orientation are proxies for isolated objects. For complex scenes use the field and tile errors. No inference about unbounded domains follows from a padded finite scene.

[Diagonal comparison](evidence/sandbox.4b-g2/diagonal.svg) · [Wake span](evidence/sandbox.4b-g2/wake.svg) · [Opening share](evidence/sandbox.4b-g2/aperture.svg) · [Raw fields and metrics](evidence/sandbox.4b-g2/accuracyD.json) · [Spatial error sums and clamp counts in 4 × 4 tiles](evidence/sandbox.4b-g2/accuracyDMaps.json) · [Forest metrics](evidence/sandbox.4b-g2/forestD.json)

## 8–10. Limits, continuity and particle evidence

**8.** False still and false moving cells occur even without a single accepted solid crossing. Across the environmental matrix including forests, E16 D2 had 3,087 false still and 10,952 false moving samples. D4 had 150 and 2,464. E3 counts were 8,161 and 8,832 for D2, 511 and 2,153 for D4. E16 D2 and D4 exceeded 90° relative to the local reference in 1,756 and 420 moving comparisons respectively. E3 had 1,720 and 412. These are sampled occurrences across scenes and angles. [Stagnation chart](evidence/sandbox.4b-g2/still.svg).

**9.** Each row below covers 4,272,553 known air samples, including exact headings. Opposed synthetic contributions cancelled and aligned 4× streams reached 5.657× for D2 before radial limiting. The largest real angular change from the clamp was below 0.000002°. Removed projected speed is the sum of local clipped vector differences dotted with inlet direction in unit-speed cells. It is a transport proxy without a conservation ledger.

| Case | Clipped samples | Percent | Peak before → after | Removed projected speed |
|---|---:|---:|---:|---:|
| E16 D2 | 83 | 0.00194 | 5.657 → 4 | 21.71 |
| E16 D4 | 47 | 0.00110 | 4.330 → 4 | 3.26 |
| E3 D2 | 712 | 0.01667 | 5.657 → 4 | 235.93 |
| E3 D4 | 115 | 0.00269 | 4.330 → 4 | 15.75 |

Only the workshop generated D4 clips in this matrix. D2 also clipped around offset openings and enclosure variants. [Synthetic controls](evidence/sandbox.4b-g2/gainsD.json) · [Clamping](evidence/sandbox.4b-g2/clamp.svg) · [Forest locations](evidence/sandbox.4b-g2/forestDMaps.json).

**10.** D2 and D4 support visually smooth directional playback in the tested sense. At the nearest switching thresholds D1 and D3 snapped by up to 37.5 and 27.1 m/s across the two distances. D2 and D4 stayed within 2e−6 m/s at infinitesimal boundaries. A rapid commanded sweep is different. At 20 m/s rotating once in five seconds, E16 D4 peak change reached 16.47 m/s per 100 ms. E3 D4 reached 18.10. Local changes can still be large at 10 Hz. The [schedule results](evidence/sandbox.4b-g2/motionD.json) and [per-step traces](evidence/sandbox.4b-g2/probesD.json) separate oscillation, slow, moderate and rapid rotation, repeated wrap, deliberate steps, gradual reversal, calm restart and combined weather. The weak count is a probe-time count of near cancellation when both contributors move. [Boundary plot](evidence/sandbox.4b-g2/sectors.svg).

The [swept test](../examples/Spatial.Scaling.Sample/MotionD.cs) used a seed-1729 sheet of 256 points, 6 m upstream, 5 m/s, 240 identical 1/120 s steps, separate raw and interpolated paths. Passage is first crossing of the wall front, bypass is exterior crossing, first downstream arrival is one metre beyond. A missing arrival records zero. These fixed-geometry sheets contain no edit engulfment cases. The existing [G1A edit control](Sandbox.4B-G1A.md) separately records a trapped point. No displacement policy was added.

| E16 central wall | D0 hole / bypass | D2 hole / bypass | D4 hole / bypass |
|---|---:|---:|---:|
| 22.5° raw | 2 / 254 | 64 / 176 | 5 / 251 |
| 22.5° interpolated | 2 / 254 | 69 / 184 | 2 / 254 |
| 45° interpolated | 4 / 251 | 70 / 158 | 4 / 251 |
| 67.5° raw | 58 / 185 | 80 / 157 | 72 / 163 |
| 67.5° interpolated | 6 / 250 | 78 / 161 | 46 / 171 |

A small difference in positive normal speed share can coexist with a large difference in particle passage. At 67.5° interpolated D4 missed the opening count by 40 points, 15.6 percentage points. Its 1,964 attempted blocked steps were rejected. D0 passage itself fell from 58 to 6 with interpolation. Endpoint results for E3 were similar. [Particle series](evidence/sandbox.4b-g2/particlesD.json) include centroid, spread, transit, turns above 60°, attempts and maximum individual divergence. [Endpoints](evidence/sandbox.4b-g2/passage.csv).

The deterministic rotating sequence keeps the same streaks and clock, then compares the four and eight readers on a fixed heading. Inspect [64.8°](evidence/sandbox.4b-g2/air/Turn1.png), [136.8°](evidence/sandbox.4b-g2/air/Turn2.png), [208.8°](evidence/sandbox.4b-g2/air/Turn3.png), [280.8°](evidence/sandbox.4b-g2/air/Turn4.png), [352.8°](evidence/sandbox.4b-g2/air/Turn5.png) and [64.8° again](evidence/sandbox.4b-g2/air/Turn6.png). Probe velocity returns to its starting value. [D2](evidence/sandbox.4b-g2/air/Four.png), [D4](evidence/sandbox.4b-g2/air/Eight.png), [D0](evidence/sandbox.4b-g2/air/Reference.png), [edited workshop](evidence/sandbox.4b-g2/air/Door.png) and [cosmetic smoke](evidence/sandbox.4b-g2/air/Smoke.png) show local differences. Captures support visual inspection of motion and coverage. They cannot certify absence of brief flicker, disappearing wakes or transient plume changes. No transport claim rests on the cosmetic layer.

## 11–12. Ownership and response reuse

**11.** Managed retention was measured after compacting collections outside timed workloads, with one live owner, its shared scene and no retained writer. Two isolated memory processes agreed on the workshop totals. Observe the full [first](evidence/sandbox.4b-g2/retained1.json) and [second](evidence/sandbox.4b-g2/retained2.json) ownership runs. The two-response case holds 0° and 45°. Adding 512 same-geometry observations cost 20,504 bytes including the holder array. Shared workshop input measured 31,480 bytes. These totals exclude Godot rendering, unmanaged memory and the optional comparison inspector.

| Direct reader MB | One | Adjacent pair | Four | Eight | Eight dense |
|---|---:|---:|---:|---:|---:|
| Original E16 | 0.803 | 2.220 | 3.339 | 8.693 | 16.814 |
| Original E3 | 0.472 | 1.051 | 1.796 | 4.133 | 16.814 |

| Scene | E16 four → eight MB | E3 four → eight MB |
|---|---:|---:|
| Sparse forest | 3.32 → 8.50 | 0.72 → 2.11 |
| Dense forest | 5.83 → 12.57 | 3.28 → 6.55 |
| Taller forest | 5.14 → 11.59 | 2.24 → 5.43 |

Eight-direction workshop **array payload** reached 8.656 MB E16 and 4.096 MB E3, above the historical 6.61 and 3.52 MB estimates. Each response holds 2,048 blocks. E16 diagonals had 1,055–1,376 mixed blocks versus 682–918 cardinal. E3 had 499–575 versus 386–406. Diagonal fine sweeps keep separate scalar scratch and finalize four-plane blocks without a dense AirSample intermediate. The measured allocation for one E16 diagonal was about 8.0–8.64 MB. Array estimates include scratch and final payload per preparation. They do not measure process peak RSS, old observations sharing different publications or allocator high-water marks. The eight-direction cache can survive a weather change without eight new arrays.

For sequential 0° through 315° construction, take the largest sum of already finalized array payloads, the current response payload and its reported scratch. This estimates 15.54 / 10.45 MB for the original E16 / E3 build, 20.02 / 13.14 MB for dense forest and 24.74 / 17.73 MB for taller forest. Both memory workers agreed on these array counts. Temporary objects, dormant GC pages and simultaneous history require separate allowances.

On the workshop 508 world-aligned blocks were bit-identical across all headings and uniform. No common mixed block was found. An additional 37 E16 or 897 E3 blocks satisfied the exposed prevailing test. At most 508 × 7 × 16 = 56,896 duplicate sample bytes could be avoided by retaining just one copy of the common uniform values, before descriptor and sharing costs. This is an analytical opportunity only. [Ownership plot](evidence/sandbox.4b-g2/ownership.svg) · [Per-heading preparation](evidence/sandbox.4b-g2/prepare.svg).

**12.** [Cache code](../fixtures/Scaling/Directional.cs) holds immutable responses. Bind precomputes weights on direction changes, returns one or two references and a strength, and uses world cell ownership before orientation. With valid cache entries, rotation and strength updates made no geometry queries, builds, field copies or steady managed allocations. Every measured micro window recorded zero allocation. An acquired pair outlived closure and withdrawal without changing its earlier samples. Unavailable geometry remains unresolved. No background computation or stale fallback occurs.

## 13–14. Complete runtime cost

**13.** Original world, Ryzen 7 7800X3D, .NET 11.0.1, Godot 4.7.2 .NET. Scalar code and workstation GC. The [canonical console](../examples/Spatial.Scaling.Sample/CostD.cs) moves 512 seeded queries along a fixed tape and consumes one integration result per position. Each Release process warmed all candidates, rotated order and reversed the second 45 s window. Eager construction is included. [Worker 1](evidence/sandbox.4b-g2/directed1.json) · [Worker 2](evidence/sandbox.4b-g2/directed2.json) · [Worker 3](evidence/sandbox.4b-g2/directed3.json).

| W3 console median ms | D1 | D2 | D3 | D4 | Duplicate noise | Gate |
|---|---:|---:|---:|---:|---:|---:|
| E16 | 121.2 | 193.3 | 149.1 | 228.2 | 2.37% | 10% |
| E3 | 108.4 | 182.4 | 135.1 | 211.8 | 6.43% | 12.86% |

Noise is the maximum slower/faster duplicate D2 mean minus one. Drift stayed below 6.2% for complete windows. Against the slower control D4 cost at least 15.4% more at E16 in all rounds. E3's minimum difference was 10.2%, below its gate. Both nearest readers cleared the speed gate against the faster control, at the cost of snapping. Smaller differences and all instrumented host comparisons are descriptive. Do not infer per-path noise from this complete workload.

Diagnostic raw and interpolated costs use 100,000 seeded positions. Interpolation includes raw fallback. On E16 the separate two-read product and bounded product measured 43.5 / 50.9 ns for D2 and 46.4 / 53.7 ns for D4. These diagnostic loops acquire unit samples and exercise different checks from the main paths. Avoid adding them to full sampling costs. Coherently moving E16 D4 samples cost 171 / 170 / 171 ns at 512 / 2,048 / 8,192 consumers versus D2 164 / 167 / 167. E3 D4 measured 162 / 159 / 158 versus D2 156 / 152 / 157. The warm D4 pair still reads at most two headings. No material cache-locality advantage is established. Forest measurements cover storage and accuracy. Equivalent per-forest sampling throughput was not separately isolated. [Sampling plot](evidence/sandbox.4b-g2/throughput.svg).

The [integrated replay](../tools/Spatial.Viewer/SandboxDirectional.cs) uses actual particle feedback, scene navigation and selection, environmental publication, 320 + 192 particles, 30 Hz sampling, 10 Hz weather, 691,200 requested consumer positions per run and the existing 60-edit tape on W4. It excludes rendering. All caches start empty after separate warmup. W2 turns once per 15 s and W3 combines this with the original strength schedule. Reported medians are across three independently started balanced hosts. Each condition has one window per host. W0 includes major startup effects, including a 216 ms preparation wait. No W0 ranking is justified.

| Distance and policy | W0 fixed | W1 strength | W2 rotate | W3 combined | W4 eager | W4 lazy |
|---|---:|---:|---:|---:|---:|---:|
| E16 D1 | 100 | 99 | 91 | 89 | 1368 | 460 |
| E16 D2 | 108 | 98 | 143 | 136 | 1435 | 845 |
| E16 D3 | 192 | 129 | 124 | 116 | 3281 | 644 |
| E16 D4 | 168 | 130 | 177 | 168 | 3278 | 1072 |
| E3 D1 | 83 | 86 | 77 | 77 | 855 | 307 |
| E3 D2 | 83 | 86 | 129 | 117 | 901 | 539 |
| E3 D3 | 112 | 114 | 108 | 106 | 2594 | 521 |
| E3 D4 | 109 | 118 | 166 | 155 | 2577 | 876 |

All entries are elapsed ms. The [workload table](evidence/sandbox.4b-g2/workload.csv) includes each configuration's elapsed and process CPU, CPU per simulated second, average elapsed per 60 Hz frame, allocation, observed pause totals, Gen0/1/2 counts, initial and subsequent preparation, remaining work, percentiles and query counts. [Host one](evidence/sandbox.4b-g2/host1.json), [two](evidence/sandbox.4b-g2/host2.json) and [three](evidence/sandbox.4b-g2/host3.json) include each individual heading solve and contiguous wait. Hits count requested slots already valid, misses include all prepared slots, even eager extras. Residual excludes synchronous preparation waits. CPU and elapsed are separate. GC totals overlap timed work and do not locate pauses within a specific operation. Single-wait percentiles repeat that observation. Treat p99 as descriptive, especially with few edits. [Combined workload](evidence/sandbox.4b-g2/changing.svg).

**14.** Each geometry revision invalidated the entire cache. On demand the writer waited for the active pair and prepared newly needed headings later. All 24 matched eager/lazy endpoint checksums agreed. No stale reader was issued. W4 direction count and policy affected the number of independent lookups and preparations.

| W4 | Solves eager → lazy | Geometry queries | CPU ms | Allocated MB | Largest observed wait ms |
|---|---:|---:|---:|---:|---:|
| E16 D2 | 244 → 133 | 3,524,576 → 1,921,184 | 1438 → 859 | 504 → 274 | 23.65 → 15.07 |
| E16 D4 | 488 → 145 | 35,506,144 → 10,491,688 | 3344 → 1156 | 2570 → 758 | 56.62 → 16.39 |
| E3 D2 | 244 → 133 | 3,524,576 → 1,921,184 | 922 → 547 | 315 → 172 | 14.96 → 7.85 |
| E3 D4 | 488 → 145 | 35,506,144 → 10,491,688 | 2656 → 906 | 2013 → 596 | 47.97 → 13.95 |

Queries include aggregate classifications and fine occupancy reads. Diagonals read every cell independently. The totals are not equal-cost operations. E16 D4 demand rebuilding spent a median 946 ms on preparations after the initial wait. Its 0.397 ms average per simulated frame concealed waits up to 16.39 ms. Across **all** W4 candidates, including D3, the worst eager wait reached 87.08 ms. Demand rebuilding is a useful baseline. It does not guarantee a latency bound. [Edit plot](evidence/sandbox.4b-g2/edits.svg).

## 15–19. Decision

**15.** Extra headings earn their place for directional experiments through measured accuracy improvements, particularly near 45°. Their storage, preparation and larger per-edit allocation preclude an unconditional recommendation. D4 has a much lower primary RMS and still fails seven of eight cases per distance. D2 remains the cheaper continuous control. Use nearest selection only when snapping is acceptable.

**16.** Prefer A1 with D4 for experimental continuous ambient direction, with the synchronous on-demand policy as the edit comparison baseline. Preserve independent A0 reconstruction and defer A2. Keep both E16 and E3. No production defaults, automatic scheduler or confidence in conserved local transport follows.

**17.** A local vector cannot uniquely describe the upstream distribution that reached an opening. Before spatial variation, compare gradient and opposing inlet cases with an independently transported nonuniform input. See [weather research](ENVIRONMENTAL_WEATHER_RESEARCH.md). To improve directional fidelity first isolate cardinal-limit behavior and the 67.5° aperture with controlled padding, finer geometry, matched raw and interpolated sampling and an independent passage reference. This can distinguish a reference discretization artifact from a blend failure. No additional cache directions are justified solely by this study.

**18.** Thermal advection can start as a separate controlled experiment using prescribed uniform flow and accepted A1 cardinal inputs. A directional sample alone is inadequate evidence of conservative energy flux, especially near apertures. Validate any directional consumer against the direct controls. Retain the existing zero-flow conduction result.

**19.** Recommend a bounded Sandbox.5 first experiment on energy transport through open and blocked faces, explicit energy ledger, CFL subdivision and a coarse–fine interface. A general directional fidelity fix is unnecessary to pose that question. If reliable oblique doorway flux is required first, limit the correction to the matched opening study above. [Roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md). No work beyond G2 began.

## Reproduction and verification

Start `072d961`, [plan](Sandbox.4B-G2-plan.md) `90a509b`, fixture clarification `4b94a1c`, [timed implementation](evidence/sandbox.4b-g2/timing-revision.txt) `3c4a9e1`, [complete implementation](evidence/sandbox.4b-g2/revision.txt) `d687dd5`. The final documentation commit contains this report. [Run script](../scripts/Run-Sandbox4BG2.ps1) uses fresh directories. Report alone reads archived JSON with a Release build. Four CSVs and 15 SVGs regenerated byte-identically, including SVG parsing. No timing retries.

- [First worker](evidence/sandbox.4b-g2/initial-geometry.log) attempted an unsupported finest-level withdrawal. The committed correction used a depth-four unavailable brick on a depth-six lattice. The [second](evidence/sandbox.4b-g2/gain-geometry.log) stopped on the exact reinforced cap assertion. Rounding the scale factor to Float32 before multiplying could undershoot the synthetic axis-aligned cap. Apply the factor in double before rounding each component. The assertion and gate stayed fixed. Both partial symmetry records remain archived.
- G2 used 3/3 canonical workers, 3/3 original hosts, 2/4 ownership processes, 6/6 targeted workers including both stops and headless, 1/2 dedicated forest workers and 2/3 rendered workers. The [headless](evidence/sandbox.4b-g2/headless.json) and [rendered](evidence/sandbox.4b-g2/rendered.json) scripts matched at the closed door. The [second capture](evidence/sandbox.4b-g2/air/rendered.json) uses the adjacent air cell to expose differences.
- [Solution](evidence/sandbox.4b-g2/build.txt) and [Godot](evidence/sandbox.4b-g2/viewer.txt) compiled with zero warnings. [Verification](evidence/sandbox.4b-g2/verify.txt), [F2](evidence/sandbox.4b-g2/f2.txt) and [regressions](evidence/sandbox.4b-g2/regression.txt) passed. Includes 176/176 groups, independent binary consumers, thermal and sandbox checks, archived historical replay comparisons, G0 geometry, G1 paths and all seven G1A numerical and behavioral files including the original cutoff.
