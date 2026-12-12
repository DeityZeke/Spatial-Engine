# R1.8 quick-JIT diagnostic

Run the same focused worker and Release binaries with `DOTNET_TC_QuickJit=0`. The runner sets tiering and PGO independently for the two arms. The primary campaign uses the normal default quick-JIT setting. This diagnostic measures sensitivity to startup compilation within the short benchmark window. Stabilized PGO behavior remains open.

From the repository root after the Release build:

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
$previousQuickJit = $env:DOTNET_TC_QuickJit
try {
    $env:DOTNET_TC_QuickJit = '0'
    ./scripts/Run-R17H.ps1 -Manifest benchmarks/r1.8-jobs.json -Suite Runtime -Runs 3 -NoBuild -ReportPath artifacts/r1.8-no-quick-jit.json
    ./scripts/Report-R17H.ps1 -Workers artifacts/r1.8-no-quick-jit.json -OutputDirectory docs/evidence/r1.8/no-quick-jit
} finally {
    $env:DOTNET_TC_QuickJit = $previousQuickJit
}
```

[Measured summary](summary.csv) · [Runtime pairs](runtime.csv) · [Raw worker records](r1.8-no-quick-jit.json.gz)
