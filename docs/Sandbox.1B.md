# Sandbox.1B — Expanded world and sparse controls

**Accepted at `8e4efb7`.** [Sandbox.1B-M](Sandbox.1B-M.md) subsequently isolated partition hashing and characterized density, placement and ownership. The original timings and raw evidence below retain the low-byte partition selector. Use the accepted revision for historical reproduction.

Started at `48fd1d143454885676db6c9f4f4ac193819d2539`. Accept [Sandbox.1A](Sandbox.1A.md) for bounded demand. Its two-cell scale check did not establish kernel latency, long-range skipping or resource reclamation. This screen compares three sparse implementations, then reuses the largest fixture for WSVT. No change to Spatial.Core or profile selection.

## Decision

- **Keep Compact as the integrated default.** Its strongest measured advantage is backing density and retention on sparse heterogeneous content. It also provides a tested public occupancy contract for wind, historical queries, bounded reads and coverage. Those capabilities have integration value. Immutable publication itself was also practical with a dictionary.
- **Prefer a conventional dictionary for these binary terrain operations when memory permits.** Even with publication, it generally read, edited and prepared the local terrain faster. Mutable is the floor when no reader needs a historical view. Both controls matched exact terrain output and bounded demand.
- **Extent passed the structural screen.** None of 33 endpoint comparisons met the material regression rule. Three positive estimates above 10% remain inconclusive. Long traversal still pays per crossed directory cell. Growth in unrelated residency affected one published edit path.
- **Direct WSVT helped local closest rays.** Distributed short rays and long gaps did not reproduce that advantage consistently. Keep the [WSVT.0 decision](WSVT.0.md) and [selection rules](SPATIALLAB_WSVT_RESEARCH_SPEC.md) intact. W1 remains a reference, W2 experimental and W3 deferred.

## Design and controls

[Preregistration](Sandbox.1B-plan.md) · [Generator](../tools/Spatial.Viewer/SandboxExpanded.cs) · [Worker](../benchmarks/Spatial.Benchmarks/ExpandedWorker.cs) · [Results and raw evidence](evidence/sandbox.1b/)

Windows 10 build 19045, Ryzen 7 7800X3D, RTX 4070 Ti SUPER, .NET 11.0.1, workstation GC, default tiering and PGO. Release console. Optimized Debug Godot 4.7.2 Mono, Compatibility, 1440 × 930. One machine, serial workers. Seed 71623. The signed, half-open, 1 m domain is a sandbox edit and demand boundary. Core stores sparse coordinates independently of this boundary. Known empty background requires no explicit records. The generator samples only bounded local patches and remote sites. It never sweeps the scaled volume.

| Arm | Per-axis factor | Occupied cells | 16³ locations | Full / mixed 8³ regions | Workers |
|---|---|---:|---:|---:|---:|
| A fixed residency | 1, 10, 100, 1,000 | 90,974 | 78 | 124 / 240 | 36 |
| B lanes and distant fixture | 1,000 | 95,735 | 100 | 124 / 293 | 9 |
| C +64 | 1,000 | 97,863 | 164 | 124 / 357 | 9 |
| C +1,024 | 1,000 | 129,783 | 1,124 | 124 / 1,317 | 9 |
| C +8,192 | 1,000 | 368,119 | 8,292 | 124 / 8,485 | 9 + 12 supplemental |

Base 1,024 × 256 × 1,024 m, maximum **1,024,000 × 256,000 × 1,024,000 m**. The original patch includes ground, enclosed rooms and a basement. A settlement at X=192 combines solid foundation, hollow buildings and a 16³ checkerboard. Sparse columns lie at −192 and an island at 384. B/C add a partial replica at 448,000, lane targets and sentinels. Remote sites start at X/Z=8192 with 32 m and 64 m spacing. Four repeating contents have 1, 27, 64 or 41 cells. The shuffled traces address every remote site, including a distinct 32³ region per site.

