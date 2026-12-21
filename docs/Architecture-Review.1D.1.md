# Architecture Review.1D.1 · Supported material acquisition

20 December 2026 · [Decision criteria](Architecture-Review.1D.1-plan.md) · [Timing correction](Architecture-Review.1D.1-confirmation.md) · [Performance](Architecture-Review.1D.1-performance.md) · [Evidence](evidence/architecture.1d.1/)

**Retain B.** Public mixed enumeration cut the complete editable workshop from 1,916.38 to 1,609.67 µs, with historical replays down 11.71–12.11%. The further 2.39% workshop saving from a direct Compact word falls below the incremental gate. All three complete targets passed for B, none did for C over B. Keep A as the historical control and compatibility fallback.

## Boundary and implementation

The only runtime diff from c7cff42 is 24 added lines in [RoomHeat](../src/Spatial.Thermal/RoomHeat.cs). This is an internal editable thermal research path. Windward owns a separate implementation. Core and Next remain independent. No solver arithmetic, public or internal contract, fields, lifetime obligations, package, project reference or friend list changed.

One private helper reconstructs mixed blocks through [OccupancyView](../src/Spatial.Core/OccupancyView.cs). Classify first. A non-complete result or unknown occupancy rejects the block. Known empty and full return constant masks, including inherited Uniform regions. Unwritten air outside resident content remains known empty in these worlds. Nonresident authority is unavailable. A mixed reader advertising SupportsRegionalCells copies occupied coordinates, requires IsExact (complete without unavailable coverage), and checks each relative axis before setting a bit. Traversal order is irrelevant. A work stop or short buffer is never interpreted as a partial material, and unsupported enumeration takes the original exact 64-point path. The private caller supplies the full 64 slots and uses the default work budget.

Lean needs that fallback, including through ray recordings. Recordings delegate capability and read operations to the underlying reader. The WSVT recording is an experimental compatibility check. The LOCAL_LAYOUTS guard preserves historical transformed consolidation clients whose substituted types lack today's capability or require another block size. The original classification expression remains intact for their source generators. This costs a second address resolution on mixed copies and retains two ways of forming the same bits. Keep both paths under the same physical oracle. Do not change the old 1C hash checks to accommodate this source.

Classes still counts classification calls and Reads counts individual point reads. A mixed Compact root now contributes one class and zero point reads plus a regional copy. There is no new runtime copy counter. The old point count divided by 64 gives the matched number of copies on known Compact tapes. Geometry work is still performed.

## Material coordinates

* RoomPoint uses signed Int32 quarter-metre ticks. Both constructor limits must be multiples of 16 in all axes, with strictly positive half-open extent. Roots advance by 16. Divide aligned coordinates by four exactly, including negatives. For origin o in finest cells the query covers [o,o+4) in each axis at MaxDepth−2. It reads exactly the root, including either side of zero and seams as separate blocks. It needs no neighbour support. Contacts and airflow have their own support.
* The physical mapping requires one metre per finest occupancy cell on all three axes. The historical code accepts other pitches as indices. The anisotropic regression preserves this legacy interpretation and provides no physical resampling. A lattice needs depth at least two for this address and Core limits depth to 30. Invalid depths, invalid views and unaligned room limits fail at their respective boundaries. The private reader assumes aligned callers.
* Aligned acquisition origins range from −2,147,483,648 to 2,147,483,632 ticks, or −536,870,912 to 536,870,908 cells. Last occupied index at most 536,870,911. All endpoints fit long and lie inside Core's [−2⁵¹,2⁵¹) range. Subtract in long, require 0…3, then shift by x+4y+16z in 0…63. This tests the private read at both extremes. A complete room still needs a representable exclusive upper tick and safe neighbour arithmetic. No new extreme simulation guarantee.
* [Direct C](../experiments/Architecture.1C/Compact.cs) uses the internal Compact visitor on a checked aligned box, clips homogeneous solids and permutes both terminal words separately. Set gap bits indicate unavailable cells. The [permutation](../experiments/Architecture.1B/Math.cs) moves 56 positions. The proofs exercise every one-hot occupied and missing position, including synthetic fine terminal gaps where native writers cannot express them. Uniform supports real individual fine holes. Compact and Lean also exercise unavailable blocks. The public copy needs no Morton assumptions.

