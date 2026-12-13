# AHFF.2A · Exact routing-path compression

The compressed local-flow layout is ready for review as an explicit option for deep sparse workloads. The default constructor retains the explicit AHFF.1 layout. Compression preserves authored operations, exact Float32 composition and immutable editing. In the 65,536-owner scattered fixture, managed live backing fell from **28.50 MiB to 8.00 MiB**. Dense local traversal retained the same live backing and incurred a small read penalty.

The frozen starting commit is `e6972ab57fd3b696291f4ba24955da1e0f663bc5`. All **131** Release correctness groups passed. The primary campaign ran **357** workers with **252** deterministic proofs, including **66** workers from the frozen AHFF.1 binaries. There were **42** additional paired prevailing, occupancy and wind workers. [Validation](evidence/ahff.2a/validation.json) · [Prior checkpoint](AHFF.1.md)

## Representation

Only routing-only levels with one populated child are candidates. Each new descriptor stores three right-aligned unsigned coordinate prefixes and a relative length. The coordinates use up to 30 bits each. The owning cell and the level at which traversal reaches the descriptor supply the signed root, the starting context and the endpoint depth. The descriptor stores one reference to its endpoint. A matching read compares the three shifted coordinates in one depth-qualified test. A mismatch returns the inherited velocity at the start of that path. Branches and authored operations remain physical boundaries.

The coordinate and length fields account for 13 B, with a 16 B aligned prefix value. The referenced descriptor costs about **56 B managed** in the measured runtime, including its object layout and endpoint link. It replaces the explicit routing objects and their single-child arrays. A singleton is naturally one descriptor plus one existing value node. A separate inline singleton format would change owner slots or endpoint layout and remains a candidate for a later checkpoint. The 64-bucket owner directory, its signed keys, operation payloads and child mask layout follow AHFF.1. [Routing implementation](../src/Spatial.Flow/LocalFlowRecords.cs) · [Owner directory](../src/Spatial.Flow/LocalFlowDirectory.cs)

The isolated encoding screen compared coordinate prefixes with packed octants at depths 8 and 30. With prepared values both tested around 1.7–2.1 ns including the benchmark checksum. Scalar packing and comparison took about 10 ns at depth 8 and 34 ns at depth 30. A 32-bit octant code can cover short paths. A full depth-30 octant code needs 90 meaningful bits plus the depth. The selected coordinate layout can compare directly with lattice indices and split with XOR and a leading-bit test. The control used scalar octant packing. Other packed or vectorized encoders remain unmeasured.

R1.7C established the usefulness of deriving prefix positions from an existing root context. R1.7G1, R1.7G2A and R1.7G2B showed why a reader needs separate tests for sparse paths, dense endpoints and ordinary nodes on mixed workloads. This checkpoint carries those controls forward for operation-preserving point queries. [R1.7C](R1.7C.md) · [R1.7G1](R1.7G1.md) · [R1.7G2A](R1.7G2A.md) · [R1.7G2B](R1.7G2B.md)

## Exact edits and future behavior

An edit at a matching destination uses the established operation replacement. An insertion inside a prefix splits at the authored depth. The suffix stays under the inserted operation. A divergent insertion creates a branch at the last common level and keeps both suffixes. An edit below an endpoint keeps its operation as an ancestor. Removal drops only the selected authored operation. Clearing a matching interior subtree removes its whole endpoint branch, and clearing a divergent subtree leaves the view unchanged. When removal leaves one operation-free child, adjacent prefix segments join while keeping their endpoint. A bit-identical repeated set returns the earlier view.

For example, place a delta at depth 3, an absolute value at depth 7, and another delta at depth 12. A point that follows the path through depth 3 and diverges before depth 7 keeps the depth-3 result. A point that reaches depth 7 and diverges before depth 12 keeps the absolute value. Neither path erases a rounding boundary. The validator checks every materialized intermediate component for finiteness and enforces the same configured residual limit, including when a new limit ends inside a prefix.

