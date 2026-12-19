# EF.4B · Measured storage and scaling

[Implementation](EF.4B.md) · [Plan](EF.4B-plan.md) · [Worker](../examples/Spatial.Volumes.Sample/Measurements.cs) · [Shared control](../examples/Spatial.Volumes.Sample/Discovery.cs) · [Raw CSVs](evidence/ef.4b/)

**The expensive step is changed publication.** On a 16,384-volume chain, returning two local IDs took 21 ns. A door toggle plus publish took 403 µs and allocated about 1.97 MB. Hold one immutable publication for a read phase and batch related edits. Investigate splitting frequently changing state from immutable endpoints or paging connection rows if representative applications need this many live links and frequent independent publications.

## Method

Run `powershell -NoProfile -ExecutionPolicy Bypass -File examples/Spatial.Volumes.Sample/Measure.ps1` from the repository root. The script exports the original d0130fc libraries into an isolated project and compiles the same discovery driver against them. No Godot or archived binaries are needed. Measured 111aa58, including library d179411. Ryzen 7 7800X3D, Windows 10 x64 19045, .NET 11.0.1 SDK 11.0.101, Release console, normal tiering and GC defaults, no GC, tiering, PGO or JIT environment overrides observed. No forced collections, frame pacing or competing simulation work. One machine.

Three fresh processes per version, serial, reversed version order on worker two. Report median of worker means with min–max in parentheses. Elapsed time from Stopwatch and current-thread allocation deltas cover batches, including delegate overhead. The 'gen0' column counts process collections across a batch including any resets. First single-volume construction through publication cost 5.21 (5.08–6.591) ms here and 4.274 (4.052–5.451) ms on EF.4A, excluding process entry. Three small discarded rehearsals with pauses for background compilation preceded warmed cases. Repetitions, warm-up rules and answer sums are in the code and CSVs. No change in production runtime settings. Short operations can still be sensitive to tier transitions and cache state. The [first set](evidence/ef.4b/initial/) at 5674126 showed severe order effects. The [predeclared corrective allowance](EF.4B-plan.md) was used once. No pooling or selection of faster rows across sets.

## Volume discovery

Point-sized probes on a regular row of nonoverlapping width-two boxes at pitch four, half hits and half gaps in each 256-probe cycle. EF.4A's ordered scan is unchanged. Spatial.Objects also examines all N boxes in contiguous pairs. Its result omits channel, geometry and owner resolution. Cell is an extra benchmark-only dictionary keyed by the known coordinate quotient. Its arithmetic handles gaps. Only applicable to this restricted layout.

| Boxes | Historical ns | Current ns | Objects ns | Cell ns | Overlay prepare µs | Overlay alloc B | Estimated probes |
|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 6.39 (5.33–7.41) | 5.07 (4.89–5.29) | 4.76 (4.68–5.16) | 3.36 | 0.0285 | 216 | 17 |
| 16 | 16.16 (16.07–16.85) | 15.9 (15.41–18.66) | 14.32 (13.62–16.93) | 3.1 | 1.482 | 608 | 116 |
| 100 | 73.11 (72–100.4) | 77.25 (76.47–80.67) | 59.78 (58.82–62.43) | 3.46 | 0.413 | 3,128 | 6 |
| 1,000 | 1339 (1287–1353) | 1317 (1294–1339) | 754.5 (745–815.9) | 3.41 | 7.756 | 31,016 | 6 |
| 10,000 | 16520 (16000–16560) | 16250 (15970–16430) | 7618 (7369–7739) | 3.39 | 73.08 | 283,016 | 5 |
| 100,000 | 162000 (161300–162400) | 158000 (157700–158500) | 80090 (79530–81470) | 4.15 | 940.4 | 3,041,800 | 6 |

Estimated probes round up prepare / (scan − cell) from separate medians. The following **observed** batches start from an already published registry. Each overlay batch pays to build the dictionary again. Each cell reports scan / overlay in µs. All matched sums agreed. The first qualifying tested volume uses the 20% threshold in all three workers. Three tested counts cannot locate a precise crossover.

| Boxes | 1 request | 16 requests | 256 requests | First qualifying |
|---:|---:|---:|---:|---:|
| 1 | 0.0172 / 0.0334 | 0.0712 / 0.0635 | 0.9351 / 0.5618 | 256 |
| 16 | 0.028 / 0.0822 | 0.2433 / 0.1184 | 3.811 / 0.579 | 16 |
| 100 | 0.0946 / 0.4368 | 1.233 / 0.4658 | 21.1 / 0.9453 | 16 |
| 1,000 | 1.036 / 3.646 | 16.56 / 3.788 | 269.5 / 3.93 | 16 |
| 10,000 | 11.72 / 177 | 187.3 / 164.7 | 3034 / 138 | 256 |
| 100,000 | 108.3 / 488 | 1815 / 547 | 28720 / 451.9 | 16 |

