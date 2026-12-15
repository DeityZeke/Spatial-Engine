# Sandbox.1B-M — Residency, density and conventional storage

**Accepted at `fcd137b`.** **Retain Compact as the provisional integrated default.** At 819,200 sparse locations it used 40% less live writer-plus-reader memory than the corrected fixed dictionary. A simple adaptive **frozen reader** used 57% less managed memory than Compact's frozen reader. At equal occupancy, moving cells between bricks could reverse the ranking. There is no matched writable, integrated adaptive result.

The partition correction reduced the interior edit increase by 29% in the matched timing screen. The remaining increase was measurable for both Compact and the corrected dictionary. No consumer blocker emerged. After acceptance, seek separate authorization for the Sandbox.2 doorway experiment.

[Preregistration](Sandbox.1B-M-plan.md) · [Measurements](evidence/sandbox.1b-m/) · [Worker JSON](evidence/sandbox.1b-m/workers/) · [Environment](evidence/sandbox.1b-m/environment.json) · [Verification](evidence/sandbox.1b-m/verification.txt)

## Scope and continuity

Started clean on main at `8e4efb79a0d60fb9c7d7abeff67889f76a742f5d`. [Sandbox.1B](Sandbox.1B.md) is accepted. Across its 33 extent comparisons the finding is **“No detectable material regression at the measured resolution.”** Large worker ranges could obscure meaningful differences. Its 368,119 cells in 8,292 populated 16³ locations averaged 1.08% occupancy, with 0.81% in the remote population. That fixture showed 0.806 versus 4.653 MB of tracked post-edit backing and 3.411 versus 5.658 MB of live managed construction delta for Compact and the original published dictionary. Those 83% and 40% savings describe different ownership and accounting boundaries.

The six registered questions cover sparse scaling, density crossovers, placement, terrain, retention and hash fairness. This study timed **only edits**. It leaves Compact, WSVT, simulation and rendering unchanged. The controls already demonstrated known empty versus unavailable handling, unresolved closest candidates, exact terrain operations and, for the published control, immutable sharing. Compact supplies the broader public contract, work budgets and integrations.

## Q6 · Partition correction and edit costs

The [original selector](../tools/Spatial.Viewer/SandboxChunks.cs) masks the generated GridPoint hash with 255. Remote chunk keys are (512 + 2i, 0, 512 + 4j). For these small positive coordinates the Int64 high halves are zero. The record hash combines even low words with odd multipliers, so only even partitions receive remote keys. The remote set alone used 128 partitions at 8,192 sites. Including the unchanged local population raised this to 144. The corrected selector reuses [RootPartitioning.Index](../src/Spatial.Core/PartitionedRootDirectory.cs) with Hash256, mixing signed axes before extracting eight bits. This changes only the outer index. Both timed dictionary variants have the same selector flag, inner dictionary hash, 256 references, 16³ chunks, coverage support, staging and publication. The historical headless worker explicitly selects legacy hashing. Use the accepted revision for the original full replay.

[Partition distributions](evidence/sandbox.1b-m/hash.png) · [Counts and bytes](evidence/sandbox.1b-m/partitions.csv) · [Edit latency](evidence/sandbox.1b-m/edits.png)

| Remote / total | Mean per partition | Nonempty | Median | Max | Local entries copied | Distributed eight-site copy |
|---|---:|---:|---:|---:|---:|---:|
| 64 / 164 | 0.64 | 83 → 116 | 0 → 0 | 9 → 5 | 9 → 1 | 8 → 16 |
| 1,024 / 1,124 | 4.39 | 144 → 252 | 8 → 4 | 16 → 11 | 16 → 2 | 72 → 37 |
| 8,192 / 8,292 | 32.39 | 144 → 256 | 36 → 32 | 72 → 48 | 72 → 23 | 520 → 262 |

Arrows compare legacy with mixed. Compact matched the mixed counts. Each local trace touches the same one partition, copies 256 root references (2,048 B) and copies 40 B of entry slots per resident in the touched partition. At maximum residency that is 4,928 → 2,968 B including the root, before bucket arrays and wrappers. The dictionary additionally copies one 512 B plane. Compact reported 128 B of changed page payload in the placement probes. The distributed diagnostic staged the final eight shuffled sites and touched eight partitions. At 8,192 sites the two dictionaries wrote 4,096 payload bytes each, with total stage-and-publish allocations of 33,560 → 21,064 B. Compact reported 224 B of payload and allocated 28,168 B. Counts describe copying, not the number of lookups. No isolated lookup timing was performed.

