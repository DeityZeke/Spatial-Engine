# Destination proposal · 1D.3A

[Assessment](Architecture-Review.1D.3A.md) · [Consumer tests](Architecture-Review.1D.3A-scenarios.md) · [Sequence](Architecture-Review.1D.3A-migration.md)

## Independent alternatives

Compare the same end conditions, including a spatial-only client, an independent physical client, Windward and a future voxel consumer. No scores hide a missing proof.

| Criterion | A · Current projects with better navigation | B · Selected owners and compatibility lane | C · Design from first principles |
|---|---|---|---|
| Model | Two occupancy families and three environmental generations | One ordinary occupancy owner, three spatial options, one numerical owner with selectable operations | Flat signed cell map with immutable tiles, optional boxes and typed functions over owned arrays |
| Mathematics | Existing lattice and local conventions diverge | Explicit unit/frame and proof at boundaries | Start with discrete half-open supports and oriented metric faces |
| Public API | Largest, plus game privilege | Existing small spatial surfaces and two narrow numerical entry points first | One writer/view and direct functions, other contracts must be rediscovered |
| Independent use | Good binary separation, uneven source closure | Explicit source manifests, no solver under spatial | Excellent in theory, needs packaging proof |
| Storage | Multiple controls, repeated prepared state if composed naively | Pay only selected blocks, channels and fields, preserve optional uniform backend | One sparse table and flat owner buffers, range compression would need design |
| Performance | Known controls and conversions | Native masks, localized acquisition where justified | Direct loops possible, no measured win over B |
| Scaling | Known skew, deep and dense options | Preserve measured alternatives behind explicit needs | Table and linear discovery still scale with residents, no inherited skip by default |
| Numerical validity | Existing experimental limits | Same histories, promotion contingent on envelopes | Rewriting ordered updates risks changing balances |
| Compatibility | Highest immediately | Preserve type identities until opt-in transitions | Requires adapters for every old reader and save |
| Verification | Many dependencies, historically proven | Independent acceptance clients plus pinned references | Rebuild every oracle and negative fixture |
| Maintenance | Drift and repeated decisions | Smaller ordinary surface plus priced compatibility tail | Small ideal source, two live systems throughout transition |
| Migration and risk | Cheap now, expensive ambiguity later | Incremental and reversible, risk of long dual support | Highest cost and proof risk |
| Consumer fit | Existing consumers run, external ED blocked | Both world models and standalone physics feasible | Simple cases fit, deep/sparse and historical semantics uncertain |

Choose **B**, preserving current owners wherever sufficient. C's useful simplification is to start a caller with a direct operation. A new universal tree, process graph or DLL per quantity would make simple clients more complicated. Even from scratch a solution would still need unknown coverage, versioned history, face ownership, clocked exchanges and optional geometry adapters. The current implementations already pay much of that proof cost.

## Proposed physical layout and dependency direction

Suggested paths, no moves authorized. Arrows point from consumer to dependency.

```
src/
  Spatial.Core.Next                ordinary occupancy, existing binary identity
  Shared/CellRayStepper.cs         private compile input for both owners
  Spatial.Objects                  independent boxes
  Spatial.Volumes               -> Objects
  Spatial.Observations          -> Volumes -> Objects
  Environmental.Dynamics           independent numerical project, Dynamics identity initially
  Environmental.Dynamics.Next   -> Dynamics + Next, optional geometry adapter
compat/
  Spatial.Core                     old public identity and reader profiles
  Wind, Flow, Thermal, Smoke     -> old Core while still needed
  Carrier                          independent until disposition
games/Spatial.PlayableWorld     -> selected public owners, game-specific adapters
research/active                    extensions and controls outside supported builds
tests/  examples/  eng/            per-owner clients plus composed acceptance
archive/  docs/evidence/           isolated reproductions and results
```

Keep a single living numerical project initially in experiments until supported entry points pass. Public status is per contract. Experimental pressure and island internals may remain there if source inclusion and binary size are acceptable. Split a research host only for real dependency, packaging or testing isolation. Preserve ordinary Next and existing Spatial.Next namespace during the compatibility window. Use “Spatial Core” as navigation label. Defer any package alias or major-version rename until assembly-qualified consumers, reflection and persisted type references have been surveyed. Never ship two different implementations under the old identity. Keep compatibility binaries and source manifests versioned.

**Simplify by subtraction.** Remove a need for application-wide profile switches, per-cell environmental slots, mandatory preparation, copied geometry for each display and universal scheduling from the proposed ordinary path. Preserve optional volume registration, channel-local paths, immutable observations and direct fast loops. Keep panel identities in games, derivative masks in adapters, numerical time and conserved stores in their owners. Keep benchmark shapes, source extraction, reflection, probes and private implementation selection in tests. Repeated converted points and world scans belong at a validated change boundary. Keep independent solver arrays where input lifetimes or mathematical supports differ.

## Smallest sufficient interfaces

