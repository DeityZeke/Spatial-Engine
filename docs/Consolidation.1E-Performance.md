# 1E | Measured costs and decision limits

[Plan](Consolidation.1E-plan.md) · [Component contracts](Consolidation.1E-Components.md) · [Dashboard](evidence/consolidation.1e/index.html) · [Medians](evidence/consolidation.1e/summary.csv) · [Workers](evidence/consolidation.1e/workers.csv) · [Screens](evidence/consolidation.1e/screens.csv)

One Ryzen 7 7800X3D, Windows 10, SDK 11.0.101, .NET 11.0.1, workstation concurrent GC. Scalar Release, no tiering or dynamic PGO. Same first, warm, pilot, five-window, rotation and reversal procedure as 1D. Each named principal team has three separate processes. Time is the median of worker medians. Percent screens use median paired changes. A star flags instability including duplicated controls. Exclude these rows from performance decisions. Of 1,428 primary rows, 134 failed stability. Individual numbers without a stated verdict are descriptive. Include complete reset costs when interpreting CPU in isolated phase tests. These short tests do not set a game tick budget.

## Point access

| Checker query in ns | L2 | C | Dense C |
|---|---:|---:|---:|
| Random inside one region | 17.16 | 30.93 | 23.97 |
| Nearby | 17.18 | 30.88 | 23.91 |
| Repeated | 17.04 | 30.94 | 23.92 |
| Sequential | 17.14 | 30.90 | 23.92 |
| Signed random across 32 roots | 17.82 | 32.26 | 25.18 |
| Moving across those roots | 17.24 | 32.16 | 25.09 |

The dense branch and direct bucket entry read win against C in all six cases. Local random recovers 50.5% of the 13.77 ns gap and remains 39.7% above L2. Nearby and moving recover 50.9% and 47.4%. Both targets missed for the full C reader.

[Attribution](evidence/consolidation.1e/parts/parts1.jsonl) supports a significant local difference. Checker integrated L2/C cost 17.42/31.85 ns and pre-resolved reads cost 5.07/9.73. Lookup returning just count cost 19.67/16.30, hash 4.03/2.96, address 2.56/3.39. Region key including C validation cost 2.96*/3.39. A copied vs readonly C record gave 10.30/10.06. This is below the absolute floor. C dense bit alone took 3.42, form discrimination 6.74, null detail check 1.90, gap check 1.91* and mixed gap 3.40*. Sparse spread Base took 11.15, ranked brick 9.51. These probes have call overhead, different compiler visibility and sometimes invariant inputs. They overlap. They cannot allocate every ns of the gap to one cause. The no-rank ablation was equivalent for checker (31.41 vs 31.39) and brick points (30.59 vs 31.31).

| Ordinary factorial, point ns | E0 | C | M1 dict L2 | M2 sorted C | M3 dict C | M4 sorted L2 |
|---|---:|---:|---:|---:|---:|---:|
| Checker | 17.34 | 31.35 | 27.23 | 23.59 | 34.56 | 20.04 |
| Mixed coverage | 17.61 | 31.76 | 27.44 | 24.18 | 34.53 | 20.27 |
| Brick 64 | 33.49 | 31.14 | 37.03 | 23.86 | 35.01 | 27.67 |
| Distributed 64 | 33.19 | 30.34 | 36.84 | 22.56 | 33.64 | 28.09 |

M4 recovers 80.7% of this checker gap and is 15.6% above E0 by the median costs, still a screened loss to E0. Individual paired increases span 12.1–27.7%, so the 20% goal does not hold in every worker. This is a **C directory with L2 data**, ordinary subset only. M2 recovers 55.4%. Its improved result against the same C payload implicates the surrounding access path too. The ordinary pairs cannot detect refined roots. Only the full C reader was tested across all six distributions.

## Directory and publication

