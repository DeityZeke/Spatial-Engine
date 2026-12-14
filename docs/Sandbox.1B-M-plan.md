# Sandbox.1B-M preregistration

Start clean on main at 8e4efb79a0d60fb9c7d7abeff67889f76a742f5d. Accept [Sandbox.1B](Sandbox.1B.md). Retain [its plan](Sandbox.1B-plan.md), historical results, [bounded demand](Sandbox.1A.md), [Hash256 publication](R1.7H4.md) and [WSVT dispositions](WSVT.0.md). Only local edit timing and memory characterization are authorized.

## Questions and comparisons

1. Does Compact retain its sparse advantage at 10× and 100× resident locations, in tracked slots and live bytes?
2. Where do fixed and adaptive dictionaries meet or beat Compact by density, layout and accounting boundary? Report adjacent sampled brackets, no fitted thresholds.
3. How much does equal occupancy change storage when 4³ brick coverage changes?
4. Does a mixed terrain with solid interiors change the ranking?
5. How much do eight retained revisions add, split between payload and directory?
6. How much of the original published edit trend survives a general coordinate mixer?

## Frozen configurations

- Compact stays Wide64, two-level pages, Hash256. No Core changes. M2 uses the accepted published 16³ dictionary, unchanged inner hash, copy-on-write and 512 B binary arrays. Replace only partition selection with RootPartitioning.Index(key, Hash256), which mixes signed axes before masking. Preserve low-byte selection for the original timing control. Both have 256 root references. No hash sweep.
- M3 is a **frozen known-binary control** with the same keys, 256 mixed partitions and one array reference per entry. Missing is empty. A shared zero-length sentinel represents full. Otherwise sorted ushort local indices compete with 64 ulong words. Both have the same reference and estimated x64 24 B array header. Round payloads to 8 B. Sparse wins through 252 entries, 253–256 tie and use dense. No writer, gaps, history, ray or consumer claims.
- Windows 10 build 19045, Ryzen 7 7800X3D, 31.15 GiB RAM, 16.74 GiB available at planning. Release .NET SDK 11.0.101, default runtime, tiering, PGO and timer. Serial processes. Require 8 GiB free at launch, guard 4 GiB worker private and 6 GiB free during large runs, with 3 GiB managed hard limit for memory workers. On capacity failure keep evidence and step down to 409,600 then 204,800 for all configurations if needed. No wider search. One replacement only for invalid execution. Short correctness and feasibility smoke excluded.

## Edit timing

27 workers, 64 / 1,024 / 8,192 remote sites on the original expanded seed 71623, Compact / original / mixed, three rotated rounds. Fixed interior, seam and eight-cell groups exactly as ExpandedWorker.Local, alternating add/remove, current ownership. Repeat the original 32-edit sequence 128 times per pass. Include assignment, validated edit, publication, dirty clearing and change count. Eight untimed-for-selection warm passes per category interleaved, then seven measured passes. Preserve all pass times and thread allocations. Record before/after directory occupancy, validation and one final action per trace, plus an untimed distributed eight-site update. No other timing.

Use median of worker medians, individual range and percentage of median. Flag within-worker drift when the first three and last three measured medians differ by >15% of the overall median. Keep flagged data and qualify affected comparisons. Clear differences require the same sign across three pairs, >10%, greater than either full worker range and >1 µs per complete 4,096-operation batch. Compare original versus mixed, mixed versus Compact, within-profile endpoints. Report copying separately.

## Memory fixtures

42 primary workers (14 inputs × 3 representations) plus one independent repeat for each profile on R8192, R819200, scattered 256 and terrain, 54 memory workers total. Integrate history in the maximum R and terrain workers. Total 81 valid workers. No adaptive tuning.

- R uses only Sandbox.1B remote content, in increasing site order. 8,192 / 81,920 / 819,200 sites with X = 8192 + 32(i mod 128), Z = 8192 + 64 floor(i/128), Y = 0. Repeat 1, 3³, 4³ and every third cell of 5³ (sum of local axes divisible by three). Use original 1,000× signed envelope. No local population.
- B uses 128 × 64 signed contiguous chunks centered on X/Z zero at Y=0. Clustered cuboids 1³, 4³, 8×4×8, 8×16×8, 16×8×16 and 16³. Scattered 64 / 256 / 1,024 / 2,048 fill each 4³ brick equally using an odd-stride permutation of its 64 local indices offset by brick and seed. Identical input enumeration order.
- T covers 512 × 128 × 512 cells centered on zero. Integer triangle-wave slopes, a 16 m step at X=0, periodic horizontal tunnel network and chambers below the surface, nine elevated hollow structures. The fixture source fixes the precise functions. Count exposed faces by six adjacent analytical tests.
- Stream one chunk at a time through one reusable 512 B mask. One initial publication, unchanged writer capacities. Verify exact sets, counts, signed boundaries, deterministic points and canonical hashes. History toggles one cell in each of 64 distinct represented locations in eight ordered groups of eight (evenly spaced R sites and T underground sites). Validate every changed point in each view. No timing.

## Accounting

Warm code and baseline probes on a small discarded world. Use isolated no-inline scopes, forced blocking compacting full GC, wait for finalizers, second full GC and GetTotalMemory(false) at each boundary. Keep graphs alive explicitly. Record complete current writer and reader B, then frozen A after writer release. Drop world E. For history rebuild identical authority in the same worker after cleanup, measure eight predecessors C and post-retirement D on that same edited state, then drop E. Compare C minus D. Exclude verification buffers and accounting walks from live ownership. Record construction allocation, sampled managed and process peaks, collections, final staging capacity, committed heap, LOH, fragmentation and working set separately.

Use Sandbox.1B deduplicated backing slots (x64 44 B reserved dictionary slot including bucket, 8 B root references, payload arrays and Compact page arrays). Exclude object headers, wrappers, padding and allocator slack for all. Explain residuals with counts and measured writer and reader deltas. Report bytes and normalized rates. Flag baseline residuals above max(16 KiB, 2% of reader), nonpositive live deltas or repeats differing by >2% for investigation. Treat managed differences within max(16 KiB, 2% of larger value, observed repeat ranges) as unresolved. Report tracked differences exactly. No universal score.
