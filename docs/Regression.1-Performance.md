# Regression.1 · Costs and validation

[Dashboard](evidence/regression.1/index.html) · [Worker ledger](evidence/regression.1/launches.csv) · [Phases and distributions](evidence/regression.1/phases.csv) · [Secondary windows](evidence/regression.1/windows.csv) · [All medians](evidence/regression.1/summary.csv) · [Pairs](evidence/regression.1/pairs.csv) · [Machine](evidence/regression.1/machine.json)

## Two distinct execution environments

One Ryzen 7 7800X3D, Windows 10 build 19045, x64 Release, SDK 11.0.101 and runtime 11.0.1. All runs use workstation concurrent GC. The longitudinal runs reproduce 1B's disabled tiering and PGO. The canonical runs leave runtime JIT settings at their defaults. Process order is in the ledger. Three independent workers per primary build per configuration. The archived-settings proposal confirmations followed the historical blocks, interleaved with canonical cases. Treat comparisons across these blocks as descriptive. No cold step, pause or outlier was cut from a completed trajectory.

The [runner](../scripts/Regression1/Run.ps1) reconstructs the 2F 1B harness, adds a setup clock and a checkpoint digest and records successful transfers. The pinned four .5 sources, room, Profile, cadence, emission, ordered advances, publications and per-call timing are unchanged. It loads no Next library. Setup includes field construction and source registration. The complete advance sums seven windows including stopwatch sampling. Checkpoint publication, digest, process start and setup lie outside. The BCL generation and pause counters are sampled after checkpoint publication as in 1B. JSON output and hashes can affect later GC. All matched builds recorded 7,692,928 B in advancement versus 7,700,512 B in the prior unmodified harness. No allocation savings are inferred across harnesses.

### Original benchmark configuration

Median elapsed ms for each interval. Evaluation and successful transfer counts are deltas. Physical records are endpoint counts.

| Simulated s | H0 | H2 | P | Evaluations | Transfers | Records | Splits / merges |
|---|---:|---:|---:|---:|---:|---:|---:|
| 0–1 | 10.97 | 13.24 | 12.40 | 126,732 | 99,807 | 1,268 | 20 / 0 |
| 1–8 | 60.05 | 85.63 | 59.60 | 5,559,720 | 5,042,840 | 8,576 | 116 / 0 |
| 8–48 | 449.34 | 701.11 | 459.43 | 51,703,392 | 49,869,469 | 10,700 | 68 / 36 |
| 48–128 | 788.74 | 1,262.75 | 789.27 | 94,560,504 | 91,544,585 | 9,056 | 12 / 40 |
| 128–256 | 1,179.85 | 1,878.45 | 1,167.85 | 142,087,836 | 137,038,364 | 8,816 | 8 / 12 |
| 256–512 | 2,080.35 | 3,305.85 | 2,047.04 | 249,774,264 | 240,384,056 | 7,520 | 48 / 72 |
| 512–1,024 | 3,632.53 | 5,969.85 | 3,625.11 | 446,515,848 | 429,044,674 | 7,040 | 0 / 8 |
| Complete | 8,195.19 | 13,216.87 | 8,171.31 | 990,328,296 | 953,023,795 | 7,040 | 272 / 168 |

Even the final half, with no splits and only eight merges, accounts for about 2.34 s of excess cost. After second eight the excess is about 4.9–5.2 ns per evaluated face including surrounding work. Evaluations and successful transfers covary, so a regression against these counts cannot identify their independent effects. The [ablation](Regression.1-Attribution.md) recovers performance without changing record or contact preparation. Median process CPU was 8.203 / 13.219 / 8.172 s. P advances about 5,013 updates/s, 0.1995 ms per scheduled update on average, 7.980 ms per simulated second or 0.133 ms amortized per 60 Hz frame. Individual update percentiles, maxima, GC and allocation appear separately by worker in the phase table.

### Runtime defaults

