# Sandbox.3C — Optional local thermal detail

**Accepted at `26f8c70` for structure and conservation with numerical limitations.** The 4 m field kept a 1 m insulating wall and a 1 m opening. It ran 12.2–13.4× faster than uniform 1 m in the wall workload and used 83.8% less live managed memory. **The single heated patch missed its accuracy targets.** It recovered 44.0% of the coarse source-mean error. Keep the uniform fine reference when local temperature fidelity matters.

Started on clean main at accepted [Sandbox.3B](Sandbox.3B.md) `5f7d04991c3cf684cdac327c870a76e14909673a`. [Plan](Sandbox.3C-plan.md) committed separately at `a4fa859fe3d9d6c618caed4c23ccabe8a93d0da2`. Tested implementation `314f05e54accbc432f38107ff756f2cdd72b8181`. [Environment](evidence/sandbox.3c/environment.json) · [Quick start](Thermal-QuickStart.md) · [Evidence](evidence/sandbox.3c/)

## Reproduce the demonstration

Choose **Open thermal lab → Local detail**. The original dense and partition modes remain available. The optional grid outlines active 4 × 4 × 4 m subdivisions in teal. White squares show actual occupied insulating cells at y = 2.5 m. Use **Run** at 20× or **Step 2 s**. Click and move a heater, adjust power or remove it. The display uses synthetic conduction only.

| Stage | Simulated time | West / east °C | Patches |
|---|---:|---:|---:|
| [Start coarse](evidence/sandbox.3c/thermal/09-coarse.png) | 0 s | 20 / 20 | 0 |
| [Add wall, heat at 4 kW](evidence/sandbox.3c/thermal/10-wall.png) | 20 s | 32.529 / 20 | 128 |
| [Open the gap](evidence/sandbox.3c/thermal/11-gap.png) | 40 s | 31.593 / 21.288 | 128 |
| [Seal, remove A and remove the wall](evidence/sandbox.3c/thermal/12-deferred.png) | 40 s | 31.593 / 21.288 | 19 |
| [Continue to the last merge](evidence/sandbox.3c/thermal/13-merged.png) | 246 s | 20.030 / 20.030 | 0 |

Of 160,000 J supplied, 6,200.538 J left with displaced material and 153,799.462 J remained. The largest instantaneous temperature change at merge was .00811 K. The lab and primary wall experiment have different initial conditions. [Topology plot](evidence/sandbox.3c/topology.png) · [Replay](evidence/sandbox.3c/thermal/rendered.json)

## Ownership, binding and exchange

[Writer](../src/Spatial.Thermal/RefinedThermalField.cs) · [Exchange](../src/Spatial.Thermal/RefinedExchange.cs) · [Read view](../src/Spatial.Thermal/RefinedThermalView.cs) · [Edit capture](../src/Spatial.Thermal/ThermalGeometry.cs)

- The 64 × 32 × 64 m domain begins at (−32,−8,−32). A dense directory contains 2,048 aligned parents. Each holds either one coarse leaf or a contiguous 64-child array, with one capacity and two private energy buffers per leaf. The parent contributes no additional energy when refined. Mixed occupancy forces detail. Uniform occupancy uses one material and permits coarse storage. A caller can pin a homogeneous block. Unavailable coverage rejects binding before mutation.
- The writer acquires geometry explicitly. Binary occupancy suffices because each state has exactly one configured material. Classification proves homogeneous coverage. Only mixed regions need 64 individual point reads. A private Compact writer captures actual staged coordinates and endpoints for complete batches. The thermal writer requires matching previous publication identity, deduplicates parents and compares final masks. Canceled changes cause no replacement. An identical endpoint is idle. Ordinary changed views, skipped batches and foreign predecessors take the complete classification path. A bare revision cannot identify edits.
- Split the old homogeneous energy and capacity into 64 equal shares. Then export each displaced signed energy and import the new capacity times incoming temperature relative to 20 °C. Fully homogeneous replacements can transact in one coarse operation. Registered heaters resolve the current leaf before depositing watts × seconds in stable ID order. Pending geometry and thermal publication are independent.
- An unpinned homogeneous block can merge only when its temperature span is ≤ .01 K. Use a compensated sum of energies and the total capacity. Reconsider deferred blocks after every positive advance. The span bounds the immediate temperature change. Subsequent diffusion can diverge from continued fine evolution. Sources and geometry can postpone merging indefinitely.
- Each changed publication copies leaf joules, per-parent offsets and material masks with the material pair, revision, time, ledger and geometry revision. Historical reads need no current occupancy or face records. Point, batch and fractional regional reads resolve the authoritative leaves. Region means use physical overlap. Capacity-weighted equilibrium and stored joules are separate quantities.

