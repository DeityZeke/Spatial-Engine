# EF.2H · What must survive a restart?

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

[Interactive comparison](evidence/ef.2h/visual.html) · [Preregistered tests](EF.2H-plan.md) · [Reproduce](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Condensation/README.md) · [Transport research](ENVIRONMENTAL_TRANSPORT_NETWORK.md)

**Keep the stopped pipe intact. Choose lossless storage by measured composition when a checkpoint is required. Preserve motion as well as scalar fields for room exposure decisions.** A 600 B encoding sufficed for the isolated hot patch. The same exact selector needed 92,160 B after it spread. No tested physical simplification passed the original room screen. This is a bounded research result on two fixed geometries.

Two states can share a record only if a consumer can tolerate the differences under the allowed future inputs. A conflicting continuation rules out equivalence. Passing these continuations leaves other interactions open. The strongest counterexamples here agree on much more than inventory.

## 1 · Same inventory, different deliveries

A filled 100 m path carries 1,000 L. Clear inflow displaces 10 L each second. The first three states have the same 100 L marked equivalent. Discharge timing uses the start of each one-second interval. [Measurements](evidence/ef.2h/pipe.csv) · [Outlet traces](evidence/ef.2h/outlets.csv) · [Initial state](evidence/ef.2h/moments.csv).

| Mark distribution | First discharge | Initial fraction | Peak fraction | Selected exact bytes |
|---|---:|---:|---:|---:|
| Last 100 L | 0 s | 1 | 1 | 24 |
| First 100 L | 90 s | 0 | 1 | 24 |
| Uniform | 0 s | 0.1 | 0.1 | 12 |
| 350 clear, 100 marked, 550 clear | 55 s | 0 | 1 | 36 |

A single 8 B average maps all three equal inventories to the third behaviour within rounding. No decoder given only that average and the common capacity can choose the right first delivery. The same problem survives extra statistics. Twin A and B share 100 L, centroid 485 L, variance 111,808.25 L², endpoints, peak and 19 runs. **Eight one-second decisions differ** in forward flow, giving 80 L of integrated absolute discharge difference. Conserving two moments cannot recover the hidden order. Even adding variance, extent, peak and run count leaves this pair ambiguous.

We cross-checked ordered EF.2G displacement against a separate shifted 1 L array at every position, including opposite drive, reversal after 40 s and an hour at zero drive. For the interior pulse an hour of explicit zero movements and an hour with no calls both put first discharge at 3,655 s. No mixing, reaction, leaks or incidental heating were allowed. All tests used 140 moving steps. Cap and boundary information remain necessary even for inherited clear contents.

| Checkpoint | Full fidelity / 45 | Restricted detector / 45 |
|---|---:|---:|
| Raw, exact runs, sparse, smallest exact, each | 45 | 45 |
| Ten 100 L averages | 17 | 21 |
| Mass and centroid | 17 | 17 |
| One average | 7 | 9 |

Full fidelity covers every local fraction and integrated absolute delivery within 1e−8. The detector checks onset, 1% arrival, peak, integrated error and every half-strength decision under the [frozen limits](EF.2H-plan.md). All forms retained total inventory within 1.44e−11 L. Centroid reconstruction interpolates between extreme feasible packings. Its failures establish the limits of that decoder. The twins establish a limit on **any** decoder using their shared statistics.

* Alternating 1 L marks have exactly half-strength discharge in every full 10 L bin until clear. One mean passes the one-way detector while erasing local composition. Checkpoint again at 40 s and the remaining distribution changes. The paused replay then incurs 240 L absolute delivery error.
* An aligned inlet pulse survives one 100 L averaging pass. With restarts every 7 s it arrives at 63 instead of 90 s and incurs 152.92 L absolute error. This is redistribution across time. Total delivery still balances.
* A single marked litre at the outlet takes one 12 B sparse exception. Only an all-zero independent field may inherit this experiment's clear background. No unknown region is admitted.

The fixed-grid encoding uses 8 bytes per raw cell or a 4 B end/index and 8 B value per run/exception. The selector checks actual bit patterns. Its choice for the alternating column is 500 exceptions (6,000 B) versus raw 8,000 B, runs 12,000 B and the native growing ring 16,384 B. A binary palette could do better here. The selector minimizes payload **among the measured exact forms**. The native ring uses 16 B per slot with a minimum four slots and supports nonintegral volumes. The 1 L index encoding has a narrower contract.

## 2 · Same vertical profile, different room

