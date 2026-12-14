# Wide Storage with Virtual Traversal (WSVT)

## Simplified spatial architecture and experimental specification

**Status:** Proposed research specification; not an implemented architecture or performance claim.  
**Initial experiment:** WSVT.0 — occupancy only.  
**Date:** 2026-12-13.  
**Suggested repository location:** `docs/SPATIALLAB_WSVT_RESEARCH_SPEC.md`.  
**Audience:** SpatialLab owner and implementation/research agents.  
**Sequence:** Complete AHFF.3A-E and Sandbox.0 first; then use the sandbox's occupancy and meshing workloads to execute this experiment. This document does not itself authorize implementation or change the accepted runtime.

---

## 1. Research question

Can a spatial engine retain the filtering and grouping advantages of a deep hierarchy while replacing most of its physical routing nodes with a small number of wide, directly indexed arrays?

The central idea is to separate **where information is stored** from **how a particular operation discovers and processes that information**. A point lookup should not have to descend a narrow traversal hierarchy merely because a ray benefits from one. Conversely, a ray should not have to inspect every fine slot merely because a wide array makes point access inexpensive.

A single authoritative spatial representation can provide several access paths:

- Arithmetic addressing for point lookup.
- Contiguous, brick-major backing for iteration and extraction.
- Virtual 4³ subdivisions and binary summaries for ray rejection.
- Independently replaceable pages for localized immutable publication.
- Uniform tiles for exactly homogeneous regions.

The intended result is a simpler physical architecture, not a universal new component framework. Its actual merits must be established by complete, ownership-matched workloads.

### 1.1 Hypotheses

| ID | Hypothesis | Evidence required |
|---|---|---|
| H1 | A shallow direct-indexed region reduces point access overhead. | Coherent and shuffled point samples, across cache-resident and larger working sets. |
| H2 | Virtual subdivisions reduce unnecessary ray inspection without duplicating authoritative occupancy. | Same backing, same rays, direct versus mask-guided traversal, with proof parity. |
| H3 | Spatially aligned publication pages reduce the cost of localized edits and retained history. | Whole-region versus page copy-on-write, including directory and summary maintenance. |
| H4 | Dense occupancy words outperform additional brick indirection at useful brick densities. | Sparse-to-dense sweep using actual managed memory, not just payload bytes. |
| H5 | A small fixed local layout makes regional extraction and meshing preparation simpler or faster. | Complete bounded extraction and sandbox edit-to-mesh replay. |
| H6 | A sparse regional directory can avoid deep routing for ordinary access without sacrificing practical sparse-world behavior. | Fixed local work with increasing unrelated residency, plus long sparse rays. |

Each hypothesis can fail independently. The experiment is successful if it establishes useful limits and makes a defensible selection decision, even if no new format qualifies.

## 2. Scope and design boundaries

WSVT.0 is a **binary occupancy and coverage** experiment, not a new generalized value-field implementation. Do not introduce materials, fluid transport, lighting simulation, arbitrary user-defined payloads, adaptive numerical refinement, a global component manager or a generalized arena allocator.

The first preset is deliberately fixed: 32 finest cells per region edge, 4 finest cells per brick edge, and (where used) 16 finest cells per publication page edge. The logical lattice remains signed, domain-local, half-open and independent of physical storage. The preset does not change its depth limit or coordinate semantics.

The full architectural thought experiment allows a sparse top-level directory, a few mixed-width internal levels and dense or sparse terminal regions. **WSVT.0 tests the terminal-region mechanism and direct regional addressing first.** It does not require implementing a full 32³ → 16³ → 8³ OpenVDB-like tree. A bounded direct-addressed region is already a meaningful test of replacing intermediate routing. If long-distance routing proves inadequate, a subsequent explicitly authorized experiment may add one fixed upper grouping or reuse a proven root index.

Do not claim that WSVT.0 replaces arbitrary-depth inherited authority. Supporting an arbitrary logical address and efficiently supporting arbitrary-depth region replacement are different capabilities. Preserve the existing general implementations as controls and fallbacks where their capabilities are required.

## 3. Spatial model and terminology

All sizes below describe **cell counts**, not meters. For an isotropic finest-cell edge `h`, a 32³ region spans `32h` per axis. For anisotropic lattices, derive each physical extent separately from the existing coordinate contract.

| Granularity | Initial preset | Responsibility |
|---|---:|---|
| Logical spatial cell | 1 finest cell | Address and authority |
| Wide storage region | 32³ cells | Directory and local addressing |
| Virtual traversal brick | 4³ cells | One 64-bit occupancy word |
| Publication page | 16³ cells | 4³ bricks, 64 words |
| Processing region | Caller-defined | Extraction, mesh building and batching |

A region contains 32,768 cells, 512 bricks and eight spatially aligned pages. A page contains 4,096 cells and 64 bricks. A brick contains 64 cells. These are implicit volumes; they do not each require allocated spatial nodes.

```
Signed logical lattice
  └─ Sparse region directory (key = aligned 32-cell coordinate)
       ├─ Uniform region authority, or mixed backing
       │    ├─ W1: flat array of 512 words
       │    ├─ W2: 8 independently replaceable pages of 64 words
       │    └─ W3: fixed directory of 512 optional brick references/handles
       └─ Optional binary inspection summaries

Point access:     region key → arithmetic slot → authority
Ray access:       region → optional 16³ summaries → 4³ masks → exact cells
Extraction:       region → pages/words → set bits or uniform groups
Publication:      replace touched backing → coherent new directory/view
```

This is one authoritative representation per candidate. No duplicated full occupancy grid, secondary ray tree with separately stored cell values, or persistent meshing authority is permitted.

### 3.1 Logical depth versus physical routing

A binary logical depth consumes one coordinate bit per axis per subdivision. A 4³ physical fanout consumes two bits; 8³ consumes three; 16³ consumes four; 32³ consumes five. A logical depth of 30 would require 30 binary subdivisions or six 32³ subdivisions if represented all the way from a single root. A sparse region directory can instead resolve the high address bits directly, eliminating intervening physical routing for point access.

This arithmetic describes capacity, not measured performance. Wide nodes have more slots, potentially larger copies, and different sparse-ray costs. A direct directory also does not magically skip a million missing regions along a ray. Test that limitation explicitly.

