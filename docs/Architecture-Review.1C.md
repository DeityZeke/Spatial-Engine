# Architecture Review.1C · RoomHeat material acquisition

20 December 2026 · Implemented for independent review

[Plan](Architecture-Review.1C-plan.md) · [Performance and limits](Architecture-Review.1C-performance.md) · [Offline material inspector](evidence/architecture.1c/room.html) · [Research source](../experiments/Architecture.1C/) · [Verification](evidence/architecture.1c/verification.txt)

**Keep the installed owner. Prioritize one narrowly scoped Compact material operation for review.** An existing internal regional visitor delivered most of the complete gain without replacing the writer. The public enumeration path is a viable mixed-region fallback. The Next mask is a good fit for consumers that already own Next. The evidence does not justify attaching a second occupancy dependency to Thermal, generalizing a reader interface or adding a persistent cache to RoomHeat.

| Timed work | Installed | Public copy | Compact word | Next word |
|---|---:|---:|---:|---:|
| Three-step replay with held geometry, µs | 43.35 | 38.67 | 38.31 | 37.93 |
| Including writers and publication, µs | 44.89 | 40.53 | 39.64 | 38.21 |
| Workshop with eight replacements and ten observations, µs | 1938.46 | 1626.49 | 1566.41 | 1554.65 |
| Static 100-step lifetime, µs | 293.78 | — | 289.21 | 288.82 |

The paired improvement screen passed for all three alternatives on the first three rows versus installed. Next versus the Compact word missed it on those same replays. A cheaper lookup still matters to consumers with other ownership patterns. In particular Next saved 41.56% over installed on the lifecycle that also registered 256 remote cells. The detailed report separates this from fixed local work.

## The operation the solver needs

[RoomHeat](../src/Spatial.Thermal/RoomHeat.cs) consumes a signed quarter-metre root origin aligned to 16 ticks. On the pilot's metre lattice the exact origin o is p / 4 and the request is [o,o+4) on each axis. Each bit x + 4y + 16z describes one cubic metre, matching [RoomPoint.Index](../src/Spatial.Thermal/RoomObservation.cs). Check alignment before division. There is no floor convention hidden in signed truncation. Int32 tick origins round-trip from −2147483648 to 2147483632 in strides of 16. Simulation additionally needs a representable exclusive end and neighbour offsets. The ±2⁵¹ metre domain tests use occupancy only, with the highest legal aligned start 2⁵¹−4. They are outside the thermal address space.

An immutable source observation and an exact request suffice. A general answer can carry two disjoint words, occupied and unavailable, and completion. Zero occupied with all gaps is unknown. Zero with no gaps and complete traversal proves air. RoomHeat can simplify this further to a single occupied word on success if all other outcomes fail closed. The caller retains the source for compatibility and lifetime. A prefix, a known hit, a capacity stop, a budget stop or a missing cell cannot justify material assignment.

* A classifies at MaxDepth−2, immediately returns full or empty, then calls GetCell 64 times for a mixed block. On the historical sequence this is 24 classifications and 256 point reads. The workshop made 243 classifications and 15104 point reads.
* [B](../experiments/Architecture.1C/Compact.cs) keeps both shortcuts, requires exact CopyOccupied, bounds-checks coordinates and ORs bits independent of order. Lean lacks this operation. A fallback must retain the installed capability checks.
* C calls [TreeSnapshot.ReadRegion](../src/Spatial.Core/TreeRegionReader.cs) with a box, accumulates [clipped solid tiles and terminal bits](../src/Spatial.Core/RegionTraversal.cs), checks completion and consistency with HasUnavailable. Resident bounds describe content. Empty space outside them is known air inside the legal domain. Only aligned Compact queries are admitted. A terminal contribution must be based at the requested brick. The visitor unions contributions and handles mixed solid sub-boxes without enumerating points. The existing [1B bit permutation](../experiments/Architecture.1B/Math.cs) converts Morton to linear. WSVT's row masks and recording wrappers are outside C. No direct terminal shortcut was needed.
* [D and E](../experiments/Architecture.1C/Page.cs) use explicit coordinate construction. D reads all 64 points. E takes the disjoint linear pair from [Next.Mask](../src/Spatial.Core.Next/OccupancyView.cs). Its resolved local exposes points only. There is no repeated point demand in E to justify keeping that handle.
* F owns a bounded signed box, 16 B per root per table, writer plus copies on publication. It supports immutable history and gaps but excludes external registrations. G and H [prepare Next pairs](../experiments/Architecture.1C/Preparation.cs) by local index. H tracks staged local cells by root, deduplicates, reuses data for identical Next publications or untouched local support and copies before repair. Missing change knowledge forces a full refresh. These arrays stay private to the research harness and are never mutated after publication.

