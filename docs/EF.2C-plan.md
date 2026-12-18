# EF.2C · Interior pressure work and resolution

18 December 2026 · EF.2B accepted at 8e5f54a0276faa8807cae530ca14fe7c7cd4e258. Close synchronization frequency for local execution. Freeze before implementation under the [method](../SpatialLab-Experiment-Method.md). Isolated scalar CPU experiment. No production change, adaptive skipping, multigrid or independent clocks.

## Controls and questions

Use the EF.1 continuous two-room block with its existing sealed interface offset, exact neighbor access, transport, material ledgers and stability guards. Retain unchanged EF.1 as a separate trajectory check and compare the original to EF.2B Exact. Use identical inputs for each independent solve. Can we lower complete cost at equivalent quality? Does previous pressure help through discontinuities? Does the ranking change with resolution?

* Previous uses the existing red-black SOR, factor 1.65 and previous pressure. Zero clears pressure before every solve. Both use the original Block relaxation.
* Fast retains SOR order and arithmetic with a specialized loop and cheaper max tracking. Require matching signatures and sweep counts. Charge additional tables and their maintenance. Check4 uses Fast but tracks correction only every fourth sweep, retaining every offset update. Compare against Fast.
* Tuned uses Fast and fixed trial relaxation factors 1.45, 1.72 and 1.86 in order of increasing resolution. No parameter search or optimality claim.
* PCG uses Jacobi preconditioning on the same face graph, previous pressure and a common solve. Check compatible RHS separately in disconnected regions, remove null modes, guard breakdown and target peak residual ≤5e−8/s before enforcing the final zero-net pressure offset. Verify corrected divergence independently for all solvers. Count reductions, vectors and operator work.

SOR tests maximum unrelaxed update and mean correction <2e−8 × h/0.25. Allow 1,200 iterations per solve. Preserve failures. Defer extrapolation, selective reset and coarse initialization until simpler comparisons justify them.

## Fixed traces

Each room 3 × 2.5 × 2 m. Run the original 180 s EF.1 replay and EF.2B 75 s impulse pair of disturbances at 0.25 m and 0.1 s. Use the same 12 s physical scaling trace at 0.5, 0.25 and 0.125 m (240, 1,920 and 15,360 total cells), dt 0.1, 0.1 and 0.05 s respectively. Heat A at 1,200 W from 0.5 to 9 s, tracer 1 unit/s from 1 to 5 s. Closed initially, open full at 3, half at 6, closed at 7 and full at 8 s. Keep the 1 m² floor footprint, bottom-cell source, 2 m door height and EF.1 widths. Source layer thickness and numerical diffusion vary with grid. Compare methods within a grid. This is a cost scaling test, not spatial convergence of the physics.

## Evidence and stopping

Require every step to pass EF.2B divergence ≤1e−5/s, net ≤1e−6 m³/s, finite states, closed isolation, stability, non-negativity and room and global ledger limits of 1e−8 × max(1,input). Compare mean and stratification (1e−4 K), room and lower inventory (1e−4), gross rates (1e−5 m³/s), arrivals and first upper reversal (one timestep) to Previous at the same resolution. Record velocity, pressure gradient and local differences separately. Check residual against actual divergence. Report failures even with timing gains.

Three rotated fresh Release processes and one tiering/PGO disabled confirmation. Warm disposable instances. Time full replay including edits, source, transport and pressure, with nested pressure time from RHS through face correction. Report setup, recurring allocations, CPU, tails, per-iteration and cell costs, cost per simulated second and work. Separate diagnostics for pressure attribution, residual distribution, reductions per iteration and microsecond, and a time graph of iteration counts including edits. Require ≥5% less complete elapsed than Previous in each default worker and pinned confirmation for a per-case win. No generalized winner without passing all cases. Keep within 64 MiB live model storage per case, 5 minutes per worker and two bounded implementation corrections. No threshold sweep or expansion into EF.2D.
