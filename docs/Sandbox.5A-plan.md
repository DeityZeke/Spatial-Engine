# Sandbox.5A experimental plan

Frozen on 2026-12-16 at 924ea96 before implementation or candidate measurement. G2 is accepted as directional feasibility only. A1 remains the normalized experimental authority. E16 and E3 are different behaviors. D2 and D4 are economical and higher fidelity blends with local errors. Independent heading calculations remain controls. The traversal web remains diagnostic with conditional runtime applications.

## Model and ownership

Scalar single writer, dense doubles, existing signed occupancy, thermal materials, sources and immutable publications. Principal grid 64 × 32 × 64 one-metre cells. Cubes of side h m have volume h³ m³. Stored joules E = C(T − 20 °C), C = volumetric heat capacity × volume. Fixed air density and capacity, no mass state, compression, buoyancy or feedback. Synthetic air 1 kg/m³ × 1000 J/kg/K and solid 4000 J/m³/K, k = 100 and 50 W/m/K respectively unless insulating or isolating advection with zero k. Separate representative sensitivity uses 1.1614 × 1007 and 2016000 J/m³/K with k = 0.0263 and 1.95. No calibration claim.

Publish edits, bind the resulting map with 3B import/export, acquire a compatible normalized response, then apply source commands before advancement. Freeze geometry, direction, strength, boundary and source state over the interval. Reject missing coverage, mixed coarse material, unresolved or mismatched wind and stale prepared faces. Retain old observations and test across closing edits and multiple substeps. F0 reads unit wind and reconstructs each interval. F1 retains thermal-owned coefficients and outgoing bound keyed by actual map and response including direction, recovery, resolution and reconstruction. Scale with nonnegative speed only. No changes to wind or occupancy.

## One signed transfer

* T0 uses the existing conduction and heater path. Zero wind takes the identical path.
* T1 prescribes balanced flow along unobstructed full rows, periodic or with prescribed exterior inflow and donor outflow. Include reverse and a closed four-cell circulation. No flow into blocked rows.
* T2 uses raw unit A1 cell centers. For each positive-axis internal air pair use h² times their mean normal velocity. External faces on the travel axis use adjacent outward velocity, with both horizontal axes available for oblique stress. Other boundaries closed. A workshop aperture is internal. Occupied faces never participate, irrespective of conductance. A synthetic insulating conductive partition alone does not define occupancy.
* Only if T2 fails constant preservation, T3 tries one bounded diagnostic least-squares projection on the same air faces including zero velocities. With outward incidence B, exterior potential zero, solve BBᵀp = Bq from zero by conjugate gradients, then q′ = q − Bᵀp. Closed components have compatible RHS and arbitrary potential constant. Stop at max residual ≤ 1e−12 or 800 iterations and independently report the actual residual. Cap at the original sandbox volume. This changes velocities, potentially including reservoir exchange and direction. Test for artificial circulation and loss of local fidelity. No production pressure solver, global heat repair or clipping.

Positive q points from a to b, negative reverses donor. Each equal step first runs 3B conduction and registered powers then advects from frozen post-source energies into scratch. Debit and credit identical signed q dt c_air (Tdonor − R), exterior inflow uses specified T. R = 20 °C normally. Repeat using −273.15 °C with the same physical initial state and offset storage, including corresponding reservoir ledger. Dependence on R diagnoses missing volume. Track both signs of boundary volume and energy, conductive and advective exchange separately. Cell imbalance Bq divided by volume gives divergence. Record signed extrema, RMS, integrated absolute imbalance, boundary net and spatial breakdown including obstacles, apertures, downstream and speed ceiling. Never infer balance from the heat ledger.

Use min(3B stable interval, 0.8 h³ / maximum summed outgoing volume rate) including exterior outflow. Zero rate imposes no advective bound. Round substeps up with final check. No lost time. Refuse >4096 steps per call. For a 3C isolated 4 m to 1 m seam sum all 16 subfaces once with shared step and both donor directions, verify actual split and merge separately.

## Hand calculations

Synthetic c = 1000, h = 1 unless stated, R = 20.