For widths hᵢ and hⱼ, C = c h³ J/K and T = 20 + E/C °C. Each shared face uses G = A / (hᵢ/(2kᵢ) + hⱼ/(2kⱼ)) W/K. Either zero conductivity forces zero exchange. Exterior insulated. A coarse face has 16 m², resolved into sixteen 1 m² transfers at a seam, with half-distances 2 and .5 m. Each link applies G (Tᵢ − Tⱼ) dt once with opposite signs using only old energies. All leaves share equal steps bounded by min C/ΣG, including incoming links. Isolated leaves impose no restriction. Requests requiring more than 4,096 steps fail before mutation.

## Independent physical evidence

[Tests](../tests/Spatial.Tests/RefinementTests.cs) · [Fixtures](../fixtures/RefinementFixture.cs)

**Faces and balances.** An independent unit-lattice oracle covered 2,304 m³, 162 leaves, two adjacent patches and all 160 seam subfaces. It predicted every leaf's one-second update under uniform, inward, outward, tangential and partially insulating conditions. Maximum temperature discrepancy was zero for these binary-exact controls. Reversing the 10 K contrast gave ±64,000 J into the patches. Tangential variation gave 11,440 J gross and zero net. With one block insulating, transfer at that block stopped while the other still exchanged heat. Exactly at the 1.6667 s limit took one step, immediately above took two. [Seam plot](evidence/sandbox.3c/balance.png) · [All controls](evidence/sandbox.3c/probes/patch-seams.json)

**Transitions.** In the small replacement case, a removed solid carried away 1,600 J acquired through its six faces. Total exports including earlier air displacement were 5,600 J. Stored energy was 763,400 J. Variation delayed merge until 49 s, with .00512 K maximum instantaneous change and 9.09 × 10⁻¹³ J merge rounding. Retained coarse, refined, heated and replaced observations survived later publications and interrupted sampling. [Merge plot](evidence/sandbox.3c/merge.png) · [Trace](evidence/sandbox.3c/probes/patch-merge.json)

Over 1,024 one-second advances, the independent ledger recorded 256,000 J input + 96,000 J imports − 123,827.531 J exports = 228,172.469 J stored. Reconstructing from sampled temperatures and captured volumetric capacities on the 1 m lattice gave a maximum discrepancy of 4.08 × 10⁻¹⁰ J. Tolerance was 10⁻⁵ J + 10⁻¹⁰ times absolute throughput. There were 66 splits, 64 explicitly induced lossless merges and 64 entries into deferral. Split and merge residuals were zero in this run. Both active gradients persisted. No autonomous split/merge oscillation was observed. Publishing every eighth advance reproduced the frequent reader's state. [Sustained results](evidence/sandbox.3c/probes/patch-sustained.json)

### Structural wall

Air uses c = 1,000 J/(m³ K), k = 100 W/(m K). The occupied x ∈ [1,2) m wall uses c = 4,000 and k = 0. Start at 30 °C west, 20 elsewhere. Only occupancy edits open a path. Uniform 4 m rejected this mixed geometry. Both other configurations resolved every wall and opening location. 128 patches occupy 6.25% of the domain, leaving 1,920 coarse leaves and 8,192 fine leaves. The field processes 31,384 internal faces including 4,096 seam subfaces.

| End of 8 s interval | East probe °C, local / fine | Eastward cumulative J, local / fine |
|---|---:|---:|
| Closed | 20 / 20 | 0 / 0 |
| Central 1 m opening | 20.617 / 20.622 | 1,535 / 1,545 |
| Reclosed | 20.065 / 20.063 | 1,535 / 1,545 |
| Central 3 × 3 m opening | 21.012 / 21.027 | 13,917 / 14,118 |
| Reclosed | 20.383 / 20.371 | 13,917 / 14,118 |
| Offset 1 m opening | 20.625 / 20.630 | 15,441 / 15,654 |

With common 1 s steps, the maximum adjacent probe error was .46793 K against .5 K allowed. Integrated error was 1.359% against 10% allowed. The last interval moves the probes to the offset opening. Old temperatures at x = 2 independently predicted the gain of the east volume within .0001 J. Reclosure stopped transfer while heat spread within the east side. Closing displaced heated material, accounting for 34,476.262 J total thermal exports in the local field. Removing the full wall at 48 s left all 128 blocks deferred in this initially hot half-domain. [Probe plot](evidence/sandbox.3c/door.png) · [Transfer](evidence/sandbox.3c/flow.png) · [Every second](evidence/sandbox.3c/probes/patch-wall.json) · [Removal](evidence/sandbox.3c/probes/patch-removed.json)

