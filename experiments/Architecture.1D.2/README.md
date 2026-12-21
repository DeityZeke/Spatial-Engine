# Reproduce Architecture Review.1D.2

[Decision](../../docs/Architecture-Review.1D.2.md) · [All measurements](../../docs/evidence/architecture.1d.2/timing/) · [Performance boundaries](../../docs/Architecture-Review.1D.2-performance.md)

From the review checkout root in Windows PowerShell with SDK 11.0.101. Preserve repository line endings. Use a clean detached sibling at ef0e627 and a fresh ignored output directory. If the sibling already exists, verify it before skipping the worktree command.

~~~powershell
git worktree add --detach ../ar1d2-control ef0e627
$lab='experiments/Architecture.1D.2'
$out='artifacts/d2-'+[guid]::NewGuid().ToString('N')
$base='../ar1d2-control'
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Verify.ps1" -Control $base -Output "$out/verification"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Measure.ps1" -Control $base -Output "$out/primary" -Measure
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Summary.ps1" -Dir "$out/primary"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Identity.ps1" -Primary "$out/primary" -Output "$out/identity"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/IdentitySummary.ps1" -Dir "$out/identity"
~~~

Run sequentially and stop on a nonzero exit. The timing host source is from 2107d35. Commit metadata can change compiled hashes. The control check requires the original source file hashes. Keep the same host build between Measure and the optional same-binaries diagnostic. Omit -Measure to run the fixture audit alone. Build versions and assembly hashes are recorded with the workers. A means original and B linked, except in the identity diagnostic where both directories contain A.

Verification uses the stock full and runtime solutions, ordinary and full tests, historical math controls and the same compiled consumer against old and new DLLs. The transcript order and digest are fixed. For a quick differential alone use the following commands.

~~~powershell
dotnet run -c Release --project tests/PrivateMath
dotnet run -c Release --project tests/PrivateMath -- --inventory
dotnet run -c Release --project tests/PrivateMath -- --strict
~~~

**The last command intentionally exits 1 on both revisions.** It reports the two historical parallel-boundary defects even after the differential passes. An unexpected result fails the ordinary command too. The inventory covers declared public members, friends, references and normalized stepper IL. The separate JIT output uses tiering and ReadyToRun off. Keep the two outputs independent from ordinary performance measurements.

Raw worker fields include repetition, window, operation count, wall ticks, allocated thread bytes, expected answer, unchecked sum, collection counts and GC pause TimeSpan ticks. Worker logs give the clock frequency. results.csv ratios are linked/original by process, while scale.csv ratios compare cases against the same worker and lane's local axis operation. In identity-summary.csv first and second denote directories A and B regardless of invocation order.

For rollback the isolated source commit is 321e8b9. The independently executable baseline needs no link, modified project or historical source transform. To reproduce the older Build/Compare campaigns use the [pinned revisions](../../docs/Architecture-Review.1D.2.md#source-composition-and-deployment).