Tests exercise all singleton depths through 30, signed roots, anisotropic bounds, first and final divergence, ancestor and descendant insertion, removal and clearing through compressed interiors, signed zero, explicit calm and overflow. Both layouts run against the independent list-based edit oracle. A second randomized campaign targets boundaries near related depth-30 paths and checks bit identity of samples, contextual observations, and the depth, kind, authored value and resulting velocity at each applicable operation. Earlier views retain both prefix and endpoint lifetimes, and retired views are eligible for managed reclamation. [Correctness tests](../tests/Spatial.Tests/LocalFlowCompressionTests.cs)

## Sampling and complete workloads

Figures are rounded canonical Release medians. The scalar rows include public validation and a checksum. Bulk rows produce and hash the complete caller-owned output. Matched local fixtures use the AHFF.1 worker from the frozen checkout where available. The standalone path cases use the current explicit control so the fixtures, probes and diagnostic API are shared.

| Sample | Explicit ns | Compressed ns | Physical descriptors, explicit → compressed |
|---|---:|---:|---:|
| Empty wrapper | ~21 | ~21 | 0 → 0 |
| Populated directory, owner miss | ~47 | ~48 | 0 → 0 |
| Owner delta, bounded | ~58 | ~63 | 1 → 1 |
| Owner absolute, bounded | ~42 | ~44 | 1 → 1 |
| Isolated depth-1 hit | ~39 | ~40 | 2 → 2 |
| Isolated depth-8 hit | ~55 | ~40 | 9 → 2 |
| Isolated depth-30 hit | ~108 | ~40 | 31 → 2 |
| Depth-30 first-level miss | ~39 | ~40 | 1 → 1 |
| Depth-30 final-level miss | ~103 | ~40 | 30 → 1 |
| Five adjacent authored operations | ~65 | ~72 | 5 → 5 |
| Shuffled mixed hit and miss | ~48 | ~48 | Work depends on the selected owner |

The depth-30 match takes one tested prefix and skips 30 logical levels with a single link. The final-level miss tests the same prefix and avoids all the later physical nodes. An early miss has little work to save. The existing owner-level absolute shortcut still skips the prevailing read. A deeper absolute still requires prefix membership and may follow authored additions. The populated owner miss has one owner lookup and a prevailing read. The report includes bucket population alongside the observed probe.

At 10,000 requests, the isolated depth-30 positional batch took about **1.03 ms explicit and 0.37 ms compressed**. Established prepared observations in the AHFF.1 deep fixture took about 0.018 ms in either layout. In the same fixture, preparing indices and reading them once took about 0.47 ms compressed, versus about 0.39 ms for direct compressed sampling. Existing contextual indices remain view-bound and optional.

At 100,000 river tracers all final positions matched the dense resolved oracle after the same eight steps. Approximate cost per step was **5.6 ms frozen explicit, 5.5 ms compressed and 4.1 ms dense**. At 10,000 mostly implicit environmental tracers, explicit and compressed took around **0.54–0.55 ms per step**, and the dense resolved control took around **0.39 ms**. The prevailing-only replay has different velocities and serves as a separate cost reference. The runtime screen keeps normal tiering and tiered PGO apart from the canonical comparison.

In the mixed concurrent replay, four readers sampled held and current views at independent depths, producing 5.12 million verified observations. Reader loops allocated zero managed bytes in both layouts. Explicit and compressed took about **122 ms and 125 ms wall time**, and **469 ms and 484 ms process CPU time**. Serial writer replacement with concurrent retained readers is covered by the tests. [Timing distributions](evidence/ahff.2a/canonical.csv) · [Physical reads](evidence/ahff.2a/path-reads.csv) · [Runtime comparison](evidence/ahff.2a/runtime.csv) · [Depth plot](evidence/ahff.2a/depth-lookups.png)

## Backing and allocation

Live values below come from multiple retained-copy heap measurements. The raw payload excludes object headers, array headers, alignment and the shared prevailing source. A root-wide value uses the same **62 B raw / 288 B live** in both layouts. On a one-level path compression increases raw payload from 71 B to 83 B, while live backing falls from 352 B to 344 B after removing the child array. From depth 1 through 30 the isolated compressed fixture stays at 83 B raw and 344 B live.

