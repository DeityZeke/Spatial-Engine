# 2E · Smoke density and observation service

[Environment](Consolidation.2E-Environment.md) · [Ownership](Consolidation.2E-Memory.md) · [New common fixture](../scripts/Consolidation2E/Cases/Dense.cs) · [Raw timings](evidence/consolidation.2e/dense/)

## What is comparable?

A sealed 8 m cube with 32³ quarter-meter cells uses the same two emitters, movement at tick 18, decay at 0.02/s, removal at 80, restart at 120 and removal at 128. Each tick lasts 25 ms. Fine uses signed X and Z. Block cells add 16 on each of those axes. Compare all 32,768 masses at checkpoints including dry and newly wet positions and retain old views. The largest local deviation on the trajectory was 6.11e−16. Each isolated comparison reimports the **same Fine amounts** as initial state into all four owners, disables emission and checks the next state, including the ledger. Historical Fine uses its internal manufactured seed before timing. Access to that fixture is a benchmark dependency. No production API change.

Fine uses dense arrays and implicit faces. S3 is edge four and full application. Local requests neighborhood access, mask application and immutable pages. Native adds S4 compression and native layer updates. With verified clear bounds the fast path skips stencil preparation. A wall case must be assessed separately. Observe includes one step, native publication and one mass read. Fine's view also carries cell metadata. Step excludes the additional observation service. The reset loops were expensive, especially for empty support. CPU and process totals include them. Timed windows exclude them.

## Residency and historical burden

First [ownership worker](evidence/consolidation.2e/ownership/2Eownership1.jsonl), bytes. Live follows one update from the specified import. Current adds the requested observation. Held adds eight further steps and retains eight older outputs.

| Start | Owner | Live | Current | Held | After release |
|---|---|---:|---:|---:|---:|
| Tick 12 | Fine | 592,680 | 1,641,424 | 10,031,464 | 1,641,424 |
| Tick 12 | Local | 58,304 | 84,344 | 519,672 | 198,088 |
| Tick 112 | Fine | 591,248 | 1,639,992 | 10,030,032 | 1,639,992 |
| Tick 112 | Local | 648,128 | 941,488 | 3,170,696 | 941,488 |

The plume continues to grow during retention. A larger current set after releasing old views need not imply a leak. On full support Fine has cheaper live state. Local has a much smaller observation. With all values changing, the incremental reduction over unshared S3 held state of 3,288,888 B is modest.

## Geometry and ventilation

[Repeated room tape](evidence/consolidation.2e/check/2Dprofile1.jsonl) again needed 68 distinct positions in 46,950 in-bounds requests. 256 shells introduce one unrelated directory entry in the queried partition. One colliding site is sufficient. A resolved handle uses one lookup and 46,949 hits. Words use four lookups. Neighborhood prepares 51 stencils costing 1,377 lookups. All preserve 15,336 transfers. Replacing geometry invalidates all resident stencils.

Point medians at 0/1/16/256 shells were 1,329 / 1,311 / 1,303 / 1,506 µs. With one collision 1,514 vs 1,300 µs elsewhere. Neighborhood medians were 572 / 584 / 581 / 590 µs. The isolated collision and both neighborhood endpoints failed stability. The fresh extrema therefore cannot independently certify the 10% gate. The [2D evidence](Consolidation.2D-Connectivity.md) and new counts agree on the mechanism. The independent frozen S3 control vs candidate used the same 256-shell plume and took 1,473 vs 585 µs.

[2C exterior](evidence/consolidation.2e/smoke/2Cexterior1.jsonl) at full observation cadence took 4.49, 2.73 and 1.64 ms on the walls case for eager, inactive guard and lazy respectively. On the wet case medians were 3.38, 3.32 and 3.15. Keep wet exterior inventory across closure and verify first discharge on reopening. Lazy initialized 459,872 vs 722,064 B and published 58,024 vs 189,152 B on the empty diagnostic. An explicit dense export still cost 131,096 B.

