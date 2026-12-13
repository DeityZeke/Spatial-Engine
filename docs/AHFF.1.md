# AHFF.1 · Sparse local flow

AHFF.1 adds exact additive residuals and absolute overrides to an independently owned prevailing field. The headless API supports immutable edits and retained views, point and bulk sampling, and bounded inspection. The Godot **AHFF → Local Operations** laboratory edits the same representation. AHFF.1 is ready for review.

The frozen starting commit is `c03e9457ebef5b7e76683a35f29957ededaa3faa`. All **127** Release test groups passed, including five new local-flow groups. **168** primary workers produced **178** deterministic proofs. **54** workers paired AHFF.0 and current builds with **57** matching proofs. The R2.4 baseline is `41d61ef68b8f65d84a808f4c0350c18163cbb2bf`. [Validation](evidence/ahff.1/validation.json) · [Independent integration](evidence/ahff.1/independent-flow.json)

## Spatial ownership and storage

`LocalFlowField` wraps a `FlowField`. An empty local view stores the configuration and has zero directory, branch and operation backing. Point and bulk reads delegate to the prevailing field. Once populated, a sparse directory maps each affected owner to its immutable local tree. It stores a 24 B signed logical key per owner. The root and subdivision coordinates are derived from the key and configured depth. A 64-bit mask selects packed nonempty hash buckets and each bucket stores a sorted array of owner entries. The design uses the same partitioning lesson as the R1 root directory. Edit cost includes replacing the packed reference table and each touched bucket. Untouched bucket arrays remain shared.

One logical level corresponds to one octree level, so every depth through 30 is directly addressable. Each node has a child mask and a packed array of present child links. Routing nodes carry no velocity payload. Explicit nodes carry one operation kind and one Float3 value. Terminal nodes have no child array. A broad operation covers all implicit descendants by inheritance. Empty branches and owners disappear after removal. The implementation retains one routing node per traversed intermediate level on a singleton path. Wide64, path compression, packed arithmetic and alternative owner directories remain research candidates. [Implementation](../src/Spatial.Flow/LocalFlowField.cs) · [Directory](../src/Spatial.Flow/LocalFlowDirectory.cs)

Every operation resolves to an owner through the AHFF.0 residual validator. A valid operation matches or refines the owner and fits the configured maximum depth. An owner finer than the prevailing backing sees a constant prevailing value throughout its cell, so final mutation validation samples that prevailing value once and walks the affected owner's tree. The consumer depth independently selects a logical center for `Evaluate`. Positions and centers respect existing signed, anisotropic, half-open coverage.

## Exact operation semantics

Start with the prevailing velocity and apply matching operations in coarse-to-fine order. Each additive step performs a Float32 addition independently on each component. The rounded result becomes the next inherited value. For example, adding 1 to 16,777,216 in Float32 and then subtracting 16,777,216 yields zero under this contract. An absolute step supplies its stored Float3 components directly, including signed zero. All materialized intermediate velocities must be finite. A set rejects nonfinite inputs. An edit or prevailing replacement that creates a nonfinite intermediate throws before returning a new view. Batched edits apply in input order and validate the final owner trees, so a later edit can replace an intermediate staged operation.

| Authored sequence | Result starting from (10, 0, 0) |
|---|---|
| Inherit | (10, 0, 0) |
| Owner delta (−2, 0, 0) | (8, 0, 0) throughout that owner unless refined |
| Finer delta (−3, 0, 0) | (5, 0, 0) where both deltas apply |
| Finer absolute (0, 0, 4), then delta (0, −1, 0) | (0, −1, 4) on that path |
| Absolute (0, 0, 0) | Explicit calm |
| Change the owner delta to (+1, 0, 0) | The additive child becomes (8, 0, 0). The absolute branch and its finer delta keep their values. |
| Remove the absolute operation | Its finer delta stays and now uses the restored incoming flow. |
| Clear the child subtree | All operations in the subtree disappear. The owner delta still applies there. |
| Replace prevailing (10, 0, 0) with (15, 0, 0) | Additive branches follow the increase. Absolute branches keep their authored starting values. |

Repeated sets replace the operation at their address. A zero delta remains authored and an absolute value equal to the current prevailing value remains authoritative. Compatible prevailing replacement shares the local tree, checks each populated owner against coverage and maximum depth, and revalidates inherited values. It requires the same lattice instance. A different ownership depth is accepted while the local directory is empty. Populated ownership changes require migration. Changing only consumer depth shares the entire local backing. [Public quick start](AHFF-Residuals-QuickStart.md)

## Complete sampling cost

Canonical medians below are rounded. Scalar measurements include address or position validation and a result checksum. Bulk measurements produce and hash every result. The nested comparison repeats a point that meets five inherited operations, including an absolute step and later deltas. The dense control stores equivalent absolute velocities for the bounded 64³ root.

