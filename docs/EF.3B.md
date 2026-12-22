# EF.3B · Sustained environmental through-flow, connected-domain scaling and long-range transport

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

[Replay all 26 fixtures](evidence/ef.3b/visual.html) · [Frozen plan](EF.3B-plan.md) · [Run and interpret the experiment](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.ThroughFlow/README.md) · [Numerical results](evidence/ef.3b/results.csv) · [Worker medians](evidence/ef.3b/summary.csv)

**Stable motion still transports material.** A 64 m duct sustained 2 m³/s. After establishment, no face changed by more than 6.51 × 10⁻¹² m/s per step. The outlet nevertheless received the 0.4 m³ pulse with a mean delay of 128 s. Changing ownership alone preserved the entire measured cell and face history. A local disturbance reached distant cells even when their initial pressure residual was tiny.

The most promising follow-up is to test movement-field reuse under explicit validity conditions. These measurements give no permission to put a stable flowing system to sleep. They also give no measured speedup for reuse.

## What changed from EF.3A

The [sealed-room experiment](EF.3A.md) could enforce zero net flow across each bridge in a tree. A sustained inlet invalidates that constraint. This isolated lab uses two external pressure anchors, independent room pressure and tracer arrays, a single normal per face, and a connected projection with shared scratch. The two external fluxes emerge from the solve. Neither is adjusted after transport.

This is a controlled linear airflow model. At each 0.2 s step solve for pressure so that the sum of outgoing signed face volumes vanishes in every cell. In unit-density notation, with positive face direction from a to b,

```text
u' = (u + dt × (force + (p_a − p_b) / distance)) / (1 + dt × drag)
drag = 1/s,  distance = h internally and h/2 to a prescribed boundary
q = h² u',  marked transfer = dt × q × old donor concentration
```

Solids have no face. A diagonal-preconditioned conjugate gradient solve starts from the previous pressure, verifying the true scaled equation residual ≤1e−11 before exit. Cell updates use simultaneous transfers. Every tick gathers and scatters state, projects, reconstructs normals, tests balances and advances tracer. This preserves inertia and isolates pressure and passive transport. EF.3A's nonlinear momentum prediction, viscosity, thermal feedback and relaxation algorithm are absent. **These are baseline costs for this model only.** No production or playable-world code changed.

## A · Longer chains

Each room is a 2 m cube with 4³ cells. Fully open joins make a uniform duct. The head drop scales with length to hold 0.5 m/s. After 25.6 s from rest, one step of unit-concentration inflow marks the air. Travel time starts at the end of injection. First denotes cumulative 0.1% discharge. Times below use ordinary per-worker medians and separate instrumented transport samples.

| Rooms | Formation iterations | Post iterations / steps | First / mean / spread, s | Transport µs/step, worker 0 | Complete replay ms, workers 0 / 1 / 2 | Backing B |
|---:|---:|---:|---:|---:|---:|---:|
| 2 | 24 | 0 / 220 | 2.6 / 8 / 2.53 | 4.43 | 1.57 / 1.71 / 1.53 | 23,248 |
| 4 | 97 | 148 / 340 | 7.4 / 16 / 3.58 | 11.47 | 5.16 / 5.05 / 4.94 | 46,064 |
| 8 | 125 | 252 / 580 | 18.8 / 32 / 5.06 | 20.91 | 15.45 / 15.03 / 14.86 | 91,696 |
| 16 | 179 | 460 / 1,060 | 44.4 / 64 / 7.16 | 42.58 | 51.78 / 52.10 / 51.26 | 182,960 |
| 32 | 276 | 875 / 2,020 | 99.2 / 128 / 10.12 | 84.65 | 190.47 / 187.52 / 187.89 | 365,488 |

Longer paths increase both per-tick work and simulated duration. The 32-room case moved 808 m³ gross and net through each full cut over the 404 s transport window. All five delivered over 99.9999% of input. The last room's peak mean concentration was 0.00791 versus 0.0500 in the first. [Local arrivals](evidence/ef.3b/arrival.csv) · [Concentration histories](evidence/ef.3b/profile.csv).

The early front is **numerical diffusion**. Ideal plug transport has zero pulse spread on the discrete injection clock. In the donor-cell scheme each of N axial advances has success fraction C = speed × dt / h. The independent negative-binomial reference gives mean N × dt / C and standard deviation √(N × (1−C)) × dt / C. All 14 open controls matched the first threshold tick and the [moment and field tolerances](evidence/ef.3b/plug.csv). Correct discrete travel still permits a 28.8 s early threshold in the longest case. Halving h in four rooms narrowed spread from 3.58 to 2.19 s and shifted first exit from 7.4 to 10.4 s at the same 16 s mean.

