# WSVT.0 — Wide Storage with Virtual Traversal

## Source inventory and frozen comparison

The experiment starts at `d6c0e5c272c18cb4cd1b438bd68b5e3277336e10` and uses accepted Sandbox.0 revision `06630e90df379be740785ed5949cd8c54f4e9268`. The research specification and fixture manifest fix the workload, decision thresholds and early stop. [WSVT specification](SPATIALLAB_WSVT_RESEARCH_SPEC.md) · [Fixture manifest](../benchmarks/wsvt.0.json)

| Existing path | What it supplies |
|---|---|
| `TreePage` and public Compact | Immutable rank-packed two-level pages, stable-membership payload copies, partial region enumeration and proof-aware queries. Use as the primary comparator. W2 tests fixed arithmetic slots and independent 16³ replacements. |
| `SparseBrickGrid` and public Lean | Sparse immutable shards of 4³ authority words, whole-brick unavailable coverage and directed traversal. This covers the sparse terminal question without creating W3's 512-entry per-region reference table. W3 is omitted. |
| `BatchedUniformBrickGrid` and public Uniform | Exact homogeneous native regions, inherited exceptions and local grouped replacement. Use for uniform-region controls. |
| `RootPartitioning`, `PartitionedRootDirectory`, `CellRayStepper` | Hash256 replacement and signed DDA in original ray coordinates. The established 4³ block walker stores Morton bits. WSVT stores the specified row-major bits and uses the shared geometric stepper for exact resolution. The primary path charges each region-directory probe through long gaps. |
| `SandboxWorld` and `SandboxTerrain` | Existing seed, dirty seam rules, occupancy-derived faces and unavailable-neighbor policy. The renderer and headless benchmark share the 8³ extraction and mesh buffers. |

Match signed known-empty background, exact binary occupancy, aligned 4³ unavailable replacements and retained immutable views. WSVT also tests its per-bit coverage internally. Native replacement is limited to aligned WSVT granularity; the existing Uniform profile remains the control for arbitrary inherited authority. Bounded output is a representation-dependent occupied prefix. Compare complete sets or prefix validity as applicable. Lean's full regional extraction is unavailable. Use the section 14 guardrails against Compact, including the A1/A2 publication check in both ownership modes.

## Implementation and coverage

W1 stores one canonical 512-word array per mixed region. W2 stores eight fixed page references. A mixed page uses 64 words, and exact empty, full and unavailable pages use shared representations. Each private writer copies a changed region or page once per batch. Readers hold one coherent Hash256 directory, authority and inspection summary. The summary is 65 raw bytes per mixed region and records the presence of occupied or unavailable cells. Region or brick rejection uses that evidence, with exact ordered cell tests for surviving intersections. The experimental backing, regional reader and ray walker occupy three source files and 638 lines, excluding the shared directory, sandbox adapter and harness.

Point lookup takes a partition slot and dictionary key lookup, then an arithmetic word load. W2 adds one page-table access. Compact uses the same partition feature and resolves ranked occupancy records within the root. For a representative A1 replacement, W1 writes 4,096 authority bytes. W2 writes 512 authority bytes and a 64-byte reference table. Both carry a 65-byte derived summary and copy the affected directory partition and table. Those counts exclude object headers and batch scratch. The raw trace records changed partitions, copied entries and scans alongside actual managed allocations.

The experiment supports exact finest inspection and explicit finite budgets with the same charges across traversal modes. When a capped walk might exhaust its budget, it uses the common region and fine-cell accounting. Work-unit counts differ from the incumbents' physical routing budgets. Coarser inspection caps, inherited authority above aligned regions and the full native replacement repertoire remain capabilities of the incumbent profiles.

## Result

**Retain Compact.** W2 is the stronger localized-publication experiment, and W1 is a useful contiguous reference. The fixed T2 configurations improved the headless edit-to-mesh replay but missed both primary benefit routes. The evidence supports further comparison only for a defined consumer with a concrete publication, meshing or dense-residency requirement. Direct traversal was a favorable ablation and remains a separate result under the pre-registered configuration rule.

The short benchmarks used separate Release processes on Windows build 19045 with .NET 11.0.1, a Ryzen 7 7800X3D and 31.15 GiB of visible RAM. The runtime used workstation GC, Interactive GC latency mode and default tiering and PGO settings. Five workers ran primary fixtures and three ran supplemental fixtures, with rotated profile order. Values below are medians of worker medians unless a complete replay is indicated. The data includes software work counters. Cache misses and instruction counts remain unmeasured. The matched R7 fixture records the actual first 8,192 closest casts during the graphical Sandbox.0 ordinary replay, including 22 aim casts. They all used the same initial view. The viewport replay in stage D separately exercises subsequent edits and their wind effects. [Frozen rays](../benchmarks/wsvt.0-sandbox-rays.json.gz) · [Raw evidence](evidence/wsvt.0/)

