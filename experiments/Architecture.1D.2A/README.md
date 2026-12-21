# Reproduce the stationary boundary review

[Plan](../../docs/Architecture-Review.1D.2A-plan.md) · [Interpretation](../../docs/Architecture-Review.1D.2A.md) · [Raw data](../../docs/evidence/architecture.1d.2a/)

Run from the primary repository root on Windows x64 with .NET SDK 11 and PowerShell. Use a fresh ignored output location and an otherwise idle machine. Run each command separately, stopping on error.

~~~powershell
$lab='experiments/Architecture.1D.2A'
$out='artifacts/ar12a-'+[guid]::NewGuid().ToString('N')
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Baseline.ps1" "$out/base"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Measure.ps1" -Control "$out/base" -Output "$out/primary" -Measure
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Summary.ps1" -Dir "$out/primary"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Verify.ps1" -Control "$out/base" -Output "$out/check"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Measure.ps1" -Control "$out/base" -Output "$out/focus" -Measure -Focus
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Summary.ps1" -Dir "$out/focus" -Focus
~~~

Baseline exports the pinned 27fb83c tree subset with git archive and makes source inputs read-only. Build artifacts are local to that export. Its own old strict command must exit 1 after all three original digest passes. No history rewrite or branch operations. Verify runs the two Release solutions, ordinary and full suites, the 1A/1B checks, a binary crossover client, public and private inventories and ordinary and pinned correctness. For the permanent check alone run `dotnet run -c Release --project tests/PrivateMath -- --strict`. Strict geometry is mandatory even with no switch. Diagnostic capture collects mismatches before returning failure.

## Reading the comparison

A is the export, B uses corrected runtime source. The same compiled timing host loads both sets through separate contexts. Work, measurement and analysis follow [1D.2](../Architecture.1D.2/README.md) with shorter calibrated windows, explicit boundary and current publication fixtures, and only Heat.views and Quarter.64 retained for consumer/control timing. Omit -Measure for the matched work audit alone. The two Defect operations deliberately change answer. Their different work is excluded from ordinary preservation decisions. The host records the preflight, setup, per-assembly sizes and identities, raw worker repetitions and GC counters. Rebuilds at other commits may change binary hashes.

The last two commands reproduce the supplementary nine-operation diagnostic after the primary Next.late signal. Keep the runs separate. The recorded revisions identify runtime sources. Use this checkpoint's completed harness for both, leaving -Focus off for primary. The condensed verification.txt contains selected lines from the checks. The full inventories in old-api.txt and new-api.txt are direct --inventory output from the same checks/old and checks/new binaries before console formatting. The two code files list the methods emitted separately during the pinned proof run. Timings are in Stopwatch ticks and GC pause deltas in 100 ns units.

In old-proof.csv the ID after steps is original ray ordinal, zero-based visit and shift. Parallel records use original transcript sentinels 98 for the range exception and 99 for a miss. Shift IDs identify stationary axis, shift, signed bit magnitude and constructor. Query IDs encode axis, optional boundary plane, stored origin, sign, optional moving-axis count, query and fixture or traversal. Results carry proof, stop, earlier gap and any candidate with interval. Trace rows compare the lower bound of a skipped root span. The two digest rows are aggregate consequences. The expected column is verified by the corrected strict run. Old proof and pinned captures must match exactly.

Preserve older architecture reproduction at its own source revision. Use 196575d for the linked 1D.2 trial and ef0e627 for its pre-link reference. Its strict failure and historical source checks belong to those revisions. See [older obligations](../../docs/Architecture-Review.1D.2.md#source-composition-and-deployment) for earlier builds. This checkpoint's rollback control is the independent 27fb83c export. The runtime delta is isolated in 4d00a83. Reverting that delta would restore known defects and fail the new tests.