[Conventional controls](../tools/Spatial.Viewer/SandboxChunks.cs) use signed shifts, one dense 512 B plane per 16³ chunk in 8³ octants, optional gap masks, wordwise classification and bit enumeration. A missing chunk is known empty. Exact closest casts step chunks then cells using the same signed geometric DDA as Core. The mutable dictionary updates immediately and drops empty chunks. Its publish call increments a revision only. The matched control stages changed chunks, shares unchanged chunks and buckets, clones touched dictionaries and swaps a 256-reference root atomically. Serialized writers, stable acquired views. It supports the aligned 8³ terrain subset, without Core's wider regional, work-budget and consumer API. Both paths share the value-type read adapter, edit reconciliation, demand, halo sampling, face generation, buffer layout, submission and retirement. Adapter branches and different clip bounds are included. No second authoritative world runs in the controls.

### Reading the evidence

84 valid headless workers in 28 cells, three processes per cell with rotated order. Two warm passes then five measured passes per operation, median of worker medians. [Every worker median, range, throughput and bytes](evidence/sandbox.1b/operations.csv) · [Ratios, deltas and screening](evidence/sandbox.1b/comparisons.csv) · [Storage and publication](evidence/sandbox.1b/backing.csv). Positive deltas mean slower. Clear deterioration requires >10%, larger than either full three-worker range, >1 µs per batch and three positive paired differences. Distributed comparisons use per-operation time and the smaller batch for the floor. These are screening rules, without significance claims. No composite speedup.

The short passes do **not** establish a common optimized steady state. Early-hit cost changes sharply despite identical logical work. For example Compact B worker 1 recorded 3,189 → 917 µs across five batches of 409 late rays at 640 m. Tiering and order are plausible contributors. C's largest level also runs the compatible long-ray set before distributed work. History always follows current. Preserve all observations, including reversals. Isolating these effects would require a different experiment. Wall time is measured with Stopwatch. Raw batches record current-thread allocations, cycles, coarse thread and process CPU deltas and collection counts. Zero CPU ticks on short calls reflect clock resolution. Whole process CPU includes initialization. Separate diagnostic passes count logical traversal work without retaining per-step logs. Full closest proofs use unlimited logical work (Core Int32.MaxValue). No trace log truncation affects the result.

## A · Addressable extent

[Extent plot](evidence/sandbox.1b/extent.png). One operation in µs unless marked. Endpoints are 1× → 1,000×. The headless preparation includes CPU arrays. Crossing is the average of X=24 → 32 and the reverse at Y=20, Z=29. The forward step retires 16 meshes, the reverse restores 1,872 faces.

| Operation | Compact | Mutable | Published |
|---|---:|---:|---:|
| Cold construction from seed, ms | 60.82 → 61.91 | 17.55 → 17.89 | 18.73 → 18.26 |
| Point | .247 → .258 | .148 → .148 | .145 → .145 |
| Short ray | 2.217 → 2.253 | 1.802 → 1.771 | 1.704 → 1.758 |
| Classify | 2.429 → 2.498 | .369 → .356 | .360 → .362 |
| Copy | 5.094 → 5.121 | 2.955 → 2.942 | 3.006 → 2.890 |
| Interior / seam at 1,000× | 5.81 / 5.88 | 1.17 / 1.28 | 2.80 / 2.60 |
| Eight edits with publication | 17.63 → 17.56 | 7.63 → 7.65 | 8.92 → 9.25 |
| Acquire at 1,000× | .0098 | .0063 | .0065 |
| Prepare, ms | 16.72 → 17.32 | 11.87 → 11.75 | 11.68 → 11.93 |
| Stationary | .349 → .394 | .323 → .328 | .342 → .324 |
| Crossing, ms | 1.016 → 1.170 | .756 → .751 | .744 → .749 |

