[CmdletBinding()]
param([string] $Frozen='artifacts/frozen-r22', [string] $Output='artifacts/r2.2-controls')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if ((git -C $Frozen rev-parse HEAD) -ne '690bdabde6cd03176a54428f654c22a0d9f30943') { throw 'Expected the frozen R2.1 commit.' }
[IO.Directory]::CreateDirectory($out) | Out-Null
& "$PSScriptRoot/Run-R17H.ps1" -Manifest benchmarks/r2.2-frozen.json -FrozenCheckout $Frozen -Suite Application -Runs 3 -NoBuild -ReportPath "$out/frozen-public.json"
$resident = @{ Checkout=@($Frozen,'.'); Label=@('R21','R22'); Checkpoint='R2.2'; Runs=2; NoBuild=$true
    G3AWorker=$true; Groups='I'; Variant='Wide64+TwoLevels+Flat+Dda+Scalar'; ReportPath="$out/frozen-resident.json" }
& "$PSScriptRoot/Run-R17G0Interleaved.ps1" @resident