1. At 30 and 20 °C with 0.2 m³/s from first to second for 0.5 s, move 1000 J. Results 29 and 21 °C.
2. At 50 °C, 0.4 m³ in and out each carries 12000 J. ΔT = 0.
3. At 50 °C, 0.4 in and 0.2 out adds 6000 J or 6 K artificially. With absolute zero this becomes 64.63 K.
4. Insulated occupied neighbor at 0 °C, air at 30 °C. Open area and G both zero, both transfers 0 J.
5. Reservoir 40 °C, cell 25 °C, through volume 0.1 m³. Import 2000 J, export 500 J, final 26.5 °C.
6. At Courant 0.5 a channel [40,20,20] with ambient inlet becomes [30,30,20] then [25,30,25]. Excess remains 20000 J.
7. Outflow rates 1, 2 and 1 m³/s give positivity limit 0.25 s, used bound 0.2 s.
8. At 30 °C a 4 m cube sends 0.25 m/s across 16 one-metre subfaces for 1 s into 20 °C air. Each gets 2500 J. Coarse loses 40000 J or 0.625 K. Fine bound 3.2 s, coarse 12.8 s.

## Decisions and workloads

Hard gates for qualification at tested conditions
* Zero solid or sealed advective leaks, nonfinite state, stale use, post-removal heat input, history changes or skipped time. Bitwise T0 at zero. Pair cancellation and correct donors, multidimensional CFL, finite positive capacity. Independent temperature × capacity and excess ledger errors ≤ max(1e−7 J, 1e−9 × sum of absolute initial, source, replacement and boundary energy contributions on the respective scale). Compare transported pulse separately without background. Balanced pure transport must stay within initial and inflow extrema ±1e−6 K including offset tests. Uniform drift and reference sensitivity ≤1e−6 K over 60 s. Apply gates individually and keep negative results.
* T1 before environmental tests. Smooth periodic translation at matched Courant 0.5 across 4, 2 and 1 m must reduce L1 and RMS on refinement, centroid error <1 m. Measure peak loss, spread, sharp front thickness, overshoot, inflow distance and energy, reversal and repeated circulation. Check seam local error as well as ledger. Exercise homogeneous coarse grids and reject mixed cells.
* Uniform 20, 50 and −10 °C with matched inflow, k = 0, no heaters, empty, block, wall, open and closed door, posts, sealed room, original and forest. Observe first step, 1, 10, 60 and 120 s at 0.25 m/s, plus changed speed and reversal control. Include E3 comparison, offset, raw vs interpolated D2/D4 22.5°, 45°, 67.5° doorway and sealed diagnostics. Stress 0, 0.25, 1, 5, 10, 20, 40 m/s including 4× local ceiling. Record failures even if total energy balances.
* Original workshop with fixed 20 °C exterior, warm interior and positive heater. Closed calm, closed wind, open, reverse, remove heater, close, partial. Expect positive deposited energy, zero closed door advection, nonzero open exchange and changed sign or magnitude on reversal, retained heat after removal. Measure temperatures, fluxes, plume and centroid. Other windows remain, use separate sealed fixture. No tuning.
* Release, three independent canonical workers, duplicate matched controls, rotate and reverse order, warm each path and repeat windows. Primary claim F1 vs F0 T2 whole advancement at 1 and 5 m/s on workshop. Require same sign all three, each above max(10%, twice worst matched duplicate relative gap), flag early/late shifts >15% and withhold claims on unstable rounds. Include T0, T1, T3 as applicable, homogeneous scaling, thin wall and seam diagnostics. Three separate integrated replays include heater, calm, moderate, strong, strength variation, reversal and edits. Report CPU, elapsed, allocations, large arrays, collections and pauses, per-step, per-second and 60 Hz amortization. Separate instrumented components, cold setup, steady and end-to-end. No assumed runtime target.
* Sequential caps per process 15 minutes, 3 GiB working set, 200000 numerical steps, 512 MiB saved diagnostics. Check between bounded cases, preserve partial rows on limit, no rerolls. Up to six analytical, three stability/divergence, two live memory and two rendered workers in addition to timing and replay above. Build, regressions, headless checks and evidence regeneration separate. No vectorization, scheduling, smoke or next checkpoint.
