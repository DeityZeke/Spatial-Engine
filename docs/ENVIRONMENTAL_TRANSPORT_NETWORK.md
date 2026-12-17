# Persistent environmental transport | research proposal

Deferred after [Sandbox.5C-L](Sandbox.5C-L.md). Keep [5A](Sandbox.5A.md) corrected unit flux and [5B](Sandbox.5B.md) balanced mixed air as numerical controls. No new packet, scheduler, wind or field runtime is authorized.

## What should persist?

1. **Geometry.** A connection's two half-open lattice addresses include domain, origin, depth, oriented face and subface footprint. Use publication identity to distinguish versions. Reuse [G0](PERSISTENT_WIND_PROPAGATION_GRAPH.md) route bounds, masks and unchanged stretches as possible geometry inputs. G0 records directional traversal and interaction. Its branching and recombination do not establish volume balance, residence times or reversible paths. A long corridor can skip intermediate geometry tests only while all relevant contacts, edits and consumer overlaps remain discoverable.
2. **Air.** Keep present signed rates, volume compatibility, boundary conditions and observation time separate from connectivity. A dormant zero-rate connection may later carry flow. A blocked face is unavailable for transport. A local geometry edit can invalidate a few connections yet alter correction throughout a connected component. Unknown coverage must remain unresolved. Verify compatibility at each inlet and outlet and publish coherent versions. Retain prior versions for in-flight work or account explicitly for cancellation and replacement.
3. **Consumers.** Heat, smoke and moisture own their energy or mass, source histories, resolution, fidelity, stability and publication schedules independently. Intersect the rate support with the receiving field. Preserve opposing subfaces until their donor quantities have been evaluated. Zero signed volume across a coarse interface can move nonzero energy. If the receiving partition exceeds available rate detail, obtain finer information, declare a tested approximation or reject. Cosmetic particles carry no authoritative mass.

## Alternatives to compare

| Candidate | Mechanism and existing evidence | Critical test |
|---|---|---|
| P0 cached corrected face flux | 5A T3 corrected faces and strength reuse, 5B mixed solve, lift and fixed ports. 5C consumes snapshots of directed subfaces. | Reference at matched boundaries. Check divergence, constant preservation, ledger, local pulse, latency, storage and rebuild cost. |
| P1 travelling air packets | Track volume and transit time along each route. Split by outgoing rates and recombine only compatible histories. Cap resident packets and bound the error of any aggregation. | Follow leading and trailing gust boundaries, reversals mid-route and interrupted paths. Account for in-flight volume, carrier contents, branch growth and recombination. |
| P2 aggregated transfers | Integrate each connection's signed volume over an interval. Fields consume spatial overlaps independently. 5A/5B already transfer rate times step from frozen donors. | Compare eager lift, sparse intersection and explicit travel delay. Test short pulses, simultaneous counterflow, subcycling and a changing receiver. |
| P3 travelling changes | Retain the steady response and propagate only disturbances. Compare to a simple delayed sample of the existing response. | Separate gust arrival and departure from transport of heated air. Test abrupt reversal, cancellation, edits while moving and steady idle cost. |
| P4 precomputed coefficients | Cache conservative weights for a compatible configuration. Earlier reuse covers rates and bindings. Full transport operators remain hypothetical. | Reuse only for compatible geometry, face support, rates and signs, donor partition, material conversion, timestep, boundary state and numerical scheme. Recheck stability after scaling. Rebuild affected weights on refinement or reversal. |

P1–P4 must demonstrate a benefit over P0 under matched physical assumptions or supply a measured capability that simpler sampling lacks. A route shortcut must preserve intermediate opportunities for exchange. Count actual producer preparation, validation, recovery after edits, consumer mapping, propagation, publication, retained histories and peak transient storage. Track local errors and integrated budgets separately. Exact balance alone cannot validate airflow or travel time.

## Minimum future matrix