| Isolated roots | Mean per partition | Max L2 / C | Copied L2 / C | L2 change ns | E1 ns | C ns | M4 ns |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 0.004 | 1 / 1 | 1 / 1 | 317 | 286 | 700 | 757 |
| 16 | 0.063 | 2 / 1 | 1 / 1 | 297 | 288* | 690 | 761 |
| 256 | 1 | 5 / 6 | 2 / 2 | 315* | 295 | 726 | 733 |
| 1,024 | 4 | 11 / 9 | 7 / 5 | 399 | 323 | 722 | 770 |
| 4,096 | 16 | 27 / 25 | 16 / 17 | 699 | 372 | 755 | 799 |
| 8,192 | 32 | 46 / 48 | 39 / 34 | 828* | 441* | 798 | 857 |
| 16,384 | 64 | 90 / 86 | 66 / 65 | 1,201 | 564 | 870 | 895 |
| 32,768 | 128 | 158 / 157 | 136 / 131 | 2,077 | 940 | 998 | 1,069* |
| 65,536 | 256 | 304 / 271 | 275 / 259 | 7,093* | 9,275* | 7,797* | 6,290* |

At 4,096 C costs 56 ns more than E0, over 5% above noise. The first raw reversal is 8,192, first material win 16,384. Bracket the original crossover between 4,096 and 16,384. At 32,768 C saves 1.08 µs vs E0, while **E1 is already faster numerically than C**. Trimming reduces recurring Clear work in the large previously filled pending table. E1 vs E0 saves 47%, 53% and 55% at 4K, 16K and 32K. This staging comparison isolates an important cause of the apparent crossover. The sorted directory also matters. At 32K M2 vs M3 saves 19% (1,687 vs 2,068 ns), at 256 their rows are 1,281* vs 1,279. M4 vs M1 is equivalent at 256 (733 vs 721). A larger partition count could shrink touched arrays at the cost of copying a larger outer array on every write.

At 65K the [scale workers](evidence/consolidation.1e/scale/scale1.jsonl) mix bulk reconstruction with edits. GC pauses reach whole timing windows and duplicate deviations invalidate selection. The separate changes family also flags C and One duplicates above 20% drift. No statistical reruns. E0/C touched slot estimates at 65K are 16,500/14,504 B plus the outer 2,048 B. Ordinary change allocations at 32K are 12,680/10,216 B. Mean modeled successful binary comparisons rise from 1.47 at 256 to 7.04 at 65K. Internal Dictionary probes unavailable. Exact populations in partition records.

At 65K random hits cost L2/C 23.33/42.82 ns, misses 19.75/42.34, repeated key 18.81/37.53. In matched code sorted **hits** beat dictionaries (M4/M1 37.36/42.18, M2/M3 36.25/41.98). Misses favor dictionaries (M1/M4 35.32/38.63, M3/M2 29.27/37.20). Thus original reader speed cannot be attributed solely to hashing. Signed terrain and cluster samples have max bucket sizes 7/8 and edits of 343/719 and 339*/732* ns for E0/C. Concentrating 256 keys in C hash bucket zero leaves E0's maximum at four. Use M1/M4 instead, both see 256. M4 wins the edit 1,276 vs 1,871 ns, but costs 30.50 vs 28.52 ns per hit. No universal crossover.

256-root construction L2/E1/C/M4 took 26.20/26.20/30.74/38.18 µs. Streaming 128 roots in and out per batch took 15.52/16.69/36.71/38.17 µs. Exact-length writes and sorting have real costs. 65K construction includes large allocations and unstable comparisons.

## One-key publication and regional writes

[One](evidence/consolidation.1e/changes/changes1.jsonl) at 256 took 530 ns vs 684 C and 306 L2, recovering **40.7%** of the gap. CPU estimates 561/722/328 ns, allocation 2,960/2,992/3,080 B. At 4K One won vs C at 577 vs 744 ns. At 65K One 1,129* vs C 1,314* and E0 3,693 is encouraging but unresolved. In the attribution family the C stage lookup, patch, old lookup, decode including patch, freeze, dirty collection, 64-way sort, length, prefix merge, outer clone and handoff probes took 22, 22, 25, 273*, 77, 22, 1,322, 20, 23, 110 and 17 ns. The unstable decode estimate is diagnostic. The branch removes work even though the original never sorts one edit.

