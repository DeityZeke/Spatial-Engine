# Compile unchanged loops from the accepted baseline with only routing / view type substituted.
$ErrorActionPreference='Stop'
$base="$PSScriptRoot/../Consolidation1B"
$out=New-Item -ItemType Directory -Force "$PSScriptRoot/obj"
$timing=Get-Content -Raw -Encoding UTF8 "$base/Baseline.cs"
$timing=$timing.Substring(0,$timing.IndexOf('switch(args[0])'))+'Register(args[0]);'+[Environment]::NewLine+$timing.Substring($timing.IndexOf('        for(int w=-1;'))
($timing -replace 'global using SpatialLab\.[^;]*;','') | Set-Content "$out/Host.cs" -Encoding UTF8
