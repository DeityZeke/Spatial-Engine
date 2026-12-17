# Consolidation.1A | Architectural audit and independent reassessment

17 December 2026 · Clean main at `2f6fc2d0e301d2c1921acf84c81de940ab390b9a` · Sandbox.6D accepted with its numerical, ownership and performance limits. The principal smoke sequence ends here. Audit ready for independent review. No later work authorized.

## Decision

**Keep the signed lattice and independent field owners. Keep Compact provisional. Require a fresh matched baseline before changing their implementation.** The working system already lets a consumer own private storage, edit occupancy or operate individual environments outside Godot. The largest mismatch with the design is how much information gets expanded, revisited or copied in some integrations. The most important correctness boundary is the difference between plausible velocity and volume-balanced transport.

After the baseline, the first occupancy comparison should give a conventional chunk dictionary the same writable and retained-reader responsibilities as Compact. For smoke, start with the dry exterior and the cost of one edited roof tile. For airflow, first pin the numerical proof and its ownership. A wholesale redesign, mandatory shared tree or general transport framework has no demonstrated advantage. Keep independent challengers.

| Question | Evidence or decision document |
|---|---|
| What exists and what did earlier work really show? | [Implementation register and revised interpretation](Consolidation.1A-Inventory.md) |
| What compiles and runs independently? Who owns air? | [Two graphs, air lineage, binary results and public examples](Consolidation.1A-Dependencies.md) |
| What would we try from scratch? | [Ten ranked simpler approaches and falsification cases](Consolidation.1A-Simplification.md) |
| Could a different foundation work? | [Path C proposal, controls and stopping conditions](MICROVOXEL_FIRST_ARCHITECTURE.md) |
| What must be measured first? | [1B coverage manifest](Consolidation.1B-Benchmark-Inventory.md) and [sequence](POST_SMOKE_CONSOLIDATION.md) |
| What was actually checked? | [Evidence](evidence/consolidation.1a/) and [reproduction tooling](../scripts/Consolidation1A/) |

## Ranked findings

Order favors correctness, impact on real users, strength of evidence and ease of isolating the cause. Categories A correctness/ownership, B dependencies, C expensive work, D simpler equivalent, E architectural hypothesis, F historical cleanup, G public usability. Confidence rates the finding. Benefits remain hypotheses. Costs below come from historical runs unless explicitly called a probe or estimate.

