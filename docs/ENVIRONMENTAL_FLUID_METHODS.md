# Environmental fluid methods

**Subsequent evidence.** [HeatRoom](Consolidation.2E-HeatRoom.md) demonstrates buoyant feedback and pressure correction on a fixed closed grid. The [thermal revisit](THERMAL_REVISIT.md) proposes simpler controls and open-room tests. The original catalog below retains its historical scope.

**Future research proposal · 16 December 2026.** The original catalog was frozen at Sandbox.5A. The only measured transport and correction results cited here belong to the [thermal report](Sandbox.5A.md). See also the [5B channel](Sandbox.5B.md), [5C thermal refinement](Sandbox.5C.md) and [transport proposal](ENVIRONMENTAL_TRANSPORT_NETWORK.md). The remaining entries are hypotheses and possible controls. No common fluid runtime, production solver or optimization is selected.

## Choose the method by the consumer

| Consumer | Possible authoritative state | Scope and handoff |
|---|---|---|
| Regional environment | Weather inputs, background velocity, heat and constituent amounts owned by their respective fields | Coarse, slower updates. Supply boundary conditions and record return flux where coupling is two-way. |
| Workshop or building interior | Local air flux, thermal energy and independently owned suspended mass | Resolve walls and openings. Integrate exchanges over each common publication interval. |
| Fire or turbulent plume | Fuel, released heat, products and optional local velocity | Refine only near active sources and affected paths. Track outward flux before retiring detail. |
| River, waterfall or spray | Water volume, optional momentum and explicitly tracked droplets | A surface model can feed a bounded 3D patch. Account for water once when it leaves either representation. |
| Presentation | No authoritative budget by default | Render streaks, mist, embers or spray from observations. Never infer mass, energy or conservation from apparent continuity. |

A global wind field can drive a local solver without sharing its numerical method, resolution, extent or cadence. One-way coupling treats the exterior as an explicit reservoir. Two-way coupling requires agreement on ownership of overlap, signed units, clocks, coverage and integrated interface transfers. Use one owner for each transfer. Sum fine subfaces and time intervals before applying the opposite coarse entry. Retain earlier observations through edits. Distinguish unavailable data from empty air. Test displacement on solid insertion separately for each consumer.

