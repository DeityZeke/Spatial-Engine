# EF.3B · Reproduction

[Plan](../../docs/EF.3B-plan.md) · [Report](../../docs/EF.3B.md) · [Archived viewer](../../docs/evidence/ef.3b/visual.html)

Standalone .NET 11 console lab. Run from repository root, using a separate writable output folder for new data.

```powershell
# Recheck the archive without timing
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.ThroughFlow/Verify.ps1 -Root docs/evidence/ef.3b

# Numerical gates and matched controls only
dotnet run -c Release --project experiments/Environmental.ThroughFlow -- artifacts/ef3b/audit

# Full serial campaign, verification, rollup and self-contained viewer
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.ThroughFlow/Run.ps1
```

Open artifacts/ef3b/replay/visual.html locally. The slider follows the pulse after injection. Mean concentrations use a per-fixture square-root colour scale. For a common quantitative scale use profile.csv. The viewer rounds to five significant digits. The loop's port table covers the entire selected 12 s stage. Negative flow travels toward the original inlet. Fixed stages have a single table. Use Verify.ps1 -Summary and Dashboard.ps1 with the same -Root to regenerate derived files.

## Files and conventions

* Cases.cs defines owner layouts, face order, port addressing and schedules. Cells run along x with z fastest. Each pressure and concentration store belongs to its room. Each velocity has one shared face slot. Zero-volume portals own no tracer inventory. Only exterior boundaries can supply or discharge. Rebuilding topology preserves surviving velocities by face identity. Newly exposed normals start at zero before projection. All fixtures have pressure anchors. Extending this to disconnected sealed components would require separate compatibility and gauge handling.
* Projection.cs solves the global staggered pressure system and stages donor-cell transport. Audit.cs checks every tick, compares matched controls and emits diagnostics. Replay.cs supplies common execution and observation. Timing.cs omits the audit, retaining core bounds and balance checks.
* results.csv has one row per case. Formation runs ticks −128 through −1. Tick 0 injects for 0.2 s. Time zero is the end of that step. A window of N steps includes injection and ends at (N−1) × 0.2 s on this clock. Input, output and remaining are marked volumes in m³. First is the first cumulative exit of ≥0.1% of the pulse through either exterior. Mean and sd weight all discharged mass at its actual tick, including subthreshold tails. directError applies only to gap cases. correctionCells counts post-formation pressure iterations times cells. Zero steps still check residuals and update all fields.
* ports.csv stores left and right exterior as 0 and 1. Internal ports follow in construction order from 2. For branches, 2/3, 4/5 and 6/7 are the entrance and exit pairs of A, B and C. Stage −1 is one established sample. Later stages include the entire stated interval. Rates in m³/s are final-step values. Directional volumes and dye are integrated independently. velocity.csv covers all axial and transverse face extrema at stage ends.
* profile.csv gives mean and peak cell concentration and stock per owner every ten ticks plus final tick. arrival.csv uses local instantaneous stock ≥0.1% of injected mass and records peaks over all ticks. Rooms start at 0. Negative arrival denotes an unreached threshold. history.csv samples formation every 16 steps and transport every five, also retaining the last tick of each period and nonzero transport corrections. exitPulse is one step, cumulative includes intervening steps. local.csv contains peak differences over time against the unforced eight-room replay, incident face speeds, owner-level work, initial unpreconditioned pressure defect and first concentration difference above 1e−7.
* default0–2 and pinned contain runtime settings, complete batches and a separate phase sample. Divide wall time, coarse process CPU and thread allocation by repeats for per-replay costs. Collection counts cover the batch. Batch zero is the first replay in a fresh managed process. Each case then receives a warm-up and calibration. The order rotates by seven. The viewer uses summary.csv medians from batches 1–3. The phase pass includes timestamp overhead. Solve is inside projection. Formation includes a tracer sweep with empty input. Observation timing includes clock overhead even when no views are requested. Complete execution includes final held-copy validation.
* Backing counts numeric cell arrays, owner lookup, face and port records and normals at the end. It excludes headers, scalar fields, object references, retained views, temporary construction containers and edit overlap. Held bytes cover first and latest full numeric snapshots. Allocation traffic includes managed construction, edits, observations and replay objects. No process high-water or live-heap claim.