C → One in ns for empty insertion 248* → 217, removal 543 → 253, creating a hole 261 → 227, restoration 545* → 272, dense toggle 534* → 492, fine 331 → 288, eight held 707 → 552*, repeated 1,099 → 971, cancellation 995 → 747 and 16-key fallback 8,813 → 6,801. The fallback benefits from altered staging. L2 still takes only 2,474 ns there.

| Width | Parent assignments | Direct targets | Visible C / Direct ns |
|---|---:|---|---:|
| 16 m | 1 | descriptor | 251 / 249 |
| 8 m | 512 | 8 words | 12,945 / 416 |
| 4 m | 64 | 1 word | 2,074 / 396 |
| 2 m | 8 | 1 partial mask | 853 / 546* |
| 1 m | 1 | 1 bit | 394 / 401* |
| 25 cm | 1 | fine | 274 / 281 |
| 1/1024 m | 1 | fine | 281* / 285* |

8 m and 4 m save 96.8% and 81.0% with unchanged publication. Stage alone falls from 12,641 to 179 and 1,822 to 174 ns. Each still allocates 632 B staging and 2,928 or 2,900 B inclusive respectively. Scratch and freeze remain. Logical behavior passed all depths. Equal speed at 1 m and finest detail remains unproven.

For coarse discovery at 256 and 4,096 same-key edits fall from 7.74 and 110.46 µs to 0.79 and 0.86 µs. At 65K, bounds-only drops from 1,514.4 to 1.53 µs and post-edit casts are equivalent at 146 ns. Coarse at 65K is 1,720 vs 1.51* µs with equivalent 177 ns casts. Membership changes still cost about 1.5–1.7 ms, with unstable coarse timing. The structural check distinguishes scans of all residents from edits of existing partitions. [Transitions](evidence/consolidation.1e/checks/checks1.jsonl) include gaining and losing evidence and preserving summary identity.

## Ordered output and discovery

Checker aligned 4³ and 8³ costs C/L2 59.7/60.8 and 60.0/61.6 ns. Three-axis masks fall from 1,176.5 ns on L2 to 343.7 using assembly and 307.2 on C. Across a positive seam L2 assembly leads C 253.9 vs 270.6 ns. Assembly on already aligned L2 adds 37%, so use the aligned word there.

| 8³ operation in ns | Checker | Distributed 64 | Mixed |
|---|---:|---:|---:|
| Presence / count C | 45 / 61 | 53 / 125 | 46 / 62 |
| First result C / Tile | 57 / 69 | 72 / 129 | 57 / 71 |
| Complete C / Tile | 1,117 / 314 | 1,821 / 208 | 1,142 / 357 |
| Complete L2 / physical C | 551 / 875* | 421 / 153 | 556 / 874 |

Short prefixes lose with upfront reconstruction. Complete Tile wins on six stable shape comparisons against incremental C. For full occupancy Tile takes 509 ns and unordered iteration 1,693. Physical order only helps some sparse cases. Do not spend a full enumeration for a count or presence. The [capacity sweep](evidence/consolidation.1e/queries/queries1.jsonl) checks 0/1/4/8/16/32/64/512.

C direct/bounds/coarse outside approaches at 4,096 m cost 1,742/143/172 ns and at 1,048,576 m 394,305/142/172 ns. The internal million-metre gap costs 405/402/8.18 µs. Off-axis nearby and remote distractors change coarse to 40.0 and 8.31 µs. The corresponding L2 near and remote times are 56.5 and 8.46 µs. Envelope clipping alone cannot skip internal gaps. Queries must amortize membership maintenance.

## Managed ownership and activity

