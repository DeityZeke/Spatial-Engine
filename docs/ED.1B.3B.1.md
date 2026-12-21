# ED.1B.3B.1 · physical restart and observation correctness

21 December 2026 · Accepted the [3B refactor](ED.1B.3B.md) at bb9680a with the independent review's qualifications. Corrections through 07b523c are ready for review. [Implementation map](../PROJECT_MEMORY/ENVIRONMENTAL_ARCHITECTURE.md) · [Reproduction and checks](evidence/ed.1b.3b1/checks.txt)

## Findings and contract

| Reproduction on bb9680a | Corrected behavior |
|---|---|
| Uniform 200 W/m², reload at 6 s and advance to 12 s. The old audit failed at −1,200 J/m². | The first 1,200 J/m² is already in the restored state. The next step accounts for another 1,200 J/m² with residual 8.41 × 10⁻¹² J/m². |
| Ridge offset +1,500 m, altitude 300 m. At east 3,187.5 m the old reader rejected air. At 4,312.5 m it read solid as zero. | Direct and supplied readers use the section's actual floor. The probes now return 1.125 K potential-temperature anomaly and reject solid respectively. |
| The representable double immediately below +12,000 m indexed past the section and fell outside the island. | Both return the last valid column. Exactly +12,000 m remains outside. Interior faces belong to the upper cell. |

**Load restores physical state and starts a fresh measurement interval.** Time and physical arrays come from the frame. Accepted steps, retries, work, impulse, energy, sources, plane fluxes, diffusion, limiter statistics, extrema and interval timings restart. Peak acceleration uses the restored vertical speed as its previous sample. The factor and its construction timing stay with the owner. Failed compatibility checks occur before copying. Full lifetime accounting would require a separate saved ledger. Trusted internal frames still expose their copied arrays.

Frames share the read-only grid created for that section. No second ridge formula or per-frame height copy remains. One retained grid can keep its column array alive after the solver is released (256 B of levels for 64 columns, plus object overhead). The acquired geometry identity check still applies on load. The common axis lookup checks the half-open world domain before correcting rounding against adjacent faces. It assumes distinct representable boundaries. No arbitrary-precision world mapping is implied.

**Coordinate choice.** WindAxes maps east, north and up to world X, −Z and Y respectively. I chose a right-handed convention with coincident origins. Position conversion retains doubles. Analytical velocities use floats. The Next column adapter already uses east, north, up. A section uses east and up only. A caller must choose how to handle crosswind, origin, orientation and scale. Axis conversion alone supplies no mass balance, wall treatment or face interpolation. No game integration changed.

## Regression evidence

[Live rollback tests](../experiments/Environmental.Dynamics.Tests/Restart.cs) compare hydrostatic and independently advanced sections against uninterrupted evolution and fresh-owner accounting. They include repeated restores and a rejected restore. [Observation tests](../experiments/Environmental.Dynamics.Tests/Observations.cs) cover 1,404 axis probes, every face and adjacent doubles on the selected grids, ±2³⁴ translations, non-finite inputs, three ridge offsets, held frames and signed wind basis vectors.

A 40-file clean export built and ran the tests and sample with zero warnings or errors. The extended comparison on the corrected numerical and observation paths passed the original 126 manufactured cases, 132 trajectories, 4,044 track rows, plane, regional, restricted and ledger comparisons with the established nonphysical exclusions. The 80 island records were byte-identical to [3B](evidence/ed.1b.3b/islands.csv). Next acquisition, edited and held support, pressure contracts and 4,104 WindSource observations passed. The subsequent axis helper is exercised in the clean suite and has no solver call site. This checkpoint reran the affected research checks. It did not repeat repository-wide verification or the entire historical source campaign.

## Cost against stored and rebuilt controls

[Plan](ED.1B.3B.1-plan.md) · [Stored results](evidence/ed.1b.3b/timing/medians.csv) · [Across-run comparison](evidence/ed.1b.3b1/comparison.csv) · [Raw workers and paired analysis](evidence/ed.1b.3b1/timing.zip)

| Metric | Stored 3B | Rerun 3B | Corrected | Pinned rerun → corrected |
|---|---:|---:|---:|---:|
| Sum of 20 ordinary jobs, ms | 654.43 | 626.78 | 625.27 | 720.98 → 721.87 |
| T2 with both mixing modes, ms | 27.98 | 27.51 | 27.28 | 34.12 → 33.84 |
| 12 retained frames workload, ms | 14.11 | 13.79 | 13.75 | 15.55 → 15.70 |
| 32,768 observation requests workload, ms | 14.22 | 14.02 | 14.00 | 15.78 → 15.99 |
| Held read, ns | 6.13 | 6.14 | 6.45 | 5.90 → 7.51 |
| Publication, µs | 1.51 | 1.30 | 1.41 | 1.59 → 1.56 |
| 128 physical loads including setup, ms | 1.66 | 1.20 | 1.39 | 2.28 → 2.27 |
| 128 loads alone, ms | 1.29 | 0.86 | 1.00 | 1.89 → 1.89 |

**No demonstrated complete-workload gain or regression.** The equal-count sum fell 4.45% versus the previous run but only 0.24% against the concurrent control, with +0.12% pinned. Nineteen of 20 complete jobs changed sign between workers. Seven were unstable. The first worker saw roughly 1.06 other cores of activity versus 0.29–0.34 for the others. Comparisons on one Ryzen 7 7800X3D under .NET 11.0.1 cannot establish general equivalence.

The reload client costs an additional 0.19 ms per batch in ordinary medians (+15.8%, mixed and unstable). The hot part adds about 1.12 µs per restore. Pinned total changed −0.18%. This fixture uses repeated compatible same-state loads, so the correctness failure needs its own test. Held reads add 0.31 ns ordinary and 1.62 ns pinned. Reads allocated zero. Publication allocated 25,296 → 25,304 B per frame for the additional reference, +96 B over twelve frames. Logical payload while the owner is live stayed 461,976 B for History. Reload allocations stayed zero ordinary and 8,192 B per pinned batch on both sides. Do not recover the old reader or reset logic for speed. They fail required semantics. Preserve the earlier pressure and movement reuse uncertainties.

## Reproduction

Run the [current verification](../experiments/Environmental.Dynamics/README.md) with CleanExport. For historical checks, use its recovered baseline or supply the matching recovery directory to Measure.ps1 via -Base. Use fresh paths. The first comparison build exposed a 3A-only assumption about the nested diffusion enum. The script adapts that test call and adds a forwarding method to an isolated 3B export. It leaves the historical code and current assemblies unchanged. Frozen uses bb9680a for this campaign except for the original Wind binary. The secondary scalar, mixing and pressure operator comparisons still compare full-section ownership with standalone clients. They cannot isolate these corrections. Compare.ps1 selects the matched atmospheric, load and observation results.

~~~powershell
$e='docs/evidence/ed.1b.3b1'
powershell -NoProfile -ExecutionPolicy Bypass -File "$e/Measure.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -Command "& '$e/Compare.ps1' | Export-Csv -NoTypeInformation artifacts/ed13b1-run/comparison.csv"
~~~

The [experiment method](../SpatialLab-Experiment-Method.md) now requires compatible stored comparisons and consideration of independently verified historical mechanisms. This corrective step leaves the proposed quantity owners and capability combinations for separate review.