* Empty corridors of increasing length and steady unchanged environments for baseline work and travel delay.
* Three posts, checkerboards and forests with clearings for repeated splits, packet growth, recombination and bounded working sets.
* Workshop doorway and sealed single-opening rooms for leakage, opposing donors, pressure compatibility and recirculation.
* Strength changes, gusts, geometry edits, blocked and reopened routes and wind reversal with content already in flight.

Compare to [downstream formation](ADAPTIVE_DOWNSTREAM_WIND.md), [weather](ENVIRONMENTAL_WEATHER_RESEARCH.md) and [fluid method](ENVIRONMENTAL_FLUID_METHODS.md) controls. Keep scalar CPU first. Retain G0 for independent visualization even if its runtime ownership cost fails. [Roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md) · [Handoff](../PROJECT_MEMORY/HANDOFF.md)

## Persistent connection state and programmable junctions

These are future hypotheses. A corridor joining two spatial junctions might store a constant speed, a normalized response coefficient, a signed volumetric rate and represented area, or analytical variation of speed and recovery along distance. An established response could combine with local dynamic influence. One possible gameplay observation is

```text
velocity(position) = connectionDirection × prevailingStrength × connectionResponse(position)
                   + localInfluence(position)
```

Sampling this velocity for presentation does not certify a conservative rate. A transported quantity requires oriented shared-face rates, compatible boundaries and verified volume balance. A long connection may span many sampled positions without allocating one record per sample. Measure error, structural boundaries, storage and lookup cost against discrete controls.

Maintain potential geometric routes separately from current routing and active flow. Opening a door, opening or breaking a window can enable dormant connections. Closing an aperture can disable routes and force redistribution. Construction and moving obstructions can split an uninterrupted corridor and introduce junctions. Removal may permit restoration and condensation. Source activation, direction changes or disturbances can change the preferred flow through accessible routes without editing geometry.

Test separate six-bit masks for accessible and active axial neighbors (one bit for each signed axis). Diagonals need explicit verified corner rules. A bit alone cannot encode an unequal-resolution aperture, opposing subface flows or partial and unavailable coverage. Preserve geometric proof, face support, depth and observation version alongside any shortcut.

## Incremental repair and environmental feedback

Distinguish changes to geometric connectivity, preferred routing, balanced volumetric rates, sampled response and transported quantities. Propagate invalidation through dependent junctions until the continuation is demonstrably valid. Check upstream dependencies, influence distance, recovery state, opposing transfers, timing and current boundary compatibility. Reaching a previously known junction does not establish a stopping condition. A local geometric repair may still need a component-wide balance solve. Preserve energy or mass in flight and compare with full reconstruction.

In a still room, heating could start buoyancy with no prevailing flow. Test a horizontal stream redistributing some motion to upper neighbors, lateral redirection at a ceiling, cooler return circulation, an external wind bending a plume and decay after heater or fire removal. Treat stream switching as a preferred direction until the resulting volume budget closes. Air movement can affect fire emission, but oxygen availability needs its own evidence. Keep fire, heat, air and smoke ownership distinct. Compare coupling order, stability, pressure compatibility and independent source ledgers before using such feedback.

## Analytical regions and continuation

Test whether a region with varying samples can stay condensed using a compact analytical description. Candidate cases include recovery along a corridor, attenuation from an unobstructed light emitter, smooth thermal gradients and altitude-dependent environmental influences. Storage depth and sampling precision are independent choices. Require bounded error and preserved geometry, visibility, coverage, transfer integrals and discontinuities where relevant. No validation of these descriptions is claimed here.

First compare against the simplest condensed-native consumer. The [5C-L channel](Sandbox.5C-L.md) retains the expanded adapter. A future 5D comparison could consume one aligned balanced coarse interface directly and reconstruct only demanded subfaces, preserving both signed directions. Match P0 at the consumer's actual resolution, charge preparation, repair, history and repeated reads, and keep reference expansion available. A persistent graph should continue only for measured incremental repair, lower total transfer or repeated-consumption cost, or useful travel-time behavior beyond simpler controls. Otherwise retire it as a runtime candidate. Preserve G0 diagnostic evidence and all P0–P4 comparisons.
