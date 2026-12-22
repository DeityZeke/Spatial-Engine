# EF.2G · Material in transit

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

18 December 2026 · [Interactive dashboard](evidence/ef.2g/visual.html) · [Reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Transit/README.md) · [Frozen plan and technical references](EF.2G-plan.md) · [Evidence](evidence/ef.2g)

**Keep ordered displacement for filled paths. Keep the detailed reference for local room decisions.** Feature sent smoke through the lower half of the opening too readily. Changing the entry profile recovered 9.2 seconds of a 33.9 second error. Four persistent stages recovered another 4.7 seconds on that profile. The result still arrived 20 seconds early, failed the consumer gates and overshot on a taller room. A blanket delay would hide a movement error.

The filled pipe gave a much stronger answer. Three ordered runs held a pulse through an hour of inactivity. A 100 m path carrying 1,000 L at 10 L/s discharged existing fluid immediately and delivered the first marked fluid after 100 seconds of movement. Reversal returned the pulse to the inlet. One mixed tank got the mean time right while losing this distinction.

## Original pair

[Quality](evidence/ef.2g/quality.csv) · [Time series](evidence/ef.2g/room.csv) · [Timing](evidence/ef.2g/runtime-median.csv)

Each room is 3 × 2.5 × 2 m. Apply 1,200 W over 5–85 s. Inject one passive unit/s during 20–30 s. Open at 35 s, narrow at 55, seal at 70 and reopen at 100. Solve at 10 Hz for 180 s. Arrival here means 0.1 unit in the specified support. Error is absolute lower timing error. Recovery uses Feature as the common denominator. Times are ordinary medians in milliseconds per replay. Complete includes construction, 180 publications and 92,160 reads. Bytes are retained numerical array capacity including scratch.

| Model | All B s | Lower B s | Error s | Recovered | Advance ms | Complete ms | Bytes |
|---|---:|---:|---:|---:|---:|---:|---:|
| Tuned detailed | 41.3 | 76.4 | 0 | reference | 310.417 | 319.063 | 493,824 |
| Floor compartment | 37.1 | 48.6 | 27.8 | 18.0% | 0.112 | 1.387 | 64 |
| Feature | 37.8 | 42.5 | 33.9 | 0 | 1.282 | 4.652 | 640 |
| Profile | 37.6 | 51.7 | 24.7 | 27.1% | 1.593 | 5.401 | 1,152 |
| Staged | 38.2 | 56.4 | 20.0 | 41.0% | 4.844 | 14.005 | 1,536 |

### Where the discrepancy begins

[Aligned boxes](evidence/ef.2g/regions.csv) · [Inventories](evidence/ef.2g/zones.csv) · [Door ledger](evidence/ef.2g/door.csv)

Integrate native inventories over the same supports, splitting at half-height and quarter heights. Source is the bottom quarter of the source-side half of A. Rise covers its middle half vertically. Approach is the upper near-door half of A. Far is the far half of B, descent its middle half vertically and return the near lower quarter of B. All span full depth. Supports overlap. These are Eulerian observations, unsuitable for adding into one residence time.

| Threshold time s | Source | Rise | Upper A | Approach | All B | Upper B | Far B | Descent | Lower B | Return |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Tuned | 20.2 | 21.8 | 23.3 | 28.3 | 41.3 | 41.3 | 58.2 | 62.4 | 76.4 | 106.5 |
| Feature | 20.2 | 21.1 | 22.4 | 25.4 | 37.8 | 38.2 | 46.6 | 48.8 | 42.5 | 42.6 |

The first gap beyond the frozen 3 s tolerance is at entry into B. Approach misses by 2.9 s. Both detect B at 35.1 s. At 42.5 s Tuned has 0.1743 units in B and 0.00485 in its lower half. Feature has 0.5183 and 0.10018. Gross forward air at that instant is 0.0817 versus 0.1509 m³/s. The simplified return speed at 42 s is −0.592 versus −0.175 m/s. The two flows already differ substantially.

Lower detection at 1e−8, then 0.01, 0.1 and 0.5 occurs at **35.6 / 44.1 / 76.4 / 107.6** versus **35.1 / 37.0 / 42.5 / 61.0**. Lower 10/50/90% of each model's own peak occurs at 89.8/119/137 versus 49.7/108.7/147.7. Integrated lower mean concentration is 20.38 versus 24.48 unit·s/m³. Layers and Hybrid cross 0.1 at 40.0 and 40.8. A constant time shift cannot reproduce this shape.