## 4. Canonical address mapping

Resolve positions to signed finest-grid integer coordinates using the existing lattice/quantizer. Do not reintroduce floating-point positions in stored records or silently change negative-coordinate behavior. For a signed finest coordinate `g` (use the existing sufficiently wide integer type):

```csharp
long region = g >> 5;       // arithmetic shift: floor division by 32
int local = (int)(g & 31);  // local coordinate 0..31
```

Apply independently to X, Y and Z. For example, `g = -1` gives region `-1`, local `31`; `g = -32` gives region `-1`, local `0`; `g = -33` gives region `-2`, local `31`. Validate lattice bounds and query inputs before arithmetic. Do not pack a signed global coordinate into a narrower integer without a proven range contract.

### 4.1 Common page-major, brick-major ordering

Use the same logical slot ordering for all candidates. The earlier simple brick-major formula `bx | (by << 3) | (bz << 6)` is valid for 512 bricks, but consecutive groups of 64 under that ordering are **not** cubic 16³ pages. To obtain spatial pages with contiguous backing, split the local coordinate into one page bit, two within-page brick bits and two within-brick cell bits per axis.

```csharp
// x,y,z each in [0,31].
int page = (x >> 4) | ((y >> 4) << 1) | ((z >> 4) << 2);
int brickInPage = ((x >> 2) & 3)
                | (((y >> 2) & 3) << 2)
                | (((z >> 2) & 3) << 4);
int bit = (x & 3) | ((y & 3) << 2) | ((z & 3) << 4);
int wordIndex = (page << 6) | brickInPage;
int cellIndex = (wordIndex << 6) | bit;
ulong cellMask = 1UL << bit;
```

The inverse mapping is derived by extracting page, brick and cell bits and combining them into the three local coordinates. Test the bijection exhaustively over all 32,768 slots. Each page is a true 16³ spatial cube; each brick is a true 4³ spatial cube. The region directory establishes global origin, so these local records need no repeated world coordinates, bounds, depth or child positions.

The ordering is a proposed experimental choice, not an assertion that it is optimal for every field. Keep it fixed for WSVT.0 so traversal and publication comparisons are not confounded by layout changes.

## 5. Authority and coverage

An occupancy word can be both the stored data and the local ray mask. It is not necessarily sufficient to encode the entire occupancy contract.

For complete known binary coverage:

```csharp
ulong occupied; // one bit per cell: 1 = occupied, 0 = known empty
```

Where unavailable coverage is supported, use a second logical mask (a physical uniform/default encoding may avoid allocating it where unnecessary):

```csharp
ulong known;
ulong occupied;              // invariant: (occupied & ~known) == 0
ulong unknown = ~known;
ulong needsInspection = occupied | unknown;
```

| Known bit | Occupied bit | Meaning |
|---|---|---|
| 1 | 0 | Known empty |
| 1 | 1 | Known occupied |
| 0 | 0 | Unavailable |
| 0 | 1 | Invalid; reject or canonicalize only through an explicit validated contract |

The experiment must preserve the accepted occupancy API's coverage semantics. Before coding, inspect the actual current Lean/Compact/Uniform contracts for absent backing, staged edits, region replacement and result limits. Specify the matched subset and how region/brick absence maps to effective authority. Do not assume absent = empty. For fully known test worlds, establish known-empty background explicitly or through a supported equivalent domain policy. For unavailable tests, establish the correct unresolved background explicitly. Do not give one candidate a stronger coverage oracle at no cost.

### 5.1 Uniform regions

Use a small shared region descriptor that can represent a homogeneous known-empty, known-occupied or unavailable region without a 512-word array. An absent region may represent a uniform state only if the selected coverage contract establishes that state.

Refine/materialize on a nonuniform edit. Exact re-condensation of an all-identical region is allowed using a simple scan or existing maintained evidence; measure its cost and avoid adding several alternative compaction algorithms. Uniform states must remain exact under subsequent edits and old views. An all-unavailable region is not a known miss.

A fully occupied 32³ region counts as 32,768 occupied cells analytically. Do not automatically extend this tile mechanism to arbitrary upper depths, inherited sparse exceptions or approximate field condensation in WSVT.0.

## 6. Candidate implementations

Limit the new authoritative backing formats to the following three. The first two are required; W3 is conditional on a source inventory and a simple safe ownership implementation. Each format uses the same region size, logical address mapping, authority rules, workload inputs and directory/publication contract.

| ID | Format | Principal question |
|---|---|---|
| W1 | Contiguous wide region: 512 authoritative occupancy words | Is a shallow bit array sufficient and inexpensive? |
| W2 | Same wide region, eight immutable 64-word pages | Can publication become local without giving up arithmetic access? |
| W3 | 512 optional brick handles/references, individually represented bricks | Does sparsity and finer replacement outweigh indirection and table overhead? |
| C-Lean | Existing supported Lean profile | Practical sparse-brick directed-query control |
| C-Compact | Existing supported Compact profile | Primary regional-query and retained-publication control |
| C-Uniform | Existing Uniform profile, only where relevant | Exact homogeneous/native region control |

### 6.1 W1 — Contiguous authoritative words

For a mixed region, store the authoritative words contiguously in canonical order. With full known coverage this is `ulong[512]` (or equivalent safe backing); mixed coverage can use a second plane. A query derives `wordIndex`, loads its word and tests the bit. Regional extraction may enumerate set bits directly. A localized immutable edit normally replaces the region's complete changed backing. Batch edits to the same region clone that backing at most once per publication, not once per edit.

This is the simplicity control. Do not deliberately implement an inefficient per-cell byte/object array as its primary representation.

### 6.2 W2 — Spatially aligned pages

A mixed region references eight pages in canonical order. Each page contains 64 contiguous words, covering 16³ cells. Point lookup adds a page access, but still uses arithmetic indexing. Published pages are immutable; a private builder copies each affected page once per batch and shares untouched pages. Replace the small region page table and relevant summaries coherently. Identical immutable uniform pages may be shared if simple and explicitly accounted for; do not mutate shared sentinels.

Page allocation granularity is not logical resolution. Rays may use page bounds as a coarse skip region; a point need not inspect page summaries to fetch a cell.

