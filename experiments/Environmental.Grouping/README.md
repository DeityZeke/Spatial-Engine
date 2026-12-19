# Environmental.Grouping · EF.3A

[Results](../../docs/EF.3A.md) · [Frozen plan](../../docs/EF.3A-plan.md) · [Offline replay](../../docs/evidence/ef.3a/visual.html)

Independent serial .NET 11 research executable. From the repository root in Windows PowerShell, validate the archive without collecting new timings.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Grouping/Verify.ps1 -Root docs/evidence/ef.3a
```

For a complete replay into ignored output, use the same fresh destination for all three scripts. Let each finish before the next. The default is artifacts/ef3a/replay.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Grouping/Run.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Grouping/Report.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Grouping/Verify.ps1
```

For deterministic checks alone, build this project in Release and run the first two stages.

```powershell
dotnet build experiments/Environmental.Grouping -c Release
dotnet experiments/Environmental.Grouping/bin/Release/net11.0/Grouping.dll artifacts/ef3a/check graph
dotnet experiments/Environmental.Grouping/bin/Release/net11.0/Grouping.dll artifacts/ef3a/check audit
```

* Topology.cs defines the fixtures, stable IDs, per-channel labels and edit handling. Program.cs checks them against a fresh union oracle. World.cs owns the stores and observations. Group.cs assembles pressure work through references. The project links historical source files directly.
* Audit.cs checks every step including field equality, edit continuity, ledgers and delayed readers. Gauges.cs compares perturbed and unperturbed runs at matched stopping policy. The two unaligned still challenges are expected negative controls. They must remain visible. Verify.ps1 applies a stricter absolute ledger check to this bounded archive.
* Timing.cs records complete batches and separate instrumented passes. Report.ps1 builds summary.csv and a standalone visual.html from the recorded rows. Open the latter locally. Control and candidate in ns/edit rows use False for full relabel and True for incremental. Positive savedPct means lower elapsed time. Pinned denotes disabled tiering and PGO. CPU affinity is unchanged.
* All workers have a five-minute wall guard. Keep runtime overrides clear for the default workers. Instrumentation, the union oracle and retained view checks are outside timed replays. Use the program's audit for field assertions that sampled CSVs cannot reconstruct.