### Heater accuracy and seam artifacts

Use the 3B slab x ∈ [0,4) and the adjacent [−4,0) × [0,4) × [0,4) m source, supplying 6,400 W evenly for 48 s. All three take 48 one-second steps here. Pin exactly the source block. The fine solution is a numerical reference. [Profile plot](evidence/sandbox.3c/profiles.png) · [Error scales](evidence/sandbox.3c/error.png) · [Source data](evidence/sandbox.3c/probes/patch-source.json)

| Coefficients | 4 m mean °C | Fine mean °C | Local mean °C | Local RMS K | Whole RMS K | Worst local K |
|---|---:|---:|---:|---:|---:|---:|
| Synthetic slab, c = 4,000 and k = 50 | 22.43720 | 21.36316 | 21.96454 | .16451 | .01892 | .71323 |
| [3B air / heavy concrete](Sandbox.3B-plan.md) | 24.10327 | 24.10044 | 24.10210 | .000572 | .000066 | .003895 |

The synthetic coarse mean discrepancy is 1.074 K at common dt, compared with 1.089 K using 3B's natural 2 s coarse step. Refinement leaves .60138 K, recovering 44.0% against a target of 75%. The .30 K mean and .50 K profile targets both fail. The 1 K local maximum passes. At (−.5,1.5,1.5) the local result was 22.203 °C against 21.489 °C fine. The single patch exported 181,469.381 J across 96 subfaces, matching energy lost from the heated cube after accounting for input. The representative patch exported only 158.094 J. Short-duration evidence with these much slower coefficients cannot establish general coarse accuracy.

A single coarse temperature cannot resolve tangential gradients. In separate 1 kW, 16 s checks, moving a heater from inside a patch to the seam-adjacent cell increased maximum error on the neighboring coarse side from .121 to .481 K. Heat also reached the adjacent fine block. The local RMS box was [−8,4) × [−4,8) × [−4,8). Whole-volume RMS hides much of this error. [Probe controls](evidence/sandbox.3c/probes/patch-pulses.json)

## Operating cost

[Worker](../benchmarks/Spatial.Benchmarks/RefinementWorker.cs) · [Raw records](evidence/sandbox.3c/workers/) · [Summary](evidence/sandbox.3c/summary.csv) · [Comparison](evidence/sandbox.3c/comparison.csv) · [231 windows](evidence/sandbox.3c/windows.csv) · [Operations](evidence/sandbox.3c/operations.csv) · [Plot](evidence/sandbox.3c/cost.png)

33 fresh x64 Release processes, three rotated runs of each case, no replacements or supplemental workers. One Ryzen 7 7800X3D, Windows 10 19045, .NET 11.0.1, concurrent workstation GC. Warm at least .75 s elapsed and eight cycles, restart, measure seven 48 s cycles. Each cycle includes 24 advances of 2 s, 12 changed publications and 24 acquisitions with a point, 64-point batch and source-box mean. Include occupancy publishing and binding on edits. At illustrative 10 Hz advance and 5 Hz publication, divide cost per simulated second by three for a 60 Hz tick. Ranges are the three workers' medians of window averages, in µs. Nested columns are part of complete elapsed time. Cold setup, separate diagnostics and display are excluded.

| Case | Step duration | One advance | One publication | Complete / simulated s | Complete / tick |
|---|---:|---:|---:|---:|---:|
| Wall fine | 1 s | 1,307–1,519 | 23.8–61.3 | 1,110–1,188 | 370–396 |
| Wall local | 1 s | 166–169 | 12.5–12.8 | 88.8–90.9 | 29.6–30.3 |
| Synthetic coarse | 2 s | 9.72–9.92 | .69–.94 | 5.32–5.48 | 1.77–1.83 |
| Synthetic fine | 1 s | 1,314–1,398 | 229–232 | 713–758 | 238–253 |
| Synthetic local | 1 s | 55.1–56.4 | 9.41–9.58 | 30.4–31.0 | 10.1–10.3 |
| Representative fine | 2 s | 656–659 | 135–145 | 359–367 | 120–122 |
| Representative local | 2 s | 27.6–28.0 | 9.08–9.38 | 16.6–16.8 | 5.54–5.60 |

