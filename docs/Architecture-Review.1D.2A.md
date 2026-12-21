# Architecture Review.1D.2A · Stationary ray ownership

**Ready for independent review on local main.** Corrected two supported boundary errors, including a silent false hit. Strict geometric verification now passes. The [timing study](Architecture-Review.1D.2A-performance.md) leaves most ray comparisons inconclusive.

[Plan](Architecture-Review.1D.2A-plan.md) · [Reproduction](../experiments/Architecture.1D.2A/README.md) · [Changed results](evidence/architecture.1d.2a/old-proof.csv) · [Verification](evidence/architecture.1d.2a/verification.txt)

Started on clean 27fb83c10aef0995c40647bba5304d9cc91f2c72 containing 1D.2 and ED.1B.2. Plan 8924497 preceded tests 83ab83e and the isolated runtime change 4d00a83. Owner direction fbb60d5 and reproducibility package 226dbe6 are separate. No concurrent tracked changes observed.

## Why the two fixes work

A stationary component has one coordinate throughout a query. For the represented finite double x and positive integer width w, floor(x/w) equals floor(floor(x)/w). Write floor(x) = qw + r where 0 ≤ r < w. Adding the fractional part of x leaves the remainder strictly below w. For w = 2^shift, arithmetic right shift gives exactly q, including negative values. Every relevant integer plane near the supported ±2⁵¹ limit is representable, and the integral floor fits Int64. Both signed zeros yield 0. Even the smallest negative subnormal floors to −1. Dividing the double first could round it to negative zero.

* [Shared stepper](../src/Spatial.Core/CellRayStepper.cs) now uses this rule in ordinary Initial and specialized BeginAxis. It covers prepared signs, Lean and linked Next. [Brick initialization](../src/Spatial.Core/BrickRayTraversal.cs) uses shift 2 on stationary axes. [Root line](../src/Spatial.Core/TreeRootTraversal.cs) uses it for the anchor of skipped spans. The moving component is overwritten by the along-line key. Six historical skip traces had incorrect stationary bounds.
* [Terminal cells](../src/Spatial.Core/BlockRayTraversal.cs) and [experimental axis rows](../src/Spatial.Core/BlockRayExperiment.cs) now subtract the integral minimum from the floored **world** coordinate. Clipping on a stationary axis proves min ≤ x < min + 4. Therefore 0 ≤ floor(x) − min ≤ 3 before narrowing. The row guard remains. Floating subtraction previously rounded across an interior plane or out of the brick. Clamping local 4 would still leave the interior error. An epsilon would move valid represented neighbors.
* Moving initialization, plane corrections, stepping, clipping, crossing order, proof laws, storage and publication are unchanged. The full-axis shortcut already floors the stationary world coordinate, and lattice conversion has its own scaled-zero handling. WSVT and recording use the underlying paths. There is no global change to floating-point arithmetic.

## Public witnesses

The [historical harness](evidence/architecture.1d.2a/historical.txt) passed all its frozen differential hashes and exited 1 under strict geometry. The new checks also independently rejected the old DLLs.

| Stationary coordinate | Required cell | Historical behavior |
|---|---:|---|
| −double.Epsilon | −1 | Original parallel fixture missed in Compact and Uniform. Lean and all three Next modes returned 0. |
| −1e−20 | −1 | All Core profiles threw a range exception for local 4 at minimum −4. Next returned −1. |
| Math.BitDecrement(−1d) | −2 | Rounded local 3 instead of 2. With both occupied all three Core closest queries selected −1. With only −2 occupied all three missed. With only −1 occupied Compact and Lean falsely hit. Uniform correctly missed that alternative. |
| −1e−9, exact zero | −1, 0 | Original controls already correct. |

The extra predecessor witness is confirmed by actual public calls. Next did not reproduce that interior error. Empty alternatives did not create a spurious occupied cell. The tested neighboring planes outside −1 and 0 produced no further public failures. Separate unavailable cases check the actual stationary slab, whether an earlier gap prevents a closest proof and whether a budget stops traversal. Different providers can consume different work to establish the same proof.

## Independent evidence

[Boundaries](../tests/PrivateMath/Boundaries.cs) compares the original coordinate directly with exact slab endpoints. Single-axis and diagonal fixtures use exactly representable moving intervals such as [1,2). Axis permutations, both directions, any and closest, both signed zeros, normal/subnormal neighbors, shifts 0–30, exact planes and their adjacent doubles cover brick and larger boundaries through ±2⁴⁰ and 32 units inside ±2⁵¹. Successive publications test lower-only, upper-only, both and empty, then reread held data. The additional matrix covers 5,808 step checks, 32,562 queries and 18 accelerated root traces. The traces accompany queries and should not be added as separate rays.