| Fixture | Routing nodes → nodes plus prefixes | Raw payload, explicit → compressed | Managed live, explicit → compressed |
|---|---:|---:|---:|
| One depth-8 operation | 8 → 0 + 1 | 134 → 83 B | 800 → 344 B |
| One depth-30 operation | 30 → 0 + 1 | 332 → 83 B | 2,208 → 344 B |
| 64 clustered operations | 27 → 23 + 1 | 1,691 → 1,676 B | 5,040 → 4,840 B |
| 64 scattered operations | 384 → 0 + 64 | 6,736 → 4,624 B | 30,680 → 9,688 B |
| 65,536 clustered operations | 9,375 → 9,375 + 0 | 1.46 → 1.46 MiB | 3.57 → 3.57 MiB |
| 65,536 scattered operations | 393,216 → 0 + 65,536 | 6.25 → 4.19 MiB | 28.50 → 8.00 MiB |
| 4,096 dense local operations | 585 → 585 + 0 | 93.18 → 93.18 KiB | 228.71 → 228.71 KiB |

The large scattered fixture retains the same 65,536 authored values and averages about **456 B to 128 B live per owner**. Its directory keeps about **2 MiB** of raw owner keys, links and bucket references in both layouts. The busiest bucket among observed probes held 1,125 entries. Directory lookup and copying become a larger share of residual cost after compression. At 256 evenly placed operations in the 4,096-cell density control, raw sparse payload increases from 8,633 B to 11,705 B, while managed live backing falls from about 33.6 kB to 31.5 kB. The dense resolved reference keeps about 49.5 kB live. At 1,024 explicit leaves both layouts exceed 84 kB live. The dense control preserves current velocities and omits future edit intent.

The large scattered build allocated about **37.1 MiB explicit and 16.6 MiB compressed** and took roughly **53 ms and 30 ms**. Sequential batching builds a compressed path directly when inserting into an empty subtree. Intra-batch changes still rewrite paths in input order. The 65,536 clustered fixture saves temporary allocations even though no prefixes remain in its final tree. The large scattered workers peaked near **417 MiB and 145 MiB** in the second run. Those process peaks include runtime, authored input and retained-copy probes. [Memory detail](evidence/ahff.2a/backing.csv) · [Live backing plot](evidence/ahff.2a/live-backing.png)

## Mutation and retained backing

Depth-30 mutation variants include constructing the replacement and reading its changed location and the earlier view. For the isolated deep path, replacing the destination took about **1.57 µs and 2,536 B** explicitly versus **0.46 µs and 672 B** compressed. Ancestor insertion fell from about 0.97 µs to 0.48 µs. Early and late divergent insertion took roughly 1.59 µs explicitly and 0.48 µs compressed. Recompression from a branch to a singleton fell from roughly 1.66 µs to 0.47 µs. Clearing a matching compressed interior also saved time. A no-op set still allocates 80 B of staging overhead in this run, with zero retained changes.

In the frozen 1,024-operation replacement scene, whole reconstruction took about **158 µs**, owner-local reconstruction **18.0 µs**, and one path replacement **0.95 µs**. Compressed results were roughly **170 µs**, **15.9 µs**, and **0.91 µs**, with allocations of 381,600 B, 24,360 B and 1,128 B. The current explicit path replacement took about 1.0 µs. The shallow fixture shows a whole-rebuild time penalty despite reduced allocation.

Directory bytes and hierarchy bytes are measured in separate diagnostic phases. Validation visits every authored operation in the affected owner. A depth-30 singleton change visits 31 descriptors explicitly and two compressed. At 65,536 clustered operations, both layouts still validate 74,911 physical descriptors, and the complete edit takes around **0.30 ms**. Owner validation consumed about **99.7%** of the instrumented edit at that scale. This fraction uses only the instrumented timing window.

For one retained version in the 1,024-operation case, current plus held unique payload is roughly **26.9 kB** for either layout. Eight held versions plus current take around **29.2 kB** unique, with measured managed additions of roughly **7.0 kB explicit and 6.4 kB compressed** over the starting view. The separate split and recompression replay retained **2,266 B explicit and 783 B compressed** of unique payload across nine views. The extra managed backing over the starting view was about **12.7 kB and 2.9 kB**, respectively. Shared objects are counted once. [Mutation work and phase costs](evidence/ahff.2a/edit-work.csv) · [Retained backing](evidence/ahff.2a/retained-views.csv) · [Split and recompression plot](evidence/ahff.2a/split-edits.png)

