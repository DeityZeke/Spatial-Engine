# SpatialLab · current handoff

**Owner direction.** [Representation independence](../SPATIALLAB_DESIGN_REFERENCE.md#6210-representation-independence) is permanent. Separate locating a region from evaluating its contents. Environmental solver grids are local choices. Preserve object, gameplay, observation and network-interest research alongside the environmental track.

18 December 2026 · **[EF.2D](../docs/EF.2D.md) complete for independent review.** EF.0 through EF.2C accepted. Consolidation.2F stays closed. Compact is installed, Next remains the preferred ordinary migration candidate. No production changes, migration, EF.2E or push.

## Environmental foundation

[EF.2D reproduction](../experiments/Environmental.Hierarchy/README.md) · [Dashboard](../docs/evidence/ef.2d/visual.html). Principles 31c8326, plan 97bd8ed, calibration 4b4a8bd, timed build 042a3f1, checks da9d49f, reporting 0c4d4bf, evidence d6f915f. All 24 cases passed. Warm V-cycle reduced fine complete cost 580.86 → 395.98 ms and refinement scaling 25.49× → 17.08× with 553,296 additional retained bytes over Tuned. Only 0.125 m cleared the full speed gate. Preserve Tuned and exact coupling. Aligned x barriers only. Majority coarsening lost narrow passages. Prepared grid reads approached 15 ns after warmup. AHFF uses the same consumer. The larger root retained identical work and observations.

[EF.2C code and verification](../experiments/Environmental.Pressure/README.md) · [Iteration history](../docs/evidence/ef.2c/visual.html). Plan bc02067, measured code 7bb82e4, evidence 95f06cc. All 30 cases passed quality. Retain pressure between steps. Warm initialization cut original sweeps 57%, occasionally losing just after narrowing or an impulse. Trial SOR factors with specialized traversal had the best medians and passed the 5% timing screen on four cases. Original missed in one worker. Fine 0.125 m elapsed fell 1,116.85 → 563.68 ms with 527,088 B extra construction allocation. Diagonal PCG was slower throughout. Keep exact local coupling. Never infer safe skipping from a small initial local residual.

[EF.2B code and verification](../experiments/Environmental.Convergence/README.md) · [Dashboard](../docs/evidence/ef.2b/visual.html). Plan 0bfce2a, executable 2e8c558, evidence 9e8624c. All 25 independently converged cases passed. Exact had the lowest median in each replay. Reduced saved 66.1% of pressure exchanges across five replays but processed 25.8% more pressure cells and cost 11.3% more elapsed. Residual caught internal disturbances missed by edit triggers. Reduced met the limits without fallback. Common clock and global stopping decision throughout, including disconnected rooms. Weak fourth-room tracer signal. Keep Exact for small local solves.

[EF.2A code and verification](../experiments/Environmental.Coupling/README.md) · [Dashboard](../docs/evidence/ef.2a/visual.html). Plan 230d686, supplemental check bb9e5fa, executable 7bc0285, evidence 4314c9b. Thin preserved all EF.1 checksums with 50.9% less pressure copy payload and just 1.7% fewer events. P2 cut events 73.2% on a reference-supplied work schedule, failed a rapid reopen and recovered on that trace with exact coupling on the edit steps. Q2 controls convergence, saved 65.6% of events at 11.2% extra elapsed vs P1. All S policies failed divergence despite conservation. Retain exact coupling for small connected regions. The chain screen does not establish long-range or independent-clock scalability.

[EF.1 experiments](../experiments/Environmental.Rooms/README.md) · [Interactive doorway replay](../docs/evidence/ef.1/visual.html). Plan da37b34, implementation 23ff198, evidence 846e0e7. A continuous two-room solve and separate per-room arrays matched every resolved step by field signature. Elapsed stayed within 5.3% in six workers. Both solve pressure together every step. 32,501 connected sweeps required 66,152 pressure halo exchanges. No independent clocks or large-network result. Keep the 70 s closure followed by 76.4 s lower-room tracer arrival as an activity test. Zero net, a closed boundary and a sleeping interior are distinct. Upper vs floor injection changed the stratification sign. All cheap controls failed exposure timing.

**Earlier EF.0 scope**

[Results and controls](../docs/EF.0.md) · [Ownership and future gates](../docs/EF.0-Architecture.md) · [Interactive comparisons](../docs/evidence/ef.0/visual.html) · [Reproduction](../experiments/Environmental.Foundation/README.md). Plan db05d60, models 2dcec8b, six workers 080ac02. The isolated experiment reuses the existing HeatRoom reference, Carrier and Compact wind fixture. Shared passive tracer cost 2.6–3.1% extra default elapsed. It descended on the cooler side. The four-box alternative missed the sign of stratification. The ventilation overlay prescribes flux for tracer only. No coupled door result. Keep independent inventories, opposing gross flows and stored bridge state. The layout and runtime rankings depend on density and tiering.

## Smoke regression control

The shared transfer added in c09383c produced a separate per-face call in the original 1B configuration. Repair aa931e1 preserves shared logic, requests inlining, and restores 1,024-second C3 advancement to 8.171 s versus historical 8.195 s. The 2F 13.217 s median includes an unstable series. Under normal tiering the repair and 2F were effectively tied with a cold-start penalty for the repair. Use [both configurations](../scripts/Regression1/README.md) and hold original and 2F controls fixed through any migration. Full remains default. Patch cleared repeated openings and retained twice the edge capacity. Workshop savings remain unconfirmed. [Decision](../docs/Regression.1-Decision.md).

## Next development sequence

The smallest proposed EF.2E compares [alternative representations](../docs/EF.2D-Representations.md) on held-out workshop observations. Preserve sustained through-flow for EF.3B. [Provisional roadmap](FUTURE_RESEARCH.md#environmentalfoundation). Defer the production registry, independent room clocks and spatial migration. Keep the following spatial pilot as a separate option.

Recommend a separately approved pilot on one read-only material acquisition path. Compare Next words against Compact extraction with identical geometry, coverage, publications, material outputs and held views. Include conversion, invalidation, edits and complete caller cost. Keep the original reader available. [Selection and blockers](../docs/Consolidation.2F-Decision.md) · [Research index](../docs/RESEARCH.md) · [Roadmap](FUTURE_RESEARCH.md).

## What to preserve

SpatialLab aims for convincing persistent interactions at practical game cost. A logical PointID identifies a bounded volume at a depth. A physical record can cover many logical positions, including nonzero information. Use the largest sufficient representation, refine on meaningful variation or operational need, and recondense when safe. Independent axis resolution, analytical laws and shared homogeneous authority are valid choices. Preserve the ability to split later. Exact, conservative, approximate and unresolved answers have distinct contracts.

**Installed** · Spatial.Core defaults to Compact. Use it for supported existing clients. **Candidate** · Spatial.Core.Next is independent and preferred for bounded ordinary pilots. It has different types, ray proof and partial coverage rules. Keep Uniform for inherited regions, Lean for low construction traffic, fixed chunks for copy and batch comparisons, Path C for fine detail and optional acceleration for long rays. New consumers must check actual support. [Registry](../docs/Consolidation.2F-Inventory.md).

**Environmental ownership** · Wind, Flow, Thermal and Smoke use Core independently. Objects and Carrier are standalone. Activity uses Next. Each system owns time and state, can sample optional influences at different spatial resolution and publishes independently. Match observations by age, support and dependencies. Missing, unavailable, stale and disabled differ from zero. Invalidate on actual events and discover newly opened routes. Refine receivers before averaging concentrated input. Schedule by operation. Steady state can include through-flow.

**Evidence** · Next reduces ordinary read cost and isolated residency. Long direct approaches, summary maintenance, unrelated detail and terrain instability matter. Local smoke wins sparse cases and loses dense ones. Keep Fine and C3. Exact D1 cutoff failed. Pages reduce retained ownership on local changes. Patch spends memory and shows no proven CPU saving. HeatRoom independently demonstrates circulation before heat arrival. [Performance and limitations](../docs/PERFORMANCE.md).

## Local setup

Windows PowerShell at the project root, SDK 11.0.101. Run `dotnet build eng/SpatialLab.Runtime.slnx -c Release` and `powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1`. Add `-Full` for research checks and the viewer build. Godot 4.7.2 Mono is installed at `D:\Program Files\Godot_v4.7.2-stable_mono_win64`. [First program](../README.md) · [Labs](../docs/LABS.md) · [Reproduction](../docs/Consolidation.2F-Verification.md).

## Authorities

* [Design reference](../SPATIALLAB_DESIGN_REFERENCE.md) and [principles PDF](../SpatialLab-Design-Principles.pdf) describe established concepts. [Method](../SpatialLab-Experiment-Method.md) sets evidence practice.
* [Dependency guide](../docs/Consolidation.2F-Dependencies.md) and [dispositions](EXPERIMENT_DISPOSITIONS.md) distinguish shipped capabilities, controls and negative results. Proposals alone establish no runtime requirement.
* [Historical handoff](HANDOFF-HISTORY.md), [archive](../docs/Consolidation.2F-Archival.md) and [earlier commands](../README-HISTORY.md) preserve the chronology. Historical reports and evidence stay frozen. Keep Git history including 0d52f51 for Activity reproduction.