### A — Publication first

| Fixture | Compact µs, current / eight held | W1 µs, current / eight held | W2 µs, current / eight held |
|---|---:|---:|---:|
| A1 one cell | 4.3 / 4.1 | 4.0 / 4.1 | 3.5 / 3.4 |
| A2 64 cells in one brick | 28.2 / 28.8 | 15.9 / 15.7 | 14.7 / 14.8 |
| A2 64 bricks in one page | 70.1 / 70.3 | 15.6 / 15.6 | 14.6 / 14.8 |
| A2 changes across eight pages | 81.5 / 80.5 | 15.3 / 15.8 | 16.8 / 16.4 |
| A3 across 64 resident regions | 154.1 / 153.3 | 132.5 / 130.8 | 139.5 / 139.8 |
| A5 one edit with 16,384 unrelated regions | 12.5 / 16.0 | 6.2 / 6.2 | 5.6 / 5.6 |

Both candidates passed the publication screen. W1 allocated 7,808 B per A1 publication versus 4,156 B for Compact and 4,312 B for W2. W2 allocated 8,344 B when all eight pages changed. In the no-summary ablation, A1 W2 used 4,224 B and 3.2 µs versus 4,312 B and 3.5 µs with summaries. Uniform churn took 1.7 µs in W2, 14.3 µs in Uniform using eight aligned root tiles, and 606.2 µs in Compact using 512 aligned brick replacements. The churn compares a capability boundary. No-op writes took about 0.2 µs, and the mixed-coverage replacement took 4.4 µs in Compact, 5.1 µs in W1 and 3.9 µs in W2. [Publication workers](evidence/wsvt.0/A.json.gz)

### B — Point access and live memory

| Fixture | Compact | W1 | W2 | Lean |
|---|---:|---:|---:|---:|
| B1 coherent, ns/query | 150.0 | 142.2 | 148.9 | 56.1 |
| B2 shuffled, 1,024 regions, ns/query | 184.7 | 161.7 | 171.3 | 97.0 |
| Sandbox point mix, ns/query | 256.2 | 157.7 | 151.1 | 177.4 |
| Sandbox attributable live bytes | 30,224 | 39,760 | 31,856 | 80,320 |

The B-series managed delta uses a full collection before construction and after retaining only the view. These dedicated measurements also retain raw payload counts. At 64 regions with one represented brick per region, Compact used 40.7 kB, W1 301.6 kB and W2 78.6 kB. At 512 represented bricks those were 499.9, 301.6 and 341.5 kB. The first sampled density where live bytes crossed below Compact was 128 bricks for W1 and 256 for W2. W2 required 52.9 MB at 16,384 sparse unrelated regions versus 28.3 MB for Compact. The fixed query region still read in 9.84 versus 11.31 ms per batch. Clustering 64 cells in one brick favored Compact's live memory and point time, while dispersing them across 64 bricks favored WSVT on point time. Two-plane coverage increased live backing in both layouts. [Point and memory workers](evidence/wsvt.0/B.json.gz)

Sandbox accounting counted 32 packed pages and 6,880 terminal bytes for Compact. W1 used eight arrays and 32,768 authority bytes, and W2 used eight page tables with 32 allocated word units totaling 16,384 authority bytes. Both add summaries and shared-directory backing. These structural counters and the collected managed estimates describe different costs.

### C — Directed queries

| Fixture | Compact ms | W1 T2 ms | W2 T2 ms | W2 T0 / T1 ms |
|---|---:|---:|---:|---:|
| R1 short clear and early hit | 11.03 | 12.09 | 11.96 | 9.02 / 10.28 |
| R3 dense oblique | 11.96 | 11.23 | 11.04 | 6.78 / 8.93 |
| R7 captured Sandbox rays | 15.19 | 16.05 | 16.29 | 10.05 / 13.30 |
| R4 16,384-region gap, eight rays | 6.81 | 1.03 | 1.08 | 1.07 / 1.06 |

R7 T2 rejected only 22 of 10,965 visited pages. Its 6,471 brick rejections still left 35,461 fine-cell tests. R2 sparse late hits and R6 partial coverage were slower with T2. At the longest R4 gap W2 charged 131,080 directory probes, about 16,385 per ray, despite being faster than Compact and Lean on this scene. Local mask summaries cannot remove those probes. The R1 repeat put the W2 median at 12.04 ms against Compact's 11.44 ms. The repeated R7 input proofs, including hit coordinates, agreed across all modes and controls. [Ray workers](evidence/wsvt.0/C.json.gz) · [R1 repeat](evidence/wsvt.0/C-repeat.json.gz)

