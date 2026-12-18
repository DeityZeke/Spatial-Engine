# Thermal revisit · Can cheaper rooms still circulate?

Future experiment only. [Independent baseline](Consolidation.2E-HeatRoom.md) · [Source-associated regions](THERMAL_REGION_RESEARCH.md) · [Transport networks](ENVIRONMENTAL_TRANSPORT_NETWORK.md) · [Fluid methods](ENVIRONMENTAL_FLUID_METHODS.md) · [Weather](ENVIRONMENTAL_WEATHER_RESEARCH.md) · [Smoke](ENVIRONMENTAL_SMOKE_RESEARCH.md)

The target is believable heat transport and circulation across many rooms with selective activity. Keep the higher-detail numerical simulation available independently. Neither its illustrative material properties nor its single spatial pitch establishes engineering accuracy.

## What a candidate must preserve

Use the registered 2E probes and a separate thermal ledger. Compare upward speed over the heater, signed ceiling outflow and its arrival, cooler wall descent, low return flow, local and mean air temperatures, stratification, wall heating, exterior loss, cooling and the decay of velocity after switch-off. Compare discharge and reversal after opening changes, and whether smoke follows the resulting circulation. Record peak and sustained signals and missing or reversed branches. A close mean with no return loop fails the circulation test. Specify tolerances for arrival, sign, amplitude, useful visual fidelity, energy, mass, stability and step cost before a trial. Supply gameplay assessment and independent numerical error separately.

## Candidate family

Use the prefix TR to avoid collisions with earlier transport and region experiments. These are alternatives for a bounded later comparison.

| ID | Service | First reason to reject |
|---|---|---|
| TR0 | HeatRoom numerical control including wall storage | Fails its own step, residual, closure or event gates. Extend only with a validated control for new geometry |
| TR1 | Existing conduction and adaptive heat | Cannot alone qualify for circulation. Validate energy, extrema, local response and maintenance separately |
| TR2 | Analytical buoyancy and prescribed loop | Wrong sign, implausible transit, blocked return or dependence on a known empty box |
| TR3 | Coarser airflow with finer independent heat | Overmixed receiving cells, incompatible fluxes or excessive transfer expansion |
| TR4 | Connected volumes or face network | Loss of independent paths, false connections or incorrect signed loop |
| TR5 | Cached or lower-frequency correction | Excess residual, stale pressure after an edit or excessive worst update |
| TR6 | Detailed active interfaces with coupled homogeneous reservoirs | Condensation loses energy, local arrival or wake-up fidelity |
| TR7 | Geometry-limited gameplay circulation rules | Excess manual tuning across held-out layouts or worse complete cost than a simple numerical control |

For TR2/TR7 use local excess over surrounding air, source power, existing flow, distance, clearance, ceiling height, obstructions and openings to estimate an updraft. Try bounded lateral redirection at the ceiling, cooler descent and a permitted return path. Require a complete path through available space. Test a small connected transport network against the same reference. A shelf, second plume or aperture may invalidate simple rules.

For TR3/TR4 allow coarse interiors and finer columns, ceiling layers, doorway jets and thin boundary regions. A single air volume can overlap many heat records. Transfer signed amounts once through shared compatible interfaces, checking overlap sums and both ledgers. Refine receiving support before concentrated input arrives. Expand transfers only at the fidelity needed by the receiving consumer.

For TR5 compare the existing warm start with reuse of corrected velocities, slower updates, reduced grids, bounded local projection, coarse pressure networks, adaptive tolerances, demand-specific projection and an analytical control. Charge initialization, validation, boundary repair and missed deadlines. Check null spaces, disconnected components, compatible inflow and divergence after every edit. A velocity-only display and a conservative carrier have different requirements.

## State and time

Register heaters independently. Compare source lists, source-free region membership and connected activity components. Permit irregular support, overlapping influences, merging and splitting without duplicating shared energy. Removing a source stops future input. Previously deposited heat remains in Thermal until accounted exchange or export. Avoid per-source historical fields unless an operation requires attribution. Test local removal, equilibrium, dissipation and retirement.

For TR6 fit the late cooldown with coupled air and lining temperatures, capacities, film exchange, exterior reservoir and active power. Integrate analytically or advance between events under declared constant coefficients. Check energy upon reducing and expanding. Exact integration of that reduced model is an approximation to a spatial field. Equal temperature permits ongoing flux, motion or external cooling. Prove zero work separately. Reopen detail for incoming concentrated transfer, new geometry, sources or boundary changes. Charge catch-up on late observation. Measure how much of the multi-hour tail can avoid cell-level stepping.

At interval k, Thermal accounts source energy and publishes a versioned temperature. Air takes that publication, advances its own circulation and publishes a compatible velocity or signed carrier. Thermal can use the completed carrier for its next transport interval. Smoke samples available completed observations under declared maximum ages. Validate support, geometry revision and time together. Never introduce a circular same-step dependency. Compare intrinsic smoke rise with a reduced contribution when air already transports buoyancy. Verify standalone operation and distinguish absent, unavailable and known zero.

## Progression for a future authorization

1. Reproduce the independent room, central and corner heaters, heater removal, low and high ceilings. Compare local and global traces through cooldown.
2. Add two competing heaters, a shelf, moving heat, a cold exterior, an open window, doorway, chimney and connected rooms. Establish new independent geometry references first.
3. Add smoke above a heater and a cross-draft against the plume. Use the same visualization and separate field-level conservation.
4. Hold one heater active in a growing inactive building. Sweep physical resolution, active support, edit frequency, observation age and historical readers separately. Report initialization, memory, allocations, CPU, latency distributions and complete elapsed cost including reactivation.

No trial, solver change or production selection is authorized here.
