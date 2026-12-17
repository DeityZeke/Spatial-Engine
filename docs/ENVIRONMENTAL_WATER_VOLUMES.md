# Logical water containers | research proposal

Deferred. The [connected reservoir comparison](ENVIRONMENTAL_TRANSPORT_NETWORK.md#emergent-reservoirs-and-moving-segments) covers pipes, shared finite supply and lakes feeding channels. Water still owns hydraulic eligibility, free volume, head, displacement, splitting and transfer. Test these against local movement before sharing storage. No water solver or shared volume runtime. See the [design principles](../SpatialLab-Design-Principles.pdf), [fluid methods](ENVIRONMENTAL_FLUID_METHODS.md), [transport networks](ENVIRONMENTAL_TRANSPORT_NETWORK.md), [smoke proposals](ENVIRONMENTAL_SMOKE_RESEARCH.md) and [roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md).

## Hypothesis

An equilibrated connected body in a lake, tank, reservoir or ship compartment may need just one authoritative bulk record. Give it a stable logical ID, contained quantity in m³, material properties, capacity, surface elevation and active inlet and outlet relationships. Designate quantity as authoritative. Derive the level from a monotone elevation–capacity curve over eligible connected void. Derive wet fraction by intersection with the free surface and pressure head only under the declared hydrostatic assumptions. Track density explicitly if quantity or discharge is accounted in mass. An isolated air pocket, trapped gas, acceleration or violent transient may invalidate the common-level assumption.

Room identity can outlive opening or sealing a door. Geometric membership describes shape, hydraulic connectivity describes accessible paths at a given elevation, and bulk authority describes who owns the water. Maintain independent IDs and revision histories with explicit split and merge rules. Never count a bulk quantity again through its spatial members.

## Candidate representations and controls

Start with a small exact lattice flood-fill and independently integrated capacity table. Compare direct point-to-container tests with reverse lookup and container-to-member lookup using contiguous Y-sorted arrays. Compare variable-resolution whole lattice regions, separate interiors and boundaries, shoreline frontiers and piecewise integrated capacity curves. A compatible entry can describe a large contiguous volume. Preserve quarter-filled cells, narrow channels, overhangs and mixed boundaries. Resolve subcell features explicitly or report unresolved coverage. Account for invalidation, storage, held snapshots and lookup cost in both directions.

In a terraced lake, an L-shaped tank and two compartments separated by a sill, sweep level upward and downward. Compare wet membership, total capacity, submerged volume and spill elevation against the exact control. Test disconnected cavities below the same waterline. A shared bounding box or equal level supplies no proof of hydraulic access.

## Changes

Remove submerged terrain, add underwater blocks and account for displacement, then remove blocks above the waterline. Expand into newly accessible cavities. Join two reservoirs, build and remove dams, isolate pools and reconnect them at different elevations. Recompute component membership when needed, transfer quantities exactly once and retain coherent pre-edit views. Compare local updates with a full connectivity rebuild after each edit. Measure search reach and record the case where a local cut forces a remote search. Reject or defer changes at unknown terrain. Do not credit missing terrain as free capacity. Require explicit overflow destinations or an unresolved remainder.

## Openings, transport and time

Test fine partial ports in coarse containers. Compare pressure-dependent submerged discharge, falling head, back pressure from the receiver, flow reversal, simultaneous outlets and overflow. Bound withdrawals jointly by donor availability. Track water in transit separately through jets, waterfalls and impacts until it reaches a receiver or an explicit exterior sink. Keep visual spray outside the quantity ledger. Compare small time steps with analytical advancement between events such as the next port becoming dry or a spill crest being reached. Reactivate inactive reservoirs on edits and external flow changes.

Require nonnegative inventories and a closed balance including transit, displacement and export. Measure local surface, head, arrival and discharge errors, stability, determinism, maintenance, peak resident and temporary storage, publication and complete elapsed work. Sweep depth at fixed shoreline, shoreline complexity at fixed volume, fine port count, unrelated extent and edit frequency independently. Reject bulk treatment when the detailed control shows unresolved gradients, unsupported mixing, delayed equalization or missed local dynamics beyond preregistered gameplay tolerances.

## What smoke contributes

Test the geometry of inverted accumulation, variable depth, elevation-dependent capacity, condensed interiors, localized detail at interfaces, reactivation and analytical quantity and position queries. Smoke retains a diffuse vertical profile and can concentrate indefinitely under its gameplay rule. Water typically has a free surface and finite available volume. A scalar smoke threshold cannot establish hydraulic head, flow continuity or spill behavior. [C4](ENVIRONMENTAL_SMOKE_RESEARCH.md#c4--logical-accumulation) is a separate hypothesis.