All workers see the full 2,025 candidates, 136 meshes, 13,614 faces, 2,841 classifications including neighbors, 76 copies and 21,760 halo reads. Every step exchanges 135 keys. Stationary reconciliation has no incoming work. Local proof `4257C1B84D4690B3` is unchanged. Preparation allocated 2,616,632 B per backend and no point or ray allocations were measured. Initial tracked slots were 29,620 / 43,860 / 48,364 B. Construction allocations remained near 570–576 / 52.5 / 69.1 kB. Published preparation at maximum extent saved 5.39 ms (31%) versus Compact. The +154 µs Compact crossing estimate falls inside a 261 µs worker range. Compact stationary (+.045 µs) and published interior (+.278 µs) also overlap variation. No empty-volume loop was found. Results support bounded local work over these extents only.

## B · Long empty traversal

[Distance plot](evidence/sandbox.1b/distance.png). Median µs for complete miss / late hit. Distance is X displacement in metres. Diagonals advance equally on X and Z so their metric distance is √2 times the parameter. Start-inside early hits traverse one occupied cell. Positive and negative late targets start at t = d − .5, boundary at d. Miss lanes cross only absent roots.

| X distance | Probes on miss | Compact | Mutable | Published |
|---:|---:|---:|---:|---:|
| 64 | 5 | 1.135 / 1.758 | .768 / 1.077 | .549 / .938 |
| 640 | 41 | .988 / 2.250 | 4.050 / 4.296 | 2.600 / 2.811 |
| 6,400 | 401 | 3.280 / 3.608 | 2.113 / 2.090 | 6.603 / 20.808 |
| 64,000 | 4,001 | 31.95 / 31.92 | 20.65 / 21.11 | 17.79 / 18.00 |

Ranking reverses at intermediate distances, coincident with within-worker shifts. There is no defensible stable crossover estimate. At 64 km miss ranges are 31.46–35.10, 20.07–21.02 and 17.76–17.98 µs. Negative hits cost 32.90 / 20.89 / 18.15 µs, diagonal hits 37.39 / 25.26 / 20.45 µs. The 4,001 probes and zero fine tests on misses locate scaling in empty stepping plus directory resolution. The timers cannot split those two costs. Late hits add a single represented root. Inside one represented root the 12 m empty ray took .141 / .090 / .092 µs. Compact tested four children and avoided all fine steps. The 4,096 local rays across heterogeneous geometry had 9,782 probes and 3,517 misses on each backend. Compact tested 13,949 fine cells versus 49,765 for the controls, yet took longer. Local rejection alone does not predict end-to-end cost.

## C · Distributed residency and ownership

[Local and distributed rays](evidence/sandbox.1b/residency.png) · [Storage](evidence/sandbox.1b/backing.png) · [Publication](evidence/sandbox.1b/edits.png). Times are µs at 64 / 1,024 / 8,192 sites. Each distributed ray starts at Y=10.5 and looks down through a distinct site. Every site is visited once for each read pass and twice for the grouped mutation pass.

| Operation | Compact | Mutable | Published |
|---|---:|---:|---:|
| Local point | .246 / .248 / .262 | .156 / .147 / .153 | .146 / .146 / .152 |
| Local short ray | 2.292 / 2.340 / 2.407 | 1.841 / 1.803 / 1.776 | 1.806 / 1.790 / 1.763 |
| Local preparation, ms | 17.03 / 16.41 / 15.95 | 12.18 / 12.02 / 11.69 | 12.07 / 11.61 / 11.85 |
| Distributed point | .278 / .272 / .138 | .117 / .109 / .016 | .116 / .110 / .016 |
| Distributed ray | 1.514 / 1.504 / .189 | 1.119 / 1.128 / .095 | 1.122 / 1.147 / .099 |
| Distributed copy | 1.964 / 1.916 / 1.095 | .763 / .722 / .492 | .752 / .729 / .516 |
| Distributed eight-cell group | 28.09 / 31.57 / 27.75 | .875 / .844 / .395 | 5.73 / 7.30 / 8.22 |

