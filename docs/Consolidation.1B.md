# Consolidation.1B | Cost of the existing scalar implementation

17 December 2026 · Ready for independent review · [Plan](Consolidation.1B-plan.md) · [Offline dashboard](evidence/consolidation.1b/index.html) · [Reproduction guide](../scripts/Consolidation1B/README.md)

**Keep Path A intact.** Fixed-plane chunks beat Compact on three useful matched workloads. Lean used the least live memory in the isolated-site sweep. Compact kept eight old observations far more cheaply than the flat octree. In environmental workloads, the simplest next question is why a dry exterior costs almost as much to advance as an entire restored sealed room. No single design won across these contracts.

| Read next | What it establishes |
|---|---|
| [Core and applications](Consolidation.1B-Core.md) | Arithmetic, point and regional reads, rays, construction, mutation, movement, nearest and terrain |
| [Ownership and memory](Consolidation.1B-Memory.md) | Live and tracked costs, held history, capacity, release and allocation pressure |
| [Environmental observations](Consolidation.1B-Environment.md) | Wind, forest, weather, heat, smoke, combined fire, tails and visual replay |
| [Ranked opportunities](Consolidation.1B-Opportunities.md) | Source locations, work ceilings, uncertainty, simplest controls and stop tests |
| [Coverage matrix](evidence/consolidation.1b/coverage.csv) and [inventory](Consolidation.1B-Benchmark-Inventory.md) | All 29 groups and the limits of current evidence |

[Baseline JSON](evidence/consolidation.1b/baseline.json) · [775 summaries](evidence/consolidation.1b/summary.csv) · [2,325 worker results](evidence/consolidation.1b/workers.csv) · [109 paired comparisons](evidence/consolidation.1b/pairs.csv) · [Raw files](evidence/consolidation.1b/)

## Decisions supported by this run

