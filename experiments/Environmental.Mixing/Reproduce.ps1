param([string]$OutDir="artifacts/ed1b2-$([DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss'))")
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=(New-Item -ItemType Directory -Path $OutDir).FullName
$env:DOTNET_GCHeapHardLimit='80000000'
$clock=[Diagnostics.Stopwatch]::StartNew()
$exe="$PSScriptRoot/bin/Release/net11.0/Mixing.dll"
function Confirm-MixingRun {
    if($LASTEXITCODE -or $clock.Elapsed.TotalSeconds -gt 3500){throw 'Experiment stopped'}
}
dotnet build $PSScriptRoot -c Release
Confirm-MixingRun
dotnet $exe control | Set-Content "$dir/after.txt" -Encoding ascii
Confirm-MixingRun
dotnet $exe test | Set-Content "$dir/tests.txt" -Encoding ascii
Confirm-MixingRun
dotnet $exe run "$dir/base" base
Confirm-MixingRun
Copy-Item "$dir/base/ledgers.jsonl" "$dir/base/extended.jsonl"
dotnet $exe run "$dir/mixed" mixed
Confirm-MixingRun
dotnet $exe passive $dir
Confirm-MixingRun
powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/Timing.ps1" -OutDir "$dir/timing"
Confirm-MixingRun
powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/Analyze.ps1" -OutDir $dir
Confirm-MixingRun
dotnet $exe pack $dir
Confirm-MixingRun
powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot/Verify.ps1" -Replay "$dir/mixing.html" | Set-Content "$dir/browser.txt" -Encoding ascii
Confirm-MixingRun
"Evidence in $dir"
