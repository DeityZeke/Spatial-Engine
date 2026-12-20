# EF.4C · Independent providers and prepared observations

[Interactive workshop](evidence/ef.4c/workshop.html) · [Quick start](../examples/Spatial.Observations.Sample/QuickStart.cs) · [Performance and storage](EF.4C-performance.md) · [Complete tables](evidence/ef.4c/results.md) · [Plan](EF.4C-plan.md)

**Implemented for review.** An external consumer can discover a provider, keep a validated typed reader and observe changes without republishing spatial metadata. For Survey use direct reads. For thousands of wind reads between changes a shared page earned its construction cost. A coarse page lost the calm exception completely. Keep fidelity and source age visible.

Start was clean main 7daa0dd, including PW.0C.1 for review. EF.4A, EF.4B and PW.0C accepted. No changes to Windward, saves, Compact, Next or solver ownership.

## A consumer's contract

[Spatial.Observations](../src/Spatial.Observations/Spatial.Observations.csproj) is an optional .NET 11 library referencing Spatial.Volumes and transitively Spatial.Objects. No dependency in the reverse direction. The [example](../examples/Spatial.Observations.Sample/) alone also references Spatial.Flow for real AHFF axis data. No reflection, service registry, mandatory cache or engine host in the sample path.

[Public surface](../src/Spatial.Observations/Observation.cs) and [regional preparation](../src/Spatial.Observations/Region.cs)

| Type | Responsibility |
|---|---|
| Point | Signed world mm. Half-open containment and checked unit discovery box. Y is up in this application. |
| Quantity&lt;T&gt; | Channel, semantic name and unit in the consumer's vocabulary. Scalar, vector or categorical unmanaged value. No implicit unit conversion. |
| IField&lt;T&gt; | Provider-owned immutable point evaluator. Read directly when coverage and lifetime are already established. |
| Status and Reading&lt;T&gt; | Availability and guarded value. Default means missing. Reading unavailable Value throws. |
| Observation&lt;T&gt; | Immutable bound snapshot retaining one volume record and external field, quantity, identity, source ms, revision and cell guarantee. Validates once for point or span access. |
| Region&lt;T&gt; | Optional whole aligned cells, stored centre readings and reference to their precise source. No automatic preparation or eviction. |

[VolumeView.Instance](../src/Spatial.Volumes/ConnectivityView.cs) is the sole structural addition. One runtime GUID per registry carried through its publications. Restoring the same persistent History twice produces different instances. No archive format change. Bare volume IDs remain local to their registry. Owners must resolve them within the right view.

### Discover, then keep the reader

The public [compiling example](../examples/Spatial.Observations.Sample/QuickStart.cs) starts from an external constant temperature. Resolve queries the full channel candidate count, fetches every matching ID, checks each resource against a supplied list of current snapshots and yields compatible bindings. It allocates during discovery. For a known owner look up its channel key directly and obtain the current snapshot from its owner. For a known provider the whole hot path can be this small.

```csharp
// The owner supplies published, which can be null. The caller holds reader.
var status = reader.Check(view, published, requested, nowMs, maxAgeMs);
if (status == Status.Available)
{
    reader.Read(points, results);           // caller storage
    var one = reader.Read(position);
    if (one.Status == Status.Available) Use(one.Value);
}
```

Check does **not** refresh a reader. Re-resolve after rejection. The provider owner must supply the actual current reference and a compatible immutable field. This reference identifies one publication even when IDs or numerical revisions repeat. Native callers may retain the concrete field. Direct field reads skip registration clipping, freshness checks and discovery. Span reads require enough output before the first write. The reader and sampling timestamp travel with the results, outside the inner loop.

[Workshop.At](../examples/Spatial.Observations.Sample/Workshop.cs) is the single-candidate fast example. It conservatively reports Ambiguous for more than one registered match before exact support checks. The tank example instead enumerates both actual bindings and evaluates support. First registration yields 1.25 m and maximum depth 1.50 m. A user designation without an association contributes nothing. Physical containment always needs applicable geometry. A registration may cover empty space.

### Identity, time and lifetime

