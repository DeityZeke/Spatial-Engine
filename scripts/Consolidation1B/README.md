# Replaying the scalar baseline

Use Windows PowerShell from the repository root with .NET SDK 11.0.101, the source revision in the [plan](../../docs/Consolidation.1B-plan.md) and the adapters in this checkout. Use a fresh output directory for each invocation. Use separate processes for tiers so environment flags stay local. The external project intentionally has the same assembly name as the existing benchmark friend. Its private build directory is essential. No replacement DLLs are installed into another project.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Tier Quick -Output artifacts/check
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Tier Core -Output artifacts/core
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Family environment -Output artifacts/forest
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Tier Standard -Output artifacts/standard
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Tier All -Output artifacts/candidate
```

These are alternatives. Avoid launching overlapping sets into the same analysis tree. Use `-Godot` to override the installed 4.7.2 Mono console path. Quick builds and runs the common tests and 1A clients. Core covers core, objects, edits, terrain, memory and retention. Standard substitutes environmental preparation and exterior for memory. Extended includes fire, transfer, memory, retention and accumulation. Research runs diagnostics. Historical runs controls and transferChecks. Visual runs the optimized Debug host in headless and rendered modes. All is the union. Select any individual family with `-Family`. Individual numbered retries use `-First` and `-Last` in a separate folder after recording the reason. Do not exceed the preregistered limits. No escalation was required here.

[Run.ps1](Run.ps1) invokes one process at a time and records the revision and parameters in machine.json and launches.csv. A failed launch stops that invocation. Keep the folder and continue unaffected families separately. A process abort before launch bookkeeping completes requires a manual failure note. Collect files unchanged except optional encoding and line-end normalization of text logs. The 1B archive uses separate family folders and retains the first rejected core launch. The original timing programs use their own JSON format. Measurement conditions, revisions and command lines are part of the contract.

## Offline verification and comparison

```powershell
$archive='docs/evidence/consolidation.1b'
$report='scripts/Consolidation1BReport'
powershell -NoProfile -ExecutionPolicy Bypass -File "$report/Verify.ps1" -Root $archive -Output artifacts/checked
dotnet run -c Release --project $report -- $archive artifacts/regenerated "$report/Dashboard.html"
dotnet run -c Release --project $report -- artifacts/candidate artifacts/comparison "$report/Dashboard.html" "$archive/baseline.json"
```

Open the generated index.html locally. No server or package downloads are required to view it. To update the coverage tab provide a four-column coverage.csv at the raw root, with no embedded commas. A partial campaign displays only available results. Verify.ps1 compares original control payloads, replay state and 736 × 736 panel pixels. It expects visual and historical outputs. Regenerate in a scratch folder before touching a maintained baseline.

* **baseline.json** contains joined window summaries, per-worker medians, facts, admission records, request tails, phase samples and coverage. **workers.csv** gives each worker's cold call, median, drift, CPU, allocation, collections, pause totals, last-GC LOH peak and timer floor. **summary.csv** has all worker ranges. Time and allocation are per operation in ns and bytes. CPU is ms per operation over measured windows. Cold means first invocation of that case, potentially after validation or another variant.
* **pairs.csv** screens comparisons with a same-workload duplicate. A lower time alone cannot certify semantic eligibility. Check operation, authority, lifetime, numerical output and observation age first. **comparison.csv** uses family, scene, operation and implementation as the key for subsequent revisions. Review missing or unmatched capabilities and drift manually. The screen conservatively requires duplicates on both revisions. Independently compare history and raw numerical outputs. Keep identical hardware and order, remeasure reference and candidate in balanced order, and report median paired change. Avoid attributing a host or fixture change to the algorithm.
* New host raw JSONL retains every first-call value, pilot time and timed window. `N` is the number of elementary operations in the batch. ns per operation is ticks × 1e9 / Frequency / calls / N. The trace and memory rows are outside timing. Reset rows exclude reset time and allocation from operation cost but include reset activity in CPU and GC telemetry. Polling, CPU resolution, standalone JIT and background activity limit precision.
* Do not use the first memory family's history rows to price released readers. The separate retention family records the live difference before and after clearing references while keeping the writer and reader slots. Use the original memory family for current ownership. The old helper is preserved for diagnosis.
