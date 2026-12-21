# ED.1B.3B · Independent environmental mechanisms

21 December 2026 · Ready for independent review. Started on local main at f9c155b5ad21ea423f250481c6542aee11847956. The [frozen plan](ED.1B.3B-plan.md) covers an experimental implementation. No supported deployment changed.

**The new client transports two quantities without constructing an atmosphere.** All numerical replay gates passed. No immediate-baseline to current direct workload had a repeatable slowdown above 5% across all four processes. Isolated pressure correction remains a risk. No general performance gain or equivalence bound has been established.

[Start development](../experiments/Environmental.Dynamics/README.md) · [Contracts, units, dependencies and migration decisions](../PROJECT_MEMORY/ENVIRONMENTAL_ARCHITECTURE.md) · [Sample](../examples/Environmental.Dynamics.Sample/Program.cs) · [Recovery](../archive/Environmental.3A/README.md) · [Offline comparison](evidence/ed.1b.3b/timing/compare.html)

## Development boundary

* A client owns each quantity and selects T0 donor, T1 reference-gradient or T2 limited transport. The same closed movement can serve several independent fields. Supply new motion explicitly. Validation, storage, per-field scratch and budget ownership are separate from pressure. The sample retains its release state, advances 10 s and recovers 30 mg total. It uses 512 B T0 scratch, 2,560 B T2 scratch and 1,024 B shared movement. No smoke lifecycle is implied.
* A new passive quantity needs no changes to Slice or Atmosphere. It must fit the equal-volume closed section contract. Irregular cell masks support interior walls and gaps for prescribed movement. Terrain projection still requires connected columns. Independent spatially variable exterior flux, room ports, arbitrary chambers, conservative edits, inventories with sources and sinks and different regional and local clocks need more work.
* Pressure research can target the section right-hand side, gauge, factor and face correction without editing scalar consumers. A replacement still needs integrated residual, work, retry and boundary checks. There is no general solver plug-in interface. Momentum prediction, step control, coupled energy accounting and accepted-state publication remain specific to each model. Diffusion and local forcing are separable. Island heat, saturation, evaporation, adjustment and fallout laws are available independently, with slab, water, latent heat and pressure sequencing owned by the island.
* Constant and procedural velocity evaluation migrated first. The original Wind binary agreed on 4,104 observations. Sampled wind still requires compatible face reconstruction before transport. Material heat, stratified smoke, network exchange, shelter and prepared observations retain separate evidence and consumers. Disabled owners should cost no recurring work. The complete island still has its own full and minimal dry configurations.

## Verification

The [build results](evidence/ed.1b.3b/builds.txt) and [selected outputs](evidence/ed.1b.3b/checks.txt) include both solutions, the existing Windward dependency build, ordinary verification and full verification including strict PrivateMath. The latter recorded 2,271 rows, 6,813 worker/case combinations, 4,068 pairs and zero failures. These checks cover unchanged supported projects. The experimental code has a separate gate. A clean export of 38 current files built the tests and sample and passed without archive inputs. The standalone Release DLL grew from 78,848 to 91,136 bytes. Its references are limited to System.Runtime, Numerics.Vectors, Memory, Linq and Collections. Dynamics.Next is a separate 10,752-byte adapter. Test and comparison clients can access internals.