| Fixture, 10,000 observations | Scalar position | Position batch |
|---|---:|---:|
| Prevailing alone | ~19 ns | ~0.16 ms |
| Empty local wrapper | ~21 ns | ~0.16 ms |
| Owner miss in a populated directory | ~48 ns | ~0.42 ms |
| Owner-level additive | ~58 ns | ~0.49 ms |
| Owner-level absolute | ~42 ns | ~0.35 ms |
| Fine residual at depth 6 | ~65 ns | ~0.60 ms |
| Sparse depth-30 residual | ~114 ns | ~1.01 ms |
| Nested operations | ~65 ns | ~0.59 ms |
| Matched dense nested control | ~19 ns | ~0.16 ms |

An owner-level absolute supplies the starting velocity directly after coverage and owner validation. Deeper absolute values use the same one-pass traversal and replace the incoming value when encountered. Bounded owner misses still perform quantization, directory lookup and a prevailing read. The empty wrapper adds little query time and construction allocates 120 B for the wrapper itself. Sample costs vary with access pattern. Coherent and shuffled controls, batch sizes from 64 through 100,000 and the separate tiered-PGO screen are in the evidence. [Sampling plot](evidence/ahff.1/sample-paths.png) · [Medians and worker ranges](evidence/ahff.1/canonical.csv) · [Runtime screen](evidence/ahff.1/runtime.csv)

`LocalFlowIndex` is a 24 B optional prepared observation of the resolved velocity for one immutable view. A read checks identity. The consumer must relocate if a different cell may apply, and establish a new observation after replacement. In the 10,000-observation nested case, reading prepared results took about **0.018 ms**. Preparation plus one read took about **0.67 ms**, versus **0.59 ms** directly. The context pays for itself through reuse in this fixture. At 10,000 observations, the context buffer adds 240,000 B and the caller output adds 120,000 B.

The authored river and waterfall replay uses the same periodic tracer integration for sparse and dense fields. After eight steps every final tracer position matched the independently authored oracle. For 10,000 tracers, the sparse and dense paths took about **0.56 ms and 0.40 ms per step**. At 100,000, they took about **5.6 ms and 4.1 ms**. The separate prevailing-only control took about 0.29 ms and 2.9 ms, respectively, and produced different trajectories. These are static authored velocity workloads. Four independent consumers also sampled current and held compositions at independent depths. For 5.12 million observations they took approximately **123 ms wall time** and **484 ms process CPU time**, with zero managed allocation inside the reader loops. The test suite separately includes serialized publication of replacements while readers retain old views.

## Backing and density

| Fixture | Owners | Routing / operation nodes | Raw local payload | Approximate managed live backing |
|---|---:|---:|---:|---:|
| One root-wide operation, depth limit 30 | 1 | 0 / 1 | 62 B | 288 B |
| One isolated operation at depth 8 | 1 | 8 / 1 | 134 B | 800 B |
| 64 clustered operations | 1 | 27 / 64 | 1,691 B | 5,040 B |
| 64 scattered operations | 64 | 384 / 64 | 6,736 B | 30,680 B |
| 65,536 clustered operations | 1 | 9,375 / 65,536 | 1.46 MiB | 3.57 MiB |
| 65,536 scattered operations | 65,536 | 393,216 / 65,536 | 6.25 MiB | 28.50 MiB |

Raw payload counts owner keys, directory masks and references, child masks and references, and exact operation kinds and vectors. A single root-wide operation has 13 B of authored operation data, 1 B of child mask, 24 B of owner key and 24 B of directory indexing. Its one record covers up to `2^90` logical leaves. The measured 288 B includes the view, descriptors, managed array headers and alignment. An isolated eight-level chain adds 512 B live, about 64 B per additional routing node plus one-element child array. At the 65,536-operation scale the clustered fixture averages roughly 57 B live per operation and the scattered fixture roughly 456 B. The latter pays for one owner and six routing nodes per operation.

The backing report records raw element counts, measured first-build allocation, retained-copy managed heap deltas, authored input bytes and whole worker peak working set. Managed live measurements include the local view and local backing but share the already existing prevailing source. Bucket and child arrays allocate exactly their active capacities. Construction also allocates staging dictionaries, merge scratch and transient versions of rewritten paths. The 65,536 clustered build allocated about **44.2 MiB** to retain **3.57 MiB**. The raw campaign separates first-build timings, which include first-call runtime work.

The 4,096-cell density control measures equivalent sampled velocities across one owner. At 64 authored leaves, the sparse tree used about **12.1 kB live** versus **49.5 kB** dense. At 1,024 leaves it used **85.3 kB** live and the dense copy stayed near **49.5 kB**. The observed live-memory crossover lies between **1.6% and 25%** authored density in this data. At 100% the sparse tree reached **234 kB** live and cost roughly **1.1 ms** to build, while the dense backing cost about **0.024 ms** to copy from a caller-prepared array. Dense copying excludes baking the final velocities. Dense data in this control represents the current resolved field. Preserving authored operation intent under later edits would require additional data or reconstruction. [Backing breakdown](evidence/ahff.1/backing.csv) · [Density plot](evidence/ahff.1/density-backing.png)

