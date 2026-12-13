# AHFF.0 · Prevailing flow representation

AHFF.0 is ready for review. The headless `Spatial.Flow` component supports immutable prevailing velocities over the existing lattice. Keep Float3 as the exact default and Signed18 as the compact direction-and-speed option. Use bounded full fields for cross-axis interactions that need exact data. Packed velocity remains experimental because its fidelity depends on the declared speed range.

The starting commit and frozen wind tag point to `41d61ef68b8f65d84a808f4c0350c18163cbb2bf`. All **122** Release test groups passed, including four new prevailing-flow groups. The campaign completed **144** primary workers with **314** deterministic proofs and **42** frozen-control workers with **75** matching proofs. The independent project, compiled-binary consumer, compiled quick start and Godot checks passed. [Validation](evidence/ahff.0/validation.json) · [Independent consumer](evidence/ahff.0/independent-flow.json)

## Representation and spatial contracts

| Complexity | Representation | Velocity payload |
|---:|---|---|
| 0 | Uniform across the supported lattice or inside one bounded region | One Float3 value |
| 1 | Any one active axis | One Float3 base plus one vector array |
| 2 | Any two independently selected axes | One Float3 base plus two vector arrays |
| 3 | Three active axes | One Float3 base plus three vector arrays |
| 4 | Full absolute velocities with independent X, Y and Z depths | One X-fastest volume |

Each active axis stores a **three-component** velocity contribution in domain distance units per second. An altitude band can reverse horizontal flow. Composition adds the shared base and the selected X, Y and Z vectors in that order using double intermediates. The Float3 result follows that rounding order. Construction refuses nonfinite input and combinations that can exceed the Float32 range. Tests include cancellation with both ordinary and extreme values.

All eight axis masks are supported. Inactive axes use no arrays. A bounded region is a logical root or subcell. Each active axis at depth `d` in a region at depth `r` stores `2^(d-r)` records, so an axis at depth 30 in a depth-29 region is a two-entry array. The full volume validates the product of its dimensions using widened arithmetic before allocation. The default construction budget is 1,048,576 entries. Full fields can express arbitrary finite values at the authored resolution inside the region. [Source implementation](../src/Spatial.Flow/FlowSource.cs)

`FlowField` owns an immutable configuration value over an immutable source and a Core `DomainLattice`. It reuses signed addressing, half-open cells and anisotropic physical scales through depth 30. Its ownership depth is at least the backing depth of every active axis and the depth of the source region. Finer ownership partitions reuse the source. With depth 0 ownership and depth 30 as the residual limit, one root owner has exactly `2^90` possible finest descendants. This count is computed from the configured depths. A future residual must be in the source region and in the closed depth interval from prevailing ownership to the configured residual limit. The current owner can be resolved from a position, a finest index or an address center. [Field contract and tests](../src/Spatial.Flow/FlowField.cs) · [Deterministic cases](../tests/Spatial.Tests/PrevailingFlowTests.cs)

Use `Sample` for a point, `SampleAtCenter` for an address, and `Evaluate` for the selected consumer-cell center. Consumer depth is independent of ownership and backing resolution. For a bounded field, `Evaluate` checks both the original point and the shifted center. Outside the half-open applicable region the call rejects the request. Bulk methods accept caller-owned spans and write an ordered prefix. They reject a short output before writing. A contextual index identifies three backing coordinates in one immutable source and retains that source. Reuse it when the location still selects the same records. [Quick start](AHFF-QuickStart.md)

## Direction encodings

The direction-and-speed codecs quantize component ratios relative to the largest absolute component, then normalize the decoded direction and apply Float32 Euclidean speed. A vector with speed greater than Float32 max is refused. Weighted18 uses ternary sign pairs with weights 4:2:1 on each axis. Pair `11` is reserved. Its 27 legal digit sequences per axis decode to 15 distinct component values. The encoder emits one sign per component with a canonical magnitude expansion. Signed18 uses three six-bit integers spanning −31 to 31 with −32 reserved. Signs6 independently quantizes to −1, 0 or +1. Zero speed has a single calm direction code. Packed velocity stores three signed ten-bit components relative to a declared component limit, reserves two high bits and decodes directly. The limit is stored with the backing through its decode scale. Values outside the declared limit are refused.