## Thermal invariants

Replacement materializes the entire mask array before clearing endpoints or flow, changing geometry, splitting or replacing leaves, updating imported/exported energy or rebuilding. Invalid acquisition can advance diagnostic counters. It cannot partially commit geometry, ledgers or topology. This is an acquisition failure guarantee. The implementation adds no transaction around arbitrary failures later in reconciliation. The implicit-air fixture continues to prohibit replacement.

[Binding](../src/Spatial.Thermal/RoomInterfaces.cs) checks SharesPublicationWith, bounds, closed background, route endpoints and pitch. Matching revisions on independent writers are insufficient. Even equal local masks after remote publication do not establish identity. Successful replacement clears bindings. Held views retain their own samples. The test rejects a changed first root with a last-root hole, binds the original, advances, repairs, cancels, publishes remotely and continues. Existing material capacity, source order, refinement, merges, stability and contact formation are unchanged.

The [permanent suite](../tests/RoomHeat.Materials/Program.cs) calls the actual private method through a bound delegate in an opt-in test executable using the existing test identity. It independently reconstructs expected physical bits, including 4,096 seeded random masks per supported profile, constants, sparse, dense, surface, alternating, translations, concurrent historic readers, insufficient capacity and zero work. It checks inherited 4096 m coverage with a single hole in a 4 m request. [Before](evidence/architecture.1d.1/before-tests.txt) and [after](evidence/architecture.1d.1/tests.txt) have separate expected read counts.

The 1C [capture](../experiments/Architecture.1C/Log.cs) compares ordered contact identities, rates, masks, cells, activity, material, temperatures, capacities, energy terms, stability and advancement using exact integers and IEEE bits. It resamples held histories. Across 5,448 captured stages on 205 case/lane combinations, no match failed. Separate proofs check 35,532 mask cases, 99 workshop publications and 2,673 historical roots. In **proof and diagnostic JSON** A always means the installed DLL under test, Clone the copied original, B the frozen public copy. In **timing CSV** A and B are the old and new installed DLLs. See the performance report for the mapping.

## Why leave Core alone

C needs privileged access to TreeSnapshot.ReadRegion. Its measured traversal is a useful upper opportunity for this implementation. A supported operation would also need an alignment contract, explicit known versus gap polarity, inherited coverage, budget accounting, range failures, immutable publication behavior, wrapper forwarding, unsupported profile semantics and separate proofs. Adding a friend or a Compact-only public method would export those obligations. Next's native word remains an independent comparison. Switching ownership for it adds conversion and deployment obligations. Neither is warranted here.

There is real duplicated demand. [RefinedThermalField.ReadMask](../src/Spatial.Thermal/RefinedThermalField.cs) also needs a linear word. It validates metre pitch and its own grid bounds, tracks inspection work and participates in a different change and publication path. It has no measured benefit from a new API yet. The Smoke consumers inspected use separate support including individual emitter and opening checks. No second migrated consumer, new shared helper or mandatory math library. Revisit direct access only with matched evidence across real clients and compatible semantics.

## What an edit actually changes

[Recheck](evidence/architecture.1d.1/recheck.txt) confirms eight workshop replacements requesting 216 acquisitions over 27 roots after construction. Changed masks by edit were 1, 1, 1, 1, 0, 1, 1, 2. The fifth edit places then removes the same cell. Stage 9 still increments rebuilds and reconstructs 4,752 contacts. The old H experiment fetched one of 64 requested masks for the localized edit. It still processed 190 leaves and 502 contacts. There is no localized reconciliation here.

An edit request may cancel or leave writer state unchanged. A publication can still be acquired and its actual identity must be checked. A different publication may preserve every local mask yet change remote support or a dependent observation. A mask change can affect material and capacity without requiring a different subdivision. A topology change can also result from thermal refinement alone. Airflow rebinding depends on publication and route compatibility. The numerical clock, source schedule and prior energy determine advancement. Neither a dirty flag nor equal masks can substitute for these decisions.