Local consumer work stayed fixed. A published interior edit rose 2.488 → 3.672 µs (+48%, +1.184 µs, worker ranges 2.484–2.500 and 3.594–4.188). Its touched bucket copied 9 → 72 entries and allocation rose 3,648 → 7,080 B. Published uses the low byte of the record hash, sensitive to the site's regular spacing. Compact's mixed partition hash copied 1 → 23 entries. The last distributed group copied 262 Compact, 520 published or 257 WSVT entries. These are individual group examples. No tuning. Normalized distributed reads fell at the largest level despite more visits. Batch length and prior execution changed, so there is no demonstrated cache improvement from adding residents.

| Maximum C | Build ms | Managed build delta B | Current tracked B | Directory B | Additional B for eight | Stage + publish µs, current / held | Of which publish µs | Allocated B/group |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Compact | 179.3 | 3,411,480 | 805,832 | 407,992 | 128,344 | 27.75 / 8.34 | 25.21 / 7.42 | 27,551 |
| Mutable | 43.5 | 5,133,008 | 4,615,948 | 370,444 | — | .395 / — | revision only | 0 |
| Published | 45.8 | 5,657,624 | 4,653,232 | 407,728 | 245,216 | 8.22 / 8.51 | 6.90 / 7.17 | 32,190 |
| W1 T2 | 91.2 | 36,603,432 | 34,686,335 | 403,856 | 388,904 | 22.92 / 14.42 | 12.11 / 6.73 | 57,230 |
| W2 T2 | 85.2 | 8,042,240 | 5,712,191 | 403,856 | 163,624 | 16.49 / 6.80 | 13.30 / 5.03 | 29,262 |

Distributed timings include staging eight distinct sites, publication, two timestamps per group and the ring write where applicable. They exclude common sandbox edit validation and dirty-region reconciliation included in local edits. Last publication changed eight pages or chunks. W1 wrote eight 4 KiB units, W2 eight 512 B units plus reference tables. Compact wrote 176 page bytes plus directory and metadata work. The history pass checks 512 old cell states per capable worker. It retained exactly 64 additional changed units. Allocation per group barely changed. The faster second Compact pass is **inconclusive for retention latency**. Code warmup and order confound ownership. W2 T2 held groups ranged from 6.31 to 17.69 µs.

Current slots are measured after repeated updates. Replacement dictionaries can shrink excess capacity. Compact, for example, began at 912,752 B. Accounting deduplicates shared references and excludes headers, wrappers and allocator slack. Dictionary estimates include 44 B per reserved x64 slot and 512 B per populated bitplane. Compact used 83% fewer tracked bytes and 40% less managed construction memory than published at maximum C. Managed build delta includes the writer and retained staging capacity. Full collections were confined to untimed headless boundaries. The whole worker's live bytes also include inputs and output records. Compact worker 1 measured 16.39 → 16.56 → 16.19 MB for current, held and released. Published measured 20.89 → 21.15 → 20.70 MB. Released backing returned to current in every capable worker. These estimates do not demonstrate operating-system reclamation.

## Supplemental WSVT screen

[Traversal comparison](evidence/sandbox.1b/wsvt.png). Same maximum C layout. T0 changes only ray dispatch. Summary storage and maintenance remain enabled. W1 stores 8,239 contiguous units, W2 stores 8,292 pages behind 8,239 tables. Times in µs.

| Profile | Local / remote point | Local / remote ray | 12 m represented miss | 64 km late hit | Local / remote copy | Local group |
|---|---:|---:|---:|---:|---:|---:|
| Compact | .262 / .138 | 2.407 / .189 | .114 | 58.45 | 5.10 / 1.10 | 17.13 |
| W1 T2 | .153 / .080 | 2.357 / .177 | .081 | 21.69 | 4.79 / 1.13 | 14.46 |
| W1 T0 | .150 / .084 | 1.721 / .178 | .140 | 21.58 | 4.81 / 1.14 | 14.38 |
| W2 T2 | .163 / .085 | 2.329 / .170 | .083 | 21.72 | 4.88 / 1.17 | 13.42 |
| W2 T0 | .161 / .094 | 1.858 / .176 | .144 | 22.48 | 4.84 / 1.17 | 13.35 |