Of Feature's 0.10018 at threshold, **0.09722** is cumulative direct injection below 1.25 m, with +0.00296 from net redistribution including return. Gross direct entry measures cumulative input. Individual molecules are untagged. At closure the corresponding direct amounts are 0.08046 Tuned and 0.61236 Feature. Tuned holds just 0.07793 in lower B. It crosses 0.1 through redistribution 6.4 seconds into closure, with zero additional doorway flux.

### Controlled attribution

[Thirteen replays](evidence/ef.2g/isolation.csv) prescribe only the incoming passive history on an isolated B. Hold each receiver's own internal motion, temperature and return coefficients. Debit its actual return concentration. Both self-replays reproduce native total and lower inventories each step. Pair each step's total with the other profile normalized to unit sum, falling back to the supplying shape if empty. These one-way diagnostics have no speed claim.

| Gross incoming smoke history / vertical and depth profile | Tuned B lower s | Feature B lower s |
|---|---:|---:|
| Tuned / Tuned | 76.4 | 53.8 |
| Feature / Feature | 41.2 | 42.5 |
| Tuned / Feature | 45.1 | 46.3 |
| Feature / Tuned | 74.2 | 52.4 |

* **Entry profile and circulation interact.** With detailed B, swapping only the detailed profile for Feature at fixed detailed totals advances arrival 31.3 s. Swapping totals alone advances it 2.2 s. With Feature B, restoring the entire detailed input recovers 11.3 s and leaves 22.6 s. Restoring its spatial shape alone recovers 9.9 s. The residual includes circulation, support and mixing differences.
* **Mixing.** Suppressing the explicit symmetric entrainment in Feature B changes 42.5 to 42.5. Moving the low input to the first upper band changes it to 52.5, or 52.4 without entrainment. This bounds that term on this fixture. Within-section homogenization and numerical diffusion remain coupled to movement.
* **Movement.** Suppressing internal advection alone gives 43.1. With upper-only entry and no internal advection the threshold is never reached. Disabling a term is a sensitivity test. It changes the consistency of the carrier model.
* **Availability.** At the modified profile, four stages add 4.7 s (13.9% of the original gap). This measures the intervention, including its dispersion and return feedback. The diagnostics do not support additive causal percentages or a unique delay attributable to missing travel distance.

## Environmental candidates and transfer