### 6.3 W3 — Sparse brick directory (conditional)

A mixed region contains a fixed table of 512 brick references or handles. An absent slot resolves to the explicitly defined region default/coverage state; a represented brick retains the authority masks needed for its cells. Whole-region uniform descriptors remain available under the same rules as W1/W2.

Audit current sparse brick and compact-page code before adding this format. Reuse an existing equivalent if possible. If safe 32-bit handles already exist, they may be used under their existing lifetime contract. Otherwise use managed references and report their actual width and object overhead; do not build a new arena or versioned reclamation system to force a theoretical 2 KiB handle table.

A brick replacement may still copy the entire 512-entry parent table. This is part of the tested cost, not an excluded implementation detail. If the candidate duplicates an existing control or cannot be realized simply under the matched ownership model, mark it not implemented with justification. Do not add packed rank directories, automatic density switching, or further variants to rescue it in this checkpoint.

### 6.4 Optional acceleration, not additional storage formats

For W1/W2 compare direct cell stepping, brick traversal and page+brick summaries on identical authoritative backing. Use the same summary machinery for W3 only if available without another format. Do not multiply candidates by every possible directory, fanout and allocator choice.

The primary directory should reuse a suitable existing immutable/partitioned mechanism where practical. Fix its configuration before measurement, account for its actual allocation and lookup costs, and explain any necessary differences from controls. A plain current-state-only hash can be an auxiliary reference but is not an equivalent immutable-publication baseline.

## 7. Theoretical memory and copy costs

These are raw backing calculations, not actual managed memory or measured timings.

| Structure for one 32³ region | Known-only occupancy | Two authority planes |
|---|---:|---:|
| W1 complete mixed backing | 4,096 B | 8,192 B |
| W2 one page payload | 512 B | 1,024 B |
| W2 all eight page payloads | 4,096 B | 8,192 B |
| W3 one represented brick | 8 B | 16 B |
| W3 512 × 32-bit handles | 2,048 B | 2,048 B |
| W3 512 × 64-bit references | 4,096 B | 4,096 B |
| Optional page/brick inspection summaries | 65 B | 65 B* |

*One binary inspection predicate, derived from effective authority. Separate occupancy-presence summaries, if genuinely needed for other operations, are additional metadata; do not count them as free.

For `n` represented bricks and 32-bit handles, simplified W3 raw payload is `2048 + 8n` bytes (known-only) or `2048 + 16n` bytes (two planes). Raw equality with dense backing occurs at 256 and 384 bricks respectively. With 64-bit references, known-only W3 has no raw payload advantage at positive occupancy; with two planes equality occurs at 256 bricks. These comparisons assume fixed full planes, no shared uniform storage, no auxiliary handle-to-record mapping and no object overhead. Real break-even points may differ substantially.

For a single edit in a mixed region, W1 copies up to a full changed plane or planes. W2 copies a touched page plus its descriptor/reference table. W3 replaces the brick plus its parent table. Shared unmodified backing, summaries, directories, array/object headers, allocation metadata and retained versions all matter. Report copied bytes at every level; do not report a brick's 8-byte payload as the complete publication cost.

A 32³ four-byte value array would require 128 KiB, but is not binary occupancy. Future value-bearing components may have very different memory/publication trade-offs. Do not generalize WSVT.0 memory wins to wind, temperature or material values.

## 8. Virtual ray traversal

The authoritative brick word already contains the occupancy bits a ray needs. In a known-only brick, zero means clear. In a mixed-coverage brick, the correct skip predicate is `occupied | ~known`. Avoid a duplicate 4 KiB mask plane when the authoritative layout already supplies the necessary bits.

### 8.1 Traversal modes

| Mode | Operation |
|---|---|
| T0 — direct | Region-level traversal and ordinary fine-cell DDA within a mixed region; arithmetic point access. |
| T1 — brick | Region-level traversal, 4³ brick DDA, and exact cell inspection only in nonclear intersected bricks. |
| T2 — virtual hierarchy | Region-level traversal, 2³ spatial pages, 4³ bricks per page, and 4³ cells per brick, with binary skip summaries. |

T0 is a meaningful algorithmic control; use uniform-region rejection in all modes. T1 uses the actual occupancy/coverage words, with no upper summary required. T2 adds eight 64-bit brick-inspection summaries (one per page) and one byte of page-inspection bits. The latter indicates which of the eight 16³ pages contain any potentially relevant brick. Total additional raw summary payload is 64 + 1 = 65 bytes per mixed region (alignment/headers excluded).

The region's complete inspection hierarchy in known-only binary form therefore consists of 4,096 authoritative bytes and 65 derived bytes, not 4,161 additional bytes. Unknown coverage may require extra authoritative backing as specified above.

```
32³ region
  8 × 16³ pages               top inspection byte
    64 × 4³ bricks per page    one ulong of brick flags per page
      64 cells per brick      authoritative occupancy/coverage word(s)
```

A page flag is set if any of its brick inspection flags are set. A brick flag is set if its effective inspection mask is nonzero. No separately allocated virtual ray nodes are necessary. On mutation, recompute the changed brick's flag and affected page flag; publish them with the exact backing version. A stale positive may be conservative but wastes work; a false negative is a correctness defect. Prefer exact derived flags in this experiment.

### 8.2 Ordered traversal and proofs

Use existing exact directed-query and geometry primitives where suitable. For each clipped interval, traverse intersected regions/pages/bricks in ray order. A summary may reject a whole group only when it establishes that the group contains no occupied or unavailable cells. It does not identify the actual intersected cell or prove a hit merely because a bit is set. Inside relevant bricks, use the existing exact 4³ traversal or a correctly ordered cell test. Respect boundaries, direction signs, zero components, ties, half-open intervals and the accepted origin-inside behavior.

Keep unknown coverage evidence separate from occupied evidence. An unknown cell earlier than a later occupied hit may invalidate closest-hit proof without invalidating the existence of a verified occupied candidate. An unknown cell not intersected by the ray must not invalidate the result. Known miss requires complete applicable known-empty traversal. Preserve any-hit, closest-hit, unresolved coverage and work-limit results independently.

