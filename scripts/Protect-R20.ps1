[CmdletBinding()]
param([string] $Frozen = 'artifacts/frozen-r20', [string] $Output = 'artifacts/r2.0-controls')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if ((git -C $Frozen rev-parse HEAD) -ne 'e7c707502953f53f2cfa43ac292c38c70d8d6f97') {
    throw 'Expected the frozen R1.8 commit.'
}
if (git diff e7c707502953f53f2cfa43ac292c38c70d8d6f97 --name-only -- src/Spatial.Core) {
    throw 'The bounded R2.0 regression matrix expects unchanged Spatial.Core sources.'
}
[IO.Directory]::CreateDirectory($out) | Out-Null
$reference = @{ Manifest='benchmarks/r2.0-regression.json'; FrozenCheckout=$Frozen; Suite='Application'
    Runs=2; NoBuild=$true; ReportPath="$out/r2.0-occupancy-workers.json" }
& "$PSScriptRoot/Run-R17H.ps1" @reference
$resident = @{ Checkout=@($Frozen,'.'); Label=@('R18','R20'); Checkpoint='R2.0'; Runs=2; NoBuild=$true
    G3AWorker=$true; Groups='I'; Variant='Wide64+TwoLevels+Flat+Dda+Scalar'; ReportPath="$out/frozen-resident.json" }
& "$PSScriptRoot/Run-R17G0Interleaved.ps1" @resident