[3A](Sandbox.3A.md) supplies energy and source semantics, [3B](Sandbox.3B.md) material reconciliation, [3C](Sandbox.3C.md) refinement and [5A](Sandbox.5A.md#projection-and-strength-reuse-clarification) bounded air transport. The [wind proposal](ADAPTIVE_DOWNSTREAM_WIND.md) supplies experimental responses. A [persistent traversal graph](PERSISTENT_WIND_PROPAGATION_GRAPH.md) may describe dependencies, but reachability does not establish mass balance. The [weather proposal](ENVIRONMENTAL_WEATHER_RESEARCH.md) retains an independent spatially varying control. See the [handoff](../PROJECT_MEMORY/HANDOFF.md), [roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md#immediate-sequence) and [dispositions](../PROJECT_MEMORY/EXPERIMENT_DISPOSITIONS.md).

## Directional composition hypothesis

For a common oriented face set and incidence matrix B, let each directional field qᵢ satisfy Bqᵢ = 0 including its boundary faces. Then B(Σ wᵢqᵢ) = Σ wᵢBqᵢ = 0 for spatially constant weights. This statement applies at one instant. Weights can change between instants. Identical fixed nonzero boundary rates generally require weights summing to one, or separation of a common imposed flux and homogeneous corrections. Also check sign constraints, allowed directions of exchange and any changed set of open boundaries. A linear combination satisfying the algebra may violate those conditions.

Require the same geometry publication, volumes, normals, open areas, orientation, boundary policy and compatible face coverage. Differently oriented solves may open different reservoir faces. Mapping them onto one array alone does not resolve the boundary mismatch. Local speed clamps, spatially varying weights, local normalization and independent per-cell interpolation can all reintroduce divergence. Even a balanced result can erase an opening jet, exceed a speed limit or cancel opposing routes.

**Deferred test.** Compare two compatible balanced fields on an empty box, then a single aperture and sealed twin. Hold global weights constant in space, then introduce a spatial ramp and a local clamp separately. Recheck divergence, boundary flux, extrema, uniform heat, pulse centroid, reference invariance and timestep cost against independent directional calculations. G2 blended velocity and 5A strength reuse did not test this hypothesis.

## How to read the candidates

Each entry gives the consumer and assumptions, stored state and owner, conservation and stability requirements, expected work and memory, smallest fixture, simpler control, failure condition and disposition. Costs are planning estimates per step unless stated otherwise. N cells, F open faces, A active cells, H halo cells, P particles, K mean neighbors and I iterations refer to the region being solved. Count substeps, remapping, storage overhead, history and publication separately. Start with deterministic scalar CPU references where practical. Defer SIMD, GPU and parallel work until matched-accuracy end-to-end measurements identify a bottleneck.

## Transport and velocity

### 1. Conservative finite-volume transport

- **Use and state.** Thermal energy or constituent mass in fixed volumes. Each field owns cell totals and consumes one signed rate per open face.
- **Checks and cost.** Equal and opposite internal transfers conserve the extensive scalar. Match reservoir, source and replacement terms. For explicit upwind limit the sum of outgoing volume fractions and obey the separate conductive bound. O(N + F) work, two scalar arrays and O(F) coefficients.
- **Trial.** Compare a hot pulse in an open channel with analytical translation and T0 at zero wind. Reject leakage, constant drift, ledger error, lost time or unacceptable spreading. **T1 is a bounded reference.** Smoke and arbitrary refinement remain deferred.

### 2. Semi-Lagrangian advection

- **Use and state.** Cosmetic smoke or a visual wind overlay. Trace each destination backward through a frozen velocity observation and interpolate the old scalar. Store two grids and interpolation coverage in the consumer.
- **Checks and cost.** Ordinary point sampling has no mass guarantee. Test constant preservation and departure paths against solids. Long steps still lose accuracy and may leave available coverage. O(N) work for fixed trace stages and stencil, O(N) memory plus path queries.
- **Trial.** Translate a square pulse past a wall against first-order upwind. Fail on wall tunneling, unreported mass drift or excessive fading. **Presentation candidate only.** [Bridson and Müller-Fischer course materials](https://www.cs.ubc.ca/~rbridson/fluidsimulation/)

### 3. Conservative semi-Lagrangian remapping

- **Use and state.** Longer-range heat or smoke transport if cell totals must survive larger displacements. The field integrates donor overlaps with traced volumes, including cutoffs at physical boundaries.
- **Checks and cost.** Account for every donor volume and transported integral once. Require consistent trajectory geometry, positivity and complete donor coverage. Work grows with overlap count and clipping complexity. Store two O(N) arrays and streamed or retained overlap records.
- **Trial.** Start with a periodic 1D pulse spanning many cells per step against substepped upwind. Reject gaps, double counts, negative mass or higher complete cost at matched error. **Deferred.** The [CIP–CSL study](https://journals.ametsoc.org/view/journals/mwre/129/2/1520-0493_2001_129_0332_aecsls_2.0.co_2.xml) is a one-dimensional starting point.

### 4. MacCormack and back and forth error compensation and correction (BFECC)

- **Use and state.** Reduce blur in local visual plumes. Compare MacCormack correction at the destination after forward and backward passes with BFECC correction of the initial field before another forward pass. Keep intermediate scalar grids private to the consumer.
- **Checks and cost.** Neither interpolation variant guarantees integrated mass. Limit against valid donors, fall back at invalid paths and measure limiter losses. Roughly two or three transport passes plus extrema checks, O(N) scratch grids.
- **Trial.** Advect a sharp patch around a loop against ordinary semi-Lagrangian sampling. Reject ringing, negative concentrations, seal violations or no useful detail gain. **Deferred appearance study.** [Selle et al. on MacCormack and BFECC](https://physbam.stanford.edu/papers/stanford2006-09.pdf)

### 5. Staggered face-centered velocity grids

- **Use and state.** Interior ventilation. Store normal velocities on shared faces, scalar quantities and potential at centers, open areas from occupancy. Compare a local velocity owner with deriving faces from A1 centers.
- **Checks and cost.** A shared normal removes duplicate flux definitions. Incompressibility still requires balance and a compatible divergence and gradient. Use face rates for CFL. O(F + N) traversal and storage, including masks and boundary state.
- **Trial.** Compare an aligned duct and a one-cell doorway with T2 averaging at equal inlet flow. Fail on incompatible signs, wall penetration, alternating pressure artifacts or constant drift. **Deferred velocity representation.** T3 used shared rates without evolving a staggered momentum field.

### 6. Pressure or potential projection

- **Use and state.** Fixed-density local airflow. A consumer derives corrected faces from tentative flux, air connectivity, area and volume weights, boundary data and a cell potential. The 5A potential has no calibrated pressure units.
- **Checks and cost.** Enforce volume balance per connected region. Keep prescribed faces fixed, distinguish adjustable outlets, check compatibility and handle constant null modes. Test residual independently and recalculate outgoing CFL. No automatic kinetic-energy or momentum guarantee. Matrix-free work O(I(N + F)), O(N) vectors plus faces.
- **Trial.** Compare one aperture and a disconnected sealed chamber with T2 and prescribed balanced flow. Reject incompatible input, cap exhaustion without convergence, changed fixed flux, implausible jets or unacceptable latency. **T3 diagnostic only.** See the [measured boundary change](Sandbox.5A.md#compatibility-and-boundaries).

### 7. Jacobi pressure iteration

- **Use and state.** Simple local baseline for the same constrained air problem. Read old potentials and write new neighbor-weighted values, with component gauges and consistent exterior rows.
- **Checks and cost.** Target the same volume residual as projection. Control relaxation, isolated cells and null modes. Test low-frequency error after a fixed work cap. O(I(N + F)) work, two potential grids, right-hand side and diagonal weights.
- **Trial.** Compare a long duct with a single relaxation sweep, then T3 at equal residual. Fail if convergence stalls, a sealed component drifts or iteration cost dominates. **Deferred solver comparison.**

### 8. Multigrid pressure correction

- **Use and state.** Larger connected interiors where long-range error is costly. A solver owns coarse operators, restriction, prolongation, residuals and smoothing buffers independently of the occupancy hierarchy.
- **Checks and cost.** Preserve component boundaries, compatibility and flux constraints across levels. Test smoothing stability and an independently recomputed fine residual. A geometric cycle can approach O(N + F) work and O(N) storage with bounded stencils and shrinking levels. Include setup, edits and cycle count.
- **Trial.** Compare Jacobi on a long tunnel adjoining a sealed room. Reject coarse connections through walls, slow convergence after edits or setup exceeding saved work. **Deferred pending a measured projection need.**

## Forces, locality and coupling

### 9. Buoyancy

- **Use and state.** Rising hot air or smoke in an interior. First test a small-density-variation approximation with a declared reference temperature. A local velocity consumer reads immutable heat and concentration and applies a vertical force before projection.
- **Checks and cost.** Do not consume thermal energy merely by sampling it. Record forcing work and distinguish external forcing from an energy-conserving coupled model. Limit acceleration, displacement and post-force CFL. O(N + F) work plus projection, O(N) temporary force or density values if stored.
- **Trial.** A warm blob in a still column against zero forcing and prescribed upward drift. Reject ambient self-motion, unstable rise, reversed force or seal leakage. **Deferred feedback experiment.** Large density changes require separate validation.

### 10. Vorticity confinement

- **Use and state.** Recover visible rolling detail in an under-resolved plume. A visual velocity copy can derive curl and a force from neighboring velocities without changing authoritative advection.
- **Checks and cost.** This injects kinetic energy. Measure it, preserve scalar budgets separately, bound acceleration and recheck divergence if the force reaches a transport field. O(N) stencil work, curl and gradient scratch or recomputation plus any projection.
- **Trial.** Compare a translating vortex with confinement disabled and a finer reference. Reject self-excitation at rest, grid-dependent growth, wall artifacts or no matched-cost visual benefit. **Deferred cosmetic candidate.** [Visual Simulation of Smoke](https://graphics.stanford.edu/papers/smoke/)

### 11. Sparse active regions

- **Use and state.** Local pollution, residual heat or evolving smoke against a known background. Keep active blocks, dirty faces and halos within the field owner. Inactive regions need a justified background evolution rule.
- **Checks and cost.** Record mass and energy entering sleeping neighbors and carried on retirement. Wake before the transport stencil reaches a block. Pressure influence can be nonlocal. O(A + H) local work and buffers plus block metadata, activation and any global solve.
- **Trial.** Send a pulse across an inactive tile into a distant receiver against the dense scalar control. Fail on lost tails, late wake-up, unbounded retained blocks or no saving at equal accuracy. **Deferred until sparsity is measured.**

### 12. Moving localized high-resolution regions

- **Use and state.** Follow a mobile fire, waterfall impact or turbulent plume. A consumer owns a fine patch, parent mapping, overlap, ghost cells and a history of coverage changes.
- **Checks and cost.** Conservatively remap mass, heat and relevant momentum when entering or leaving detail. Avoid counting both resolutions. Bound patch movement relative to halo and update fine CFL. O(A + H) work per local step plus cells remapped, storage for active and transitioning patches.
- **Trial.** Move a patch repeatedly across a stationary pulse and thin wall. Compare a fixed patch and small all-fine control. Reject drift, material disappearance, popping or relocation spikes. **Deferred beyond the fixed 3C seam.**

### 13. Coarse global and detailed local coupling

- **Use and state.** Regional weather feeding a building or plume. Keep separate global and local solvers. Exchange time-stamped boundary states and integrated interface records across a declared overlap.
- **Checks and cost.** One-way coupling books external supply. Two-way coupling reconciles signed volume, energy, constituent mass and any shared momentum. Limit stale inputs, interface reflections and both solvers’ stable steps. Work is each solver’s steps plus interface visits. Memory adds boundary history and pending flux totals.
- **Trial.** Pass a pulse into and back out of a refined room. Compare a single grid and prescribed one-way boundary. Reject duplicate supply, phase lag beyond tolerance, reflections or unstable feedback. **Deferred.** Solver and cadence choices may differ by region.

## Kinetic airflow alternatives

Both lattice candidates start with weakly compressible, low-Mach, isothermal air and an explicit mapping from lattice units to metres and seconds. Compare at matched viscosity and geometry. Heat or smoke would need independent transport. [Bauer and Rüde on stencil and equilibrium errors](https://arxiv.org/abs/1803.04937) motivates separating these choices.

### 14. D3Q19 lattice Boltzmann

- **Use and state.** Bounded obstacle wakes. A separate local owner streams and collides 19 populations per lattice site. Occupancy supplies wall links. Publish macroscopic velocities and audit their derived face flux.
- **Checks and cost.** Require mass and momentum conservation in unforced collisions with explicit wall and boundary impulses. Check Mach number, relaxation, density variation and positivity. O(19N) work per lattice step. Two double buffers cost 304 bytes/site before masks or derived fields.
- **Trial.** A straight channel and rotated copy against prescribed flow and the analytical laminar profile. Reject density drift, wall slip, anisotropy or excessive lattice steps. **Deferred local alternative.**

### 15. D3Q27 lattice Boltzmann

- **Use and state.** Test whether additional corner directions improve oblique flow. Use the same local interface with 27 populations and explicit diagonal link treatment.
- **Checks and cost.** Match D3Q19 collision invariants, boundary exchange, viscosity and stability checks. O(27N) work and 432 bytes/site for two double buffers plus auxiliary data.
- **Trial.** Compare D3Q19 on an oblique duct and blocked corner at matched physical duration. Reject diagonal leakage, unstable density or no useful accuracy gain for extra traffic. **Deferred until a stencil limitation is isolated.**

## Water and particles

### 16. Shallow-water equations

- **Use and state.** Flooding or long waves where depth averaging and hydrostatic pressure are adequate. A water owner holds bed elevation, depth and two horizontal discharges per column, with face fluxes.
- **Checks and cost.** Conserve water volume and account for horizontal momentum, slope, friction and boundary forcing. Enforce nonnegative depth, lake-at-rest balance and a wave CFL using flow speed plus √(g depth). O(N + F) work and O(N) state on a 2D grid.
- **Trial.** Still water over a bed step, then a dam break against a simple leveler and [shallow-water Riemann controls](https://www.clawpack.org/riemann_book/html/Shallow_water_approximate.html). Reject spurious currents, dry-cell instability, lost water or overturning flows beyond model assumptions. **Deferred hydraulic option.**

### 17. Heightfield surface water

- **Use and state.** Puddles and drainage where one free surface per column is sufficient and inertia is secondary. Store bed and water volume per column. Query obstacles and explicitly exclude stacked passages.
- **Checks and cost.** Debit each downhill transfer once and limit total outflow to available volume. Momentum and wave accuracy are outside this simpler rule. O(N + F) local work with two depth buffers and optional face proposals.
- **Trial.** Two basins joined by a sill against an analytical equilibrium fill level and static water plane. Reject uphill flow, negative depth, volume drift or inability to represent required caves. **Deferred simpler surface control.**

### 18. Fluid-implicit particle (FLIP) method

- **Use and state.** Local waterfall impact or splashing liquid. A fluid owner transfers particle momentum to a grid, solves forces and pressure, then transfers velocity increments back. Keep particle identity and grid coverage separate from render sprites.
- **Checks and cost.** Track particle mass, reseeding, momentum, energy noise and free-surface volume independently. Limit particle travel and pressure residual. O(P) fixed-stencil transfers plus grid solve. Store particle positions, velocities, weights and old/new grid velocities.
- **Trial.** A falling water slug in a closed tank against simpler particle-in-cell velocity replacement. Reject loss through walls, persistent noise, volume loss or unacceptable peak storage. **Deferred localized liquid experiment.** [Fluid simulation course notes](https://www.cs.ubc.ca/~rbridson/fluidsimulation/)

### 19. Position-Based Fluids

- **Use and state.** Small interactive splashes where approximate incompressibility may suffice. A local particle owner maintains predicted positions, velocities, density constraints and a neighborhood index.
- **Checks and cost.** Fixed particle masses preserve inventory absent spawning or deletion. Track density, momentum and energy errors separately. Bound displacement, neighbor search radius and residual after iterations. O(IPK) typical constraint work plus indexing. O(P) state plus O(PK) if neighbors are cached.
- **Trial.** Compress a small tank with a moving wall against collision-only particles and a resting-density target. Reject clustering, tunneling, unstable density or unbounded neighborhoods. **Deferred gameplay candidate.** [Macklin and Müller](https://mmacklin.com/pbf_sig_preprint.pdf)

## Sources, phase changes and material

### 20. Cellular ignition and combustion

- **Use and state.** Gameplay fire spread through material cells. A reaction owner tracks remaining fuel, ignition state, burn rate and optional oxygen availability. Material identity alone cannot supply unlimited fuel.
- **Checks and cost.** Balance consumed fuel, declared products, released chemical energy and losses. Declare any external oxygen reservoir. Limit reaction steps by available reactants and heat release. O(A + H) work for burning cells and exposed neighbors, plus persistent fuel state for changed cells.
- **Trial.** A finite fuel strip with an inert gap against a timed burner. Reject spontaneous ignition below criteria, infinite burning, unaccounted heat or order-dependent spread. **Deferred simplified fire model.** [Fire simulation research](https://graphics.stanford.edu/papers/fire-sg02/) provides a separate higher-detail comparison direction.

### 21. Thermal and smoke source coupling

- **Use and state.** One fireplace feeding independent consumers. Publish source identity, interval, location, heat power and mass production rate. Thermal and suspended-material fields integrate their own shares on their own clocks.
- **Checks and cost.** Reconcile joules and kilograms separately with the originating event. Split intervals at edits and removal. No duplicate deposit after retries. O(source events + affected cells) work, source records and bounded pending history plus field storage.
- **Trial.** One source moving between two rooms then removed mid-step against independent constant heater and mass-injection ledgers. Reject late input, lost previously deposited material, double counting or dependence on display cadence. **Deferred to independent smoke research.**

### 22. Wind-driven precipitation and moisture

- **Use and state.** Rain, mist and snow crossing biome boundaries. Weather owns vapor and suspended or falling water where modeled. Surfaces own deposition and runoff. Visual streaks may sample wind independently.
- **Checks and cost.** Balance water across input, advection, settling, evaporation, ground storage and export. Include latent heat if modeled. Bound wind-plus-fall displacement, phase-change rates and multirate handoffs. O(A + H) field work plus surface contacts and optional O(P) drops. Store separate phase amounts, surface reservoirs and boundary records.
- **Trial.** A uniform rain sheet crossing a roof and open basin in a crosswind against still-air vertical deposition. Reject rain through sealed roofs, unexplained mass change, negative humidity or particle-count-dependent gameplay. **Deferred weather consumer.**

## Admission to a future experiment

Pick one consumer and the cheapest control that can expose its failure. Freeze physical duration, inputs, reference fidelity, signed boundary conditions, error gates, safety limits and allowed staleness before running. Include zero forcing, a changed geometry publication, recovery or retirement and historical replay where relevant. Compare local error, conserved totals, worst uninterrupted work, CPU and elapsed time, allocations, live and peak memory and publication cost. A plausible image cannot qualify an authoritative transfer. No later checkpoint is authorized by this list.
