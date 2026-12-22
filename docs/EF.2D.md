# EF.2D · Hierarchical pressure and representation independence

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

18 December 2026 · [Interactive dashboard](evidence/ef.2d/visual.html) · [Frozen plan](EF.2D-plan.md) · [Implementation and reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Hierarchy/README.md) · [Alternative models](EF.2D-Representations.md)

**Warm multigrid earned a role on the fine local grid.** Over 12 simulated seconds at 0.125 m it cut complete time from 580.86 to 395.98 ms (31.8%) and nested pressure time from 444.89 to 258.50 ms (41.9%). From 0.25 to 0.125 m the complete cost multiplier fell from 25.49× to 17.08×. The coarser and longer replays still favored tuned SOR by median. The observed crossover is bracketed by two grids. There is no measured universal threshold.

## Architectural decision

The owner clarification is now [Design Reference 1.20](../SPATIALLAB_DESIGN_REFERENCE.md#6210-representation-independence) and page 19 of the [principles PDF](../SpatialLab-Design-Principles.pdf). The reference described a regular lattice as the fundamental model. That wording could imply a universal discretization. It now scopes the lattice to addressing. No explicit requirement for voxel gameplay or universal cell-to-cell simulation was found. Current orientation and [EF ownership](EF.0-Architecture.md) now identify storage, calculation, discovery, sampling, translation and communication as separate choices.

The review covered the [original proposal](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md), [microvoxels](MICROVOXEL_FIRST_ARCHITECTURE.md), [occupancy and traversal](R1.8.md), [AHFF](ADAPTIVE_HIERARCHICAL_FLOW_FIELD.md), [operating bands](SPATIALLAB_ADAPTIVE_OPERATING_BAND.md), [ownership and publication](Consolidation.2F-Dependencies.md), [2E](Consolidation.2E-Decision.md), [2F](Consolidation.2F-Decision.md), [Regression.1](Regression.1-Decision.md), [EF.0](EF.0.md), [EF.1](EF.1.md), [EF.2A](EF.2A.md), [EF.2B](EF.2B.md) and [EF.2C](EF.2C.md). Historical findings stand. Compact stays installed and Next remains the ordinary migration candidate. A multigrid level has no occupancy authority.

## Decisions and full replay costs

[Default medians and worker values](evidence/ef.2d/summary.csv), milliseconds. Additional tracked array payload is relative to Previous on the fine grid. All 24 cases met the full quality contract. A speed claim needs at least 5% less complete elapsed in every default worker and the separate pinned confirmation.

| Solver | Original | Impulses | Reversal | 0.5 m | 0.25 m | 0.125 m | Extra B | Numerical result and disposition |
|---|---:|---:|---:|---:|---:|---:|---:|---|
| Previous | 363.65 | 165.98 | 313.37 | 2.211 | 25.23 | 1,142.95 | 0 | Historical reference, passed |
| Tuned SOR | 320.47 | 143.39 | 255.72 | 1.775 | 22.78 | 580.86 | 527,040 | Preferred conventional, passed |
| V-cycle warm | 345.34 | 145.37 | 265.06 | 1.960 | 23.18 | 395.98 | 1,080,336 | Fine-grid specialist, passed |
| V-cycle zero | 450.03 | 196.97 | 360.86 | 2.572 | 27.15 | 501.29 | 1,080,336 | Initialization control, passed |

The [separate calibration](evidence/ef.2d/screen.csv) used a smooth error plus an alternating component on a full-door pair. One pre/post sweep required six cycles and 4.335 ms median. Two required four and 3.302 ms. Both converged. Only the second advanced. Majority face masking failed geometry screening separately. Both V rows use the same area-preserving operator.

Fine Tuned → Warm paired wall times were 580.86 → 389.92, 571.76 → 396.10, 583.30 → 395.98 and pinned 580.42 → 399.62 ms. Median CPU fell 578.13 → 390.63 ms and p95 step time 2.77 → 1.93 ms. Even Cold passed here. Warm reduced 1,159 cycles to 785, saving another 105.31 ms. It also won over Cold in each other median.

On the original, Tuned versus Previous again failed repeatability. Worker 1 recorded 362.41 versus 362.27 ms. Pinned measured 314.44 versus 370.69. Tuned cleared the screen on the three resolution cases and the reversal. The impulse case missed in one worker. No winner is promoted to a runtime default.

## What made refinement expensive?

The [historical summary](evidence/ef.2c/summary.csv) and exact work counts reproduce the reported comparison. EF.2C Tuned grew from 21.8883 to 563.6800 ms. The pressure interval grew from 14.2743 to 435.3580 ms, accounting for 77.7% of the 541.79 ms increase. Within that interval, 8× cells × 2× solves × 2.084× sweeps per solve × 0.915× time per cell-sweep gives about 30.5×. Holding fine cost per sweep fixed but replacing 54.81 sweeps by 26.30 would remove about 226 ms or 42% of the complete increase. This is a calculated attribution with interactions assigned to convergence, not a separately timed optimization.

**Current 3D scaling.** Both rooms total 6 × 2.5 × 2 m. All represented interior cells contain air. The wall is a face barrier. Heating covers the same floor area, with a thinner bottom source layer on finer grids. Each step performs one pressure solve. The original 180 s, impulse 75 s and reversal 135 s use 0.25 m at 0.1 s. The matched scaling traces each span 12 s.

| Width | Cells | Steps / dt | Method | Sweeps or cycles per solve | Pressure µs/solve | Pressure ms | Complete ms/s simulated |
|---|---:|---|---|---:|---:|---:|---:|
| 0.5 | 240 | 120 / 0.1 | Tuned | 10.56 | 6.69 | 0.802 | 0.148 |
| 0.5 | 240 | 120 / 0.1 | Warm | 1.05 | 8.40 | 1.008 | 0.163 |
| 0.25 | 1,920 | 120 / 0.1 | Tuned | 26.30 | 119.36 | 14.32 | 1.899 |
| 0.25 | 1,920 | 120 / 0.1 | Warm | 2.93 | 123.46 | 14.81 | 1.932 |
| 0.125 | 15,360 | 240 / 0.05 | Tuned | 54.81 | 1,853.70 | 444.89 | 48.405 |
| 0.125 | 15,360 | 240 / 0.05 | Warm | 3.27 | 1,077.09 | 258.50 | 32.998 |

Current Tuned checks increased 3,156 → 13,154 and open offset passes 2,212 → 9,104. Time per sweep increased 4.54 → 33.82 µs. V-cycle checks increased 351 → 785 at 42.21 → 329.30 µs per cycle. The hierarchy kept work per solve closer to constant. Pressure cost grew 17.45× versus 31.06×. At 0.5 m the hierarchy consists only of the bottom solver.

[Fixed controls](evidence/ef.2d/fixed.csv) separate three effects in the pinned diagnostic process. With dt 0.05 on both grids, Tuned took 40.78 and 573.99 ms (14.1×) with 5,476 and 13,154 sweeps. The original 0.1 s step also [passed the fine stability guards](evidence/ef.2d/stability.csv) for this short trace. The smaller step belongs to the historical comparison. Necessity outside this fixture remains open. At fixed work, 256 ordinary relaxation sweeps took 1.51 and 8.17 ms. Replaying 128 frozen interior face passes separately took 1.64 → 15.29 ms for heat and 1.32 → 12.81 ms for tracer. These are diagnostic stand-ins. Production of both scalar increments is fused in the canonical replay.

The [instrumented stages](evidence/ef.2d/stages.csv) show Tuned prediction 4.41 → 81.08 ms and joint transport including scalar sources and application 3.36 → 55.35 ms. The cut shift alone measured 1.29 → 35.95 ms. Initialization, checks and shifts lie inside pressure time. Diagnostic timers, standalone loops and canonical workers are separate observations.

## Numerical method and convergence

The [Stanford multigrid outline](https://web.stanford.edu/class/cs315b/projects/multigrid_poisson/multigrid_poisson_slides.pdf) describes the smooth, restrict residual, solve correction, prolong and post-smooth sequence. [McAdams, Sifakis and Teran](https://graphics.cs.wisc.edu/Papers/2010/MST10/) describe a multigrid preconditioner on irregular fluid domains. This implementation uses a standalone geometric V-cycle on a narrower class of domains. No external code was imported.

* Let q be pressure scaled by dt/(density × h), with density 1.2 kg/m³. Correct an open axis face by u* + q_left − q_right. Solve A q = b with positive weighted graph Laplacian A and b equal to negative outgoing tentative velocity sum. Outer and blocked faces have zero normal flow and no operator edge. Peak absolute (b − A q)/h is checked against corrected divergence. No absolute atmospheric pressure is inferred.
* Sum RHS per connected component, rejecting incompatible forcing. The global additive constant on each component floats. Only differences matter. After each sweep, set the pressure jump sum across each open cut from its cumulative western RHS by a constant shift on the eastern room. Closed edges reset the prefix. This assumes a sealed linear chain. No external through-flow, parallel path around a closed wall or cycle of rooms is modeled.
* Restrict by summing eight residuals and dividing by two. This is four times their average, reflecting doubled spacing for a rediscretized Laplacian in fine correction units. Average the four fine open fractions at each seam. Other internal weights are one. Use red-black SOR 1.30, two sweeps before and after correction. The 2 cells/m bottom does twelve sweeps at 1.45. Interpolate cell-centred corrections with 3/4 and 1/4 weights along each axis, clamped inside each room. Only open graph edges couple rooms. Clear coarse corrections every cycle. Reuse arrays and geometry. Warm retains fine pressure, Cold clears it.
* Each candidate owns its convergence. V stops at fresh fine peak ≤2e−7/s, cap 100. Native SOR retains EF.2C's scaled update threshold, cap 1,200. Verify the common final contract independently. No replay convergence failures occurred.

| Fine 12 s replay | Tests | Peak per step | Fine-equivalent passes | Peak / mean step-max divergence /s | Log₁₀ reduction per pressure µs |
|---|---:|---:|---:|---|---:|
| Tuned | 13,154 | 77 | 17,706 | 4.52e−7 / 3.19e−7 | 0.00193 |
| Warm | 785 | 6 | 7,555 | 1.98e−7 / 5.81e−8 | 0.00406 |
| Cold | 1,159 | 6 | 11,253 | 1.98e−7 / 5.26e−8 | 0.00405 |

A pass is a counted cell visit divided by fine cell count. Fine Warm performed 3,140 smoothing sweeps, 785 restrictions, 785 prolongations and 785 checks. Middle smoothing took 3,140 sweeps and bottom smoothing 9,420. [Work details](evidence/ef.2d/levels.csv) include pressure offset writes. Different operators have different costs. Prefix scans, clears and copies are timed but excluded from this work proxy.

[Projection-only tests](evidence/ef.2d/projection.csv) used a separate pinned worker, five measured repetitions and compatible manufactured errors. Broad error required 83 weighted SOR sweeps versus four V-cycles, alternating error 44 versus two. This supports broad error correction without identifying a unique spectral cause of the replay slowdown. At 0.125 m, two rooms with paired passages required 1.526 ms for V, four rooms 3.235 ms, five cycles each. Weighted SOR took 6.715 and 14.367 ms. This doubles physical length at fixed spacing. The repeated vertical error is a weak test of long-range coupling.

On the full-door mixed error, V took 1.170 → 9.683 ms going from 0.125 to 0.0625 m (four cycles both). The actual native Tuned projection took 2.644 → 100.321 ms (82 → 373 sweeps). The latter retains 1.86 at the extra resolution. The diagnostic weighted SOR at 1.93 took 103.152 ms at 0.0625 m. Native also forms RHS and corrects velocity. The extra resolution has no complete environmental replay. See [convergence traces](evidence/ef.2d/convergence.csv).

## Geometry and maintenance

[Connectivity tests](evidence/ef.2d/geometry.csv) use a local internal dipole and compare gradients on open faces. Binary majority was tested for topology before selecting one fractional alternative. Coarse area in m² is summed over the seam.

| Fixture | Fine | Majority at 0.5 m | Weighted at 0.5 m | Result |
|---|---:|---:|---:|---|
| Unobstructed | 5 | 5 | 5 | Open |
| Connected pair | 2 | 2 | 2 | Preserved |
| Thin wall, first cut of four | 0 | 0 | 0 | Isolated |
| Narrow slit | 0.25 | 0 | 0.25 | Majority rejected |
| Half door | 1 | 1 | 1 | Preserved |
| Fully closed | 0 | 0 | 0 | Isolated |
| Local baffle | 4 | 4 | 4 | Rebuild verified |
| Paired passages | 0.5 | 0 | 0.5 | Majority rejected |

Disconnected quiet components remained exactly zero and deliberately incompatible opposing component sources were rejected. Worst open-face correction discrepancy was under 1.21e−8 m/s. Closed fine normals and material flux were checked each replay step. This preserves fine connectivity on aligned x-normal barriers. Equal coarse area alone does not guarantee the correct resistance. Oblique walls, solid cells inside aggregates, arbitrary connected components and stacked paths remain outside this family.

| Warm case | Initial geometry / hierarchy µs | Changed widths | Total geometry / hierarchy rebuild µs | Mean edited pressure µs | Reused steps |
|---|---|---:|---|---:|---:|
| Grid 0.5 | 15 / 10 | 4 | 62 / 35 | 16.8 | 115 |
| Grid 0.25 | 66 / 50 | 4 | 238 / 189 | 157 | 115 |
| Grid 0.125 | 384 / 1,402 | 4 | 661 / 512 | 1,579 | 235 |
| Reversal | 60 / 21 | 9 | 211 / 106 | 186 | 1,340 |

First diagnostic calls include runtime effects. Fine Warm used 19 cycles over four edits, 766 over 236 other steps. RHS formation and warm initialization totaled 10.45 ms, versus 10.92 ms cold. On the fine grid, 200 repeated full rebuilds averaged 66.9 µs each in [pinned maintenance](evidence/ef.2d/maintenance.csv), alternating local baffles 66.0 µs, both allocation free in retained arrays. Skipping unchanged rebuilds avoids roughly 15.7 ms over 235 uses at that rate. Guard-only microtiming is below useful precision. [Insertion and removal](evidence/ef.2d/baffle.csv) matched fresh operator construction exactly. Full local rebuild is adequate. Fine median savings of about 770 µs per update could cover the observed 1.40 ms initial hierarchy compilation in about two average updates. This estimate mixes diagnostic and ordinary timings and cannot predict the first two quiet steps.

## Storage

| Fine case | Creation µs | Allocated B | Retained array B | Recurring thread B, median |
|---|---:|---:|---:|---:|
| Previous | 264.8 | 2,886,584 | 2,885,376 | 0 |
| Tuned | 587.1 | 3,413,672 | 3,412,416 | 0 |
| Warm | 278.8 | 3,967,856 | 3,965,712 | 0 |
| Cold | 286.4 | 3,967,856 | 3,965,712 | 0 |

| Level width | Pressure or correction B | RHS B | Operator and parent map B | Masks and cuts B | Marginal B |
|---|---:|---:|---:|---:|---:|
| 0.125 | 158,400 | 158,400 | 614,400 | 2,576 | 933,776 |
| 0.25 | 24,960 | 24,960 | 76,800 | 656 | 127,376 |
| 0.5 | 4,704 | 4,704 | 9,600 | 176 | 19,184 |

Residuals accumulate directly into existing coarse RHS arrays. No separate residual vector or per-cycle temporary array. The experiment retains the original fine arrays and copies corrected pressure back. Fine Warm adds 553,296 B versus Tuned. The rest of the hierarchy is much smaller than the extra fine operator. Across 96 cases, three ordinary impulse rows recorded 6,216 B each in different methods. Cause unassigned. Tracked payload excludes object headers and process residency.

The local graph adds mask maintenance, gauges, validation and transfer stencils. Colors allow parallel work with barriers. Restrictions would need collision-free accumulation. Shared fine buffers and implicit coefficients could simplify a later specialist. Neither change was benchmarked.

## Independent observations

One translated workshop at (9.1875, 8.3125, 12.09375) m uses a SpatialLab DomainLattice key at 8 m plus exact half-open bounds. The same deterministic consumer follows 512 continuous points. Published grids own immutable cell-centred velocities in m/s and pressure for within-room nearest-cell differences in Pa. Interpolation clamps at each room boundary, including open doors. It cannot substitute for face transport. The independent AHFF uses a constant plus eight axial entries and no dense grid. Its values are checked against its own function. The [independent grid checks](evidence/ef.2d/agreement.csv) differed by at most 5.98e−8 m/s and 1.12e−16 Pa. Replacing a view invalidates current access while an old view retains its contents.

[Measured access](evidence/ef.2d/access.csv), ns per observation. Each entry gives initial default / warmed default / pinned. The warmed pass is the third replay in a separate sensitivity process. Native uses precomputed nearest indices. Other paths evaluate the same continuous points within each source.

| Source | Native | Prepared | Discover each | Batch | Publish, discover once and consume 512, amortized |
|---|---|---|---|---|---|
| Tuned | 13.7 / 0.65 / 0.62 | 210 / 15.1 / 14.9 | 331 / 24.4 / 34.2 | 215 / 16.0 / 15.7 | 281 / 28.2 / 41.5 |
| Warm | 15.5 / 0.65 / 0.62 | 91.8 / 15.5 / 14.9 | 226 / 24.9 / 34.4 | 94.7 / 16.3 / 16.2 | 70.8 / 27.9 / 41.1 |
| AHFF | — | 131 / 29.9 / 33.1 | 318 / 35.2 / 52.7 | 136 / 30.7 / 28.5 | 94.4 / 32.4 / 30.9 |

| Warmed source | Publish µs | Prepare ns | Copied or created payload B | Allocated B per publication | Complete 512-point read with publication µs |
|---|---:|---:|---:|---:|---:|
| Tuned | 5.96 | 11.3 | 38,400 | 38,496 | 14.44 |
| Warm | 5.69 | 11.3 | 38,400 | 38,496 | 14.28 |
| AHFF | 1.03 | 11.9 | 108 | 592 | 16.58 |

Initial runs vary even for identical sampling code. Attribute no inherent sampling advantage to either solver. Prepared and batched reads reused caller storage. Warmed rediscovery added about 9 ns per grid point. An independently retained historical grid costs another 38,400 payload bytes. Publication copies only observations. AHFF publication includes constructing its source. This is one association with explicit replacement, without a global registry. [World expansion](evidence/ef.2d/world.csv) from a 64 m to 1,048,576 m root retained 1,920 cells, 146,560 hierarchy bytes, 569,344 total model bytes, 1,399 cycles over 500 steps, identical field hash and consumer checksum. No resident population scaling claim.

## Environmental outcomes and disposition

| Original | B / lower arrival s | Gross each way m³ | Net heat J | Net tracer |
|---|---|---:|---:|---:|
| Previous | 41.3 / 76.4 | 10.18204274 | 43,594.425 | 5.0916277 |
| Tuned | 41.3 / 76.4 | 10.18204292 | 43,594.422 | 5.0916265 |
| Warm | 41.3 / 76.4 | 10.18204297 | 43,594.419 | 5.0916259 |
| Cold | 41.3 / 76.4 | 10.18204345 | 43,594.420 | 5.0916260 |

[Quality](evidence/ef.2d/quality.csv) and [history](evidence/ef.2d/history.csv) include the closure at 70 s, lower arrival during isolation and reopening at 100 s. On the rapid reversal trace all methods reached B at 32.8 s, lower B at 46.7 s and reversed at 68.3 s. Warm upper flow ranged from −0.14883 to +0.09135 m³/s. Peak errors across cases were below 4.55e−7/s divergence, 7.92e−16/s residual disagreement, 1.05e−16 m³/s net, 3.50e−10 J and 5.51e−14 tracer ledger discrepancy. Mean or stratification error stayed below 2.42e−6 K, room or lower inventory below 3.49e−6 units and gross rate below 3.64e−8 m³/s. Local differences stayed below 6.89e−6 K, 1.98e−7 units, 2.11e−7 m/s and 5.85e−6 Pa/m. Maximum event discrepancy was one step. No scaling run established distant arrival.

**Next proposal only.** [EF.2E](EF.2D-Representations.md) should test whether a small feature model or sparse velocity controls can answer held-out workshop observations cheaply. Preserve network interest, NPCs, gameplay and independent spatial consumers. Share prepared observation semantics where useful. Leave simulation ownership and specialized numerical operators local.

Clean start ee76a4f. Principles 31c8326, plan 97bd8ed, calibration 4b4a8bd, timed code 042a3f1, supplemental checks da9d49f, reporting 0c4d4bf, evidence d6f915f. One Ryzen 7 7800X3D Windows host, .NET 11.0.1 workstation GC, serial, unpaced. Three rotated ordinary workers plus one disabled tiering/PGO confirmation. Separate diagnostics include timers and are excluded from performance gates. Release builds, ordinary 176/176 verification, EF.1 78,775 assertions, EF.2C archive and all EF.2D worker checks passed. No production changes.
