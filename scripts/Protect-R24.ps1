[CmdletBinding()]
param([string] $Frozen='artifacts/frozen-r24', [string] $Output='artifacts/r2.4-controls', [switch] $SkipResident)
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if ((git -C $Frozen rev-parse HEAD) -ne 'ef4810071ec9d3568740bce1215ec5ba53072560') { throw 'Expected the frozen R2.3 commit.' }
[IO.Directory]::CreateDirectory($out) | Out-Null
& "$PSScriptRoot/Run-R17H.ps1" -Manifest benchmarks/r2.4-frozen.json -FrozenCheckout $Frozen -Suite Application -Runs 3 -NoBuild -ReportPath "$out/frozen-public.json"
if (!$SkipResident) {
    $resident = @{ Checkout=@($Frozen,'.'); Label=@('R23','R24'); Checkpoint='R2.4'; Runs=2; NoBuild=$true
        G3AWorker=$true; Groups='I'; Variant='Wide64+TwoLevels+Flat+Dda+Scalar'; ReportPath="$out/frozen-resident.json" }
    & "$PSScriptRoot/Run-R17G0Interleaved.ps1" @resident
}
