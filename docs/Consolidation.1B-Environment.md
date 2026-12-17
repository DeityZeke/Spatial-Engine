# Consolidation.1B | Environmental and integrated observations

[Report](Consolidation.1B.md) · [Timing rows](evidence/consolidation.1b/summary.csv) · [Adapter](../scripts/Consolidation1B/Consumers.cs) · [Memory](Consolidation.1B-Memory.md)

## Wind, activity and weather

For 2,048 repeated requests at centers of a 16 × 16 support, procedural evaluation took 49.65 ns/sample and dense prepared reads 18.96. Creating and preparing the sampler cost 9.21 µs and allocated 3,312 B. The ratio 9,213 / (49.65 − 18.96) gives an **estimated** crossover of 301 samples. A single request took 71.78 vs 38.98 ns before preparation. The two sampling controls matched at every input. Responsive sampling over real occupancy and a separate flow model took 419 ns/sample at 2,048. Its resolved status and shelter semantics are different.

At 64 resident disturbances, step plus publication took 70.7 ns idle with zero observed allocation, 1.50 µs and 3,552 B with one evolving, 46.90 µs and 86,488 B with all evolving. Strength changes continuously, so this isolates active membership better than exact time history. It does not model a paced host. Keep the [earlier sustained evidence](AHFF.3A-E.md) for timer and source-list limitations.

### Forest reconstruction

[Raw workers](evidence/consolidation.1b/environment/) use the existing dense-output Solve with capture off. Each case includes the requested solve and field construction on prepared geometry, excluding tree generation and sample consumers. A is adaptive. U2 is the existing direct uniform traversal. State and velocity arrays matched exactly within model, with independent solid count and finiteness checks.

| World | A ms | U2 ms | U2 relative to A, paired | Splits / merges A | Queries A | Output cells |
|---|---:|---:|---:|---:|---:|---:|
| Sparse E16 | 7.381 | 8.800 | +18.88% | 1,097 / 963 | 1,152 | 131,072 |
| Dense E16 | 14.748 | 14.417 | −2.24%, inconclusive | 946 / 483 | 13,056 | 131,072 |
| Tall E16 | 72.790 | 82.816 | +14.38% | 3,565 / 3,180 | 16,384 | 1,048,576 |
| Sparse E3 | 3.262 | 6.168 | +87.88% | 383 / 349 | 1,152 | 131,072 |

The sparse and tall E16 advantages exceeded the rule. The E3 result exceeded twice its larger 12.80% duplicate difference. Shortening recovery and exchange changes the wake. E3 still has the [restricted-duct limitation](Sandbox.4B-F2.md). The tall fixture changes height, depth and spacing. It cannot establish a height exponent. The sparse/dense E16 work counts reproduce [4B-S](Sandbox.4B-S.md). The present F0/FXA timing boundary differs from optimized filter and preparation-only studies.

### Directional response

Ordinary geometry, eager cache, E16. D2 blends four headings, D4 eight. Dense D2/D4 creation cost 23.00/61.21 ms and retained 8,388,608/16,777,216 payload bytes. Condensed blocks took 25.32/68.36 ms and held 3,302,752/8,655,776 B. Block D4 allocated 42.06 MB during construction against dense 40.34 MB. Resident and temporary objectives diverge.

With a bound cache, changing strength plus one sample took 59–60 ns and rotating plus a sample 95–107 ns. A strength change added zero geometry queries in the check. Initial D2 and D4 used 57,792 and 582,080. These probes do not repeat the [independent oblique accuracy study](Sandbox.4B-G2.md), test spatially varying inlet fields or time a full weather-edit trajectory.

## Heat and carrier preparation

[Original transfer host](../examples/Spatial.Scaling.Sample/TransferTiming.cs) · [Current results](evidence/consolidation.1b/transfer/) · [Independent transfer checks](evidence/consolidation.1b/transferChecks/transferChecks.json)