The EF.2C Tuned control advances two 3 × 2.5 × 2 m rooms at 0.25 m and 0.1 s. Each experiment has a continuously advancing reference. Restart into a fresh solver with the original tick and aperture, recompile connectivity, restore live temperature rise, smoke per cell, pressure and three positive-face velocities. Recompute scratch. Keep old checkpoints readable while the live solver advances. [Room tests](evidence/ef.2h/room.csv) · [One-second histories](evidence/ef.2h/trace.csv).

**Position matters.** Move the same 48-cell patch horizontally in A, from x indices 8–11 to 0–3, with y 5–7 and z 2–5. A remains 95% ambient. Each patch has 3,618 J excess heat and one unit of smoke. Both start at rest. Open a 1 m door for 12 s, close for 5 s and reopen to 0.5 m through 40 s. The near patch reaches 0.1 units in B at **6.7 s**. The far patch stays below threshold for the entire replay. At 40 s B contains 0.13955 versus 0.00115 units. Room and horizontal layer means cannot distinguish the starting states. Skipping the first three seconds of the near case delayed arrival to 9.7 s. No observation is needed for diffusion and buoyancy to keep working.

| Initial state | Raw B | Exact selector B | Largest repeated exact B | What changed |
|---|---:|---:|---:|---|
| Near or far patch | 92,160 | 600 | 92,160 | Exceptions spread |
| Warm marked upper fifth | 92,160 | 48 | 92,160 | Layer symmetry later breaks |
| Original at 70 s | 92,160 | 92,160 | 92,160 | Raw wins every field |

Averages per layer pass the restricted screen once on the upper layer but miss bitwise identity. Retaining the top 5% of each scalar per room and averaging the rest reproduces both isolated patches exactly at first (2,336 B). Repeating every 10 s fails both, with peak concentration errors exceeding 0.43 units/m³. Fixed exception quotas lose their justification once support changes.

**Motion matters.** Restart at 70 s just before closure, with the original heat input through 85 s, reopening at 100 s and end at 180 s. B already exceeds 0.1 units. The lower half of B first reaches 0.1 at 76.4 s. A crossing reported at 70 s is immediate on reconstruction. The point detector uses cell (13,6,3) at 0.1 units/m³. Each scalar simplification below keeps pressure and face velocities exact.

| Single restart | Payload B | Lower arrival s | Max K error | Max units/m³ error | Wrong probe decisions | Smoke flux error / gross |
|---|---:|---:|---:|---:|---:|---:|
| Exact selector | 92,160 | 76.4 | 0 | 0 | 0 | 0 |
| Room means | 61,472 | 70.0 | 10.07 | 1.464 | 225 | 17.5% |
| Layer means | 61,760 | 72.5 | 10.35 | 1.500 | 141 | 17.4% |
| Top 5% and mean | 63,776 | 70.0 | 3.33 | 0.992 | 225 | 14.4% |
| Reset velocities only | 46,080 | 85.7 | 3.09 | 0.355 | 83 | 0.69% |

The velocity ablation starts with **zero** temperature and smoke error. Integrated absolute net flux error is only 0.027 units against 3.934 gross, yet the threshold is 9.3 s late. Repeated resets push it to 97.7 s. Flux or scalar checks alone would miss this failure. Pressure has been retained throughout. Its independent necessity remains untested.

All 32 lossless room cases matched every live value bit for bit at every step and restart. All original exact replays recovered `03E41BE7C5C4E807`. Across all 65 cases the largest cumulative per-room closure errors were below 2.19e−9 J and 1.42e−13 smoke units. Divergence stayed below 4.71e−7 s⁻¹, sealed exchange was zero and the original stability and inventory guards passed. The original trajectory is a numerical reference, with no claim of measured building physics.

## 3 · Cost of keeping the information

[Worker medians and spread](evidence/ef.2h/timing.csv) · [Ordinary 0](evidence/ef.2h/default0/runtime.csv) · [1](evidence/ef.2h/default1/runtime.csv) · [2](evidence/ef.2h/default2/runtime.csv) · [Tiering and PGO off](evidence/ef.2h/pinned/runtime.csv).

One Windows host, .NET 11.0.1, 16 logical processors, workstation GC. Independent Release processes, rotated work order, three timed batches each, wall time per operation. Use the median of each worker, then the middle ordinary worker value per case. [First pass](evidence/ef.2h/calibration/default0/runtime.csv) at e351c4e missed the target on 76 of 624 batches. One correction at 295a546 added another warm pass and expanded short batches. Keep short attempts as −2. All 624 measured intervals span 15.17–71.30 ms. First calls are separate, include variable JIT work and share a process with other cases. For example the first retained path pair ranged from 59 to 78 µs. No inference about true process launch or deployed Godot cost.