For 16 boxes the isolated prepare measurement predicts 116 probes, yet the measured 16-request batch already qualifies. Allocation, tiering and order limit the estimate. At 100,000 boxes a single scan costs about 158 µs, and 256 scans cost 28.7 ms. This warrants an optional index for repeated narrow queries at high residency. An occasional small-registry query has little budget to recover. Neither dictionary results nor box-only results establish an index for arbitrary overlapping shapes.

| Boxes | EF.4A build µs | Current build µs | Current alloc B | Objects build µs | Objects alloc B |
|---:|---:|---:|---:|---:|---:|
| 1 | 0.3013 | 0.2206 | 1,032 | 0.0603 | 496 |
| 16 | 1.088 | 0.6868 | 4,080 | 0.7889 | 2,824 |
| 100 | 6.484 | 4.222 | 20,912 | 5.485 | 15,624 |
| 1,000 | 95.33 | 51.56 | 200,960 | 74.86 | 152,472 |
| 10,000 | 826.5 | 635.9 | 2,001,024 | 1493 | 1,520,536 |
| 100,000 | 15620 | 14590 | 20,001,072 | 15980 | 15,200,584 |

Build includes registration and initial publication. With connectivity unused the measured allocation difference from EF.4A is 408 B per constructed registry at both ends of this sweep. No extra port collection per volume. Do not claim a speedup for the unchanged scan.

## Local versus global connectivity

Rows show resident volumes / links, local degree D, configured channel count K, current logical metadata, warmed times in ns. Local returns registered connection IDs by volume. Global scans all links for the one corresponding port on these fixtures. Routes returns structurally permitted pathways of the last channel. All local IDs and route counts were checked. Local and route queries allocated zero measured bytes in every worker with preallocated result space. Setup and result buffer allocation are excluded from recurring calls.

| Fixture | Volumes | Links | D | K | Logical B | Local ns | Routes ns | Global ns |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| empty | 16 | 0 | 0 | 0 | 1,664 | 3.05 (2.61–4.95) | 5.39 (5.14–5.39) | — |
| chain | 16 | 15 | 2 | 1 | 7,832 | 10.39 (9.14–15.15) | 45.14 (43.6–70.91) | 17.76 |
| cycle | 16 | 16 | 2 | 1 | 8,064 | 9.32 (9.07–14.27) | 44.77 (43.52–48.03) | 17.02 |
| hub | 16 | 15 | 15 | 1 | 7,832 | 20.54 (20.16–29.51) | 265.5 (260.4–299) | 24.86 |
| parallel | 16 | 15 | 15 | 1 | 7,832 | 20.65 (20.33–21.51) | 273.6 (270.8–310.6) | 25.65 |
| sparse | 16 | 15 | 2 | 8 | 12,872 | 8.92 (8.8–9.41) | 55.12 (53.36–57.44) | 16.59 |
| empty | 1,024 | 0 | 0 | 0 | 106,496 | 2.59 (2.31–2.97) | 5.52 (4.86–9.02) | — |
| chain | 1,024 | 1,023 | 2 | 1 | 515,864 | 16.76 (15.87–16.82) | 73.96 (73.63–94.59) | 1328 |
| cycle | 1,024 | 1,024 | 2 | 1 | 516,096 | 16.16 (15.81–16.75) | 73.2 (73.02–78.57) | 1084 |
| hub | 1,024 | 1,023 | 1,023 | 1 | 515,864 | 1132 (1121–1195) | 32100 (31400–35850) | 2002 |
| parallel | 1,024 | 1,023 | 1,023 | 1 | 515,864 | 1156 (1098–1239) | 31130 (29940–33920) | 1925 |
| sparse | 1,024 | 1,023 | 2 | 8 | 838,424 | 18.76 (16.35–22.01) | 73.22 (72.26–98.35) | 1111 |
| chain | 1,024 | 1,023 | 2 | 4 | 761,504 | 16.79 (16.4–19.71) | 94.27 (92.95–106.7) | 1102 |
| chain | 1,024 | 1,023 | 2 | 8 | 1,089,024 | 16.17 (15.85–16.86) | 144.8 (122.5–155.1) | 1089 |
| empty | 16,384 | 0 | 0 | 0 | 1,703,936 | 2.53 (2.52–2.79) | 4.97 (4.85–5.03) | — |
| chain | 16,384 | 16,383 | 2 | 1 | 8,257,304 | 21.08 (20.86–21.12) | 96.68 (94.95–106.5) | 20160 |
| cycle | 16,384 | 16,384 | 2 | 1 | 8,257,536 | 23.06 (19.74–27.68) | 97.26 (94.55–98.75) | 17630 |
| hub | 16,384 | 16,383 | 16,383 | 1 | 8,257,304 | 22060 (21430–23030) | 1043000 (1019000–1046000) | 33540 |
| parallel | 16,384 | 16,383 | 16,383 | 1 | 8,257,304 | 21500 (20890–21930) | 671200 (643500–683100) | 34800 |
| sparse | 16,384 | 16,383 | 2 | 8 | 13,418,264 | 21.4 (20.78–22.36) | 96.32 (93.45–100.7) | 20430 |
| workshop32 | 16 | 3 | 3 | 4 | 7,328 | 7.94 (7.49–8.64) | 88.54 (86.9–102.7) | 7.42 |
| workshop64 | 16 | 3 | 3 | 4 | 7,328 | 8.42 (7.89–11.16) | 87.2 (85.04–94.96) | 7.13 |
| workshop1000000000 | 16 | 3 | 3 | 4 | 7,328 | 7.97 (7.34–7.99) | 88.43 (87.38–91.47) | 7.22 |
| workshop1000000000 | 1,024 | 1,010 | 3 | 4 | 756,928 | 16.49 (16.04–17.32) | 137.6 (131.3–139.1) | 1044 |
| workshop1000000000 | 16,384 | 16,370 | 3 | 4 | 12,184,768 | 21.25 (20.97–29.54) | 165.4 (164.3–180.6) | 17570 |

