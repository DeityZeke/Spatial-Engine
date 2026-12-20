# Architecture Review.1C · What faster material reads buy

[Decision and reproduction](Architecture-Review.1C.md) · [Frozen plan](Architecture-Review.1C-plan.md) · [Interactive replay](evidence/architecture.1c/room.html) · [All medians](evidence/architecture.1c/summary.csv) · [Paired screens](evidence/architecture.1c/pairs.csv)

**Changing the acquisition method paid in editable rooms. Changing owner bought much less once Compact returned words.** In the workshop, Compact recovered 372 of the 384 µs saved by Next relative to the original reader. With static geometry the 100-step saving was under 5 µs. No timing here measures LayeredAir, a playable stove or a frame.

## Direct measurements

All times below are µs per operation, median of three ordinary process medians. A star marks an unstable row. Compare within a column. Eight-root reads use the second historical view with two mixed roots. Initialization uses the first with one. Replace starts after the first advance. Advance starts immediately after replacement. Views runs the exact three-step [2A](../scripts/Consolidation2A/Thermal.cs) replay with two existing geometry observations. Writers adds construction, registration, staging and both publications, including any preparation, with the first publication reused to restore geometry. Neither historical timing includes the separate gap proof or a thermal export. Shop includes ownership, ten advances, eight replacements and ten thermal publications with sampling. These are independent timers.

| Reader | Read 8 | Init | Replace | Views | Writers | Shop | B / writers |
|---|---:|---:|---:|---:|---:|---:|---:|
| A installed Compact | 2.977 | 7.05 | 10.68 | 43.35 | 44.89 | 1938.46 | 54584 |
| Original in copy | 2.944 | 7.19 | 10.73 | 43.16 | 44.74 | 1907.93 | 54504 |
| B Compact classify + copy | 0.624 | 6.00 | 8.38 | 38.67 | 40.53 | 1626.49 | 54504 |
| C Compact regional word | 0.376* | 5.78 | 8.19 | 38.31 | 39.64 | 1566.41 | 54504 |
| D Next 64 points | 7.536* | 10.24 | 15.20* | 54.07 | 55.12 | 1680.89 | 51057 |
| E Next mask | 0.188* | 5.78 | 7.91 | 37.93 | 38.21 | 1554.65 | 51057 |
| F bounded immutable array | 0.084* | 5.71 | 7.80 | 37.52* | 37.51 | 1546.77 | 43168 |
| G prepare Next | 0.083* | 5.70 | 7.81 | 37.56 | 38.61 | 1545.20 | 51361 |
| H repair Next | 0.084* | 5.71 | 7.78 | 37.85 | 38.23 | 1542.66 | 51529 |

