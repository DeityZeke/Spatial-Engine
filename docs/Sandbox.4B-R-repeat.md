# Sandbox.4B-R supplement — Repeated obstructions

## Scope and checks

Extend the [frozen structural experiment](Sandbox.4B-R-plan.md) from `4b69788` with one small diagnostic. Keep the historical measurements intact. The [forest campaign](ADAPTIVE_DOWNSTREAM_WIND.md#deterministic-large-world-forest-experiment) belongs to 4B-S.

In one fixed 16 × 16 m cross-section with metre cells, enter a clear root, then alternate six single-cell obstructions with six clear roots. Use projected coordinates (1,1), (1,1), (5,1), (9,9), (13,13), (13,13). Compare B and W in continuous passes. Repeated projections must not create detail in a closed lane. New sites require only missing subdivisions. Clear space cannot replace previously blocked area. Finally remove all geometry and separately verify explicit collapse.

Check cumulative counters after each block against distinct projected prefixes and exact occupied area. Count visits entering live leaves separately from all volume visits and occupancy queries. Define remaining fragmentation as extra partition leaves over the inlet, including terminal owners. Also report open leaves, peak simultaneous population, generated records, splits, merges and terminations separately. Use checked 64-bit work accounting and distinguish initialized payload from reserved working buffers. Keep the original arena limits. No environmental work, large runs or timing campaign.

## Observations

[All 28 snapshots](evidence/sandbox.4b-r/repeat/repeated.csv) · [Raw counters](evidence/sandbox.4b-r/repeat/repeated.json) · [Binary events](evidence/sandbox.4b-r/repeat/repeated-2.json) · [Wide events](evidence/sandbox.4b-r/repeat/repeated-4.json)

**Fragmentation accumulated at new projected sites.** Starting with one beam, the excess leaf counts after successive obstacles were 12, 12, 18, 27, 33, 33 for binary and 30, 30, 45, 60, 75, 75 for wide. The repeated sites still cost queries because nearby open lanes require proof. Each intervening clearing added one classification without splitting or merging. Both layouts transmitted 252 m² and blocked 4 m², with zero unresolved.

| Cumulative through final clearing | Binary | Wide |
|---|---:|---:|
| Incoming beams | 1 | 1 |
| Active at exit | 30 | 72 |
| Peak simultaneously active | 31 | 73 |
| Generated including inlet | 45 | 81 |
| Visits entering active beams | 148 | 694 |
| Volume visits | 197 | 761 |
| Geometry queries | 197 | 761 |
| Splits / merges | 11 / 0 | 5 / 0 |
| Terminal owners | 4 | 4 |
| Remaining fragmentation | 33 | 75 |
| Peak initialized node bytes | 900 | 1,620 |
| Peak reserved working buffer bytes | 5,272 | 5,272 |

A beam visit enters a live leaf, including a leaf that subsequently splits. Visiting an inactive parent to classify a larger span counts as a volume visit. Each volume visit in this implementation performs one public geometry query. Classification and fine-read columns separate those calls. Generated counts retain retired parents. Remaining fragmentation equals active plus terminal owners minus the inlet population. Cumulative terminations survive restoration.

**Removal is a separate test.** After deleting all six obstacles, 13 fresh root proofs allowed explicit collapse. Eleven binary or five wide merges restored a single beam with zero residual fragmentation. Wide peak active grew to 76 during reactivation before merging. This transient belongs to the removal phase. No natural recombination through a clearing or long-run stabilization was established.

The fixed arena holds 256 slots × 20 bytes. Adding the 152-byte counter state gives 5,272 bytes. The 13-sample buffer brings the instrumented payload to 7,248 bytes. Counts exclude object headers, stack, occupancy backing and the separate event replay and oracle. This measures traversal buffer high water only. It cannot predict process peak, forest memory or environmental field cost.

## Reproduction

Run `./scripts/Run-Sandbox4BR.ps1 -Phase Verify -Output artifacts/4br-repeat`. Inspect `repeated.csv`, the two event ledgers and [fixture source](../examples/Spatial.Refinement.Sample/Repeated.cs). Work and ownership totals use checked 64-bit counters. Bounded node indexes and spatial levels remain integers. Checks include 32-bit boundary crossing and 64-bit overflow rejection.

From `4b69788`, scope `afe9fd5`, implementation `394e392`. [Release structural assertions](evidence/sandbox.4b-r/repeat/structural.txt) passed 5,304,642 checks. All 190 original cases preserved their previous counters. The Release suite passed 176/176 groups. Solution and viewer builds passed and the headless laboratory matched the archived replay. No new timing or rendered workers. Earlier timings belong to the original implementation. No forest run, wind solver change or 4B-S implementation.