[Freeze](EF.2G-plan.md#environmental-freeze-after-361f452-and-78fced2) · [Implementation](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Transit/Rooms.cs) · [Held cases](evidence/ef.2g/held.csv) · [Held traces](evidence/ef.2g/heldTrace.csv)

Profile preserves Feature's carrier driver and thermal state. For passive movement it shifts the neutral plane from 1 m to min(H/2, 1.5 m), integrating both doorway branches and adjacent vertical redistribution. Staged uses the same passive flow. Each section owns four equal serial inventories. Old final-stage concentration supplies all outgoing branches. New material enters stage one. A stage transfers the fraction Q Δt / (V/4), using local total outward volume rate including entrainment. Movement follows current links. There is no fitted travel clock. All stages count once toward section concentration. The published aggregate mirrors them. At 56 s, 2.458 units reside in terminal stages and 7.542 in earlier stages. A terminal stage only supplies its finite current outflow.

The driver still computes its original passive update as discarded scratch. Both variants pay that cost. Every step checks the preserved Feature motion and temperatures. The reconstructed passive velocity can differ locally from the published driver velocity. Serial age within a section supplies no unique subcell position and cannot invert a circulation history on reversal.

| Original | Air each way m³ | Net heat J | Smoke → | Smoke ← | Net | Max upper error | Moving smoke dose |
|---|---:|---:|---:|---:|---:|---:|---:|
| Tuned | 10.182 | 43,594 | 6.141 | 1.050 | 5.092 | 0 | 165.28 |
| Feature | 14.153 | 43,607 | 7.161 | 2.191 | 4.971 | 3.378 | 49.89 |
| Profile | 14.153 | 43,607 | 7.245 | 2.123 | 5.122 | 3.384 | 50.98 |
| Staged | 14.153 | 43,607 | 7.383 | 2.116 | 5.267 | 2.945 | 50.51 |

Equal opposite air volumes carried different heat and smoke. Keep signed branches with height-dependent composition where the exit samples layers. A zero net carrier scalar would erase exchange. The doorway here has zero internal path length. Narrowing changes the coefficients immediately and closure prohibits transfer while leaving both rooms' inventory intact. Only a finite bridging volume needs its own contents.

Staged reduced local smoke MAE 0.1551 → 0.1437. Maximum room mean temperature error remained 0.204 K. Gross air was 39% high, maximum inventory error 0.5025 and upper error 2.945 against limits 0.5 and 1. Avoidance onset was 70.5 vs 105.9 s with 354 false positives. Fixed thermal dose was 577.69 vs 683.21, with the combined thermal gate failing. The moving tracer RMS path error was 3.50 m against 0.5. The previous [consumer gates](EF.2E-plan.md) remain binding. Neither variant clears the regional, avoidance, thermal, visual or transport gates on the pair. The independent liner development case moves far-low 29.6 → 34.6 vs 47 s but worsens ceiling arrival 25.5 → 29.4 vs 24.9.

| Held change | Tuned lower s | Feature | Profile | Staged | Staged recovery | All B Tuned / Staged s |
|---|---:|---:|---:|---:|---:|---:|
| 600 W | 111.7 | 46.2 | 57.6 | 64.4 | 27.8% | 45.8 / 39.9 |
| Source x = 2 m | 69.7 | 40.1 | 50.5 | 54.0 | 47.0% | 38.0 / 36.6 |
| 3 m ceiling | 51.0 | 41.4 | 55.1 | 59.7 | 9.4% | 45.0 / 39.1 |
| 0.5 m when open | 93.6 | 47.6 | 58.1 | 62.3 | 32.0% | 42.9 / 39.6 |
| Heater reversal | 46.7 | 33.8 | 42.2 | 43.2 | 72.9% | 32.8 / 28.8 |

No refit. Both reduce absolute lower error against Feature on all five. Neither passes transport on any. The taller room reverses the expected change relative to canonical for both candidates. They reverse the upper flow at 57.1 vs 68.3 s with 110 wrong significant signs. Keep explicit movement validation. Local temperature agreement or nearly correct net mass alone is insufficient.

## Straight transport and independent cadence

[Duct measurements](evidence/ef.2g/duct.csv) · [Pulse histories](evidence/ef.2g/pulse.csv) · [Column and controls](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Transit/Duct.cs)

For a filled, constant-area path with prescribed through-flow, V = A L, u = Q/A and nominal transit = V/Q. Interpret the 0.05/0.1/0.4/4 L tests as A = 0.001 m² and L = 0.05/0.1/0.4/4 m at 1 L/s. A 0.1 s tick covers 0.1 L. The independent Exact queue advances in 0.025 L quanta, reversing orientation on sign change. All test edges and displacements align to these quanta. Plug keeps ordered runs in volume coordinates, takes from the downstream end and fills from upstream. Excess beyond capacity passes through. Progress follows signed movement with boundary events in order. Net displacement alone cannot recover expelled contents.

A 1 s pulse at 4 L gives the following results at 0.1 s. Front is the start of the first output bin above 1e−10 marked litres, percentiles use bin ends. Mean includes the pulse's 0.5 s input centroid. The mixed tail is truncated at 40 s and residual material stays owned.

| Model | Front s | p10 / p50 / p90 s | Mean s | SD s | Peak fraction | Payload B |
|---|---:|---|---:|---:|---:|---:|
| Exact / Plug | 4 | 4.1 / 4.5 / 4.9 | 4.50 | 0.287 | 1 | 1,280 / 64 |
| Mixed | 0.1 | 1.0 / 3.3 / 9.7 | 4.498 | 3.951 | .224 | 8 |
| Series2 | 0.2 | 1.7 / 3.9 / 8.2 | 4.50 | 2.772 | .187 | 16 |
| Series4 | 0.4 | 2.4 / 4.2 / 7.1 | 4.50 | 1.919 | .233 | 32 |
| Series8 | 0.8 | 3.0 / 4.4 / 6.3 | 4.50 | 1.297 | .324 | 64 |
| Series16 | 1.6 | 3.5 / 4.5 / 5.6 | 4.50 | .826 | .493 | 128 |

Plug matched the quantum control in all 23 settings within the frozen tolerances, including half-tick crossing (first output in [0,0.1), centroid 0.55). At steady injection the 4 L column delivered 36 of 40 marked litres and retained 4. Doubling flow at 1 s moved the front to 2.5 s. Stopping over [1.5,5.5) moved it to 8 s. Reversing at 2 s returned it to the inlet at 3 s. No elapsed-time expiry. A consumer collected accumulated discharge every fourth tick, preserving pending amounts independently of source transitions. The follow-up compared one 5 L displacement to ten 0.5 L moves with constant input. It preserves integrated delivery, without reconstructing arrival timestamps.

Series uses the old donor and microsteps to cap displacement at half a compartment. At steps 0.025/0.05/0.1/0.2 s the Series8 pulse SD was 1.408/1.372/1.297/1.131 s with instrumented 3.66/1.85/0.92/0.47 µs per simulated second. Its front moved 0.275 → 1.6 s. Plug stayed at 4 s (4.98/1.88/1.11/0.48 µs per simulated second). These are short diagnostics including per-operation clock effects. Apparent sharpening with larger explicit steps depends on the displacement fraction. Retain [EF.2E's fine momentum failure](EF.2E.md) at 0.2 s. No extension of the room stability range.

### Sustained serial movement

[Every outlet](evidence/ef.2g/chain.csv) receives a prescribed 1.25 L/s through 4 L regions with an inlet pulse lasting 0.8 s. Each prefix is a valid shorter chain because there is no downstream feedback. Each face passes its output over the same tick to the next inlet. The 0.125 L shift fits inside even the smallest donor and no newly received mass can cross another section that tick. Local balance telescopes. The full train runs for 120 s.

| Model | Time to 1% at outlets 2 / 4 / 8 s | Outlet 8 front (s) | Outlet 8 p10 / p50 / p90 (s) | Outlet 8 SD (s) | Peak at 8 | Per-region B |
|---|---|---:|---|---:|---:|---:|
| Plug / Exact | 6.5 / 12.9 / 25.7 | 25.6 | 25.7 / 26 / 26.4 | .229 | 1 | 64 / 1,280 |
| Mixed | 1 / 3.2 / 10 | 1.3 | 15.5 / 25 / 37.9 | 8.911 | .038 | 8 |
| Series4 | 3 / 7.4 / 17.3 | 8.1 | 20.8 / 25.8 / 31.6 | 4.239 | .076 | 32 |
| Series8 | 4.1 / 9.2 / 20.1 | 12.8 | 22.6 / 25.9 / 29.7 | 2.781 | .116 | 64 |

All means recover 3.2 s per region after subtracting 0.4 s. Exposure approaches 0.8 fraction·s and recovery exceeds 0.999999999 L. The early 1% error grows to 15.7 s for Mixed and 5.6 s for Series8. It does not cancel. Diagnostic move costs at outlet eight were 114 ns Plug, 56 Mixed, 77 Series4 and 98 Series8. Per-call clock overhead matters here. This is prescribed advection, leaving pressure-connected scalability to EF.3B.

## Persistence, ownership and bounds

[100 m journey](evidence/ef.2g/journey.csv) · [Bridge](evidence/ef.2g/bridge.csv) · [Contention](evidence/ef.2g/contention.csv) · [Growth](evidence/ef.2g/history.csv)

* At 40 s the 10 L pulse occupies [390,400) L, equivalent to 39–40 m. Skipping 3,600 idle ticks preserved every run against the zero-displacement control. Output occurs over [100,101) s steady or [3700,3701) with the stop. Reverse at 40 s and it exits left over [79,80). A process with diffusion, exchange, chemistry or losses still needs its own advancement.
* Start with 500 L in each reservoir and a full 20 L pipe, 1,020 L total. Track 500 L of A-origin liquid independently. Endpoint caps are 600 L, commanded flow ±2 L/s. After five shifts the pipe owns 10 L marked. Closing either end prevents displacement. After both close and an hour passes, another five forward shifts bring the front to B. The next delivers 2 L. Reverse through mixed B, disconnect, retain ownership in the pipe, withdraw 3 L containing 0.02290 marked, reconnect and prime from A before flow. Leak 1 L of marked liquid to a distinct loss endpoint, prime and resume. End with 472 + 524 + 20 + 3 withdrawn + 1 lost. A-origin accounting is 472 + 6.97710 + 20 + 0.02290 + 1. Partial fill has no hydraulic motion in this test.
* Reserve nothing during observation. At commit, three requests of 80 against a shared 100 are capped to spaces 80/80/20 and scaled together. Both orders deliver 44.444/44.444/11.111 within roundoff. No supply remains. This fixed simultaneous batch has no asynchronous cancellation state.
* Each update checks disjoint resident + transition + removed + lost against initial + introduced. The physical column owns carrier and composition. Delivery transfers ownership once. Room tracer stages partition resident inventory. A prepared image owns no additional material. Heat has an independent ledger, and equal opposing carrier rates remain visible.

| State | Minimum useful information under these assumptions | Observed representation |
|---|---|---|
| Empty | Identity, capacity, links and zero fill | Zero live runs after drain, backing reusable |
| Full stationary | Fill and composition, closed ends | One uniform run, 16 live B in a 64 B minimum ring |
| Uniform moving | Same plus direction, boundary input and throughput | 4,096 equal inserts merged, one run |
| Single internal pulse | Two boundaries and compositions | Up to three runs, 48 live B, 64 allocated |
| Multiple pulses | Ordered transitions still present | Every 16th litre marked, 33 runs in 256 L, 1,024 B allocated |
| Continuously varying / alternating | Each unresolved change along the path | 64 or 256 runs at 1 L shifts, 1,024 or 4,096 B |
| Repeated reversal | Same ordered contents and correct outlet | Reversing each seven shifts retained eight runs at 4,096 ticks |
| Isolated bridge | Independent owner, fill, order, attachment and explicit sinks | Retains mixed origin through sample and refill |

The ring doubles up to 8,192 records (131,072 B per independent column). A new distinct record without space fails before mutation. A separate full-bound test verifies retention. Adjacent identical fractions alone coalesce. Smaller shifts can exhaust the bound sooner. Capacity persists after contraction. No approximation or unbounded time history. Numerical payload excludes object headers, scalar fields, indexing and evidence logs. A second constituent uses a second aligned column in the cost test. The prescribed displacement is shared and carrier inventory counted once. Future multichannel implementations would need atomic admission across channels.

## Costs and observation

[Ordinary 0](evidence/ef.2g/default0/runtime.csv) · [1](evidence/ef.2g/default1/runtime.csv) · [2](evidence/ef.2g/default2/runtime.csv) · [Tiering and PGO off](evidence/ef.2g/pinned/runtime.csv) · [Host](evidence/ef.2g/default0/host.txt)

Windows .NET 11.0.1, 16 logical processors, workstation GC. Each fresh process warms each treatment once and rotates order over three measured repeats. Use median of worker medians for each column. Aggregate advance has no per-step timer. Complete independently replays construction, simulation, publication and sampling. A third pass instruments tails, four geometry-changing steps, immutable View copies and 512 reads per second. Visualization, CSV generation and attribution stay outside these clocks. All figures are elapsed single-thread times. Component medians do not sum to complete.

| Model | Advance ms by ordinary worker | Complete ms by worker | Controlled advance / complete ms | p95 / p99 step µs | Edit step µs | Publish / read ms |
|---|---|---|---|---|---:|---|
| Tuned | 308.49 / 316.65 / 310.42 | 317.77 / 320.77 / 319.06 | 310.95 / 320.41 | 197.6 / 276.5 | 417 | 4.288 / 2.816 |
| Floor | .114 / .112 / .109 | 2.17 / 1.39 / 1.06 | .111 / 1.64 | .1 / .1 | .1 | .076 / 1.204 |
| Feature | 3.905 / 1.154 / 1.282 | 12.738 / 4.409 / 4.652 | 1.048 / 5.308 | .6 / .8 | .625 | .034 / 3.726 |
| Profile | 5.917 / 1.569 / 1.593 | 15.014 / 4.983 / 5.401 | 1.825 / 5.991 | 1 / 1.5 | 1.025 | .035 / 3.763 |
| Staged | 6.578 / 1.782 / 4.844 | 15.284 / 5.239 / 14.005 | 1.973 / 6.157 | 2.9 / 3 | 2.85 | .041 / 9.027 |

For Tuned / Floor / Feature / Profile / Staged respectively, advance costs 1,725 / 0.62 / 7.12 / 8.85 / 26.91 µs per simulated second. Construction with initialization takes 115.5 / 1.2 / .9 / .7 / .3 µs with 495,336 / 432 / 1,240 / 1,848 / 2,232 managed bytes. The clock quantum is 0.1 µs. All advance loops allocated zero measured bytes. Complete allocation was 7,433,256 / 83,952 / 84,760 / 85,368 / 85,752 B. A detailed snapshot has 38,400 numerical bytes, compact views 320.

Ordinary median ratios relative to Tuned are 242× / 195× / 64× for Feature / Profile / Staged advance and 68.6× / 59.1× / 22.8× complete. Staged retains about 26% of Feature's median advance advantage, 33% complete and 42% of its storage ratio (321.5× vs 771.6×). Compared with Feature, Profile costs +0.312 ms and +512 B for 9.2 s recovery. Staged costs +3.563 ms and +896 B for 13.9 s. Of the latter 512 B is staged inventory and 384 scratch. The incremental 4.7 s over Profile costs 384 B, +3.251 ms by ordinary medians but only +0.148 ms controlled. The incremental complete timing misses the 5% consistency screen.

**Large runtime variation limits precision.** Staged complete wins over Tuned by 20.8–61.2× across ordinary workers. Tier changes are plausible given abrupt within-process shifts and the controlled comparison, with no JIT event attribution. Avoid projecting the historical 76.5× simulation ratio onto this workload. Storage advantages are tracked payload ratios. Neither complete process memory nor sustained pacing was measured.

[Per-connection workers](evidence/ef.2g/pipes-median.csv) · [Controlled](evidence/ef.2g/pinned/pipes-median.csv). Across 65,536 one-litre shifts in a 64 L path, repeated pulses cost 4.44 / 7.06 / 10.35 / 87.74 ns per step for Mixed / Series4 / Series8 / Plug with one channel, and 8.01 / 13.26 / 20.03 / 175.07 with two. Controlled single-channel values were 6.39 / 9.57 / 13.17 / 16.76. Uniform Plug merged 65,536 times at 90.87 ns per operation. Alternating cost 72.45 ns with one merge, 2,016 B growth allocation and 1,024 B backing. These include endpoint work and generation. Merge cost alone is unidentified.

### Retention, observation and expanded world

[Ordinary world](evidence/ef.2g/world-median.csv) · [Controlled world](evidence/ef.2g/pinned/world-median.csv)

Locate a shared station at (9,9,10) m in 8 m lattice cells. Distinguish connections by ID. Use 1 / 1,000 / 10,000 registrations, changing groups of 0 / 1 / 16 active entries and 0 / 1 / 8 observed. Each of 128 batches rebinds one entry, looks up the active subset, then executes 64 alternating shifts. Full audits run outside timing. The caller supplies the active IDs. This checks sparse residency and address extent, leaving general discovery and routing costs open.

At 1,048,576 m, 10,000 simple columns with one active took 646 µs to construct and register including 2,368,784 allocated B. They held 20,000 runs and 640,000 numerical B. One tick took 11.0 ns vs 10.9 with one registered. Selecting one active cost 45 ns per batch and rebinding one ID 95 ns. With none active the loop made zero visits, around 0.9 ns tick overhead in aggregate. There is no measured per-cold-entry advancement. With 16 active there were 131,072 visits vs 8,192 for one. Tick cost was 165 ns, lookup 683 ns per batch. Rich histories at the same counts retained 320,000 runs, 6,168,576 B including growth on activation, 2,146,304 B activation-loop allocation and 198 ns ticks.

The consumer reads one of 64 physical bin centres via either a live lease or a frozen array. At eight observed simple paths, 32,768 reads took 100.4 µs direct vs 24.3 prepared plus 1.5 to freeze, using 4,096 additional B. Rich paths took 672.2 vs 24.5 plus 11.4. With no demand, no preparation. The direct path scans runs. The prepared path is exact only at these centres. Tests compare samples, mutate the live column, check the older copy and release it before reversing. Retirement leaves physical progress intact. No guarantee of immediate collection.

Work counts, retained backing and checksums agree at 64, 128 and 1,048,576 m. **Elapsed invariance is inconclusive.** The one-active 10,000 case measured 85.4 / 11.1 / 11.0 ns in fixed extent order. The first exceeds the 10% tolerance. Controlled values were 15.69 / 15.26 / 15.05 ns. No inference that extent speeds up simulation. Distinguish no motion from no active process and either from no retained state or no observation. An unobserved active connection still moves.

## Dispositions and architecture

| Capability | Mixed aggregate | Ordered displacement | Sequential sections | Separate parcels | Detailed rooms |
|---|---|---|---|---|---|
| Inventory | Bulk | Ordered fill | Per stage | Overlaps runs | Cell ledger |
| Travel | Mean in steady case | Advective front | Distributed | No separate trial | Resolved motion |
| Dispersion | Full mixing | None | Stage and step dependent | Would need mixing rules | Numerical and modeled |
| Interruption | Holds mean | Holds progress | Holds stages | Would retain positions | Advance independent processes |
| Reversal | Loses order | Other end supplies | Reverse tank order in duct, limited in rooms | Untested | Resolves driver |
| Constituents | Separate totals | Separate aligned runs tested | Independent stocks | Untested | Smoke and thermal |
| Local observations | Mean only | Along filled path | Stage or section mean | Untested | Sampled field |
| Sleep | If inert | Demonstrated | Zero transfer only | Untested | No general skip |

* **Preferred simplified transport for a filled single path** is ordered displacement. Its 64 B minimum matches eight mixed sections for a low-change signal while preserving the front. A second parcel implementation would duplicate that information. Reject a pure clock delay for interrupted advection.
* **Aggregate specialist** Mixed or Floor for well-mixed totals. **Restricted approximation** Feature for inexpensive broad behaviour within its prior limits. **Transit-aware specialist** Series for a deliberately dispersive path with an independently checked distribution. **Experimental** Profile and Staged for room sensitivity. Reject either as a detailed replacement. **Detailed reference** Tuned for local room decisions within the established numerical domain. Physical truth and arbitrary topology remain unverified.
* Reuse spatial identity, explicit endpoint and bridge ownership, capacity, availability, signed transfer records, finite throughput, simultaneous claim checks, ledger conventions, invalidation and immutable observations where applicable. Use known process activity to manage work. A preview grants no reservation. Persistent histories and channels should be optional. Retain discarded state only if required by observations or future evolution.
* Keep driving laws, pressure, geometry, mixing, composition rules, reversibility, thermal exchange, reaction and timestep selection with their owners. Ducts or water pipes may use ordered contents under verified filled-path assumptions. Smoke and heat can share a carrier while retaining different availability and independent diffusion. Rivers need variable storage and boundaries. Machinery and supply chains may track accepted, dispatched and received stock with different loss and scheduling rules. Electrical signals and circuit dynamics have independent semantics. No universal fluid representation follows.

**Smallest next question, subject to authorization.** In EF.2H compare retention against one explicit collapse and restart of a stopped marked column and a stratified region. Test identical totals with different outlet composition, then resume, reverse and measure cumulative drift. Protect required exceptions or refuse a lossy transition. Keep observation retirement independent. For a later smoke correction isolate vertical directional flux and return circulation before adding stages. Preserve EF.3B for a genuinely driven spatial chain and EF.7 for hydraulics.

## Verification and provenance

Started clean at 94bb46a matching origin/main. Plan 0e2e2d4, attribution 0cc4ef5 and refined B correction 361f452, duct 78fced2, freeze 272ffbe, room application 0dd2a95, persistence 0f14b2e, measured build 8a7833b, viewer and verifier 9fce110, archive 3062b77. Later fractional-drain regression c04589c exposed a residual request after withdrawing decimal runs from a full column. Whole drains now consume the exact remaining ledger atomically. Duct and persistence replays matched all archived non-timing values. The four timing workers remain those of the measured build. No retiming or post-hoc selection.

Release solution and research build passed. Ordinary verification passed 176/176 groups, Next proof and concurrency, public integration and independent binary checks. Historical EF.2E verification passed. EF.2G verification passed against replay and archive, including 116 duct rows, 31 environmental rows, 13 isolation controls, lifecycle, history, 40 serial outlets and four workers. Original detailed hash 03E41BE7C5C4E807 reproduced. All recorded environmental mass and energy ledger residuals were below 1e−8 in their respective units. Sealed transfer was zero. Dashboard checked locally in Edge. Changes confined to the lab, research documentation, evidence and memory. Unrelated untracked tmp/ appeared during the run and was left untouched. Local commits only.