The synthetic fine and local limits are 1.667 s, coarse 26.667 s. Representative fine and local limits are 6,377 and 6,447 s. Natural requests take one or two substeps accordingly. A worker processes 168 or 336 steps over 336 simulated seconds. These operational comparisons include native publication behavior. The accuracy table separately uses common steps. The fine wall case includes 3B's full remapping, so its 12.2–13.4× speed ratio reflects both mapping and representation. Synthetic source speed ratio was 23.0–24.9× and representative 21.4–22.1×. Ratios use opposite endpoints of worker ranges. They describe measured costs with the documented accuracy differences.

**Variation.** The largest slowest/fastest window ratio was 1.30, in a fine wall worker. Wall local process CPU was 31.25 ms versus 29.85–30.58 ms elapsed. Fine wall CPU was 422–469 ms versus 382–406 ms elapsed. Some shorter cases measured zero CPU at the timer's coarse granularity. Synthetic coarse elapsed was only 1.80–1.85 ms per worker. Neither short timings nor GC counts predict sustained interactive performance.

### Local reconciliation and distributed detail

Pin the source first and stride 733 modulo 2,048 in X-fastest order. The same 1 m material change at (−1,1,1) occurs twice per 48 s cycle. Every pinned case follows 2,048 + 63P leaves. Underlying occupancy and heating stay fixed. [Population cost](evidence/sandbox.3c/population.png) · [Memory](evidence/sandbox.3c/memory.png) · [Edit work](evidence/sandbox.3c/mapping.png)

| P / volume | Leaves | Faces / seam subfaces | Advance µs | Bind µs | Publish µs | Complete µs/s | Live B |
|---|---:|---:|---:|---:|---:|---:|---:|
| 1 / .049% | 2,111 | 5,866 / 96 | 54.8–55.2 | 9.25–9.35 | 9.04–9.45 | 30.7–31.0 | 548,744 |
| 8 / .391% | 2,552 | 7,444 / 704 | 64.9–68.8 | 9.15–9.55 | 9.62–9.75 | 35.9–37.8 | 588,104 |
| 64 / 3.125% | 6,080 | 20,083 / 5,584 | 146–149 | 16.3–17.1 | 11.2–11.7 | 77.0–78.7 | 903,224 |
| 256 / 12.5% | 18,176 | 62,581 / 20,336 | 399–401 | 12.2–13.5 | 19.1–24.1 | 206–211 | 1,970,264 |

One trusted edit classified one parent and read 64 points for the mixed state, zero points on homogeneous restoration. Recompute face records for the parent and face neighbors, then local leaf limits. At 1, 8 and 64 patches this rebuilt 255 records and 70 leaf limits. At 256, an adjacent fine block raised those counts to 429 and 133. There is no scan over all unrelated children on an edit. **The final stability minimum still visits all 2,048 parent limits.** Publication copies all parents and leaves. Deferred blocks are checked during advancement.

Wall construction classified 2,048 regions and read 8,192 points. Cold thermal setup took 12.82–13.09 ms local versus 29.96–30.52 ms fine after geometry preparation. Local classification took 5.73–5.84 ms, face preparation 2.41–2.56 ms and stability .875–.905 ms including cold overhead. One door change rebuilt 981 records and 322 leaf limits. Timed binds averaged 15–20 µs per request against 3,323–3,615 µs dense. The first cycle begins with one already-closed request. Later cycles have six effective transitions. Separate wall diagnostics measured same-publication binding at 3.8–4.3 ns, full classification fallback at 192–203 µs, fresh field reconstruction at 612–648 µs. Fallback still updates only changed regions after classification. Different warm histories produced substantial variability, including 309–325 µs distributed fallback at 64 patches versus 42–47 µs at 256. Do not infer a smooth scaling law.

Across patch workers, bulk acquisition cost 6.6–7.6 ns, point reads 15.7–17.8 ns, a 64-point batch 464–495 ns and box reads 25–292 ns. In the single synthetic patch diagnostic the exchange phase took 23.3–23.6 µs per step and 64 source applications .18–.19 µs. Clocks and loops contribute. Scratch swaps outside those phase timers remain in full advancement.

### Allocation and lifetime

| Case | Current live B | Snapshot payload B | Allocated / publication B | Two extra readers B |
|---|---:|---:|---:|---:|
| Wall fine | 7,471,904 | 1,048,576 | 1,048,760 | 2,097,520 |
| Wall local | 1,211,456 | 105,476 | 105,720 | 211,224 |
| Source coarse | 117,560 | 16,384 | 16,568 | 33,208 |
| Source fine | 7,473,512 | 1,048,576 | 1,048,760 | 2,097,520 |
| Source local | 548,744 | 41,468 | 41,712 | 83,208 |
| Distributed 256 | 1,970,264 | 169,988 | 170,232 | 340,320 |