The original bounded slab, exhaustive and randomized suite retains 118,212 rays, 65,009 rejected, 151,580 visits and 2,746 specialized axes. It checks clipped starts and exits, ties and interval bits. The 806,400 public comparisons include 403,200 held results, 41,930 nonresident stops, 63,930 budget stops and 19,810 earlier gaps. Invalid input and zero-length controls remain. Quarter-metre checks cover 145,008 ticks and 1,280 child positions with checked Smoke and unchecked Thermal.

**How the historical hashes were reconciled.** Before the runtime change, the new harness captured [raw and independently predicted transcripts](evidence/architecture.1d.2a/pre.txt). In diagnostic mode a second byte stream replaces only the historical incorrect visit coordinates and the separate parallel probe results with oracle answers. All remaining bytes, including moving intervals and unrelated proofs, feed through unchanged. Raw hashes reproduced the old test exactly. Corrected raw hashes match those predictions for steps, queries and unchanged quarter arithmetic. Compare [old](evidence/architecture.1d.2a/old-proof.txt), [new](evidence/architecture.1d.2a/new-proof.txt) and [pinned](evidence/architecture.1d.2a/new-pinned.txt). The original 806,400-case matrix itself had no changed results.

| Inventory group | Rows | Explanation |
|---|---:|---|
| steps | 576 | Incorrect stationary coordinates on 324 original rays |
| parallel | 9 | Six negative subnormal and three brick-range failures in the separate original probes |
| shift | 1,044 | Scaled negative underflow across constructors |
| query | 1,032 | Additional cases, with historical outcomes of 348 misses, 252 hits, 60 unresolved and 372 exceptions |
| trace | 6 | Wrong root skip bounds |
| digest | 2 | Consequences of the changed steps and parallel probes |

The [CSV](evidence/architecture.1d.2a/old-proof.csv) has 2,667 individual differences and two digest differences. Multiple checks can describe one ray. Query differences include Compact 210, Lean 198, Uniform 186, Direct 84, Clip 60, Coarse 60, five experimental options × 36, recorded 36 and root 18. Pre-fix, replayed and pinned historical inventories matched byte for byte. Corrected failures were zero. Default checks now fail immediately, including on unexpected range exceptions. Only diagnostic capture continues to collect differences and it still returns failure. Full verification explicitly requests strict geometry.

## Compatibility and disposition

Both Release solutions built with zero errors or warnings. Ordinary and full verification passed, including 190/190 groups, 38 controls, Next proof (2,847 aligned groups, 3,000 independent rays, 9,216 offset masks) and four concurrency runs of 6,000 revisions each. RoomHeat.Materials passed 4,166 words per profile with four concurrent historical readers, recorded and bare providers, zero mixed allocation, repair and cancellation. Public integration, independent binary, 1A and 1B controls passed. The same compiled occupancy client ran against [old](evidence/architecture.1d.2a/old-client.txt) and [new](evidence/architecture.1d.2a/new-client.txt) DLLs.

[Old](evidence/architecture.1d.2a/old-api.txt) and [new](evidence/architecture.1d.2a/new-api.txt) inventories match outside private stepper details. No public surface, assembly identity, friend or reference changes. [Next](../src/Spatial.Core.Next/Spatial.Core.Next.csproj) still compiles the linked Core stepper with its local types. Source distributions must include that file. The DLLs remain independent. The read-only historical source export exercises rollback without touching main. A runtime revert would reintroduce the failures.

The proof concerns validated stationary components in the existing floating-point environment. These bounded tests cannot establish real-number exactness for arbitrary moving intersections, behavior with subnormals flushed to zero by another host, or timing parity on other machines. Keep the [1D.2 evidence](Architecture-Review.1D.2.md) tied to its revision.

[Owner direction](../PROJECT_MEMORY/ENGINE_DIRECTION.md) targets one ordinary spatial engine with optional, independently useful environmental capabilities. Current consumer requirements and distinct numerical contracts determine what must survive. Recommend [1D.3A](../PROJECT_MEMORY/FUTURE_RESEARCH.md#architecture-review) next for inventory and dependency review only after authorization. Successor migration, extraction, isolation and game integration remain deferred.