| Case, ms | H0 | H2 | P | Interpretation |
|---|---:|---:|---:|---|
| Complete advancement | 8,628.09 | 8,136.84 | 8,143.48 | No current excess |
| Last 512 s | 3,792.00 | 3,552.82 | 3,558.21 | No current excess |
| Loaded C3, ten steps | 2.158 | 2.044 | 1.960 | Open |
| Loaded with reset and publication | 5.889 | 6.364 | 5.914 | Unstable |
| Wet opening | 5.234 | 5.184 | 5.241 | Open |
| Closed opening | 5.503 | 5.249 | 5.144 | Unstable |
| Smoke | 13.664 | 13.599 | 12.728 | Open vs H2 |
| Smoke and heat | 15.466 | 15.913 | 15.145 | Open |
| Smoke and wind | 32.162 | 32.126 | 31.354 | Open |
| Smoke, heat and wind | 36.414 | 36.470 | 35.658 | Unstable |
| Mixed | 39.433 | 41.252 | 40.299 | Open |
| Idle | 17.961 | 19.105 | 18.623 | Open |
| Eight continuous SHW seconds | 689.686 | 688.221 | 670.996 | Within |
| Combined workshop, common service | 11.067 | 11.086 | 10.949 | Unstable |

Each fire replay uses the original Draft Chamber, 40 Hz smoke and observations, 10 Hz heat and provider acquisition. Eight seconds includes startup plus seven further seconds in the same chamber. It measures an established plume, not a sealed 1,024-second layer. [Diagnostic rows](evidence/regression.1/diagnostics.json) isolate heat, publication, observation, acquisition and internal smoke clocks. Provider samples inside transfer remain inclusive. The warmed instrumented trajectory first found positive inventory in a ceiling-touching record at tick 9, an operational support test, not a visible concentration threshold.

The first cold simulated second costs 28.57 → 32.05 ms versus 2F (H0 34.11 ms), a real startup qualification across three pairs. Cold work includes JIT and tier transitions. The first warmed instrumented second spent 1.391 → 1.389 ms across smoke phase clocks. This separate probe supports a startup-specific cost but cannot isolate compilation time. The empty sealed advance and complete median increases were under 0.3 µs, below the 1 µs floor. Dry wall publication was unstable with 45–56% duplicate noise. No stable material recurring ordinary loss cleared the gates.

## Connectivity with the recovered calculation

Separate default-runtime process family. Three workers per build with reverse order and duplicate windows. Elapsed ms, excluding load and mode selection for restored cases. Workshop includes construction, selection, provider work and publication. Static and decay are 16 updates. Replacement includes four alternating single-meter edits and advances. Openings repeat the 8-step port, three-outlet and closure sequence twice including observations.

| Case | Full | Patch | Hybrid |
|---|---:|---:|---:|
| Established static | 3.079 | 3.064 | 8.531 |
| Single hatch preparation | 0.842 | 0.330 | 0.441 |
| Repeated openings | 11.826 | 10.300 | 16.785 |
| Local replacements | 7.573 | 3.443 | 7.110 |
| Decay after removal | 3.421 | 3.438 | 9.147 |
| Combined 16 ticks, ordinary exterior | 10.500 | 9.807 | 11.736 |
| Original 2D workshop, verified-dry skipping | 5.965 | 5.062 | 7.383 |

Only repeated openings clear both within-build comparisons here. Patch saves 1.526 ms per replay, Hybrid adds 4.959 ms. Repeated-opening allocation is 11.04 / 13.67 / 11.09 MB. Hybrid reduces stored capacity but pays for enumeration. The 2D workshop suggests 15% Patch savings, with drift or duplicate variation barring confirmation. Patch allocates 6.15 versus 5.15 MB and retains 655,360 versus 327,680 edge bytes there. H0 lacks the later skip flag, so the three-way workshop uses the common unskipped service. The additional skipped case is explicitly separate.

A single hatch constructs 21,816 Full contacts versus 225 constructed and 21,591 copied for Patch. Hybrid stores 7,371 and derives 14,445. Repeated openings show 67,086 / 1,632 / 22,611 constructed over all rebuilds. Patch copies 43,320 at the explicit edits. Restored edge capacity after those edits is 1,310,720 / 2,621,440 / 327,680 B. EstimatedBytes is a payload estimate excluding some auxiliary arrays. Diagnostic Connect includes preparation, copying or derivation and pinning. Transport includes clearing and prediction. Their independent instrumented medians for repeated openings were about 9.54 / 5.27 / 3.04 ms and 3.45 / 3.50 / 22.17 ms. Counters isolate copied versus reconstructed contacts without adding inner-loop timers. These clocks have instrumentation and cold effects and cannot be added to ordinary times. CPU for reset-based windows includes reset, even where elapsed and bytes exclude it. The 15.625 ms CPU quantum limits short comparisons. No isolated copy-time or CPU win is claimed.
