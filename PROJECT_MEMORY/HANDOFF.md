# SpatialLab · current handoff

22 December 2026 · **[Architecture Review.1D.3B.4B](../docs/Architecture-Review.1D.3B.4B.md) for independent review.** Started on clean main 061d091. Owner accepted [4A](../docs/Architecture-Review.1D.3B.4A.md) as research. S64 remains experimental. Six writer counts eliminated the 65,535-row central rescan and cost 80 B per writer. Losing the last support still forces reconstruction. Keep sparse coordinate counts for repeated boundary loss. Strict drift affected 115/227 comparisons. [Envelope replay](../docs/evidence/architecture.1d.3b.4b/index.html) · [Measurements](../docs/evidence/architecture.1d.3b.4b/raw.zip) · [Workspace](../docs/WORKSPACE.md) · [Archives](../archive/README.md).

Use Next for ordinary occupancy. Original Core remains supported for [unmatched contracts](../docs/SPATIAL_COMPATIBILITY.md). Use the four public [Dynamics types](../docs/ENVIRONMENTAL_DYNAMICS.md). Keep active research private and preserve the game and its grants. Retain the 3B.1 variability, 3B.2 shuffled regression and ED complete-depletion failure as open findings.

## Next development sequence

Stop for review. 3B.4C Coarse summaries and 4D combined qualification await authorization. ED.1B.3C.3 is a separate numerical proposal. [Roadmap and outstanding controls](FUTURE_RESEARCH.md#foundation-sequence) · [Decisions](DECISIONS.md) · [Prior handoff through 3B.2](HANDOFF-through-3B2.md) · [Earlier records](HANDOFF-HISTORY.md).

## Local setup

Windows PowerShell, SDK 11.0.101. Build `dotnet build eng/SpatialLab.Current.slnx -c Release` then run `powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Selection Supported`. The unqualified command retains compatibility checks. [Complete verification and research](../docs/WORKSPACE.md#verification) have additional requirements. Work on local main. Check for parallel changes, especially Windward. Nathan publishes manually.