A uses predictive adaptive heat. P advances a fixed-rate opening with heater removal, reversal and closure. S/M/L advance uniformly resolved receivers for 1/10/100 steps respectively. D0 expands, D1 can fall back to full lifting, D2 selectively lifts from retained signed tiles. D3 is the additional A adapter. All times include setup. The checks reproduced the [5D](Sandbox.5D.md) rows after excluding timing fields and normalizing Work capitalization.

| Complete elapsed ms | D0 | D1 | D2 | D2 paired change from D0 | D2 CPU ms |
|---|---:|---:|---:|---:|---:|
| A · 24 s | 3.767 | 4.371 | 3.133 | −16.85% | 3.106 |
| P · 10 s | 3.509 | 3.538 | 3.950 | +12.71% | 4.118 |
| S · .1 s | 1.200 | .755 | .739 | −38.40% | .737 |
| M · 1 s | 1.313 | .815 | .813 | −38.46% | .785 |
| L · 10 s | 2.412 | 1.746 | 1.729 | −27.87% | 1.819 |

All D2 vs D0 contrasts passed the timing screen in the indicated direction. The A D3 result of 3.143 ms is too close to establish superiority to D2. On P, D2 saved 1.59 MB of allocation but cost .44 ms more. Preserve D0. On A, D2 cost .131 ms per simulated second and allocated 1,815,872 B vs 2,446,832. Worker 1 D0 → D2 setup was 1.230 → .739 ms and advancement 2.328 → 2.161. D2 setup contains projection .409 and binding .078 ms. Publication .187 and reader .046 ms are separate. On P, D2 spent 1.147 ms setting up, 1.056 reversing and .261 closing. The .845 ms projection counter spans preparations and overlaps them. Do not add it again. Original D2 2.91–3.01 ms vs current 3.132–3.135 needs a matched old build to assign a regression.

## Smoke over time

Three [continuous C3](evidence/consolidation.1b/accumulation/) trajectories advanced from zero through 1,024 s, 2 U/s. The intervals below exclude checkpoint publication and validation. The first interval includes first-use work. Later intervals retain the same owner.

| Interval end s | Records | Links | Elapsed ms per simulated second, range |
|---|---:|---:|---:|
| 1 | 1,268 | 3,972 | 10.74–10.93 |
| 8 | 8,576 | 26,376 | 8.36–9.79 |
| 48 | 10,700 | 32,304 | 11.40–13.09 |
| 128 | 9,056 | 27,660 | 10.45–10.99 |
| 256 | 8,816 | 26,988 | 9.43–10.05 |
| 512 | 7,520 | 23,244 | 8.34–8.50 |
| 1,024 | 7,040 | 21,636 | 7.70–7.81 |

The last 20,480 requests per worker had medians .192 ms, p95 .210–.212, p99 .234–.239 and maxima 1.154–1.166. Final inventory matched 2,048 U within 1e−6. Worker 1 recorded 990,328,296 evaluations and residual −6.58e−9 U. This reproduces progressive condensation. The three trajectories do not include heat, wind or frequent publication.

### Exterior work

[Timed cases](evidence/consolidation.1b/exterior/) use ten .025 s advances. Isolated publication observes the starting state. Complete includes fresh construction or restored state from buffered archive, binding and any initial wetting, ten advances and one publication. The [diagnostic trace](evidence/consolidation.1b/diagnostics/diagnostics1.jsonl) measures counters on a separate pass, including port work in the exterior timer.

| C3 condition | Advance ms | Complete ms | Initial publish µs | Exterior contact counter | Outside U before → after |
|---|---:|---:|---:|---:|---:|
| Sealed empty | .00079 | .00178* | .184* | 0 | 0 → 0 |
| Wall only | 1.740 | 1.902 | 78.28 | 472,320 | 0 → 0 |
| Roof before smoke | 1.699 | 1.820 | 69.49 | 471,680 | 0 → 0 |
| Wet roof | 5.010 | 11.224 | 179.91 | 471,680 | 5.870 → 17.279 |
| Closed after wet | 4.948 | 11.316 | 187.67 | 471,040 | 5.870 → 5.870 |
| Loaded sealed | 1.889 | 6.705 | 126.51* | 0 | 0 → 0 |