| Gate | Observed result |
|---|---|
| [Recovered clients](evidence/ed.1b.3b/checks.txt) | 1,283 hashes, 35 builds, generated input hash, Wind, Thermal, Flow, Smoke and Carrier, historical exercises, 73 frozen island fingerprints and immediate 3A executable passed. |
| [Early section comparisons](evidence/ed.1b.3b/prior.txt) | All 24 VerticalMomentum and 25 Mixing comparisons passed. |
| [Immediate baseline](evidence/ed.1b.3b/before-compare.txt) and [final](evidence/ed.1b.3b/final-compare.txt) against frozen records | [126 manufactured](evidence/ed.1b.3b/manufactured.csv) and [132 trajectories](evidence/ed.1b.3b/results.csv) agreed. Also 12,132 plane, 4,044 track, 9,114 region, 11,904 restricted and 132 ledger records. Exclusions are timing fields identified in the logs. |
| [Section replay](evidence/ed.1b.3b/sections.csv) and [island replay](evidence/ed.1b.3b/islands.csv) | 132 section summaries with 4,044 intermediate comparisons and 80 island records matched 3A hashes and physical columns. Reused the already matched island run after the section-only correction. |
| [Contracts](evidence/ed.1b.3b/contracts2.log) and clean tests | Independent and interleaved domains, method and movement changes, invalid motion and support, independent pressure on flat and ridge terrain, retained history, retry and restart, equilibrium, 1/2/4/8 fields, translated point and mask acquisition, edited and incompatible support passed. |

The separate pressure test checks closed faces and residual. Weighted operator checksums supplement full state replay. Identical records establish preservation of modeled behavior. Historical diffusion, grid dependence, first-order momentum, thermal extrema and unresolved physical validation remain [documented limitations](../PROJECT_MEMORY/ENVIRONMENTAL_DYNAMICS.md).

## Complete cost

[All 15,225 comparisons](evidence/ed.1b.3b/timing/pairs.csv) · [Worker medians](evidence/ed.1b.3b/timing/medians.csv) · [Raw runs](evidence/ed.1b.3b/timing/) · [Previous measurement definitions](ED.1B.3A-performance.md)

Choose **Frozen → Direct** in the local HTML for 3A versus 3B including isolated operators. The default Frozen → Mask includes Next. Constant and wave controls use recovered Spatial.Wind. The 87 fields cover clocks, allocation, GC, storage, activity, solver work and physical outputs. Zero can mean disabled instrumentation. Use Trace rows for section stages and tails. TotalMs includes construction, evolution and observations. WorkflowWithEditMs is matched only between Point and Mask. Stage clocks overlap inclusive totals.

Release, Windows 10, .NET 11.0.1, Ryzen 7 7800X3D, workstation GC, Interactive, 2 GiB managed limit per worker. Three ordinary workers and one separate confirmation with tiering, PGO and ReadyToRun off. No CPU affinity claim. Order rotated. Each of 139 rows per process has first encounter (−1), warm-up (0) and three measured repetitions. 2,780 rows, 1,668 measured. Report median of ordinary worker medians. The confirmation stays separate. Screen for a change above 5% and 2 ns in each worker. Max/min above 1.25 within or 1.15 across ordinary workers flags instability. Mixed signs and unstable rows remain inconclusive. First encounter includes changing JIT state in a shared process. It cannot isolate process startup. For example first T2M3 initialization was 0.129 → 0.118 ms, warm 0.066 → 0.065 ms including 0.056 → 0.055 ms factor setup.

| Workload | 3A ms | 3B ms | Ordinary change | Pinned change |
|---|---:|---:|---:|---:|
| B hydrostatic | 9.083 | 9.136 | +0.6% | −12.8% |
| T0 no mixing | 13.999 | 14.121 | +0.9% | −2.6% |
| T0 thermal | 17.063 | 16.989 | −0.4% | −0.6% |
| T0 momentum | 19.805 | 19.852 | +0.2% | +4.8% |
| T0 both | 23.108 | 22.834 | −1.2% | +5.4% |
| T2 both | 29.919 | 27.981 | −6.5% | −5.5% |
| Finer | 67.661 | 67.605 | −0.1% | +1.8% |
| 12 retained frames | 13.957 | 14.110 | +1.1% | −2.4% |
| Dry island | 103.761 | 101.663 | −2.0% | +0.5% |
| Wet island | 159.447 | 163.923 | +2.8% | −0.2% |