## What was preserved

[Build.ps1](../experiments/Architecture.1C/Build.ps1) checks the reviewed sources against 138b5e3 and emits [source hashes](evidence/architecture.1c/sources.csv). It uses the already granted Spatial.Benchmarks friend name in a private output tree. No project references that output. The stock run executes the installed RoomHeat and RoomFlow. The generated namespace reuses stock RoomPoint, RoomRoute, RoomCell, RoomView and ThermalMaterial. Only RoomFlow is copied from RoomObservation. The copy replaces occupancy carriers with Page, preserves the original reader in a method and adds dispatch at MaterialMask. It normalizes line endings and suppresses CS0649 on unused copied diagnostic fields. The same [driver](../experiments/Architecture.1C/Trial.cs) is generated with stock aliases and Core arguments. No changes to prediction, source laws, conduction, advection, topology maintenance, stability, merge eligibility or ledger equations.

[Checks](evidence/architecture.1c/check.jsonl) recorded 35532 mask comparisons including 4096 seeded known regions, one-hot occupied and unavailable positions, full, empty, sparse, dense, mixed gaps, signed seams, extreme coordinates, whole-region versus cell writes, invalid budgets, capacity and unsupported readers. Compact can publish unavailable 4³ bricks only. Fine gaps were exercised with D–H and synthesized visitor words. C also passed a clipped two-solid union. Each expected word came from an independent coordinate map. [Additional lifetime checks](../experiments/Architecture.1C/Lifetime.cs) re-read 99 workshop publications and 2673 roots against that map after cancellations, closure, reopening, removals and repeated publication. Unknown-to-known replacement retained old gaps.

Across 5448 captured thermal states including controls, [the differential](../experiments/Architecture.1C/Log.cs) compared exact addresses relative to the room, occupancy, active flags, splits, merges, root and leaf counts, ordered connections, mapped streams, steps and IEEE bits of capacity, energy, temperature, stability, sample results and ledger. VerifyConnections independently recalculates conductance and endpoints on each capture. Held views are sampled again. Source placement and power follow the same commands and are checked through refinement, local energy and subsequent input. A uniform manually refined root crossed the two-second merge hold. No arithmetic tolerance was needed for comparison. Residuals must separately pass the existing solver tolerance.

Historical restoration finished with 134 leaves, seven active, 390 contacts, 20 J input, 3020 J exported, zero imported and boundary energy, 1542000 J stored and zero residual. The 12 m workshop ended at 1728 leaves, 598 active, 4752 contacts and residual 9.31 × 10⁻⁹ J. The shell includes floor, ceiling, window and a two-cell door. The wall panel, window and door edits preserve unaffected heat and exercise heater movement and removal. No atmosphere was simulated in the workshop.

## Ownership and migration

[Bind](../src/Spatial.Thermal/RoomInterfaces.cs) checks bounds, pitch, background semantics, geometry identity and valid endpoints. The experiment uses a balanced two-way pair at 0.05 per route with strength one. Matching revision or masks from another writer failed. A successful Replace clears routes. Stale routes failed and a new observation rebound. Unavailable support in the last root after a change in the first failed before commit. Prior cells, bindings and ledger were unchanged, a fresh bind to the prior publication succeeded and another step reached 30 J input. Diagnostic read counters may advance on rejection. Only unknown-material atomicity was tested.

Compact compares underlying snapshots through SharesPublicationWith. Next compares actual immutable view references. F uses the publication object. G/H retain the Next observation. The [dual experiment](../experiments/Architecture.1C/Shadow.cs) issues a pair after applying the same edit prefix to both owners, checks masks and accepts only that exact pair, including when unrelated writers have equal revisions. Each backend keeps its own no-op semantics. The pairing is a trusted harness record. It establishes no general conversion from arbitrary published views.