### D — Extraction and mesh-ready replay

| Fixture | Compact ms | W1 ms | W2 ms |
|---|---:|---:|---:|
| Q1 batch of full/partial regional queries | 23.56 | 25.39 | 28.82 |
| Q2 bounded extraction with unavailable coverage | 20.16 | 21.63 | 24.51 |
| M1 full 32³ surface, 6,144 faces | 3.21 | 3.27 | 3.34 |
| M2 complete Sandbox surface and buffers | 15.08 | 11.58 | 11.83 |
| M3 complete 60-edit Sandbox replay | 18.57 | 14.17 | 13.98 |
| M4 clustered and scattered edit, median | 0.181 | 0.124 | 0.127 |

M3 preserves render region counts, halo policy, faces, indices and buffer layout. The independent direct-neighbor oracle checks emitted face identities, and the control and candidates agree on buffer checksums. The Q1 fixture uses a 32-cell logical root to address its 32³ footprint directly. The repeat measured 22.57 ms Compact, 26.81 ms W1 and 27.79 ms W2. W1's median crosses the gate between runs. W2 exceeds the allowance in both runs. [Extraction and mesh workers](evidence/wsvt.0/D.json.gz) · [Q1 repeat](evidence/wsvt.0/D-repeat.json.gz)

| Graphical screen, 15 s | Frames | Frame p99, ms | Edit-to-draw p95, ms | Aim/wind integration |
|---|---:|---:|---:|---|
| Compact | 900 | 16.69 | 2.04 | 144,000 wind samples |
| W1 | 900 | 16.68 | 1.28 | 144,000 wind samples |
| W2 | 900 | 16.68 | 2.10 | 143,680 wind samples |

The graphical screen used Godot 4.7.2 Mono, OpenGL Compatibility and an RTX 4070 Ti SUPER at 1440 × 930. Each replay completed 20 edits with the same per-stage dirty counts. W2's measured interval ended one sampling tick earlier. Use the fixed headless M3 replay for matched performance and these graphical runs for integration and frame behavior. [Compact host](evidence/wsvt.0/viewer-compact.json.gz) · [W1 host](evidence/wsvt.0/viewer-w1.json.gz) · [W2 host](evidence/wsvt.0/viewer-w2.json.gz)

### E — Sustained runtime and history

Each paced worker ran 3,600 complete 60 Hz cycles after five seconds of warm-up. The writer applied the Sandbox edit sequence, prepared mesh buffers, and issued 86,400 rays over the resulting observations. Each independent reader issued 1,800 queries with one coherent acquisition per sample. Process CPU includes both threads and runtime work. Stopwatch service time excludes the intended wait and scheduling delay.

| Worker | Publish p50 / p95 / p99 / max, ms | Complete p50 / p95 / p99 / max, ms | Deadline misses | Allocated MiB/s | Process CPU |
|---|---:|---:|---:|---:|---:|
| Compact current only | .0056 / .0117 / .0166 / 2.239 | .046 / .089 / .105 / 2.260 | 0 | 2.064 | 188 ms |
| W2 current only | .0048 / .0109 / .0166 / .092 | .037 / .071 / .093 / 1.842 | 1 | 2.051 | 281 ms |
| Compact eight held | .0056 / .0124 / .0197 / 2.384 | .047 / .089 / .112 / 2.413 | 0 | 2.063 | 438 ms |
| W2 eight held | .0053 / .0134 / .0212 / .065 | .040 / .075 / .096 / 2.303 | 0 | 2.051 | 531 ms |

Pacing delay p99 was 14.52–14.74 ms across the four workers. The W2 current-only deadline miss included 17.34 ms of start delay. Each run had two gen0, one gen1 and zero gen2 collections. The runtime event listener observed two blocking pauses per run, with maxima of 2.22 and 1.80 ms for current-only Compact and W2, and 2.36 and 2.23 ms for the retained cases. The logs contain event timestamps, actual service times and per-generation counts. The separate 2,400-cycle unpaced stress fixture took 72.94 ms in Compact and 55.11 ms in W2, allocating 43.96 and 39.74 MB, respectively. W2 processed more work per second, so allocation per second rose from 575 to 688 MiB/s in that brief burst. [Sustained workers](evidence/wsvt.0/E.json.gz)

The paced managed-heap estimate rose from about 19.5 MiB to 48.8–49.7 MiB. Working set reached 84–85 MiB and remained near 86–87 MiB after the twelve-second retirement window. The writer released the scene and all eight history slots, with zero additional collections during that window. Long-term memory recovery is unresolved. The retained backing walk measured 18,656 incremental raw bytes for Compact and 22,568 for W2. A separate diagnostic over 32 Sandbox replicas and five workers used full collections with and without the same eight predecessors. It measured 26,722 additional managed bytes per scene for Compact, 54,560 for W1 and 27,466 for W2. On that end state, current attributable live memory was 31,433, 42,195 and 27,177 B respectively. Use managed history for the guardrail and the structural figures to explain layout costs. [Historical memory diagnostic](evidence/wsvt.0/history.json.gz)