Live estimates use a pre-existing scene and forced managed collection only after timing. Extra readers span advances with unchanged geometry. Dense observations share capacities. The wall patch writer holds 80,896 B per energy or capacity array in aggregate and 502,144 B of links across blocks. Publication packs energy, masks and offsets in separate arrays. After reader release the live delta from current was zero for patch workers. Across independent 128-cycle split/merge diagnostics the empty field returned to 2,048 leaves, 5,632 links, zero transaction residual and 24–4,536 B measured live difference. A split allocated 12,344 B and merge about 1,832 B including neighbor preparation. Both phases varied by warm history, about 13–32 µs and 11–21 µs respectively.

The runtime reported an 85,000 B LOH threshold. Although a wall snapshot totals over 100 kB, each individual array is smaller than the threshold. At 256 patches the 145,408 B energy array alone exceeds it. This is inferred placement. Last reported LOH size ranged from 3.74 to 3.88 MB at 256. No timed observation allocation was recorded. Advance allocations over each entire worker were zero for walls, 24 B for most other cases and 8,056 B at 256 patches. Wall local allocated 10.44 MB total versus 265.64 MB fine.

Wall fine recorded 26–40 collections per generation with 2.21–4.41 ms aggregate pause. Of 39 advance intervals including edits and reads exceeding 5 ms across three runs, 22 coincided with pause deltas. Wall local had none of either. Distributed 256 had 3–4 collections per generation, .77–1.89 ms total pause and no interval over 5 ms. Other local cases had zero measured collections. No causal attribution or rare-event guarantee follows. These are unpaced headless results. Godot replays checked correctness only.

## Decisions

| Preregistered gate | Disposition | Reason |
|---|---|---|
| Structure | Supported | Exact wall, gaps and occupancy with a coarse background. Dense 4 m correctly rejected unsupported geometry. |
| Energy and transitions | Supported | Independent face and energy reconstructions, explicit transfers, deferred merge within .01 K. |
| Local numerical agreement | Unsupported overall | Door targets and 1 K maximum pass. Synthetic mean, recovery and profile targets fail. General physical accuracy remains inconclusive. |
| Cost and memory | Supported | Both primary comparisons exceed 2× and 25% savings across worker envelopes. Live reductions 83.8% wall and 92.7% source. |
| Locality | Supported for mapping | Full edit locality is limited by the global stability reduction. Missing provenance requires complete classification. |
| Simplicity | Supported | Ordinary reads stay independent of layout. No changes to Core, Wind, Flow or the accepted dense solvers. |

The conventional directory sufficed. No evidence here requires deeper hierarchy, automatic gradients, local subcycling, sleeping or a storage redesign. The [Sandbox.4A plan](Sandbox.4A-plan.md) starts with the canonical 7 × 7 wall for [adaptive downstream wind](ADAPTIVE_DOWNSTREAM_WIND.md). Execution requires separate authorization. Count represented area only once, aggregate contributions in deterministic order and test profiles separately from integrated flux. Geometry updates can be local while their influence propagates farther. Directional airflow needs its own balance and invalidation evidence.

## Verification and reproduction

[176/176 Release groups](evidence/sandbox.3c/release-tests.txt), [builds and Godot checks](evidence/sandbox.3c/verification.txt), independent [thermal](evidence/sandbox.3c/independent-thermal.json), [occupancy](evidence/sandbox.3c/independent-integration.json), [wind](evidence/sandbox.3c/independent-integrated.json), [active](evidence/sandbox.3c/independent-flow.json) and [responsive](evidence/sandbox.3c/independent-response.json) integrations passed. Original Sandbox passed 28 checks at three sizes and 32 rendered checks. Expanded Compact passed 368,119 points across seven destinations. Thermal headless and rendered JSON matched through reset and return. [Regression](evidence/sandbox.3c/regression.txt) · [Thermal checks](evidence/sandbox.3c/check-thermal.txt) · [Campaign](evidence/sandbox.3c/campaign.txt)

Use a fresh directory in a clean checkout. Collection used the tested revision. Reporting scripts are included with these results. Omit both `-Directory` arguments to regenerate archived tables and plots.

```powershell
$out = (New-Item -ItemType Directory artifacts/replay-3c).FullName
$env:THERMAL_EVIDENCE = "$out/probes"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Thermal.ps1 -Output "$out"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Sandbox2.ps1 -Output "$out/regression"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox3C.ps1 -Output "$out"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox3C.ps1 -Directory "$out"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Plot-Sandbox3C.ps1 -Directory "$out"
```