* A → C saved 5.03 µs over held views and 5.25 µs including writers. Paired improvements ranged from 10.43–19.32% and 11.07–18.09% respectively. A → E saved 5.41 and 6.68 µs, 10.73–19.93% and 13.72–19.83%. Both qualify conditionally. The gains also hold in the workshop, C 16.99–23.49% and E 18.13–26.53%. The original-reader copy stayed within 3% of A on these replays.
* C → E saved 0.38 µs on views, 1.44 µs including writers and 11.76 µs on the workshop. The ranges were 0.34–4.35%, 2.12–5.16% and −0.63 to +3.97%. None qualifies. One exception worth retaining is the 64-root one-cell lifecycle, 31.15 → 28.84 µs, 6.57–8.82%. This includes differences in publication.
* B alone saved 10.8% on views, 9.7% with writers and 16.09% on Shop. D regressed 22.81% with writers while improving Shop by 13.29%. D loses A's homogeneous shortcuts. D → E is a strong 30.69% improvement with writers and a conditional 7.51% on Shop. A → B and D → E isolate access shape under their respective owners.
* Two-writer shadow verification measured 88.90 µs and 128681 B, including two paired observations, local cross-checks, both simulations and final cell comparison. This is temporary verification work. E independently runs with one writer and a Next-bound route fixture. It does not translate an installed airflow producer. See [migration obligations](Architecture-Review.1C.md#ownership-and-migration).
* Advance alone measured 2.63 / 2.65 / 2.61 for A / C / E. Export plus one sample measured 1.48* / 1.52 / 1.45. A read batch and replacement are 2.98 and 10.68 µs, C approximately 0.38* and 8.19. The latter pair suggests little acquisition headroom. These ratios are diagnostic, never additive phase accounting. A full replacement still allocates its root list. Init allocated 21864 B across lanes, replacement 344 B installed versus 304 B in the copy, including its original-reader control.
* Two publications alone cost 1.33 / 1.52* / 0.50* / 0.10 / 0.82 / 0.75 for A / C / E / F / G / H and allocated 11976 / 11976 / 8528 / 640 / 8832 / 9000 B. Both Compact and Next carry the pilot Page in this lifecycle. A in the solver receives the unmodified value view. The copy holds a reference and captures it during replacement. Attribute the small allocation delta shared by all copies to the harness. [2E](Consolidation.2E-Environment.md) reported 5.17 → 0.309 for acquisition and 54.27 → 44.31 for adapted replays. Its different adapters and timings are historical context only.

## Distribution and access shape

The first six rows contain 64 aligned roots. The last reproduces [1B](Architecture-Review.1B-performance.md) including seed, signed origins and 32 m Compact roots. Current scans start with RoomPoint, include conversion and availability and fold every answer. All allocated zero managed bytes. See [work counts](evidence/architecture.1c/work.jsonl).

| Distribution | Occupied cells | A points | C terminals / solid callbacks | A | B | C | D | E |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Empty | 0 | 0 | 0 / 0 | 0.87 | 1.99* | 0.94* | 28.62 | 0.98* |
| Full | 4096 | 0 | 0 / 64 | 2.51 | 3.73 | 2.64* | 36.21 | 1.08* |
| Four mixed | 4 | 256 | 4 / 0 | 6.27 | 2.44* | 1.13* | 62.06* | 1.42* |
| One per root | 64 | 4096 | 64 / 0 | 94.93 | 16.61 | 3.65* | 72.63 | 1.63* |
| Shell | 1349 | 3584 | 56 / 0 | 82.79 | 17.87 | 3.57* | 35.58 | 1.08* |
| Alternating | 2048 | 4096 | 64 / 0 | 96.18 | 21.28* | 3.65* | 35.73 | 1.08* |
| Random 256 | 4137 | 16384 | 256 / 0 | 432.91 | 59.83 | 18.25* | 222.46 | 5.93* |

B still does a classification per root. A full scan regression of 1.22 µs for B warrants retaining the short path outside a mixed-only helper. Enumeration needs 1536 B stack capacity per active call. On the random input it writes 4137 × 24 = 99288 B of coordinates. C traversed 256 directory probes and 512 branches. Its 256 Morton words require 2048 B of occupied payload. Permuting 256 words alone took 0.331 µs including the loop and fold. No measured case warrants changing native ordering.

**One diagnostic correction.** Many short scans varied across workers despite stable individual windows. For example E read 8 in 148 / 191 / 188 ns. We kept the primary rows and isolated the per-reader loop in value-type specializations, including the actual view shapes, with the same checksum and preparation charges. [Separate results](evidence/architecture.1c/separate/summary.csv) and [pairings](evidence/architecture.1c/separate/pairs.csv) are sensitivity evidence. They cannot replace complete replays. Random 256 measured 513.88* / 57.21 / 17.18 / 226.69* / 4.82 for A–E. E saved 67.91–72.74% relative to C here. Several small cases still varied. Loop specialization changed more than one factor and does not identify a JIT cause. No further retries.

## Reuse and intervention frequency

One unmodified Next publication, 256 random roots, specialized loops. Both lanes include the same no-edit publish request. G builds a new table once per operation. E allocates 56 B, G 4176 B. The **observed scan crossover** is between one and two passes on this tape.

| Passes | E direct µs | G prepared µs | Paired G saving |
|---:|---:|---:|---:|
| 1 | 4.94 | 6.87 | −40.79 to −25.27% |
| 2 | 9.79 | 8.27 | 15.55–23.18% |
| 4 | 19.58 | 11.20 | 41.89–49.55% |
| 16 | 78.38 | 28.71 | 63.18–67.98% |

RoomHeat ordinarily asks once, stores the material and reuses its thermal topology. The historical restoration deliberately revisits the first view. G and H get that reuse in the complete timers. Neither earned a general advantage. A static 100-step run requested eight masks total. With 100 replacements it requested 808.

| 100 advances, 10 exports | A | C | E | G | H |
|---|---:|---:|---:|---:|---:|
| No edit | 293.78 | 289.21 | 288.82 | 291.28 | 290.45 |
| Every 100 | 306.10 | 301.64 | 300.16 | 298.86 | 299.34 |
| Every 10 | 409.89 | 383.05 | 376.21 | 375.24 | 376.11 |
| Every advance | 1393.87 | 1188.70 | 1118.24* | 1130.53 | 1122.16 |

For this tape C crossed the complete improvement gate between one and ten replacements per 100 advances. Ten yielded 5.42–9.23% and 100 yielded 14.72–22.19%. E passed at ten (7.36–12.12%). At 100 its within-worker ratio hit 1.308, so the result remains inconclusive. One edit is applied before the last advance at interval 100. These schedules also change when the source first refines. No interpolation to a universal threshold.

## Locality, scale and history

One initial registration, one replacement, one advance and one published sample. At 64 roots the initial last root has a single solid cell. H charges a touched set, copied immutable table when necessary and full solver reconciliation. G reads all 64 again. The last two columns describe the actual replacement rebuild. H and E differed by less than 5% in every pairing on every row.

| Edit | A | C | E | H | H extra native reads | Leaves | Contacts |
|---|---:|---:|---:|---:|---:|---:|---:|
| Empty list | 38.68 | 35.92 | 35.23 | 35.10 | 0 | 127 | 313 |
| Cancel | 37.91 | 35.35* | 34.57 | 34.74 | 0 | 127 | 313 |
| Single | 34.33 | 31.15 | 28.84 | 29.15 | 1 | 190 | 502 |
| Three in one | 34.57 | 31.19 | 28.89 | 28.74 | 1 | 190 | 502 |
| Seam | 43.24 | 38.02 | 35.91 | 35.76 | 2 | 253 | 691 |
| Eight roots | 95.61 | 81.88 | 80.45 | 79.41 | 8 | 631 | 1765 |
| All | 789.27 | 718.44 | 704.65 | 695.80 | 64 | 4096 | 11200 |
| Unknown list | 804.78 | 701.86 | 702.04 | 700.90 | 64 | 4096 | 11200 |
| Remote | 39.72 | 35.99 | 35.77 | 35.43 | 0 | 127 | 313 |

A single change at 8 / 64 / 256 / 512 roots made 134 / 190 / 382 / 638 leaves and 390 / 502 / 886 / 1398 contacts. Every rebuild gathered all leaves, probed six neighbours per leaf and checked all stability limits. In a separate traced 64-root invocation, connection building consumed 1072 of 1902 elapsed ticks. Use this as attribution only. At 512, even a one-word repair still copies 8192 B of pairs and reads back 512 masks. E allocated 302378 B versus H 318978 B over that lifecycle. Empty edits can cost more than a change because an unsplit heater root triggers another rebuild during advancement.

| Local roots or extent control | A | C | E | H |
|---|---:|---:|---:|---:|
| 8 near | 24.51 | 20.61 | 19.50* | 19.49 |
| 256 | 65.38 | 63.14 | 60.28 | 60.16 |
| 512 | 109.75 | 109.00 | 105.26 | 103.16 |
| 8 east / west 100 million m | 24.33* / 24.37 | 20.26 / 19.90* | 18.98 / 18.82 | — |
| 8 plus 256 distant registrations | 94.41 | 89.87* | 55.17 | — |

The remote registration row pays to construct those distant roots. Allocation rose from 65576 to 395712 B on A and about 62088 to 274929 B on E. This demonstrates owner construction cost. Declared X half-width 128 → 256 → 536870912 ticks at fixed cross-section and occupancy measured A 23.97 → 24.55 → 23.98, E 18.84 → 19.10 → 19.33, identical local state and payload. Doubling met ±5% for A and E, C's first row was unstable. This changes an external bounds check only. Neither backend consumes a world-size allocation parameter. The translated and actually populated tests are stronger. Domain-limit tests are correctness only.

| Shop histories | A | C | E | H | A / E retained B |
|---|---:|---:|---:|---:|---:|
| None extra | 1938.46 | 1566.41 | 1554.65 | 1542.66 | 0 / 0 |
| 1 | 1912.64 | 1576.88 | 1560.97 | 1543.47 | 142577 / 141777 |
| 8 | 1928.48 | 1574.94 | 1570.51 | 1562.97 | 1129489 / 1125297 |

Each ring retains the last sampled geometry and thermal exports, including repeated geometry. The timed operation reads retained temperatures and releases references. A and E allocated approximately 1.99 and 1.97 MB even without retention. Separate managed heap deltas over 24 live rings, forced collection outside timing, estimate retained bytes including the last export, excluding live writers and solver. H retained 1127577 B for eight. All ring sentinels died after release. The thermal observation dominates. No exact allocator overhead, per-object reclamation latency or complete process residency inference. For the random scene Compact reported 1248 B node and 2048 B terminal storage. Next reported 2816 B directory and 8054 B payload. These partial inventories cover different components.

## Measurement audit

* Windows x64, Ryzen 7 7800X3D, 16 logical processors, SDK 11.0.101, .NET 11.0.1, Release dependencies [hash checked](evidence/architecture.1c/release.csv). Workstation GC, Interactive, concurrent requested, child heap cap 2 GiB. Ordinary process defaults for tiering, PGO and ReadyToRun, fourth process all three disabled. No machine-wide switches. Worker order forward, reversed, rotated and reverse-rotated. Reverse between samples. Four interleaved warm passes ≥12 ms per case and ≥25 ms calibration targeting 32 ms. Repeat zero is first case invocation after setup and prior checks, a cold diagnostic with shared code potentially warm. No process-launch claim.
* [Raw 1](evidence/architecture.1c/w1.csv), [2](evidence/architecture.1c/w2.csv), [3](evidence/architecture.1c/w3.csv), [pinned](evidence/architecture.1c/w4.csv). 2868 primary windows, 19.02–48.62 ms, mean 32.06, 17 below 25. No sample removal. Isolated advance and replacement sum stopwatch intervals per operation excluding fresh state setup. GC counters on those rows include setup. Bytes are current-thread allocations per operation. Pause ticks are 100 ns. Natural collections, including large array pressure in Shop. The 10 MHz clock is logged separately. Worker logs include process CPU and peak working set. Primary workers used about 49–51 s each and less than 95 MB peak working set. Total including separate workers under four minutes.
* [Background process deltas](evidence/architecture.1c/activity.csv) averaged 0.52–0.58 other logical cores per primary window, Firefox largest. Separate workers saw 0.79–1.07. Surviving process IDs only. Frequency and transient interference remain uncontrolled. No worker replacements. 60 of 239 primary rows failed at least one noise screen. Apply the [frozen thresholds](Architecture-Review.1C-plan.md) per comparison. The CSV applies the numerical screen to phases as well, while architectural admission requires a matched complete replay. Noisy short phases do not cancel stable independently timed replays.
