# Sandbox.4B-G1 — Reusing wind at changing strength

| Original +X, E16 | Full N0 | Dense N1 | Condensed N2 | Direct N4 | Graph N3 |
|---|---:|---:|---:|---:|---:|
| Preparation ms | 4.60 | 4.60 | 5.29 | 4.99 | 11.91 |
| Changed strength µs | 4,369 | 0.0137 | 0.0137 | 0.0139 | 0.0137 |
| Batch ns / point | 8.0 | 17.0 | 23.0 | 23.6 | 42.7 |
| Fixed W0 ms | 67.5 | 77.2 | 138.7 | 96.6 | 242.6 |
| Changing W2 ms | 2,123.8 | 73.3 | 96.7 | 100.2 | 154.2 |
| Edited W5 ms | 2,310.6 | 341.3 | 427.6 | 402.4 | 949.8 |
| Managed reader B | 2,128,784 | 2,128,784 | 801,424 | 801,424 | 1,702,424 |
| Allocated per build B | 2,351,544 | 2,351,544 | 4,694,088 | 1,942,392 | 38,549,920 |

| Original +X, E3 | Full N0 | Dense N1 | Condensed N2 | Direct N4 | Graph N3 |
|---|---:|---:|---:|---:|---:|
| Preparation ms | 2.95 | 2.62 | 3.82 | 3.20 | 6.80 |
| Changed strength µs | 2,530 | 0.0137 | 0.0138 | 0.0136 | 0.0135 |
| Batch ns / point | 8.0 | 17.3 | 20.3 | 20.4 | 31.7 |
| Fixed W0 ms | 49.4 | 62.2 | 82.6 | 79.6 | 104.2 |
| Changing W2 ms | 1,284.0 | 62.0 | 81.2 | 80.6 | 102.6 |
| Edited W5 ms | 1,414.8 | 232.6 | 303.1 | 276.1 | 510.5 |
| Managed reader B | 2,128,784 | 2,128,784 | 470,800 | 470,800 | 710,808 |
| Allocated per build B | 2,351,456 | 2,351,456 | 4,363,376 | 1,283,728 | 12,834,312 |