## B and C · Parallel paths, edits and reversal

A 2 m hallway feeds three ducts of cross sections 1, 1 and 2 m² into a common 2 m collector. Unequal lengths are intrinsic duct distances connected by portals. Bends have no extra losses. Discharged moments are conditional on exit within the window.

| Configuration | End rates A / B / C, m³/s | Marked m³ leaving A / B / C | Mean exit, s |
|---|---:|---:|---:|
| Three 4 m lanes | .250 / .250 / .500 | .0500 / .0500 / .1000 | 32.00 |
| 2 / 4 / 6 m lanes | .403 / .244 / .363 | .0806 / .0487 / .0727 | 33.67 |
| A entrance reduced to 0.25 m² | .218 / .270 / .385 | .0436 / .0540 / .0771 | 38.92 |
| Same restriction, half pressure drop | .109 / .135 / .193 | .0218 / .0270 / .0385 | 77.84 |

The equal-lane case and unpartitioned hall both moved 1 m³/s through 32 m³. Changing lengths also increased total volume to 34 m³. Reducing A's area accelerated the fastest local axial face from 0.403 to 0.872 m/s while reducing total throughput. Halving drive halved rates under linear drag. Each pulse occupies one tick, so its marked input also varies with drive. [Velocity extrema](evidence/ef.3b/velocity.csv) · [Directional ledgers](evidence/ef.3b/ports.csv).

The loop kept a single pulse alive through five 12 s intervals. Total end rates were +1.010, +0.874, +0.713, −0.713 and −1.010 m³/s for open, restricted, closed A entrance, reversed drive and reopened A. Closure raised B and C to 0.301 and 0.411 m³/s. Closed A transferred exactly zero at its entrance. Its other end remained connected with essentially zero net. An initial diagnostic incorrectly required reversal there. The corrected check requires dead-end balance and reversal on through routes. No solver or tolerance change.

The original inlet still admitted 0.173 m³ early in the reversal interval and released 7.301 m³ in the other direction. Signed totals alone hide that lag. Reopening restored A at −0.403 m³/s. The two exteriors discharged 0.12046 of 0.20198 m³ marked, leaving 0.08152 m³ inside at cutoff. No reinjection. Rebuilding faces preserves surviving velocities and charges the rebuild. This small replay allocated 638,896 B. Worker 0 recorded 0.260 ms total edit phase and 0.204 ms p99 post-formation tick.

## D · Fixed 16 m³, changing aperture

The same half-unit pressure drop drives two rooms. Apertures are nested strips starting at one corner, so face count and local shape vary together. All runs include 600 transport ticks.

| Area m² | Discharge m³/s | Formation / post iterations | Delivered | First / conditional mean s | Worker 0 complete ms |
|---:|---:|---:|---:|---:|---:|
| 0.25 | .108 | 94 / 261 | 43.25% | 20.0 / 81.61 | 3.49 |
| 0.50 | .175 | 100 / 260 | 77.44% | 14.4 / 70.93 | 3.52 |
| 1 | .268 | 91 / 261 | 95.94% | 11.4 / 56.16 | 3.66 |
| 2 | .380 | 90 / 261 | 99.80% | 9.6 / 41.93 | 3.70 |
| 4 | .500 | 79 / 261 | >99.99% | 8.6 / 32.00 | 3.89 |

A 4.64× change in throughput barely changed post-formation iterations. Formation work was nonmonotone. The complete loop also pays for more open faces. A small aperture alone gives no safe scheduling cutoff. The 81.61 s mean excludes over half the pulse.

## E · One connected component, local forcing

Compare against the identical eight-room pulse. Apply 1 m/s² to one or eight internal axial normals in room 2 for ten ticks immediately after injection. The same concentration and volume entered all three runs. [Distance measurements](evidence/ef.3b/local.csv) give peak absolute differences from the paired control, including both incident sides of a shared face.

