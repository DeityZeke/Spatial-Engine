# Sandbox.3B experimental plan

Clean main at accepted Sandbox.3A `b27c80b10e50b42e2bd36c83c7e7c409e99fcae4`. Windows 10 Pro 19045, Ryzen 7 7800X3D, 32 GiB, RTX 4070 Ti SUPER, Godot 4.7.2 Mono, SDK 11.0.101, .NET 11.0.1. Default runtime settings. Record plan and implementation hashes in the campaign manifest. Stop at bounded conduction. Compact remains the default.

## Model and ownership

Keep the dense homogeneous 3A control. Map a single acquired publication of isotropic 1 m occupancy into 1, 2 or 4 m cubes by checking **every** covered finest cell. Reject unavailable or mixed cells before changing any state, including thin walls or narrow gaps. Rebuild dense material capacities and positive-axis face conductances for changed inputs. Same publication and partition are idle. Compare occupancy identity, since revisions alone can coincide. A separate optional ideal partition at an internal X face suppresses conduction outside an aligned rectangular opening. Removing insulation restores ordinary conductance without replacing material.

Use SI units. Store Float64 joules relative to 20 °C. With width h m, volumetric capacity c J/(m³ K), conductivity k W/(m K), C = c h³ J/K, T = 20 + E/C °C and diffusivity α = k/c m²/s. Synthetic empty and solid (c,k) = (1000,100) and (4000,50). For representative conduction use these constant property sets.

| Material | Density kg/m³ | cp J/(kg K) | c = ρ cp | k | α |
|---|---:|---:|---:|---:|---:|
| [Atmospheric air at 300 K, A.11](https://www.me.psu.edu/cimbala/me433/Links/Appendix_10_11.pdf#page=2) | 1.1614 | 1007 | 1169.5298 | .0263 | 2.24877e−5 |
| [EnergyPlus heavy concrete, equivalent slab](https://bigladdersoftware.com/epx/docs/26-2/engineering-reference/ground-heat-transfer-calculations-using-c.html) | 2240 | 900 | 2016000 | 1.95 | 9.67262e−7 |

Use the concrete properties at room conditions as a modeling assumption. The reference specifies constant construction values without a test temperature. Apply its coefficients to our fixture dimensions. Air cp is an effective capacity. No ventilation, convection, radiation or fluid mechanics.

Gij = h² / (h/(2ki) + h/(2kj)) W/K, zero if either k is zero or insulated. Exterior insulated. Transfer Gij (Ti − Tj) dt once per pair, equal and opposite using previous values. Recompute min C / ΣG over connected cells after each mapping, infinity for isolation. Cover the full requested time by equal Euler steps at or below this bound, reject above 4096 steps before mutation. Keep sorted heaters and their locations through edits.

At initialization apply initial temperatures to mapped capacities. Subsequently reconcile explicitly, even while paused, comparing final bound states only. A changed occupancy exports the old signed energy and imports Cnew (Tintroduced − 20), default 20 °C. This is open material transfer. Intermediate canceled edits are unknowable. Staged occupancy and private thermal changes remain invisible to readers. Publish cloned energy with captured material context, geometry revision, time and ledger. No global clock.

## Gates and accuracy

- Require all existing checks, independent binary consumers and laboratory replay including reset and return. Require historical samples and interrupted batches unchanged across A → B → A with independent staging, binding, advancement, publication and idempotent rebinding. Verify heated, cold, equilibrium, canceled, multiple and repeated replacements, a temperature-preserving analytical control and a heater under replacement.
- Independently reconstruct energy from captured temperatures and capacities with compensated summation. Expected = initial + source + imports − exports + zero boundary. Allow 1e−5 J + 1e−10 times absolute throughput (absolute initial energies, input and absolute transfers). Require arithmetic, equilibrium, homogeneous control and isolated region temperature agreement within 1e−9 K. Test at and immediately above the limit, including isolation and zero k. At least 10,000 steps with source and geometry changes.
- Two 1 m cells, synthetic empty/solid, 40/20 °C. Equilibrium 24 °C. Hot cell 24 + 16 exp(−λt), λ = G(1/C1 + 1/C2) = 1/12 per second. At 12 s require strictly decreasing error for dt = 1, .5, .25, .125 s, below .27 K at 1 s and .032 K at .125 s from the discrete factor (1 − λ dt). Compare against the discrete law throughout. Compare representative coefficients separately over days.
- Test fully insulated, fully conducting, single, wider and off-center openings. Require zero closed transfer, positive transfer toward the cold side on opening, retained energy after closing and zero interface ledger. Fail on unsupported silent coverage, lost power, stale context or unbounded work.
- Match the first static cycle below. At 48 s compare local temperature, source-box mean, thermal spread and volume RMS over the common physical domain to the 1 m solution, sampling piecewise constant reconstructions at 1 m centers. Report resolution loss without an equivalence threshold. The finest case is a numerical reference. Report physical and numerical limitations separately from cost.

## Bounded campaign

36 fresh x64 Release processes, three rotations of homogeneous 3A, static synthetic, dynamic synthetic and static representative at each h. Same [−32,32) × [−8,24) × [−32,32) m box, initially 20 °C. Mapped cases have a solid slab x ∈ [0,4). Dynamic opens the [0,4)³ cube at cycle start and restores it halfway through. Deposit 6400 W uniformly in [−4,0) × [0,4) × [0,4), by one equal source per covered cell. Every cycle has 24 advances of 2 s at illustrative 10 Hz. Publish every second advance, acquire and sample a point and source box every advance. Include occupancy edits and binding. Amortize by 20 simulated seconds per 60 ticks. At 1 and 2 m run three additional static workers each publishing every fourth advance. Maximum 42 valid workers. One replacement only for demonstrably invalid conditions. Preserve all valid results.

Warm at least eight cycles and 0.75 s, restart, seven measured windows of h² cycles each (one for dynamic). Report per-worker medians and ranges. Count actual cells, faces, steps, queries, changes, operations, allocated bytes, elapsed and process CPU, generation counts, pause totals and LOH heap data. Separate nested timings from complete work. Diagnose mapping phases, same-view bind, source vs exchange, individual reads and retained views separately. Force collections only in post-timing ownership probes for baseline, current, two extra readers and release. Compare measured allocation to inferred placement using the [Windows .NET LOH threshold](https://learn.microsoft.com/en-us/dotnet/standard/garbage-collection/large-object-heap).

Keep builds, correctness and rendered captures separate. Use one paced Godot GC replay at 1 m, 60 Hz target, 10 Hz advances and 5 Hz publication with a partition, after warm-up. Record frame intervals and runtime pause deltas, distinguish coincident intervals from attribution. Flag intervals over 25 ms and pause deltas over 2 ms for inspection. No latency guarantee or optimization gate from unpaced collections. No storage or wind changes.