* **Objects, volumes and paths.** [EF.4A](EF.4A.md) supplies independent identity, overlapping registrations, geometry references and channel keys. [EF.4B](EF.4B.md) supplies ports and independently directed permissions including blocked paths. A bridge can hold inventory outside the registry. A registered opening proves neither fluid conductance nor heat flow. Replacing geometry advances structural identity. Rebuild only affected mappings, keep old geometry reachable with old views.
* **Read.** [Observation](../src/Spatial.Observations/Observation.cs) already carries channel, name, unit, resource, lifetime, history, instance, revision, source ms and cell mm. Check compares the currently published object, registration and structural revision, request, age and resolution. Read alone enforces bounds, without refreshing or checking the clock. Missing, incompatible, expired, ambiguous and unavailable history must remain visible. Require immutable field semantics from the publisher. For conversions add frame, support, exact/approximate policy, validity interval and known error at the adapter. A unit string cannot enforce dimensional consistency. A retained reader answers a historical request only for its actual cut.
* **Change.** Keep source extent (stove footprint), possible influence (connected reachable rooms during the horizon) and measured changed extent (cells with changed output) distinct. An edit intersects dependencies of both old and new shapes. A changed portal can wake a remote group even if its boxes do not overlap. Use direct sample on single reads, revision-based acquire once per batch, localized dirty spans for costly retained mappings, opt-in events for consequential edges and sparse waking. With missing deltas fall back to reacquisition. Avoid mandatory polling or broadcasts.
* **Time.** Distinguish latest K, revision notice, integrated J, ordered on/off/door transitions and a physical mass transfer. An 8 kW stove active for 200 ms delivers 1,600 J even when both endpoint samples read off. Persist rate changes with effective times or exact integrated amounts for a covered half-open interval. Integrate overlap once per source identity and generation, retain a cursor through retirement. Totals alone cannot place heat before or after a door change. Independent clocks need ordered boundaries, gap detection, explicit catch-up and a late-input policy.
* **Transfer.** For a shared face or finite donor use one authoritative decision keyed by identity and interval. Stage against actual available inventory and receiving capacity, reconcile represented debit and credit with rejected or partial amount, publish both or neither, replay idempotently. Keep transit state for delayed routes. A failed retry cannot debit twice. Distinguish external prescription from finite transfer. Observations never confer withdrawal rights.
* **Feedback and history.** Keep projection, buoyancy and phase feedback synchronized where stability requires. A one-way parent can supply timestamped boundary series with explicit interpolation limits. Two-way flow needs a common exchange cut. Restore topology, mappings, physical quantities, clocks, source cursors and pending transfers from a consistent generation. Reissue live instances and rebuild derived pages. Hold old observations separately. Sleep only with valid dependency evidence, retained stores and a next wake condition. Unobserved ongoing processes still advance.
* **Reorder EF.4D.** First test interval accounting, ordered replacement and restart with one local owner. Then add a two-owner boundary and finite donor. Only then test selective activation, computation groups, prepared movement and guarded reuse on measured demand. Existing metadata is useful, but a generalized scheduler is premature.

Remove game and sample privilege by exposing only an immutable prescribed-velocity description, unambiguous coordinate/sample operation, and two-capacity heat parameters, step/state and balance with explicit units. Keep array mutation, pressure factors, inventory reducers and diagnostics private. A later third boundary would validate copied movement/support and advance one scalar with declared scheme and stability rejection. Gate finite inventory separately. Retain explicitly scoped test friends for fault injection while requiring ordinary black-box clients.

## Six small consumers

The first fragment uses current C# in a client referencing Next. The remaining fragments are conceptual pseudocode, **no new APIs**. See [observation sample](../examples/Spatial.Observations.Sample/QuickStart.cs) for actual discovery.

```csharp
var world = new Spatial.Next.OccupancyWorld();
world.Set(new Spatial.Next.GridPoint(-1, 0, 0), Spatial.Next.PointOccupancy.Occupied);
var held = world.Publish();
var word = held.Mask(new Spatial.Next.GridPoint(-4, 0, 0));
```

```text
Independent heat
  state, ledger = advancePair(capacities, link, state, outsideK, inputWatts, interval)
  verify storedJChange against inputJ and signed exteriorJ

Independent substance
  faces = validateMovement(section, suppliedMetersPerSecond, interval)
  next = transport(previous, faces, chosenScheme)
  keep old state on rejection

Local composition
  split interval at source and door edges
  map changed panels to air faces and thermal contacts once per cut
  solve connected feedback together then advance passive smoke
  publish a coherent read cut after all accepted exchanges

Regional boundary
  series = parent.observeExterior(patch, requestedTimeSpan)
  reject gaps or incompatible frames
  map series to oriented boundary faces and subcycle local owner
  reconcile actual amounts once if feedback is enabled

Published read
  discover channel at point or use known registration
  acquire matching publication and check instance, support, age, units and fidelity
  on success read batch from held publication
  otherwise report explicit status or request preparation
```
