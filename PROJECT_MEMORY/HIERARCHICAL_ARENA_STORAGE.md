# Hierarchical arena-backed SoA

This is a future research specification. HA-SoA is a working name for a family of independently testable storage ideas. The immediate questions come from H3’s association layout, H4’s localized directory publication and H5’s payload-page table measurements. [H3 associations](../docs/R1.7H3.md) · [H4 publication](../docs/R1.7H4.md) · [H5 evaluation](../docs/R1.7H5.md)

## Independent logical and physical ownership

A logical bin, child or parent may rent a range from an arena. Children can rent different capacities, formats, record sizes and policies. An empty bin can have a logical address without occupant backing. A parent can manage several child arenas within the same backing allocation. Each child can have independent capacity, occupancy, reconstruction and retention even when it shares an allocation with other children. Physical memory parentage can follow allocation and workload locality independently of spatial ancestry.

A parent-local structure of arrays could store child identity, relative offset or handle, capacity, active count, allocation map, version and optional summary in separate numeric columns. A child can own a logical range over selected columns or a shared occupant-ID range. Current parent-packed spatial records primarily reduce hierarchy and traversal cost. This research adds growth, movement, fragmentation, publication and reclamation to that comparison.

Keep five units independently configurable. The spatial unit defines an address and authority. The allocation unit defines rental and growth. The processing unit defines the span presented to a consumer. The publication unit defines what replaces atomically. The reclamation unit defines what can be reused after readers release it. A large processing group may enumerate small independently replaceable segments. Repacking an entire immutable parent for one small child edit risks recreating the flat-directory copying cost inside a parent.

## Bitmap allocation and growth

An allocation bitmap indexes actual slots. In a 64-slot arena a `ulong` can encode allocation state, trailing-zero count can find a free valid slot, population count can report use, and set-bit scans can enumerate live slots. A separate presence or authority mask represents spatial occupancy, associated IDs, unavailable coverage or application activity. Those relationships can change independently.

Investigate stable-hole fixed slots, fully packed records, segmented packing, size-class rental, inline singletons and overflow ranges. Sample size classes include 1, 2, 4, 8, 16, 32, 64 and 128 records. Growth may rent a larger range and copy live records. Evaluate stable handles, sequential processing, internal and external fragmentation, growth traffic, compaction, indirection and unchanged sibling sharing. A few retained holes may cost less than repeatedly rebuilding a packed segment.

A parent availability map can identify children with free capacity. Separate masks can track presence, available capacity, full children, nonempty children or changed regions. A one-bit free summary supports fixed-slot requests. An aligned variable-size rental may need size classes or free-run information. For a masked word of valid free slots the following intersections find possible starts for a run of a given length.

```csharp
ulong pairs = free & (free >> 1);
ulong groupsOfFour = pairs & (pairs >> 2);
ulong groupsOfEight = groupsOfFour & (groupsOfFour >> 4);
```

Account for valid capacity, alignment, bitmap word seams, ownership, double release, generation checks, fragmentation and the exclusive or concurrent allocation contract. Measure single-word and multiword boundaries independently.

Possible relative references include byte offsets, record offsets, page offsets and compact child descriptors. Check range and generation before reuse. Stable record identity survives movement between physical slots. Preserve fallback for larger spans, versions and incompatible widths.

## Coherent publication and retention

A parent may publish a coherent set of child-version references. Unchanged children retain the prior version. Writers can rent backing for changed children, fill it privately and publish their descriptors in one view. Independent producer clocks can coexist with a coherent acquired view. A consumer that accepts independently sampled child revisions needs its own declared semantics.

The proposed rings within rings admit several experiments.

1. A parent publication ring references child versions with independent lifetimes.
2. Parent-owned circular address space rents child publication segments.
3. A consumer rotates bounded preparation buffers.
4. A regional change ring exposes recently changed records or handles.
5. Independently reclaimable segments are grouped by likely retention duration.

For each option, define when a slot can be reused, who owns or pins it, generation checks, epoch or reference tracking, overflow capacity, backpressure and bounded failure. A wrap can encounter a version still held by a reader. That version needs safe retention until release. Readers must observe one complete publication even while edits and reclamation proceed. Measure sparse and bursty changes, slow readers, retained 2/8/32 histories and fixed-capacity overflow.

Change rings can support independently paced refresh for networking AoI, rendering, physics, wind, light or sound. Keep authoritative state available independently of ring contents. A consumer falling behind a wrap needs an explicit overflow indication and a resynchronization path to a verified current revision. Each consumer owns its read cursor, so one consumer's progress cannot clear another consumer’s changes.

## Bounded research sequence

| Experiment | Smallest useful proof | Measurements |
| --- | --- | --- |
| Stable-hole bitmap slots | Random allocation/release with an independent model and stale handles | Alloc/release tails, occupancy, live bytes, fragmentation |
| Size-class child rental | Move one growing or shrinking child between classes and keep unrelated handles stable | Copied bytes, peak capacity, growth latency, external fragmentation |
| Parent-local associated IDs | Inline singleton and contiguous multi-ID ranges under signed bin ownership | Exact query/collision proof, rank cost, bytes per object, updates |
| Direct retained traversal | Compare one lookup per terminal against direct association descriptors under identical spatial queries | Reader work, payload locality, metadata tax, throughput |
| Segmented publication | Change one child in a large fixed processing group with held readers | Local reconstruction, reused siblings, current and historical bytes |
| Versioned segment reuse | Replay stale handles, slow holders and wrap at bounded capacity | Collection, backpressure, reader/writer tails, failed allocation behavior |
| Hierarchical availability | Allocate fixed slots and aligned runs across shard seams | Probe counts, false eligibility, mask maintenance and skew |
| Regional change cursors | Two consumers at different rates and one forced overflow | Verification, refresh cost, wrap recovery and missed-change detection |
| Grouped payload-page directory | Hold one changed page fixed as the reference table grows | Lookup premium, table bytes copied, history and completed object workload |

Use H5’s measured costs to decide which proof to run first. A small grouped payload-page test and a simple fixed-slot rental test can establish independent value before composing direct association readers or nested version rings. Future simulations should supply real allocation, preparation and publication patterns before this becomes a shared storage contract.

After R1.8 the [provisional occupancy boundary](../docs/R1.8.md) supplies a managed view and logical identity contract against which a later versioned arena can be validated. Keep consumers able to retain one acquired revision and release it independently. Evaluate the capacity-dependent grouped payload-page table as an isolated test before coupling it to rental, compression or versioning. Publication-scoped writer scratch reuse can also be evaluated separately from recyclable backing. The [context-derived encoding research](CONTEXT_DERIVED_ENCODING.md) supplies independent width, relative encoding and prepared-range candidates.
