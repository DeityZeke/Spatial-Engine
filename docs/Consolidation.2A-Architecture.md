# Consolidation.2A | Ordinary architecture

[Review](Consolidation.2A.md) · [Starting inventory](Consolidation.2A-plan.md) · [API and example](../src/Spatial.Core.Next/README.md) · [Measurements](Consolidation.2A-Performance.md)

## Before and proposed after

```text
Installed today
terrain / heat / integrations → Spatial.Core world + lattice + profile
                               ├ Compact default
                               ├ Lean
                               └ Uniform
research harness → F2 and fixed controls

Proposed ordinary path
writer → pending 16³ patches → Publish → immutable sorted directory
                                             ↑ Acquire
                                 terrain / material / shelter / smoke
independent optional owner → (ordinary view, corresponding detail)
specialized large inherited worlds → Uniform
```

Arrows indicate use or publication. Clients can acquire one observation and pass it through an entire update. No installation change. A composite owner must bind matching publications explicitly. Acquiring two mutable latest pointers independently would permit tearing.

## What the candidate owns

| Source | Role and relation to F2 |
| --- | --- |
| [Contracts](../src/Spatial.Core.Next/Contracts.cs) | Rewritten public values for a signed ordinary grid. Remove dependencies on SpatialLab lattice and benchmark types. |
| [Block](../src/Spatial.Core.Next/Block.cs) | Transfer nested XYZ address arithmetic and minority encoding. One patch supports points and aligned words. Coverage stays separate. |
| [OccupancyWorld](../src/Spatial.Core.Next/OccupancyWorld.cs) | Keep the sorted partition strategy, rewrite change detection, merge and release. Add validation, replacement, cancellation and a batched source path. |
| [OccupancyView](../src/Spatial.Core.Next/OccupancyView.cs) | Own search, summaries, word access and ordered copy. Expose a read-only local handle without a writer cursor. |
| [Traversal](../src/Spatial.Core.Next/Traversal.cs) | Own the scalar interval stepper and clipping arithmetic directly. Share the same scanner across travel policies. Explicit stops for unavailable support, physical work and inspection depth. |

### Storage and mutation invariants

A signed shift by four locates the 16³ root. Low six index bits select x + 4y + 16z. Group eight words into an 8³ octant. Hash the complete signed key into 256 buckets, then compare all three coordinates in sorted order. Hash collisions affect work only. Here a row has a 24 B key and a 24 B descriptor. Structural estimates omit array headers and the runtime. See collected ownership for the whole graph.

Omit known empty roots. All-solid uses no extra payload. One minority location fits inline. Between two and 255 locations use sorted two-byte offsets, inverted for holes. At 256 the raw list reaches the 512 B plane size. A separate 512 B plane appears only when support is unavailable. No fine flag, detail lookup, environmental data or object list is required.

Set, SetCells and Replace share one pending dictionary and freeze path. Validate before staging. Preserve assignment order. Aligned replacement fills complete words, offset replacement expands the bounded cube. SetCells reuses the last patch inside a call. Publication compares normalized content, skips identical roots, clones the bucket directory once and merges only touched rows. A volatile write releases the completed observation. Reuse of immutable arrays requires abandoning mutable patch references on publication. Drop pending capacity above 64 on discard or commit. Pending work still grows with the batch. The cap applies to retained scratch after use.

Direct traversal needs no resident index maintenance. Clip tracks the envelope including unavailable regions. Coarse additionally counts occupied or unavailable roots per 1,024-cell cube. Membership changes copy the summary when needed. Deleting an extreme can rescan all roots. See [costs](Consolidation.2A-Performance.md#traversal-and-optional-maintenance) before opting in.

## Maintenance comparison

[Release metadata and source counts](evidence/consolidation.2a/complexity.csv) · [Counter](../scripts/Consolidation2AReport/Count.cs)

| Scope | C# files | Lines / nonblank | Public / other types | Interfaces / abstract classes | Public methods | Non-framework binary edges |
| --- | --- | --- | --- | --- | --- | --- |
| Existing Core | 57 | 11,643 / 10,515 | 29 / 227 | 11 / 1 | 104 | 0 |
| Ordinary Next | 5 | 799 / 754 | 21 / 7 | 0 / 0 | 73 | 0 |

Source counts omit generated build output and documentation. Metadata excludes special methods but can include synthesized record members. Existing Core also houses research implementations and broader operations. The difference cannot be counted as deleted code. New tests are 182 lines, standalone sample 52, benchmark C# 1,232 and lab files 266. Linked fixture and generated comparison sources remain separate. No benchmark generator runs in the candidate.

* Eliminated within Next are the choice among three historical profiles, the prototype's alternate directory and general reader dispatch. Construction requires no lattice or profile. There is one owner, one address codec, one scanner with optional skips and one commit path. Payload kind checks and traversal mode branches remain.
* Consolidated ordinary reads use the same point and mask semantics. This reduces the chance that one profile silently omits unknown coverage. Consumers still choose whether they need count, proof or ordered positions.
* Relocated complexity includes physical scale and origin, finite query bounds, attachment coherence and conversion of old coordinates and result types. The lab and timing harness still select historical implementations. The two assemblies duplicate grid and ray arithmetic while both are maintained. Shared boundary tests matter during that period.
* Preserved independently are arbitrary inherited authority, specialized query families and historical controls. Porting every research switch would reintroduce their maintenance burden. Revisit only when a concrete consumer needs one.

## Detail boundary

The [binary example](../examples/Next.Sample/Program.cs) pairs an old base view with one explicit refined mask. Within that toy contract all other supported cells are declared homogeneous. The attached metre overrides its ordinary bit. Unknown outside remains unknown. This tests ownership, without a general mixed-depth query implementation.

[1G](Consolidation.1G-Traversal.md) measured distant-detail penalties including 46.31 to 125.77 µs on a 4,096 m ray. Preserve G2 grouped exceptions and G3 word pages as options. Later test per-root presence, per-brick presence masks, refined-root-only summaries, bounded discovery, direct intersection with isolated exception bounds, local representation selection, grouping fine bricks inside concentrated metres and returning to ordinary stepping after each refined interval. Retain the XYZ slot and stale-parent tests. Require exact mixed-depth proof before exposing composite answers.
