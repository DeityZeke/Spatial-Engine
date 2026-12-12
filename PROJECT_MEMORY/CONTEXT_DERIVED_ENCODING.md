# Context-derived exact spatial encoding

Future research complementing [hierarchical arena-backed storage](HIERARCHICAL_ARENA_STORAGE.md) and [component composition](COMPONENT_COMPOSITION.md). The owner drew inspiration from a [Vercidium voxel rendering demonstration](https://www.youtube.com/watch?v=40JzyaOYJeY). Its workload and reported performance cannot predict CPU-side kernel results.

## Derive invariant information from the owner

Spatial parent, logical depth, local position, parent origin, record format, size class, stride, shared properties and acquired backing identity can supply context for decoding a record. Store differences local to the group when the ownership contract supplies the remaining information. Detached records require reconstructed context or an explicit copied identity. Never reuse a relative offset as an application identifier.

Eight integer positions per axis require three local bits per axis, nine bits total. Compare authoritative encoding to prepared-only encoding. Require signed seams, half-open ownership, sub-tick precision or an exact fallback, loose ownership, cross-region moves, re-encoding, exact distance/ties and stable identity across relocation. For a four-way step, local XYZ needs six bits and XY needs four. A wide physical subdivision adds two logical levels. Separate packed X/Y/Z paths (30 bits per axis at depth 30) may help neighbors, ancestry, range rejection and distances. Compare to Morton and compressed prefixes. Preserve odd depths.

## Exact context-derived widths and locality

With remaining logical depth d, a full region contains 2^(3d) finest cells. The inclusive interval from zero through full needs 3d + 1 bits. At depths 2, 5, 10, 21 and 30 the standard candidate widths are 8, 16, 32, 64 and 128 bits. H5 measured roughly 4 MB of 80 B summaries across 50,000 branches in the 8.17 MB native sparse case. Measure occupied and unavailable counts, local bounds and offsets separately. Preserve exact depth-30 math and parent totals. Compare managed layout/alignment and decode cost, along with nominal bit savings. [H5 memory evidence](../docs/R1.7H5.md#memory-preparation-and-sustained-behavior)

Parent-local common properties, palettes, sparse overrides, deltas and numeric columns may reduce stored bytes for material, environmental samples and tags. Quantization requires explicit consumer fidelity rules. Preserve exact occupancy and its evidence. A hypothetical 32-bit descriptor could use 16 offset bits, seven count bits, three capacity-class bits and six flags. Compare packed words to SoA and include overflow, alignment, addressable extent, reserved values, generation checks and acquired backing lifetime.

## Separable axis masks

For four positions per axis, one-hot or multibit X, Y and Z masks need 12 bits, or eight for XY. For example X=0110, Y=1111 and Z=0011 select their Cartesian product. Useful candidates include slices, directional row or column processing, edit preparation and grouped filtering. A 16-bit descriptor can hold these masks.

A presence projection supports conservative rejection when a queried axis has no overlap with the corresponding complete applicable projection. Overlap on every axis leaves cross-axis correlation unresolved. Occupancy, possible occupancy, unavailable coverage, association presence, allocation, activity and changes each have different semantics. Native projections must account for inherited authority. Closest-hit proof still depends on earlier unavailable coverage. Compare projected rejection to existing 64-bit exact child and occupancy words. Avoid recurring storage of a duplicate filter where it brings no benefit.

An exact separable encoding is possible only if expansion of axis projections reproduces the complete authoritative word. Derive projections, expand, compare and retain the original word as fallback. Candidate patterns are singleton, rectangular region, plane, layers, columns and uniform coverage. A diagonal pair expands to four potential cells and requires the fallback. Define tags, lossless reconstruction, normalized mutation and fallback transitions. Three 16-entry `ulong` tables cost 384 B of raw payload. One table with 4,096 entries costs 32 KiB. Compare masked expansion, extraction and end-to-end use including lookup locality and CPU work.

Update projections by affected child, grouped batches or optional preparation. Last-contributor removal must clear the bit. A stale positive is legal only in a declared conservative scheme. A false negative is unsound. Attribute maintenance and history costs separately from filtering. Compare parent-local columns and vectorized batches while holding exact retained proof, result size and mutation demand constant.

## Boundaries, templates and prepared ranges

Exposed-face masks should distinguish known-empty neighbors, unavailable neighbors, material transitions and cross-terminal faces. Analytical full regions can process faces without enumerating interior cells. Benchmark this only for consumers whose operation depends on the boundary, such as obstacle preparation and interfaces. Keep volume authority for operations requiring it.

Uniform regions, boxes, half-spaces, layers, shared patterns and immutable template-plus-override backing can eliminate representation records. Exact overlap authority, chronology, inherited overrides and unavailable proof remain mandatory. Prepared backing-range lists can contain backing identity, offset/count, format, revision and decoding context. Borrowed ranges must retain their source or acquire a coherent replacement. Compose this with arena measurements only after each independent mechanism is understood.

## Bounded experiments

| Candidate | Small comparison | Measure |
|---|---|---|
| Exact field widths | Same summary inputs at several remaining depths | Reserved and live bytes, updates, decode and array alignment |
| Parent-relative preparation | Exact signed positions, seams and grouping by current parent | Whole-cycle prep, moves, distance, fallback frequency |
| Packed descriptors versus SoA | Same ranges and overflow rules | Decode, line/scan cost, lifetime and peak allocations |
| Native depth-aware summaries | Sparse heterogeneous versus analytical full roots | End-to-end count and publication, historical bytes |
| 12-bit conservative projection | Shuffled rays and boxes over sparse and dense parents | Rejections, false positives, backing reads and mutation overhead |
| Exact separable occupancy | Rectangles, diagonal and irregular words, replacement with fallback | Encoding distribution, size, lookup and transition cost |
| Separate packed axis paths | Odd depths, signed seams and parent-neighbor scans | Reconstruction, traversal and distance cost |
| Parent-wide vector rejection | Batch projection descriptors versus baseline exact words | Scanned descriptors and total time under equal requested output |
| Boundary masks | Fine reference versus native analytical interfaces | Known-empty/unavailable proof, contact accuracy, updates |
| Palettes and templates | Common values with localized overrides | Exact semantics, fallback overhead and edit amplification |
| Prepared backing ranges | Repeated regional processing and independent publication | Construction, crossover, invalidation, retained lifetime |

The provisional occupancy API stays independent of physical encodings. Each experiment needs separate scope and correctness evidence before composition.