## Decision and verification

| Candidate | Exact matched subset | Primary benefit | Guardrails and material limits | Disposition and revisit trigger |
|---|---|---|---|---|
| W1 T2 | Passed | R7 elapsed +5.7%, initial Sandbox managed live +31.6% | Live and retained memory exceed the allowances. Sparse 64-region live backing is 7.4× Compact at one represented brick per region. Q1 crossed the threshold on repeat. | Reference for contiguous backing. Revisit if a named dense, read-heavy consumer has similar authority and lifetime needs. |
| W2 T2 | Passed | R7 elapsed +7.3%, initial Sandbox managed live +5.4% | Q1 exceeds the extraction allowance. M2 and M3 pass. Managed history is +2.8% with eight predecessors. The paced retained service screen was within the p99 allowance, with one scheduling deadline miss in the current-only screen. | Experimental with a specific trigger. Revisit for a named consumer where grouped edits or complete mesh preparation dominate and its ray mix and required capabilities can be measured against a fixed control. |
| W3 / Lean | Existing control | Sparse representation and direct-query reference | Lean's bounded full-region enumeration is unavailable. A 512-reference W3 table would introduce another ownership format for substantially overlapping questions. | Use Lean as the sparse control. Revisit W3 only if a consumer identifies a specific benefit from within-region brick replacement and has a proven ownership model. |

W2's direct traversal path took 10.05 ms for the same captured rays, 34% less elapsed time and about 51% higher throughput than Compact. That ablation and W2's 25% lower complete M3 elapsed time justify preserving the experiment. They leave the T2 replacement decision unchanged under the frozen rules. A future comparison could register a single direct-traversal configuration and evaluate its complete costs, authority limits and memory on a concrete workload.

All 142 Release test groups passed. WSVT checks exercise exhaustive slots, signed and anisotropic extremes, mixed coverage, geometric slab-oracle rays, bounded queries, publication cancellation and historical views, concurrent readers and face identity on signed brick, render, page and regional seams. The frozen control matched 34 proof and operation-count cases across 18 workers. Independent occupancy, wind and active-flow integrations passed. Compact, W1 and W2 each passed 24 headless Sandbox checks, and W2 passed 27 rendered checks. [Release checks](evidence/wsvt.0/release-tests.txt) · [Frozen workers](evidence/wsvt.0/frozen.json.gz) · [Rendered replay](evidence/wsvt.0/viewer-rendered-w2.json) · [W2 doorway](evidence/wsvt.0/viewer-w2-opening.png)

## Reproduction

Run from the repository root. The manifest fixes seeds, sizes, repetitions and the accepted Sandbox revision. Use the attached compressed R7 inputs for the comparable ray run. The pre-registration is `29513c7` and the captured inputs were committed at `e3800ee`. [Manifest](../benchmarks/wsvt.0.json) · [R7 input data](../benchmarks/wsvt.0-sandbox-rays.json.gz)

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
foreach ($stage in 'A','B','C','D','E') {
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-WSVT0.ps1 -Stage $stage -NoBuild
}
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-WSVT0.ps1 -Stage C -Only R1 -Repeat -NoBuild
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-WSVT0.ps1 -Stage D -Only Q1 -Repeat -NoBuild
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-WSVT0.ps1 -Stage D -Only B-sandbox-history -Output artifacts/wsvt.0/history -NoBuild
```

```powershell
$godot = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
$out = Join-Path (Get-Location).Path 'artifacts/wsvt.0'
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c Debug -p:Optimize=true
foreach ($profile in 'compact','w1','w2') {
    & $godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- --verify-sandbox "--sandbox-occupancy=$profile"
    & $godot --path tools/Spatial.Viewer --resolution 1440x930 res://Sandbox.tscn -- --sandbox-run=ordinary --sandbox-seconds=15 "--sandbox-occupancy=$profile" "--sandbox-output=$out/viewer-$profile.json"
}
```

```powershell
git worktree add --detach artifacts/frozen-wsvt0 d6c0e5c272c18cb4cd1b438bd68b5e3277336e10
dotnet build artifacts/frozen-wsvt0/benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R17H.ps1 -Manifest benchmarks/wsvt.0-frozen.json -Suite Application -Runs 3 -ReportPath artifacts/wsvt.0/frozen.json -FrozenCheckout artifacts/frozen-wsvt0 -NoBuild
```