## Edits and retained views

The 1,024-operation replacement scene has 16 populated owners, each with 64 operations. Each measured variant edits the same operation and checks both a changed sample and a retained sample. Before timing, the benchmark compared every authored position across all three implementations and verified one through eight held versions.

| Replacement | Wall time | Managed bytes allocated |
|---|---:|---:|
| Rebuild all 1,024 operations | 160 µs | 478,368 B |
| Rebuild the affected 64-operation owner | 17.3 µs | 30,408 B |
| Replace the affected path | 0.90 µs | 1,200 B |
| Change the prevailing source | 4.7 µs | 120 B for the new view |

Path replacement copies a bucket and the changed path. Validation scans the affected owner's full hierarchy. The current and held view together have **26,948 B** of unique local payload after path replacement, versus **53,264 B** after complete reconstruction. The old view alone has **26,632 B**. Holding eight previous path versions plus the latest used **29,160 B** of unique local payload. The measured managed-live addition was about **7.0 kB** over the shared starting view. Full reconstruction added about **75.8 kB** with one held version. Insertion, last-operation removal, parent modification and subtree clearing have separate rows. Source replacement scans every affected owner for inherited-value validity and shares all local backing. [Replacement plot](evidence/ahff.1/localized-edits.png) · [Unique backing across retained views](evidence/ahff.1/retained-views.csv)

## Verification and next review

Deterministic tests cover signed half-open seams, odd depths, extremes at depth 30, exact rounding and cancellation, signed zero, invalid inputs and overflow. A list-based oracle compares randomized add, replace, remove and clear batches across nine versions. The independent headless example builds using both project references and the two Release DLLs. The integration script compiles the exact residual quick-start listing. The Godot laboratory exposes owner, residual, edit and consumer depths, independent display resolution, and the applicable operation sequence at a selected point. It preserves the Prevailing and Wind views and shows the static velocity and held-view differences. [Nested additions](evidence/ahff.1/viewer-nested.png) · [Absolute calm](evidence/ahff.1/viewer-calm.png) · [Held comparison](evidence/ahff.1/viewer-replacement.png) · [River and waterfall](evidence/ahff.1/viewer-river.png)

The frozen AHFF.0 controls match uniform, factorized and full sampling, compact encodings, contextual observations and ownership. Occupancy, ordinary wind and integrated wind controls also match. Core, Wind and the earlier frozen evidence retain identical tracked contents. Timing differences between the source-identical builds are reported as observed. [Paired frozen results](evidence/ahff.1/frozen-controls.csv)

The smallest useful AHFF.2 experiment is exact compression of single-child routing paths bounded by explicit operations. Isolated cases show that routing and child links dominate the cost of a deep value. Establish identical retained and future-edit semantics for split, remove and reattach before considering sibling merges. Keep absolute equality separate from inheritance and preserve the per-step rounding rule for additive chains. Dense or packed values have distinct crossover points and should be evaluated independently. AHFF.1 stops with static authored flow, a bounded owner-local edit API and managed immutable views.

## Reproduction

The recorded campaign used Windows 10 Pro, an AMD Ryzen 7 7800X3D and .NET SDK 11.0.101. Three rotated separate-process runs capture each canonical case. Separate normal-runtime profiles use tiered PGO. The archives retain source SHA-256 identities, proofs, raw timing distributions, allocation, resident backing and worker working sets. [Primary archive](evidence/ahff.1/ahff.1-workers.json.gz) · [Frozen archive](evidence/ahff.1/ahff.1-frozen.json.gz)

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
Set-ExecutionPolicy -Scope Process Bypass -Force
git worktree add --detach artifacts/frozen-ahff1 c03e9457ebef5b7e76683a35f29957ededaa3faa
dotnet build artifacts/frozen-ahff1/benchmarks/Spatial.Benchmarks -c Release
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.1.json -Suite Application,Runtime -Runs 3 -NoBuild -ReportPath artifacts/ahff.1-workers.json
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.1-frozen.json -Suite Application -Runs 3 -NoBuild -FrozenCheckout artifacts/frozen-ahff1 -ReportPath artifacts/ahff.1-frozen.json
./scripts/Check-AHFF0Integration.ps1 -Output artifacts/ahff.1-integration -Guide docs/AHFF-Residuals-QuickStart.md -GuideChecks 7 -RequiredOutput 'PASS independent local flow*'
./scripts/Report-AHFF1.ps1
./scripts/Plot-AHFF1.ps1
./scripts/Check-AHFF1Viewer.ps1
```