A straight line intersects at most `3N - 2` positive-length cell interiors in an N³ subdivision, assuming no extra supercover/tangent cells. Thus a 32³ fine traversal can inspect up to 94 cell interiors; a 4³ subdivision up to ten. This is a geometric bound, not a predicted speedup. Nested subdivision overhead, arithmetic, branching and memory accesses may make T2 slower on dense or coherent short rays. Measure all three modes. Do not infer cache misses from timing alone.

### 8.3 Long-distance routing

The initial direct directory still requires a method for discovering intersected regions. Reuse applicable existing root traversal or index functionality where practical; otherwise start with region DDA and expose its costs. If using an optional preexisting sparse root index, apply it comparably and report construction/maintenance, memory and historical retention. Do not precompute an uncharged list of ray-intersected regions for only the new candidate.

A million-cell empty gap may be cheap to address by point but expensive to cross by region DDA. The long sparse-ray fixture is a required diagnostic and selection guardrail. If the new architecture cannot handle it, record a limitation or reject replacement; do not automatically build a new global routing structure.

## 9. Mutation, coherent publication and lifetime

Start by measuring edit-to-visible cost, before optimizing traversal. The main risk of wide storage is copying too much backing per edit.

The writer may use private mutable staging. Current and retained observations are immutable under the existing managed reference lifetime model. Do not expose partially updated occupancy, coverage or summaries. Preserve single-writer ownership and atomic publication of a coherent directory/region view. Do not recycle a page or handle while an old view can still reach it.

For one staged batch:

1. Validate addresses and ordered operations using the selected existing contract.
2. Identify the affected regions and applicable publication units; preserve the order of conflicting edits.
3. Apply changes to private backing, cloning each touched unit no more than necessary.
4. Establish effective authority, optional exact uniform representation and all derived inspection summaries.
5. Replace only the changed directory backing and publish the complete new observation.
6. Discard private state on failure or cancellation; historical readers retain their original view.

No-op or canceled batches must preserve content and satisfy the existing revision contract; do not invent stronger revision-identity guarantees. The implementation must not scan unrelated world backing solely to validate a local edit. Measure any unavoidable directory-wide work. Grouped operations must not secretly perform intermediate public publications.

Test current-only acquisition and eight held predecessor views. Include individual and grouped changes, no-op edits, first/last occupied and known transitions, region insertion/retirement, and mixed coverage changes. Attribute allocation to staging, backing copy, metadata maintenance, directory replacement and publication; avoid double counting diagnostic phases. Preserve complete latency and actual allocated bytes.

## 10. Regional queries and meshing

The new layout must be useful beyond rays. Compare point lookup, regional classification, occupied presence, exact count and bounded enumeration for the supported matched subset. Use popcount/set-bit enumeration and uniform-group arithmetic where correct. For partial bounds, intersect with the applicable local cell selection; don't count irrelevant bits or silently ignore unknowns. Preserve exactness and completion flags. Enumeration order must follow the established API contract if it promises one; otherwise compare the complete set and the documented bounded-prefix behavior.

The first practical extraction consumer is Sandbox.0's mesh builder. Use the same mesh algorithm, output buffer policy, region dimensions, halo and neighbor coverage policy for all comparable representations. Produce a temporary region-local dense occupancy or exposed-face buffer if useful, but do not maintain a second authoritative world.

Measure separately:

- Acquiring the occupancy observation and detecting changed render regions.
- Extracting bounded occupancy and neighboring/halo information.
- Creating the same exposed faces and mesh buffers.
- Total headless edit-to-mesh-ready latency.
- In the sandbox, upload/render refresh and edit-to-visible latency (separate from headless canonical timing).

A block on a render-region boundary can require refreshing adjacent geometry; correct invalidation matters more than saving one local copy. Unknown neighbors follow a declared visualization policy, not a fabricated known-empty proof. Compare face identity against an independent direct-neighbor reference, including region/page/brick seams. Greedy meshing is not required; if already used by Sandbox.0, reuse it unchanged. Do not credit a candidate for producing less geometry by omitting required faces.

## 11. Correctness assurance — hard gates

All candidates must pass the same applicable semantics before their timings are eligible for comparison. Use the existing independent slab-intersection ray oracle and a simple bounded dense or dictionary reference for occupancy, counts, edits and mesh faces. A second DDA implementation alone is not an independent geometric oracle.

The tests below describe required coverage, not a mandatory count of test methods. Combine closely related cases in parameterized fixtures. Reuse existing accepted tests rather than duplicate them.

| ID | Fixture / test | Required outcome |
|---|---|---|
| C01 | Exhaustive 32³ address mapping and inverse | 32,768 unique slots; no alias; correct page and brick bounds. |
| C02 | Signed coordinates around -33, -32, -17, -16, -5, -4, -1, 0, 3, 4, 15, 16, 31, 32, 33; all axes | Exact floor ownership and matching region/local coordinates. |
| C03 | Existing lattice extremes, odd logical address depths and anisotropic geometry as applicable | No narrowing, invalid shifts, overflow or altered cell ownership; unsupported operations explicitly rejected. |
| C04 | Every individual bit in a 4³ brick, bit 63, empty and full masks | Exact point state, enumeration and popcount; no shift alias. |
| C05 | Empty, full, unavailable and mixed regions/pages/bricks | Correct authority, classification and optional uniform representation. |
| C06 | Mixed occupancy and coverage; invalid mask combinations | No occupied bits outside known coverage; correct rejection or canonicalization per contract. |
| C07 | First/last inspection bit in a brick and first/last brick in each page | Summary transitions correct; no false-negative skip. |
| C08 | Refinement of uniform regions and exact return to uniform state | Identical observable authority and subsequent edit behavior. |
| C09 | Randomized cell updates and queries against reference | Exact state parity after each publication. |
| C10 | Grouped updates, repeated writes to one cell, conflicting ordered edits, no-ops | Same final state as ordered reference; no intermediate visible states. |
| C11 | Region insertion, retirement and recreation; default/absent coverage | No stale summaries, stale brick handles or lost known-empty authority. |
| C12 | Invalid or canceled staged batch | No partial publication, corrupted summary or modified historical observation. |
| C13 | Point, count, classification, presence and enumeration in partial and full regions | Exact results or correct lower bounds/completion evidence under unavailable coverage. |
| C14 | Bounded enumeration capacities 0, 1, exact and insufficient | Correct capacity handling, confirmed results, completion and applicable ordering. |
| C15 | Neighbor and halo extraction across brick, page and region seams | Exact occupancy and correct face ownership across all axes. |
| C16 | Axis-aligned, diagonal, shallow-angle, signed and zero-component rays | Independent geometric oracle parity; all traversal modes agree. |
| C17 | Rays starting inside empty, occupied or unknown cells; starts on faces/edges/corners; maximum-parameter endpoint | Exact existing half-open, tie and origin rules. |
| C18 | Rays that intersect an occupied brick but miss its set cells | No false hit from coarse presence. |
| C19 | Long empty rays, early hits, late hits and dense intersected regions | Exact hit identity and parameter, or correct completed miss. |
| C20 | Unknown before an occupied candidate; unknown after it; unknown elsewhere in an intersected page | Exact any-hit versus closest-hit evidence; no false proof and no irrelevant uncertainty. |
| C21 | Query work/inspection limits, where supported | Correct logical charge and incomplete evidence; no acceleration-based evasion of required limits. |
| C22 | Eight held observations spanning local edits, uniform transitions, region retirement and recreation | All held results remain unchanged; unchanged backing is safe to share. |
| C23 | Concurrent independent readers while a single writer publishes deterministic changes | Each observation corresponds to one coherent publication; no torn authority or summaries. |
| C24 | Deterministic editable-world replay, including seams and unknown neighbors | Same final occupancy and exposed face set as reference. |
| C25 | Warmed query paths, invalid/default views and boundary API inputs | Accepted exception/status behavior; no new per-query allocations on ordinary point/ray paths. |

