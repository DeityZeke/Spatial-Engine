# EF.2A · Frozen controls and coupling screens

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

EF.1 accepted, clean main 595743e29dcc4a59707602dab5d332ce9ba1cbb5. [EF.1](EF.1.md) · [method](../SpatialLab-Experiment-Method.md). Isolated experiments only. No EF.2B, production architecture, distributed execution, adaptive scheduler or migration.

## A · Attribution before changing the algorithm

[Resolved](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Rooms/Resolved.cs) compiles aperture changes, initializes new/cleared normal slots, exchanges velocity halos, predicts momentum, shares tentative normal faces and assembles divergence. Warm-started red/black SOR (1.65, global max correction <2e−8 including constant shift, cap 400) refreshes pressure both ways before iteration and after each color. A computes mean tentative flux in speed units, B shifts its pressure and A shifts its cached B strip each sweep. Correct velocities, send A's authoritative normal speed, then stage equal and opposite heat and passive mass with current donors, diffuse heat and apply sources. Closed domains still share iteration count.

[Recorded steps](evidence/ef.1/default0/updates.csv) are zero based. For N open faces and k sweeps one connected step performs 1+2k pressure halo calls, each N pairs, 2N double reads and 2N double writes. Logical copy bytes count each value once. Disconnected still calls the empty helper. The shift and stopping dependencies are distinct.

| Step | N | k | Calls | Nonempty two-way events | Pressure copied B | Original all-interface B |
|---|---:|---:|---:|---:|---:|---:|
| 340 isolated | 0 | 33 | 67 | 0 | 0 | 0 |
| 350 opened | 32 | 70 | 141 | 141 | 72,192 | 75,888 |
| 550 partial | 16 | 73 | 147 | 147 | 37,632 | 39,816 |
| 1,800 steps | varies | 50,288 | 102,376 | 66,152 | 31,538,688 | 35,174,696 |

1,000 full steps (28,023 sweeps), 150 half (4,478), 650 isolated (17,787). 1,150 + 2 × 32,501 = 66,152 events, 132,304 directional strips, 1,971,168 paired faces. Count 8 B per shift plus 8 × (6N+8) momentum, 16N normal prediction/correction and 32N conceptual scalar exchange per connected step. In-process copies, direct shared accesses and potential barriers differ.

## B–G · Comparisons and stopping

* Canonical 180 s, same EF.1 geometry, order, clocks and pulse. Link frozen whole and split (P0). P1 experimental replication every color. Thin sends only changed colors, reusing valid final halos. F1, P2/4/8/16 refresh after 1/2/4/8/16 full sweeps, including a final short group. Fixed work replays the exact step budgets as an offline control. Compare convergence-controlled Q2/Q8 using the original cap and fresh boundaries. No invisible shift exchange. PS/S1 retains boundaries inside each step. If any meaningful retention works test S2/4/8 across steps. Refresh at all open topology edits, zero transfer on closure. Authoritative normal flux and paired material exchange every step. No correction to inventories.
* Retain EF.1 stability, positivity, ≤1e−5/s divergence, ≤1e−6 m³/s net per opening, 1e−8 × max(1, input) ledger tolerance, closed isolation and zero equilibrium. Require EF.1's 1e−5 gross rate, 1e−4 K and tracer errors and 0.1 s arrival limits for numerical acceptance. For behavioural evidence additionally screen field maxima ≤.01 m/s, .1 K, .1 units aggregate mass discrepancy, ≤1 s arrival or reversal delay and ≤5% cumulative exchange and thermal error. These are well below a cell of travel per step and comparable to or looser than EF.1 sensitivity. No divergence waiver. Record failures past that limit for diagnostic characterization only, abort on nonfinite, negativity, CFL, net/ledger failure, 400-sweep exhaustion or divergence above 1/s. No tuning. Exact requires matching field signatures. Use original pressure quality as a separate comparison. Useful reduction ≥25% fewer events or bytes, with ≤25% extra elapsed for a scheduling trade. Report actual time separately.
* Ten phases [0,5,20,35,37,55,70,72,100,102,180] seconds. Stress with heating an already connected pair, rapid toggles, exchanging hot side, a 360 s decay and reversed execution. Carry forward at most three reduced policies (moderate fixed, aggressive if safe, convergence-controlled where useful). Additional rooms use matched 12 × 10 × 8 blocks, 10 Hz, localized pulse. Compare 2/4/8 chain, degree-three fork and eight disconnected. One tighter solve for a selected chain. Cut-edge mean correction assumes a tree, omit cycles if they require a new constraint. Compare expanded bounds at fixed content.
* Unpaced scalar Release. Three sequential fresh default workers and one tiering/PGO-off confirmation, rotated after disposable warmup. Separate expensive field diagnostics, phase clocks, historical controls and ordinary timing. Record structural work, estimated payload and observed allocations. Single bounded scaling and transient screens outside the main matrix. No extrapolation to parallel latency.
