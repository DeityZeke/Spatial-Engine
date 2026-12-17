# Consolidation.1D | What is allocated

[Decision](Consolidation.1D.md) · [Plan](Consolidation.1D-plan.md) · [Library](../experiments/Spatial.Micro) · [Public client](../experiments/Micro.Sample/Program.cs)

## 1–5. Clean sheet and logical identity

Start with half-open signed coordinates and small independently published arrays. Choose a common physical unit for the hot consumer and represent exceptions explicitly. Make occupancy, scalar fields and discovery independent. Require evidence for each additional encoding. An independent implementation makes it possible to measure the costs that this simple description leaves out.

```text
Logical root                             Allocated for one fine exception
16 m    d0   ── 8 m ── 4 m ── 2 m        View ── 256 partition references
                               │                      │ one nonempty
 1 m    d4   ── ½ m ── ¼ m     │                  Entry[1]
                        …      │                      ├─ key + uniform base
 1/1024 m d14  ◀───────────────┘                      └─ Fine[1]

Ordinary dense base                      Ranked base
8 octants × 8 bricks × 64 cells          presence word + k exception words
       64 consecutive words              rank = popcount of preceding bits
```

The public Core DomainLattice(14,4,4,4) supplies coordinates, parent and child math and bounds. A root is 16 m. A tick is 1/1024 m. Ordinary queries use signed integer metres within [−2⁴¹,2⁴¹). Fine samples and scalar origins/steps use ticks. Cell addresses must come from this lattice. Local subdivision at d0 through d14 requires no node. A logical volume may be absent, inherit the uniform base, resolve into a physical word, enclose multiple exceptions or lie inside an override.

[Addressing](../experiments/Spatial.Micro/Region.cs) uses bits 9–11 for octant, 6–8 for brick, 0–5 for x + 4y + 16z within a brick. Right shifts select signed roots even at negative boundaries. Neighbor discovery uses arithmetic on these coordinates and ordinary samples. Address overlap is resolved with half-open bounds. There is no neighbor graph, general spatial join or nearest-neighbor index.

## Record and publication lifetime

| Part | Layout and costs |
|---|---|
| View | 256 references plus revision and optional bounds/coarse table. No tick loop. Ordinary lookup hashes a signed key and binary-searches its partition. |
| Entry | 24 B signed coordinates plus 32 B tile. The measured 56 B struct stores three references, occupied count, inline index and polarity with alignment. Entries share exact-length arrays. |
| Base | Missing is known air. Uniform full uses count and inverted background. One minority bit is inline. Otherwise choose aligned ushort indices, ranked words, or 64 dense words. |
| Coverage | Optional 64-word unavailable plane, disjoint from occupied. Explicit unknown-only regions stay resident. |
| Fine | Optional local flat array. Each 20 B record stores three tick offsets, edge and state. Sampling chooses the smallest containing edge. |
| Scalar | Independent immutable 4³ block of signed integer values, origin, power-of-two step, revision and active axes. Single writer edits via 64-value scratch. |

```text
writer   ── staged patches ── sort by partition and key ── release staging
     │                                    │
old view ── untouched arrays ──────────────┼── new view ── atomic publication
     └───── old changed array              └── merged array
              retained by readers                  │
                                   unchanged payloads shared
```

[Publication](../experiments/Spatial.Micro/Publication.cs) has one writer and immutable observations. Acquire is a volatile read. A first ordinary point against a known uniform root can change its descriptor directly. Whole root replacement drops enclosed detail. Multiple edits may thaw 64 words and optional coverage once per touched root. Fill of an 8 m subvolume issues 512 ordinary assignments into bounded scratch. Even though the result takes nine words the construction work matters. The design avoids a world-sized dense temporary. There is no special bulk loader. Staging above 64 reserved slots is abandoned on commit or discard. Nonempty batches advance revision once including cancellation. No pending changes means no new observation. Repeated writes are ordered. Old snapshots keep their arrays until released.

For K touched keys, sort costs O(K log K), sizing uses binary searches, then merge scans the affected partitions and copies their entries. Publication also copies 256 references. Hash skew or increasing residency within a partition can increase the cost even for one edit. No unchanged partitions are copied deeply. Optional discovery rebuilds bounds or coarse summaries by scanning all resident entries after every nonempty publication. This intentionally simple policy exposes its full maintenance cost.

## Examples and limits

1. **One hole.** Fill a root, then clear one cell. The polarity bit and a 12-bit local position in a ushort suffice. Restoring the cell returns the uniform form. A reader acquired between edits retains the hole.
2. **Cluster.** Set an aligned 4³ block. The first point is inline. On the next change a local plane becomes scratch. Freeze counts minority bits and touched bricks. One presence word and one XOR word cost 16 B. If the very same population spans all bricks the sorted 128 B payload wins. No shifts of published arrays are allowed. New arrays are built on change.
3. **Fine window.** Replace a d6 address inside a full region. Only the enclosing region needs an override list. A second edit inside it inherits the d6 value. Parent replacement removes enclosed overrides. Writing the applicable inherited value removes a redundant override. Eight equal leaf siblings fold upward, including into the ordinary base. Independent edits can still leave a semantically uniform set of nested overrides without a globally minimal encoding. No general optimal condensation claim.
4. **Observed doorway.** The [test](../scripts/Consolidation1D/FineChecks.cs) fills eight 4 m volumes, alternates a two-cell opening four times, adds two narrow openings, eight quarter-metre partition cells and one finest obstacle. Seven other logical volumes remain full. At origin 0 the room changes from 72 base bytes to 72 plus 11 fine records. At +12 or −4 m the two-root room keeps 80 base bytes. Only one entry is rewritten for the corner change. Removing one window preserves the other. Replacing the corner restores original structural counts. This structural fixture differs from the hollow display room.

[Fine resolution](../experiments/Spatial.Micro/Refinement.cs) scans a region's explicit overrides for each fine sample. Logical class descends when needed for fine evidence, potentially visiting all ordinary cells of a refined root. A deep isolated point does not allocate implicit siblings. Restoration is local. Broad parent changes replace detail without preserving or rebasing it. The algorithm is unsuitable for large numbers of independently changing sub-metre edits without further evidence.

[Ordinary reads](../experiments/Spatial.Micro/Queries.cs) and [rays](../experiments/Spatial.Micro/Traversal.cs) operate at 1 m. A refined root requires At or Logical. Ordinary queries reject it and a ray entering it stops unresolved. The inspector exposes base words separately. Closest and any proofs apply to clipped, aligned query worlds with physical budgets. No equivalent fine ray, full production occupancy API, general volume enumeration, moving frame, broad phase, persistence or cross-owner transaction was implemented.

## Independence and reuse

The library references only public Core math and contracts. The scalar [stepper](../experiments/Spatial.Micro/Stepper.cs) adapts Core's clipping and tied crossing arithmetic, omitting special constructors. Traversal adapts the 1C outer loop. Rank uses standard scalar popcount. Compact TreePage has related presence/full branch packing. The 1C-L nested permutation is reused mathematically. The sorted directory, ownership, freeze decisions, sparse brick encoding, overrides, queries and scalar publication are independent. No A or conventional backend powers C.

The research executable uses existing benchmark friend access for comparison controls, links the 1C-L integration workload, adapts existing observations and compiles the Viewer surface loop with a substituted read type. The separate public client requires none of these adapters. [Exact axes](../experiments/Spatial.Micro/Scalar.cs) require no occupancy data or synchronized updates. A new field needs coordinates and a local reader/owner, with explicit consumer sampling and no global registry. This convenience does not confer cross-field consistency between independently selected revisions.
