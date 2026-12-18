# 2D · Which work is necessary?

[Overview](Consolidation.2D.md) · [Application code](../experiments/Spatial.Activity/Application.cs) · [Operation evidence](evidence/consolidation.2d/Standard/operation1.jsonl)

## Same brick, different execution

Keep the nonzero donor mask. Mark both endpoints during nonzero transfer, including a newly allocated receiver. Apply the union of those marks with the original nonzero set when decay is active. Deposit sources after application. Geometry replacement charges displacement immediately. Newly arrived mass cannot send until the next step. No physical storage conversion is required. Edge 8 and 16 keep the full loop.

The short plume visited 4,429 donors and sent 15,336 transfers. Full application inspected 17,536 slots. Mask, mask-to-index and half-full hybrid each inspected 6,131 including maintenance of the endpoint set. This saves 65% of scalar application visits. It does not imply a corresponding total win. [Secondary checks](evidence/consolidation.2d/secondary/secondary1.jsonl) compare column, plane, cluster, scattered, full through-flow and locally disturbed populations across four updates. A uniform wet column still rises. Shape counters distinguish incoming dry destinations, both transfer endpoints, dissipation and changed values.

| Touched | Dense ns | Mask ns | Indices ns | Hybrid ns |
| --- | --- | --- | --- | --- |
| 0 | 54.85 | 17.61 | 17.54 | 17.76 |
| 1 | 70.87 | 19.38 | 18.62 | 18.84 |
| 2 | 57.93 | 19.19 | 19.50 | 19.43 |
| 4 | 58.37 | 21.39 | 21.72* | 21.63 |
| 8 | 61.21 | 26.36 | 28.83 | 26.26 |
| 16 | 67.28 | 37.60 | 39.96 | 37.93 |
| 24 | 73.89 | 49.53 | 52.44 | 49.40 |
| 32 | 80.83 | 61.19 | 64.30 | 81.26 |
| 48 | 94.44 | 85.21 | 88.44 | 94.92 |
| 56 | 101.04 | 96.99 | 100.61 | 101.73 |
| 63 | 107.34 | 107.05 | 111.30 | 107.46 |
| 64 | 107.96 | 108.40 | 112.16 | 108.27 |

This [isolated screen](../scripts/Consolidation2D/Comparisons.cs) builds the collection from unique changed addresses each call and consumes and clears their deltas. Asterisk marks excluded instability. At 32 touched cells the preset switch to dense is premature. Dense catches the list around 56–63 and approaches parity with masks at 63–64. No decisive dense-over-mask crossover was observed. The integrated list additionally needs deduplication and is built from the mask. The screen alone cannot select a runtime threshold.

| Family · fixture | Lane | Median µs | Worker range µs | B/op | Noise % | Stable |
| --- | --- | --- | --- | --- | --- | --- |
| clear · decay | Full | 358.595 | 339.342–372.939 | 118488 | 10.52 | yes |
| clear · decay | Hybrid | 336.333 | 328.676–346.757 | 118488 | 3.90 | yes |
| clear · decay | Indices | 319.934 | 312.261–328.704 | 118488 | 5.68 | exclude |
| clear · decay | Mask | 316.102 | 316.077–320.604 | 118488 | 3.34 | yes |
| clear · denseControl | Candidate | 1877.025 | 1856.356–1906.650 | 293408 | 1.80 | yes |
| clear · denseControl | Frozen | 2554.183 | 2501.633–2601.233 | 293384 | 1.28 | yes |
| clear · denseControl | OriginalPolicy | 1857.078 | 1849.011–1896.513 | 293408 | 1.21 | exclude |
| clear · filled | Full | 1829.567 | 1826.944–1838.578 | 293408 | 2.66 | yes |
| clear · filled | Hybrid | 1923.075 | 1903.388–1929.862 | 293408 | 1.57 | yes |
| clear · filled | Indices | 1894.900 | 1873.200–1909.050 | 293408 | 1.21 | yes |
| clear · filled | Mask | 1896.375 | 1851.044–1905.825 | 293408 | 0.49 | exclude |
| clear · layer | Direct | 4457.900 | 4441.625–4463.525 | 609184 | 1.04 | yes |
| clear · layer | Expand | 4871.925 | 4860.025–4928.200 | 1139616 | 1.26 | yes |
| clear · short | Full | 374.412 | 352.805–375.488 | 118488 | 1.85 | exclude |
| clear · short | Hybrid | 322.338 | 319.885–348.520 | 118488 | 4.22 | exclude |
| clear · short | Indices | 327.998 | 322.798–331.067 | 118488 | 1.56 | exclude |
| clear · short | Mask | 312.820 | 312.249–334.022 | 118488 | 3.48 | yes |
| clear · uniform | Direct | 126.457 | 125.185–127.636 | 91520 | 3.29 | yes |
| clear · uniform | Expand | 385.703 | 384.921–385.972 | 382336 | 3.08 | exclude |

The original comparison showed overhead from the new hot path. One corrective attempt specializes geometry-free cubes to bounds and a top-plane comparison. Traced diagnostics still call the general reader. With all cells wet and setup excluded, the corrected mask candidate beat the namespaced frozen 2C S3 by 25.79% paired. The same-source Full row uses the new clear check too. Mask alone cannot claim the correction's benefit. Against the corrected full loop on sparse decay it saved 11.86% paired but duplicate noise reached 10.5%. No adoption based on those timings. Full density remains a risk against historical Fine and C3 with different service and initial states. Preserve those controls.

