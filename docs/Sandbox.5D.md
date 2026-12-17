# Sandbox.5D | Condensed-native environmental transport

2026-12-16 · [Frozen plan and dependency audit](Sandbox.5D-plan.md) `c64cbea` · Implementation `d08e5f1` · [Evidence](evidence/sandbox.5d/) · [Lab instructions](Thermal-QuickStart.md#inspect-air-to-heat-transfers)

**Keep D2 for adaptive research.** The 24-second predictive replay took 2.91–3.01 ms including preparation, a 13.6–14.6% reduction across three stable Release processes. The 128 m channel needed 975 directed thermal relationships after one second. The expanded adapter had 22,354 meter faces. Retained air and adapter storage fell by 1,677,024 B (89.6%). When heat needed every meter face, D2 still generated every face and ordering them cost time. Keep D0 for this case. No default changed.

![Opening, 3.2 seconds into the selective demonstration](evidence/sandbox.5d/D2-open.png)

## Starting point and design decision

Accept [5C-L](Sandbox.5C-L.md) at `73a0312` including the limits on locality and policy. Keep predictive L0. L1 preserved decisions bitwise, reduced discovery probes about 96%, maintenance about 60–63% and replay time 11.2–11.6%, while live thermal storage rose from 1.73 to 3.81 MB. Global ordering, packing and stability scans remained. Park L2 after only 811 of 1,367,823 prediction evaluations avoided and costly dirty-neighbor work. L3 remains a cheaper gameplay candidate. Its original move passed and other seams and regional totals failed. L0 also missed some broader gates. The prediction estimate assumes concentrated incoming power. In 120 of 126 splits no face had a majority and the median largest share was 8.8%. Leave concentration-aware prediction, implicit regular links, temporal refinement and approximate activity to future studies.

**Preserve spatial economy across operations** is a proposed [design refinement](../SPATIALLAB_DESIGN_REFERENCE.md). Count what the next owner actually needs, including temporary expansion, retained history and remapping. Evidence here is limited to aligned supports, a fixed 1 m air contract and specific requests.

| Lane | Producer observation | Consumer work and invalidation |
|---|---|---|
| D0 | Existing [5B](Sandbox.5B.md) lift, meter imbalance and active list | Existing dense copy or [5C](Sandbox.5C.md) addressed routes. Revisit all on topology changes |
| D1 | Retain corrected signed tiles, including zero rates | Direct where no coarse air block contains finer heat. Otherwise privately run the entire reference lift on every affected binding. Never repeat global projection on a heat split |
| D2 | Same rates, plus incident edge lookup for coarse blocks | Visit retained tiles. Use the shared aggregate if both sides permit. Divide by actual subface area for a finer side. Reproduce interpolation and the bounded internal correction in one reusable brick per binding. Discard scratch after mapping |
| D3 | Same as D2 | In heat only, cache addressed node references. Gather updates surviving slots. Discard detached children and split parents before remapping. Clear on changed flow or geometry. Still emit and pack streams |

[Producer](../fixtures/Scaling/PortMovement.cs) · [Adapters](../fixtures/Scaling/PortConsumer.cs) · [Heat mapping](../src/Spatial.Thermal/RoomSupply.cs) · [Time integration](../src/Spatial.Thermal/RoomAdvance.cs)

Air owns movement, heat owns joules. Rates are signed m³/s at unit strength. A negative rate exchanges donor and recipient. Outward ports share the existing exterior reservoir. Group only like-directed coarse endpoints with the same frozen donor and receiver state. The impact sum then has a common absolute temperature difference. A same-owner face already disappears before D0 prediction and outgoing stability. Its two endpoint energies share one owner. Keep its underlying support for the next split. Distinct fine donors, aperture tiles and reverse streams survive until their quantities can be evaluated. Use actual outgoing rate and conduction limits after each remap. No submeter air detail is inferred. D2 assumes that an aligned 4 m heat subdivision makes **all** its 1 m children available. Irregular cuts would need a different support test.

## How much information survives?

[Structural cases](evidence/sandbox.5d/transferChecks.json) · [Demand table](evidence/sandbox.5d/demand.csv) · [Fresh integrated replay](evidence/sandbox.5d/transferAir1.json)

| Fixture | Air volumes / connections | Heat volumes | Possible / active fine | Internal / combinable | Directed pairs | D2 direct / divided tiles / bricks |
|---|---:|---:|---:|---:|---:|---:|
| Two aligned blocks | 2 / 3 | 2 | 336 / 144 | 96 / 45 | 3 | 3 / 0 / 0 |
| Refined receiver | 2 / 3 | 65 | 336 / 144 | 48 / 15 | 81 | 1 / 2 / 1 |
| Fine air, coarse heat | 128 / 336 | 2 | 336 / 144 | 96 / 45 | 3 | 0 / 0 / 0 |
| Counterflow, either sign | 128 / 336 | 2 | 336 / 4 | 2 / 0 | 2 | 0 / 0 / 0 |
| 32 m at 1 s | 536 / 1,471 | 347 | 5,458 / 5,458 | 3,888 / 787 | 783 | 45 / 0 / 0 |
| 64 m at 1 s | 568 / 1,535 | 379 | 11,090 / 11,090 | 8,496 / 1,747 | 847 | 109 / 0 / 0 |
| 128 m at 1 s | 632 / 1,663 | 443 | 22,354 / 22,354 | 17,712 / 3,667 | 975 | 237 / 0 / 0 |
| Moving 32 m at 24 s | 536 / 1,471 | 599 | 5,458 / 5,458 | 3,312 / 612 | 1,534 | 38 / 7 / 3 |

The first throughflow has one interior exchange and two ports. The refined receiver takes 16 incoming, 48 active internal and 16 outgoing faces plus one coarse inlet upstream. All 144 internal candidates were evaluated in that brick. A later sample warmed the second interior layer. Uniform retreat restored three streams. Fine air can still need 144 reads before reduction to three directed pairs. Opposing 1 m³/s streams with zero net volume moved 15,000 J at 50/20 °C over 0.5 s in both orientations. The three length rows use a stationary near-opening source. The moving source starts farther upstream and already needs 800 pairs at 1 s. Eight opposed pairs survived on each stationary channel and three on the final moving channel. These are sufficient directed pairs for these states, without a claim of a universal information minimum.

Possible counts are open geometric meter interfaces including ports. Active counts exclude zero Q. Internal plus redundant like-direction contributions plus directed pairs equals D0 active. In the CSV the last work columns accumulate across bindings. The table above gives the current mapping, obtained by differencing successive counts when needed. D0 has no streaming callbacks, so zero callback counters there mean use the expanded count and stream columns. The stopped sealed case has two disconnected components and zero active transfers. Unknown coverage, stale maps, incompatible sealed forcing and excessive requested resolution were rejected. The still case matched conduction exactly. Historical observations survived edits.

**Repeated mapping.** The moving channel ran 82 substeps and five bindings with a single 705-sample producer. Thermal changes caused zero new wind samples, zero global projections and zero producer geometry rebuilds. D0 retained 5,458 faces and visited 27,290 routes in mapping plus the initial validation pass. D1's four whole-lift fallbacks produced 21,832 meter faces plus the initial 1,471 compatible emissions. D2 emitted 9,155 rates across all five maps, including 201 direct, 7,130 native fine, 384 divided and 1,440 internal. Ten brick corrections were required. D2 retained zero lifted meter records upstream and 1,534 final streams versus D0's 2,146 at the last state. Every remap still visits the producer supports and heat owners.

## Numerical checks

[Accuracy](evidence/sandbox.5d/accuracy.csv) · [Second replay](evidence/sandbox.5d/transferAir2.json) · [Independent reader](evidence/sandbox.5d/transferReader.json)

* The 30 kJ pulse plus a 3 kW source for exactly 1 s ran east to 4 s, reversed to 8 s and stopped with reclosure through 10 s. Four .05 s steps per observation. Dense active face order, endpoints and rate bits agreed, and every observed cell matched D0 with zero temperature difference. The separate fine-air control differed by 0.02667 K locally, 0.02633 K at peak, 0.03818 m in centroid, zero observed arrival time, 0.165% downstream and 3.23% by absolute aperture energy. The small-energy gate saw zero absolute difference. Peak independent pulse ledger discrepancy was 1.53e−10 J.
* Uniform 50 °C with inflow matched over 60 s. Maximum drift 9.36e−8 K, reference shift 8.49e−8 K between 20 and −273.15 °C. Independent ledger error reached 1.04e−5 J on the absolute-reference run, inside the scale-dependent gate. No accepted solid crossing. All tested local residuals met 1e−9 m³/s. The largest stationary channel residual was 4.23e−11 m³/s or less.
* Predictive L0 used 800 W, movement at 6 s, removal at 12 s and strengths 1, 2 and 0.5 over three 8 s legs. Discrete events, thermal support, steps and endpoint sets agreed. Max directed rate, finite limit and substep differences were zero. Max temperature difference was 3.56e−15 K and energy difference 2.17e−12 J or less. Regrouping is numerically equivalent within the frozen bounds. A general bitwise result is unsupported. A separate 27 °C uniform run demonstrated condensation. No claim that the active trajectory returned to baseline.
* D3 qualified after median repeat mapping shares of 56.8/53.6% for D1 and 32.4/29.9% for D2 in two prepared, instrumented replays. 3,833 of 4,858 directed pairs shared addresses and widths across successive changed publications. The gate was 15% and half unchanged. Reuse was assessed at publication boundaries. D3 had 17,141 hits and 1,129 misses in the adaptive check. A separate four-cycle split and merge test verified invalidation, reversal, closure and retained old access.

## Complete cost and selection

[Per-worker timings](evidence/sandbox.5d/timing.csv) · [Drift and duplicate gates](evidence/sandbox.5d/gate.csv) · [Worker 1](evidence/sandbox.5d/transferTime1.json) · [Worker 2](evidence/sandbox.5d/transferTime2.json) · [Worker 3](evidence/sandbox.5d/transferTime3.json)

Scalar Release on one [Ryzen 7 7800X3D](evidence/sandbox.5d/cpu.json), [Windows and .NET](evidence/sandbox.5d/dotnet.txt), workstation GC. Five rotated and reversed windows targeting 100 ms each after 4–20 warm-ups per lane. Last three warm trials within 15% in every lane. Timings below are process medians in ms per entire replay. R duplicates D0. Stable comparisons require the first and last two window means within 20% in the candidate and both controls. Require savings above the greater of 10% and twice the duplicate gap in all three stable workers. The floor was 10% throughout. No noisy trial was repeated.

| Replay | D0 | R | D1 | D2 | D3 |
|---|---:|---:|---:|---:|---:|
| A predictive, worker 1 | 3.436 | 3.378 | 3.916 | 2.970 | 3.099 |
| A predictive, worker 2 | 3.386 | 3.367 | 3.657 | 2.912 | 2.997 |
| A predictive, worker 3 | 3.518 | 3.546 | 3.978 | 3.006 | 3.083 |
| P meter pulse, worker 1 | 2.926 | 2.953 | 2.964 | 3.157 | — |
| P meter pulse, worker 2 | 2.893 | 2.871 | 2.867 | 3.135 | — |
| P meter pulse, worker 3 | 2.921 | 2.907 | 2.960 | 3.137 | — |

![Complete adaptive replay](evidence/sandbox.5d/replay.svg)

* **A, supported D2.** Setup including binding fell from 1.009–1.069 to 0.650–0.680 ms (35.6–37.2%). Median post-setup work fell from 2.367–2.474 to 2.263–2.344 ms. Most benefit came before the first update. Actual synchronous advance per one-second request including internal remaps was 91–96 µs for D0 and 87–90 µs for D2. Total D2 elapsed was 0.121–0.125 ms per simulated second, process CPU 0.115–0.130 ms/s. Dividing by 60 gives about 2.0–2.1 µs illustrative elapsed, with no per-frame guarantee. First trial by lane ranged from 9.89 to 85.0 ms for A0 and 7.12 to 12.32 ms for A2. Shared initialization makes those order-sensitive. Worst timed D2 operation reached 7.73 ms. Allocation fell from 2,446,504 to 1,815,544 B per replay. Across each worker's five windows, A0 saw 23–24 generation-2 collections and A2 saw zero. Total pauses fell from 5.83–7.17 to 0.59–0.63 ms per set of windows. LOH sizes describe the last GC. They do not isolate peak storage by lane.
* **A, park D3.** Each worker took 0.077–0.129 ms longer than D2 and allocated 131,264 B more per replay. The 1 s stationary live comparison added 33,216 B including history. D1 paid the whole fallback repeatedly and allocated 3,918,952 B. Its worker 1 drift was −24.8%. Diagnostic four-fallback construction medians were 1.572 and 1.164 ms per replay, nested inside remapping. Instrumented repeat shares include tracing, JIT and different timing boundaries. Do not subtract their absolute times from canonical totals.
* **P, no speed claim.** Every 1 m face was demanded. Elapsed increased by 0.215–0.242 ms for D2 even as allocations fell from 4,230,160 to 2,639,840 B. D2 reversal took 0.886–0.895 ms, reclosure to valid rates 0.219–0.223 ms and the slowest closure 1.44 ms. Per .2 s request advance averaged about 20–21 µs. Worker 2's duplicate, D1 and D2 drifted by 47–55%. Setup includes initial source registration. Reversal and closure are nested in post-setup time. Canonical runs retain lightweight producer phase stamps and counters. They omit per-event audits, diagnostic remap probes, reader visualization, forced collections and room phase tracing.
* **Unchanged support.** S, M and L respectively use 1, 10 and 100 requests of .1 s. All have exactly one initial binding, a constant heater, point lookup and regional read per publication. D2 totals by worker were 0.658/0.667/0.655, 0.731/0.730/0.736 and 1.521/1.513/1.569 ms. D0 took 1.058/0.995/1.025, 1.129/1.088/1.125 and 2.069/2.033/2.172 ms. S and M were inconclusive under drift (worker 2 S0, worker 3 S2, M0, MR and M1). L passed for both D1 and D2. D2 saved 25.6–27.8%, with 0.467–0.513 ms in 100 advances versus 0.680–0.774 ms for D0. D1 and D2 have equivalent mapped work when no reconstruction is needed.
* **Break-even unresolved.** D2 was ahead of D0 at every unchanged demand count and in the moving replay. In P the ordering reversed as support became fully detailed. This brackets different workloads, without isolating a demand percentage or crossing count. No interpolation or extrapolation qualifies as a measured crossover.

## Scaling, allocation and storage

[Live ownership and payloads](evidence/sandbox.5d/memory.csv) · [Phase costs](evidence/sandbox.5d/extent.csv) · [First process](evidence/sandbox.5d/transferMemory1.json) · [Second process](evidence/sandbox.5d/transferMemory2.json)

The two scaling processes used a 2 s warm-up, nine rotated windows with four operational replays or 96 circulation replays each. Forced collections occurred separately around live object groups. Both returned these same totals in bytes. Complete includes one additional immutable thermal view. Upstream below excludes the separately rooted geometry and ambient flow fixture. Historical totals used a different live boundary. Use the fresh D0 deltas.

| Length | D0 upstream | D1 upstream | D2 upstream | D2 saved | Complete D0 → D2 | Allocation per whole trial D0 → D2, worker 1 |
|---|---:|---:|---:|---:|---:|---:|
| 32 m | 482,968 | 98,736 | 112,696 | 370,272 (76.7%) | 616,856 → 230,200 | 1,275,112 → 604,584 |
| 64 m | 946,200 | 125,744 | 140,344 | 805,856 (85.2%) | 1,139,040 → 284,032 | 2,101,800 → 694,064 |
| 128 m | 1,872,664 | 179,760 | 195,640 | 1,677,024 (89.6%) | 2,148,408 → 356,696 | 3,749,544 → 873,224 |

**128 m accounting.** 6,272 B for the published scene root including occupancy and ambient input. D2 adds 195,336 B producer and 304 B adapter, 118,064 B active heat including mapped streams and 36,720 B history. Approximate managed live deltas can shift a few bytes between groups. Wind payload 71,104 B, full meter owner 32,768 B, allocated leaf slots 20,480 B and solved movement 69,048 B are nested payloads. Movement is 1,663 × 32 plus 4 × (632 + 2 × 1,663) for heads and two adjacency slots per edge. The latter cost 15,832 B even for predominantly fine edges. The D2 stream list retained 16,384 B of slots versus D0's 131,072 B. The D0 imbalance used 65,536 B, its 32,768 face slots 786,432 B and the adapter's 22,354 addressed routes 894,160 B. D2 had no such buffers. The active D0 face plus copied route costs 24 + 40 B before spare capacity. D2 upstream averaged 310 B per air volume or 118 B per connection. Heat averaged 267 B per resident leaf and complete storage 366 B per directed pair. These are alternative denominators. The CSV also gives normalized cost per expanded face for lanes without actual expansion.

**Transient work.** Wind reported 135,168 B temporary at 128 m. Projection vector and component array payload is 49 B per unknown plus 24 B per solved edge, in addition to growing link and tile lists. D0 lift uses 24 B per domain site plus 8 B per west-plane site before local correction. D1 fallback reconstructs temporary tiles and edges as well as that scratch and expanded list. D2 uses 5,888 B of reusable brick arrays (304 doubles and 144 links) when needed, plus 49 × 64 B per local correction for solver arrays. The per-map directed grouping dictionary, callbacks, growth, source work and publication are charged in trial allocations. The payloads estimate individual live arrays. Their simultaneous process peak was not measured. Active heat still retains nodes, contacts and capacity high-water marks. Dense consumers retain their own final array and transient outgoing limits, and D2 sorts the occupied prefix to preserve arithmetic order.

**Operational scaling is not flat.** D2 total medians, first/second process, were 0.842/0.831, 1.052/1.053 and 1.354/1.356 ms. D0 took 1.215/1.330, 1.953/1.999 and 3.103/3.162 ms. At 128 m D2 still spent about 0.71 ms in projection, 0.21 ms in wind, 0.10 ms in partition and ports, 0.007 ms retaining movement and 0.22 ms advancing. Changing length can change the physical solution. The extra optional 256 m physical channel was omitted. Evidence covers three physical lengths and three unrelated extents.

**Unrelated extent passes only for the isolated interior.** A prescribed four-face closed circulation in a fixed 8 × 4 × 4 m air patch drove an implicit homogeneous thermal extension of 128, 256 or 512 m. Same 192 observed heat volumes, ten calls, zero exterior energy and identical observation demand. The background guard admitted roots only as needed. No remote boundary work or extra external ports. D2 complete live storage was 84,352 B at every length, with 0.160–0.168 ms total and 0.138–0.145 ms advance across both processes. All lanes met 10% per doubling. D0 was smaller at 71,624 B because four active faces were cheaper than retaining 336 potential connections. This test holds the air solve fixed. Full A1 construction still visits meter sites, ownership indexes all sites, global projection visits every connected component, and mapping, stability, update and publication still scan represented supports. A sparse camera alone cannot eliminate these costs.

## Workshop

[Stage costs](evidence/sandbox.5d/workshop.csv) · [Workshop and D3 checks](evidence/sandbox.5d/transferShop.json)

One matched 64 × 32 × 64 m workshop per method, adjustable ends, other windows preserved. Each stage ran ten .2 s observations with matched substeps. Closed heating at 5 kW, opening, reversal, then heater removal and closure. Closed stages still prepared an adjustable solution but applied speed zero. Signed doorway rates were 0, +22.189, −11.073 and 0 m³/s in each lane. These are different boundary conditions from the fixed channel. All four dense mappings matched D0 bitwise and stage-end temperature differences were zero.

| Reversal in ms | Wind | Partition + ports | Projection | Lift or retain | Bind | Valid | Whole stage |
|---|---:|---:|---:|---:|---:|---:|---:|
| D0 | 6.17 | 2.11 | 81.88 | 6.47 | 4.90 | 101.54 | 160.12 |
| D1 | 9.59 | 3.80 | 79.31 | 0.36 | 11.54 | 104.61 | 163.63 |
| D2 | 6.29 | 3.03 | 78.38 | 0.84 | 16.33 | 104.87 | 163.37 |

Of D2 binding, 2.32 ms was local brick fill including 1.52 ms for 280 corrections, and 9.82 ms was ordering. The other 4.19 ms includes emission, validation and stability. D0 combines correction and expansion. D1's lift was 8.72 ms inside binding. All 1,145 coarse bricks were visited, 3,120 tiles divided and 49,063 native fine faces used. Every active face required its own meter mapping, including exterior faces. Final array 263,863 × 24 B. Whole-stage allocation went from 84,355,840 to 31,972,848 B. Projection still dominates the later stages. Early stages include cold code and editing, with D2 first binding alone reaching 93 ms. This is a single diagnostic without a speed verdict.

## Independent consumption and decisions

A standalone diagnostic read the same movement with coarse, mixed and all-meter addresses. It applied a frozen address-dependent passive scalar for .001 s, including an explicit exterior account. D2 reconstructed 0, 4 and 23 bricks respectively. The maximum scalar change difference from D0 was below 1e−18 and D2 closure error below 1e−17. The mixed diagnostic uses coarse bins outside the selected strip, even where only some sites contain air. This verifies signed accounting, without qualifying a constitutive volume or a persistent density field.

A consumer needs the half-open lattice and domain, geometry publication, valid axis, port policy, strength interval and supported pitch. It can read a signed rate, tile support and adjacent air owners, request local detail and resolve its own donor/receiver addresses. It owns the transported quantity, reservoir values, stability, source lifetime, history and cadence. Global solve vectors, wind pages, local correction and reverse indexing stay private. Prepared rates are fixed for an observation. Replacing geometry or changing directional support withdraws the mapping. Consumers must acquire compatible publications and rebind before advancing. A retained prior observation remains readable with its own geometry. The lab uses a synchronous single writer, internal read-only conventions and caller-controlled timing. It provides no general scheduler, transactional multi-field publication or concurrent-writer guarantee.

| Research question | Disposition |
|---|---|
| 1. How many faces carry distinct information? | **Supported for these requests.** 783/847/975 directed pairs after 1 s at 32/64/128 m. 1,534 after the moving replay. All 5,458 active faces under full meter demand. |
| 2. Can compatible transfers stay coarse? | **Supported.** One through tile, one directed interior transfer. |
| 3. Can reconstruction stay local? | **Supported for aligned 4/1 m.** One refined receiver needed one brick. Global scans remain. |
| 4. Are the physical and numerical gates preserved? | **Supported in tested bounds.** Dense rate bits and discrete decisions agree. Regrouped heat has small rounding differences. |
| 5. Does preparation and storage improve? | **Supported for adaptive demand.** Full detail and sparse motion show limitations. |
| 6. Does repeated consumption become cheaper? | **Supported at 100 unchanged requests.** Adaptive post-setup savings are smaller. Fallback can erase them. |
| 7. Is a break-even identified? | **Inconclusive.** No count crossing in the sweep. |
| 8. Is the complete workload materially faster? | **Supported for D2 predictive and long unchanged demand.** No general claim for pulse or workshop. |
| 9. Does unrelated extent cease to matter? | **Unsupported end to end.** Isolated known background passes. Meter indexing, full wind sweep, global solve and consumer scans remain. |
| 10. Does D3 earn retention? | **Unsupported.** High hits did not repay lookup and maintenance. |
| 11. Could a separate smoke owner use the rates? | **Supported as a read pattern.** Density accuracy, lifetime and independent cadence remain untested. |
| 12. Smallest useful next test? | **Proposed only.** One finite emission at the opening, published heat as a read-only input, two fixed consumer pitches, D0 versus D2, independent mass and boundary ledgers, closure, reversal and stale rejection. |

See [transport network dispositions](ENVIRONMENTAL_TRANSPORT_NETWORK.md#what-5d-establishes). Sandbox.6 needs separate authorization. No smoke, buoyancy, feedback, graph, weather, lighting or parallel work began.

## Reproduction and limits

Run from the repository root into a fresh folder on a configured host.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox5D.ps1 -Phase All -Output artifacts/replay-5d
```

For table regeneration alone, build the sample in Release, copy the evidence JSON files into a new folder and run the same command with that folder and `-Phase Report`. The seven CSVs and one SVG reproduced byte for byte. [Build](evidence/sandbox.5d/build.txt) · [Viewer](evidence/sandbox.5d/viewer.txt) · [Scaling gates](evidence/sandbox.5d/verify.txt) · [Historical regressions](evidence/sandbox.5d/regression.txt) · [Verification record](evidence/sandbox.5d/verification.txt)

* 176/176 Release groups, independent integrations, previous thermal and wind checks through G2, 5A, 5B, 5C and 5C-L exactness and churn passed. The fresh 5B pulse rows matched after excluding times. Its archived file also contains the [earlier stimulus failure](Sandbox.5B-control-note.md), absent from the corrected replay. Existing 5B opening output matched the archive. Historical regression runs are separate from the 5D script.
* [Headless](evidence/sandbox.5d/headless.json) and [rendered](evidence/sandbox.5d/rendered.json) matched byte for byte over 12 observations and both exited zero. This closed-start moving-heater demonstration is separate from both canonical replays. The view projects a single horizontal slice and inspects a separately instrumented read.
* Four targeted launches including headless. [First attempt](evidence/sandbox.5d/attempt1.log) failed with invalid air sampling. The two-block fixture needed local cross-axis origin −4 for the positive-X wind frame. No gate changed. The corrected structural and independent-reader launches passed 134 and 48 checks. Three integrated processes including workshop, three canonical timing processes, two scaling processes and one rendered launch. Largest recorded console worker peak 325,599,232 B. Budget checks are sampled, with no process-wide peak telemetry for the viewer. No extra benchmarking. Historical regressions, builds and report replay are separate.
* Implementation revision identifies the assembled, verified source. Evidence was collected incrementally. The first integrated pair determined the conditional gate before D3. The timing runs preceded the isolated background fixture and reporting additions. The latter added a background validation branch and factored out scene creation. The measured numerical paths and thresholds were preserved. Recorded cold times include shared initialization. The hardware, JIT, GC, fixture and publication demand constrain all elapsed conclusions.
