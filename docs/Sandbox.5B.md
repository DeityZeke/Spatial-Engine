# Sandbox.5B · Independent air and heat resolution at an opening

**Qualified yes for the fixed-rate channel.** Projecting 536 air volumes then driving 2048 heat cells preserved the measured local pulse and balance gates. Mixed air reduced median setup and complete replay time in each of three processes. Large timing shifts, a worse maximum call and nearly proportional memory growth with empty extent limit that result. The method does not establish a cheaper A1 wind generator, accurate absolute ventilation or local repair.

| Open channel or matched replay | Fine air | Mixed air |
|---|---:|---:|
| Global air unknowns | 1985 | 536 |
| Additional 4³ local solves | 0 | 8 |
| Peak absolute lifted imbalance at unit strength, m³/s | 7.89e−12 | 8.24e−12 |
| Worst uniform drift over 60 s, K | 9.97e−8 | 9.35e−8 |
| Probe arrival, s | 0.2 | 0.2 |
| Eastward leg absolute doorway heat, J | 15219.72 | 15249.69 |
| Reversed leg absolute doorway heat, J | 756.90 | 781.32 |
| Fresh setup median, ms | 2.725 | 1.005 |
| Complete 10 s replay median, ms | 6.866 | 3.157 |
| Reclosure to valid rates median, ms | 0.581 | 0.298 |
| Worst measured window call, ms | 15.69 | 21.36 |
| Managed bytes retained at open | 540592 | 520112 |
| Approximate allocation per complete replay, MB | 6.16 | 4.23 |

