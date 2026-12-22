# How to test a design claim

## Experiment lifetime

Record the question, living owner, candidate, independent controls, dependencies, acceptance and failure criteria, reproduction inputs and intended disposition before a substantial experiment. Prefer a bounded operator variant when independence permits. Compare valid historical outcomes and explain gaps.

At close classify each implementation as promoted, active research, compatibility, permanent control, recoverable history or redundant generated output. Link evidence, adverse cases, owner and revisit trigger. Keep permanent gates in maintained tooling. Before retiring unique paths verify hashes and dependencies, independent clean replay including failures, rollback and a second recovery from the committed archive. Keep unqualified inputs live. Reuse proven operations with provenance and tests without restoring archived couplings.

## Drift across rounds

Report each implementation’s first-to-last change, within-worker spread, paired ratio drift and cross-worker direction alongside group trends. Freeze the sensitivity rule before timing and keep unstable rows visible. In [3B.4B](docs/Architecture-Review.1D.3B.4B.md), switching from median group trend to individual and ratio checks flagged 115 comparisons instead of 67 at the same 15% threshold. A stable endpoint can still hide a wide range. Distinguish a fixed repeating subset from a complete sweep when varying residency.

For multi-stage publication, record how many input changes survive each stage and count actual replacement by object identity. Report both the fraction of publications that alter reader-visible state and the fraction that reuse storage. Separate transition costs from ordinary ticks. [3B.4C](docs/Architecture-Review.1D.3B.4C.md) found 65 strip ticks changing membership in 2,048, yet the moving workload still paid for directory and envelope maintenance. Test release after the last reader leaves its call frame, keeping the writer alive.

In [1D.3B.1](docs/Architecture-Review.1D.3B.1-performance.md) the last measured round was slower than the first in 120/126 ordinary workload and implementation series (median about +2.5%). The separate pinned group had 20/42 slower (median about −0.07%). Cause unknown. Across 1,008 corrected windows only four of 21 workloads passed every stability screen.

Freeze and verify slot balance and pairwise precedence per worker. Preserve actual order, per-round results, paired differences and first-to-last changes separately for ordinary and pinned execution. Calibrate after all warmups, enforce minimum duration on every measured window and preserve invalid runs. If material trends persist, bound identical-binary checks and runtime or interference diagnostics separately. Avoid assigning drift to compilation or the candidate by default.

Describe the physical scenario and requested observation independently of the candidate representation. Declare indexing, storage, simulation and sampling resolution and timing where relevant. Charge for discovery, preparation, reuse, translation, publication and retention as exercised. Separate observation from conservation and coupled constraints. [Design principle](SPATIALLAB_DESIGN_REFERENCE.md#6210-representation-independence).

Write down the claim, the comparison and the failure condition before implementing the experiment.

## 1   Choose a question that can fail

For example, can a room cache reduce the cost of repeated membership queries after paying for movement and edits? Specify shapes, query counts, movement rates, memory limits, repetitions and the minimum useful improvement. Cap diagnostic reruns in advance.

## 2   Separate correctness from speed

Check answers against an independent reference. Compare cost with a competent conventional implementation. A full dense domain is useful as a reference. A dense local block can compete as a candidate. Charge each method for equivalent work and guarantees.

## 3   Measure the complete operation

Include preparation, invalidation, publication and retained memory. Report time alongside work counts. Separate warm-up, normal runs and instrumented diagnostics. Change one variable at a time where possible, including world extent, density and boundary complexity.

## 4   Record the limits

For comparative timing, balance both position and pairwise precedence within each independent worker. Check the planned schedule before timing and reconcile actual execution afterwards. For example, pair cyclic offsets with their reversals. Record exceptions for fixed causal order or incomplete blocks. A balanced first position can still hide a strong bias, as [ED.1B.3C.2](docs/ED.1B.3C.2.md) demonstrated. Keep individual worker results and disclose carryover, warmup and inconclusive differences.

Report pass, failure or inconclusive evidence for each claim. Preserve the input, build revision and raw results. A faster query can still lose after cache maintenance. A smaller error can still violate a structural requirement.

Audit achieved window durations against the frozen plan. Calibration can become obsolete after a runtime tier change. When using elapsed blocks, retain every timed repetition, compare equal-work checksums, record total operations and keep startup separate. Preserve invalidated measurements alongside any authorized correction. See [1D.3B.1](docs/Architecture-Review.1D.3B.1-correction.md).

## 5   Isolate the cost of world extent

Double the uniform volume while keeping content, queries, resolution and update rate fixed. Require interior time and retained memory to stay flat within predeclared tolerances. Measure boundary work separately and also report the full cost. A fixed camera window alone cannot establish that the underlying solver scales.

## 6   Keep a longitudinal control

Before changing a shared path, preserve an independently executable historical implementation, fixed inputs and the current version. Compare all three with the proposed implementation. Exercise the existing path with the new capability disabled. Measure initialization, recurring inner loops, maintenance and retained readers independently as well as together. Matching work counters and numerical results still require an execution-time check.

For dynamic simulations cover formation, steady or accumulated states, edits, inactivity and retirement. Preserve cold cost alongside warmed measurements. Run the deployed runtime settings separately from pinned laboratory settings. Record tiering, PGO and any disassembly switches. Treat generated code as evidence about the observed build. A specialized path justified by measurement needs a differential control that guards calculation order and output. [Worked example](docs/Regression.1.md).

## 7   Compare with stored results and reuse proven operations

For every experiment, look for relevant stored performance results from earlier implementations and related experiments, including retired alternatives. Include valid comparisons in the outcome alongside the immediate baseline. Cite the revision, fixture and evidence. Report absolute values, changes, variation and relevant work, allocation and memory costs. Keep regressions and negative results visible.

Match semantics, fidelity, input scale, ownership, lifecycle, instrumentation and units. Identify hardware, runtime or build differences. Label historical context separately from matched reruns. When an important difference is confounded, rerun the preserved control under matching conditions where practical. If only a subset is comparable, identify it. If no valid comparison exists, explain the gap and preserve a baseline for the next experiment.

When an older primitive, function or feature appears better suited to a current workload, evaluate it for reuse. Recover the relevant source and tests in isolation. Extract or adapt the smallest useful operation into the current core or library that owns the responsibility. Record provenance, assumptions and changes. Keep archived implementations independently reproducible. Keep historical project references, build hooks, global state and obsolete dependencies out of current consumers.

Check correctness against independent expectations as well as the historical control. Measure the operation and the complete workload, including disabled costs and deployment dependencies. Adopt it where the evidence supports the trade-off within the authorized scope. Preserve the finding for later evaluation if migration belongs to another owner or checkpoint.