1. **Spatial cost.** Random depth-three signed resolution took 15.24 ns. Direct quantization took 18.82 ns and prepared 12.63. On checker data, Compact took 37.56 ns for a random point and 222 ns for a short closest ray. A single toggle and publication across 256 roots cost 779 ns.
2. **Workload leaders.** Published fixed planes took 15.94 ns per checker point, 267 ns per toggle and 106.49 µs per resident door and mesh replay. Paired savings vs Compact were 58.0%, 65.85% and 22.26%. Lean gave the lowest observed short checker ray time. WSVT led the reported checker presence and count lanes. Hash led movement, coordinates led AABB and loose indexing led nearest eight. The detailed tables distinguish numerical minima from screened results.
3. **What the extra cost buys.** Immutable observations preserve earlier answers. Exact gaps, bounded output and ordered discovery matter when requested. At 4,096 sparse sites, eight held observations added 32,080 B to Compact and 1,717,888 to the flat octree. A 47 ns mutable edit offers no such history.
4. **Conventional strengths.** Direct bit planes and hash movement are competitive even after charging published ownership where supported. A fixed world envelope hurt long rays. Clipping and coverage need matched controls before ranking traversal alone.
5. **Specialized strengths.** Coordinate association reduced AABB time by 28.9% paired. Adaptive E16 beat uniform on sparse and tall forests. Selective heat transfer won the adaptive 24 s workload but lost the reversing pulse. Progressive condensation reduced late smoke work.
6. **Memory.** One cell in each of 4,096 regions cost 311,592 live B for Lean, 1,861,128 for Compact and 3,036,112 for published planes. Compact tracked 32,768 terminal, 98,304 node and 272,296 directory bytes. The remainder includes ownership and untracked costs. No unique minimum information size follows from these counters.
7. **Extent.** With fixed content, expanding logical axes 1,000-fold moved Compact local terrain medians from 137.08 to 137.93 µs. Drift prevents an equivalence claim. Traversing extra empty distance is a separate cost.
8. **Content.** Adding 4,096 remote locations raised Compact construction plus replay from 5.35 to 13.62 ms. Uniform inherited full and checker points took 13.88 and 23.13 ns. Construction route, occupancy pattern and peak capacity matter independently.
9. **Activity and demand.** Of 64 flow disturbances, zero, one and 64 evolving cost .071, 1.50 and 46.90 µs per step with publication. In combined fire, reducing smoke observation and publication together from 40 to 5 Hz saved 11.52% paired and 77.25% allocation, with older and fewer answers.
10. **Local events with broad costs.** One roof tile rebuilt 21,816 contacts. One Compact edit shared 255 partitions but copied 256 references plus 16 entry slots. Smoke publication reconstructs reader lookup data.
11. **Inactive expenditure.** A dry wall opening left 764 inactive leaves and 471,040 exterior pair visits per ten requests. Each additional initialized idle room added about .17–.18 ms per .025 s step. Wet closure still retains matter.
12. **Environmental phases.** Eager directional construction cost 23–68 ms against roughly 60 ns for a cached strength change and sample. Adaptive heat spent most time advancing, while opening changes made preparation prominent. Dry smoke was dominated by exterior scans in diagnostics. Combined smoke advancement including callbacks cost 31.20 ms and publication 4.22 ms in a representative worker. The 35.80 ms complete median covers one simulated second. Nested phases cannot be added twice.
13. **Best simplification evidence.** Test dry exterior activation, unchanged topology reuse and bounded capacity separately. The measured contact families support deriving some endpoints. Influence call counts alone cannot establish redundant provider work.
14. **Assumptions to challenge.** Compete on sparse encoding, immutable directories, implicit geometry, regional support and dependency ownership independently. Distinguish shared addressing from shared simulation, update and reader lifetimes.
15. **Historical confidence.** See the reassessment below. Several numerical and structural findings reproduce exactly. Timing comparisons remain specific to host, implementation and fixture.
16. **Preserve.** Keep all three public profiles, both chunk contracts, binary, WSVT, hash and loose controls, independent numerical references, uniform forest traversal, expanded transfer, dense smoke and the original replays.
17. **Possible retirement only after review.** Flat-directory publication under heavy history and redundant private layout permutations are candidates for reference-only use if replacement coverage and reproduction survive. Preserve flat current-only controls. There is no evidence here to retire a public profile.
18. **First subsequent question.** Can a writable sparse conventional chunk retain cheap edits and reads while matching evidence, clipping, history and terrain output at lower live cost? Compare before investing in B or C. Defer the independent exterior test to environmental storage review. No next checkpoint started.

## Confidence and historical reassessment

| Earlier observation | Current disposition and scope |
|---|---|
| [Sandbox.1B](Sandbox.1B.md) local terrain and [1B-M](Sandbox.1B-M.md) fixed planes | Still supported on this CPU subset. Different mesh tape and ownership mix. The frozen adaptive reader cannot answer the writable question. |
| [R1.7H4](R1.7H4.md) localized history | Still supported for the tested edits. Partition reuse observed. Different tree layouts prevent a pure directory attribution. |
| [4B-S](Sandbox.4B-S.md) forest and [G2](Sandbox.4B-G2.md) caching | Sparse and dense work counts reproduced. Traversal advantage narrower at high density. Strength reuse confirmed. Angular fidelity and saturation remain historical. |
| [5D](Sandbox.5D.md) selective transfer | 134 normalized checks reproduced. Current advantage workload-specific. Pulse costs more elapsed despite fewer allocated bytes. Earlier absolute speed comparison inconclusive across builds. |
| [6A-C](Sandbox.6A-C.md) progressive condensation and [6B](Sandbox.6B.md) openings | Final accumulation reproduced. Loaded starts understate continuous reserved capacity. Long clearance remains outside this run. |
| [6C](Sandbox.6C.md) and [6D](Sandbox.6D.md) | 38 controls and both 33-checkpoint replays reproduced. Cadence trade-off still supported under coupled demand. No sustained combined timing claim. |
| First 1B history sweep | Superseded for release attribution by two preconditioned runs. Both raw passes retained. |
| Private layouts and H5 historical campaign | Unresolved here. No claim of contradiction or impossibility from omitted campaigns. |

## Provenance and verification

