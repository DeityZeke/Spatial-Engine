[CmdletBinding()]
param([string] $Frozen='artifacts/frozen-r23', [string] $Output='artifacts/r2.3-controls')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if ((git -C $Frozen rev-parse HEAD) -ne '596b8c2c69fe5c34d5e19c3fb85b866d146b3d26') { throw 'Expected the frozen R2.2 commit.' }
[IO.Directory]::CreateDirectory($out) | Out-Null
& "$PSScriptRoot/Run-R17H.ps1" -Manifest benchmarks/r2.3-frozen.json -FrozenCheckout $Frozen -Suite Application -Runs 3 -NoBuild -ReportPath "$out/frozen-public.json"