Asterisks flag unstable timing. The wall-only case retained 764 empty leaves and processed 22,800 internal edge evaluations plus 471,040 exterior pairs and 1,280 opening tiles. The trace spent 1.989 ms in exterior including ports. It exceeds the separate uninstrumented median and cannot serve as a time fraction. Wall vs sealed also changes topology and bindings. The closed case retained wet inventory and cannot use the dry assumption.

With the same wall setup already created, one/two/three idle rooms cost .169/.341/.521 ms per .025 s update. Each extra idle room added about .17–.18 ms here. [6D](Sandbox.6D.md) used one active room plus a second room and included construction. These are independent observations. Restored dense C0 took 7.386 ms advancing a quarter second and 14.359 ms complete vs C3 1.889 and 6.705. The two storage policies retain their original numerical differences. A separate single roof tile changed 7,040 to 7,100 leaves and rebuilt 21,816 contacts. The wet 2 m cases above are different openings.

## Combined fire and presentation

[Fire workers](evidence/consolidation.1b/fire/) used the original [Chamber](../examples/Spatial.Draft.Sample/FireCost.cs) controller. One simulated second includes binding, 40 smoke requests, ten heat updates when enabled, re-acquisition and readers. The host loads the necessary assemblies even for uninitialized lanes. No active producers in the none lane. Truly absent dependencies are checked by [separate binaries](evidence/consolidation.1b/verify/clients.txt).

| Complete track | Elapsed ms | Allocation B |
|---|---:|---:|
| Controller alone | .00154 | 136 |
| Heat alone | .0171 | 26,848 |
| Prescribed wind alone | .00171 | 512 |
| Initialized idle combination | 17.92 | 8,314,368 |
| Smoke | 13.07 | 10,583,048 |
| Smoke with heat | 14.41 | 10,627,832 |
| Smoke with wind | 30.86 | 11,764,808 |
| All SHW | 35.80 | 11,795,552 |
| All, reduced publication and demand | 32.00 | 2,683,168 |
| Balanced influence | 33.50 | 11,400,904 |

The active full case spent 35.42 ms process CPU per simulated second. Worker 1 median phase samples were 31.20 ms smoke advancement, 4.22 smoke publication, .23 reads, .117 geometry, .009 heat advance and .006 heat publication. Smoke advancement includes callbacks. The separate trace reproduced 507,745 air and 163,152 thermal reads for 71 final heat and 2,528 smoke records across 80 smoke substeps. The supplier interface cannot certify that these are equivalent requests. Heat influences rise without transferring energy. Balanced and prescribed wind differ in output.

SHW request medians were .798–.809 ms, p95 1.401–1.433, p99 1.852–1.862, worst 2.449 across three sets of 600. Setup excluded. At steady repetition of the same first second, the illustrative elapsed cost per frame would be 1.193/.597/.298 ms at 30/60/120 Hz. This is arithmetic, with no pacing or rare-stall guarantee. A change from 40 to 5 Hz cut allocation by 77.25% and elapsed by 11.52% paired. The caller received fewer and older observations. Separate cadence and demand before adopting a policy.

The [Godot run](evidence/consolidation.1b/visual/) reproduced 33 numerical checkpoints each in headless and rendered modes, including the 32 s workshop. All 98 [central panels](evidence/consolidation.1b/verification/panels.csv) matched archived RGB pixels. Only one entire PNG matched byte-for-byte. The outer HUD includes live timing. Mean reported draw costs in the rendered Inside scene were .99/1.21/7.45/1.57 ms for volume, raw, heat and wind. This is a single optimized Debug visual check with a 60 fps cap and separate waits. It is outside scalar rankings.
