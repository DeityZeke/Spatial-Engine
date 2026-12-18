# 2C · Activity, charge and fidelity

[Overview](Consolidation.2C.md) · [Numerical evidence](evidence/consolidation.2c/Quick/proof1.jsonl) · [Heap worker 1](evidence/consolidation.2c/Research/memory1.jsonl) · [Heap worker 2](evidence/consolidation.2c/Research/memory2.jsonl)

## What stayed exact

S0, S1 and S2 publish ordered cells, emission and removal, cumulative transfer counts, vent revision, per-port means and rates, escapes, exterior mass and balance on the same requests. Comparisons require equality without numeric tolerance. .NET equality does not distinguish signed zeros. No unexplained differences observed. Retained views checked again at the end. Both 16 and 32 plane hatch probes matched surrounding supply through first discharge, closure and reopening over 32 requests. Reopening a wet roof left the same exterior allocation in place.

| Wet step | Inventory outside | Cumulative roof net | Exterior cells | Starts | Stops | Retired mass |
| --- | --- | --- | --- | --- | --- | --- |
| 0 | 0.00000 | 0.00000 | 0 | 0 | 0 | 0.0000 |
| 1 | 0.00000 | 0.00000 | 0 | 0 | 0 | 0.0000 |
| 2 | 0.00930000 | 0.00930000 | 16384 | 1 | 0 | 0.0000 |
| 7 | 0.0995972 | 0.0995972 | 16384 | 1 | 0 | 0.0000 |
| 9 | 0.0815433 | 0.0995972 | 16384 | 1 | 0 | 0.0000 |
| 200 | 0.00000 | 0.0995972 | 0 | 1 | 1 | 9.6919e-8 |
| 205 | 0.0416178 | 0.151459 | 16384 | 2 | 1 | 9.6919e-8 |

Arrival on step two follows deposition on step one. Close before step eight, remove the source and enable decay 4/s. Inventory outlives closure. Historical retirement charges 9.69 × 10⁻⁸ across inventories before reopening at step 201. This proves safe storage release after a declared numerical cutoff. There is no observed finite-time disappearance by pure exponential decay. Exact separate retirement was demonstrated by geometry displacement, including four proof cycles and ten paced cycles per worker.

S3 and S4 reused the Fine sealed flux law. In a bounded 8 m corner test, two emitters start on tick 1, one moves on tick 18, both stop at tick 80. Every cell at ticks 1,2,10,19,48,80,112 was compared against Fine, including block edges 4,8,16 and a duplicate adaptive run. Max absolute error 6.11 × 10⁻¹⁶, below the locked absolute and relative gate. At 112 the vertical centroid was 2.590 m and top plane inventory 0.001981. Positive support reached every cell. The short case alone cannot validate a descending layer.

Restored 1,024 s checkpoints gave 2,048 units within 1e−8, 2.5 m contiguous layer depth in both (≥half of each plane at ≥0.1), centroids 7.298502 m Fine and 7.298446 m C3. C3 retained 640 slab leaves among 7,040 records with 21,636 links. A new fine step from C0 with sources removed differed by at most 1.14 × 10⁻¹⁴ per cell. Restoring history tests the accumulated state and its continuation. Generation of the preceding 40,960 requests remains [historical evidence](Sandbox.6A-C.md).

After replacing a blocker, previously inaccessible air received smoke exactly one step ahead, the second cell remained empty. Coverage distinguishes unavailable, outside and solid through Region.State plus bounds. A test replaces altitude-dependent wind, vertical drift and prescribed rise after eight ticks, returns missing for selected low cells, then removes the provider after fifteen. Missing falls back to intrinsic behavior and increments a counter. The 20-step centroid moved from 18.000 to 18.092 cells in X and 3.908 to 4.005 in Y. This combined diagnostic is independent of the historical [6D](Sandbox.6D.md) temperature law. It cannot isolate the individual physical effects. Independent smoke, smoke with drift and smoke with heat passed [binary checks](evidence/consolidation.2c/verifyQuick/clients.txt).

