# Environmental ownership and operating limits · 1D.3A

[Assessment](Architecture-Review.1D.3A.md) · [Interfaces](Architecture-Review.1D.3A-destination.md) · [Scenarios](Architecture-Review.1D.3A-scenarios.md) · [Earlier readiness table](ED.1B.3C.1-capabilities.md)

## What a caller can actually isolate

[The owner](../experiments/Environmental.Dynamics) compiles into one framework-only assembly. Zero exported types. Every independent operation below still requires internal or friend access. A method marked public inside a hidden type does not change that. The standalone 49-file export exercised numerical use without a game, archive or spatial library. [The adapter](../experiments/Environmental.Dynamics.Next) points inward to both owners. It can supply validated column geometry. It does not derive a general pressure domain from construction.

<!-- compare -->
| Capability | Available independently inside Dynamics | Coupling or limit | Proposed action |
|---|---|---|---|
| Velocity | Velocity and WindAxes at a given position/time | Double coordinates, float vectors, east +X, up +Y, north −Z. Finite phase and nonnegative frequency. No shelter. | PROMOTE narrow prescribed sample after axis and range tests |
| Thermal exchange | HeatPair for two finite capacities, link and prescribed reservoir | K, J/K, W/K, W, seconds, signed exterior ledger. No wall topology. | PROMOTE pair with state, step and balance |
| Geometry | ColumnGeometry, SectionGrid | Heights with air lid or explicit equal-volume orthogonal flags. Coordinates x·Z+z, unit out-of-plane thickness. | RETAIN internal, no engine-wide grid |
| Fields and movement | Copied face U,W in m/s on identical SectionGrid | Owner of a face is lower cell. Closed boundary. Disconnected explicit air possible. Pressure has stricter connectivity. | RETAIN immutable validated inputs |
| Scalar transport | ScalarFlux T0 donor or T2 limited on supplied movement | Per-field mutable buffers. Bare transport has no source accounting. T1 comparison differs. | RETAIN separate from finite inventory |
| Substance inventory | Inventory, plan and one scheduled episode per ID | g/m³, g, g/s. Emit/Lose external, Pickup/Collect local finite stores. Same-cell ordering matters. | RESEARCH until depletion and cross-owner gates pass |
| Momentum | Section solver evolves face motion | First-order transport, geometry and boundary dependent | RESEARCH as a coupled kernel |
| Pressure | Section band solve and island lid calculation | Distinct dimensional and physical models. Section gauge and connected columns required. | Keep separate. Reject generic interchangeable pressure API |
| Buoyancy and mixing | Section forcing and diffusion operations | Temperature departure drives momentum before corrected transport. Stable explicit step depends on pitch and diffusivity. | Keep in owner step, expose observations separately |
| Surface | Island Slab and Exchange | Finite land stores and prescribed surface properties tied to terrain and forcing | RESEARCH shared exchange ledger before reuse |
| Moisture and cloud | Island vapour, saturation adjustment, condensation, cloud evaporation and surface evaporation | Phase change and latent heat must agree in one update. Optional arrays still allocated on ordinary dry path. | RETAIN paired water and energy tests |
| Precipitation | Optional island rain and surface receipt | Moisture required. No general drainage, resolved drops or snow. | RESEARCH |
| Observation | Island readings, retained frames and scalar snapshots | Different sampling time, copying and missing-data rules. No general publication bus. | EXTRACT consumer adapters only on demand |
| Publication and persistence | Island restart and same-plan Inventory.Publish/Load | Physical state and reporting lifetimes differ. In-memory plan identity cannot survive arbitrary process reload. | Require explicit versioned restore before persistent use |
| Diagnostics | Per-owner mass, energy, water, residual and stability checks | Historical reporting may overflow. Acceptance belongs to the advancing owner. | RETAIN independent replay and decimal controls |
<!-- /compare -->

[SectionGrid](../experiments/Environmental.Dynamics/SectionGrid.cs), [Inventory](../experiments/Environmental.Dynamics/Inventory.cs), [HeatPair](../experiments/Environmental.Dynamics/HeatPair.cs), [island construction](../experiments/Environmental.Dynamics/Island/Atmosphere.cs) and [phase exchange](../experiments/Environmental.Dynamics/Island/Exchange.cs) show the dividing line. Dense arrays, clock representation and experiment names are incidental. Shared face sign, equal and opposite physical transfers, stability, projection order and latent energy are numerical obligations. Island, vertical section and supplied-movement paths repeat storage, donor-like flux, validation and reporting. Preserve independent references. Share an implementation only after matching metric, boundary closure, summation order, limiter, diagnostics and historical replay. Avoid a virtual call per face. One living project with internal capability folders and a separate optional geometry adapter is sufficient now. Split only on measured deployment or conflicting dependencies.

