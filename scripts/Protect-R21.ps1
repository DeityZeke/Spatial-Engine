[CmdletBinding()]
param([string] $Frozen20='artifacts/frozen-r21', [string] $Frozen18='artifacts/frozen-r20',
    [string] $Output='artifacts/r2.1-controls')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if ((git -C $Frozen20 rev-parse HEAD) -ne '8ca8650ec0572ce68bbb58d7b5796154657d2c25' -or
    (git -C $Frozen18 rev-parse HEAD) -ne 'e7c707502953f53f2cfa43ac292c38c70d8d6f97') {
    throw 'Expected the frozen R2.0 and R1.8 commits.'
}
[IO.Directory]::CreateDirectory($out) | Out-Null
$run = "$PSScriptRoot/Run-R17H.ps1"
& $run -Manifest benchmarks/r2.1-wind-frozen.json -FrozenCheckout $Frozen20 -Suite Application -Runs 3 -NoBuild -ReportPath "$out/frozen-wind.json"
& $run -Manifest benchmarks/r2.0-regression.json -FrozenCheckout $Frozen18 -Suite Application -Runs 2 -NoBuild -ReportPath "$out/frozen-occupancy.json"
$resident = @{ Checkout=@($Frozen20,'.'); Label=@('R20','R21'); Checkpoint='R2.1'; Runs=2; NoBuild=$true
    G3AWorker=$true; Groups='I'; Variant='Wide64+TwoLevels+Flat+Dda+Scalar'; ReportPath="$out/frozen-resident.json" }
& "$PSScriptRoot/Run-R17G0Interleaved.ps1" @resident
