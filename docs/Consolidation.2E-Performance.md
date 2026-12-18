# 2E · Cost, stability and delivery

[Overview](Consolidation.2E.md) · [Preregistration](Consolidation.2E-plan.md) · [Dashboard](evidence/consolidation.2e/index.html) · [Workers](evidence/consolidation.2e/workers.csv) · [Pairs](evidence/consolidation.2e/pairs.csv) · [Delivery distributions](evidence/consolidation.2e/latency.json)

## Reading a timing

The [machine](evidence/consolidation.2e/machine.json) ran scalar code on one 7800X3D with workstation concurrent GC, tiering and PGO off. Each principal series uses three fresh sequential processes with rotated or reversed lanes. Jobs share process state inside each launch. The [raw inputs](evidence/consolidation.2e/) preserve per-window traffic and elapsed ticks. Cold calls include runtime effects. The first observation after a reset can have different cache locality from steady operation. Use a whole trial for an application decision.

[Summary](evidence/consolidation.2e/summary.csv) has 1,179 primary rows plus 1,092 duplicates. Of the primary rows 272 fail stability and 87 lack their own duplicate. These flags can overlap. Absolute drift compares the last two windows with the first two. A failure to warm, drift above 20% or a worker maximum over 1.2 times the minimum excludes the lane, including its duplicate. Sort by drift, min and max for the outliers. Examples include ordinary and expanded terrain, the fixed random point, Next burst and the endpoints of the shell sensitivity test. Retain these results for diagnosis.

Pairs require both sets of duplicates. Each direction appears separately. A lower or higher screen requires agreement in sign, a median paired change of at least 10% and twice worst duplicate noise, two timer ticks per batch and 1 ns per recognized primitive or 1 µs per workload. Unclassified operations inherit the larger floor. Within requires every difference within 10% and noise at most 5%. Open means inconclusive. Investigate marks repeated losses over 5% above noise even if the difference falls below the decision threshold. Select matching semantics first. A match on scene and operation alone cannot resolve differences in age, proof or outputs. Ratios between displayed medians may differ from paired percentages.

## Cost of actual updates

Worker 1, milliseconds per invocation, nearest-rank tails. Unpaced rows perform the scheduled work back to back. Paced rows exclude waits. Change is edit through available publication, before a renderer or eventual asynchronous consumer. The short tapes expose first-use and edit spikes. They cannot bound rare OS or GC stalls.

| Service | n | Median | p95 | p99 | Maximum |
|---|---:|---:|---:|---:|---:|
| 60 Hz Compact | 240 | .0016 | .0734 | .0947 | .1055 |
| 60 Hz Next | 240 | .0008 | .0436 | .0481 | .0547 |
| Next paced | 240 | .0038 | .0947 | .1097 | .1209 |
| 40 Hz 2C joint paced | 160 | .0880 | .3750 | 3.8672 | 9.7891 |
| Loaded C0 | 128 | 1.1086 | 1.5212 | 1.6968 | 1.8246 |
| Loaded C3 | 128 | .4356 | .6779 | 1.6551 | 3.0618 |
| Loaded S3 | 128 | 2.0692 | 2.2637 | 2.6086 | 3.3141 |
| Loaded S4 | 128 | 2.0671 | 2.2617 | 2.4745 | 5.6462 |
| Copy | 128 | .2022 | .2613 | .2778 | .6208 |
| Layout | 128 | .1378 | .2400 | .7887 | .9194 |
| Pages | 128 | .1044 | .1076 | .1087 | .1089 |
| 2D paced | 128 | .1277 | .4755 | 2.8780 | 3.8096 |

Maximum observed change latency across the three workers was 0.0659 ms Next paced, 9.2343 ms joint and 3.0147 ms 2D. The environmental measure sums edit, step and publication on change ticks. The workload includes additional reads. Different tapes prevent a direct speed claim across these rows. C3 has a different condensation contract from S3. For a same-input test see [smoke](Consolidation.2E-Smoke.md).

| Worker 1 | Wall ms/s | CPU ms/s | Active updates/s | Amortized ms at 30 / 60 / 120 Hz |
|---|---:|---:|---:|---|
| Joint paced | 8.62 | — | 4,640 | .287 / .144 / .072 |
| C3 | 19.84 | 19.53 | 2,016 | .661 / .331 / .165 |
| S3 | 84.53 | 83.01 | 473 | 2.818 / 1.409 / .704 |
| Copy | 8.32 | 9.77 | 4,807 | .277 / .139 / .069 |
| Pages | 4.18 | 0 recorded | 9,566 | .139 / .070 / .035 |
| 2D paced | 8.53 | — | 4,689 | .284 / .142 / .071 |

Active throughput divides by measured work time. The actual requested rate is 40/s. Process CPU has coarse resolution. Pages workers 2 and 3 measured 4.88 CPU ms/s. Zero means below resolution and a dash means no per-lane measurement. The [room](Consolidation.2E-HeatRoom.md) illustrates the difference between 3.16 ms amortized at 60 Hz and 37.9 ms of synchronized work.

## Integration and collection pressure

[Original fire sample](../examples/Spatial.Draft.Sample/FireCost.cs), first simulated second including initialization. This is a separate historical application. No duplicate for every configuration. Median elapsed / CPU ms and allocated MB were 37.55 / 37.50 / 11.80 for SHW and 42.19 / 40.63 / 11.84 with shear mixing. Idle still consumed 19.00 ms and 8.31 MB. Disabled cost about 2 µs and 136 B. Slow observation used 2.68 MB, with unstable time and an eightfold delivery interval. The old idle path remains costly.

The combined workshop changed from 6.876 to 6.117 ms Full to Patch, while traffic grew from 5.15 to 6.15 MB per replay. Median process CPU per replay was 5.58 vs 7.29 ms. The process samples do not support a CPU saving. Gen0/1/2 totals across primary timing windows were 44/44/44 vs 46/46/46 with 18.27 vs 12.49 ms cumulative pause. Pilot repetition counts differ. These totals include window collection effects and cannot be assigned to one replay. The LOH column reflects the process after collection. See [ownership](Consolidation.2E-Memory.md) for retained costs. No per-event pause guarantee.

The [launch ledger](evidence/consolidation.2e/launches.csv) sums to 1,207.29 s elapsed and 1,155.28 s sampled CPU including load, preparation, diagnostics and waits. Longest launch 96.13 s. Largest recorded working set 351,727,616 B and private sample 327,221,248 B. Godot console launcher process readings omit the child renderer. Use the in-engine observations for playback. Peak construction scratch, fine-grained CPU utilization and GPU residency remain incomplete. No portable frame budget follows from these numbers.
