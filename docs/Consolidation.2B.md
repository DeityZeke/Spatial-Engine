# Consolidation.2B | Module ownership, dependency isolation and consumer reassessment

**Recommendation. Keep independent owners, make balanced airflow optional and take smoke exterior storage into a bounded 2C comparison.** The installed Compact default, separate Uniform specialization and experimental detail boundary remain unchanged. [2A](Consolidation.2A.md) is accepted with qualifications. Spatial.Core.Next remains preferred for ordinary migration.

[Plan](Consolidation.2B-plan.md) · [Owners and inputs](Consolidation.2B-Ownership.md) · [Dependency diagrams](Consolidation.2B-Dependencies.md) · [Simpler approaches](Consolidation.2B-Simplification.md) · [Performance](Consolidation.2B-Performance.md) · [Decision and 40 answers](Consolidation.2B-Decision.md)

[Public code](../examples/Modules.Sample/Program.cs) · [Interactive dashboard](evidence/consolidation.2b/index.html) · [Lab and reproduction](../scripts/Consolidation2B/README.md) · [Raw evidence](evidence/consolidation.2b/)

## Executive findings

* Seven external clients passed actual local and loaded DLL checks. Next, Objects and Carrier each used only their own application DLL. Wind, Flow, Thermal and Smoke each required the existing Core. The four consumers already had useful public boundaries. No mass port was warranted.
* [Spatial.Objects](../src/Spatial.Objects/ObjectIndex.cs) provides published signed AABB discovery through a small linear scan. [Spatial.Carrier](../src/Spatial.Carrier/Carrier.cs) isolates the existing face correction in an immutable result. Public callers avoid research executables and friend access. Two additional one-file libraries add 179 nonblank lines. Neither full association parity nor a general air-to-thermal mapping was attempted.
* The [workshop](../examples/Modules.Sample/Room.cs) uses public Compact geometry, shelter, conduction and smoke, with independently replaceable influences. Different clocks, removal, source persistence, historical isolation and provider rejection passed. A separate conservative two-cell heat transfer uses prescribed or wind-derived rates. It does not advect the workshop temperature.
* [Smoke exterior proof](../src/Spatial.Smoke/Ventilation.cs) cut wall-only elapsed time by 41.1%, with matching states and no measured live-memory increase. Wet roof timing stayed in band. Requesting only every fourth publication as well cut time by 61.6% and allocations by about 57%. Fewer snapshots are a changed service. The opt-in guard still scans mass and still owns the exterior.
* [Directional exposure](../scripts/Consolidation2B/Exposure.cs) answered a fixed +X opening pass in 3.90 µs versus 53.32 µs for 256 rays. Building it for one probe lost on all six fixtures. Binary exposure cannot establish believable redirection, wake or funnel behavior. Rich propagation remains an independent reference.
* Carrier preparation is within the timing band on the tested duct with 56 B more allocation. The joint room retained about 874 KB after eight steps and 2.53 MB with eight old smoke snapshots. Combined live influence added 44.4% on the short replay. It changes the numerical work. Five of 95 primary timing rows drifted. See the performance report for tails, CPU, separate construction costs and exclusions.

## Try the Module Lab

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://ModuleLab.tscn
```

Compare intrinsic smoke on the left with the chosen providers on the right. Switch between fixed and live, hold a frame, close the doorway and remove the emitter. The lab demonstrates behavior. Only the binary clients establish physical isolation.

![Module Lab with an older observation on the left and current smoke on the right](evidence/consolidation.2b/visual/scene-3.png)

## Evidence ledger

Clean starting main 7d51e89afb731f3a8e6e17a83eb564ccb9833d22. Frozen plan 50fdc6f. New public owners cf22aa2, optional smoke work d73a23e. Each charged run records its revision, status, command and sampled peak.

| Revision | Work | Launches |
| --- | --- | --- |
| e527b90 | Object and Carrier ownership clients plus five independent routes | 7 |
| 6bcdeb6 | First combined proof stopped on the address fixture | 1 |
| ae296ef | Corrected proof, three boundary, three consumer, nine simplification, two memory and three joint workers | 21 |
| cd6b99c | Headless and rendered Module Lab | 2 |
| 023708a | Final verified implementation with Godot UID, two historical controls | 2 |

**33/48 charged, 32 successes and one preserved failure.** By allowance, four ownership and historical diagnostics, six independent and integration, three boundary, three consumer, nine prototypes, two memory, three joint, two visual and one correction. No failed process was silently retried. The [original fixture](evidence/consolidation.2b/quick/proof1.err) supplied 10 as the Z exponent instead of maximum depth. The [corrected check](evidence/consolidation.2b/alignment/proof1.jsonl) names all four arguments. The expected mathematical results and thresholds were unchanged. Builds, existing test suites and offline reporting are separate.

## Verification

* Final [Release solution](evidence/consolidation.2b/verifyQuick/build-SpatialLab.slnx.txt) and [optimized viewer](evidence/consolidation.2b/verifyQuick/build-Spatial.Viewer.txt) built cleanly. [Existing tests](evidence/consolidation.2b/verifyQuick/tests.log) passed 176/176. [Historical client suite](evidence/consolidation.2b/verifyQuick/clients.txt) includes two expected protected-access errors. [Next proof](evidence/consolidation.2b/verifyQuick/next-proof.txt) and [concurrency](evidence/consolidation.2b/verifyQuick/next-concurrent.txt) passed separately.
* [38 smoke checks](evidence/consolidation.2b/verifyHistorical/controls1.log) and [134 transfer checks](evidence/consolidation.2b/verifyHistorical/transferChecks1.log) passed. The reporter compares the historical smoke data with frozen 6C. The [new checks](../scripts/Consolidation2B/Checks.cs) cover signed mapping, held states, carrier comparison, 1,536 exposure proofs, empty and wet smoke, eight input combinations, provider change, unknown geometry and emitter withdrawal.
* [Headless](evidence/consolidation.2b/visual/headless.json) and [rendered](evidence/consolidation.2b/visual/rendered.json) observations matched at all eight checkpoints. PNGs include live diagnostics. All dashboard tabs were exercised offline. Six generated report files and three inventory tables regenerated byte for byte. Source-controlled client logs and allowlists replace generated binaries in the archive.
* Tools and guide add7523, evidence b5c2d15. The [handoff](../PROJECT_MEMORY/HANDOFF.md#next-development-sequence) records the report commit. At handoff use `git log -1 --format=%H -- PROJECT_MEMORY/HANDOFF.md` for the closing documentation commit and checkpoint HEAD. Verify cleanliness with `git status --short`. Changes are local. No push, archival, production replacement or 2C work.