These measurements use 16,384 authored velocities, including distributed directions, varying speeds, calm, near-calm and range-boundary cases. Angular summaries exclude samples that are calm on either side. Vector and speed errors include the full input set. Direction counts are primitive integer rays across the legal decoded direction lattice. Some rays have multiple valid codes. The table reports actual record widths and approximate runtime costs including the checksum.

| Format | Direction or velocity bits | Bytes | Distinct directions | RMS / p95 / max angle | Vector RMS | Speed RMS | Encode / checked decode |
|---|---|---:|---:|---:|---:|---:|---:|
| Float3 | Three Float32 components | 12 | — | 0° | 0 | 0 | ~2 / ~2 ns control |
| Weighted18 | 18 direction + Float32 speed | 8 | 2,882 | 2.61° / 4.10° / 5.75° | 0.510 | 0.00000031 | ~16 / ~19 ns |
| Signed18 | 18 direction + Float32 speed | 8 | 209,666 | 0.589° / 0.924° / 1.24° | 0.116 | 0.00000031 | ~11 / ~17 ns |
| Signs6 | 6 direction + Float32 speed | 8 | 26 | 17.80° / 27.86° / 34.81° | 3.482 | 0.00000031 | ~12 / ~17 ns |
| Packed velocity | 30 velocity bits | 4 | — | 0.495° / 0.979° / 5.30° | 0.031 | 0.0181 | ~9 / ~6 ns |

All tested codecs preserve cancellation of equal and opposite vectors. Near-cancellation exposes the quantization trade-off. The packed format mapped one tiny nonzero input to calm at component limit 32. Signed18 is a better general direction-and-speed candidate than the original Weighted18 for these inputs. Preserve Weighted18 and Signs6 as laboratory controls. Signs6 has the same actual record width as Signed18 and much larger angular error. Float3 remains preferable when exact velocity or faster reads matter. [Fidelity distributions and cancellation](evidence/ahff.0/encoding-fidelity.csv) · [Angular error plot](evidence/ahff.0/encoding-angle.png)

## Sampling and complete consumer cost

Canonical Release workers run separately with tiering disabled, repeat the measurements and rotate profile order. Numbers below are rounded medians. Scalar numbers include the same checksum work as their peers. Bulk includes all ordered outputs and hashes the entire destination. Address reads include reconstruction. Context reads validate source identity and start with already prepared indices. Context preparation has its own row. [Medians, process ranges and sampled tails](evidence/ahff.0/canonical.csv) · [Sampling plot](evidence/ahff.0/sampling-paths.png)

| Float3 fixture, 10,000 requests | Position ns | Address ns | Context ns | Bulk position ms | Bulk context ms | Build indices + bulk context ms |
|---|---:|---:|---:|---:|---:|---:|
| Uniform across signed roots | ~8 | ~20 | ~5 | 0.055 | 0.080 | 0.16 |
| Y only, 16 entries | ~22 | ~36 | ~9 | 0.21 | 0.10 | 0.23 |
| Clustered YZ, 16 × 4 | ~22 | ~39 | ~10 | 0.22 | 0.10 | 0.23 |
| Factorized XYZ, 32 × 64 × 32 | ~23 | ~40 | ~11 | 0.22 | 0.10 | 0.24 |
| Equivalent full field, 32 × 64 × 32 | ~19 | ~39 | ~7 | 0.18 | 0.084 | 0.22 |

Position ownership at depth 18 took roughly 22–24 ns. Resolving a finest-depth address and validating its owner was about 40 ns including that address resolution. Sampling an already-established context roughly halved the bulk time in the matched XYZ fixture. Building the context and using it once took slightly more than the direct positional batch. The advantage applies when indices remain valid across repeated reads. The 24 B index carries a source reference. For uniform bulk sampling, validating positions directly was faster than retaining contextual indices.