[Costs](evidence/sandbox.4b-g1/cost.csv) · [Decision windows and host medians](evidence/sandbox.4b-g1/decisions.csv) · [Frozen plan and amendments](Sandbox.4B-G1-plan.md) · [Interactive comparison](WindWeb-QuickStart.md#normalized-response) · [Archive](evidence/sandbox.4b-g1/)

Times for 45 simulated seconds of scalar consumer work with input geometry already published. Preparation, strength bind and point costs are separate diagnostics. All E16 W0 comparisons, E3 W0 direct and E3 W2 conventional condensed have drift. No constant-weather win. N0 prepares at 5 m/s for storage and initial cost, N1–N4 at 1. Consequently topology and block occupancy can differ from [G0](Sandbox.4B-G0.md).

**Decision.** Keep N0 for behavioral authority and any unvalidated condition. A unit response passed the velocity gates for both actual +X weather replays. N1 was fastest there. Prefer N4 as the compact experimental consumer where cached fidelity has been demonstrated. The same direct output method also preserves a fresh solve exactly. A general E16 scalar cache is unsafe for fidelity. The existing model produces different wakes for some cardinal inputs even inside the ordinary range.

## 1–4. Why proportionality fails

The [audit](Sandbox.4B-G1-plan.md#audit-before-measurement) separates geometry, arithmetic and control decisions. The nominal equations are positively homogeneous at fixed decisions. The complete implementation has an absolute cutoff. Float64 accumulation, equality, signed zero, Float32 conversion and the inward speed clamp matter too. No directional superposition assumption. All environmental paths use local F2 FXA + C, 1 m, reach 6, anticipation 2. At unit strength ordinary +X recorded 20,971 restorations / 961 changed anticipation cues for E16 and 1,321 / 862 for E3. The separate roof test saw zero restoration on the covered lane. A fully enclosed room and sealed duct remained still. The default workshop has windows, so the enclosure oracle uses a separate closed shell.

**A reproducible discontinuity.** A two-cell-wide inlet has a one-cell obstruction on plane 4. The remaining lane carries 2s. On plane 5 the difference is 2s. The Float32 value printed as 5e-10 lies just below the true half threshold. Its successor 5.0000004e-10 lies above. Equality at the Double threshold is rejected. See [comparator](evidence/sandbox.4b-g1/threshold.json), [plane records](evidence/sandbox.4b-g1/expiry.json) and [test](../examples/Spatial.Scaling.Sample/WeatherExpiry.cs).

| E16 | Below | Above |
|---|---:|---:|
| First transfer | 0 | about 1.25e−10 m/s |
| Remaining steps on neighbor after propagation | 0 | 16 |
| First wake speed / s after restoration | 0 | 0.296875 |
| Active lane visits before exchange | 16 | 31 |
| Positive exposed restoration visits | 0 | 32 |
| Tail normal speeds / s | 0 and 2 | 1 and 1 |

The immediate transfer is tiny. Suppressing it also prevents expiry sharing. Once a zero lane receives positive wind it becomes eligible for external recovery. For a remaining duration r, the implementation uses q = mixed + (s − mixed)/r, setting the last step directly to s. Every recorded restoration checked against that equation. On the same exposed pair at 0.25, 1 and 2 m/s, supply/s and damping/s were both 0.1856207633. Changing eligibility changes both totals. The pair is too narrow for a 2² merge. In the original −Z E16 solve the same adjacent strengths changed merges from 407 to 411. At 0.25 versus 1, active visits were 17,860 versus 18,102 and merges 738 versus 759. These are observed downstream consequences. They do not isolate every floating-point cause in the original terrain.

![Wake threshold](evidence/sandbox.4b-g1/threshold.svg)

**Measured scope.** [1,030 comparisons](evidence/sandbox.4b-g1/proportions.json) include smaller fixtures, targeted boundaries, partial tiles, all principal scenes, component errors, signed zeros, magnitude, relative error, angle, state, activity, branch fingerprints and peak error by plane. Exact unit identity passed. Zero had no velocity or status deviations, but the candidate canonicalizes zeros, with 179,746 component sign differences over all zero cases. The reference supports zero. Away from unit strength even powers of two can differ. At +X E16 5 m/s, 12,107 cells differed including 168 status changes. Peak vector error / s was 3.82e−7, normalized RMS 1.83e−8 and maximum angle 0.00000545° above the 1e−4 s exclusion. State-sensitive consumers cannot assume exactness. Trace hashes include ordering and are change indicators, not a proof of causal path identity.

[Full original cardinal sweep](evidence/sandbox.4b-g1/cardinal.json) · [Velocity plot](evidence/sandbox.4b-g1/error.svg) · [Merges](evidence/sandbox.4b-g1/topology.svg)

| Original E16 inlet | Prescribed nonzero samples failing the 1% local gate, m/s |
|---|---|
| +X | 0.0001, 0.001, 0.01 |
| +Z | 0.0001, 0.001 |
| −X | 0.0001, 0.001, 0.01, 0.1, 0.25, 0.5, 0.75, 40 |
| −Z | 0.0001, 0.001, 0.01, 0.1, 0.25, 0.5, 0.75, 3.7, 5, 7.3, 10, 17.9, 20, 40 |

At −Z 0.25 the near-obstacle peak is 0.625 m/s, RMS 3.92% of inlet, and angle up to 13.85°. A fresh solve below 0.25 removed all weak-case error by construction. It leaves the boundary and above failures, including the next float above 0.25. Switching there can itself introduce a jump. Reject this as a general policy. No equation was changed. E3 passed the numerical gates on the prescribed original cardinal samples with peak relative-to-inlet error at most 4.27e−7. Its short recovery changes behavior and retains the [restricted duct limitation](Sandbox.4B-F.md). Neither finite sweep establishes a continuous interval, oblique response or correctness under arbitrary edits.

![Observed directional error](evidence/sandbox.4b-g1/G1-error.png)

## 5–7. Reader and consumer behavior

[WeatherCache](../fixtures/Scaling/Weather.cs) uses a single-writer value observation. It retains its prepared response, signed box, geometry publication, exterior setting, recovery distance and scalar. Its input is uniform weather only. No field array copy, new geometry query, solve or steady managed allocation on a valid normalized scalar bind. The current value assignment is its publication. This is a local handoff with no concurrent publication claim. [Invalidations](evidence/sandbox.4b-g1/invalidations.json) exercised door, blockage, roof, post, policy, inlet, withdrawal and restoration. Incompatible inputs replace the response. Unknown occupancy returns unresolved for the entire field. Old copies stayed valid.

The [diagnostic](evidence/sandbox.4b-g1/weatherdiag.json) includes raw, batch, acquire, scalar plus publish, smooth, integration, edit and handle timings and allocation. Three post-warm windows of 100,000 positions for sampling. N0 changed-strength uses 12 updates per window. E16 N4 interpolation averaged about 104 ns per position by median window versus 83 ns N1. N3 direct and coherent were about 38 and 37 ns for representative raw windows. Direct excludes finding the first handle. N2 and N4 have the same reader, so differences between their sampling timings are measurement variation. [Sampling](evidence/sandbox.4b-g1/sampling.svg) · [Update cost](evidence/sandbox.4b-g1/updates.svg)

[Passive trajectories](evidence/sandbox.4b-g1/paths.json) used 256 seeded points, 12 s of W2 at 30 Hz, two Euler substeps, the existing swept collision test and separate raw and smooth policies on wall, sealed, duct and posts. No difference in measured opening/bypass fraction, median transit, standing count or attempted crossings across matched pairs. Maximum individual separation 4.87e−6 m or less. Raw wall passage 15/256 and bypass 234/256 versus interpolated 17/256 and 239/256. Sealed passage remained zero. No blocked step was accepted. These trajectories did not elicit attempted collisions. The accepted-blocked field is zero by rejection policy. The plane-8 statistic on posts measures downstream passage, not a specific opening. Existing F2 gates remain the behavioral baseline. This is limited compatibility evidence, not recertification of every fidelity gate on every direction.

The [presentation capture](evidence/sandbox.4b-g1/G1-smoke.png) uses soft display puffs over tracer history, independent of numerical tests. The [calm](evidence/sandbox.4b-g1/G1-calm.png) and [variable](evidence/sandbox.4b-g1/G1-weather.png) views showed the expected arrow response. No obvious missing geometry or gross penetration in inspected frames. Flicker, snapping, unexpected disappearance, long-term wake appearance and sealed-room smoke animation remain unverified. Preview trails use substep occupancy tests. The passive suite uses the stricter swept test.

## 8–9. Exact direct construction

D0 stores all cells. D1 builds the G0 uniform/mixed 4³ field from D0. D2 observes [finalized planes](../src/Spatial.Flow/WindScaling.cs) after LocalCue. Four slots suffice because all anticipation writes target the current plane. It still writes each cell into a rolling buffer. The original avoids 131,072 persistent dense output slots and their subsequent full-array read, with the same logical writes. The last partial slab uses its true extent. A 64-sample tile is classified once, so each mixed descriptor corresponds to one mixed commitment with no subsequent promotion. Temporary contiguous pages hold 4,096 samples each before trimming to one output array. Each block has one four-byte descriptor, no other lookup or spare retained capacity. D1/D2 samples matched the full solve bitwise at every tested strength including signed coordinates and partial blocks.

| Original direct | E16 | E3 |
|---|---:|---:|
| Mixed / uniform | 723 / 1,325 | 395 / 1,653 |
| Uniform prevailing / still / solid / other | 815 / 2 / 508 / 0 | 1,141 / 4 / 508 / 0 |
| Descriptors + mixed + uniform bytes | 8,192 + 740,352 + 21,200 | 8,192 + 404,480 + 26,448 |
| Slab + staging B | 917,504 | 589,824 |
| Allocation saved vs D1 B | 2,751,696 | 3,079,648 |
| Allocation saved vs D0 B | 409,152 | 1,067,728 |

An upper estimate for simultaneous D2 output arrays including transient pages and slab is 1,687,248 / 1,028,944 B. D1 retains at least dense plus trimmed output during conversion, 2,866,896 / 2,536,272 B. Thus the corresponding output-array reductions are at least 1,179,648 / 1,507,328 B under these lifetime assumptions. Excludes scratch, list backing references, stack tile and headers. **Exact instantaneous live peak and individual LOH allocation events were not measured.** Allocation traffic, process high water and post-GC LOH occupancy have different meanings. Dense forest E16 allocates 3.27 MB direct, exceeding dense alone. The direct path still saves against D1.

[Storage table](evidence/sandbox.4b-g1/storage.csv) · [Live vs allocated](evidence/sandbox.4b-g1/memory.svg) · [Block populations](evidence/sandbox.4b-g1/blocks.svg) · [Reader pairs](evidence/sandbox.4b-g1/held.json)

Three independent compacting GC workers measured standalone ownership including the immutable inputs. Their additional-history scopes could retain writer scratch. Use the isolated fourth worker for reader pairs. Keeping an E3 reader alongside E16 adds 440,240 B for either block path on the same inputs. Retaining another scalar on one response requires only the value observation. The packed column is a four-byte analytical projection with unchanged metadata.

## 10–12. Complete weather cost and crossover

[Console workloads](../fixtures/Scaling/WeatherRun.cs) use prepublished ordinary geometry, fixed seed 1729, matched moving sample locations and one integration step per sample, with the next location set independently to prevent path divergence. [Godot hosts](../tools/Spatial.Viewer/SandboxWeather.cs) include the original 320 + 192 periodic particles with feedback, navigation, selection, environment maintenance and actual edits, excluding rendering. Every 45-second trial uses 691,200 particle steps, 30 Hz consumption and a 10 Hz strength schedule. [Exact schedules](evidence/sandbox.4b-g1/schedules.json) include the initial value. W3 is a global envelope with zero travel time. The six-second diagnostic W1 covers the beginning of a 45 s ramp. W3 includes a full pulse plus calm, W4 repeats the four-step cycle.

| Median integrated elapsed ms | N0 | N1 | N2 | N4 | N3 |
|---|---:|---:|---:|---:|---:|
| E16 W0 | 225.5 | 92.0 | 201.5 | 137.3 | 381.1 |
| E16 W2 | 2,062.2 | 74.8 | 109.7 | 111.8 | 167.1 |
| E16 W5 | 2,257.4 | 346.7 | 434.4 | 412.8 | 1,001.8 |
| E3 W0 | 62.0 | 73.9 | 104.1 | 103.6 | 144.8 |
| E3 W2 | 1,289.9 | 73.0 | 107.9 | 107.8 | 149.1 |
| E3 W5 | 1,424.8 | 237.2 | 330.7 | 302.8 | 526.2 |

[Host 1](evidence/sandbox.4b-g1/host1.json) · [2](evidence/sandbox.4b-g1/host2.json) · [3](evidence/sandbox.4b-g1/host3.json). These rotated headless hosts are supplementary, with startup effects especially in E16 W0. N4 W2 improves integrated elapsed 18.45× E16 and 11.96× E3. E16 W2 process CPU drops from 47.57 to 2.43 ms per simulated second, or 793 to 41 µs per equivalent 60 Hz frame. These are amortized. The separate diagnostic saw worst single E16 W2 N0 and N4 builds of 52.86 and 4.88 ms. The single N4 build includes no prediction of future tails. Host stats without scoped timing leave per-build times at zero. Use the diagnostic rows for latency. GC totals are process pause deltas over the window. They cannot attribute each pause to an operation.

W0 built once with 1,349 hits for all readers. W2 reduced builds from 450 to one and queries from 6,501,600 to 14,448. W5 included 60 edits, 20 coinciding with weather publication. Builds fell from 490 to 61 and geometry queries from 7,078,312 to 881,144. There were 1,289 normalized acquisition hits. Consult raw stats for separate regional and fine counts. Normalized input changes cost no new occupancy work. [Every publication](evidence/sandbox.4b-g1/edited-errors.json) was checked over every cell, including retained observations. W2 and W5 +X peak error stayed below 4.70e−7 of inlet for both models. Coverage matched. The integrated E16 W5 direct reader reduced allocations from 1,154.5 MB to 119.9 MB. N3 used 2,353.6 MB.

[Canonical workers 1](evidence/sandbox.4b-g1/weather1.json) · [2](evidence/sandbox.4b-g1/weather2.json) · [3](evidence/sandbox.4b-g1/weather3.json) · [Timing code](../examples/Spatial.Scaling.Sample/WeatherTiming.cs)

Three fresh Release processes, warmed, rotated and reversed within two full windows. N5 duplicates N0. Decisions use the faster duplicate per round, threshold max(10%, twice worst duplicate discrepancy) and >15% first-to-last drift veto. E16/E3 W2 noise was 3.60% / 3.20%. Minimum matched gains for N1 were 28.04× / 19.96×, N4 16.53× / 14.65×, N3 12.81× / 12.03×. N2 achieved 21.32× E16 with E3 inconclusive. All stable W2 winners cleared 2×, 5× and 10×. Only E16 N1 cleared 25× every round. None cleared 100×. W5 N4 minima 5.69× / 4.97×. Fixed E3 N1 and N2 added 12.75 and 33.15 ms over 45 s. No sustained frame-rate claim.

[Acquisition frequency](evidence/sandbox.4b-g1/frequency.svg) · [Population](evidence/sandbox.4b-g1/population.svg) · [Preparation](evidence/sandbox.4b-g1/prepare.svg) · [Projected break-even](evidence/sandbox.4b-g1/breakeven.svg) · [Reuse](evidence/sandbox.4b-g1/reuse.svg)

Estimated changes to win over 45 seconds = first integer n with n × (full changed bind − scalar bind) greater than the W0 elapsed difference, including preparation and sample overhead. E16 N1/N2/N4/N3 estimates 3/17/7/41, E3 6/14/12/22. Drift makes these illustrative. For unchanged weather no avoided builds exist. **Observed** four-second E16 N0/N4 diagnostic at 1 Hz used 23.19/12.70 ms, at 5 Hz 91.49/12.88, at 10 Hz 179.07/13.69, at 30 Hz 533.49/12.81. Latest 60 Hz coalesced to 120 consumptions, 532.41/12.88 ms. Mandatory 60 Hz made 240 publications and took 1,049.46/12.96. A crossover below 1 Hz was not directly located. At 10 Hz and 2,048 or 8,192 points the costs were 198.34/32.76 or 270.79/128.56 ms. Consumer demand erodes the benefit. The 100,000-point microbenchmark is separate.

## 13–15. Directions, scale and graph disposition

Simultaneous four-cardinal managed bytes including shared inputs once, ordinary sandbox. [Ownership 1](evidence/sandbox.4b-g1/ownership1.json) · [2](evidence/sandbox.4b-g1/ownership2.json) · [3](evidence/sandbox.4b-g1/ownership3.json). Individual cardinal readers, array payloads and packed projections appear in the storage CSV.

| Unit responses | E16 live | E3 live | Eight E16 arrays, estimated | Eight E3 arrays, estimated |
|---|---:|---:|---:|---:|
| Dense | 8,424,648 | 8,424,648 | 16,777,216 | 16,777,216 |
| Blocks | 3,338,984 | 1,795,736 | 6,605,504 | 3,519,008 |
| Graph | 7,230,832 | about 2,454,700 | 14,387,276 | 4,834,974 |

Eight assumes twice the four measured payloads. No diagonal measurement. Structural 26-direction masks provide no environmental extension.

[Corridor evidence](evidence/sandbox.4b-g1/corridor.json) · [Scaling plot](evidence/sandbox.4b-g1/large.svg). Streaming traversal with retained N4 blocks matched the independent streamed sample hash on all six 2,048 m corridors. At 8 m spacing, doubled height and 32,768 trees, E16 arrays were 43.67/44.98/50.74 MB, build times 511/274/356 ms. E3 arrays 16.67/17.98/26.08 MB, 208/96/200 ms. These are individual diagnostics including first-use costs. Each performed 100,000 repeated scalar acquisitions and reads. Temporary pages and slab approached the retained payload. No square-world extrapolation.

[Counting only](../examples/Spatial.Scaling.Sample/WeatherStorage.cs). Original E16 has 26 mixed spans, 5,856 samples, 143 runs, 198 exceptions to the modal value and two single exceptions. E3 has 72, 16,327, 397, 479 and one respectively. A 20-byte run would save about 90,836 / 253,292 B before extra indexing. Sparse exceptions project 89,216 / 250,212 B saved. Of 37,676 / 2,046 transfers, 34,400 / 453 distinct magnitudes remain, and 690 / 965 have a doubled partner somewhere. This establishes no reusable transfer operator. Topology plus double transfers plus block consumer payload gives 1,639,806 / 616,679 B before owner overhead, assuming block lookup replaces graph lookup. Reverse graph navigation would require more. No graph algorithm was added.

## 16–17. Decision and verification

The next bottleneck is the feedback from tiny exchanges into discrete eligibility, followed by sampling under heavy demand. Establish an explicit behavioral policy and compare against the preserved reference before broadening reuse. Keep N0 authoritative. Prefer N1 for validated high-demand cases and N4 for compact experimental readers. N3 offered no strength-only advantage over those alternatives. Defer run compression unless a graph-specific workload independently earns retention. See [future criteria](PERSISTENT_WIND_PROPAGATION_GRAPH.md). No new defaults.

Started cd7fc61, plan 5381267, timed code a075357, review amendment 0c9edd4, lifetime clarification 5df4fa5, [integrated revision](evidence/sandbox.4b-g1/revision.txt) 59f5bc8. The user's clarification arrived after timing and the initial numerical screen. All prior results stand. Additional instrumentation on the scaling probe for the expiry study was added after canonical measurements. No candidate was retimed. Windows 7800X3D, .NET 11 Release, optimized Debug Godot 4.7.2 Mono. [Reproduction](../scripts/Run-Sandbox4BG1.ps1). Resolve the evidence commit with `git log -1 --format=%H -- docs/Sandbox.4B-G1.md`.

[Verification](evidence/sandbox.4b-g1/regression.txt) includes 176/176 groups, independent consumers, thermal, sandbox, archived 4A/4B/D/R/S/F comparisons and G0 checks. [F2](evidence/sandbox.4b-g1/f2.txt), [scaling](evidence/sandbox.4b-g1/verify.txt), [solution](evidence/sandbox.4b-g1/build.txt), [viewer](evidence/sandbox.4b-g1/viewer.txt), [numerical](evidence/sandbox.4b-g1/weathertests.log), [expiry](evidence/sandbox.4b-g1/expiry.log) and [edit checks](evidence/sandbox.4b-g1/edited-errors.log) passed. [Headless](evidence/sandbox.4b-g1/headless.json) and [rendered](evidence/sandbox.4b-g1/rendered.json) records matched across eleven states. [First pass](evidence/sandbox.4b-g1/initial/) preserved before improving smoke and interaction. Three tables and thirteen SVG plots regenerated byte for byte.

Workers used 3/3 timing, 3/3 integrated, 4/4 ownership, 1/2 long, 6/6 targeted including two headless lab runs, 2/3 rendered. Independent earlier regressions, builds and offline generation separate. Stop at G1.