One instance each of the 20 uninstrumented atmospheric jobs, summed using each worker's medians, gives 670.29 → 648.68, 661.19 → 654.43 and 671.18 → 670.59 ms. The median sum fell 2.37%, pinned 740.35 → 736.78 ms (−0.48%). These are illustrative equal job counts. The machine, short processes and [background activity](evidence/ed.1b.3b/timing/activity.csv) limit inference. No extrapolation to a player session.

T2M3 advanced at 99.44 → 93.04 µs/step, 129.48 → 121.15 ns/active cell-step and 59.67 → 55.83 ms/simulated hour. Process CPU was 31.25 ms both sides at coarse resolution. One ordinary worker improved only 2.87%. Trace2 p99 was 190.4 → 161.9 µs with unstable measurements. Allocation increased 212,400 → 212,664 B at initialization from additional owners. Logical retention stayed 210,584 B including state 25,600, scratch 79,872, factor 79,768 and history 25,088 B. Twelve frames retain 301,056 B of history. Dry and wet full island payloads each stayed 1,765,100 B. Selecting minimal dry reduced state from 442,368 to 270,336 B and retention to 1,593,068 B.

All measured ordinary advancement loops allocated zero bytes. Both pinned restart lanes allocated 8,192 B per 128 loads. No new recurring allocation observed. Measured row windows recorded 17/15/15/15 collections for each generation across workers 1–4 respectively and cumulative pauses 8.84/8.41/8.36/9.25 ms. Generation counters overlap. GC may follow earlier allocations. Whole processes peaked at 88.1–99.3 MB working set and allocated about 556 MB each including controls and instrumentation. Logical payload excludes object headers. No steady-state memory claim.

## Isolated costs and the correction

| Complete client, 32 × 32 unless indicated | Before ms | After ms | Interpretation |
|---|---:|---:|---|
| T0, 160 steps | 2.032 | 1.637 | Faster, unstable |
| T2, 160 steps | 7.312 | 4.634 | Faster, unstable. Retained 139,904 → 65,664 B |
| Four T2 fields, 160 steps | 28.240 | 17.680 | Faster, unstable. Retained 559,616 → 213,120 B |
| 48 projections | 2.697 | 3.571 | Ordinary +32.4%, pinned −16.6%, unstable |
| Thermal / horizontal / vertical diffusion, 160 steps each | 2.161 / 2.693 / 1.512 | 2.129 / 2.697 / 1.550 | Mixed. Pinned vertical +32.9% |
| Combined diffusion, 160 steps | 6.319 | 6.343 | Pinned +20.2%. Retained 107,136 → 32,896 B |
| 128 loads | 1.699 | 1.663 | Mixed |
| Constant / procedural, 131,072 samples each | 0.485 / 5.829 | 0.488 / 5.150 | Mixed, unstable |

The old prescribed client constructs Slice and validates each step. Binding and checking movement once costs more initially (single T2 12.7 → 36.1 µs) and allows sharing. This comparison includes those ownership differences. In the separate dense T0 control, independent scans still won at every population. Eight fields cost 16.03 ms independent, 18.51 shared, 18.62 grouped and 20.65 prepared. Keep independent scans by default.

[First pass](evidence/ed.1b.3b/initial.zip) at eccbfd3 found isolated projection 3.006 → 4.147 ms (+37.9%, pinned +11.8%, unstable) and repeatably slower Trace2 transport 10.277 → 11.671 ms (+13.6%). Complete T2M3 was +4.0%. One correction at e70895d reused column bounds, retained explicit face fallback and combined pressure validation with RHS construction and correction with residual work. Final Trace2 transport was 11.098 → 8.390 ms, unstable. Projection still costs about 18 µs extra per call in the ordinary median. It checks walls and reports divergence beyond the historical helper's contract. Factor size stayed 270,072 B and retained payload fell 377,208 → 302,968 B. The checks alone cannot be assigned the timing difference. Revisit if projection or isolated mixing dominates a real client. Both timing passes took about 163 worker-seconds together. [Final stage wall times](evidence/ed.1b.3b/final.txt) include harness overhead. Campaigns stayed within the frozen limits.