### 11.1 Numerical comparison

Require exact occupancy state, cell identity, proof flags, completion and operation-limit semantics. Compare hit parameters under the existing verified numerical tolerance and tie policy; do not introduce a looser tolerance to accommodate a new traversal. If the API returns additional evidence, compare it as applicable. Traversal mode differences must not alter observable proof quality.

Randomized fixtures must be seeded, reproducible and include signed coordinate positions, seam crossings, adversarial occupancy and unavailable patterns. Freeze relevant existing kernel proof fixtures and sandbox replay inputs. A failure must preserve the smallest reproducer and the candidate/seed. Fix the defect or mark the candidate ineligible; do not discard inconvenient cases.

### 11.2 Lifetime verification

Use ordinary managed immutable backing for the experiment. Check historical views both before and after all readers have released newer and older observations. If a handle-backed candidate is used, explicitly demonstrate that retired slots cannot be reused while reachable through any retained observation. Reader tests should hold one view across multiple queries, rather than unintentionally combining answers from several publications.

Correctness failure is a hard failure, independent of performance. A candidate with a narrower, documented capability set may be evaluated on that subset but cannot be promoted as a complete replacement for a broader profile.

## 12. Benchmark plan — order and bounded workload matrix

The following matrix is the proposed pre-registration. Before implementation timings are collected, freeze exact input sizes, seeds, query sequences, selected primary controls, directory settings, ownership contracts and thresholds. If Sandbox.0 evidence requires adjusting a fixture, document and commit that adjustment before measuring the new candidates. No retrospective selection of favorable workloads.

Use cell units, with real-world dimensions derived from the configured lattice. Fixture construction is outside steady-state timings unless explicitly included in a complete build or streaming benchmark. Report construction separately in all cases. Density refers to the fraction of **represented or nondefault bricks**, not automatically the fraction of occupied finest cells; report both.

### Stage A — edit and publish first

Use the simplest viable W1/W2 implementations with correct point reads and occupancy authority. Add W3 only if the source audit supports a meaningful comparison. Include summary maintenance as soon as T2 is implemented and repeat the affected edit measurements; an acceleration structure is not free to maintain.

| ID | Workload | Primary measurement | Ownership |
|---|---|---|---|
| A1 | One cell toggled in a resident mixed region; no uniform transition | Complete edit-to-visible, bytes copied, allocation | Current and eight held views |
| A2 | 64 changed cells in one brick; then 64 distinct bricks in one page; then edits distributed across all eight pages | Batch edit-to-visible and copies per unit | Current and eight held views |
| A3 | 64 edits across 64 resident regions | Directory cost, publication latency, allocation | Current and eight held views |
| A4 | First edit to a uniform region; restore to uniform; region insert/retire/recreate | Materialization/condensation and directory churn | Current and eight held views |
| A5 | Fixed local edit with 16, 1,024 and 16,384 unrelated represented regions | Scaling of directory and copy costs | Current and eight held views |
| A6 | Repeated no-op or canceled batch; coverage-state transitions | Allocation, actual replacement work and correctness | Current |

Use sparse or uniform unrelated regions where appropriate to keep the A5 memory bound practical; separately measure a representative dense residency fixture. Do not compare fixed unrelated residency with increasing active work as though they were identical scaling questions.

**Early stop:** If a candidate cannot satisfy correctness or shows a repeatable greater-than-2× complete publication regression against its matched control on both A1 and A2 (after checking measurement validity), it is not a general replacement candidate. Retain only the minimum remaining measurements needed to characterize its trade-off; do not invent a fourth format or a new allocator to rescue it. This stop condition does not imply that an immutable read-mostly niche is impossible.

### Stage B — point access, density and memory

| ID | Workload | Measurements |
|---|---|---|
| B1 | Coherent and shuffled point samples within one mixed region | ns/sample, throughput, allocation |
| B2 | Same point sequence distributed across 1,024 regions; additional larger working-set screen | Complete lookup, directory accesses, locality sensitivity |
| B3 | 1, 8, 64, 128, 256, 384 and 512 nondefault bricks per region | Raw backing, managed live backing, actual payload density and point samples |
| B4 | Same occupied-cell count distributed as compact clusters, surfaces and isolated cells in many bricks | Effect of spatial clustering independently of occupancy count |
| B5 | Fully empty, fully occupied and mixed-unavailable regions | Uniform storage and exact reads |
| B6 | Fixed local query with increasing unrelated residency | Local point scaling and total backing |