## Physical ownership

Twelve simultaneously live owners per measurement, warmed fixture then forced collections only in diagnostic heap accounting. Estimated per-owner heap deltas include directory, sources, scratch, masks, list capacity and object overhead. Payload B includes mass + equal spatial capacity for scratch + one bit per slot. Directory column counts available key slots. Traffic includes construction and advancement before observation. View heap is incremental, with no additional geometry in these cases.

| Case | Lane | Edge | Slots | Wet | Mass values | Directory | Payload B | Owner B | View B | Traffic B |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| empty | S3 | 4 | 0 | 0 | 0 | 0 | 0 | 388 | 144 | 416 |
| empty | S4 | 4 | 0 | 0 | 0 | 0 | 0 | 414 | 144 | 416 |
| single | S3 | 4 | 3968 | 1703 | 3968 | 89 | 63984 | 76470 | 35702 | 80888 |
| single | S4 | 4 | 3968 | 1703 | 3968 | 89 | 63984 | 76476 | 35700 | 80888 |
| single | S3 | 8 | 8192 | 1703 | 8192 | 17 | 132096 | 135254 | 66778 | 136488 |
| single | S4 | 8 | 8192 | 1703 | 8192 | 17 | 132096 | 135254 | 66778 | 136488 |
| single | S3 | 16 | 16384 | 1703 | 16384 | 7 | 264192 | 265504 | 131712 | 265856 |
| single | S4 | 16 | 16384 | 1703 | 16384 | 7 | 264192 | 265504 | 131712 | 265856 |
| wide | S3 | 4 | 18496 | 11835 | 18496 | 431 | 298248 | 361408 | 162288 | 386680 |
| wide | S4 | 4 | 18496 | 11835 | 18496 | 431 | 298248 | 361408 | 162286 | 386680 |
| slab | S3 | 4 | 4096 | 2048 | 4096 | 89 | 66048 | 78592 | 36752 | 83008 |
| slab | S4 | 4 | 4096 | 2048 | 256 | 89 | 35328 | 48240 | 6306 | 86592 |
| full | S3 | 4 | 32768 | 32768 | 32768 | 919 | 528384 | 635688 | 287334 | 676528 |
| full | S4 | 4 | 32768 | 32768 | 32768 | 919 | 528384 | 635688 | 287334 | 676528 |

Empty construction allocated 416 B. Adding an empty view took about 144 B retained. One million idle steps allocated zero and made zero inspections. A late reader acquired the original payload with current owner time and no replay. S4 reduced manufactured slab owner heap by 38.6% and view heap by 82.8% but increased traffic through expansion and recondensation. Fully loaded observations are substantially smaller than historical Fine's full SmokeCell array, while sparse owner memory can exceed dense scalar arrays.

For 16 planes S1 retains two arrays of 16,384 doubles. Wall setup allocated 722,032 B vs S2 459,840 B. Publication fell from 189,120 to 58,024 B. The entire incremental 262,192 B mutable and 131,096 B snapshot allocations disappeared on dry paths. Point sampling allocates zero. First contiguous export recreated 131,096 B on demand and caches it in that immutable observation. The dry hatch itself still needs ports, topology and an interior owner.

| Retained views | Historical scalar B | Current scalar B | Release ticks | Heap B reclaimed |
| --- | --- | --- | --- | --- |
| 0 | 0 | 36352 | 3 | 48 |
| 1 | 5632 | 36352 | 2 | 6560 |
| 2 | 13312 | 36352 | 1 | 15432 |
| 4 | 37376 | 36352 | 1 | 42936 |
| 8 | 133120 | 36352 | 1 | 151752 |

Retention holds the first N updates after step four through step thirteen. Current bytes exclude scratch in this table. Releasing references took 1–3 timer ticks at 100 ns each, too short to rank. Reclamation followed a separate collection and includes unrelated tiny deltas. A retired owner may retain dictionary and list capacity. Old arrays have independent lifetime. The diagnostic covers held readers on a serialized writer, without racing smoke mutation.