## Compositions

N counts allocated cells including inactive slots, E scheduled endpoints, S substances, B boundary faces. State belongs to the named advancing owner. Read and display cadences can differ from physical steps. Amounts crossing clocks need exact interval coverage.

| Configuration | Physical owner, exchange and timing | Storage, topology, avoidable work and missing support |
|---|---|---|
| Prescribed wind | Caller owns parameters, samples m/s at time and position on demand | Constant parameter set, no grid or atmosphere. Add frame metadata at boundary. |
| Independent heat | Pair owns two K states, receives W and exterior K per interval, returns J and temperatures | Constant state and stability substeps. No spatial dependency. More rooms need contact graph. |
| External movement and smoke | Caller validates face speeds. Scalar or inventory owner advances concentration for each covered stable interval | O(N+E), no pressure or island. Needs graph and projection-compatible input, open ventilation missing. |
| Multiple substances | Shared immutable motion, independent schemes, sources, masses and clocks synchronized to face intervals | O(N+Σ(N+E)) over S, repeated workspaces. No automatic reactions or shared donor. |
| Construction and wind | Geometry owner publishes changed boundaries. Provider rebuilds shelter on relevant edits, serves m/s by time | Optional masks and prepared responses. Free stream alone misses openings. No live general obstacle model. |
| Movement drives heat and smoke | Motion owner supplies balanced rates. Heat owns J and material capacities, smoke owns g. Each subcycles to same interval | Matched face map plus two states. Existing g inventory cannot represent temperature or guarantee energy transfer. Recover thermal flux tests. |
| Coupled local air | One owner advances forcing, buoyancy, momentum, pressure and advected energy under stability bound | Section arrays and pressure factors, connected terrain. Needs arbitrary rooms, ports and component pressure conditions. |
| Regional wet or dry | Atmosphere owns motion, K, optional kg/kg water, stores, surface budgets and substeps. Publishes independently | Dense columns and lid. Minimal dry suppresses moisture/tag arrays, ordinary dry retains them. Missing verified regional open boundaries. |
| Regional to local | Parent publishes time-bounded exterior state. Local owner substeps, integrates face exchanges and retains history | O(B) mapped boundary plus local state. No whole parent copy. Conservative remap and two-way reconciliation missing. |
| Independent water | Hydrology owns volume, head and flow. Receives rain and shear and returns actual evaporated mass over intervals | Catchment and wetted cells, own slope timestep. Neither island store nor smoke supplies that solver. Defer. |

## Quantitative envelope

* [3C](ED.1B.3C.md), [3C.1](ED.1B.3C.1.md) and [3C.2](ED.1B.3C.2.md) are experiments. There is no supported arbitrary mass, time or velocity range. Section arrays need positive finite spacings and indexable dimensions. Movement requires wall compatibility, peak outgoing fraction ≤0.85 and peak absolute discrete divergence × duration ≤10⁻¹⁰. Hence a speed limit in m/s depends on both pitches, directions and dt. The supplied interval must start at the current boundary, increase, differ from nominal duration by at most one spacing at the end, with spacing ≤ nominal/2²⁰. Use indexed boundaries, reject late, coarse or discontinuous clocks. Bare transport uses nominal dt.
* Nonnegative finite initial concentration, zero in solids, positive representable volume and finite requests are necessary. Only roundoff within 10⁻¹² g/m³ can be corrected and accounted. A 1.5 g debit rounded to 2 g against 10¹⁶ g fails. A change that cannot affect both stores can remain unmet. Previously tested 33×31 at 2 m³ and 0.25 s included 1/1024–10000 g cases and retained 2⁻³⁰ g per cell. Five 100,000-step controls and 100×100 randomized steps constrain clock and ledger claims to those histories. Exact restore requires the identical plan. Compare physical endpoints independently of cumulative counters and distinguish failed attempt from accepted time.
* HeatPair uses explicit midpoint with substeps bounding each summed conductance × dt to 0.2 of capacity. The standalone replay includes 60 and 1,800 s intervals. No validation for combustion or phase change follows. Section reference case spans 24 km by 1,800 m with 375×150 m cells and 6 s step, 293.15 K, 1.15 kg/m³ and 1005 J/(kg K). Pressure correction uses a gauge-fixed impulse per density, not absolute weather pressure. Factor storage alone scales as roughly 8(N−1)(Z+1) bytes for the section band. Refinement changes stability, cost and response.
* Island constructor admits horizontal N=8…48, ≤40 layers, dz 150 or 300 m, ceiling ≥1,800 m, dt 6 or 12 s, RH 0…1 with sufficient air. Adaptive step exhaustion below 0.25 s and air checks around 230–355 K and 50 m/s are failure guards. These are not validated continuous operating ranges. Keep terrain offset, time of reading and restart checks. The island lid and the vertical momentum study cannot establish three-dimensional nonhydrostatic behaviour. Artificial ceiling, neutral plume strength, mixing-dependent width, grid-dependent coastal structures, first-order momentum, pressure scaling and long-run thermal and moisture equilibrium remain open.