For B3 use a fixed documented nonuniform occupancy pattern within each represented brick; otherwise whole-region uniform collapse can invalidate the density comparison. Include a selected two-plane coverage variant, not a full cross-product. For each layout report the actual number of allocated regions, pages, brick records, reference tables and summary bytes. Report whether dense preallocation or immutable uniform-page sharing affects the result.

### Stage C — traversal and virtual masks

For W1 and W2, compare T0/T1/T2 on the same frozen backing, data distribution and ray list. Primary mode is declared in advance (T2 for the proposed replacement); T0 and T1 isolate acceleration effects. Compare C-Lean and C-Compact on their matched directed-query subset. Do not substitute the fastest mode separately for every fixture in the primary result.

| ID | Workload | Why it matters |
|---|---|---|
| R1 | Short clear and early-hit rays within a region | Measures added dispatch/subdivision cost. |
| R2 | Sparse late-hit and clear rays spanning several pages/regions | Tests rejection of irrelevant groups. |
| R3 | Dense mixed regions and oblique rays | Tests whether extra summary levels become wasted work. |
| R4 | Long sparse gap, e.g. 32, 1,024 and 16,384 region widths, with a far hit or completed known miss | Tests outer routing, not merely local mask efficiency. |
| R5 | Coherent ray bundles and shuffled ray origins/directions across resident regions | Separates local reuse from working-set effects. |
| R6 | Unknown-before-hit and mixed-coverage miss cases | Protects proof semantics and charges unresolved coverage work. |
| R7 | Sandbox line-of-sight/picking or occupancy-aware wind ray replay | Application-derived query mix. |

Record actual region directory probes, page visits/rejections, brick visits/rejections, fine-cell tests, logical charges and occupied/unknown results. Use diagnostic runs for counters; avoid instrumenting the canonical hot path unless overhead is negligible and documented. Where credible hardware counters are accessible, report cache misses and instructions. If unavailable, report that limitation; do not assign a memory-stall cause solely from elapsed time.

Use a modest representative ray list, for example 8,192 deterministic rays per primary fixture with sufficient repetitions for stable timing. For expensive long-gap fixtures choose a smaller fixed count before measurements. Preserve raw inputs/checksums.

### Stage D — extraction and actual sandbox consumption

| ID | Workload | Measurement |
|---|---|---|
| Q1 | Full and partial 16³/32³ queries, sparse and dense occupancy | Classification, presence, count, enumeration throughput |
| Q2 | Several adjacent regions, including unknown coverage and bounded output | Regional correctness and seam extraction |
| M1 | Solid region exposed to known-empty neighbors | Complete extraction and equal face output; record uniform shortcut benefit |
| M2 | Wall, doorway, thin terrain surface, cave or equivalent sandbox geometry | Extract+mesh-ready cost with real surface structure |
| M3 | Repeated block placement/removal, including render-region seams | Dirty-region count, extraction, mesh build, edit-to-visible latency |
| M4 | Clustered multi-cell edit and scattered multi-region edit | Full batch update + applicable mesh rebuild |

Use the actual Sandbox.0 host/replay when available. Freeze one representative scene and input sequence as the primary consumer fixture. Record render chunk dimensions and halo policy. Headless comparisons must use the same mesh builder and result checksum; a separate viewer smoke and frame timing screen verifies the integration. If Sandbox.0 has not yet supplied usable replay data, do not call a synthetic substitute an application-derived result.

### Stage E — sustained mixed workload and memory

For the best eligible new candidate(s), plus the fixed matched baseline, run sustained normal-runtime screens. Avoid repeating an exhaustive matrix from Stages A–D.

Use at least one paced mixed workload with representative sandbox edits, ray queries and mesh extraction for 60–120 seconds after warm-up, with a fixed replay repeated as necessary. Include current-only and eight-retained-view modes; include at least one screen with independent sampling readers. A second high-pressure workload may be unpaced, clearly labeled as a stress test. Compare identical work and scheduling assumptions.

Collect:

- Complete update/publish and mixed-cycle P50, P95, P99, maximum, sample count and deadline overruns, with execution duration distinct from pacing delay.
- Allocation per update and per second, by phase where possible.
- Actual GC pause events/durations, total/max pause and collection counts by generation; identify diagnostic method, runtime GC mode and limitations.
- Managed live heap and process working set over time, peak backing and retained-history increment.
- Memory after retirement and after releasing held views (with any forced collection restricted to separate diagnostic measurement).
- Query and mesh throughput during writer activity; coherent publication and result checksums.

No custom reclamation, pooling or scheduler is authorized to improve the sustained result. If runtime telemetry cannot capture actual pauses, explicitly leave that question open rather than estimate pauses from allocation totals.

### Stage F — decision, not another expansion

Apply the gates in section 14 to the fixed primary results. Report each candidate's best and worst cases, the reason for selection or rejection, and unresolved limits. Do not proceed directly to a second optimization checkpoint because one isolated metric is unfavorable.

## 13. Measurement protocol

Use the established headless Release harness where practical. Freeze the starting commit after Sandbox.0, record the candidate commit, exact SDK/runtime, GC/tiering/PGO settings, OS, CPU, memory, benchmark seeds and fixture identities. Use separate worker processes, appropriate warm-up, fixed query counts and rotated candidate order. At least five independent workers for the principal short benchmarks are recommended; three may suffice for explicitly labeled supplemental screens. Report worker medians and ranges, not just pooled best timings. Sustained percentiles require the actual sample counts and distributions; repeat unstable primary screens proportionately.

Use identical inputs, output capacity, numerical semantics, result consumption/checksums and ownership for matched timings. Measure complete elapsed time for construction, edit-to-publish, query batches, extraction and replay; do not sum unrelated medians to invent a total. Keep diagnostic counters separate from canonical runs. Account for all relevant directory and metadata maintenance, and avoid charging only one candidate for input generation or output formatting.

Freeze a single supported configuration for each control and each candidate. Lean does not supply all Compact regional capabilities; unsupported entries are `N/A`, never zero or an invented emulation presented as equivalent. If a supplementary mutable/current-only baseline is used, label its ownership explicitly and do not use it to judge retained-view publication.

Measure managed allocations with a method appropriate to the participating threads. Separate raw payload, attributable live managed backing, retained historical increment, temporary allocation and process working set. Record measurement methodology and limitations. Do not infer object header sizes or real GC behavior from theoretical payload formulas.