Two independent reversed workers, full collections outside timing, fresh roots with one occupied cell per 16 m region, x extent 16n m. Bytes per region equal bytes per occupied cell for this fixture. These are managed deltas with the experimental owner included. Read [sizes, history and growth](evidence/consolidation.1e/memory/memory1.jsonl) and [reverse](evidence/consolidation.1e/memory/memory2.jsonl). The two workers agree on the tabulated isolated live totals.

| Owner | Live 4K B | Reader 4K B | Live 65K B | Reader 65K B | B/site 65K |
|---|---:|---:|---:|---:|---:|
| Compact | 1,861,160 | 1,490,424 | 26,597,424 | 23,278,160 | 405.8 |
| Lean | 311,624 | 311,456 | 6,441,800 | 6,441,632 | 98.3 |
| Uniform | 1,568,752 | 1,568,096 | 24,681,560 | 24,680,904 | 376.6 |
| Fixed | 3,036,144 | 2,665,448 | 45,958,648 | 42,639,424 | 701.3 |
| L2 | 775,216 | 404,488 | 9,975,384 | 6,656,128 | 152.2 |
| E1 | 404,912 | 404,488 | 6,656,552 | 6,656,128 | 101.6 |
| C | 237,912 | 237,696 | 3,678,552 | 3,678,336 | 56.1 |
| M1 | 365,624 | 365,424 | 6,656,264 | 6,656,064 | 101.6 |
| M2 | 237,832 | 237,632 | 3,678,472 | 3,678,272 | 56.1 |
| M3 | 409,560 | 409,360 | 7,538,952 | 7,538,752 | 115.0 |
| M4 | 205,064 | 204,864 | 3,154,184 | 3,153,984 | 48.1 |

At 4K limiting staging removes 370,304 B from L2. C still saves 167,000 B (41% vs E1), or 31% of the original byte gap. At 65K 2,978,000 B remain, 47% of the original gap. M2 and M4 meet the C +15% ceiling at both scales. Switching M3 → M2 saves 171,728 B at 4K. Switching M1 → M4 saves 160,560 B. With matched staging, compact entries and the absence of dictionary reserves explain more than payload policy on singletons. Enabling coarse discovery on C raises 65K live to 3,748,184 B. Rank-disabled C matches C on these sites.

One full brick stores 16 B in C vs 128 B indices in L2, live 2,720 vs 3,064. Dense values need 512 B and a mixed gap plane another 512. One mixed root measured 3,832 B for C and 4,064 B for L2. Small deltas include variable directory slack. Rank earns a clustered storage role, without an isolated integrated speed win.

* At 4K, retaining 0/1/2/4/8 views during eight changes adds 256/12,368/14,544/18,896/27,600 B in E1, 256/9,456/11,632/15,984/24,688 in C and 256/8,416/10,528/14,752/23,200 in M4. Release returns all but the 256 B common residual. Eight-change traffic was 32,208/30,000/33,056 B respectively.
* Initial construction at 4K allocates 3,753,536 B L2, 3,753,720 E1, 1,375,616 C and 5,864,200 M4. At 65K M4 uses 88.7 MB construction traffic vs C 16.9 MB. M4's smaller live state costs substantial transient work. The C2 staging adapter in [Components](Consolidation.1E-Components.md) contributes to this difference.
* Six alternating 4K load/unload cycles expose recurring costs. Sixth load traffic L2/E1 3.04/3.75 MB. First post-load ordinary edit allocated 3,936 B in both, 4,056 C and 4,424 M4. First worker first-edit observations were 2.7/2.3/3.0/3.5 µs, isolated samples only. After the sixth unload and ordinary edit pair, worker one retained 731/325/7/7 kB above start. E1 still retains empty directory capacity. C fell from 3.20 MB while staged to 7,176 B idle. Intermediate bulk readings can include a previous observation still on the measuring stack. Use fresh Size for absolute live, Growth for trajectory.
* [Audit 1](evidence/consolidation.1e/audit/audit1.jsonl) and [reverse](evidence/consolidation.1e/audit/audit2.jsonl) include 8,192 acquire calls with no writer activity, allocation or measured live change. No wall-clock soak. Supplementary edit bursts hold eight observations. For 1,024 samples at 65K, p95/p99 µs in worker order were L2 11.2/12.7 and 4.2/4.4, E1 2.1/2.6 and 2.0/2.2, C 2.1/2.2 and 1.9/2.1, M4 8.4/13.1 and 9.0/10.8. Fast varied from 1.8/2.2 to 9.4/11.9. Samples have 100 ns tick granularity. They do not override failed principal screens.

