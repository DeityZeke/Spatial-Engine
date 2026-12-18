# Consolidation.1F | Proposed ordinary spatial foundation

**Outcome 2. Select F2, the completed sorted adaptive M4 design, for subsequent ordinary experiments.** Its intended workload is a persistent editable world with local reads, retained views and repeated terrain or material preparation. Compact remains the production default. No profile, public interface, numerical behavior or serialization change is approved here.

[Review and decision matrix](Consolidation.1F.md) · [Performance evidence](Consolidation.1F-Performance.md) · [Original plan](Consolidation.1F-plan.md) · [Inspect a publication](../scripts/Consolidation1F/README.md)

## Why one ordinary foundation

At 65,536 isolated sites F2 saves 3.50 MB and 0.65 µs per prepared single edit compared with matched F1. At ordinary sandbox density it saves only 7.1 KB but prepares the two doorway states in 94.14 µs against 118.89 µs F1 and 112.27 µs fixed. Original E1 also loses the separate ordinary replay. On sustained building, retained readers and mostly static acquisitions F2 has a measured benefit against all three. This combination justifies a sorted merge despite its additional code.

There are real exceptions. At 65K one million independent random points could cost about 14 ms more than original E1. The 256-site transient lifetime costs about 41 µs more than F1. Against F3 the measured 16-step burst costs 11.62 µs more and the long direct exploration loop costs 95.29 µs more. A read-only scan, bulk authoring tool or ray-dominated game should re-evaluate those costs against its own operation counts. No separate fixed *terrain* deployment passes the integrated terrain gate. Preserve native fixed and dictionary experiments for those counterexamples. Avoid paying for a runtime switch or dual ownership without a demonstrated application need.

## Minimal architecture

```text
              signed lattice and logical cell addresses
                    |                       |
           one staged writer         acquire immutable view
                    |                       |
       bounded pending edits                |
                    v                       v
         freeze local blocks  -->  256 shared partition references
                                    |  exact sorted signed rows
                                    v
                            local L2 + optional coverage
                             /          |            \
                     point / region   XYZ masks    ray proof
                             |          |            |
                          terrain    materials   optional index
```

Readers retain the table they acquired. A new publication replaces touched partitions and shares unchanged immutable payloads. Optional discovery metadata belongs to that same observation. A derived consumer may reuse output only under a valid geometry identity. Future detail can attach separately by logical address.

## Component decisions

Confidence H means supported within the measured contract, M means workload-dependent, L marks a proposal awaiting proof. Costs below come from the [per-family tables](Consolidation.1F-Performance.md). Migration actions are conditional on a later decision.

| Component | Recommended mechanism and comparison | Limitation and required transfer check | Confidence |
|---|---|---|---|
| 1 Logical identity | Signed lattice, independent depth and 16³ ordinary roots. A key uses 24 B. No packed world limit | Preserve negative boundaries, full range, other lattice shapes and cross-root requests | H |
| 2 Global directory | Hash256 to exact sorted rows. 65,536 slots vs 110,336 F1, 3.15 vs 6.66 MB live | Binary search penalizes large miss streams. Compare dedicated E1 and verify partition replacement under failure | H |
| 3 Local addressing | Nested 4³ XYZ words per 8³ octant. Same resolver for both directories | L0 can simplify short prefixes. Keep logical ordering independent from encoding | H |
| 4 Local occupancy | C2 polarity chosen on freeze. Descriptor 24 B plus optional arrays. F1 forced dense consumes 2.64 MB on the 4,174-root fixture vs 0.80 MB adaptive | Preserve exact inversion at both thresholds and test real distributions before tuning | H |
| 5 Uniform | Absent known empty and inline full avoid planes | Preserve gap-only roots and explicit region authority when expanding beyond 1F | H |
| 6 Sparse | One inline exception or sorted 16-bit indices up to 255 minority cells. Single missing and single occupied both inline | Sparse count and word reconstruction can be expensive. Keep dense fallback and verify opposite-polarity edits | H |
| 7 Dense | Transfer a 512 B plane at 256 or more minority cells. F3 offers cheaper ordered scans | Guard the singleton shortcut on forced dense. No second policy in the ordinary deployment | H |
| 8 Coverage | Separate optional 512 B gap plane and disjoint occupied bits | Whole unavailable Compact brick differs from a local gap. Verify exact prefix and earlier-gap proof semantics | H |
| 9 Mutation | Single staged writer, repeated assignments resolve locally, discard before publication | A nonempty cancellation can still publish. Define semantic revision, error atomicity and overlapping regional ordering first | M |
| 10 Bulk construction | Sort once per changed batch, merge new rows by partition. Dictionaries can win transient workloads | Account for simultaneous old, staged and new storage. Measure loader and repeated rebuild before transfer | M |
| 11 Staging | Drop excess capacity above 64 slots after publish or discard. 75,431 retained slots add over 2 µs per high-residency edit | Repeated bursts pay regrowth. Set explicit staging limits and validate cancellation and allocation failures | H |
| 12 Immutable publication | Clone 256 references and replace changed partitions only. One changed 65K site writes 275 rows here | Cost scales with bucket and batch. Verify acquire ordering, concurrency and publication identity at the real boundary | H |
| 13 History | Keep snapshot references and share unaffected state. Eight distributed versions release 1.13 MB vs 1.79 MB F1 | Long-lived readers can pin prior partitions. Charge release and bound retention in the caller | H |
| 14 Classification | Dedicated 4³, 8³, 16³ classification, count and presence. F3 often leads on count | Preserve exact positive evidence beside gaps. Extend public depth and work stops independently | H |
| 15 Masks | Aligned word or assembly from at most eight overlapping words with separate gap bits | Three-seam F2 about 266 ns vs 1,262 ns fixed fallback. Validate extreme coordinate support | H |
| 16 Enumeration | X-fast ordered logical prefixes plus separate physical occupied iteration | F3 wins many 8³ scans. Physical order has no truncation proof. Validate unknown and capacity before exposing it | H |
| 17 Traversal | Matched scalar closest and any with candidate intervals and gap proofs. Keep native fixed as direct control | 65 km exploration loses to fixed and original E1. Validate public parameter limits, arbitrary starts and inspection stops | M |
| 18 Acceleration | Optional immutable envelope and 1,024 m groups. Preserve membership-neutral changes | Interior gaps survive clipping. Boundary removal can rescan all roots. Charge construction, copies and retirement per use | M |
| 19 Terrain | Feed existing demand and ordered surface operations from F2. No fixed-only duplicate geometry | Expanded discovery drifts. Require actual renderer submission and historical invalidation before migration | H |
| 20 Environment | Direct logical masks, separate numerical authority. F2 heat replay saves 6.86 µs, F3Word in band | Generated read substitution does not prove production flow identity. Verify real coherent room and flow consumers | H |
| 21 Fine attachment | Keep Path C independently addressable. Ordinary records carry zero fine placeholders | No composite publication or arbitrary fine traversal proved. Test promotion and inherited coverage only with authorization | L |
| 22 Public compatibility | Retain OccupancyWorld and OccupancyView, including Compact, Lean and Uniform choices | Verify profile-specific capabilities, complete public contracts and external clients. Experimental Writer is deliberately smaller | M |