External implementations: OpenVDB-style fixed-width grids are relevant architectural precedent. WSVT.0 does not require a native dependency or a new binding. A genuine independently developed baseline may be run separately if straightforward, using equivalent fixtures and honestly labeled language/runtime and semantic differences. Published memory or speed figures from other machines are context, not comparable benchmark results. Project-authored Lean/Compact/Uniform controls establish internal comparative evidence only.

## 14. Pre-registered pass/fail and promotion criteria

### 14.1 Distinguish three outcomes

1. **Correctness eligibility:** does the implementation meet the exact supported contract? A failed hard gate makes the candidate ineligible.
2. **Research completion:** have the hypotheses and required workloads been addressed, including losses and limitations? A negative performance result is still a completed experiment.
3. **Promotion eligibility:** is one fixed implementation materially better for a declared practical workload without unacceptable regressions? Passing this gate permits a recommendation for further integration review; it does not automatically change the default profile.

### 14.2 Primary comparison and exact thresholds

The proposed primary general replacement comparator is C-Compact, because it provides the regional and immutable occupancy capability set needed by the sandbox. C-Lean remains an important directed-query reference. Before running new candidates, freeze the actual primary sandbox replay and the equivalent C-Compact workload. If a different supported profile is more appropriate to the consumer, declare it and why before collecting candidate timings; do not change the comparator after results are known.

The following thresholds are **proposed experiment decision rules**, not existing project-wide performance specifications. They become the frozen WSVT.0 rules at authorization unless the owner explicitly revises them before measurement.

| Gate | Proposed requirement against fixed matched comparator |
|---|---|
| Correctness | All applicable C01–C25 tests and frozen proof controls pass. |
| Primary benefit | At least 20% higher throughput on the frozen primary ray replay (equivalent to elapsed time ≤ 83.33% for identical work), OR at least 25% lower total attributable live backing on the frozen representative sandbox scene. |
| Ray guardrail | If qualifying via memory, primary ray elapsed time ≤ 110% of baseline. For either route, no more than 10% regression on the prespecified short-ray and ordinary dense-ray guardrails. |
| Point guardrail | B1 coherent and B2 representative shuffled point latency each ≤ 110% of baseline. |
| Extraction guardrail | Q1 and complete M2 extraction+mesh-ready elapsed time each ≤ 110% of baseline. |
| Edit/publication guardrail | A1 and A2 complete edit-to-visible latency each ≤ 110% under current-only and eight-held-view modes. Evaluate A2's declared grouped local fixture(s) individually. |
| Complete application guardrail | M3 primary edit-to-mesh-ready replay ≤ 110%; identical output. |
| Memory guardrail | Representative current live backing ≤ 115%, and additional backing for eight held predecessors ≤ 115%, measured separately. If the baseline increment is zero or indistinguishable from measurement noise, use an absolute bound agreed before running instead of a ratio. |
| Sustained runtime guardrail | P99 update/publish and complete mixed-cycle latency ≤ 110% of matched baseline, no additional missed deadlines in the primary paced replay beyond measured repeat variability, no persistent unexplained heap growth. |
| Allocation/GC guardrail | Report allocation throughput and actual pause distributions. A persistent >15% allocation increase, additional deadline-breaking blocking GC pauses, or clearly worse repeatable tail behavior blocks general promotion until explained or explicitly accepted by owner. |
| Simplicity | Meaningful structural reduction or clear operational benefit, with no new generalized allocator, lifetime system or runtime-format proliferation. |

Use fixed work counts. A 20% throughput gain is not the same as a 20% latency reduction; report both with correct denominators. All guardrails apply to the same fixed candidate configuration. Do not combine W1's fastest points, W2's cheapest edits and W3's smallest memory into a fictitious winning implementation.

### 14.3 Stress-case guardrails and limitations

Report A3–A6, B3–B6, R4/R6, M1/M4 and the higher-pressure sustained screen even when they are not primary promotion gates. A repeatable greater-than-2× regression or an order-of-magnitude backing increase on an applicable stress fixture is a material limitation. A general replacement recommendation is blocked if it removes an accepted capability or has an unacceptable practical scaling failure. If the loss is confined to a deliberately bounded domain outside a candidate's intended use, the candidate may only be recommended for that explicitly narrower niche, with a clear reconsideration trigger; it does not qualify as a general replacement.

For example, a directory of 32³ regions may excel in local sandbox edits while being poor at extremely long sparse rays. That is not grounds to conceal the R4 results. It is grounds to document the limited use case or to retain the existing general representation.

### 14.4 Noise and inconclusive outcomes

A result close to a threshold, where separate-process variation overlaps the decision boundary, is inconclusive rather than a win. Repeat the smallest affected fixture with a predeclared repeat procedure, and report both runs. Do not rerun an entire campaign indefinitely. If still inconclusive, retain the incumbent and record what evidence would resolve the uncertainty.

A statistically tiny improvement is not by itself a justification for another supported runtime format. A simpler candidate with performance near the incumbent may deserve future consolidation consideration, but label that a simplicity-led alternative, not a passing performance claim under these rules. An owner-approved exception must be explicit and must not be retroactively presented as meeting the original gate.

### 14.5 Decision table to complete

| Candidate | Exact contract passed? | Primary benefit | Guardrails passed? | Material limitations | Disposition / revisit trigger |
|---|---|---|---|---|---|
| W1 | TBD | TBD | TBD | TBD | TBD |
| W2 | TBD | TBD | TBD | TBD | TBD |
| W3 or equivalent control | TBD | TBD | TBD | TBD | TBD |

Dispositions: supported candidate pending integration review; experimental with a specific trigger; reference only; deferred; archived; rejected/not selected. Do not require arbitrary rejection quotas. If no candidate qualifies, explicitly recommend retaining the incumbent and preserve the useful findings. Retain at most one new general replacement recommendation; any narrower candidate needs a concrete consumer justification rather than a permanent opt-in parking space.

## 15. What simplicity means in this experiment

Track simplicity as an engineering result, not a claim based on a diagram. Compare the actual supported path with the incumbent:

- Number of physical routing accesses for a point and for a representative ray.
- Number and kinds of allocations/objects for a region and one edit.
- Number of changed backing units and directory copies per publication.
- Number of authoritative formats and special-case transitions.
- Source files and implementation lines attributable to the new path, excluding benchmark/test code; explain reuse and differences in capability.
- Number of independently maintained metadata structures and required invariants.
- Whether ordinary iteration can operate directly on words or pages rather than rediscover represented regions through a tree.

Do not use lines of code as a sole performance or maintainability metric. A shallow implementation that drops unavailable coverage or historical ownership is not a valid simplification of the same contract.

## 16. Wider architecture — future extensions, not WSVT.0 requirements

If the bounded experiment succeeds, the broader architecture can be explored in stages. It may use directly indexed wide internal levels above local regions, exact uniform tiles at selected levels, and independent component-specific value backing. It may reduce ordinary lookup to a handful of physical accesses while the full logical lattice remains available.

The virtual mask hierarchy need not match the wide physical fanout. A 32³ child table, for example, can be interpreted for rays as a 2³ top subdivision, 4³ child groups and 4³ terminal-slot groups. Every group is geometrically implicit. Whether that helps depends on child-table density, the query predicate, caching and publication costs. Use one or two fixed width presets before considering arbitrary user-selectable fanout.

For value-bearing fields, brick-major payloads could make a selected occupancy/presence word and its adjacent values easy to access together. Sparse brick backing or page-based copy-on-write may be more attractive when a complete wide value array is much larger than its binary occupancy masks. Never assume the binary-occupancy crossover applies to those payloads.

Only binary query summaries are in scope now. Numerical min/max, aggregate caching, removal-sensitive summaries and arbitrary predicates introduce different maintenance costs and should be justified by a real consumer. A source index for analytical light/wind/sound influences is another independent question, not a required extension of WSVT.

The future full shallow hierarchy must separately address intermediate logical depths, inheritance and region authority, exact upward condensation, sparse root routing, and lifetime. Do not advertise these as implemented by WSVT.0. A successful first experiment licenses a design discussion, not an automatic series of increasingly elaborate storage checkpoints.

## 17. Existing work to reuse, not repeat

The repository is authoritative for actual implementation and APIs. Consult only relevant portions, verify paths against the checkout and avoid importing unrelated consumer architecture into this experiment.

| Existing work / reference | Useful mechanism |
|---|---|
| R1.1–R1.2 | Exact 4³ occupancy masks, local ray oracle and directed traversal. |
| R1.3–R1.6 | Sparse brick directory, immutable observations, grid/tree and extent/residency comparisons. |
| R1.7A–B3 | Localized writes, compact pages, partitioned directories and parent-local backing. |
| R1.7D | Optional sparse long-distance root routing; include maintenance costs if reused. |
| R1.7E/E2 and H4 | Exact uniform/inherited authority and grouped localized publication. |
| R1.7H5 and R1.8 | Supported profiles, equivalent-ownership comparison, regional operations and proof contracts. |
| `PROJECT_MEMORY/CONTEXT_DERIVED_ENCODING.md` | Derive local identity from context; avoid duplicated positions. |
| `PROJECT_MEMORY/HIERARCHICAL_ARENA_STORAGE.md` | Separate spatial, allocation and publication granularity; lifetime constraints only. |
| `docs/SPATIALLAB_ADAPTIVE_OPERATING_BAND.md` | Consumer-local operating scale and bounded physical specialization. |
| `SPATIALLAB_DESIGN_REFERENCE.md` | Enduring contracts, component independence and comparative research discipline. |
| `PROJECT_MEMORY/EXPERIMENT_DISPOSITIONS.md` | Explicit decisions and reconsideration triggers. |
| Sandbox.0 report and replay | Primary real occupancy extraction/edit-to-visible workload; use actual committed paths once available. |

Audit whether the proposed W2 or W3 already exists in substantially equivalent form. Reuse code or compare the existing equivalent instead of implementing it under a new name. Prior results are useful reference points, not evidence that this combination will win. No new source audit or benchmark execution has been performed in preparing this specification.

## 18. Deliverables and completion boundary

Before executing WSVT.0:

- Verify the current repository and Sandbox.0 completion state; freeze the starting SHA.
- Identify existing equivalent implementations and the exact supported query subset.
- Freeze a concise fixture manifest, primary comparator, candidate presets and promotion thresholds.

At completion provide:

1. At most the three experimental backing candidates described above, with any omitted candidate explicitly explained.
2. Exact independent correctness evidence and frozen regression results.
3. Edit/publication-first measurements, density/memory data, ray comparisons, extraction/mesh replay and sustained runtime evidence.
4. Reproducible fixtures, seeds, benchmark commands, raw timing/allocation/retention data and runtime diagnostic method.
5. A concise `docs/WSVT.0.md` report, with raw evidence in an appropriate `docs/evidence/wsvt.0/` location following repository conventions.
6. The completed decision table and explicit limitations, candidate disposition and reconsideration triggers in project memory.
7. A clean committed checkpoint with starting/final commit identities.

Do not change the existing public default, introduce a new supported profile, migrate Wind/Flow, replace the lattice, archive unrelated variants, redesign the sandbox or automatically start WSVT.1. Any proposed promotion must be reviewed independently of the experiment. Preserve historical evidence and the original baselines. The experiment ends when the required questions are answered and the decision is recorded, not when a new format finally wins.

## 19. Summary

The proposed architecture is intentionally small: an implicit signed lattice, a sparse regional directory, wide authoritative brick-major backing, optional virtual binary ray summaries and localized immutable publication. Ordinary data access and ray traversal need not use the same hierarchy. For occupancy, a 64-bit word is already the local authoritative data; the additional ray hierarchy may consist of just 65 raw summary bytes per mixed 32³ region.

The key test is not whether a shallow array looks simpler, nor whether a narrow mask reduces geometric step counts. It is whether the resulting **complete spatial workload** improves while preserving exact authority, proof and lifetime contracts. Measure the cost of editing and publishing first, then lookup, traversal, extraction and sustained behavior. Keep the interactive sandbox as the practical forcing function. A negative result is useful and does not require inventing another representation.

**Wide storage. Virtual traversal. Local publication. One authority.**
