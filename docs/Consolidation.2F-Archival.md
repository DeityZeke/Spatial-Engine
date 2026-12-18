# Archive and deprecation index

[Registry](Consolidation.2F-Inventory.md) · [Earlier commands](../README-HISTORY.md) · [Chronology](../PROJECT_MEMORY/HANDOFF-HISTORY.md) · [Verification commands](Consolidation.2F-Verification.md)

**Archived in place** means retained searchable source with a working pin and no routine feature maintenance. Superseded means displaced for a particular service. Deprecation advises callers to move. Removal would break a path. This checkpoint removes nothing and introduces no compiler obsolescence or public deprecation.

## Two archived families

Both ran from an independent clone at d9bef1982d525fb892ce803bbe72390293193cfa against the unchanged 2f6fc2d audit tree with SDK 11.0.101. Use the audit lane below. Preserve [original evidence](evidence/consolidation.1a/) and [audit report](Consolidation.1A.md). Current full and runtime solutions have no reference to either.

| Family | Remaining caller and reason to retain | Current replacement and recovery check |
|---|---|---|
| [1A Inventory](../scripts/Consolidation1A/Inventory/) | [Run.ps1](../scripts/Consolidation1A/Run.ps1) collects baseline PDB membership and member imports. The old project-name keys cannot represent today's multiple Experiment projects. | Use [path-based inventory](../scripts/Consolidation2F/Inventory.ps1) and [binary surface](../scripts/Consolidation2F/Public.cs) for current builds. Recover the detailed original imports through the pinned audit. Compare [projects.tsv](evidence/consolidation.2f/projects.tsv). |
| [1A Client](../scripts/Consolidation1A/Client/) | The 1A runner and [1B verify branch](../scripts/Consolidation1B/Run.ps1) call Clients.ps1. Historical private discovery and balance probes still need that exact source. | Use [2B clients](../scripts/Consolidation2B/Clients.ps1) for independent binaries. Preserve the historical reflection checks and two expected private access errors. See [restored output](evidence/consolidation.2f/clients.txt). |

Deprecate only the practice of using 1A as a current project inventory or current public support test. Original consumers still run at their own revision. Roll back tooling by running its pinned command. There is no change to production API usage.

## Reproduction

Run at the repository root from a full Git checkout on Windows. Use new output directories. [Restore.ps1](../scripts/Consolidation2F/Restore.ps1) prints each isolated path and uses a fresh SDK package directory. The audit obtains the four Godot packages from the installed Mono distribution. Override -Packages for another installation.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2F/Restore.ps1 -Lane audit -Output artifacts/history-audit
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2F/Restore.ps1 -Lane controls -Output artifacts/history-controls
```

The audit builds the historical libraries, samples and viewer, runs all 176 groups including occupancy, traversal, wind, thermal and smoke, rebuilds the original counters and runs positive and negative probes. Confirm [audit.log](evidence/consolidation.2f/audit.log). The controls lane uses d7bc404f03fe2ab70ea648975b10c2de193648b5. It builds [1G](../scripts/Consolidation1G/), [2D](../scripts/Consolidation2D/) and the 2E batch host from source. Expect [1,152 checks and 3,000 rays](evidence/consolidation.2f/1Gchecks1.jsonl), and completed Frozen and candidate windows in [2Dreview](evidence/consolidation.2f/2Dreview1.jsonl). This single replay verifies recovery only. The 2D script requires git show at 0d52f51484c7352afcc94dfc0fc2787807bba51b for Inventory and Plume. A source zip alone is insufficient. Use the printed controls checkout as the historical path in [laboratory verification](Consolidation.2F-Verification.md).

## Withheld archival

* **F2, layout variants, 1C and 1F helpers.** Superseded ordinary choices still power the viewer, bulk comparisons and fixed writer tests. Removing them would invalidate historical cost boundaries. Keep the separate [1G detail](Consolidation.1G.md) proof path and [Path C](Consolidation.1D.md).
* **1B host and 2A–2E adapters.** Text extraction, linked sources, friend names and paired controls create dependencies beyond project references. Preserve the [2E reproduction instructions](../scripts/Consolidation2E/README.md) and [mapping](evidence/consolidation.2e/coverage.csv).
* **Earlier environment, flow and wind trials.** No complete parity for oblique references, response recovery, codec precision, connected transport or smoke history. Preserve [flow](AHFF.3A-E.md), [wind](Sandbox.4B-G2.md), [thermal](Sandbox.5D.md), [smoke](Sandbox.6D.md) and [room](../experiments/HeatRoom/README.md) controls. The [D1 counterexample](Consolidation.2D-Activity.md) stays reproducible.
* **Earlier visualizations and launch scripts.** Some require old fixture layouts or data. Retain named historical commands and their pinned reports. Independent restoration was representative. Individual scripts outside the restored lanes have no new recovery certification.

To revert organizational changes, check out d7bc404 separately and use SpatialLab.slnx and the original README. Preserve local edits and use individual revert commits only if authorized. No binary archive, path redirection or history rewriting is needed.