Empty registers no ports or channels. Chains and cycles query an interior owner. Hub and parallel cases both visit N−1 links, respectively to many neighbors and one neighbor. One port per volume except empty. Sparse attaches eight channels at both endpoints but only one in eight links carries all eight. At 1,024 volumes the degree-two route medians for one, four and eight channels were 74, 94 and 145 ns. Preserve sparse records with full resource and path IDs. A presence mask alone cannot encode them and no fixed channel limit was needed.

**Extent control.** The smaller workshop is a structural analogue, two rooms straddling X=0, two parallel links and one external link. A signed context box extends west by 32, 64 or 1,000,000,000 units. Unchanged owner keys and local connection numbers 161, 166 and 171, three visits, four channels, same requests, no walk through empty coordinates, 7,328 logical B. Route medians 88.54, 87.20 and 88.43 ns and build medians 9.32, 9.32 and 9.38 µs met the 15% screen. This tests extent metadata only. With remote rooms and links the route median rose to 165 ns. Binary searches grow and cache locality changes even at constant degree. No claim of time invariance.

## Construction, edits and history

All chain cases below have one channel. Stage builds the full writer. Build includes stage and initial publication. The two measurements are independent and must not be added. Toggle stages one door edit alone. Toggle publish includes that edit. Rebind replaces a pathway resource and publishes. Add and remove include publication, with the inverse operation outside measured time and allocation. Rebuild removes and replaces one extra port and link together. Save produces UTF-8 JSON and reload validates and publishes it in a fresh registry. Each cell gives µs (worker min–max) / allocated B.

