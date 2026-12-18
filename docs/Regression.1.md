# Regression.1 · Adaptive smoke recovery

**Historical performance recovered under the original benchmark settings.** The selected [one-line change](../src/Spatial.Smoke/Adaptive.cs) requests inlining of the shared transfer calculation. It retains Full by default, Patch and Hybrid by explicit selection, and the installed Compact backend. With normal .NET settings 2F was already competitive. The change preserved that performance with a measurable cold-start cost.

[Plan](Regression.1-plan.md) · [Source and machine code](Regression.1-Attribution.md) · [Performance](Regression.1-Performance.md) · [Decision and verification](Regression.1-Decision.md) · [Dashboard](evidence/regression.1/index.html) · [Longitudinal commands](../scripts/Regression1/README.md)

## Longitudinal comparison

H0 is 2f6fc2d. H2 is 2d2f7b1. P is the R4 proposal based on H2. The Smoke binary from the committed repair aa931e1 matches [P](evidence/regression.1/P.sha256) exactly in an [independent rebuild](evidence/regression.1/aa931e1.sha256).

All rows here use the **original benchmark settings**, with tiered compilation and PGO disabled. First two rows use three workers per build. H2 includes one 29.320 s advance outlier and fails the stability screen. The independent immediate pair 16f7191 → c09383c reproduced 8.441 → 13.320 s with stable worker ranges. The remaining rows use two fresh secondary workers per build with order reversal and are descriptive. The full [default-runtime table](Regression.1-Performance.md) is a separate three-worker comparison.

| Workload | Historical | Current 2F | Recovered | Excess recovered |
|---|---:|---:|---:|---:|
| Sustained 40,960 advances | 8.195 s | 13.217 s | 8.171 s | 100.5% |
| Last 512 simulated seconds | 3.633 s | 5.970 s | 3.625 s | 100.3% |
| Loaded adaptive, ten updates | 2.103 ms | 3.005 ms | 2.080 ms | 102.5% |
| Wet opening | 5.197 ms | 6.348 ms | 5.297 ms | 91.4% |
| Closed opening | 5.118 ms | 6.318 ms | 5.313 ms | 83.8% |
| Integrated smoke, first second | 14.364 ms | 15.080 ms | 13.572 ms | 210.6% |
| Integrated smoke, heat and wind, first second | 36.361 ms | 37.553 ms | 37.908 ms | −29.8% |
| Same chamber, eight seconds | 717.722 ms | 749.357 ms | 722.007 ms | 86.5% |
| Combined workshop, shared exterior policy | 10.714 ms | 11.418 ms | 11.384 ms | 4.8% |

Excess recovered is (H2 − P) / (H2 − H0). The ratio is sensitive to small baseline differences, especially in the last rows. For example the smoke-only denominator was just 0.716 ms and H0 duplicate noise reached 15%. Neither 210.6% nor −29.8% establishes an integrated performance result. The first combined second increased by 0.355 ms and the longer trial saved 27.35 ms. Complete loaded cost including reset and publication went from 8.227 to 7.328 ms. Dense Fine ten-step cost was 7.639 versus 7.670 ms. The two-worker publication increases at the dry wall and closed opening are below their respective duplicate noise. No standalone transfer speedup is inferred from these inclusive figures.

**Under .NET defaults** H0 / H2 / P took 8.628 / 8.137 / 8.143 s. There is no positive historical excess to recover there. First-second combined fire was 36.414 / 36.470 / 35.658 ms and failed stability. Eight seconds fell from 688.22 to 671.00 ms within the equivalence band. The two runtime configurations support different conclusions. Neither measures game frame rate.

## Evidence navigation

* [Phases](evidence/regression.1/phases.csv) includes real update distributions, setup, CPU, elapsed, per-frame amortization, ownership capacity, counts and normalized costs.
* [Summary](evidence/regression.1/summary.csv), [paired effects](evidence/regression.1/pairs.csv), [windows](evidence/regression.1/windows.csv) and [diagnostics](evidence/regression.1/diagnostics.json) cover secondary workloads, observation and connectivity. Stable requires at least three workers. Blanks identify missing controls or undefined quantities.
* [State checks](evidence/regression.1/states.json) and [tick hashes](evidence/regression.1/tick-hashes.csv) preserve the numerical controls. [Launch ledger](evidence/regression.1/launches.csv) includes the unsuccessful attempt and all diagnostic processes. The two viewer checks are accounted separately.

Stop for independent review. Controlled Migration.1 has not begun.