### Matched measurements

Microseconds per validated edit or group including publication, in order of 64 / 1,024 / 8,192 remote sites. Final column gives allocated bytes at the largest level for a single edit / group.

| Configuration | Interior | Render seam | Group of eight | B per operation |
|---|---:|---:|---:|---:|
| Original low byte | .282 / .354 / .809 | .301 / .367 / .803 | .655 / .750 / 1.184 | 7,088 / 7,664 |
| Corrected mixed | .266 / .330 / .641 | .274 / .340 / .633 | .653 / .741 / 1.028 | 4,184 / 4,760 |
| Compact | .748 / .800 / 1.121 | .754 / .818 / 1.115 | 1.508 / 1.596 / 1.901 | 5,720 / 6,432 |

- The interior penalty fell from +.527 to +.375 µs. About 71% remains in this comparison. Compact rose +.373 µs. Allocation increases were +3,432 / +880 / +880 B. All nine within-profile endpoint changes cleared the screen.
- At 8,192 sites mixing saved .168 / .170 / .155 µs (21 / 21 / 13%) and 2,904 B per operation. Smaller-level improvements did not clear the screen. Corrected edits were .481 / .482 / .873 µs faster than Compact at the largest level. Attribution of the remaining growth to lookup, copying, cache or allocation costs individually is unresolved.
- Three independently launched Release processes per cell, rotated order, eight interleaved warm passes then seven measured passes per trace, 4,096 operations per pass. Every batch repeats the original 32-operation trace 128 times. Worker ranges were .48–9.10% of the median. None exceeded the 15% within-worker drift flag. The three interior medians at 8,192 sites ranged .807–.818 legacy, .632–.647 mixed and 1.103–1.134 Compact.
- Require all three paired deltas to agree in sign, >10%, larger than both full worker ranges and >1 µs **per complete batch**. No significance claims. The original 2.49 → 3.67 µs observations stand. Shorter historical warmup and execution order make absolute times across checkpoints incomparable. In corrected 8,192 worker 1, interior warm passes went from 16.052 to 2.710 ms before measured batches of 2.606–2.695 ms.

[Pass data example](evidence/sandbox.1b-m/workers/edit-8192-mixed-1.json) · [Workers](evidence/sandbox.1b-m/edit-workers.csv) · [Medians and ranges](evidence/sandbox.1b-m/edits.csv) · [Deltas and screens](evidence/sandbox.1b-m/edit-comparisons.csv)

## Memory design

[Source and adaptive control](../fixtures/SandboxStorage.cs) · [Ownership scopes and accounting](../benchmarks/Spatial.Benchmarks/StorageMemory.cs) · [Composition](evidence/sandbox.1b-m/fixtures.csv) · [Normalized bytes](evidence/sandbox.1b-m/memory.csv) · [Differences](evidence/sandbox.1b-m/memory-comparisons.csv)

- **M1** is unchanged Compact, Wide64, two-level pages and Hash256. **M2** is the published fixed-plane control with corrected hashing. Both writers stage the same occupied cells in ascending local index order and publish once. Neither allocates unavailable masks in these known-binary fixtures.
- **M3** builds only a final frozen directory with the same keys and mixed partitions. The value is one array reference. Absent means empty, a shared zero-length array means full, sorted ushort indices encode 1–252 cells, and 253–4,095 use a 512 B dense array. With equal 24 B x64 array headers and eight-byte alignment, 253–256 tie dense. Dense wins ties. There is no sparse-hole form. M3 supports point reads, count and exact enumeration only. Its results establish no writer, availability, speed, traversal, rendering or historical capability.
- A reusable 512 B mask streams each chunk. No retained coordinate list. Workers first warm a discarded 256-site case. Each live sample uses a forced blocking compacting full GC, finalizer wait, second equivalent GC and GetTotalMemory(false). Separate non-inlined scopes drop the writer after **B** current ownership, then measure **A** published reader, then drop the graph **E**. For retention, a separate fresh build in the same process measures **C** with eight predecessors and **D** after release before another **E**. Strong references and KeepAlive delimit lifetimes. Accounting and verification buffers fall outside live samples.
- **Tracked** uses the original deduplicated array and reserved slot convention. It includes 44 B per x64 dictionary slot including bucket, 8 B per directory reference, Compact branch and terminal arrays, or dictionary plane and index bytes. Object wrappers, array headers, alignment and unused allocator space are excluded consistently. Used entry slots exclude the bucket. Shared full descriptors have no unique occupancy bytes. The retained root array and inner entry slots still count. **Reader** is the baseline-subtracted frozen live graph including overhead. **Current** adds real retained writer capacity. Allocation during construction measures traffic. Raw GC, committed, LOH, fragmentation, pre-collection process samples and high-water marks provide context and are never added to these totals.
- Primary observations are shown individually. All 12 predefined repeats matched tracked and live reader deltas byte-for-byte, as did applicable current deltas. Absolute post-drop residuals were at most 3,192 B. Use the larger of 16 KiB, 2% of the larger live total and observed repeat ranges as the live comparison floor. This is a single-host screen. [Repeatability](evidence/sandbox.1b-m/repeatability.csv)