* Channel owners assign resource keys, external lifetimes and revisions. Publish a new immutable reader for each change, including replacement at the same key. Keep a lifetime stable while advancing revisions and give replacements a fresh lifetime. A field can back multiple bindings. The owner enforces ordering, unique current association and immutable data. The library cannot detect mutation behind an interface or prevent deliberate reuse of a retired source.
* Current means compatible with the **supplied** publication pair at check time. Check verifies reference, live instance, volume structural stamp, selected channel resource, quantity, effective cell requirement and simulation age. Negative time relative to the source is incompatible. Max age zero requires a matching timestamp. An old published source can be accepted within an explicit age budget. Superseded references always fail current validation. A detached and later identical mapping requires a fresh owner publication if it signifies a new lifetime.
* Geometry stamps conservatively invalidate a volume's readers. Wear without stamp changes and unrelated electrical membership need no refresh. Only the selected key matters for membership. A connection-dependent consumer must also revalidate its own dependencies. [Permissions](../examples/Spatial.Observations.Sample/Openings.cs) re-queries all local channel routes, including blocked paths, after a view change. It compares the full count and sequence using caller scratch. Undersized scratch rejects reuse. Air permissions can remain unchanged after a shape edit. The aperture consumer separately checks the connection structural stamp against its own description.
* Historical means reading an explicitly held immutable pair or copied sample with its original time. A read by itself always reads that snapshot. No fallback to latest when an old source has been released. Holding only the structural view cannot recover numerical state. Owners retire references or clear [tile slots](../examples/Spatial.Observations.Sample/Tiles.cs). Other readers retain their own references. Reclamation is GC-managed.
* One serialized writer can publish a combined immutable pair by volatile reference when joint coherence is required. The concurrency proof uses three readers, 64 rounds, geometry changes, new lifetimes and retained pages. Independent providers have no global transaction guarantee. A caller needing one must retain a matched pair or reject the combination.
* The application save example pairs an EF.4B archive with separate tank JSON via a unique save ID, persistent history, structural revision, scoped owner/key, provider lifetime, revision and source time. It rebuilds a page after load, rejects a wrong save/key, stale future snapshot and sibling registry. This is an in-memory pairing convention for trusted archives. Durability, crash recovery, arbitrary source serialization and historical time indexing remain application concerns.

### Sampling, fidelity and actual coverage

A direct point answer is exact for the declared representation. It carries no general physical accuracy guarantee. A positive CellMm promises both coverage and value are constant within each origin-aligned half-open cell. Zero means point evaluation without a grid guarantee. Consumers request compatible providers explicitly. Resolution comparisons cannot prove the quality of a point model.

A Region samples integer centres (floor half-step for odd steps), then returns the containing cell. It requires aligned bounds within the registration and a checked caller limit. A subdivision of a guaranteed constant cell is exact but yields no additional detail. Other steps or point sources require explicit approximation permission at creation and read. The stricter of source and page detail limits applies. Approximate pages can also misrepresent support. Fall back to the compatible source for critical geometry or report Incompatible. Do not interpolate categories. No generic interpolation, integration or aggregate semantics.

| Fixture | Verified observation |
|---|---|
| [Wind](../examples/Spatial.Observations.Sample/Fields.cs) | Convert workshop mm to local metres in an 8 m cube. Factorized 32-entry shear plus prevailing speed, local additive boost, absolute calm. Exact 250 mm slice matches 1,024 analytical checks. Over those cell centres a permitted 500 mm page had **0.066357 m/s mean vector error, 4.012188 maximum**. The calm cell vanished. |
| Chimney | At (−6000, 1100, −11000) mm the 560 mm bore is air. Conservative 500 mm cell overlaps wall, 250 and 125 mm cells fit. Unknown geometry gives Unverified. Stone to wood preserves occupied support and invalidates material. Removing contributors leaves authored designations. |
| Temperature | Constant and equal layers agree. For a 290–302 K linear profile a uniform 296 K room surrogate differs from 293.3 K at 1.1 m. A room average cannot establish local exposure. |
| Water | Analytical 4 m² flat basin in a larger room. World elevation in metres equals depth here because the floor is zero. Inside and dry is valid zero. Surface contact is unsubmerged. Outside support is unavailable. No basin inference or varying-bottom solver. |
| Pipe | Known port, link and water pathway. External 1,000 L remains during disable. Resume and publish 990 L with the same view. Held pair still reports 1,000 L. |
| Shared opening | In order lower air, upper air, low water, ceiling smoke, light, the illustrative eligibility bits are closed 00000, open 11111, bottom half 10100, top half 01011. Both halves permit all paths structurally. External vertical intervals decide coverage. Neither permission nor a sampled value establishes transfer. |

100 successive updates each to temperature, wind and water in the correctness group used the same registry publication. In the [portable Survey replay](../examples/Spatial.Observations.Sample/Survey.cs) 120 evolution ticks at 60 Hz produced 21 wind and water publications including the initial sample. Two shutter edits alone changed the registry after setup. Fixed probes observed 21 and 5 times. Selected demand was inspected every 50 ms, with 18 page builds, retirement at 1,000 ms and return at 1,300 ms. Compare exact-age rejection to permitted 50 ms delay and inspect the first retained page. The shutter affects light permission alone.

## Capability matrix