Carry this distinction to EF.4D. [5C](Sandbox.5C.md) qualified predictive refinement on its fixtures. [5C-L](Sandbox.5C-L.md) L1 saved about 11.2–11.6% while retention grew from about 1.73 to 3.81 MB and elapsed locality remained unresolved. [5D](Sandbox.5D.md) D2 saved about 13.6–14.6% on the target, while D0 remains useful for dense face demand. Future locality work must include rebuild, invalidation, retained state and complete demand. No cache, scheduler or topology change is part of 1D.1.

## Verification and rollback

[Verification extracts](evidence/architecture.1d.1/verification.txt) include runtime and stock Release builds with zero warnings and errors, 190/190 groups in ordinary and full verification, Next proof and concurrent runs, public binary consumers, 1A characterization and 1B mathematical controls. [Inventory](evidence/architecture.1d.1/inventory.txt) compares reflected exported types and declared public members, references and friends against the original DLL. Identical inventories and a private-only diff support binary compatibility. The public Thermal client loaded only Core and Thermal. No public usage example changed.

The identical precompiled internal client ran in the [pinned](evidence/architecture.1d.1/rollback.txt), [clean pre-change](evidence/architecture.1d.1/before.txt) and [integrated](evidence/architecture.1d.1/client.txt) directories. Only the client, Core and Thermal DLLs were present. Each produced 134 cells, three advances, 1,542,000 J, 20 J input, 0 J imported, 3,020 J exported and zero residual. The new mask test executable also passed against the original DLLs with argument `original`. Roll back just the RoomHeat.cs patch of e92fead if necessary. The pinned worktree demonstrates the original runs independently without any runtime switch. Preserve evidence when reverting.

## Reproduction from the architecture worktree

Use Windows PowerShell and SDK 11.0.101. Use a fresh sibling path when the pinned tree does not already exist. Preserve Windows checkout line endings for the original source hashes. Build 1C only on the clean pinned checkout. Do not run its source transformer against modified HEAD.

```powershell
git worktree add --detach ../ar1d1-control c7cff42
Push-Location ../ar1d1-control
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Architecture.1C/Build.ps1
dotnet artifacts/ar1c/build/bin/Release/net11.0/Spatial.Benchmarks.dll > artifacts/ar1c/proof.log
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Architecture.1C/Rollback.ps1
Pop-Location

dotnet build eng/SpatialLab.Runtime.slnx -c Release
dotnet build SpatialLab.slnx -c Release
dotnet run -c Release --project tests/RoomHeat.Materials
dotnet run -c Release --project tests/RoomHeat.Materials -- inventory
dotnet run -c Release --project tests/Architecture.Review
dotnet run -c Release --project experiments/Architecture.1B/Check
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Output artifacts/local/ordinary
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Full -Output artifacts/local/full

$lab='experiments/Architecture.1D.1'
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Compare.ps1" -Control ../ar1d1-control -Output artifacts/local/primary -Measure
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Compare.ps1" -Control ../ar1d1-control -Output artifacts/local/confirm -Measure -Confirm
dotnet build "$lab/Compare.csproj" -c Release -p:Retention=true
dotnet "$lab/bin/Release/net11.0/Spatial.Benchmarks.dll"
```

Use fresh output directories. For the exact before-proof use a separate worktree at dbced6a next to the control, run Compare.ps1 without -Measure there and pass its check.jsonl path to Recheck.ps1 via -Before. Run Recheck.ps1 from the reviewed tree. Its -Control argument is the pinned proof.log file. It recomputes 1C medians and checks 609 serialized records per run, excluding clocks and read counts. The archive records two final bindings. Commit f77ab07 forced an additional fresh binding after rejection, so the script explicitly accounts for that one archived counter difference. All three live proofs agree on three. No archived data or original integrity checks changed.

Stop for independent review. [Provisional next work](../PROJECT_MEMORY/FUTURE_RESEARCH.md#architecture-review) remains unstarted.