| Rank · ID | Evidence and actual consequence | Required behavior | Simplest alternative and potential benefit | Risk, confidence, first verification and disposition |
|---|---|---|---|---|
| 1 · A01 carrier validity | [ThermalTransport](../src/Spatial.Thermal/ThermalTransport.cs) and [6C](Sandbox.6C.md) raw drift. Up to 159.377 K [5A](Sandbox.5A.md) constant-state error. A closed quantity ledger alone permits local corruption | Signed face continuity, matched geometry, boundaries, disconnected support, valid scalar and energy ledgers | Require proof for carrier use. Allow ordinary sampled influence separately. Prevent invalid reuse | Correction alters local motion and has significant setup cost. High. Replay constant scalar, opposite rates, blocked and incompatible ports. **Preserve proof** |
| 2 · C02 smoke repair | [Adaptive.Connect](../src/Spatial.Smoke/Adaptive.cs) recreated 21,816 contacts for one [tile](Sandbox.6B.md). Edit cost reaches unrelated resident topology | Once-only area, deterministic decisions, prediction, closing and inherited profile | Implicit regular interiors plus replaceable boundary strips could localize discovery | Irregular neighbors and cascading splits. High on full rebuild, medium on remedy. Compare exact face multiset and first transfer for one pulse. **Prioritize** |
| 3 · C03 occupancy ownership | [1B-M](Sandbox.1B-M.md) frozen adaptive 122.66 vs Compact 286.53 MB live, opposite tracked ranking. Directory took 99.974% of one tracked history increment. Missing writer prevents selection | Known vs unavailable, closest proofs, ordered publication, held versions | Corrected writable adaptive chunks and separately packed current records could reduce object and copy burden | Churn, staging, long empty rays and retained pages. High. Replay local and distributed edits with 0/1/8 readers. **Keep current default pending comparison** |
| 4 · D04 dry exterior | [Ventilation](../src/Spatial.Smoke/Ventilation.cs) creates 16,384 slots even for wall-only ports in the [client](evidence/consolidation.1a/clients.txt). [6D](Sandbox.6D.md) exterior phase rivaled transport | Port rates, exterior array shape, ledger, wet history and observations | Zero state until roof input, skip the proven dry exterior grid. Avoid unnecessary scans | Wet closed roofs must drain. High for dry arithmetic, uncertain elapsed gain. Compare same wall-only request, roof wet/close/reopen and retained observations. **Test first** |
| 5 · B05 balance ownership | [Draft](../examples/Spatial.Draft.Sample/Spatial.Draft.Sample.csproj) references a research executable. [PortProjection](../fixtures/Scaling/PortProjection.cs) corrected 2 → 0 without active heat but direct compile failed | Component compatibility, gauge, prescribed boundaries, independent heat and smoke lifts | Isolate pure correction over supplied faces to enable reuse without thermal host | Generalization can force extra conversions. High. Preserve two-cell and incompatible cases plus both fixtures. **Candidate extraction after baseline** |
| 6 · E06 observation reuse | [SmokeDrift](../src/Spatial.Smoke/SmokeDrift.cs), [temperature](../src/Spatial.Smoke/SmokeTemperature.cs), [SHW traces](evidence/consolidation.1a/denominators.json). 507,745 air and 163,152 temperature calls per first second. Publication compatibility remains caller work | Preserve location, normal, version, time, missing support and retries | Group proven uniform donors in a pass. Avoid repeat conversions and provider work | Stale observations or smoothed gradients. Medium. Count distinct valid support keys first, compare gradient and constant providers. **Investigate** |
| 7 · C07 inactive cost | [Host scaling](evidence/sandbox.6d/hosts.csv) one extra initialized idle room added 50–53% including setup. Residency can still buy substantial work | Physical time, ongoing through-flow, scheduled events and unseen activity | Separate construction and conservative wake queues. Potentially avoid dormant work | Missed transfers. High on this fixture only. Hold local activity fixed, compare absent, empty, settled and active rooms with one wake event. **Separate costs** |
| 8 · D08 observation cost | [SmokeView](../src/Spatial.Smoke/SmokeView.cs), [6D](Sandbox.6D.md) 5 vs 40 Hz reduced traffic ~77% with different read demand. Elapsed gate sensitive to duplicate | Explicit freshness, coherent cuts where needed, stable old values | Request only needed samples or dirty pages. Reduce copying under sparse demand | More requests can reverse gains. High. Cross publication and read frequency independently under an age bound. **Retain both controls** |
| 9 · G09 public capability | [AssociationItemIndex](../fixtures/OctreeWorkloads/AssociationItemIndex.cs) nearest ID 1 via reflection, CS0122 by name. Three public occupancy profiles also differ in regional support | Exact predicates, IDs, ordering and explicit unsupported operations | Publish capability examples now. Consider one public object path if demand is demonstrated | Freezing an internal fixture as an API. High. Compile one outside nearest client after any future extraction. **Document gap** |
| 10 · F10 shared research surface | [Source map](evidence/consolidation.1a/sources.tsv) 66 shared files and zero Smoke references in common tests. A green solution cannot certify all labs | Preserve binary contracts, regression, frozen starts and original evidence | Index runnable controls by capability and isolate experimental hosts. Reduce missed checks and duplicate maintenance | Breaking linked symbols or replay. High. Verify one historical command and one current client per boundary. **Retain until independently reproducible** |

### How much work is actually avoidable?

* **Proven unnecessary for a restricted calculation.** When a previously dry exterior has only wall openings, wall transfers bypass the exterior. With zero mass, no roof input and no exterior source, all exterior pair deltas and losses remain zero. The second full-grid update cannot change those physical values. The [existing correction](Sandbox.6D-correction.md) already skips empty temperature reads. Skipping scans must still maintain diagnostics, state shape and publication. The two default working arrays contain 262,144 payload bytes and a published copy another 131,072 by arithmetic. These are neither measured heap savings nor a claim that all exterior work disappears.
* **Possibly avoidable.** Recreating unaffected endpoints, rediscovering incidence, validating identical donor positions, copying directories and publishing whole fields for few readers. Same-shape edges can cross storage boundaries. Many calls to a provider can involve distinct operands. Measure the unique reusable subset.
* **Required today.** Exact sparse-ray proof through earlier gaps, immutable values for retained readers, compatibility at openings, changed receiver support, gross opposing transfers and continued wet exterior transport. Recomputing a flux on an unchanged edge can be essential.
* **Unresolved.** The exact allocation sources of the Compact residual, cost attributable solely to idle evolution, which callers need multi-field simultaneity, and how often a persistent wind graph would pay back. Measure object layout, split setup from advance, audit reader age and count repairs before choosing.

The common foundation could stop at domains, coordinates, bounds, transforms, shapes and basic traversal contracts. Occupancy, object membership, preparation and publication policies are separable responsibilities. Today's independent custom dictionary already demonstrates that the math works without a storage owner. Splitting DLLs has no demonstrated runtime benefit. The main conflicts are local density versus distant skipping, cheaper publication versus fresh observations, and coarse support versus first-transfer fidelity. Test each at equal output and explicit lifetime.