| Capability | Implemented | Verified | Limit |
|---|---|---|---|
| Independent providers | Yes | External fields and typed owners | Owner must publish immutable data |
| Multiple providers per quantity | Yes | Two tanks, two selection policies | No shared physical composition rule |
| Spatial discovery | Yes | Signed bounds, ambiguity, empty user overlay | Linear EF.4A scan |
| Known resource | Yes | Volume key, pipe and pathway | Application resolves external owner |
| Native access | Yes | Concrete vs interface | Bypasses registration |
| Prepared binding | Yes | Lifetime, geometry, association | Current reference required |
| Explicit batches | Yes | Matched reads, short output rejection | Caller storage |
| Prepared region | Yes | Exact wind and approximate tank | Aligned uniform cells |
| Lazy preparation | Example | FIFO, pressure and fallback | Single wind layer |
| Independent resolution | Yes | 125/250/500 mm | Fine requests cannot create detail |
| Availability | Yes | Zero, missing, stale, unsupported, history | No implicit fallback |
| Effective coverage | Yes | Bore, basin, shutter | Provider specific |
| Approximation | Yes | Coarse rejection and explicit opt-in | Model quality externally declared |
| Freshness | Yes | 0 and 50 ms budgets | Shared simulation clock |
| Numerical publication | Yes | Unchanged view through source updates | No ordering service |
| Connectivity invalidation | Example | Add/remove link and path, direction, port and volume membership, remote edit | Compare local routes and separate geometry |
| History | Yes | Current, one and eight previous | Held references or copied samples |
| Retirement | Yes | Independent reader and return | No forced reclamation |
| Replacement | Yes | Same key, new lifetime, held old values | Owner assigns incarnation |
| Persistence | Example | Old save, fork, wrong key and reconstruction | Tank only |
| Concurrent readers | Yes | Atomic immutable pair | No universal snapshot |
| Survey compatibility | Portable | Fixed 1/4/16/64/256 probes, four moving body points, selected point, disable, relocation, 24-value ring and 100/500/1,000/5,000 ms intervals | Simplified eight designations, no game integration |

## Verification and reproduction

[Permanent checks](../examples/Spatial.Observations.Sample/Check.cs) run in the ordinary verification lane. 188/188 existing groups, Next proof and concurrent lanes, public samples, 13 observation groups and Survey checks passed. Seeds 341 and 19391 cover 1,000 lifecycle operations each including channel detachment, geometry, motion, retirement and changing sources. The independent DLL build reproduced the same replay. Release runtime and external client builds passed. The HTML was inspected in headless Edge. This is a simulated-time replay, with no rendered benchmark.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1
$sample = 'examples/Spatial.Observations.Sample'
dotnet run -c Release --project $sample -- visual artifacts/ef4c.html
$src = (Resolve-Path "$sample/bin/Release/net11.0").Path
dotnet build $sample -c Release "-p:DllDir=$src" --artifacts-path artifacts/ef4c-client
dotnet artifacts/ef4c-client/bin/Spatial.Observations.Sample/release/Spatial.Observations.Sample.dll
powershell -NoProfile -ExecutionPolicy Bypass -File examples/Spatial.Observations.Sample/Measure.ps1
```

Use a fresh measurement output directory. The script refuses to overwrite workers. Plan 4bfaf99, library and checks efefe92, worker 97d347f, original evidence and warm-up correction 10275aa, corrected evidence and portable replay ede67e9.

## Recommendation for PW × EF Bridge.0

**Start with local air temperature in the workshop.** A small independently owned layered source gives a visible low/high contrast with a scalar read and needs no new game dependency on Flow. It fits the existing signed probes and a player-relative reading. A real wind adapter has strong reuse potential but requires frame conversion, vector presentation and a decision about shelter. A tank is cheap to query but needs a physical basin, inventory persistence and water-specific support rules. Temperature needs a credible independent source, units and an explicit local model. A decorative room label would prove little.

1. Add the optional observation reference in a separately authorized game change. Bind the known main room and one explicit provider resource. Keep the game's 11 authored regions, independent construction pieces and existing occupancy diagnostics. Reuse probe scheduling and compare low/high positions, one unavailable point and a pinned historical value.
2. Translate the selected or body-relative position once to world mm. Acquire the live source, check membership, geometry and age per scheduled batch, then read directly. Show K or explicitly converted °C, coverage, source age, effective model or resolution and a held comparison. On a relevant panel or roof edit reject stale geometry until the owner re-establishes support. Do not infer temperature change from a structural flag.
3. Save the authoritative source separately with a matching world/save identifier, key, lifetime, revision and time. Reconcile construction before rebinding. Missing data must remain unavailable. [SurveyMap.TryLoad](../games/Spatial.PlayableWorld/SurveyMap.cs) currently rejects ports. A volume-only first bridge can retain that guard. Before adding topology, version the sidecar, migrate existing volume-only saves and validate scoped endpoints, ownership, associations, connection geometry and external save pairing. Preserve incompatible originals.
4. Defer activity, selective waking, inter-channel dependencies, feedback and movement reuse to EF.4D. Keep independent solver choices and combined integration for EF.4E. Obstacle block/split influence volumes, larger provider indexes and immutable topology optimizations remain research options. [Roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md).