Direct saves .636 µs (27%) on W1 local rays and .471 µs (20%) on W2. T2 performs 6,265 page and 20,780 brick tests with 15,023 brick rejections. T0 performs 49,765 fine tests against T2's 13,949. Avoiding virtual tests helped locally despite the extra fine work. The represented empty ray instead favors rejection. Remote T2 cut fine work from 73,728 to 24,576 across 8,192 rays and time was close. At 64 km both modes probe 2,001 regions versus Compact's 4,001 roots. The advantage there is consistent with coarser directory traversal, shared by T2. W2 T0 at 6,400 m was much slower (21.68 versus 2.27 µs late) before converging at 64 km. The cause is unresolved given within-run timing shifts. No new promotion claim.

## Interactive fixture and correctness

Open **Interactive sandbox → New expanded world**, choose a destination, then use **Go** to revisit it. Switching fixtures or resetting rebuilds the world and discards edits. Navigation alone preserves edits. Click to fly, WASD to move, Space/Ctrl vertically, Shift to boost, Esc to release, left click to remove and right click to place. Integrated Compact retains the original localized wind and activity sources. The camera position and destination label distinguish travel from teleportation.

| Destination | Cells | 16³ locations | Full / mixed | Meshes | Faces | Vertices / triangles | CPU buffer payload B |
|---|---:|---:|---:|---:|---:|---:|---:|
| [Home](evidence/sandbox.1b/captures/Home.png) | 41,305 | 32 | 60 / 76 | 136 | 13,614 | 54,456 / 27,228 | 2,504,976 |
| [Settlement](evidence/sandbox.1b/captures/Settlement.png) | 36,919 | 38 | 49 / 122 | 171 | 35,484 | 141,936 / 70,968 | 6,529,056 |
| [Basement](evidence/sandbox.1b/captures/Basement.png) | 41,305 | 32 | 60 / 76 | 136 | 13,614 | 54,456 / 27,228 | 2,504,976 |
| [Sparse](evidence/sandbox.1b/captures/Sparse.png) | 72 | 4 | 0 / 4 | 4 | 320 | 1,280 / 640 | 58,880 |
| [Island](evidence/sandbox.1b/captures/Island.png) | 1,536 | 4 | 0 / 4 | 4 | 896 | 3,584 / 1,792 | 164,864 |
| [Distant](evidence/sandbox.1b/captures/Distant.png) | 4,747 | 8 | 0 / 39 | 39 | 4,186 | 16,744 / 8,372 | 770,224 |
| [Empty](evidence/sandbox.1b/captures/Empty.png) | 0 | 0 | 0 / 0 | 0 | 0 | 0 / 0 | 0 |

All demand windows have 2,025 keys. Payload assumes four position/normal/color vertices and six indices per quad (184 B). Surface complexity matters more than total occupancy here. The dense visit prepares 2.61× as many faces with fewer occupied cells than home. [Original](evidence/sandbox.1b/captures/01-world.png) · [Edited return](evidence/sandbox.1b/captures/edited.png) · [Verification](evidence/sandbox.1b/expanded.json)

[Independent checks](../tests/Spatial.Tests/ExpandedTests.cs) use signed bounded truth, 49,152 point checks and 600 dense-grid slab-reference rays per profile, exact exposed face identities, 24 analytic lanes, publication isolation, discard, unavailable gaps, empty deletion and reacquisition, corner edits and off-demand reentry. Large parity covers every occupied 8³ region and all 8,192 distributed closest proofs per profile. Workers check seed and result hashes and exact lane proof, stop, cell and interval. Godot independently reconstructs expected visible keys and face counts at each destination from the seed. It checks 368,119 source cells, six seam edit pairs and off-demand persistence per primary backend. The original scene retains the graphical input, edit and laboratory round-trip checks.