### A valid transaction still fails

[Raw reproduction](evidence/architecture.1d.3a/precision.txt) uses the unchanged writer with 4,096 resting cells, every third starting at zero at 2.1 g/m³, others 2.0, all fully removed in one second. Both T0 and T2 reach zero trial air with 4,096 complete withdrawals.

| Volume per cell | Decimal target g | Four-lane air g | Single-lane withdrawal g | One spacing g | Outcome |
|---|---:|---:|---:|---:|---|
| 1 m³ | 8328.6 | 8328.5999999999985 | 8328.6000000000004 | 1.8190×10⁻¹² | Both commit at 1 s |
| 1,024 m³ | 8528486.4 | 8528486.3999999985 | 8528486.4000000004 | 1.862645149×10⁻⁹ | Both reject mass balance at 0 s |

Subtraction of independently rounded large reductions leaves a small residual. The absolute 10⁻⁹ g plus 10⁻¹¹ relative check is applied near final zero. One increment is enough to reject. Correct rollback protects the previous state but repeating an identical drain cannot make progress. No transport error is required. This disproves unrestricted depletion even at modest cell counts. It does not invalidate the earlier smaller tests.

Do not relax global gates or accept drift proportional to cumulative throughput. Before wider inventory use, compare local represented before/after changes and matched face or endpoint debits, separately reduce bounded regional deltas with explicit error bounds, and retain an independent stronger whole-system oracle. Include permutation, partition changes, alternating tiny and huge flux, injected loss below bulk spacing, dry-out/refill, cross-owner retry, saturation, restoration and long turnover. A reproducible binned or exact reference may separate arithmetic uncertainty from missing grams. Fail closed if unresolved. Hydrology and inter-region exchanges need this before using large reservoirs to settle small withdrawals.

## Recovery decisions

| Historical owner or experiment | What is worth keeping and what would change |
|---|---|
| [Wind](../src/Spatial.Wind), directional regions, textures and refresh cadence | Extract shelter, first unknown, observer cadence and direct versus prepared sampling only behind a real obstruction request. Keep float conventions and exposure tests explicit. |
| [Flow](../src/Spatial.Flow), [AHFF](AHFF.2B.md), [active controls](AHFF.3A-E.md) | Retain sparse inherited overrides, residuals, depth masks, analytical buckets and immutable active publication as alternatives. Reject always building a hierarchy for three sources. Test anisotropic supports and direct operating depth. |
| [Downstream](Sandbox.4B-G1A.md), [oblique](Sandbox.4B-G2.md) | Extract normalized reuse for fixed geometry and compatible uniform strength only after local eligibility and opening tests. Preserve reversal, leakage and directional errors. Defer propagation graph. No assumption of linearity under spatially varying weights. |
| [Thermal](../src/Spatial.Thermal), RoomHeat, refined interfaces | Recover material acquisition tests directly as controls. Reimplement capacity, exposed contact and conservative seams against owner faces when needed. Do not import legacy lattice dependencies into HeatPair. |
| [Smoke](../src/Spatial.Smoke), [adaptive regression](Regression.1-Decision.md) | Keep accumulation, replenishment, hatch, drift, retirement, sparse condensation and finite competing outlets as controls. Extract localized connectivity if rebuild dominates. Reject equating buoyant smoke with passive dye. |
| [Carrier](../src/Spatial.Carrier/Carrier.cs) | Retain standalone BalancedFlux as an independent graph comparator. Up to 131,072 cells, fixed signed rates and exterior faces, caller units. Recheck disconnected components and incompatible supply before adopting any projection. |
| [EF.2D](EF.2D.md), [EF.2F](EF.2F.md), [EF.3C](EF.3C.md) | Keep pressure reuse, localized preparation and compatible sleeping groups. Reimplement only where invalidation and complete cost justify them. Reject indefinite reuse and treating physical condensation as lossless evolution. |
| [Environmental archive](../archive/Environmental.3A), older island, VerticalMomentum, Mixing and transport | Preserve as independent reproductions of fields, forcing, pressure, mixing, donor markers and failure modes. Recover matched manufactured benchmarks directly. A marker using the tested method cannot validate its own accuracy. No second evolving solver fork. |

[Historical timings](Architecture-Review.1D.3A-performance.md) identify faster mechanisms on their own workloads. No matched shelter versus pressure or smoke versus passive inventory ranking exists. Preserve lightweight paths through fully coupled operation. ED.Local.0 with prescribed exterior, atmospheric extensions, water and weather remain separate research.