## Review and limitations

Keep the candidate opt-in for workloads with long operation-free runs, particularly when owners are scattered. Retain explicit routing for dense or shallow workloads with little physical routing to remove. At 4,096 authored leaves, sampled addresses were approximately 82 ns explicit, 84 ns compressed and 44 ns dense resolved. Short-prefix, nested and mixed read penalties remain visible in the paired measurements. Existing prevailing codecs, Spatial.Core and Spatial.Wind are source-identical to the frozen starting tree. Their observed timing variation is included with the matching proofs. [Layout comparisons](evidence/ahff.2a/layout-pairs.csv) · [Earlier controls](evidence/ahff.2a/frozen-controls.csv)

After review, the smallest AHFF.2B experiment is to measure a compact parent-local child descriptor on the 4,096-cell dense control and sparse forks while keeping the selected prefix representation fixed. Dense workloads pay for branch objects and arrays even when compression removes nothing. Keep directory changes and validity summaries separately measurable. AHFF.2A ends with exact structural compression.

The independent project and two-DLL consumers check depth-30 prefixes, mismatch, split and old-view recompression. Both existing guides compile. The Godot Local Operations laboratory renders the same authored field in either layout, shows both physical traces at the probe and reports the held view after recompression. [Residual guide](AHFF-Residuals-QuickStart.md) · [Independent proof](evidence/ahff.2a/independent-flow.json) · [Explicit route](evidence/ahff.2a/viewer-deep-explicit.png) · [Compressed route](evidence/ahff.2a/viewer-deep.png) · [Mismatch](evidence/ahff.2a/viewer-deep-miss.png) · [Split](evidence/ahff.2a/viewer-split.png) · [Held recompression](evidence/ahff.2a/viewer-recompressed.png)

## Reproduction

The platform was Windows 10 Pro, AMD Ryzen 7 7800X3D, .NET SDK 11.0.101 and Godot 4.7.2 .NET. The archives include the tested source SHA-256 identities, separate-process timings, result proofs and process working-set peaks. [Primary workers](evidence/ahff.2a/ahff.2a-workers.json.gz) · [Earlier-controls workers](evidence/ahff.2a/ahff.2a-frozen.json.gz)

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
Set-ExecutionPolicy -Scope Process Bypass -Force
git worktree add --detach artifacts/frozen-ahff2a e6972ab57fd3b696291f4ba24955da1e0f663bc5
dotnet build artifacts/frozen-ahff2a/benchmarks/Spatial.Benchmarks -c Release
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.2a.json -Suite Application,Runtime -Runs 3 -NoBuild -FrozenCheckout artifacts/frozen-ahff2a -ReportPath artifacts/ahff.2a-workers.json
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.2a-frozen.json -Suite Application -Runs 3 -NoBuild -FrozenCheckout artifacts/frozen-ahff2a -ReportPath artifacts/ahff.2a-frozen.json
./scripts/Check-AHFF0Integration.ps1 -Output artifacts/ahff.2a-integration/residuals -Guide docs/AHFF-Residuals-QuickStart.md -GuideChecks 7 -RequiredOutput 'PASS independent compressed flow*'
./scripts/Check-AHFF0Integration.ps1 -Output artifacts/ahff.2a-integration/prevailing -RequiredOutput 'PASS independent compressed flow*'
./scripts/Report-AHFF1.ps1 -Workers artifacts/ahff.2a-workers.json -Frozen artifacts/ahff.2a-frozen.json -Independent artifacts/ahff.2a-integration/residuals/independent-flow.json -Output docs/evidence/ahff.2a -Scratch artifacts/ahff.2a-report
Copy-Item -LiteralPath artifacts/ahff.2a-integration/prevailing/independent-flow.json -Destination docs/evidence/ahff.2a/independent-prevailing.json
./scripts/Plot-AHFF2A.ps1
./scripts/Check-AHFF2AViewer.ps1
```