### One stopped three-run path

| Operation | Ordinary ns, workers 0 / 1 / 2 | Pinned ns | Allocated B/op |
|---|---|---:|---:|
| Retain, advance +10 and −10 L | 16.9 / 17.6 / 17.3 | 28.5 | 0 |
| Capture 48 B native run array | 7.1 / 6.9 / 7.0 | 9.6 | 72 |
| Rebuild native column | 21.4 / 21.3 / 21.5 | 32.4 | 152 |
| Capture, rebuild and advance both ways | 44.6 / 46.2 / 45.6 | 71.7 | 224 |
| Mix, rebuild and advance both ways | 29.1 / 29.4 / 29.4 | 41.9 | 152 |

The retained pair and exact cycle satisfy the 5% separation and 15% spread rule. For a valid stop there are **zero scheduled operations**. Calling zero displacement anyway costs about 1.9 ns per call in this harness. A longer stop cannot earn back the extra CPU work through skipped updates when both sleep. The compact native copy releases 16 B of numerical capacity, while the average releases 56 B and loses order. These are payload differences. Retiring a whole column object could save more. Allocation traffic measures construction and temporary duplication, with no retained-heap or reclamation guarantee. The reversible pair uses the interior pulse with clear ends and no observations. The mixed version changes the discharge. Use the replay for correctness.

### Rooms

| Live input and action | Capture µs | Fresh restore µs | Capture + restore + step µs | 100 steps incl. transition ms | Allocated B / window |
|---|---:|---:|---:|---:|---:|
| Near retained | — | — | — | 18.790 | 0 |
| Near raw | 4.95 | 30.90 | 361 | 18.700 | 588,072 |
| Near exact selector | 7.83* | 30.94 | 361 | 18.505 | 496,328 |
| Near means | 14.66 | 31.00 | 335 | 12.599 | 495,752 |
| Original retained | — | — | — | 16.981 | 0 |
| Original raw | 4.70 | 31.00 | 302 | 16.869 | 588,072 |
| Original exact selector | 14.20* | 30.99 | 312 | 16.969 | 588,072 |
| Original means | 19.90* | 31.37 | 321 | 18.008 | 557,384 |

Asterisks denote capture spread above 15%. The columns are separate inclusive trials. Each window starts with an independently prepared live world outside timing, charges the indicated transition once and advances 10 simulated seconds without publication or observation. Fresh restoration includes allocating and binding the solver (about 495 kB allocated), plus unpacking. Near binding alone cost 28.3 µs. Original binding was unstable. No exact transition showed a qualifying window improvement over retention. The faster near mean window changes the workload by removing the local gradient and missing the transfer. The original mean window even cost more.

Each field also needs its form and support length (two 32-bit values here). Room images carry a tick and door width, giving 104 B of logical metadata on top of the table. Fixed lattice, boundary rules, case identity and future inputs are shared. A pipe replay supplies time and direction externally. A durable format would need these dependencies or stable identities for them. A room capture uses 7,680 B of stack staging and the peak method also allocates four sort buffers. For example Near exact capture allocated 1,336 B versus 93,080 raw and 33,976 for peaks. A running solver retains padded workspaces and compiled geometry beyond the six live fields. Byte counts exclude unmeasured process overhead, former readers and external persistence.

## Decision and limits

Keep activation, exact storage, approximate physical replacement, observation retirement and serialization separate. Match a future consumer contract before permitting a lossy restart. Use continuous reference histories, repeated transitions and a refusal path when detail cannot be recovered. Revisit condensation for many retained worlds only with measured residency pressure, wake frequency, wider forcing and independent acceptance tests. No general sleep detector, multipath solver, save format or runtime migration was added.

EF.2G is accepted. Its profile recovered 9.2 s, staging on that profile another 4.7 s (13.9% of the 33.9 s gap). The **combined** recovery was 13.9 s (41%). The cross-checkpoint EF.2E and EF.2G timings have different warmup histories and do not establish new optimizations.

Plan 205997e, pipe 535d9c6, room d25c67e, measurements e351c4e and 295a546, archive e885c86. Both evidence verifiers, the Release solution, 176/176 ordinary groups, Next proof and concurrency, public integration and independent binary checks passed. The offline comparison loaded all 228 combinations in Edge. Stop here for review.