The [restored quarter-meter hatch](evidence/consolidation.2e/check/2Dproof1.jsonl) had 21,816 ordered contacts. Hybrid stored 7,371 and derived 14,445. Patch reconstructed 225 and copied 21,591. It still gathers, scans dependencies, copies and checks contact areas and roof flags. The search counter includes setup work. It is not an isolated edit count. Wet replay medians Full / Hybrid / Patch were 9.11 / 11.22 / 7.27 ms. A single deep step took 359 / 779 / 369 µs. Single pulse Full and Patch timings were unstable. Pay double edge capacity only for recurring repairs with adequate memory.

## Accumulation and condensation

The [forward C3 run](evidence/consolidation.2e/legacy/1Baccumulation1.jsonl) went from 1,268 leaves at one second to 10,700 at 48 s and 7,040 at 1,024 s with 21,636 contacts. Cumulative splits / merges reached 272 / 168. The [restored reference](evidence/consolidation.2e/check/2Cproof1.jsonl) has 640 slabs, 2,048 units and 2.5 m depth. Vertical centroid is 7.29845 vs Fine 7.29850 m. This is anisotropic condensation under its own tolerance. An exact S4 slab stored 256 instead of 4,096 scalars in a manufactured layer, but arbitrary loaded C0 masses retained 32,768. No benefit follows from testing compression alone.

In the first [sustained loaded run](evidence/consolidation.2e/mix/2Csteady1.jsonl) the mean over 128 updates and views was 496 µs C3, 1,196 Fine, 2,113 S3 and 2,125 S4. S3 and S4 import C0. C3 has its own history. These timings include 17 and 28 Gen2 collections for C3 and Fine. The [exact tail](evidence/consolidation.2e/check/2Dtail1.jsonl) is not a sleep signal. At tick 320 the prior lossy control discarded 0.07084 units on the hatch and reached 0.0001199 worst cell error. Keep that control excluded from exact use.

A 16 to 65,536 m extent sweep held 62 blocks, 1,703 wet cells, 63,984 B array payload and 15,336 transfers fixed. Empty S3 took 18.9 ns at both ends. Active medians were 370 and 391 µs, with the largest excluded. Two, four and eight plumes cost 0.752, 1.467 and 2.855 ms. Logical scale and source count remain different costs.

## Fresh execution choice

Median µs from three independent workers in [2Edense](evidence/consolidation.2e/dense/). Wet counts are **before** advancing. Asterisk marks excluded instability.

| Starting tick | Wet | Service | Fine | S3 | Local | Native |
|---|---:|---|---:|---:|---:|---:|
| 0 | 0 | Observe | 1,190 | 0.103 | 0.108* | 0.108* |
| 12 | 1,369 | Step | 716 | 92 | 89* | 90 |
| 12 | 1,369 | Observe | 1,133 | 95 | 93 | 93 |
| 32 | 12,083 | Observe | 1,170 | 815 | 818 | 808 |
| 79 | 32,748 | Observe | 1,233 | 2,112 | 2,147 | 2,144 |
| 112 | 32,768 | Step | 830 | 2,066* | 2,102 | 2,098 |
| 112 | 32,768 | Observe | 1,263 | 2,106* | 2,148 | 2,141 |

**Fine wins dense stepping even with matched starting masses.** At full occupancy Local steps cost 2.53 times as much. The smaller observation narrows the total penalty to about 70%. At tick 12 Local saves about 1.04 ms with observation. The preference changes somewhere between the sampled 36.9% and 99.94% wet states in this history. Distribution, changes, face activity and payload sharing change too. The bracket applies only to this history. Choose explicitly by service. Require measured conversion cost, minimum dwell time, hysteresis, retained-reader isolation and a benefit on repeated reversals before considering switching. C3 remains a different service for long accumulation and ventilation.

A separate 16-step twin-source replay includes construction and endpoint sampling. At 40 Hz publication Fine took 17.66 ms vs S3 0.840 and Native 0.817. At 5 Hz the respective medians were 12.05, 0.803 and 0.790. All still advance at 40 Hz. A held view may be 175 ms old at a simulation tick, with up to 200 ms until the next delivery for an asynchronous request, plus processing and scheduling. A price reduction purchased through slower delivery must remain explicit.