## Twenty direct conclusions

1. **Built.** A usable spatial kernel, several independently operable environmental libraries and extensive numerical and interactive research hosts.
2. **Alignment.** Strong on allocation-independent identity, separate information owners, resolution and observability. Real consumers demonstrate these properties.
3. **Drift.** Whole-room repairs, dense expansion, repeated conversions and executable dependencies weaken proportionality and independent development.
4. **Complexity.** Maintaining ordinary regular faces explicitly and mixing research variants into routine discovery deserve the closest scrutiny.
5. **Overlooked controls.** Dry zero state, sorted profile joins, small accessor windows, interval sweeps and replaceable boundary strips complement ordinary chunks.
6. **Earned complexity.** Keep direct signed addressing, held occupancy snapshots, partitioned roots under sparse edits, native uniform edits, long-distance proof, normalized strength reuse and compatible carrier correction in their demonstrated scopes.
7. **Duplication.** Shared shelter code, projection hosts, support reconstruction, geometrical mapping and repeated sampling. Some duplication preserves different units, boundary laws and independent oracles.
8. **Real guarantees.** Stable acquisition, exact or explicit unresolved answers, deterministic order, geometry compatibility, conservation, freshness and reproducible edits.
9. **Optional guarantees.** Arbitrary history beyond a current view, cross-field atomic acquisition, change feeds, acceleration indexes and specialized budgets can be opt-in where callers permit. Existing contracts stay intact.
10. **Core leakage.** No required environmental library or solver in Core. Internal experiments, synthetic aggregation, instrumentation and layout variants broaden the maintenance surface.
11. **Environmental dependency.** Direct library dependencies remain light. Balanced-air distribution through thermal research and executable friendship is the clearest avoidable coupling.
12. **Air destination.** A small independent face-balance capability if reuse passes. Keep geometry-specific input adapters and conserved-quantity updates with their owners.
13. **Outside Godot.** Yes for math, custom storage, all public occupancy profiles and individual wind, flow, heat and smoke paths. Public object indexing and standalone projection are missing.
14. **Disposition.** Preserve proofs and controls, refine allocation and local maintenance, consider pure balance extraction and retain superseded variants for reproducible historical comparison.
15. **Competition.** A intact, B selectively simplified, C independent virtual bricks, all challenged by competent conventional chunks.
16. **Potential C gain.** Contiguous local data, compact directional support, implicit interfaces and work proportional to active blocks.
17. **Potential C loss.** Sparse long rays, scattered edits, conversion churn, snapshot pinning or incompatibility with unavailable and mixed support.
18. **First experiments.** Matched ownership and idle baselines, then writable chunks, dry exterior, regular interfaces and producer-certified sample reuse.
19. **Before change.** Freeze all supported methods, ordinary and expanded replays, churn, retained and disabled controls, balanced and raw transport, error gates, costs and reader demand.
20. **Ready for 1B?** Yes for independent review and subsequent baseline planning. No fresh baseline has been collected. Execution requires separate authorization.

## Verification and reproducibility

Started on Windows 10 Pro 10.0.19045, Ryzen 7 7800X3D, 32,663,180 KiB RAM, .NET SDK 11.0.101, runtime 11.0.1, Godot.NET.Sdk 4.7.2. Release solution, separate Release Fire and Debug Viewer built cleanly. Release console tests passed 176/176. These checks exclude visual replay. No new performance campaign or physics work.

In a separate checkout at the reviewed audit revision, from its root with prerequisites available, run the following command.

```powershell
./scripts/Consolidation1A/Run.ps1 -Output artifacts/audit1a/replay
```

[Run](../scripts/Consolidation1A/Run.ps1) checks the baseline paths and rebuilds. [Inventory](../scripts/Consolidation1A/Inventory/Program.cs) joins the baseline Git tree to portable PDBs, project XML and assembly metadata. [Archive](../scripts/Consolidation1A/Archive.ps1) selects original rows and recomputes denominators. [Clients](../scripts/Consolidation1A/Clients.ps1) isolates each trial. Compare semantic outcomes, normalized paths, tables and counts. Runtime byte counts, log encoding and metadata order may vary. A fresh output directory is required.

Budget used here was eleven successful client processes (nine public, two reflective) and one intentionally rejected compilation, counted as all twelve checks. Two targeted structural analyses covered compiled inventory and archived arithmetic. Even counting PDF inspection separately stays within four. Zero Godot launches. Existing build and correctness commands are separate. No production implementation, default, original report or frozen dataset changed. Stop for review.
