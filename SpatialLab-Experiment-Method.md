# How to test a design claim

Write down the claim, the comparison and the failure condition before implementing the experiment.

## 1   Choose a question that can fail

For example, can a room cache reduce the cost of repeated membership queries after paying for movement and edits? Specify shapes, query counts, movement rates, memory limits, repetitions and the minimum useful improvement. Cap diagnostic reruns in advance.

## 2   Separate correctness from speed

Check answers against an independent reference. Compare cost with a competent conventional implementation. A full dense domain is useful as a reference. A dense local block can compete as a candidate. Charge each method for equivalent work and guarantees.

## 3   Measure the complete operation

Include preparation, invalidation, publication and retained memory. Report time alongside work counts. Separate warm-up, normal runs and instrumented diagnostics. Change one variable at a time where possible, including world extent, density and boundary complexity.

## 4   Record the limits

Report pass, failure or inconclusive evidence for each claim. Preserve the input, build revision and raw results. A faster query can still lose after cache maintenance. A smaller error can still violate a structural requirement.

## 5   Isolate the cost of world extent

Double the uniform volume while keeping content, queries, resolution and update rate fixed. Require interior time and retained memory to stay flat within predeclared tolerances. Measure boundary work separately and also report the full cost. A fixed camera window alone cannot establish that the underlying solver scales.
