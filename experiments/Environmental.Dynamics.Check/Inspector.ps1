param([Parameter(Mandatory)][string]$Dir)
$ErrorActionPreference='Stop'
$template=Get-Content -Encoding utf8 -Raw -LiteralPath "$PSScriptRoot/Inspector.html"
$csv=Get-Content -Encoding utf8 -Raw -LiteralPath "$Dir/pairs.csv"
if ($csv -match '[<>`$]'){throw 'Unexpected CSV character'}
[IO.File]::WriteAllText((Join-Path (Resolve-Path $Dir) 'compare.html'),$template.Replace('@@DATA@@',$csv.Trim()))
