# Consolidation.1G | Authority and implementation review

[Results](Consolidation.1G.md) · [Plan](Consolidation.1G-plan.md) · [Selection](Consolidation.1G-Decision.md)

## One observation, two scales

[Writer](../experiments/Spatial.Detail/Writer.cs) privately owns sorted F2 and stages edits by metre. The unchanged 48 B ordinary row has no detail field. A [view](../experiments/Spatial.Detail/View.cs) references an ordinary snapshot and a nullable persistent directory keyed by signed 16 m root. An empty detail directory disappears. The optional owner still pays for staging, a wrapper and publication even in that state. G0 omits the extension altogether. Never use Base alone as evidence about refined space.

[Address functions](../experiments/Spatial.Detail/Local.cs) convert metres to 1,024 integer ticks. One root spans 16,384 ticks. At depth d the edge is 2^(14−d) ticks, from 16 m to 0.9765625 mm. A signed arithmetic shift selects a root or metre. Low bits select the local position. The leading one in a path key preserves length, followed by up to ten octants. A single deep exception therefore needs one key. Intermediate binary addresses remain available without allocating ancestors. This is a fixed experimental profile. External coordinates, lattice profiles and overflow checks still need a compatibility boundary.

| Model | Physical authority | Costs beyond raw occupancy |
| --- | --- | --- |
| C | Existing Tuned Path C | Different directory and mutation strategy. Keep its native historical costs separate. |
| G1 Flat | Array of 20 B root-relative literals per refined root | Linear point scan. Rebuilds temporary packed groups on local access and merges the root on publication. |
| G2 Grouped | Persistent metre map with sorted 8 B path/state pairs | Group, array, delta and indexing overhead. Binary search at successive prefixes. |
| G3 Words | Same map with 32 B pages sorted by prefix | 4 B prefix plus alignment and three 64-bit planes for explicit presence, solid and unavailable. |
| G4 Adaptive / Sticky | G2 or G3 per metre | Count distinct page prefixes and track prior form. Repack the changed group. |
| G5 Dense | 64 byte states plus 4 B prefix per logical page | Array, object and reference overhead. Zero inherits. Linear page selection limits conclusions for deep multi-page data. |

The last two octants shuffle to x + 4y + 16z. Depth 5 has only eight valid slots under prefix zero. The same page operations apply at odd and even depths. Ordinary F2 and fine masks agree on XYZ order. F2 keeps its existing addressing code. A single 8 B word is sufficient for a fully supplied binary result, insufficient for distinguishing inherit, explicit empty and unavailable. No mandatory inline exception is justified by the isolated measurements.

## Replacement and maintenance

1. Start from ordinary authority and load old overrides only for a fine edit. Assigning an aligned support discards its descendants. Explicit empty inside solid differs from restoring inheritance. Unavailable is a real state. Values equal to the inherited state canonicalize away. A new parent assignment replaces the support, including its exceptions.
2. Eight equal explicit siblings without deeper descendants fold into their parent. Remove the prior parent before testing inheritance. Continue upward until a mismatch or the metre boundary. A homogeneous metre becomes ordinary F2 authority. Larger assignments enumerate at most 4,096 metres per root. This preserves occupancy, without preserving the provenance of redundant assignments. More elaborate decompositions may remain nonminimal.
3. Compute exact occupied and unknown tick-cube deltas against the nearest inherited state for each changed metre. Nested differences telescope. Subtract the previous group contribution and add the new one to the root. Empty volume is total minus occupied minus unknown. Maximum root total is 2^42. No floating occupancy threshold is involved.
4. Publish a fresh pair by volatile reference exchange after both components are ready. Retained views and resolved local values stay immutable. Discard clears staged work. The contract assumes a single writer. Discard before publication is the cancellation mechanism. Allocation failure recovery, external transactional cancellation and concurrent writer contention remain unqualified.

Whole-root counts use ordinary counts and one delta, with extra ordinary gap masks when needed. A metre uses its own delta. Partial depths 1 and 2 can inspect 512 or 64 metres even for sparse support, d3 visits eight. Finer partial requests can enumerate a local group. A plain presence mask could reject empty portions but cannot supply exact occupied volume and unknown accounting alone. The delta is shared by all new controls. No isolated maintenance ablation supports a universal price for that summary.

Any positive volume proves presence, even when a full classification is unresolved. ReadMask returns separate positive, gap and heterogeneous planes. A coarse positive bit can coexist with a hole. Consumers requiring exact cells must refine mixed support and respect gaps. Ordered returns positive metre addresses in an aligned 8 m region up to the supplied capacity. Its count alone provides neither a coverage proof nor a truncation certificate. The [independent material client](../experiments/Detail.Sample) reads logical values, with no storage or Godot dependency in the consumer contract.

## Simplification decision

Use the separate map for optional experiments. A full recursive hierarchy is useful as an independent oracle. Bounded groups already skip its physical ancestors. The cost of direct lookup rises when most groups contain just one exception. For repeated access, cache the resolved metre under its observation, without a mutable global cache. Fixed words earn their extra planes where a consumer can directly reuse them. Packed groups are simpler for frequent edits. Automated switching adds a second representation, transition tests and distinct-prefix work without defeating both simple alternatives. Keep the ordinary path independent.

Potential follow-ups include a coarse presence filter for partial or unrelated requests, a more local page edit path, a sparse mask decoder for mixed parent depths, and interval rejection inside a refined metre. Require a demonstrated workload before adding any of these. The [storage](Consolidation.1G-Storage.md) and [traversal](Consolidation.1G-Traversal.md) results bound these proposals.
