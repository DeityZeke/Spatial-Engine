# Compile unchanged loops from the accepted baseline with only routing / view type substituted.
$ErrorActionPreference='Stop'
$base="$PSScriptRoot/../Consolidation1B"
$out=New-Item -ItemType Directory -Force "$PSScriptRoot/obj"
$timing=Get-Content -Raw -Encoding UTF8 "$base/Baseline.cs"
$timing=$timing.Substring(0,$timing.IndexOf('switch(args[0])'))+'Register(args[0]);'+[Environment]::NewLine+$timing.Substring($timing.IndexOf('        for(int w=-1;'))
$timing | Set-Content "$out/Host.cs" -Encoding UTF8
Get-Content "$base/../../fixtures/Scaling/PortProjection.cs" | Where-Object {$_ -notmatch '^using '} | Set-Content "$out/Original.cs" -Encoding utf8