The accepted [audit](Consolidation.1A.md) and unchanged implementation started at `605c8f6c13b2dd5a78357d85e8e53abecb56e208`. Preregistered 7f13ec2. The first harness c3bb27b produced a core file but lost the Windows exit status. [Rejected launch](evidence/consolidation.1b/core/) counts against budget. Retaining the process handle fixed the launcher. All principal measurements used **`7db25d0cf4a865a54916d7a49c57687ae03f86c3`**. The supplementary release pass alone used `59c135038d9c88a0aea4711108dc21dd52a51e70` after zero-reader growth exposed a confound. No production repair or timing retry for statistical selection. Raw evidence committed at 4db3cc7.

[Machine](evidence/consolidation.1b/coreAccepted/machine.json) · Ryzen 7 7800X3D 8 cores / 16 threads, Windows 10 Pro 19045, 32,663,180 KiB visible, SDK 11.0.101, runtime 11.0.1, 10 MHz clock. Scalar Release, concurrent workstation GC, tiering and tiered PGO disabled. The external benchmark host uses the existing friend assembly name in an isolated directory, linked fixtures and a private restored-state hook. This does not extend the supported API.

| Category | Used / cap | Accounting |
|---|---:|---|
| Principal | 16 / 36 | Three each core, edits, objects, environment and exterior plus one rejected |
| Integrated | 9 / 12 | Terrain, transfer and fire |
| Memory | 4 / 10 | Two original and two preconditioned |
| Scaling | 3 / 10 | Continuous 1,024 s trajectories |
| Diagnostic | 12 / 12 | One structural process plus 11 isolated clients |
| Historical | 3 / 8 | 5D, 6C and one expected negative client compile |
| Godot | 2 / 6 | Headless and rendered |

49 charged attempts including 37 ledger entries and 12 client checks. Routine builds, tests and offline regeneration excluded. No escalations. Polling measures top-level working sets. Console process readings can exclude a graphics child. See host telemetry for visual peaks. This is a bounded single-machine baseline.

[Build and client evidence](evidence/consolidation.1b/verify/) records clean solution Release, separate Fire Release and optimized Viewer Debug builds, 176/176 tests and 11 positive binary trials including two internal probes. The deliberate CS0122 failure confirms public object indexing and projection access gaps. [Regression checks](evidence/consolidation.1b/verification/checks.txt) cover numerical payloads and [98 panel comparisons](evidence/consolidation.1b/verification/panels.csv). Only one full PNG was byte-identical. All central RGB panels matched. Outer HUD timing varies. Offline regeneration reproduced all five generated outputs byte for byte. Self-comparison returned zero time and allocation deltas.

## How to compare a future revision

Follow the [sampling plan](Consolidation.1B-plan.md) and [runner](../scripts/Consolidation1B/README.md). Validate answers first. Recheck the same fixture, lifetime, caller demand, fidelity and ordering. Keep organization-only changes separate. The central statistic is the median across three worker medians of five window averages. Initial calls can follow validation and shared JIT. Cold values are case observations. The pilot records elapsed warm work. Continuous trajectories and request tails are separate. CPU and GC include reset work where elapsed explicitly excludes it.

39 of 775 timing groups were unstable. Of 109 duplicate-controlled comparisons 44 were lower, 30 higher, 25 unstable and 10 inconclusive. A screen compares speed only. Verify contracts before interpreting a direction. Require consistent direction, stable inputs, more than 10% and twice the largest applicable duplicate deviation, plus absolute and timer floors. Flag drift above 20%. Investigate repeatable regressions above 5% and noise, including borderline cases manually where the automated two-noise threshold is stricter. Keep unscreened costs descriptive. No inference of statistical significance or frame deadline.

24 groups have bounded fresh measurements. Groups 12, 17 and 29 have correctness coverage only. Groups 13 and 14 are deferred. Full navigation, upload, historical permutations, a complete forest scaling sweep, continuous coupled activity, rare GC stalls and a new writable sparse competitor remain open. No defaults, experimental behavior, archived evidence or production sources changed.
