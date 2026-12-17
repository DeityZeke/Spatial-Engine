# 1E | Component evidence

## Before correction

The original C branch searches at Change, materializes 64 calls to Word even for one existing exception, packs again, copies the outer array, allocates a dirty array, looks up old length and linearly walks the bucket prefix. Sorting already skips one key. Optional discovery rebuilds even for identical membership and calls Measure for its counter. L2 expands sparse indices directly. In the first parts worker window 2, C decode including patch took 272 ns, dirty array 21 ns, length search 19 ns and outer clone 116 ns. These overlapping probes cannot predict end-to-end savings.

C's resolved checker sample still took 12.5 vs 5.0 ns in that window. Descriptor copy versus reference was 13.9 vs 12.7. Test the dense branch and one-key splice, keeping the parent and full fallback. Bulk speed, copies and descriptor causation remain open.

## What the controls share

[Matched pairs](../experiments/Spatial.Hybrids/Pairs.cs) · [private imports](../experiments/Spatial.Hybrids/Import.ps1) · [original controls](../scripts/Consolidation1E/Owners.cs) · [raw partitions](evidence/consolidation.1e/matrix/matrix1.jsonl)

| ID | Directory and local owner | Mutable lifetime | Verified use here |
|---|---|---|---|
| E0 / L2 | Hash256, dictionary, nested C2 | retained | ordinary including gaps, masks, regions, order, travel and consumers |
| E1 | same | trim idle capacity above 64 after publish | same ordinary support |
| E2 / C | signed hash, sorted arrays, adaptive tile | discard above 64 | ordinary plus logical detail, original refined-ray fallback |
| M1 / M4 | C hash, dictionary / sorted, nested C2 | discard above 64 | ordinary points, replacement by point, snapshots, aligned words |
| M3 / M2 | C hash, dictionary / sorted, adaptive tile | same | same ordinary subset |
| One | C with one-key path | C | one-key isolation plus batch fallback |
| Direct | original publication with logical masks | C | depth 0–14 replacement |
| Local / Fast | neutral sharing when indexed, otherwise One | C | dense read branch in Fast, ordinary masks and terrain copy unchanged |
| Tile / Physical | C read-only octant alternatives | eight stack words | X-fast or explicit physical order |
| Grouped | optional prepared read index | rebuilt separately | one-depth same-root sample only |

No production hooks. The timing build includes the same C bodies in a separate namespace so partial methods can reach private data. It links original L2 sources. It compares the new logical writer to the separate Micro DLL. Exact fixtures use the same scoped half-open lattice and unavailable evidence. Plain Compact/Lean have whole-brick unknown input here. Fixed lacks a direct 4³ binding in the original terrain seam. No such omissions are counted as faster answers.

The ordinary factorial uses a value-type specialization. A call chooses the directory once per find. Each edit initially owns 64 words plus coverage as required. The C2 adapter freezes via Block.Edit and recounts the staging plane. Its field initializer allocates a redundant scratch array before the supplied plane replaces it. C freezes with Tile.Pack. This overhead and the different Word decoders belong to the matched local packages. A contrast between M1 and M3 cannot attribute staging traffic solely to final encoding. Entries are 24-byte keys plus 24-byte C2 or 32-byte C descriptors. Dictionary models add 8 B link/hash and 4 B bucket per reserved slot. Sorted slot sums cover output including replacements. Dictionary counts cover old entries cloned. Neither is a hardware traffic measurement. Add a 2,048 B outer reference vector per publication, array headers and payload work. Managed live deltas include these additional owners.

## Scope of the corrections

[Single](../experiments/Spatial.Hybrids/Single.cs) expands an existing singleton directly into mutable scratch and splices the frozen entry using spans. It retains the common Change lookup and staging dictionary. It still searches again to locate the splice. A second key goes to the original merge, including original sorting. Effects of singleton decode and splice within One are confounded. Bulk fallback preserves the contract. Ordinary cancellation still advances one revision. Empty publication reuses the reader.

[Local](../experiments/Spatial.Hybrids/Local.cs) installs full base words or the shifted 2³ mask, clears enclosed overrides and updates gap bits in parallel with value assignment. A write target can already have the requested value. Distinguish selected words from changed content, full scratch decode, packing scans and bytes frozen. 16 m replaces a descriptor, 1 m and finer delegate to C. The optional discovery owner covers **any represented key**. Shared indexes work because bounds and coarse groups depend only on this set. Presence changes still rebuild, even for an interior deletion. Reindexed counts one pass over final residents. Original Measure adds a second diagnostic pass for indexed rebuilds. In Local the neutral precheck can freeze twice. This is extra changed-key work, with no enumeration of unrelated partitions. No claim that a single public observation can carry arbitrarily mixed resolutions to every consumer.

## Fine support

[FineCast](../experiments/Spatial.Hybrids/FineCast.cs) clips the world and traverses 1 m cells. It charges each cell and each override tested for support. A touched cell alone gets a tick-space DDA at its smallest applicable edge. It charges each fine step plus the full list before calling Value. Positive-length intervals, aligned planes and simultaneous tie advances preserve nearest support. A candidate identifies the ordinary cell and the first occupied traversal interval. It need not span an entire constant run. A prior gap withholds proof. Exhaustion returns WorkBudget. This experiment supports closest only within ±2²⁰ m, origins in integer 1/1024 m ticks and zero or signed powers of two from 1/1024 to 1024 per direction component, with a nonzero vector. Arbitrary obliques and larger inputs withdraw at InspectionDepth. The original Cast retains its broader ordinary domain and conservative refined-root fallback. No acceleration of long empty space is claimed for FineCast.

The small dense oracle builds a separate signed 1/8 m map and intersects each occupied and unknown box analytically. Compare proof, stop, cell and entry, with separate single-feature interval and millimetre tests. Tests include an inherited hole crossing the entire cell, partial opening with nested solid, thin wall, earlier gap, nearby and remote detail, reverse, shallow, edge and corner. This establishes feasibility within the tested subset. The approach can multiply a linear list scan by 1,024 steps inside a cell. Keep explicit budgets.

## Directional check

[1D scalar](../experiments/Spatial.Micro/Scalar.cs) stores four altitude values in 16 payload bytes. Uniform costs 4, dense 256. With 32-bit exact values and a byte position padded to an 8-byte record, a separate sparse array would cost 16 + 8k payload for k exceptions. On x64 allow another reference and roughly 24 B array header, plus alignment. One disturbance then costs about 56 B beyond the shared base descriptor and base-array header, four cost 80 and 26 reach 256. Restore the last by dropping the exception array. The current independent scalar example promotes directly to dense. AHFF already investigated inherited exceptions and canonicalization, so this arithmetic alone supplies no evidence for another field representation. No field solver change.