At 100,000 requests, exact positional bulk took roughly 2.2 ms with factorization and 1.9 ms with full backing. Tall XYZ with 65,536 Y entries took roughly 24 ns Float3, 58 ns Weighted18, 49 ns Signed18 and 35 ns packed from a position. Smaller payloads carried a read-time penalty on this workload. The prepared integer ratio normalization and speed application control took about 5.2 ns. Composition of three preselected Float3 vectors took about 3.3 ns. Both include input reads and checksums. Use the full sample rows for end-to-end costs. [Runtime comparison](evidence/ahff.0/runtime.csv)

| Exact control, 10,000 tracers | AHFF ms/step | Comparison ms/step |
|---|---:|---:|
| Constant, public quantized evaluation | ~0.34 | ~0.31 R2.4 |
| Authored nearest texture at matching depth and signed positions | ~0.73 | ~0.88 R2.4 |
| 32 × 64 × 32 matched field | ~0.73 factorized | ~0.71 full |

Tracer controls replay eight complete sample and integration steps under the existing periodic advection policy. The recorded replay includes deterministic reset and final proof. The R2.4 nearest fixture restricts its application comparison to the same half-open region and uses a translated cyclic table to align nearest texels with the same depth-3 centers. Its results match for every sample and the final trajectories. In the separate validated constant primitive, AHFF direct sampling took roughly 7 ns and the prepared R2.4 constant primitive took roughly 13 ns. This smaller standalone cost coexists with the public quantized tracer result above. The controls compare prevailing velocities. Occupancy-aware wind, local steering and time evolution involve different observable work. [Exact tracer plot](evidence/ahff.0/tracer-controls.png) · [Frozen wind corpus](Wind-Baseline-Corpus.md)

Four readers used independent consumer and owner depths over current and held configurations. The Float3 replay produced 512,000 observations in roughly 7–8 ms wall time with zero managed allocation in reader loops. Using the process CPU timer separately, the median was about 62.5 ms at its coarse Windows granularity. Clock granularity also produces zero values on short trials. The timed window includes release of waiting readers and joining them. Reader creation and caller-owned outputs sit outside it.

## Backing and fidelity

| Fixture | Raw backing | Allocated by initial build | Approximate managed live bytes per source |
|---|---:|---:|---:|
| Global uniform | 12 B | 280 B | 270 B |
| Y only, 16 entries | 204 B | 584 B | 574 B |
| YZ, 16 and 4 entries | 252 B | 744 B | 734 B |
| XYZ, 32 + 64 + 32 entries | 1,548 B | 2,152 B | 2,137 B |
| Full, 32 × 64 × 32 | 786,432 B | 786,824 B | 786,788 B |
| Tall XYZ, Float3 / Signed18 / Packed | 786,588 / 524,396 / 262,204 B | 787,192 / 525,000 / 262,808 B | 787,156 / 524,964 / 262,772 B |

Raw backing counts the inline Float3 baseline where applicable and the actual array records. Managed allocation also captures descriptors, array headers and padding. Sustained backing estimates use the managed live difference across multiple retained copies, so the smallest estimates are noisy. All arrays have the exact prescribed capacity. The factories allocate the owned copy plus descriptors. Construction allocation bounds additional managed bytes beyond the caller-owned authored input, which the memory table reports separately. Whole-worker peak working set includes the runtime, retained-copy probe and consumer buffers.

A `FlowField` value occupies 24 B in this run. Changing only its configuration shared the source with zero managed allocation. Two retained views of the same source share all source backing. The replacement-and-hold case allocates 280 B for a new bounded uniform source and runs both the held and current batches. For 10,000 requests, callers can separately budget 240,000 B for points, 560,000 B for addresses, 240,000 B for indices and 120,000 B for output. Those are buffer payload sizes. [Backing breakdown](evidence/ahff.0/backing.csv)

The 32 × 64 × 32 case has identical velocity outputs with either 1.51 KiB axial or 768 KiB full backing. The direct read advantage of full backing is a separate trade-off from construction and lifetime footprint. The median warm build was on the order of 1 µs for axial and 215 µs for the full field. First-in-process construction includes JIT and runtime effects and is reported separately. The field is static, so per-query work remains independent of theoretical root count or ownership cell count.