## Flat fine scaling

[Raw detail](evidence/consolidation.1e/detail/detail1.jsonl) · ordered final exception, one depth per population. Times in ns except the last column.

| Records in plane | Sample | Grouped sample | Exact local class | Visible alternating edit | Group build µs |
|---:|---:|---:|---:|---:|---:|
| 1 | 39 | 27 | 61 | 280 | 0.12 |
| 16 | 46 | 29 | 75 | 366 | 0.55 |
| 64 | 72 | 29 | 126 | 514 | 1.87 |
| 256 | 193 | 35 | 323 | 1,227 | 4.82 |
| 1,024 | 682 | 34 | 1,136 | 6,036 | 19.28 |
| 4,096 | 2,624 | 35 | 4,397* | 38,942 | 80.39 |

One record already takes broad classification from 69 ns to **45.5 µs** because the parent now descends through the ordinary volume. 256 take 1.46 ms. A separate single 4,096 diagnostic took 61.7 ms. The first obvious structural limitation is broad demand with any refinement. The point curve steepens by tens of records. Cell grouping wins the narrow prepared sample screen even at one record, but also bypasses world lookup, assumes equal depth and returns only a value. It has one group on the 1,024 mm fixture, with equivalent 667 vs 681 ns. Thus the advantage depends on spread across cells. On the plane, estimated build break-even at 64 and 4,096 is about 43 and 32 last-point reads, calculated from construction divided by sample savings. These are optimistic estimates, with no observed general writer crossover.

At 4,096 distributed, sample/class/edit take 47/66/423 ns. At 1,024 compact and mm layouts, sample takes 703/681 ns. On one plane 4,096 records use 81,920 B plus 2,104 B directory and headers, with 81,900 B frozen for the first removal while the old array stays intact. Insertion/removal cost 66.8/9.0 µs and allocate 330,152/166,328 B. Sequential construction allocated **671,615,576 B** vs 2,290,240 distributed. Prepared grouping allocates another 340,504 B to build. Collection traffic and repeated list copying dominate the small 20 B record. Flat remains an exact sparse exception reference through the tested 4,096, with no dense suitability claim. The enclosing descriptor can clear all descendants in a root without a fine walk. A separate descending-branch check removes ten records with one 8 m operation.

## Actual consumers

[Terrain, bindings and reconciliation](evidence/consolidation.1e/consumers/consumers1.jsonl) · [Mixed replays](evidence/consolidation.1e/play/play1.jsonl). Wall µs per full operation.

| CPU terrain workload | Compact | Fixed | L2 | E1 | C | Fast |
|---|---:|---:|---:|---:|---:|---:|
| Ordinary door pair | 137.5 | 111.9 | 123.1 | 120.9 | 126.9 | 122.9 |
| Resident pair | 139.1 | 112.6 | 122.6 | 121.7 | 135.7 | 136.6 |
| Interior | 31.2 | 26.0 | 29.3 | 29.3 | 29.9 | 29.1 |
| Seam | 31.2 | 26.0 | 29.4 | 29.3 | 30.0 | 28.8 |
| Neighbors | 31.8 | 26.3 | 29.6 | 29.7 | 30.3 | 29.0 |
| Dense | 12.7 | 9.7 | 10.0 | 10.1 | 10.2 | 10.0 |
| Expanded discovery | 227.7 | 187.0 | 236.5 | 236.2 | 244.0 | 243.4 |