### Precision

[Near seam](evidence/sandbox.1b/captures/seam-0.png) · [Far seam](evidence/sandbox.1b/captures/seam-448000.png). Signed Int64 cells, integer region origins converted to float node transforms, float local vertices and float camera. Selection promotes the camera origin and direction to doubles, then returns integer hit and placement cells. At camera X=8.5 and 448,008.5, the adjacent region origins met exactly and all inspected integer mesh vertices survived translation and subtraction. Placement and removal across X=8 and 448,008 selected the expected cell every time. No whole-cell seam separation appeared in these checks. Spacing increased from 0.000000954 to 0.03125 m. Adding .125 m survived at both sites. Adding .01 m at the far site produced zero motion. Small per-frame translations and selection outlines can quantize. These captures cannot rule out temporal shimmer. The largest checked presentation site was about 448 km from zero, inside the logical boundary at 512 km.

## Rendered screen

[Stage distributions and overlap](evidence/sandbox.1b/workers/summary.json) · [Every refresh and phase](evidence/sandbox.1b/refresh.csv) · [Surface workload plot](evidence/sandbox.1b/geometry.png). Seven hosts, five seconds warmup, 45 s measured at 60 FPS, twelve seconds follow-up. One worker per condition. The original ordinary regression remains separate. All expanded runs begin stationary, cross and reverse, place interior and seam blocks, then visit settlement, basement, sparse, island and distant sites. Six empty → edited home → empty → settlement cycles precede a distant edit, return checks and final empty retirement. All expanded runs produced identical stage geometry. Edits rebuilt 1 / 2 / 2 keys. Only terrain-only runs omit simulation. They never bind wind and do no writer or particle advancement. Integrated runs keep the original 20 / 12 / 30 Hz advance, publish and consume cadences. Construction here includes seed generation. Startup and initial preparation precede warmup.

| Host | World / initial refresh ms | First dense | First home return | Five warm home median | Six dense returns median [range] | CPU seconds | Script p99 / max ms | Script > period |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Original ordinary | 40.1 / 49.4 | — | — | — | — | 4.53 | 4.29 / 8.57 | 0 |
| Terrain Compact | 224.4 / 44.0 | 24.29 | 9.20 | 8.04 | 16.69 [15.81–25.66] | 2.80 | 6.38 / 30.19 | 8 |
| Terrain mutable | 84.1 / 40.0 | 26.03 | 9.22 | 8.05 | 16.26 [14.96–21.96] | 3.09 | 6.06 / 30.52 | 7 |
| Terrain published | 84.1 / 40.3 | 25.86 | 9.05 | 8.49 | 16.23 [15.09–22.08] | 2.44 | 6.17 / 30.25 | 7 |
| Integrated | 234.7 / 47.2 | 26.32 | 9.03 | 8.06 | 15.99 [15.46–26.60] | 4.36 | 6.26 / 31.01 | 8 |
| Integrated 1 ms | 227.5 / 49.6 | 27.51 | 8.92 | 7.95 | 16.24 [15.72–25.86] | 4.63 | 6.86 / 31.93 | 7 |
| Diagnostic integrated | 221.2 / 48.0 | 28.44 | 9.55 | 8.54 | 16.44 [16.09–17.48] | 4.86 | 6.69 / 32.92 | 8 |

Nearest-rank medians (lower of six). Peak times are individual observations. The earlier 24.412 ms first full return and 7.717 ms warm median used another scene and route. This replay did not reproduce that first home spike. First dense visits consistently exceeded a 16.667 ms frame and even warmed settlement returns sometimes did. Switching storage did little for the rendered peaks.