## Q1 · Sparse growth

Use only the four Sandbox.1B remote patterns in equal proportions, 1, 27, 64 and 41 cells, no local additions. Mean 33.25 cells per site (0.812%). Signed 1,024,000 × 256,000 × 1,024,000 m bounds contain every site. Maximum **819,200 sites, 27,238,400 cells, 2,252,800 represented 4³ bricks**, including 204,800 full. All three completed. This is the largest tested population.

| Sites | Compact tracked / reader MB | Fixed tracked / reader MB | Adaptive tracked / reader MB |
|---:|---:|---:|---:|
| 8,192 | .880 / 2.983 | 4.698 / 5.256 | 1.048 / 1.307 |
| 81,920 | 8.625 / 29.020 | 46.800 / 52.084 | 10.305 / 12.599 |
| 819,200 | 83.293 / 286.534 | 465.040 / 517.511 | 100.087 / 122.656 |

| 819,200 sites | Tracked / reader B per site | B per cell | B per represented brick | Payload B/site | Current MB | Build allocation MB |
|---|---:|---:|---:|---:|---:|---:|
| Compact | 101.68 / 349.77 | 3.06 / 10.52 | 36.97 / 127.19 | 46.0 | 347.926 | 1,170.398 |
| Fixed | 567.68 / 631.73 | 17.07 / 19.00 | 206.43 / 229.72 | 512.0 | 578.903 | 677.079 |
| Adaptive | 122.18 / 149.73 | 3.67 / 4.50 | 44.43 / 54.45 | 66.5 | — | 163.668 |

MB denotes 1,000,000 B. All use the same 45.610 MB reserved directory (55.68 B/site). Compact saves 82.1% tracked and 44.6% frozen live versus fixed. Against adaptive it still saves 16.8% tracked, yet uses 163.877 MB more live. **The large sparse advantage depends strongly on the fixed plane.** Compact retains 819,200 roots and pages. At this depth 24 branch bytes plus 8 B per represented brick explain its 46 B average payload. Its live-minus-tracked difference is ~248 B/site versus ~64 fixed and ~28 adaptive. [Root metadata](../src/Spatial.Core/SiblingTreeRoot.cs), per-page objects and array headers are substantial. The residual is a measured difference, without exact attribution to individual CLR objects.

The two writers retained 1,395,263 staging slots apiece (~61.392 MB, matching the B−A delta). Compact's staged managed estimate was 478 MB before first publication. First-build working-set high-water observations were 896 / 646 / 195 MB for Compact / fixed / adaptive in round one. These include runtime activity and are lower bounds on peak demand. No construction failure, guard breach or fallback. [Tracked growth](evidence/sandbox.1b-m/residency-Tracked.png) · [Reader growth](evidence/sandbox.1b-m/residency-Reader.png) · [Resource samples](evidence/sandbox.1b-m/resources.csv)

## Q2 and Q3 · Density and placement

8,192 identical signed locations per input. Clustered volumes align to brick boundaries from 64 cells onward. Scattered uses an odd-stride permutation across each 4³ brick for equal population. The one-cell and full endpoints are shared. Each entry below gives **tracked / frozen reader bytes per occupied location**.