The original 41,305-cell sandbox and resident door runs produced the same 1,086 ordered faces and probes. Fixed wins expanded demand vs L2 by 20.8%. C and Fast lose the resident doorway by 10–12%, despite ordinary equivalence. Repeated lookup and incremental enumeration remain plausible causes. Surface diagnostics give classification and neighbor work, occupancy and extraction ticks. Separate publication jobs cover writer costs. No meshing GPU or frame claim.

| 256 ordinary roots | Compact | Fixed | L0 | L2 | E1 | C | Fast |
|---|---:|---:|---:|---:|---:|---:|---:|
| Class + points | 299.4 | 321.8 points | 153.7 | 143.9 | 142.2 | 242.3 | 225.8 |
| Ordered copy | 29.1* | — | 33.0 | 30.9 | 30.7 | 50.8 | 50.9* |
| Direct words | — | — | 31.7 | 9.67 | 9.59 | 8.16 | 8.16 |
| Resident direct | — | — | 31.7 | 9.77 | 9.79 | 9.77 | 9.80 |

C wins ordinary direct vs L2, then matches it on resident. Cell/brick/distributed direct remaps cost L2 10.21/12.65/11.29 vs C 9.89/12.44/11.90. An unchanged dedicated owner's revision check and first cached word take about 36 ns. This excludes consuming all masks. Consumers must pair identity and revision.

| Actual heat, µs | Acquisition probe | Replace inclusive | Advance | Entire replay |
|---|---:|---:|---:|---:|
| Compact | 5.39 | 14.68 | 2.48 | 54.03 |
| L2 | 4.28 | 13.58 | 2.48 | 50.14 |
| E1 | 4.30 | 13.50 | 2.46 | 51.00 |
| C | 4.31 | 13.55 | 2.46 | 51.60 |
| Fast | 4.38 | 13.61 | 2.47 | 50.67 |
| M3 | 4.52 | 13.85 | 2.48 | 52.09 |
| M4 | 4.12* | 13.27 | 2.46 | 49.92 |

[RoomHeat seam](../scripts/Consolidation1E/Thermal.cs) changes the concrete read type in a generated compilation. Original DLL run supplies the reference. This uses the original classification and fallback, eight 4 m roots, 23 °C start, 80 W source, three 0.125 s advances, closing then reopening a heated cell and removing the source. All matched 134 final cells, 3,020 J exported, zero imported, 20 J supplied, 1,542,000 J final and zero residual. An unknown block was rejected without changing cells. The complete timed replay starts from prepared observations, includes construction, replacement and advancement, excludes spatial publication and final audit. It allocates 42,984 B in all lanes. L2/Fast CPU estimates 52.4/53.3 µs. Acquisition is an independent probe. Do not add it to Replace. No speedup over L2 for the full heat consumer. Flow binding to independent views remains unsupported.

### Sixteen-step mixed loops

Each has four retained observations and a deterministic checksum. Wall / process CPU in µs, allocations in B. Coarse CPU accounting varies by scheduling window.

| Workload | L2 | C | Alternative |
|---|---|---|---|
| Building | 242 / 250 / 49,024 | 236 / 197 / 54,400 | Fixed 205 / 212 / 47,232 |
| Dense | 138 / 146 / 49,024 | 144 / 150 / 46,720 | Fixed 125 / 108 / 47,232 |
| Exploration | 229 / 235 / 91,648 | 261 / 269 / 64,640 | Indexed 370 / 381 / 73,088 |
| Local detail | unsupported | 26.5 / 28.7 / 40,896 | Fast 25.9* / 26.7 / 40,384 |

Building toggles six cells and prepares a surface per step. Fixed wins vs L2. Dense changes a 4×4 patch with 32 short cast/class pairs per step. Fixed leads descriptively but misses the material gate. Exploration streams four roots and casts 4 km every fourth step. This forces membership changes, costing Indexed 62% more than L2, C 14% more. Detail alternates a depth-10 replacement, 32 samples, enclosing class and historical read. No demonstrated complete winner there. No workload score combines these outcomes.