Clean integrated first dense cost 26.324 ms. Reads took 2.038 ms, face extraction .537, arrays and Godot array conversion 10.202, submission 11.262 and outgoing retirement 2.021. In the diagnostic first dense sample 2.122 ms of reads split into .463 classification and 1.659 extraction, expansion and halo work. Discovery took .004 and reconciliation .061 ms. Read subphases are included once. Together arrays and submission dominated. Submission measures host calls only. GPU completion was not timed. The clean crossing took 1.207 ms, reverse 5.613, empty median 1.653, distant visits 7.991 and 4.157, edited returns 8.738 and 8.807. Interior, seam and far edits reached post-draw at 3.662, .961 and 1.266 ms. The original regression had 3.455 ms edit p95. The three terrain-only first edits took 5.48–5.76 ms. Three edits per expanded host cannot characterize tails.

Each run recorded 2,700 active frames. Integrated wall time was 45.014 s and process CPU 4.359 s. Frame median / p95 / p99 / maximum were 16.666 / 16.677 / 16.693 / 33.150 ms, with 683 intervals strictly over 1/60 s including tiny pacing variations. Main script elapsed time excluding pacing was .606 / .711 / 6.255 / 31.010 ms. The first stationary second had 60 frames, .363 ms median script time and no refresh. Advance and publish p99 were .0062 and .0104 ms over 900 and 540 calls. The localized demo settled, so this is light writer activity. Capped frame intervals obscure bursts. Script duration is neither CPU consumption nor total engine work. The paired 1 ms request left the observed timer resolution at .9983 ms in both conditions. CPU differed by +.266 s and frame p99 by +.005 ms. This single pair supplies no reason to change defaults.

### Runtime and retirement

Clean integrated allocated 1.60 MiB/s with 7.838 ms total GC pause. The original replay recorded .071 MiB/s and no collections. Every expanded host recorded 1 / 1 / 0 collections by generation. The diagnostic recorded 1.71 MiB/s and one 7.848 ms traced suspension during a 17.843 ms warm home return. No dropped or unpaired pauses. No forced collections in Godot. The [diagnostic worker](evidence/sandbox.1b/workers/diagnostic.json.gz) samples counters and traces JIT and face loops. These samples are separate from clean runs.

| Slow category | Threshold ms | Count | With / without pause | Union ms | Overlap ms |
|---|---:|---:|---:|---:|---:|
| Frame | 20 | 8 | 1 / 7 | 199.205 | 7.848 |
| Refresh | 2 | 22 | 1 / 21 | 257.833 | 7.848 |
| Face loop | 1 | 1 | 0 / 1 | 3.507 | 0 |
| Edit to draw | 5 | 0 | 0 / 0 | 0 | 0 |
| Individual writer | 2 | 0 | 0 / 0 | 0 | 0 |

The same pause is visible in two categories. Never add those intersections. The diagnostic reverse crossing contained a 3.507 ms face interval near same-thread Extract JIT events around 2.02 s. Clock alignment and observer effects limit attribution. Neither coincidence establishes causality. Untraced clean spikes remain unattributed.

Each expanded replay created 2,562 meshes after startup and retired 2,698 including the original 136. All ended empty. Diagnostic monitors sampled ~650 ms after transitions. Thirteen retired samples across six cycles and the final exit showed zero meshes, 77 nodes, 1 reported resource, 1,695 then 1,693 objects, retained mesh-map capacity 197 and unchanged reported video / buffer bytes 24,994,483 / 12,924,072. Dense returns showed 171 meshes, 248 nodes and 28,826,755 / 16,756,344 bytes. The first stationary video reading was lower at 20,074,603 B. Compare equivalent warmed exits. Godot counters include other host resources and do not enumerate all native allocations.

