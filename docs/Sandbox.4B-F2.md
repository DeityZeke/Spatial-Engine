# Sandbox.4B-F2 — Scalar recovery, expiry and inactive work

[Plan](Sandbox.4B-F2-plan.md) · [Archive](evidence/sandbox.4b-f2/) · [Lab and reproduction](Scaling-QuickStart.md#f2-window-filters) · [Future graph research](PERSISTENT_WIND_PROPAGATION_GRAPH.md)

Start `b2ae14570f456e2c09f0ec984e555b7e4f0ecf3b`, plan `5f31d65`, [tested implementation](evidence/sandbox.4b-f2/revision.txt) `eb3e4f89192ab41901feb80a77bae36204b1b56f`. Use `git log -1 --format=%H -- docs/Sandbox.4B-F2.md` to resolve the evidence commit. [4B-F](Sandbox.4B-F.md) accepted with limitations. No adoption or production change.

## What changed

One metre, Float32 published samples, original double transport and signed accounts. Keep local reach 6 and upstream 2. E16 uses 16 m for exchange and recovery. E3 shortens both, changes wake and external supply, and remains experimental for exposed environments. Preserve E16 and restricted no-supply controls, especially the open duct. Compare each filter within distance and layout. No new physics, scheduler, persistent state or automatic choice.

- **FXA** still builds live words by scanning all lanes. It expires, cuts or opens behind obstacles, clears exchange and both cue buffers, copies self expiry, tests eligible edge owners and projects future obstacles. After pairs, restoration scans all lanes for open air here and ahead, applies expiry, then handles positive exposed supply, damping, final reset and halo. The roof pass is one word per row. Preserve F0 and the unfiltered restoration path. The shared scalar apply routine and optional diagnostic hooks mean this is a fresh control in the same build. Its binary differs from the historical one.
- **R** uses the union of live rows and both ends of every frozen candidate edge. An unchanged live cell can still require recovery. A previously inactive recipient can become live. Only a live lane or a recipient can reach nonzero expiry. The conservative union includes zero and tiny pairs. Retain old eligibility and row-major order. Reuse the X owner array after pairs. A single dirty word records all rows whose cues or exchange might be read again, even across a gap. Before next use clear those rows or clear the whole plane when all rows were dirty.
- **E** leaves self expiry in place. Incoming contributions are the maximum of the neighbors' frozen indices on meaningful transfers. Combine by maximum with self after all pairs. Every contribution belongs to an eligible endpoint. Clear every nonzero entry upon use even if it loses to self. New solves start with fresh zeroed arrays. A zero means no contribution. There is no extra discovery loop.
- **W** uses prior live words including activations during restoration, unioned with previous solid AND current air. Anything else has neither old expiry nor an opening. Enumerate in original order, expire before cut/open and write the new word once. Temporarily reuse X owners before edge discovery. **C** applies all three. U and UC are direct U2 with FXA and C.

[Implementation](../src/Spatial.Flow/WindWindows.cs) · [application](../src/Spatial.Flow/WindExpansion.cs) · [diagnostics](../src/Spatial.Flow/WindowStats.cs) · [matrix](../examples/Spatial.Scaling.Sample/WindowsMatrix.cs)

## Correctness

Before evaluating candidates [12 fresh controls](evidence/sandbox.4b-f2/baseline2.json) reproduced archived FXA field and front hashes, including both layouts and distances. Cold plain times here establish provenance only. [Differential suite](evidence/sandbox.4b-f2/check2.log) passed 7,425,211 checks including earlier scalar assertions. [Small profiles](evidence/sandbox.4b-f2/matrix2.log) matched in 280 entries. [Streamed](evidence/sandbox.4b-f2/long2.log) matched in 42. No numerical relaxation.

The [tests](../examples/Spatial.Scaling.Sample/WindowChecks.cs) exercise 71 deterministic worlds with negative origins, partial and 64-bit rows, empty and solid planes, flat ground, one bit, corners, alternating and repeated obstacles, and 64 seeded random cases. Reuse nonzero scratch across planes, check E scratch exhaustion in audits, change roof coverage and combine expiry with new neighboring influence. A lane solid immediately before an exit was already cut, so a same-lane expiry still live through that solid is unreachable. The initial narrow fixture cuts the left lane at expiration. A [supplemental two-lane audit](evidence/sandbox.4b-f2/renewal2.log) keeps it open and proves that a simultaneous incoming extension restores the full lifetime at k=5 and k=18. All five implementations reproduced mixed 0.875 and restored 0.9166666666666666 or 0.8828125. This verification-only addition required no solver or gate change and no replacement measurements. Preserve final resets even at zero net exchange. Include sealed and unavailable cells, repeated door edits, immutable historical observations, unchanged binds and 120 Hz raw and smooth cohorts. No accepted invalid or closed movement. Include free wall, open and blocked duct, three and repeated posts, two checker sizes, two stands with clearing and the original workshop.

Audits compare direct component bits and state, plane/event/route order, accessibility offers and signed quantities. Captures hash sample state and all Float32 bits plus separate per-plane double input, expiry and changed flags, compare eligibility digests, visits, split/merge totals and resplit lags, geometry, adjustments, final output, supply, damping and rejections. Same layout requires exact outlet, cross-layout grouped summation uses the established 10⁻⁶ relative ledger rule with 10⁻⁶ floor. Preserve the fourfold speed bound and zero negative transport. Streaming compares full captured hashes and final plain ring contents. Hash equality is empirical evidence. No independent full-history copy for streamed worlds.

## Counting and timing

[Window and restoration work](evidence/sandbox.4b-f2/work.csv) · [Phase timings](evidence/sandbox.4b-f2/phases.csv) · [Raw small](evidence/sandbox.4b-f2/matrix2.json) · [Raw long](evidence/sandbox.4b-f2/long2.json)

- Lanes count every cross-section position times planes. Active counts live expiry after opening and before exchange. Live after includes recipients. Window visits test expiry and obstacle transitions. Restore visits test application, including eligibility and propagated expiry, on mixing planes only. Skipped rows have no candidates. Dense pass counts describe unconditional scans. A sparse pass may also visit every lane.
- Eligible means open at both planes with nonzero effective expiry. Exposed adds sky and exterior permission. Positive exposed can restore. Adjustments actually change the mixed amount. Final steps reset cues, with resetOnly counting previously changed lanes at zero net exchange. Starts include local openings and first received influence, extended counts incoming increases to active expiry, retired equals expired plus cut. Changes count transitions, including multiple operations in one plane.
- Bytes count explicit full expiry copies, exchange and cue clears, live-word clears and E scratch resets. Exclude implicit array zeroing, overwrites, unchanged front/anticipation arrays and memory-controller traffic. Mask stores include live and owner words. W and R mask timers measure candidate formation, including R dirty tracking, with clock overhead. Live updates and enumeration remain in the enclosing phases. No independent timing of each bit update.
- Phase measurements include diagnostic overhead. Window includes W formation, exchange includes clearing, copying, discovery, pairs and restoration, restoration includes roof, R formation and expiry application. Routing includes accessibility. Continue write time covers only that path. Observer time includes output validation. Do not sum nested clocks. Plain diagnostic builds remove capture. CPU time on a single short solve may fall below clock resolution.

## Decision runs

Windows, Ryzen 7 7800X3D, Release .NET 11, original Godot 4.7.2 Mono host with optimized Debug assembly. Fresh processes. See [environment](evidence/sandbox.4b-f2/dotnet.txt), [raw console 1](evidence/sandbox.4b-f2/bench1.json), [2](evidence/sandbox.4b-f2/bench2.json), [3](evidence/sandbox.4b-f2/bench3.json), [original 1](evidence/sandbox.4b-f2/original1.json), [2](evidence/sandbox.4b-f2/original2.json), [3](evidence/sandbox.4b-f2/original3.json), [per-round results](evidence/sandbox.4b-f2/timing.csv) and [summary](evidence/sandbox.4b-f2/summary.csv).

Each console process rotated all 48 entries using a coprime step. All met the warm-up rule after cold and pilot. Six sustained ≥200 ms windows after ≥1.2 s warm. Median window mean preparation excludes publication and 4,096 checksum samples. Full includes both. Compare with the faster FXA duplicate within each worker. The table shows medians across workers. The gate uses each worker separately. Noise is maximum slower/faster minus one, margin max(10%, twice noise). Absolute first/last three-window median drift above 10% invalidates the comparison. No timing retries. Timing code and raw latency arrays are in [Timing.cs](../examples/Spatial.Scaling.Sample/Timing.cs) and the archives. Per-round sample quantiles use nearest rank for tails. Do not pool workers.

### Matched preparation

All values ms per build except the last columns. U is U2 FXA. UC applies all filters. Ordinary uses the original adaptive consumer only. Sparse and dense are 64 × 32 × 64 m with 16 m and 4 m tree spacing. Tall is 64 × 64 × 256 m with 8 m spacing.

| Case | FXA | R | E | W | C | U | UC | C saved ms | C savings by round, range | Gate |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Sparse E16 | 4.722 | 4.157 | 4.721 | 4.011 | 3.420 | 4.730 | 3.539 | 1.302 | 26.7–27.6% | 10% |
| Dense E16 | 9.265 | 8.823 | 9.617 | 8.691 | 8.093 | 8.151 | 7.093 | 1.172 | 10.6–13.1% | 10% |
| Tall E16 | 39.556 | 35.633 | 41.618 | 34.759 | 33.140 | 40.787 | 34.829* | 6.417 | 13.9–22.6% | 10.52% |
| Ordinary E16 | 5.219 | — | — | — | 4.178 | — | — | 1.041 | 18.7–20.2% | 10% |
| Sparse E3 | 1.663 | 1.317 | 1.725 | 1.041 | 0.624 | 2.706 | 1.959* | 1.039 | 62.2–64.2% | 14.22% |
| Dense E3 | 5.326 | 4.715* | 5.348 | 4.717 | 4.041 | 5.304 | 3.879 | 1.285 | 19.0–27.1% | 10% |
| Tall E3 | 20.719 | 14.713 | 20.916 | 14.489 | 9.450 | 27.018 | 15.315 | 11.268 | 50.8–56.5% | 24.88% |
| Ordinary E3 | 3.432 | — | — | — | 2.522 | — | — | 0.910 | 26.4–27.1% | 10% |

Asterisks mark inconclusive comparisons due to drift. Dense R3 +23.8% and tall UC16 +31.4% in round one, sparse UC3 −24.4% in round three. The duplicate-stability test does not capture all between-worker variation. For example dense C16 took 9.74, 7.93 and 8.09 ms. Its first-round advantage barely clears the threshold. Treat these as machine-specific.

**C clears all eight comparisons.** No material regression in the other principal workloads. Retain C as a tested option. R and W individually clear sparse at both distances. At dense E16 they saved 0.442 and 0.574 ms respectively, below the gate. Tall W16 improved 10.41–15.05%, just missing the 10.52% requirement in one round. Tall R3 and W3 both missed the higher noise gate despite saving about 6 ms. E alone clears none and cost an additional 2.06 ms in the tall E16 median. A copy can be cheaper than the replacement stores. The full comparison measures interaction, but without R+W it cannot establish the marginal benefit of adding E to that combination.

Median preparation savings relative to the median faster duplicate, ms and percent. Negative means slower. These descriptive values do not override drift or the three separate round gates.

| Fixture | R | E | W | C |
|---|---:|---:|---:|---:|
| Sparse E16 | 0.565 (12.0%) | 0.001 (0.01%) | 0.711 (15.0%) | 1.302 (27.6%) |
| Dense E16 | 0.442 (4.8%) | −0.352 (−3.8%) | 0.574 (6.2%) | 1.172 (12.6%) |
| Tall E16 | 3.923 (9.9%) | −2.061 (−5.2%) | 4.797 (12.1%) | 6.417 (16.2%) |
| Sparse E3 | 0.346 (20.8%) | −0.062 (−3.7%) | 0.623 (37.4%) | 1.039 (62.5%) |
| Dense E3 | 0.611 (11.5%)* | −0.022 (−0.4%) | 0.608 (11.4%) | 1.285 (24.1%) |
| Tall E3 | 6.006 (29.0%) | −0.197 (−1.0%) | 6.230 (30.1%) | 11.268 (54.4%) |

**Uniform remains competitive.** Within U2, UC clears sparse E16, dense at both distances and tall E3 against U using the adaptive noise threshold as a proxy. There is no independent uniform duplicate. At dense E16 direct UC was faster than adaptive C in all rounds, median difference 1.00 ms. Dense E3 was close and changed order. E16 sparse changed order, and tall UC16 drifted. At E3 the adaptive advantage remains clear in tall forest and large in sparse, with the sparse direct comparison qualified by drift. No universal backend choice.

[Sparse plot](evidence/sandbox.4b-f2/sparse.svg) · [Dense plot](evidence/sandbox.4b-f2/dense.svg) · [Tall plot](evidence/sandbox.4b-f2/heightForest.svg)

### Historical context

Forest entries are adaptive / direct **full build plus handoff and 4,096 samples**, ms. F2 uses the labeled FXA and C rows, independently of faster-duplicate gate selection. Ordinary entries are adaptive median time to availability, ms. Earlier studies differ in timing windows, runtime conditions and reuse of diagnostic code. The original sandbox row was absent from the S canonical comparison. The old F ordinary data used three measured replays per host. Only this study's matched preparation table establishes F2 effects.

| Fixture | [4B-S](Sandbox.4B-S.md) E16 | [4B-F](Sandbox.4B-F.md) FXA16 | F2 C16 | 4B-F FXA3 | F2 C3 |
|---|---:|---:|---:|---:|---:|
| Sparse | 6.642 / 6.652 | 4.536 / 4.649 | 3.467 / 3.588 | 1.641 / 3.190 | 0.676 / 2.024* |
| Dense | 12.236 / 11.082 | 9.070 / 7.970 | 8.141 / 7.140 | 5.183 / 5.146 | 4.090 / 3.926 |
| Tall | — | 38.845 / 39.803 | 33.293 / 34.923* | 19.518 / 24.178 | 9.561 / 15.382 |
| Ordinary | — | ~5.05 | 4.044 | ~3.28 | 2.375 |

### Original sandbox

![Original availability](evidence/sandbox.4b-f2/ordinary.svg)

[Replay](../tools/Spatial.Viewer/ScalarReplay.cs) uses ordinary B, original navigation, terrain, 60 edits, 512 consumers at 30 Hz over 45 simulated seconds, 20 Hz environmental cadence and 12 Hz publication opportunities. Uniform +X at 5 m/s with smooth reads. The headless matched path excludes rendering, HUD and collision tests. Two warm and six measured trials per entry per process. Each trial made 61 builds and 1,289 unchanged acquisitions, avoiding 95.5% of potential rebuilds. Output still totals 7,995,392 records plus cue writes per trial. All per-distance particle checksums and workshop controls matched. Availability includes the wind update through reader access after obtaining geometry. Full time includes edits and consumers. This replay runs unpaced. No timer changes.

| Candidate | Median availability per host, ms | p99 range, ms | Worst, ms | Full trial FXA → C, ms | C CPU / sampling, ms |
|---|---|---|---:|---:|---:|
| C16 | 4.103 / 4.041 / 4.044 | 4.961–5.195 | 6.097 | 374.20 → 310.93 | 320.31 / 47.31 |
| C3 | 2.390 / 2.362 / 2.375 | 3.210–3.255 | 3.890 | 265.13 → 207.76 | 226.56 / 45.28 |

Both C medians clear 5 ms in all three hosts. Neither clears 2 or 1 ms. E16 still exceeds 5 ms in the tail. The sub-millisecond sparse C3 console result belongs to a different workload. Total trial reductions are about 16.9% and 21.6% versus labeled FXA. Individual rebuild latency remains the relevant cost when an edit blocks a consumer.

Illustrative ms of preparation per second at fixed frequencies, assuming linear repetition of measured ordinary mean rebuilds. Excludes unchanged reads, consumer work and scheduling. No paced test was run.

| Model | 1 Hz | 2 Hz | 5 Hz | 10 Hz | 20 Hz |
|---|---:|---:|---:|---:|---:|
| C16 | 4.18 | 8.36 | 20.89 | 41.78 | 83.56 |
| C3 | 2.52 | 5.04 | 12.61 | 25.22 | 50.44 |

### Resources

[Timing rows](evidence/sandbox.4b-f2/timing.csv) give wall and process CPU, sampling, handoff per build, allocated bytes per solve or full trial, sustained generation counts and total pause overlap. Round two dense C16 averaged about 2.352 MB allocated per solve. Median window CPU was 7.81 ms, sample 47 µs, handoff about 0.06 µs near timer resolution. Across 154 builds 52/51/51 collections and 4.61 ms pauses. Original C16 host two allocated ~144.29 MB per trial with 123/123/122 collections and 20.26 ms pause overlap across six measured trials. No forced collections.

The maximum observed managed sample in decision runs was 123,324,856 bytes. LOH after the most recent collection reached an observed 52,164,600 bytes. Console readings occur at window boundaries, original managed samples after each entry. These are coarse observations of heap use including garbage. Exact live-object peaks and large allocation counts remain unknown. Dense field arrays individually exceed the large-object threshold. Diagnostic raw files include process high water and solve scratch. No new per-cell objects. Optional diagnostic histories and churn arrays are outside solver scratch. Explicit row state fits existing buffers plus a dirty word and flags.

## Work removed

| Fixture | Recovery visits FXA → C | Window visits FXA → C | Active before pairs | Actual adjustments | R + W formation in C, µs |
|---|---:|---:|---:|---:|---:|
| Sparse E16 | 124,928 → 32,839 | 131,072 → 31,680 | 29,079 | 32,093 | 17.3 + 12.1 |
| Dense E16 | 129,024 → 74,096 | 131,072 → 73,720 | 69,930 | 71,218 | 41.7 + 19.2 |
| Tall E16 | 1,040,384 → 280,427 | 1,048,576 → 277,579 | 264,003 | 274,636 | 26.7 + 19.9 |
| Sparse E3 | 61,440 → 1,877 | 131,072 → 1,972 | 1,078 | 1,869 | 16.5 + 17.9 |
| Dense E3 | 129,024 → 22,901 | 131,072 → 24,481 | 15,308 | 22,070 | 3.4 + 3.0 |
| Tall E3 | 1,015,808 → 31,765 | 1,048,576 → 33,684 | 18,822 | 31,605 | 24.5 + 20.1 |

R alone removes the same recovery visits as C. W alone removes the same window visits. E eliminates 499,712 / 516,096 / 4,161,536 copied bytes in E16 and 245,760 / 516,096 / 4,063,232 in E3. C clears 1,817,620 / 2,299,516 / 9,389,624 bytes in E16 versus 3,014,656 / 3,112,960 / 25,100,288. A contiguous copy can be cheap. E replaces it with conditional stores and a maximum check. The full 64² restricted checker still visits all 65,536 recovery candidates in E16, adjusts none and clears 1,605,440 bytes versus 1,589,248. The filters do not eliminate every dense inefficiency.

### Height and output

![Window candidates](evidence/sandbox.4b-f2/vertical.svg)
![Scratch traffic](evidence/sandbox.4b-f2/traffic.svg)

For the fixed 64 × H × 256 stand, identical geometry at 16/32/64 m gave 245,063 / 277,579 / 277,579 C16 window visits and 244,018 / 280,427 / 280,427 recovery visits. The low ceiling clips some influence. C3 stayed at 33,684 and 31,765 throughout. The taller pair adds 524,288 records, 8 MiB of Float32 vector plus status payload. Plain C16 took 22.60 / 29.91 / 31.48 ms versus FXA 24.76 / 31.51 / 41.47. The C3 single observations were 5.36 / 9.20 / 7.21 ms. Treat these as diagnostics only. Height 128 and 256 stopped at the existing extent guard. No dense allocations or extrapolated times.

Each solve still writes one record per cell plus cue overwrites. Ordinary and principal small fields write 131,072 records (2 MiB) per build, tall 1,048,576 (16 MiB). Geometry, halo creation, dense distance and send setup, merge size map, anticipation distances, row masks, per-lane or per-beam propagation and outlet checks remain. The dense publication contract alone precludes constant total cost with increasing height. Removing that cost requires a separate output experiment.

### 2,048 m corridors

![Stream costs](evidence/sandbox.4b-f2/streamed.svg)

Single plain diagnostic preparations in ms, same 64 m width, 1 m grid and 16-plane overwrite ring. No arbitrary historical reads or full-field publication. Structural wide-world results remain separate. Seed 1729, random distribution, fixed 8 m trunks. The 8 m cases have 2,048 trees, and the 2 m case 32,768. Ring payloads are 512 KiB and 1 MiB, included in adaptive scratch estimates 1,283,073 and 2,564,097 bytes. Across the traversal write 4,194,304 or 8,388,608 records plus cues.

| Spacing / height | FXA16 | C16 | UC16 | FXA3 | C3 | UC3 | Geometry calls |
|---|---:|---:|---:|---:|---:|---:|---:|
| 8 / 32 | 373.10 | 210.52 | 184.02 | 89.42 | 44.16 | 63.13 | 122,880 |
| 8 / 64 | 313.19 | 227.31 | 229.56 | 147.45 | 53.48 | 108.87 | 131,072 |
| 2 / 32 | 357.29 | 321.67 | 276.38 | 215.99 | 171.60 | 170.34 | 1,204,224 |

First FXA16 is cold and especially suspect. Its instrumented geometry alone took 103.64 ms versus 5.69 ms in C16 with identical calls. Avoid interpreting that difference as saved geometry work. In the tall case window processing fell from 48.33 to 3.38 ms and restoration from 71.81 to 34.71, with pairs 40.29 and 40.07. C16 R/W formation took 0.245/0.196 ms. FXA expiry copy took 0.613 ms, three buffer clears 1.645 ms. C16 in the dense corridor still spent 120.76 ms routing, 47.66 geometry and 40.25 on pairs. Phase and plain runs differ.

## Recombination and possible reuse

![Immediate resplits](evidence/sandbox.4b-f2/resplits.svg)

[Churn table](evidence/sandbox.4b-f2/churn.csv) counts the next split at identical parent origin and side after a successful merge. Full lag histogram in the raw profiles, one index per metre. Sites still merged when observation ends are censored. Repeated counts are subsequent immediate pairs at previously observed sites, including separated recurrences. Geometry prediction tests the exact one-cell dilated footprint of the next front in already classified k+1 and k+2 planes, assigning overlaps to the nearer plane. The existing merge checks only the undilated next footprint.


| Corridor | Merges | Lag 1 | Lag 2 | Lag 3–8 | Lag 9+ | Unmatched | Geometry k+1 / k+2 | Repeat lag 1 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 8 m E16, both heights | 26,671 | 6,230 | 4,592 | 12,204 | 3,578 | 67 | 23 / 4 | 5,903 |
| 8 m E3, both heights | 43,166 | 6,556 | 5,443 | 17,423 | 13,636 | 108 | 3,001 / 2,297 | 6,332 |
| 2 m E16 | 31,346 | 17,825 | 6,674 | 6,589 | 236 | 22 | 3,877 / 4,137 | 17,599 |
| 2 m E3 | 31,563 | 30,966 | 586 | 0 | 0 | 11 | 18,794 / 10,241 | 30,798 |

Dense E3 resplit **98.1%** of merges immediately versus **56.9%** for E16. Geometry alone predicts 29,035 of the former and 8,014 of the latter. Those are candidate pairs, at most 58,070 and 16,028 merge/split events respectively under unchanged downstream decisions. Removing one merge can affect a parent, retain four children and change later work. Full dense C3 merge and split phases took 17.06 and 7.64 ms including unsuccessful checks. Only part could be saved. At 8 m spacing E16 just 27 of 6,230 immediate splits were geometrically evident. A separate bounded geometry-only test is justified for dense E3. No suppression was implemented.

Preliminary evidence cuts both ways. Dense C3 made 2,040,899 visits for 31,776 splits and 31,563 merges, 32.2 visits per structural change. It continued over 2,982,239 of 4,194,304 cells. The empty, posts and checker controls in the churn table illustrate variation. Visits include merge tests. Continuation can occur at unit resolution. The observer has no route identities, unique connection counts or evidence of identical state over an uninterrupted length. No defensible graph size or speedup follows. Test normalized responses before any graph investment.

## Disposition and verification

**Smallest follow-up, pending authorization.** Compare R+W against C with the same output and noise controls. E removes the expiry copy, but its standalone cost and the cheap contiguous copy make a leave-one-out test more informative than adding complexity. Keep merge lookahead separate. Preserve independent lateral duration versus background restoration distance as future behavior research. Keep [directional caching, graph, gusts and stream jumping](PERSISTENT_WIND_PROPAGATION_GRAPH.md), SIMD, parallel execution, packing and condensed publication deferred.

[Solution](evidence/sandbox.4b-f2/build.txt) and [viewer](evidence/sandbox.4b-f2/viewer.txt) builds clean. [Scaling](evidence/sandbox.4b-f2/verify.txt) 1,700,678 checks. [Regression log](evidence/sandbox.4b-f2/regression.txt) includes Release groups, independent integrations, sandbox, thermal and archived wind controls. New [headless](evidence/sandbox.4b-f2/headless.json) and [rendered](evidence/sandbox.4b-f2/rendered.json) lab records match one another and archived 4B-F byte for byte. The [15 captures](evidence/sandbox.4b-f2/) show C on the existing scalar presets. [Example](evidence/sandbox.4b-f2/Sparse-16.png). Rendering is for verification only.

Used 3/3 canonical processes, 3/3 original timing hosts, 1/2 streamed diagnostic, 5/8 targeted including baseline, differential, renewal, small profiles and headless lab, and 1/2 rendered F2 diagnostics. The additional 4B-F historical rendered check fits the second slot. Unchanged historical correctness suites, compilation and offline report generation are separate from experimental workers. No replacement measurements or scope changes. Retained caps from the [plan](Sandbox.4B-F2-plan.md). [Script](../scripts/Run-Sandbox4BF2.ps1) · [Offline analysis](../examples/Spatial.Scaling.Sample/WindowsReport.cs). Regenerated five CSV and eight SVG files byte for byte from copied JSON. Raw profiles distinguish uppercase W (width) and lowercase w (work). Use a case-sensitive reader. Verification and reporting commit `df87f1b` added the renewal audit and offline generator after measurements. The [final Release build](evidence/sandbox.4b-f2/final-build.txt) passed. No measured solver or replay source changed.