## Geometry and observation

T2M3 direct, Point and Mask cost 27.981, 29.161 and 28.003 ms. Mask registration, spatial publication, discovery and conversion medians were 0.6, 0.1, 1.7 and 2.1 µs. With an edit the two spatial clients cost 29.239 and 28.073 ms. The numerical step makes no occupancy query. The adapter acquires a fixed domain and reconstructs on edits. This does not compare two supported spatial engines.

Extent, ±2³⁴ translation and 1,024 remote roots preserved the local workload. Remote spatial payload rose from 2,048 to 51,200 B. Wider and deeper domains, 768 → 3,072 active cells on refinement and 32,768 observation requests exercise separate costs. The [observation control](../experiments/Environmental.Dynamics.Check/Attribution.cs) reads a held frame 1,048,576 times and publishes 256 copies per trial. Historical, direct and supplied-height medians were 6.10, 6.13 and 7.93 ns/read and 1.53, 1.51 and 1.55 µs/copy. Supplied-height checks remain visible even without a spatial world. Each copy allocated 25,296 B. Reads allocated zero.

## Workspace and decision

[Starting inventory](evidence/ed.1b.3b/inventory.csv) · [Dependencies](evidence/ed.1b.3b/edges.txt) · [Scoped Git counts](evidence/ed.1b.3b/workspace.csv) through evidence commit 0d0de9e, excluding this report and the count sheet itself. Directories count distinct immediate parents.

| Active scope | Files before → after | C# lines before → after | Tracked bytes before → after |
|---|---:|---:|---:|
| Dynamics and adapter | 21 → 28 | 1,573 → 1,892 | 68,270 → 83,918 |
| Tests and comparison | 16 → 27 | 780 → 1,634 | 52,195 → 99,554 |
| Sample | 0 → 2 | 0 → 33 | 0 → 1,702 |
| Five historical implementations | 85 → 0 | 5,280 → 0 | 425,594 → 0 |
| Total | 122 → 57 | 7,633 → 3,559 | 546,059 → 185,174 |

The scope fell from 17 to 12 containing directories. Savings come from retiring Island, IslandFidelity, VerticalMomentum, Mixing and Transport after replacing live links and verifying their archived identities. The living owner and verification both grew. Moved 158 ignored build products (2,804,836 B) out of the retired paths into disposable artifacts. The archive grew from 3,407,038 to 3,465,566 B with the 37-file overlay and recovery instructions. Historical evidence remained 320 files and 316,218,610 B. New evidence at the measured revision adds 4,202,071 B. The original unpacked capsule includes support code (1,283 files, 111 containing directories, 117,671 C# lines, 7,861,927 B). The additional unpacked layer has 37 files, nine containing directories, 2,353 C# lines and 120,465 B. These are frozen reference lines. The 158 displaced build products occupied 30 containing directories before and after the move. The new disposable ed13b tree, including these products, builds, recoveries, viewer checks and evidence staging, reached 9,014 files across 1,275 containing directories and 280,064,332 B during review. Generated content is excluded from maintained lines. Git history remains intact.

The first post-retirement fresh restore failed when the original script changed the working directory before the wrapper resolved a relative path. Isolating that script in its own process fixed the problem. A fresh restore and baseline contracts passed. The original capsule remains unchanged.

Core still serves active libraries and provides linked ray source. Next, Thermal, Volumes and Observations still have game consumers. Flow and Wind share shelter code. Smoke and Carrier preserve distinct storage and exchange contracts. Their retirement requires consumer migration, binary and performance verification and a separate owner decision. No concurrent tracked work was observed. [Development sequence](../PROJECT_MEMORY/ENVIRONMENTAL_DYNAMICS.md) retains regional and local goals.

**Smallest proposed next step** · One passive inventory with explicit source and sink accounting on fixed support, checked against a small independent control. No automatic progression to 3C, 3D pressure, Local.0, production spatial migration or game integration.