| Offset m | Peak pressure change, m²/s² | Peak speed change m/s | Peak concentration change | First difference above 1e−7, s |
|---:|---:|---:|---:|---:|
| −4 | .00386 | .00255 | .000175 | 0.2 |
| 0 | .12685 | .43270 | .000354 | 1.8 |
| +2 | .03215 | .03882 | .000310 | 3.0 |
| +6 | .01125 | .00168 | .000201 | 7.0 |
| +10 | .00342 | .00164 | .000156 | 12.0 |

Every room received 26,880 cell iterations in this single-face test versus 16,128 unforced and 27,072 with eight faces forced. These counts exclude the universal entry residual check. The remote room's own initial defect stayed below 2 × 10⁻¹¹ even as its velocity changed. With eight forced faces its peak speed difference reached 0.0131 m/s. A local residual alone can miss changes coupled through pressure. The tracer clock measures change from an already moving pulse, not the travel time of a new release at the disturbance.

## F · Independent costs

| Same 32 m duct | Complete ms, ordinary 0 / 1 / 2 | Pinned ms | Allocated B, worker 0 |
|---|---:|---:|---:|
| 1 owner | 49.75 / 52.38 / 49.85 | 51.81 | 347,928 |
| 4 owners | 50.92 / 49.45 / 49.75 | 53.78 | 353,016 |
| 16 owners, 15 ports | 51.78 / 52.10 / 51.26 | 63.87 | 372,864 |
| 16 owners, 60 ports | 51.17 / 50.43 / 50.35 | 54.29 | 375,168 |
| 16 owners, point reads | 51.55 / 54.41 / 51.46 | 53.74 | 372,864 |
| 16 owners, retained copies | 51.62 / 52.69 / 51.42 | 57.15 | 10,182,104 |

Each partition preserves the global face order. All five matched comparisons reproduced pressure, velocity, tracer and delivery exactly at every tick against sixteen owners. Splitting port addresses leaves actual open faces unchanged. This isolates bookkeeping in this shared solver. Ordinary timings overlap and the pinned sixteen-owner result is higher. No general claim of free partitioning. Reading one fixed-index sample per owner per tick was inexpensive here. Copying both fields and normals every fourth tick created 265 publications and held 73,984 payload bytes for first and latest. Low elapsed overhead masks substantial allocation traffic.

At four owners and 340 ticks, doubling width and volume at 8 m length increased worker 0 from 5.16 to 10.53 ms. Keeping 32 m³ and shortening to 4 m by doubling width took 5.44 ms and halved travel time. Shape, face counts and imposed head change in this comparison. Refining the original four rooms to 0.25 m increased cell count eightfold and complete time to 42.74 ms. Equal-length branching took 13.24 versus 14.28 ms for the open hall over 1,200 ticks. The partitions remove transverse faces and change ownership.

## Evidence and next decision

All 26 cases passed. Worst cell divergence 2.67 × 10⁻¹¹/s or less, owner imbalance below 4.91 × 10⁻¹² m³/s, Courant at most 0.401 and maximum tracer ledger discrepancy below 4.56 × 10⁻¹⁵ m³. Five aperture systems matched independent dense elimination at rest within 3.50 × 10⁻¹² in pressure. That control shares the face geometry. Numerical CSVs reproduced byte for byte.

Ryzen 7 7800X3D, Windows x64, .NET 11.0.1 workstation GC. Three fresh default workers and one with tiering and PGO disabled. Each took three warm batches per case, all ≥15 ms. [Raw batches](evidence/ef.3b/default0/runtime.csv) include first-use costs, coarse process CPU, allocations and collections. The four first replays were different fixtures. Their 22.44, 100.51, 43.80 and 26.44 ms include first-use code costs. Four gen0, one gen1 and zero gen2 counts across recorded batches give little evidence about sustained GC behavior. No general speed ranking.

For 32 rooms [worker 0's separate phase pass](evidence/ef.3b/default0/phases.csv) spent 14.29 ms forming, 131.78 ms projecting after injection began and 39.13 ms transporting tracer. The 45.30 ms pressure solve is **included** in projection. The other projection work includes gathering fields, building the right-hand side, face reconstruction and checking constraints. Of 2,020 transport steps, 1,145 took zero correction iterations. Tiny changes still triggered occasional corrections at the strict tolerance. All steps did full field work.

**Recommendation for review.** Test stable-field reuse first, against full reconstruction with the same checks and pulse. Include invalidation after forcing, geometry and boundary changes. Feedback requires its own evidence. Consider selective fine corrections only with global coupling and global fine-grid verification. Weak-coupling scheduling remains unproven. Stop at EF.3B.
