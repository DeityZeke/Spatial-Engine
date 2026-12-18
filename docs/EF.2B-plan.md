# EF.2B · Independent convergence and adaptive synchronization

EF.2A accepted. Clean main fa304b73f885f3cc0905bece90f8f1d3196cf1bd. Freeze before implementation under the [experiment method](../SpatialLab-Experiment-Method.md). The [EF.2A edit probe](EF.2A.md) used the reference iteration schedule. Test whether an independently converging grouped solve needs an exact fallback, whether edits predict that need and what the total work costs. A goal of fewer coordination events is separate from lower local execution time. Isolated scalar experiment. No independent clocks, pressure solver replacement, general scheduler or runtime migration.

## Fixed policies

Keep the 0.25 m / 0.1 s EF.1 stencil, 1.65 relaxation, same material transfers and exact clocks. Reuse original zone and door code. Solve until maximum correction including offset is below 2e−8 over the last complete group, cap 400 full sweeps. Always initialize current pressure neighbors before solving, clear blocked normals immediately and exchange material every step. No stale pressure across steps, reference iteration counts or external forecasts. Compare

* Exact after each color, mean shift per sweep. Verify against frozen EF.1.
* Reduced after each two complete sweeps with a single shift (EF.2A Q2). No exchange when closed. Fully disconnected steps test convergence every sweep in every mode.
* Structural uses exact for any geometry edit step with at least one active connection.
* Recovery also keeps exact for the next four steps (0.4 s), restarting on another edit. Shorter than most thermal events and spans several rapid toggles.
* Residual starts reduced. After each fresh grouped exchange and shift, measure the peak discrete continuity residual just inside both sides of open faces. Above .01/s use exact coordination for the rest of that step. This corresponds to a .1% local volume discrepancy in one step and is an early trigger, never the final quality threshold. Charge checks and fallback. No edit flag in this policy.

Keep all thresholds even on failure. The global timestep remains fixed. Convergence decisions are shared by the tested solve. No claim of separate room clocks.

## Inputs

Times in seconds at the beginning of the affected step. Unless specified use EF.1 heater supports, one tracer unit/s over the source end and no external losses. Include all five policies.

1. Historical two-room 180 s EF.1 replay. Reproduce the previous aggregate exact and Q2 work as an external check after execution.
2. Unseen 135 s pair. Initially closed. Full at 23.7, half 24.1, closed 24.4, half 24.6, full 25.1, half 48.3, full 52.7, closed 85.2, full 86.1. Heat A 1,200 W from 2.3 to 38.6, then B 1,800 W to 104.2. Tracer in A 11.7–21.7. Look for reversal and continued circulation.
3. Always open 75 s pair. A at 1,200 W from 3–48, tracer 10–20. Compare a matched undisturbed replay with +.30 and −.30 m/s tentative normal-velocity impulses at 31.7 and 44.3 on the internal face sheet one cell before the door over its lower half. These drive a divergence dipole with zero volume source and no boundary edit. This is a pressure projection test, not imposed doorway flux.
4. Four rooms, 100 s chain. Three widths in half-metre units. Start 000, then 212 at 16.3, 101 at 33.6, 020 at 34.1, 222 at 35.4, 201 at 61.2, 122 at 64.7. Heat the first room from 1.5 to 68 s at 1,200 W and inject tracer there 7–17 s. Test simultaneous edits, split and rejoin. Keep common global iteration and reset the pressure offset prefix across closed edges.

## Decisions and evidence

Require EF.1 hard limits, including every-step divergence ≤1e−5/s, net opening rate ≤1e−6 m³/s, nonnegative inventories (−1e−10), finite states, stable weights, closed isolation and room and total ledger errors ≤1e−8 × max(1,input). Compare whole trajectories with exact. Numerical acceptance requires maximum mean/stratification error ≤1e−4 K, room and lower-room mass error ≤1e−4, gross rate error ≤1e−5 m³/s and arrivals/reversal within .1 s. Use .1 units for tracer arrival and .001 m³/s for signed upper branch reversal. Preserve pointwise and cumulative differences independently. Distinguish residual trigger from divergence and compare pressure by gradients.

For architectural interest seek ≥25% fewer two-way pressure refreshes within 25% added median elapsed at accepted quality. Local speed claim requires ≥5% lower elapsed in all three default workers and confirmation with tiering/PGO disabled. Prefer simplicity on ties. Compare trigger costs, edits, recovery and ordinary steps, convergence tests, pressure cell visits, halo traffic, offset shifts, allocations, setup and tails. Three fresh Release workers with rotated order plus one pinned confirmation. No concurrent workload or pacing. Separate audits and plots from timers. No sweep over thresholds or recovery duration. Allow two corrections for implementation errors. Preserve failures. Record subsequent pressure and connected-component research without starting it.