In the controlled nonseparable field, the cross-axis checker term sums to zero along each independent axis. The additive projection therefore has an analytically determined residual, with 2.236 units/s vector RMS error at 300 B. A stricter scalar-per-axis fit has 5.289 units/s RMS at 96 B of scalar payload, before its shared offsets. The full 6 KiB reference preserves every value. These are representation errors separate from codec errors. The Godot river bend illustrates the same expressive limit with a descending spatially coupled channel. It is an authored velocity field.

## Independent integration and Godot

The headless project references Core only. The independent example verifies uniform, altitude, compact XZ, signed ownership and bounded bulk output. Its binary consumer builds from the two Release DLLs and reports the same result as the project reference. The integration script also compiles and runs the exact quick-start listing. [Quick start](AHFF-QuickStart.md) · [Example](../examples/Spatial.Flow.Sample/Program.cs)

The **AHFF** tab allows independent axis masks and backing depths, representation complexity, encoding, owner depth, consumer depth and display resolution. It shows XZ, XY and YZ velocity slices, reference error, backing and a probe with the source indices, contributions and composed velocity. It displays ownership boundaries where they are visible at the current scale. The Wind tab and its verification paths are preserved. [Uniform current](evidence/ahff.0/viewer-uniform.png) · [Altitude reversal](evidence/ahff.0/viewer-altitude.png) · [Weighted encoding](evidence/ahff.0/viewer-weighted.png) · [Full river reference](evidence/ahff.0/viewer-full.png) · [Axial river approximation](evidence/ahff.0/viewer-river-fit.png)

## Review boundary

AHFF.1 can begin with a single bounded owner containing one sparse absolute override and one additive residual. Specify inheritance, precedence and exact static expected values for an untouched cell, an inherited child, explicit replacement and composition. Verify that a coarser residual is rejected, matching and finer residuals attach correctly, and a retained view continues to resolve its previous backing. Compare localized replacement to reconstruction on one exact fixture before evolving the storage. AHFF.0 ends with static prevailing flow and a residual attachment validator.

## Reproduction

The recorded run used Windows 10 Pro, an AMD Ryzen 7 7800X3D and .NET SDK 11.0.101. Canonical and normal-runtime screens are separate. The raw archives record per-worker checksums, source SHA-256 values, worker working sets, settings, per-trial wall and CPU timing, heap allocation and fidelity. The starting commit in campaign metadata identifies the frozen tree. The source hashes identify the measured working tree.

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests -c Release --no-build
Set-ExecutionPolicy -Scope Process Bypass -Force
git worktree add --detach artifacts/frozen-ahff0 r2.4-wind-baseline
dotnet build artifacts/frozen-ahff0/benchmarks/Spatial.Benchmarks -c Release
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.0.json -Suite Application,Runtime -Runs 3 -NoBuild -ReportPath artifacts/ahff.0-workers.json
./scripts/Run-R17H.ps1 -Manifest benchmarks/ahff.0-frozen.json -Suite Application -Runs 3 -NoBuild -FrozenCheckout artifacts/frozen-ahff0 -ReportPath artifacts/ahff.0-frozen.json
./scripts/Check-AHFF0Integration.ps1
./scripts/Report-AHFF0.ps1
./scripts/Plot-AHFF0.ps1
./scripts/Check-AHFF0Viewer.ps1
```

The 42 frozen workers pair tagged and current Release builds across occupancy, ordinary and prepared wind, quantization, shelter, steering and integrated wind. Core, Wind and the R2.4 corpus retain identical tracked contents. The largest relative median change was about 1.8 ns in the prepared horizontal depth-30 control. This timing shifted between source-identical builds. [Raw AHFF workers](evidence/ahff.0/ahff.0-workers.json.gz) · [Raw frozen workers](evidence/ahff.0/ahff.0-frozen.json.gz) · [Paired frozen results](evidence/ahff.0/frozen-controls.csv)