## Condensed state

When the block has no localized source conflict, verify one identical staged delta per stored scalar and unchanged membership. Apply the exact proportional loss and account for multiplicity. Otherwise expand before writing, including zero-to-positive transitions and localized receipts. The conservative source veto currently disables this shortcut for the entire owner while any source is registered. Equal layer corrections may differ between layers. Through-flow still requires the face pass.

In a manufactured full top meter with transport switched off, one initial step condenses the data. Eight more updates avoided 512 expansions and corresponding recompressions, reducing application from 36,864 to 4,608 scalar positions with identical 33,792 B resident arrays. With transport on, expansions fell from 1,280 to 384 and applied values from 98,304 to 44,544. Direct layer elapsed saved 8.61% paired on the corrected run. Uniform elapsed was descriptively much lower, but the expansion control failed stability. Keep as a specialization. The [paired checks](evidence/consolidation.2d/secondary/secondary1.jsonl) include no loss, changing loss, actual layer flux, a point source and retained history. No arbitrary uniform source operator was added.

## Significance and first arrival

[Original trace](evidence/consolidation.2d/tail/tail1.jsonl) and [final trace](evidence/consolidation.2d/FinalTail/tail2.jsonl) are diagnostic. Exact D0 and approximate D1 use the same moving twin emitters from 2C, move at 18, removal at 80, decay 0.02/s. At 40 Hz, 320 updates cover eight seconds. The second domain puts a meter aperture above the room and a sealed receiving space beyond it. Outside amounts are net internal relocation. Physical export from the complete domain is zero.

| Hatch | Tick | Policy | Wet | Blocks | Below 1e−6 units | Discarded | Centroid y m | Probe U/m³ | Outside | CPU ms | Elapsed ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| false | 32 | D0 | 12083 | 239 | 0.000119 | 0.000000 | 1.0290 | 1.477e-22 | 0.00000 | 31.25 | 18.22 |
| false | 32 | D1 | 1057 | 28 | 0.00 | 0.001323 | 1.0285 | 0.000 | 0.00000 | 0 | 2.43 |
| false | 79 | D0 | 32748 | 512 | 0.000342 | 0.000000 | 1.6440 | 0.000002830 | 0.00000 | 93.75 | 94.45 |
| false | 79 | D1 | 2632 | 62 | 0.00 | 0.006598 | 1.6418 | 0.000 | 0.00000 | 15.625 | 9.00 |
| false | 112 | D0 | 32768 | 512 | 0.000386 | 0.000000 | 2.5899 | 0.001430 | 0.00000 | 140.625 | 160.05 |
| false | 112 | D1 | 3745 | 80 | 0.00 | 0.012182 | 2.5859 | 0.0007408 | 0.00000 | 31.25 | 16.82 |
| false | 320 | D0 | 32768 | 512 | 0.000801 | 0.000000 | 7.5493 | 1.888 | 0.00000 | 546.875 | 564.52 |
| false | 320 | D1 | 3774 | 85 | 0.00 | 0.054635 | 7.5510 | 1.886 | 0.00000 | 93.75 | 79.83 |
| true | 32 | D0 | 12084 | 240 | 0.000119 | 0.000000 | 1.0290 | 1.077e-22 | 0.00000 | 15.625 | 12.92 |
| true | 32 | D1 | 1057 | 28 | 0.00 | 0.001323 | 1.0285 | 0.000 | 0.00000 | 0 | 1.98 |
| true | 79 | D0 | 52191 | 868 | 0.000342 | 0.000000 | 1.6440 | 0.000001944 | 0.00000 | 156.25 | 162.52 |
| true | 79 | D1 | 2632 | 62 | 0.00 | 0.006598 | 1.6418 | 0.000 | 0.00000 | 15.625 | 11.67 |
| true | 112 | D0 | 61494 | 961 | 0.000406 | 0.000000 | 2.5899 | 0.0007969 | 0.00016 | 375 | 374.06 |
| true | 112 | D1 | 3749 | 81 | 0.00 | 0.012206 | 2.5858 | 0.0005093 | 0.00002 | 15.625 | 24.76 |
| true | 320 | D0 | 61504 | 961 | 0.00128 | 0.000000 | 8.1333 | 0.3542 | 1.24384 | 1656.25 | 1647.33 |
| true | 320 | D1 | 5593 | 128 | 0.00 | 0.070842 | 8.1221 | 0.3538 | 1.22551 | 109.375 | 140.98 |

At 320 in the sealed room, 27,739 of 32,768 cells held less than 1e−6 each, 84.7% of the room but just 0.000801 units in aggregate. The trace also records 1e−12 and 1e−9 bands. D1 removes the smallest inventory on every step. Repeated loss reached 0.05463 units despite a small instantaneous tail. D0 lost 0.77501 physically to decay. No positive-to-zero application underflow was observed. This counter cannot detect every rounding effect in face arithmetic.

Worst cell errors reached 0.00012059 sealed and 0.00011990 with hatch, both over 0.0001. Hatch inventory differed by 0.06681 units, 1.13% of emissions, beyond the 1% gate. The final vertical centroid difference stayed below 0.05 m. First positive signal at the declared outlet probe shifted from tick 33 to 112. Both implementations satisfy their own charged mass ledger. **Reject the cutoff for exact transport.** If gameplay warrants it, require an explicit cumulative budget, arrival tolerance and a conservative tail control in a separate future study.