A real migration would need a co-published Next route producer, or a maintained mapping from exact source views with coverage validation, retirement and old-reader ownership. Keeping an installed producer would carry its Core dependency and possibly dual geometry costs. The measured single-owner alternative supplies routes directly against its own view. The generated experiment still loads Thermal and Core for shared types and controls. No standalone Next-only Thermal DLL was demonstrated. A Compact implementation could preserve installed identity and use a narrow Core-owned operation. Today Thermal has no general right to call that internal visitor. A supported boundary, capability fallback and deployment test would require a separate decision.

## Reproduce or disconnect

Run from the repository root in Windows PowerShell. Use a fresh output path for every campaign. The recorded primary revision is 49bab8a, the separate diagnostic d84f7f8 and later history assertions f77ab07. Primary binaries were built from the same source immediately before the harness commit. SDK commit metadata can change binary hashes between builds. Each run checks its own deployed dependencies against its stock Release outputs.

~~~powershell
$lab = 'experiments/Architecture.1C'
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Build.ps1"
$dll = 'artifacts/ar1c/build/bin/Release/net11.0/Spatial.Benchmarks.dll'
dotnet $dll
$out = 'artifacts/ar1c/reproduction'
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Measure.ps1" -Output $out
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Summarize.ps1" -Output $out
dotnet $dll diagnose $out
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/View.ps1" -Output $out
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Measure.ps1" -Separate -Output "$out/separate"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Summarize.ps1" -Output "$out/separate"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Rollback.ps1"
~~~

The JSONL counters are roots, leaves, branches, steps, material/source/transfer/fixed splits, merges, rebuilds, contacts, bindings, streams and idle returns. Energy columns are stored, input, imported, exported, boundary, residual, tolerance, stable interval, elapsed simulation seconds, last step and maximum disturbance. Cumulative trace ticks follow RoomHeat.Phase. Requests describe successful acquisitions. Fetched counts native preparation reads. Work JSONL holds separate traversal, rebuild and managed retention diagnostics. The [offline view](evidence/architecture.1c/room.html) embeds actual frames and primary timing data. The gap test is separate from the committed scene.

Rollback means ignoring the private output. [Rollback.ps1](../experiments/Architecture.1C/Rollback.ps1) checks source integrity and runs a separate original-only client. Its three DLLs are the client, Core and Thermal. It reproduced the terminal state and rejection without any candidate. [Checks](evidence/architecture.1c/verification.txt) passed Release builds of eng/SpatialLab.Runtime.slnx and SpatialLab.slnx, both eng/Verify.ps1 modes, 190/190 groups including thermal, Next proofs and concurrency, independent clients, tests/Architecture.Review and experiments/Architecture.1B/Check. No supported deployment, game, archive or ED source changed.

## Proposed review decisions

1. In 1D consider a Compact-owned aligned operation with exact coverage and fallback, or the public mixed-only copy where avoiding new access rights matters more. Retain the stable replay and atomic failure gates. Do not mandate migration on acquisition speed. Keep [1B](Architecture-Review.1B.md) independent assemblies and the opportunities for tested private ray stepping and quarter-metre arithmetic. This pilot reused a bit permutation and exposed only small alignment and indexing formulas. No shared type or DLL is required.
2. Keep cache reuse optional. Revisit for multiple consumers that repeatedly need identical support. EF.4D may study writer-provided changes, version ranges for independent readers, missed-list fallback and separate geometry, connectivity, activity and source dependencies. A root list alone leaves full reconciliation, indexing, seam repair, stability, remapping, export and advancement costs. Preserve [5C-L](Sandbox.5C-L.md) and [5D](Sandbox.5D.md) as distinct controls.
3. RefinedThermalField needs its own scale, partial coverage and capacity reconciliation tests. Smoke requires conservative inventory and aperture history. Wind needs directional shelter and unavailable-ray proof. Flow needs compatible faces, boundary conditions and projection evidence. None inherits a migration result from this binary material query. Consolidation remains closed. ED and Windward can proceed independently. Stop here for review.