At empty exits managed estimates rose 78.6 → 98.4 MB, fell to 60.6 after collection and rose again to 103.2. Last GC heap was 62.0 MB with 5.05 MB fragmented and 109.5 MB committed. Private / working set rose from 369.6 / 350.5 MB at first exit to 419.9 / 400.8 MB at final exit, then 419.7 / 400.9 after the follow-up. The last segment grew between collections. Active ownership and warmed native counters stabilized, while long-term live heap, committed memory and OS reclamation remain unresolved. No gen2 occurred in the measured windows.

## Verification and reproduction

The solution and both managed viewer configurations built with zero warnings and errors. All 150 Release groups passed, including four new expanded groups. The largest fixture adds 60,263 populated region comparisons and 57,344 distributed ray proofs across seven profiles. Original headless checks passed 27/27 at each of three sizes and the graphical original passed 31/31. Three expanded headless configurations and the graphical Compact fixture passed. The graphical check also exercised both fixture switches through the button signal. Independent occupancy, wind, active flow, laboratory and viewer checks passed. [Occupancy](evidence/sandbox.1b/independent-integration.json) · [Wind](evidence/sandbox.1b/independent-integrated.json) · [Flow](evidence/sandbox.1b/independent-flow.json)

[Checks](evidence/sandbox.1b/verification.txt) · [Release tests](evidence/sandbox.1b/release-tests.txt) · [Raw workers](evidence/sandbox.1b/workers/) · [Frozen inputs](Sandbox.1B-plan.md). The launcher checks settings, ownership, counts and proofs and refuses to overwrite evidence. Invalid runs are isolated and allow at most one replacement. No invalid performance workers or replacements occurred. Smoke, integration and capture runs are outside performance counts. Raw data are gzip-compressed JSON. Regenerate the checked tables and plots with `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox1B.ps1 -Directory docs/evidence/sandbox.1b` on Windows. For a fresh run, use an empty output directory from the repository root.

```powershell
$out = (New-Item -ItemType Directory -Force artifacts/reproduce-1b).FullName
$godot = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
foreach ($mode in 'Release','Debug') {
    dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c $mode -p:Optimize=true
}
foreach ($size in '64x32x64','48x32x48','128x64x128') {
    & $godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- --verify-sandbox "--sandbox-size=$size" "--sandbox-output=$out/headless-$size.json"
}
foreach ($backend in 'compact','mutable','published') {
    & $godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- --verify-sandbox --sandbox-expanded --sandbox-terrain "--sandbox-occupancy=$backend" "--sandbox-output=$out/verify-$backend.json"
}
& $godot --path tools/Spatial.Viewer --resolution 1440x930 -- --sandbox --verify-sandbox-rendered "--sandbox-output=$out/rendered.json" "--sandbox-captures=$out/captures"
& $godot --path tools/Spatial.Viewer --resolution 1440x930 res://Sandbox.tscn -- --verify-sandbox-rendered --sandbox-expanded "--sandbox-output=$out/expanded.json" "--sandbox-captures=$out/captures"
& $godot --headless --path tools/Spatial.Viewer -- --verify
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-AHFF3AViewer.ps1 -SkipCaptures
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-R18Integration.ps1 -Output "$out/R18"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-R24Integration.ps1 -Output "$out/R24"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-AHFF0Integration.ps1 -Output "$out/AHFF0" -Guide docs/AHFF-Active-QuickStart.md -GuideChecks 6 -RequiredOutput 'PASS independent active flow*'
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox1B.ps1 -Output $out
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox1B.ps1 -Output $out -Rendered -Godot $godot
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox1B.ps1 -Directory $out
```

## Next action

Accept the bounded screen with the limits above. The results support a **separately authorized Sandbox.2 doorway response test** with the current integrated profile. There is no demonstrated need for another foundational campaign. Revisit synchronous dense preparation if a real consumer needs uninterrupted transitions, long gaps if frequent exact distant rays become material, and camera precision if distant interactions require sub-cell motion. No streaming, scheduler, coordinate or storage optimization was added.