Timings above are medians of primary worker medians, with worst calls across their measured windows. Duplicate controls are separate. [Plan](Sandbox.5B-plan.md) · [Versioned corrections](Sandbox.5B-control-note.md) · [Evidence directory](evidence/sandbox.5b/) · [Lab](Thermal-QuickStart.md#independent-air-and-heat-grids)

## What was held fixed

The signed 32 × 8 × 8 m channel has a 1 m insulating partition at x = 0, pierced only by [0,1)³. Each end carries 1 m³/s total across 64 m², in opposite senses. Thus the single opening **must** pass 1 m³/s in steady flow. Reproducing that constraint checks connectivity and balance. The distribution near the opening, heat reaching the other side and reversal response are independent measurements. 5A T3 can change both port rates and therefore answers a different question.

The [channel fixture](../fixtures/Scaling/Opening.cs) starts each quantitative pulse open, 20 °C except for 30 kJ at (−0.5, 0.5, 0.5) m. A 3 kW source runs there for one second, then is removed. East through 4 s, west through 8 s, zero forcing and closure through 10 s. Heat publishes every 0.2 s. Accuracy uses four 0.05 s substeps per observation. The accuracy control measures every relevant cell. Canonical timing reads one published point, (1.5, 0.5, 0.5). Synthetic 5A capacities, conduction, frozen upwind donors and the material replacement ledger remain in effect. The pure transport controls disable conduction. Heat alone owns the energy.

## Partition, projection and mapping

[PortAir](../fixtures/Scaling/PortAir.cs) acquires E16 normalized A1 mode 4 against the same immutable occupancy publication as heat. Origins are aligned integer metres. The fine reference reads each known air center. The candidate classifies aligned 4 m parents, skips full solids, descends at mixed geometry and the aperture, then tests the length of the componentwise velocity range across eight corners against 0.5 m/s. A retained block uses their mean. This sampling rule can miss interior variation. Neighbors beyond fine detail can remain coarse. Room membership and general moving regions are outside the experiment.

| Initial open work | Fine | Mixed |
|---|---:|---:|
| Air geometry classifications / point reads | 0 / 2048 | 32 / 256 |
| Unit response samples, including probes | 1985 | 705 |
| Coarse leaves / 1 m air leaves | 0 / 1985 | 23 / 513 |
| Internal links / port links | 5330 / 128 | 1463 / 8 |
| Global CG iterations | 141 | 106 |
| Local cells / total local iterations | 0 / 0 | 512 / 64 |
| Active lifted thermal faces | 5458 | 5458 |

Both pay upstream A1 work. The archived counters show 192 queries, 2048 classifications, 128 fine reads and 2048 output writes apiece. Thermal setup separately maps 2048 points, including solids. The mixed partition visits four mixed parents. One additional parent fails the sampled variation test. The candidate retains a dense owner index, per-cell residuals, a lifted face list and the heat consumer’s active array. Lift scratch includes three rates per cell and west boundary rates. Dense 5A heat still retains its material map, capacities, conductive faces, energy buffers and publication. Only the air projection is compressed. No hidden full fine pressure projection or whole-domain fallback was used.

[Weighted correction](../fixtures/Scaling/PortProjection.cs) uses the mean of incident leaf normal velocities times shared area as tentative q. A coarse–coarse interface has area 16 m². A fine subface has area 1 m². Conductance g is area divided by normal center spacing (1, 2.5 or 4 m internally). Free exterior faces use the half-width to the reservoir. Fixed ports have zero correction weight. With outward incidence B, solve B diag(g) Bᵀ p = Bq and subtract diag(g) Bᵀp. The potential has no calibrated pressure units. Prescribed boundary contributions remain on the right-hand side.

Free internal links define components. Reject incompatible ungrounded components above 1e−10 m³/s. Adjustable reservoirs anchor potential to zero. Closed components start from zero and receive a zero-mean gauge without altering imposed rates. Reject nonpositive search curvature, nonfinite results, recurrence residual above 1e−11 at the cap (1400 global, 128 local) or re-summed imbalance above 1e−9 m³/s. The legacy T3 comparator retains 5A’s own solver and stopping rule.

A coarse face distributes its rate by area. Fine subfaces keep their individual signed rates. Each velocity component varies linearly along its own axis between corresponding opposite subfaces. If a homogeneous block still has a local imbalance above 1e−11, correct only its 144 strictly internal faces with all exterior subfaces frozen. Verify the original tile totals and re-sum every final heat-cell balance. The eastward mixed channel had zero measured tile-total error. Dynamic timestep limits use every actual outgoing rate, even above the input wind ceiling, and the minimum of the conductive limit and 0.8 volume / outgoing rate. The matched fine and mixed performance replays each needed 50 native steps.

## Accuracy and first limits

[Trace](evidence/sandbox.5b/pulse.csv) · [Gates](evidence/sandbox.5b/quality.csv) · [Probe plot](evidence/sandbox.5b/probe.svg) · [Downstream plot](evidence/sandbox.5b/downstream.svg) · [Raw matched results](evidence/sandbox.5b/portAccuracy.json)

| Model | First unmet requirement or limit |
|---|---|
| T0 | Passes zero-flow equivalence. No imposed advection. Its probe crosses +0.1 K by conduction at 1.2 s. |
| T1 | Passes the analytical row, reverse and offset controls. It concentrates the inlet in one row. Peak discrepancy of 4.08 K exceeds 1 K if substituted for the distributed fine response. |
| Fine | Passes structural and equilibrium gates. A numerical reference without independent physical ventilation validation. Fails extent independence. |
| Mixed | Passes structural, thermal and median cost gates on the channel. Fails the flat extent requirement and exhibits flagged runtime shifts. |
| T3 | Fails the fixed-rate contract by design. Open rates were +9.476 and −9.166 m³/s. Its peak temperature discrepancy reached 8.72 K against the prescribed case. |

Over 50 paired publications the mixed maximum peak difference was 0.02633 K, maximum air-cell difference within two cells of the aperture 0.02667 K and X centroid discrepancy 0.03818 m. Both crossed the probe threshold at the first observation, so finer arrival differences remain unresolved. At 4 s air beyond the wall held 15775.76 J fine and 15801.70 J mixed. Worst meaningful relative discrepancy was 0.165% downstream and 3.23% for accumulated absolute aperture heat, below 10%. For reference values below 100 J the largest discrepancy was zero against the 10 J gate. The closure exported 61.10 J fine and 64.51 J mixed at the replaced voxel. New material entered at 20 °C. No advective transfer crossed the reclosed door. Independent pulse reconstruction error stayed below 2e−10 J.

Uniform 50 °C and matching reservoir ran for 1200 steps. Physical differences between R = 20 °C and −273.15 °C peaked at 9.04e−8 K fine and 8.49e−8 K mixed. Independent reconstructed ledger discrepancies at the absolute offset were 2.98e−8 and 1.04e−5 J. Both passed max(1e−7 J, 1e−9 times absolute-account scale). The ledger includes heater, material imports and exports, and separate signed reservoir flows. Uniform drift was sampled every publication. All-fine and mixed results share an operator, so agreement establishes consistency only at this stimulus and accuracy.

### Independent heat detail and edit reach

[Controls](evidence/sandbox.5b/portChecks.json) · [Patch step](../src/Spatial.Thermal/PortPatch.cs) · [Test code](../examples/Spatial.Scaling.Sample/PortChecks.cs)

* The single-opening room uses the channel partition with both far ends sealed. Each chamber then has only that one connection. Net exchange was +3.45e−12 m³/s fine and −1.50e−12 mixed. Forcing the sealed twin at fixed rates correctly rejected two incompatible components despite global cancellation. The zero-rate twin accepted two disconnected components. Forced zero iterations, unavailable wind and heat coverage and stale rates were rejected.
* Two 1 m³/s paths in opposite directions across one 4 m thermal face had zero net volume. A 50 °C donor and returning 20 °C air moved 15000 J in half a second in either orientation. Frozen donors and a single shared update preserved the ledger. Summing rates before choosing donors would lose this transfer.
* The original centered receiver obtained zero heat. The [replacement stimulus](Sandbox.5B-control-note.md) used the strongest incoming face at x = −4. The heater at (−4.5, −3.5, −3.5) was refined before injecting 30 kJ. The receiver split **before** committing transport. The 3C channel had 284, 347 then 410 thermal leaves, two splits, no merges and zero split residual. The stable limit fell from 0.68162 to 0.52004 s. At 0.05 s the 0.202775 m³/s subface delivered 304.161794 J, within 1e−12 J of the dense control. The receiver split rebuilt 610 thermal face records, touched 194 stability leaves and required no new material classifications, wind reads or projection. Air stayed at 536 unknowns and one build. The separate dense check reused the same lifted rates. This isolated zero-conductivity step requires zero excess leaving the ports.
* Strength 0.25 → 1 retained the same solve. Reversal and reclosure rebuilt. A distant solid at (−12, −3, −3) caused a full remap, A1 reconstruction and global projection in both variants. Comparing old and new face rates at 1e−9 m³/s found 2752 changed faces reaching a donor-side X coordinate of −0.5 m. Old thermal, occupancy and wind observations remained stable. No local repair claim.

## Setup and complete cost

[Per-process results](evidence/sandbox.5b/timings.csv) · [Stage timings](evidence/sandbox.5b/phases.csv) · [Noise gates](evidence/sandbox.5b/gates.csv) · [Setup plot](evidence/sandbox.5b/setup.svg) · [Complete plot](evidence/sandbox.5b/elapsed.svg)

Three independent Release processes on the [recorded CPU](evidence/sandbox.5b/cpu.json) rotated fine, duplicate fine and mixed, then reversed order. Per key, one first trial, four warm-ups and six windows of twelve independent 10 s replays. The setup clock runs from new world through first valid rates. Complete elapsed includes that setup, all publications, reads, reversal and closure. Native advancement uses the full common observation interval and subdivides as needed. No diagnostic cell scans inside canonical calls. [Raw 1](evidence/sandbox.5b/portTime1.json) · [Raw 2](evidence/sandbox.5b/portTime2.json) · [Raw 3](evidence/sandbox.5b/portTime3.json)

| Worker | Setup fine → mixed ms | Saving | Replay fine → mixed ms | Saving | CPU fine → mixed ms per simulated s |
|---|---:|---:|---:|---:|---:|
| 1 | 2.725 → 0.902 | 66.9% | 6.866 → 3.035 | 55.8% | 0.933 → 0.521 |
| 2 | 3.022 → 1.005 | 66.8% | 7.661 → 3.157 | 58.8% | 0.846 → 0.564 |
| 3 | 2.501 → 1.109 | 55.7% | 6.375 → 3.653 | 42.7% | 1.128 → 0.716 |

**Setup and complete elapsed both cleared the frozen material gates.** For each phase, divide the absolute duplicate median gap by the smaller median. Twice the worst gap across processes gave 43.81% for setup and 38.92% for complete elapsed. Each exceeded the 10% floor. **Stability remains inconclusive.** Mixed elapsed medians dropped 57.5–65.9% between the first and last three windows. The four warm-ups did not remove runtime transitions. Keep every window. These are observed aggregate savings on one short workload. They do not support a stable latency guarantee. CPU uses total process deltas across 720 simulated seconds per key and worker. Timer resolution, GC and runtime work can affect these short measurements.

First-use setup spanned 14.51–62.83 ms fine and 17.91–51.89 ms mixed. First complete trials spanned 22.32–81.35 and 23.26–76.40 ms respectively. Only the first ordered key per process was process-cold. Measured reversal medians across primary rounds were 2.36–2.47 ms fine and 0.855–0.936 ms mixed. Reclosure, including occupancy publication, material remap and valid stopped rates, took 0.509–0.680 and 0.260–0.306 ms respectively. Worst mixed window setup was 21.49 ms and worst mixed reclosure 7.37 ms. Peak call includes an edit when present and one advance through observation.

| Worker 1 per-replay phase medians, ms | Fine | Mixed |
|---|---:|---:|
| Occupancy creation / initial thermal map | 0.009 / 0.129 | 0.008 / 0.092 |
| A1 preparation | 0.342 | 0.316 |
| Partition and interior links / port assembly | 0.670 / 0.012 | 0.162 / 0.003 |
| Global projection | 3.754 | 0.797 |
| Lift including local solves / bind to heat | 0.321 / 0.229 | 0.317 / 0.234 |
| Occupancy edit / thermal remap | 0.004 / 0.082 | 0.003 / 0.067 |
| Source registration and removal | 0.00085 | 0.00080 |
| Advancement including source deposition | 1.083 | 0.998 |
| Publication / probe | 0.025 / 0.0023 | 0.034 / 0.0023 |

Independent medians need not sum. Setup, reversal and edit-to-valid are inclusive. Fewer projection unknowns paid for the mixed result. A1 still prepared at 1 m and the fine face lift still covered the entire thermal domain.

### Memory and empty extent

[Retained and timing measurements](evidence/sandbox.5b/portExtent.json) · [Extent table](evidence/sandbox.5b/extent.csv)

The retained test collected outside timing. The open mixed case saved 20480 managed bytes (3.79%). Preparing air after constructing heat allocated 1.395 MB versus 2.019 MB fine. Heap growth sampled at the end of setup before collection was 1.409 versus 2.031 MB. Peak process working set observed across this diagnostic was 75.31 MB. That process high-water mark includes prior trials. End-of-stage heap samples cannot isolate a per-method instantaneous peak. Large-object heap segment size changed by 721096 versus 1245528 bytes, including fragmentation and retained space. Each active 5458-face array alone has 130992 bytes of payload at 24 bytes per face. The retained lift list and construction buffers add traffic. Segment growth is not an allocation counter. Per primary worker, measured windows saw 30–33 mixed gen2 collections with 7.90–8.96 ms cumulative pauses, versus 66–67 and 17.67–17.99 ms fine.

| Same content and demand, 32 → 64 m length | Fine | Mixed |
|---|---:|---:|
| Global unknowns | 1985 → 4033 | 536 → 568 |
| Wind center samples | 1985 → 4033 | 705 → 961 |
| Interior link count | 5330 → 10962 | 1463 → 1527 |
| Port link count | 128 → 128 | 8 → 8 |
| Port assembly ms | 0.0129 → 0.0236 | 0.0031 → 0.0033 |
| Interior assembly ms | 0.915 → 1.114 | 0.197 → 0.211 |
| Projection ms | 4.194 → 10.728 | 0.810 → 1.044 |
| Lift ms | 0.395 → 0.573 | 0.441 → 0.611 |
| Complete replay ms | 7.46 → 15.58 | 3.29 → 5.39 |
| Retained bytes | 540592 → 1071408 | 520112 → 1009968 |

One diagnostic, five windows of four trials per cell. Port assembly includes finding boundary leaves. Mixed interior assembly alone grew about 7%, but projection grew 29%, lift 39% and retained memory 94%. Even air-related managed retention grew from 395192 to 768312 bytes with unchanged port count. A1 classifications, writes and dense heat mapping grew from 2048 to 4096. Both fail the 10% extent-flat requirement. The diagnostic control replays at 32 m took 2.41 ms T0, 2.41 ms T1 and 10.70 ms T3. These single-process controls do not enter the material speed comparison.

## Workshop transfer beyond the fixed channel

[Original workshop replay](evidence/sandbox.5b/portWorkshop.json). One additional comparative sequence on the 64 × 32 × 64 m 5A workshop with its other windows. Start at 30 °C inside, 20 °C exterior, transmitting materials, 5 kW source. Two seconds each of closed calm, open east at 1 m/s, open west at 1 m/s and closed calm after removal. Each used 40 steps per stage and ten publications per stage. These **adjustable** ends let the door rate emerge. The new fine and mixed solves use half-cell exterior distance. Legacy T3 has unit exterior weight. None is a measured physical ventilation reference.

| Adjustable replay | Legacy T3 | Fine | Mixed |
|---|---:|---:|---:|
| Eastward opening m³/s | 22.552 | 22.553 | 22.189 |
| Reversed opening m³/s | −10.990 | −10.981 | −11.073 |
| West plume after reversal, kJ | 86.42 | 86.35 | 86.93 |
| Open edit to valid, ms | 472.78 | 343.23 | 95.31 |
| Reversal to valid, ms | 469.21 | 347.83 | 95.93 |
| Reclosure to valid, ms | 473.03 | 352.84 | 101.63 |

Open east mixed had 16630 global unknowns, 274 local solves over 17536 cells and 24973 wind samples versus 89773 fine. Both used 131072 A1 classifications and output writes, 10760 upstream fine occupancy reads and 263863 active heat faces. The largest mixed face rate was 5.447 m³/s at 1 m/s input. Enforce the actual summed donor bound. The mixed result is close to the fine model on these two exposures. Neither one replay nor a forced aperture match qualifies general accuracy. Even a 95 ms rebuild is substantial uninterrupted work.

## Laboratory and verification

[Quick start](Thermal-QuickStart.md#independent-air-and-heat-grids) · [Heating](evidence/sandbox.5b/heat.png) · [Open](evidence/sandbox.5b/open.png) · [Reverse](evidence/sandbox.5b/reverse.png) · [Reclosed](evidence/sandbox.5b/shut.png)

The lab begins with one second of closed heating before opening, so its screenshots illustrate the edit sequence separately from the quantitative pulse. [Headless](evidence/sandbox.5b/headless.json) and [rendered](evidence/sandbox.5b/rendered.json) states matched byte for byte. Both printed the exit marker and returned zero without errors. See [headless log](evidence/sandbox.5b/headless.log) and [rendered log](evidence/sandbox.5b/rendered.log).

[Release solution](evidence/sandbox.5b/build.txt) and [Godot](evidence/sandbox.5b/viewer.txt) built with zero warnings and errors. [Regression log](evidence/sandbox.5b/regression.txt) covers 176/176 groups, independent binary and thermal consumers, existing 3A–3C checks, occupancy, Sandbox and historical wind tests through G2. The 5A analytical, uniform, workshop and directional results matched excluding timers. [Scaling](evidence/sandbox.5b/verify.txt) and [F2](evidence/sandbox.5b/f2.txt) also passed. Report validation passed 268 checks. All six CSVs and four SVGs reproduced byte for byte.

[Replay script](../scripts/Run-Sandbox5B.ps1) provides Verify, Screen, Bench, Lab, Report and All phases on a fresh directory. The corrected Screen path uses the incoming seam stimulus. For archived regeneration only, use a copy of the evidence so the third attempt revision and error remain available.

```powershell
$copy = Join-Path 'artifacts' ("opening-report-" + [guid]::NewGuid())
Copy-Item docs/evidence/sandbox.5b -Destination $copy -Recurse
dotnet build examples/Spatial.Scaling.Sample -c Release
powershell.exe -ExecutionPolicy Bypass -File scripts/Run-Sandbox5B.ps1 -Phase Report -Output $copy
```

**Provenance and limits.** Started at `08524d6`, frozen plan `e69666a`. Initial implementation `84c3354`, compatibility correction `9d2de2c`, coverage fixture correction `c2117c4`, accuracy series `301384c`, seam stimulus correction `b199ab2`, final diagnostics and canonical timing `1043bb4`, lab `1003fc7`, [verified implementation](evidence/sandbox.5b/revision.txt) `24759a9`. The [failure history](Sandbox.5B-control-note.md) records the three incomplete diagnostics and their original evidence. The fourth combined final controls, extent, memory and workshop. [Final worker](evidence/sandbox.5b/portFinal.json) passed. All three Release timing processes completed without retries. Two Godot hosts including one rendered launch. Even counting the workshop sequence as an integrated host gives three. No budgets extended. No lighting or smoke work. Preserve the [supplied proposal](SPATIALLAB_LIGHT_FIELD_PROPOSAL.md) separately. Stop at 5B.