| Operation | 16 | 1,024 | 16,384 |
|---|---:|---:|---:|
| stage | 8.388 (6.765–8.977) / 15,640 | 761.7 (746.9–1273) / 1,067,856 | 16080 (15570–16490) / 15,591,680 |
| build | 7.882 (7.816–9.537) / 21,488 | 1052 (908.2–1531) / 1,404,616 | 26510 (21440–28440) / 20,966,712 |
| unchanged | 0.00326 (0.00295–0.00338) / 0 | 0.00329 (0.00313–0.00331) / 0 | 0.0031 (0.00296–0.00325) / 0 |
| toggle | 0.0557 (0.05568–0.0646) / 0 | 0.0854 (0.07092–0.08776) / 0 | 0.0939 (0.09278–0.09486) / 0 |
| togglePublish | 0.2955 (0.2871–0.4342) / 2,072 | 31.81 (24.33–37.65) / 123,128 | 402.6 (347.6–439.2) / 1,966,656 |
| rebindPublish | 0.3432 (0.3018–0.3688) / 2,136 | 14.22 (13.6–14.42) / 123,203 | 642.2 (408.9–683.9) / 1,966,644 |
| addPort | 0.9031 (0.8766–0.9187) / 3,808 | 99.99 (70.79–118) / 205,504 | 2135 (2111–2491) / 3,277,568 |
| removePort | 0.8195 (0.8102–1.18) / 3,496 | 84.2 (79.69–95.46) / 205,192 | 2696 (2521–2748) / 3,277,256 |
| addLink | 1.208 (1.005–1.454) / 3,888 | 103.5 (94.42–115.1) / 213,648 | 2764 (2469–3025) / 3,408,592 |
| removeLink | 0.8 (0.7602–1.16) / 3,504 | 72.9 (67.74–79.54) / 213,264 | 2332 (2198–2569) / 3,408,208 |
| rebuild | 1.595 (1.547–2.779) / 6,168 | 118.4 (106.8–141) / 328,920 | 3506 (2975–3905) / 5,244,248 |
| save | 25.05 (24.63–32.87) / 29,880 | 1762 (1721–1777) / 1,919,592 | 29880 (27350–30320) / 31,027,784 |
| reload | 119.6 (107.7–176.6) / 84,208 | 9533 (9120–9790) / 5,344,252 | 93520 (90000–94580) / 84,431,734 |

| Volumes | Held older views | Toggle + publish µs | Allocation B | Copied link records | Additional logical B |
|---:|---:|---:|---:|---:|---:|
| 16 | 0 | 0.2955 (0.2871–0.4342) | 2,072 | 15 | 0 |
| 16 | 1 | 0.3035 (0.2959–0.4123) | 2,072 | 15 | 1,800 |
| 16 | 8 | 0.2955 (0.29–0.7482) | 2,072 | 15 | 14,400 |
| 1,024 | 0 | 31.81 (24.33–37.65) | 123,128 | 1,023 | 0 |
| 1,024 | 1 | 27.92 (24.56–45.38) | 123,128 | 1,023 | 122,760 |
| 1,024 | 8 | 18.45 (15.39–19.48) | 123,233 | 1,023 | 982,080 |
| 16,384 | 0 | 402.6 (347.6–439.2) | 1,966,656 | 16,383 | 0 |
| 16,384 | 1 | 336.6 (336.2–391.4) | 1,966,532 | 16,383 | 1,965,960 |
| 16,384 | 8 | 386.7 (374.5–440.2) | 1,966,449 | 16,383 | 15,727,680 |

Extra history is incremental after the ring fills, relative to the current publication. Earlier fixture references kept for checks are common to the arms. Each retained toggle keeps one extra connection array. No traversal of the history ring inside the registry. Collection timing varies. Faster individual retained runs do not establish a benefit from retaining readers.

## Storage and work model

Logical bytes count published payload on x64, excluding object/array headers, alignment beyond record stride, registry and view shells, duplicate writer storage, temporary construction and external resources. Allocated bytes measure traffic separately. They are not estimates of retained heap. The table column `logicalBytes` describes the base fixture, including for transient add and rebuild trials.

| Per registration | Record and lookup payload | Additional associations |
|---|---|---|
| Volume | 96 B fields plus 8 B ordered reference | 16 B per channel |
| Port | 112 B inline plus 16 B owner index | 24 B per channel |
| Connection | 120 B inline plus four 16 B adjacency entries and two 4 B endpoint positions | 40 B per pathway |
| Any geometry association | 16 B per contributor | Exact shapes external |

Port, connection, port channel and pathway strides were checked with Unsafe.SizeOf. The rest is layout accounting. Changed publication copies one reference per registered volume when volume data changed, P port records for port edits and C connection records for connection edits. Unchanged arrays are shared. A topology change also regenerates P + 4C index entries and 2C endpoint positions. Those derived entries are separate from the CSV copied-record count. Sorting and binary endpoint resolution can cost O((P+C) log(P+C)). A writer edit uses ordered lookup plus the changed association list or geometry set. Removing an owner checks a sparse dependent count. Many edits can share one publication.

Registered discovery uses binary owner lookup plus D rows. Filtering adds the inspected path prefixes. Unconnected discovery checks a port range per candidate. A permitted route may require two binary volume lookups plus port and volume membership scans. Work thus depends on degree, applicable channel records and logarithmic resident counts. Broad bounds queries still scan all V volumes. Restore rebuilds all metadata and indexes. Retained payload grows with the distinct arrays and registrations still referenced. These results justify evaluating localized publication under churn before considering a more complex dynamic graph.