| Cells and density | Compact clustered | Compact scattered | Fixed either | Adaptive either |
|---|---:|---:|---:|---:|
| 1 · .0244% | 95 / 352 | same | 575 / 643 | 65 / 99 |
| 64 · 1.5625% | 95 / 352 | 599 / 856 | 575 / 643 | 191 / 219 |
| 256 · 6.25% | 119 / 376 | 599 / 856 | 575 / 643 | 575 / 603 |
| 1,024 · 25% | 215 / 472 | 599 / 856 | 575 / 643 | 575 / 603 |
| 2,048 · 50% | 343 / 600 | 599 / 856 | 575 / 643 | 575 / 603 |
| 4,096 · 100% | 599 / 856 | same | 575 / 643 | 63 / 67 |

**Placement matters.** At 64 occupied cells a single aligned solid brick or one cell in each of 64 bricks gives exactly the same total occupancy. Compact changed from .781 to 4.910 MB tracked (6.29×) and 2.884 to 7.012 MB live (2.43×). In these fixtures its terminal bytes follow represented bricks even for full blocks. A fully occupied location still has 64 terminals. Fixed retains its entire plane. Adaptive avoids that plane for a full location. For the same dense bytes the frozen control also omits the fixed control's chunk wrapper.

| Comparison to Compact | Clustered | Scattered |
|---|---|---|
| Fixed tracked and live | Compact through 50%, fixed at 100%. Bracket 50–100%. | Compact at 1 cell, fixed from 64 onward. Bracket .0244–1.5625%. |
| Adaptive tracked | Adaptive at 1, Compact from 64 through 2,048, adaptive at full. Brackets 1–64 and 2,048–4,096 cells. | Adaptive lower at every sample. |
| Adaptive live | Adaptive at 1 and 64, Compact at 256 and 1,024, unresolved at 2,048, adaptive at full. First bracket 1.5625–6.25%. Raw reversal 50–100%, separated observations span 25–100%. | Adaptive lower at every sample. |

At clustered 50% Compact's 28,072 B live lead over adaptive was below the 98,867 B floor. No precise crossover between samples is inferred. Fixed and adaptive tracked values match at 256, 1,024 and 2,048. The common placement-independent threshold describes their payload only. [Tracked density](evidence/sandbox.1b-m/density-TrackedPerSite.png) · [Live density](evidence/sandbox.1b-m/density-ReaderPerSite.png) · [Conventional controls](evidence/sandbox.1b-m/conventional.png)

## Q4 · Terrain

The [terrain function](../fixtures/SandboxStorage.cs) combines triangle-wave slopes, a 16 m cliff, connected radius-5 tunnels, radius-12 chambers and nine raised hollow structures. Its 512 × 128 × 512 m domain contains 33,554,432 one-metre cells and 1,225,740 exposed faces. **15,975,794 cells occupied**, 47.61% of the domain and 80.06% of populated chunks. Of 8,192 chunks, 3,320 are absent, 1,984 full and 2,888 mixed (356 sparse and 2,532 dense under M3). The 265,316 represented bricks include 232,320 full and 32,996 mixed. [Breakdown](evidence/sandbox.1b-m/terrain.png)

| MB | Directory | Payload | Tracked | Reader | Current | Build allocation |
|---|---:|---:|---:|---:|---:|---:|
| Compact | .333 | 2.239 | 2.572 | 3.852 | 4.222 | 63.098 |
| Fixed | .333 | 2.494 | 2.827 | 3.173 | 3.543 | 4.150 |
| Adaptive | .333 | 1.407 | 1.740 | 1.844 | — | 2.109 |

Here the fixed reader used 17.6% less live memory than Compact despite higher tracked backing. Adaptive used 52.1% less live memory than Compact. Its payload consists of 110,850 B of indices and 2,532 planes. Uniform interiors are favorable for a shared full descriptor. This one terrain cannot establish a universal game-world distribution or the performance of an adaptive writer.

## Q5 · Eight historical predecessors

Eight generations of eight distinct locations. R adds one cell at local (6,6,6) to each selected site. T removes one underground cell at Y=−54. Each generation touches eight partitions. All 64 changes are effective. Exact bytes below distinguish tracked current after editing, tracked union and additional managed C−D. [History plot](evidence/sandbox.1b-m/history.png) · [Raw accounting by repeat](evidence/sandbox.1b-m/history.csv)