## Migration boundary

The [current writer](../src/Spatial.Core/OccupancyWorld.cs) exposes lattice and profile behavior, region edit capability, region staging, cell staging, discard and publication. The [current view](../src/Spatial.Core/OccupancyView.cs) additionally carries publication sharing, region support flags, query budgets, inspection depth and failure information. A dense or partial gap representation cannot silently change a profile's promises. F2 currently supports one ordinary scale and aligned regional reads through an experimental assembly. Its public sample checks two immutable versions across a negative boundary. Broader reader concurrency and interoperability remain unproved.

The smallest future production gate is a compatibility adapter exercised through the real public observation interface with held snapshots, supported and rejected region edits, proof and budget comparisons, and a dependent consumer whose caches rely on publication identity. Repeat existing client isolation and practical costs including construction peaks. This gate is independent from fine-detail research. A failure keeps Compact installed.

Retain specialized mask assembly and optional indexing as mechanisms. Preserve original E1, fixed A3, L0, Lean, Uniform and independent Path C as research controls. Restricted M4, redundant scratch variants and forced Dense are potential future archival candidates after reproducibility review. Unbounded staging, per-cell expansion of aligned authority and needless neutral index rebuilds are future implementation deprecation candidates only where replacements pass the relevant consumer tests. Preserve all evidence, supported APIs and laboratories.

## Future research inventory

**Consolidation.1G — Adaptive Fine-Detail Promotion and Traversal** is proposed for separate authorization. Keep Path C as the independent reference. [1E measurements](Consolidation.1E-Performance.md) show one exception raising broad classification from about 69 ns to 45.5 µs, concentrated 4,096-record samples around 2.624 µs, edits around 38.9 µs and about 671.6 MB sequential construction allocation for 81,920 B of record payload.

Determine when flat fine exceptions should promote to grouped exceptions, sparse local bricks or dense local bricks and when they should recondense. A 1 m cell holds 64 quarter-metre binary positions in one theoretical 64-bit word. Sixty-four individual 20 B overrides would require 1,280 B before ownership. Charge parent addressing, presence, inherited backgrounds, unavailable evidence, summaries, changed partitions and history on both sides. Compare direct regional replacement, fine rays, mixed-resolution requests and promotion under localized edits. Keep an ordinary-only world free of mandatory detail records.

Other deferred ideas remain independent.

- Compare shared coordinate prefixes, region-local indices, packed local keys, implicit positions and transformed domains against 24 B signed coordinates. Preserve the full logical range and charge extra lookup and enclosing directory costs.
- Investigate local insertion, retirement and upward propagation that stops when parent information is unchanged. Compare against existing membership-neutral sharing and full boundary rescans.
- Revisit AHFF results before testing layered or altitude-dependent directional values with sparse deviations.
- Preserve [OpenVDB, NanoVDB and independent game profiling proposals](EXTERNAL_BENCHMARKING.md). No external profiling, installation or follow-up experiment was performed.