| Fixture and writer | Current / released | Union | Extra directory | Extra payload | Extra live |
|---|---:|---:|---:|---:|---:|
| R819200 Compact | 81,652,808 | 92,805,632 | 11,149,880 | 2,944 | 11,185,536 |
| R819200 fixed | 463,399,624 | 474,582,272 | 11,149,880 | 32,768 | 11,189,952 |
| Terrain Compact | 2,553,728 | 2,685,728 | 97,696 | 34,304 | 164,712 |
| Terrain fixed | 2,808,736 | 2,939,200 | 97,696 | 32,768 | 137,768 |

Each publication shares 248 unchanged partitions with its predecessor and all unchanged payloads. Across eight generations R copied 204,754 entries, terrain 1,257. Each retained union adds eight root tables (16,384 B) and 64 versions of touched buckets, including their reserved capacity. Directories explain 99.97% / 99.71% of incremental tracked sparse cost and 74.0% / 74.9% on terrain. Compact reported 1,792 / 32,768 newly written page bytes for R / T. Incremental retention counts **old** unique backing. Shared subarrays and capacity changes can make these values differ. Replacing dictionaries can shrink reserved capacity, which explains the difference from initial current totals. Released backing matched the edited current exactly. No historical latency inference.

## Verification and reproduction

[153/153 Release groups](evidence/sandbox.1b-m/release-tests.txt), zero solution and viewer build errors or warnings. [New checks](../tests/Spatial.Tests/StorageTests.cs) cover original site parity, signed coordinates, density, boundaries, mixed and legacy rollback, gap candidates, isolation, removal, uniform and absent reconstruction and sparse thresholds 251 / 252 / 253 including alignment ties. Public [occupancy](evidence/sandbox.1b-m/independent-integration.json), [wind](evidence/sandbox.1b-m/independent-integrated.json) and [flow](evidence/sandbox.1b-m/independent-flow.json) passed. Original Godot regression passed 27 checks at each of three sizes and 31 graphical checks. All three expanded terrain modes and graphical integrated Compact passed, along with laboratory and active viewer checks. No rendered performance run.

27 timing workers plus 42 primary and 12 repeat memory workers. No replacements. Across 54 memory workers every generated chunk was enumerated into an exact comparison mask, with 542,793,900 occupied cells across checks including repeats, 16,588,800 point checks and 4,608 historical checks. Each input has a common deterministic coordinate and content checksum. Maximum R hash `3B8FF95CC8E94325`. The sparse source has the original remote pattern in increasing site order. Only the terrain verification counts exposed faces. Zero in the other face fields means unmeasured. Input arrays and simulation are absent from retained memory ownership. Normal tiering and timer settings, serial Windows workers, .NET 11.0.1, SDK 11.0.101, Ryzen 7 7800X3D. Require 8 GiB free at launch. Guard 4 GiB private and 6 GiB free with sampled checks, plus a 3 GiB managed limit on memory workers. Largest sampled private usage 962 MB. Zeros in the external peak column mean the worker exited before polling. Committed and working-set observations do not establish leaks or long-term recovery.

Run at the repository root on Windows with an unused output directory. The launcher refuses to overwrite prior evidence. The report script also regenerates the nine figures and tables from the archived workers by passing `-Directory docs/evidence/sandbox.1b-m`. Reuse the [Sandbox.1B verification commands](Sandbox.1B.md#verification-and-reproduction) through the independent integration checks, omitting its performance campaign.

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox1BM.ps1 -Output artifacts/reproduce-1bm
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox1BM.ps1 -Directory artifacts/reproduce-1bm
```

## Disposition

The evidence supports sparse scaling versus fixed planes, placement sensitivity, terrain-specific savings and partial hash correction. A universal Compact memory advantage, removal of residency-dependent edit cost and an adaptive speed claim are unsupported. Only a matched consumer including equivalent writable publication, coverage, history and measured end-to-end costs could justify changing the integrated default. Keep W1 reference, W2 experimental, W3 deferred. Sandbox.1B-M is ready for acceptance. The next proposed action is a bounded Sandbox.2 doorway response experiment. No Sandbox.2 implementation has begun.
